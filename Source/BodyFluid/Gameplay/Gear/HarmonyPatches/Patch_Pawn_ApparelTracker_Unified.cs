using HarmonyLib;
using BodyFluid.RJW;
using RimWorld;
using Verse;

namespace BodyFluid.Gear;

/// <summary>
/// Apparel removal hook for non-BodyFluid bondage gear cleanup.
/// BodyFluid comps (Comp_HediffApparel, Comp_LivingLatexSuit, Comp_NanoBodysuit)
/// use native ThingComp.Notify_Equipped / Notify_Unequipped instead.
/// </summary>
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelRemoved))]
public static class Patch_Pawn_ApparelTracker_Notify_ApparelRemoved_Unified
{
    [HarmonyPriority(800)]
    public static void Postfix(Pawn_ApparelTracker __instance, Pawn ___pawn, Apparel apparel)
    {
        RjwBondageHelper.OnApparelRemoved(__instance?.pawn ?? ___pawn, apparel);
    }
}
