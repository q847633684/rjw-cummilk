using System;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

using static MilkCum.Milk.Helpers.Constants;

namespace MilkCum.UI;

/// <summary>
/// 选项页：Listing + GapLine 分组 + 搜索过滤。健康/常规/联动各一页，无子 Tab。
/// </summary>
public class Widget_AdvancedSettings
{
	private Vector2 _scrollGeneral = Vector2.zero;
	private Vector2 _scrollHealth = Vector2.zero;
	private Vector2 _scrollMods = Vector2.zero;

	public void DrawGeneralPage(Rect inRect, QuickSearchFilter filter)
	{
		DrawScroll(inRect, ref _scrollGeneral, 1100f, list =>
		{
			DrawPresetsBlock(list, filter);
			DrawBreastPoolBlock(list, filter);
			DrawIdentityMenuBlock(list, filter);
		});
	}

	public void DrawHealthPage(Rect inRect, QuickSearchFilter filter)
	{
		DrawScroll(inRect, ref _scrollHealth, 1100f, list =>
		{
			DrawLoadFromDefBlock(list, filter);
			DrawMastitisBlock(list, filter);
			DrawToleranceOverflowBlock(list, filter);
			if (DubsBadHygieneIntegration.IsDubsBadHygieneActive())
				DrawDbhBlock(list, filter);
		});
	}

	public void DrawModsPage(Rect inRect, QuickSearchFilter filter)
	{
		DrawScroll(inRect, ref _scrollMods, 900f, list =>
		{
			DrawOptionalBridgesBlock(list, filter);
			if (ModLister.GetModWithIdentifier("rim.job.world") != null)
				DrawRjwBlock(list, filter);
			else if (SettingsUi.MatchesKeys(filter, "EM.SectionDesc_RJW"))
			{
				SettingsUi.SectionHeader(list, "EM.SectionDesc_RJW");
				GUI.color = Color.gray;
				list.Label("EM.RjwNotActive".Translate());
				GUI.color = Color.white;
			}
		});
	}

	/// <summary>开发模式：选中小人的泌乳状态。仅游戏中访问 Selector。</summary>
	public void DrawDevModeSection(Rect inRect)
	{
		if (!Prefs.DevMode) return;
		var list = new Listing_Standard { maxOneColumn = true, ColumnWidth = inRect.width - 20f };
		list.Begin(inRect);
		list.Gap(6f);
		list.Label("EM.DevModeLactationPanel".Translate());
		list.Gap(4f);
		if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
		{
			list.Label("EM.DevModeNoGame".Translate());
			list.End();
			return;
		}
		Pawn sel = Find.Selector.SingleSelectedThing as Pawn;
		if (sel == null)
			list.Label("EM.DevModeNoPawnSelected".Translate());
		else
		{
			var hediff = sel.LactatingHediffWithComps();
			var comp = hediff?.comps?.OfType<HediffComp_EqualMilkingLactating>().FirstOrDefault();
			if (comp == null)
				list.Label("EM.DevModeNotLactating".Translate(sel.LabelShort));
			else
			{
				string debug = comp.CompDebugString();
				float h = Text.CalcHeight(debug, list.ColumnWidth);
				Rect rDebug = list.GetRect(Mathf.Min(h, 200f));
				Widgets.Label(rDebug, debug);
			}
		}
		list.End();
	}

	private static void DrawScroll(Rect inRect, ref Vector2 scroll, float contentHeight, Action<Listing_Standard> body)
	{
		Rect view = new(0f, 0f, inRect.width - 20f, contentHeight);
		Widgets.BeginScrollView(inRect, ref scroll, view, true);
		try
		{
			var list = new Listing_Standard { maxOneColumn = true };
			list.Begin(view);
			body(list);
			list.End();
		}
		finally
		{
			Widgets.EndScrollView();
		}
	}

