using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.CattleConditioning.Needs;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>对齐 HC <c>ThoughtWorker_Precept_NoConsumedBoobfeeding_Desired</c>。总闸关闭时早退。</summary>
public class ThoughtWorker_MC_NoNursingComfort_Desired : ThoughtWorker_Precept
{
	protected override ThoughtState ShouldHaveThought(Pawn p)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return false;
		if (p?.needs == null || MilkCumDefOf.MC_Need_NursingComfort == null)
			return false;
		Need need = p.needs.TryGetNeed(MilkCumDefOf.MC_Need_NursingComfort);
		if (need == null)
			return false;
		return need.CurLevelPercentage < Need_MC_NursingComfort.EightDayThreshold ? ThoughtState.ActiveAtStage(0) : false;
	}
}
