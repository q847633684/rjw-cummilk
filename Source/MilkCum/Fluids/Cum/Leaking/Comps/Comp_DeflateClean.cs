using System.Collections.Generic;
using Verse;
using Verse.AI;
using RimWorld;
using MilkCum.Fluids.Cum;
using MilkCum.Fluids.Cum.Cumflation;

namespace MilkCum.Fluids.Cum.Leaking;

public class Comp_DeflateClean : ThingComp
{
	private CompProperties_DeflateClean Props => (CompProperties_DeflateClean)props;
	public float deflateRate => Props.deflateRate;

	public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
	{
		if (!MenstruationFluidsCompat.PawnHasAnyDeflatableCumflation(selPawn))
		{
			yield return new FloatMenuOption("EM.DeflateIntoNotInflated".Translate(parent.Label), null);
			yield break;
		}
		yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption("EM.DeflateInto".Translate(parent.Label), delegate
		{
			Job job = JobMaker.MakeJob(DefOfs.DeflateClean, parent);
			selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
		}), selPawn, parent);
	}
}
