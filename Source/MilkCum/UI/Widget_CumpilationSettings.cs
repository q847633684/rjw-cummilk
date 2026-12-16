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
        if (Cumpilation.Settings.EnableCumflation)
        {
            listing.Gap(Gap);
            listing.Label("cumpilation_settings_cumflation_modifier_key".Translate() + ": " + Cumpilation.Settings.GlobalCumflationModifier.ToString("F1"));
            Cumpilation.Settings.GlobalCumflationModifier = DrawSlider(listing, Cumpilation.Settings.GlobalCumflationModifier, 0.1f, 5f, 0.1f);
        }
        listing.Gap(Gap);

        listing.CheckboxLabeled("cumpilation_settings_enable_stuffing_key".Translate() + ": ", ref Cumpilation.Settings.EnableStuffing);
        if (Cumpilation.Settings.EnableStuffing)
        {
            listing.Gap(Gap);
            listing.Label("cumpilation_settings_stuffing_modifier_key".Translate() + ": " + Cumpilation.Settings.GlobalStuffingModifier.ToString("F1"));
            Cumpilation.Settings.GlobalStuffingModifier = DrawSlider(listing, Cumpilation.Settings.GlobalStuffingModifier, 0.1f, 5f, 0.1f);
        }
        listing.Gap(Gap);

        listing.CheckboxLabeled("cumpilation_settings_enable_bukkake_key".Translate() + ": ", ref Cumpilation.Settings.EnableBukkake);
        if (Cumpilation.Settings.EnableBukkake)
        {
            listing.Gap(Gap);
            listing.Label("cumpilation_settings_bukkake_modifier_key".Translate() + ": " + Cumpilation.Settings.GlobaleBukkakeModifier.ToString("F1"));
            Cumpilation.Settings.GlobaleBukkakeModifier = DrawSlider(listing, Cumpilation.Settings.GlobaleBukkakeModifier, 0.1f, 5f, 0.1f);
            listing.Gap(Gap);
            listing.CheckboxLabeled("cumpilation_settings_bukkake_face_overlay_key".Translate(), ref Cumpilation.Settings.EnableBukkakeFaceOverlay);
            listing.CheckboxLabeled("cumpilation_settings_bukkake_body_overlay_key".Translate(), ref Cumpilation.Settings.EnableBukkakeBodyOverlay);
            listing.Label("cumpilation_settings_bukkake_overlay_opacity_key".Translate() + ": " + (Cumpilation.Settings.BukkakeOverlayOpacity * 100f).ToString("0") + "%");
            Cumpilation.Settings.BukkakeOverlayOpacity = DrawSlider(listing, Cumpilation.Settings.BukkakeOverlayOpacity, 0.1f, 1f, 0.05f);
        }
        listing.CheckboxLabeled("cumpilation_settings_enable_fluid_gathering_while_cleaning_key".Translate() + ": ", ref Cumpilation.Settings.EnableFluidGatheringWhileCleaning);
        listing.Gap(Gap);
        listing.Label("cumpilation_settings_max_gathering_check_distance_key".Translate() + ": " + Cumpilation.Settings.MaxGatheringCheckDistance.ToString("F1"));
        Cumpilation.Settings.MaxGatheringCheckDistance = DrawSlider(listing, Cumpilation.Settings.MaxGatheringCheckDistance, 3f, 50f, 0.1f);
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
        listing.Label("cumpilation_cumsettings_min_autodeflate_key".Translate() + Cumpilation.Leaking.Settings.AutoDeflateMinSeverity.ToString("F2"));
        Cumpilation.Leaking.Settings.AutoDeflateMinSeverity = DrawSlider(listing, Cumpilation.Leaking.Settings.AutoDeflateMinSeverity, 0f, 3f, 0.01f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_max_deflatedistance_key".Translate() + Cumpilation.Leaking.Settings.AutoDeflateMaxDistance.ToString("F1"));
        Cumpilation.Leaking.Settings.AutoDeflateMaxDistance = DrawSlider(listing, Cumpilation.Leaking.Settings.AutoDeflateMaxDistance, 0f, 1000f, 1f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_leak_amount_multi_key".Translate() + Cumpilation.Leaking.Settings.LeakMult.ToString("F1"));
        Cumpilation.Leaking.Settings.LeakMult = DrawSlider(listing, Cumpilation.Leaking.Settings.LeakMult, 0.1f, 10f, 0.1f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_leak_speed_multi_key".Translate() + Cumpilation.Leaking.Settings.LeakRate.ToString("F1"));
        Cumpilation.Leaking.Settings.LeakRate = DrawSlider(listing, Cumpilation.Leaking.Settings.LeakRate, 0.1f, 10f, 0.1f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_deflate_amount_multi_key".Translate() + Cumpilation.Leaking.Settings.DeflateMult.ToString("F1"));
        Cumpilation.Leaking.Settings.DeflateMult = DrawSlider(listing, Cumpilation.Leaking.Settings.DeflateMult, 0.1f, 10f, 0.1f);
        listing.Gap(Gap);
        listing.Label("cumpilation_cumsettings_deflate_speed_multi_key".Translate() + Cumpilation.Leaking.Settings.DeflateRate.ToString("F1"));
        Cumpilation.Leaking.Settings.DeflateRate = DrawSlider(listing, Cumpilation.Leaking.Settings.DeflateRate, 0.1f, 10f, 0.1f);

        // 外层 DoWindowContents 在 Layout 直接 return，此处用 Repaint/CurHeight 更新滚动高度
        float h = listing.CurHeight;
        if (h > 1f)
            viewHeight = h + 12f;
        listing.End();
        Widgets.EndScrollView();
    }

    static float DrawSlider(Listing_Standard listing, float value, float min, float max, float roundTo)
    {
        SettingsUi.Slider(listing.GetRect(22f), ref value, new FloatRange(min, max), roundTo);
        listing.Gap(listing.verticalSpacing);
        return value;
    }
}
