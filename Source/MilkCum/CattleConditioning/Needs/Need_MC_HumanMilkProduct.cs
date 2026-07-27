using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning.Needs;

/// <summary>对齐 Human Cattle 的 Need_HumanProduce：人奶制品/人乳摄入需求条。</summary>
public class Need_MC_HumanMilkProduct : Need
{
	private const float DaysToZero = 32f / 3f;
	private static readonly float FallPerTick = 1f / (DaysToZero * 60000f);

	public Need_MC_HumanMilkProduct(Pawn pawn)
		: base(pawn)
	{
	}

	public override void NeedInterval()
	{
		if (!IsFrozen)
			CurLevel -= FallPerTick * 150f;
	}

	public override int GUIChangeArrow => -1;

	public override void DrawOnGUI(Rect rect, int maxThresholdMarkers = int.MaxValue, float customMargin = -1f, bool drawArrows = true, bool doTooltip = true, Rect? rectForTooltip = null, bool drawLabel = true)
	{
		threshPercents ??= new List<float>();
		threshPercents.Clear();
		threshPercents.Add(0.25f);
		base.DrawOnGUI(rect, maxThresholdMarkers, customMargin, drawArrows, doTooltip, rectForTooltip, drawLabel);
	}
}