	private static void DrawPresetsBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!SettingsUi.MatchesKeys(filter, "EM.PresetSimple", "EM.PresetRealistic", "EM.PresetRanch",
			"EM.PresetEasy", "EM.PresetStandard", "EM.PresetHardcore", "EM.LoadDefaultsFromDef", "EM.SectionDesc_LoadFromDef"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionPresets", "EM.PresetSimpleDesc");
		Rect row = list.GetRect(UNIT_SIZE);
		float third = (row.width - 12f) / 3f;
		Rect rSimple = new(row.x, row.y, third, UNIT_SIZE);
		Rect rRealistic = new(row.x + third + 6f, row.y, third, UNIT_SIZE);
		Rect rRanch = new(row.x + 2f * (third + 6f), row.y, third, UNIT_SIZE);
		if (Widgets.ButtonText(rSimple, "EM.PresetSimple".Translate()))
			EqualMilkingSettings.ApplyPresetSimple();
		TooltipHandler.TipRegion(rSimple, "EM.PresetSimpleDesc".Translate());
		if (Widgets.ButtonText(rRealistic, "EM.PresetRealistic".Translate()))
			EqualMilkingSettings.ApplyPresetRealistic();
		TooltipHandler.TipRegion(rRealistic, "EM.PresetRealisticDesc".Translate());
		if (Widgets.ButtonText(rRanch, "EM.PresetRanch".Translate()))
			EqualMilkingSettings.ApplyPresetRanch();
		TooltipHandler.TipRegion(rRanch, "EM.PresetRanchDesc".Translate());
		list.Gap(2f);
		Rect row2 = list.GetRect(UNIT_SIZE);
		Rect rEasy = new(row2.x, row2.y, third, UNIT_SIZE);
		Rect rStd = new(row2.x + third + 6f, row2.y, third, UNIT_SIZE);
		Rect rHard = new(row2.x + 2f * (third + 6f), row2.y, third, UNIT_SIZE);
		if (Widgets.ButtonText(rEasy, "EM.PresetEasy".Translate()))
			EqualMilkingSettings.ApplyPresetEasy();
		TooltipHandler.TipRegion(rEasy, "EM.PresetEasyDesc".Translate());
		if (Widgets.ButtonText(rStd, "EM.PresetStandard".Translate()))
			EqualMilkingSettings.ApplyPresetStandard();
		TooltipHandler.TipRegion(rStd, "EM.PresetStandardDesc".Translate());
		if (Widgets.ButtonText(rHard, "EM.PresetHardcore".Translate()))
			EqualMilkingSettings.ApplyPresetHardcore();
		TooltipHandler.TipRegion(rHard, "EM.PresetHardcoreDesc".Translate());
		list.Gap(4f);
	}

	private static void DrawLoadFromDefBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!SettingsUi.MatchesKeys(filter, "EM.LoadDefaultsFromDef", "EM.SectionDesc_LoadFromDef"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionDesc_LoadFromDef");
		Rect rLoad = list.GetRect(UNIT_SIZE);
		if (Widgets.ButtonText(rLoad, "EM.LoadDefaultsFromDef".Translate()))
			EqualMilkingSettings.ApplyDefaultsFromDef();
		TooltipHandler.TipRegion(rLoad, "EM.LoadDefaultsFromDefDesc".Translate());
		list.Gap(4f);
	}

	private static void DrawIdentityMenuBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!SettingsUi.MatchesKeys(filter,
			"EM.SectionDesc_IdentityAndMenu", "EM.ProducerRestrictionsHint", "EM.DrugRoleHint",
			"EM.MenuProlactinShow"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionDesc_IdentityAndMenu");
		GUI.color = Color.gray;
		list.Label("EM.ProducerRestrictionsHint".Translate());
		list.Gap(2f);
		list.Label("EM.DrugRoleHint".Translate());
		GUI.color = Color.white;
		list.Gap(4f);
		DrawMenuToggle(list, filter, Lang.Mechanoid, ref EqualMilkingSettings.showMechOptions);
		DrawMenuToggle(list, filter, Lang.Colonist, ref EqualMilkingSettings.showColonistOptions);
		DrawMenuToggle(list, filter, Lang.Slave, ref EqualMilkingSettings.showSlaveOptions);
		DrawMenuToggle(list, filter, Lang.Prisoner, ref EqualMilkingSettings.showPrisonerOptions);
		DrawMenuToggle(list, filter, Lang.Animal, ref EqualMilkingSettings.showAnimalOptions);
		DrawMenuToggle(list, filter, Lang.Misc, ref EqualMilkingSettings.showMiscOptions);
	}

