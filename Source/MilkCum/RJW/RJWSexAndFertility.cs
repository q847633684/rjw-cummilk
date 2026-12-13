using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;
using MilkCum.Compat;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;

namespace MilkCum.RJW;

/// <summary>哺乳后性行为额外满足 Need_Sex；泌乳期怀孕概率乘数；性互动中泌乳状态（Thought）。3.2：性交后可选增加少量泌乳池进水；撑大泄压。</summary>
public static class RJWSexAndFertility
{
    private const float SexSatisfactionBonusAfterNursing = 0.06f;
    private const float SexStretchReliefQuirkSexNeed = 0.05f;

    /// <summary>3.2：性交后为泌乳者增加少量回乳储备 U（若设置开启）。不抬 Severity，默认关。</summary>
    public static void ApplyPostSexLactationBoost(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !MilkCumSettings.rjwSexAddsLactationBoost
            || MilkCumSettings.rjwSexLactationBoostDeltaS <= 0f) return;
        var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
        if (hediff?.comps == null) return;
        foreach (var c in hediff.comps)
        {
            if (c is HediffComp_MilkCumLactating comp)
            {
                // 生理性刺激：不乘催乳素药物耐受，仅种族倍率。只加 U。
                float deltaS = MilkCumSettings.rjwSexLactationBoostDeltaS * MilkCumSettings.GetRaceDrugDeltaSMultiplier(pawn);
                comp.AddReserveDays(deltaS / 0.5f);
                break;
            }
        }
    }

    /// <summary>性交后仅抬各乳侧喷乳反射 R（不改 L）；需 rjwSexBoostLetdown + enableLetdownReflex。</summary>
    public static void ApplyPostSexLetdownBoost(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !MilkCumSettings.rjwSexBoostLetdown
            || !MilkCumSettings.enableLetdownReflex) return;
        var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
        var comp = hediff?.TryGetComp<HediffComp_MilkCumLactating>();
        if (comp == null) return;
        var entries = pawn.GetBreastPoolEntries();
        if (entries == null) return;
        foreach (var e in entries)
            comp.AddLetdownReflexStimulus(e.Key);
    }

    public static void GiveSexSatisfactionAfterNursing(Pawn pawn)
    {
        if (pawn?.needs == null || !MilkCumSettings.rjwSexSatisfactionAfterNursingEnabled) return;
        if (!RJWLustIntegration.WasRecentlyNursed(pawn)) return;
        RJWLustIntegration.AddSexNeed(pawn, SexSatisfactionBonusAfterNursing);
    }

    /// <summary>性爱按侧泄撑大余量；不刷新维持窗；抬被扣侧 R；恋乳 quirk 额外满足。</summary>
    public static void TrySexStretchRelief(Pawn pawn)
    {
        if (pawn == null || !MilkCumSettings.enableSexStretchMilkRelief) return;
        if (!pawn.IsInLactatingState()) return;
        var milk = pawn.TryGetComp<CompMilkCumMilkable>();
        if (milk == null) return;
        var drainedKeys = new List<string>(4);
        float drained = milk.DrainStretchOverflowOnly(drainedKeys);
        if (drained <= 1e-4f) return;
        if (MilkCumSettings.enableLetdownReflex && drainedKeys.Count > 0)
            pawn.LactatingHediffWithComps()?.OnGatheredLetdownByKeys(drainedKeys);
        if (QuirksCompat.HasLactationQuirk(pawn))
            RJWLustIntegration.AddSexNeed(pawn, SexStretchReliefQuirkSexNeed);
        RJWBreastVisualSync.Sync(milk);
    }

    static void TryGainLactatingSexMemory(Pawn pawn)
    {
        if (pawn?.needs?.mood?.thoughts?.memories == null || !pawn.IsInLactatingState()) return;
        if (MilkCumDefOf.MilkCum_HadSexWhileLactating == null) return;
        Thought_Memory mem = (Thought_Memory)ThoughtMaker.MakeThought(MilkCumDefOf.MilkCum_HadSexWhileLactating);
        mem.moodPowerFactor = QuirksCompat.MoodFactor(pawn, positive: true);
        pawn.needs.mood.thoughts.memories.TryGainMemory(mem);
    }

    internal static void ApplyForPair(Pawn initiator, Pawn partner)
    {
        if (initiator == null) return;
        GiveSexSatisfactionAfterNursing(initiator);
        if (partner != null) GiveSexSatisfactionAfterNursing(partner);
        ApplyPostSexLactationBoost(initiator);
        if (partner != null) ApplyPostSexLactationBoost(partner);
        ApplyPostSexLetdownBoost(initiator);
        if (partner != null) ApplyPostSexLetdownBoost(partner);
        TrySexStretchRelief(initiator);
        if (partner != null) TrySexStretchRelief(partner);
        if (MilkCumSettings.rjwLactatingInSexDescriptionEnabled)
        {
            TryGainLactatingSexMemory(initiator);
            if (partner != null) TryGainLactatingSexMemory(partner);
        }
    }

    internal static MethodBase FindAftersexMethod()
    {
        var sexProps = AccessTools.TypeByName("rjw.SexProps");
        var sexUtility = AccessTools.TypeByName("rjw.SexUtility");
        if (sexUtility == null) return null;
        if (sexProps != null)
        {
            var m = AccessTools.Method(sexUtility, "Aftersex", new[] { sexProps });
            if (m != null) return m;
        }
        return AccessTools.Method(sexUtility, "Aftersex");
    }

    internal static MethodBase FindSexEndFallbackMethod()
    {
        var t = AccessTools.TypeByName("rjw.JobDriver_SexBaseInitiator");
        return t == null ? null : AccessTools.Method(t, "End");
    }
}

