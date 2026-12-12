using MilkCum.Core;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>精液/Cumpilation 设置：膨胀、填充、覆盖、收集、泄精等，统一到主 mod 设置的一个 Tab。</summary>
public class Widget_CumpilationSettings
{
    private const float Gap = 4f;
    private const float GapSection = 12f;
    Vector2 scrollPosition;
    float viewHeight = 800f;

    public void Draw(Rect inRect)
    {
        Rect viewRect = new(0f, 0f, inRect.width - 16f, Mathf.Max(viewHeight, inRect.height + 1f));
        Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);
        var listing = new Listing_Standard { maxOneColumn = true, ColumnWidth = viewRect.width - 4f };
        listing.Begin(viewRect);

        // --- Cumpilation 主设置 ---
        Widgets.Label(listing.GetRect(24f), "cumpilation_settings_menuname".Translate());
        listing.Gap(Gap);

        listing.CheckboxLabeled("cumpilation_settings_enable_cumflation_key".Translate() + ": ", ref Cumpilation.Settings.EnableCumflation);
        if (MilkCumSettings.Cumpilation_EnableCumflation)
        {
            listing.Gap(Gap);
            listing.Label("cumpilation_settings_cumflation_modifier_key".Translate() + ": " + MilkCumSettings.Cumpilation_GlobalCumflationModifier.ToString("F1"));
            MilkCumSettings.Cumpilation_GlobalCumflationModifier = SettingsUi.KeepRounded(MilkCumSettings.Cumpilation_GlobalCumflationModifier, listing.Slider(MilkCumSettings.Cumpilation_GlobalCumflationModifier, 0.1f, 5f), 0f);
        }
        listing.Gap(Gap);

        listing.CheckboxLabeled("cumpilation_settings_enable_stuffing_key".Translate() + ": ", ref Cumpilation.Settings.EnableStuffing);
        if (MilkCumSettings.Cumpilation_EnableStuffing)
        {
            listing.Gap(Gap);
            listing.Label("cumpilation_settings_stuffing_modifier_key".Translate() + ": " + MilkCumSettings.Cumpilation_GlobalStuffingModifier.ToString("F1"));
            MilkCumSettings.Cumpilation_GlobalStuffingModifier = SettingsUi.KeepRounded(MilkCumSettings.Cumpilation_GlobalStuffingModifier, listing.Slider(MilkCumSettings.Cumpilation_GlobalStuffingModifier, 0.1f, 5f), 0f);
        }
        listing.Gap(Gap);

        listing.CheckboxLabeled("cumpilation_settings_enable_bukkake_key".Translate() + ": ", ref Cumpilation.Settings.EnableBukkake);
        if (MilkCumSettings.Cumpilation_EnableBukkake)
        {
            listing.Gap(Gap);
            listing.Label("cumpilation_settings_bukkake_modifier_key".Translate() + ": " + MilkCumSettings.Cumpilation_GlobalBukkakeModifier.ToString("F1"));
            MilkCumSettings.Cumpilation_GlobalBukkakeModifier = SettingsUi.KeepRounded(MilkCumSettings.Cumpilation_GlobalBukkakeModifier, listing.Slider(MilkCumSettings.Cumpilation_GlobalBukkakeModifier, 0.1f, 5f), 0f);
        }
        listing.CheckboxLabeled("cumpilation_settings_enable_fluid_gathering_while_cleaning_key".Translate() + ": ", ref Cumpilation.Settings.EnableFluidGatheringWhileCleaning);
        listing.Gap(Gap);
        listing.Label("cumpilation_settings_max_gathering_check_distance_key".Translate() + ": " + MilkCumSettings.Cumpilation_MaxGatheringCheckDistance.ToString("F1"));
        MilkCumSettings.Cumpilation_MaxGatheringCheckDistance = SettingsUi.KeepRounded(MilkCumSettings.Cumpilation_MaxGatheringCheckDistance, listing.Slider(MilkCumSettings.Cumpilation_MaxGatheringCheckDistance, 3f, 50f), 0f);
        listing.Gap(Gap);
        listing.CheckboxLabeled("cumpilation_settings_enable_progressing_consumption_thoughts_key".Translate() + ": ", ref Cumpilation.Settings.EnableProgressingConsumptionThoughts);
        listing.Gap(GapSection);
        listing.CheckboxLabeled("cumpilation_settings_enable_oscillation_mechanics_key".Translate() + ": ", ref Cumpilation.Settings.EnableOscillationMechanics);
        listing.Gap(Gap);
        listing.CheckboxLabeled("cumpilation_settings_enable_oscillation_mechanics_animals_key".Translate() + ": ", ref Cumpilation.Settings.EnableOscillationMechanicsForAnimals);
        listing.Gap(GapSection);
        listing.CheckboxLabeled("cumpilation_settings_enable_debug_logging_key".Translate() + ": ", ref Cumpilation.Settings.EnableCumpilationDebugLogging);