	private static void DrawMenuToggle(Listing_Standard list, QuickSearchFilter filter, string who, ref bool value)
	{
		string label = "EM.MenuProlactinShow".Translate(who);
		if (!SettingsUi.Matches(filter, label, "EM.SectionDesc_IdentityAndMenu".Translate()))
			return;
		Rect r = list.GetRect(SettingsUi.Row);
		Widgets.CheckboxLabeled(r, label, ref value, false);
		list.Gap(2f);
	}

	private void DrawMastitisBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!SettingsUi.MatchesKeys(filter,
			"EM.SectionDesc_Mastitis", "EM.MastitisAndToleranceSection", "EM.AllowMastitis", "EM.AllowAnimalMastitis",
			"EM.MastitisBaseMtbDays", "EM.OverFullnessRiskMultiplier", "EM.HygieneRiskMultiplier",
			"EM.MastitisMtbDaysMultiplierHumanlike", "EM.MastitisMtbDaysMultiplierAnimal"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionDesc_Mastitis", "EM.AllowMastitisDesc");
		bool allowMastitis = EqualMilkingSettings.allowMastitis;
		SettingsUi.Checkbox(list, filter, "EM.AllowMastitis", ref allowMastitis, "EM.AllowMastitisDesc");
		EqualMilkingSettings.allowMastitis = allowMastitis;
		SettingsUi.Checkbox(list, filter, "EM.AllowAnimalMastitis", ref EqualMilkingSettings.allowAnimalMastitis, "EM.AllowAnimalMastitisDesc");
		float mastitisBaseMtbDays = EqualMilkingSettings.mastitisBaseMtbDays;
		SettingsUi.Slider(list, filter, "EM.MastitisBaseMtbDays", ref mastitisBaseMtbDays, new FloatRange(0.2f, 10f), 0.1f,
			labelFmt: v => "EM.MastitisBaseMtbDays".Translate(v.ToString("F1")));
		EqualMilkingSettings.mastitisBaseMtbDays = mastitisBaseMtbDays;
		float overFullnessRiskMultiplier = EqualMilkingSettings.overFullnessRiskMultiplier;
		SettingsUi.Slider(list, filter, "EM.OverFullnessRiskMultiplier", ref overFullnessRiskMultiplier, new FloatRange(0.5f, 5f), 0.1f,
			labelFmt: v => "EM.OverFullnessRiskMultiplier".Translate(v.ToString("F1")));
		EqualMilkingSettings.overFullnessRiskMultiplier = overFullnessRiskMultiplier;
		float hygieneRiskMultiplier = EqualMilkingSettings.hygieneRiskMultiplier;
		SettingsUi.Slider(list, filter, "EM.HygieneRiskMultiplier", ref hygieneRiskMultiplier, new FloatRange(0.5f, 3f), 0.1f,
			labelFmt: v => "EM.HygieneRiskMultiplier".Translate(v.ToString("F1")));
		EqualMilkingSettings.hygieneRiskMultiplier = hygieneRiskMultiplier;
		float mastitisMtbDaysMultiplierHumanlike = EqualMilkingSettings.mastitisMtbDaysMultiplierHumanlike;
		SettingsUi.Slider(list, filter, "EM.MastitisMtbDaysMultiplierHumanlike", ref mastitisMtbDaysMultiplierHumanlike, new FloatRange(0.1f, 3f), 0.05f,
			"EM.MastitisMtbDaysMultiplierHumanlikeDesc", v => "EM.MastitisMtbDaysMultiplierHumanlike".Translate(v.ToString("F2")));
		EqualMilkingSettings.mastitisMtbDaysMultiplierHumanlike = mastitisMtbDaysMultiplierHumanlike;
		float mastitisMtbDaysMultiplierAnimal = EqualMilkingSettings.mastitisMtbDaysMultiplierAnimal;
		SettingsUi.Slider(list, filter, "EM.MastitisMtbDaysMultiplierAnimal", ref mastitisMtbDaysMultiplierAnimal, new FloatRange(0.1f, 3f), 0.05f,
			"EM.MastitisMtbDaysMultiplierAnimalDesc", v => "EM.MastitisMtbDaysMultiplierAnimal".Translate(v.ToString("F2")));
		EqualMilkingSettings.mastitisMtbDaysMultiplierAnimal = mastitisMtbDaysMultiplierAnimal;
	}

