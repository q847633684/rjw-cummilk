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

	private static float DrawCattleConditioningSection(Rect content)
	{
		var list = new Listing_Standard { maxOneColumn = true, ColumnWidth = content.width - 20f };
		list.Begin(content);
		list.Gap(6f);
		DrawEmUISectionHeading(list, "EM.Cattle.SectionTitle", "EM.Cattle.SectionDesc");
		bool prev = MilkCumSettings.cattleConditioningSystemEnabled;
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.Cattle.SystemEnabled".Translate(), ref MilkCumSettings.cattleConditioningSystemEnabled);
		if (prev != MilkCumSettings.cattleConditioningSystemEnabled)
		{
			MilkCumMod.Settings?.UpdateMilkCumSettings();
			EventHelper.TriggerSettingsChanged();
		}
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.Cattle.LiteMode".Translate(), ref MilkCumSettings.cattleConditioningLiteMode);
		if (MilkCumSettings.cattleConditioningSystemEnabled)
		{
			Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.Cattle.HandMilkHcStyle".Translate(), ref MilkCumSettings.cattleConditioningHandMilkHcStyleJob);
			var durRect = list.GetRect(UNIT_SIZE);
			Widgets.Label(durRect.LeftPart(0.55f), "EM.Cattle.HandMilkDurationFactor".Translate(MilkCumSettings.cattleConditioningHandMilkDurationFactor.ToString("0.##")));
			MilkCumSettings.cattleConditioningHandMilkDurationFactor = Widgets.HorizontalSlider(durRect.RightPart(0.42f), MilkCumSettings.cattleConditioningHandMilkDurationFactor, 0.25f, 2.5f);
			Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.Cattle.MachineMilkSocial".Translate(), ref MilkCumSettings.cattleConditioningMachineMilkSocial);
			var moodyRect = list.GetRect(UNIT_SIZE);
			Widgets.Label(moodyRect.LeftPart(0.55f), "EM.Cattle.MoodyChance".Translate(MilkCumSettings.cattleConditioningMoodyChance.ToStringPercent()));
			MilkCumSettings.cattleConditioningMoodyChance = Widgets.HorizontalSlider(moodyRect.RightPart(0.42f), MilkCumSettings.cattleConditioningMoodyChance, 0f, 1f);
		}
		list.Gap(8f);
		GUI.color = Color.gray;
		list.Label("EM.Cattle.ContentHint".Translate());
		GUI.color = Color.white;
		list.End();
		return list.MaxColumnHeightSeen;
	}
}
