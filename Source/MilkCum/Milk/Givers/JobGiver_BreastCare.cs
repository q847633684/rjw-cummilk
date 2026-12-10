using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>自护：满池/炎症时私下轻抚减压。见 记忆库/逻辑.md §12.15。</summary>
public class JobGiver_BreastCare : ThinkNode_JobGiver
{
	protected override Job TryGiveJob(Pawn pawn)
	{
		if (!LactationSocialHelper.Enabled || EMDefOf.EM_BreastCare == null) return null;
		if (!LactationSocialHelper.CanSelfBreastCare(pawn)) return null;
		if (RjwBondageHelper.WearingArmbinder(pawn)) return null;
		if (!BreastAccess.Can(BreastAccessKind.BreastCare, pawn, pawn, out _)) return null;
		if (!pawn.CanReserve(pawn)) return null;
		IntVec3 spot = ExtensionHelper.FindPrivateNursingSpot(pawn, null, pawn.Position);
		Job job = JobMaker.MakeJob(EMDefOf.EM_BreastCare, pawn);
		if (spot.IsValid && spot != pawn.Position)
			job.targetB = spot;
		return job;
	}
}
