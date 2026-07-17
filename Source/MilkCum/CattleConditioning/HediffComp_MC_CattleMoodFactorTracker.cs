using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning;

/// <summary>HC <c>HediffComp_CattleMoodFactorTracker</c>：Placation / 高畜化「心情产奶」开关。</summary>
public class HediffComp_MC_CattleMoodFactorTracker : HediffComp
{
	private bool isMoodFactorEnabled;
	public bool isPermanent;

	public bool IsMoodFactorEnabled
	{
		get => isMoodFactorEnabled && (isPermanent || parent.Severity >= parent.def.maxSeverity);
		set
		{
			if (!value && !isPermanent)
			{
				isMoodFactorEnabled = value;
				return;
			}
			isMoodFactorEnabled = value;
		}
	}

	public override string CompLabelPrefix =>
		IsMoodFactorEnabled ? (isPermanent ? "joyous " : "moody ") : base.CompLabelPrefix;

	public override string CompTipStringExtra
	{
		get
		{
			if (!IsMoodFactorEnabled)
				return base.CompTipStringExtra;
			float pct = Mathf.RoundToInt(CattleMoodInflowUtility.MoodFactor(parent.pawn) * 100f);
			string kind = isPermanent
				? "(Joyous) Permanently conditioned: mood speeds or slows milk inflow without extra food."
				: "(Moody) High cattle conditioning: mood affects milk inflow.";
			return "\n" + kind + "\nCurrent productivity: x" + pct + "%";
		}
	}

	public override void CompExposeData()
	{
		Scribe_Values.Look(ref isMoodFactorEnabled, "isMoodFactorEnabled");
		Scribe_Values.Look(ref isPermanent, "isPermanent");
	}

	public void ClearPlacation()
	{
		isPermanent = false;
		isMoodFactorEnabled = false;
	}
}

public class HediffCompProperties_MC_CattleMoodFactorTracker : HediffCompProperties
{
	public HediffCompProperties_MC_CattleMoodFactorTracker()
	{
		compClass = typeof(HediffComp_MC_CattleMoodFactorTracker);
	}
}

/// <summary>HC TryCharge MoodFactor 曲线；挂到双池进水 conditions 倍率（非 TryCharge）。</summary>
public static class CattleMoodInflowUtility
{
	private const float MinFactor = 0.35f;
	private const float MaxFactor = 2f;

	public static float MoodFactor(Pawn pawn)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled || pawn == null)
			return 1f;
		if (pawn.needs?.mood == null)
			return 1f;
		Need_Mood mood = pawn.needs.mood;
		Hediff cattle = MilkCumDefOf.MC_CattleConditioning != null
			? pawn.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning)
			: null;
		HediffComp_MC_CattleMoodFactorTracker comp = cattle?.TryGetComp<HediffComp_MC_CattleMoodFactorTracker>();
		if (comp == null || !comp.IsMoodFactorEnabled)
			return 1f;

		float baseline = pawn.mindState?.mentalBreaker?.BreakThresholdMinor ?? 0.35f;
		if (Mathf.Approximately(baseline, 1f))
			return Mathf.Clamp(MalusCurve(mood.CurLevel / 2f), MinFactor, MaxFactor);

		float curDelta = mood.CurLevel - baseline;
		float raw = curDelta >= 0f
			? BonusCurve(curDelta / (1f - baseline) / 2f)
			: MalusCurve(mood.CurLevel / baseline / 2f);
		return Mathf.Clamp(raw, MinFactor, MaxFactor);
	}

	private static float BonusCurve(float bonus)
	{
		const float p = 10f;
		return 0.5f * (Mathf.Pow(50f, -p) * Mathf.Pow(bonus * 100f, p) + 2f);
	}

	private static float MalusCurve(float bonus)
	{
		const float p = 2f;
		return 0.5f * (Mathf.Pow(50f, -p) * Mathf.Pow(bonus * 100f, p) - 1f) + 1f;
	}
}
