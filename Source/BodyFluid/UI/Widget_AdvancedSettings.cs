using System;
using System.Collections.Generic;
using System.Linq;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>
/// 选项页：双栏 Listing、整页滚动。
/// 见 记忆库/要点.md。
/// </summary>
public class Widget_AdvancedSettings
{
    private Vector2 _scrollGeneral = Vector2.zero;
    private Vector2 _scrollHealth = Vector2.zero;
    private Vector2 _scrollGenes = Vector2.zero;
    private Vector2 _scrollFluids = Vector2.zero;
    private Vector2 _scrollLatex = Vector2.zero;
    private Vector2 _scrollBond = Vector2.zero;
    private Vector2 _scrollMods = Vector2.zero;
    private float _heightGeneral;
    private float _heightHealth;
    private float _heightGenes;
    private float _heightFluids;
    private float _heightLatex;
    private float _heightBond;
    private float _heightMods;
    string overflowFilthBuffer;
    bool expertMathExpanded;

    public void DrawGeneralPage(Rect inRect)
    {
        DrawDualColumnScroll(inRect, ref _scrollGeneral, ref _heightGeneral, list =>
        {
            DrawPresetsBlock(list);
            DrawBreastPoolBlock(list);
            list.NewColumn();
            DrawIdentityMenuBlock(list);
        });
    }

    public void DrawHealthPage(Rect inRect)
    {
        DrawDualColumnScroll(inRect, ref _scrollHealth, ref _heightHealth, list =>
        {
            DrawMastitisBlock(list);
            DrawModulesBlock(list);
            list.NewColumn();
            DrawToleranceOverflowBlock(list);
        });
    }

