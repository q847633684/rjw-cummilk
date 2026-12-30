using BodyFluid.Compat;
using BodyFluid.Core;
using UnityEngine;
using Verse;

namespace BodyFluid.UI;

/// <summary>精液/Cumpilation 设置：膨胀、填充、覆盖、收集、泄精等，统一到主 mod 设置的一个 Tab。</summary>
public class Widget_CumpilationSettings
{
    private const float Gap = 4f;
    private const float GapSection = 12f;
    Vector2 scrollPosition;
    float viewHeight = 860f;

    public void Draw(Rect inRect)
    {
        Rect viewRect = new(0f, 0f, inRect.width - 16f, Mathf.Max(viewHeight, inRect.height + 1f));
        Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);
        var listing = new Listing_Standard { maxOneColumn = true, ColumnWidth = viewRect.width - 4f };
        listing.Begin(viewRect);

        bool fluidsOverride = MenstruationCompat.IsFluidsOverridingCumpilation;
        if (fluidsOverride)
        {
            string banner = "BodyFluid.Cumpilation.FluidsOverrideBanner".Translate();
            float bannerH = Mathf.Max(34f, Text.CalcHeight(banner, listing.ColumnWidth - 12f) + 10f);
            Rect bannerRect = listing.GetRect(bannerH);
            UiFlowLayout.DrawBox(bannerRect, new Color(0.28f, 0.22f, 0.10f, 0.92f), new Color(0.85f, 0.68f, 0.28f, 0.95f));
            GUI.color = new Color(1f, 0.92f, 0.68f);
            Widgets.Label(bannerRect.ContractedBy(6f, 4f), banner);
            GUI.color = Color.white;
            listing.Gap(Gap * 2f);
        }

        // --- Cumpilation 主设置 ---
        Widgets.Label(listing.GetRect(24f), "BodyFluid.Cumpilation.SettingsMenuName".Translate());
        listing.Gap(Gap);

        bool enableCumflation = BodyFluidSettings.Cumpilation_EnableCumflation;
        DrawCheckbox(listing, "BodyFluid.Cumpilation.EnableCumflationCheckbox", ref enableCumflation,
            "BodyFluid.Cumpilation.EnableCumflationDesc", fluidsOverride);
        BodyFluidSettings.Cumpilation_EnableCumflation = enableCumflation;
        if (enableCumflation)
        {
            listing.Gap(Gap);
            Cumpilation.Settings.GlobalCumflationModifier = DrawLabeledSlider(
                listing,
                "BodyFluid.Cumpilation.CumflationModifierKey".Translate(Cumpilation.Settings.GlobalCumflationModifier.ToString("F1")),
                Cumpilation.Settings.GlobalCumflationModifier, 0.1f, 5f, 0.1f,
                "BodyFluid.Cumpilation.CumflationModifierDesc");
        }
        listing.Gap(Gap);

        bool enableStuffing = BodyFluidSettings.Cumpilation_EnableStuffing;
        DrawCheckbox(listing, "BodyFluid.Cumpilation.EnableStuffingCheckbox", ref enableStuffing,
            "BodyFluid.Cumpilation.EnableStuffingDesc", fluidsOverride);
        BodyFluidSettings.Cumpilation_EnableStuffing = enableStuffing;
        if (enableStuffing)
        {
            listing.Gap(Gap);
            Cumpilation.Settings.GlobalStuffingModifier = DrawLabeledSlider(
                listing,
                "BodyFluid.Cumpilation.StuffingModifierKey".Translate(Cumpilation.Settings.GlobalStuffingModifier.ToString("F1")),
                Cumpilation.Settings.GlobalStuffingModifier, 0.1f, 5f, 0.1f,
                "BodyFluid.Cumpilation.StuffingModifierDesc");
        }
        listing.Gap(Gap);

