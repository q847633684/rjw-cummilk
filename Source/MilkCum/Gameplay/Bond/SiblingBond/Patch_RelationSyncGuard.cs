using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

[HarmonyPatch]
static class Patch_RelationSyncGuard
{
    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.AddDirectRelation))]
    [HarmonyPostfix]
    static void AddRelation(Pawn ___pawn, [HarmonyArgument(0)] PawnRelationDef def, [HarmonyArgument(1)] Pawn other)
        => RelationSyncGuard.OnDirectRelationAdded(___pawn, other, def);

    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.RemoveDirectRelation),
        new[] { typeof(PawnRelationDef), typeof(Pawn) })]
    [HarmonyPostfix]
    static void RemoveRelation(Pawn ___pawn, [HarmonyArgument(0)] PawnRelationDef def, [HarmonyArgument(1)] Pawn other)
        => RelationSyncGuard.OnDirectRelationRemoved(___pawn, other, def);

    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.RemoveDirectRelation),
        new[] { typeof(DirectPawnRelation) })]
    [HarmonyPostfix]
    static void RemoveDirectRelationObj(Pawn ___pawn, [HarmonyArgument(0)] DirectPawnRelation relation)
    {
        if (relation != null)
            RelationSyncGuard.OnDirectRelationRemoved(___pawn, relation.otherPawn, relation.def);
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    [HarmonyPostfix]
    static void PawnKilled(Pawn __instance)
        => RelationSyncGuard.OnPawnDied(__instance);
}