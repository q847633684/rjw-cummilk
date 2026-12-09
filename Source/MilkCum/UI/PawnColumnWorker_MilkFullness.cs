using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class PawnColumnWorker_MilkFullness : PawnColumnWorker_MilkTextCenter
{
	protected override string GetTextFor(Pawn pawn)
	{
		float v = SortValue(pawn);
		if (v < 0f) return "-";
		return v.ToStringPercent();
	}

	public override int Compare(Pawn a, Pawn b) => SortValue(a).CompareTo(SortValue(b));

	static float SortValue(Pawn pawn)
	{
		if (pawn == null || !pawn.IsLactating()) return -1f;
		var comp = pawn.CompEquallyMilkable();
		if (comp == null) return -1f;
		float maxF = Mathf.Max(0.01f, comp.maxFullness);
		return comp.Fullness / maxF;
	}
}
