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
            if (ModsConfig.IsActive("rim.job.world"))
                DrawRjwBlock(list);
            else
            {
                SettingsUi.SectionHeader(list, "EM.SubTab.RJW", "EM.SectionDesc_RJW");
                GUI.color = Color.gray;
                list.Label("EM.RjwNotActive".Translate());
                GUI.color = Color.white;
            }
            list.NewColumn();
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
        SettingsUi.SectionHeader(list, "EM.DevModeLactationPanel");
        if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
        {
            list.Label("EM.DevModeNoGame".Translate());
            return;
        }
        Pawn sel = Find.Selector.SingleSelectedThing as Pawn;
        if (sel == null)
        {
            list.Label("EM.DevModeNoPawnSelected".Translate());
            return;
        }
        var hediff = sel.LactatingHediffWithComps();
        var comp = hediff?.comps?.OfType<HediffComp_EqualMilkingLactating>().FirstOrDefault();
        if (comp == null)
        {
            list.Label("EM.DevModeNotLactating".Translate(sel.LabelShort));
            return;
        }
        string debug = comp.CompDebugString();
        float h = Text.CalcHeight(debug, list.ColumnWidth);
        Widgets.Label(list.GetRect(Mathf.Min(h, 220f)), debug);
    }

    private static void DrawPresetsBlock(Listing_Standard list)
    {
        // 三选一单选（不是复选）：点选立即套用，并显示当前选中
        SettingsUi.SectionHeader(list, "EM.SectionPresets", "EM.PresetsHint");
        var cur = EqualMilkingSettings.selectedPlaystylePreset;
        DrawPlaystyleRadio(list, EqualMilkingSettings.PlaystylePreset.Simple, cur,
            "EM.PresetSimple", "EM.PresetSimpleDesc", () => EqualMilkingSettings.ApplyPresetSimple());
        DrawPlaystyleRadio(list, EqualMilkingSettings.PlaystylePreset.Realistic, cur,
            "EM.PresetRealistic", "EM.PresetRealisticDesc", () => EqualMilkingSettings.ApplyPresetRealistic());
        DrawPlaystyleRadio(list, EqualMilkingSettings.PlaystylePreset.Ranch, cur,
            "EM.PresetRanch", "EM.PresetRanchDesc", EqualMilkingSettings.ApplyPresetRanch);
        if (cur == EqualMilkingSettings.PlaystylePreset.None)
        {
            GUI.color = Color.gray;
            list.Label("EM.PresetCustomHint".Translate());
            GUI.color = Color.white;
        }
        list.Gap(4f);
    }

    static void DrawPlaystyleRadio(Listing_Standard list, EqualMilkingSettings.PlaystylePreset option,
        EqualMilkingSettings.PlaystylePreset current, string labelKey, string tipKey, Action apply)
    {
        Rect r = list.GetRect(SettingsUi.Row);
        bool on = current == option;
        bool clicked = Widgets.RadioButtonLabeled(r, labelKey.Translate(), on);
        TooltipHandler.TipRegion(r, tipKey.Translate());
        if (clicked && !on)
            apply();
        list.Gap(1f);
    }

    private static void DrawIdentityMenuBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "EM.SubTab.IdentityAndMenu", "EM.SectionDesc_IdentityAndMenu");
        GUI.color = Color.gray;
        list.Label("EM.ProducerRestrictionsHint".Translate());
        list.Gap(2f);
        list.Label("EM.DrugRoleHint".Translate());
        GUI.color = Color.white;
        list.Gap(4f);
        DrawMenuToggle(list, Lang.Mechanoid, ref EqualMilkingSettings.showMechOptions);
        DrawMenuToggle(list, Lang.Colonist, ref EqualMilkingSettings.showColonistOptions);
        DrawMenuToggle(list, Lang.Slave, ref EqualMilkingSettings.showSlaveOptions);
        DrawMenuToggle(list, Lang.Prisoner, ref EqualMilkingSettings.showPrisonerOptions);
        DrawMenuToggle(list, Lang.Animal, ref EqualMilkingSettings.showAnimalOptions);
        DrawMenuToggle(list, Lang.Misc, ref EqualMilkingSettings.showMiscOptions);
        SettingsUi.Checkbox(list, "EM.ForceChineseKinshipLabels",
            ref EqualMilkingSettings.forceChineseKinshipLabels, "EM.ForceChineseKinshipLabelsDesc");
    }

    private static void DrawMenuToggle(Listing_Standard list, string who, ref bool value)
    {
        string label = "EM.MenuProlactinShow".Translate(who);
        Rect r = list.GetRect(SettingsUi.Row);
        Widgets.CheckboxLabeled(r, label, ref value, false);
        list.Gap(1f);
    }

    private void DrawMastitisBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "EM.SubTab.Mastitis", "EM.SectionDesc_Mastitis");
        bool allowMastitis = EqualMilkingSettings.allowMastitis;
        SettingsUi.Checkbox(list, "EM.AllowMastitis", ref allowMastitis, "EM.AllowMastitisDesc");
        EqualMilkingSettings.allowMastitis = allowMastitis;
        SettingsUi.Checkbox(list, "EM.AllowAnimalMastitis", ref EqualMilkingSettings.allowAnimalMastitis, "EM.AllowAnimalMastitisDesc",
            enabled: EqualMilkingSettings.allowMastitis);
        float mastitisBaseMtbDays = EqualMilkingSettings.mastitisBaseMtbDays;
        // 上限需盖住轻松预设 ≥45；旧 10 会在打开本页时把预设写回钳死。
        SettingsUi.Slider(list, "EM.MastitisBaseMtbDays", ref mastitisBaseMtbDays, new FloatRange(0.2f, 60f), 0.1f,
            labelFmt: v => "EM.MastitisBaseMtbDays".Translate(v.ToString("F1")));
        EqualMilkingSettings.mastitisBaseMtbDays = mastitisBaseMtbDays;
        float overFullnessRiskMultiplier = EqualMilkingSettings.overFullnessRiskMultiplier;
        SettingsUi.Slider(list, "EM.OverFullnessRiskMultiplier", ref overFullnessRiskMultiplier, new FloatRange(0.5f, 5f), 0.1f,
            labelFmt: v => "EM.OverFullnessRiskMultiplier".Translate(v.ToString("F1")));
        EqualMilkingSettings.overFullnessRiskMultiplier = overFullnessRiskMultiplier;
        float hygieneRiskMultiplier = EqualMilkingSettings.hygieneRiskMultiplier;
        SettingsUi.Slider(list, "EM.HygieneRiskMultiplier", ref hygieneRiskMultiplier, new FloatRange(0.5f, 3f), 0.1f,
            labelFmt: v => "EM.HygieneRiskMultiplier".Translate(v.ToString("F1")));
        EqualMilkingSettings.hygieneRiskMultiplier = hygieneRiskMultiplier;
        float mastitisMtbDaysMultiplierHumanlike = EqualMilkingSettings.mastitisMtbDaysMultiplierHumanlike;
        SettingsUi.Slider(list, "EM.MastitisMtbDaysMultiplierHumanlike", ref mastitisMtbDaysMultiplierHumanlike, new FloatRange(0.1f, 3f), 0.05f,
            "EM.MastitisMtbDaysMultiplierHumanlikeDesc", v => "EM.MastitisMtbDaysMultiplierHumanlike".Translate(v.ToString("F2")));
        EqualMilkingSettings.mastitisMtbDaysMultiplierHumanlike = mastitisMtbDaysMultiplierHumanlike;
        float mastitisMtbDaysMultiplierAnimal = EqualMilkingSettings.mastitisMtbDaysMultiplierAnimal;
        SettingsUi.Slider(list, "EM.MastitisMtbDaysMultiplierAnimal", ref mastitisMtbDaysMultiplierAnimal, new FloatRange(0.1f, 3f), 0.05f,
            "EM.MastitisMtbDaysMultiplierAnimalDesc", v => "EM.MastitisMtbDaysMultiplierAnimal".Translate(v.ToString("F2")),
            enabled: EqualMilkingSettings.allowMastitis && EqualMilkingSettings.allowAnimalMastitis);
        EqualMilkingSettings.mastitisMtbDaysMultiplierAnimal = mastitisMtbDaysMultiplierAnimal;
    }

    private static void DrawModulesBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "EM.SectionModules", "EM.SectionModulesDesc");
        SettingsUi.Checkbox(list, "EM.EnablePressureFactor", ref EqualMilkingSettings.enablePressureFactor, "EM.EnablePressureFactorDesc");
        SettingsUi.Checkbox(list, "EM.EnableLetdownReflex", ref EqualMilkingSettings.enableLetdownReflex, "EM.EnableLetdownReflexDesc");
        SettingsUi.Checkbox(list, "EM.EnableInflammationModel", ref EqualMilkingSettings.enableInflammationModel, "EM.EnableInflammationModelDesc");
        SettingsUi.Checkbox(list, "EM.EnableTissueAdaptation", ref EqualMilkingSettings.enableTissueAdaptation, "EM.EnableTissueAdaptationDesc");
        SettingsUi.Checkbox(list, "EM.EnableMilkQuality", ref EqualMilkingSettings.enableMilkQuality, "EM.EnableMilkQualityDesc");
        SettingsUi.Checkbox(list, "EM.EnableToleranceDynamic", ref EqualMilkingSettings.enableToleranceDynamic, "EM.EnableToleranceDynamicDesc");
    }

    private void DrawDbhBlock(Listing_Standard list)
    {
        if (!DubsBadHygieneCompat.IsDubsBadHygieneActive()) return;
        SettingsUi.SectionHeader(list, "EM.SubTab.DBH", "EM.SectionDesc_DBH");
        GUI.color = Color.gray;
        list.Label("EM.DbhActiveSource".Translate(DubsBadHygieneCompat.GetDataSourceStatusLabel()));
        GUI.color = Color.white;
        list.Gap(2f);
        if (!DubsBadHygieneCompat.HasHygieneNeedDef)
        {
            GUI.color = new Color(1f, 0.85f, 0.4f);
            list.Label("EM.DbhNeedMissingHint".Translate());
            GUI.color = Color.white;
            list.Gap(2f);
        }
        SettingsUi.Checkbox(list, "EM.UseDubsBadHygieneForMastitis", ref EqualMilkingSettings.useDubsBadHygieneForMastitis, "EM.UseDubsBadHygieneForMastitisDesc");
        GUI.color = Color.gray;
        list.Label("EM.DbhMtbHygieneThresholdHint".Translate());
        GUI.color = Color.white;
        SettingsUi.Checkbox(list, "EM.EnableDbhThirstBladder", ref EqualMilkingSettings.enableDbhThirstBladder, "EM.EnableDbhThirstBladderDesc");
        SettingsUi.Checkbox(list, "EM.EnableDbhHotSpringDeep", ref EqualMilkingSettings.enableDbhHotSpringDeep, "EM.EnableDbhHotSpringDeepDesc");
        SettingsUi.Checkbox(list, "EM.EnableDbhHygieneFeedback", ref EqualMilkingSettings.enableDbhHygieneFeedback, "EM.EnableDbhHygieneFeedbackDesc");
        SettingsUi.Checkbox(list, "EM.EnableDbhSewagePush", ref EqualMilkingSettings.enableDbhSewagePush, "EM.EnableDbhSewagePushDesc");
    }

    private void DrawToleranceOverflowBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "EM.SubTab.ToleranceOverflow", "EM.SectionDesc_ToleranceOverflow");
        bool allowToleranceAffectMilk = EqualMilkingSettings.allowToleranceAffectMilk;
        SettingsUi.Checkbox(list, "EM.AllowToleranceAffectMilk", ref allowToleranceAffectMilk, "EM.AllowToleranceAffectMilkDesc");
        EqualMilkingSettings.allowToleranceAffectMilk = allowToleranceAffectMilk;
        float toleranceFlowImpactExponent = EqualMilkingSettings.toleranceFlowImpactExponent;
        SettingsUi.Slider(list, "EM.ToleranceFlowImpactExponent", ref toleranceFlowImpactExponent, new FloatRange(0.1f, 3f), 0.1f,
            labelFmt: v => "EM.ToleranceFlowImpactExponent".Translate(v.ToString("F1")),
            enabled: EqualMilkingSettings.allowToleranceAffectMilk);
        EqualMilkingSettings.toleranceFlowImpactExponent = toleranceFlowImpactExponent;

        list.Gap(4f);
        list.Label("EM.OverflowFilthSection".Translate());
        overflowFilthBuffer ??= EqualMilkingSettings.overflowFilthDefName ?? "Filth_Vomit";
        Rect rFilth = list.GetRect(SettingsUi.Row);
        Widgets.Label(rFilth.LeftHalf(), "EM.OverflowFilthDefName".Translate());
        string previousFilth = overflowFilthBuffer;
        overflowFilthBuffer = Widgets.TextField(rFilth.RightHalf(), overflowFilthBuffer, 64);
        if (overflowFilthBuffer != previousFilth)
        {
            string trimmed = overflowFilthBuffer?.Trim() ?? "";
            if (!string.IsNullOrEmpty(trimmed))
                EqualMilkingSettings.overflowFilthDefName = trimmed;
        }
        list.Gap(2f);
        GUI.color = Color.gray;
        list.Label("EM.BreastPoolParamsInToleranceHint".Translate());
        GUI.color = Color.white;
        bool aiPreferHighFullnessTargets = EqualMilkingSettings.aiPreferHighFullnessTargets;
        SettingsUi.Checkbox(list, "EM.AiPreferHighFullnessTargets", ref aiPreferHighFullnessTargets, "EM.AiPreferHighFullnessTargetsDesc");
        EqualMilkingSettings.aiPreferHighFullnessTargets = aiPreferHighFullnessTargets;
    }

    private void DrawBreastPoolBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "EM.SubTab.BreastPool", "EM.SectionDesc_BreastPool");
        GUI.color = Color.gray;
        list.Label("EM.RjwBreastSizeSectionHint".Translate());
        GUI.color = Color.white;
        list.Gap(2f);
        SettingsUi.Checkbox(list, "EM.RjwBreastSize", ref EqualMilkingSettings.rjwBreastSizeEnabled, "EM.RjwBreastSizeDesc");
        float capCoeff = EqualMilkingSettings.rjwBreastCapacityCoefficient;
        SettingsUi.Slider(list, "EM.RjwBreastCapacityCoefficient", ref capCoeff, new FloatRange(0.25f, 4f), 0.05f,
            "EM.RjwBreastCapacityCoefficientDescLong", v => "EM.RjwBreastCapacityCoefficient".Translate(v.ToString("F2")));
        EqualMilkingSettings.rjwBreastCapacityCoefficient = capCoeff;
        float defaultFlowMultiplierForHumanlike = EqualMilkingSettings.defaultFlowMultiplierForHumanlike;
        SettingsUi.Slider(list, "EM.DefaultFlowMultiplierForHumanlike", ref defaultFlowMultiplierForHumanlike, new FloatRange(0.25f, 2f), 0.05f,
            "EM.DefaultFlowMultiplierForHumanlikeDescLong", v => "EM.DefaultFlowMultiplierForHumanlike".Translate(v.ToString("F2")));
        EqualMilkingSettings.defaultFlowMultiplierForHumanlike = defaultFlowMultiplierForHumanlike;
        float baseline = EqualMilkingSettings.baselineMilkDurationDays;
        SettingsUi.Slider(list, "EM.BaselineMilkDurationDays", ref baseline, new FloatRange(1f, 15f), 0.5f,
            "EM.BaselineMilkDurationDaysDesc", v => "EM.BaselineMilkDurationDays".Translate(v.ToString("F0")));
        EqualMilkingSettings.baselineMilkDurationDays = baseline;
        float birth = EqualMilkingSettings.birthInducedMilkDurationDays;
        SettingsUi.Slider(list, "EM.BirthInducedMilkDurationDays", ref birth, new FloatRange(1f, 30f), 0.5f,
            "EM.BirthInducedMilkDurationDaysDesc", v => "EM.BirthInducedMilkDurationDays".Translate(v.ToString("F0")));
        EqualMilkingSettings.birthInducedMilkDurationDays = birth;
        GUI.color = Color.gray;
        list.Label("EM.BaselineMilkDurationReference".Translate(
            EqualMilkingSettings.baselineMilkDurationDays.ToString("F0"),
            EqualMilkingSettings.birthInducedMilkDurationDays.ToString("F0")));
        GUI.color = Color.white;
        list.Gap(2f);
        SettingsUi.Slider(list, "EM.LactatingEfficiencyMultiplier", ref EqualMilkingSettings.lactatingEfficiencyMultiplierPerStack, new FloatRange(0.01f, 5f), 0.01f,
            "EM.LactatingEfficiencyMultiplierDesc", v => "EM.LactatingEfficiencyMultiplier".Translate(v.ToString("F2")));
        SettingsUi.Checkbox(list, "EM.LactatingGain", ref EqualMilkingSettings.lactatingGainEnabled, "EM.LactatingGainDesc");
        float pct = EqualMilkingSettings.lactatingGainCapModPercent;
        SettingsUi.Slider(list, "EM.LactatingGainPercent", ref pct, new FloatRange(0f, 0.20f), 0.01f,
            labelFmt: v => "EM.LactatingGainPercent".Translate(v.ToStringPercent()),
            enabled: EqualMilkingSettings.lactatingGainEnabled);
        EqualMilkingSettings.lactatingGainCapModPercent = pct;
        GUI.color = Color.gray;
        list.Label("EM.BreastPoolParamsHint".Translate());
        GUI.color = Color.white;
    }

    private void DrawOptionalBridgesBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "EM.SectionDesc_OptionalBridges", "EM.SectionDesc_OptionalBridgesDesc");
        if (BuiltInPipeSystemToggle.IsPipeSystemLoaded)
        {
            bool prevPipe = EqualMilkingSettings.enableBuiltInPipeSystem;
            SettingsUi.Checkbox(list, "EM.EnableBuiltInPipeSystem", ref EqualMilkingSettings.enableBuiltInPipeSystem, "EM.EnableBuiltInPipeSystemDesc");
            if (prevPipe != EqualMilkingSettings.enableBuiltInPipeSystem)
                BuiltInPipeSystemToggle.ApplyVisibility();
        }
        SettingsUi.Checkbox(list, "EM.EnableMilkingPrivacyBridge", ref EqualMilkingSettings.enableMilkingPrivacyBridge, "EM.EnableMilkingPrivacyBridgeDesc");
        SettingsUi.Checkbox(list, "EM.EnableMenstruationFlowBridge", ref EqualMilkingSettings.enableMenstruationFlowBridge, "EM.EnableMenstruationFlowBridgeDesc");
        SettingsUi.Checkbox(list, "EM.EnableMenstruationMilkBridge", ref EqualMilkingSettings.enableMenstruationMilkBridge, "EM.EnableMenstruationMilkBridgeDesc");
        SettingsUi.Checkbox(list, "EM.EnableMenstruationFluidsBridge", ref EqualMilkingSettings.enableMenstruationFluidsBridge, "EM.EnableMenstruationFluidsBridgeDesc");
        SettingsUi.Checkbox(list, "EM.EnableMenstruationWashCumflationDrain", ref EqualMilkingSettings.enableMenstruationWashCumflationDrain, "EM.EnableMenstruationWashCumflationDrainDesc");
        SettingsUi.Checkbox(list, "EM.EnableDeflateDrainMenstrualCums", ref EqualMilkingSettings.enableDeflateDrainMenstrualCums, "EM.EnableDeflateDrainMenstrualCumsDesc");
        SettingsUi.Checkbox(list, "EM.EnableGonadzEstrogenFlowBridge", ref EqualMilkingSettings.enableGonadzEstrogenFlowBridge, "EM.EnableGonadzEstrogenFlowBridgeDesc");
        SettingsUi.Checkbox(list, "EM.EnableSexperienceMilkingXp", ref EqualMilkingSettings.enableSexperienceMilkingXp, "EM.EnableSexperienceMilkingXpDesc");
        SettingsUi.Checkbox(list, "EM.EnableQuirksLactationBridge", ref EqualMilkingSettings.enableQuirksLactationBridge, "EM.EnableQuirksLactationBridgeDesc");
        SettingsUi.Checkbox(list, "EM.EnableHotSpringHygieneBonus", ref EqualMilkingSettings.enableHotSpringHygieneBonus, "EM.EnableHotSpringHygieneBonusDesc");
        if (ModsConfig.BiotechActive && list.ButtonText("EM.OpenAciSettings".Translate()))
        {
            Find.WindowStack.Add(new Window_AciSettings());
        }
    }

    private sealed class Window_AciSettings : Window
    {
        public Window_AciSettings()
        {
            doCloseX = true;
            doCloseButton = true;
            absorbInputAroundWindow = true;
            forcePause = true;
        }
        public override Vector2 InitialSize => new Vector2(900f, 700f);
        public override void DoWindowContents(Rect inRect)
        {
            Rect content = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - 45f);
            MilkCum.ACI.Core.Mod.ACIMod.Settings.DoWindowContents(content);
        }
        public override void PostClose()
        {
            base.PostClose();
            MilkCum.ACI.Systems.Ideology.PreceptVisibilityManager.Refresh();
        }
    }

    private void DrawRjwBlock(Listing_Standard list)
    {
        SettingsUi.SectionHeader(list, "EM.SubTab.RJW", "EM.SectionDesc_RJW");
        SettingsUi.Checkbox(list, "EM.EnableCumMilkPhysiologyLoop", ref EqualMilkingSettings.enableCumMilkPhysiologyLoop, "EM.EnableCumMilkPhysiologyLoopDesc");
        SettingsUi.Checkbox(list, "EM.EnableLactationSocial", ref EqualMilkingSettings.enableLactationSocial, "EM.EnableLactationSocialDesc");
        SettingsUi.Checkbox(list, "EM.AllowEmergencyWetNursing", ref EqualMilkingSettings.allowEmergencyWetNursing, "EM.AllowEmergencyWetNursingDesc",
            enabled: EqualMilkingSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "EM.EnableMilkTheft", ref EqualMilkingSettings.enableMilkTheft, "EM.EnableMilkTheftDesc",
            enabled: EqualMilkingSettings.enableLactationSocial);
        SettingsUi.Checkbox(list, "EM.RjwLustFromNursing", ref EqualMilkingSettings.rjwLustFromNursingEnabled, "EM.RjwLustFromNursingDesc");
        SettingsUi.Checkbox(list, "EM.RjwSexNeedLactatingBonus", ref EqualMilkingSettings.rjwSexNeedLactatingBonusEnabled, "EM.RjwSexNeedLactatingBonusDesc");
        SettingsUi.Checkbox(list, "EM.RjwSexSatisfactionAfterNursing", ref EqualMilkingSettings.rjwSexSatisfactionAfterNursingEnabled, "EM.RjwSexSatisfactionAfterNursingDesc");
        bool fertilitySliderEnabled = !EqualMilkingSettings.LactationFertilityUsesVanillaFactor;
        float fert = EqualMilkingSettings.rjwLactationFertilityFactor;
        SettingsUi.Slider(list, "EM.RjwLactationFertility", ref fert, new FloatRange(0f, 1f), 0.05f,
            tipKey: "EM.RjwLactationFertilityDesc",
            labelFmt: v => "EM.RjwLactationFertility".Translate(v.ToStringPercent()),
            enabled: fertilitySliderEnabled);
        EqualMilkingSettings.rjwLactationFertilityFactor = fert;
        if (!fertilitySliderEnabled)
        {
            GUI.color = Color.gray;
            list.Label("EM.RjwLactationFertilityRealisticHint".Translate());
            GUI.color = Color.white;
            list.Gap(2f);
        }
        SettingsUi.Checkbox(list, "EM.RjwLactatingInSexDesc", ref EqualMilkingSettings.rjwLactatingInSexDescriptionEnabled, "EM.RjwLactatingInSexDescDesc");
        SettingsUi.Checkbox(list, "EM.RjwSexBoostLetdown", ref EqualMilkingSettings.rjwSexBoostLetdown, "EM.RjwSexBoostLetdownDesc",
            enabled: EqualMilkingSettings.enableLetdownReflex);
        SettingsUi.Checkbox(list, "EM.RjwSexAddsLactationBoost", ref EqualMilkingSettings.rjwSexAddsLactationBoost, "EM.RjwSexAddsLactationBoostDesc");
        if (EqualMilkingSettings.rjwSexAddsLactationBoost)
        {
            Rect rDeltaS = list.GetRect(SettingsUi.Row);
            Widgets.Label(rDeltaS.LeftHalf(), "EM.RjwSexLactationBoostDeltaS".Translate(EqualMilkingSettings.rjwSexLactationBoostDeltaS.ToString("F2")));
            float previousDeltaS = EqualMilkingSettings.rjwSexLactationBoostDeltaS;
            float nextDeltaS = Widgets.HorizontalSlider(rDeltaS.RightHalf(), previousDeltaS, 0.05f, 0.5f, true);
            EqualMilkingSettings.rjwSexLactationBoostDeltaS = SettingsUi.KeepRounded(previousDeltaS, nextDeltaS, 0f);
            list.Gap(2f);
        }
    }

    /// <summary>关闭设置窗时：空溢奶污物 defName 回退 Filth_Vomit。未打开健康页则 buffer 仍为 null，勿覆盖已有配置。</summary>
    internal void CommitBuffers()
    {
        if (overflowFilthBuffer == null) return;
        string trimmed = overflowFilthBuffer.Trim();
        EqualMilkingSettings.overflowFilthDefName = string.IsNullOrEmpty(trimmed) ? "Filth_Vomit" : trimmed;
        overflowFilthBuffer = EqualMilkingSettings.overflowFilthDefName;
    }
}
