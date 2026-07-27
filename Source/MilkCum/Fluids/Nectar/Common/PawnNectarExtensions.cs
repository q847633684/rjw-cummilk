using MilkCum.Fluids.Nectar.Comps;
using Verse;

namespace MilkCum.Fluids.Nectar.Common;

public static class PawnNectarExtensions
{
	public static CompNectarThinLayer CompNectarThinLayer(this Pawn pawn)
	{
		if (pawn == null) return null;
		CompNectarThinLayer comp = pawn.TryGetComp<CompNectarThinLayer>();
		if (comp != null) return comp;

		comp = new CompNectarThinLayer
		{
			parent = pawn,
			props = new CompProperties_NectarThinLayer()
		};
		pawn.AllComps.Add(comp);
		return comp;
	}
}
