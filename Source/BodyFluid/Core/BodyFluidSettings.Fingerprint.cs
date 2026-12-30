using System;

namespace BodyFluid.Core;

internal partial class BodyFluidSettings
{
    static int settingsHashBeforeDraw;
    static bool hasSettingsHashBeforeDraw;
    static int settingsHashAfterDraw;
    static bool hasSettingsHashAfterDraw;
    static bool presetAppliedThisFrame;

    internal static void NotePresetApplied()
    {
        presetAppliedThisFrame = true;
    }

    internal static void ForgetSettingsEditBaseline()
    {
        hasSettingsHashAfterDraw = false;
        hasSettingsHashBeforeDraw = false;
    }

    internal static void MarkPlaystyleCustom()
    {
        if (selectedPlaystylePreset == PlaystylePreset.None)
            return;
        fertilityUsesStageFactor = selectedPlaystylePreset == PlaystylePreset.Realistic;
        selectedPlaystylePreset = PlaystylePreset.None;
    }

    internal void BeginSettingsEditCheck()
    {
        presetAppliedThisFrame = false;
        int now = ComputeSettingsHash();
        if (hasSettingsHashAfterDraw && now != settingsHashAfterDraw)
        {
            MarkPlaystyleCustom();
        }
        settingsHashBeforeDraw = now;
        hasSettingsHashBeforeDraw = true;
    }

    internal void EndSettingsEditCheck()
    {
        int now = ComputeSettingsHash();
        if (!presetAppliedThisFrame
            && hasSettingsHashBeforeDraw
            && now != settingsHashBeforeDraw)
        {
            MarkPlaystyleCustom();
        }
        settingsHashAfterDraw = now;
        hasSettingsHashAfterDraw = true;
        presetAppliedThisFrame = false;
    }

    internal void MarkCustomIfBuffersChanged(int before)
    {
        if (ComputeSettingsHash() != before)
            MarkPlaystyleCustom();
    }

    /// <summary>只记录预设管辖的玩法与数值（零分配 HashCode）。菜单、桥接、种族表、基因和 ACI 不在此列。</summary>
    internal static int ComputeSettingsHash()
    {
        var hc = new HashCode();
        hc.Add(lactatingEfficiencyMultiplierPerStack);
        hc.Add(breastfeedTime);
        hc.Add(milkingWorkTotalBase);
        hc.Add(milkingCapacityFactor);
        hc.Add(breastfeedCapacityFactor);
        hc.Add(nutritionToEnergyFactor);
        hc.Add(lactationExtraNutritionBasis);
        hc.Add(reabsorbNutritionEnabled);
        hc.Add(reabsorbNutritionEfficiency);
        hc.Add(lactatingGainEnabled);
        hc.Add(lactatingGainCapModPercent);
        hc.Add(rjwBreastSizeEnabled);
        hc.Add(rjwBreastStorageRatio);
        hc.Add((int)breastFlowSizeMode);
        hc.Add(defaultFlowMultiplierForHumanlike);
        hc.Add(baselineMilkDurationDays);
        hc.Add(birthInducedMilkDurationDays);
        hc.Add(rjwLustFromNursingEnabled);
        hc.Add(rjwSexNeedLactatingBonusEnabled);
        hc.Add(rjwSexSatisfactionAfterNursingEnabled);
        hc.Add(rjwLactationFertilityFactor);
        hc.Add(rjwLactatingInSexDescriptionEnabled);
        hc.Add(rjwSexAddsLactationBoost);
        hc.Add(rjwSexLactationBoostDeltaS);
        hc.Add(rjwSexBoostLetdown);
        hc.Add(enableRjwBreastVisualSync);
        hc.Add(enableBreastAsymmetry);
        hc.Add(enableSexStretchMilkRelief);
        hc.Add(enableCumMilkPhysiologyLoop);
        hc.Add(enableLactationSocial);
        hc.Add(allowEmergencyWetNursing);
        hc.Add(enableMilkTheft);
        hc.Add((int)apparelOverflowMode);
        hc.Add(enableSlaveMilkingSuppression);
        hc.Add(enablePartnerJealousy);
        hc.Add(enableCelebrityMilkPremium);
        hc.Add(enableWeatherLactationMods);
        hc.Add(enableWarmMilkDrinkThought);
        hc.Add(allowAnimalMastitis);
        hc.Add(allowMastitis);
        hc.Add(mastitisBaseMtbDays);
        hc.Add(overFullnessRiskMultiplier);
        hc.Add(hygieneRiskMultiplier);
        hc.Add(allowToleranceAffectMilk);
        hc.Add(toleranceFlowImpactExponent);
        hc.Add(enableToleranceDynamic);
        hc.Add(toleranceDynamicMu);
        hc.Add(toleranceDynamicNu);
        hc.Add(mastitisMtbDaysMultiplierHumanlike);
        hc.Add(mastitisMtbDaysMultiplierAnimal);
        hc.Add(aiPreferHighFullnessTargets);
        hc.Add(enableFullPoolLetter);
        hc.Add(enablePressureFactor);
        hc.Add(pressureFactorPc);
        hc.Add(pressureFactorB);
        hc.Add(pressureFactorMin);
        hc.Add(enableLetdownReflex);
        hc.Add(enableBioTaijiResonance);
        hc.Add(letdownReflexDecayLambda);
        hc.Add(letdownReflexStimulusDeltaR);
        hc.Add(letdownReflexMin);
        hc.Add(letdownReflexBoostMultiplier);
        hc.Add(enableInflammationModel);
        hc.Add(inflammationAlpha);
        hc.Add(inflammationBeta);
        hc.Add(inflammationGamma);
        hc.Add(inflammationRho);
        hc.Add(inflammationCrit);
        hc.Add(lactationDecayInflammationEta);
        hc.Add(enableTissueAdaptation);
        hc.Add(adaptationTheta);
        hc.Add(adaptationOmega);
        hc.Add(adaptationCapMaxRatio);
        hc.Add(enableMilkQuality);
        hc.Add(milkQualityInflammationWeight);
        hc.Add(milkQualityProtectionFactor);
        hc.Add(Cumpilation_EnableCumflation);
        hc.Add(Cumpilation_GlobalCumflationModifier);
        hc.Add(Cumpilation_EnableStuffing);
        hc.Add(Cumpilation_GlobalStuffingModifier);
        hc.Add(Cumpilation_EnableBukkake);
        hc.Add(Cumpilation_GlobalBukkakeModifier);
        hc.Add(Cumpilation.Settings.EnableBukkakeFaceOverlay);
        hc.Add(Cumpilation.Settings.EnableBukkakeBodyOverlay);
        hc.Add(Cumpilation.Settings.BukkakeOverlayOpacity);
        hc.Add(Cumpilation_EnableFluidGatheringWhileCleaning);
        hc.Add(Cumpilation_MaxGatheringCheckDistance);
        hc.Add(Cumpilation_EnableProgressingConsumptionThoughts);
        hc.Add(Cumpilation_EnableOscillationMechanics);
        hc.Add(Cumpilation_EnableOscillationMechanicsForAnimals);
        hc.Add(CumpilationLeak_EnableFilthGeneration);
        hc.Add(CumpilationLeak_AutoDeflateMinSeverity);
        hc.Add(CumpilationLeak_AutoDeflateMaxDistance);
        hc.Add(CumpilationLeak_LeakMult);
        hc.Add(CumpilationLeak_LeakRate);
        hc.Add(CumpilationLeak_DeflateMult);
        hc.Add(CumpilationLeak_DeflateRate);
        return hc.ToHashCode();
    }
}
