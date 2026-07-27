using MilkCum.Core.Settings;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public partial class Widget_AdvancedSettings
{
	private float DrawHealthSection(Rect content)
	{
		var list = SettingsWidgets.BeginListing(content, twoColumn: true);
		try
		{
			DrawMastitisBlock(list);
			list.NewColumn();
			list.Gap(12f);
			DrawOverflowBlock(list);
		}
		finally
		{
			GUI.color = Color.white;
			GUI.enabled = true;
			list.End();
		}
		return list.MaxColumnHeightSeen;
	}

	private void DrawMastitisBlock(Listing_Standard list)
	{
		bool prevEnabled = GUI.enabled;
		try
		{
			DrawMastitisBlockCore(list);
		}
		finally
		{
			GUI.color = Color.white;
			GUI.enabled = prevEnabled;
		}
	}

	private void DrawMastitisBlockCore(Listing_Standard list)
	{
		SettingsWidgets.SectionHeading(list, "EM.UISection.MastitisSwitches", "EM.SectionDesc_Mastitis", 0f);
		bool allowMastitis = MilkCumSettings.allowMastitis;
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.AllowMastitis", "EM.AllowMastitisDesc", ref allowMastitis);
		MilkCumSettings.allowMastitis = allowMastitis;
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnableInflammationModel", "EM.EnableInflammationModelDesc", ref MilkCumSettings.enableInflammationModel);

		SettingsWidgets.SectionHeading(list, "EM.InflammationModelSection", "EM.InflammationDoesNotGateStimulusHint", 4f);
		bool inflamGui = GUI.enabled;
		GUI.enabled = MilkCumSettings.enableInflammationModel;

		MilkCumSettings.inflammationAlpha = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationAlpha".Translate(MilkCumSettings.inflammationAlpha.ToString("F2")),
			MilkCumSettings.inflammationAlpha, 0f, 8f,
			"EM.InflammationAlphaDesc".Translate());
		MilkCumSettings.inflammationBeta = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationBeta".Translate(MilkCumSettings.inflammationBeta.ToString("F2")),
			MilkCumSettings.inflammationBeta, 0f, 1f,
			"EM.InflammationBetaDesc".Translate());
		MilkCumSettings.inflammationGamma = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationGamma".Translate(MilkCumSettings.inflammationGamma.ToString("F2")),
			MilkCumSettings.inflammationGamma, 0f, 1f,
			"EM.InflammationGammaDesc".Translate());
		MilkCumSettings.inflammationRho = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationRho".Translate(MilkCumSettings.inflammationRho.ToString("F3")),
			MilkCumSettings.inflammationRho, 0.001f, 0.5f,
			"EM.InflammationRhoDesc".Translate());
		MilkCumSettings.inflammationCrit = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationCrit".Translate(MilkCumSettings.inflammationCrit.ToString("F2")),
			MilkCumSettings.inflammationCrit, 0.2f, 3f,
			"EM.InflammationCritDesc".Translate());
		MilkCumSettings.inflammationStasisFullnessThreshold = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationStasisFullnessThreshold".Translate(MilkCumSettings.inflammationStasisFullnessThreshold.ToString("F2")),
			MilkCumSettings.inflammationStasisFullnessThreshold, 0.5f, 0.99f,
			"EM.InflammationStasisFullnessThresholdDesc".Translate());
		MilkCumSettings.inflammationStasisExponent = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationStasisExponent".Translate(MilkCumSettings.inflammationStasisExponent.ToString("F1")),
			MilkCumSettings.inflammationStasisExponent, 1f, 4f,
			"EM.InflammationStasisExponentDesc".Translate());
		MilkCumSettings.inflammationHygieneBaselineFactor = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationHygieneBaselineFactor".Translate(MilkCumSettings.inflammationHygieneBaselineFactor.ToString("F2")),
			MilkCumSettings.inflammationHygieneBaselineFactor, 0f, 1f,
			"EM.InflammationHygieneBaselineFactorDesc".Translate());
		MilkCumSettings.inflammationDrainReliefScale = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationDrainReliefScale".Translate(MilkCumSettings.inflammationDrainReliefScale.ToString("F2")),
			MilkCumSettings.inflammationDrainReliefScale, 0f, 2f,
			"EM.InflammationDrainReliefScaleDesc".Translate());
		MilkCumSettings.inflammationDrainReliefMaxPerEvent = SettingsWidgets.SliderLabeled(
			list,
			"EM.InflammationDrainReliefMaxPerEvent".Translate(MilkCumSettings.inflammationDrainReliefMaxPerEvent.ToString("F2")),
			MilkCumSettings.inflammationDrainReliefMaxPerEvent, 0f, 0.5f,
			"EM.InflammationDrainReliefMaxPerEventDesc".Translate());

		GUI.enabled = inflamGui;
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.MastitisMtbAndRisk", "EM.UISection.MastitisMtbAndRiskDesc", 0f);
		MilkCumSettings.mastitisBaseMtbDays = SettingsWidgets.SliderLabeled(
			list,
			"EM.MastitisBaseMtbDays".Translate(MilkCumSettings.mastitisBaseMtbDays.ToString("F1")),
			MilkCumSettings.mastitisBaseMtbDays, 0.2f, 10f);
		MilkCumSettings.overFullnessRiskMultiplier = SettingsWidgets.SliderLabeled(
			list,
			"EM.OverFullnessRiskMultiplier".Translate(MilkCumSettings.overFullnessRiskMultiplier.ToString("F1")),
			MilkCumSettings.overFullnessRiskMultiplier, 0.5f, 5f);
		MilkCumSettings.hygieneRiskMultiplier = SettingsWidgets.SliderLabeled(
			list,
			"EM.HygieneRiskMultiplier".Translate(MilkCumSettings.hygieneRiskMultiplier.ToString("F1")),
			MilkCumSettings.hygieneRiskMultiplier, 0.5f, 3f);
		MilkCumSettings.mastitisInfectionRiskFactor = SettingsWidgets.SliderLabeled(
			list,
			"EM.MastitisInfectionRiskFactor".Translate(MilkCumSettings.mastitisInfectionRiskFactor.ToString("F1")),
			MilkCumSettings.mastitisInfectionRiskFactor, 1f, 3f,
			"EM.MastitisInfectionRiskFactorDesc".Translate());
		MilkCumSettings.mastitisMtbDaysMultiplierHumanlike = SettingsWidgets.SliderLabeled(
			list,
			"EM.MastitisMtbDaysMultiplierHumanlike".Translate(MilkCumSettings.mastitisMtbDaysMultiplierHumanlike.ToString("F2")),
			MilkCumSettings.mastitisMtbDaysMultiplierHumanlike, 0.1f, 3f,
			"EM.MastitisMtbDaysMultiplierHumanlikeDesc".Translate());
		MilkCumSettings.mastitisMtbDaysMultiplierAnimal = SettingsWidgets.SliderLabeled(
			list,
			"EM.MastitisMtbDaysMultiplierAnimal".Translate(MilkCumSettings.mastitisMtbDaysMultiplierAnimal.ToString("F2")),
			MilkCumSettings.mastitisMtbDaysMultiplierAnimal, 0.1f, 3f,
			"EM.MastitisMtbDaysMultiplierAnimalDesc".Translate());
	}

	private void DrawOverflowBlock(Listing_Standard list)
	{
		bool prevEnabled = GUI.enabled;
		try
		{
			DrawOverflowBlockCore(list);
		}
		finally
		{
			GUI.color = Color.white;
			GUI.enabled = prevEnabled;
		}
	}

	private void DrawOverflowBlockCore(Listing_Standard list)
	{
		GUI.color = Color.gray;
		list.Label("EM.ToleranceVanillaOnlyBody".Translate());
		GUI.color = Color.white;
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.OverflowFilthAndLetters", "EM.UISection.OverflowFilthAndLettersDesc", 0f);
		string overflowFilth = MilkCumSettings.overflowFilthDefName ?? "";
		Rect rFilth = list.GetRect(Text.LineHeight);
		Widgets.Label(rFilth.LeftHalf(), "EM.OverflowFilthDefName".Translate());
		overflowFilth = Widgets.TextField(rFilth.RightHalf(), overflowFilth, 64);
		MilkCumSettings.overflowFilthDefName = overflowFilth?.Trim() ?? "Filth_Vomit";

		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnableFullPoolLetter", "EM.EnableFullPoolLetterDesc",
			ref MilkCumSettings.enableFullPoolLetter);
		if (MilkCumSettings.enableFullPoolLetter)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 3f);
			MilkCumSettings.fullPoolLetterCooldownDays = SettingsWidgets.SliderLabeled(
				sec,
				"EM.FullPoolLetterCooldownDays".Translate(MilkCumSettings.fullPoolLetterCooldownDays.ToString("F1")),
				MilkCumSettings.fullPoolLetterCooldownDays, 0.5f, 7f,
				"EM.FullPoolLetterCooldownDaysDesc".Translate());
			SettingsWidgets.EndNested(list, sec);
		}

		SettingsWidgets.SectionHeading(list, "EM.UISection.DrugTimingReference", "EM.BreastPoolParamsInToleranceHint");
		SettingsWidgets.SectionHeading(list, "EM.UISection.MilkingAiPreference", "EM.UISection.MilkingAiPreferenceDesc");
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.AiPreferHighFullnessTargets", "EM.AiPreferHighFullnessTargetsDesc",
			ref MilkCumSettings.aiPreferHighFullnessTargets);
	}
}
