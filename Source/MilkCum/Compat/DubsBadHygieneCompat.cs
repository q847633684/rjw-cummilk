using System;
using System.Collections.Generic;
using System.Linq;
using Cumpilation.Bukkake;
using Cumpilation.Cumflation;
using Cumpilation.Leaking;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

/// <summary>
/// 可选联动：Dubs Bad Hygiene。乳腺炎/炎症的「卫生」可读 DBH Hygiene Need，否则用房间清洁度。
/// 见 记忆库/兼容.md。
/// </summary>
public static partial class DubsBadHygieneCompat
{
    public enum HygieneDataSource
    {
        /// <summary>未装 DBH，或玩家关掉联动。</summary>
        RoomCleanliness,
        /// <summary>使用 DBH Hygiene 条。</summary>
        DbhNeed,
        /// <summary>勾选了 DBH 联动，但 NeedDef/小人 Need 不可用，已回退房间。</summary>
        RoomFallbackFromDbh
    }

    private static NeedDef _cachedHygieneNeedDef;
    private static NeedDef _cachedThirstNeedDef;
    private static NeedDef _cachedBladderNeedDef;
    private static bool _cachedResolved;
    private static bool _warnedMissingNeed;
    private static bool _warnedMissingPawnNeed;
    private static bool? _cachedModPresent;

    private static readonly Dictionary<int, float> _lastBladderPct = new();
    private static readonly Dictionary<int, float> _lastHygienePct = new();
    private static readonly Dictionary<int, int> _lastHygienePenaltyTick = new();

    internal static void ClearTransientCaches()
    {
        _lastBladderPct.Clear();
        _lastHygienePct.Clear();
        _lastHygienePenaltyTick.Clear();
    }

    internal static void PruneTransientCaches(int now)
    {
        EmTransientCache.PruneByLastTick(_lastHygienePenaltyTick, now, 10000);
    }

    /// <summary>是否检测到已启用的 DBH（全版或 Lite）。须用 IsActive，勿用 GetModWithIdentifier（已安装未启用也会非 null）。结果缓存（运行期 Mod 列表不变）。</summary>
    public static bool IsDubsBadHygieneModPresent()
    {
        if (_cachedModPresent.HasValue)
            return _cachedModPresent.Value;
        bool present =
            ModsConfig.IsActive("Dubwise.DubsBadHygiene")
            || ModsConfig.IsActive("Dubwise.DubsBadHygiene.Lite")
            || ModsConfig.IsActive("dubwise.dubsbadhygiene")
            || ModLister.AllInstalledMods.Any(m =>
                m.Active && m.PackageIdPlayerFacing != null
                && m.PackageIdPlayerFacing.IndexOf("dubs", System.StringComparison.OrdinalIgnoreCase) >= 0
                && m.PackageIdPlayerFacing.IndexOf("hygiene", System.StringComparison.OrdinalIgnoreCase) >= 0);
        _cachedModPresent = present;
        return present;
    }

    /// <summary>DBH 是否已加载（模组在列表或已解析到 Hygiene NeedDef）。用于是否显示设置项。</summary>
    public static bool IsDubsBadHygieneActive()
    {
        EnsureResolved();
        return _cachedHygieneNeedDef != null || IsDubsBadHygieneModPresent();
    }

    /// <summary>是否真正能用 Hygiene Need（设置可诚实标「DBH 条」）。</summary>
    public static bool HasHygieneNeedDef
    {
        get
        {
            EnsureResolved();
            return _cachedHygieneNeedDef != null;
        }
    }

    /// <summary>当前设置下实际采用的卫生数据源（不依赖具体 pawn）。</summary>
    public static HygieneDataSource GetConfiguredDataSource()
    {
        EnsureResolved();
        if (!IsDubsBadHygieneModPresent() || !MilkCumSettings.useDubsBadHygieneForMastitis)
            return HygieneDataSource.RoomCleanliness;
        if (_cachedHygieneNeedDef == null)
            return HygieneDataSource.RoomFallbackFromDbh;
        return HygieneDataSource.DbhNeed;
    }

    /// <summary>设置页短文案：当前生效数据源。</summary>
    public static string GetDataSourceStatusLabel()
    {
        return GetConfiguredDataSource() switch
        {
            HygieneDataSource.DbhNeed => "MilkCum.DbhSource_Need".Translate(),
            HygieneDataSource.RoomFallbackFromDbh => "MilkCum.DbhSource_FallbackRoom".Translate(),
            _ => "MilkCum.DbhSource_Room".Translate()
        };
    }