    public void DrawGenesPage(Rect inRect, Widget_GeneSetting geneSetting)
    {
        if (inRect.width < 50f || inRect.height < 50f)
            return;
        float viewW = Mathf.Max(100f, inRect.width - 16f);
        Rect viewRect = new(0f, 0f, viewW, Mathf.Max(inRect.height, inRect.height + _heightGenes));
        Widgets.BeginScrollView(inRect, ref _scrollGenes, viewRect, true);
        try
        {
            var list = new Listing_Standard { maxOneColumn = true, ColumnWidth = viewW - 4f };
            list.Begin(viewRect);
            geneSetting?.DrawInListing(list);
            list.End();
            _heightGenes = Mathf.Max(0f, list.MaxColumnHeightSeen - inRect.height);
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    public void DrawFluidsPage(Rect inRect)
    {
        DrawDualColumnScroll(inRect, ref _scrollFluids, ref _heightFluids, list =>
        {
            DrawFluidRecipeBlock(list);
            SettingsUi.Checkbox(list, "BodyFluid.EnableCumMilkPhysiologyLoop", ref BodyFluidSettings.enableCumMilkPhysiologyLoop, "BodyFluid.EnableCumMilkPhysiologyLoopDesc");
            list.NewColumn();
            DrawLactationSocialBlock(list);
        });
    }

    public void DrawLatexAndGearPage(Rect inRect)
    {
        DrawDualColumnScroll(inRect, ref _scrollLatex, ref _heightLatex, list =>
        {
            SettingsUi.SectionHeader(list, "BodyFluid.SectionLatexAndGear", "BodyFluid.SectionLatexAndGearDesc");
            GUI.color = Color.gray;
            list.Label("BodyFluid.ApparelOverflowModeHeader".Translate());
            GUI.color = Color.white;
            list.Gap(2f);
            DrawApparelOverflowModeRadio(list, BodyFluidSettings.ApparelOverflowMode.WetClothes,
                "BodyFluid.ApparelOverflowWetClothes", "BodyFluid.ApparelOverflowWetClothesDesc");
            DrawApparelOverflowModeRadio(list, BodyFluidSettings.ApparelOverflowMode.ArmorClog,
                "BodyFluid.ApparelOverflowArmorClog", "BodyFluid.ApparelOverflowArmorClogDesc");
            list.Gap(2f);
            SettingsUi.Checkbox(list, "BodyFluid.EnableSlaveMilkingSuppression", ref BodyFluidSettings.enableSlaveMilkingSuppression, "BodyFluid.EnableSlaveMilkingSuppressionDesc");
            list.NewColumn();
            if (BuiltInPipeSystemToggle.IsPipeSystemLoaded)
            {
                bool prevPipe = BodyFluidSettings.enableBuiltInPipeSystem;
                SettingsUi.Checkbox(list, "BodyFluid.EnableBuiltInPipeSystem", ref BodyFluidSettings.enableBuiltInPipeSystem, "BodyFluid.EnableBuiltInPipeSystemDesc");
                if (prevPipe != BodyFluidSettings.enableBuiltInPipeSystem)
                    BuiltInPipeSystemToggle.ApplyVisibility();
            }
        });
    }

    public void DrawBondPage(Rect inRect)
    {
        DrawDualColumnScroll(inRect, ref _scrollBond, ref _heightBond, list =>
        {
            SettingsUi.SectionHeader(list, "BodyFluid.SectionBondAndKinship", "BodyFluid.SectionBondAndKinshipDesc");
            SettingsUi.Checkbox(list, "BodyFluid.Settings.EnableBioTaiji", ref BodyFluidSettings.enableBioTaijiResonance, "BodyFluid.Settings.EnableBioTaijiDesc");
            SettingsUi.Checkbox(list, "BodyFluid.SiblingPartnerNaturalLactation", ref BodyFluidSettings.siblingPartnerNaturalLactationEnabled, "BodyFluid.SiblingPartnerNaturalLactationDesc");
            SettingsUi.Checkbox(list, "BodyFluid.ForceChineseKinshipLabels", ref BodyFluidSettings.forceChineseKinshipLabels, "BodyFluid.ForceChineseKinshipLabelsDesc");
            list.NewColumn();
        });
    }

    public void DrawModsPage(Rect inRect)
    {
        DrawDualColumnScroll(inRect, ref _scrollMods, ref _heightMods, list =>
        {
            DrawOptionalBridgesBlock(list);
            if (DubsBadHygieneCompat.IsDubsBadHygieneActive())
                DrawDbhBlock(list);
            list.NewColumn();
            if (ModsConfig.IsActive("rim.job.world"))
                DrawRjwSexBlock(list);
            else
            {
                SettingsUi.SectionHeader(list, "BodyFluid.SubTab.RJW", "BodyFluid.SectionDesc_RJW");
                GUI.color = Color.gray;
                list.Label("BodyFluid.RjwNotActive".Translate());
                GUI.color = Color.white;
            }
            DrawDevModeInListing(list);
        });
    }

    /// <summary>RJW 式：双栏，高度随 MaxColumnHeightSeen 增长。</summary>
    static void DrawDualColumnScroll(Rect inRect, ref Vector2 scroll, ref float heightModifier, Action<Listing_Standard> body)
    {
        if (inRect.width < 50f || inRect.height < 50f)
            return;
        float viewW = Mathf.Max(100f, inRect.width - 16f);
        Rect viewRect = new(0f, 0f, viewW, Mathf.Max(inRect.height, inRect.height + heightModifier));
        Widgets.BeginScrollView(inRect, ref scroll, viewRect, true);
        try
        {
            var list = new Listing_Standard
            {
                maxOneColumn = true,
                ColumnWidth = viewW / 2.05f
            };
            list.Begin(viewRect);
            body(list);
            list.End();
            heightModifier = Mathf.Max(0f, list.MaxColumnHeightSeen - inRect.height);
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    void DrawDevModeInListing(Listing_Standard list)
    {
        if (!Prefs.DevMode)
            return;
        SettingsUi.SectionHeader(list, "BodyFluid.DevModeLactationPanel");
        if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
        {
            list.Label("BodyFluid.DevModeNoGame".Translate());
            return;
        }
        Pawn sel = Find.Selector.SingleSelectedThing as Pawn;
        if (sel == null)
        {
            list.Label("BodyFluid.DevModeNoPawnSelected".Translate());
            return;
        }
        var hediff = sel.LactatingHediffWithComps();
        var comp = hediff?.comps?.OfType<HediffComp_BodyFluidLactating>().FirstOrDefault();
        if (comp == null)
        {
            list.Label("BodyFluid.DevModeNotLactating".Translate(sel.LabelShort));
            return;
        }
        string debug = comp.CompDebugString();
        float h = Text.CalcHeight(debug, list.ColumnWidth);
        Widgets.Label(list.GetRect(Mathf.Min(h, 220f)), debug);
    }

    private static void DrawPresetsBlock(Listing_Standard list)
    {
        // 三选一单选（不是复选）：点选立即套用，并显示当前选中
        SettingsUi.SectionHeader(list, "BodyFluid.SectionPresets", "BodyFluid.PresetsHint");
        var cur = BodyFluidSettings.selectedPlaystylePreset;
        DrawPlaystyleRadio(list, BodyFluidSettings.PlaystylePreset.Simple, cur,
            "BodyFluid.PresetSimple", "BodyFluid.PresetSimpleDesc", () => BodyFluidSettings.ApplyPresetSimple());
        DrawPlaystyleRadio(list, BodyFluidSettings.PlaystylePreset.Realistic, cur,
            "BodyFluid.PresetRealistic", "BodyFluid.PresetRealisticDesc", () => BodyFluidSettings.ApplyPresetRealistic());
        DrawPlaystyleRadio(list, BodyFluidSettings.PlaystylePreset.Ranch, cur,
            "BodyFluid.PresetRanch", "BodyFluid.PresetRanchDesc", BodyFluidSettings.ApplyPresetRanch);
        if (cur == BodyFluidSettings.PlaystylePreset.None)
        {
            GUI.color = Color.gray;
            list.Label("BodyFluid.PresetCustomHint".Translate());
            GUI.color = Color.white;
        }
        Rect resetRect = list.GetRect(SettingsUi.Row);
        if (Widgets.ButtonText(resetRect, "BodyFluid.PresetRestoreDefaults".Translate()))
        {
            Find.WindowStack?.Add(Dialog_MessageBox.CreateConfirmation(
                "BodyFluid.PresetRestoreDefaultsConfirm".Translate(),
                BodyFluidSettings.RestoreDefaults,
                destructive: false));
        }
        TooltipHandler.TipRegion(resetRect, "BodyFluid.PresetRestoreDefaultsDesc".Translate());
        list.Gap(4f);
    }

    static void DrawApparelOverflowModeRadio(Listing_Standard list, BodyFluidSettings.ApparelOverflowMode option, string labelKey, string tipKey)
    {
        Rect r = list.GetRect(SettingsUi.Row);
        bool on = BodyFluidSettings.apparelOverflowMode == option;
        bool clicked = Widgets.RadioButtonLabeled(r, labelKey.Translate(), on);
        TooltipHandler.TipRegion(r, tipKey.Translate());
        if (clicked && !on)
            BodyFluidSettings.apparelOverflowMode = option;
        list.Gap(1f);
    }

    static void DrawPlaystyleRadio(Listing_Standard list, BodyFluidSettings.PlaystylePreset option,
        BodyFluidSettings.PlaystylePreset current, string labelKey, string tipKey, Action apply)
    {
        Rect r = list.GetRect(SettingsUi.Row);
        bool on = current == option;
        bool clicked = Widgets.RadioButtonLabeled(r, labelKey.Translate(), on);
        TooltipHandler.TipRegion(r, tipKey.Translate());
        if (clicked && !on)
            apply();
        list.Gap(1f);
    }

    static void DrawBreastFlowSizeModeRadios(Listing_Standard list)
    {
        GUI.color = Color.gray;
        list.Label("BodyFluid.BreastFlowSizeModeHeader".Translate());
        GUI.color = Color.white;
        list.Gap(2f);
        DrawBreastFlowSizeModeRadio(list, BreastFlowSizeMode.SoftSqrt,
            "BodyFluid.BreastFlowSizeMode_SoftSqrt", "BodyFluid.BreastFlowSizeMode_SoftSqrtDesc");
        DrawBreastFlowSizeModeRadio(list, BreastFlowSizeMode.FullFluidMultiplier,
            "BodyFluid.BreastFlowSizeMode_FullFluidMultiplier", "BodyFluid.BreastFlowSizeMode_FullFluidMultiplierDesc");
        list.Gap(2f);
    }

    static void DrawBreastFlowSizeModeRadio(Listing_Standard list, BreastFlowSizeMode option, string labelKey, string tipKey)
    {
        Rect r = list.GetRect(SettingsUi.Row);
        bool on = BodyFluidSettings.breastFlowSizeMode == option;
        bool clicked = Widgets.RadioButtonLabeled(r, labelKey.Translate(), on);
        TooltipHandler.TipRegion(r, tipKey.Translate());
        if (clicked && !on)
            BodyFluidSettings.breastFlowSizeMode = option;
        list.Gap(1f);
    }

    private static void DrawIdentityMenuBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.SubTab.IdentityAndMenu", "BodyFluid.SectionDesc_IdentityAndMenu");
        GUI.color = Color.gray;
        list.Label("BodyFluid.ProducerRestrictionsHint".Translate());
        list.Gap(2f);
        list.Label("BodyFluid.DrugRoleHint".Translate());
        GUI.color = Color.white;
        list.Gap(4f);
        DrawMenuToggle(list, Lang.Mechanoid, ref BodyFluidSettings.showMechOptions);
        DrawMenuToggle(list, Lang.Colonist, ref BodyFluidSettings.showColonistOptions);
        DrawMenuToggle(list, Lang.Slave, ref BodyFluidSettings.showSlaveOptions);
        DrawMenuToggle(list, Lang.Prisoner, ref BodyFluidSettings.showPrisonerOptions);
        DrawMenuToggle(list, Lang.Animal, ref BodyFluidSettings.showAnimalOptions);
        DrawMenuToggle(list, Lang.Misc, ref BodyFluidSettings.showMiscOptions);
        SettingsUi.Slider(list, "BodyFluid.AdultMinYears", ref BodyFluidSettings.adultMinYears,
            new FloatRange(BodyFluidSettings.AdultMinYearsFloor, BodyFluidSettings.AdultMinYearsCeil), 1f,
            "BodyFluid.AdultMinYearsDesc",
            v => "BodyFluid.AdultMinYears".Translate(Mathf.RoundToInt(v)));
        BodyFluidSettings.adultMinYears = BodyFluidSettings.HumanlikeAdultMinYears;
    }

    static string fluidRecipeBlacklistBuffer;

    private static void DrawFluidRecipeBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.FluidRecipes", "BodyFluid.FluidRecipesDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableFluidRecipes", ref BodyFluidSettings.enableFluidRecipes, "BodyFluid.EnableFluidRecipesDesc");
        SettingsUi.Checkbox(list, "BodyFluid.FluidRecipeDefaultHumanMilk", ref BodyFluidSettings.fluidRecipeDefaultHumanMilk, "BodyFluid.FluidRecipeDefaultHumanMilkDesc",
            enabled: BodyFluidSettings.enableFluidRecipes);
        SettingsUi.Checkbox(list, "BodyFluid.FluidRecipeDefaultCum", ref BodyFluidSettings.fluidRecipeDefaultCum, "BodyFluid.FluidRecipeDefaultCumDesc",
            enabled: BodyFluidSettings.enableFluidRecipes);
        SettingsUi.Checkbox(list, "BodyFluid.FluidRecipeDefaultGirlCum", ref BodyFluidSettings.fluidRecipeDefaultGirlCum, "BodyFluid.FluidRecipeDefaultGirlCumDesc",
            enabled: BodyFluidSettings.enableFluidRecipes);
        fluidRecipeBlacklistBuffer ??= string.Join(", ", BodyFluidSettings.fluidRecipeBlacklist ?? new List<string>());
        Rect blacklistLabel = list.GetRect(Text.LineHeight);
        Widgets.Label(blacklistLabel, "BodyFluid.FluidRecipeBlacklist".Translate());
        TooltipHandler.TipRegion(blacklistLabel, "BodyFluid.FluidRecipeBlacklistDesc".Translate());
        bool prevBlacklistFocus = GUI.GetNameOfFocusedControl() == "BodyFluid_FluidRecipeBlacklist";
        GUI.SetNextControlName("BodyFluid_FluidRecipeBlacklist");
        string edited = list.TextEntry(fluidRecipeBlacklistBuffer);
        bool curBlacklistFocus = GUI.GetNameOfFocusedControl() == "BodyFluid_FluidRecipeBlacklist";
        if (edited != fluidRecipeBlacklistBuffer)
            fluidRecipeBlacklistBuffer = edited;
        if (prevBlacklistFocus && !curBlacklistFocus)
            ApplyFluidRecipeBlacklist(normalizeBuffer: false);
        list.Gap(2f);
    }

    internal static void CommitFluidRecipeBlacklist()
    {
        if (fluidRecipeBlacklistBuffer == null) return;
        ApplyFluidRecipeBlacklist(normalizeBuffer: true);
    }

    static void ApplyFluidRecipeBlacklist(bool normalizeBuffer)
    {
        var next = new List<string>();
        foreach (string part in fluidRecipeBlacklistBuffer.Split(new[] { ',', '，', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string name = part.Trim();
            if (name.Length > 0 && !next.Contains(name))
                next.Add(name);
        }
        BodyFluidSettings.fluidRecipeBlacklist = next;
        if (normalizeBuffer)
            fluidRecipeBlacklistBuffer = string.Join(", ", next);
        FluidRecipeExtender.ApplyDefaultFilters();
    }

    private static void DrawMenuToggle(Listing_Standard list, string who, ref bool value)
    {
        string label = "BodyFluid.MenuProlactinShow".Translate(who);
        Rect r = list.GetRect(SettingsUi.Row);
        Widgets.CheckboxLabeled(r, label, ref value, false);
        list.Gap(1f);
    }

    private void DrawMastitisBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.SubTab.Mastitis", "BodyFluid.SectionDesc_Mastitis");
        bool allowMastitis = BodyFluidSettings.allowMastitis;
        SettingsUi.Checkbox(list, "BodyFluid.AllowMastitis", ref allowMastitis, "BodyFluid.AllowMastitisDesc");
        BodyFluidSettings.allowMastitis = allowMastitis;
        SettingsUi.Checkbox(list, "BodyFluid.AllowAnimalMastitis", ref BodyFluidSettings.allowAnimalMastitis, "BodyFluid.AllowAnimalMastitisDesc",
            enabled: BodyFluidSettings.allowMastitis);
        float mastitisBaseMtbDays = BodyFluidSettings.mastitisBaseMtbDays;
        // 上限需盖住轻松预设 ≥45；旧 10 会在打开本页时把预设写回钳死。
        SettingsUi.Slider(list, "BodyFluid.MastitisBaseMtbDays", ref mastitisBaseMtbDays, new FloatRange(0.2f, 60f), 0.1f,
            "BodyFluid.MastitisBaseMtbDaysDesc", v => "BodyFluid.MastitisBaseMtbDays".Translate(v.ToString("F1")),
            enabled: BodyFluidSettings.allowMastitis);
        BodyFluidSettings.mastitisBaseMtbDays = mastitisBaseMtbDays;
        float overFullnessRiskMultiplier = BodyFluidSettings.overFullnessRiskMultiplier;
        SettingsUi.Slider(list, "BodyFluid.OverFullnessRiskMultiplier", ref overFullnessRiskMultiplier, new FloatRange(0.5f, 5f), 0.1f,
            "BodyFluid.OverFullnessRiskMultiplierDesc", v => "BodyFluid.OverFullnessRiskMultiplier".Translate(v.ToString("F1")),
            enabled: BodyFluidSettings.allowMastitis);
        BodyFluidSettings.overFullnessRiskMultiplier = overFullnessRiskMultiplier;
        float hygieneRiskMultiplier = BodyFluidSettings.hygieneRiskMultiplier;
        SettingsUi.Slider(list, "BodyFluid.HygieneRiskMultiplier", ref hygieneRiskMultiplier, new FloatRange(0.5f, 3f), 0.1f,
            "BodyFluid.HygieneRiskMultiplierDesc", v => "BodyFluid.HygieneRiskMultiplier".Translate(v.ToString("F1")),
            enabled: BodyFluidSettings.allowMastitis);
        BodyFluidSettings.hygieneRiskMultiplier = hygieneRiskMultiplier;
        float mastitisMtbDaysMultiplierHumanlike = BodyFluidSettings.mastitisMtbDaysMultiplierHumanlike;
        SettingsUi.Slider(list, "BodyFluid.MastitisMtbDaysMultiplierHumanlike", ref mastitisMtbDaysMultiplierHumanlike, new FloatRange(0.1f, 3f), 0.05f,
            "BodyFluid.MastitisMtbDaysMultiplierHumanlikeDesc", v => "BodyFluid.MastitisMtbDaysMultiplierHumanlike".Translate(v.ToString("F2")),
            enabled: BodyFluidSettings.allowMastitis);
        BodyFluidSettings.mastitisMtbDaysMultiplierHumanlike = mastitisMtbDaysMultiplierHumanlike;
        float mastitisMtbDaysMultiplierAnimal = BodyFluidSettings.mastitisMtbDaysMultiplierAnimal;
        SettingsUi.Slider(list, "BodyFluid.MastitisMtbDaysMultiplierAnimal", ref mastitisMtbDaysMultiplierAnimal, new FloatRange(0.1f, 3f), 0.05f,
            "BodyFluid.MastitisMtbDaysMultiplierAnimalDesc", v => "BodyFluid.MastitisMtbDaysMultiplierAnimal".Translate(v.ToString("F2")),
            enabled: BodyFluidSettings.allowMastitis && BodyFluidSettings.allowAnimalMastitis);
        BodyFluidSettings.mastitisMtbDaysMultiplierAnimal = mastitisMtbDaysMultiplierAnimal;
    }

    private void DrawModulesBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.SectionModules", "BodyFluid.SectionModulesDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnablePressureFactor", ref BodyFluidSettings.enablePressureFactor, "BodyFluid.EnablePressureFactorDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableLetdownReflex", ref BodyFluidSettings.enableLetdownReflex, "BodyFluid.EnableLetdownReflexDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableInflammationModel", ref BodyFluidSettings.enableInflammationModel, "BodyFluid.EnableInflammationModelDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableTissueAdaptation", ref BodyFluidSettings.enableTissueAdaptation, "BodyFluid.EnableTissueAdaptationDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableMilkQuality", ref BodyFluidSettings.enableMilkQuality, "BodyFluid.EnableMilkQualityDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableToleranceDynamic", ref BodyFluidSettings.enableToleranceDynamic, "BodyFluid.EnableToleranceDynamicDesc");

        list.Gap(4f);
        Rect foldRect = list.GetRect(SettingsUi.Row);
        string foldLabel = (expertMathExpanded ? "BodyFluid.ExpertMathFoldOpen" : "BodyFluid.ExpertMathFoldClosed").Translate();
        if (Widgets.ButtonText(foldRect, foldLabel))
            expertMathExpanded = !expertMathExpanded;
        TooltipHandler.TipRegion(foldRect, "BodyFluid.ExpertMathFoldTip".Translate());
        list.Gap(2f);

        if (!expertMathExpanded) return;

        bool anyEnabled = false;
        if (BodyFluidSettings.enablePressureFactor)
        {
            anyEnabled = true;
            float pc = BodyFluidSettings.pressureFactorPc;
            SettingsUi.Slider(list, "BodyFluid.PressureFactorPc", ref pc, new FloatRange(0.3f, 1f), 0.01f,
                "BodyFluid.PressureFactorPcDesc", v => "BodyFluid.PressureFactorPc".Translate(v.ToString("F2")));
            BodyFluidSettings.pressureFactorPc = pc;
            float pb = BodyFluidSettings.pressureFactorB;
            SettingsUi.Slider(list, "BodyFluid.PressureFactorB", ref pb, new FloatRange(1f, 12f), 0.5f,
                "BodyFluid.PressureFactorBDesc", v => "BodyFluid.PressureFactorB".Translate(v.ToString("F1")));
            BodyFluidSettings.pressureFactorB = pb;
            float pmin = BodyFluidSettings.pressureFactorMin;
            SettingsUi.Slider(list, "BodyFluid.PressureFactorMin", ref pmin, new FloatRange(0f, 0.2f), 0.01f,
                "BodyFluid.PressureFactorMinDesc", v => "BodyFluid.PressureFactorMin".Translate(v.ToString("F2")));
            BodyFluidSettings.pressureFactorMin = pmin;
        }
        if (BodyFluidSettings.enableLetdownReflex)
        {
            anyEnabled = true;
            float decay = BodyFluidSettings.letdownReflexDecayLambda;
            SettingsUi.Slider(list, "BodyFluid.LetdownReflexDecayLambda", ref decay, new FloatRange(0.005f, 0.1f), 0.005f,
                "BodyFluid.LetdownReflexDecayLambdaDesc", v => "BodyFluid.LetdownReflexDecayLambda".Translate(v.ToString("F3")));
            BodyFluidSettings.letdownReflexDecayLambda = decay;
            float dR = BodyFluidSettings.letdownReflexStimulusDeltaR;
            SettingsUi.Slider(list, "BodyFluid.LetdownReflexStimulusDeltaR", ref dR, new FloatRange(0.1f, 1f), 0.05f,
                "BodyFluid.LetdownReflexStimulusDeltaRDesc", v => "BodyFluid.LetdownReflexStimulusDeltaR".Translate(v.ToString("F2")));
            BodyFluidSettings.letdownReflexStimulusDeltaR = dR;
            float rMin = BodyFluidSettings.letdownReflexMin;
            SettingsUi.Slider(list, "BodyFluid.LetdownReflexMin", ref rMin, new FloatRange(0f, 0.5f), 0.05f,
                "BodyFluid.LetdownReflexMinDesc", v => "BodyFluid.LetdownReflexMin".Translate(v.ToString("F2")));
            BodyFluidSettings.letdownReflexMin = rMin;
            float boost = BodyFluidSettings.letdownReflexBoostMultiplier;
            SettingsUi.Slider(list, "BodyFluid.LetdownReflexBoostMultiplier", ref boost, new FloatRange(1f, 3f), 0.1f,
                "BodyFluid.LetdownReflexBoostMultiplierDesc", v => "BodyFluid.LetdownReflexBoostMultiplier".Translate(v.ToString("F1")));
            BodyFluidSettings.letdownReflexBoostMultiplier = boost;
        }
        if (BodyFluidSettings.enableInflammationModel)
        {
            anyEnabled = true;
            float a = BodyFluidSettings.inflammationAlpha;
            SettingsUi.Slider(list, "BodyFluid.InflammationAlpha", ref a, new FloatRange(0f, 0.5f), 0.01f,
                "BodyFluid.InflammationAlphaDesc", v => "BodyFluid.InflammationAlpha".Translate(v.ToString("F2")));
            BodyFluidSettings.inflammationAlpha = a;
            float b = BodyFluidSettings.inflammationBeta;
            SettingsUi.Slider(list, "BodyFluid.InflammationBeta", ref b, new FloatRange(0f, 0.5f), 0.01f,
                "BodyFluid.InflammationBetaDesc", v => "BodyFluid.InflammationBeta".Translate(v.ToString("F2")));
            BodyFluidSettings.inflammationBeta = b;
            float g = BodyFluidSettings.inflammationGamma;
            SettingsUi.Slider(list, "BodyFluid.InflammationGamma", ref g, new FloatRange(0f, 0.5f), 0.01f,
                "BodyFluid.InflammationGammaDesc", v => "BodyFluid.InflammationGamma".Translate(v.ToString("F2")));
            BodyFluidSettings.inflammationGamma = g;
            float rho = BodyFluidSettings.inflammationRho;
            SettingsUi.Slider(list, "BodyFluid.InflammationRho", ref rho, new FloatRange(0.01f, 0.2f), 0.01f,
                "BodyFluid.InflammationRhoDesc", v => "BodyFluid.InflammationRho".Translate(v.ToString("F2")));
            BodyFluidSettings.inflammationRho = rho;
            float crit = BodyFluidSettings.inflammationCrit;
            SettingsUi.Slider(list, "BodyFluid.InflammationCrit", ref crit, new FloatRange(0.2f, 3f), 0.1f,
                "BodyFluid.InflammationCritDesc", v => "BodyFluid.InflammationCrit".Translate(v.ToString("F1")));
            BodyFluidSettings.inflammationCrit = crit;
            float eta = BodyFluidSettings.lactationDecayInflammationEta;
            SettingsUi.Slider(list, "BodyFluid.LactationDecayInflammationEta", ref eta, new FloatRange(0f, 0.5f), 0.01f,
                "BodyFluid.LactationDecayInflammationEtaDesc", v => "BodyFluid.LactationDecayInflammationEta".Translate(v.ToString("F2")));
            BodyFluidSettings.lactationDecayInflammationEta = eta;
        }
        if (BodyFluidSettings.enableTissueAdaptation)
        {
            anyEnabled = true;
            float th = BodyFluidSettings.adaptationTheta;
            SettingsUi.Slider(list, "BodyFluid.AdaptationTheta", ref th, new FloatRange(0.0005f, 0.01f), 0.0005f,
                "BodyFluid.AdaptationThetaDesc", v => "BodyFluid.AdaptationTheta".Translate(v.ToString("F4")));
            BodyFluidSettings.adaptationTheta = th;
            float om = BodyFluidSettings.adaptationOmega;
            SettingsUi.Slider(list, "BodyFluid.AdaptationOmega", ref om, new FloatRange(0.0002f, 0.005f), 0.0002f,
                "BodyFluid.AdaptationOmegaDesc", v => "BodyFluid.AdaptationOmega".Translate(v.ToString("F4")));
            BodyFluidSettings.adaptationOmega = om;
            float capR = BodyFluidSettings.adaptationCapMaxRatio;
            SettingsUi.Slider(list, "BodyFluid.AdaptationCapMaxRatio", ref capR, new FloatRange(0.05f, 0.5f), 0.05f,
                "BodyFluid.AdaptationCapMaxRatioDesc", v => "BodyFluid.AdaptationCapMaxRatio".Translate(v.ToStringPercent()));
            BodyFluidSettings.adaptationCapMaxRatio = capR;
        }
        if (BodyFluidSettings.enableMilkQuality)
        {
            anyEnabled = true;
            float w = BodyFluidSettings.milkQualityInflammationWeight;
            SettingsUi.Slider(list, "BodyFluid.MilkQualityInflammationWeight", ref w, new FloatRange(0f, 2f), 0.05f,
                "BodyFluid.MilkQualityInflammationWeightDesc", v => "BodyFluid.MilkQualityInflammationWeight".Translate(v.ToString("F2")));
            BodyFluidSettings.milkQualityInflammationWeight = w;
            float prot = BodyFluidSettings.milkQualityProtectionFactor;
            SettingsUi.Slider(list, "BodyFluid.MilkQualityProtectionFactor", ref prot, new FloatRange(0f, 1f), 0.05f,
                "BodyFluid.MilkQualityProtectionFactorDesc", v => "BodyFluid.MilkQualityProtectionFactor".Translate(v.ToString("F2")));
            BodyFluidSettings.milkQualityProtectionFactor = prot;
        }
        if (BodyFluidSettings.enableToleranceDynamic)
        {
            anyEnabled = true;
            float mu = BodyFluidSettings.toleranceDynamicMu;
            SettingsUi.Slider(list, "BodyFluid.ToleranceDynamicMu", ref mu, new FloatRange(0.005f, 0.1f), 0.005f,
                "BodyFluid.ToleranceDynamicMuDesc", v => "BodyFluid.ToleranceDynamicMu".Translate(v.ToString("F3")));
            BodyFluidSettings.toleranceDynamicMu = mu;
            float nu = BodyFluidSettings.toleranceDynamicNu;
            SettingsUi.Slider(list, "BodyFluid.ToleranceDynamicNu", ref nu, new FloatRange(0.005f, 0.1f), 0.005f,
                "BodyFluid.ToleranceDynamicNuDesc", v => "BodyFluid.ToleranceDynamicNu".Translate(v.ToString("F3")));
            BodyFluidSettings.toleranceDynamicNu = nu;
        }
        if (!anyEnabled)
        {
            GUI.color = Color.gray;
            list.Label("BodyFluid.ExpertMathNoneEnabled".Translate());
            GUI.color = Color.white;
        }
    }

    private void DrawDbhBlock(Listing_Standard list)
    {
        if (!DubsBadHygieneCompat.IsDubsBadHygieneActive()) return;
        SettingsUi.SectionHeader(list, "BodyFluid.SubTab.DBH", "BodyFluid.SectionDesc_DBH");
        GUI.color = Color.gray;
        list.Label("BodyFluid.DbhActiveSource".Translate(DubsBadHygieneCompat.GetDataSourceStatusLabel()));
        GUI.color = Color.white;
        list.Gap(2f);
        if (!DubsBadHygieneCompat.HasHygieneNeedDef)
        {
            GUI.color = new Color(1f, 0.85f, 0.4f);
            list.Label("BodyFluid.DbhNeedMissingHint".Translate());
            GUI.color = Color.white;
            list.Gap(2f);
        }
        SettingsUi.Checkbox(list, "BodyFluid.UseDubsBadHygieneForMastitis", ref BodyFluidSettings.useDubsBadHygieneForMastitis, "BodyFluid.UseDubsBadHygieneForMastitisDesc");
        GUI.color = Color.gray;
        list.Label("BodyFluid.DbhMtbHygieneThresholdHint".Translate());
        GUI.color = Color.white;
        SettingsUi.Checkbox(list, "BodyFluid.EnableDbhThirstBladder", ref BodyFluidSettings.enableDbhThirstBladder, "BodyFluid.EnableDbhThirstBladderDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableDbhHotSpringDeep", ref BodyFluidSettings.enableDbhHotSpringDeep, "BodyFluid.EnableDbhHotSpringDeepDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableDbhHygieneFeedback", ref BodyFluidSettings.enableDbhHygieneFeedback, "BodyFluid.EnableDbhHygieneFeedbackDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableDbhSewagePush", ref BodyFluidSettings.enableDbhSewagePush, "BodyFluid.EnableDbhSewagePushDesc");
    }

    private void DrawToleranceOverflowBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.SubTab.ToleranceOverflow", "BodyFluid.SectionDesc_ToleranceOverflow");
        bool allowToleranceAffectMilk = BodyFluidSettings.allowToleranceAffectMilk;
        SettingsUi.Checkbox(list, "BodyFluid.AllowToleranceAffectMilk", ref allowToleranceAffectMilk, "BodyFluid.AllowToleranceAffectMilkDesc");
        BodyFluidSettings.allowToleranceAffectMilk = allowToleranceAffectMilk;
        float toleranceFlowImpactExponent = BodyFluidSettings.toleranceFlowImpactExponent;
        SettingsUi.Slider(list, "BodyFluid.ToleranceFlowImpactExponent", ref toleranceFlowImpactExponent, new FloatRange(0.1f, 3f), 0.1f,
            "BodyFluid.ToleranceFlowImpactExponentDesc", v => "BodyFluid.ToleranceFlowImpactExponent".Translate(v.ToString("F1")),
            enabled: BodyFluidSettings.allowToleranceAffectMilk);
        BodyFluidSettings.toleranceFlowImpactExponent = toleranceFlowImpactExponent;

        list.Gap(4f);
        list.Label("BodyFluid.OverflowFilthSection".Translate());
        overflowFilthBuffer ??= BodyFluidSettings.overflowFilthDefName ?? "Filth_Vomit";
        Rect rFilth = list.GetRect(SettingsUi.Row);
        Widgets.Label(rFilth.LeftHalf(), "BodyFluid.OverflowFilthDefName".Translate());
        string previousFilth = overflowFilthBuffer;
        overflowFilthBuffer = Widgets.TextField(rFilth.RightHalf(), overflowFilthBuffer, 64);
        string trimmedFilth = overflowFilthBuffer?.Trim() ?? "";
        bool filthValid = string.IsNullOrEmpty(trimmedFilth) || DefDatabase<ThingDef>.GetNamedSilentFail(trimmedFilth) != null;
        if (overflowFilthBuffer != previousFilth && !string.IsNullOrEmpty(trimmedFilth) && filthValid)
            BodyFluidSettings.overflowFilthDefName = trimmedFilth;
        if (!filthValid)
        {
            GUI.color = Color.red;
            list.Label("BodyFluid.OverflowFilthInvalid".Translate());
            GUI.color = Color.white;
        }
        list.Gap(2f);
        GUI.color = Color.gray;
        list.Label("BodyFluid.BreastPoolParamsInToleranceHint".Translate());
        GUI.color = Color.white;
        bool aiPreferHighFullnessTargets = BodyFluidSettings.aiPreferHighFullnessTargets;
        SettingsUi.Checkbox(list, "BodyFluid.AiPreferHighFullnessTargets", ref aiPreferHighFullnessTargets, "BodyFluid.AiPreferHighFullnessTargetsDesc");
        BodyFluidSettings.aiPreferHighFullnessTargets = aiPreferHighFullnessTargets;
        SettingsUi.Checkbox(list, "BodyFluid.EnableFullPoolLetter", ref BodyFluidSettings.enableFullPoolLetter, "BodyFluid.EnableFullPoolLetterDesc");
        float workBase = BodyFluidSettings.milkingWorkTotalBase;
        SettingsUi.Slider(list, "BodyFluid.MilkingWorkTotalBase", ref workBase, new FloatRange(100f, 1200f), 25f,
            "BodyFluid.MilkingWorkTotalBaseDesc", v => "BodyFluid.MilkingWorkTotalBase".Translate(v.ToString("F0")));
        BodyFluidSettings.milkingWorkTotalBase = workBase;
        float milkCapF = BodyFluidSettings.milkingCapacityFactor;
        SettingsUi.Slider(list, "BodyFluid.MilkingCapacityFactor", ref milkCapF, new FloatRange(0f, 1f), 0.05f,
            "BodyFluid.MilkingCapacityFactorDesc", v => "BodyFluid.MilkingCapacityFactor".Translate(v.ToString("F2")));
        BodyFluidSettings.milkingCapacityFactor = milkCapF;
        float feedCapF = BodyFluidSettings.breastfeedCapacityFactor;
        SettingsUi.Slider(list, "BodyFluid.BreastfeedCapacityFactor", ref feedCapF, new FloatRange(0f, 1f), 0.05f,
            "BodyFluid.BreastfeedCapacityFactorDesc", v => "BodyFluid.BreastfeedCapacityFactor".Translate(v.ToString("F2")));
        BodyFluidSettings.breastfeedCapacityFactor = feedCapF;
    }

    private void DrawBreastPoolBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.SubTab.BreastPool", "BodyFluid.SectionDesc_BreastPool");
        GUI.color = Color.gray;
        list.Label("BodyFluid.RjwBreastSizeSectionHint".Translate());
        GUI.color = Color.white;
        list.Gap(2f);
        SettingsUi.Checkbox(list, "BodyFluid.RjwBreastSize", ref BodyFluidSettings.rjwBreastSizeEnabled, "BodyFluid.RjwBreastSizeDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableRjwBreastVisualSync", ref BodyFluidSettings.enableRjwBreastVisualSync, "BodyFluid.EnableRjwBreastVisualSyncDesc",
            enabled: BodyFluidSettings.rjwBreastSizeEnabled);
        SettingsUi.Checkbox(list, "BodyFluid.EnableBreastAsymmetry", ref BodyFluidSettings.enableBreastAsymmetry, "BodyFluid.EnableBreastAsymmetryDesc");
        float storageRatio = BodyFluidSettings.rjwBreastStorageRatio;
        SettingsUi.Slider(list, "BodyFluid.RjwBreastStorageRatio", ref storageRatio,
            new FloatRange(BreastVolumeMath.MinMilkStorageRatio, BreastVolumeMath.MaxMilkStorageRatio), 0.05f,
            "BodyFluid.RjwBreastStorageRatioDescLong", v => "BodyFluid.RjwBreastStorageRatio".Translate(v.ToStringPercent()));
        BodyFluidSettings.rjwBreastStorageRatio = storageRatio;
        DrawBreastFlowSizeModeRadios(list);
        float defaultFlowMultiplierForHumanlike = BodyFluidSettings.defaultFlowMultiplierForHumanlike;
        SettingsUi.Slider(list, "BodyFluid.DefaultFlowMultiplierForHumanlike", ref defaultFlowMultiplierForHumanlike, new FloatRange(0.25f, 2f), 0.05f,
            "BodyFluid.DefaultFlowMultiplierForHumanlikeDescLong", v => "BodyFluid.DefaultFlowMultiplierForHumanlike".Translate(v.ToString("F2")));
        BodyFluidSettings.defaultFlowMultiplierForHumanlike = defaultFlowMultiplierForHumanlike;
        float baseline = BodyFluidSettings.baselineMilkDurationDays;
        SettingsUi.Slider(list, "BodyFluid.BaselineMilkDurationDays", ref baseline, new FloatRange(1f, 15f), 0.5f,
            "BodyFluid.BaselineMilkDurationDaysDesc", v => "BodyFluid.BaselineMilkDurationDays".Translate(v.ToString("F1")));
        BodyFluidSettings.baselineMilkDurationDays = baseline;
        float birth = BodyFluidSettings.birthInducedMilkDurationDays;
        SettingsUi.Slider(list, "BodyFluid.BirthInducedMilkDurationDays", ref birth, new FloatRange(1f, 30f), 0.5f,
            "BodyFluid.BirthInducedMilkDurationDaysDesc", v => "BodyFluid.BirthInducedMilkDurationDays".Translate(v.ToString("F1")));
        BodyFluidSettings.birthInducedMilkDurationDays = birth;
        GUI.color = Color.gray;
        list.Label("BodyFluid.BaselineMilkDurationReference".Translate(
            BodyFluidSettings.baselineMilkDurationDays.ToString("F1"),
            BodyFluidSettings.birthInducedMilkDurationDays.ToString("F1")));
        GUI.color = Color.white;
        list.Gap(2f);
        SettingsUi.Slider(list, "BodyFluid.LactatingEfficiencyMultiplier", ref BodyFluidSettings.lactatingEfficiencyMultiplierPerStack, new FloatRange(0.01f, 5f), 0.01f,
            "BodyFluid.LactatingEfficiencyMultiplierDesc", v => "BodyFluid.LactatingEfficiencyMultiplier".Translate(v.ToString("F2")));
        SettingsUi.Checkbox(list, "BodyFluid.LactatingGain", ref BodyFluidSettings.lactatingGainEnabled, "BodyFluid.LactatingGainDesc");
        float pct = BodyFluidSettings.lactatingGainCapModPercent;
        SettingsUi.Slider(list, "BodyFluid.LactatingGainPercent", ref pct, new FloatRange(0f, 0.20f), 0.01f,
            "BodyFluid.LactatingGainPercentDesc", v => "BodyFluid.LactatingGainPercent".Translate(v.ToStringPercent()),
            enabled: BodyFluidSettings.lactatingGainEnabled);
        BodyFluidSettings.lactatingGainCapModPercent = pct;
        GUI.color = Color.gray;
        list.Label("BodyFluid.BreastPoolParamsHint".Translate());
        GUI.color = Color.white;
    }

