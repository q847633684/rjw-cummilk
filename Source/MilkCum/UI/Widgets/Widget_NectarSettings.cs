using MilkCum.Core.Settings;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>妹汁（Nectar）设置。见 ADR-011 / ADR-012 / ADR-013。</summary>
public class Widget_NectarSettings
{
	private const float Gap = 4f;
	private const float GapSection = 12f;

	private Vector2 _scrollPos;
	private float _scrollExtra;

	public void Draw(Rect inRect)
	{
		SettingsScrollHelper.DrawScrollable(inRect, ref _scrollPos, ref _scrollExtra, DrawContent);
	}

	private float DrawContent(Rect content)
	{
		var listing = new Listing_Standard { maxOneColumn = true, ColumnWidth = content.width - 20f };
		listing.Begin(content);

		Widgets.Label(listing.GetRect(24f), "EM.Nectar.SectionTitle".Translate());
		listing.Gap(Gap);
		listing.Label("EM.Nectar.SectionDesc".Translate());
		listing.Gap(GapSection);

		listing.CheckboxLabeled("EM.Nectar.Enabled".Translate(), ref MilkCumSettings.Nectar_Enabled);
		if (!MilkCumSettings.Nectar_Enabled)
		{
			listing.End();
			return listing.MaxColumnHeightSeen;
		}

		listing.Gap(Gap);
		listing.CheckboxLabeled("EM.Nectar.ArousalDriven".Translate(), ref MilkCumSettings.Nectar_ArousalDriven);
		listing.Gap(Gap);
		listing.CheckboxLabeled("EM.Nectar.EnableFluidScaling".Translate(), ref MilkCumSettings.Nectar_EnableFluidScaling);
		listing.Gap(Gap);
		listing.CheckboxLabeled("EM.Nectar.EnableFilthScaling".Translate(), ref MilkCumSettings.Nectar_EnableFilthScaling);
		listing.Gap(GapSection);

		listing.Label("EM.Nectar.DecayPerDay".Translate() + ": " + MilkCumSettings.Nectar_DecayPerDay.ToString("F2"));
		MilkCumSettings.Nectar_DecayPerDay = listing.Slider(MilkCumSettings.Nectar_DecayPerDay, 0f, 8f);
		listing.Gap(Gap);
		listing.Label("EM.Nectar.SexRisePerTick".Translate() + ": " + MilkCumSettings.Nectar_SexRisePerTick.ToString("F4"));
		MilkCumSettings.Nectar_SexRisePerTick = listing.Slider(MilkCumSettings.Nectar_SexRisePerTick, 0.0001f, 0.01f);
		listing.Gap(Gap);
		listing.Label("EM.Nectar.OrgasmBurst".Translate() + ": " + MilkCumSettings.Nectar_OrgasmBurst.ToString("F2"));
		MilkCumSettings.Nectar_OrgasmBurst = listing.Slider(MilkCumSettings.Nectar_OrgasmBurst, 0.01f, 0.5f);
		listing.Gap(GapSection);

		if (MilkCumSettings.Nectar_ArousalDriven)
		{
			listing.Label("EM.Nectar.ArousalRisePerDay".Translate() + ": " + MilkCumSettings.Nectar_ArousalRisePerDay.ToString("F2"));
			MilkCumSettings.Nectar_ArousalRisePerDay = listing.Slider(MilkCumSettings.Nectar_ArousalRisePerDay, 0f, 2f);
			listing.Gap(Gap);
			listing.Label("EM.Nectar.ArousalCap".Translate() + ": " + MilkCumSettings.Nectar_ArousalCap.ToString("F2"));
			MilkCumSettings.Nectar_ArousalCap = listing.Slider(MilkCumSettings.Nectar_ArousalCap, 0.05f, 1f);
			listing.Gap(GapSection);
		}

		listing.Label("EM.Nectar.DryFluidMult".Translate() + ": " + MilkCumSettings.Nectar_DryFluidMult.ToString("F2"));
		MilkCumSettings.Nectar_DryFluidMult = listing.Slider(MilkCumSettings.Nectar_DryFluidMult, 0.1f, 1.5f);
		listing.Gap(Gap);
		listing.Label("EM.Nectar.WetFluidMult".Translate() + ": " + MilkCumSettings.Nectar_WetFluidMult.ToString("F2"));
		MilkCumSettings.Nectar_WetFluidMult = listing.Slider(MilkCumSettings.Nectar_WetFluidMult, 0.5f, 3f);
		listing.Gap(GapSection);

		Widgets.Label(listing.GetRect(24f), "EM.Nectar.P1SectionTitle".Translate());
		listing.Gap(Gap);
		listing.CheckboxLabeled("EM.Nectar.EnableThoughts".Translate(), ref MilkCumSettings.Nectar_EnableThoughts);
		if (MilkCumSettings.Nectar_EnableThoughts)
		{
			listing.Gap(Gap);
			listing.Label("EM.Nectar.DryThoughtThreshold".Translate() + ": " + MilkCumSettings.Nectar_DryThoughtThreshold.ToString("F2"));
			MilkCumSettings.Nectar_DryThoughtThreshold = listing.Slider(MilkCumSettings.Nectar_DryThoughtThreshold, 0.05f, 0.5f);
			listing.Gap(Gap);
			listing.Label("EM.Nectar.WetThoughtThreshold".Translate() + ": " + MilkCumSettings.Nectar_WetThoughtThreshold.ToString("F2"));
			MilkCumSettings.Nectar_WetThoughtThreshold = listing.Slider(MilkCumSettings.Nectar_WetThoughtThreshold, 0.3f, 0.95f);
			if (MilkCumSettings.Nectar_WetThoughtThreshold < MilkCumSettings.Nectar_DryThoughtThreshold + 0.05f)
				MilkCumSettings.Nectar_WetThoughtThreshold = MilkCumSettings.Nectar_DryThoughtThreshold + 0.05f;
		}
		listing.Gap(GapSection);

		listing.CheckboxLabeled("EM.Nectar.EnableSeepage".Translate(), ref MilkCumSettings.Nectar_EnableSeepage);
		if (MilkCumSettings.Nectar_EnableSeepage)
		{
			listing.Gap(Gap);
			listing.Label("EM.Nectar.SeepCheckTicks".Translate() + ": " + MilkCumSettings.Nectar_SeepCheckTicks);
			MilkCumSettings.Nectar_SeepCheckTicks = (int)listing.Slider(MilkCumSettings.Nectar_SeepCheckTicks, 600f, 7500f);
			listing.Gap(Gap);
			listing.Label("EM.Nectar.SeepMinWetness".Translate() + ": " + MilkCumSettings.Nectar_SeepMinWetness.ToString("F2"));
			MilkCumSettings.Nectar_SeepMinWetness = listing.Slider(MilkCumSettings.Nectar_SeepMinWetness, 0.2f, 0.95f);
			listing.Gap(Gap);
			listing.Label("EM.Nectar.SeepChance".Translate() + ": " + MilkCumSettings.Nectar_SeepChance.ToString("F2"));
			MilkCumSettings.Nectar_SeepChance = listing.Slider(MilkCumSettings.Nectar_SeepChance, 0.02f, 0.8f);
			listing.Gap(Gap);
			listing.Label("EM.Nectar.SeepWetnessCost".Translate() + ": " + MilkCumSettings.Nectar_SeepWetnessCost.ToString("F2"));
			MilkCumSettings.Nectar_SeepWetnessCost = listing.Slider(MilkCumSettings.Nectar_SeepWetnessCost, 0.01f, 0.2f);
		}
		listing.Gap(GapSection);

		Widgets.Label(listing.GetRect(24f), "EM.Nectar.P2SectionTitle".Translate());
		listing.Gap(Gap);
		listing.CheckboxLabeled("EM.Nectar.EnableBuffer".Translate(), ref MilkCumSettings.Nectar_EnableBuffer);
		if (MilkCumSettings.Nectar_EnableBuffer)
		{
			listing.Gap(Gap);
			listing.Label("EM.Nectar.BufferCap".Translate() + ": " + MilkCumSettings.Nectar_BufferCap.ToString("F0"));
			MilkCumSettings.Nectar_BufferCap = listing.Slider(MilkCumSettings.Nectar_BufferCap, 20f, 200f);
			listing.Gap(Gap);
			listing.Label("EM.Nectar.BufferSexRisePerTick".Translate() + ": " + MilkCumSettings.Nectar_BufferSexRisePerTick.ToString("F3"));
			MilkCumSettings.Nectar_BufferSexRisePerTick = listing.Slider(MilkCumSettings.Nectar_BufferSexRisePerTick, 0.001f, 0.2f);
			listing.Gap(Gap);
			listing.Label("EM.Nectar.BufferOrgasmFraction".Translate() + ": " + MilkCumSettings.Nectar_BufferOrgasmFraction.ToString("F2"));
			MilkCumSettings.Nectar_BufferOrgasmFraction = listing.Slider(MilkCumSettings.Nectar_BufferOrgasmFraction, 0.05f, 1f);
			listing.Gap(Gap);
			listing.CheckboxLabeled("EM.Nectar.EnableGathering".Translate(), ref MilkCumSettings.Nectar_EnableGathering);
		}
		listing.Gap(GapSection);

		listing.CheckboxLabeled("EM.Nectar.EnableCycleBaseline".Translate(), ref MilkCumSettings.Nectar_EnableCycleBaseline);
		if (MilkCumSettings.Nectar_EnableCycleBaseline)
		{
			listing.Gap(Gap);
			listing.Label("EM.Nectar.CycleBaselineMult".Translate() + ": " + MilkCumSettings.Nectar_CycleBaselineMult.ToString("F2"));
			MilkCumSettings.Nectar_CycleBaselineMult = listing.Slider(MilkCumSettings.Nectar_CycleBaselineMult, 0f, 2f);
		}
		listing.Gap(GapSection);

		listing.End();
		return listing.MaxColumnHeightSeen;
	}
}
