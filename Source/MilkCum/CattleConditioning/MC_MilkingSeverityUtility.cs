using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Hediffs;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning;

/// <summary>Human Cattle <c>MilkingSeverityUtility</c> 移植。单阶段 <c>Lactating</c>（MilkCum）走简化加严重度；畜化仍走门控。</summary>
public static class MC_MilkingSeverityUtility
{
	private const int LactationStageIndexMilkingCanIncrease = 3;
	private const int CattleStageIndexMilkingCanIncrease = 4;
	private const int CattleStageIndexMilkingCanIncreaseLiteMode = 2;
	private const int CattleMaxStageForSpecialist = 2;

	public static void IncreaseSeverity(Hediff hediff, Hediff limiterHediff, float val, bool isDrug = false)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled || hediff?.pawn == null)
			return;

		Pawn pawn = hediff.pawn;

		if (!isDrug)
		{
			foreach (Apparel apparel in pawn.apparel?.WornApparel ?? Enumerable.Empty<Apparel>())
			{
				if (apparel.def.GetModExtension<MC_LactationSeverityPerDayMinimum>() != null)
				{
					PostIncreaseShort(hediff, pawn);
					return;
				}
			}
		}

		if ((!IsBlessed(pawn) || BlessedCanIncreaseSeverity(hediff, pawn)) && (!IsSpecialist(pawn) || SpecialistCanStillIncreaseSeverity(hediff, pawn)) && (isDrug || CanIncreaseWithoutDrug(hediff)))
		{
			bool isLactation = hediff.def == HediffDefOf.Lactating;
			float? tempPercentage = null;
			HediffComp_Lactating comp = null;
			if (isLactation)
			{
				comp = hediff.TryGetComp<HediffComp_Lactating>();
				tempPercentage = comp?.Charge / comp?.Props.fullChargeAmount;
			}

			if (isLactation && SimpleLactatingStages(hediff))
			{
				hediff.Severity += val;
				PostIncrease(hediff, pawn, isLactation, tempPercentage, comp);
				return;
			}

			if (limiterHediff == null)
			{
				if (isLactation)
					hediff.Severity += val;
				PostIncrease(hediff, pawn, isLactation, tempPercentage, comp);
				return;
			}

			MC_LimitBreak limit = GetLimitBreak(hediff);
			int alt = isLactation ? 1 : 999;
			float severityNow = hediff.Severity;
			int indexNow = hediff.CurStageIndex;
			if (limiterHediff.CurStageIndex >= (limit?.breaker ?? alt) - 1)
			{
				hediff.Severity += val;
				limit = GetLimitBreak(
					hediff.def.stages.IndexOf(hediff.def.stages.Where(s => s.minSeverity > hediff.Severity).OrderBy(s => s.minSeverity).FirstOrDefault() ?? hediff.def.stages.Last()),
					hediff.def.GetModExtension<MC_SeverityIncreaseRestrictions>()?.limitBreaks);
				if (!isDrug && limit != null && indexNow < hediff.CurStageIndex
					&& (!(limiterHediff.CurStageIndex >= (limit?.breaker ?? alt) - 1) || !CanIncreaseWithoutDrug(hediff)))
				{
					hediff.Severity = Mathf.Max(severityNow, (hediff.def.stages?.ElementAtOrDefault(limit.limit - 1)?.minSeverity).GetValueOrDefault() - 0.001f);
				}
			}
			PostIncrease(hediff, pawn, isLactation, tempPercentage, comp);
			return;
		}
		PostIncreaseShort(hediff, pawn);
	}

	private static bool SimpleLactatingStages(Hediff hediff)
	{
		if (hediff.def != HediffDefOf.Lactating)
			return false;
		return hediff.def.stages == null || hediff.def.stages.Count <= 2;
	}

	private static void PostIncrease(Hediff hediff, Pawn pawn, bool isLactation = false, float? tempPercentage = null, HediffComp_Lactating comp = null)
	{
		if (isLactation && comp != null && comp is not HediffComp_EqualMilkingLactating && tempPercentage != null && comp.Props != null)
		{
			try
			{
				var chargeField = AccessTools.Field(typeof(HediffComp_Lactating), "charge");
				if (chargeField?.GetValue(comp) != null)
					chargeField.SetValue(comp, tempPercentage.Value * comp.Props.initialCharge * pawn.BodySize);
			}
			catch
			{
				/* 忽略 */
			}
		}

		if (SpecialistIsOverCattle(hediff, pawn))
		{
			hediff.Severity = (hediff.def.stages?.ElementAtOrDefault(CattleMaxStageForSpecialist)?.minSeverity).GetValueOrDefault();
			pawn.health.Notify_HediffChanged(hediff);
			pawn.needs.AddOrRemoveNeedsAsAppropriate();
			pawn.Notify_DisabledWorkTypesChanged();
			return;
		}

		pawn.health.Notify_HediffChanged(hediff);
		pawn.needs.AddOrRemoveNeedsAsAppropriate();

		Hediff cattle = hediff.def == MilkCumDefOf.MC_CattleConditioning
			? hediff
			: pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
		if (pawn.Ideo != null && (cattle?.CurStage.statFactors?.Any(sm => sm.stat == StatDefOf.CertaintyLossFactor && sm.value == 0)).GetValueOrDefault())
			pawn.ideo.SetIdeo(null);
	}

	private static void PostIncreaseShort(Hediff hediff, Pawn pawn) => PostIncrease(hediff, pawn, false, null, null);

	private static MC_LimitBreak GetLimitBreak(Hediff hediff)
	{
		return hediff.def.GetModExtension<MC_SeverityIncreaseRestrictions>()?.limitBreaks
			?.Where(lb => hediff.CurStageIndex >= lb.limit - 1).LastOrDefault();
	}

	private static MC_LimitBreak GetLimitBreak(int curStageIndex, List<MC_LimitBreak> limitBreaks)
	{
		return limitBreaks?.Where(lb => curStageIndex >= lb.limit - 1).LastOrDefault();
	}

	private static bool IsBlessed(Pawn pawn) =>
		pawn?.health?.hediffSet != null
		&& MilkCumDefOf.MC_CattleBlessing != null
		&& pawn.health.hediffSet.HasHediff(MilkCumDefOf.MC_CattleBlessing);

	private static bool BlessedCanIncreaseSeverity(Hediff hediff, Pawn pawn) =>
		hediff.def == HediffDefOf.Lactating && IsBlessed(pawn);

	private static bool IsSpecialist(Pawn pawn) =>
		pawn?.Ideo != null
		&& MilkCumDefOf.MC_IdeoRole_CattleSpecialist != null
		&& pawn.Ideo.GetRole(pawn)?.def == MilkCumDefOf.MC_IdeoRole_CattleSpecialist;

	private static bool SpecialistIsOverCattle(Hediff hediff, Pawn pawn) =>
		IsSpecialist(pawn)
		&& hediff.def == MilkCumDefOf.MC_CattleConditioning
		&& hediff.CurStageIndex > CattleMaxStageForSpecialist;

	private static bool SpecialistCanStillIncreaseSeverity(Hediff hediff, Pawn pawn) =>
		IsSpecialist(pawn)
		&& hediff.def == MilkCumDefOf.MC_CattleConditioning
		&& hediff.CurStageIndex < CattleMaxStageForSpecialist;

	private static bool CanIncreaseWithoutDrug(Hediff hediff)
	{
		return (hediff.def == HediffDefOf.Lactating && hediff.CurStageIndex < LactationStageIndexMilkingCanIncrease)
			|| (hediff.def == MilkCumDefOf.MC_CattleConditioning && hediff.CurStageIndex < (MilkCumSettings.cattleConditioningLiteMode ? CattleStageIndexMilkingCanIncreaseLiteMode : CattleStageIndexMilkingCanIncrease));
	}
}