        listing.Gap(GapSection * 2);

        // --- 泄精/Leaking 设置 ---
        Widgets.Label(listing.GetRect(24f), "cumpilation_cumsettings_menuname".Translate());
        listing.Gap(Gap);

        listing.CheckboxLabeled("cumpilation_cumsettings_enable_filth_key".Translate(), ref Cumpilation.Leaking.Settings.EnableFilthGeneration);
        listing.Gap(Gap);
        listing.CheckboxLabeled("cumpilation_cumsettings_enable_autodeflatedubs_key".Translate(), ref Cumpilation.Leaking.Settings.EnableAutoDeflateClean);
        listing.Gap(Gap);
        listing.CheckboxLabeled("cumpilation_cumsettings_enable_autodeflatedirty_key".Translate(), ref Cumpilation.Leaking.Settings.EnableAutoDeflateDirty);
        listing.Gap(Gap);
        listing.CheckboxLabeled("cumpilation_cumsettings_enable_privacy_key".Translate(), ref Cumpilation.Leaking.Settings.EnablePrivacy);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_min_autodeflate_key".Translate() + MilkCumSettings.CumpilationLeak_AutoDeflateMinSeverity.ToString("F2"));
        MilkCumSettings.CumpilationLeak_AutoDeflateMinSeverity = SettingsUi.KeepRounded(MilkCumSettings.CumpilationLeak_AutoDeflateMinSeverity, listing.Slider(MilkCumSettings.CumpilationLeak_AutoDeflateMinSeverity, 0f, 3f), 0f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_max_deflatedistance_key".Translate() + MilkCumSettings.CumpilationLeak_AutoDeflateMaxDistance.ToString("F1"));
        MilkCumSettings.CumpilationLeak_AutoDeflateMaxDistance = SettingsUi.KeepRounded(MilkCumSettings.CumpilationLeak_AutoDeflateMaxDistance, listing.Slider(MilkCumSettings.CumpilationLeak_AutoDeflateMaxDistance, 0f, 1000f), 0f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_leak_amount_multi_key".Translate() + MilkCumSettings.CumpilationLeak_LeakMult.ToString("F1"));
        MilkCumSettings.CumpilationLeak_LeakMult = SettingsUi.KeepRounded(MilkCumSettings.CumpilationLeak_LeakMult, listing.Slider(MilkCumSettings.CumpilationLeak_LeakMult, 0.1f, 10f), 0f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_leak_speed_multi_key".Translate() + MilkCumSettings.CumpilationLeak_LeakRate.ToString("F1"));
        MilkCumSettings.CumpilationLeak_LeakRate = SettingsUi.KeepRounded(MilkCumSettings.CumpilationLeak_LeakRate, listing.Slider(MilkCumSettings.CumpilationLeak_LeakRate, 0.1f, 10f), 0f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_deflate_amount_multi_key".Translate() + MilkCumSettings.CumpilationLeak_DeflateMult.ToString("F1"));
        MilkCumSettings.CumpilationLeak_DeflateMult = SettingsUi.KeepRounded(MilkCumSettings.CumpilationLeak_DeflateMult, listing.Slider(MilkCumSettings.CumpilationLeak_DeflateMult, 0.1f, 10f), 0f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_deflate_speed_multi_key".Translate() + MilkCumSettings.CumpilationLeak_DeflateRate.ToString("F1"));
        MilkCumSettings.CumpilationLeak_DeflateRate = SettingsUi.KeepRounded(MilkCumSettings.CumpilationLeak_DeflateRate, listing.Slider(MilkCumSettings.CumpilationLeak_DeflateRate, 0.1f, 10f), 0f);

        // 外层 DoWindowContents 在 Layout 直接 return，此处用 Repaint/CurHeight 更新滚动高度
        float h = listing.CurHeight;
        if (h > 1f)
            viewHeight = h + 12f;
        listing.End();
        Widgets.EndScrollView();
    }
}
