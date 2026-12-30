using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyFluid.Bond;

[HarmonyPatch]
static class Patch_SiblingBondHooks
{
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
        if (ModsConfig.BiotechActive
            && (job.def == JobDefOf.TendPatient || job.def == JobDefOf.Rescue)
            && job.targetA.Thing is Pawn caredPatient)
        {
            BodyFluid.ACI.FamilyDailyEventService.OnCareComplete(worker, caredPatient);
            BodyFluid.ACI.FamilyDailyEventService.OnWoundedNearby(worker, caredPatient);
        }
    }
}
