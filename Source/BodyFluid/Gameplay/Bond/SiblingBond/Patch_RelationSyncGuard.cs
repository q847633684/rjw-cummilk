using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Bond;

[HarmonyPatch]
static class Patch_RelationSyncGuard
{
    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.AddDirectRelation))]
    [HarmonyPostfix]
    static void AddRelation(Pawn ___pawn, [HarmonyArgument(0)] PawnRelationDef def, [HarmonyArgument(1)] Pawn other)
        => RelationSyncGuard.OnDirectRelationAdded(___pawn, other, def);

    struct ProposalTransitionState
    {
        public bool hadLover;
        public RelationSyncGuard.TransitionSuppression previous;
    }

    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.RemoveDirectRelation),
        new[] { typeof(PawnRelationDef), typeof(Pawn) })]
    [HarmonyPostfix]
    static void RemoveRelation(Pawn ___pawn, [HarmonyArgument(0)] PawnRelationDef def, [HarmonyArgument(1)] Pawn other)
        => RelationSyncGuard.OnDirectRelationRemoved(___pawn, other, def);

    [HarmonyPatch(typeof(MarriageCeremonyUtility), nameof(MarriageCeremonyUtility.Married))]
    [HarmonyPrefix]
    static void MarriedPrefix(Pawn firstPawn, Pawn secondPawn, out RelationSyncGuard.TransitionSuppression __state)
        => __state = RelationSyncGuard.PushTransitionSuppression(firstPawn, secondPawn, PawnRelationDefOf.Fiance);

    [HarmonyPatch(typeof(MarriageCeremonyUtility), nameof(MarriageCeremonyUtility.Married))]
    [HarmonyFinalizer]
    static void MarriedFinalizer(RelationSyncGuard.TransitionSuppression __state)
        => RelationSyncGuard.PopTransitionSuppression(__state);

    [HarmonyPatch(typeof(InteractionWorker_MarriageProposal), nameof(InteractionWorker_MarriageProposal.Interacted))]
    [HarmonyPrefix]
    static void MarriageProposalPrefix(Pawn initiator, Pawn recipient, out ProposalTransitionState __state)
    {
        bool hadLover = initiator?.relations != null && recipient != null
            && initiator.relations.DirectRelationExists(PawnRelationDefOf.Lover, recipient);
        __state = new ProposalTransitionState
        {
            hadLover = hadLover,
            previous = RelationSyncGuard.PushTransitionSuppression(initiator, recipient, PawnRelationDefOf.Lover)
        };
    }

    [HarmonyPatch(typeof(InteractionWorker_MarriageProposal), nameof(InteractionWorker_MarriageProposal.Interacted))]
    [HarmonyFinalizer]
    static void MarriageProposalFinalizer(Pawn initiator, Pawn recipient, ProposalTransitionState __state)
    {
        RelationSyncGuard.PopTransitionSuppression(__state.previous);
        if (__state.hadLover && initiator?.relations != null && recipient != null
            && !initiator.relations.DirectRelationExists(PawnRelationDefOf.Fiance, recipient)
            && !initiator.relations.DirectRelationExists(PawnRelationDefOf.Lover, recipient))
        {
            RelationSyncGuard.OnDirectRelationRemoved(initiator, recipient, PawnRelationDefOf.Lover);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    [HarmonyPostfix]
    static void PawnKilled(Pawn __instance)
        => RelationSyncGuard.OnPawnDied(__instance);
}