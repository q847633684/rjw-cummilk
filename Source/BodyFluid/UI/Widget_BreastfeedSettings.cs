using BodyFluid.Core;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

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
        BodyFluidSettings.nutritionToEnergyFactor = ReadCommitted(bufferEnergy, BodyFluidSettings.nutritionToEnergyFactor, lastEnergy, 1f, 100f, belowMinUsesFallback: false);
        BodyFluidSettings.breastfeedTime = ReadCommitted(bufferTime, BodyFluidSettings.breastfeedTime, lastTime, 1f, 300f, belowMinUsesFallback: true);
        if (animalBreastfeed != null)
            animalBreastfeed.BabyAge = ReadCommitted(bufferAnimalBabyAge, animalBreastfeed.BabyAge, lastAnimalBabyAge, 0f, 0.2f, belowMinUsesFallback: false);
        if (mechanoidBreastfeed != null)
            mechanoidBreastfeed.BabyAge = ReadCommitted(bufferMechBabyAge, mechanoidBreastfeed.BabyAge, lastMechBabyAge, 0f, 99999f, belowMinUsesFallback: false);
        bufferEnergy = null;
        bufferTime = null;
        bufferAnimalBabyAge = null;
        bufferMechBabyAge = null;
        lastEnergy = float.NaN;
        lastTime = float.NaN;
        lastAnimalBabyAge = float.NaN;
        lastMechBabyAge = float.NaN;
    }

    static float ReadCommitted(string buffer, float current, float lastSynced, float min, float fallback, bool belowMinUsesFallback)
    {
        float value = current;
        bool liveStillMatchesBuffer = float.IsNaN(lastSynced) || Mathf.Approximately(current, lastSynced);
        if (liveStillMatchesBuffer
            && !string.IsNullOrWhiteSpace(buffer)
            && (float.TryParse(buffer, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsed)
                || float.TryParse(buffer, out parsed)))
        {
            value = parsed;
        }
        if (float.IsNaN(value) || float.IsInfinity(value))
            return fallback;
        if (belowMinUsesFallback && value <= 0f)
            return fallback;
        if (value < min)
            return min;
        return value;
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

        string overviewDesc = "BodyFluid.BreastfeedOverviewDesc".Translate();
        if (!string.IsNullOrEmpty(overviewDesc))
        {
            Rect tipRow = list.GetRect(22f);
            GUI.color = Color.gray;
            Widgets.LabelFit(tipRow, overviewDesc);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(tipRow, overviewDesc);
            list.Gap(4f);
        }

        SyncBuffer(ref bufferEnergy, ref lastEnergy, BodyFluidSettings.nutritionToEnergyFactor);
        string energyLabel = "(" + Lang.Join(Lang.Breastfeed, Lang.Mechanoid) + ")"
            + Lang.Join(Lang.Nutrition, "=>", Lang.Energy, Lang.StatFactor);
        Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), energyLabel,
            ref BodyFluidSettings.nutritionToEnergyFactor, ref bufferEnergy, 1f);
        lastEnergy = BodyFluidSettings.nutritionToEnergyFactor;
        list.Gap(2f);

        float basisOverview = BodyFluidSettings.lactationExtraNutritionBasis;
        SettingsUi.Slider(list.GetRect(SettingsUi.Row), ref basisOverview, new FloatRange(0f, 300f), 5f,
            "BodyFluid.LactationExtraNutritionFactor".Translate(BodyFluidSettings.lactationExtraNutritionBasis.ToString()));
        BodyFluidSettings.lactationExtraNutritionBasis = Mathf.RoundToInt(basisOverview);
        list.Gap(2f);

        Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "BodyFluid.ReabsorbNutritionEnabled".Translate(),
            ref BodyFluidSettings.reabsorbNutritionEnabled);
        list.Gap(2f);

        float effOverview = BodyFluidSettings.reabsorbNutritionEfficiency;
        SettingsUi.Slider(list.GetRect(SettingsUi.Row), ref effOverview, new FloatRange(0f, 1f), 0.05f,
            "BodyFluid.ReabsorbNutritionEfficiencyLabel".Translate((BodyFluidSettings.reabsorbNutritionEfficiency * 100f).ToString("F0") + "%"),
            enabled: BodyFluidSettings.reabsorbNutritionEnabled);
        if (effOverview != BodyFluidSettings.reabsorbNutritionEfficiency)
            BodyFluidSettings.reabsorbNutritionEfficiency = Mathf.Clamp01(effOverview);
        list.Gap(4f);

        SyncBuffer(ref bufferTime, ref lastTime, BodyFluidSettings.breastfeedTime);
        Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Breastfeed, Lang.Time),
            ref BodyFluidSettings.breastfeedTime, ref bufferTime, 0f);
        lastTime = BodyFluidSettings.breastfeedTime;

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
        Widgets.CheckboxLabeled(list.GetRect(SettingsUi.Row), "BodyFluid.AnimalAdultFemaleAlwaysLactating".Translate(), ref BodyFluidSettings.femaleAnimalAdultAlwaysLactating);
    }

    private void SetupMechanoid(Listing_Standard list, MechanoidBreastfeed breastfeed)
    {
        SetupBreastfeed(list, breastfeed);
        SyncBuffer(ref bufferMechBabyAge, ref lastMechBabyAge, breastfeed.BabyAge);
        Widgets.TextFieldNumericLabeled(list.GetRect(SettingsUi.Row), Lang.Join(Lang.Baby, Lang.Age).CapitalizeFirst(), ref breastfeed.BabyAge, ref bufferMechBabyAge, 0f);
        lastMechBabyAge = breastfeed.BabyAge;
    }
}