        DrawCheckbox(listing, "BodyFluid.Cumpilation.EnableBukkakeCheckbox", ref Cumpilation.Settings.EnableBukkake,
            "BodyFluid.Cumpilation.EnableBukkakeDesc");
        if (Cumpilation.Settings.EnableBukkake)
        {
            listing.Gap(Gap);
            Cumpilation.Settings.GlobaleBukkakeModifier = DrawLabeledSlider(
                listing,
                "BodyFluid.Cumpilation.BukkakeModifierKey".Translate(Cumpilation.Settings.GlobaleBukkakeModifier.ToString("F1")),
                Cumpilation.Settings.GlobaleBukkakeModifier, 0.1f, 5f, 0.1f,
                "BodyFluid.Cumpilation.BukkakeModifierDesc");
            listing.Gap(Gap);
            DrawCheckbox(listing, "BodyFluid.Cumpilation.BukkakeFaceOverlayKey", ref Cumpilation.Settings.EnableBukkakeFaceOverlay,
                "BodyFluid.Cumpilation.BukkakeFaceOverlayDesc");
            DrawCheckbox(listing, "BodyFluid.Cumpilation.BukkakeBodyOverlayKey", ref Cumpilation.Settings.EnableBukkakeBodyOverlay,
                "BodyFluid.Cumpilation.BukkakeBodyOverlayDesc");
            Cumpilation.Settings.BukkakeOverlayOpacity = DrawLabeledSlider(
                listing,
                "BodyFluid.Cumpilation.BukkakeOverlayOpacityKey".Translate((Cumpilation.Settings.BukkakeOverlayOpacity * 100f).ToString("0")),
                Cumpilation.Settings.BukkakeOverlayOpacity, 0.1f, 1f, 0.05f,
                "BodyFluid.Cumpilation.BukkakeOverlayOpacityDesc");
        }
        DrawCheckbox(listing, "BodyFluid.Cumpilation.EnableFluidGatheringWhileCleaningCheckbox", ref Cumpilation.Settings.EnableFluidGatheringWhileCleaning,
            "BodyFluid.Cumpilation.EnableFluidGatheringWhileCleaningDesc");
        listing.Gap(Gap);
        Cumpilation.Settings.MaxGatheringCheckDistance = DrawLabeledSlider(
            listing,
            "BodyFluid.Cumpilation.MaxGatheringCheckDistanceKey".Translate(Cumpilation.Settings.MaxGatheringCheckDistance.ToString("F1")),
            Cumpilation.Settings.MaxGatheringCheckDistance, 3f, 50f, 0.1f,
            "BodyFluid.Cumpilation.MaxGatheringCheckDistanceDesc");
        listing.Gap(Gap);
        DrawCheckbox(listing, "BodyFluid.Cumpilation.EnableProgressingConsumptionThoughtsCheckbox", ref Cumpilation.Settings.EnableProgressingConsumptionThoughts,
            "BodyFluid.Cumpilation.EnableProgressingConsumptionThoughtsDesc");
        listing.Gap(GapSection);
        DrawCheckbox(listing, "BodyFluid.Cumpilation.EnableOscillationMechanicsCheckbox", ref Cumpilation.Settings.EnableOscillationMechanics,
            "BodyFluid.Cumpilation.EnableOscillationMechanicsDesc");
        listing.Gap(Gap);
        DrawCheckbox(listing, "BodyFluid.Cumpilation.EnableOscillationMechanicsAnimalsCheckbox", ref Cumpilation.Settings.EnableOscillationMechanicsForAnimals,
            "BodyFluid.Cumpilation.EnableOscillationMechanicsAnimalsDesc");
        listing.Gap(GapSection);
        DrawCheckbox(listing, "BodyFluid.Cumpilation.EnableDebugLoggingCheckbox", ref Cumpilation.Settings.EnableCumpilationDebugLogging,
            "BodyFluid.Cumpilation.EnableDebugLoggingDesc");

        listing.Gap(GapSection * 2);

        // --- 泄精/Leaking 设置 ---
        Widgets.Label(listing.GetRect(24f), "BodyFluid.Cumpilation.CumSettingsMenuName".Translate());
        listing.Gap(Gap);

        bool enableFilth = BodyFluidSettings.CumpilationLeak_EnableFilthGeneration;
        DrawCheckbox(listing, "BodyFluid.Cumpilation.CumSettingsEnableFilthKey", ref enableFilth,
            "BodyFluid.Cumpilation.CumSettingsEnableFilthDesc", fluidsOverride);
        BodyFluidSettings.CumpilationLeak_EnableFilthGeneration = enableFilth;
        listing.Gap(Gap);

        bool enablePrivacy = BodyFluidSettings.CumpilationLeak_EnablePrivacy;
        DrawCheckbox(listing, "BodyFluid.Cumpilation.CumSettingsEnablePrivacyKey", ref enablePrivacy,
            "BodyFluid.Cumpilation.CumSettingsEnablePrivacyDesc", fluidsOverride);
        BodyFluidSettings.CumpilationLeak_EnablePrivacy = enablePrivacy;
        listing.Gap(Gap);

