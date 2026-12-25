using System.Collections.Generic;
using MilkCum.Core;
using Cumpilation;
using Cumpilation.Common;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>
/// 阶段二真实生理后果：感染/羞耻/受孕压制/癖好反转/洁癖加倍/半同化过渡。
/// 只改心情与风险，不篡改未乳胶化部位的物理封堵规则。
/// </summary>
public static class FluidPhysiologyUtility
{
    // 每游戏日基础感染掷骰机会（再乘腔室/液体/同化修正）
    const float InfectionChancePerDayMilkWomb = 0.18f;
    const float InfectionChancePerDayMilkBladder = 0.12f;
    const float InfectionChancePerDayMilkAnus = 0.06f;
    const float InfectionChancePerDayUrineWomb = 0.28f;
    const float InfectionChancePerDayUrineAnus = 0.16f;
    const float InfectionChancePerDayUrineBladder = 0.02f;
    const float InfectionChancePerDayGirlCumBladder = 0.03f;
    const float InfectionChancePerDaySemenBladder = 0.08f;

    public static void TickConsequences(Pawn pawn, HediffComp_FluidInfusion comp, int delta)
    {
        if (pawn?.health == null || comp?.entries == null || comp.entries.Count == 0 || delta <= 0)
            return;

        float dayFrac = delta / 60000f;
        float partProgress = FluidInfusionUtility.GetChamberAssimilation(pawn, comp.Chamber);
        bool fully = FluidInfusionUtility.IsFullyAssimilated(pawn) || partProgress >= 0.999f;
        float severity = comp.parent?.Severity ?? 0f;

        // 完全乳胶化：彻底免疫刺激感染；仅保留容量压力（已在 severity/移速里）
        if (fully)
        {
            TickTraitMoods(pawn, comp, severity, partProgress, fully: true);
            return;
        }

        float riskMult = InfectionRiskMultiplier(partProgress) * MilkCum.RJW.RJWSexPartExtensions.GetChamberInfectionRiskMult(pawn, comp.Chamber);
        float painMoodMult = PainMoodMultiplier(partProgress);

        TryInfectionRolls(pawn, comp, dayFrac, riskMult);
        ApplyFertilitySuppression(pawn, comp);
        TickTraitMoods(pawn, comp, severity, partProgress, fully: false, painMoodMult);
        TryCleanlinessPenalty(pawn, comp, dayFrac, riskMult);
    }

    static float InfectionRiskMultiplier(float partProgress)
    {
        // 未乳胶化 1.0；部分乳胶化大幅降低；接近完全时近零
        if (partProgress <= 0.05f) return 1f;
        if (partProgress >= 0.999f) return 0f;
        // 30%~80% 半同化区间：从 ~0.7 降到 ~0.15
        return Mathf.Lerp(0.85f, 0.08f, Mathf.InverseLerp(0.05f, 0.95f, partProgress));
    }

