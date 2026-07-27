using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Core.Utils;
using MilkCum.Integration;
using MilkCum.Integration.RjwBallsOvaries;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public partial class Widget_AdvancedSettings
{
	/// <summary>外来工具：第三方桥接 + RJW；营养参数见泌乳→哺乳页。</summary>
	private float DrawIntegrationSectionExtended(Rect content)
	{
		var list = SettingsWidgets.BeginListing(content, twoColumn: true);
		SettingsWidgets.SectionHeading(list, "EM.UISection.ThirdPartyLactationBridge", "EM.UISection.ThirdPartyLactationBridgeDesc", 0f);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.BridgeExternalCompMilkableFullness", "EM.BridgeExternalCompMilkableFullnessDesc", ref MilkCumSettings.bridgeExternalCompMilkableFullness);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.BridgeExternalLactatingCharge", "EM.BridgeExternalLactatingChargeDesc", ref MilkCumSettings.bridgeExternalLactatingCharge);
		list.Gap(6f);
		GUI.color = Color.gray;
		list.Label("EM.NutritionNavHint".Translate("EM.Tab.Lactation".Translate(), "EM.SubTab.BreastfeedNutrition".Translate()));
		GUI.color = Color.white;
		list.Gap(6f);
		SettingsWidgets.SectionHeading(list, "EM.UISection.PrivacyAndMenu", "EM.UISection.PrivacyAndMenuDesc");
		SettingsWidgets.ResetPageButton(list, SettingsPageDefaults.ResetPrivacyAndMenu);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnableNursingPrivacyMood", "EM.EnableNursingPrivacyMoodDesc", ref MilkCumSettings.enableNursingPrivacyMood);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.EnableMilkingPrivacyMood", "EM.EnableMilkingPrivacyMoodDesc", ref MilkCumSettings.enableMilkingPrivacyMood);
		SettingsWidgets.SectionHeading(list, "EM.UISection.PermProlactinMenu", "EM.UISection.PermProlactinMenuDesc");
		SettingsWidgets.CheckboxLabeledText(list, "EM.MenuProlactinShow".Translate(Lang.Mechanoid), ref MilkCumSettings.showMechOptions);
		SettingsWidgets.CheckboxLabeledText(list, "EM.MenuProlactinShow".Translate(Lang.Colonist), ref MilkCumSettings.showColonistOptions);
		SettingsWidgets.CheckboxLabeledText(list, "EM.MenuProlactinShow".Translate(Lang.Slave), ref MilkCumSettings.showSlaveOptions);
		SettingsWidgets.CheckboxLabeledText(list, "EM.MenuProlactinShow".Translate(Lang.Prisoner), ref MilkCumSettings.showPrisonerOptions);
		SettingsWidgets.CheckboxLabeledText(list, "EM.MenuProlactinShow".Translate(Lang.Animal), ref MilkCumSettings.showAnimalOptions);
		SettingsWidgets.CheckboxLabeledText(list, "EM.MenuProlactinShow".Translate(Lang.Misc), ref MilkCumSettings.showMiscOptions);
		list.Gap(6f);
		if (ModIntegrationGates.RjwModActive)
		{
			list.NewColumn();
			list.Gap(12f);
			GUI.color = Color.gray;
			list.Label("EM.SectionDesc_RJW".Translate());
			GUI.color = Color.white;
			list.Gap(6f);
			DrawRjwBlock(list);
		}
		else
		{
			GUI.color = Color.gray;
			list.Label("EM.RequiresRJWMod".Translate());
			GUI.color = Color.white;
		}
		list.End();
		return list.MaxColumnHeightSeen;
	}

	private void DrawRjwBlock(Listing_Standard list)
	{
		GUI.color = Color.gray;
		list.Label("EM.RjwIntegrationBreastPoolNavHint".Translate("EM.Tab.Lactation".Translate(), "EM.SubTab.BalanceCore".Translate()));
		list.Label("EM.RjwIntegrationFeaturesAutoOn".Translate());
		GUI.color = Color.white;
		list.Gap(6f);

		SettingsWidgets.SectionHeading(list, "EM.UISection.RjwFertilityAndSexBoost", "EM.UISection.RjwFertilityAndSexBoostDesc", 0f);
		MilkCumSettings.rjwLactationFertilityFactor = SettingsWidgets.SliderLabeled(
			list,
			"EM.RjwLactationFertility".Translate(MilkCumSettings.rjwLactationFertilityFactor.ToStringPercent()),
			MilkCumSettings.rjwLactationFertilityFactor, 0f, 1f);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.RjwSexSatisfactionAfterNursing", "EM.RjwSexSatisfactionAfterNursingDesc",
			ref MilkCumSettings.rjwSexSatisfactionAfterNursingEnabled);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.RjwLactatingInSexDesc", "EM.RjwLactatingInSexDescDesc",
			ref MilkCumSettings.rjwLactatingInSexDescriptionEnabled);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.RjwSexAddsLactationBoost", "EM.RjwSexAddsLactationBoostDesc",
			ref MilkCumSettings.rjwSexAddsLactationBoost);
		if (MilkCumSettings.rjwSexAddsLactationBoost)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 3f);
			MilkCumSettings.rjwSexLactationBoostDeltaS = SettingsWidgets.SliderLabeled(
				sec,
				"EM.RjwSexLactationBoostDeltaS".Translate(MilkCumSettings.rjwSexLactationBoostDeltaS.ToString("F2")),
				MilkCumSettings.rjwSexLactationBoostDeltaS, 0f, 0.5f,
				"EM.RjwSexLactationBoostDeltaSDesc".Translate());
			SettingsWidgets.EndNested(list, sec);
		}

		SettingsWidgets.SectionHeading(list, "EM.UISection.RjwSexSuckling", "EM.UISection.RjwSexSucklingDesc");
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.RjwSexSucklingEnabled", "EM.RjwSexSucklingEnabledDesc",
			ref MilkCumSettings.rjwSexSucklingEnabled);
		if (MilkCumSettings.rjwSexSucklingEnabled)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 16f);
			SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.RjwSexSucklingRequirePermission", "EM.RjwSexSucklingRequirePermissionDesc",
				ref MilkCumSettings.rjwSexSucklingRequirePermission);
			SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.RjwSexSucklingOnlyBreastRelated", "EM.RjwSexSucklingOnlyBreastRelatedDesc",
				ref MilkCumSettings.rjwSexSucklingOnlyBreastRelated);
			SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.RjwSexSucklingOnOrgasmBonus", "EM.RjwSexSucklingOnOrgasmBonusDesc",
				ref MilkCumSettings.rjwSexSucklingOnOrgasmBonus);
			float interval = SettingsWidgets.SliderLabeled(
				sec,
				"EM.RjwSexSucklingIntervalTicks".Translate(MilkCumSettings.rjwSexSucklingIntervalTicks),
				MilkCumSettings.rjwSexSucklingIntervalTicks, 10f, 300f,
				"EM.RjwSexSucklingIntervalTicksDesc".Translate());
			MilkCumSettings.rjwSexSucklingIntervalTicks = Mathf.RoundToInt(interval);
			MilkCumSettings.rjwSexSucklingAmountScale = SettingsWidgets.SliderLabeled(
				sec,
				"EM.RjwSexSucklingAmountScale".Translate(MilkCumSettings.rjwSexSucklingAmountScale.ToStringPercent()),
				MilkCumSettings.rjwSexSucklingAmountScale, 0.05f, 1f,
				"EM.RjwSexSucklingAmountScaleDesc".Translate());
			if (MilkCumSettings.rjwSexSucklingOnOrgasmBonus)
			{
				MilkCumSettings.rjwSexSucklingOrgasmScale = SettingsWidgets.SliderLabeled(
					sec,
					"EM.RjwSexSucklingOrgasmScale".Translate(MilkCumSettings.rjwSexSucklingOrgasmScale.ToString("F1")),
					MilkCumSettings.rjwSexSucklingOrgasmScale, 0.5f, 3f,
					"EM.RjwSexSucklingOrgasmScaleDesc".Translate());
			}
			SettingsWidgets.EndNested(list, sec);
		}

		SettingsWidgets.SectionHeading(list, "EM.UISection.RjwExtendedCouplings", "EM.UISection.RjwExtendedCouplingsDesc");
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.RjwCouplingInflowMaster", "EM.RjwCouplingInflowMasterDesc",
			ref MilkCumSettings.rjwCouplingInflowMasterEnabled);
		if (MilkCumSettings.rjwCouplingInflowMasterEnabled)
		{
			bool couplingGui = GUI.enabled;
			GUI.enabled = ModIntegrationGates.RjwModActive;
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 28f);

			SettingsWidgets.CheckboxLabeledText(sec, "EM.RjwCouplingPregnancyInflow".Translate(),
				ref MilkCumSettings.rjwCouplingPregnancyInflowEnabled);
			if (MilkCumSettings.rjwCouplingPregnancyInflowEnabled)
			{
				MilkCumSettings.rjwCouplingPregnancyInflowExtent = SettingsWidgets.SliderLabeled(
					sec,
					"EM.RjwCouplingPregnancyExtent".Translate(MilkCumSettings.rjwCouplingPregnancyInflowExtent.ToStringPercent()),
					MilkCumSettings.rjwCouplingPregnancyInflowExtent, 0f, 0.3f);
			}

			SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.RjwCouplingMenstruationInflow", "EM.RjwCouplingMenstruationInflowDesc",
				ref MilkCumSettings.rjwCouplingMenstruationInflowEnabled);
			if (MilkCumSettings.rjwCouplingMenstruationInflowEnabled)
			{
				MilkCumSettings.rjwCouplingMenstruationInflowExtent = SettingsWidgets.SliderLabeled(
					sec,
					"EM.RjwCouplingMenstruationExtent".Translate(MilkCumSettings.rjwCouplingMenstruationInflowExtent.ToStringPercent()),
					MilkCumSettings.rjwCouplingMenstruationInflowExtent, 0f, 0.2f);
			}

			SettingsWidgets.CheckboxLabeledText(sec, "EM.RjwCouplingGeneMilkInflow".Translate(),
				ref MilkCumSettings.rjwCouplingGeneMilkInflowEnabled);
			if (MilkCumSettings.rjwCouplingGeneMilkInflowEnabled)
			{
				MilkCumSettings.rjwCouplingGeneMilkPerGenePct = SettingsWidgets.SliderLabeled(
					sec,
					"EM.RjwCouplingGeneMilkPerGene".Translate(MilkCumSettings.rjwCouplingGeneMilkPerGenePct.ToStringPercent()),
					MilkCumSettings.rjwCouplingGeneMilkPerGenePct, 0f, 0.12f);
			}

			SettingsWidgets.CheckboxLabeledText(sec, "EM.RjwCouplingBreastDamageInflow".Translate(),
				ref MilkCumSettings.rjwCouplingBreastDamageInflowEnabled);
			if (MilkCumSettings.rjwCouplingBreastDamageInflowEnabled)
			{
				MilkCumSettings.rjwCouplingBreastDamageMinInflowMult = SettingsWidgets.SliderLabeled(
					sec,
					"EM.RjwCouplingBreastDamageMinMult".Translate(MilkCumSettings.rjwCouplingBreastDamageMinInflowMult.ToStringPercent()),
					MilkCumSettings.rjwCouplingBreastDamageMinInflowMult, 0.4f, 1f);
			}

			SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.RjwCouplingHediffFlowBoost", "EM.RjwCouplingHediffFlowBoostDesc",
				ref MilkCumSettings.rjwCouplingHediffFlowBoostEnabled);
			if (MilkCumSettings.rjwCouplingHediffFlowBoostEnabled)
			{
				Rect rHedNames = sec.GetRect(Text.LineHeight * 1.5f);
				MilkCumSettings.rjwCouplingHediffFlowBoostDefNames = Widgets.TextField(rHedNames, MilkCumSettings.rjwCouplingHediffFlowBoostDefNames ?? "");
				TooltipHandler.TipRegion(rHedNames, "EM.RjwCouplingHediffNamesDesc".Translate());
				MilkCumSettings.rjwCouplingHediffFlowBoostPerMatch = SettingsWidgets.SliderLabeled(
					sec,
					"EM.RjwCouplingHediffBoostPer".Translate(MilkCumSettings.rjwCouplingHediffFlowBoostPerMatch.ToStringPercent()),
					MilkCumSettings.rjwCouplingHediffFlowBoostPerMatch, 0f, 0.25f);
			}

			SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.RjwPostBirthInflowBurst", "EM.RjwPostBirthInflowBurstDesc",
				ref MilkCumSettings.rjwPostBirthInflowBurstEnabled);
			SettingsWidgets.CheckboxLabeledText(sec, "EM.RjwCouplingHighPoolThought".Translate(),
				ref MilkCumSettings.rjwCouplingHighPoolThoughtEnabled);
			if (MilkCumSettings.rjwCouplingHighPoolThoughtEnabled)
			{
				MilkCumSettings.rjwCouplingHighPoolThoughtThreshold = SettingsWidgets.SliderLabeled(
					sec,
					"EM.RjwCouplingHighPoolThreshold".Translate(MilkCumSettings.rjwCouplingHighPoolThoughtThreshold.ToStringPercent()),
					MilkCumSettings.rjwCouplingHighPoolThoughtThreshold, 0.75f, 0.99f);
				float hiDays = MilkCumSettings.rjwCouplingHighPoolThoughtMinIntervalTicks / (float)GenDate.TicksPerDay;
				hiDays = SettingsWidgets.SliderLabeled(
					sec,
					"EM.RjwCouplingHighPoolIntervalDays".Translate(hiDays.ToString("F2")),
					hiDays, 0.05f, 2f);
				MilkCumSettings.rjwCouplingHighPoolThoughtMinIntervalTicks = Mathf.RoundToInt(hiDays * GenDate.TicksPerDay);
			}

			SettingsWidgets.EndNested(list, sec);
			GUI.enabled = couplingGui;
		}
		else
		{
			GUI.color = Color.gray;
			list.Label("EM.RjwCouplingInflowMasterOffHint".Translate());
			GUI.color = Color.white;
		}

		SettingsWidgets.SectionHeading(list, "EM.RjwPermanentBreastGainSection", "EM.RjwPermanentBreastGainDesc");
		bool rjwBreastGui = GUI.enabled;
		GUI.enabled = ModIntegrationGates.RjwModActive;
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.RjwPermanentBreastGain", "EM.RjwPermanentBreastGainDesc",
			ref MilkCumSettings.rjwPermanentBreastGainFromLactationEnabled);
		if (MilkCumSettings.rjwPermanentBreastGainFromLactationEnabled)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 6f);
			float daysPerMilestone = SettingsWidgets.SliderLabeled(
				sec,
				"EM.RjwPermanentBreastGainDays".Translate(MilkCumSettings.rjwPermanentBreastGainDaysPerMilestone.ToString("F1")),
				MilkCumSettings.rjwPermanentBreastGainDaysPerMilestone, 1f, 60f,
				"EM.RjwPermanentBreastGainDaysDesc".Translate());
			MilkCumSettings.rjwPermanentBreastGainDaysPerMilestone = Mathf.Max(0.1f, daysPerMilestone);
			float sevDelta = SettingsWidgets.SliderLabeled(
				sec,
				"EM.RjwPermanentBreastGainDelta".Translate(MilkCumSettings.rjwPermanentBreastGainSeverityDelta.ToString("F3")),
				MilkCumSettings.rjwPermanentBreastGainSeverityDelta, 0.01f, 0.15f,
				"EM.RjwPermanentBreastGainDeltaDesc".Translate());
			MilkCumSettings.rjwPermanentBreastGainSeverityDelta = Mathf.Clamp(sevDelta, 0.001f, 1f);
			SettingsWidgets.EndNested(list, sec);
		}
		GUI.enabled = rjwBreastGui;
	}

	/// <summary>精液页折叠区与旧 Ballz 子 Tab 共用：RJW Balls &amp; Ovaries 性腺联动。</summary>
	internal static void DrawBallzGonadsIntegrationBlock(Listing_Standard list)
	{
		list.Gap(8f);
		if (!RjwBallsOvariesIntegration.IsModActive)
		{
			GUI.color = Color.gray;
			list.Label("EM.BallzIntegrationNotDetected".Translate());
			GUI.color = Color.white;
			return;
		}

		SettingsWidgets.SectionHeading(list, "EM.UISection.BallzGonads", "EM.UISection.BallzGonadsDesc", 0f);
		SettingsWidgets.CheckboxLabeledWithTip(list, "EM.Ballz.Enable", "EM.Ballz.EnableDesc",
			ref MilkCumSettings.Integration_Ballz_Enable);
		if (!MilkCumSettings.Integration_Ballz_Enable)
			return;

		Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 10f);
		SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.Ballz.GonadSemenCapacity", "EM.Ballz.GonadSemenCapacityDesc",
			ref MilkCumSettings.Integration_Ballz_GonadSemenCapacity);
		SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.Ballz.TestosteroneRefill", "EM.Ballz.TestosteroneRefillDesc",
			ref MilkCumSettings.Integration_Ballz_TestosteroneRefill);
		if (MilkCumSettings.Integration_Ballz_TestosteroneRefill)
		{
			SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.Ballz.TestosteroneRequiresPenisPool", "EM.Ballz.TestosteroneRequiresPenisPoolDesc",
				ref MilkCumSettings.Integration_Ballz_TestosteroneRequiresPenisPool);
		}
		SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.Ballz.NeuteredNoSemen", "EM.Ballz.NeuteredNoSemenDesc",
			ref MilkCumSettings.Integration_Ballz_NeuteredNoSemen);
		SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.Ballz.ElastrationPenalty", "EM.Ballz.ElastrationPenaltyDesc",
			ref MilkCumSettings.Integration_Ballz_ElastrationPenalty);
		SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.Ballz.TesticleGear", "EM.Ballz.TesticleGearDesc",
			ref MilkCumSettings.Integration_Ballz_TesticleGear);
		SettingsWidgets.CheckboxLabeledWithTip(sec, "EM.Ballz.EstrogenLactation", "EM.Ballz.EstrogenLactationDesc",
			ref MilkCumSettings.Integration_Ballz_EstrogenLactation);
		SettingsWidgets.EndNested(list, sec);
	}
}