        Cumpilation.Leaking.Settings.AutoDeflateMinSeverity = DrawLabeledSlider(
            listing,
            "BodyFluid.Cumpilation.CumSettingsMinAutoDeflateKey".Translate(Cumpilation.Leaking.Settings.AutoDeflateMinSeverity.ToString("F2")),
            Cumpilation.Leaking.Settings.AutoDeflateMinSeverity, 0f, 3f, 0.01f,
            "BodyFluid.Cumpilation.CumSettingsMinAutoDeflateDesc");
        listing.Gap(Gap);
        Cumpilation.Leaking.Settings.AutoDeflateMaxDistance = DrawLabeledSlider(
            listing,
            "BodyFluid.Cumpilation.CumSettingsMaxDeflateDistanceKey".Translate(Cumpilation.Leaking.Settings.AutoDeflateMaxDistance.ToString("F1")),
            Cumpilation.Leaking.Settings.AutoDeflateMaxDistance, 0f, 1000f, 1f,
            "BodyFluid.Cumpilation.CumSettingsMaxDeflateDistanceDesc");
        listing.Gap(Gap);
        Cumpilation.Leaking.Settings.LeakMult = DrawLabeledSlider(
            listing,
            "BodyFluid.Cumpilation.CumSettingsLeakAmountMultiKey".Translate(Cumpilation.Leaking.Settings.LeakMult.ToString("F1")),
            Cumpilation.Leaking.Settings.LeakMult, 0.1f, 10f, 0.1f,
            "BodyFluid.Cumpilation.CumSettingsLeakAmountMultiDesc");
        listing.Gap(Gap);
        Cumpilation.Leaking.Settings.LeakRate = DrawLabeledSlider(
            listing,
            "BodyFluid.Cumpilation.CumSettingsLeakSpeedMultiKey".Translate(Cumpilation.Leaking.Settings.LeakRate.ToString("F1")),
            Cumpilation.Leaking.Settings.LeakRate, 0.1f, 10f, 0.1f,
            "BodyFluid.Cumpilation.CumSettingsLeakSpeedMultiDesc");
        listing.Gap(Gap);
        Cumpilation.Leaking.Settings.DeflateMult = DrawLabeledSlider(
            listing,
            "BodyFluid.Cumpilation.CumSettingsDeflateAmountMultiKey".Translate(Cumpilation.Leaking.Settings.DeflateMult.ToString("F1")),
            Cumpilation.Leaking.Settings.DeflateMult, 0.1f, 10f, 0.1f,
            "BodyFluid.Cumpilation.CumSettingsDeflateAmountMultiDesc");
        listing.Gap(Gap);
        Cumpilation.Leaking.Settings.DeflateRate = DrawLabeledSlider(
            listing,
            "BodyFluid.Cumpilation.CumSettingsDeflateSpeedMultiKey".Translate(Cumpilation.Leaking.Settings.DeflateRate.ToString("F1")),
            Cumpilation.Leaking.Settings.DeflateRate, 0.1f, 10f, 0.1f,
            "BodyFluid.Cumpilation.CumSettingsDeflateSpeedMultiDesc");

        // 外层 DoWindowContents 在 Layout 直接 return，此处用 Repaint/CurHeight 更新滚动高度
        float h = listing.CurHeight;
        if (h > 1f)
            viewHeight = h + 12f;
        listing.End();
        Widgets.EndScrollView();
    }

    static void DrawCheckbox(Listing_Standard listing, string labelKey, ref bool value, string tipKey, bool overriddenByFluids = false)
    {
        Rect r = listing.GetRect(SettingsUi.Row);
        string label = labelKey.Translate();
        if (overriddenByFluids)
            label += " " + "BodyFluid.Cumpilation.FluidsOverriddenTag".Translate();
        Widgets.CheckboxLabeled(r, label, ref value, false);
        string tip = tipKey.Translate();
        if (overriddenByFluids)
            tip += "\n" + "BodyFluid.Cumpilation.FluidsOverriddenTip".Translate();
        TooltipHandler.TipRegion(r, tip);
        listing.Gap(listing.verticalSpacing);
    }

    static float DrawLabeledSlider(Listing_Standard listing, string label, float value, float min, float max, float roundTo, string tipKey)
    {
        Rect labelR = listing.GetRect(Text.LineHeight);
        Widgets.Label(labelR, label);
        Rect sliderR = listing.GetRect(22f);
        SettingsUi.Slider(sliderR, ref value, new FloatRange(min, max), roundTo);
        string tip = tipKey.Translate();
        TooltipHandler.TipRegion(labelR, tip);
        TooltipHandler.TipRegion(sliderR, tip);
        listing.Gap(listing.verticalSpacing);
        return value;
    }
}