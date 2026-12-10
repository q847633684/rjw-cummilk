using System.Collections.Generic;
using System.Linq;
using Cumpilation.Leaking;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;

using static MilkCum.Milk.Helpers.Categories;

namespace MilkCum.Milk.Helpers;

public static partial class ExtensionHelper
{

    private const int LactatingStateCacheTicks = 60;
    private static readonly Dictionary<Pawn, (bool value, int tick)> LactatingStateCache = new();

    /// <summary>支持的身份返回代码默认 MilkSettings；逐人权限在产奶表改。见 记忆库/要点.md。
    /// 成人默认 canBeFed=false，避免主表「被喂食」全员绿勾噪音；幼体默认 true。</summary>
    public static MilkSettings GetDefaultMilkSetting(this Pawn pawn)
    {
        if (pawn == null) { return null; }
        MilkSettings Make()
        {
            var ms = new MilkSettings();
            // 仅生理成人默认关；婴/幼默认开。勿用 IsAdult（人形 Child 会被当成成人）。
            DevelopmentalStage stage = pawn.ageTracker?.CurLifeStage?.developmentalStage
                ?? DevelopmentalStage.Adult;
            if (stage == DevelopmentalStage.Adult) ms.canBeFed = false;
            return ms;
        }
        if (pawn.RaceProps?.Humanlike == true)
            return Make();
        return GetPawnCategory(pawn) switch
        {
            PawnCategory.Animal or PawnCategory.Mechanoid or PawnCategory.Entity
                => Make(),
            _ => null,
        };
    }
    public static float BaseNutritionPerDay(this Pawn p)
    {
        return p.ageTracker.CurLifeStage.hungerRateFactor * p.RaceProps.baseHungerRate * 2.6666667E-05f * 60000f;
    }
    #region Breastfeeding
    public static bool IsMilkable(this Pawn pawn) => EqualMilkingSettings.IsMilkable(pawn);
    public static bool HasNutritiousMilk(this Pawn pawn) => pawn.IsMilkable() && (pawn.MilkDef().ingestible?.CachedNutrition ?? 0) > 0;
    public static bool HasDrugMilk(this Pawn pawn) => pawn.IsMilkable() && ((pawn.MilkDef().ingestible?.drugCategory ?? DrugCategory.None) != DrugCategory.None);
    public static bool HasEdibleMilk(this Pawn pawn) => pawn.HasNutritiousMilk() || pawn.HasDrugMilk();
    public static bool IsLactating(this Pawn pawn) => pawn?.health?.hediffSet?.HasHediff(HediffDefOf.Lactating) ?? false;

    /// <summary>
    /// 产奶相关 UI：按部位，不看原版性别。泌乳中 || 有 RJW 乳池（乳房 hediff）||
    /// 雌性可产奶动物预配置（无乳房 hediff 时仍可提前指定）。见 记忆库/要点.md。
    /// </summary>
    public static bool ShowsMilkRestrictionColumns(this Pawn producer)
    {
        if (producer == null) return false;
        if (producer.IsLactating()) return true;
        if ((producer.GetBreastPoolEntries()?.Count ?? 0) > 0) return true;
        // 动物预配置：牧场雌性可产奶但未必有 RJW 乳房 hediff
        return producer.RaceProps?.Animal == true
            && producer.gender == Gender.Female
            && producer.IsMilkable();
    }

