using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
public static class DubsBadHygieneCompat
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

    private static Type _cachedCompPipeType;
    private static PropertyInfo _cachedPipeNetProp;
    private static FieldInfo _cachedPipeNetField;
    private static MethodInfo _cachedPushSewageMethod;
    private static bool _sewageReflectionResolved;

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

    static bool RoomHasHotSpring(Room room)
    {
        if (room?.ContainedAndAdjacentThings == null) return false;
        foreach (Thing t in room.ContainedAndAdjacentThings)
        {
            string n = t?.def?.defName;
            if (n == null) continue;
            if (n.IndexOf("HotSpring", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Hotspring", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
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

    /// <summary>小人是否正处于温泉房内并正在泡温泉（或站在温泉格上）。先 O(1) 判 Job 与脚下格，再查房间。</summary>
    public static bool IsPawnInHotSpring(Pawn pawn)
    {
        if (!MilkCumSettings.enableDbhHotSpringDeep || pawn == null || !pawn.Spawned) return false;
        bool likelySoaking = false;
        string jobName = pawn.CurJobDef?.defName;
        if (jobName != null && (jobName.IndexOf("HotSpring", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Bath", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Soak", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            likelySoaking = true;
        }
        else if (pawn.Map != null)
        {
            List<Thing> things = pawn.Position.GetThingList(pawn.Map);
            for (int i = 0; i < things.Count; i++)
            {
                string dn = things[i]?.def?.defName;
                if (dn != null && dn.IndexOf("HotSpring", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    likelySoaking = true;
                    break;
                }
            }
        }
        if (!likelySoaking) return false;
        Room room = pawn.GetRoom();
        return room != null && RoomHasHotSpring(room);
    }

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
    /// 2) 卫生大幅回升（刚淋浴/泡澡）→ 顺带清除 Bukkake 并轻微减炎；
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

        // 2) 淋浴/泡澡清 Bukkake 并减炎（Hygiene 突升 >= +0.18）
        if (MilkCumSettings.enableDbhHygieneFeedback && _cachedHygieneNeedDef != null)
        {
            Need hygiene = pawn.needs.TryGetNeed(_cachedHygieneNeedDef);
            if (hygiene != null)
            {
                float cur = hygiene.CurLevelPercentage;
                if (_lastHygienePct.TryGetValue(id, out float prev) && cur - prev >= 0.18f)
                    TryWashBukkakeAndEaseMastitis(pawn);
                _lastHygienePct[id] = cur;
            }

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

        // 4) 泡温泉理疗 & 低概率漏液（胸部溢奶判 BreastAccess，下体充盈判 GenitalAccess）
        if (MilkCumSettings.enableDbhHotSpringDeep && IsPawnInHotSpring(pawn))
        {
            EaseMastitisSlightly(pawn, 0.015f);
            if (milkComp != null && milkComp.Fullness >= milkComp.maxFullness * 0.90f
                && !BreastAccess.WearerHasAccessGate(pawn) && Rand.Chance(0.02f))
            {
                if (MilkCumDefOf.MilkCum_HumanMilkFilth != null)
                    FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, MilkCumDefOf.MilkCum_HumanMilkFilth);
            }
            Hediff cumf = pawn.health?.hediffSet?.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Cumflation);
            if (cumf != null && cumf.Severity >= 0.85f
                && !GenitalAccess.WearerHasAccessGate(pawn) && Rand.Chance(0.02f))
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
        if (GenitalAccess.ShouldFail(pawn, pawn)) return;

        Hediff cumf = pawn.health.hediffSet.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Cumflation);
        if (cumf != null && cumf.Severity > 0.1f)
        {
            cumf.Severity = Mathf.Max(0f, cumf.Severity - 0.25f);
            if (cumf.Severity <= 0.001f) pawn.health.RemoveHediff(cumf);
        }
        Hediff stuff = StuffingUtility.GetAllSharedSeverityHediffsInPawn(pawn)
            .FirstOrDefault(h => h != null && h.Severity > 0.1f);
        if (stuff != null)
        {
            stuff.Severity = Mathf.Max(0f, stuff.Severity - 0.25f);
            if (stuff.Severity <= 0.001f) pawn.health.RemoveHediff(stuff);
        }
    }

    static void TryWashBukkakeAndEaseMastitis(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        List<Hediff> splashes = pawn.health.hediffSet.hediffs
            .Where(h => BukkakeUtility.IsSplashHediff(h))
            .ToList();
        for (int i = 0; i < splashes.Count; i++)
            pawn.health.RemoveHediff(splashes[i]);
        EaseMastitisSlightly(pawn, 0.01f);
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

    /// <summary>向接入 DBH 管网的马桶/淋浴/水槽推送等量污水（Sewage）；缓存反射签名，缺签名时 WarningOnce。</summary>
    public static void TryPushSewageToBuilding(Building building, float sewageAmount)
    {
        if (!MilkCumSettings.enableDbhSewagePush || building?.AllComps == null || sewageAmount <= 0f || !IsDubsBadHygieneModPresent())
            return;
        try
        {
            ThingComp pipeComp = null;
            for (int i = 0; i < building.AllComps.Count; i++)
            {
                ThingComp comp = building.AllComps[i];
                if (comp == null) continue;
                if (_cachedCompPipeType != null)
                {
                    if (_cachedCompPipeType.IsInstanceOfType(comp)) { pipeComp = comp; break; }
                }
                else if (comp.GetType().Name.IndexOf("CompPipe", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    pipeComp = comp;
                    break;
                }
            }
            if (pipeComp == null) return;

            if (!_sewageReflectionResolved)
            {
                _sewageReflectionResolved = true;
                _cachedCompPipeType = pipeComp.GetType();
                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                _cachedPipeNetProp = _cachedCompPipeType.GetProperty("pipeNet", flags);
                _cachedPipeNetField = _cachedPipeNetProp == null ? _cachedCompPipeType.GetField("pipeNet", flags) : null;
                Type netType = _cachedPipeNetProp?.PropertyType ?? _cachedPipeNetField?.FieldType;
                if (netType != null)
                {
                    MethodInfo m = netType.GetMethod("PushSewage", flags);
                    if (m != null)
                    {
                        ParameterInfo[] ps = m.GetParameters();
                        if (ps.Length == 1 && ps[0].ParameterType == typeof(float))
                            _cachedPushSewageMethod = m;
                    }
                }
                if (_cachedPushSewageMethod == null)
                    Log.WarningOnce("[MilkCum] Found DBH CompPipe but no matching pipeNet.PushSewage(float); sewage push skipped.", 78431201);
            }

            if (_cachedPushSewageMethod == null) return;
            object pipeNet = _cachedPipeNetProp != null ? _cachedPipeNetProp.GetValue(pipeComp) : _cachedPipeNetField?.GetValue(pipeComp);
            if (pipeNet == null) return;
            _cachedPushSewageMethod.Invoke(pipeNet, new object[] { sewageAmount });
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] DBH sewage push failed (skipped safely): {ex.Message}", 78431202);
        }
    }
}
