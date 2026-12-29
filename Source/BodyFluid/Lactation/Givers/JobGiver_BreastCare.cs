using BodyFluid.Core;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>自护：满池/炎症时私下轻抚减压。见 记忆库/逻辑.md §12.15。</summary>
public class JobGiver_BreastCare : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled || BodyFluidDefOf.BodyFluid_BreastCare == null) return null;
        if (!LactationSocialHelper.CanSelfBreastCare(pawn)) return null;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, out _, needsHands: true)) return null;
        if (!pawn.CanReserve(pawn)) return null;
        IntVec3 spot = NursingSpotHelper.FindPrivateNursingSpot(pawn, null, pawn.Position);
        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_BreastCare, pawn);
        if (spot.IsValid && spot != pawn.Position)
            job.targetB = spot;
        return job;
    }
}