    /// <summary>
    /// 有能在高潮时射出液体的 RJW 性器官（Fluid 非空且 produceFluidOnOrgasm）。
    /// 与产奶列独立，可并存。见 记忆库/要点.md。
    /// </summary>
    public static bool HasOrgasmFluidGenitals(this Pawn pawn)
    {
        if (pawn == null) return false;
        try
        {
            return Cumpilation.Common.FluidUtility.GetGenitalsWithFluids(pawn, filterForShootsOnOrgasm: true).Count > 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>是否有药物诱发的泌乳（催乳素耐受或成瘾），用于显示/添加「药物泌乳负担」等。</summary>
    public static bool HasDrugInducedLactation(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        return (global::MilkCum.Core.EMDefOf.EM_Prolactin_Tolerance != null && pawn.health.hediffSet.GetFirstHediffOfDef(global::MilkCum.Core.EMDefOf.EM_Prolactin_Tolerance) != null)
            || (global::MilkCum.Core.EMDefOf.EM_Prolactin_Addiction != null && pawn.health.hediffSet.GetFirstHediffOfDef(global::MilkCum.Core.EMDefOf.EM_Prolactin_Addiction) != null);
    }
    /// <summary>统一泌乳判断：本体 Lactating 或 RJW 系 Lactating_Drug / Lactating_Permanent / Heavy_Lactating_Permanent。带 60 tick 缓存。</summary>
    public static bool IsInLactatingState(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        int now = Find.TickManager.TicksGame;
        if (LactatingStateCache.TryGetValue(pawn, out var cached)
            && now >= cached.tick
            && now - cached.tick < LactatingStateCacheTicks)
            return cached.value;
        bool value = pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating)
            || (DefDatabase<HediffDef>.GetNamedSilentFail("Lactating_Drug") is HediffDef d1 && pawn.health.hediffSet.HasHediff(d1))
            || (DefDatabase<HediffDef>.GetNamedSilentFail("Lactating_Permanent") is HediffDef d2 && pawn.health.hediffSet.HasHediff(d2))
            || (DefDatabase<HediffDef>.GetNamedSilentFail("Heavy_Lactating_Permanent") is HediffDef d3 && pawn.health.hediffSet.HasHediff(d3));
        LactatingStateCache[pawn] = (value, now);
        return value;
    }
    /// <summary>清除泌乳缓存（如 hediff 变更时可调，非必须）。</summary>
    public static void ClearLactatingStateCache(Pawn pawn = null)
    {
        if (pawn == null) LactatingStateCache.Clear();
        else LactatingStateCache.Remove(pawn);
    }

    /// <summary>修剪已销毁 Pawn 或过期条目。</summary>
    internal static void PruneLactatingStateCache(int now)
    {
        if (LactatingStateCache.Count == 0) return;
        List<Pawn> stale = null;
        foreach (var kv in LactatingStateCache)
        {
            Pawn p = kv.Key;
            if (p == null || p.Destroyed || now < kv.Value.tick
                || now - kv.Value.tick >= LactatingStateCacheTicks * 8)
            {
                stale ??= new List<Pawn>();
                stale.Add(p);
            }
        }
        if (stale == null) return;
        for (int i = 0; i < stale.Count; i++)
            LactatingStateCache.Remove(stale[i]);
    }
    public static bool AllowToBeFed(this Pawn pawn) => pawn.CompEquallyMilkable()?.MilkSettings?.canBeFed ?? false;
    public static bool SetAllowToBeFed(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.canBeFed = allow;
        return true;
    }
    public static bool AllowSelfHand(this Pawn pawn)
    {
        // 束臂 + 名单勾选 + 密封/关泵门（BreastAccess）
        return BreastAccess.Can(BreastAccessKind.HandMilk, pawn, pawn, out _);
    }
    public static bool AllowSelfMachine(this Pawn pawn)
    {
        return BreastAccess.Can(BreastAccessKind.MachineMilk, pawn, pawn, out _);
    }
    public static bool SetAllowSelfHand(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowSelfHand = allow;
        return true;
    }
    public static bool SetAllowSelfMachine(this Pawn pawn, bool allow)
    {
        MilkSettings milkSettings = pawn.CompEquallyMilkable()?.MilkSettings;
        if (milkSettings == null) return false;
        milkSettings.allowSelfMachine = allow;
        return true;
    }
    /// <summary>任一手挤或机挤开启，即视为允许自己挤奶。</summary>
    public static bool AllowMilkingSelf(this Pawn pawn) => pawn.AllowSelfHand() || pawn.AllowSelfMachine();
    /// <summary>指定“谁可以使用我的奶”：产奶者名单；吸奶与挤奶均按此名单。ignoreSucklerList=持钥强行跳过名单。</summary>
    public static bool AllowedToBreastFeed(this Pawn pawn, Pawn baby, bool ignoreSucklerList = false)
    {
        if (baby?.MapHeld == null || pawn?.MapHeld == null || baby.MapHeld != pawn.MapHeld) { return false; }
        try
        {
            if (baby.IsForbiddenHeld(pawn)) { return false; }
        }
        catch
        {
            return false;
        }
        if (pawn == baby) { return false; }
        if (!pawn.CanBreastfeedEver(baby)) { return false; }
        if (!ignoreSucklerList && !IsAllowedSuckler(pawn, baby)) { return false; }
        // canBeFed 仅约束自动喂食，见 AllowedToAutoBreastFeed；手动哺乳不拦
        return true;
    }

    /// <summary>默认吸奶名单：子女 + Lover/Fiance/Spouse（首次预填用）。</summary>
    public static List<Pawn> GetDefaultSucklers(Pawn producer)
    {
        var list = new List<Pawn>();
        if (producer?.relations == null) return list;
        if (producer.relations.Children != null)
        {
            foreach (Pawn p in producer.relations.Children)
                if (p != null && !p.Destroyed && !list.Contains(p))
                    list.Add(p);
        }
        foreach (DirectPawnRelation rel in producer.relations.DirectRelations)
        {
            if (rel.def != PawnRelationDefOf.Lover
                && rel.def != PawnRelationDefOf.Fiance
                && rel.def != PawnRelationDefOf.Spouse)
                continue;
            if (rel.otherPawn != null && !rel.otherPawn.Destroyed && !list.Contains(rel.otherPawn))
                list.Add(rel.otherPawn);
        }
        return list;
    }

    /// <summary>恋人 / 订婚 / 配偶（与默认吸奶名单伴侣口径一致）。</summary>
    public static bool IsLovePartnerOf(this Pawn a, Pawn b)
    {
        if (a?.relations == null || b == null) return false;
        return a.relations.DirectRelationExists(PawnRelationDefOf.Lover, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Fiance, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.Spouse, b);
    }

    /// <summary>不宜被随意吸奶/互喂打扰：征召、倒地、战斗、灭火、急救/手术、吃饭、极度饥困、不可随便打断的工作。
    /// <paramref name="checkHungry"/> 为 false 时不因饥饿拒绝（喂成年人时目标本身很饿仍应可喂）。</summary>
    public static bool IsHardBusyForCasualNursing(this Pawn p, bool checkHungry = true)
    {
        if (p == null || p.Dead || p.Downed || p.Drafted) return true;
        if (p.IsFighting()) return true;
        // 自身快饿死 / 极度困倦：先自救，别被吸奶/互喂打断
        if (checkHungry && p.needs?.food != null && p.needs.food.CurLevelPercentage < 0.15f)
            return true;
        if (p.needs?.rest != null && p.needs.rest.CurLevelPercentage < 0.1f)
            return true;
        JobDef def = p.CurJobDef;
        if (def == null) return false;
        if (def == JobDefOf.Ingest)
            return true;
        if (def == JobDefOf.BeatFire || def == JobDefOf.TendPatient || def == JobDefOf.Rescue)
            return true;
        // 手术：DoBill + RecipeDef.IsSurgery（1.7 无 RecipeWorker_Surgery）
        if (def == JobDefOf.DoBill)
        {
            RecipeDef recipe = p.CurJob?.bill?.recipe;
            if (recipe != null && recipe.IsSurgery)
                return true;
        }
        // 睡觉单独由伴侣例外处理；其余不可随便打断的工作视为高危
        if (!def.casualInterruptible && def != JobDefOf.LayDown)
            return true;
        return false;
    }

    /// <summary>空闲、娱乐或站立闲聊，适合作为主动吸奶加分目标。</summary>
    public static bool IsIdleOrRecreating(this Pawn p)
    {
        if (p == null) return false;
        JobDef def = p.CurJobDef;
        if (def == null) return true;
        if (def.joyKind != null) return true;
        return def == JobDefOf.Wait
            || def == JobDefOf.Wait_Wander
            || def == JobDefOf.GotoWander;
    }

    /// <summary>他人可否嘴吸/哺乳（仅吸奶名单）。</summary>
    public static bool IsAllowedSuckler(Pawn producer, Pawn doer)
    {
        var comp = producer?.CompEquallyMilkable();
        if (comp == null) return false;
        if (comp.allowedSucklers == null) return false;
        return comp.allowedSucklers.Count > 0 && comp.allowedSucklers.Contains(doer);
    }

    public static bool IsAllowedHandMilker(Pawn producer, Pawn doer)
    {
        var comp = producer?.CompEquallyMilkable();
        if (comp == null) return false;
        return comp.allowedHandMilkers != null && comp.allowedHandMilkers.Contains(doer);
    }

    public static bool IsAllowedMachineMilker(Pawn producer, Pawn doer)
    {
        var comp = producer?.CompEquallyMilkable();
        if (comp == null) return false;
        return comp.allowedMachineMilkers != null && comp.allowedMachineMilkers.Contains(doer);
    }

    /// <summary>他人可否以任意方式工业挤奶（手或机）。</summary>
    public static bool IsAllowedAnyMilker(Pawn producer, Pawn doer)
        => IsAllowedHandMilker(producer, doer) || IsAllowedMachineMilker(producer, doer);

    /// <summary>手/机双开时：挤奶台超过此直线格数则改用手，避免跑太远。</summary>
    public const float PreferMachineMaxCells = 28f;

    /// <summary>附近私密格搜索半径（吸奶/手挤找点）。</summary>
    public const float NursingPrivacySearchRadius = 25f;

    /// <summary>隐私视线检测 exclude 复用，避免每次 new List。</summary>
    private static readonly List<Pawn> NursingPrivacyExcludeScratch = new();

    /// <summary>暴露癖等：不主动找私密点。见 记忆库/要点.md。</summary>
    public static bool IgnoresNursingPrivacy(this Pawn pawn)
    {
        if (pawn?.story?.traits == null) return false;
        TraitDef exhibitionist = DefDatabase<TraitDef>.GetNamedSilentFail("Exhibitionist");
        return exhibitionist != null && pawn.story.traits.HasTrait(exhibitionist);
    }

    /// <summary>把参与者及其 Lover/Fiance/Spouse 填入 exclude（供 CanSeeDeflateSpot）。</summary>
    public static void FillNursingPrivacyExcludes(Pawn a, Pawn b, List<Pawn> into)
    {
        into.Clear();
        void AddWithPartners(Pawn p)
        {
            if (p == null || into.Contains(p)) return;
            into.Add(p);
            if (p.relations == null) return;
            foreach (DirectPawnRelation rel in p.relations.DirectRelations)
            {
                if (rel.def != PawnRelationDefOf.Lover
                    && rel.def != PawnRelationDefOf.Fiance
                    && rel.def != PawnRelationDefOf.Spouse)
                    continue;
                Pawn other = rel.otherPawn;
                if (other != null && !other.Destroyed && !into.Contains(other))
                    into.Add(other);
            }
        }
        AddWithPartners(a);
        AddWithPartners(b);
    }

    /// <summary>当前位置是否对旁观者私密（复用 LeakCum_PrivacyUtil.CanSeeDeflateSpot）。</summary>
    public static bool IsNursingSpotPrivate(IntVec3 pos, Map map, List<Pawn> exclude)
    {
        if (map == null || !pos.IsValid) return true;
        return !LeakCum_PrivacyUtil.CanSeeDeflateSpot(exclude, pos, map, out _);
    }

    public static bool IsNursingSpotPrivate(IntVec3 pos, Map map, Pawn a, Pawn b)
    {
        FillNursingPrivacyExcludes(a, b, NursingPrivacyExcludeScratch);
        return IsNursingSpotPrivate(pos, map, NursingPrivacyExcludeScratch);
    }

    /// <summary>
    /// 当前不私密且未豁免时，按卧室→附近室内→原地 找双方可达私密格。
    /// 关闭 Cumpilation 隐私开关、暴露癖、或已私密时直接返回 origin。
    /// </summary>
    public static IntVec3 FindPrivateNursingSpot(Pawn actor, Pawn partner, IntVec3 origin)
    {
        Map map = actor?.Map ?? partner?.Map;
        if (map == null || !origin.IsValid) return origin;
        // 动物无卧室/避嫌需求，省视线扫描
        if (actor != null && !actor.RaceProps.Humanlike) return origin;
        if (!Settings.EnablePrivacy) return origin;
        if (actor.IgnoresNursingPrivacy() || partner.IgnoresNursingPrivacy()) return origin;

        FillNursingPrivacyExcludes(actor, partner, NursingPrivacyExcludeScratch);
        if (IsNursingSpotPrivate(origin, map, NursingPrivacyExcludeScratch))
        {
            // 已私密：若身边有更温馨的私密格仍可挪（仅短半径）
            if (LactationSocialHelper.Enabled
                && LactationSocialHelper.ClassifyRoomAmbience(origin, map) != LactationSocialHelper.RoomAmbience.Cozy
                && TryFindNearbyPrivateCell(actor, partner, origin, map, 8f, NursingPrivacyExcludeScratch, out IntVec3 cozyNear)
                && LactationSocialHelper.ClassifyRoomAmbience(cozyNear, map) == LactationSocialHelper.RoomAmbience.Cozy)
                return cozyNear;
            return origin;
        }

        if (TryFindPrivateInOwnedBedrooms(actor, partner, map, NursingPrivacyExcludeScratch, out IntVec3 bedCell))
            return bedCell;
        if (TryFindNearbyPrivateCell(actor, partner, origin, map, NursingPrivacySearchRadius, NursingPrivacyExcludeScratch, out IntVec3 near))
            return near;
        return origin;
    }

    private static bool TryFindPrivateInOwnedBedrooms(Pawn actor, Pawn partner, Map map, List<Pawn> exclude, out IntVec3 cell)
    {
        cell = IntVec3.Invalid;
        IntVec3 best = IntVec3.Invalid;
        float bestDist = float.MaxValue;
        IntVec3 origin = actor?.Position ?? partner.Position;
        void ConsiderBed(Pawn owner)
        {
            Building_Bed bed = owner?.ownership?.OwnedBed;
            if (bed == null || bed.Map != map) return;
            Room room = bed.GetRoom();
            IEnumerable<IntVec3> cells = room != null && room.CellCount > 0
                ? room.Cells
                : GenRadial.RadialCellsAround(bed.Position, 2f, true);
            foreach (IntVec3 c in cells)
            {
                if (!IsReachablePrivateStandable(c, map, actor, partner, exclude)) continue;
                // 距离越小越好；温馨哺乳室加分（等效更近）
                float d = c.DistanceToSquared(origin) - LactationSocialHelper.PrivateSpotAmbienceBonus(c, map) * 25f;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
        }
        ConsiderBed(actor);
        if (partner != null && partner != actor) ConsiderBed(partner);
        if (!best.IsValid) return false;
        cell = best;
        return true;
    }

    private static bool TryFindNearbyPrivateCell(Pawn actor, Pawn partner, IntVec3 origin, Map map, float radius, List<Pawn> exclude, out IntVec3 cell)
    {
        cell = IntVec3.Invalid;
        int checkedCells = 0;
        const int maxLosChecks = 48;
        IntVec3 best = IntVec3.Invalid;
        float bestScore = float.MaxValue;
        foreach (IntVec3 c in GenRadial.RadialCellsAround(origin, radius, true))
        {
            if (!c.InBounds(map) || !c.Standable(map)) continue;
            // 优先室内/有顶；户外格子仍允许但排后（先扫完有顶的靠径向近的）
            if (!c.Roofed(map)) continue;
            if (++checkedCells > maxLosChecks) break;
            if (!IsReachablePrivateStandable(c, map, actor, partner, exclude)) continue;
            float score = c.DistanceToSquared(origin) - LactationSocialHelper.PrivateSpotAmbienceBonus(c, map) * 25f;
            if (score < bestScore)
            {
                bestScore = score;
                best = c;
            }
        }
        if (best.IsValid)
        {
            cell = best;
            return true;
        }
        // 有顶找不到时再试少量无顶角落
        checkedCells = 0;
        foreach (IntVec3 c in GenRadial.RadialCellsAround(origin, radius, true))
        {
            if (!c.InBounds(map) || !c.Standable(map) || c.Roofed(map)) continue;
            if (++checkedCells > maxLosChecks / 2) break;
            if (!IsReachablePrivateStandable(c, map, actor, partner, exclude)) continue;
            cell = c;
            return true;
        }
        return false;
    }

    private static bool IsReachablePrivateStandable(IntVec3 c, Map map, Pawn actor, Pawn partner, List<Pawn> exclude)
    {
        if (!c.InBounds(map) || !c.Standable(map)) return false;
        if (actor != null
            && (c.IsForbidden(actor) || !c.InAllowedArea(actor) || !actor.CanReach(c, PathEndMode.OnCell, Danger.Some)))
            return false;
        if (partner != null && partner != actor
            && (c.IsForbidden(partner) || !c.InAllowedArea(partner) || !partner.CanReach(c, PathEndMode.OnCell, Danger.Some)))
            return false;
        return IsNursingSpotPrivate(c, map, exclude);
    }

    /// <summary>找可达挤奶台；<paramref name="maxDistCells"/> 非空时只考虑距 subject 不超过该格数的台。Yield 优先，其次隐私，再近。</summary>
    public static Building_Milking FindUsableMilkingBuilding(Pawn user, Pawn subject, float? maxDistCells = null)
    {
        if (user?.Map == null) return null;
        IntVec3 origin = subject != null ? subject.PositionHeld : user.PositionHeld;
        float maxSq = maxDistCells is float d ? d * d : -1f;
        bool privacyOn = Settings.EnablePrivacy && !user.IgnoresNursingPrivacy()
            && (subject == null || !subject.IgnoresNursingPrivacy());
        if (privacyOn)
            FillNursingPrivacyExcludes(user, subject, NursingPrivacyExcludeScratch);
        return user.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Milking>()
            .Where(x =>
            {
                if (!x.CanBeUsedBy(user) || !user.CanReserveAndReach(x, PathEndMode.OnCell, Danger.Deadly))
                    return false;
                if (maxSq >= 0f && x.PositionHeld.DistanceToSquared(origin) > maxSq)
                    return false;
                return true;
            })
            .OrderByDescending(x => x.YieldOffset())
            .ThenByDescending(x => privacyOn && IsNursingSpotPrivate(x.PositionHeld, x.MapHeld, NursingPrivacyExcludeScratch) ? 1 : 0)
            .ThenBy(x => x.PositionHeld.DistanceToSquared(origin))
            .FirstOrDefault();
    }

    /// <summary>双开时近台优先；仅机则全图可达；仅手则 null。</summary>
    public static Building_Milking PickMilkingSpot(Pawn user, Pawn subject, bool allowHand, bool allowMachine)
    {
        if (!allowMachine) return null;
        if (allowHand)
            return FindUsableMilkingBuilding(user, subject, PreferMachineMaxCells);
        return FindUsableMilkingBuilding(user, subject);
    }
    #endregion
}
