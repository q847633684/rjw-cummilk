using MilkCum.Core;
using MilkCum.Core.Settings;
using UnityEngine;
using Verse;

using static MilkCum.Core.Constants.Constants;

namespace MilkCum.UI;

public class Widget_BreastfeedSettings
{
	private Vector2 _scrollBreastfeedSystem = Vector2.zero;
	private float _bfSystemScrollExtra;

	/// <summary>营养→能量、额外饥饿、回缩吸收：本页为唯一编辑入口。</summary>
	private static void DrawNutritionEnergyBlock(ref Rect inRect)
	{
		if (Widgets.ButtonText(new Rect(inRect.x, inRect.y, Mathf.Min(220f, inRect.width), 28f), "EM.ResetPageDefaults".Translate()))
			SettingsPageDefaults.ResetNutrition();
		inRect.y += 32f;
		string buffer = MilkCumSettings.nutritionToEnergyFactor.ToString();
		Widgets.TextFieldNumericLabeled(new Rect(inRect.x, inRect.y, inRect.width, UNIT_SIZE), "(" + Lang.Join(Lang.Breastfeed, Lang.Mechanoid) + ")" + Lang.Join(Lang.Nutrition, "=>", Lang.Energy, Lang.StatFactor), ref MilkCumSettings.nutritionToEnergyFactor, ref buffer, 1f);
		inRect.y += UNIT_SIZE;
		float densityF = MilkCumSettings.milkNutritionPerPoolUnit;
		Widgets.HorizontalSlider(new Rect(inRect.x, inRect.y, inRect.width, UNIT_SIZE), ref densityF, new FloatRange(0.02f, 1f),
			"EM.MilkNutritionPerPoolUnit".Translate((MilkCumSettings.milkNutritionPerPoolUnit * 100f).ToString("F0") + "%"), 0.01f);
		MilkCumSettings.milkNutritionPerPoolUnit = Mathf.Clamp(densityF, 0.02f, 1f);
		inRect.y += UNIT_SIZE;
		float costEffF = MilkCumSettings.lactationCostEfficiency;
		Widgets.HorizontalSlider(new Rect(inRect.x, inRect.y, inRect.width, UNIT_SIZE), ref costEffF, new FloatRange(0.3f, 1.5f),
			"EM.LactationCostEfficiency".Translate((MilkCumSettings.lactationCostEfficiency * 100f).ToString("F0") + "%"), 0.05f);
		MilkCumSettings.lactationCostEfficiency = Mathf.Clamp(costEffF, 0.3f, 1.5f);
		inRect.y += UNIT_SIZE;
		float basisF = MilkCumSettings.lactationExtraNutritionBasis;
		Widgets.HorizontalSlider(new Rect(inRect.x, inRect.y, inRect.width, UNIT_SIZE), ref basisF, new FloatRange(0f, 300f), "EM.LactationExtraNutritionFactor".Translate(MilkCumSettings.lactationExtraNutritionBasis.ToString()), 5f);
		MilkCumSettings.lactationExtraNutritionBasis = Mathf.RoundToInt(basisF);
		inRect.y += UNIT_SIZE;
		Widgets.CheckboxLabeled(new Rect(inRect.x, inRect.y, inRect.width, UNIT_SIZE), "EM.ReabsorbNutritionEnabled".Translate(), ref MilkCumSettings.reabsorbNutritionEnabled);
		inRect.y += UNIT_SIZE;
		float effF = MilkCumSettings.reabsorbNutritionEfficiency;
		Widgets.HorizontalSlider(new Rect(inRect.x, inRect.y, inRect.width, UNIT_SIZE), ref effF, new FloatRange(0f, 1f), "EM.ReabsorbNutritionEfficiencyLabel".Translate((MilkCumSettings.reabsorbNutritionEfficiency * 100f).ToString("F0") + "%"), 0.05f);
		MilkCumSettings.reabsorbNutritionEfficiency = Mathf.Clamp01(effF);
		inRect.y += UNIT_SIZE;
	}

	/// <summary>专业级「哺乳系统」一页：总览说明 + 营养→能量/回缩 + 人形/动物/机械三类设置（可滚动）。</summary>
	public void DrawBreastfeedSystemFull(Rect inRect)
	{
		MilkCumSettings.EnsureBreastfeedSettingsObjects();
		inRect = inRect.ContractedBy(UNIT_SIZE / 2);
		SettingsWidgets.DrawScrollable(inRect, ref _scrollBreastfeedSystem, ref _bfSystemScrollExtra,
			c => DrawBreastfeedSystemFullInner(c.width, c.height));
	}

