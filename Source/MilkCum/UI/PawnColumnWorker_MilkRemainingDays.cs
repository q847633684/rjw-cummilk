using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>建议 7：奶表格中显示泌乳剩余天数。</summary>
public class PawnColumnWorker_MilkRemainingDays : PawnColumnWorker_MilkTextCenter
{
	protected override string GetTextFor(Pawn pawn)
	{
		var comp = LactatingComp(pawn);
		if (comp == null) return "-";
		if (comp.IsPermanentLactation) return Lang.Permanent;
		if (comp.RemainingDays <= 0f) return "-";
		return comp.RemainingDays.ToString("F1") + "d";
	}

	public override int Compare(Pawn a, Pawn b) => SortValue(a).CompareTo(SortValue(b));

	static float SortValue(Pawn pawn)
	{
		var comp = LactatingComp(pawn);
		if (comp == null) return -1f;
		if (comp.IsPermanentLactation) return float.PositiveInfinity;
		if (comp.RemainingDays <= 0f) return -1f;
		return comp.RemainingDays;
	}

	static HediffComp_EqualMilkingLactating LactatingComp(Pawn pawn)
	{
		var hediff = pawn?.LactatingHediffWithComps();
		return hediff?.comps?.Find(c => c is HediffComp_EqualMilkingLactating) as HediffComp_EqualMilkingLactating;
	}
}