    /// <summary>
    /// 卫生风险 0~1（1=最易诱发乳腺炎）。
    /// DBH 路径：1 − Hygiene%；Need 取不到则回退房间清洁度（不再填 0.5）。
    /// 房间路径：仅清洁度 &lt; 0 时取 −Cleanliness。
    /// </summary>
    public static float GetHygieneRiskFactorForMastitis(Pawn pawn)
    {
        if (pawn?.needs == null) return 0f;
        EnsureResolved();

        if (MilkCumSettings.useDubsBadHygieneForMastitis
            && IsDubsBadHygieneModPresent()
            && _cachedHygieneNeedDef != null)
        {
            Need need = pawn.needs.TryGetNeed(_cachedHygieneNeedDef);
            if (need != null)
            {
                float risk = 1f - need.CurLevelPercentage;
                if (MilkCumSettings.enableHotSpringHygieneBonus && risk > 0f)
                {
                    Room room = pawn.GetRoom();
                    if (room != null && RoomHasHotSpring(room))
                        risk *= 0.5f;
                }
                return risk;
            }
            if (!_warnedMissingPawnNeed)
            {
                _warnedMissingPawnNeed = true;
                Log.Warning("[MilkCum] DBH Hygiene NeedDef exists but this pawn has no Hygiene need; mastitis hygiene fell back to room cleanliness.");
            }
        }
        else if (MilkCumSettings.useDubsBadHygieneForMastitis
                 && IsDubsBadHygieneModPresent()
                 && _cachedHygieneNeedDef == null
                 && !_warnedMissingNeed)
        {
            _warnedMissingNeed = true;
            Log.Warning("[MilkCum] Dubs Bad Hygiene is active but Hygiene NeedDef was not found; mastitis hygiene uses room cleanliness.");
        }

        return GetRoomCleanlinessRisk(pawn);
    }

    static float GetRoomCleanlinessRisk(Pawn pawn)
    {
        Room room = pawn.GetRoom();
        if (room == null) return 0f;
        RoomStatDef cleanlinessDef = DefDatabase<RoomStatDef>.GetNamedSilentFail("Cleanliness");
        if (cleanlinessDef == null) return 0f;
        float cleanliness = room.GetStat(cleanlinessDef);
        float risk = cleanliness >= 0f ? 0f : Mathf.Clamp01(-cleanliness);
        // DBH 温泉兼容：房间内有温泉建筑时降低卫生风险
        if (MilkCumSettings.enableHotSpringHygieneBonus && risk > 0f && RoomHasHotSpring(room))
            risk *= 0.5f;
        return risk;
    }

    static void EnsureResolved()
    {
        if (_cachedResolved) return;
        _cachedResolved = true;
        _cachedHygieneNeedDef = DefDatabase<NeedDef>.GetNamedSilentFail("Hygiene")
            ?? DefDatabase<NeedDef>.GetNamedSilentFail("DBH_Hygiene");
        if (_cachedHygieneNeedDef == null && IsDubsBadHygieneModPresent())
        {
            _cachedHygieneNeedDef = DefDatabase<NeedDef>.AllDefs.FirstOrDefault(d =>
                d.defName != null && d.defName.IndexOf("Hygiene", StringComparison.OrdinalIgnoreCase) >= 0);
        }
        _cachedThirstNeedDef = DefDatabase<NeedDef>.GetNamedSilentFail("DBHThirst")
            ?? DefDatabase<NeedDef>.GetNamedSilentFail("Thirst");
        _cachedBladderNeedDef = DefDatabase<NeedDef>.GetNamedSilentFail("Bladder")
            ?? DefDatabase<NeedDef>.GetNamedSilentFail("DBHBladder");
    }

    // ─── 模块 A：口渴 / 膀胱联动 ──────────────────────────────────────────────

    public static float GetBladderNeed01(Pawn pawn)
    {
        if (pawn?.needs == null) return 0f;
        EnsureResolved();
        if (_cachedBladderNeedDef == null) return 0f;
        Need bladder = pawn.needs.TryGetNeed(_cachedBladderNeedDef);
        // DBH 膀胱：1 = 排空，0 = 憋满。自主导尿管按憋胀程度判断。
        return bladder != null ? 1f - bladder.CurLevelPercentage : 0f;
    }