	private float DrawBreastfeedSystemFullInner(float contentWidth, float contentHeightBudget)
	{
		Rect contentRect = new Rect(0f, 0f, contentWidth, contentHeightBudget);
		float y = 0f;
		string overviewDesc = "EM.BreastfeedOverviewDesc".Translate();
		if (!string.IsNullOrEmpty(overviewDesc))
		{
			GUI.color = Color.gray;
			Widgets.Label(new Rect(0f, y, contentWidth, UNIT_SIZE * 2), overviewDesc);
			GUI.color = Color.white;
			y += UNIT_SIZE * 2;
		}
		Widgets.CheckboxLabeled(new Rect(0f, y, contentWidth, UNIT_SIZE), "EM.SeekBoobfeedEnabled".Translate(), ref MilkCumSettings.seekBoobfeedEnabled);
		TooltipHandler.TipRegion(new Rect(0f, y, contentWidth, UNIT_SIZE), "EM.SeekBoobfeedEnabledDesc".Translate());
		y += UNIT_SIZE;
		Rect nutritionRect = new Rect(0f, y, contentWidth, 300f);
		DrawNutritionEnergyBlock(ref nutritionRect);
		y = nutritionRect.y + UNIT_SIZE * 2;
		GUI.color = Color.gray;
		Widgets.Label(new Rect(0f, y, contentWidth, UNIT_SIZE), Lang.Colonist.CapitalizeFirst());
		GUI.color = Color.white;
		y += UNIT_SIZE;
		SetupHumanlike(contentRect, ref y, MilkCumSettings.humanlikeBreastfeed);
		y += UNIT_SIZE * 2;
		GUI.color = Color.gray;
		Widgets.Label(new Rect(0f, y, contentWidth, UNIT_SIZE), Lang.Animal.CapitalizeFirst());
		GUI.color = Color.white;
		y += UNIT_SIZE;
		SetupAnimal(contentRect, ref y, MilkCumSettings.animalBreastfeed);
		y += UNIT_SIZE * 2;
		GUI.color = Color.gray;
		Widgets.Label(new Rect(0f, y, contentWidth, UNIT_SIZE), Lang.Mechanoid.CapitalizeFirst());
		GUI.color = Color.white;
		y += UNIT_SIZE;
		SetupMechanoid(contentRect, ref y, MilkCumSettings.mechanoidBreastfeed);
		return y;
	}

	private void SetupBreastfeed(Rect inRect, ref float y_Offset, Breastfeed breastfeed)
	{
		Widgets.CheckboxLabeled(new Rect(inRect.x, y_Offset, inRect.width, UNIT_SIZE), Lang.Join(Lang.Allow, Lang.Breastfeed), ref breastfeed.AllowBreastfeeding);
		y_Offset += UNIT_SIZE;
		if (!breastfeed.AllowBreastfeeding) { return; }
		Widgets.CheckboxLabeled(new Rect(inRect.x + UNIT_SIZE, y_Offset, inRect.width, UNIT_SIZE), Lang.Join(Lang.Breastfeed, Lang.Colonist), ref breastfeed.BreastfeedHumanlike);
		y_Offset += UNIT_SIZE;
		Widgets.CheckboxLabeled(new Rect(inRect.x + UNIT_SIZE, y_Offset, inRect.width, UNIT_SIZE), Lang.Join(Lang.Breastfeed, Lang.Animal), ref breastfeed.BreastfeedAnimal);
		y_Offset += UNIT_SIZE;
		Widgets.CheckboxLabeled(new Rect(inRect.x + UNIT_SIZE, y_Offset, inRect.width, UNIT_SIZE), Lang.Join(Lang.Breastfeed, Lang.Mechanoid), ref breastfeed.BreastfeedMechanoid);
		y_Offset += UNIT_SIZE;
	}

	private void SetupHumanlike(Rect inRect, ref float y_Offset, HumanlikeBreastfeed breastfeed)
	{
		SetupBreastfeed(inRect, ref y_Offset, breastfeed);
		if (!breastfeed.AllowBreastfeeding) return;
		Widgets.CheckboxLabeled(new Rect(inRect.x + UNIT_SIZE, y_Offset, inRect.width, UNIT_SIZE), Lang.Join(Lang.Overseer, Lang.Breastfeed, Lang.Mechanoid), ref breastfeed.OverseerBreastfeed);
		y_Offset += UNIT_SIZE;
	}

	private void SetupAnimal(Rect inRect, ref float y_Offset, AnimalBreastfeed breastfeed)
	{
		SetupBreastfeed(inRect, ref y_Offset, breastfeed);
		string buffer = breastfeed.BabyAge.ToString();
		Widgets.TextFieldNumericLabeled(new Rect(inRect.x, y_Offset, inRect.width, UNIT_SIZE), Lang.Join(Lang.Baby, Lang.Age).CapitalizeFirst(), ref breastfeed.BabyAge, ref buffer, 0f);
		y_Offset += UNIT_SIZE;
		Widgets.CheckboxLabeled(new Rect(inRect.x, y_Offset, inRect.width, UNIT_SIZE), "EM.AnimalAdultFemaleAlwaysLactating".Translate(), ref MilkCumSettings.femaleAnimalAdultAlwaysLactating);
		y_Offset += UNIT_SIZE;
	}

	private void SetupMechanoid(Rect inRect, ref float y_Offset, MechanoidBreastfeed breastfeed)
	{
		SetupBreastfeed(inRect, ref y_Offset, breastfeed);
		string buffer = breastfeed.BabyAge.ToString();
		Widgets.TextFieldNumericLabeled(new Rect(inRect.x, y_Offset, inRect.width, UNIT_SIZE), Lang.Join(Lang.Baby, Lang.Age).CapitalizeFirst(), ref breastfeed.BabyAge, ref buffer, 0f);
		y_Offset += UNIT_SIZE;
	}
}
