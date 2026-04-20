using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

public class RoleEffect_MC_CattleHungerRateFactor : RoleEffect
{
	public float factor = 0.1f;

	public RoleEffect_MC_CattleHungerRateFactor() => label = "hunger multiplied by " + factor.ToString("0.##");
}
