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

	private float DrawHealthSection(Rect content)
	{
		var list = new Listing_Standard();
		list.Begin(content);
		try
		{
			DrawMastitisBlock(list);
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
		GUI.color = Color.gray;
		list.Label("EM.SectionDesc_Mastitis".Translate());
		GUI.color = Color.white;
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.UISection.MastitisSwitches", "EM.UISection.MastitisSwitchesDesc", 0f);
		Rect rAllowMastitis = list.GetRect(UNIT_SIZE);
		bool allowMastitis = MilkCumSettings.allowMastitis;
		Widgets.CheckboxLabeled(rAllowMastitis, "EM.AllowMastitis".Translate(), ref allowMastitis, false);
		MilkCumSettings.allowMastitis = allowMastitis;
		TooltipHandler.TipRegion(rAllowMastitis, "EM.AllowMastitisDesc".Translate());
		list.Gap(6f);
		Rect rInflamEnable = list.GetRect(UNIT_SIZE);
		bool enableInflam = MilkCumSettings.enableInflammationModel;
		Widgets.CheckboxLabeled(rInflamEnable, "EM.EnableInflammationModel".Translate(), ref enableInflam, false);
		MilkCumSettings.enableInflammationModel = enableInflam;
		TooltipHandler.TipRegion(rInflamEnable, "EM.EnableInflammationModelDesc".Translate());
		list.Gap(4f);
		GUI.color = Color.gray;
		list.Label("EM.InflammationModelSection".Translate());
		list.Label("EM.InflammationDoesNotGateStimulusHint".Translate());
		GUI.color = Color.white;
		bool inflamGui = GUI.enabled;
		GUI.enabled = MilkCumSettings.enableInflammationModel;
		list.Gap(4f);
		Rect rIa = list.GetRect(UNIT_SIZE);
		float ia = MilkCumSettings.inflammationAlpha;
		Widgets.HorizontalSlider(rIa, ref ia, new FloatRange(0f, 8f), "EM.InflammationAlpha".Translate(MilkCumSettings.inflammationAlpha.ToString("F2")), 0.05f);
		MilkCumSettings.inflammationAlpha = ia;
		TooltipHandler.TipRegion(rIa, "EM.InflammationAlphaDesc".Translate());
		list.Gap(4f);
		Rect rIb = list.GetRect(UNIT_SIZE);
		float ib = MilkCumSettings.inflammationBeta;
		Widgets.HorizontalSlider(rIb, ref ib, new FloatRange(0f, 1f), "EM.InflammationBeta".Translate(MilkCumSettings.inflammationBeta.ToString("F2")), 0.02f);
		MilkCumSettings.inflammationBeta = ib;
		TooltipHandler.TipRegion(rIb, "EM.InflammationBetaDesc".Translate());
		list.Gap(4f);
		Rect rIg = list.GetRect(UNIT_SIZE);
		float ig = MilkCumSettings.inflammationGamma;
		Widgets.HorizontalSlider(rIg, ref ig, new FloatRange(0f, 1f), "EM.InflammationGamma".Translate(MilkCumSettings.inflammationGamma.ToString("F2")), 0.02f);
		MilkCumSettings.inflammationGamma = ig;
		TooltipHandler.TipRegion(rIg, "EM.InflammationGammaDesc".Translate());
		list.Gap(4f);
		Rect rIr = list.GetRect(UNIT_SIZE);
		float ir = MilkCumSettings.inflammationRho;
		Widgets.HorizontalSlider(rIr, ref ir, new FloatRange(0.001f, 0.5f), "EM.InflammationRho".Translate(MilkCumSettings.inflammationRho.ToString("F3")), 0.005f);
		MilkCumSettings.inflammationRho = ir;
		TooltipHandler.TipRegion(rIr, "EM.InflammationRhoDesc".Translate());
		list.Gap(4f);
		Rect rIc = list.GetRect(UNIT_SIZE);
		float ic = MilkCumSettings.inflammationCrit;
		Widgets.HorizontalSlider(rIc, ref ic, new FloatRange(0.2f, 3f), "EM.InflammationCrit".Translate(MilkCumSettings.inflammationCrit.ToString("F2")), 0.05f);
		MilkCumSettings.inflammationCrit = ic;
		TooltipHandler.TipRegion(rIc, "EM.InflammationCritDesc".Translate());
		list.Gap(4f);
		Rect rIst = list.GetRect(UNIT_SIZE);
		float ist = MilkCumSettings.inflammationStasisFullnessThreshold;
		Widgets.HorizontalSlider(rIst, ref ist, new FloatRange(0.5f, 0.99f), "EM.InflammationStasisFullnessThreshold".Translate(MilkCumSettings.inflammationStasisFullnessThreshold.ToString("F2")), 0.01f);
		MilkCumSettings.inflammationStasisFullnessThreshold = ist;
		TooltipHandler.TipRegion(rIst, "EM.InflammationStasisFullnessThresholdDesc".Translate());
		list.Gap(4f);
		Rect rIse = list.GetRect(UNIT_SIZE);
		float ise = MilkCumSettings.inflammationStasisExponent;
		Widgets.HorizontalSlider(rIse, ref ise, new FloatRange(1f, 4f), "EM.InflammationStasisExponent".Translate(MilkCumSettings.inflammationStasisExponent.ToString("F1")), 0.1f);
		MilkCumSettings.inflammationStasisExponent = ise;
		TooltipHandler.TipRegion(rIse, "EM.InflammationStasisExponentDesc".Translate());
		list.Gap(4f);
		Rect rIhb = list.GetRect(UNIT_SIZE);
		float ihb = MilkCumSettings.inflammationHygieneBaselineFactor;
		Widgets.HorizontalSlider(rIhb, ref ihb, new FloatRange(0f, 1f), "EM.InflammationHygieneBaselineFactor".Translate(MilkCumSettings.inflammationHygieneBaselineFactor.ToString("F2")), 0.02f);
		MilkCumSettings.inflammationHygieneBaselineFactor = ihb;
		TooltipHandler.TipRegion(rIhb, "EM.InflammationHygieneBaselineFactorDesc".Translate());
		list.Gap(4f);
		Rect rIds = list.GetRect(UNIT_SIZE);
		float ids = MilkCumSettings.inflammationDrainReliefScale;
		Widgets.HorizontalSlider(rIds, ref ids, new FloatRange(0f, 2f), "EM.InflammationDrainReliefScale".Translate(MilkCumSettings.inflammationDrainReliefScale.ToString("F2")), 0.02f);
		MilkCumSettings.inflammationDrainReliefScale = ids;
		TooltipHandler.TipRegion(rIds, "EM.InflammationDrainReliefScaleDesc".Translate());
		list.Gap(4f);
		Rect rIdm = list.GetRect(UNIT_SIZE);
		float idm = MilkCumSettings.inflammationDrainReliefMaxPerEvent;
		Widgets.HorizontalSlider(rIdm, ref idm, new FloatRange(0f, 0.5f), "EM.InflammationDrainReliefMaxPerEvent".Translate(MilkCumSettings.inflammationDrainReliefMaxPerEvent.ToString("F2")), 0.01f);
		MilkCumSettings.inflammationDrainReliefMaxPerEvent = idm;
		TooltipHandler.TipRegion(rIdm, "EM.InflammationDrainReliefMaxPerEventDesc".Translate());
		GUI.enabled = inflamGui;
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.UISection.MastitisMtbAndRisk", "EM.UISection.MastitisMtbAndRiskDesc", 0f);
		Rect rMtb = list.GetRect(UNIT_SIZE);
		float mastitisBaseMtbDays = MilkCumSettings.mastitisBaseMtbDays;
		Widgets.HorizontalSlider(rMtb, ref mastitisBaseMtbDays, new FloatRange(0.2f, 10f), "EM.MastitisBaseMtbDays".Translate(MilkCumSettings.mastitisBaseMtbDays.ToString("F1")), 0.1f);
		MilkCumSettings.mastitisBaseMtbDays = mastitisBaseMtbDays;
		list.Gap(6f);
		Rect rOverFull = list.GetRect(UNIT_SIZE);
		float overFullnessRiskMultiplier = MilkCumSettings.overFullnessRiskMultiplier;
		Widgets.HorizontalSlider(rOverFull, ref overFullnessRiskMultiplier, new FloatRange(0.5f, 5f), "EM.OverFullnessRiskMultiplier".Translate(MilkCumSettings.overFullnessRiskMultiplier.ToString("F1")), 0.1f);
		MilkCumSettings.overFullnessRiskMultiplier = overFullnessRiskMultiplier;
		list.Gap(6f);
		Rect rHygiene = list.GetRect(UNIT_SIZE);
		float hygieneRiskMultiplier = MilkCumSettings.hygieneRiskMultiplier;
		Widgets.HorizontalSlider(rHygiene, ref hygieneRiskMultiplier, new FloatRange(0.5f, 3f), "EM.HygieneRiskMultiplier".Translate(MilkCumSettings.hygieneRiskMultiplier.ToString("F1")), 0.1f);
		MilkCumSettings.hygieneRiskMultiplier = hygieneRiskMultiplier;
		list.Gap(6f);
		Rect rInfection = list.GetRect(UNIT_SIZE);
		float mastitisInfectionRiskFactor = MilkCumSettings.mastitisInfectionRiskFactor;
		Widgets.HorizontalSlider(rInfection, ref mastitisInfectionRiskFactor, new FloatRange(1f, 3f), "EM.MastitisInfectionRiskFactor".Translate(MilkCumSettings.mastitisInfectionRiskFactor.ToString("F1")), 0.05f);
		MilkCumSettings.mastitisInfectionRiskFactor = mastitisInfectionRiskFactor;
		TooltipHandler.TipRegion(rInfection, "EM.MastitisInfectionRiskFactorDesc".Translate());
		list.Gap(6f);
		Rect rMtbHuman = list.GetRect(UNIT_SIZE);
		float mastitisMtbDaysMultiplierHumanlike = MilkCumSettings.mastitisMtbDaysMultiplierHumanlike;
		Widgets.HorizontalSlider(rMtbHuman, ref mastitisMtbDaysMultiplierHumanlike, new FloatRange(0.1f, 3f), "EM.MastitisMtbDaysMultiplierHumanlike".Translate(MilkCumSettings.mastitisMtbDaysMultiplierHumanlike.ToString("F2")), 0.05f);
		MilkCumSettings.mastitisMtbDaysMultiplierHumanlike = mastitisMtbDaysMultiplierHumanlike;
		TooltipHandler.TipRegion(rMtbHuman, "EM.MastitisMtbDaysMultiplierHumanlikeDesc".Translate());
		list.Gap(6f);
		Rect rMtbAnimal = list.GetRect(UNIT_SIZE);
		float mastitisMtbDaysMultiplierAnimal = MilkCumSettings.mastitisMtbDaysMultiplierAnimal;
		Widgets.HorizontalSlider(rMtbAnimal, ref mastitisMtbDaysMultiplierAnimal, new FloatRange(0.1f, 3f), "EM.MastitisMtbDaysMultiplierAnimal".Translate(MilkCumSettings.mastitisMtbDaysMultiplierAnimal.ToString("F2")), 0.05f);
		MilkCumSettings.mastitisMtbDaysMultiplierAnimal = mastitisMtbDaysMultiplierAnimal;
		TooltipHandler.TipRegion(rMtbAnimal, "EM.MastitisMtbDaysMultiplierAnimalDesc".Translate());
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
		DrawEmUISectionHeading(list, "EM.UISection.OverflowFilthAndLetters", "EM.UISection.OverflowFilthAndLettersDesc", 0f);
		string overflowFilth = MilkCumSettings.overflowFilthDefName ?? "";
		Rect rFilth = list.GetRect(UNIT_SIZE);
		Widgets.Label(rFilth.LeftHalf(), "EM.OverflowFilthDefName".Translate());
		overflowFilth = Widgets.TextField(rFilth.RightHalf(), overflowFilth, 64);
		MilkCumSettings.overflowFilthDefName = overflowFilth?.Trim() ?? "Filth_Vomit";
		list.Gap(4f);
		Rect rFullPoolLetter = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rFullPoolLetter, "EM.EnableFullPoolLetter".Translate(), ref MilkCumSettings.enableFullPoolLetter, false);
		TooltipHandler.TipRegion(rFullPoolLetter, "EM.EnableFullPoolLetterDesc".Translate());
		list.Gap(4f);
		Rect rCooldown = list.GetRect(UNIT_SIZE);
		float cooldownDays = MilkCumSettings.fullPoolLetterCooldownDays;
		Widgets.HorizontalSlider(rCooldown, ref cooldownDays, new FloatRange(0.5f, 7f), "EM.FullPoolLetterCooldownDays".Translate(cooldownDays.ToString("F1")), 0.5f);
		MilkCumSettings.fullPoolLetterCooldownDays = cooldownDays;
		TooltipHandler.TipRegion(rCooldown, "EM.FullPoolLetterCooldownDaysDesc".Translate());
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.UISection.DrugTimingReference", "EM.BreastPoolParamsInToleranceHint", 0f);
		DrawEmUISectionHeading(list, "EM.UISection.MilkingAiPreference", "EM.UISection.MilkingAiPreferenceDesc", 0f);
		Rect rAiFullness = list.GetRect(UNIT_SIZE);
		bool aiPreferHighFullnessTargets = MilkCumSettings.aiPreferHighFullnessTargets;
		Widgets.CheckboxLabeled(rAiFullness, "EM.AiPreferHighFullnessTargets".Translate(), ref aiPreferHighFullnessTargets, false);
		MilkCumSettings.aiPreferHighFullnessTargets = aiPreferHighFullnessTargets;
		TooltipHandler.TipRegion(rAiFullness, "EM.AiPreferHighFullnessTargetsDesc".Translate());
	}
}
