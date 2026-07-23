using System.Collections.Generic;
using System.Linq;
using System.Text;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Fluids.Shared.Data;
using MilkCum.Core.Utils;
using MilkCum.Integration;
using MilkCum.Integration.DubsBadHygiene;
using MilkCum.Integration.RjwBallsOvaries;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

using static MilkCum.Core.Constants.Constants;

namespace MilkCum.UI;
public partial class Widget_AdvancedSettings
{

	private float DrawBreastPoolMain(Rect content, int balanceSubTab)
	{
		var list = new Listing_Standard();
		list.Begin(content);
		try
		{
			switch (balanceSubTab)
			{
				case SubTabBalance_Core:
					DrawBreastPoolBalancePageHeader(list);
					DrawBreastPoolTabCore(list);
					break;
				case SubTabBalance_Realism:
					GUI.color = Color.gray;
					list.Label("EM.UISection.BalanceSubTabRealismBlurb".Translate());
					GUI.color = Color.white;
					list.Gap(6f);
					DrawBreastPoolTabRealism(list);
					break;
				case SubTabBalance_AdvancedModel:
					GUI.color = Color.gray;
					list.Label("EM.UISection.BalanceSubTabAdvancedBlurb".Translate());
					GUI.color = Color.white;
					list.Gap(6f);
					DrawBreastPoolTabAdvancedModel(list);
					break;
				case SubTabBalance_ColonistExtras:
					GUI.color = Color.gray;
					list.Label("EM.UISection.BalanceSubTabColonistBlurb".Translate());
					GUI.color = Color.white;
					list.Gap(6f);
					DrawBreastPoolTabColonistExtras(list);
					break;
			}
		}
		finally
		{
			GUI.color = Color.white;
			GUI.enabled = true;
			list.End();
		}
		return list.MaxColumnHeightSeen;
	}

	private static void DrawBreastPoolBalancePageHeader(Listing_Standard list)
	{
		GUI.color = Color.gray;
		list.Label("EM.UISection.BalanceBreastPoolPage".Translate());
		list.Label("EM.SectionDesc_BreastPool".Translate());
		list.Label("EM.UISection.BalanceVsRealismHint".Translate());
		GUI.color = Color.white;
		list.Gap(6f);
	}

	/// <summary>数值平衡 · 生理拟真：SYS 开关与配套滑条（与导管/组织适应数值分栏）。</summary>
	private static void DrawBreastPoolTabRealism(Listing_Standard list) => DrawRealismSettingsBlock(list);


