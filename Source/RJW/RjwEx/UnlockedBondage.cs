using RimWorld;
using Verse;
using rjw;

namespace rjwex;

/// <summary>Unlocked bondage apparel (no Hololock). Ported from rjw-ex.</summary>
public class unlockedable_def : bondage_gear_def
{
}

public class unlocked : bondage_gear
{
}

public class unlockedable_soul : bondage_gear_soul
{
	public override void on_wear(Pawn wearer, Apparel gear)
	{
	}

	public override void on_remove(Apparel gear, Pawn formerWearer)
	{
		Hediff hed = formerWearer.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("Plugged"));
		if (hed != null)
			formerWearer.health.RemoveHediff(hed);
	}
}
