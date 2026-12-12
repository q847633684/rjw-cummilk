using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MilkCum.Milk.Data;
using Verse;

namespace MilkCum.Core;

internal partial class EqualMilkingSettings
{
    static string settingsFingerprintBeforeDraw;
    static string settingsFingerprintAfterDraw;
    static Dictionary<string, string> raceMilkBeforeDraw;
    static Dictionary<string, string> milkTagsBeforeDraw;
    static bool presetAppliedThisFrame;

    internal static void NotePresetApplied()
    {
        presetAppliedThisFrame = true;
    }

    internal static void ForgetSettingsEditBaseline()
    {
        settingsFingerprintAfterDraw = null;
        settingsFingerprintBeforeDraw = null;
        raceMilkBeforeDraw = null;
        milkTagsBeforeDraw = null;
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
            && (CaptureSettingsFingerprint() != settingsFingerprintAfterDraw
                || RaceTablesChangedSince(raceMilkBeforeDraw, milkTagsBeforeDraw, ignoreDefaultInserts: true)))
        {
            MarkPlaystyleCustom();
        }
        settingsFingerprintBeforeDraw = CaptureSettingsFingerprint();
        raceMilkBeforeDraw = CaptureRaceMilk();
        milkTagsBeforeDraw = CaptureMilkTags();
    }

    internal void EndSettingsEditCheck()
    {
        string now = CaptureSettingsFingerprint();
        if (!presetAppliedThisFrame
            && settingsFingerprintBeforeDraw != null
            && (now != settingsFingerprintBeforeDraw
                || RaceTablesChangedSince(raceMilkBeforeDraw, milkTagsBeforeDraw, ignoreDefaultInserts: true)))
        {
            MarkPlaystyleCustom();
        }
        settingsFingerprintAfterDraw = CaptureSettingsFingerprint();
        raceMilkBeforeDraw = CaptureRaceMilk();
        milkTagsBeforeDraw = CaptureMilkTags();
        presetAppliedThisFrame = false;
    }

    internal void MarkCustomIfBuffersChanged(string before)
    {
        if (before != null && CaptureSettingsFingerprint() != before)
            MarkPlaystyleCustom();
    }

    internal static string CaptureSettingsFingerprint()
    {
        var sb = new StringBuilder(2048);
        void B(bool v) => sb.Append(v ? '1' : '0').Append('|');
        void F(float v) => sb.Append(v.ToString("R", CultureInfo.InvariantCulture)).Append('|');
        void I(int v) => sb.Append(v.ToString(CultureInfo.InvariantCulture)).Append('|');
        void S(string v) => sb.Append(v ?? "").Append('|');

        F(lactatingEfficiencyMultiplierPerStack);
        F(breastfeedTime);
        F(milkingWorkTotalBase);
        F(milkingCapacityFactor);
        F(breastfeedCapacityFactor);
        B(femaleAnimalAdultAlwaysLactating);
        B(showMechOptions);
        B(showColonistOptions);
        B(showSlaveOptions);
        B(showPrisonerOptions);
        B(showAnimalOptions);
        B(showMiscOptions);
        B(forceChineseKinshipLabels);
        F(nutritionToEnergyFactor);
        I(lactationExtraNutritionBasis);
        B(reabsorbNutritionEnabled);
        F(reabsorbNutritionEfficiency);
        B(lactatingGainEnabled);
        F(lactatingGainCapModPercent);
        B(rjwBreastSizeEnabled);
        F(rjwBreastCapacityCoefficient);
        B(rjwLustFromNursingEnabled);
        B(rjwSexNeedLactatingBonusEnabled);
        B(rjwSexSatisfactionAfterNursingEnabled);
        F(rjwLactationFertilityFactor);
        B(rjwLactatingInSexDescriptionEnabled);
        B(rjwSexAddsLactationBoost);
        F(rjwSexLactationBoostDeltaS);
        B(rjwSexBoostLetdown);
        B(allowAnimalMastitis);
        B(enableMilkingPrivacyBridge);
        B(enableMenstruationFlowBridge);
        B(enableMenstruationMilkBridge);
        B(enableMenstruationFluidsBridge);
        B(enableMenstruationWashCumflationDrain);
        B(enableDeflateDrainMenstrualCums);
        B(enableGonadzEstrogenFlowBridge);
        B(enableSexperienceMilkingXp);
        B(enableQuirksLactationBridge);
        B(enableHotSpringHygieneBonus);
        B(useDubsBadHygieneForMastitis);
        B(enableDbhThirstBladder);
        B(enableDbhHotSpringDeep);
        B(enableDbhHygieneFeedback);
        B(enableDbhSewagePush);
        B(enableBuiltInPipeSystem);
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
        S(overflowFilthDefName);
        F(baselineMilkDurationDays);
        F(birthInducedMilkDurationDays);
        B(aiPreferHighFullnessTargets);
        AppendStrings(sb, raceCanAlwaysLactate);
        AppendStrings(sb, raceCannotLactate);
        F(defaultFlowMultiplierForHumanlike);
        B(enablePressureFactor);
        F(pressureFactorPc);
        F(pressureFactorB);
        F(pressureFactorMin);
        B(enableLetdownReflex);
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
        B(enableCumMilkPhysiologyLoop);
        B(enableLactationSocial);
        B(allowEmergencyWetNursing);
        B(enableMilkTheft);
        F(milkQualityInflammationWeight);
        F(milkQualityProtectionFactor);
        B(enableFullPoolLetter);
        AppendBreastfeed(sb, humanlikeBreastfeed);
        B(humanlikeBreastfeed != null && humanlikeBreastfeed.OverseerBreastfeed);
        AppendBreastfeed(sb, animalBreastfeed);
        F(animalBreastfeed?.BabyAge ?? 0f);
        AppendBreastfeed(sb, mechanoidBreastfeed);
        F(mechanoidBreastfeed?.BabyAge ?? 0f);
        AppendGenes(sb);
        AppendRaceDrug(sb);
        B(Cumpilation_EnableCumflation);
        F(Cumpilation_GlobalCumflationModifier);
        B(Cumpilation_EnableStuffing);
        F(Cumpilation_GlobalStuffingModifier);
        B(Cumpilation_EnableBukkake);
        F(Cumpilation_GlobalBukkakeModifier);
        B(Cumpilation_EnableFluidGatheringWhileCleaning);
        F(Cumpilation_MaxGatheringCheckDistance);
        B(Cumpilation_EnableProgressingConsumptionThoughts);
        B(Cumpilation_EnableOscillationMechanics);
        B(Cumpilation_EnableOscillationMechanicsForAnimals);
        B(Cumpilation_EnableDebugLogging);
        B(CumpilationLeak_EnableFilthGeneration);
        B(CumpilationLeak_EnableAutoDeflateClean);
        B(CumpilationLeak_EnableAutoDeflateDirty);
        B(CumpilationLeak_EnablePrivacy);
        F(CumpilationLeak_AutoDeflateMinSeverity);
        F(CumpilationLeak_AutoDeflateMaxDistance);
        F(CumpilationLeak_LeakMult);
        F(CumpilationLeak_LeakRate);
        F(CumpilationLeak_DeflateMult);
        F(CumpilationLeak_DeflateRate);
        AppendAci(sb);
        return sb.ToString();
    }

    static void AppendStrings(StringBuilder sb, List<string> values)
    {
        if (values == null)
        {
            sb.Append('#');
            return;
        }
        for (int i = 0; i < values.Count; i++)
            sb.Append(values[i] ?? "").Append(',');
        sb.Append('|');
    }

    static void AppendBreastfeed(StringBuilder sb, Breastfeed breastfeed)
    {
        if (breastfeed == null)
        {
            sb.Append("null|");
            return;
        }
        sb.Append(breastfeed.AllowBreastfeeding ? '1' : '0');
        sb.Append(breastfeed.BreastfeedHumanlike ? '1' : '0');
        sb.Append(breastfeed.BreastfeedAnimal ? '1' : '0');
        sb.Append(breastfeed.BreastfeedMechanoid ? '1' : '0').Append('|');
    }

    static void AppendGenes(StringBuilder sb)
    {
        if (genes == null)
        {
            sb.Append("genes-null|");
            return;
        }
        for (int i = 0; i < genes.Count; i++)
        {
            Gene_MilkTypeData gene = genes[i];
            if (gene == null)
            {
                sb.Append("null;");
                continue;
            }
            sb.Append(gene.thingDefName ?? "").Append(',');
            sb.Append(gene.biostatArc).Append(',');
            sb.Append(gene.biostatCpx).Append(',');
            sb.Append(gene.biostatMet).Append(',');
            sb.Append(gene.milkEfficiencyOffset.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            sb.Append(gene.milkAmountOffset.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            sb.Append(gene.milkEfficiencyFactor.ToString("R", CultureInfo.InvariantCulture)).Append(',');
            sb.Append(gene.milkAmountFactor.ToString("R", CultureInfo.InvariantCulture)).Append(';');
        }
        sb.Append('|');
    }

    static void AppendRaceDrug(StringBuilder sb)
    {
        if (raceDrugDeltaSMultiplierByDefName == null)
        {
            sb.Append("drug-null|");
            return;
        }
        var keys = new List<string>(raceDrugDeltaSMultiplierByDefName.Keys);
        keys.Sort(System.StringComparer.Ordinal);
        for (int i = 0; i < keys.Count; i++)
        {
            string key = keys[i];
            sb.Append(key).Append('=');
            sb.Append(raceDrugDeltaSMultiplierByDefName[key].ToString("R", CultureInfo.InvariantCulture)).Append(',');
        }
        sb.Append('|');
    }

    static void AppendAci(StringBuilder sb)
    {
        var aci = AciSettings;
        if (aci == null)
        {
            sb.Append("aci-null|");
            return;
        }
        sb.Append(aci.enableAdvancedLogging ? '1' : '0');
        sb.Append(aci.allowParentChild ? '1' : '0');
        sb.Append(aci.allowSiblings ? '1' : '0');
        sb.Append(aci.allowGrandparentChild ? '1' : '0');
        sb.Append(aci.allowUncleNephew ? '1' : '0');
        sb.Append(aci.enableInbredGene ? '1' : '0');
        sb.Append(aci.enableStrongBloodGene ? '1' : '0');
        sb.Append(aci.enableMeditationModifiers ? '1' : '0');
        sb.Append(aci.enableBirthNotifications ? '1' : '0');
        sb.Append(aci.enableMoodThoughts ? '1' : '0');
        sb.Append(aci.enableBloodlineSuccession ? '1' : '0');
        sb.Append(aci.enableAdoptions ? '1' : '0').Append('|');
        sb.Append(((int)aci.inheritanceMode).ToString(CultureInfo.InvariantCulture)).Append('|');
        sb.Append(aci.inbredChance.ToString("R", CultureInfo.InvariantCulture)).Append('|');
        sb.Append(aci.strongBloodChance.ToString("R", CultureInfo.InvariantCulture)).Append('|');
        sb.Append(((int)aci.selectedLoreTheme).ToString(CultureInfo.InvariantCulture)).Append('|');
    }

    static Dictionary<string, string> CaptureRaceMilk()
    {
        var map = new Dictionary<string, string>();
        if (namesToProducts == null) return map;
        foreach (KeyValuePair<string, RaceMilkType> pair in namesToProducts)
        {
            RaceMilkType product = pair.Value;
            map[pair.Key] = product == null
                ? ""
                : (product.isMilkable ? "1" : "0") + "|" + (product.milkTypeDefName ?? "") + "|" + product.milkAmount.ToString(CultureInfo.InvariantCulture);
        }
        return map;
    }

    static Dictionary<string, string> CaptureMilkTags()
    {
        var map = new Dictionary<string, string>();
        if (productsToTags == null) return map;
        foreach (KeyValuePair<string, MilkTag> pair in productsToTags)
        {
            MilkTag tag = pair.Value;
            map[pair.Key] = tag == null ? "" : (tag.TagPawn ? "1" : "0") + "|" + (tag.TagRace ? "1" : "0");
        }
        return map;
    }

    static bool RaceTablesChangedSince(Dictionary<string, string> beforeMilk, Dictionary<string, string> beforeTags, bool ignoreDefaultInserts)
    {
        if (beforeMilk == null || beforeTags == null) return false;
        Dictionary<string, string> nowMilk = CaptureRaceMilk();
        Dictionary<string, string> nowTags = CaptureMilkTags();
        if (MapChanged(beforeMilk, nowMilk, ignoreDefaultInserts, IsDefaultRaceMilk)) return true;
        if (MapChanged(beforeTags, nowTags, ignoreDefaultInserts, IsDefaultMilkTag)) return true;
        return false;
    }

    static bool MapChanged(Dictionary<string, string> before, Dictionary<string, string> now, bool ignoreDefaultInserts, System.Func<string, string, bool> isDefault)
    {
        foreach (KeyValuePair<string, string> pair in before)
        {
            if (!now.TryGetValue(pair.Key, out string value))
            {
                if (DefDatabase<ThingDef>.GetNamedSilentFail(pair.Key) == null)
                    continue;
                return true;
            }
            if (value != pair.Value) return true;
        }
        foreach (KeyValuePair<string, string> pair in now)
        {
            if (before.ContainsKey(pair.Key)) continue;
            if (ignoreDefaultInserts && isDefault(pair.Key, pair.Value)) continue;
            return true;
        }
        return false;
    }

    static bool IsDefaultRaceMilk(string defName, string value)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (def == null) return false;
        RaceMilkType product = GetDefaultMilkProduct(def);
        string expected = (product.isMilkable ? "1" : "0") + "|" + (product.milkTypeDefName ?? "") + "|" + product.milkAmount.ToString(CultureInfo.InvariantCulture);
        return value == expected;
    }

    static bool IsDefaultMilkTag(string defName, string value)
    {
        string expected = (DefaultTagPawn(defName) ? "1" : "0") + "|0";
        return value == expected;
    }
}