    static float PainMoodMultiplier(float partProgress)
    {
        // 半同化 30%~80%：从抗拒疼痛过渡到轻度适应/依赖
        if (partProgress < 0.30f) return 1f;
        if (partProgress > 0.80f) return 0.25f;
        return Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(0.30f, 0.80f, partProgress));
    }

    static void TryInfectionRolls(Pawn pawn, HediffComp_FluidInfusion comp, float dayFrac, float riskMult)
    {
        if (riskMult <= 0.001f || dayFrac <= 0f) return;
        if (pawn.health?.hediffSet == null) return;

        float chance = 0f;
        for (int i = 0; i < comp.entries.Count; i++)
        {
            var e = comp.entries[i];
            if (e == null || e.amount <= 0.05f) continue;
            if (e.kind == InfusedFluidKind.LivingLatex) continue; // 零感染
            chance += BaseInfectionChancePerDay(comp.Chamber, e.kind) * e.amount * dayFrac * riskMult;
        }
        if (chance <= 0f) return;
        chance = Mathf.Clamp(chance, 0f, 0.35f);
        if (!Rand.Chance(chance)) return;

        // 轻量：挂原版 WoundInfection 或模组已有刺激 hediff；找不到则记忆羞耻
        HediffDef infect = DefDatabase<HediffDef>.GetNamedSilentFail("WoundInfection")
            ?? DefDatabase<HediffDef>.GetNamedSilentFail("Infection");
        BodyPartRecord part = FluidInfusionUtility.FindPart(pawn, comp.Chamber);
        if (infect != null && part != null)
        {
            Hediff existing = null;
            var hediffs = pawn.health.hediffSet.hediffs;
            for (int hi = 0; hi < hediffs.Count; hi++)
            {
                if (hediffs[hi].def == infect && hediffs[hi].Part == part)
                {
                    existing = hediffs[hi];
                    break;
                }
            }
            if (existing == null)
            {
                Hediff h = HediffMaker.MakeHediff(infect, pawn, part);
                h.Severity = 0.05f;
                pawn.health.AddHediff(h, part);
            }
            else
            {
                existing.Severity = Mathf.Min(0.6f, existing.Severity + 0.03f);
            }
        }

        TryGainMemory(pawn, MilkCumDefOf.MilkCum_FluidInfusionIrritation);
    }

    /// <summary>供 UI 只读展示：当前腔室每日感染风险估算（完全乳胶化/纯活体乳胶返回 0）。</summary>
    public static float EstimateInfectionChancePerDay(Pawn pawn, HediffComp_FluidInfusion comp)
    {
        if (pawn == null || comp?.entries == null || comp.entries.Count == 0) return 0f;
        float partProgress = FluidInfusionUtility.GetChamberAssimilation(pawn, comp.Chamber);
        if (FluidInfusionUtility.IsFullyAssimilated(pawn) || partProgress >= 0.999f) return 0f;
        float riskMult = InfectionRiskMultiplier(partProgress) * MilkCum.RJW.RJWSexPartExtensions.GetChamberInfectionRiskMult(pawn, comp.Chamber);
        if (riskMult <= 0.001f) return 0f;
        float chance = 0f;
        for (int i = 0; i < comp.entries.Count; i++)
        {
            var e = comp.entries[i];
            if (e == null || e.amount <= 0.05f || e.kind == InfusedFluidKind.LivingLatex) continue;
            chance += BaseInfectionChancePerDay(comp.Chamber, e.kind) * e.amount * riskMult;
        }
        return Mathf.Clamp(chance, 0f, 0.35f);
    }

    static float BaseInfectionChancePerDay(FluidInfusionChamber chamber, InfusedFluidKind kind)
    {
        return (chamber, kind) switch
        {
            (FluidInfusionChamber.Womb, InfusedFluidKind.Milk) => InfectionChancePerDayMilkWomb,
            (FluidInfusionChamber.Bladder, InfusedFluidKind.Milk) => InfectionChancePerDayMilkBladder,
            (FluidInfusionChamber.Anus, InfusedFluidKind.Milk) => InfectionChancePerDayMilkAnus,
            (FluidInfusionChamber.Womb, InfusedFluidKind.Urine) => InfectionChancePerDayUrineWomb,
            (FluidInfusionChamber.Anus, InfusedFluidKind.Urine) => InfectionChancePerDayUrineAnus,
            (FluidInfusionChamber.Bladder, InfusedFluidKind.Urine) => InfectionChancePerDayUrineBladder,
            (FluidInfusionChamber.Bladder, InfusedFluidKind.GirlCum) => InfectionChancePerDayGirlCumBladder,
            (FluidInfusionChamber.Bladder, InfusedFluidKind.Cum) => InfectionChancePerDaySemenBladder,
            (FluidInfusionChamber.Womb, InfusedFluidKind.GirlCum) => 0.01f,
            _ => 0f,
        };
    }

    /// <summary>血肉子宫：乳汁临时压低受孕；尿液强压制。通过灌注 hediff severity 上的动态乘数查询。</summary>
    public static float GetFertilityFactor(Pawn pawn)
    {
        if (pawn == null) return 1f;
        if (FluidInfusionUtility.IsFullyAssimilated(pawn)) return 1f;
        var womb = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb);
        if (womb == null || womb.TotalAmount <= 0.05f) return 1f;

        float factor = 1f;
        for (int i = 0; i < womb.entries.Count; i++)
        {
            var e = womb.entries[i];
            if (e == null || e.amount <= 0f) continue;
            if (e.kind == InfusedFluidKind.Urine)
                factor = Mathf.Min(factor, Mathf.Lerp(1f, 0.15f, e.amount));
            else if (e.kind == InfusedFluidKind.Milk)
                factor = Mathf.Min(factor, Mathf.Lerp(1f, 0.55f, e.amount));
            else if (e.kind == InfusedFluidKind.GirlCum && e.amount > 0.6f)
                factor = Mathf.Min(factor, 0.9f); // 大剂量轻微稀释
        }
        return Mathf.Clamp(factor, 0.05f, 1f);
    }

    static void ApplyFertilitySuppression(Pawn pawn, HediffComp_FluidInfusion comp)
    {
        // 不再修改全局共享的 HediffStage.fertilityFactor（会污染全图同阶段小人），改由 GetFertilityFactor 按个体查询
    }

    static void TickTraitMoods(Pawn pawn, HediffComp_FluidInfusion comp, float severity, float partProgress, bool fully, float painMoodMult = 1f)
    {
        if (pawn?.needs?.mood?.thoughts?.memories == null) return;
        if (severity < FluidInfusionUtility.FullMin) return;

        bool likes = FluidUtility.LikesCumflation(pawn) || MilkCum.RJW.RJWSexPartExtensions.IsDemonPawn(pawn);
        painMoodMult *= MilkCum.Milk.Data.RjwOrificeMath.ComputeFeelingBrokenResistMult(MilkCum.RJW.RJWSexPartExtensions.GetFeelingBrokenSeverity(pawn));
        if (MilkCum.RJW.RJWSexPartExtensions.IsDesignatedComfortOrBreeding(pawn))
            painMoodMult *= 0.75f;
        TraitDef masochistTrait = DefDatabase<TraitDef>.GetNamedSilentFail("Masochist");
        bool masochist = masochistTrait != null && pawn.story?.traits?.HasTrait(masochistTrait) == true;
        bool germaphobe = HasCleanlinessObsession(pawn);

        bool hasUrine = false;
        bool hasSemenBladder = false;
        bool hasForeign = false;
        for (int i = 0; i < comp.entries.Count; i++)
        {
            var e = comp.entries[i];
            if (e == null || e.amount <= 0.05f) continue;
            if (e.kind == InfusedFluidKind.Urine) hasUrine = true;
            if (e.kind == InfusedFluidKind.Cum && comp.Chamber == FluidInfusionChamber.Bladder
                && !CatheterLinkUtility.IsMutualPartnerSemen(pawn, e.sourceProducer)) hasSemenBladder = true;
            if (e.kind != InfusedFluidKind.LivingLatex) hasForeign = true;
        }

        // 喜好膨胀：子宫/后庭胀满负面反转为享受
        if (likes && (comp.Chamber == FluidInfusionChamber.Womb || comp.Chamber == FluidInfusionChamber.Anus))
        {
            TryGainMemory(pawn, MilkCumDefOf.MilkCum_EnjoysFluidFullness);
            return;
        }

        // 受虐狂：憋痛/灼热反转
        if (masochist && hasForeign)
        {
            TryGainMemory(pawn, MilkCumDefOf.MilkCum_MasochistFluidExcitement);
            return;
        }

        if (hasSemenBladder)
        {
            TryGainMemory(pawn, MilkCumDefOf.MilkCum_FluidInfusionIrritation);
            try { MilkCum.Compat.DubsBadHygieneCompat.TryAddBladderPressure(pawn, 0.04f); } catch { }
        }

        if (fully) return;

        // 普通负面：尿液羞耻与胀满不适独立结算，避免洁癖在膀胱满胀时被截胡（洁癖最多叠 2 次）
        bool urineShameHandled = false;
        if (hasUrine && (comp.Chamber == FluidInfusionChamber.Womb || comp.Chamber == FluidInfusionChamber.Anus))
        {
            ThoughtDef shame = MilkCumDefOf.MilkCum_FluidUrineShame;
            TryGainMemory(pawn, shame);
            if (germaphobe)
                TryGainMemory(pawn, shame);
            urineShameHandled = true;
        }
        else if (germaphobe && hasUrine)
        {
            TryGainMemory(pawn, MilkCumDefOf.MilkCum_FluidUrineShame);
            urineShameHandled = true;
        }

        if (!urineShameHandled && severity >= FluidInfusionUtility.FullMin && hasForeign && painMoodMult > 0.4f)
        {
            TryGainMemory(pawn, MilkCumDefOf.MilkCum_FluidFullnessDiscomfort);
        }
    }

    static bool HasCleanlinessObsession(Pawn pawn)
    {
        if (pawn?.story?.traits == null) return false;
        // 显式洁癖特质；找不到则 false
        TraitDef clean = DefDatabase<TraitDef>.GetNamedSilentFail("CleanlinessObsessed")
            ?? DefDatabase<TraitDef>.GetNamedSilentFail("Germaphobe")
            ?? DefDatabase<TraitDef>.GetNamedSilentFail("Fastidious");
        if (clean != null && pawn.story.traits.HasTrait(clean)) return true;
        // Ideology 纯粹：若有 precept 反感异液，轻判
        return false;
    }

    static void TryCleanlinessPenalty(Pawn pawn, HediffComp_FluidInfusion comp, float dayFrac, float riskMult)
    {
        // 长期佩戴导尿管 + 低卫生：小幅不适记忆
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out _, out _)) return;
        if (riskMult < 0.2f) return;
        if (dayFrac < 0.01f) return;
        if (Rand.Chance(0.15f * dayFrac * riskMult))
            TryGainMemory(pawn, MilkCumDefOf.MilkCum_CatheterHygieneDiscomfort);
    }

    static void TryGainMemory(Pawn pawn, ThoughtDef def)
    {
        if (def == null || pawn?.needs?.mood?.thoughts?.memories == null) return;
        pawn.needs.mood.thoughts.memories.TryGainMemory(def);
    }

    /// <summary>半同化舒适区：30%~80%。低于下限且解锁时触发自主补给倾向。</summary>
    public static bool IsInSemiAssimZone(float progress) => progress >= 0.30f && progress <= 0.80f;

    public static bool NeedsAssimResupply(Pawn pawn, out float progress)
    {
        progress = 0f;
        var assim = FluidInfusionUtilityIsController(pawn);
        if (assim == null) return false;
        progress = assim.cachedOverallProgress;
        if (progress < 0.30f || progress > 0.80f) return false;
        // 快掉出舒适区：接近 30% 下沿
        return progress < 0.38f;
    }

    static HediffComp_LatexAssimilation FluidInfusionUtilityIsController(Pawn pawn)
        => LatexAssimilationSystem.GetController(pawn);
}
