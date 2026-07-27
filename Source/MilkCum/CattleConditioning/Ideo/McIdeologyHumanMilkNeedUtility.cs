using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>人奶/哺乳安抚需求条在摄入或哺乳完成时填满（对齐 HC 在进食与 <c>CalculatePostBoobfeed</c> 中拉满条）。</summary>
public static class McIdeologyHumanMilkNeedUtility
{
	public static void TrySatisfyHumanMilkProductNeed(Pawn p)
	{
		if (p?.needs == null || MilkCumDefOf.MC_Need_HumanMilkProduct == null)
			return;
		Need need = p.needs.TryGetNeed(MilkCumDefOf.MC_Need_HumanMilkProduct);
		if (need != null)
			need.CurLevel = need.MaxLevel;
	}

	public static void TrySatisfyNursingComfortNeed(Pawn p)
	{
		if (p?.needs == null || MilkCumDefOf.MC_Need_NursingComfort == null)
			return;
		Need need = p.needs.TryGetNeed(MilkCumDefOf.MC_Need_NursingComfort);
		if (need != null)
			need.CurLevel = need.MaxLevel;
	}
}
