using MilkCum.Core.Settings;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>妹汁（Nectar）设置；布局对齐 RJW（双栏 + 黄标题 + BeginSection）。见 ADR-011 / ADR-012 / ADR-013。</summary>
public class Widget_NectarSettings
{
	private Vector2 _scrollPos;
	private float _scrollExtra;

	public void Draw(Rect inRect)
	{
		SettingsScrollHelper.DrawScrollable(inRect, ref _scrollPos, ref _scrollExtra, DrawContent);
	}

	private float DrawContent(Rect content)
	{
		var listing = SettingsWidgets.BeginListing(content, twoColumn: true);

		SettingsWidgets.SectionHeading(listing, "EM.Nectar.SectionTitle", "EM.Nectar.SectionDesc", 0f);

		SettingsWidgets.CheckboxLabeledText(listing, "EM.Nectar.Enabled".Translate(), ref MilkCumSettings.Nectar_Enabled);
		if (!MilkCumSettings.Nectar_Enabled)
		{
			listing.End();
			return listing.MaxColumnHeightSeen;
		}

		SettingsWidgets.CheckboxLabeledText(listing, "EM.Nectar.ArousalDriven".Translate(), ref MilkCumSettings.Nectar_ArousalDriven);
		SettingsWidgets.CheckboxLabeledText(listing, "EM.Nectar.EnableFluidScaling".Translate(), ref MilkCumSettings.Nectar_EnableFluidScaling);
		SettingsWidgets.CheckboxLabeledText(listing, "EM.Nectar.EnableFilthScaling".Translate(), ref MilkCumSettings.Nectar_EnableFilthScaling);

		MilkCumSettings.Nectar_DecayPerDay = SettingsWidgets.SliderLabeled(
			listing, "EM.Nectar.DecayPerDay".Translate() + ": " + MilkCumSettings.Nectar_DecayPerDay.ToString("F2"),
			MilkCumSettings.Nectar_DecayPerDay, 0f, 8f);
		MilkCumSettings.Nectar_SexRisePerTick = SettingsWidgets.SliderLabeled(
			listing, "EM.Nectar.SexRisePerTick".Translate() + ": " + MilkCumSettings.Nectar_SexRisePerTick.ToString("F4"),
			MilkCumSettings.Nectar_SexRisePerTick, 0.0001f, 0.01f);
		MilkCumSettings.Nectar_OrgasmBurst = SettingsWidgets.SliderLabeled(
			listing, "EM.Nectar.OrgasmBurst".Translate() + ": " + MilkCumSettings.Nectar_OrgasmBurst.ToString("F2"),
			MilkCumSettings.Nectar_OrgasmBurst, 0.01f, 0.5f);

		if (MilkCumSettings.Nectar_ArousalDriven)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 5f);
			MilkCumSettings.Nectar_ArousalRisePerDay = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.ArousalRisePerDay".Translate() + ": " + MilkCumSettings.Nectar_ArousalRisePerDay.ToString("F2"),
				MilkCumSettings.Nectar_ArousalRisePerDay, 0f, 2f);
			MilkCumSettings.Nectar_ArousalCap = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.ArousalCap".Translate() + ": " + MilkCumSettings.Nectar_ArousalCap.ToString("F2"),
				MilkCumSettings.Nectar_ArousalCap, 0.05f, 1f);
			SettingsWidgets.EndNested(listing, sec);
		}

		MilkCumSettings.Nectar_DryFluidMult = SettingsWidgets.SliderLabeled(
			listing, "EM.Nectar.DryFluidMult".Translate() + ": " + MilkCumSettings.Nectar_DryFluidMult.ToString("F2"),
			MilkCumSettings.Nectar_DryFluidMult, 0.1f, 1.5f);
		MilkCumSettings.Nectar_WetFluidMult = SettingsWidgets.SliderLabeled(
			listing, "EM.Nectar.WetFluidMult".Translate() + ": " + MilkCumSettings.Nectar_WetFluidMult.ToString("F2"),
			MilkCumSettings.Nectar_WetFluidMult, 0.5f, 3f);

		listing.NewColumn();
		listing.Gap(12f);

		SettingsWidgets.SectionHeading(listing, "EM.Nectar.P1SectionTitle", gapBefore: 0f);
		SettingsWidgets.CheckboxLabeledText(listing, "EM.Nectar.EnableThoughts".Translate(), ref MilkCumSettings.Nectar_EnableThoughts);
		if (MilkCumSettings.Nectar_EnableThoughts)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 5f);
			MilkCumSettings.Nectar_DryThoughtThreshold = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.DryThoughtThreshold".Translate() + ": " + MilkCumSettings.Nectar_DryThoughtThreshold.ToString("F2"),
				MilkCumSettings.Nectar_DryThoughtThreshold, 0.05f, 0.5f);
			MilkCumSettings.Nectar_WetThoughtThreshold = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.WetThoughtThreshold".Translate() + ": " + MilkCumSettings.Nectar_WetThoughtThreshold.ToString("F2"),
				MilkCumSettings.Nectar_WetThoughtThreshold, 0.3f, 0.95f);
			if (MilkCumSettings.Nectar_WetThoughtThreshold < MilkCumSettings.Nectar_DryThoughtThreshold + 0.05f)
				MilkCumSettings.Nectar_WetThoughtThreshold = MilkCumSettings.Nectar_DryThoughtThreshold + 0.05f;
			SettingsWidgets.EndNested(listing, sec);
		}

		SettingsWidgets.CheckboxLabeledText(listing, "EM.Nectar.EnableSeepage".Translate(), ref MilkCumSettings.Nectar_EnableSeepage);
		if (MilkCumSettings.Nectar_EnableSeepage)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 10f);
			MilkCumSettings.Nectar_SeepCheckTicks = (int)SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.SeepCheckTicks".Translate() + ": " + MilkCumSettings.Nectar_SeepCheckTicks,
				MilkCumSettings.Nectar_SeepCheckTicks, 600f, 7500f);
			MilkCumSettings.Nectar_SeepMinWetness = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.SeepMinWetness".Translate() + ": " + MilkCumSettings.Nectar_SeepMinWetness.ToString("F2"),
				MilkCumSettings.Nectar_SeepMinWetness, 0.2f, 0.95f);
			MilkCumSettings.Nectar_SeepChance = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.SeepChance".Translate() + ": " + MilkCumSettings.Nectar_SeepChance.ToString("F2"),
				MilkCumSettings.Nectar_SeepChance, 0.02f, 0.8f);
			MilkCumSettings.Nectar_SeepWetnessCost = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.SeepWetnessCost".Translate() + ": " + MilkCumSettings.Nectar_SeepWetnessCost.ToString("F2"),
				MilkCumSettings.Nectar_SeepWetnessCost, 0.01f, 0.2f);
			SettingsWidgets.EndNested(listing, sec);
		}

		SettingsWidgets.SectionHeading(listing, "EM.Nectar.P2SectionTitle");
		SettingsWidgets.CheckboxLabeledText(listing, "EM.Nectar.EnableBuffer".Translate(), ref MilkCumSettings.Nectar_EnableBuffer);
		if (MilkCumSettings.Nectar_EnableBuffer)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 9f);
			MilkCumSettings.Nectar_BufferCap = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.BufferCap".Translate() + ": " + MilkCumSettings.Nectar_BufferCap.ToString("F0"),
				MilkCumSettings.Nectar_BufferCap, 20f, 200f);
			MilkCumSettings.Nectar_BufferSexRisePerTick = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.BufferSexRisePerTick".Translate() + ": " + MilkCumSettings.Nectar_BufferSexRisePerTick.ToString("F3"),
				MilkCumSettings.Nectar_BufferSexRisePerTick, 0.001f, 0.2f);
			MilkCumSettings.Nectar_BufferOrgasmFraction = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.BufferOrgasmFraction".Translate() + ": " + MilkCumSettings.Nectar_BufferOrgasmFraction.ToString("F2"),
				MilkCumSettings.Nectar_BufferOrgasmFraction, 0.05f, 1f);
			SettingsWidgets.CheckboxLabeledText(sec, "EM.Nectar.EnableGathering".Translate(), ref MilkCumSettings.Nectar_EnableGathering);
			SettingsWidgets.EndNested(listing, sec);
		}

		SettingsWidgets.CheckboxLabeledText(listing, "EM.Nectar.EnableCycleBaseline".Translate(), ref MilkCumSettings.Nectar_EnableCycleBaseline);
		if (MilkCumSettings.Nectar_EnableCycleBaseline)
		{
			Listing_Standard sec = SettingsWidgets.BeginNested(listing, Text.LineHeight * 3f);
			MilkCumSettings.Nectar_CycleBaselineMult = SettingsWidgets.SliderLabeled(
				sec, "EM.Nectar.CycleBaselineMult".Translate() + ": " + MilkCumSettings.Nectar_CycleBaselineMult.ToString("F2"),
				MilkCumSettings.Nectar_CycleBaselineMult, 0f, 2f);
			SettingsWidgets.EndNested(listing, sec);
		}

		listing.End();
		return listing.MaxColumnHeightSeen;
	}
}
