using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

public class RitualRoleIdeo_MC_Rehabilitatee : RitualRole
{
	public override bool AppliesToPawn(Pawn p, out string reason, TargetInfo selectedTarget, LordJob_Ritual ritual = null, RitualRoleAssignments assignments = null, Precept_Ritual precept = null, bool skipReason = false)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
		{
			reason = skipReason ? null : "MC.RitualRole.SystemDisabled".Translate();
			return false;
		}
		if (!AppliesIfChild(p, out reason, skipReason))
			return false;
		if (!McCattleRitualEligibility.ColonyCanMilk(p))
		{
			reason = skipReason ? null : "MC.RitualRole.NotColonist".Translate();
			return false;
		}

		if (!McCattleRitualEligibility.IsMaxLactatorForRitual(p))
		{
			reason = skipReason ? null : "MC.RitualRole.NotMaxLactation".Translate();
			return false;
		}

		if (!McCattleRitualEligibility.QualifiesAsRehabilitatee(p))
		{
			reason = skipReason ? null : "MC.RitualRole.NotHighCattleConditioning".Translate();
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
