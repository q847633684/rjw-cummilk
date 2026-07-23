using MilkCum.Core.Settings;
using MilkCum.Core.Utils;
using RimWorld;
using UnityEngine;
using Verse;

using static MilkCum.Core.Constants.Constants;

namespace MilkCum.UI;

public partial class Widget_AdvancedSettings
{
	/// <summary>权限 → 全局规则与菜单：家庭圈默认、伦理哺乳、催乳素菜单可见性。初乳在「生理拟真」。</summary>
	private float DrawPermissionsMenuSection(Rect content)
	{
		var list = new Listing_Standard();
		list.Begin(content);
		SettingsWidgets.ResetPageButton(list, SettingsPageDefaults.ResetPermissionsGlobal);
		list.Gap(4f);
		GUI.color = Color.gray;
		list.Label("EM.SectionDesc_IdentityAndMenu".Translate());
		GUI.color = Color.white;
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.UISection.PermProducerNote", "EM.ProducerRestrictionsHint", 0f);
		DrawEmUISectionHeading(list, "EM.DefaultSucklerRulesSection", "EM.DefaultSucklerRulesSectionDesc", 0f);
		Rect rChild = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rChild, "EM.DefaultSucklerIncludeChildren".Translate(), ref MilkCumSettings.defaultSucklerIncludeChildren, false);
		TooltipHandler.TipRegion(rChild, "EM.DefaultSucklerIncludeChildrenDesc".Translate());
		Rect rLover = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rLover, "EM.DefaultSucklerIncludeLover".Translate(), ref MilkCumSettings.defaultSucklerIncludeLover, false);
		TooltipHandler.TipRegion(rLover, "EM.DefaultSucklerIncludeLoverDesc".Translate());
		Rect rSpouse = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rSpouse, "EM.DefaultSucklerIncludeSpouse".Translate(), ref MilkCumSettings.defaultSucklerIncludeSpouse, false);
		TooltipHandler.TipRegion(rSpouse, "EM.DefaultSucklerIncludeSpouseDesc".Translate());
		Rect rExclParent = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rExclParent, "EM.DefaultSucklerExcludeParents".Translate(), ref MilkCumSettings.defaultSucklerExcludeParents, false);
		TooltipHandler.TipRegion(rExclParent, "EM.DefaultSucklerExcludeParentsDesc".Translate());
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.UISection.EthicsNursing", "EM.UISection.EthicsNursingDesc", 0f);
		Rect rEmerg = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rEmerg, "EM.EnableEmergencyOtherInfantNursing".Translate(), ref MilkCumSettings.enableEmergencyOtherInfantNursing, false);
		TooltipHandler.TipRegion(rEmerg, "EM.EnableEmergencyOtherInfantNursingDesc".Translate());
		Rect rWet = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rWet, "EM.EnableWetNurseSurrogacy".Translate(), ref MilkCumSettings.enableWetNurseSurrogacy, false);
		TooltipHandler.TipRegion(rWet, "EM.EnableWetNurseSurrogacyDesc".Translate());
		Rect rPriv = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rPriv, "EM.EnableNursingPrivacyMood".Translate(), ref MilkCumSettings.enableNursingPrivacyMood, false);
		TooltipHandler.TipRegion(rPriv, "EM.EnableNursingPrivacyMoodDesc".Translate());
		Rect rMilkPriv = list.GetRect(UNIT_SIZE);
		Widgets.CheckboxLabeled(rMilkPriv, "EM.EnableMilkingPrivacyMood".Translate(), ref MilkCumSettings.enableMilkingPrivacyMood, false);
		TooltipHandler.TipRegion(rMilkPriv, "EM.EnableMilkingPrivacyMoodDesc".Translate());
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.UISection.PermDrugRoles", "EM.DrugRoleHint", 0f);
		DrawEmUISectionHeading(list, "EM.UISection.PermProlactinMenu", "EM.UISection.PermProlactinMenuDesc", 0f);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.MenuProlactinShow".Translate(Lang.Mechanoid), ref MilkCumSettings.showMechOptions);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.MenuProlactinShow".Translate(Lang.Colonist), ref MilkCumSettings.showColonistOptions);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.MenuProlactinShow".Translate(Lang.Slave), ref MilkCumSettings.showSlaveOptions);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.MenuProlactinShow".Translate(Lang.Prisoner), ref MilkCumSettings.showPrisonerOptions);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.MenuProlactinShow".Translate(Lang.Animal), ref MilkCumSettings.showAnimalOptions);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.MenuProlactinShow".Translate(Lang.Misc), ref MilkCumSettings.showMiscOptions);
		list.End();
		return list.MaxColumnHeightSeen;
	}
}
