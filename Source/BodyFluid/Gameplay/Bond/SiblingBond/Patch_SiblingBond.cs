using System;
using HarmonyLib;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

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

    [HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillEat), new[]
    {
        typeof(Pawn), typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool),
    })]
    [HarmonyPostfix]
    public static void FluidExclusivity(ref bool __result, Pawn p, Thing food)
        => SiblingBondIngestGate.Apply(ref __result, p, food);

}