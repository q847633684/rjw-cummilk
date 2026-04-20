using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

public class RitualRoleIdeo_MC_Blessee : RitualRole
{
	public override bool AppliesToPawn(Pawn p, out string reason, TargetInfo selectedTarget, LordJob_Ritual ritual = null, RitualRoleAssignments assignments = null, Precept_Ritual precept = null, bool skipReason = false)
	{
		if (!AppliesIfChild(p, out reason, skipReason))
			return false;
		if (!McCattleRitualEligibility.ColonyCanMilk(p))
		{
			if (!skipReason)
				reason = "MC.RitualRole.NotColonist".Translate();
			return false;
		}

		if (!McCattleRitualEligibility.IsExCattleForRitual(p))
		{
			if (!skipReason)
				reason = "MC.RitualRole.NotExCattle".Translate();
			return false;
		}

		if (MilkCumDefOf.MC_CattleBlessing != null && p.health.hediffSet.HasHediff(MilkCumDefOf.MC_CattleBlessing))
		{
			if (!skipReason)
				reason = "MC.RitualRole.AlreadyBlessed".Translate();
			return false;
		}

		reason = null;
		return true;
	}

	public override bool AppliesToRole(Precept_Role role, out string reason, Precept_Ritual ritual = null, Pawn p = null, bool skipReason = false)
	{
		reason = null;
		return false;
	}
}
