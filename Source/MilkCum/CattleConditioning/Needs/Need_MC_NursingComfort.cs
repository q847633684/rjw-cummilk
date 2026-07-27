using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.CattleConditioning.Needs;

/// <summary>对齐 Human Cattle 的 Need_Boobfeeding：哺乳安抚需求条。</summary>
public class Need_MC_NursingComfort : Need
{
	private const float DaysToZero = 32f / 3f;
	private static readonly float FallPerTick = 1f / (DaysToZero * 60000f);

	public const float OneDayThresholdPity = 0.86f;
	public const float EightDayThreshold = 0.25f;

	public Need_MC_NursingComfort(Pawn pawn)
		: base(pawn)
	{
	}

	public override void NeedInterval()
	{
		if (!IsFrozen)
			CurLevel -= FallPerTick * 150f;
	}

	public override int GUIChangeArrow
	{
		get
		{
			JobDriver cur = pawn.jobs?.curDriver;
			if (cur is JobDriver_Breastfeed)
				return 1;
			if (IsFrozen)
				return 0;
			return -1;
		}
	}

	public override void DrawOnGUI(Rect rect, int maxThresholdMarkers = int.MaxValue, float customMargin = -1f, bool drawArrows = true, bool doTooltip = true, Rect? rectForTooltip = null, bool drawLabel = true)
	{
		threshPercents ??= new List<float>();
		threshPercents.Clear();
		threshPercents.Add(EightDayThreshold);
		threshPercents.Add(OneDayThresholdPity);
		base.DrawOnGUI(rect, maxThresholdMarkers, customMargin, drawArrows, doTooltip, rectForTooltip, drawLabel);
	}
}
