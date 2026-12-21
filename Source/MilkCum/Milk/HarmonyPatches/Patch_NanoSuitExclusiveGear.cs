using HarmonyLib;
using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

[HarmonyPatch(typeof(ApparelUtility), nameof(ApparelUtility.CanWearTogether))]
public static class Patch_NanoSuitExclusiveGear_CanWearTogether
{
    public static void Postfix(ThingDef A, ThingDef B, BodyDef body, ref bool __result)
    {
        if (!__result || A == null || B == null) return;
        if (ConflictsWithNanoBuiltIns(A, B) || ConflictsWithNanoBuiltIns(B, A))
            __result = false;
    }

    static bool ConflictsWithNanoBuiltIns(ThingDef nanoCandidate, ThingDef other)
    {
        if (!IsNanoBodysuitDef(nanoCandidate)) return false;
        return IsStandalonePumpOrCatheter(other);
    }

    internal static bool IsNanoBodysuitDef(ThingDef def)
        => def != null && (def == MilkCumDefOf.MilkCum_NanoBodysuit || def.defName == "MilkCum_NanoBodysuit");

    internal static bool IsStandalonePumpOrCatheter(ThingDef def)
    {
        if (def == null) return false;
        string n = def.defName;
        return n == "MilkCum_Catheter"
            || n == "MilkCum_PortableBreastPump"
            || n == "MilkCum_PortableVaginaPump"
            || n == "MilkCum_PortableCumPump";
    }
}

[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Wear))]
public static class Patch_NanoSuitExclusiveGear_Wear
{
    public static bool Prefix(Pawn_ApparelTracker __instance, Apparel newApparel)
    {
        if (newApparel?.def == null || __instance?.pawn == null) return true;
        Pawn pawn = __instance.pawn;
        var worn = __instance.WornApparel;
        if (worn == null) return true;

        bool addingNano = Patch_NanoSuitExclusiveGear_CanWearTogether.IsNanoBodysuitDef(newApparel.def);
        bool addingExclusive = Patch_NanoSuitExclusiveGear_CanWearTogether.IsStandalonePumpOrCatheter(newApparel.def);
        if (!addingNano && !addingExclusive) return true;

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.def == null) continue;
            bool hasNano = Patch_NanoSuitExclusiveGear_CanWearTogether.IsNanoBodysuitDef(ap.def);
            bool hasExclusive = Patch_NanoSuitExclusiveGear_CanWearTogether.IsStandalonePumpOrCatheter(ap.def);
            if ((addingNano && hasExclusive) || (addingExclusive && hasNano))
            {
                // 新旧冲突：先清掉旧设备，再穿上并保留新设备
                __instance.Remove(ap);
                if (ap.Spawned) ap.DeSpawn();
                if (pawn.Map != null)
                    GenPlace.TryPlaceThing(ap, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                else
                    pawn.inventory?.innerContainer?.TryAddOrTransfer(ap);
            }
        }
        return true;
    }
}
