using System.Collections.Generic;
using System.Linq;
using Cumpilation.Leaking;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;

using static MilkCum.Milk.Helpers.Categories;

namespace MilkCum.Milk.Helpers;

public static class BreastPoolExtensions
{
    #region Milk
    /// <summary>
    /// RJW 完整 FluidMultiplier（已含 Severity/BodySize/年龄/partFluid）。仅 FullFluidMultiplier 模式用。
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
        catch (System.Exception e)
        {
            Log.WarningOnce($"[MilkCum] GetEffectiveBreastFluidMultiplier failed: {e.Message}", 0x4D434601);
        }
        if (breastHediff.def is HediffDef_SexPart d)
            return ClampFluidMultiplier(d.fluidMultiplier);
        return 1f;
    }

    /// <summary>
    /// SoftSqrt 模式：不含尺寸的流体基倍 = Def.fluidMultiplier × partFluidMultiplier（未钳）。
    /// 尺寸只经 √(cap/ref) 弱同比进入流速。
    /// </summary>
    public static float GetSizeIndependentBreastFluidBaseRaw(Hediff breastHediff)
    {
        if (breastHediff == null) return 1f;
        float defFm = 1f;
        float partFm = 1f;
        try
        {
            if (breastHediff.def is HediffDef_SexPart d)
                defFm = d.fluidMultiplier;
            if (breastHediff is ISexPartHediff isp)
            {
                var comp = isp.GetPartComp();
                // ≥0：含故意为 0；<0（RJW 未初始化 -1）仍当 1，与 Full 读真实 partFluid 对齐
                if (comp != null && comp.partFluidMultiplier >= 0f)
                    partFm = comp.partFluidMultiplier;
            }
        }
        catch (System.Exception e)
        {
            Log.WarningOnce($"[MilkCum] GetSizeIndependentBreastFluidBase failed: {e.Message}", 0x4D434605);
        }
        float product = defFm * partFm;
        return float.IsFinite(product) ? product : 1f;
    }

    /// <summary>SoftSqrt 流体基倍（已 Clamp 0～3）。</summary>
    public static float GetSizeIndependentBreastFluidBase(Hediff breastHediff)
        => ClampFluidMultiplier(GetSizeIndependentBreastFluidBaseRaw(breastHediff));

    /// <summary>按设置模式取流速用的流体分量（SoftSqrt 时尚不含 √；Full 则为完整 FM）。</summary>
    public static float GetBreastFlowFluidComponent(Hediff breastHediff)
    {
        if (MilkCumSettings.breastFlowSizeMode == BreastFlowSizeMode.FullFluidMultiplier)
            return GetEffectiveBreastFluidMultiplier(breastHediff);
        return GetSizeIndependentBreastFluidBase(breastHediff);
    }

    /// <summary>非有限→1；上限 3。下限允许 0（RJW Hydraulic 等 Def.fluidMultiplier=0 表示无流体），勿再抬成 0.1。</summary>
    public static float ClampFluidMultiplier(float raw)
        => Mathf.Clamp(float.IsFinite(raw) ? raw : 1f, 0f, 3f);

    /// <summary>
    /// 静息 Severity：仅当该乳房正由本模 ForceSize 撑大（且无 rjw_genes_no_breasts）时读 baseSize/BodySize 防正反馈；
    /// 其余情况实时读 hediff.Severity（自动兼容第三方 ForceSize 与直接改 Severity 的模组）。
    /// </summary>
    public static float GetRestingBreastSeverity(Hediff breastHediff)
        => GetRestingBreastSeverity(breastHediff, -1);

    /// <summary>带乳房序号重载（供未注册 loadID 的 Hediff 精确判定本模 ForceSize 归属）。</summary>
    public static float GetRestingBreastSeverity(Hediff breastHediff, int breastIndex)
    {
        if (breastHediff == null) return 0f;
        try
        {
            if (breastHediff is ISexPartHediff isp)
            {
                var comp = isp.GetPartComp();
                Pawn p = breastHediff.pawn;
                if (comp != null && p != null)
                {
                    var milk = p.CompMilkCumMilkable();
                    if (comp.HasForcedSize
                        && MilkCum.RJW.RJWBreastVisualSync.IsMilkCumOwnedForce(milk, breastHediff, breastIndex)
                        && !MilkCum.Compat.RjwGenesCompat.HasNoBreastsGene(p))
                    {
                        float body = Mathf.Max(0.01f, p.BodySize);
                        return Mathf.Max(0f, comp.baseSize / body);
                    }
                    return Mathf.Max(0f, breastHediff.Severity);
                }
            }
        }
        catch (System.Exception e)
        {
            Log.WarningOnce($"[MilkCum] GetRestingBreastSeverity failed: {e.Message}", 0x4D434607);
        }
        return Mathf.Max(0f, breastHediff.Severity);
    }

    /// <summary>严格继承 RJW 原版产奶资格判定。</summary>
    public static bool CanBreastHediffLactate(Hediff breastHediff)
        => MilkCum.RJW.RJWBreastTypeProfile.CanRjwBreastLactate(breastHediff);

    /// <summary>读 RJW 原生单侧静息乳房体积（mL）。不微调平胸曲线，仅防负数。</summary>
    public static bool TryGetSingleBreastRestingVolumeMl(
        Pawn pawn,
        Hediff breastHediff,
        int breastIndex,
        out float volumeMl,
        out BreastSize restingBreastSize)
    {
        volumeMl = 0f;
        restingBreastSize = new BreastSize(0f, 0f, 1f);
        if (pawn == null || breastHediff?.def == null) return false;
        float restingSev = GetRestingBreastSeverity(breastHediff, breastIndex);
        float body = Mathf.Max(0.01f, pawn.BodySize);
        if (PartSizeCalculator.Internal.TryGetBreastSize(breastHediff.def, restingSev, body, out restingBreastSize))
        {
            volumeMl = Mathf.Max(0f, restingBreastSize.volume * 1000f);
            return true;
        }
        volumeMl = Mathf.Max(0f, restingSev * BreastVolumeMath.ReferenceSingleBreastVolumeMl * body);
        return false;
    }

    /// <summary>读单侧静息/涨奶后的体积、重量（g）与 RJW 罩杯。</summary>
    public static bool TryGetSingleBreastCurrentMetrics(
        Pawn pawn,
        Hediff breastHediff,
        int breastIndex,
        float milkInSideMl,
        out float restingVolMl,
        out float restingWeightG,
        out float currentWeightG,
        out BreastSize restingBs,
        out BreastSize currentBs)
    {
        restingVolMl = 0f;
        restingWeightG = 0f;
        currentWeightG = 0f;
        restingBs = new BreastSize(0f, 0f, 1f);
        currentBs = restingBs;
        if (pawn == null || breastHediff?.def == null) return false;

        bool ok = TryGetSingleBreastRestingVolumeMl(pawn, breastHediff, breastIndex, out restingVolMl, out restingBs);
        bool lactating = pawn.IsLactating();
        float clampedMilk = Mathf.Max(0f, milkInSideMl);
        restingWeightG = BreastVolumeMath.ComputeSingleSideWeightGrams(restingVolMl, 0f, lactating);
        currentWeightG = BreastVolumeMath.ComputeSingleSideWeightGrams(restingVolMl, clampedMilk, lactating);
        currentBs = restingBs;

        if (ok && clampedMilk > 1f)
        {
            float body = Mathf.Max(0.01f, pawn.BodySize);
            float targetLiters = (restingVolMl + clampedMilk) / 1000f;
            if (PartSizeCalculator.Inversion.TryInvertBreastVolume(breastHediff.def, targetLiters, body, out _, out BreastSize inverted))
                currentBs = inverted;
        }
        return ok;
    }

    /// <summary>解析 RJW 原生默认奶种：非 Milk 特殊体液优先，其次异种移植原主种族奶种。</summary>
    public static ThingDef ResolveRjwDefaultMilkDef(Pawn pawn, Hediff breastHediff)
    {
        if (breastHediff is not ISexPartHediff isp) return null;
        var comp = isp.GetPartComp();
        if (comp == null) return null;

        if (comp.Fluid != null && comp.Fluid.defName != "Milk" && comp.Fluid.consumable != null)
            return comp.Fluid.consumable;

        if (comp.isTransplant
            && !string.IsNullOrEmpty(comp.originalOwnerRace)
            && comp.originalOwnerRace != pawn?.def?.defName)
        {
            ThingDef donorRace = DefDatabase<ThingDef>.GetNamedSilentFail(comp.originalOwnerRace);
            if (donorRace != null)
            {
                ThingDef donorMilk = donorRace.GetCompProperties<CompProperties_Milkable>()?.milkDef;
                if (donorMilk != null)
                    return donorMilk;
                if (donorRace.race?.Humanlike == true)
                {
                    var prod = MilkCumSettings.GetDefaultMilkProduct(donorRace);
                    if (!string.IsNullOrEmpty(prod?.milkTypeDefName))
                    {
                        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(prod.milkTypeDefName);
                        if (def != null) return def;
                    }
                }
            }
        }
        return null;
    }

    /// <summary>是否免疫 RJW 年龄产奶衰减（高科技义体胸 / Ageless 基因 / 胸部乳胶同化 ≥ 80%）。</summary>
    public static bool IsBreastAgingImmune(Pawn pawn, BreastTraitProfile trait)
    {
        if (trait.ImmuneToMastitis) return true;
        if (pawn == null) return false;
        if (pawn.genes != null)
        {
            GeneDef ageless = DefDatabase<GeneDef>.GetNamedSilentFail("Ageless");
            if (ageless != null && pawn.genes.HasActiveGene(ageless))
                return true;
        }
        if (FluidInfusionUtility.GetPartAssimilation(pawn, AccessGatePart.Breasts) >= 0.80f)
            return true;
        return false;
    }

    /// <summary>触发 RJW 隐私“已发现”标记（挤奶/吸奶/穿戴或操作泵/纳米衣）。</summary>
    public static void DiscoverBreasts(Pawn pawn)
    {
        var list = pawn?.GetBreastList();
        if (list == null || list.Count == 0) return;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is ISexPartHediff isp && isp.GetPartComp() is { discovered: false } comp)
                comp.discovered = true;
        }
    }

    /// <summary>RJW 隐私设置下乳房是否尚未被发现。</summary>
    public static bool AreBreastsHiddenByRjwPrivacy(Pawn pawn)
    {
        if (pawn == null) return false;
        if (RJWSettings.ShowRjwParts == RJWSettings.ShowParts.Hide) return true;
        if (RJWSettings.ShowRjwParts != RJWSettings.ShowParts.Known) return false;
        if (pawn.IsDesignatedHero() && pawn.IsHeroOwner()) return false;
        var list = pawn.GetBreastList();
        if (list == null || list.Count == 0) return false;
        bool anyPart = false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is not ISexPartHediff isp) continue;
            var comp = isp.GetPartComp();
            if (comp == null) continue;
            anyPart = true;
            if (comp.discovered) return false;
        }
        return anyPart;
    }

    /// <summary>是否穿着闭合的活性纳米紧身衣为胸部提供物理托护。</summary>
    public static bool HasNanoBreastSupport(Pawn pawn)
    {
        if (pawn == null) return false;
        var nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Breasts);
        return nano != null && nano.BodyForm != NanoBodyForm.None && !nano.OpenBreasts;
    }

    /// <summary>读容量用的虚拟 Severity：纯静息基准（旧版泌乳期虚拟 +0.15 已停用）。</summary>
    public static float GetLactatingBreastSeverityVirtual(Pawn pawn, Hediff breastHediff)
        => GetLactatingBreastSeverityVirtual(pawn, breastHediff, -1);

    /// <summary>带乳房序号重载，供池枚举实时传入序号。</summary>
    public static float GetLactatingBreastSeverityVirtual(Pawn pawn, Hediff breastHediff, int breastIndex)
    {
        if (breastHediff == null) return 0f;
        return GetRestingBreastSeverity(breastHediff, breastIndex);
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
    /// <summary>左池/右池容量：与 GetBreastPoolEntries 同源（含不对称），按 IsLeft 汇总。</summary>
    private static void GetBreastCapacityFactors(Pawn pawn, out float leftFactor, out float rightFactor)
    {
        leftFactor = 0f;
        rightFactor = 0f;
        if (pawn == null) return;
        try
        {
            GetBreastPoolEntries(pawn, CapacityFactorScratch);
            if (CapacityFactorScratch.Count == 0) return;
            for (int i = 0; i < CapacityFactorScratch.Count; i++)
            {
                var e = CapacityFactorScratch[i];
                if (e.IsLeft) leftFactor += e.Capacity;
                else rightFactor += e.Capacity;
            }
        }
        catch (System.Exception e)
        {
            Log.WarningOnce($"[MilkCum] GetBreastCapacityFactors failed: {e.Message}", 0x4D434602);
        }
    }

    static readonly List<BreastPoolEntry> ExistenceQueryScratch = new(4);
    static readonly List<BreastPoolEntry> CapacityFactorScratch = new(8);
    static readonly List<BreastPoolEntry> FlowMultScratch = new(8);
    static readonly List<BreastPoolEntry> PressureSideScratch = new(8);
    static readonly List<BreastPoolEntry> AggregatePoolScratch = new(12);
    static readonly List<BreastPoolEntry> PartPoolScratch = new(12);

    /// <summary>是否存在可泌乳乳池条目（不分配新 List）。</summary>
    public static bool HasBreastPoolEntries(this Pawn pawn)
    {
        if (pawn == null) return false;
        GetBreastPoolEntries(pawn, ExistenceQueryScratch);
        return ExistenceQueryScratch.Count > 0;
    }

    /// <summary>按单乳枚举池条目（虚拟左右池，不修改 Hediff）。设计前提：泌乳逻辑仅在「胸部部位有乳房」时进行；无乳房则空列表。关 RJW 尺寸时每对固定容量 0.5、流体倍率 1。见 记忆库/要点.md、记忆库/逻辑.md。</summary>
    public static List<BreastPoolEntry> GetBreastPoolEntries(this Pawn pawn)
    {
        var result = new List<BreastPoolEntry>();
        FillBreastPoolEntries(pawn, result);
        return result;
    }

    /// <summary>把池条目写入调用方列表，供 tick 复用，避免每步新建 List。</summary>
    public static void GetBreastPoolEntries(this Pawn pawn, List<BreastPoolEntry> result)
    {
        if (result == null) return;
        result.Clear();
        FillBreastPoolEntries(pawn, result);
    }

    static void FillBreastPoolEntries(Pawn pawn, List<BreastPoolEntry> result)
    {
        if (pawn == null || result == null) return;
        try
        {
            var list = pawn.GetBreastList();
            if (list == null || list.Count == 0) return;
            var milk = pawn.CompMilkCumMilkable();
            bool missingLeft = pawn.IsBreastSideMissing(isLeft: true);
            bool missingRight = pawn.IsBreastSideMissing(isLeft: false);
            float storageRatio = MilkCumSettings.rjwBreastStorageRatio;
            bool useRjwSize = MilkCumSettings.rjwBreastSizeEnabled;
            float geneCap = pawn.GetBreastCapacityMultiplierFromGenes();
            float refSingleMilkMl = BreastVolumeMath.ComputeSingleSideStorageMl(BreastVolumeMath.ReferenceSingleBreastVolumeMl, storageRatio);
            float refCap = Mathf.Max(0.01f, BreastVolumeMath.MlToPoolUnits(refSingleMilkMl));
            int currentPair = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var h = list[i];
                if (h?.def == null) continue;
                if (!CanBreastHediffLactate(h)) continue;
                var parentTrait = MilkCum.RJW.RJWBreastTypeProfile.Get(h.def);
                if (parentTrait.ExcludeFromMilkPool) continue;
                string poolKey = BuildStablePoolKey(h, i);
                var sexComp = (h as ISexPartHediff)?.GetPartComp();
                var sexDef = h.def as HediffDef_SexPart;
                float cap;
                float fluid;
                if (useRjwSize)
                {
                    TryGetSingleBreastRestingVolumeMl(pawn, h, i, out float singleVolMl, out _);
                    float singleMilkMl = BreastVolumeMath.ComputeSingleSideStorageMl(singleVolMl, storageRatio);
                    cap = BreastVolumeMath.MlToPoolUnits(singleMilkMl);
                    fluid = GetBreastFlowFluidComponent(h);
                }
                else
                {
                    // 对称双池回退：每对左/右各 0.5 容量、流速倍率 1
                    cap = 0.5f;
                    fluid = 1f;
                }
                // SoftSqrt：尺寸只经 √ 弱同比 + RJW 年龄衰减；FullFluidMultiplier：FM 已含尺寸与年龄
                float mult = fluid;
                if (useRjwSize && MilkCumSettings.breastFlowSizeMode == BreastFlowSizeMode.SoftSqrt)
                {
                    float ratio = Mathf.Max(0f, cap / refCap);
                    float sizeScale = Mathf.Clamp(Mathf.Sqrt(ratio), PoolModelConstants.BreastSizeFlowScaleMin, PoolModelConstants.BreastSizeFlowScaleMax);
                    float ageFactor = BreastVolumeMath.ComputeRjwAgeFactor(
                        SexUtility.ScaleToHumanAge(pawn),
                        IsBreastAgingImmune(pawn, parentTrait));
                    mult = fluid * sizeScale * ageFactor;
                }
                // 原版义体效率加成（partEfficiency）
                if (sexDef?.addedPartProps != null)
                    mult *= BreastVolumeMath.ComputePartEfficiencyFlowMult(sexDef.addedPartProps.partEfficiency);
                // 异体移植磨合期（前 3 天流速 60%→100%，堵塞风险 1.35×→1.0×）
                BreastTraitProfile effectiveTrait = parentTrait;
                if (sexComp != null && sexComp.isTransplant)
                {
                    mult *= BreastVolumeMath.ComputeTransplantFlowMult(true, h.ageTicks);
                    float clogMult = BreastVolumeMath.ComputeTransplantClogMult(true, h.ageTicks);
                    if (Mathf.Abs(clogMult - 1f) > 0.001f)
                    {
                        effectiveTrait = new BreastTraitProfile(
                            excludeFromMilkPool: parentTrait.ExcludeFromMilkPool,
                            immuneToMastitis: parentTrait.ImmuneToMastitis,
                            immuneToClog: parentTrait.ImmuneToClog,
                            allowEngorgedHediff: parentTrait.AllowEngorgedHediff,
                            autoStopWithoutOverflow: parentTrait.AutoStopWithoutOverflow,
                            stretchCapFactor: parentTrait.StretchCapFactor,
                            clogGainMult: parentTrait.ClogGainMult * clogMult,
                            gatherSpeedMult: parentTrait.GatherSpeedMult,
                            overflowSensitivity: parentTrait.OverflowSensitivity,
                            reabsorbEfficiencyOverride: parentTrait.ReabsorbEfficiencyOverride,
                            minQualityFloor: parentTrait.MinQualityFloor,
                            maxQualityCap: parentTrait.MaxQualityCap,
                            lustCatalystMult: parentTrait.LustCatalystMult,
                            mastitisRiskMult: parentTrait.MastitisRiskMult);
                    }
                }
                ThingDef defaultRjwMilkDef = ResolveRjwDefaultMilkDef(pawn, h);
                cap *= geneCap;
                float leftW = 1f;
                if (useRjwSize && MilkCumSettings.enableBreastAsymmetry)
                {
                    int seed = h.loadID >= 0 ? h.loadID : BreastAsymmetryMath.StableSeed(h.def.defName, i);
                    leftW = BreastAsymmetryMath.LeftWeightFromSeed(seed);
                }
                BreastAsymmetryMath.SplitCapacity(cap, leftW, out float capL, out float capR);

                bool addedAny = false;
                if (!missingLeft)
                    addedAny |= TryAddSideEntry(result, pawn, h, milk, poolKey + "_L", true, currentPair, h.loadID, capL, mult, storageRatio, geneCap, effectiveTrait, defaultRjwMilkDef);
                if (!missingRight)
                    addedAny |= TryAddSideEntry(result, pawn, h, milk, poolKey + "_R", false, currentPair, h.loadID, capR, mult, storageRatio, geneCap, effectiveTrait, defaultRjwMilkDef);
                if (addedAny)
                    currentPair++;
            }
        }
        catch (System.Exception e)
        {
            Log.WarningOnce($"[MilkCum] GetBreastPoolEntries failed: {e.Message}", 0x4D434603);
            result.Clear();
        }
    }

    static bool TryAddSideEntry(
        List<BreastPoolEntry> result,
        Pawn pawn,
        Hediff parentHediff,
        CompMilkCumMilkable milk,
        string sideKey,
        bool isLeft,
        int pairIndex,
        int parentLoadId,
        float defaultCap,
        float defaultMult,
        float storageRatio,
        float geneCap,
        BreastTraitProfile parentTrait,
        ThingDef defaultRjwMilkDef)
    {
        BreastSideOverride ov = milk?.GetSideOverride(sideKey);
        BreastTraitProfile sideTrait = parentTrait;
        if (!string.IsNullOrEmpty(ov?.breastTypeDefNameOverride))
        {
            HediffDef ovDef = DefDatabase<HediffDef>.GetNamedSilentFail(ov.breastTypeDefNameOverride);
            if (ovDef != null)
                sideTrait = MilkCum.RJW.RJWBreastTypeProfile.Get(ovDef);
        }
        if (sideTrait.ExcludeFromMilkPool)
            return false;

        float sideCap = defaultCap;
        if (ov != null && ov.sizeOverride >= 0f && pawn != null && parentHediff?.def != null)
        {
            float body = Mathf.Max(0.01f, pawn.BodySize);
            float ovVolMl;
            if (PartSizeCalculator.Internal.TryGetBreastSize(parentHediff.def, ov.sizeOverride, body, out BreastSize ovBs))
                ovVolMl = Mathf.Max(0f, ovBs.volume * 1000f);
            else
                ovVolMl = Mathf.Max(0f, ov.sizeOverride * BreastVolumeMath.ReferenceSingleBreastVolumeMl * body);
            sideCap = BreastVolumeMath.MlToPoolUnits(BreastVolumeMath.ComputeSingleSideStorageMl(ovVolMl, storageRatio)) * geneCap;
        }

        float sideMult = defaultMult;
        if (ov != null && ov.fluidMultOverride >= 0f)
            sideMult = ClampFluidMultiplier(ov.fluidMultOverride);

        ThingDef milkDefOverride = !string.IsNullOrEmpty(ov?.milkDefNameOverride)
            ? DefDatabase<ThingDef>.GetNamedSilentFail(ov.milkDefNameOverride)
            : defaultRjwMilkDef;

        result.Add(new BreastPoolEntry(sideKey, sideCap, sideMult, isLeft, pairIndex, sideTrait, parentLoadId, milkDefOverride));
        return true;
    }

    internal static string BuildStablePoolKey(Hediff breastHediff, int fallbackIndex)
    {
        if (breastHediff == null) return "B_idx_" + fallbackIndex;
        if (breastHediff.loadID >= 0) return "B_" + breastHediff.loadID;
        string partName = breastHediff.Part?.def?.defName;
        string baseKey = !string.IsNullOrEmpty(partName) ? partName : (breastHediff.def?.defName ?? "Breast");
        return baseKey + "_" + fallbackIndex;
    }

    public static bool TryParseParentLoadId(string key, out int loadId)
    {
        loadId = -1;
        if (string.IsNullOrEmpty(key)) return false;
        string pool = GetPoolKeyFromSideKey(key);
        if (string.IsNullOrEmpty(pool) || !pool.StartsWith("B_", System.StringComparison.Ordinal))
            return false;
        return int.TryParse(pool.Substring(2), out loadId) && loadId >= 0;
    }

    public static bool IsLeftSideKey(string sideKey)
        => !string.IsNullOrEmpty(sideKey) && sideKey.EndsWith("_L", System.StringComparison.Ordinal);

    public static bool IsRightSideKey(string sideKey)
        => !string.IsNullOrEmpty(sideKey) && sideKey.EndsWith("_R", System.StringComparison.Ordinal);

    public static Hediff FindBreastHediffBySideKey(this Pawn pawn, string sideKey)
    {
        if (pawn == null || string.IsNullOrEmpty(sideKey)) return null;
        var list = pawn.GetBreastList();
        if (list == null || list.Count == 0) return null;
        if (TryParseParentLoadId(sideKey, out int loadId))
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i]?.loadID == loadId)
                    return list[i];
            }
            return null;
        }
        string poolKey = GetPoolKeyFromSideKey(sideKey);
        int u = poolKey?.LastIndexOf('_') ?? -1;
        if (u >= 0 && int.TryParse(poolKey.Substring(u + 1), out int idx) && idx >= 0 && idx < list.Count)
            return list[idx];
        return null;
    }

    /// <summary>获取侧键对应的真实 BodyPartRecord（优先真实左/右乳叶节点，无叶节点回退父乳房部位/Chest）。</summary>
    public static BodyPartRecord GetPartForSideKey(this Pawn pawn, string sideKey)
    {
        if (pawn == null || string.IsNullOrEmpty(sideKey)) return null;
        if (pawn.HasRealBreastLeafParts())
        {
            if (IsLeftSideKey(sideKey)) return pawn.GetBreastSidePart(isLeft: true);
            if (IsRightSideKey(sideKey)) return pawn.GetBreastSidePart(isLeft: false);
        }
        return pawn.FindBreastHediffBySideKey(sideKey)?.Part ?? pawn.GetBreastOrChestPart();
    }

    /// <summary>规格：乳腺炎/堵塞等健康影响进水流速。返回 1f 减去乳房不适类 hediff 的惩罚（severity×0.5），最小 0.5。part 为 null 时按全身（任一乳腺炎即生效）；part 非空时仅当该部位的乳腺炎生效，对应「哪对乳房的哪一侧」。</summary>
    public static float GetMilkFlowMultiplierFromConditions(this Pawn pawn, BodyPartRecord part = null)
    {
        if (pawn?.health?.hediffSet == null) return 1f;
        if (global::MilkCum.Core.MilkCumDefOf.MilkCum_Mastitis == null) return 1f;
        var mastitis = pawn.health.hediffSet.hediffs.Where(x => x.def == global::MilkCum.Core.MilkCumDefOf.MilkCum_Mastitis);
        Hediff h = part == null ? mastitis.FirstOrDefault() : mastitis.FirstOrDefault(m => m.Part == part);
        if (h == null) return 1f;
        float penalty = h.Severity * 0.5f;
        return Mathf.Clamp(1f - penalty, 0.5f, 1f);
    }

    static bool SideImmuneToMastitis(Pawn pawn, string sideKey)
    {
        var milk = pawn?.CompMilkCumMilkable();
        BreastSideOverride ov = milk?.GetSideOverride(sideKey);
        if (!string.IsNullOrEmpty(ov?.breastTypeDefNameOverride))
        {
            HediffDef ovDef = DefDatabase<HediffDef>.GetNamedSilentFail(ov.breastTypeDefNameOverride);
            if (ovDef != null)
                return MilkCum.RJW.RJWBreastTypeProfile.Get(ovDef).ImmuneToMastitis;
        }
        Hediff h = pawn?.FindBreastHediffBySideKey(sideKey);
        return h?.def != null && MilkCum.RJW.RJWBreastTypeProfile.Get(h.def).ImmuneToMastitis;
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

    /// <summary>指定侧（sideKey，如 poolKey_L）的状态系数；有侧炎集合时仅罚命中侧。</summary>
    public static float GetConditionsForSide(this Pawn pawn, string sideKey)
    {
        if (pawn == null || string.IsNullOrEmpty(sideKey)) return 1f;
        var milk = pawn.CompMilkCumMilkable();
        if (milk != null)
            milk.PruneMastitisInflamedSides();
        if (SideImmuneToMastitis(pawn, sideKey)) return 1f;
        if (milk != null)
        {
            if (milk.MastitisInflamedSides != null && milk.MastitisInflamedSides.Count > 0)
            {
                if (!milk.MastitisInflamedSides.Contains(sideKey)) return 1f;
                if (MilkCumDefOf.MilkCum_Mastitis == null || pawn.health?.hediffSet == null) return 1f;
                BodyPartRecord sidePart = pawn.GetPartForSideKey(sideKey);
                Hediff h = null;
                var hediffs = pawn.health.hediffSet.hediffs;
                for (int hi = 0; hi < hediffs.Count; hi++)
                {
                    Hediff candidate = hediffs[hi];
                    if (candidate.def != MilkCumDefOf.MilkCum_Mastitis) continue;
                    if (sidePart != null && candidate.Part != sidePart) continue;
                    h = candidate;
                    break;
                }
                if (h == null && sidePart == null)
                    h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_Mastitis);
                if (h == null) return 1f;
                float penalty = h.Severity * 0.5f;
                float cond = Mathf.Clamp(1f - penalty, 0.5f, 1f);
                float boost = milk.GetClogReliefBoost(sideKey);
                return Mathf.Clamp(cond * boost, 0.5f, 1.25f);
            }
        }
        BodyPartRecord part = pawn.GetPartForSideKey(sideKey);
        float baseCond = pawn.GetMilkFlowMultiplierFromConditions(part);
        if (milk != null)
            baseCond = Mathf.Clamp(baseCond * milk.GetClogReliefBoost(sideKey), 0.5f, 1.25f);
        baseCond *= EcoSocialHelper.GetArmorClogConditionMult(pawn);
        return Mathf.Clamp(baseCond, 0.5f, 1.25f);
    }

    /// <summary>本 mod / ACI：基因对泌乳流速的倍率；钳制 0.5～1.5。
    /// ACI 与 Biotech/本模泌乳基因簇同乘区互斥（有 ACI 血脉则只乘 ACI）。
    /// RJW-Genes 胸型尺寸与多对胸已通过真实乳房 Severity 与对数自然生效，不再重复叠乘基因倍率。</summary>
    public static float GetMilkFlowMultiplierFromGenes(this Pawn pawn)
    {
        if (pawn?.genes == null || !pawn.RaceProps.Humanlike) return 1f;
        float mult = 1f;
        if (MilkCum.Compat.AciLactationCompat.OccupiesLactationGeneSlot(pawn))
        {
            mult *= MilkCum.Compat.AciLactationCompat.GetFlowMultiplier(pawn);
            return Mathf.Clamp(mult, 0.5f, 1.5f);
        }
        if (MilkCumDefOf.MilkCum_Lactation_Enhanced != null && pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_Lactation_Enhanced))
            mult *= 1.25f;
        if (MilkCumDefOf.MilkCum_Lactation_Poor != null && pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_Lactation_Poor))
            mult *= 0.7f;
        return Mathf.Clamp(mult, 0.5f, 1.5f);
    }

    /// <summary>乳腺炎 MTB 乘数：抗炎拉长、易感缩短；ACI 同乘区互斥。</summary>
    public static float GetMastitisMtbGeneMultiplier(this Pawn pawn)
    {
        if (pawn?.genes == null) return 1f;
        if (MilkCum.Compat.AciLactationCompat.OccupiesLactationGeneSlot(pawn))
            return MilkCum.Compat.AciLactationCompat.GetMastitisMtbMultiplier(pawn);
        if (MilkCumDefOf.MilkCum_Mastitis_Resistant != null && pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_Mastitis_Resistant))
            return 2.5f;
        if (MilkCumDefOf.MilkCum_Mastitis_Prone != null && pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_Mastitis_Prone))
            return 0.45f;
        return 1f;
    }

    /// <summary>挤奶后 R 刺激乘数：敏锐 &gt;1、迟钝 &lt;1。</summary>
    public static float GetLetdownStimulusGeneMultiplier(this Pawn pawn)
    {
        if (pawn?.genes == null) return 1f;
        if (MilkCumDefOf.MilkCum_Letdown_Keen != null && pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_Letdown_Keen))
            return 1.6f;
        if (MilkCumDefOf.MilkCum_Letdown_Dull != null && pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_Letdown_Dull))
            return 0.45f;
        return 1f;
    }

    /// <summary>分娩时 L 初值乘数：哺育型 / 透支型。</summary>
    public static float GetBirthLactationGeneMultiplier(this Pawn pawn)
    {
        if (pawn?.genes == null) return 1f;
        if (MilkCumDefOf.MilkCum_BirthLactation_Nurturing != null && pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_BirthLactation_Nurturing))
            return 1.4f;
        if (MilkCumDefOf.MilkCum_BirthLactation_Depleted != null && pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_BirthLactation_Depleted))
            return 0.55f;
        return 1f;
    }

    /// <summary>耐受增长乘数：稳定催乳素反应基因减缓耐受上升。</summary>
    public static float GetProlactinToleranceGainGeneMultiplier(this Pawn pawn)
    {
        if (pawn?.genes == null || MilkCumDefOf.MilkCum_Low_Prolactin_Tolerance == null) return 1f;
        if (pawn.genes.HasActiveGene(MilkCumDefOf.MilkCum_Low_Prolactin_Tolerance))
            return 0.5f;
        return 1f;
    }

    /// <summary>乳房容量基因倍率（预留扩展点；RJW-Genes 大胸/多对胸已通过真实乳房 Severity 与对数自然生效，不再重复叠乘）。</summary>
    public static float GetBreastCapacityMultiplierFromGenes(this Pawn pawn)
    {
        return 1f;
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
            GetBreastPoolEntries(pawn, FlowMultScratch);
            float sumL = 0f, sumR = 0f;
            for (int i = 0; i < FlowMultScratch.Count; i++)
            {
                var e = FlowMultScratch[i];
                if (e.IsLeft) sumL += e.FlowMultiplier;
                else sumR += e.FlowMultiplier;
            }
            leftMultiplier = sumL;
            rightMultiplier = sumR;
        }
        catch (System.Exception e)
        {
            Log.WarningOnce($"[MilkCum] GetMilkFlowMultipliersFromRJW failed: {e.Message}", 0x4D434604);
        }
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
            int found = -1;
            int matches = 0;
            for (int j = 0; j < list.Count; j++)
            {
                var h = list[j];
                if (h?.def != breastHediff.def || h.Part != breastHediff.Part) continue;
                if (breastHediff.loadID >= 0 && h.loadID == breastHediff.loadID)
                {
                    found = j;
                    matches = 1;
                    break;
                }
                matches++;
                if (found < 0) found = j;
            }
            if (matches == 1) i = found;
        }
        if (i < 0) return null;
        return BuildStablePoolKey(breastHediff, i);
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
        var milkComp = pawn?.CompMilkCumMilkable();
        if (milkComp == null || string.IsNullOrEmpty(sideKey)) return 1f;
        GetBreastPoolEntries(pawn, PressureSideScratch);
        if (PressureSideScratch.Count == 0) return 1f;
        var e = PressureSideScratch.FirstOrDefault(x => x.Key == sideKey);
        if (string.IsNullOrEmpty(e.Key)) return 1f;
        float stretch = e.Capacity * milkComp.GetAdaptationCapacityMultiplier() * e.StretchCapFactor;
        float fullE = milkComp.GetFullnessForKey(sideKey);
        return CompMilkCumMilkable.SidePressureFactor(e.AutoStopWithoutOverflow, fullE, stretch);
    }

    /// <summary>健康页悬停（多乳）：返回该 hediff 对应的所有池条目（1 条为单侧乳，2 条为拆成 _L/_R 的一对），用于显示「左乳：奶量/容量, 右乳：奶量/容量」。</summary>
    public static List<(string key, float fullness, float capacity, bool isLeft)> GetPoolEntriesForBreastHediff(this Pawn pawn, Hediff breastHediff)
    {
        var list = new List<(string key, float fullness, float capacity, bool isLeft)>();
        if (pawn?.CompMilkCumMilkable() == null || breastHediff == null) return list;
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

    /// <summary>健康页悬停（身体部位）：只取该部位上 PairIndex 最小的一对，避免多对混进对总览。</summary>
    public static List<(string key, float fullness, float capacity, bool isLeft)> GetPoolEntriesForBreastPart(this Pawn pawn, BodyPartRecord part)
    {
        if (pawn == null || part == null) return new List<(string key, float fullness, float capacity, bool isLeft)>();
        var breasts = pawn.GetBreastList();
        if (breasts == null || breasts.Count == 0) return new List<(string key, float fullness, float capacity, bool isLeft)>();
        var poolKeys = new HashSet<string>();
        for (int i = 0; i < breasts.Count; i++)
        {
            Hediff h = breasts[i];
            if (h?.Part != part) continue;
            if (MilkCum.RJW.RJWBreastTypeProfile.Get(h.def).ExcludeFromMilkPool) continue;
            string poolKey = pawn.GetPoolKeyForBreastHediff(h);
            if (!string.IsNullOrEmpty(poolKey)) poolKeys.Add(poolKey);
        }
        if (poolKeys.Count == 0) return new List<(string key, float fullness, float capacity, bool isLeft)>();
        GetBreastPoolEntries(pawn, PartPoolScratch);
        int pair = int.MaxValue;
        for (int i = 0; i < PartPoolScratch.Count; i++)
        {
            var e = PartPoolScratch[i];
            if (e.Key == null || !poolKeys.Contains(GetPoolKeyFromSideKey(e.Key))) continue;
            if (e.PairIndex < pair) pair = e.PairIndex;
        }
        if (pair == int.MaxValue) return new List<(string key, float fullness, float capacity, bool isLeft)>();
        int chosen = pair;
        return AggregatePoolPair(pawn, e => e.Key != null && poolKeys.Contains(GetPoolKeyFromSideKey(e.Key)) && e.PairIndex == chosen);
    }

    /// <summary>按谓词汇总左右乳满度/适应后容量，供 Hediff 与 BodyPart 悬停共用。</summary>
    private static List<(string key, float fullness, float capacity, bool isLeft)> AggregatePoolPair(
        Pawn pawn, System.Func<BreastPoolEntry, bool> match)
    {
        var list = new List<(string key, float fullness, float capacity, bool isLeft)>();
        var comp = pawn?.CompMilkCumMilkable();
        if (comp == null || match == null) return list;
        GetBreastPoolEntries(pawn, AggregatePoolScratch);
        if (AggregatePoolScratch.Count == 0) return list;
        float baseMax = 0f;
        for (int i = 0; i < AggregatePoolScratch.Count; i++)
            baseMax += AggregatePoolScratch[i].Capacity;
        float adaptMult = comp.GetAdaptationCapacityMultiplier(baseMax);
        for (int i = 0; i < AggregatePoolScratch.Count; i++)
        {
            var e = AggregatePoolScratch[i];
            if (!match(e)) continue;
            list.Add((e.Key, comp.GetFullnessForKey(e.Key), e.Capacity * adaptMult, e.IsLeft));
        }
        return list;
    }
    #endregion
}
