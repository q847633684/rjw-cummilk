using MilkCum.Core;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>Cumpilation 系列选项：充盈、填充、覆盖、收集、泄漏等，合并到本 mod 主设置的一个 Tab。</summary>
public class Widget_CumpilationSettings
{
	private const float Gap = 4f;
	private const float GapSection = 12f;

	private Vector2 _scrollPos;
	private float _scrollExtra;
	private bool _ballzFoldExpanded;

	public void Draw(Rect inRect)
	{
		SettingsScrollHelper.DrawScrollable(inRect, ref _scrollPos, ref _scrollExtra, DrawContent);
	}

	private float DrawContent(Rect content)
	{
		var listing = new Listing_Standard { maxOneColumn = true, ColumnWidth = content.width - 20f };
		listing.Begin(content);

		Widgets.Label(listing.GetRect(24f), "cumpilation_settings_menuname".Translate());
		listing.Gap(Gap);

		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_cumflation_key",
			"cumpilation_settings_enable_cumflation_desc",
			ref MilkCumSettings.Cum_EnableCumflation);
		if (MilkCumSettings.Cum_EnableCumflation)
		{
			listing.Gap(Gap);
			SettingsScrollHelper.LabelValueWithTip(listing,
				"cumpilation_settings_cumflation_modifier_key",
				"cumpilation_settings_cumflation_modifier_desc",
				MilkCumSettings.Cum_GlobalCumflationModifier.ToString("F1"));
			MilkCumSettings.Cum_GlobalCumflationModifier = listing.Slider(MilkCumSettings.Cum_GlobalCumflationModifier, 0.1f, 5f);
		}
		listing.Gap(Gap);

		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_stuffing_key",
			"cumpilation_settings_enable_stuffing_desc",
			ref MilkCumSettings.Cum_EnableStuffing);
		if (MilkCumSettings.Cum_EnableStuffing)
		{
			listing.Gap(Gap);
			SettingsScrollHelper.LabelValueWithTip(listing,
				"cumpilation_settings_stuffing_modifier_key",
				"cumpilation_settings_stuffing_modifier_desc",
				MilkCumSettings.Cum_GlobalStuffingModifier.ToString("F1"));
			MilkCumSettings.Cum_GlobalStuffingModifier = listing.Slider(MilkCumSettings.Cum_GlobalStuffingModifier, 0.1f, 5f);
		}
		listing.Gap(Gap);

		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_bukkake_key",
			"cumpilation_settings_enable_bukkake_desc",
			ref MilkCumSettings.Cum_EnableBukkake);
		if (MilkCumSettings.Cum_EnableBukkake)
		{
			listing.Gap(Gap);
			SettingsScrollHelper.LabelValueWithTip(listing,
				"cumpilation_settings_bukkake_modifier_key",
				"cumpilation_settings_bukkake_modifier_desc",
				MilkCumSettings.Cum_GlobalBukkakeModifier.ToString("F1"));
			MilkCumSettings.Cum_GlobalBukkakeModifier = listing.Slider(MilkCumSettings.Cum_GlobalBukkakeModifier, 0.1f, 5f);
		}

		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_fluid_gathering_while_cleaning_key",
			"cumpilation_settings_enable_fluid_gathering_while_cleaning_desc",
			ref MilkCumSettings.Cum_EnableFluidGatheringWhileCleaning);
		listing.Gap(Gap);
		SettingsScrollHelper.LabelValueWithTip(listing,
			"cumpilation_settings_max_gathering_check_distance_key",
			"cumpilation_settings_max_gathering_check_distance_desc",
			MilkCumSettings.Cum_MaxGatheringCheckDistance.ToString("F1"));
		MilkCumSettings.Cum_MaxGatheringCheckDistance = listing.Slider(MilkCumSettings.Cum_MaxGatheringCheckDistance, 3f, 50f);
		listing.Gap(Gap);

		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_progressing_consumption_thoughts_key",
			"cumpilation_settings_enable_progressing_consumption_thoughts_desc",
			ref MilkCumSettings.Cum_EnableProgressingConsumptionThoughts);
		listing.Gap(GapSection);

		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_oscillation_mechanics_key",
			"cumpilation_settings_enable_oscillation_mechanics_desc",
			ref MilkCumSettings.Cum_EnableOscillationMechanics);
		listing.Gap(Gap);
		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_oscillation_mechanics_animals_key",
			"cumpilation_settings_enable_oscillation_mechanics_animals_desc",
			ref MilkCumSettings.Cum_EnableOscillationMechanicsForAnimals);
		listing.Gap(GapSection);

		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_settings_enable_virtual_semen_pool_key",
			"cumpilation_settings_enable_virtual_semen_pool_desc",
			ref MilkCumSettings.Cum_EnableVirtualSemenPool);
		if (MilkCumSettings.Cum_EnableVirtualSemenPool)
		{
			listing.Gap(Gap);
			SettingsScrollHelper.LabelValueWithTip(listing,
				"cumpilation_settings_semen_pool_refill_days_key",
				"cumpilation_settings_semen_pool_refill_days_desc",
				MilkCumSettings.Cum_SemenPoolDaysForFullRefill.ToString("F2"));
			MilkCumSettings.Cum_SemenPoolDaysForFullRefill = listing.Slider(MilkCumSettings.Cum_SemenPoolDaysForFullRefill, 0.1f, 30f);
		}

		listing.Gap(GapSection * 2);

		Widgets.Label(listing.GetRect(24f), "cumpilation_cumsettings_menuname".Translate());
		listing.Gap(Gap);

		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_filth_key",
			"cumpilation_cumsettings_enable_filth_desc",
			ref MilkCumSettings.CumLeak_EnableFilthGeneration);
		listing.Gap(Gap);
		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_autodeflatebucket_key",
			"cumpilation_cumsettings_enable_autodeflatebucket_desc",
			ref MilkCumSettings.CumLeak_EnableAutoDeflateBucket);
		listing.Gap(Gap);
		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_autodeflatedubs_key",
			"cumpilation_cumsettings_enable_autodeflatedubs_desc",
			ref MilkCumSettings.CumLeak_EnableAutoDeflateClean);
		listing.Gap(Gap);
		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_autodeflatedirty_key",
			"cumpilation_cumsettings_enable_autodeflatedirty_desc",
			ref MilkCumSettings.CumLeak_EnableAutoDeflateDirty);
		listing.Gap(Gap);
		SettingsScrollHelper.CheckboxLabeledWithTip(listing,
			"cumpilation_cumsettings_enable_privacy_key",
			"cumpilation_cumsettings_enable_privacy_desc",
			ref MilkCumSettings.CumLeak_EnablePrivacy);
		listing.Gap(Gap);

		SettingsScrollHelper.LabelValueWithTip(listing,
			"cumpilation_cumsettings_min_autodeflate_key",
			"cumpilation_cumsettings_min_autodeflate_desc",
			MilkCumSettings.CumLeak_AutoDeflateMinSeverity.ToString("F2"));
		MilkCumSettings.CumLeak_AutoDeflateMinSeverity = listing.Slider(MilkCumSettings.CumLeak_AutoDeflateMinSeverity, 0f, 3f);
		listing.Gap(Gap);
		SettingsScrollHelper.LabelValueWithTip(listing,
			"cumpilation_cumsettings_max_deflatedistance_key",
			"cumpilation_cumsettings_max_deflatedistance_desc",
			MilkCumSettings.CumLeak_AutoDeflateMaxDistance.ToString("F1"));
		MilkCumSettings.CumLeak_AutoDeflateMaxDistance = listing.Slider(MilkCumSettings.CumLeak_AutoDeflateMaxDistance, 0f, 1000f);
		listing.Gap(Gap);
		SettingsScrollHelper.LabelValueWithTip(listing,
			"cumpilation_cumsettings_leak_amount_multi_key",
			"cumpilation_cumsettings_leak_amount_multi_desc",
			MilkCumSettings.CumLeak_LeakMult.ToString("F1"));
		MilkCumSettings.CumLeak_LeakMult = listing.Slider(MilkCumSettings.CumLeak_LeakMult, 0.1f, 10f);
		listing.Gap(Gap);
		SettingsScrollHelper.LabelValueWithTip(listing,
			"cumpilation_cumsettings_leak_speed_multi_key",
			"cumpilation_cumsettings_leak_speed_multi_desc",
			MilkCumSettings.CumLeak_LeakRate.ToString("F1"));
		MilkCumSettings.CumLeak_LeakRate = listing.Slider(MilkCumSettings.CumLeak_LeakRate, 0.1f, 10f);
		listing.Gap(Gap);
		SettingsScrollHelper.LabelValueWithTip(listing,
			"cumpilation_cumsettings_deflate_amount_multi_key",
			"cumpilation_cumsettings_deflate_amount_multi_desc",
			MilkCumSettings.CumLeak_DeflateMult.ToString("F1"));
		MilkCumSettings.CumLeak_DeflateMult = listing.Slider(MilkCumSettings.CumLeak_DeflateMult, 0.1f, 10f);
		listing.Gap(Gap);
		SettingsScrollHelper.LabelValueWithTip(listing,
			"cumpilation_cumsettings_deflate_speed_multi_key",
			"cumpilation_cumsettings_deflate_speed_multi_desc",
			MilkCumSettings.CumLeak_DeflateRate.ToString("F1"));
		MilkCumSettings.CumLeak_DeflateRate = listing.Slider(MilkCumSettings.CumLeak_DeflateRate, 0.1f, 10f);

		listing.Gap(GapSection);
		if (SettingsWidgets.FoldoutHeader(listing, ref _ballzFoldExpanded, "EM.SubTab.BallzIntegration", "EM.UISection.BallzGonadsDesc"))
			Widget_AdvancedSettings.DrawBallzGonadsIntegrationBlock(listing);

		listing.End();
		return listing.MaxColumnHeightSeen;
	}
}
