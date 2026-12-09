using MilkCum.Core;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class Widget_BreastfeedSettings
{
	private readonly HumanlikeBreastfeed humanlikeBreastfeed;
	private readonly AnimalBreastfeed animalBreastfeed;
	private readonly MechanoidBreastfeed mechanoidBreastfeed;
	string bufferEnergy;
	string bufferTime;
	string bufferAnimalBabyAge;
	string bufferMechBabyAge;

	public Widget_BreastfeedSettings(HumanlikeBreastfeed humanlikeBreastfeed, AnimalBreastfeed animalBreastfeed, MechanoidBreastfeed mechanoidBreastfeed)
	{
		this.humanlikeBreastfeed = humanlikeBreastfeed;
		this.animalBreastfeed = animalBreastfeed;
		this.mechanoidBreastfeed = mechanoidBreastfeed;
	}

	/// <summary>总览：营养→能量、泌乳饥饿、回吸收、哺乳时长（Listing 统一行距）。</summary>
	public void DrawOverview(Rect inRect)
	{
		var list = new Listing_Standard { maxOneColumn = true };
		list.Begin(inRect.ContractedBy(SettingsUi.PanePad));

		string overviewDesc = "EM.BreastfeedOverviewDesc".Translate();
		if (!string.IsNullOrEmpty(overviewDesc))
		{
			Rect tipRow = list.GetRect(22f);
			GUI.color = Color.gray;
			Widgets.LabelFit(tipRow, overviewDesc);
			GUI.color = Color.white;
			TooltipHandler.TipRegion(tipRow, overviewDesc);
			list.Gap(4f);
		}

		bufferEnergy ??= EqualMilkingSettings.nutritionToEnergyFactor.ToString();
		string energyLabel = "(" + Lang.Join(Lang.Breastfeed, Lang.Mechanoid) + ")"
			+ Lang.Join(Lang.Nutrition, "=>", Lang.Energy, Lang.StatFactor);
		Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), energyLabel,
			ref EqualMilkingSettings.nutritionToEnergyFactor, ref bufferEnergy, 1f);
		list.Gap(2f);

		float basisOverview = EqualMilkingSettings.lactationExtraNutritionBasis;
		Widgets.HorizontalSlider(list.GetRect(SettingsUi.Row), ref basisOverview, new FloatRange(0f, 300f),
			"EM.LactationExtraNutritionFactor".Translate(EqualMilkingSettings.lactationExtraNutritionBasis.ToString()), 5f);
		EqualMilkingSettings.lactationExtraNutritionBasis = Mathf.RoundToInt(basisOverview);
		list.Gap(2f);

		Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "EM.ReabsorbNutritionEnabled".Translate(),
			ref EqualMilkingSettings.reabsorbNutritionEnabled);
		list.Gap(2f);

		float effOverview = EqualMilkingSettings.reabsorbNutritionEfficiency;
		Widgets.HorizontalSlider(list.GetRect(SettingsUi.Row), ref effOverview, new FloatRange(0f, 1f),
			"EM.ReabsorbNutritionEfficiencyLabel".Translate((EqualMilkingSettings.reabsorbNutritionEfficiency * 100f).ToString("F0") + "%"), 0.05f);
		EqualMilkingSettings.reabsorbNutritionEfficiency = Mathf.Clamp01(effOverview);
		list.Gap(4f);

		bufferTime ??= EqualMilkingSettings.breastfeedTime.ToString();
		Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Breastfeed, Lang.Time),
			ref EqualMilkingSettings.breastfeedTime, ref bufferTime, 1f);

		list.End();
	}

	/// <summary>子 Tab：0=人形，1=动物，2=机械族。</summary>
	public void DrawTab(Rect inRect, int index)
	{
		var list = new Listing_Standard { maxOneColumn = true };
		list.Begin(inRect.ContractedBy(SettingsUi.PanePad));
		if (index == 0)
			SetupHumanlike(list, humanlikeBreastfeed);
		else if (index == 1)
			SetupAnimal(list, animalBreastfeed);
		else if (index == 2)
			SetupMechanoid(list, mechanoidBreastfeed);
		list.End();
	}

	private static void SetupBreastfeed(Listing_Standard list, Breastfeed breastfeed)
	{
		Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Allow, Lang.Breastfeed), ref breastfeed.AllowBreastfeeding);
		list.Gap(1f);
		if (!breastfeed.AllowBreastfeeding)
			return;
		Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "  " + Lang.Join(Lang.Breastfeed, Lang.Colonist), ref breastfeed.BreastfeedHumanlike);
		list.Gap(1f);
		Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "  " + Lang.Join(Lang.Breastfeed, Lang.Animal), ref breastfeed.BreastfeedAnimal);
		list.Gap(1f);
		Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "  " + Lang.Join(Lang.Breastfeed, Lang.Mechanoid), ref breastfeed.BreastfeedMechanoid);
		list.Gap(1f);
	}

	private static void SetupHumanlike(Listing_Standard list, HumanlikeBreastfeed breastfeed)
	{
		SetupBreastfeed(list, breastfeed);
		if (!breastfeed.AllowBreastfeeding)
			return;
		Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "  " + Lang.Join(Lang.Overseer, Lang.Breastfeed, Lang.Mechanoid), ref breastfeed.OverseerBreastfeed);
	}

	private void SetupAnimal(Listing_Standard list, AnimalBreastfeed breastfeed)
	{
		SetupBreastfeed(list, breastfeed);
		bufferAnimalBabyAge ??= breastfeed.BabyAge.ToString();
		Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Baby, Lang.Age).CapitalizeFirst(), ref breastfeed.BabyAge, ref bufferAnimalBabyAge, 0f);
		list.Gap(1f);
		Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "EM.AnimalAdultFemaleAlwaysLactating".Translate(), ref EqualMilkingSettings.femaleAnimalAdultAlwaysLactating);
	}

	private void SetupMechanoid(Listing_Standard list, MechanoidBreastfeed breastfeed)
	{
		SetupBreastfeed(list, breastfeed);
		bufferMechBabyAge ??= breastfeed.BabyAge.ToString();
		Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Baby, Lang.Age).CapitalizeFirst(), ref breastfeed.BabyAge, ref bufferMechBabyAge, 0f);
	}
}