    /// <summary>产奶耗水：按本次产奶量微幅扣减 DBH Thirst，单次封顶防秒渴。</summary>
    public static void ConsumeThirstForMilkProduction(Pawn pawn, float milkUnits)
    {
        if (!MilkCumSettings.enableDbhThirstBladder || pawn?.needs == null || milkUnits <= 0f) return;
        EnsureResolved();
        if (_cachedThirstNeedDef == null) return;
        Need thirst = pawn.needs.TryGetNeed(_cachedThirstNeedDef);
        if (thirst == null) return;
        // 1 池单位 ≈ 0.85 营养：产 1 瓶约扣 18% 口渴，单次封顶 6%
        float delta = Mathf.Min(0.06f, milkUnits * 0.18f);
        thirst.CurLevelPercentage = Mathf.Clamp01(thirst.CurLevelPercentage - delta);
    }

    /// <summary>回缩吸收返还口渴：与产奶扣水对称，units 已乘回缩效率。</summary>
    public static void RestoreThirstForReabsorb(Pawn pawn, float milkUnits)
    {
        if (!MilkCumSettings.enableDbhThirstBladder || pawn?.needs == null || milkUnits <= 0f) return;
        EnsureResolved();
        if (_cachedThirstNeedDef == null) return;
        Need thirst = pawn.needs.TryGetNeed(_cachedThirstNeedDef);
        if (thirst == null) return;
        float delta = Mathf.Min(0.06f, milkUnits * 0.18f);
        thirst.CurLevelPercentage = Mathf.Clamp01(thirst.CurLevelPercentage + delta);
    }

    /// <summary>双池玩法 1：前奶高水分额外解渴恢复（默认 +0.35 倍率对应小幅额外补水）。</summary>
    public static void RestoreThirstForForemilk(Pawn pawn, float bonusFrac = 0.35f)
    {
        if (!MilkCumSettings.enableDbhThirstBladder || pawn?.needs == null || bonusFrac <= 0f) return;
        EnsureResolved();
        if (_cachedThirstNeedDef == null) return;
        Need thirst = pawn.needs.TryGetNeed(_cachedThirstNeedDef);
        if (thirst == null) return;
        thirst.CurLevelPercentage = Mathf.Clamp01(thirst.CurLevelPercentage + 0.08f * bonusFrac);
    }

    /// <summary>Batch 4A：DBH 尿意与唯一 MilkCum_Bladder 对齐（1 尿意 = 10 mL）。</summary>
    public static float BladderUrgeToMl(float urgeAmount)
        => Mathf.Max(0f, urgeAmount) * MilkCum.Milk.Data.AnatomyRoutingMath.DbhUrgeToMl;

    /// <summary>缺水限速：Thirst &lt; 20% 时泌乳流速 ×0.75。</summary>
    public static float GetThirstFlowMultiplier(Pawn pawn)
    {
        if (!MilkCumSettings.enableDbhThirstBladder || pawn?.needs == null) return 1f;
        EnsureResolved();
        if (_cachedThirstNeedDef == null) return 1f;
        Need thirst = pawn.needs.TryGetNeed(_cachedThirstNeedDef);
        if (thirst == null) return 1f;
        return thirst.CurLevelPercentage < 0.20f ? 0.75f : 1f;
    }

