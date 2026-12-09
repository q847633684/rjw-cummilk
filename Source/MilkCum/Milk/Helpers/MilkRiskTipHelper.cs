using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>乳腺炎/满池风险可读摘要，供健康悬停与警报使用。</summary>
public static class MilkRiskTipHelper
{
	public const int LongFullTicksThreshold = 60000;

	public static float GetLongFullProgress(CompEquallyMilkable comp)
	{
		if (comp == null) return 0f;
		return Mathf.Clamp01(comp.TicksFullPool / (float)LongFullTicksThreshold);
	}

	public static float GetHygieneRisk(Pawn pawn) =>
		pawn == null ? 0f : DubsBadHygieneIntegration.GetHygieneRiskFactorForMastitis(pawn);

	public static bool HasBreastInjury(Pawn pawn) =>
		CompEquallyMilkable.HasTorsoOrBreastInjury(pawn);

	/// <summary>粗略「风险档」0～1，仅用于提示，不替代 MTB。</summary>
	public static float EstimateRisk01(Pawn pawn, CompEquallyMilkable comp, HediffComp_EqualMilkingLactating lact)
	{
		if (!EqualMilkingSettings.allowMastitis || pawn == null || !pawn.IsLactating()) return 0f;
		float r = 0f;
		r += GetLongFullProgress(comp) * 0.45f;
		r += Mathf.Clamp01(GetHygieneRisk(pawn)) * 0.35f;
		if (HasBreastInjury(pawn)) r += 0.25f;
		if (EqualMilkingSettings.enableInflammationModel && lact != null)
		{
			// 与 TryTriggerMastitisFromInflammation / BuildRiskTipBlock 同口径
			float crit = Mathf.Max(0.01f, EqualMilkingSettings.inflammationCrit);
			if (EqualMilkingSettings.enableMilkQuality)
				crit *= 1f + EqualMilkingSettings.milkQualityProtectionFactor * lact.GetMilkQuality();
			crit *= Mathf.Max(0.01f, pawn.GetMastitisMtbGeneMultiplier());
			r = Mathf.Max(r, Mathf.Clamp01(lact.CurrentInflammation / crit) * 0.7f);
		}
		if (pawn.health?.hediffSet?.HasHediff(EMDefOf.EM_Mastitis) == true)
			r = Mathf.Max(r, 0.85f);
		return Mathf.Clamp01(r);
	}

	public static string BuildRiskTipBlock(Pawn pawn)
	{
		if (pawn == null || !EqualMilkingSettings.allowMastitis || !pawn.IsLactating())
			return null;
		var comp = pawn.CompEquallyMilkable();
		var lact = pawn.LactatingHediffComp();
		var causes = new List<string>();
		float longProg = GetLongFullProgress(comp);
		if (longProg >= 0.01f)
			causes.Add("EM.RiskCauseLongFull".Translate(longProg.ToStringPercent()));
		float hyg = GetHygieneRisk(pawn);
		if (hyg >= 0.15f)
			causes.Add("EM.RiskCauseHygiene".Translate(hyg.ToStringPercent()));
		if (HasBreastInjury(pawn))
			causes.Add("EM.RiskCauseInjury".Translate());
		if (EqualMilkingSettings.enableInflammationModel && lact != null)
		{
			float crit = Mathf.Max(0.01f, EqualMilkingSettings.inflammationCrit);
			if (EqualMilkingSettings.enableMilkQuality)
				crit *= 1f + EqualMilkingSettings.milkQualityProtectionFactor * lact.GetMilkQuality();
			crit *= Mathf.Max(0.01f, pawn.GetMastitisMtbGeneMultiplier());
			causes.Add("EM.RiskCauseInflammation".Translate(
				lact.CurrentInflammation.ToString("F2"),
				crit.ToString("F2")));
		}
		if (pawn.health?.hediffSet?.HasHediff(EMDefOf.EM_Mastitis) == true)
			causes.Add("EM.RiskHasMastitis".Translate());

		float risk = EstimateRisk01(pawn, comp, lact);
		var sb = new StringBuilder();
		sb.AppendLine("EM.RiskHeader".Translate(risk.ToStringPercent()));
		if (causes.Count == 0)
			sb.Append("EM.RiskNone".Translate());
		else
			foreach (string c in causes)
				sb.AppendLine("  · " + c);
		sb.Append("EM.RiskAdvice".Translate());
		return sb.ToString().TrimEnd();
	}

	public static string BuildAlertLine(Pawn p)
	{
		var comp = p.CompEquallyMilkable();
		float maxF = Mathf.Max(0.01f, comp?.maxFullness ?? 1f);
		float ratio = (comp?.Fullness ?? 0f) / maxF;
		float risk = EstimateRisk01(p, comp, p.LactatingHediffComp());
		return "EM.AlertNearOverflowLine".Translate(
			p.LabelShortCap,
			ratio.ToStringPercent(),
			risk.ToStringPercent());
	}
}
