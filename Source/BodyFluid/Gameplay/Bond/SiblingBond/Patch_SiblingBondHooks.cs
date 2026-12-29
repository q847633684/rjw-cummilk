using System.Collections.Generic;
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
static class Patch_SiblingBondHooks
{
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    [HarmonyPostfix]
    static void AppendGizmos(Pawn __instance, ref IEnumerable<Gizmo> __result)
    {
        if (__instance == null) return;
        if (!SiblingBondUtility.FeatureEnabled || !__instance.IsColonistPlayerControlled) return;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(__instance, out _)) return;
        var list = new List<Gizmo>(__result ?? System.Array.Empty<Gizmo>());
        foreach (Gizmo g in SiblingBondGizmos.GetGizmos(__instance))
            list.Add(g);
        __result = list;
    }

    [HarmonyPatch(typeof(RJWSexAndFertility), nameof(RJWSexAndFertility.ApplyForPair))]
    [HarmonyPrefix]
    static bool BlockOutsiderSex(Pawn initiator, Pawn partner)
    {
        if (SiblingExclusivityHelper.IsOutsiderBlocked(initiator, partner, SiblingExclusivityHelper.BlockContext.SexInteraction))
        {
            SiblingBondAdultExtrasHelper.NotifyOutsiderMeddle(initiator, partner);
            if (initiator?.IsColonistPlayerControlled == true)
                Messages.Message("BodyFluid.SiblingBond.RejectSexOnlyYou".Translate(), initiator, MessageTypeDefOf.RejectInput);
            return false;
        }
        if (SiblingExclusivityHelper.IsOutsiderBlocked(partner, initiator, SiblingExclusivityHelper.BlockContext.SexInteraction))
        {
            SiblingBondAdultExtrasHelper.NotifyOutsiderMeddle(partner, initiator);
            return false;
        }
        return true;
    }

    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "RandomSelectionWeight")]
    [HarmonyPostfix]
    static void BlockOutsiderRomance(Pawn initiator, Pawn recipient, ref float __result)
    {
        if (__result <= 0f) return;
        if (SiblingExclusivityHelper.IsOutsiderBlocked(initiator, recipient, SiblingExclusivityHelper.BlockContext.Gift))
            __result = 0f;
        if (__result <= 0f) return;
        if (SiblingExclusivityHelper.IsOutsiderBlocked(recipient, initiator, SiblingExclusivityHelper.BlockContext.Gift))
            __result = 0f;
    }

    [HarmonyPatch(typeof(AccessGate), nameof(AccessGate.CanUnlockPart))]
    [HarmonyPrefix]
    static bool MutualLockUnlockGate(Pawn actor, Pawn target, ref bool __result)
    {
        if (actor == null || target == null) return true;
        if (BodyFluid.Lactation.BodyPortResolver.IsBlockedBySiblingMutualLock(actor, target, isEmergency: false))
        {
            __result = false;
            return false;
        }
        return true;
    }

    [HarmonyPatch(typeof(WorkGiver_BreastCare), nameof(WorkGiver_BreastCare.GetPriority))]
    [HarmonyPostfix]
    static void BreastCarePriority(Pawn pawn, TargetInfo t, ref float __result)
    {
        if (t.Thing is Pawn patient)
            __result += SiblingBondUtility.GetCareBonus(pawn, patient);
    }

    [HarmonyPatch(typeof(JobDriver), nameof(JobDriver.EndJobWith))]
    [HarmonyPostfix]
    static void JobEnded(JobDriver __instance, JobCondition condition)
    {
        if (condition != JobCondition.Succeeded) return;
        Pawn worker = __instance.pawn;
        Job job = __instance.job;
        if (worker == null || job == null) return;
        if (job.def == JobDefOf.Rescue && job.targetA.Thing is Pawn rescued)
            SiblingBondSocialHelper.NotifyPartnerRescued(worker, rescued);
        if ((job.def == JobDefOf.TendPatient || job.def == JobDefOf.FeedPatient)
            && job.targetA.Thing is Pawn patient && patient != worker
            && SiblingBondUtility.TryGetAdultSiblingPartner(patient, out Pawn sp) && sp != worker
            && SiblingBondState.GetStage(patient, sp) >= SiblingBondStage.Contracted)
        {
            var ctx = job.def == JobDefOf.TendPatient
                ? SiblingExclusivityHelper.BlockContext.Medical
                : SiblingExclusivityHelper.BlockContext.IngestFluid;
            if (SiblingExclusivityHelper.IsEmergencyBypass(patient, ctx))
                SiblingExclusivityHelper.NoteForcedBypass(patient, worker);
        }
    }
}