	private static void DrawRealismSettingsBlock(Listing_Standard list)
	{
		SettingsWidgets.ResetPageButton(list, SettingsPageDefaults.ResetRealism);
		list.Gap(4f);
		GUI.color = Color.gray;
		list.Label("EM.Realism.Section".Translate());
		list.Label("EM.Realism.SectionDesc".Translate());
		list.Label("EM.Realism.TopologyElsewhereHint".Translate());
		GUI.color = Color.white;
		list.Gap(4f);
		void Toggle(string key, ref bool v)
		{
			Rect r = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(r, key.Translate(), ref v, false);
		}
		Toggle("EM.Realism.ComplianceInflow", ref MilkCumSettings.realismComplianceInflow);
		Toggle("EM.Realism.StretchBuffer", ref MilkCumSettings.realismStretchBuffer);
		Toggle("EM.Realism.RjwStretchMilestone", ref MilkCumSettings.realismRjwStretchMilestone);
		Toggle("EM.Realism.RjwStretchPerSideSync", ref MilkCumSettings.realismRjwStretchPerSideSync);
		Toggle("EM.Realism.MetabolicGate", ref MilkCumSettings.realismMetabolicGate);
		Toggle("EM.Realism.PoolFedSelf", ref MilkCumSettings.realismPoolFedSelf);
		Toggle("EM.Realism.ReflexLeak", ref MilkCumSettings.realismReflexLeak);
		Toggle("EM.Realism.EmptyStasisCoupling", ref MilkCumSettings.realismEmptyStasisCoupling);
		Toggle("EM.Realism.StressLetdown", ref MilkCumSettings.realismStressLetdown);
		Toggle("EM.Realism.WeaningCurve", ref MilkCumSettings.realismWeaningCurve);
		Toggle("EM.Realism.Circadian", ref MilkCumSettings.realismCircadian);
		Toggle("EM.Realism.LactationEstablishment", ref MilkCumSettings.realismLactationEstablishment);
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.Colostrum", "EM.UISection.ColostrumDesc", 0f);
		float coloDays = MilkCumSettings.colostrumDurationDays;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref coloDays, new FloatRange(0.25f, 4f), "EM.ColostrumDurationDays".Translate(coloDays.ToString("F1")), 0.05f);
		MilkCumSettings.colostrumDurationDays = coloDays;
		float coloQ = MilkCumSettings.colostrumQualityBonus;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref coloQ, new FloatRange(0f, 0.4f), "EM.ColostrumQualityBonus".Translate(coloQ.ToString("F2")), 0.01f);
		MilkCumSettings.colostrumQualityBonus = coloQ;
		list.Gap(6f);

		GUI.color = Color.gray;
		list.Label("EM.StimulusLetdownSection".Translate());
		list.Label("EM.StimulusLetdownSectionDesc".Translate());
		GUI.color = Color.white;
		Toggle("EM.Realism.StimulusSource", ref MilkCumSettings.realismStimulusSource);
		bool stimOff = !MilkCumSettings.realismStimulusSource;
		SettingsWidgets.BeginDisabled(stimOff);
		float babyStim = MilkCumSettings.realismBabyStimulusMult;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref babyStim, new FloatRange(0.5f, 2f), "EM.Realism.BabyStimulusMult".Translate(babyStim.ToString("F2")), 0.05f);
		MilkCumSettings.realismBabyStimulusMult = babyStim;
		float handStim = MilkCumSettings.realismHandStimulusMult;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref handStim, new FloatRange(0.5f, 2f), "EM.Realism.HandStimulusMult".Translate(handStim.ToString("F2")), 0.05f);
		MilkCumSettings.realismHandStimulusMult = handStim;
		float machStim = MilkCumSettings.realismMachineStimulusMult;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref machStim, new FloatRange(0.3f, 1.5f), "EM.Realism.MachineStimulusMult".Translate(machStim.ToString("F2")), 0.05f);
		MilkCumSettings.realismMachineStimulusMult = machStim;
		Rect rBurstStim = list.GetRect(UNIT_SIZE);
		float burstUi = MilkCumSettings.inflowEventBurstDurationTicks;
		Widgets.HorizontalSlider(rBurstStim, ref burstUi, new FloatRange(0f, 1200f), "EM.InflowEventBurstDurationTicks".Translate(Mathf.RoundToInt(burstUi).ToString()), 30f);
		MilkCumSettings.inflowEventBurstDurationTicks = Mathf.Clamp(Mathf.RoundToInt(burstUi), 0, 1200);
		TooltipHandler.TipRegion(rBurstStim, "EM.InflowEventBurstDurationTicksDesc".Translate());
		SettingsWidgets.EndDisabled(stimOff);
		list.Gap(4f);

		bool complianceOff = !MilkCumSettings.realismComplianceInflow;
		SettingsWidgets.BeginDisabled(complianceOff);
		float ce = MilkCumSettings.realismComplianceExponent;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref ce, new FloatRange(0.5f, 3f), "EM.Realism.ComplianceExponent".Translate(ce.ToString("F2")), 0.05f);
		MilkCumSettings.realismComplianceExponent = ce;
		SettingsWidgets.EndDisabled(complianceOff);

		bool stretchOff = !MilkCumSettings.realismStretchBuffer;
		SettingsWidgets.BeginDisabled(stretchOff);
		float se = MilkCumSettings.realismStretchExtraFraction;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref se, new FloatRange(0.05f, 0.45f), "EM.Realism.StretchExtraFraction".Translate(se.ToString("F2")), 0.01f);
		MilkCumSettings.realismStretchExtraFraction = se;
		SettingsWidgets.EndDisabled(stretchOff);

		bool poolFedOff = !MilkCumSettings.realismPoolFedSelf;
		SettingsWidgets.BeginDisabled(poolFedOff);
		float pft = MilkCumSettings.realismPoolFedSelfFoodTarget;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref pft, new FloatRange(0.1f, 0.9f), "EM.Realism.PoolFedTarget".Translate(pft.ToString("F2")), 0.02f);
		MilkCumSettings.realismPoolFedSelfFoodTarget = pft;
		SettingsWidgets.EndDisabled(poolFedOff);

		bool weanOff = !MilkCumSettings.realismWeaningCurve;
		SettingsWidgets.BeginDisabled(weanOff);
		float wh = MilkCumSettings.realismWeaningHalfLifeDays;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref wh, new FloatRange(0.25f, 8f), "EM.Realism.WeaningHalfLifeDays".Translate(wh.ToString("F2")), 0.05f);
		MilkCumSettings.realismWeaningHalfLifeDays = wh;
		SettingsWidgets.EndDisabled(weanOff);

		bool circOff = !MilkCumSettings.realismCircadian;
		SettingsWidgets.BeginDisabled(circOff);
		float ca = MilkCumSettings.realismCircadianAmplitude;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref ca, new FloatRange(0f, 0.25f), "EM.Realism.CircadianAmplitude".Translate(ca.ToString("F2")), 0.01f);
		MilkCumSettings.realismCircadianAmplitude = ca;
		SettingsWidgets.EndDisabled(circOff);

		bool estOff = !MilkCumSettings.realismLactationEstablishment;
		SettingsWidgets.BeginDisabled(estOff);
		float ed = MilkCumSettings.realismEstablishmentDays;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref ed, new FloatRange(0.5f, 14f), "EM.Realism.EstablishmentDays".Translate(ed.ToString("F1")), 0.1f);
		MilkCumSettings.realismEstablishmentDays = ed;
		float em = MilkCumSettings.realismEstablishmentMinMult;
		Widgets.HorizontalSlider(list.GetRect(UNIT_SIZE), ref em, new FloatRange(0.05f, 1f), "EM.Realism.EstablishmentMinMult".Translate(em.ToString("F2")), 0.02f);
		MilkCumSettings.realismEstablishmentMinMult = em;
		SettingsWidgets.EndDisabled(estOff);
		GUI.color = Color.gray;
		list.Label("EM.Realism.LactationEstablishmentDesc".Translate());
		GUI.color = Color.white;
	}

	/// <summary>数值平衡 · 核心：容量拓扑、RJW 胸形/阶段、挤奶、满池渗漏、L 上限。</summary>
	private void DrawBreastPoolTabCore(Listing_Standard list)
	{
		DrawEmUISectionHeading(list, "EM.UISection.PoolCapacity", "EM.UISection.PoolCapacityDesc", 0f);
		GUI.color = Color.gray;
		list.Label("EM.RjwBreastSizeSectionHint".Translate());
		if (ModIntegrationGates.RjwModActive)
			list.Label("EM.RjwBreastPoolAutoLinked".Translate());
		list.Label("EM.BreastPoolBaseCapacityRjwVolumeOnly".Translate());
		GUI.color = Color.white;
		list.Gap(4f);
		bool prevSplit = MilkCumSettings.breastVirtualSideSplitEnabled;
		bool prevMulti = MilkCumSettings.breastVirtualSideSplitMultiPair;
		Rect rSplit = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rSplit, "EM.BreastVirtualSideSplit".Translate(), ref MilkCumSettings.breastVirtualSideSplitEnabled);
		TooltipHandler.TipRegion(rSplit, "EM.BreastVirtualSideSplitDesc".Translate());
		if (MilkCumSettings.breastVirtualSideSplitEnabled)
		{
			Rect rMulti = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rMulti, "EM.BreastVirtualSideSplitMultiPair".Translate(), ref MilkCumSettings.breastVirtualSideSplitMultiPair);
			TooltipHandler.TipRegion(rMulti, "EM.BreastVirtualSideSplitMultiPairDesc".Translate());
		}
		if (prevSplit != MilkCumSettings.breastVirtualSideSplitEnabled || prevMulti != MilkCumSettings.breastVirtualSideSplitMultiPair)
			EventHelper.TriggerSettingsChanged();
		list.Gap(4f);
		GUI.color = Color.gray;
		list.Label(MilkCumSettings.breastVirtualSideSplitEnabled
			? "EM.BreastPoolLayoutVirtualLROptional".Translate()
			: "EM.BreastPoolLayoutGroupOnly".Translate());
		GUI.color = Color.white;
		list.Gap(4f);
		Rect rCapCoeff = list.GetRect(UNIT_SIZE);
		float capCoeff = MilkCumSettings.rjwBreastCapacityCoefficient;
		Widgets.HorizontalSlider(rCapCoeff, ref capCoeff, new FloatRange(0.25f, 4f), "EM.RjwBreastCapacityCoefficient".Translate(MilkCumSettings.rjwBreastCapacityCoefficient.ToString("F2")), 0.05f);
		MilkCumSettings.rjwBreastCapacityCoefficient = capCoeff;
		TooltipHandler.TipRegion(rCapCoeff, "EM.RjwBreastCapacityCoefficientDescLong".Translate());
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.RjwShapeAndStageFlow", "EM.UISection.RjwShapeAndStageFlowDesc", 0f);
		Rect rNipplePct = list.GetRect(UNIT_SIZE);
		float nipplePct = MilkCumSettings.rjwNippleStageFlowBonusPercent;
		Widgets.HorizontalSlider(rNipplePct, ref nipplePct, new FloatRange(-15f, 15f), "EM.RjwNippleStageFlowBonusPct".Translate(nipplePct.ToString("F1")), 0.5f);
		MilkCumSettings.rjwNippleStageFlowBonusPercent = nipplePct;
		TooltipHandler.TipRegion(rNipplePct, "EM.RjwNippleStageFlowBonusPctDesc".Translate());
		list.Gap(4f);
		Rect rLactSev = list.GetRect(UNIT_SIZE);
		float lactSev = MilkCumSettings.rjwLactatingSeverityBonus;
		Widgets.HorizontalSlider(rLactSev, ref lactSev, new FloatRange(0f, 1f), "EM.RjwLactatingSeverityBonus".Translate(lactSev.ToString("F2")), 0.01f);
		MilkCumSettings.rjwLactatingSeverityBonus = lactSev;
		TooltipHandler.TipRegion(rLactSev, "EM.RjwLactatingSeverityBonusDesc".Translate());
		list.Gap(4f);
		Rect rStretchSev = list.GetRect(UNIT_SIZE);
		float stretchSev = MilkCumSettings.rjwLactatingStretchSeverityBonus;
		Widgets.HorizontalSlider(rStretchSev, ref stretchSev, new FloatRange(0f, 1f), "EM.RjwLactatingStretchSeverityBonus".Translate(stretchSev.ToString("F2")), 0.01f);
		MilkCumSettings.rjwLactatingStretchSeverityBonus = stretchSev;
		TooltipHandler.TipRegion(rStretchSev, "EM.RjwLactatingStretchSeverityBonusDesc".Translate());
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.MilkingThroughput", "EM.UISection.MilkingThroughputDesc", 0f);
		Rect rFlowMult = list.GetRect(UNIT_SIZE);
		float defaultFlowMultiplierForHumanlike = MilkCumSettings.defaultFlowMultiplierForHumanlike;
		Widgets.HorizontalSlider(rFlowMult, ref defaultFlowMultiplierForHumanlike, new FloatRange(0.25f, 2f), "EM.DefaultFlowMultiplierForHumanlike".Translate(MilkCumSettings.defaultFlowMultiplierForHumanlike.ToString("F2")), 0.05f);
		MilkCumSettings.defaultFlowMultiplierForHumanlike = defaultFlowMultiplierForHumanlike;
		TooltipHandler.TipRegion(rFlowMult, "EM.DefaultFlowMultiplierForHumanlikeDescLong".Translate());
		list.Gap(6f);
		Rect rWorkBase = list.GetRect(UNIT_SIZE);
		float milkingWorkBase = MilkCumSettings.milkingWorkTotalBase;
		Widgets.HorizontalSlider(rWorkBase, ref milkingWorkBase, new FloatRange(15f, 180f), "EM.MilkingWorkTotalBase".Translate(milkingWorkBase.ToString("F0")), 1f);
		MilkCumSettings.milkingWorkTotalBase = Mathf.Max(0.01f, milkingWorkBase);
		TooltipHandler.TipRegion(rWorkBase, "EM.MilkingWorkTotalBaseDesc".Translate());
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.OverflowResidual", "EM.UISection.OverflowResidualDesc", 0f);
		Rect rResFlow = list.GetRect(UNIT_SIZE);
		float overflowResidual = MilkCumSettings.overflowResidualFlowFactor;
		Widgets.HorizontalSlider(rResFlow, ref overflowResidual, new FloatRange(0f, 0.25f), "EM.OverflowResidualFlowFactor".Translate((overflowResidual * 100f).ToString("F1") + "%"), 0.005f);
		MilkCumSettings.overflowResidualFlowFactor = Mathf.Clamp01(overflowResidual);
		TooltipHandler.TipRegion(rResFlow, "EM.OverflowResidualFlowFactorDesc".Translate());
		list.Gap(4f);
		Rect rResDyn = list.GetRect(UNIT_SIZE);
		bool resDyn = MilkCumSettings.overflowResidualDynamicScaling;
		Widgets.CheckboxLabeled(rResDyn, "EM.OverflowResidualDynamicScaling".Translate(), ref resDyn, false);
		MilkCumSettings.overflowResidualDynamicScaling = resDyn;
		TooltipHandler.TipRegion(rResDyn, "EM.OverflowResidualDynamicScalingDesc".Translate());
		if (MilkCumSettings.overflowResidualDynamicScaling)
		{
			list.Gap(4f);
			Rect rResL = list.GetRect(UNIT_SIZE);
			float refL = MilkCumSettings.overflowResidualLactationRefL;
			Widgets.HorizontalSlider(rResL, ref refL, new FloatRange(0.1f, 5f), "EM.OverflowResidualLactationRefL".Translate(refL.ToString("F2")), 0.05f);
			MilkCumSettings.overflowResidualLactationRefL = refL;
			TooltipHandler.TipRegion(rResL, "EM.OverflowResidualLactationRefLDesc".Translate());
			list.Gap(4f);
			Rect rResI = list.GetRect(UNIT_SIZE);
			float boostI = MilkCumSettings.overflowResidualInflammationBoost;
			Widgets.HorizontalSlider(rResI, ref boostI, new FloatRange(0f, 2f), "EM.OverflowResidualInflammationBoost".Translate(boostI.ToString("F2")), 0.05f);
			MilkCumSettings.overflowResidualInflammationBoost = boostI;
			TooltipHandler.TipRegion(rResI, "EM.OverflowResidualInflammationBoostDesc".Translate());
		}
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.DrugLactationLevelCap", "EM.UISection.DrugLactationLevelCapDesc", 0f);
		Rect rLactationCap = list.GetRect(UNIT_SIZE);
		float lactationLevelCap = MilkCumSettings.lactationLevelCap;
		string capLabel = lactationLevelCap <= 0f ? "EM.LactationLevelCapOff".Translate() : lactationLevelCap.ToString("F1");
		Widgets.HorizontalSlider(rLactationCap, ref lactationLevelCap, new FloatRange(0f, 10f), "EM.LactationLevelCap".Translate(capLabel), 0.5f);
		MilkCumSettings.lactationLevelCap = lactationLevelCap;
		TooltipHandler.TipRegion(rLactationCap, "EM.LactationLevelCapDesc".Translate());
		list.Gap(4f);
		Rect rCapDurationMult = list.GetRect(UNIT_SIZE);
		float capDurationMult = MilkCumSettings.lactationLevelCapDurationMultiplier;
		Widgets.HorizontalSlider(rCapDurationMult, ref capDurationMult, new FloatRange(0.5f, 3f), "EM.LactationLevelCapDurationMultiplier".Translate(capDurationMult.ToString("F1")), 0.1f);
		MilkCumSettings.lactationLevelCapDurationMultiplier = capDurationMult;
		TooltipHandler.TipRegion(rCapDurationMult, "EM.LactationLevelCapDurationMultiplierDesc".Translate());
	}

	/// <summary>数值平衡 · 导管与模型：示意图、组织适应、导管进出与压力/导通（强度与节奏类滑条）。</summary>
	private void DrawBreastPoolTabAdvancedModel(Listing_Standard list)
	{
		DrawEmUISectionHeading(list, "EM.UISection.PoolSchematicPreview", "EM.UISection.PoolSchematicPreviewDesc", 0f);
		Rect rSchematic = list.GetRect(298f);
		LactationPoolSchematicGraph.DrawInRect(rSchematic);
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.FourLayerToggles", "EM.UISection.FourLayerTogglesDesc", 0f);
		Rect rPressure = list.GetRect(UNIT_SIZE);
		bool enablePressure = MilkCumSettings.enablePressureFactor;
		Widgets.CheckboxLabeled(rPressure, "EM.EnablePressureFactor".Translate(), ref enablePressure, false);
		MilkCumSettings.enablePressureFactor = enablePressure;
		TooltipHandler.TipRegion(rPressure, "EM.EnablePressureFactorDesc".Translate());
		list.Gap(2f);
		Rect rLetdown = list.GetRect(UNIT_SIZE);
		bool enableLetdown = MilkCumSettings.enableLetdownReflex;
		Widgets.CheckboxLabeled(rLetdown, "EM.EnableLetdownReflex".Translate(), ref enableLetdown, false);
		MilkCumSettings.enableLetdownReflex = enableLetdown;
		TooltipHandler.TipRegion(rLetdown, "EM.EnableLetdownReflexDesc".Translate());
		list.Gap(2f);
		Rect rHormone = list.GetRect(UNIT_SIZE);
		bool enableHormone = MilkCumSettings.enableHormoneSaturation;
		Widgets.CheckboxLabeled(rHormone, "EM.EnableHormoneSaturation".Translate(), ref enableHormone, false);
		MilkCumSettings.enableHormoneSaturation = enableHormone;
		TooltipHandler.TipRegion(rHormone, "EM.EnableHormoneSaturationDesc".Translate());
		list.Gap(2f);
		Rect rTissue = list.GetRect(UNIT_SIZE);
		bool enableTissue = MilkCumSettings.enableTissueAdaptation;
		Widgets.CheckboxLabeled(rTissue, "EM.EnableTissueAdaptation".Translate(), ref enableTissue, false);
		MilkCumSettings.enableTissueAdaptation = enableTissue;
		TooltipHandler.TipRegion(rTissue, "EM.EnableTissueAdaptationDesc".Translate());
		list.Gap(2f);
		Rect rMilkQ = list.GetRect(UNIT_SIZE);
		bool enableMilkQ = MilkCumSettings.enableMilkQuality;
		Widgets.CheckboxLabeled(rMilkQ, "EM.EnableMilkQuality".Translate(), ref enableMilkQ, false);
		MilkCumSettings.enableMilkQuality = enableMilkQ;
		TooltipHandler.TipRegion(rMilkQ, "EM.EnableMilkQualityDesc".Translate());
		list.Gap(2f);
		Rect rQNut = list.GetRect(UNIT_SIZE);
		bool qNut = MilkCumSettings.milkQualityAffectsNutrition;
		Widgets.CheckboxLabeled(rQNut, "EM.MilkQualityAffectsNutrition".Translate(), ref qNut, false);
		MilkCumSettings.milkQualityAffectsNutrition = qNut;
		TooltipHandler.TipRegion(rQNut, "EM.MilkQualityAffectsNutritionDesc".Translate());
		list.Gap(2f);
		Rect rVanillaQ = list.GetRect(UNIT_SIZE);
		bool mapVanillaQ = MilkCumSettings.mapBottleQualityToVanilla;
		Widgets.CheckboxLabeled(rVanillaQ, "EM.MapBottleQualityToVanilla".Translate(), ref mapVanillaQ, false);
		MilkCumSettings.mapBottleQualityToVanilla = mapVanillaQ;
		TooltipHandler.TipRegion(rVanillaQ, "EM.MapBottleQualityToVanillaDesc".Translate());
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.TissueAdaptation", "EM.UISection.TissueAdaptationDesc", 0f);
		Rect rSlowTheta = list.GetRect(UNIT_SIZE);
		float slowTheta = MilkCumSettings.adaptationSlowTheta;
		Widgets.HorizontalSlider(rSlowTheta, ref slowTheta, new FloatRange(0f, 0.01f), "EM.AdaptationSlowTheta".Translate(slowTheta.ToString("F4")), 0.0002f);
		MilkCumSettings.adaptationSlowTheta = slowTheta;
		TooltipHandler.TipRegion(rSlowTheta, "EM.AdaptationSlowThetaDesc".Translate());
		Rect rSlowOmega = list.GetRect(UNIT_SIZE);
		float slowOmega = MilkCumSettings.adaptationSlowOmega;
		Widgets.HorizontalSlider(rSlowOmega, ref slowOmega, new FloatRange(0f, 0.01f), "EM.AdaptationSlowOmega".Translate(slowOmega.ToString("F4")), 0.0002f);
		MilkCumSettings.adaptationSlowOmega = slowOmega;
		TooltipHandler.TipRegion(rSlowOmega, "EM.AdaptationSlowOmegaDesc".Translate());
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.DuctInflowRouting", "EM.UISection.DuctInflowRoutingDesc", 0f);
		Rect rSubsteps = list.GetRect(UNIT_SIZE);
		float substeps = MilkCumSettings.inflowEventSubsteps;
		Widgets.HorizontalSlider(rSubsteps, ref substeps, new FloatRange(1f, 12f), "EM.InflowEventSubsteps".Translate(Mathf.RoundToInt(substeps).ToString()), 1f);
		MilkCumSettings.inflowEventSubsteps = Mathf.Clamp(Mathf.RoundToInt(substeps), 1, 12);
		TooltipHandler.TipRegion(rSubsteps, "EM.InflowEventSubstepsDesc".Translate());
		Rect rBurst = list.GetRect(UNIT_SIZE);
		float burst = MilkCumSettings.inflowEventBurstDurationTicks;
		Widgets.HorizontalSlider(rBurst, ref burst, new FloatRange(0f, 1200f), "EM.InflowEventBurstDurationTicks".Translate(Mathf.RoundToInt(burst).ToString()), 30f);
		MilkCumSettings.inflowEventBurstDurationTicks = Mathf.Clamp(Mathf.RoundToInt(burst), 0, 1200);
		TooltipHandler.TipRegion(rBurst, "EM.InflowEventBurstDurationTicksDesc".Translate());
		Rect rSharedBudget = list.GetRect(UNIT_SIZE);
		bool sharedBudget = MilkCumSettings.inflowSharedMammaryBudget;
		Widgets.CheckboxLabeled(rSharedBudget, "EM.InflowSharedMammaryBudget".Translate(), ref sharedBudget, false);
		MilkCumSettings.inflowSharedMammaryBudget = sharedBudget;
		TooltipHandler.TipRegion(rSharedBudget, "EM.InflowSharedMammaryBudgetDesc".Translate());
		Rect rHopPenalty = list.GetRect(UNIT_SIZE);
		float hopPenalty = MilkCumSettings.ductHopPenaltyPerEdge;
		Widgets.HorizontalSlider(rHopPenalty, ref hopPenalty, new FloatRange(0f, 0.8f), "EM.DuctHopPenaltyPerEdge".Translate(hopPenalty.ToString("F2")), 0.02f);
		MilkCumSettings.ductHopPenaltyPerEdge = hopPenalty;
		TooltipHandler.TipRegion(rHopPenalty, "EM.DuctHopPenaltyPerEdgeDesc".Translate());
		Rect rInflowRes = list.GetRect(UNIT_SIZE);
		float inflowRes = MilkCumSettings.ductInflowInflammationResistance;
		Widgets.HorizontalSlider(rInflowRes, ref inflowRes, new FloatRange(0f, 4f), "EM.DuctInflowInflammationResistance".Translate(inflowRes.ToString("F2")), 0.05f);
		MilkCumSettings.ductInflowInflammationResistance = inflowRes;
		TooltipHandler.TipRegion(rInflowRes, "EM.DuctInflowInflammationResistanceDesc".Translate());
		list.Gap(6f);

		DrawEmUISectionHeading(list, "EM.UISection.DuctDrainAndMachine", "EM.UISection.DuctDrainAndMachineDesc", 0f);
		Rect rDrainResManual = list.GetRect(UNIT_SIZE);
		float drainResManual = MilkCumSettings.ductDrainInflammationResistanceManual;
		Widgets.HorizontalSlider(rDrainResManual, ref drainResManual, new FloatRange(0f, 4f), "EM.DuctDrainInflammationResistanceManual".Translate(drainResManual.ToString("F2")), 0.05f);
		MilkCumSettings.ductDrainInflammationResistanceManual = drainResManual;
		TooltipHandler.TipRegion(rDrainResManual, "EM.DuctDrainInflammationResistanceManualDesc".Translate());
		Rect rDrainResMachine = list.GetRect(UNIT_SIZE);
		float drainResMachine = MilkCumSettings.ductDrainInflammationResistanceMachine;
		Widgets.HorizontalSlider(rDrainResMachine, ref drainResMachine, new FloatRange(0f, 4f), "EM.DuctDrainInflammationResistanceMachine".Translate(drainResMachine.ToString("F2")), 0.05f);
		MilkCumSettings.ductDrainInflammationResistanceMachine = drainResMachine;
		TooltipHandler.TipRegion(rDrainResMachine, "EM.DuctDrainInflammationResistanceMachineDesc".Translate());
		Rect rMachineSuction = list.GetRect(UNIT_SIZE);
		float machineSuction = MilkCumSettings.ductMachineSuctionBonus;
		Widgets.HorizontalSlider(rMachineSuction, ref machineSuction, new FloatRange(0.5f, 2f), "EM.DuctMachineSuctionBonus".Translate(machineSuction.ToString("F2")), 0.02f);
		MilkCumSettings.ductMachineSuctionBonus = machineSuction;
		TooltipHandler.TipRegion(rMachineSuction, "EM.DuctMachineSuctionBonusDesc".Translate());
		Rect rPressureBase = list.GetRect(UNIT_SIZE);
		float pressureBase = MilkCumSettings.ductDrainPressureBase;
		Widgets.HorizontalSlider(rPressureBase, ref pressureBase, new FloatRange(0f, 2f), "EM.DuctDrainPressureBase".Translate(pressureBase.ToString("F2")), 0.02f);
		MilkCumSettings.ductDrainPressureBase = pressureBase;
		TooltipHandler.TipRegion(rPressureBase, "EM.DuctDrainPressureBaseDesc".Translate());
		Rect rPressureScale = list.GetRect(UNIT_SIZE);
		float pressureScale = MilkCumSettings.ductDrainPressureScale;
		Widgets.HorizontalSlider(rPressureScale, ref pressureScale, new FloatRange(0f, 2f), "EM.DuctDrainPressureScale".Translate(pressureScale.ToString("F2")), 0.02f);
		MilkCumSettings.ductDrainPressureScale = pressureScale;
		TooltipHandler.TipRegion(rPressureScale, "EM.DuctDrainPressureScaleDesc".Translate());
		Rect rCondMin = list.GetRect(UNIT_SIZE);
		float condMin = MilkCumSettings.ductConductanceMin;
		Widgets.HorizontalSlider(rCondMin, ref condMin, new FloatRange(0.01f, 1f), "EM.DuctConductanceMin".Translate(condMin.ToString("F2")), 0.01f);
		MilkCumSettings.ductConductanceMin = condMin;
		TooltipHandler.TipRegion(rCondMin, "EM.DuctConductanceMinDesc".Translate());
		Rect rCondMax = list.GetRect(UNIT_SIZE);
		float condMax = MilkCumSettings.ductConductanceMax;
		Widgets.HorizontalSlider(rCondMax, ref condMax, new FloatRange(MilkCumSettings.ductConductanceMin, 3f), "EM.DuctConductanceMax".Translate(condMax.ToString("F2")), 0.02f);
		MilkCumSettings.ductConductanceMax = condMax;
		TooltipHandler.TipRegion(rCondMax, "EM.DuctConductanceMaxDesc".Translate());
	}

	/// <summary>数值平衡 · 殖民者加成：泌乳属性增益与参数提示。</summary>
	private void DrawBreastPoolTabColonistExtras(Listing_Standard list)
	{
		DrawEmUISectionHeading(list, "EM.UISection.LactationColonistStatGain", "EM.UISection.LactationColonistStatGainDesc", 0f);
		Rect rLactatingGain = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rLactatingGain, "EM.LactatingGain".Translate(), ref MilkCumSettings.lactatingGainEnabled, false);
		{ string t = "EM.LactatingGainDesc".Translate(); TooltipHandler.TipRegion(rLactatingGain, string.IsNullOrEmpty(t) ? "EM.LactatingGainDesc" : t); }
		list.Gap(4f);
		float pct = MilkCumSettings.lactatingGainCapModPercent;
		Rect rPct = list.GetRect(UNIT_SIZE);
		Widgets.HorizontalSlider(rPct, ref pct, new FloatRange(0f, 0.20f), "EM.LactatingGainPercent".Translate(pct.ToStringPercent()), 0.01f);
		MilkCumSettings.lactatingGainCapModPercent = pct;
		list.Gap(8f);
		GUI.color = Color.gray;
		list.Label("EM.BreastPoolParamsHint".Translate());
		GUI.color = Color.white;
	}
}
