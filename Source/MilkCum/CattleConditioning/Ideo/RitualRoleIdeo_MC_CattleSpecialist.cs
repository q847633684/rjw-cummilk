using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

public class RitualRoleIdeo_MC_CattleSpecialist : RitualRole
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
		if (p.Ideo == null)
		{
			reason = skipReason ? null : "MC.RitualRole.NoIdeo".Translate();
			return false;
		}

		if (!p.IsFreeNonSlaveColonist)
		{
			reason = skipReason ? null : "MessageRitualRoleMustBeFreeColonist".Translate(Label);
			return false;
		}

		if (MilkCumDefOf.MC_IdeoRole_CattleSpecialist == null || p.Ideo.GetRole(p)?.def != MilkCumDefOf.MC_IdeoRole_CattleSpecialist)
		{
			reason = skipReason ? null : "MC.RitualRole.NotCattleSpecialist".Translate();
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
