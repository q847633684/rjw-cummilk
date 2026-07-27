using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Core.Utils;
using MilkCum.Integration;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public partial class Widget_AdvancedSettings
{
	private float DrawBreastPoolMain(Rect content, int balanceSubTab)
	{
		// 泌乳数值页内容较长，单栏更易读；控件已全部 Label+Slider / CheckboxLabeled tip。
		var list = SettingsWidgets.BeginListing(content, twoColumn: false);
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
		SettingsWidgets.SectionHeading(list, "EM.UISection.BalanceBreastPoolPage", "EM.SectionDesc_BreastPool", 0f);
		GUI.color = Color.gray;
		list.Label("EM.UISection.BalanceVsRealismHint".Translate());
		GUI.color = Color.white;
		list.Gap(6f);
	}

	private static void DrawBreastPoolTabRealism(Listing_Standard list) => DrawRealismSettingsBlock(list);

	private static void DrawRealismSettingsBlock(Listing_Standard list)
	{
		SettingsWidgets.ResetPageButton(list, SettingsPageDefaults.ResetRealism);
		list.Gap(4f);
		SettingsWidgets.SectionHeading(list, "EM.Realism.Section", "EM.Realism.SectionDesc", 0f);
		GUI.color = Color.gray;
		list.Label("EM.Realism.TopologyElsewhereHint".Translate());
		GUI.color = Color.white;
		list.Gap(4f);

		void Toggle(string key, ref bool v) => list.CheckboxLabeled(key.Translate(), ref v);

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

		SettingsWidgets.SectionHeading(list, "EM.UISection.Colostrum", "EM.UISection.ColostrumDesc", 0f);
		MilkCumSettings.colostrumDurationDays = SettingsWidgets.SliderLabeled(
			list,
			"EM.ColostrumDurationDays".Translate(MilkCumSettings.colostrumDurationDays.ToString("F1")),
			MilkCumSettings.colostrumDurationDays, 0.25f, 4f);
		MilkCumSettings.colostrumQualityBonus = SettingsWidgets.SliderLabeled(
			list,
			"EM.ColostrumQualityBonus".Translate(MilkCumSettings.colostrumQualityBonus.ToString("F2")),
			MilkCumSettings.colostrumQualityBonus, 0f, 0.4f);
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.StimulusLetdownSection", "EM.StimulusLetdownSectionDesc", 0f);
		Toggle("EM.Realism.StimulusSource", ref MilkCumSettings.realismStimulusSource);
		if (MilkCumSettings.realismStimulusSource)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 12f);
			MilkCumSettings.realismBabyStimulusMult = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.BabyStimulusMult".Translate(MilkCumSettings.realismBabyStimulusMult.ToString("F2")),
				MilkCumSettings.realismBabyStimulusMult, 0.5f, 2f);
			MilkCumSettings.realismHandStimulusMult = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.HandStimulusMult".Translate(MilkCumSettings.realismHandStimulusMult.ToString("F2")),
				MilkCumSettings.realismHandStimulusMult, 0.5f, 2f);
			MilkCumSettings.realismMachineStimulusMult = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.MachineStimulusMult".Translate(MilkCumSettings.realismMachineStimulusMult.ToString("F2")),
				MilkCumSettings.realismMachineStimulusMult, 0.3f, 1.5f);
			float burstUi = SettingsWidgets.SliderLabeled(
				sec,
				"EM.InflowEventBurstDurationTicks".Translate(MilkCumSettings.inflowEventBurstDurationTicks.ToString()),
				MilkCumSettings.inflowEventBurstDurationTicks, 0f, 1200f,
				"EM.InflowEventBurstDurationTicksDesc".Translate());
			MilkCumSettings.inflowEventBurstDurationTicks = Mathf.Clamp(Mathf.RoundToInt(burstUi), 0, 1200);
			SettingsWidgets.EndNested(list, sec);
		}

		if (MilkCumSettings.realismComplianceInflow)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 3f);
			MilkCumSettings.realismComplianceExponent = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.ComplianceExponent".Translate(MilkCumSettings.realismComplianceExponent.ToString("F2")),
				MilkCumSettings.realismComplianceExponent, 0.5f, 3f);
			SettingsWidgets.EndNested(list, sec);
		}

		if (MilkCumSettings.realismStretchBuffer)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 3f);
			MilkCumSettings.realismStretchExtraFraction = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.StretchExtraFraction".Translate(MilkCumSettings.realismStretchExtraFraction.ToString("F2")),
				MilkCumSettings.realismStretchExtraFraction, 0.05f, 0.45f);
			SettingsWidgets.EndNested(list, sec);
		}

		if (MilkCumSettings.realismPoolFedSelf)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 3f);
			MilkCumSettings.realismPoolFedSelfFoodTarget = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.PoolFedTarget".Translate(MilkCumSettings.realismPoolFedSelfFoodTarget.ToString("F2")),
				MilkCumSettings.realismPoolFedSelfFoodTarget, 0.1f, 0.9f);
			SettingsWidgets.EndNested(list, sec);
		}

		if (MilkCumSettings.realismWeaningCurve)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 3f);
			MilkCumSettings.realismWeaningHalfLifeDays = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.WeaningHalfLifeDays".Translate(MilkCumSettings.realismWeaningHalfLifeDays.ToString("F2")),
				MilkCumSettings.realismWeaningHalfLifeDays, 0.25f, 8f);
			SettingsWidgets.EndNested(list, sec);
		}

		if (MilkCumSettings.realismCircadian)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 3f);
			MilkCumSettings.realismCircadianAmplitude = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.CircadianAmplitude".Translate(MilkCumSettings.realismCircadianAmplitude.ToString("F2")),
				MilkCumSettings.realismCircadianAmplitude, 0f, 0.25f);
			SettingsWidgets.EndNested(list, sec);
		}

		if (MilkCumSettings.realismLactationEstablishment)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 6f);
			MilkCumSettings.realismEstablishmentDays = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.EstablishmentDays".Translate(MilkCumSettings.realismEstablishmentDays.ToString("F1")),
				MilkCumSettings.realismEstablishmentDays, 0.5f, 14f);
			MilkCumSettings.realismEstablishmentMinMult = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Realism.EstablishmentMinMult".Translate(MilkCumSettings.realismEstablishmentMinMult.ToString("F2")),
				MilkCumSettings.realismEstablishmentMinMult, 0.05f, 1f);
			SettingsWidgets.EndNested(list, sec);
		}
		GUI.color = Color.gray;
		list.Label("EM.Realism.LactationEstablishmentDesc".Translate());
		GUI.color = Color.white;
	}

	private void DrawBreastPoolTabCore(Listing_Standard list)
	{
		SettingsWidgets.SectionHeading(list, "EM.UISection.PoolCapacity", "EM.UISection.PoolCapacityDesc", 0f);
		GUI.color = Color.gray;
		list.Label("EM.RjwBreastSizeSectionHint".Translate());
		if (ModIntegrationGates.RjwModActive)
			list.Label("EM.RjwBreastPoolAutoLinked".Translate());
		list.Label("EM.BreastPoolBaseCapacityRjwVolumeOnly".Translate());
		GUI.color = Color.white;
		list.Gap(4f);

		bool prevSplit = MilkCumSettings.breastVirtualSideSplitEnabled;
		bool prevMulti = MilkCumSettings.breastVirtualSideSplitMultiPair;
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.BreastVirtualSideSplit", "EM.BreastVirtualSideSplitDesc",
			ref MilkCumSettings.breastVirtualSideSplitEnabled);
		if (MilkCumSettings.breastVirtualSideSplitEnabled)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight);
			SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.BreastVirtualSideSplitMultiPair", "EM.BreastVirtualSideSplitMultiPairDesc",
				ref MilkCumSettings.breastVirtualSideSplitMultiPair);
			SettingsWidgets.EndNested(list, sec);
		}
		if (prevSplit != MilkCumSettings.breastVirtualSideSplitEnabled || prevMulti != MilkCumSettings.breastVirtualSideSplitMultiPair)
			EventHelper.TriggerSettingsChanged();

		GUI.color = Color.gray;
		list.Label(MilkCumSettings.breastVirtualSideSplitEnabled
			? "EM.BreastPoolLayoutVirtualLROptional".Translate()
			: "EM.BreastPoolLayoutGroupOnly".Translate());
		GUI.color = Color.white;
		list.Gap(4f);

		MilkCumSettings.rjwBreastCapacityCoefficient = SettingsWidgets.SliderLabeled(
			list,
			"EM.RjwBreastCapacityCoefficient".Translate(MilkCumSettings.rjwBreastCapacityCoefficient.ToString("F2")),
			MilkCumSettings.rjwBreastCapacityCoefficient, 0.25f, 4f,
			"EM.RjwBreastCapacityCoefficientDescLong".Translate());
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.RjwShapeAndStageFlow", "EM.UISection.RjwShapeAndStageFlowDesc", 0f);
		MilkCumSettings.rjwNippleStageFlowBonusPercent = SettingsWidgets.SliderLabeled(
			list,
			"EM.RjwNippleStageFlowBonusPct".Translate(MilkCumSettings.rjwNippleStageFlowBonusPercent.ToString("F1")),
			MilkCumSettings.rjwNippleStageFlowBonusPercent, -15f, 15f,
			"EM.RjwNippleStageFlowBonusPctDesc".Translate());
		MilkCumSettings.rjwLactatingSeverityBonus = SettingsWidgets.SliderLabeled(
			list,
			"EM.RjwLactatingSeverityBonus".Translate(MilkCumSettings.rjwLactatingSeverityBonus.ToString("F2")),
			MilkCumSettings.rjwLactatingSeverityBonus, 0f, 1f,
			"EM.RjwLactatingSeverityBonusDesc".Translate());
		MilkCumSettings.rjwLactatingStretchSeverityBonus = SettingsWidgets.SliderLabeled(
			list,
			"EM.RjwLactatingStretchSeverityBonus".Translate(MilkCumSettings.rjwLactatingStretchSeverityBonus.ToString("F2")),
			MilkCumSettings.rjwLactatingStretchSeverityBonus, 0f, 1f,
			"EM.RjwLactatingStretchSeverityBonusDesc".Translate());
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.MilkingThroughput", "EM.UISection.MilkingThroughputDesc", 0f);
		MilkCumSettings.defaultFlowMultiplierForHumanlike = SettingsWidgets.SliderLabeled(
			list,
			"EM.DefaultFlowMultiplierForHumanlike".Translate(MilkCumSettings.defaultFlowMultiplierForHumanlike.ToString("F2")),
			MilkCumSettings.defaultFlowMultiplierForHumanlike, 0.25f, 2f,
			"EM.DefaultFlowMultiplierForHumanlikeDescLong".Translate());
		float milkingWorkBase = SettingsWidgets.SliderLabeled(
			list,
			"EM.MilkingWorkTotalBase".Translate(MilkCumSettings.milkingWorkTotalBase.ToString("F0")),
			MilkCumSettings.milkingWorkTotalBase, 15f, 180f,
			"EM.MilkingWorkTotalBaseDesc".Translate());
		MilkCumSettings.milkingWorkTotalBase = Mathf.Max(0.01f, milkingWorkBase);
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.OverflowResidual", "EM.UISection.OverflowResidualDesc", 0f);
		float overflowResidual = SettingsWidgets.SliderLabeled(
			list,
			"EM.OverflowResidualFlowFactor".Translate((MilkCumSettings.overflowResidualFlowFactor * 100f).ToString("F1") + "%"),
			MilkCumSettings.overflowResidualFlowFactor, 0f, 0.25f,
			"EM.OverflowResidualFlowFactorDesc".Translate());
		MilkCumSettings.overflowResidualFlowFactor = Mathf.Clamp01(overflowResidual);

		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.OverflowResidualDynamicScaling", "EM.OverflowResidualDynamicScalingDesc",
			ref MilkCumSettings.overflowResidualDynamicScaling);
		if (MilkCumSettings.overflowResidualDynamicScaling)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 6f);
			MilkCumSettings.overflowResidualLactationRefL = SettingsWidgets.SliderLabeled(
				sec,
				"EM.OverflowResidualLactationRefL".Translate(MilkCumSettings.overflowResidualLactationRefL.ToString("F2")),
				MilkCumSettings.overflowResidualLactationRefL, 0.1f, 5f,
				"EM.OverflowResidualLactationRefLDesc".Translate());
			MilkCumSettings.overflowResidualInflammationBoost = SettingsWidgets.SliderLabeled(
				sec,
				"EM.OverflowResidualInflammationBoost".Translate(MilkCumSettings.overflowResidualInflammationBoost.ToString("F2")),
				MilkCumSettings.overflowResidualInflammationBoost, 0f, 2f,
				"EM.OverflowResidualInflammationBoostDesc".Translate());
			SettingsWidgets.EndNested(list, sec);
		}
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.DrugLactationLevelCap", "EM.UISection.DrugLactationLevelCapDesc", 0f);
		string capLabel = MilkCumSettings.lactationLevelCap <= 0f
			? "EM.LactationLevelCapOff".Translate()
			: MilkCumSettings.lactationLevelCap.ToString("F1");
		MilkCumSettings.lactationLevelCap = SettingsWidgets.SliderLabeled(
			list,
			"EM.LactationLevelCap".Translate(capLabel),
			MilkCumSettings.lactationLevelCap, 0f, 10f,
			"EM.LactationLevelCapDesc".Translate());
		MilkCumSettings.lactationLevelCapDurationMultiplier = SettingsWidgets.SliderLabeled(
			list,
			"EM.LactationLevelCapDurationMultiplier".Translate(MilkCumSettings.lactationLevelCapDurationMultiplier.ToString("F1")),
			MilkCumSettings.lactationLevelCapDurationMultiplier, 0.5f, 3f,
			"EM.LactationLevelCapDurationMultiplierDesc".Translate());
	}

	private void DrawBreastPoolTabAdvancedModel(Listing_Standard list)
	{
		SettingsWidgets.SectionHeading(list, "EM.UISection.PoolSchematicPreview", "EM.UISection.PoolSchematicPreviewDesc", 0f);
		Rect rSchematic = list.GetRect(298f);
		LactationPoolSchematicGraph.DrawInRect(rSchematic);
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.FourLayerToggles", "EM.UISection.FourLayerTogglesDesc", 0f);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnablePressureFactor", "EM.EnablePressureFactorDesc", ref MilkCumSettings.enablePressureFactor);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnableLetdownReflex", "EM.EnableLetdownReflexDesc", ref MilkCumSettings.enableLetdownReflex);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnableHormoneSaturation", "EM.EnableHormoneSaturationDesc", ref MilkCumSettings.enableHormoneSaturation);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnableTissueAdaptation", "EM.EnableTissueAdaptationDesc", ref MilkCumSettings.enableTissueAdaptation);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnableMilkQuality", "EM.EnableMilkQualityDesc", ref MilkCumSettings.enableMilkQuality);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.MilkQualityAffectsNutrition", "EM.MilkQualityAffectsNutritionDesc", ref MilkCumSettings.milkQualityAffectsNutrition);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.MapBottleQualityToVanilla", "EM.MapBottleQualityToVanillaDesc", ref MilkCumSettings.mapBottleQualityToVanilla);
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.TissueAdaptation", "EM.UISection.TissueAdaptationDesc", 0f);
		MilkCumSettings.adaptationSlowTheta = SettingsWidgets.SliderLabeled(
			list,
			"EM.AdaptationSlowTheta".Translate(MilkCumSettings.adaptationSlowTheta.ToString("F4")),
			MilkCumSettings.adaptationSlowTheta, 0f, 0.01f,
			"EM.AdaptationSlowThetaDesc".Translate());
		MilkCumSettings.adaptationSlowOmega = SettingsWidgets.SliderLabeled(
			list,
			"EM.AdaptationSlowOmega".Translate(MilkCumSettings.adaptationSlowOmega.ToString("F4")),
			MilkCumSettings.adaptationSlowOmega, 0f, 0.01f,
			"EM.AdaptationSlowOmegaDesc".Translate());
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.DuctInflowRouting", "EM.UISection.DuctInflowRoutingDesc", 0f);
		float substeps = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflowEventSubsteps".Translate(MilkCumSettings.inflowEventSubsteps.ToString()),
			MilkCumSettings.inflowEventSubsteps, 1f, 12f,
			"EM.InflowEventSubstepsDesc".Translate());
		MilkCumSettings.inflowEventSubsteps = Mathf.Clamp(Mathf.RoundToInt(substeps), 1, 12);
		float burst = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflowEventBurstDurationTicks".Translate(MilkCumSettings.inflowEventBurstDurationTicks.ToString()),
			MilkCumSettings.inflowEventBurstDurationTicks, 0f, 1200f,
			"EM.InflowEventBurstDurationTicksDesc".Translate());
		MilkCumSettings.inflowEventBurstDurationTicks = Mathf.Clamp(Mathf.RoundToInt(burst), 0, 1200);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.InflowSharedMammaryBudget", "EM.InflowSharedMammaryBudgetDesc",
			ref MilkCumSettings.inflowSharedMammaryBudget);
		MilkCumSettings.ductHopPenaltyPerEdge = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctHopPenaltyPerEdge".Translate(MilkCumSettings.ductHopPenaltyPerEdge.ToString("F2")),
			MilkCumSettings.ductHopPenaltyPerEdge, 0f, 0.8f,
			"EM.DuctHopPenaltyPerEdgeDesc".Translate());
		MilkCumSettings.ductInflowInflammationResistance = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctInflowInflammationResistance".Translate(MilkCumSettings.ductInflowInflammationResistance.ToString("F2")),
			MilkCumSettings.ductInflowInflammationResistance, 0f, 4f,
			"EM.DuctInflowInflammationResistanceDesc".Translate());
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.DuctDrainAndMachine", "EM.UISection.DuctDrainAndMachineDesc", 0f);
		MilkCumSettings.ductDrainInflammationResistanceManual = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctDrainInflammationResistanceManual".Translate(MilkCumSettings.ductDrainInflammationResistanceManual.ToString("F2")),
			MilkCumSettings.ductDrainInflammationResistanceManual, 0f, 4f,
			"EM.DuctDrainInflammationResistanceManualDesc".Translate());
		MilkCumSettings.ductDrainInflammationResistanceMachine = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctDrainInflammationResistanceMachine".Translate(MilkCumSettings.ductDrainInflammationResistanceMachine.ToString("F2")),
			MilkCumSettings.ductDrainInflammationResistanceMachine, 0f, 4f,
			"EM.DuctDrainInflammationResistanceMachineDesc".Translate());
		MilkCumSettings.ductMachineSuctionBonus = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctMachineSuctionBonus".Translate(MilkCumSettings.ductMachineSuctionBonus.ToString("F2")),
			MilkCumSettings.ductMachineSuctionBonus, 0.5f, 2f,
			"EM.DuctMachineSuctionBonusDesc".Translate());
		MilkCumSettings.ductDrainPressureBase = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctDrainPressureBase".Translate(MilkCumSettings.ductDrainPressureBase.ToString("F2")),
			MilkCumSettings.ductDrainPressureBase, 0f, 2f,
			"EM.DuctDrainPressureBaseDesc".Translate());
		MilkCumSettings.ductDrainPressureScale = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctDrainPressureScale".Translate(MilkCumSettings.ductDrainPressureScale.ToString("F2")),
			MilkCumSettings.ductDrainPressureScale, 0f, 2f,
			"EM.DuctDrainPressureScaleDesc".Translate());
		MilkCumSettings.ductConductanceMin = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctConductanceMin".Translate(MilkCumSettings.ductConductanceMin.ToString("F2")),
			MilkCumSettings.ductConductanceMin, 0.01f, 1f,
			"EM.DuctConductanceMinDesc".Translate());
		MilkCumSettings.ductConductanceMax = SettingsWidgets.SliderLabeled(
			list,
			"EM.DuctConductanceMax".Translate(MilkCumSettings.ductConductanceMax.ToString("F2")),
			MilkCumSettings.ductConductanceMax, MilkCumSettings.ductConductanceMin, 3f,
			"EM.DuctConductanceMaxDesc".Translate());
	}

	private void DrawBreastPoolTabColonistExtras(Listing_Standard list)
	{
		SettingsWidgets.SectionHeading(list, "EM.UISection.LactationColonistStatGain", "EM.UISection.LactationColonistStatGainDesc", 0f);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.LactatingGain", "EM.LactatingGainDesc", ref MilkCumSettings.lactatingGainEnabled);
		if (MilkCumSettings.lactatingGainEnabled)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 3f);
			MilkCumSettings.lactatingGainCapModPercent = SettingsWidgets.SliderLabeled(
				sec,
				"EM.LactatingGainPercent".Translate(MilkCumSettings.lactatingGainCapModPercent.ToStringPercent()),
				MilkCumSettings.lactatingGainCapModPercent, 0f, 0.20f);
			SettingsWidgets.EndNested(list, sec);
		}
		list.Gap(8f);
		GUI.color = Color.gray;
		list.Label("EM.BreastPoolParamsHint".Translate());
		GUI.color = Color.white;
	}
}