    /// <summary>饮奶 / 乳制品补水：液态奶 +0.30，加工乳制品 +0.15。</summary>
    public static void RestoreThirstFromMilkIngest(Pawn pawn, Thing product)
    {
        if (!MilkCumSettings.enableDbhThirstBladder || pawn?.needs == null || product?.def?.defName == null) return;
        EnsureResolved();
        if (_cachedThirstNeedDef == null) return;
        Need thirst = pawn.needs.TryGetNeed(_cachedThirstNeedDef);
        if (thirst == null) return;

        string n = product.def.defName;
        float restore = 0f;
        if (n == "Milk" || n == "MilkCum_HumanMilk" || n == "MilkCum_PhytokinSapMilk" || n == "MilkCum_FungoidSporeMilk"
            || n.IndexOf("Milk", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            restore = (n.IndexOf("Yogurt", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Cheese", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Mash", StringComparison.OrdinalIgnoreCase) >= 0)
                ? 0.15f : 0.30f;
        }
        if (restore > 0f)
            thirst.CurLevelPercentage = Mathf.Clamp01(thirst.CurLevelPercentage + restore);
    }

    // ─── 模块 B：温泉深度联动 ────────────────────────────────────────────────

    // ─── 模块 C：卫生双向反馈 + RareTick 统一调度 ────────────────────────────

    /// <summary>溢奶/漏精/踩污物时带冷却微幅扣减 Hygiene Need。</summary>
    public static void ApplyFluidHygienePenalty(Pawn pawn, float amount)
    {
        if (!MilkCumSettings.enableDbhHygieneFeedback || pawn?.needs == null || amount <= 0f) return;
        EnsureResolved();
        if (_cachedHygieneNeedDef == null) return;
        int now = Find.TickManager?.TicksGame ?? 0;
        if (_lastHygienePenaltyTick.TryGetValue(pawn.thingIDNumber, out int last) && now >= last && now - last < 1000)
            return;
        Need hygiene = pawn.needs.TryGetNeed(_cachedHygieneNeedDef);
        if (hygiene == null) return;
        _lastHygienePenaltyTick[pawn.thingIDNumber] = now;
        hygiene.CurLevelPercentage = Mathf.Clamp01(hygiene.CurLevelPercentage - amount);
    }

    /// <summary>
    /// 在 CompMilkCumMilkable.CompTickRare 中调用：
    /// 1) 膀胱大幅回升（刚用过马桶）→ 顺带排出部分 Cumflation / Stuffing；
    /// 2) 卫生大幅回升（刚淋浴/泡澡）→ 顺带卸可见溅层（与 DUR/脚边渍同批）；联动开启时轻微减炎；
    /// 3) 站在人奶污物格上 → 微幅扣卫生；
    /// 4) 泡温泉 → 加速减炎、极度胀奶/充盈低概率漏液。
    /// </summary>
    public static void OnPawnRareTick(Pawn pawn, CompMilkCumMilkable milkComp)
    {
        if (pawn == null || !pawn.Spawned || pawn.needs == null || !IsDubsBadHygieneModPresent()) return;
        EnsureResolved();
        int id = pawn.thingIDNumber;

        // 1) 如厕顺带泄精（Bladder 突升 >= +0.25）
        if (MilkCumSettings.enableDbhThirstBladder && _cachedBladderNeedDef != null)
        {
            Need bladder = pawn.needs.TryGetNeed(_cachedBladderNeedDef);
            if (bladder != null)
            {
                float cur = bladder.CurLevelPercentage;
                if (_lastBladderPct.TryGetValue(id, out float prev) && cur - prev >= 0.25f)
                    TryPassiveToiletDeflate(pawn);
                _lastBladderPct[id] = cur;
            }
        }

        // 2) 淋浴/泡澡：卸掉可见溅层 + DUR 表层 + 脚边渍（Hygiene 突升 >= +0.18）；联动开启时再轻微减炎
        if (_cachedHygieneNeedDef != null)
        {
            Need hygiene = pawn.needs.TryGetNeed(_cachedHygieneNeedDef);
            if (hygiene != null)
            {
                float cur = hygiene.CurLevelPercentage;
                if (_lastHygienePct.TryGetValue(id, out float prev) && cur - prev >= 0.18f)
                {
                    BukkakeSurfaceDryHelper.TryAdultFullBodyWashVisibleFluids(pawn);
                    if (MilkCumSettings.enableDbhHygieneFeedback)
                        EaseMastitisSlightly(pawn, 0.01f);
                }
                _lastHygienePct[id] = cur;
            }
        }

        if (MilkCumSettings.enableDbhHygieneFeedback && _cachedHygieneNeedDef != null)
        {
            // 3) 踩在人奶污物格上扣卫生
            if (pawn.Map != null && MilkCumDefOf.MilkCum_HumanMilkFilth != null)
            {
                List<Thing> things = pawn.Position.GetThingList(pawn.Map);
                for (int i = 0; i < things.Count; i++)
                {
                    if (things[i]?.def == MilkCumDefOf.MilkCum_HumanMilkFilth)
                    {
                        ApplyFluidHygienePenalty(pawn, 0.015f);
                        break;
                    }
                }
            }
        }

        // 4) 泡温泉理疗 & 低概率漏液（统一权限三模块）
        if (MilkCumSettings.enableDbhHotSpringDeep && IsPawnInHotSpring(pawn))
        {
            EaseMastitisSlightly(pawn, 0.015f);
            if (milkComp != null && milkComp.Fullness >= milkComp.maxFullness * 0.90f
                && !MilkCum.Milk.Permissions.BodyPortResolver.HasBreastAccessGate(pawn) && Rand.Chance(0.02f))
            {
                if (MilkCumDefOf.MilkCum_HumanMilkFilth != null)
                    FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, MilkCumDefOf.MilkCum_HumanMilkFilth);
            }
            Hediff cumf = pawn.health?.hediffSet?.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Cumflation);
            if (cumf != null && cumf.Severity >= 0.85f
                && !MilkCum.Milk.Permissions.BodyPortResolver.HasGenitalAccessGate(pawn) && Rand.Chance(0.02f))
            {
                ThingDef cumFilth = DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Cum")
                    ?? DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Semen");
                if (cumFilth != null)
                    FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, cumFilth);
            }
        }
    }

    static void TryPassiveToiletDeflate(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        if (pawn.TryGetComp(out Comp_SealCum sealComp) && !sealComp.CanStartDeflateJob()) return;
        if (!MilkCum.Milk.Permissions.AccessPolicy.CanUsePort(pawn, pawn, MilkCum.Milk.Data.UnifiedBodyPort.Vagina, out _)) return;

        Hediff cumf = pawn.health.hediffSet.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Cumflation);
        if (cumf != null && cumf.Severity > 0.1f)
        {
            Cumpilation.Cumflation.CumflationUtility.DrainCumflation(pawn, cumf, 0.25f);
        }
        Hediff stuff = StuffingUtility.GetAllSharedSeverityHediffsInPawn(pawn)
            .FirstOrDefault(h => h != null && h.Severity > 0.1f);
        if (stuff != null)
        {
            stuff.Severity = Mathf.Max(0f, stuff.Severity - 0.25f);
            if (stuff.Severity <= 0.001f) pawn.health.RemoveHediff(stuff);
        }
    }

    static void EaseMastitisSlightly(Pawn pawn, float delta)
    {
        if (pawn?.health?.hediffSet == null || MilkCumDefOf.MilkCum_Mastitis == null) return;
        var hediffs = pawn.health.hediffSet.hediffs;
        for (int i = hediffs.Count - 1; i >= 0; i--)
        {
            Hediff mastitis = hediffs[i];
            if (mastitis.def != MilkCumDefOf.MilkCum_Mastitis) continue;
            if (mastitis.Severity <= 0f || mastitis.Severity >= 0.7f) continue;
            mastitis.Severity = Mathf.Max(0f, mastitis.Severity - delta);
            if (mastitis.Severity <= 0.001f) pawn.health.RemoveHediff(mastitis);
        }
        pawn.CompMilkCumMilkable()?.PruneMastitisInflamedSides();
    }

    // ─── 模块 D：污水管网排污反射软桥 ────────────────────────────────────────


    /// <summary>DBH 膀胱未空才允许导尿管产原生尿。无 DBH 返回 false。</summary>
    public static bool HasDrainableUrine(Pawn pawn)
    {
        if (pawn?.needs == null || !IsDubsBadHygieneActive()) return false;
        EnsureResolved();
        if (_cachedBladderNeedDef == null) return false;
        Need bladder = pawn.needs.TryGetNeed(_cachedBladderNeedDef);
        // DBH 如厕后膀胱回升，低值表示还有尿。
        return bladder != null && bladder.CurLevelPercentage < 0.99f;
    }

    /// <summary>低挂引流时减轻 DBH 膀胱压力；无 DBH 时 no-op。</summary>
    public static void TryRelieveBladder(Pawn pawn, float amount01)
    {
        if (pawn == null || amount01 <= 0f) return;
        if (!IsDubsBadHygieneActive()) return;
        try
        {
            Need need = null;
            if (pawn.needs?.AllNeeds != null)
            {
                for (int i = 0; i < pawn.needs.AllNeeds.Count; i++)
                {
                    Need n = pawn.needs.AllNeeds[i];
                    if (n?.def == null) continue;
                    string dn = n.def.defName ?? "";
                    if (dn == "Bladder" || dn == "DBHBladder" || dn.IndexOf("Bladder", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        need = n;
                        break;
                    }
                }
            }
            if (need == null) return;
            need.CurLevel = System.Math.Min(need.MaxLevel, need.CurLevel + amount01 * need.MaxLevel);
        }
        catch { /* DBH API drift */ }
    }

    /// <summary>高挂灌尿时增加膀胱压力。</summary>
    public static void TryAddBladderPressure(Pawn pawn, float amount01)
    {
        if (pawn == null || amount01 <= 0f) return;
        if (!IsDubsBadHygieneActive()) return;
        try
        {
            Need need = null;
            if (pawn.needs?.AllNeeds != null)
            {
                for (int i = 0; i < pawn.needs.AllNeeds.Count; i++)
                {
                    Need n = pawn.needs.AllNeeds[i];
                    if (n?.def == null) continue;
                    string dn = n.def.defName ?? "";
                    if (dn == "Bladder" || dn == "DBHBladder" || dn.IndexOf("Bladder", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        need = n;
                        break;
                    }
                }
            }
            if (need == null) return;
            need.CurLevel = System.Math.Max(0f, need.CurLevel - amount01 * need.MaxLevel);
        }
        catch { /* DBH API drift */ }
    }

}
