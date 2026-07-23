using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning;

/// <summary>Clamp MC cattle conditioning to 0.3 severity; consumes listed medicine.</summary>
public class RecipeWorker_MC_DecattleStabilize : Recipe_Surgery
{
	private const float TargetClamp = 0.3f;

	public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return false;
		if (thing is not Pawn pawn || !pawn.RaceProps.Humanlike)
			return false;
		if (MilkCumDefOf.MC_CattleConditioning == null)
			return false;
		Hediff hd = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
		return hd != null && hd.Severity > TargetClamp + 0.001f;
	}

	public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
	{
		if (pawn == null || billDoer == null || MilkCumDefOf.MC_CattleConditioning == null)
			return;
		if (ingredients != null)
		{
			for (int i = 0; i < ingredients.Count; i++)
				ingredients[i]?.Destroy(DestroyMode.Vanish);
		}
		Hediff hd = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
		if (hd != null && hd.Severity > TargetClamp)
			hd.Severity = TargetClamp;
		// 去畜化后清 Placation/Moody，避免 joyous 心情进水因子在低严重度下仍生效。
		hd?.TryGetComp<HediffComp_MC_CattleMoodFactorTracker>()?.ClearPlacation();
		// 对齐 HC Recipe_ReduceHediff：严重度/能力门控变化后刷新 needs 与工种禁用。
		if (hd != null)
		{
			pawn.health.Notify_HediffChanged(hd);
			pawn.needs?.AddOrRemoveNeedsAsAppropriate();
			pawn.Notify_DisabledWorkTypesChanged();
		}
		billDoer.skills?.Learn(SkillDefOf.Medicine, 250f);
		if (pawn == billDoer)
			Messages.Message("MC.DecattleStabilizeSelf".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
		else
			Messages.Message("MC.DecattleStabilizeOther".Translate(billDoer.LabelShort, pawn.LabelShort), new LookTargets(pawn, billDoer), MessageTypeDefOf.PositiveEvent);
	}
}
