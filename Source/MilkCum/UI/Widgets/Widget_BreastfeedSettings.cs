using MilkCum.Core.Settings;
using MilkCum.Core.Utils;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>哺乳营养设置（种族互哺矩阵已删，who-gate 见产主指定）。</summary>
public class Widget_BreastfeedSettings
{
	private Vector2 _scrollBreastfeedSystem = Vector2.zero;
	private float _bfSystemScrollExtra;

	public void DrawBreastfeedSystemFull(Rect inRect)
	{
		inRect = inRect.ContractedBy(16f);
		SettingsWidgets.DrawScrollable(inRect, ref _scrollBreastfeedSystem, ref _bfSystemScrollExtra, DrawContent);
	}

	private float DrawContent(Rect content)
	{
		var list = SettingsWidgets.BeginListing(content, twoColumn: false);

		GUI.color = Color.gray;
		list.Label("EM.BreastfeedNutritionOnlyDesc".Translate());
		GUI.color = Color.white;
		list.Gap(6f);

		SettingsWidgets.CheckboxLabeledWithTip(list,
			"EM.SeekBoobfeedEnabled",
			"EM.SeekBoobfeedEnabledDesc",
			ref MilkCumSettings.seekBoobfeedEnabled);

		SettingsWidgets.SectionHeading(list, "EM.UISection.NutritionBasics", gapBefore: 6f);
		SettingsWidgets.ResetPageButton(list, SettingsPageDefaults.ResetNutrition);
		list.Gap(4f);

		string buffer = MilkCumSettings.nutritionToEnergyFactor.ToString();
		string mechLabel = "(" + Lang.Join(Lang.Breastfeed, Lang.Mechanoid) + ")" + Lang.Join(Lang.Nutrition, "=>", Lang.Energy, Lang.StatFactor);
		Rect fieldRect = list.GetRect(30f);
		Widgets.TextFieldNumericLabeled(fieldRect, mechLabel, ref MilkCumSettings.nutritionToEnergyFactor, ref buffer, 1f);

		MilkCumSettings.milkNutritionPerPoolUnit = SettingsWidgets.SliderLabeled(
			list,
			"EM.MilkNutritionPerPoolUnit".Translate((MilkCumSettings.milkNutritionPerPoolUnit * 100f).ToString("F0") + "%"),
			MilkCumSettings.milkNutritionPerPoolUnit, 0.02f, 1f);

		MilkCumSettings.lactationCostEfficiency = SettingsWidgets.SliderLabeled(
			list,
			"EM.LactationCostEfficiency".Translate((MilkCumSettings.lactationCostEfficiency * 100f).ToString("F0") + "%"),
			MilkCumSettings.lactationCostEfficiency, 0.3f, 1.5f);

		float basisF = MilkCumSettings.lactationExtraNutritionBasis;
		basisF = SettingsWidgets.SliderLabeled(
			list,
			"EM.LactationExtraNutritionBasis".Translate(((int)basisF).ToString()),
			basisF, 0f, 300f);
		MilkCumSettings.lactationExtraNutritionBasis = Mathf.RoundToInt(basisF);

		list.End();
		return list.CurHeight;
	}
}
