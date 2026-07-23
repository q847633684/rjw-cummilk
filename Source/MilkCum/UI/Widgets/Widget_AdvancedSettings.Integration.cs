using System.Collections.Generic;
using System.Linq;
using System.Text;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Fluids.Shared.Data;
using MilkCum.Core.Utils;
using MilkCum.Integration;
using MilkCum.Integration.DubsBadHygiene;
using MilkCum.Integration.RjwBallsOvaries;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

using static MilkCum.Core.Constants.Constants;

namespace MilkCum.UI;
public partial class Widget_AdvancedSettings
{

	/// <summary>外来工具：第三方桥接 + RJW；营养参数见泌乳→哺乳页。</summary>
	private float DrawIntegrationSectionExtended(Rect content)
	{
		var list = new Listing_Standard();
		list.Begin(content);
		DrawEmUISectionHeading(list, "EM.UISection.ThirdPartyLactationBridge", "EM.UISection.ThirdPartyLactationBridgeDesc", 0f);
		Rect rBridge = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rBridge, "EM.BridgeExternalCompMilkableFullness".Translate(), ref MilkCumSettings.bridgeExternalCompMilkableFullness, false);
		TooltipHandler.TipRegion(rBridge, "EM.BridgeExternalCompMilkableFullnessDesc".Translate());
		Rect rCh = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rCh, "EM.BridgeExternalLactatingCharge".Translate(), ref MilkCumSettings.bridgeExternalLactatingCharge, false);
		TooltipHandler.TipRegion(rCh, "EM.BridgeExternalLactatingChargeDesc".Translate());
		list.Gap(6f);
		GUI.color = Color.gray;
		list.Label("EM.NutritionNavHint".Translate("EM.Tab.Lactation".Translate(), "EM.SubTab.BreastfeedSystem".Translate()));
		GUI.color = Color.white;
		list.Gap(6f);
		if (ModIntegrationGates.RjwModActive)
		{
			GUI.color = Color.gray;
			list.Label("EM.SectionDesc_RJW".Translate());
			GUI.color = Color.white;
			list.Gap(6f);
			DrawRjwBlock(list);
		}
		else
		{
			GUI.color = Color.gray;
			list.Label("EM.RequiresRJWMod".Translate());
			GUI.color = Color.white;
		}
		list.End();
		return list.MaxColumnHeightSeen;
	}

	private void DrawRjwBlock(Listing_Standard list)
	{
		GUI.color = Color.gray;
		list.Label("EM.RjwIntegrationBreastPoolNavHint".Translate("EM.Tab.Lactation".Translate(), "EM.SubTab.BalanceCore".Translate()));
		list.Label("EM.RjwIntegrationFeaturesAutoOn".Translate());
		GUI.color = Color.white;
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.UISection.RjwFertilityAndSexBoost", "EM.UISection.RjwFertilityAndSexBoostDesc", 0f);
		float fert = MilkCumSettings.rjwLactationFertilityFactor;
		Rect rFert = list.GetRect(UNIT_SIZE);
		Widgets.HorizontalSlider(rFert, ref fert, new FloatRange(0f, 1f), "EM.RjwLactationFertility".Translate(fert.ToStringPercent()), 0.05f);
		MilkCumSettings.rjwLactationFertilityFactor = fert;
		list.Gap(6f);
		Rect rSat = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rSat, "EM.RjwSexSatisfactionAfterNursing".Translate(), ref MilkCumSettings.rjwSexSatisfactionAfterNursingEnabled, false);
		TooltipHandler.TipRegion(rSat, "EM.RjwSexSatisfactionAfterNursingDesc".Translate());
		list.Gap(4f);
		Rect rInSex = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rInSex, "EM.RjwLactatingInSexDesc".Translate(), ref MilkCumSettings.rjwLactatingInSexDescriptionEnabled, false);
		TooltipHandler.TipRegion(rInSex, "EM.RjwLactatingInSexDescDesc".Translate());
		list.Gap(4f);
		Rect rSexBoost = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rSexBoost, "EM.RjwSexAddsLactationBoost".Translate(), ref MilkCumSettings.rjwSexAddsLactationBoost, false);
		TooltipHandler.TipRegion(rSexBoost, "EM.RjwSexAddsLactationBoostDesc".Translate());
		list.Gap(4f);
		if (MilkCumSettings.rjwSexAddsLactationBoost)
		{
			Rect rDeltaS = list.GetRect(UNIT_SIZE);
			Widgets.Label(rDeltaS.LeftHalf(), "EM.RjwSexLactationBoostDeltaS".Translate(MilkCumSettings.rjwSexLactationBoostDeltaS.ToString("F2")));
			MilkCumSettings.rjwSexLactationBoostDeltaS = Widgets.HorizontalSlider(rDeltaS.RightHalf(), MilkCumSettings.rjwSexLactationBoostDeltaS, 0f, 0.5f, true);
			TooltipHandler.TipRegion(rDeltaS, "EM.RjwSexLactationBoostDeltaSDesc".Translate());
		}
		list.Gap(8f);
		DrawEmUISectionHeading(list, "EM.UISection.RjwSexSuckling", "EM.UISection.RjwSexSucklingDesc", 0f);
		Rect rSexSuck = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rSexSuck, "EM.RjwSexSucklingEnabled".Translate(), ref MilkCumSettings.rjwSexSucklingEnabled, false);
		TooltipHandler.TipRegion(rSexSuck, "EM.RjwSexSucklingEnabledDesc".Translate());
		if (MilkCumSettings.rjwSexSucklingEnabled)
		{
			list.Gap(4f);
			Rect rSexPerm = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rSexPerm, "EM.RjwSexSucklingRequirePermission".Translate(), ref MilkCumSettings.rjwSexSucklingRequirePermission, false);
			TooltipHandler.TipRegion(rSexPerm, "EM.RjwSexSucklingRequirePermissionDesc".Translate());
			list.Gap(4f);
			Rect rBreastOnly = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rBreastOnly, "EM.RjwSexSucklingOnlyBreastRelated".Translate(), ref MilkCumSettings.rjwSexSucklingOnlyBreastRelated, false);
			TooltipHandler.TipRegion(rBreastOnly, "EM.RjwSexSucklingOnlyBreastRelatedDesc".Translate());
			list.Gap(4f);
			Rect rOrgBonus = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rOrgBonus, "EM.RjwSexSucklingOnOrgasmBonus".Translate(), ref MilkCumSettings.rjwSexSucklingOnOrgasmBonus, false);
			TooltipHandler.TipRegion(rOrgBonus, "EM.RjwSexSucklingOnOrgasmBonusDesc".Translate());
			list.Gap(4f);
			int interval = MilkCumSettings.rjwSexSucklingIntervalTicks;
			Rect rInterval = list.GetRect(UNIT_SIZE);
			Widgets.Label(rInterval.LeftHalf(), "EM.RjwSexSucklingIntervalTicks".Translate(interval));
			MilkCumSettings.rjwSexSucklingIntervalTicks = (int)Widgets.HorizontalSlider(rInterval.RightHalf(), interval, 10f, 300f, true);
			TooltipHandler.TipRegion(rInterval, "EM.RjwSexSucklingIntervalTicksDesc".Translate());
			list.Gap(4f);
			float scale = MilkCumSettings.rjwSexSucklingAmountScale;
			Rect rScale = list.GetRect(UNIT_SIZE);
			Widgets.HorizontalSlider(rScale, ref scale, new FloatRange(0.05f, 1f), "EM.RjwSexSucklingAmountScale".Translate(scale.ToStringPercent()), 0.05f);
			MilkCumSettings.rjwSexSucklingAmountScale = scale;
			TooltipHandler.TipRegion(rScale, "EM.RjwSexSucklingAmountScaleDesc".Translate());
			if (MilkCumSettings.rjwSexSucklingOnOrgasmBonus)
			{
				list.Gap(4f);
				float oScale = MilkCumSettings.rjwSexSucklingOrgasmScale;
				Rect rOScale = list.GetRect(UNIT_SIZE);
				Widgets.HorizontalSlider(rOScale, ref oScale, new FloatRange(0.5f, 3f), "EM.RjwSexSucklingOrgasmScale".Translate(oScale.ToString("F1")), 0.1f);
				MilkCumSettings.rjwSexSucklingOrgasmScale = oScale;
				TooltipHandler.TipRegion(rOScale, "EM.RjwSexSucklingOrgasmScaleDesc".Translate());
			}
		}
		list.Gap(8f);
		DrawEmUISectionHeading(list, "EM.UISection.RjwExtendedCouplings", "EM.UISection.RjwExtendedCouplingsDesc", 0f);
		Rect rCouplingMaster = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rCouplingMaster, "EM.RjwCouplingInflowMaster".Translate(), ref MilkCumSettings.rjwCouplingInflowMasterEnabled, false);
		TooltipHandler.TipRegion(rCouplingMaster, "EM.RjwCouplingInflowMasterDesc".Translate());
		if (MilkCumSettings.rjwCouplingInflowMasterEnabled)
		{
			bool couplingGui = GUI.enabled;
			GUI.enabled = ModIntegrationGates.RjwModActive;
			Rect rPrg = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rPrg, "EM.RjwCouplingPregnancyInflow".Translate(), ref MilkCumSettings.rjwCouplingPregnancyInflowEnabled, false);
			if (MilkCumSettings.rjwCouplingPregnancyInflowEnabled)
			{
				float pExt = MilkCumSettings.rjwCouplingPregnancyInflowExtent;
				Rect rPExt = list.GetRect(UNIT_SIZE);
				Widgets.HorizontalSlider(rPExt, ref pExt, new FloatRange(0f, 0.3f), "EM.RjwCouplingPregnancyExtent".Translate(pExt.ToStringPercent()), 0.01f);
				MilkCumSettings.rjwCouplingPregnancyInflowExtent = pExt;
			}
			Rect rMen = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rMen, "EM.RjwCouplingMenstruationInflow".Translate(), ref MilkCumSettings.rjwCouplingMenstruationInflowEnabled, false);
			TooltipHandler.TipRegion(rMen, "EM.RjwCouplingMenstruationInflowDesc".Translate());
			if (MilkCumSettings.rjwCouplingMenstruationInflowEnabled)
			{
				float mExt = MilkCumSettings.rjwCouplingMenstruationInflowExtent;
				Rect rMExt = list.GetRect(UNIT_SIZE);
				Widgets.HorizontalSlider(rMExt, ref mExt, new FloatRange(0f, 0.2f), "EM.RjwCouplingMenstruationExtent".Translate(mExt.ToStringPercent()), 0.01f);
				MilkCumSettings.rjwCouplingMenstruationInflowExtent = mExt;
			}
			Rect rGene = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rGene, "EM.RjwCouplingGeneMilkInflow".Translate(), ref MilkCumSettings.rjwCouplingGeneMilkInflowEnabled, false);
			if (MilkCumSettings.rjwCouplingGeneMilkInflowEnabled)
			{
				float gPct = MilkCumSettings.rjwCouplingGeneMilkPerGenePct;
				Rect rGPct = list.GetRect(UNIT_SIZE);
				Widgets.HorizontalSlider(rGPct, ref gPct, new FloatRange(0f, 0.12f), "EM.RjwCouplingGeneMilkPerGene".Translate(gPct.ToStringPercent()), 0.005f);
				MilkCumSettings.rjwCouplingGeneMilkPerGenePct = gPct;
			}
			Rect rBrDmg = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rBrDmg, "EM.RjwCouplingBreastDamageInflow".Translate(), ref MilkCumSettings.rjwCouplingBreastDamageInflowEnabled, false);
			if (MilkCumSettings.rjwCouplingBreastDamageInflowEnabled)
			{
				float bMin = MilkCumSettings.rjwCouplingBreastDamageMinInflowMult;
				Rect rBMin = list.GetRect(UNIT_SIZE);
				Widgets.HorizontalSlider(rBMin, ref bMin, new FloatRange(0.4f, 1f), "EM.RjwCouplingBreastDamageMinMult".Translate(bMin.ToStringPercent()), 0.02f);
				MilkCumSettings.rjwCouplingBreastDamageMinInflowMult = bMin;
			}
			Rect rHed = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rHed, "EM.RjwCouplingHediffFlowBoost".Translate(), ref MilkCumSettings.rjwCouplingHediffFlowBoostEnabled, false);
			TooltipHandler.TipRegion(rHed, "EM.RjwCouplingHediffFlowBoostDesc".Translate());
			if (MilkCumSettings.rjwCouplingHediffFlowBoostEnabled)
			{
				Rect rHedNames = list.GetRect(UNIT_SIZE * 1.5f);
				MilkCumSettings.rjwCouplingHediffFlowBoostDefNames = Widgets.TextField(rHedNames, MilkCumSettings.rjwCouplingHediffFlowBoostDefNames ?? "");
				TooltipHandler.TipRegion(rHedNames, "EM.RjwCouplingHediffNamesDesc".Translate());
				float hPer = MilkCumSettings.rjwCouplingHediffFlowBoostPerMatch;
				Rect rHPer = list.GetRect(UNIT_SIZE);
				Widgets.HorizontalSlider(rHPer, ref hPer, new FloatRange(0f, 0.25f), "EM.RjwCouplingHediffBoostPer".Translate(hPer.ToStringPercent()), 0.01f);
				MilkCumSettings.rjwCouplingHediffFlowBoostPerMatch = hPer;
			}
			Rect rBirthBurst = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rBirthBurst, "EM.RjwPostBirthInflowBurst".Translate(), ref MilkCumSettings.rjwPostBirthInflowBurstEnabled, false);
			TooltipHandler.TipRegion(rBirthBurst, "EM.RjwPostBirthInflowBurstDesc".Translate());
			Rect rHiPool = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rHiPool, "EM.RjwCouplingHighPoolThought".Translate(), ref MilkCumSettings.rjwCouplingHighPoolThoughtEnabled, false);
			if (MilkCumSettings.rjwCouplingHighPoolThoughtEnabled)
			{
				float hiTh = MilkCumSettings.rjwCouplingHighPoolThoughtThreshold;
				Rect rHiTh = list.GetRect(UNIT_SIZE);
				Widgets.HorizontalSlider(rHiTh, ref hiTh, new FloatRange(0.75f, 0.99f), "EM.RjwCouplingHighPoolThreshold".Translate(hiTh.ToStringPercent()), 0.01f);
				MilkCumSettings.rjwCouplingHighPoolThoughtThreshold = hiTh;
				float hiDays = MilkCumSettings.rjwCouplingHighPoolThoughtMinIntervalTicks / (float)GenDate.TicksPerDay;
				Rect rHiIv = list.GetRect(UNIT_SIZE);
				Widgets.HorizontalSlider(rHiIv, ref hiDays, new FloatRange(0.05f, 2f), "EM.RjwCouplingHighPoolIntervalDays".Translate(hiDays.ToString("F2")), 0.05f);
				MilkCumSettings.rjwCouplingHighPoolThoughtMinIntervalTicks = Mathf.RoundToInt(hiDays * GenDate.TicksPerDay);
			}
			GUI.enabled = couplingGui;
		}
		else
		{
			GUI.color = Color.gray;
			list.Label("EM.RjwCouplingInflowMasterOffHint".Translate());
			GUI.color = Color.white;
		}
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.RjwPermanentBreastGainSection", "EM.RjwPermanentBreastGainDesc", 0f);
		bool rjwBreastGui = GUI.enabled;
		GUI.enabled = ModIntegrationGates.RjwModActive;
		Rect rPerm = list.GetRect(UNIT_SIZE);
		bool permanentBreastGain = MilkCumSettings.rjwPermanentBreastGainFromLactationEnabled;
		Widgets.CheckboxLabeled(rPerm, "EM.RjwPermanentBreastGain".Translate(), ref permanentBreastGain, false);
		MilkCumSettings.rjwPermanentBreastGainFromLactationEnabled = permanentBreastGain;
		TooltipHandler.TipRegion(rPerm, "EM.RjwPermanentBreastGainDesc".Translate());
		if (MilkCumSettings.rjwPermanentBreastGainFromLactationEnabled)
		{
			list.Gap(4f);
			Rect rDaysM = list.GetRect(UNIT_SIZE);
			float daysPerMilestone = MilkCumSettings.rjwPermanentBreastGainDaysPerMilestone;
			Widgets.HorizontalSlider(rDaysM, ref daysPerMilestone, new FloatRange(1f, 60f), "EM.RjwPermanentBreastGainDays".Translate(daysPerMilestone.ToString("F1")), 0.5f);
			MilkCumSettings.rjwPermanentBreastGainDaysPerMilestone = Mathf.Max(0.1f, daysPerMilestone);
			TooltipHandler.TipRegion(rDaysM, "EM.RjwPermanentBreastGainDaysDesc".Translate());
			list.Gap(4f);
			Rect rSevDelta = list.GetRect(UNIT_SIZE);
			float sevDelta = MilkCumSettings.rjwPermanentBreastGainSeverityDelta;
			Widgets.HorizontalSlider(rSevDelta, ref sevDelta, new FloatRange(0.01f, 0.15f), "EM.RjwPermanentBreastGainDelta".Translate(sevDelta.ToString("F3")), 0.005f);
			MilkCumSettings.rjwPermanentBreastGainSeverityDelta = Mathf.Clamp(sevDelta, 0.001f, 1f);
			TooltipHandler.TipRegion(rSevDelta, "EM.RjwPermanentBreastGainDeltaDesc".Translate());
		}
		GUI.enabled = rjwBreastGui;
	}

	/// <summary>精液页折叠区与旧 Ballz 子 Tab 共用：RJW Balls &amp; Ovaries 性腺联动。</summary>
	internal static void DrawBallzGonadsIntegrationBlock(Listing_Standard list)
	{
		list.Gap(8f);
		if (!RjwBallsOvariesIntegration.IsModActive)
		{
			GUI.color = Color.gray;
			list.Label("EM.BallzIntegrationNotDetected".Translate());
			GUI.color = Color.white;
			return;
		}

		DrawEmUISectionHeading(list, "EM.UISection.BallzGonads", "EM.UISection.BallzGonadsDesc", 0f);
		Rect rEn = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rEn, "EM.Ballz.Enable".Translate(), ref MilkCumSettings.Integration_Ballz_Enable, false);
		TooltipHandler.TipRegion(rEn, "EM.Ballz.EnableDesc".Translate());
		if (!MilkCumSettings.Integration_Ballz_Enable)
			return;
		Rect rCap = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rCap, "EM.Ballz.GonadSemenCapacity".Translate(), ref MilkCumSettings.Integration_Ballz_GonadSemenCapacity, false);
		TooltipHandler.TipRegion(rCap, "EM.Ballz.GonadSemenCapacityDesc".Translate());
		Rect rT = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rT, "EM.Ballz.TestosteroneRefill".Translate(), ref MilkCumSettings.Integration_Ballz_TestosteroneRefill, false);
		TooltipHandler.TipRegion(rT, "EM.Ballz.TestosteroneRefillDesc".Translate());
		if (MilkCumSettings.Integration_Ballz_TestosteroneRefill)
		{
			Rect rTp = list.GetRect(UNIT_SIZE);
			Widgets.CheckboxLabeled(rTp, "EM.Ballz.TestosteroneRequiresPenisPool".Translate(), ref MilkCumSettings.Integration_Ballz_TestosteroneRequiresPenisPool, false);
			TooltipHandler.TipRegion(rTp, "EM.Ballz.TestosteroneRequiresPenisPoolDesc".Translate());
		}
		Rect rN = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rN, "EM.Ballz.NeuteredNoSemen".Translate(), ref MilkCumSettings.Integration_Ballz_NeuteredNoSemen, false);
		TooltipHandler.TipRegion(rN, "EM.Ballz.NeuteredNoSemenDesc".Translate());
		Rect rE = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rE, "EM.Ballz.ElastrationPenalty".Translate(), ref MilkCumSettings.Integration_Ballz_ElastrationPenalty, false);
		TooltipHandler.TipRegion(rE, "EM.Ballz.ElastrationPenaltyDesc".Translate());
		Rect rG = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rG, "EM.Ballz.TesticleGear".Translate(), ref MilkCumSettings.Integration_Ballz_TesticleGear, false);
		TooltipHandler.TipRegion(rG, "EM.Ballz.TesticleGearDesc".Translate());
		Rect rL = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rL, "EM.Ballz.EstrogenLactation".Translate(), ref MilkCumSettings.Integration_Ballz_EstrogenLactation, false);
		TooltipHandler.TipRegion(rL, "EM.Ballz.EstrogenLactationDesc".Translate());
	}
}
