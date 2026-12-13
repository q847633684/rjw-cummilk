using System;
using System.Linq;
using MilkCum.Core;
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
    private Vector2 _scrollMods = Vector2.zero;
    private float _heightGeneral;
    private float _heightHealth;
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
            if (DubsBadHygieneCompat.IsDubsBadHygieneActive())
                DrawDbhBlock(list);
        });
    }

    public void DrawModsPage(Rect inRect, Widget_GeneSetting geneSetting)
    {
        DrawDualColumnScroll(inRect, ref _scrollMods, ref _heightMods, list =>
        {
            DrawOptionalBridgesBlock(list);
            list.NewColumn();
            if (ModsConfig.IsActive("rim.job.world"))
                DrawRjwBlock(list);
            else
            {
                SettingsUi.SectionHeader(list, "MilkCum.SubTab.RJW", "MilkCum.SectionDesc_RJW");
                GUI.color = Color.gray;
                list.Label("MilkCum.RjwNotActive".Translate());
                GUI.color = Color.white;
            }
            geneSetting?.DrawInListing(list);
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
        SettingsUi.Checkbox(list, "MilkCum.ForceChineseKinshipLabels",
            ref MilkCumSettings.forceChineseKinshipLabels, "MilkCum.ForceChineseKinshipLabelsDesc");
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
        SettingsUi.Checkbox(list, "MilkCum.EnableLetdownReflex", ref MilkCumSettings.enableLetdownReflex, "MilkCum.EnableLetdownReflexDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableInflammationModel", ref MilkCumSettings.enableInflammationModel, "MilkCum.EnableInflammationModelDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableTissueAdaptation", ref MilkCumSettings.enableTissueAdaptation, "MilkCum.EnableTissueAdaptationDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableMilkQuality", ref MilkCumSettings.enableMilkQuality, "MilkCum.EnableMilkQualityDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableToleranceDynamic", ref MilkCumSettings.enableToleranceDynamic, "MilkCum.EnableToleranceDynamicDesc");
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
        if (overflowFilthBuffer != previousFilth)
        {
            string trimmed = overflowFilthBuffer?.Trim() ?? "";
            if (!string.IsNullOrEmpty(trimmed))
                MilkCumSettings.overflowFilthDefName = trimmed;
        }
        list.Gap(2f);
        GUI.color = Color.gray;
        list.Label("MilkCum.BreastPoolParamsInToleranceHint".Translate());
        GUI.color = Color.white;
        bool aiPreferHighFullnessTargets = MilkCumSettings.aiPreferHighFullnessTargets;
        SettingsUi.Checkbox(list, "MilkCum.AiPreferHighFullnessTargets", ref aiPreferHighFullnessTargets, "MilkCum.AiPreferHighFullnessTargetsDesc");
        MilkCumSettings.aiPreferHighFullnessTargets = aiPreferHighFullnessTargets;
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
        float capCoeff = MilkCumSettings.rjwBreastCapacityCoefficient;
        SettingsUi.Slider(list, "MilkCum.RjwBreastCapacityCoefficient", ref capCoeff, new FloatRange(0.25f, 4f), 0.05f,
            "MilkCum.RjwBreastCapacityCoefficientDescLong", v => "MilkCum.RjwBreastCapacityCoefficient".Translate(v.ToString("F2")));
        MilkCumSettings.rjwBreastCapacityCoefficient = capCoeff;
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
        if (BuiltInPipeSystemToggle.IsPipeSystemLoaded)
        {
            bool prevPipe = MilkCumSettings.enableBuiltInPipeSystem;
            SettingsUi.Checkbox(list, "MilkCum.EnableBuiltInPipeSystem", ref MilkCumSettings.enableBuiltInPipeSystem, "MilkCum.EnableBuiltInPipeSystemDesc");
            if (prevPipe != MilkCumSettings.enableBuiltInPipeSystem)
                BuiltInPipeSystemToggle.ApplyVisibility();
        }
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

    private void DrawRjwBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "MilkCum.SubTab.RJW", "MilkCum.SectionDesc_RJW");
        SettingsUi.Checkbox(list, "MilkCum.EnableCumMilkPhysiologyLoop", ref MilkCumSettings.enableCumMilkPhysiologyLoop, "MilkCum.EnableCumMilkPhysiologyLoopDesc");
        SettingsUi.Checkbox(list, "MilkCum.EnableLactationSocial", ref MilkCumSettings.enableLactationSocial, "MilkCum.EnableLactationSocialDesc");
        SettingsUi.Checkbox(list, "MilkCum.AllowEmergencyWetNursing", ref MilkCumSettings.allowEmergencyWetNursing, "MilkCum.AllowEmergencyWetNursingDesc",
            enabled: MilkCumSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "MilkCum.EnableMilkTheft", ref MilkCumSettings.enableMilkTheft, "MilkCum.EnableMilkTheftDesc",
            enabled: MilkCumSettings.enableLactationSocial);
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
        MilkCumSettings.overflowFilthDefName = string.IsNullOrEmpty(trimmed) ? "Filth_Vomit" : trimmed;
        overflowFilthBuffer = MilkCumSettings.overflowFilthDefName;
    }
}
