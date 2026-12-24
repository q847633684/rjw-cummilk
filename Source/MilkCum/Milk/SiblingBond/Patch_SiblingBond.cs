using System;
using HarmonyLib;
using MilkCum.Milk.Givers;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.SiblingBond;

[HarmonyPatch]
public static class Patch_SiblingBond
{
    [HarmonyPatch(typeof(RJWSexAndFertility), nameof(RJWSexAndFertility.ApplyForPair))]
    [HarmonyPostfix]
    public static void AfterSex(Pawn initiator, Pawn partner)
    {
        if (partner != null)
            SiblingPhysiologyHelper.OnIntimateInteraction(initiator, partner);
    }

    [HarmonyPatch(typeof(WorkGiver_BreastCare), nameof(WorkGiver_BreastCare.GetPriority))]
    [HarmonyPostfix]
    public static void BreastCarePriority(Pawn pawn, TargetInfo t, ref float __result)
    {
        if (t.Thing is Pawn patient)
            __result += SiblingBondUtility.CarePriorityBonus(pawn, patient);
    }

    [HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillEat), new[]
    {
        typeof(Pawn), typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool),
    })]
    [HarmonyPostfix]
    public static void FluidExclusivity(ref bool __result, Pawn p, Thing food)
        => SiblingBondIngestGate.Apply(ref __result, p, food);

}