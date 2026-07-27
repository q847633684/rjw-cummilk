using MilkCum.Core.Settings;
using MilkCum.Fluids.Nectar.Common;
using RimWorld;
using rjw;
using Verse;

namespace MilkCum.Fluids.Nectar.Thoughts;

/// <summary>
/// 性交中按湿润给干涩不适 / 湿润舒适。见 ADR-012。
/// stage0=干涩，stage1=舒适；中间区间不激活。
/// </summary>
public class ThoughtWorker_NectarComfort : ThoughtWorker
{
	protected override ThoughtState CurrentStateInternal(Pawn p)
	{
		if (!MilkCumSettings.Nectar_Enabled || !MilkCumSettings.Nectar_EnableThoughts)
			return ThoughtState.Inactive;
		if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
		if (p.jobs?.curDriver is not JobDriver_Sex) return ThoughtState.Inactive;
		if (!NectarUtility.HasGirlCumPart(p)) return ThoughtState.Inactive;

		float w = NectarUtility.GetWetness01(p);
		if (w < MilkCumSettings.Nectar_DryThoughtThreshold)
			return ThoughtState.ActiveAtStage(0);
		if (w >= MilkCumSettings.Nectar_WetThoughtThreshold)
			return ThoughtState.ActiveAtStage(1);
		return ThoughtState.Inactive;
	}
}
