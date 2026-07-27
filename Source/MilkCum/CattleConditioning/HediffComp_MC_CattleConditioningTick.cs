using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning;

public class HediffCompProperties_MC_CattleConditioningTick : HediffCompProperties
{
	public float decayPerDay = -0.1f;
	public bool cowBellFreeze = true;
	/// <summary>≥ 该严重度时不再自然衰减（对齐 HC 畜化 0.8+）。0 = 关闭。</summary>
	public float stopDecayFromSeverity = 0.8f;

	public HediffCompProperties_MC_CattleConditioningTick() => compClass = typeof(HediffComp_MC_CattleConditioningTick);
}

public class HediffComp_MC_CattleConditioningTick : HediffComp
{
	private HediffCompProperties_MC_CattleConditioningTick PropsTyped => (HediffCompProperties_MC_CattleConditioningTick)props;

	public override void CompPostTick(ref float severityAdjustment)
	{
		base.CompPostTick(ref severityAdjustment);
		if (Pawn == null)
			return;
		if (!Pawn.IsHashIntervalTick(250))
			return;
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
		{
			Pawn.health.RemoveHediff(parent);
			return;
		}
		if (PropsTyped.cowBellFreeze && CattleConditioningUtility.WearingCowBell(Pawn))
			return;
		if (PropsTyped.stopDecayFromSeverity > 0f && parent.Severity >= PropsTyped.stopDecayFromSeverity - 0.001f)
			return;
		float delta = PropsTyped.decayPerDay * (250f / GenDate.TicksPerDay);
		severityAdjustment += delta;
	}
}