/// <summary>优先挂静态 SexUtility.Aftersex(SexProps)；勿在静态目标上声明 __instance。</summary>
[HarmonyPatch]
public static class SexAftersex_Patch
{
    static bool Prepare() => RJWSexAndFertility.FindAftersexMethod() != null;

    static MethodBase TargetMethod() => RJWSexAndFertility.FindAftersexMethod();

    [HarmonyPostfix]
    static void Postfix(object __0)
    {
        if (__0 == null) return;
        var t = __0.GetType();
        var initiator = AccessTools.Field(t, "pawn")?.GetValue(__0) as Pawn
            ?? AccessTools.Property(t, "pawn")?.GetValue(__0) as Pawn;
        var partner = AccessTools.Field(t, "partner")?.GetValue(__0) as Pawn
            ?? AccessTools.Property(t, "partner")?.GetValue(__0) as Pawn;
        RJWSexAndFertility.ApplyForPair(initiator, partner);
    }
}

/// <summary>无 Aftersex 时回退实例方法 End()；只用 __instance，勿声明 __0。</summary>
[HarmonyPatch]
public static class SexEnd_Fallback_Patch
{
    static bool Prepare()
        => RJWSexAndFertility.FindAftersexMethod() == null
           && RJWSexAndFertility.FindSexEndFallbackMethod() != null;

    static MethodBase TargetMethod() => RJWSexAndFertility.FindSexEndFallbackMethod();

    [HarmonyPostfix]
    static void Postfix(JobDriver __instance)
    {
        if (__instance == null) return;
        var initiator = __instance.pawn;
        var partner = AccessTools.Property(__instance.GetType(), "Partner")?.GetValue(__instance) as Pawn;
        RJWSexAndFertility.ApplyForPair(initiator, partner);
    }
}

[HarmonyPatch]
public static class PawnCapacityWorker_Fertility_Lactating_Patch
{
    static MethodBase TargetMethod()
    {
        return AccessTools.Method(AccessTools.TypeByName("rjw.PawnCapacityWorker_Fertility"), "CalculateCapacityLevel");
    }

    [HarmonyPostfix]
    static void Postfix(HediffSet diffSet, ref float __result)
    {
        Pawn pawn = diffSet?.pawn;
        if (pawn == null || __result <= 0f) return;
        if (!pawn.IsInLactatingState()) return;
        // RJW 只在原版怀孕开启且为人形时，把阶段 fertilityFactor 乘进生育。
        bool stageAlreadyApplied = rjw.RJWPregnancySettings.UseVanillaPregnancy && pawn.RaceProps.Humanlike;
        __result *= LactationPhysiologyHelper.GetRjwLactationFertilityMultiplier(pawn, stageAlreadyApplied);
    }
}
