using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

public class RoleRequirement_MC_Cattle : RoleRequirement
{
	public override bool Met(Pawn p, Precept_Role role) =>
		MilkCumSettings.cattleConditioningSystemEnabled && McCattleRitualEligibility.IsMaxLactatorForRitual(p);
}
