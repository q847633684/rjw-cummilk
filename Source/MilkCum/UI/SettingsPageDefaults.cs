using MilkCum.Core.Settings;

namespace MilkCum.UI;

/// <summary>各设置子页「恢复本页默认」——与字段初始值 / Scribe 默认一致。</summary>
public static class SettingsPageDefaults
{
	public static void ResetPermissionsGlobal()
	{
		MilkCumSettings.defaultSucklerIncludeChildren = true;
		MilkCumSettings.defaultSucklerIncludeLover = true;
		MilkCumSettings.defaultSucklerIncludeSpouse = true;
		MilkCumSettings.defaultSucklerExcludeParents = true;
		MilkCumSettings.enableEmergencyOtherInfantNursing = true;
		MilkCumSettings.enableWetNurseSurrogacy = false;
		MilkCumSettings.enableNursingPrivacyMood = true;
		MilkCumSettings.enableMilkingPrivacyMood = true;
		MilkCumSettings.emergencyNursingCooldownHours = 6;
		MilkCumSettings.showMechOptions = true;
		MilkCumSettings.showColonistOptions = true;
		MilkCumSettings.showSlaveOptions = true;
		MilkCumSettings.showPrisonerOptions = true;
		MilkCumSettings.showAnimalOptions = true;
		MilkCumSettings.showMiscOptions = true;
	}

	public static void ResetNutrition()
	{
		MilkCumSettings.nutritionToEnergyFactor = 100f;
		MilkCumSettings.milkNutritionPerPoolUnit = 0.15f;
		MilkCumSettings.lactationCostEfficiency = 0.7f;
		MilkCumSettings.milkQualityAffectsNutrition = true;
		MilkCumSettings.lactationExtraNutritionBasis = 150;
		MilkCumSettings.reabsorbNutritionEnabled = true;
		MilkCumSettings.reabsorbNutritionEfficiency = 0.5f;
	}

	public static void ResetColostrum()
	{
		MilkCumSettings.colostrumDurationDays = 1.5f;
		MilkCumSettings.colostrumQualityBonus = 0.15f;
	}

	public static void ResetRealism()
	{
		MilkCumSettings.realismComplianceInflow = true;
		MilkCumSettings.realismComplianceExponent = 1.35f;
		MilkCumSettings.realismComplianceFloor = 0.08f;
		MilkCumSettings.realismStretchBuffer = true;
		MilkCumSettings.realismStretchExtraFraction = 0.2f;
		MilkCumSettings.realismRjwStretchMilestone = true;
		MilkCumSettings.realismRjwStretchMilestoneSteps = 4f;
		MilkCumSettings.realismRjwStretchPerSideSync = true;
		MilkCumSettings.realismMetabolicGate = true;
		MilkCumSettings.realismPoolFedSelf = true;
		MilkCumSettings.realismPoolFedSelfFoodTarget = 0.35f;
		MilkCumSettings.realismReflexLeak = true;
		MilkCumSettings.realismEmptyStasisCoupling = true;
		MilkCumSettings.realismStressLetdown = true;
		MilkCumSettings.realismWeaningCurve = true;
		MilkCumSettings.realismWeaningHalfLifeDays = 1.5f;
		MilkCumSettings.realismCircadian = true;
		MilkCumSettings.realismCircadianAmplitude = 0.08f;
		MilkCumSettings.realismLactationEstablishment = false;
		MilkCumSettings.realismEstablishmentDays = 3f;
		MilkCumSettings.realismEstablishmentMinMult = 0.35f;
		MilkCumSettings.realismStimulusSource = true;
		MilkCumSettings.realismBabyStimulusMult = 1.25f;
		MilkCumSettings.realismHandStimulusMult = 1.0f;
		MilkCumSettings.realismMachineStimulusMult = 0.85f;
		MilkCumSettings.inflowEventBurstDurationTicks = 300;
		ResetColostrum();
	}
}
