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

public static class ExtensionHelper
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
        if (MilkCum.RJW.RjwBondageHelper.WearingArmbinder(pawn)) return false;
        // 与机挤同口径：持配对钥匙可派自挤（Job 内 MaybeTempUnlock）；束臂仍禁手挤
        if (!MilkCum.RJW.RjwBondageHelper.CanAccessBreasts(pawn, pawn, out _)) return false;
        return pawn.CompEquallyMilkable()?.MilkSettings?.allowSelfHand ?? false;
    }
    public static bool AllowSelfMachine(this Pawn pawn)
    {
        if (!MilkCum.RJW.RjwBondageHelper.CanAccessBreasts(pawn, pawn, out _)) return false;
        return pawn.CompEquallyMilkable()?.MilkSettings?.allowSelfMachine ?? false;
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
    /// <summary>指定“谁可以使用我的奶”：产奶者名单；吸奶与挤奶均按此名单。</summary>
    public static bool AllowedToBreastFeed(this Pawn pawn, Pawn baby)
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
        if (!IsAllowedSuckler(pawn, baby)) { return false; }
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

    /// <summary>指定谁可以使用产出的奶/精液制品：无 producer 允许；自己始终允许；否则看产主 allowedConsumers，空=仅产主本人（囚犯/奴隶亦同，不默认允许殖民者，见 7.4）。劣质奶禁婴儿/幼体。</summary>
    public static bool CanConsumeMilkProduct(this Pawn consumer, Thing food)
    {
        if (consumer == null || food == null) return true;
        if (MilkQualityHelper.IsBabyBlockedByPoorMilk(consumer, food)) return false;
        var comp = food.TryGetComp<CompShowProducer>();
        if (comp?.producer == null) return true;
        if (comp.producer == consumer) return true;
        var producerComp = comp.producer.CompEquallyMilkable();
        if (producerComp?.allowedConsumers == null || producerComp.allowedConsumers.Count == 0)
            return false; // 仅产主本人（含囚犯/奴隶：未 explicitly 加入名单则殖民者不可食用）
        return producerComp.allowedConsumers.Contains(consumer);
    }

    /// <summary>床的分配对象（床主）。兼容无 AssigningPawn 的 RimWorld 版本，通过 CompAssignableToPawn 获取。</summary>
    public static Pawn GetBedOwner(this Building_Bed bed)
    {
        if (bed == null) return null;
        var c = bed.GetComp<CompAssignableToPawn>();
        return c?.AssignedPawns?.FirstOrDefault();
    }

    /// <summary>双人床等全部床主（复审 C2）。</summary>
    public static IEnumerable<Pawn> GetBedOwners(this Building_Bed bed)
    {
        if (bed == null) yield break;
        var c = bed.GetComp<CompAssignableToPawn>();
        if (c?.AssignedPawns == null) yield break;
        foreach (Pawn p in c.AssignedPawns)
        {
            if (p != null && !p.Destroyed)
                yield return p;
        }
    }

    public static bool IsBedOwner(this Building_Bed bed, Pawn pawn)
    {
        if (bed == null || pawn == null) return false;
        return bed.GetBedOwners().Contains(pawn);
    }

    public static bool AllowedToAutoBreastFeed(this Pawn pawn, Pawn baby)
    {
        if (!pawn.AllowedToBreastFeed(baby)) { return false; }
        if (!baby.CompEquallyMilkable().AllowedToBeAutoFedBy(pawn)) { return false; }
        return true;
    }

    /// <summary>分娩后首次泌乳成就类记忆；仅当尚未拥有该记忆时发放，供原版/RJW 分娩入口统一调用。</summary>
    public static void TryGiveFirstLactationBirthMemory(Pawn mother)
    {
        if (mother == null || EMDefOf.EM_FirstLactationBirth == null || mother.needs?.mood?.thoughts?.memories == null) return;
        if (mother.needs.mood.thoughts.memories.Memories.Any(m => m.def == EMDefOf.EM_FirstLactationBirth)) return;
        mother.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_FirstLactationBirth);
    }

    public static bool IsAdult(this Pawn pawn)
    {
        if (pawn.ageTracker == null) { return true; }
        if (pawn.RaceProps.Humanlike)
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby;
        }
        if (pawn.IsNormalAnimal())
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby
                && pawn.ageTracker.AgeBiologicalYearsFloat > EqualMilkingSettings.animalBreastfeed.BabyAge;
        }
        else if (pawn.RaceProps.IsMechanoid)
        {
            return (pawn.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) > DevelopmentalStage.Baby
                && pawn.ageTracker.AgeBiologicalYearsFloat > EqualMilkingSettings.mechanoidBreastfeed.BabyAge;
        }
        return true;
    }
    public static bool CanBreastfeedButNotChildcare(this Pawn pawn, Pawn baby)
    {
        if (pawn.AllowedToAutoBreastFeed(baby) && pawn.IsLactating() // Can breastfeed
            && (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Childcare) || pawn.IsWorkTypeDisabledByAge(WorkTypeDefOf.Childcare, out _))) // But not childcare
        {
            return true;
        }
        return false;
    }
    public static string ChildcareText(this Pawn pawn, Pawn baby)
    {
        if (pawn.CanBreastfeedButNotChildcare(baby))
        {
            return Lang.Breastfeed;
        }
        if (pawn.AllowedToAutoBreastFeed(baby) && pawn.IsLactating())
        {
            return AutofeedMode.Childcare.Translate().CapitalizeFirst() + " & " + Lang.Breastfeed;
        }
        return AutofeedMode.Childcare.Translate().CapitalizeFirst();
    }
    #endregion
    #region Milk
    /// <summary>
    /// 统一乳房流体倍率：优先 Comp.FluidMultiplier（含 severity/部位运行时），否则 Def.fluidMultiplier。
    /// 钳制 0.1～3，供双池流速与产量口径一致。
    /// </summary>
    public static float GetEffectiveBreastFluidMultiplier(Hediff breastHediff)
    {
        if (breastHediff == null) return 1f;
        try
        {
            if (breastHediff is ISexPartHediff isp)
            {
                var comp = isp.GetPartComp();
                if (comp != null)
                    return ClampFluidMultiplier(comp.FluidMultiplier);
            }
        }
        catch { }
        if (breastHediff.def is HediffDef_SexPart d)
            return ClampFluidMultiplier(d.fluidMultiplier);
        return 1f;
    }

    /// <summary>其它 mod 可能把 FluidMultiplier 打到 ≤0 或极大；钳住避免流速/产奶量归零或爆炸。</summary>
    public static float ClampFluidMultiplier(float raw)
        => Mathf.Clamp(float.IsFinite(raw) ? raw : 1f, 0.1f, 3f);

    /// <summary>读容量用的虚拟 Severity：泌乳期可 +0.15（不写回 Hediff）。见 RJWLactatingBreastSize。</summary>
    public static float GetLactatingBreastSeverityVirtual(Pawn pawn, Hediff breastHediff)
    {
        if (breastHediff == null) return 0f;
        float sev = breastHediff.Severity;
        if (MilkCum.RJW.RJWLactatingBreastSizeGameComponent.ShouldApplyVirtualBonus(pawn))
            sev = Mathf.Min(1f, sev + MilkCum.RJW.RJWLactatingBreastSizeGameComponent.LactatingSeverityBonus);
        return sev;
    }

    /// <summary>虚拟左右池容量（仅计算层，不修改任何 Hediff）。每个 hediff 表示一对乳房：左/右各为该 hediff 的 Severity×系数；多 hediff 时左右均为所有 hediff 容量之和（总容量=2×和）。容量允许 0（乳退化）。</summary>
    public static (float leftCapacity, float rightCapacity) GetVirtualBreastPools(this Pawn pawn)
    {
        GetBreastCapacityFactors(pawn, out float left, out float right);
        return (left, right);
    }

    /// <summary>左池容量：虚拟左池，不修改 Hediff。</summary>
    public static float GetLeftBreastCapacityFactor(this Pawn pawn)
    {
        GetBreastCapacityFactors(pawn, out float left, out _);
        return left;
    }
    /// <summary>右池容量：虚拟右池，不修改 Hediff。</summary>
    public static float GetRightBreastCapacityFactor(this Pawn pawn)
    {
        GetBreastCapacityFactors(pawn, out _, out float right);
        return right;
    }
    /// <summary>左池/右池容量。仅计算层虚拟左右池：无 RJW 乳房 hediff 时不创建乳池，返回 0；关「RJW 乳房尺寸」时对称 0.5+0.5（有乳才建）。不调用 AddHediff/RemoveHediff。</summary>
    private static void GetBreastCapacityFactors(Pawn pawn, out float leftFactor, out float rightFactor)
    {
        leftFactor = 0f;
        rightFactor = 0f;
        if (pawn == null) return;
        var list = pawn.GetBreastList();
        if (list == null || list.Count == 0) return;
        try
        {
            if (!EqualMilkingSettings.rjwBreastSizeEnabled)
            {
                // 文档：关尺寸 → 对称双池 0.5+0.5（每对）；多对则每对各 0.5
                float total = 0.5f * list.Count(h => h?.def != null);
                if (total <= 0f) return;
                float geneCap = pawn.GetBreastCapacityMultiplierFromGenes();
                leftFactor = total * geneCap;
                rightFactor = total * geneCap;
                return;
            }
            float coeff = EqualMilkingSettings.rjwBreastCapacityCoefficient;
            float totalCap = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                var h = list[i];
                if (h?.def == null) continue;
                float sev = GetLactatingBreastSeverityVirtual(pawn, h);
                totalCap += Mathf.Clamp(sev * coeff, 0f, 10f);
            }
            // 与 GetBreastPoolEntries 一致：有容量即计入，无 0.01 早退门槛
            if (totalCap > 0f)
            {
                float geneCap = pawn.GetBreastCapacityMultiplierFromGenes();
                leftFactor = totalCap * geneCap;
                rightFactor = totalCap * geneCap;
            }
        }
        catch { }
    }

    /// <summary>按单乳枚举池条目（虚拟左右池，不修改 Hediff）。设计前提：泌乳逻辑仅在「胸部部位有乳房」时进行；无乳房则空列表。关 RJW 尺寸时每对固定容量 0.5、流体倍率 1。见 记忆库/要点.md、记忆库/逻辑.md。</summary>
    public static List<BreastPoolEntry> GetBreastPoolEntries(this Pawn pawn)
    {
        var result = new List<BreastPoolEntry>();
        if (pawn == null) return result;
        try
        {
            var list = pawn.GetBreastList();
            if (list == null || list.Count == 0) return result;
            float coeff = EqualMilkingSettings.rjwBreastCapacityCoefficient;
            bool useRjwSize = EqualMilkingSettings.rjwBreastSizeEnabled;
            float geneCap = pawn.GetBreastCapacityMultiplierFromGenes();
            float refCap = Mathf.Max(0.01f, PoolModelConstants.ReferenceBreastSeverityForFlow * (useRjwSize ? coeff : 1f));
            int currentPair = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var h = list[i];
                if (h?.def == null) continue;
                string partName = h.Part?.def?.defName;
                string baseKey = !string.IsNullOrEmpty(partName) ? partName : h.def.defName;
                string key = baseKey + "_" + i;
                float cap;
                float fluid;
                if (useRjwSize)
                {
                    float sev = GetLactatingBreastSeverityVirtual(pawn, h);
                    cap = Mathf.Clamp(sev * coeff, 0f, 10f);
                    fluid = GetEffectiveBreastFluidMultiplier(h);
                }
                else
                {
                    // 对称双池回退：每对左/右各 0.5 容量、流速倍率 1
                    cap = 0.5f;
                    fluid = 1f;
                }
                // sizeScale 用基因前基础容量（容量基因与流速分离）；容量本身再乘 geneCap，与 GetBreastCapacityFactors / maxFullness 对齐
                float ratio = Mathf.Max(0f, cap / refCap);
                float sizeScale = Mathf.Clamp(Mathf.Sqrt(ratio), PoolModelConstants.BreastSizeFlowScaleMin, PoolModelConstants.BreastSizeFlowScaleMax);
                cap *= geneCap;
                float mult = fluid * sizeScale;
                result.Add(new BreastPoolEntry(key + "_L", cap, mult, true, currentPair));
                result.Add(new BreastPoolEntry(key + "_R", cap, mult, false, currentPair));
                currentPair++;
            }
        }
        catch
        {
            result.Clear();
        }
        return result;
    }
    public static ThingDef MilkDef(this Pawn pawn) => EqualMilkingSettings.GetMilkProductDef(pawn);
    public static float MilkAmount(this Pawn pawn) => EqualMilkingSettings.GetMilkAmount(pawn);
    public static float MilkMarketValue(this Pawn pawn) => pawn.MilkDef()?.BaseMarketValue ?? 0;
    public static bool MilkTypeCanBreastfeed(this Pawn mom) => EqualMilkingSettings.MilkTypeCanBreastfeed(mom);
    public static bool CanBreastfeedEver(this Pawn mom, Pawn baby) => EqualMilkingSettings.CanBreastfeedEver(mom, baby);
    public static HediffComp_EqualMilkingLactating LactatingHediffComp(this Pawn pawn) => pawn.health.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating)?.TryGetComp<HediffComp_EqualMilkingLactating>();
    public static Hediff LactatingHediff(this Pawn pawn) => pawn.health.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating);
    public static HediffWithComps_EqualMilkingLactating LactatingHediffWithComps(this Pawn pawn) => pawn.LactatingHediff() as HediffWithComps_EqualMilkingLactating;

    /// <summary>规格：乳腺炎/堵塞等健康影响进水流速。返回 1f 减去乳房不适类 hediff 的惩罚（severity×0.5），最小 0.5。part 为 null 时按全身（任一乳腺炎即生效）；part 非空时仅当该部位的乳腺炎生效，对应「哪对乳房的哪一侧」。</summary>
    public static float GetMilkFlowMultiplierFromConditions(this Pawn pawn, BodyPartRecord part = null)
    {
        if (pawn?.health?.hediffSet == null) return 1f;
        if (global::MilkCum.Core.EMDefOf.EM_Mastitis == null) return 1f;
        var mastitis = pawn.health.hediffSet.hediffs.Where(x => x.def == global::MilkCum.Core.EMDefOf.EM_Mastitis);
        Hediff h = part == null ? mastitis.FirstOrDefault() : mastitis.FirstOrDefault(m => m.Part == part);
        if (h == null) return 1f;
        float penalty = h.Severity * 0.5f;
        return Mathf.Clamp(1f - penalty, 0.5f, 1f);
    }

    /// <summary>从侧 key（如 HumanBreast_L）得到池 key（HumanBreast）。</summary>
    public static string GetPoolKeyFromSideKey(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey)) return sideKey;
        if (sideKey.EndsWith("_L") || sideKey.EndsWith("_R"))
            return sideKey.Substring(0, sideKey.Length - 2);
        return sideKey;
    }

    /// <summary>该对乳房（poolKey）对应的身体部位，用于按部位的状态（如乳腺炎）判定。无对应 hediff 时返回 null。</summary>
    public static BodyPartRecord GetPartForPoolKey(this Pawn pawn, string poolKey)
    {
        if (pawn == null || string.IsNullOrEmpty(poolKey)) return null;
        var list = pawn.GetBreastList();
        if (list == null) return null;
        foreach (var h in list)
        {
            if (GetPoolKeyForBreastHediff(pawn, h) == poolKey)
                return h.Part;
        }
        return null;
    }

    /// <summary>指定侧（sideKey，如 poolKey_L）的状态系数，用于流速与 UI 按「该乳房该侧」显示。</summary>
    public static float GetConditionsForSide(this Pawn pawn, string sideKey)
    {
        if (pawn == null || string.IsNullOrEmpty(sideKey)) return 1f;
        string poolKey = GetPoolKeyFromSideKey(sideKey);
        BodyPartRecord part = pawn.GetPartForPoolKey(poolKey);
        return pawn.GetMilkFlowMultiplierFromConditions(part);
    }

    /// <summary>本 mod + RJW-Genes：基因对泌乳流速的倍率；钳制 0.5～1.5。</summary>
    public static float GetMilkFlowMultiplierFromGenes(this Pawn pawn)
    {
        if (pawn?.genes == null || !pawn.RaceProps.Humanlike) return 1f;
        float mult = 1f;
        if (EMDefOf.EM_Lactation_Enhanced != null && pawn.genes.HasActiveGene(EMDefOf.EM_Lactation_Enhanced))
            mult *= 1.25f;
        if (EMDefOf.EM_Lactation_Poor != null && pawn.genes.HasActiveGene(EMDefOf.EM_Lactation_Poor))
            mult *= 0.7f;
        var bigBreasts = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_big_breasts");
        if (bigBreasts != null && pawn.genes.HasActiveGene(bigBreasts))
            mult *= 1.12f;
        var extraBreasts = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_extra_breasts");
        if (extraBreasts != null && pawn.genes.HasActiveGene(extraBreasts))
            mult *= 1.08f;
        var hyper = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_hyper_breasts");
        if (hyper != null && pawn.genes.HasActiveGene(hyper))
            mult *= 1.15f;
        return Mathf.Clamp(mult, 0.5f, 1.5f);
    }

    /// <summary>乳腺炎 MTB 乘数：抗炎拉长、易感缩短。</summary>
    public static float GetMastitisMtbGeneMultiplier(this Pawn pawn)
    {
        if (pawn?.genes == null) return 1f;
        if (EMDefOf.EM_Mastitis_Resistant != null && pawn.genes.HasActiveGene(EMDefOf.EM_Mastitis_Resistant))
            return 2.5f;
        if (EMDefOf.EM_Mastitis_Prone != null && pawn.genes.HasActiveGene(EMDefOf.EM_Mastitis_Prone))
            return 0.45f;
        return 1f;
    }

    /// <summary>挤奶后 R 刺激乘数：敏锐 &gt;1、迟钝 &lt;1。</summary>
    public static float GetLetdownStimulusGeneMultiplier(this Pawn pawn)
    {
        if (pawn?.genes == null) return 1f;
        if (EMDefOf.EM_Letdown_Keen != null && pawn.genes.HasActiveGene(EMDefOf.EM_Letdown_Keen))
            return 1.6f;
        if (EMDefOf.EM_Letdown_Dull != null && pawn.genes.HasActiveGene(EMDefOf.EM_Letdown_Dull))
            return 0.45f;
        return 1f;
    }

    /// <summary>分娩时 L 初值乘数：哺育型 / 透支型。</summary>
    public static float GetBirthLactationGeneMultiplier(this Pawn pawn)
    {
        if (pawn?.genes == null) return 1f;
        if (EMDefOf.EM_BirthLactation_Nurturing != null && pawn.genes.HasActiveGene(EMDefOf.EM_BirthLactation_Nurturing))
            return 1.4f;
        if (EMDefOf.EM_BirthLactation_Depleted != null && pawn.genes.HasActiveGene(EMDefOf.EM_BirthLactation_Depleted))
            return 0.55f;
        return 1f;
    }

    /// <summary>耐受增长乘数：稳定催乳素反应基因减缓耐受上升。</summary>
    public static float GetProlactinToleranceGainGeneMultiplier(this Pawn pawn)
    {
        if (pawn?.genes == null || EMDefOf.EM_Low_Prolactin_Tolerance == null) return 1f;
        if (pawn.genes.HasActiveGene(EMDefOf.EM_Low_Prolactin_Tolerance))
            return 0.5f;
        return 1f;
    }

    /// <summary>RJW-Genes 对乳房容量的倍率（与流速分离）；钳制 0.75～1.4。</summary>
    public static float GetBreastCapacityMultiplierFromGenes(this Pawn pawn)
    {
        if (pawn?.genes == null || !pawn.RaceProps.Humanlike) return 1f;
        float mult = 1f;
        var bigBreasts = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_big_breasts");
        if (bigBreasts != null && pawn.genes.HasActiveGene(bigBreasts))
            mult *= 1.15f;
        var extraBreasts = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_extra_breasts");
        if (extraBreasts != null && pawn.genes.HasActiveGene(extraBreasts))
            mult *= 1.10f;
        var hyper = DefDatabase<GeneDef>.GetNamedSilentFail("rjw_genes_hyper_breasts");
        if (hyper != null && pawn.genes.HasActiveGene(hyper))
            mult *= 1.2f;
        return Mathf.Clamp(mult, 0.75f, 1.4f);
    }

    /// <summary>左乳流速倍率：与容量一致，每个 hediff 表示一对，所有 hediff 的 fluidMultiplier 之和计入左。无乳房 hediff 时 0。</summary>
    public static float GetMilkFlowMultiplierFromRJW_Left(this Pawn pawn)
    {
        pawn.GetMilkFlowMultipliersFromRJW(out float left, out _);
        return left;
    }
    /// <summary>右乳流速倍率：与容量一致，每个 hediff 表示一对，所有 hediff 的 fluidMultiplier 之和计入右。无乳房 hediff 时 0。</summary>
    public static float GetMilkFlowMultiplierFromRJW_Right(this Pawn pawn)
    {
        pawn.GetMilkFlowMultipliersFromRJW(out _, out float right);
        return right;
    }

    /// <summary>左右池流速倍率：与 GetBreastPoolEntries 的 FlowMultiplier 汇总一致（含关尺寸回退）。无乳房 hediff 时 0/0。</summary>
    public static void GetMilkFlowMultipliersFromRJW(this Pawn pawn, out float leftMultiplier, out float rightMultiplier)
    {
        leftMultiplier = 0f;
        rightMultiplier = 0f;
        if (pawn == null) return;
        try
        {
            float sumL = 0f, sumR = 0f;
            foreach (var e in pawn.GetBreastPoolEntries())
            {
                if (e.IsLeft) sumL += e.FlowMultiplier;
                else sumR += e.FlowMultiplier;
            }
            leftMultiplier = sumL;
            rightMultiplier = sumR;
        }
        catch { }
    }

    /// <summary>健康页悬停：给定乳房 hediff（须在 GetBreastList 中或与列表中某项 def+Part 一致），返回其对应的池 key（与 GetBreastPoolEntries 一致）。统一为 baseKey_i，每对唯一。</summary>
    public static string GetPoolKeyForBreastHediff(this Pawn pawn, Hediff breastHediff)
    {
        if (pawn == null || breastHediff == null) return null;
        var list = pawn.GetBreastList();
        if (list == null || list.Count == 0) return null;
        int i = list.IndexOf(breastHediff);
        if (i < 0)
        {
            for (int j = 0; j < list.Count; j++)
            {
                var h = list[j];
                if (h?.def == breastHediff.def && h.Part == breastHediff.Part)
                {
                    i = j;
                    break;
                }
            }
        }
        if (i < 0) return null;
        string baseKey = !string.IsNullOrEmpty(breastHediff.Part?.def?.defName) ? breastHediff.Part.def.defName : breastHediff.def.defName;
        return baseKey + "_" + i;
    }

    /// <summary>该对乳房的左右乳产奶流速（池单位/天）及各自流速倍率。复用 GetFlowPerDayBreakdown.SideWeights，单一数据源。</summary>
    public static (float flowLeft, float flowRight, float multLeft, float multRight) GetFlowPerDayForBreastPair(this Pawn pawn, string poolKey)
    {
        if (pawn == null || string.IsNullOrEmpty(poolKey)) return (0f, 0f, 0f, 0f);
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return (0f, 0f, 0f, 0f);
        var b = comp.GetFlowPerDayBreakdown();
        if (b.SideWeights == null || b.SideWeights.Count == 0 || b.TotalFlow <= 0f) return (0f, 0f, 0f, 0f);
        string keyL = poolKey + "_L";
        string keyR = poolKey + "_R";
        float sumWeighted = 0f;
        float weightL = 0f, weightR = 0f, multL = 0f, multR = 0f;
        for (int i = 0; i < b.SideWeights.Count; i++)
        {
            var sw = b.SideWeights[i];
            sumWeighted += sw.weight;
            if (sw.key == keyL) { weightL = sw.weight; multL = sw.flowMult; }
            else if (sw.key == keyR) { weightR = sw.weight; multR = sw.flowMult; }
        }
        if (sumWeighted < 1E-5f) return (0f, 0f, 0f, 0f);
        return (b.TotalFlow * weightL / sumWeighted, b.TotalFlow * weightR / sumWeighted, multL, multR);
    }

    /// <summary>指定侧（poolKey_L / poolKey_R）的压力系数，用于健康页因子行按侧显示。P = 该侧满度/该侧撑大容量。</summary>
    public static float GetPressureFactorForSide(this Pawn pawn, string sideKey)
    {
        var milkComp = pawn?.CompEquallyMilkable();
        if (milkComp == null || string.IsNullOrEmpty(sideKey)) return 1f;
        var entries = pawn.GetBreastPoolEntries();
        if (entries.Count == 0) return 1f;
        var e = entries.FirstOrDefault(x => x.Key == sideKey);
        if (string.IsNullOrEmpty(e.Key)) return 1f;
        float stretch = e.Capacity * milkComp.GetAdaptationCapacityMultiplier() * PoolModelConstants.StretchCapFactor;
        float fullE = milkComp.GetFullnessForKey(sideKey);
        return EqualMilkingSettings.enablePressureFactor
            ? EqualMilkingSettings.GetPressureFactor(fullE / Mathf.Max(0.001f, stretch))
            : (fullE >= stretch ? 0f : 1f);
    }

    /// <summary>健康页悬停（多乳）：返回该 hediff 对应的所有池条目（1 条为单侧乳，2 条为拆成 _L/_R 的一对），用于显示「左乳：奶量/容量, 右乳：奶量/容量」。</summary>
    public static List<(string key, float fullness, float capacity, bool isLeft)> GetPoolEntriesForBreastHediff(this Pawn pawn, Hediff breastHediff)
    {
        var list = new List<(string key, float fullness, float capacity, bool isLeft)>();
        if (pawn?.CompEquallyMilkable() == null || breastHediff == null) return list;
        string key = pawn.GetPoolKeyForBreastHediff(breastHediff);
        if (string.IsNullOrEmpty(key)) return list;
        return pawn.GetPoolEntriesForPoolKey(key);
    }

    /// <summary>健康页悬停：从 poolKey 取该对乳房的池条目。</summary>
    public static List<(string key, float fullness, float capacity, bool isLeft)> GetPoolEntriesForPoolKey(this Pawn pawn, string poolKey)
    {
        if (string.IsNullOrEmpty(poolKey)) return new List<(string key, float fullness, float capacity, bool isLeft)>();
        return AggregatePoolPair(pawn, e =>
            e.Key == poolKey || e.Key == poolKey + "_L" || e.Key == poolKey + "_R");
    }

    /// <summary>健康页悬停（身体部位）：匹配 baseKey_i_L/R（前缀 part.def.defName）。</summary>
    public static List<(string key, float fullness, float capacity, bool isLeft)> GetPoolEntriesForBreastPart(this Pawn pawn, BodyPartRecord part)
    {
        string partDefName = part?.def?.defName;
        if (string.IsNullOrEmpty(partDefName)) return new List<(string key, float fullness, float capacity, bool isLeft)>();
        string prefix = partDefName + "_";
        return AggregatePoolPair(pawn, e => e.Key != null && e.Key.StartsWith(prefix));
    }

    /// <summary>按谓词汇总左右乳满度/适应后容量，供 Hediff 与 BodyPart 悬停共用。</summary>
    private static List<(string key, float fullness, float capacity, bool isLeft)> AggregatePoolPair(
        Pawn pawn, System.Func<BreastPoolEntry, bool> match)
    {
        var list = new List<(string key, float fullness, float capacity, bool isLeft)>();
        var comp = pawn?.CompEquallyMilkable();
        if (comp == null || match == null) return list;
        var entries = pawn.GetBreastPoolEntries();
        if (entries.Count == 0) return list;
        float baseMax = 0f;
        for (int i = 0; i < entries.Count; i++)
            baseMax += entries[i].Capacity;
        float adaptMult = comp.GetAdaptationCapacityMultiplier(baseMax);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!match(e)) continue;
            list.Add((e.Key, comp.GetFullnessForKey(e.Key), e.Capacity * adaptMult, e.IsLeft));
        }
        return list;
    }

    /// <summary>获取“乳房/胸部”身体部位，用于将 hediff 挂在健康页的乳房行。优先 Breast，否则 Chest（RJW），否则 Torso。无合适部位时返回 null（hediff 将显示为全身）。</summary>
    public static BodyPartRecord GetBreastOrChestPart(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return null;
        var parts = pawn.health.hediffSet.GetNotMissingParts(BodyPartHeight.Undefined, BodyPartDepth.Undefined, null, null);
        BodyPartRecord breast = null, chest = null, torso = null;
        foreach (var p in parts)
        {
            if (p?.def?.defName == null) continue;
            var dn = p.def.defName;
            if (dn.IndexOf("Breast", System.StringComparison.OrdinalIgnoreCase) >= 0) { breast = p; break; }
            if (dn == "Chest") chest = p;
            if (dn == "Torso") torso = p;
        }
        return breast ?? chest ?? torso;
    }

    /// <summary>获取“生殖器”身体部位，用于将精液相关 hediff 挂在健康页的生殖器行。优先使用 RJW Genital_Helper.get_genitalsBPR，否则从身体中找 Genitals 或 Anus。无合适部位时返回 null。</summary>
    public static BodyPartRecord GetGenitalsPart(this Pawn pawn)
    {
        if (pawn == null) return null;
        try
        {
            var bpr = rjw.Genital_Helper.get_genitalsBPR(pawn);
            if (bpr != null) return bpr;
        }
        catch { }
        if (pawn.health?.hediffSet == null) return null;
        var parts = pawn.health.hediffSet.GetNotMissingParts(BodyPartHeight.Undefined, BodyPartDepth.Undefined, null, null);
        BodyPartRecord genitals = null, anus = null;
        foreach (var p in parts)
        {
            if (p?.def?.defName == null) continue;
            if (p.def.defName == "Genitals") genitals = p;
            if (p.def.defName == "Anus") anus = p;
        }
        return genitals ?? anus;
    }

    public static float DistanceTo(this Pawn pawn, Pawn other)
    {
        if (pawn.Map != other.Map || pawn.Map == null || other.Map == null) return float.MaxValue;
        return pawn.Position.DistanceTo(other.Position);
    }
    public static void Set(this CompProperties_Milkable comp, RaceMilkType value)
    {
        comp.milkDef = DefDatabase<ThingDef>.GetNamed(value.milkTypeDefName, true);
        comp.milkAmount = value.milkAmount;
        comp.milkIntervalDays = 1;
        comp.milkFemaleOnly = false;
    }
    public static CompEquallyMilkable CompEquallyMilkable(this ThingWithComps thing)
    {
        if (thing is not Pawn pawn) { return null; }
        CompEquallyMilkable comp = pawn.TryGetComp<CompEquallyMilkable>();
        if (comp == null)
        {
            // 构造期勿调 MilkDef/MilkAmount（可能早于 RJW 部件）；运行时由 ResourceDef/ResourceAmount 动态取
            comp = new CompEquallyMilkable
            {
                parent = pawn,
                props = pawn.def.GetCompProperties<CompProperties_Milkable>() ??
                    new CompProperties_Milkable()
                    {
                        milkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk") ?? ThingDefOf.MealSimple,
                        milkAmount = 1,
                        milkIntervalDays = 1,
                        milkFemaleOnly = false
                    }
            };
            pawn.AllComps.Add(comp);
        }
        return comp;
    }
    public static bool IsNormalAnimal(this Pawn pawn) => pawn.IsAnimal && !pawn.IsMutant;
    public static bool IsAdultFemaleAnimalOfColony(this Pawn pawn)
    {
        return pawn.Faction == Faction.OfPlayer
            && pawn.IsNormalAnimal()
            && !(pawn.LactatingHediff()?.Severity >= 1)
            && pawn.gender != Gender.Male
            && pawn.ageTracker.CurLifeStage?.reproductive == true;
    }
    #endregion
}
