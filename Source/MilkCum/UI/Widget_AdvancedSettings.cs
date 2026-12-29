using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Data;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;
using MilkCum.Compat;

namespace MilkCum.UI;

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
            SettingsUi.Checkbox(list, "MilkCum.EnableCumMilkPhysiologyLoop", ref MilkCumSettings.enableCumMilkPhysiologyLoop, "MilkCum.EnableCumMilkPhysiologyLoopDesc");
            list.NewColumn();
            DrawLactationSocialBlock(list);
        });
    }

    public void DrawLatexAndGearPage(Rect inRect)
    {
        DrawDualColumnScroll(inRect, ref _scrollLatex, ref _heightLatex, list =>
        {
            SettingsUi.SectionHeader(list, "MilkCum.SectionLatexAndGear", "MilkCum.SectionLatexAndGearDesc");
            bool wetClothes = MilkCumSettings.apparelOverflowMode == MilkCumSettings.ApparelOverflowMode.WetClothes;
            SettingsUi.Checkbox(list, "MilkCum.ApparelOverflowWetClothes", ref wetClothes, "MilkCum.ApparelOverflowWetClothesDesc");
            MilkCumSettings.apparelOverflowMode = wetClothes
                ? MilkCumSettings.ApparelOverflowMode.WetClothes
                : MilkCumSettings.ApparelOverflowMode.ArmorClog;
            SettingsUi.Checkbox(list, "MilkCum.EnableSlaveMilkingSuppression", ref MilkCumSettings.enableSlaveMilkingSuppression, "MilkCum.EnableSlaveMilkingSuppressionDesc");
            list.NewColumn();
            if (BuiltInPipeSystemToggle.IsPipeSystemLoaded)
            {
                bool prevPipe = MilkCumSettings.enableBuiltInPipeSystem;
                SettingsUi.Checkbox(list, "MilkCum.EnableBuiltInPipeSystem", ref MilkCumSettings.enableBuiltInPipeSystem, "MilkCum.EnableBuiltInPipeSystemDesc");
                if (prevPipe != MilkCumSettings.enableBuiltInPipeSystem)
                    BuiltInPipeSystemToggle.ApplyVisibility();
            }
        });
    }

    public void DrawBondPage(Rect inRect)
    {
        DrawDualColumnScroll(inRect, ref _scrollBond, ref _heightBond, list =>
        {
            SettingsUi.SectionHeader(list, "MilkCum.SectionBondAndKinship", "MilkCum.SectionBondAndKinshipDesc");
            SettingsUi.Checkbox(list, "MilkCum.Settings.EnableBioTaiji", ref MilkCumSettings.enableBioTaijiResonance, "MilkCum.Settings.EnableBioTaijiDesc");
            SettingsUi.Checkbox(list, "MilkCum.SiblingPartnerNaturalLactation", ref MilkCumSettings.siblingPartnerNaturalLactationEnabled, "MilkCum.SiblingPartnerNaturalLactationDesc");
            SettingsUi.Checkbox(list, "MilkCum.ForceChineseKinshipLabels", ref MilkCumSettings.forceChineseKinshipLabels, "MilkCum.ForceChineseKinshipLabelsDesc");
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
                SettingsUi.SectionHeader(list, "MilkCum.SubTab.RJW", "MilkCum.SectionDesc_RJW");
                GUI.color = Color.gray;
                list.Label("MilkCum.RjwNotActive".Translate());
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
        SettingsUi.SectionHeader(list, "MilkCum.DevModeLactationPanel");
        if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
        {
            list.Label("MilkCum.DevModeNoGame".Translate());
            return;
        }
        Pawn sel = Find.Selector.SingleSelectedThing as Pawn;
        if (sel == null)
        {
            list.Label("MilkCum.DevModeNoPawnSelected".Translate());
            return;
        }
        var hediff = sel.LactatingHediffWithComps();
        var comp = hediff?.comps?.OfType<HediffComp_MilkCumLactating>().FirstOrDefault();
        if (comp == null)
        {
            list.Label("MilkCum.DevModeNotLactating".Translate(sel.LabelShort));
            return;
        }
        string debug = comp.CompDebugString();
        float h = Text.CalcHeight(debug, list.ColumnWidth);
        Widgets.Label(list.GetRect(Mathf.Min(h, 220f)), debug);
    }

    private static void DrawPresetsBlock(Listing_Standard list)
    {
        // 三选一单选（不是复选）：点选立即套用，并显示当前选中
        SettingsUi.SectionHeader(list, "MilkCum.SectionPresets", "MilkCum.PresetsHint");
        var cur = MilkCumSettings.selectedPlaystylePreset;
        DrawPlaystyleRadio(list, MilkCumSettings.PlaystylePreset.Simple, cur,
            "MilkCum.PresetSimple", "MilkCum.PresetSimpleDesc", () => MilkCumSettings.ApplyPresetSimple());
        DrawPlaystyleRadio(list, MilkCumSettings.PlaystylePreset.Realistic, cur,
            "MilkCum.PresetRealistic", "MilkCum.PresetRealisticDesc", () => MilkCumSettings.ApplyPresetRealistic());
        DrawPlaystyleRadio(list, MilkCumSettings.PlaystylePreset.Ranch, cur,
            "MilkCum.PresetRanch", "MilkCum.PresetRanchDesc", MilkCumSettings.ApplyPresetRanch);
        if (cur == MilkCumSettings.PlaystylePreset.None)
        {
            GUI.color = Color.gray;
            list.Label("MilkCum.PresetCustomHint".Translate());
            GUI.color = Color.white;
        }
        list.Gap(4f);
    }

    static void DrawPlaystyleRadio(Listing_Standard list, MilkCumSettings.PlaystylePreset option,
        MilkCumSettings.PlaystylePreset current, string labelKey, string tipKey, Action apply)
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
        list.Label("MilkCum.BreastFlowSizeModeHeader".Translate());
        GUI.color = Color.white;
        list.Gap(2f);
        DrawBreastFlowSizeModeRadio(list, BreastFlowSizeMode.SoftSqrt,
            "MilkCum.BreastFlowSizeMode_SoftSqrt", "MilkCum.BreastFlowSizeMode_SoftSqrtDesc");
        DrawBreastFlowSizeModeRadio(list, BreastFlowSizeMode.FullFluidMultiplier,
            "MilkCum.BreastFlowSizeMode_FullFluidMultiplier", "MilkCum.BreastFlowSizeMode_FullFluidMultiplierDesc");
        list.Gap(2f);
    }

    static void DrawBreastFlowSizeModeRadio(Listing_Standard list, BreastFlowSizeMode option, string labelKey, string tipKey)
    {
        Rect r = list.GetRect(SettingsUi.Row);
        bool on = MilkCumSettings.breastFlowSizeMode == option;
        bool clicked = Widgets.RadioButtonLabeled(r, labelKey.Translate(), on);
        TooltipHandler.TipRegion(r, tipKey.Translate());
        if (clicked && !on)
            MilkCumSettings.breastFlowSizeMode = option;
        list.Gap(1f);
    }

    private static void DrawIdentityMenuBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SubTab.IdentityAndMenu", "MilkCum.SectionDesc_IdentityAndMenu");
        GUI.color = Color.gray;
        list.Label("MilkCum.ProducerRestrictionsHint".Translate());
        list.Gap(2f);
        list.Label("MilkCum.DrugRoleHint".Translate());
        GUI.color = Color.white;
        list.Gap(4f);
        DrawMenuToggle(list, Lang.Mechanoid, ref MilkCumSettings.showMechOptions);
        DrawMenuToggle(list, Lang.Colonist, ref MilkCumSettings.showColonistOptions);
        DrawMenuToggle(list, Lang.Slave, ref MilkCumSettings.showSlaveOptions);
        DrawMenuToggle(list, Lang.Prisoner, ref MilkCumSettings.showPrisonerOptions);
        DrawMenuToggle(list, Lang.Animal, ref MilkCumSettings.showAnimalOptions);
        DrawMenuToggle(list, Lang.Misc, ref MilkCumSettings.showMiscOptions);
        SettingsUi.Slider(list, "MilkCum.AdultMinYears", ref MilkCumSettings.adultMinYears,
            new FloatRange(MilkCumSettings.AdultMinYearsFloor, MilkCumSettings.AdultMinYearsCeil), 1f,
            "MilkCum.AdultMinYearsDesc",
            v => "MilkCum.AdultMinYears".Translate(Mathf.RoundToInt(v)));
        MilkCumSettings.adultMinYears = MilkCumSettings.HumanlikeAdultMinYears;
    }

    static string fluidRecipeBlacklistBuffer;

    private static void DrawFluidRecipeBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.FluidRecipes", "MilkCum.FluidRecipesDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableFluidRecipes", ref MilkCumSettings.enableFluidRecipes, "MilkCum.EnableFluidRecipesDesc");
        SettingsUi.Checkbox(list, "MilkCum.FluidRecipeDefaultHumanMilk", ref MilkCumSettings.fluidRecipeDefaultHumanMilk, "MilkCum.FluidRecipeDefaultHumanMilkDesc",
            enabled: MilkCumSettings.enableFluidRecipes);
        SettingsUi.Checkbox(list, "MilkCum.FluidRecipeDefaultCum", ref MilkCumSettings.fluidRecipeDefaultCum, "MilkCum.FluidRecipeDefaultCumDesc",
            enabled: MilkCumSettings.enableFluidRecipes);
        SettingsUi.Checkbox(list, "MilkCum.FluidRecipeDefaultGirlCum", ref MilkCumSettings.fluidRecipeDefaultGirlCum, "MilkCum.FluidRecipeDefaultGirlCumDesc",
            enabled: MilkCumSettings.enableFluidRecipes);
        fluidRecipeBlacklistBuffer ??= string.Join(", ", MilkCumSettings.fluidRecipeBlacklist ?? new List<string>());
        Rect blacklistLabel = list.GetRect(Text.LineHeight);
        Widgets.Label(blacklistLabel, "MilkCum.FluidRecipeBlacklist".Translate());
        TooltipHandler.TipRegion(blacklistLabel, "MilkCum.FluidRecipeBlacklistDesc".Translate());
        bool prevBlacklistFocus = GUI.GetNameOfFocusedControl() == "MilkCum_FluidRecipeBlacklist";
        GUI.SetNextControlName("MilkCum_FluidRecipeBlacklist");
        string edited = list.TextEntry(fluidRecipeBlacklistBuffer);
        bool curBlacklistFocus = GUI.GetNameOfFocusedControl() == "MilkCum_FluidRecipeBlacklist";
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
        MilkCumSettings.fluidRecipeBlacklist = next;
        if (normalizeBuffer)
            fluidRecipeBlacklistBuffer = string.Join(", ", next);
        FluidRecipeExtender.ApplyDefaultFilters();
    }

    private static void DrawMenuToggle(Listing_Standard list, string who, ref bool value)
    {
        string label = "MilkCum.MenuProlactinShow".Translate(who);
        Rect r = list.GetRect(SettingsUi.Row);
        Widgets.CheckboxLabeled(r, label, ref value, false);
        list.Gap(1f);
    }

    private void DrawMastitisBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SubTab.Mastitis", "MilkCum.SectionDesc_Mastitis");
        bool allowMastitis = MilkCumSettings.allowMastitis;
        SettingsUi.Checkbox(list, "MilkCum.AllowMastitis", ref allowMastitis, "MilkCum.AllowMastitisDesc");
        MilkCumSettings.allowMastitis = allowMastitis;
        SettingsUi.Checkbox(list, "MilkCum.AllowAnimalMastitis", ref MilkCumSettings.allowAnimalMastitis, "MilkCum.AllowAnimalMastitisDesc",
            enabled: MilkCumSettings.allowMastitis);
        float mastitisBaseMtbDays = MilkCumSettings.mastitisBaseMtbDays;
        // 上限需盖住轻松预设 ≥45；旧 10 会在打开本页时把预设写回钳死。
        SettingsUi.Slider(list, "MilkCum.MastitisBaseMtbDays", ref mastitisBaseMtbDays, new FloatRange(0.2f, 60f), 0.1f,
            labelFmt: v => "MilkCum.MastitisBaseMtbDays".Translate(v.ToString("F1")));
        MilkCumSettings.mastitisBaseMtbDays = mastitisBaseMtbDays;
        float overFullnessRiskMultiplier = MilkCumSettings.overFullnessRiskMultiplier;
        SettingsUi.Slider(list, "MilkCum.OverFullnessRiskMultiplier", ref overFullnessRiskMultiplier, new FloatRange(0.5f, 5f), 0.1f,
            labelFmt: v => "MilkCum.OverFullnessRiskMultiplier".Translate(v.ToString("F1")));
        MilkCumSettings.overFullnessRiskMultiplier = overFullnessRiskMultiplier;
        float hygieneRiskMultiplier = MilkCumSettings.hygieneRiskMultiplier;
        SettingsUi.Slider(list, "MilkCum.HygieneRiskMultiplier", ref hygieneRiskMultiplier, new FloatRange(0.5f, 3f), 0.1f,
            labelFmt: v => "MilkCum.HygieneRiskMultiplier".Translate(v.ToString("F1")));
        MilkCumSettings.hygieneRiskMultiplier = hygieneRiskMultiplier;
        float mastitisMtbDaysMultiplierHumanlike = MilkCumSettings.mastitisMtbDaysMultiplierHumanlike;
        SettingsUi.Slider(list, "MilkCum.MastitisMtbDaysMultiplierHumanlike", ref mastitisMtbDaysMultiplierHumanlike, new FloatRange(0.1f, 3f), 0.05f,
            "MilkCum.MastitisMtbDaysMultiplierHumanlikeDesc", v => "MilkCum.MastitisMtbDaysMultiplierHumanlike".Translate(v.ToString("F2")));
        MilkCumSettings.mastitisMtbDaysMultiplierHumanlike = mastitisMtbDaysMultiplierHumanlike;
        float mastitisMtbDaysMultiplierAnimal = MilkCumSettings.mastitisMtbDaysMultiplierAnimal;
        SettingsUi.Slider(list, "MilkCum.MastitisMtbDaysMultiplierAnimal", ref mastitisMtbDaysMultiplierAnimal, new FloatRange(0.1f, 3f), 0.05f,
            "MilkCum.MastitisMtbDaysMultiplierAnimalDesc", v => "MilkCum.MastitisMtbDaysMultiplierAnimal".Translate(v.ToString("F2")),
            enabled: MilkCumSettings.allowMastitis && MilkCumSettings.allowAnimalMastitis);
        MilkCumSettings.mastitisMtbDaysMultiplierAnimal = mastitisMtbDaysMultiplierAnimal;
    }

    private static void DrawModulesBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SectionModules", "MilkCum.SectionModulesDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnablePressureFactor", ref MilkCumSettings.enablePressureFactor, "MilkCum.EnablePressureFactorDesc");
        if (MilkCumSettings.enablePressureFactor)
        {
            float pc = MilkCumSettings.pressureFactorPc;
            SettingsUi.Slider(list, "MilkCum.PressureFactorPc", ref pc, new FloatRange(0.3f, 1f), 0.01f,
                "MilkCum.PressureFactorPcDesc", v => "MilkCum.PressureFactorPc".Translate(v.ToString("F2")));
            MilkCumSettings.pressureFactorPc = pc;
            float pb = MilkCumSettings.pressureFactorB;
            SettingsUi.Slider(list, "MilkCum.PressureFactorB", ref pb, new FloatRange(1f, 12f), 0.5f,
                "MilkCum.PressureFactorBDesc", v => "MilkCum.PressureFactorB".Translate(v.ToString("F1")));
            MilkCumSettings.pressureFactorB = pb;
            float pmin = MilkCumSettings.pressureFactorMin;
            SettingsUi.Slider(list, "MilkCum.PressureFactorMin", ref pmin, new FloatRange(0f, 0.2f), 0.01f,
                "MilkCum.PressureFactorMinDesc", v => "MilkCum.PressureFactorMin".Translate(v.ToString("F2")));
            MilkCumSettings.pressureFactorMin = pmin;
        }
        SettingsUi.Checkbox(list, "MilkCum.EnableLetdownReflex", ref MilkCumSettings.enableLetdownReflex, "MilkCum.EnableLetdownReflexDesc");
        if (MilkCumSettings.enableLetdownReflex)
        {
            float decay = MilkCumSettings.letdownReflexDecayLambda;
            SettingsUi.Slider(list, "MilkCum.LetdownReflexDecayLambda", ref decay, new FloatRange(0.005f, 0.1f), 0.005f,
                "MilkCum.LetdownReflexDecayLambdaDesc", v => "MilkCum.LetdownReflexDecayLambda".Translate(v.ToString("F3")));
            MilkCumSettings.letdownReflexDecayLambda = decay;
            float dR = MilkCumSettings.letdownReflexStimulusDeltaR;
            SettingsUi.Slider(list, "MilkCum.LetdownReflexStimulusDeltaR", ref dR, new FloatRange(0.1f, 1f), 0.05f,
                "MilkCum.LetdownReflexStimulusDeltaRDesc", v => "MilkCum.LetdownReflexStimulusDeltaR".Translate(v.ToString("F2")));
            MilkCumSettings.letdownReflexStimulusDeltaR = dR;
            float rMin = MilkCumSettings.letdownReflexMin;
            SettingsUi.Slider(list, "MilkCum.LetdownReflexMin", ref rMin, new FloatRange(0f, 0.5f), 0.05f,
                "MilkCum.LetdownReflexMinDesc", v => "MilkCum.LetdownReflexMin".Translate(v.ToString("F2")));
            MilkCumSettings.letdownReflexMin = rMin;
            float boost = MilkCumSettings.letdownReflexBoostMultiplier;
            SettingsUi.Slider(list, "MilkCum.LetdownReflexBoostMultiplier", ref boost, new FloatRange(1f, 3f), 0.1f,
                "MilkCum.LetdownReflexBoostMultiplierDesc", v => "MilkCum.LetdownReflexBoostMultiplier".Translate(v.ToString("F1")));
            MilkCumSettings.letdownReflexBoostMultiplier = boost;
        }
        SettingsUi.Checkbox(list, "MilkCum.EnableInflammationModel", ref MilkCumSettings.enableInflammationModel, "MilkCum.EnableInflammationModelDesc");
        if (MilkCumSettings.enableInflammationModel)
        {
            float a = MilkCumSettings.inflammationAlpha;
            SettingsUi.Slider(list, "MilkCum.InflammationAlpha", ref a, new FloatRange(0f, 0.5f), 0.01f,
                "MilkCum.InflammationAlphaDesc", v => "MilkCum.InflammationAlpha".Translate(v.ToString("F2")));
            MilkCumSettings.inflammationAlpha = a;
            float b = MilkCumSettings.inflammationBeta;
            SettingsUi.Slider(list, "MilkCum.InflammationBeta", ref b, new FloatRange(0f, 0.5f), 0.01f,
                "MilkCum.InflammationBetaDesc", v => "MilkCum.InflammationBeta".Translate(v.ToString("F2")));
            MilkCumSettings.inflammationBeta = b;
            float g = MilkCumSettings.inflammationGamma;
            SettingsUi.Slider(list, "MilkCum.InflammationGamma", ref g, new FloatRange(0f, 0.5f), 0.01f,
                "MilkCum.InflammationGammaDesc", v => "MilkCum.InflammationGamma".Translate(v.ToString("F2")));
            MilkCumSettings.inflammationGamma = g;
            float rho = MilkCumSettings.inflammationRho;
            SettingsUi.Slider(list, "MilkCum.InflammationRho", ref rho, new FloatRange(0.01f, 0.2f), 0.01f,
                "MilkCum.InflammationRhoDesc", v => "MilkCum.InflammationRho".Translate(v.ToString("F2")));
            MilkCumSettings.inflammationRho = rho;
            float crit = MilkCumSettings.inflammationCrit;
            SettingsUi.Slider(list, "MilkCum.InflammationCrit", ref crit, new FloatRange(0.2f, 3f), 0.1f,
                "MilkCum.InflammationCritDesc", v => "MilkCum.InflammationCrit".Translate(v.ToString("F1")));
            MilkCumSettings.inflammationCrit = crit;
            float eta = MilkCumSettings.lactationDecayInflammationEta;
            SettingsUi.Slider(list, "MilkCum.LactationDecayInflammationEta", ref eta, new FloatRange(0f, 0.5f), 0.01f,
                "MilkCum.LactationDecayInflammationEtaDesc", v => "MilkCum.LactationDecayInflammationEta".Translate(v.ToString("F2")));
            MilkCumSettings.lactationDecayInflammationEta = eta;
        }
        SettingsUi.Checkbox(list, "MilkCum.EnableTissueAdaptation", ref MilkCumSettings.enableTissueAdaptation, "MilkCum.EnableTissueAdaptationDesc");
        if (MilkCumSettings.enableTissueAdaptation)
        {
            float th = MilkCumSettings.adaptationTheta;
            SettingsUi.Slider(list, "MilkCum.AdaptationTheta", ref th, new FloatRange(0.0005f, 0.01f), 0.0005f,
                "MilkCum.AdaptationThetaDesc", v => "MilkCum.AdaptationTheta".Translate(v.ToString("F4")));
            MilkCumSettings.adaptationTheta = th;
            float om = MilkCumSettings.adaptationOmega;
            SettingsUi.Slider(list, "MilkCum.AdaptationOmega", ref om, new FloatRange(0.0002f, 0.005f), 0.0002f,
                "MilkCum.AdaptationOmegaDesc", v => "MilkCum.AdaptationOmega".Translate(v.ToString("F4")));
            MilkCumSettings.adaptationOmega = om;
            float capR = MilkCumSettings.adaptationCapMaxRatio;
            SettingsUi.Slider(list, "MilkCum.AdaptationCapMaxRatio", ref capR, new FloatRange(0.05f, 0.5f), 0.05f,
                "MilkCum.AdaptationCapMaxRatioDesc", v => "MilkCum.AdaptationCapMaxRatio".Translate(v.ToStringPercent()));
            MilkCumSettings.adaptationCapMaxRatio = capR;
        }
        SettingsUi.Checkbox(list, "MilkCum.EnableMilkQuality", ref MilkCumSettings.enableMilkQuality, "MilkCum.EnableMilkQualityDesc");
        if (MilkCumSettings.enableMilkQuality)
        {
            float w = MilkCumSettings.milkQualityInflammationWeight;
            SettingsUi.Slider(list, "MilkCum.MilkQualityInflammationWeight", ref w, new FloatRange(0f, 2f), 0.05f,
                "MilkCum.MilkQualityInflammationWeightDesc", v => "MilkCum.MilkQualityInflammationWeight".Translate(v.ToString("F2")));
            MilkCumSettings.milkQualityInflammationWeight = w;
            float prot = MilkCumSettings.milkQualityProtectionFactor;
            SettingsUi.Slider(list, "MilkCum.MilkQualityProtectionFactor", ref prot, new FloatRange(0f, 1f), 0.05f,
                "MilkCum.MilkQualityProtectionFactorDesc", v => "MilkCum.MilkQualityProtectionFactor".Translate(v.ToString("F2")));
            MilkCumSettings.milkQualityProtectionFactor = prot;
        }
        SettingsUi.Checkbox(list, "MilkCum.EnableToleranceDynamic", ref MilkCumSettings.enableToleranceDynamic, "MilkCum.EnableToleranceDynamicDesc");
        if (MilkCumSettings.enableToleranceDynamic)
        {
            float mu = MilkCumSettings.toleranceDynamicMu;
            SettingsUi.Slider(list, "MilkCum.ToleranceDynamicMu", ref mu, new FloatRange(0.005f, 0.1f), 0.005f,
                "MilkCum.ToleranceDynamicMuDesc", v => "MilkCum.ToleranceDynamicMu".Translate(v.ToString("F3")));
            MilkCumSettings.toleranceDynamicMu = mu;
            float nu = MilkCumSettings.toleranceDynamicNu;
            SettingsUi.Slider(list, "MilkCum.ToleranceDynamicNu", ref nu, new FloatRange(0.005f, 0.1f), 0.005f,
                "MilkCum.ToleranceDynamicNuDesc", v => "MilkCum.ToleranceDynamicNu".Translate(v.ToString("F3")));
            MilkCumSettings.toleranceDynamicNu = nu;
        }
    }

    private void DrawDbhBlock(Listing_Standard list)
    {
        if (!DubsBadHygieneCompat.IsDubsBadHygieneActive()) return;
        SettingsUi.SectionHeader(list, "MilkCum.SubTab.DBH", "MilkCum.SectionDesc_DBH");
        GUI.color = Color.gray;
        list.Label("MilkCum.DbhActiveSource".Translate(DubsBadHygieneCompat.GetDataSourceStatusLabel()));
        GUI.color = Color.white;
        list.Gap(2f);
        if (!DubsBadHygieneCompat.HasHygieneNeedDef)
        {
            GUI.color = new Color(1f, 0.85f, 0.4f);
            list.Label("MilkCum.DbhNeedMissingHint".Translate());
            GUI.color = Color.white;
            list.Gap(2f);
        }
        SettingsUi.Checkbox(list, "MilkCum.UseDubsBadHygieneForMastitis", ref MilkCumSettings.useDubsBadHygieneForMastitis, "MilkCum.UseDubsBadHygieneForMastitisDesc");
        GUI.color = Color.gray;
        list.Label("MilkCum.DbhMtbHygieneThresholdHint".Translate());
        GUI.color = Color.white;
        SettingsUi.Checkbox(list, "MilkCum.EnableDbhThirstBladder", ref MilkCumSettings.enableDbhThirstBladder, "MilkCum.EnableDbhThirstBladderDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableDbhHotSpringDeep", ref MilkCumSettings.enableDbhHotSpringDeep, "MilkCum.EnableDbhHotSpringDeepDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableDbhHygieneFeedback", ref MilkCumSettings.enableDbhHygieneFeedback, "MilkCum.EnableDbhHygieneFeedbackDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableDbhSewagePush", ref MilkCumSettings.enableDbhSewagePush, "MilkCum.EnableDbhSewagePushDesc");
    }

    private void DrawToleranceOverflowBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SubTab.ToleranceOverflow", "MilkCum.SectionDesc_ToleranceOverflow");
        bool allowToleranceAffectMilk = MilkCumSettings.allowToleranceAffectMilk;
        SettingsUi.Checkbox(list, "MilkCum.AllowToleranceAffectMilk", ref allowToleranceAffectMilk, "MilkCum.AllowToleranceAffectMilkDesc");
        MilkCumSettings.allowToleranceAffectMilk = allowToleranceAffectMilk;
        float toleranceFlowImpactExponent = MilkCumSettings.toleranceFlowImpactExponent;
        SettingsUi.Slider(list, "MilkCum.ToleranceFlowImpactExponent", ref toleranceFlowImpactExponent, new FloatRange(0.1f, 3f), 0.1f,
            labelFmt: v => "MilkCum.ToleranceFlowImpactExponent".Translate(v.ToString("F1")),
            enabled: MilkCumSettings.allowToleranceAffectMilk);
        MilkCumSettings.toleranceFlowImpactExponent = toleranceFlowImpactExponent;

        list.Gap(4f);
        list.Label("MilkCum.OverflowFilthSection".Translate());
        overflowFilthBuffer ??= MilkCumSettings.overflowFilthDefName ?? "Filth_Vomit";
        Rect rFilth = list.GetRect(SettingsUi.Row);
        Widgets.Label(rFilth.LeftHalf(), "MilkCum.OverflowFilthDefName".Translate());
        string previousFilth = overflowFilthBuffer;
        overflowFilthBuffer = Widgets.TextField(rFilth.RightHalf(), overflowFilthBuffer, 64);
        string trimmedFilth = overflowFilthBuffer?.Trim() ?? "";
        bool filthValid = string.IsNullOrEmpty(trimmedFilth) || DefDatabase<ThingDef>.GetNamedSilentFail(trimmedFilth) != null;
        if (overflowFilthBuffer != previousFilth && !string.IsNullOrEmpty(trimmedFilth) && filthValid)
            MilkCumSettings.overflowFilthDefName = trimmedFilth;
        if (!filthValid)
        {
            GUI.color = Color.red;
            list.Label("MilkCum.OverflowFilthInvalid".Translate());
            GUI.color = Color.white;
        }
        list.Gap(2f);
        GUI.color = Color.gray;
        list.Label("MilkCum.BreastPoolParamsInToleranceHint".Translate());
        GUI.color = Color.white;
        bool aiPreferHighFullnessTargets = MilkCumSettings.aiPreferHighFullnessTargets;
        SettingsUi.Checkbox(list, "MilkCum.AiPreferHighFullnessTargets", ref aiPreferHighFullnessTargets, "MilkCum.AiPreferHighFullnessTargetsDesc");
        MilkCumSettings.aiPreferHighFullnessTargets = aiPreferHighFullnessTargets;
        SettingsUi.Checkbox(list, "MilkCum.EnableFullPoolLetter", ref MilkCumSettings.enableFullPoolLetter, "MilkCum.EnableFullPoolLetterDesc");
        float workBase = MilkCumSettings.milkingWorkTotalBase;
        SettingsUi.Slider(list, "MilkCum.MilkingWorkTotalBase", ref workBase, new FloatRange(100f, 1200f), 25f,
            "MilkCum.MilkingWorkTotalBaseDesc", v => "MilkCum.MilkingWorkTotalBase".Translate(v.ToString("F0")));
        MilkCumSettings.milkingWorkTotalBase = workBase;
        float milkCapF = MilkCumSettings.milkingCapacityFactor;
        SettingsUi.Slider(list, "MilkCum.MilkingCapacityFactor", ref milkCapF, new FloatRange(0f, 1f), 0.05f,
            "MilkCum.MilkingCapacityFactorDesc", v => "MilkCum.MilkingCapacityFactor".Translate(v.ToString("F2")));
        MilkCumSettings.milkingCapacityFactor = milkCapF;
        float feedCapF = MilkCumSettings.breastfeedCapacityFactor;
        SettingsUi.Slider(list, "MilkCum.BreastfeedCapacityFactor", ref feedCapF, new FloatRange(0f, 1f), 0.05f,
            "MilkCum.BreastfeedCapacityFactorDesc", v => "MilkCum.BreastfeedCapacityFactor".Translate(v.ToString("F2")));
        MilkCumSettings.breastfeedCapacityFactor = feedCapF;
    }

    private void DrawBreastPoolBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SubTab.BreastPool", "MilkCum.SectionDesc_BreastPool");
        GUI.color = Color.gray;
        list.Label("MilkCum.RjwBreastSizeSectionHint".Translate());
        GUI.color = Color.white;
        list.Gap(2f);
        SettingsUi.Checkbox(list, "MilkCum.RjwBreastSize", ref MilkCumSettings.rjwBreastSizeEnabled, "MilkCum.RjwBreastSizeDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableRjwBreastVisualSync", ref MilkCumSettings.enableRjwBreastVisualSync, "MilkCum.EnableRjwBreastVisualSyncDesc",
            enabled: MilkCumSettings.rjwBreastSizeEnabled);
        SettingsUi.Checkbox(list, "MilkCum.EnableBreastAsymmetry", ref MilkCumSettings.enableBreastAsymmetry, "MilkCum.EnableBreastAsymmetryDesc");
        float storageRatio = MilkCumSettings.rjwBreastStorageRatio;
        SettingsUi.Slider(list, "MilkCum.RjwBreastStorageRatio", ref storageRatio,
            new FloatRange(BreastVolumeMath.MinMilkStorageRatio, BreastVolumeMath.MaxMilkStorageRatio), 0.05f,
            "MilkCum.RjwBreastStorageRatioDescLong", v => "MilkCum.RjwBreastStorageRatio".Translate(v.ToStringPercent()));
        MilkCumSettings.rjwBreastStorageRatio = storageRatio;
        DrawBreastFlowSizeModeRadios(list);
        float defaultFlowMultiplierForHumanlike = MilkCumSettings.defaultFlowMultiplierForHumanlike;
        SettingsUi.Slider(list, "MilkCum.DefaultFlowMultiplierForHumanlike", ref defaultFlowMultiplierForHumanlike, new FloatRange(0.25f, 2f), 0.05f,
            "MilkCum.DefaultFlowMultiplierForHumanlikeDescLong", v => "MilkCum.DefaultFlowMultiplierForHumanlike".Translate(v.ToString("F2")));
        MilkCumSettings.defaultFlowMultiplierForHumanlike = defaultFlowMultiplierForHumanlike;
        float baseline = MilkCumSettings.baselineMilkDurationDays;
        SettingsUi.Slider(list, "MilkCum.BaselineMilkDurationDays", ref baseline, new FloatRange(1f, 15f), 0.5f,
            "MilkCum.BaselineMilkDurationDaysDesc", v => "MilkCum.BaselineMilkDurationDays".Translate(v.ToString("F0")));
        MilkCumSettings.baselineMilkDurationDays = baseline;
        float birth = MilkCumSettings.birthInducedMilkDurationDays;
        SettingsUi.Slider(list, "MilkCum.BirthInducedMilkDurationDays", ref birth, new FloatRange(1f, 30f), 0.5f,
            "MilkCum.BirthInducedMilkDurationDaysDesc", v => "MilkCum.BirthInducedMilkDurationDays".Translate(v.ToString("F0")));
        MilkCumSettings.birthInducedMilkDurationDays = birth;
        GUI.color = Color.gray;
        list.Label("MilkCum.BaselineMilkDurationReference".Translate(
            MilkCumSettings.baselineMilkDurationDays.ToString("F0"),
            MilkCumSettings.birthInducedMilkDurationDays.ToString("F0")));
        GUI.color = Color.white;
        list.Gap(2f);
        SettingsUi.Slider(list, "MilkCum.LactatingEfficiencyMultiplier", ref MilkCumSettings.lactatingEfficiencyMultiplierPerStack, new FloatRange(0.01f, 5f), 0.01f,
            "MilkCum.LactatingEfficiencyMultiplierDesc", v => "MilkCum.LactatingEfficiencyMultiplier".Translate(v.ToString("F2")));
        SettingsUi.Checkbox(list, "MilkCum.LactatingGain", ref MilkCumSettings.lactatingGainEnabled, "MilkCum.LactatingGainDesc");
        float pct = MilkCumSettings.lactatingGainCapModPercent;
        SettingsUi.Slider(list, "MilkCum.LactatingGainPercent", ref pct, new FloatRange(0f, 0.20f), 0.01f,
            labelFmt: v => "MilkCum.LactatingGainPercent".Translate(v.ToStringPercent()),
            enabled: MilkCumSettings.lactatingGainEnabled);
        MilkCumSettings.lactatingGainCapModPercent = pct;
        GUI.color = Color.gray;
        list.Label("MilkCum.BreastPoolParamsHint".Translate());
        GUI.color = Color.white;
    }

    private void DrawOptionalBridgesBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SectionDesc_OptionalBridges", "MilkCum.SectionDesc_OptionalBridgesDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableMilkingPrivacyBridge", ref MilkCumSettings.enableMilkingPrivacyBridge, "MilkCum.EnableMilkingPrivacyBridgeDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableMenstruationFlowBridge", ref MilkCumSettings.enableMenstruationFlowBridge, "MilkCum.EnableMenstruationFlowBridgeDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableMenstruationMilkBridge", ref MilkCumSettings.enableMenstruationMilkBridge, "MilkCum.EnableMenstruationMilkBridgeDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableMenstruationFluidsBridge", ref MilkCumSettings.enableMenstruationFluidsBridge, "MilkCum.EnableMenstruationFluidsBridgeDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableMenstruationWashCumflationDrain", ref MilkCumSettings.enableMenstruationWashCumflationDrain, "MilkCum.EnableMenstruationWashCumflationDrainDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableDeflateDrainMenstrualCums", ref MilkCumSettings.enableDeflateDrainMenstrualCums, "MilkCum.EnableDeflateDrainMenstrualCumsDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableGonadzEstrogenFlowBridge", ref MilkCumSettings.enableGonadzEstrogenFlowBridge, "MilkCum.EnableGonadzEstrogenFlowBridgeDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableSexperienceMilkingXp", ref MilkCumSettings.enableSexperienceMilkingXp, "MilkCum.EnableSexperienceMilkingXpDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableQuirksLactationBridge", ref MilkCumSettings.enableQuirksLactationBridge, "MilkCum.EnableQuirksLactationBridgeDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableHotSpringHygieneBonus", ref MilkCumSettings.enableHotSpringHygieneBonus, "MilkCum.EnableHotSpringHygieneBonusDesc");
    }

    private static void DrawLactationSocialBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SectionLactationSocial", "MilkCum.SectionLactationSocialDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableLactationSocial", ref MilkCumSettings.enableLactationSocial, "MilkCum.EnableLactationSocialDesc");
        SettingsUi.Checkbox(list, "MilkCum.AllowEmergencyWetNursing", ref MilkCumSettings.allowEmergencyWetNursing, "MilkCum.AllowEmergencyWetNursingDesc",
            enabled: MilkCumSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "MilkCum.EnableMilkTheft", ref MilkCumSettings.enableMilkTheft, "MilkCum.EnableMilkTheftDesc",
            enabled: MilkCumSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "MilkCum.EnablePartnerJealousy", ref MilkCumSettings.enablePartnerJealousy, "MilkCum.EnablePartnerJealousyDesc",
            enabled: MilkCumSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "MilkCum.EnableCelebrityMilkPremium", ref MilkCumSettings.enableCelebrityMilkPremium, "MilkCum.EnableCelebrityMilkPremiumDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableWeatherLactationMods", ref MilkCumSettings.enableWeatherLactationMods, "MilkCum.EnableWeatherLactationModsDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableWarmMilkDrinkThought", ref MilkCumSettings.enableWarmMilkDrinkThought, "MilkCum.EnableWarmMilkDrinkThoughtDesc");
    }

    private void DrawRjwSexBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SubTab.RJW", "MilkCum.SectionDesc_RJW");
        SettingsUi.Checkbox(list, "MilkCum.RjwLustFromNursing", ref MilkCumSettings.rjwLustFromNursingEnabled, "MilkCum.RjwLustFromNursingDesc");
        SettingsUi.Checkbox(list, "MilkCum.RjwSexNeedLactatingBonus", ref MilkCumSettings.rjwSexNeedLactatingBonusEnabled, "MilkCum.RjwSexNeedLactatingBonusDesc");
        SettingsUi.Checkbox(list, "MilkCum.RjwSexSatisfactionAfterNursing", ref MilkCumSettings.rjwSexSatisfactionAfterNursingEnabled, "MilkCum.RjwSexSatisfactionAfterNursingDesc");
        bool fertilitySliderEnabled = !MilkCumSettings.LactationFertilityUsesVanillaFactor;
        float fert = MilkCumSettings.rjwLactationFertilityFactor;
        SettingsUi.Slider(list, "MilkCum.RjwLactationFertility", ref fert, new FloatRange(0f, 1f), 0.05f,
            tipKey: "MilkCum.RjwLactationFertilityDesc",
            labelFmt: v => "MilkCum.RjwLactationFertility".Translate(v.ToStringPercent()),
            enabled: fertilitySliderEnabled);
        MilkCumSettings.rjwLactationFertilityFactor = fert;
        if (!fertilitySliderEnabled)
        {
            GUI.color = Color.gray;
            list.Label("MilkCum.RjwLactationFertilityRealisticHint".Translate());
            GUI.color = Color.white;
            list.Gap(2f);
        }
        SettingsUi.Checkbox(list, "MilkCum.RjwLactatingInSexDesc", ref MilkCumSettings.rjwLactatingInSexDescriptionEnabled, "MilkCum.RjwLactatingInSexDescDesc");
        SettingsUi.Checkbox(list, "MilkCum.RjwSexBoostLetdown", ref MilkCumSettings.rjwSexBoostLetdown, "MilkCum.RjwSexBoostLetdownDesc",
            enabled: MilkCumSettings.enableLetdownReflex);
        SettingsUi.Checkbox(list, "MilkCum.EnableSexStretchMilkRelief", ref MilkCumSettings.enableSexStretchMilkRelief, "MilkCum.EnableSexStretchMilkReliefDesc");
        SettingsUi.Checkbox(list, "MilkCum.RjwSexAddsLactationBoost", ref MilkCumSettings.rjwSexAddsLactationBoost, "MilkCum.RjwSexAddsLactationBoostDesc");
        if (MilkCumSettings.rjwSexAddsLactationBoost)
        {
            Rect rDeltaS = list.GetRect(SettingsUi.Row);
            Widgets.Label(rDeltaS.LeftHalf(), "MilkCum.RjwSexLactationBoostDeltaS".Translate(MilkCumSettings.rjwSexLactationBoostDeltaS.ToString("F2")));
            SettingsUi.Slider(rDeltaS.RightHalf(), ref MilkCumSettings.rjwSexLactationBoostDeltaS, new FloatRange(0.05f, 0.5f), 0.05f, middleAlignment: true);
            list.Gap(2f);
        }
    }

    /// <summary>关闭设置窗时：空溢奶污物 defName 回退 Filth_Vomit。未打开健康页则 buffer 仍为 null，勿覆盖已有配置。</summary>
    internal void CommitBuffers()
    {
        if (overflowFilthBuffer == null) return;
        string trimmed = overflowFilthBuffer.Trim();
        if (string.IsNullOrEmpty(trimmed))
            MilkCumSettings.overflowFilthDefName = "Filth_Vomit";
        else if (DefDatabase<ThingDef>.GetNamedSilentFail(trimmed) != null)
            MilkCumSettings.overflowFilthDefName = trimmed;
        overflowFilthBuffer = MilkCumSettings.overflowFilthDefName;
    }
}
