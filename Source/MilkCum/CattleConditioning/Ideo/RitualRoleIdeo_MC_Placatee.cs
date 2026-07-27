using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>Placation 受礼者：需畜化 + 泌乳，且尚未永久 joyous。</summary>
public class RitualRoleIdeo_MC_Placatee : RitualRole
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
		if (!McCattleRitualEligibility.IsLactatorForRitual(p))
		{
			reason = skipReason ? null : "MC.RitualRole.NotMaxLactation".Translate();
			return false;
		}
		Hediff cattle = MilkCumDefOf.MC_CattleConditioning != null
			? p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning)
			: null;
		if (cattle == null || cattle.CurStageIndex < McCattleRitualEligibility.CattleStageIndex)
		{
			reason = skipReason ? null : "MC.RitualRole.NotHighCattleConditioning".Translate();
			return false;
		}
		var mood = cattle.TryGetComp<HediffComp_MC_CattleMoodFactorTracker>();
		if (mood != null && mood.isPermanent && mood.IsMoodFactorEnabled)
		{
			reason = skipReason ? null : "MC.RitualRole.AlreadyPlacated".Translate();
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
