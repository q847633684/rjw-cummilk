using HarmonyLib;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Gear;

/// <summary>
/// Unified dispatcher for Pawn_ApparelTracker.Notify_ApparelAdded (replaces 2 separate patches).
/// </summary>
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelAdded))]
public static class Patch_Pawn_ApparelTracker_Notify_ApparelAdded_Unified
{
    [HarmonyPriority(800)]
    public static void Postfix(Pawn ___pawn, Apparel apparel)
    {
        if (apparel?.Wearer != null)
            apparel.BroadcastCompSignal(Comp_HediffApparel.AddHediffsToPawnSignal);

        if (___pawn != null && apparel?.TryGetComp<Comp_LivingLatexSuit>() != null)
            Comp_LivingLatexSuit.SyncPawnLivingLatexHediffs(___pawn);
    }
}

/// <summary>
/// Unified dispatcher for Pawn_ApparelTracker.Notify_ApparelRemoved (replaces 3 separate patches).
/// </summary>
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelRemoved))]
public static class Patch_Pawn_ApparelTracker_Notify_ApparelRemoved_Unified
{
    [HarmonyPriority(800)]
    public static void Postfix(Pawn_ApparelTracker __instance, Pawn ___pawn, Apparel apparel)
    {
        if (apparel != null && apparel.Wearer == null)
            apparel.BroadcastCompSignal(Comp_HediffApparel.RemoveHediffsFromPawnSignal);

        if (___pawn != null && apparel?.TryGetComp<Comp_LivingLatexSuit>() != null)
            Comp_LivingLatexSuit.SyncPawnLivingLatexHediffs(___pawn);

        RjwBondageHelper.OnApparelRemoved(__instance?.pawn ?? ___pawn, apparel);
    }
}
