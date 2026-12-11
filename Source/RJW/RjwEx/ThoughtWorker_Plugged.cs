using RimWorld;
using Verse;

namespace rjwex;

public class ThoughtWorker_Plugged : ThoughtWorker
{
	protected override ThoughtState CurrentStateInternal(Pawn pawn)
	{
		if (pawn.apparel == null) return ThoughtState.Inactive;

		HediffDef pluggedDef = PluggedHediffUtil.Def;
		if (pluggedDef == null) return ThoughtState.Inactive;

		Hediff hed = pawn.health.hediffSet.GetFirstHediffOfDef(pluggedDef);
		if (hed == null) return ThoughtState.Inactive;

		if (hed.Severity < 0.2f) return ThoughtState.ActiveAtStage(0);
		if (hed.Severity < 0.4f) return ThoughtState.ActiveAtStage(1);
		if (hed.Severity < 0.6f) return ThoughtState.ActiveAtStage(2);
		if (hed.Severity < 0.8f) return ThoughtState.ActiveAtStage(3);
		return ThoughtState.ActiveAtStage(4);
	}
}
