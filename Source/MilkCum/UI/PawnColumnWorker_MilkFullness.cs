using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class PawnColumnWorker_MilkFullness : PawnColumnWorker_Text
{
	protected override string GetTextFor(Pawn pawn)
	{
		if (pawn == null || !pawn.IsLactating()) return "-";
		var comp = pawn.CompEquallyMilkable();
		if (comp == null) return "-";
		float maxF = Mathf.Max(0.01f, comp.maxFullness);
		return (comp.Fullness / maxF).ToStringPercent();
	}
}
