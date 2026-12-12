using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;

namespace MilkCum.RJW;

/// <summary>哺乳后性行为额外满足 Need_Sex；泌乳期怀孕概率乘数；性互动中泌乳状态（Thought）。3.2：性交后可选增加少量泌乳池进水。</summary>
public static class RJWSexAndFertility
{
    private const float SexSatisfactionBonusAfterNursing = 0.06f;

    /// <summary>3.2：性交后为泌乳者增加少量回乳储备 U（若设置开启）。不抬 Severity，默认关。</summary>
    public static void ApplyPostSexLactationBoost(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !EqualMilkingSettings.rjwSexAddsLactationBoost
            || EqualMilkingSettings.rjwSexLactationBoostDeltaS <= 0f) return;
        var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
        if (hediff?.comps == null) return;
        foreach (var c in hediff.comps)
        {
            if (c is HediffComp_EqualMilkingLactating comp)
            {
                // 生理性刺激：不乘催乳素药物耐受，仅种族倍率。只加 U。
                float deltaS = EqualMilkingSettings.rjwSexLactationBoostDeltaS * EqualMilkingSettings.GetRaceDrugDeltaSMultiplier(pawn);
                comp.AddReserveDays(deltaS / 0.5f);
                break;
            }
        }
    }

    /// <summary>性交后仅抬各乳侧喷乳反射 R（不改 L）；需 rjwSexBoostLetdown + enableLetdownReflex。</summary>
    public static void ApplyPostSexLetdownBoost(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !EqualMilkingSettings.rjwSexBoostLetdown
            || !EqualMilkingSettings.enableLetdownReflex) return;
        var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
        var comp = hediff?.TryGetComp<HediffComp_EqualMilkingLactating>();
        if (comp == null) return;
        var entries = pawn.GetBreastPoolEntries();
        if (entries == null) return;
        foreach (var e in entries)
            comp.AddLetdownReflexStimulus(e.Key);
    }

    public static void GiveSexSatisfactionAfterNursing(Pawn pawn)
    {
        if (pawn?.needs == null || !EqualMilkingSettings.rjwSexSatisfactionAfterNursingEnabled) return;
        if (!RJWLustIntegration.WasRecentlyNursed(pawn)) return;
        RJWLustIntegration.AddSexNeed(pawn, SexSatisfactionBonusAfterNursing);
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
        if (EqualMilkingSettings.rjwLactatingInSexDescriptionEnabled && EMDefOf.EM_HadSexWhileLactating != null)
        {
            if (initiator.needs?.mood?.thoughts?.memories != null && initiator.IsInLactatingState())
                initiator.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_HadSexWhileLactating);
            if (partner?.needs?.mood?.thoughts?.memories != null && partner.IsInLactatingState())
                partner.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_HadSexWhileLactating);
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
