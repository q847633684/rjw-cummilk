using System.Globalization;
using System.Text;

namespace BodyFluid.Core;

internal partial class BodyFluidSettings
{
    static string settingsFingerprintBeforeDraw;
    static string settingsFingerprintAfterDraw;
    static bool presetAppliedThisFrame;

    internal static void NotePresetApplied()
    {
        presetAppliedThisFrame = true;
    }

    internal static void ForgetSettingsEditBaseline()
    {
        settingsFingerprintAfterDraw = null;
        settingsFingerprintBeforeDraw = null;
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
        if (settingsFingerprintAfterDraw != null
            && CaptureSettingsFingerprint() != settingsFingerprintAfterDraw)
        {
            MarkPlaystyleCustom();
        }
        settingsFingerprintBeforeDraw = CaptureSettingsFingerprint();
    }

    internal void EndSettingsEditCheck()
    {
        string now = CaptureSettingsFingerprint();
        if (!presetAppliedThisFrame
            && settingsFingerprintBeforeDraw != null
            && now != settingsFingerprintBeforeDraw)
        {
            MarkPlaystyleCustom();
        }
        settingsFingerprintAfterDraw = CaptureSettingsFingerprint();
        presetAppliedThisFrame = false;
    }

    internal void MarkCustomIfBuffersChanged(string before)
    {
        if (before != null && CaptureSettingsFingerprint() != before)
            MarkPlaystyleCustom();
    }

    /// <summary>只记录预设管辖的玩法与数值。菜单、桥接、种族表、基因和 ACI 不在此列。</summary>
    internal static string CaptureSettingsFingerprint()
    {
        var sb = new StringBuilder(2048);
        void B(bool v) => sb.Append(v ? '1' : '0').Append('|');
        void F(float v) => sb.Append(v.ToString("R", CultureInfo.InvariantCulture)).Append('|');
        void I(int v) => sb.Append(v.ToString(CultureInfo.InvariantCulture)).Append('|');

        F(lactatingEfficiencyMultiplierPerStack);
        F(breastfeedTime);
        F(milkingWorkTotalBase);
        F(milkingCapacityFactor);
        F(breastfeedCapacityFactor);
        F(nutritionToEnergyFactor);
        I(lactationExtraNutritionBasis);
        B(reabsorbNutritionEnabled);
        F(reabsorbNutritionEfficiency);
        B(lactatingGainEnabled);
        F(lactatingGainCapModPercent);
        B(rjwBreastSizeEnabled);
        F(rjwBreastStorageRatio);
        I((int)breastFlowSizeMode);
        F(defaultFlowMultiplierForHumanlike);
        F(baselineMilkDurationDays);
        F(birthInducedMilkDurationDays);
        B(rjwLustFromNursingEnabled);
        B(rjwSexNeedLactatingBonusEnabled);
        B(rjwSexSatisfactionAfterNursingEnabled);
        F(rjwLactationFertilityFactor);
        B(rjwLactatingInSexDescriptionEnabled);
        B(rjwSexAddsLactationBoost);
        F(rjwSexLactationBoostDeltaS);
        B(rjwSexBoostLetdown);
        B(enableRjwBreastVisualSync);
        B(enableBreastAsymmetry);
        B(enableSexStretchMilkRelief);
        B(enableCumMilkPhysiologyLoop);
        B(enableLactationSocial);
        B(allowEmergencyWetNursing);
        B(enableMilkTheft);
        I((int)apparelOverflowMode);
        B(enableSlaveMilkingSuppression);
        B(enablePartnerJealousy);
        B(enableCelebrityMilkPremium);
        B(enableWeatherLactationMods);
        B(enableWarmMilkDrinkThought);
        B(allowAnimalMastitis);
        B(allowMastitis);
        F(mastitisBaseMtbDays);
        F(overFullnessRiskMultiplier);
        F(hygieneRiskMultiplier);
        B(allowToleranceAffectMilk);
        F(toleranceFlowImpactExponent);
        B(enableToleranceDynamic);
        F(toleranceDynamicMu);
        F(toleranceDynamicNu);
        F(mastitisMtbDaysMultiplierHumanlike);
        F(mastitisMtbDaysMultiplierAnimal);
        B(aiPreferHighFullnessTargets);
        B(enableFullPoolLetter);
        B(enablePressureFactor);
        F(pressureFactorPc);
        F(pressureFactorB);
        F(pressureFactorMin);
        B(enableLetdownReflex);
        B(enableBioTaijiResonance);
        F(letdownReflexDecayLambda);
        F(letdownReflexStimulusDeltaR);
        F(letdownReflexMin);
        F(letdownReflexBoostMultiplier);
        B(enableInflammationModel);
        F(inflammationAlpha);
        F(inflammationBeta);
        F(inflammationGamma);
        F(inflammationRho);
        F(inflammationCrit);
        F(lactationDecayInflammationEta);
        B(enableTissueAdaptation);
        F(adaptationTheta);
        F(adaptationOmega);
        F(adaptationCapMaxRatio);
        B(enableMilkQuality);
        F(milkQualityInflammationWeight);
        F(milkQualityProtectionFactor);
        B(Cumpilation_EnableCumflation);
        F(Cumpilation_GlobalCumflationModifier);
        B(Cumpilation_EnableStuffing);
        F(Cumpilation_GlobalStuffingModifier);
        B(Cumpilation_EnableBukkake);
        F(Cumpilation_GlobalBukkakeModifier);
        B(Cumpilation.Settings.EnableBukkakeFaceOverlay);
        B(Cumpilation.Settings.EnableBukkakeBodyOverlay);
        F(Cumpilation.Settings.BukkakeOverlayOpacity);
        B(Cumpilation_EnableFluidGatheringWhileCleaning);
        F(Cumpilation_MaxGatheringCheckDistance);
        B(Cumpilation_EnableProgressingConsumptionThoughts);
        B(Cumpilation_EnableOscillationMechanics);
        B(Cumpilation_EnableOscillationMechanicsForAnimals);
        B(CumpilationLeak_EnableFilthGeneration);
        F(CumpilationLeak_AutoDeflateMinSeverity);
        F(CumpilationLeak_AutoDeflateMaxDistance);
        F(CumpilationLeak_LeakMult);
        F(CumpilationLeak_LeakRate);
        F(CumpilationLeak_DeflateMult);
        F(CumpilationLeak_DeflateRate);
        return sb.ToString();
    }
}
