using MilkCum.Core;
using MilkCum.Core.Settings;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public partial class Widget_AdvancedSettings
{
	private static float DrawCattleConditioningSection(Rect content)
	{
		var list = SettingsWidgets.BeginListing(content, twoColumn: false);
		SettingsWidgets.SectionHeading(list, "EM.Cattle.SectionTitle", "EM.Cattle.SectionDesc", 0f);

		bool prev = MilkCumSettings.cattleConditioningSystemEnabled;
		SettingsWidgets.CheckboxLabeledText(list, "EM.Cattle.SystemEnabled".Translate(), ref MilkCumSettings.cattleConditioningSystemEnabled);
		if (prev != MilkCumSettings.cattleConditioningSystemEnabled)
		{
			MilkCumMod.Settings?.UpdateMilkCumSettings();
			EventHelper.TriggerSettingsChanged();
		}

		SettingsWidgets.CheckboxLabeledText(list, "EM.Cattle.LiteMode".Translate(), ref MilkCumSettings.cattleConditioningLiteMode);
		if (MilkCumSettings.cattleConditioningSystemEnabled)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(list, Text.LineHeight * 8f);
			SettingsWidgets.CheckboxLabeledText(sec, "EM.Cattle.HandMilkHcStyle".Translate(), ref MilkCumSettings.cattleConditioningHandMilkHcStyleJob);
			MilkCumSettings.cattleConditioningHandMilkDurationFactor = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Cattle.HandMilkDurationFactor".Translate(MilkCumSettings.cattleConditioningHandMilkDurationFactor.ToString("0.##")),
				MilkCumSettings.cattleConditioningHandMilkDurationFactor, 0.25f, 2.5f);
			SettingsWidgets.CheckboxLabeledText(sec, "EM.Cattle.MachineMilkSocial".Translate(), ref MilkCumSettings.cattleConditioningMachineMilkSocial);
			MilkCumSettings.cattleConditioningMoodyChance = SettingsWidgets.SliderLabeled(
				sec,
				"EM.Cattle.MoodyChance".Translate(MilkCumSettings.cattleConditioningMoodyChance.ToStringPercent()),
				MilkCumSettings.cattleConditioningMoodyChance, 0f, 1f);
			SettingsWidgets.EndNested(list, sec);
		}

		list.Gap(8f);
		GUI.color = Color.gray;
		list.Label("EM.Cattle.ContentHint".Translate());
		GUI.color = Color.white;
		list.End();
		return list.MaxColumnHeightSeen;
	}
}
