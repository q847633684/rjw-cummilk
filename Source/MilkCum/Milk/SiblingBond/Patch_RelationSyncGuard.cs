using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

[HarmonyPatch]
static class Patch_RelationSyncGuard
{
    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.AddDirectRelation))]
    [HarmonyPostfix]
    static void AddRelation(Pawn ___pawn, PawnRelationDef def, Pawn other)
        => RelationSyncGuard.OnDirectRelationAdded(___pawn, other, def);

    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.RemoveDirectRelation))]
    [HarmonyPostfix]
    static void RemoveRelation(Pawn ___pawn, PawnRelationDef def, Pawn other)
        => RelationSyncGuard.OnDirectRelationRemoved(___pawn, other, def);

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    [HarmonyPostfix]
    static void PawnKilled(Pawn __instance)
        => RelationSyncGuard.OnPawnDied(__instance);
}