	private void DrawDbhBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!DubsBadHygieneIntegration.IsDubsBadHygieneActive()) return;
		if (!SettingsUi.MatchesKeys(filter, "EM.SectionDesc_DBH", "EM.DubsBadHygieneSection", "EM.UseDubsBadHygieneForMastitis", "EM.DbhSource_Need", "EM.DbhSource_Room", "EM.DbhSource_FallbackRoom", "EM.DbhMtbHygieneThresholdHint"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionDesc_DBH");
		GUI.color = Color.gray;
		list.Label("EM.DbhActiveSource".Translate(DubsBadHygieneIntegration.GetDataSourceStatusLabel()));
		GUI.color = Color.white;
		list.Gap(2f);
		if (!DubsBadHygieneIntegration.HasHygieneNeedDef)
		{
			GUI.color = new Color(1f, 0.85f, 0.4f);
			list.Label("EM.DbhNeedMissingHint".Translate());
			GUI.color = Color.white;
			list.Gap(2f);
		}
		SettingsUi.Checkbox(list, filter, "EM.UseDubsBadHygieneForMastitis", ref EqualMilkingSettings.useDubsBadHygieneForMastitis, "EM.UseDubsBadHygieneForMastitisDesc");
		GUI.color = Color.gray;
		list.Label("EM.DbhMtbHygieneThresholdHint".Translate());
		GUI.color = Color.white;
	}

	private void DrawToleranceOverflowBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!SettingsUi.MatchesKeys(filter,
			"EM.SectionDesc_ToleranceOverflow", "EM.AllowToleranceAffectMilk", "EM.ToleranceFlowImpactExponent",
			"EM.OverflowFilthSection", "EM.OverflowFilthDefName", "EM.AiPreferHighFullnessTargets",
			"EM.BreastPoolParamsInToleranceHint"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionDesc_ToleranceOverflow");
		bool allowToleranceAffectMilk = EqualMilkingSettings.allowToleranceAffectMilk;
		SettingsUi.Checkbox(list, filter, "EM.AllowToleranceAffectMilk", ref allowToleranceAffectMilk, "EM.AllowToleranceAffectMilkDesc");
		EqualMilkingSettings.allowToleranceAffectMilk = allowToleranceAffectMilk;
		float toleranceFlowImpactExponent = EqualMilkingSettings.toleranceFlowImpactExponent;
		SettingsUi.Slider(list, filter, "EM.ToleranceFlowImpactExponent", ref toleranceFlowImpactExponent, new FloatRange(0.1f, 3f), 0.1f,
			labelFmt: v => "EM.ToleranceFlowImpactExponent".Translate(v.ToString("F1")));
		EqualMilkingSettings.toleranceFlowImpactExponent = toleranceFlowImpactExponent;

		if (SettingsUi.MatchesKeys(filter, "EM.OverflowFilthSection", "EM.OverflowFilthDefName"))
		{
			list.Gap(4f);
			list.Label("EM.OverflowFilthSection".Translate());
			string overflowFilth = EqualMilkingSettings.overflowFilthDefName ?? "";
			Rect rFilth = list.GetRect(SettingsUi.Row);
			Widgets.Label(rFilth.LeftHalf(), "EM.OverflowFilthDefName".Translate());
			overflowFilth = Widgets.TextField(rFilth.RightHalf(), overflowFilth, 64);
			EqualMilkingSettings.overflowFilthDefName = overflowFilth?.Trim() ?? "Filth_Vomit";
			list.Gap(2f);
		}
		GUI.color = Color.gray;
		if (SettingsUi.MatchesKeys(filter, "EM.BreastPoolParamsInToleranceHint"))
			list.Label("EM.BreastPoolParamsInToleranceHint".Translate());
		GUI.color = Color.white;
		bool aiPreferHighFullnessTargets = EqualMilkingSettings.aiPreferHighFullnessTargets;
		SettingsUi.Checkbox(list, filter, "EM.AiPreferHighFullnessTargets", ref aiPreferHighFullnessTargets, "EM.AiPreferHighFullnessTargetsDesc");
		EqualMilkingSettings.aiPreferHighFullnessTargets = aiPreferHighFullnessTargets;
	}

	private void DrawBreastPoolBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!SettingsUi.MatchesKeys(filter,
			"EM.SectionDesc_BreastPool", "EM.RjwBreastSize", "EM.RjwBreastCapacityCoefficient",
			"EM.DefaultFlowMultiplierForHumanlike", "EM.BaselineMilkDurationDays", "EM.BirthInducedMilkDurationDays",
			"EM.LactatingEfficiencyMultiplier", "EM.LactatingGain", "EM.LactatingGainPercent", "EM.BreastPoolParamsHint"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionDesc_BreastPool");
		GUI.color = Color.gray;
		list.Label("EM.RjwBreastSizeSectionHint".Translate());
		GUI.color = Color.white;
		list.Gap(2f);
		SettingsUi.Checkbox(list, filter, "EM.RjwBreastSize", ref EqualMilkingSettings.rjwBreastSizeEnabled, "EM.RjwBreastSizeDesc");
		float capCoeff = EqualMilkingSettings.rjwBreastCapacityCoefficient;
		SettingsUi.Slider(list, filter, "EM.RjwBreastCapacityCoefficient", ref capCoeff, new FloatRange(0.25f, 4f), 0.05f,
			"EM.RjwBreastCapacityCoefficientDescLong", v => "EM.RjwBreastCapacityCoefficient".Translate(v.ToString("F2")));
		EqualMilkingSettings.rjwBreastCapacityCoefficient = capCoeff;
		float defaultFlowMultiplierForHumanlike = EqualMilkingSettings.defaultFlowMultiplierForHumanlike;
		SettingsUi.Slider(list, filter, "EM.DefaultFlowMultiplierForHumanlike", ref defaultFlowMultiplierForHumanlike, new FloatRange(0.25f, 2f), 0.05f,
			"EM.DefaultFlowMultiplierForHumanlikeDescLong", v => "EM.DefaultFlowMultiplierForHumanlike".Translate(v.ToString("F2")));
		EqualMilkingSettings.defaultFlowMultiplierForHumanlike = defaultFlowMultiplierForHumanlike;
		float baseline = EqualMilkingSettings.baselineMilkDurationDays;
		SettingsUi.Slider(list, filter, "EM.BaselineMilkDurationDays", ref baseline, new FloatRange(1f, 15f), 0.5f,
			"EM.BaselineMilkDurationDaysDesc", v => "EM.BaselineMilkDurationDays".Translate(v.ToString("F0")));
		EqualMilkingSettings.baselineMilkDurationDays = baseline;
		float birth = EqualMilkingSettings.birthInducedMilkDurationDays;
		SettingsUi.Slider(list, filter, "EM.BirthInducedMilkDurationDays", ref birth, new FloatRange(1f, 30f), 0.5f,
			"EM.BirthInducedMilkDurationDaysDesc", v => "EM.BirthInducedMilkDurationDays".Translate(v.ToString("F0")));
		EqualMilkingSettings.birthInducedMilkDurationDays = birth;
		if (SettingsUi.MatchesKeys(filter, "EM.BaselineMilkDurationReference"))
		{
			GUI.color = Color.gray;
			list.Label("EM.BaselineMilkDurationReference".Translate(
				EqualMilkingSettings.baselineMilkDurationDays.ToString("F0"),
				EqualMilkingSettings.birthInducedMilkDurationDays.ToString("F0")));
			GUI.color = Color.white;
			list.Gap(2f);
		}
		SettingsUi.Slider(list, filter, "EM.LactatingEfficiencyMultiplier", ref EqualMilkingSettings.lactatingEfficiencyMultiplierPerStack, new FloatRange(0.01f, 5f), 0.01f,
			"EM.LactatingEfficiencyMultiplierDesc", v => "EM.LactatingEfficiencyMultiplier".Translate(v.ToString("F2")));
		SettingsUi.Checkbox(list, filter, "EM.LactatingGain", ref EqualMilkingSettings.lactatingGainEnabled, "EM.LactatingGainDesc");
		float pct = EqualMilkingSettings.lactatingGainCapModPercent;
		SettingsUi.Slider(list, filter, "EM.LactatingGainPercent", ref pct, new FloatRange(0f, 0.20f), 0.01f,
			labelFmt: v => "EM.LactatingGainPercent".Translate(v.ToStringPercent()));
		EqualMilkingSettings.lactatingGainCapModPercent = pct;
		if (SettingsUi.MatchesKeys(filter, "EM.BreastPoolParamsHint"))
		{
			GUI.color = Color.gray;
			list.Label("EM.BreastPoolParamsHint".Translate());
			GUI.color = Color.white;
		}
	}

	private void DrawOptionalBridgesBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!SettingsUi.MatchesKeys(filter,
			"EM.SectionDesc_OptionalBridges", "EM.EnableMilkingPrivacyBridge", "EM.EnableMenstruationFlowBridge",
			"EM.EnableMenstruationMilkBridge", "EM.EnableMenstruationFluidsBridge",
			"EM.EnableGonadzEstrogenFlowBridge",
			"EM.EnableSexperienceMilkingXp", "EM.EnableQuirksLactationBridge", "EM.EnableHotSpringHygieneBonus"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionDesc_OptionalBridges", "EM.SectionDesc_OptionalBridgesDesc");
		SettingsUi.Checkbox(list, filter, "EM.EnableMilkingPrivacyBridge", ref EqualMilkingSettings.enableMilkingPrivacyBridge, "EM.EnableMilkingPrivacyBridgeDesc");
		SettingsUi.Checkbox(list, filter, "EM.EnableMenstruationFlowBridge", ref EqualMilkingSettings.enableMenstruationFlowBridge, "EM.EnableMenstruationFlowBridgeDesc");
		SettingsUi.Checkbox(list, filter, "EM.EnableMenstruationMilkBridge", ref EqualMilkingSettings.enableMenstruationMilkBridge, "EM.EnableMenstruationMilkBridgeDesc");
		SettingsUi.Checkbox(list, filter, "EM.EnableMenstruationFluidsBridge", ref EqualMilkingSettings.enableMenstruationFluidsBridge, "EM.EnableMenstruationFluidsBridgeDesc");
		SettingsUi.Checkbox(list, filter, "EM.EnableGonadzEstrogenFlowBridge", ref EqualMilkingSettings.enableGonadzEstrogenFlowBridge, "EM.EnableGonadzEstrogenFlowBridgeDesc");
		SettingsUi.Checkbox(list, filter, "EM.EnableSexperienceMilkingXp", ref EqualMilkingSettings.enableSexperienceMilkingXp, "EM.EnableSexperienceMilkingXpDesc");
		SettingsUi.Checkbox(list, filter, "EM.EnableQuirksLactationBridge", ref EqualMilkingSettings.enableQuirksLactationBridge, "EM.EnableQuirksLactationBridgeDesc");
		SettingsUi.Checkbox(list, filter, "EM.EnableHotSpringHygieneBonus", ref EqualMilkingSettings.enableHotSpringHygieneBonus, "EM.EnableHotSpringHygieneBonusDesc");
	}

	private void DrawRjwBlock(Listing_Standard list, QuickSearchFilter filter)
	{
		if (!SettingsUi.MatchesKeys(filter,
			"EM.SectionDesc_RJW", "EM.RJWSection", "EM.RjwLustFromNursing", "EM.RjwSexNeedLactatingBonus",
			"EM.RjwSexSatisfactionAfterNursing", "EM.RjwLactationFertility", "EM.RjwLactatingInSexDesc",
			"EM.RjwSexBoostLetdown", "EM.RjwSexAddsLactationBoost", "EM.RjwSexLactationBoostDeltaS"))
			return;
		SettingsUi.SectionHeader(list, "EM.SectionDesc_RJW");
		SettingsUi.Checkbox(list, filter, "EM.RjwLustFromNursing", ref EqualMilkingSettings.rjwLustFromNursingEnabled, "EM.RjwLustFromNursingDesc");
		SettingsUi.Checkbox(list, filter, "EM.RjwSexNeedLactatingBonus", ref EqualMilkingSettings.rjwSexNeedLactatingBonusEnabled, "EM.RjwSexNeedLactatingBonusDesc");
		SettingsUi.Checkbox(list, filter, "EM.RjwSexSatisfactionAfterNursing", ref EqualMilkingSettings.rjwSexSatisfactionAfterNursingEnabled, "EM.RjwSexSatisfactionAfterNursingDesc");
		float fert = EqualMilkingSettings.rjwLactationFertilityFactor;
		SettingsUi.Slider(list, filter, "EM.RjwLactationFertility", ref fert, new FloatRange(0f, 1f), 0.05f,
			labelFmt: v => "EM.RjwLactationFertility".Translate(v.ToStringPercent()));
		EqualMilkingSettings.rjwLactationFertilityFactor = fert;
		SettingsUi.Checkbox(list, filter, "EM.RjwLactatingInSexDesc", ref EqualMilkingSettings.rjwLactatingInSexDescriptionEnabled, "EM.RjwLactatingInSexDescDesc");
		SettingsUi.Checkbox(list, filter, "EM.RjwSexBoostLetdown", ref EqualMilkingSettings.rjwSexBoostLetdown, "EM.RjwSexBoostLetdownDesc");
		SettingsUi.Checkbox(list, filter, "EM.RjwSexAddsLactationBoost", ref EqualMilkingSettings.rjwSexAddsLactationBoost, "EM.RjwSexAddsLactationBoostDesc");
		if (EqualMilkingSettings.rjwSexAddsLactationBoost &&
		    SettingsUi.MatchesKeys(filter, "EM.RjwSexLactationBoostDeltaS", "EM.RjwSexAddsLactationBoost"))
		{
			Rect rDeltaS = list.GetRect(SettingsUi.Row);
			Widgets.Label(rDeltaS.LeftHalf(), "EM.RjwSexLactationBoostDeltaS".Translate(EqualMilkingSettings.rjwSexLactationBoostDeltaS.ToString("F2")));
			EqualMilkingSettings.rjwSexLactationBoostDeltaS = Widgets.HorizontalSlider(rDeltaS.RightHalf(), EqualMilkingSettings.rjwSexLactationBoostDeltaS, 0.05f, 0.5f, true);
			list.Gap(2f);
		}
	}
}
