using System.Collections.Generic;
using System.Linq;
using Cumpilation.Bukkake;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public partial class Comp_BodyFluidMilkable : CompMilkable
{
    static readonly List<string> DrainQualityKeysScratch = new(1);

    protected Pawn Pawn => parent as Pawn;
    /// <summary>
    /// 普通动物分轨：非人形、非 Anomaly 实体，且当前未挂 Lactating（未手动催乳/未开雌性动物常开泌乳）时，
    /// 走原版 CompMilkable 逻辑（保留各自 milkIntervalDays / CurLifeStage.milkable / milkFemaleOnly / 拦 Shambler）。
    /// </summary>
    public bool UseVanillaAnimalTrack
        => Pawn != null
           && !Pawn.RaceProps.Humanlike
           && !Pawn.IsEntity
           && !Pawn.IsLactating();
    /// <summary>普通动物保留各自 milkIntervalDays 并透传 VRE 畜牧间隔偏移；双池模式固定 1（不依赖此值）。</summary>
    protected override int GatherResourcesIntervalDays
    {
        get
        {
            if (!UseVanillaAnimalTrack) return 1;
            int baseDays = (props as CompProperties_Milkable)?.milkIntervalDays ?? 1;
            float offset = VanillaRanchingCompat.GetMilkIntervalOffset(Pawn);
            return Mathf.Max(1, Mathf.RoundToInt(baseDays + offset));
        }
    }
    protected override int ResourceAmount
    {
        get
        {
            if (Pawn == null) return 0;
            float amt = Pawn.MilkAmount();
            if (!UseVanillaAnimalTrack) return (int)amt;
            float factor = VanillaRanchingCompat.GetMilkYieldFactor(Pawn);
            if (Mathf.Approximately(factor, 1f)) return (int)amt;
            return Mathf.Max(0, Mathf.RoundToInt(amt * Mathf.Max(0f, factor)));
        }
    }
    protected override ThingDef ResourceDef => Pawn?.MilkDef();
    protected virtual float fResourceAmount => Pawn != null ? Pawn.MilkAmount() : 0f;
    public float breastfedAmount = 0f;
    public float maxFullness = 1f;
    /// <summary>挤奶产瓶小数累计（小乳排空 / yieldFactor 折损）；Floor 后余数入档。</summary>
    float gatherCarryover;
    /// <summary>泌乳期胃容量扩容缓存（= maxFullness×PerPoolUnit，不含撑大 1.2×）。</summary>
    float cachedLactationFoodMaxBonus;
    /// <summary>泌乳中返回胃容量扩容营养（不要求殖民地 Active，商队仍生效）；非泌乳为 0。</summary>
    public float LactationFoodMaxBonus =>
        Pawn != null && Pawn.IsLactating() ? cachedLactationFoodMaxBonus : 0f;

    /// <summary>水池模型：左乳水位（0～左乳容量），与右乳合计 0～maxFullness；总容量 = 左+右（正常人 1+1=2）。由 SyncLeftRightFromBreastFullness 从 breastFullness 汇总。</summary>
    private float leftFullness;
    /// <summary>水池模型：右乳水位（0～右乳基础容量），与左乳合计 0～maxFullness。</summary>
    private float rightFullness;
    /// <summary>按单乳 key（B_&lt;parentBreastLoadID&gt;_L/R）的水位；唯一奶量细账，left/right 由汇总同步。</summary>
    private Dictionary<string, float> breastFullness = new Dictionary<string, float>();
    /// <summary>单侧 4 项可选覆盖（大小/奶种/胸型/倍率），留空或负值时实时读父级 RJW 乳房 Hediff。</summary>
    private Dictionary<string, BreastSideOverride> sideOverrides = new Dictionary<string, BreastSideOverride>();

    public BreastSideOverride GetSideOverride(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey) || sideOverrides == null) return null;
        return sideOverrides.TryGetValue(sideKey, out BreastSideOverride ov) ? ov : null;
    }

    public void SetSideOverride(string sideKey, BreastSideOverride ov)
    {
        if (string.IsNullOrEmpty(sideKey)) return;
        if (ov == null || ov.IsEmpty)
        {
            sideOverrides?.Remove(sideKey);
            return;
        }
        sideOverrides ??= new Dictionary<string, BreastSideOverride>();
        sideOverrides[sideKey] = ov;
    }

    public void ClearSideOverride(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey)) return;
        sideOverrides?.Remove(sideKey);
    }

    /// <summary>按侧解析实际出奶 ThingDef（单侧覆写 → RJW 原生特殊体液/异种移植原主奶种 → 组件默认）。</summary>
    public ThingDef ResolveMilkDefForSide(string sideKey)
    {
        BreastSideOverride ov = GetSideOverride(sideKey);
        if (!string.IsNullOrEmpty(ov?.milkDefNameOverride))
        {
            ThingDef ovDef = DefDatabase<ThingDef>.GetNamedSilentFail(ov.milkDefNameOverride);
            if (ovDef != null) return ovDef;
        }
        if (Pawn != null && !string.IsNullOrEmpty(sideKey))
        {
            ThingDef rjwDef = BreastPoolExtensions.ResolveRjwDefaultMilkDef(Pawn, Pawn.FindBreastHediffBySideKey(sideKey));
            if (rjwDef != null) return rjwDef;
        }
        return ResourceDef;
    }

    /// <summary>当前总奶量（0~maxFullness），双池时 = leftFullness + rightFullness；普通动物轨返回基类 Fullness。</summary>
    public new float Fullness => UseVanillaAnimalTrack ? base.Fullness : (leftFullness + rightFullness);
    public float LeftFullness => leftFullness;
    public float RightFullness => rightFullness;
    private MilkSettings milkSettings = null;
    public MilkSettings MilkSettings
    {
        get
        {
            if (milkSettings == null)
                EnsureMilkSettings();
            return milkSettings;
        }
    }

    /// <summary>保证逐人权限对象存在（派系来宾等 GetDefaultMilkSetting 可能为 null 时仍用默认全开）。</summary>
    public void EnsureMilkSettings()
    {
        if (milkSettings != null) return;
        if (parent is Pawn pawn)
            milkSettings = pawn.GetDefaultMilkSetting() ?? new MilkSettings();
        else
            milkSettings = new MilkSettings();
    }
    /// <summary>谁可吸奶（嘴）。首次女性预填子女+配偶；之后空=禁止他人吸。</summary>
    internal List<Pawn> allowedSucklers = new();
    /// <summary>谁可徒手挤奶。</summary>
    internal List<Pawn> allowedHandMilkers = new();
    /// <summary>谁可用挤奶台挤奶。</summary>
    internal List<Pawn> allowedMachineMilkers = new();
    /// <summary>谁可吃奶/精液制品。空=仅自己。见 7.4。</summary>
    internal List<Pawn> allowedConsumers = new();
    internal List<Pawn> allowedCumConsumers = new();
    /// <summary>是否已做过吸奶名单默认预填；为 true 后空名单不再回填。</summary>
    private bool sucklersDefaultsApplied;
    private int updateTick = 0;
    private bool cachedActive = false;
    /// <summary>溢奶湿衣：左/右胸前洇湿 0~1，排空或换垫后衰减。</summary>
    public float ShirtWetLeft;
    public float ShirtWetRight;
    /// <summary>满池溢出：累计溢出量，达到阈值时生成地面污物（不扣水位）。</summary>
    private float overflowAccumulator = 0f;
    /// <summary>关泵/密封罩内暂存（满后丢弃不外泄，叠胀痛）。</summary>
    private float breastContainmentBuffer;
    /// <summary>本 tick 溢奶湿衣分侧漏量（进水池累计后、垫截留前）；供 OnOverflow 分侧洇湿。</summary>
    internal float lastTickOverflowLeakLeft;
    internal float lastTickOverflowLeakRight;
    /// <summary>走路溢奶：上一格污物采样格，换格且仍溢奶时滴渍。</summary>
    internal IntVec3 lastOverflowWalkCell = IntVec3.Invalid;
    /// <summary>潮吹液覆层走路挂渍：换格留污物；洗浴/清洗身体清零。</summary>
    internal IntVec3 lastGirlCumCoatWalkCell = IntVec3.Invalid;
    internal float girlCumCoatTrail01;
    /// <summary>任意途径排奶时刻（工单/泵/亲喂），专供「长时间未挤奶」心情。</summary>
    private int lastGatheredTick = -1;
    /// <summary>仅工单挤奶时刻，专供大池残量可挤时间窗。</summary>
    private int lastWorkGatherTick = -1;
    /// <summary>规格：连续满池（Fullness≥95% maxFullness）的 tick 数，用于乳腺炎/堵塞触发。</summary>
    private int ticksFullPool;
    /// <summary>按侧连续满池 tick（避免健康侧替淤积侧清零）。</summary>
    private Dictionary<string, int> ticksFullPoolBySide = new Dictionary<string, int>();
    /// <summary>按侧湿衣 0~1（多对乳房下按侧累加，ShirtWetLeft/Right 由最大值汇总）。</summary>
    private Dictionary<string, float> shirtWetBySide = new Dictionary<string, float>();
    /// <summary>按侧任意途径排奶时刻。</summary>
    private Dictionary<string, int> lastGatheredTickBySide = new Dictionary<string, int>();
    /// <summary>按侧工单挤奶时刻。</summary>
    private Dictionary<string, int> lastWorkGatherTickBySide = new Dictionary<string, int>();
    /// <summary>本 tick 按侧溢奶漏量（瞬态，不入档）。</summary>
    internal Dictionary<string, float> lastTickOverflowLeakBySide = new Dictionary<string, float>();

    public int GetTicksFullPoolForSide(string key)
        => !string.IsNullOrEmpty(key) && ticksFullPoolBySide != null && ticksFullPoolBySide.TryGetValue(key, out int v) ? v : 0;

    public float GetShirtWetForSide(string key)
        => !string.IsNullOrEmpty(key) && shirtWetBySide != null && shirtWetBySide.TryGetValue(key, out float v) ? v : 0f;

    public int GetLastGatheredTickForSide(string key)
        => !string.IsNullOrEmpty(key) && lastGatheredTickBySide != null && lastGatheredTickBySide.TryGetValue(key, out int v) ? v : -1;

    public int GetLastWorkGatherTickForSide(string key)
        => !string.IsNullOrEmpty(key) && lastWorkGatherTickBySide != null && lastWorkGatherTickBySide.TryGetValue(key, out int v) ? v : -1;

    internal Dictionary<string, float> EnsureShirtWetBySide()
        => shirtWetBySide ??= new Dictionary<string, float>();

    internal bool HasShirtWetBySide => shirtWetBySide != null && shirtWetBySide.Count > 0;

    internal void DecayShirtWetBySide(float amount)
    {
        if (shirtWetBySide == null || shirtWetBySide.Count == 0 || amount <= 0f) return;
        List<string> drop = null;
        var keys = new List<string>(shirtWetBySide.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            string k = keys[i];
            float next = shirtWetBySide[k] - amount;
            if (next <= 1e-4f)
            {
                drop ??= new List<string>();
                drop.Add(k);
            }
            else
            {
                shirtWetBySide[k] = next;
            }
        }
        if (drop != null)
        {
            for (int i = 0; i < drop.Count; i++)
                shirtWetBySide.Remove(drop[i]);
        }
        if (shirtWetBySide.Count == 0)
        {
            ShirtWetLeft = 0f;
            ShirtWetRight = 0f;
        }
        else
        {
            SyncShirtWetLeftRight();
        }
    }

    internal void ScaleShirtWetBySide(float factor)
    {
        if (shirtWetBySide == null || shirtWetBySide.Count == 0) return;
        var keys = new List<string>(shirtWetBySide.Keys);
        for (int i = 0; i < keys.Count; i++)
            shirtWetBySide[keys[i]] = Mathf.Clamp01(shirtWetBySide[keys[i]] * factor);
        SyncShirtWetLeftRight();
    }

    internal void SyncShirtWetLeftRight(IReadOnlyList<BreastPoolEntry> entries = null)
    {
        if (shirtWetBySide == null || shirtWetBySide.Count == 0)
            return;
        float maxL = 0f, maxR = 0f;
        if (entries != null && entries.Count > 0)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (string.IsNullOrEmpty(e.Key)) continue;
                if (!shirtWetBySide.TryGetValue(e.Key, out float w)) continue;
                if (e.IsLeft) maxL = Mathf.Max(maxL, w);
                else maxR = Mathf.Max(maxR, w);
            }
        }
        else
        {
            foreach (var kv in shirtWetBySide)
            {
                if (BreastPoolExtensions.IsLeftSideKey(kv.Key)) maxL = Mathf.Max(maxL, kv.Value);
                else if (BreastPoolExtensions.IsRightSideKey(kv.Key)) maxR = Mathf.Max(maxR, kv.Value);
            }
        }
        ShirtWetLeft = Mathf.Clamp01(maxL);
        ShirtWetRight = Mathf.Clamp01(maxR);
    }
    /// <summary>3.3 满池事件：上次发送「需要挤奶」信件的 tick，避免刷屏。</summary>
    private int lastFullPoolLetterTick = -1;
    /// <summary>四层模型（阶段3.2）：组织适应导致的容量增量 ≥0，maxFullness = 基础容量 + 本值。</summary>
    private float capacityAdaptation;
    /// <summary>双池玩法 2：按侧独立组织适应增量（偏心喂养/挤奶不对称发育）。</summary>
    private Dictionary<string, float> capacityAdaptationBySide;
    /// <summary>双池玩法 5：母性应激喷乳上次触发 tick（12h 冷却 = 30000 ticks）。</summary>
    internal int lastEmergencyLetdownTick = -1;
    /// <summary>药物泌乳状态缓存（负担/增益组合 stamp 见 LactationMaintain）。</summary>
    private bool cachedWasLactatingWithDrugInduced = false;
    /// <summary>增产药 ActiveMammaries 缓存；消退且仍泌乳 → 停药窗。</summary>
    private bool cachedHadActiveMammaries;
    /// <summary>bit0=药物泌乳，bit1=要挂增益；与 ApplyDrugInducedLactationEffects 同步。</summary>
    int cachedDrugLactationEffectStamp = -1;
    /// <summary>池更新复用的乳池条目缓冲，避免每 60 tick 新建 List。</summary>
    List<BreastPoolEntry> breastPoolScratch;
    /// <summary>OPT-02：溢出截留/胀痛判定复用的条目缓冲，避免这些 60/120-tick 路径各自新建 List。</summary>
    List<BreastPoolEntry> auxPoolScratch;
    /// <summary>Active 判定单独复用，避免和正在遍历的池缓冲互相覆盖。</summary>
    List<BreastPoolEntry> activePoolScratch;
    /// <summary>挤奶/扣池/同步等操作内复用，勿把返回值长期存到字段。</summary>
    List<BreastPoolEntry> opBreastPoolScratch;

    internal List<BreastPoolEntry> OpBreastPoolEntries()
    {
        opBreastPoolScratch ??= new List<BreastPoolEntry>(8);
        if (Pawn != null)
            Pawn.GetBreastPoolEntries(opBreastPoolScratch);
        else
            opBreastPoolScratch.Clear();
        return opBreastPoolScratch;
    }

    static readonly List<BreastPoolEntry> OverflowWalkPoolScratch = new(8);
    /// <summary>满池溢出累计量（仅 Debug 显示用）。</summary>
    internal float OverflowAccumulator => overflowAccumulator;
    /// <summary>连续满池 tick，供风险提示（≥60000 参与乳腺炎）。</summary>
    public int TicksFullPool => ticksFullPool;
    /// <summary>最近一次吸奶/亲喂 Drain 对应的奶质量（会话态，不入档）；供 BreastfeedFinishAction 与 Gather 同口径。</summary>
    public float lastSuckleMilkQuality = -1f;
    /// <summary>挤奶后组织适应 θ 会话倍率（至 gatherAdaptBiasUntilTick）。</summary>
    float gatherAdaptThetaMult = 1f;
    int gatherAdaptBiasUntilTick = -1;
    /// <summary>本模 ForceSize 过的乳房 loadID（入档；未注册 hediff 用 -1-index）。</summary>
    internal HashSet<int> visualForcedBreastIds;
    /// <summary>上次施加的视觉 Severity 增量（运行态防抖，不必入档）。</summary>
    internal Dictionary<int, float> visualLastAppliedDelta;
    /// <summary>本模 ForceSize 过的阴道/肛门 loadID（入档；仅存正 loadID）。</summary>
    internal HashSet<int> visualForcedOrificeIds;
    /// <summary>上次施加的阴道/肛门视觉 Severity 增量（运行态防抖，不必入档）。</summary>
    internal Dictionary<int, float> visualLastOrificeDelta;
    /// <summary>当前乳腺炎绑定的池侧 key（可多对）；无炎 hediff 时清空。</summary>
    internal HashSet<string> mastitisInflamedSides;
    /// <summary>护理热敷：侧 key → 堵塞缓释结束 tick。</summary>
    Dictionary<string, int> clogReliefUntilTickBySide;
    /// <summary>最近一次乳池扣量里实际扣到的侧。Charge 分摊不写入这里。直接 DrainForConsume 也会刷新。</summary>
    internal readonly HashSet<string> qualityPoolDrainedKeys = new();
    internal bool qualityPoolDrainedKeysValid;

    internal HashSet<string> MastitisInflamedSides
    {
        get
        {
            // OPT-01：绘制/悬停路径只读，不再触发 PruneMastitisInflamedSides 写副作用；
            // 清理统一在 tick/治疗路径（DubsBadHygieneCompat.OnPawnRareTick、Recipe_TreatMastitis 等）执行。
            return mastitisInflamedSides;
        }
    }

    internal void EnsureVisualSyncMaps()
    {
        visualForcedBreastIds ??= new HashSet<int>();
        visualLastAppliedDelta ??= new Dictionary<int, float>();
        visualForcedOrificeIds ??= new HashSet<int>();
        visualLastOrificeDelta ??= new Dictionary<int, float>();
    }

    internal void EnsureMastitisSideSet()
    {
        mastitisInflamedSides ??= new HashSet<string>();
    }

    /// <summary>护理热敷：目标侧堵塞缓释至 untilTick（条件系数向 1 靠拢）。</summary>
    public void ApplyClogRelief(IEnumerable<string> sideKeys, int durationTicks)
    {
        if (sideKeys == null || durationTicks <= 0 || Find.TickManager == null) return;
        clogReliefUntilTickBySide ??= new Dictionary<string, int>();
        int until = Find.TickManager.TicksGame + durationTicks;
        foreach (string key in sideKeys)
        {
            if (string.IsNullOrEmpty(key)) continue;
            if (clogReliefUntilTickBySide.TryGetValue(key, out int prev) && prev > until)
                continue;
            clogReliefUntilTickBySide[key] = until;
        }
    }

    /// <summary>1=无缓释；缓释中返回 &gt;1 以减轻堵塞/炎对流速惩罚（乘在 GetConditionsForSide）。</summary>
    public float GetClogReliefBoost(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey) || clogReliefUntilTickBySide == null || Find.TickManager == null)
            return 1f;
        if (!clogReliefUntilTickBySide.TryGetValue(sideKey, out int until))
            return 1f;
        if (Find.TickManager.TicksGame >= until)
        {
            clogReliefUntilTickBySide.Remove(sideKey);
            return 1f;
        }
        return 1.25f;
    }

    /// <summary>无乳腺炎时清空侧炎绑定；某一部位的炎已消失时，只去掉该部位对应的侧键。</summary>
    internal void PruneMastitisInflamedSides()
    {
        if (mastitisInflamedSides == null || mastitisInflamedSides.Count == 0) return;
        if (Pawn?.health?.hediffSet == null
            || BodyFluidDefOf.BodyFluid_Mastitis == null
            || !Pawn.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_Mastitis))
        {
            mastitisInflamedSides.Clear();
            return;
        }
        List<string> drop = null;
        foreach (string key in mastitisInflamedSides)
        {
            BodyPartRecord part = Pawn.GetPartForSideKey(key);
            if (part == null) continue;
            bool still = false;
            var hediffs = Pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i].def == BodyFluidDefOf.BodyFluid_Mastitis && hediffs[i].Part == part)
                {
                    still = true;
                    break;
                }
            }
            if (still) continue;
            drop ??= new List<string>();
            drop.Add(key);
        }
        if (drop == null) return;
        for (int i = 0; i < drop.Count; i++)
            mastitisInflamedSides.Remove(drop[i]);
    }

    internal bool PairHasInflamedSide(System.Collections.Generic.IEnumerable<BodyFluid.Data.BreastPoolEntry> group)
    {
        if (group == null) return false;
        if (mastitisInflamedSides != null && mastitisInflamedSides.Count > 0)
        {
            foreach (var e in group)
            {
                if (mastitisInflamedSides.Contains(e.Key)) return true;
            }
            return false;
        }
        foreach (var e in group)
        {
            BodyPartRecord part = Pawn?.GetPartForSideKey(e.Key);
            if (Pawn != null && Pawn.GetMilkFlowMultiplierFromConditions(part) < 0.999f)
                return true;
        }
        return false;
    }

    /// <summary>同部位已有炎只抬严重度；新部位另挂炎并保留已有侧绑定。空侧键不挂炎。</summary>
    internal void ApplyMastitisHit(BodyPartRecord targetPart, string sideKey, float severityGain)
    {
        if (Pawn?.health?.hediffSet == null || targetPart == null || string.IsNullOrEmpty(sideKey)) return;
        if (BodyFluidDefOf.BodyFluid_Mastitis == null) return;
        float latexRiskMult = LatexAssimilationSystem.GetBreastMastitisRiskMultiplier(Pawn);
        if (latexRiskMult < 0.999f)
        {
            if (!Rand.Chance(latexRiskMult)) return;
            severityGain *= Mathf.Max(0.5f, latexRiskMult);
        }
        Hediff sideBreast = Pawn.FindBreastHediffBySideKey(sideKey);
        float sideRiskMult = sideBreast?.def != null ? BodyFluid.RJW.RJWBreastTypeProfile.Get(sideBreast.def).MastitisRiskMult : 1f;
        if (sideRiskMult < 0.999f)
        {
            if (!Rand.Chance(sideRiskMult)) return;
            severityGain *= Mathf.Max(0.5f, sideRiskMult);
        }
        Hediff existing = null;
        var hediffs = Pawn.health.hediffSet.hediffs;
        bool anyMastitis = false;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h.def != BodyFluidDefOf.BodyFluid_Mastitis) continue;
            anyMastitis = true;
            if (h.Part == targetPart)
            {
                existing = h;
                break;
            }
        }
        if (existing != null)
        {
            if (existing.Severity < 0.99f)
                existing.Severity = Mathf.Min(1f, existing.Severity + severityGain);
            return;
        }
        if (!anyMastitis)
            ClearMastitisSides();
        MarkMastitisSide(sideKey);
        Pawn.health.AddHediff(BodyFluidDefOf.BodyFluid_Mastitis, targetPart);
    }

    internal void MarkMastitisSide(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey)) return;
        EnsureMastitisSideSet();
        mastitisInflamedSides.Add(sideKey);
    }

    internal void ClearMastitisSides()
    {
        mastitisInflamedSides?.Clear();
    }

    /// <summary>分娩触发泌乳的 tick；&lt;0 表示非产后初乳窗。</summary>
    public int lactationBirthTick = -1;
    /// <summary>成人经产次数（健康页可见）。</summary>
    public int lactationParity;
    /// <summary>本泌乳周期多胎产量乘子（分娩时写入，默认 1）。</summary>
    public float lactationMultiplexYieldMult = 1f;
    /// <summary>温和退奶流速系数 1→0.05。按侧存储后，这里保存各侧平均值。</summary>
    public float weaningFactor = 1f;
    public float undrainedDayAccum;
    public float gentleReliefDayAccum;
    public float hardEngorgeDayAccum;
    Dictionary<string, float> weaningFactorBySide;
    Dictionary<string, float> undrainedDayAccumBySide;
    Dictionary<string, float> gentleReliefDayAccumBySide;
    Dictionary<string, float> hardEngorgeDayAccumBySide;
    Dictionary<string, float> lastGatherGentleBySide;
    /// <summary>当前排空会话按侧累计扣量。开始用 BeginSessionDrain，记录用 RecordSessionDrain，结束用 EndSessionDrain。</summary>
    internal Dictionary<string, float> sessionDrainAmounts;
    /// <summary>前奶/后奶：本会话开始时各侧池满度（不入档）。</summary>
    internal Dictionary<string, float> foremilkSessionStartFullness;
    /// <summary>前奶/后奶：本会话各侧已产出整瓶件序号（不入档）。</summary>
    internal Dictionary<string, int> foremilkSessionEmitOrdinal;
    /// <summary>战乱应激 0~1。</summary>
    public float combatStress;
    /// <summary>Batch 2：上次伴侣陪护 tick。</summary>
    public int lastSocialComfortTick = -1;
    /// <summary>伴侣协助排奶冷却。</summary>
    public int lastPartnerEmptyAssistTick = -1;
    /// <summary>Batch 2：上次乳腺照护 tick。</summary>
    public int lastBreastCareTick = -1;
    /// <summary>Demon 乳交后短暂奶质抬升结束 tick。</summary>
    public int demonClimaxQualityBoostUntilTick = -1;
    /// <summary>停药后大适应池期：喷乳↓、堵塞易发，至该 tick。</summary>
    public int postDrugWithdrawalUntilTick = -1;
    /// <summary>Batch 2：对 nursingBondPartnerId 的依恋累计点。</summary>
    public int nursingBondPoints;
    public int nursingBondPartnerId = -1;
    /// <summary>便携泵开着时的促泌窗（TicksGame 截止，不入档）。</summary>
    public int portablePumpStimUntilTick = -1;
    public bool PortablePumpStimActive =>
        Find.TickManager != null && Find.TickManager.TicksGame <= portablePumpStimUntilTick;

    /// <summary>组织适应容量增量（只读）；雕塑周期等可 AddCapacityAdaptation。</summary>
    public float CapacityAdaptation => capacityAdaptation;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        EnsureAllowedLists();
        EnsureMilkSettings();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref breastfedAmount, "BreastfedAmount", 0f);
        Scribe_Values.Look(ref leftFullness, "PoolLeftFullness", 0f);
        Scribe_Values.Look(ref rightFullness, "PoolRightFullness", 0f);
        Scribe_Values.Look(ref ShirtWetLeft, "BodyFluid.ShirtWetLeft", 0f);
        Scribe_Values.Look(ref ShirtWetRight, "BodyFluid.ShirtWetRight", 0f);
        Scribe_Values.Look(ref overflowAccumulator, "PoolOverflowAccumulator", 0f);
        Scribe_Values.Look(ref breastContainmentBuffer, "BodyFluid.BreastContainmentBuffer", 0f);
        Scribe_Values.Look(ref lastOverflowWalkCell, "BodyFluid.LastOverflowWalkCell", IntVec3.Invalid);
        Scribe_Values.Look(ref lastGirlCumCoatWalkCell, "BodyFluid.LastGirlCumCoatWalkCell", IntVec3.Invalid);
        Scribe_Values.Look(ref girlCumCoatTrail01, "BodyFluid.GirlCumCoatTrail", 0f);
        Scribe_Values.Look(ref lastGatheredTick, "PoolLastGatheredTick", -1);
        Scribe_Values.Look(ref lastWorkGatherTick, "PoolLastWorkGatherTick", -1);
        Scribe_Values.Look(ref ticksFullPool, "PoolTicksFull", 0);
        Scribe_Values.Look(ref lastFullPoolLetterTick, "PoolLastFullPoolLetterTick", -1);
        Scribe_Values.Look(ref capacityAdaptation, "BodyFluid.CapacityAdaptation", 0f);
        Scribe_Collections.Look(ref capacityAdaptationBySide, "BodyFluid.CapacityAdaptationBySide", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref lastEmergencyLetdownTick, "BodyFluid.LastEmergencyLetdownTick", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            capacityAdaptationBySide ??= new Dictionary<string, float>();
        }
        Scribe_Values.Look(ref gatherCarryover, "BodyFluid.GatherCarryover", 0f);
        Scribe_Values.Look(ref lactationBirthTick, "BodyFluid.LactationBirthTick", -1);
        Scribe_Values.Look(ref lactationParity, "BodyFluid.LactationParity", 0);
        Scribe_Values.Look(ref lactationMultiplexYieldMult, "BodyFluid.LactationMultiplexMult", 1f);
        Scribe_Values.Look(ref weaningFactor, "BodyFluid.WeaningFactor", 1f);
        Scribe_Values.Look(ref undrainedDayAccum, "BodyFluid.UndrainedDayAccum", 0f);
        Scribe_Values.Look(ref gentleReliefDayAccum, "BodyFluid.GentleReliefDayAccum", 0f);
        Scribe_Values.Look(ref hardEngorgeDayAccum, "BodyFluid.HardEngorgeDayAccum", 0f);
        Scribe_Collections.Look(ref weaningFactorBySide, "BodyFluid.WeaningFactorBySide", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref undrainedDayAccumBySide, "BodyFluid.UndrainedDayAccumBySide", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref gentleReliefDayAccumBySide, "BodyFluid.GentleReliefDayAccumBySide", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref hardEngorgeDayAccumBySide, "BodyFluid.HardEngorgeDayAccumBySide", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref lastGatherGentleBySide, "BodyFluid.LastGatherGentleBySide", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref combatStress, "BodyFluid.CombatStress", 0f);
        Scribe_Values.Look(ref lastSocialComfortTick, "BodyFluid.LastSocialComfortTick", -1);
        Scribe_Values.Look(ref lastPartnerEmptyAssistTick, "BodyFluid.LastPartnerEmptyAssistTick", -1);
        Scribe_Values.Look(ref lastBreastCareTick, "BodyFluid.LastBreastCareTick", -1);
        Scribe_Values.Look(ref demonClimaxQualityBoostUntilTick, "BodyFluid.DemonClimaxQualityBoostUntil", -1);
        Scribe_Values.Look(ref postDrugWithdrawalUntilTick, "BodyFluid.PostDrugWithdrawalUntil", -1);
        Scribe_Values.Look(ref nursingBondPoints, "BodyFluid.NursingBondPoints", 0);
        Scribe_Values.Look(ref nursingBondPartnerId, "BodyFluid.NursingBondPartnerId", -1);
        Scribe_Collections.Look(ref breastFullness, "BodyFluid.BreastFullness", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref sideOverrides, "BodyFluid.BreastSideOverrides", LookMode.Value, LookMode.Deep);
        Scribe_Collections.Look(ref ticksFullPoolBySide, "BodyFluid.TicksFullPoolBySide", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref shirtWetBySide, "BodyFluid.ShirtWetBySide", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref lastGatheredTickBySide, "BodyFluid.LastGatheredTickBySide", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref lastWorkGatherTickBySide, "BodyFluid.LastWorkGatherTickBySide", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref visualForcedBreastIds, "BodyFluid.VisualForcedBreastLoadIds", LookMode.Value);
        Scribe_Collections.Look(ref visualForcedOrificeIds, "BodyFluid.VisualForcedOrificeLoadIds", LookMode.Value);
        Scribe_Collections.Look(ref mastitisInflamedSides, "BodyFluid.MastitisInflamedSides", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            breastFullness ??= new Dictionary<string, float>();
            sideOverrides ??= new Dictionary<string, BreastSideOverride>();
            ticksFullPoolBySide ??= new Dictionary<string, int>();
            shirtWetBySide ??= new Dictionary<string, float>();
            lastGatheredTickBySide ??= new Dictionary<string, int>();
            lastWorkGatherTickBySide ??= new Dictionary<string, int>();
            lastTickOverflowLeakBySide ??= new Dictionary<string, float>();
            visualForcedBreastIds ??= new HashSet<int>();
            visualLastAppliedDelta ??= new Dictionary<int, float>();
            visualForcedOrificeIds ??= new HashSet<int>();
            visualLastOrificeDelta ??= new Dictionary<int, float>();
            mastitisInflamedSides ??= new HashSet<string>();
            SyncShirtWetLeftRight();
            // RISK-03：负临时 ID 是运行期位置编号，跨档无效，读档即剔除（视觉涨乳拥有标记只认正 loadID）。
            visualForcedBreastIds.RemoveWhere(id => id < 0);
            visualForcedOrificeIds.RemoveWhere(id => id < 0);
            // 胸部 Hediff 读档顺序不保证：有字典水位时再汇总；条目暂空则保留已 scribe 的 left/right
            SyncLeftRightFromBreastFullness();
        }
        Scribe_Deep.Look(ref milkSettings, "MilkSettings");
        Scribe_Collections.Look(ref allowedSucklers, "AllowedSucklers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedHandMilkers, "AllowedHandMilkers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedMachineMilkers, "AllowedMachineMilkers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedConsumers, "AllowedConsumers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedCumConsumers, "AllowedCumConsumers", LookMode.Reference);
        Scribe_Values.Look(ref sucklersDefaultsApplied, "SucklersDefaultsApplied", false);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            // lastGatheredTick<0 表示从未排奶；心情用 Lactating.ageTicks 回退。勿填成「刚挤过」
            EnsureAllowedLists();
            // maxFullness 不入档：先从乳池条目还原，再刷胃扩容
            EnsureMaxFullnessFromEntries();
        }
        SyncBaseFullness();
    }

    void TickOverflowWalkFilth(Pawn pawn)
    {
        const float DripPerCellFactor = 0.14f;
        if (pawn == null || !pawn.Spawned || pawn.Map == null) return;
        if (!pawn.IsLactating() || pawn.pather?.Moving != true) return;

        IntVec3 cell = pawn.Position;
        if (cell == lastOverflowWalkCell) return;
        lastOverflowWalkCell = cell;

        float intensity = 0f;
        if (OverflowAccumulator >= PoolModelConstants.OverflowFilthThreshold * 0.35f)
        {
            intensity = Mathf.Clamp01(OverflowAccumulator / PoolModelConstants.OverflowFilthThreshold);
        }
        else
        {
            pawn.GetBreastPoolEntries(OverflowWalkPoolScratch);
            List<BreastPoolEntry> entries = OverflowWalkPoolScratch;
            if (entries == null || entries.Count == 0) return;
            float adapt = GetAdaptationCapacityMultiplier();
            float peakRatio = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                float stretch = e.Capacity * adapt * e.StretchCapFactor;
                if (stretch <= 1e-4f) continue;
                peakRatio = Mathf.Max(peakRatio, GetFullnessForKey(e.Key) / stretch);
            }
            if (peakRatio < PoolModelConstants.StretchWalkHeavyStart) return;
            intensity = Mathf.Max(
                Mathf.Clamp01((peakRatio - PoolModelConstants.StretchWalkHeavyStart) / (1f - PoolModelConstants.StretchWalkHeavyStart)),
                0.35f);
        }

        float drip = PoolModelConstants.OverflowFilthThreshold * DripPerCellFactor * intensity;
        if (OverflowAccumulator > 0.02f)
            drip += Mathf.Min(OverflowAccumulator * 0.1f, PoolModelConstants.OverflowFilthThreshold * 0.25f);
        if (drip <= 1e-5f) return;

        IntVec3 dripCell = OverflowWalkDripCell(pawn);
        DepositOverflowFilthAt(drip, applyWetShirt: false, dripCell);
    }

    IntVec3 OverflowWalkDripCell(Pawn pawn)
    {
        IntVec3 cell = pawn.Position;
        Map map = pawn.Map;
        if (map == null) return cell;
        RealisticOverflowWetHelper.GetDisplayWet(this, out float wetL, out float wetR);
        if (Mathf.Abs(wetL - wetR) < 0.04f) return cell;
        IntVec3 bias = WetterSideWalkBias(pawn.Rotation, wetL > wetR);
        IntVec3 shifted = cell + bias;
        if (shifted.InBounds(map) && shifted.Walkable(map)) return shifted;
        shifted = cell - bias;
        if (shifted.InBounds(map) && shifted.Walkable(map)) return shifted;
        return cell;
    }

    static IntVec3 WetterSideWalkBias(Rot4 rot, bool wetterOnPawnRight)
    {
        bool right = wetterOnPawnRight;
        return rot.AsInt switch
        {
            0 => right ? IntVec3.East : IntVec3.West,
            1 => right ? IntVec3.South : IntVec3.North,
            2 => right ? IntVec3.West : IntVec3.East,
            3 => right ? IntVec3.North : IntVec3.South,
            _ => IntVec3.Zero
        };
    }

    /// <summary>按基础容量（maxFullness，不含撑大）刷新胃扩容缓存。</summary>
    public void RefreshLactationFoodMaxBonus()
    {
        cachedLactationFoodMaxBonus = Pawn != null
            ? Mathf.Clamp(Mathf.Max(0f, maxFullness) * MilkNutrition.PerPoolUnit(Pawn), 0f, PoolModelConstants.LactationFoodMaxBonusCap)
            : 0f;
    }

    public float GetSideWeaningFactor(string key)
    {
        if (string.IsNullOrEmpty(key) || weaningFactorBySide == null || !weaningFactorBySide.TryGetValue(key, out float v))
            return 1f;
        return Mathf.Clamp(v, 0.05f, 1f);
    }

    public float GetSideWeaningFlowRatio(string key)
    {
        float avg = Mathf.Clamp(weaningFactor, 0.05f, 1f);
        return GetSideWeaningFactor(key) / Mathf.Max(0.05f, avg);
    }

    internal float GetSideMapValue(Dictionary<string, float> map, string key, float fallback)
    {
        if (string.IsNullOrEmpty(key) || map == null || !map.TryGetValue(key, out float v))
            return fallback;
        return v;
    }

    internal void SetSideWeaningFactor(string key, float value)
    {
        if (string.IsNullOrEmpty(key)) return;
        weaningFactorBySide ??= new Dictionary<string, float>();
        weaningFactorBySide[key] = Mathf.Clamp(value, 0.05f, 1f);
    }

    /// <summary>玩家指定侧温和断奶：走 Gentle 路径并开闸 undrained，炎侧恢复用。</summary>
    public bool BeginGentleSideWean(bool left)
    {
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return false;
        int hit = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.IsLeft != left) continue;
            SetSideLastGatherGentle(e.Key, true);
            SetSideUndrained(e.Key, Mathf.Max(GetSideUndrained(e.Key), 1f));
            float f = GetSideWeaningFactor(e.Key);
            if (f > 0.92f)
                SetSideWeaningFactor(e.Key, 0.92f);
            hit++;
        }
        if (hit == 0) return false;
        RefreshAverageWeaning(entries);
        return true;
    }

    /// <summary>取消该侧温和断奶：流速系数回满，清淤积计时。</summary>
    public bool CancelGentleSideWean(bool left)
    {
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return false;
        int hit = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.IsLeft != left) continue;
            SetSideWeaningFactor(e.Key, 1f);
            SetSideUndrained(e.Key, 0f);
            SetSideGentleRelief(e.Key, 0f);
            SetSideHardEngorge(e.Key, 0f);
            SetSideLastGatherGentle(e.Key, false);
            hit++;
        }
        if (hit == 0) return false;
        RefreshAverageWeaning(entries);
        return true;
    }

    /// <summary>该侧平均 weaningFactor（1=正常产奶）。</summary>
    public float GetAverageSideWeaningFactor(bool left)
    {
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return 1f;
        float sum = 0f;
        int n = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].IsLeft != left) continue;
            sum += GetSideWeaningFactor(entries[i].Key);
            n++;
        }
        return n == 0 ? 1f : sum / n;
    }

    public bool IsGentleSideWeaning(bool left)
        => GetAverageSideWeaningFactor(left) < 0.985f;

    internal float GetSideUndrained(string key) => GetSideMapValue(undrainedDayAccumBySide, key, 0f);
    internal float GetSideGentleRelief(string key) => GetSideMapValue(gentleReliefDayAccumBySide, key, 0f);
    internal float GetSideHardEngorge(string key) => GetSideMapValue(hardEngorgeDayAccumBySide, key, 0f);

    internal void SetSideUndrained(string key, float value)
    {
        if (string.IsNullOrEmpty(key)) return;
        undrainedDayAccumBySide ??= new Dictionary<string, float>();
        undrainedDayAccumBySide[key] = Mathf.Max(0f, value);
    }

    internal void SetSideGentleRelief(string key, float value)
    {
        if (string.IsNullOrEmpty(key)) return;
        gentleReliefDayAccumBySide ??= new Dictionary<string, float>();
        gentleReliefDayAccumBySide[key] = Mathf.Max(0f, value);
    }

    internal void SetSideHardEngorge(string key, float value)
    {
        if (string.IsNullOrEmpty(key)) return;
        hardEngorgeDayAccumBySide ??= new Dictionary<string, float>();
        hardEngorgeDayAccumBySide[key] = Mathf.Max(0f, value);
    }

    internal bool GetSideLastGatherGentle(string key) => GetSideMapValue(lastGatherGentleBySide, key, 0f) > 0.5f;

    internal void SetSideLastGatherGentle(string key, bool gentle)
    {
        if (string.IsNullOrEmpty(key)) return;
        lastGatherGentleBySide ??= new Dictionary<string, float>();
        lastGatherGentleBySide[key] = gentle ? 1f : 0f;
    }

    internal float SessionDrainTotal()
    {
        if (sessionDrainAmounts == null) return 0f;
        float sum = 0f;
        foreach (var kv in sessionDrainAmounts)
            sum += kv.Value;
        return sum;
    }

    internal void RecordSessionDrain(string key, float take)
    {
        if (string.IsNullOrEmpty(key) || take <= 0f) return;
        sessionDrainAmounts ??= new Dictionary<string, float>();
        foremilkSessionStartFullness ??= new Dictionary<string, float>();
        if (!sessionDrainAmounts.ContainsKey(key))
            foremilkSessionStartFullness[key] = GetFullnessForKey(key) + take;
        if (sessionDrainAmounts.TryGetValue(key, out float prev))
            sessionDrainAmounts[key] = prev + take;
        else
            sessionDrainAmounts[key] = take;
    }

    internal void SnapshotForemilkHindmilkSession(IReadOnlyList<BreastPoolEntry> entries = null)
    {
        foremilkSessionStartFullness ??= new Dictionary<string, float>();
        foremilkSessionEmitOrdinal ??= new Dictionary<string, int>();
        foremilkSessionStartFullness.Clear();
        foremilkSessionEmitOrdinal.Clear();
        entries ??= OpBreastPoolEntries();
        if (entries == null) return;
        for (int i = 0; i < entries.Count; i++)
        {
            string key = entries[i].Key;
            if (string.IsNullOrEmpty(key)) continue;
            float f = GetFullnessForKey(key);
            if (f > 1e-6f)
                foremilkSessionStartFullness[key] = f;
        }
    }

    internal void ClearForemilkHindmilkSession()
    {
        foremilkSessionStartFullness?.Clear();
        foremilkSessionEmitOrdinal?.Clear();
    }

    internal float TakeNextAdultDrainDepth01(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey)) return 0f;
        foremilkSessionStartFullness ??= new Dictionary<string, float>();
        foremilkSessionEmitOrdinal ??= new Dictionary<string, int>();
        if (!foremilkSessionStartFullness.TryGetValue(sideKey, out float start) || start <= 1e-6f)
            return 0f;
        if (!foremilkSessionEmitOrdinal.TryGetValue(sideKey, out int ord))
            ord = 0;
        float depth = BodyFluid.Data.ForemilkHindmilkMath.Depth01(start, ord);
        foremilkSessionEmitOrdinal[sideKey] = ord + 1;
        return depth;
    }

    public void ResetSideWeaning()
    {
        weaningFactor = 1f;
        undrainedDayAccum = 0f;
        gentleReliefDayAccum = 0f;
        hardEngorgeDayAccum = 0f;
        weaningFactorBySide?.Clear();
        undrainedDayAccumBySide?.Clear();
        gentleReliefDayAccumBySide?.Clear();
        hardEngorgeDayAccumBySide?.Clear();
        lastGatherGentleBySide?.Clear();
        sessionDrainAmounts?.Clear();
        ClearForemilkHindmilkSession();
    }

    internal void RefreshAverageWeaning(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (entries == null || entries.Count == 0)
        {
            weaningFactor = 1f;
            return;
        }
        float sum = 0f;
        float undrained = 0f;
        float gentle = 0f;
        float hard = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            string key = entries[i].Key;
            sum += GetSideWeaningFactor(key);
            undrained += GetSideUndrained(key);
            gentle += GetSideGentleRelief(key);
            hard += GetSideHardEngorge(key);
        }
        weaningFactor = sum / entries.Count;
        undrainedDayAccum = undrained / entries.Count;
        gentleReliefDayAccum = gentle / entries.Count;
        hardEngorgeDayAccum = hard / entries.Count;
        PruneStaleSideKeys(entries);
    }

    void PruneStaleSideKeys(IReadOnlyList<BreastPoolEntry> entries)
    {
        var keep = new HashSet<string>();
        for (int i = 0; i < entries.Count; i++)
        {
            if (!string.IsNullOrEmpty(entries[i].Key))
                keep.Add(entries[i].Key);
        }
        PruneSideMap(weaningFactorBySide, keep);
        PruneSideMap(undrainedDayAccumBySide, keep);
        PruneSideMap(gentleReliefDayAccumBySide, keep);
        PruneSideMap(hardEngorgeDayAccumBySide, keep);
        PruneSideMap(lastGatherGentleBySide, keep);
        PruneSideOverrideMap(sideOverrides, keep);
        PruneSideIntMap(ticksFullPoolBySide, keep);
        PruneSideMap(shirtWetBySide, keep);
        PruneSideIntMap(lastGatheredTickBySide, keep);
        PruneSideIntMap(lastWorkGatherTickBySide, keep);
        PruneSideMap(lastTickOverflowLeakBySide, keep);
        if (PruneSideMapAndReport(breastFullness, keep))
            SyncLeftRightFromBreastFullness(entries);
    }

    static void PruneSideIntMap(Dictionary<string, int> map, HashSet<string> keep)
    {
        if (map == null || map.Count == 0) return;
        List<string> drop = null;
        foreach (var kv in map)
        {
            if (keep.Contains(kv.Key)) continue;
            drop ??= new List<string>();
            drop.Add(kv.Key);
        }
        if (drop == null) return;
        for (int i = 0; i < drop.Count; i++)
            map.Remove(drop[i]);
    }

    static bool PruneSideMapAndReport(Dictionary<string, float> map, HashSet<string> keep)
    {
        if (map == null || map.Count == 0) return false;
        List<string> drop = null;
        foreach (var kv in map)
        {
            if (keep.Contains(kv.Key)) continue;
            drop ??= new List<string>();
            drop.Add(kv.Key);
        }
        if (drop == null) return false;
        for (int i = 0; i < drop.Count; i++)
            map.Remove(drop[i]);
        return true;
    }

    static void PruneSideOverrideMap(Dictionary<string, BreastSideOverride> map, HashSet<string> keep)
    {
        if (map == null || map.Count == 0) return;
        List<string> drop = null;
        foreach (var kv in map)
        {
            if (kv.Value != null && !kv.Value.IsEmpty && keep.Contains(kv.Key)) continue;
            drop ??= new List<string>();
            drop.Add(kv.Key);
        }
        if (drop == null) return;
        for (int i = 0; i < drop.Count; i++)
            map.Remove(drop[i]);
    }

    static void PruneSideMap(Dictionary<string, float> map, HashSet<string> keep)
    {
        if (map == null || map.Count == 0) return;
        List<string> drop = null;
        foreach (var kv in map)
        {
            if (keep.Contains(kv.Key)) continue;
            drop ??= new List<string>();
            drop.Add(kv.Key);
        }
        if (drop == null) return;
        for (int i = 0; i < drop.Count; i++)
            map.Remove(drop[i]);
    }

    /// <summary>最近任意排奶 tick；供 ThoughtWorker_LongTimeNotMilked。</summary>
    public int LastGatheredTick => lastGatheredTick;

    /// <summary>仅做纯判断，不修改健康系统。无乳房（无乳池）时不执行泌乳逻辑，见 记忆库/要点.md。Hediff 的增删在池间隔更新的 EnsureLactatingHediffFromConditions 中执行。</summary>
    protected override bool Active
    {
        get
        {
            if (updateTick > Find.TickManager.TicksGame) { return cachedActive; }
            if (parent.Faction == null || parent is not Pawn pawn || !parent.SpawnedOrAnyParentSpawned || !pawn.IsColonyPawn()
                || pawn.Dead || (ModsConfig.AnomalyActive && pawn.IsShambler))
            {
                updateTick = Find.TickManager.TicksGame + 500;
                cachedActive = false;
                return false;
            }
            if (UseVanillaAnimalTrack)
            {
                cachedActive = pawn.IsMilkable()
                    && (props as CompProperties_Milkable)?.milkDef != null
                    && base.Active;
                updateTick = Find.TickManager.TicksGame + 500;
                return cachedActive;
            }
            activePoolScratch ??= new List<BreastPoolEntry>(4);
            pawn.GetBreastPoolEntries(activePoolScratch);
            bool anyCapacity = false;
            for (int i = 0; i < activePoolScratch.Count; i++)
            {
                if (activePoolScratch[i].Capacity > 1E-4f)
                {
                    anyCapacity = true;
                    break;
                }
            }
            cachedActive = pawn.IsLactating() && pawn.IsMilkable()
                && (!pawn.RaceProps.Humanlike || pawn.IsAdult())
                && activePoolScratch.Count > 0 && anyCapacity;
            updateTick = Find.TickManager.TicksGame + 500;
            return cachedActive;
        }
    }

    internal bool IsActiveNow => Active;

    /// <summary>
    /// 可挤判定（new：基类属性非 virtual）。普通动物轨看 base.Fullness≥1；大乳 Fullness≥1 整瓶就绪；极小乳房近满可挤。
    /// 经基类引用时依赖 SyncBaseFullness 编码。见 记忆库/要点.md。
    /// </summary>
    public new bool ActiveAndFull => Active && (UseVanillaAnimalTrack ? base.Fullness >= 1f : IsMilkReadyToGather());

    /// <summary>普通动物走基类按日增长 fullness；双池模式压住基类，池水位由 CompTickInterval 维护。</summary>
    public override void CompTick()
    {
        if (UseVanillaAnimalTrack)
            base.CompTick();
    }

    public override void CompTickInterval(int delta)
    {
        if (parent is not Pawn p) return;
        if (UseVanillaAnimalTrack)
        {
            if (p.IsHashIntervalTick(120, delta)
                && p.SpawnedOrAnyParentSpawned && p.Faction != null && p.IsColonyPawn())
                EnsureLactatingHediffFromConditions();
            base.CompTickInterval(delta);
            return;
        }

        // 如厕泄精、淋浴清覆盖、温暖房间乳腺炎缓解与塞子胀奶维护与是否正在泌乳无关，统一按 250-tick 周期节流。
        if (p.IsHashIntervalTick(250, delta))
        {
            DubsBadHygieneCompat.OnPawnRareTick(p, this);
            LactationPhysiologyHelper.TryWarmRoomMastitisRelief(p);
            PlugEngorgementHelper.UpdatePlugEngorgedHediff(p);
        }
        if (p.IsHashIntervalTick(90, delta))
            BodyFluidVisualHelper.TickFacadeFor(p, delta);
        if (p.IsHashIntervalTick(120, delta))
        {
            RealisticOverflowWetHelper.TickDry(this, 120);
        }
        if (p.Spawned && p.IsHashIntervalTick(15, delta))
        {
            TickOverflowWalkFilth(p);
            SplashCoatingWalkFilthHelper.TickGirlCum(p, this);
        }

        bool colonyReady = p.SpawnedOrAnyParentSpawned && p.Faction != null && p.IsColonyPawn();

        // 基因/物种/设置驱动的 Lactating 维护必须在未泌乳时也能跑，否则永久泌乳和成年雌性动物常开会挂不上。
        if (p.IsHashIntervalTick(120, delta))
        {
            if (colonyReady)
                EnsureLactatingHediffFromConditions();
            ApplyDrugInducedLactationEffects();
            if (colonyReady)
                LactationPhysiologyHelper.TryPrenatalColostrumWarmup(p);
        }

        if (p.RaceProps.Humanlike && p.IsHashIntervalTick(240, delta))
            BodyFluid.Lactation.GenitalStateSync.Sync(p);

        // 乳腺炎 MTB 按 2000 tick 调用；须在 60-tick 早退之外，否则与 60 同 tick 才成立 → 实际 6000（审查 2.1）
        if (p.IsHashIntervalTick(2000, delta))
        {
            TryTriggerMastitis();
            TryWeirdMilkPressureEvent();
            BodyFluid.RJW.RjwBondageHelper.TickLockedLeak(p);
        }

        if (!p.IsHashIntervalTick(60, delta)) return;

        bool active = colonyReady && Active;
        // 催乳药、吸奶泵、Onahole 挤奶不卡成年线：未满线但已泌乳时仍要进水。挤奶工单仍走 Active。
        bool producing = active || (colonyReady && p.RaceProps.Humanlike && p.IsLactating() && p.IsMilkable());
        // 未泌乳且没有适应余量、池里也没有奶时，跳过乳池扫描。有余量或残奶时仍做适应回落与硬顶钳制。
        bool refreshCapacity = producing || capacityAdaptation > 0f || leftFullness + rightFullness > 0f
            || (!colonyReady && p.IsLactating());
        if (!refreshCapacity)
        {
            if (!p.IsLactating())
                BreastSideSync.ClearAll(p);
            else
            {
                breastPoolScratch ??= new List<BreastPoolEntry>(4);
                p.GetBreastPoolEntries(breastPoolScratch);
                BreastSideSync.Sync(this, breastPoolScratch);
            }
            if (p.IsHashIntervalTick(120, delta))
                UpdateHealthHediffs();
            return;
        }

        breastPoolScratch ??= new List<BreastPoolEntry>(4);
        p.GetBreastPoolEntries(breastPoolScratch);
        List<BreastPoolEntry> tickEntries = breastPoolScratch;
        float capacitySum = 0f;
        for (int i = 0; i < tickEntries.Count; i++)
            capacitySum += tickEntries[i].Capacity;
        float baseMax = tickEntries.Count > 0
            ? Mathf.Max(0.01f, capacitySum)
            : Mathf.Max(0.01f, p.GetLeftBreastCapacityFactor() + p.GetRightBreastCapacityFactor());
        if (BodyFluidSettings.enableTissueAdaptation)
        {
            capacityAdaptationBySide ??= new Dictionary<string, float>();
            float step = 60f / 60000f; // 每 60 tick = 0.001 游戏日
            float baseTheta = Mathf.Max(0f, BodyFluidSettings.adaptationTheta);
            float baseOmega = Mathf.Max(0f, BodyFluidSettings.adaptationOmega);
            TissueAdaptationExternalMods.GetThetaOmegaMultipliers(p, out float extT, out float extO);
            baseTheta *= extT;
            baseOmega *= extO;
            if (Find.TickManager.TicksGame < gatherAdaptBiasUntilTick)
                baseTheta *= gatherAdaptThetaMult;
            bool breastLocked = BodyFluid.RJW.RjwBondageHelper.IsBreastChastityLocked(p);
            float sumAdapt = 0f;
            for (int i = 0; i < tickEntries.Count; i++)
            {
                var e = tickEntries[i];
                if (string.IsNullOrEmpty(e.Key)) continue;
                float curAdapt = capacityAdaptationBySide.TryGetValue(e.Key, out float av) ? av : 0f;
                float sideEffMax = Mathf.Max(0.01f, e.Capacity + curAdapt);
                float sideP = Mathf.Clamp01(GetFullnessForKey(e.Key) / sideEffMax);
                float theta = baseTheta;
                if (breastLocked && sideP >= 0.85f) theta *= 1.4f;
                curAdapt += step * (theta * Mathf.Max(sideP - 0.85f, 0f) - baseOmega * (1f - sideP));
                curAdapt = Mathf.Clamp(curAdapt, 0f, GetAdaptationCapacityCap(e.Capacity));
                capacityAdaptationBySide[e.Key] = curAdapt;
                sumAdapt += curAdapt;
            }
            capacityAdaptation = Mathf.Clamp(sumAdapt, 0f, GetAdaptationCapacityCap(baseMax));
        }
        maxFullness = baseMax + capacityAdaptation;
        RefreshLactationFoodMaxBonus();
        float tickAdaptMult = GetAdaptationCapacityMultiplier(baseMax);
        ClampBreastFullnessToStretchCaps(tickEntries, tickAdaptMult);

        if (p.IsHashIntervalTick(120, delta))
            UpdateHealthHediffs();

        if (!producing)
        {
            // 非殖民地 Active 仍可能泌乳（商队）；仅断奶或关开关时清 Force
            if (!p.IsLactating() || !BodyFluidSettings.enableRjwBreastVisualSync || !BodyFluidSettings.rjwBreastSizeEnabled)
                BodyFluid.RJW.RJWBreastVisualSync.ClearOwnedForces(this, dirty: true);
            BreastSideSync.Sync(this, tickEntries);
            return;
        }
        // LOD：非当前地图每 300 tick 跑一次池，步进按实际间隔缩放，避免欠产。见 记忆库/要点.md
        bool onCurrentMap = p.MapHeld == null || p.MapHeld == Find.CurrentMap;
        if (onCurrentMap)
            UpdateMilkPools(60, tickEntries, tickAdaptMult);
        else if (p.IsHashIntervalTick(300, delta))
            UpdateMilkPools(300, tickEntries, tickAdaptMult);
    }

}
