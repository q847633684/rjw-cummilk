using MilkCum.Core;
using MilkCum.Milk.Helpers;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>自护：满池/炎症时私下轻抚减压。见 记忆库/逻辑.md §12.15。</summary>
public class JobGiver_BreastCare : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled || MilkCumDefOf.MilkCum_BreastCare == null) return null;
        if (!LactationSocialHelper.CanSelfBreastCare(pawn)) return null;
        if (!MilkCum.Milk.Permissions.AccessPolicy.CanUsePort(pawn, pawn, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, out _, needsHands: true)) return null;
        if (!pawn.CanReserve(pawn)) return null;
        IntVec3 spot = NursingSpotHelper.FindPrivateNursingSpot(pawn, null, pawn.Position);
        Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_BreastCare, pawn);
        if (spot.IsValid && spot != pawn.Position)
            job.targetB = spot;
        return job;
    }
}