    private void DrawOptionalBridgesBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.SectionDesc_OptionalBridges", "BodyFluid.SectionDesc_OptionalBridgesDesc");
        bool privacyInstalled = ModsConfig.IsActive("abscon.privacy.please") || ModsConfig.IsActive("Abscon.Privacy.Please");
        bool menstruationInstalled = ModsConfig.IsActive("rjw.menstruation");
        bool fluidsInstalled = ModsConfig.IsActive("eltoro.rjw.menstruation.fluids");
        bool gonadzInstalled = ModsConfig.IsActive("RJW.GonadzReloaded");
        bool sexperienceInstalled = ModsConfig.IsActive("rjw.sexperience");
        bool quirksInstalled = ModsConfig.IsActive("rjw.quirks");
        bool dbhInstalled = DubsBadHygieneCompat.IsDubsBadHygieneActive();

        DrawBridgeCheckbox(list, "BodyFluid.EnableMilkingPrivacyBridge", ref BodyFluidSettings.enableMilkingPrivacyBridge, "BodyFluid.EnableMilkingPrivacyBridgeDesc", privacyInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableMenstruationFlowBridge", ref BodyFluidSettings.enableMenstruationFlowBridge, "BodyFluid.EnableMenstruationFlowBridgeDesc", menstruationInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableMenstruationMilkBridge", ref BodyFluidSettings.enableMenstruationMilkBridge, "BodyFluid.EnableMenstruationMilkBridgeDesc", menstruationInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableMenstruationFluidsBridge", ref BodyFluidSettings.enableMenstruationFluidsBridge, "BodyFluid.EnableMenstruationFluidsBridgeDesc", fluidsInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableMenstruationWashCumflationDrain", ref BodyFluidSettings.enableMenstruationWashCumflationDrain, "BodyFluid.EnableMenstruationWashCumflationDrainDesc", menstruationInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableDeflateDrainMenstrualCums", ref BodyFluidSettings.enableDeflateDrainMenstrualCums, "BodyFluid.EnableDeflateDrainMenstrualCumsDesc", menstruationInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableGonadzEstrogenFlowBridge", ref BodyFluidSettings.enableGonadzEstrogenFlowBridge, "BodyFluid.EnableGonadzEstrogenFlowBridgeDesc", gonadzInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableSexperienceMilkingXp", ref BodyFluidSettings.enableSexperienceMilkingXp, "BodyFluid.EnableSexperienceMilkingXpDesc", sexperienceInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableQuirksLactationBridge", ref BodyFluidSettings.enableQuirksLactationBridge, "BodyFluid.EnableQuirksLactationBridgeDesc", quirksInstalled);
        DrawBridgeCheckbox(list, "BodyFluid.EnableHotSpringHygieneBonus", ref BodyFluidSettings.enableHotSpringHygieneBonus, "BodyFluid.EnableHotSpringHygieneBonusDesc", dbhInstalled);
    }

    static void DrawBridgeCheckbox(Listing_Standard list, string labelKey, ref bool value, string tipKey, bool modInstalled)
    {
        Rect r = list.GetRect(SettingsUi.Row);
        string tag = (modInstalled ? "BodyFluid.ModStatusInstalled" : "BodyFluid.ModStatusNotInstalled").Translate();
        string fullLabel = labelKey.Translate() + " " + tag;
        Color prevColor = GUI.color;
        if (!modInstalled)
            GUI.color = new Color(0.70f, 0.70f, 0.70f);
        Widgets.CheckboxLabeled(r, fullLabel, ref value, false);
        GUI.color = prevColor;
        if (!string.IsNullOrEmpty(tipKey))
            TooltipHandler.TipRegion(r, tipKey.Translate());
        list.Gap(1f);
    }

    private static void DrawLactationSocialBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.SectionLactationSocial", "BodyFluid.SectionLactationSocialDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableLactationSocial", ref BodyFluidSettings.enableLactationSocial, "BodyFluid.EnableLactationSocialDesc");
        SettingsUi.Checkbox(list, "BodyFluid.AllowEmergencyWetNursing", ref BodyFluidSettings.allowEmergencyWetNursing, "BodyFluid.AllowEmergencyWetNursingDesc",
            enabled: BodyFluidSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "BodyFluid.EnableMilkTheft", ref BodyFluidSettings.enableMilkTheft, "BodyFluid.EnableMilkTheftDesc",
            enabled: BodyFluidSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "BodyFluid.EnablePartnerJealousy", ref BodyFluidSettings.enablePartnerJealousy, "BodyFluid.EnablePartnerJealousyDesc",
            enabled: BodyFluidSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "BodyFluid.EnableCelebrityMilkPremium", ref BodyFluidSettings.enableCelebrityMilkPremium, "BodyFluid.EnableCelebrityMilkPremiumDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableWeatherLactationMods", ref BodyFluidSettings.enableWeatherLactationMods, "BodyFluid.EnableWeatherLactationModsDesc");
        SettingsUi.Checkbox(list, "BodyFluid.EnableWarmMilkDrinkThought", ref BodyFluidSettings.enableWarmMilkDrinkThought, "BodyFluid.EnableWarmMilkDrinkThoughtDesc");
    }

    private void DrawRjwSexBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "BodyFluid.SubTab.RJW", "BodyFluid.SectionDesc_RJW");
        SettingsUi.Checkbox(list, "BodyFluid.RjwLustFromNursing", ref BodyFluidSettings.rjwLustFromNursingEnabled, "BodyFluid.RjwLustFromNursingDesc");
        SettingsUi.Checkbox(list, "BodyFluid.RjwSexNeedLactatingBonus", ref BodyFluidSettings.rjwSexNeedLactatingBonusEnabled, "BodyFluid.RjwSexNeedLactatingBonusDesc");
        SettingsUi.Checkbox(list, "BodyFluid.RjwSexSatisfactionAfterNursing", ref BodyFluidSettings.rjwSexSatisfactionAfterNursingEnabled, "BodyFluid.RjwSexSatisfactionAfterNursingDesc");
        bool fertilitySliderEnabled = !BodyFluidSettings.LactationFertilityUsesVanillaFactor;
        float fert = BodyFluidSettings.rjwLactationFertilityFactor;
        SettingsUi.Slider(list, "BodyFluid.RjwLactationFertility", ref fert, new FloatRange(0f, 1f), 0.05f,
            tipKey: "BodyFluid.RjwLactationFertilityDesc",
            labelFmt: v => "BodyFluid.RjwLactationFertility".Translate(v.ToStringPercent()),
            enabled: fertilitySliderEnabled);
        BodyFluidSettings.rjwLactationFertilityFactor = fert;
        if (!fertilitySliderEnabled)
        {
            GUI.color = Color.gray;
            list.Label("BodyFluid.RjwLactationFertilityRealisticHint".Translate());
            GUI.color = Color.white;
            list.Gap(2f);
        }
        SettingsUi.Checkbox(list, "BodyFluid.RjwLactatingInSexDesc", ref BodyFluidSettings.rjwLactatingInSexDescriptionEnabled, "BodyFluid.RjwLactatingInSexDescDesc");
        SettingsUi.Checkbox(list, "BodyFluid.RjwSexBoostLetdown", ref BodyFluidSettings.rjwSexBoostLetdown, "BodyFluid.RjwSexBoostLetdownDesc",
            enabled: BodyFluidSettings.enableLetdownReflex);
        SettingsUi.Checkbox(list, "BodyFluid.EnableSexStretchMilkRelief", ref BodyFluidSettings.enableSexStretchMilkRelief, "BodyFluid.EnableSexStretchMilkReliefDesc");
        SettingsUi.Checkbox(list, "BodyFluid.RjwSexAddsLactationBoost", ref BodyFluidSettings.rjwSexAddsLactationBoost, "BodyFluid.RjwSexAddsLactationBoostDesc");
        if (BodyFluidSettings.rjwSexAddsLactationBoost)
        {
            Rect rDeltaS = list.GetRect(SettingsUi.Row);
            Widgets.Label(rDeltaS.LeftHalf(), "BodyFluid.RjwSexLactationBoostDeltaS".Translate(BodyFluidSettings.rjwSexLactationBoostDeltaS.ToString("F2")));
            SettingsUi.Slider(rDeltaS.RightHalf(), ref BodyFluidSettings.rjwSexLactationBoostDeltaS, new FloatRange(0.05f, 0.5f), 0.05f, middleAlignment: true);
            list.Gap(2f);
        }
    }

    /// <summary>关闭设置窗时：空溢奶污物 defName 回退 Filth_Vomit。未打开健康页则 buffer 仍为 null，勿覆盖已有配置。</summary>
    internal void CommitBuffers()
    {
        if (overflowFilthBuffer == null) return;
        string trimmed = overflowFilthBuffer.Trim();
        if (string.IsNullOrEmpty(trimmed))
            BodyFluidSettings.overflowFilthDefName = "Filth_Vomit";
        else if (DefDatabase<ThingDef>.GetNamedSilentFail(trimmed) != null)
            BodyFluidSettings.overflowFilthDefName = trimmed;
        overflowFilthBuffer = BodyFluidSettings.overflowFilthDefName;
    }
}
