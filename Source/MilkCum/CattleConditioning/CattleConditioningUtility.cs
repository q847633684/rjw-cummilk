using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning;

/// <summary>Optional cattle-conditioning overlay: apparel checks and small severity bumps from milking pool drain.</summary>
public static class CattleConditioningUtility
{
	public static bool WearingCowBell(Pawn pawn)
	{
		if (pawn?.apparel?.WornApparel == null || MilkCumDefOf.MC_CowBell == null)
			return false;
		for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
		{
			if (pawn.apparel.WornApparel[i]?.def == MilkCumDefOf.MC_CowBell)
				return true;
		}
		return false;
	}

	/// <summary>HC <c>IsMaxCattle</c>：畜化已到最后阶段。</summary>
	public static bool IsMaxCattle(Pawn pawn)
	{
		if (pawn?.health?.hediffSet == null || MilkCumDefOf.MC_CattleConditioning?.stages == null)
			return false;
		Hediff cattle = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
		if (cattle == null)
			return false;
		return cattle.CurStageIndex >= MilkCumDefOf.MC_CattleConditioning.stages.Count - 1;
	}

	/// <summary>
	/// 挤奶扣池后推进畜化严重度（经 <see cref="MC_MilkingSeverityUtility.IncreaseSeverity"/>，含祝福/专员/阶段门控）。
	/// 有意不推 Lactating Severity：本 mod 由 L / SeverityPerDay 与药维护；Ideo 仪式资格读 L。
	/// 满畜化且心情高于 minor break 时，有概率开启 Moody（非永久；Placation 另走仪式）。
	/// </summary>
	public static void NotifyPoolDrained(Pawn milked, float poolUnitsDrained)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled || milked == null || poolUnitsDrained <= 0f)
			return;
		if (MilkCumDefOf.MC_CattleConditioning == null || milked.health?.hediffSet == null)
			return;

		float bump = Mathf.Clamp(0.002f * poolUnitsDrained, 0f, 0.04f);
		Hediff cattle = milked.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
		if (cattle == null)
		{
			cattle = HediffMaker.MakeHediff(MilkCumDefOf.MC_CattleConditioning, milked);
			cattle.Severity = 0.001f;
			milked.health.AddHediff(cattle);
		}

		Hediff lactating = milked.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating);
		MC_MilkingSeverityUtility.IncreaseSeverity(cattle, lactating, bump, isDrug: false);
		TryEnableMoodyAfterMilking(milked, cattle);
	}

	/// <summary>HC DoMilking Moody：满畜化 + 心情高于 minor break + 设置概率 → 开启心情进水因子（非 isPermanent）。</summary>
	private static void TryEnableMoodyAfterMilking(Pawn milked, Hediff cattle)
	{
		if (MilkCumSettings.cattleConditioningMoodyChance <= 0f || cattle == null)
			return;
		HediffComp_MC_CattleMoodFactorTracker moodComp = cattle.TryGetComp<HediffComp_MC_CattleMoodFactorTracker>();
		if (moodComp == null || moodComp.IsMoodFactorEnabled)
			return;
		if (!IsMaxCattle(milked))
			return;
		Need_Mood mood = milked.needs?.mood;
		if (mood == null || milked.mindState?.mentalBreaker == null)
			return;
		if (mood.CurLevel <= milked.mindState.mentalBreaker.BreakThresholdMinor)
			return;
		if (!Rand.Chance(MilkCumSettings.cattleConditioningMoodyChance))
			return;

		moodComp.IsMoodFactorEnabled = true;
		Find.LetterStack.ReceiveLetter(
			"EM.Cattle.MoodyLetterLabel".Translate(),
			"EM.Cattle.MoodyLetterText".Translate(milked.LabelShortCap),
			LetterDefOf.PositiveEvent,
			milked);
	}

	/// <summary>无 Ideo 时兜底挤奶记忆阶段：按畜化 CurStageIndex 钳到 Thought 阶段数。</summary>
	public static int FallbackMilkedMemoryStage(Pawn milked, ThoughtDef thought)
	{
		int cattleCap = Mathf.Max(0, (MilkCumDefOf.MC_CattleConditioning?.stages?.Count ?? 1) - 1);
		int thoughtCap = Mathf.Max(0, (thought?.stages?.Count ?? 1) - 1);
		int idx = (milked?.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning)?.CurStageIndex).GetValueOrDefault();
		return Mathf.Min(idx, cattleCap, thoughtCap);
	}
}
