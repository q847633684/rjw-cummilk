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
    float lastEnergy = float.NaN;
    float lastTime = float.NaN;
    float lastAnimalBabyAge = float.NaN;
    float lastMechBabyAge = float.NaN;

    public Widget_BreastfeedSettings(HumanlikeBreastfeed humanlikeBreastfeed, AnimalBreastfeed animalBreastfeed, MechanoidBreastfeed mechanoidBreastfeed)
    {
        this.humanlikeBreastfeed = humanlikeBreastfeed;
        this.animalBreastfeed = animalBreastfeed;
        this.mechanoidBreastfeed = mechanoidBreastfeed;
    }

    /// <summary>切页或关窗时收口哺乳页数字缓冲，并钳到可用范围。</summary>
    internal void CommitBuffers()
    {
        MilkCumSettings.nutritionToEnergyFactor = ReadCommitted(bufferEnergy, MilkCumSettings.nutritionToEnergyFactor, 1f, 100f, belowMinUsesFallback: false);
        MilkCumSettings.breastfeedTime = ReadCommitted(bufferTime, MilkCumSettings.breastfeedTime, 1f, 300f, belowMinUsesFallback: true);
        if (animalBreastfeed != null)
            animalBreastfeed.BabyAge = ReadCommitted(bufferAnimalBabyAge, animalBreastfeed.BabyAge, 0f, 0.2f, belowMinUsesFallback: false);
        if (mechanoidBreastfeed != null)
            mechanoidBreastfeed.BabyAge = ReadCommitted(bufferMechBabyAge, mechanoidBreastfeed.BabyAge, 0f, 99999f, belowMinUsesFallback: false);
        Resync(ref bufferEnergy, ref lastEnergy, MilkCumSettings.nutritionToEnergyFactor);
        Resync(ref bufferTime, ref lastTime, MilkCumSettings.breastfeedTime);
        if (animalBreastfeed != null)
            Resync(ref bufferAnimalBabyAge, ref lastAnimalBabyAge, animalBreastfeed.BabyAge);
        if (mechanoidBreastfeed != null)
            Resync(ref bufferMechBabyAge, ref lastMechBabyAge, mechanoidBreastfeed.BabyAge);
    }

    static float ReadCommitted(string buffer, float current, float min, float fallback, bool belowMinUsesFallback)
    {
        float value = current;
        if (!string.IsNullOrWhiteSpace(buffer)
            && (float.TryParse(buffer, out float parsed) || float.TryParse(buffer, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsed)))
        {
            value = parsed;
        }
        if (float.IsNaN(value) || float.IsInfinity(value))
            return fallback;
        if (value < min)
            return belowMinUsesFallback ? fallback : min;
        return value;
    }

    static void Resync(ref string buffer, ref float lastSynced, float value)
    {
        if (buffer == null)
            return;
        buffer = value.ToString();
        lastSynced = value;
    }

    /// <summary>外部改值（预设/重置）后重拉 buffer；玩家输入时 last 与 value 同步，不会打断编辑。</summary>
    static void SyncBuffer(ref string buffer, ref float lastSynced, float value)
    {
        if (buffer == null || float.IsNaN(lastSynced) || !Mathf.Approximately(lastSynced, value))
            buffer = value.ToString();
    }

    /// <summary>总览：营养→能量、泌乳饥饿、回吸收、哺乳时长（Listing 统一行距）。</summary>
    public void DrawOverview(Rect inRect)
    {
        var list = new Listing_Standard { maxOneColumn = true };
        list.Begin(inRect.ContractedBy(SettingsUi.PanePad));

        string overviewDesc = "MilkCum.BreastfeedOverviewDesc".Translate();
        if (!string.IsNullOrEmpty(overviewDesc))
        {
            Rect tipRow = list.GetRect(22f);
            GUI.color = Color.gray;
            Widgets.LabelFit(tipRow, overviewDesc);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(tipRow, overviewDesc);
            list.Gap(4f);
        }

        SyncBuffer(ref bufferEnergy, ref lastEnergy, MilkCumSettings.nutritionToEnergyFactor);
        string energyLabel = "(" + Lang.Join(Lang.Breastfeed, Lang.Mechanoid) + ")"
            + Lang.Join(Lang.Nutrition, "=>", Lang.Energy, Lang.StatFactor);
        Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), energyLabel,
            ref MilkCumSettings.nutritionToEnergyFactor, ref bufferEnergy, 1f);
        lastEnergy = MilkCumSettings.nutritionToEnergyFactor;
        list.Gap(2f);

        float basisOverview = MilkCumSettings.lactationExtraNutritionBasis;
        SettingsUi.Slider(list.GetRect(SettingsUi.Row), ref basisOverview, new FloatRange(0f, 300f), 5f,
            "MilkCum.LactationExtraNutritionFactor".Translate(MilkCumSettings.lactationExtraNutritionBasis.ToString()));
        MilkCumSettings.lactationExtraNutritionBasis = Mathf.RoundToInt(basisOverview);
        list.Gap(2f);

        Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "MilkCum.ReabsorbNutritionEnabled".Translate(),
            ref MilkCumSettings.reabsorbNutritionEnabled);
        list.Gap(2f);

        float effOverview = MilkCumSettings.reabsorbNutritionEfficiency;
        SettingsUi.Slider(list.GetRect(SettingsUi.Row), ref effOverview, new FloatRange(0f, 1f), 0.05f,
            "MilkCum.ReabsorbNutritionEfficiencyLabel".Translate((MilkCumSettings.reabsorbNutritionEfficiency * 100f).ToString("F0") + "%"),
            enabled: MilkCumSettings.reabsorbNutritionEnabled);
        if (effOverview != MilkCumSettings.reabsorbNutritionEfficiency)
            MilkCumSettings.reabsorbNutritionEfficiency = Mathf.Clamp01(effOverview);
        list.Gap(4f);

        SyncBuffer(ref bufferTime, ref lastTime, MilkCumSettings.breastfeedTime);
        Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Breastfeed, Lang.Time),
            ref MilkCumSettings.breastfeedTime, ref bufferTime, 1f);
        lastTime = MilkCumSettings.breastfeedTime;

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
        SyncBuffer(ref bufferAnimalBabyAge, ref lastAnimalBabyAge, breastfeed.BabyAge);
        Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Baby, Lang.Age).CapitalizeFirst(), ref breastfeed.BabyAge, ref bufferAnimalBabyAge, 0f);
        lastAnimalBabyAge = breastfeed.BabyAge;
        list.Gap(1f);
        Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "MilkCum.AnimalAdultFemaleAlwaysLactating".Translate(), ref MilkCumSettings.femaleAnimalAdultAlwaysLactating);
    }

    private void SetupMechanoid(Listing_Standard list, MechanoidBreastfeed breastfeed)
    {
        SetupBreastfeed(list, breastfeed);
        SyncBuffer(ref bufferMechBabyAge, ref lastMechBabyAge, breastfeed.BabyAge);
        Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Baby, Lang.Age).CapitalizeFirst(), ref breastfeed.BabyAge, ref bufferMechBabyAge, 0f);
        lastMechBabyAge = breastfeed.BabyAge;
    }
}
