using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning;

/// <summary>HC <c>HediffComp_LimitHediffStage</c> 等价：将目标 Hediff 的阶段上限钳在 <see cref="maxStageIndex"/>。</summary>
public class HediffCompProperties_MC_LimitHediffStage : HediffCompProperties
{
	public HediffDef hediff;
	public int maxStageIndex = 2;

	public HediffCompProperties_MC_LimitHediffStage() => compClass = typeof(HediffComp_MC_LimitHediffStage);
}

public class HediffComp_MC_LimitHediffStage : HediffComp
{
	private HediffCompProperties_MC_LimitHediffStage PropsTyped => (HediffCompProperties_MC_LimitHediffStage)props;

	public override void CompPostTick(ref float severityAdjustment)
	{
		base.CompPostTick(ref severityAdjustment);
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (!Pawn.IsHashIntervalTick(120))
			return;
		if (PropsTyped?.hediff == null)
			return;
		Hediff cattle = Pawn.health.hediffSet.GetFirstHediffOfDef(PropsTyped.hediff);
		if (cattle == null)
			return;
		if (cattle.CurStageIndex <= PropsTyped.maxStageIndex)
			return;
		var stages = cattle.def.stages;
		if (stages == null || stages.Count == 0)
			return;
		int maxIdx = Mathf.Clamp(PropsTyped.maxStageIndex, 0, stages.Count - 1);
		int nextIdx = maxIdx + 1;
		if (nextIdx < stages.Count)
			cattle.Severity = Mathf.Max(stages[maxIdx].minSeverity, stages[nextIdx].minSeverity - 0.001f);
		else
			cattle.Severity = stages[maxIdx].minSeverity;
		Pawn.health.Notify_HediffChanged(cattle);
	}
}
