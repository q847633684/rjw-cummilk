using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>殖民者列：当前等效剂量（只读，由 L 与公式推导）。</summary>
public class PawnColumnWorker_MilkEquivalentDose : PawnColumnWorker_MilkTextCenter
{
	protected override string GetTextFor(Pawn pawn)
	{
		float v = SortValue(pawn);
		if (v < 0f) return "-";
		return v.ToString("F1");
	}

	public override int Compare(Pawn a, Pawn b) => SortValue(a).CompareTo(SortValue(b));

	static float SortValue(Pawn pawn)
	{
		if (pawn == null || !pawn.IsLactating()) return -1f;
		var lactating = pawn.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating);
		var comp = lactating?.TryGetComp<HediffComp_EqualMilkingLactating>();
		if (comp == null) return -1f;
		float L = comp.CurrentLactationAmount;
		float oneDoseL = 0.5f * PoolModelConstants.DoseToLFactor;
		if (oneDoseL <= 0f || L <= 0f) return -1f;
		return L / oneDoseL;
	}
}
