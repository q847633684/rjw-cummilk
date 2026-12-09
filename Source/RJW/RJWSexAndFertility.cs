using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;

namespace MilkCum.RJW;

/// <summary>哺乳后性行为额外满足 Need_Sex；泌乳期怀孕概率乘数；性互动中泌乳状态（Thought）。3.2：性行为后可选增加少量泌乳池进水。</summary>
public static class RJWSexAndFertility
{
    private const float SexSatisfactionBonusAfterNursing = 0.06f;

    /// <summary>3.2：性行为后为泌乳者增加少量池进水（若设置开启）。会抬 L，默认关。</summary>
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
                // 生理性刺激：不乘催乳素药物耐受，仅种族倍率
                float deltaS = EqualMilkingSettings.rjwSexLactationBoostDeltaS * EqualMilkingSettings.GetRaceDrugDeltaSMultiplier(pawn);
                comp.AddFromDrug(deltaS);
                break;
            }
        }
    }

    /// <summary>性行为后仅抬各乳侧喷乳反射 R（不改 L）；需 rjwSexBoostLetdown + enableLetdownReflex。</summary>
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
}

/// <summary>挂 SexUtility.Aftersex（完事）；若无此 API 则回退 End。</summary>
[HarmonyPatch]
public static class SexAftersexOrEnd_Patch
{
    static System.Reflection.MethodBase TargetMethod()
    {
        var after = AccessTools.Method(AccessTools.TypeByName("rjw.SexUtility"), "Aftersex", new[] { AccessTools.TypeByName("rjw.SexProps") })
            ?? AccessTools.Method(AccessTools.TypeByName("rjw.SexUtility"), "Aftersex");
        if (after != null) return after;
        var t = AccessTools.TypeByName("rjw.JobDriver_SexBaseInitiator");
        return t == null ? null : AccessTools.Method(t, "End");
    }

    static void ApplyForPair(Pawn initiator, Pawn partner)
    {
        if (initiator == null) return;
        RJWSexAndFertility.GiveSexSatisfactionAfterNursing(initiator);
        if (partner != null) RJWSexAndFertility.GiveSexSatisfactionAfterNursing(partner);
        RJWSexAndFertility.ApplyPostSexLactationBoost(initiator);
        if (partner != null) RJWSexAndFertility.ApplyPostSexLactationBoost(partner);
        RJWSexAndFertility.ApplyPostSexLetdownBoost(initiator);
        if (partner != null) RJWSexAndFertility.ApplyPostSexLetdownBoost(partner);
        if (EqualMilkingSettings.rjwLactatingInSexDescriptionEnabled && EMDefOf.EM_HadSexWhileLactating != null)
        {
            if (initiator.needs?.mood?.thoughts?.memories != null && initiator.IsInLactatingState())
                initiator.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_HadSexWhileLactating);
            if (partner?.needs?.mood?.thoughts?.memories != null && partner.IsInLactatingState())
                partner.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_HadSexWhileLactating);
        }
    }

    [HarmonyPostfix]
    static void Postfix(object __instance, object __0 = null)
    {
        Pawn initiator = null;
        Pawn partner = null;
        object props = __0 ?? __instance;
        if (props != null && props is not Verse.AI.JobDriver)
        {
            var t = props.GetType();
            initiator = AccessTools.Field(t, "pawn")?.GetValue(props) as Pawn
                ?? AccessTools.Property(t, "pawn")?.GetValue(props) as Pawn;
            partner = AccessTools.Field(t, "partner")?.GetValue(props) as Pawn
                ?? AccessTools.Property(t, "partner")?.GetValue(props) as Pawn;
        }
        else if (__instance is Verse.AI.JobDriver driver)
        {
            initiator = driver.pawn;
            partner = AccessTools.Property(driver.GetType(), "Partner")?.GetValue(driver) as Pawn;
        }
        ApplyForPair(initiator, partner);
    }
}

[HarmonyPatch]
public static class PawnCapacityWorker_Fertility_Lactating_Patch
{
    static System.Reflection.MethodBase TargetMethod()
    {
        return AccessTools.Method(AccessTools.TypeByName("rjw.PawnCapacityWorker_Fertility"), "CalculateCapacityLevel");
    }

    [HarmonyPostfix]
    static void Postfix(HediffSet diffSet, ref float __result)
    {
        Pawn pawn = diffSet?.pawn;
        if (pawn == null || __result <= 0f) return;
        if (!pawn.IsInLactatingState()) return;
        // 写实：阶段 fertilityFactor 已是 0.05，生育属性会带上它。这里再乘会变成约 4%。
        if (EqualMilkingSettings.LactationFertilityUsesVanillaFactor) return;
        float factor = Mathf.Clamp01(EqualMilkingSettings.rjwLactationFertilityFactor);
        __result *= factor;
    }
}
