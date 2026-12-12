using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.RJW;

[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelRemoved))]
public static class Patch_BondageApparelRemoved
{
    [HarmonyPostfix]
    public static void Postfix(Pawn_ApparelTracker __instance, Apparel apparel)
    {
        RjwBondageHelper.OnApparelRemoved(__instance?.pawn, apparel);
    }
}
