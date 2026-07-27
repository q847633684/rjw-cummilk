using MilkCum.Core;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>Cumpilation 系列选项：充盈、填充、覆盖、收集、泄漏等；布局对齐 RJW（双栏 + 黄标题 + BeginSection）。</summary>
public class Widget_CumpilationSettings
{
	private Vector2 _scrollPos;
	private float _scrollExtra;
	private bool _ballzFoldExpanded;

	public void Draw(Rect inRect)
	{
		SettingsScrollHelper.DrawScrollable(inRect, ref _scrollPos, ref _scrollExtra, DrawContent);
	}

	private float DrawContent(Rect content)
	{
		var listing = SettingsWidgets.BeginListing(content, twoColumn: true);

		SettingsWidgets.SectionHeading(listing, "cumpilation_settings_menuname", gapBefore: 0f);

		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_cumflation_key",
			"cumpilation_settings_enable_cumflation_desc",
			ref MilkCumSettings.Cum_EnableCumflation);
		if (MilkCumSettings.Cum_EnableCumflation)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 3f);
			MilkCumSettings.Cum_GlobalCumflationModifier = SettingsWidgets.SliderLabeled(
				sec,
				"cumpilation_settings_cumflation_modifier_key".Translate() + ": " + MilkCumSettings.Cum_GlobalCumflationModifier.ToString("F1"),
				MilkCumSettings.Cum_GlobalCumflationModifier, 0.1f, 5f,
				"cumpilation_settings_cumflation_modifier_desc".Translate());
			SettingsWidgets.EndNested(listing, sec);
		}

		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_stuffing_key",
			"cumpilation_settings_enable_stuffing_desc",
			ref MilkCumSettings.Cum_EnableStuffing);
		if (MilkCumSettings.Cum_EnableStuffing)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 3f);
			MilkCumSettings.Cum_GlobalStuffingModifier = SettingsWidgets.SliderLabeled(
				sec,
				"cumpilation_settings_stuffing_modifier_key".Translate() + ": " + MilkCumSettings.Cum_GlobalStuffingModifier.ToString("F1"),
				MilkCumSettings.Cum_GlobalStuffingModifier, 0.1f, 5f,
				"cumpilation_settings_stuffing_modifier_desc".Translate());
			SettingsWidgets.EndNested(listing, sec);
		}

		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_bukkake_key",
			"cumpilation_settings_enable_bukkake_desc",
			ref MilkCumSettings.Cum_EnableBukkake);
		if (MilkCumSettings.Cum_EnableBukkake)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 3f);
			MilkCumSettings.Cum_GlobalBukkakeModifier = SettingsWidgets.SliderLabeled(
				sec,
				"cumpilation_settings_bukkake_modifier_key".Translate() + ": " + MilkCumSettings.Cum_GlobalBukkakeModifier.ToString("F1"),
				MilkCumSettings.Cum_GlobalBukkakeModifier, 0.1f, 5f,
				"cumpilation_settings_bukkake_modifier_desc".Translate());
			SettingsWidgets.EndNested(listing, sec);
		}

		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_fluid_gathering_while_cleaning_key",
			"cumpilation_settings_enable_fluid_gathering_while_cleaning_desc",
			ref MilkCumSettings.Cum_EnableFluidGatheringWhileCleaning);
		MilkCumSettings.Cum_MaxGatheringCheckDistance = SettingsWidgets.SliderLabeled(
			listing,
			"cumpilation_settings_max_gathering_check_distance_key".Translate() + ": " + MilkCumSettings.Cum_MaxGatheringCheckDistance.ToString("F1"),
			MilkCumSettings.Cum_MaxGatheringCheckDistance, 3f, 50f,
			"cumpilation_settings_max_gathering_check_distance_desc".Translate());

		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_progressing_consumption_thoughts_key",
			"cumpilation_settings_enable_progressing_consumption_thoughts_desc",
			ref MilkCumSettings.Cum_EnableProgressingConsumptionThoughts);

		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_oscillation_mechanics_key",
			"cumpilation_settings_enable_oscillation_mechanics_desc",
			ref MilkCumSettings.Cum_EnableOscillationMechanics);
		if (MilkCumSettings.Cum_EnableOscillationMechanics)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight);
			SettingsWidgets.CheckboxLabeledWithTip(sec,
				"cumpilation_settings_enable_oscillation_mechanics_animals_key",
				"cumpilation_settings_enable_oscillation_mechanics_animals_desc",
				ref MilkCumSettings.Cum_EnableOscillationMechanicsForAnimals);
			SettingsWidgets.EndNested(listing, sec);
		}
		else
			MilkCumSettings.Cum_EnableOscillationMechanicsForAnimals = false;

		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_virtual_semen_pool_key",
			"cumpilation_settings_enable_virtual_semen_pool_desc",
			ref MilkCumSettings.Cum_EnableVirtualSemenPool);
		if (MilkCumSettings.Cum_EnableVirtualSemenPool)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 3f);
			MilkCumSettings.Cum_SemenPoolDaysForFullRefill = SettingsWidgets.SliderLabeled(
				sec,
				"cumpilation_settings_semen_pool_refill_days_key".Translate() + ": " + MilkCumSettings.Cum_SemenPoolDaysForFullRefill.ToString("F2"),
				MilkCumSettings.Cum_SemenPoolDaysForFullRefill, 0.1f, 30f,
				"cumpilation_settings_semen_pool_refill_days_desc".Translate());
			SettingsWidgets.EndNested(listing, sec);
		}

		listing.NewColumn();
		listing.Gap(12f);

		SettingsWidgets.SectionHeading(listing, "cumpilation_cumsettings_menuname", gapBefore: 0f);

		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_filth_key",
			"cumpilation_cumsettings_enable_filth_desc",
			ref MilkCumSettings.CumLeak_EnableFilthGeneration);
		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_autodeflatebucket_key",
			"cumpilation_cumsettings_enable_autodeflatebucket_desc",
			ref MilkCumSettings.CumLeak_EnableAutoDeflateBucket);
		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_autodeflatedubs_key",
			"cumpilation_cumsettings_enable_autodeflatedubs_desc",
			ref MilkCumSettings.CumLeak_EnableAutoDeflateClean);
		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_autodeflatedirty_key",
			"cumpilation_cumsettings_enable_autodeflatedirty_desc",
			ref MilkCumSettings.CumLeak_EnableAutoDeflateDirty);
		SettingsWidgets.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_privacy_key",
			"cumpilation_cumsettings_enable_privacy_desc",
			ref MilkCumSettings.CumLeak_EnablePrivacy);

		MilkCumSettings.CumLeak_AutoDeflateMinSeverity = SettingsWidgets.SliderLabeled(
			listing,
			"cumpilation_cumsettings_min_autodeflate_key".Translate() + ": " + MilkCumSettings.CumLeak_AutoDeflateMinSeverity.ToString("F2"),
			MilkCumSettings.CumLeak_AutoDeflateMinSeverity, 0f, 3f,
			"cumpilation_cumsettings_min_autodeflate_desc".Translate());
		MilkCumSettings.CumLeak_AutoDeflateMaxDistance = SettingsWidgets.SliderLabeled(
			listing,
			"cumpilation_cumsettings_max_deflatedistance_key".Translate() + ": " + MilkCumSettings.CumLeak_AutoDeflateMaxDistance.ToString("F1"),
			MilkCumSettings.CumLeak_AutoDeflateMaxDistance, 0f, 1000f,
			"cumpilation_cumsettings_max_deflatedistance_desc".Translate());
		MilkCumSettings.CumLeak_LeakMult = SettingsWidgets.SliderLabeled(
			listing,
			"cumpilation_cumsettings_leak_amount_multi_key".Translate() + ": " + MilkCumSettings.CumLeak_LeakMult.ToString("F1"),
			MilkCumSettings.CumLeak_LeakMult, 0.1f, 10f,
			"cumpilation_cumsettings_leak_amount_multi_desc".Translate());
		MilkCumSettings.CumLeak_LeakRate = SettingsWidgets.SliderLabeled(
			listing,
			"cumpilation_cumsettings_leak_speed_multi_key".Translate() + ": " + MilkCumSettings.CumLeak_LeakRate.ToString("F1"),
			MilkCumSettings.CumLeak_LeakRate, 0.1f, 10f,
			"cumpilation_cumsettings_leak_speed_multi_desc".Translate());
		MilkCumSettings.CumLeak_DeflateMult = SettingsWidgets.SliderLabeled(
			listing,
			"cumpilation_cumsettings_deflate_amount_multi_key".Translate() + ": " + MilkCumSettings.CumLeak_DeflateMult.ToString("F1"),
			MilkCumSettings.CumLeak_DeflateMult, 0.1f, 10f,
			"cumpilation_cumsettings_deflate_amount_multi_desc".Translate());
		MilkCumSettings.CumLeak_DeflateRate = SettingsWidgets.SliderLabeled(
			listing,
			"cumpilation_cumsettings_deflate_speed_multi_key".Translate() + ": " + MilkCumSettings.CumLeak_DeflateRate.ToString("F1"),
			MilkCumSettings.CumLeak_DeflateRate, 0.1f, 10f,
			"cumpilation_cumsettings_deflate_speed_multi_desc".Translate());

		listing.Gap(8f);
		if (SettingsWidgets.FoldoutHeader(listing, ref _ballzFoldExpanded, "EM.SubTab.BallzIntegration", "EM.UISection.BallzGonadsDesc"))
			Widget_AdvancedSettings.DrawBallzGonadsIntegrationBlock(listing);

		listing.End();
		return listing.MaxColumnHeightSeen;
	}
}
