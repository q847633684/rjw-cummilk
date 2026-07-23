using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using static MilkCum.Core.Constants.Constants;
using static MilkCum.Fluids.Lactation.Helpers.Categories;

namespace MilkCum.UI;

public class Widget_DefaultSetting
{
	private readonly MilkSettings colonistSetting;
	private readonly MilkSettings slaveSetting;
	private readonly MilkSettings prisonerSetting;
	private readonly MilkSettings animalSetting;
	private readonly MilkSettings mechSetting;
	private readonly MilkSettings entitySetting;
	private static int tabIndex = (int)PawnCategory.Colonist;
	private static List<TabRecord> tabs;
	private Vector2 _scrollPos;
	private float _scrollExtra;
	private int _lastTab = int.MinValue;

	public Widget_DefaultSetting(MilkSettings colonistSetting,
								 MilkSettings slaveSetting,
								 MilkSettings prisonerSetting,
								 MilkSettings animalSetting,
								 MilkSettings mechSetting,
								 MilkSettings entitySetting)
	{
		this.colonistSetting = colonistSetting;
		this.slaveSetting = slaveSetting;
		this.prisonerSetting = prisonerSetting;
		this.animalSetting = animalSetting;
		this.mechSetting = mechSetting;
		this.entitySetting = entitySetting;
	}

	public void Draw(Rect inRect)
	{
		tabs ??= new List<TabRecord>();
		tabs.Clear();
		MilkSettings setting = null;
		foreach (PawnCategory category in Enum.GetValues(typeof(PawnCategory)).Cast<PawnCategory>().Where(c => c != PawnCategory.None))
		{
			bool selected = tabIndex == (int)category;
			tabs.Add(new TabRecord(category.Label(), () => tabIndex = (int)category, selected));
			if (selected)
			{
				setting = category switch
				{
					PawnCategory.Colonist => colonistSetting,
					PawnCategory.Slave => slaveSetting,
					PawnCategory.Prisoner => prisonerSetting,
					PawnCategory.Animal => animalSetting,
					PawnCategory.Mechanoid => mechSetting,
					PawnCategory.Entity => entitySetting,
					_ => null
				};
			}
		}

		// 与主设置一致：先预留 TabHeight，再 DrawTabs（标签画在 y 上方），避免与「权限」子 Tab 重叠。
		float tabH = TabDrawer.TabHeight;
		inRect.yMin += tabH;
		TabDrawer.DrawTabs(inRect, tabs);
		if (setting == null)
			return;

		if (tabIndex != _lastTab)
		{
			_scrollPos = Vector2.zero;
			_scrollExtra = 0f;
			_lastTab = tabIndex;
		}

		if (inRect.height < 40f)
			return;
		MilkSettings captured = setting;
		SettingsScrollHelper.DrawScrollable(inRect, ref _scrollPos, ref _scrollExtra, r => DrawContent(r, captured));
	}

	private static float DrawContent(Rect content, MilkSettings setting)
	{
		Listing_Standard listing = new() { maxOneColumn = true, ColumnWidth = content.width - 20f };
		listing.Begin(content);
		GUI.color = Color.gray;
		listing.Label("EM.SectionDesc_DefaultByRole".Translate());
		GUI.color = Color.white;
		listing.Gap(4f);

		GUI.color = Color.gray;
		listing.Label("EM.RestrictionsAllowOthersSection".Translate());
		GUI.color = Color.white;
		listing.CheckboxLabeled("EM.RestrictionsAllowOthers_Milking".Translate(), ref setting.allowMilking);
		GUI.color = Color.gray;
		listing.Label("EM.RestrictionsAllowOthers_MilkingTip".Translate(), -1f);
		GUI.color = Color.white;
		listing.Gap(2f);

		listing.CheckboxLabeled("EM.RestrictionsAllowOthers_Breastfeed".Translate(), ref setting.allowBreastFeeding);
		GUI.color = Color.gray;
		listing.Label("EM.RestrictionsAllowOthers_BreastfeedTip".Translate(), -1f);
		GUI.color = Color.white;
		listing.Gap(2f);

		listing.CheckboxLabeled("EM.RestrictionsAllowOthers_BreastfeedAdult".Translate(), ref setting.allowBreastFeedingAdult);
		GUI.color = Color.gray;
		listing.Label("EM.RestrictionsAllowOthers_BreastfeedAdultTip".Translate(), -1f);
		GUI.color = Color.white;
		listing.Gap(6f);

		GUI.color = Color.gray;
		listing.Label("EM.RestrictionsAllowSelfSection".Translate());
		GUI.color = Color.white;
		listing.CheckboxLabeled("EM.RestrictionsAllowSelf_Milking".Translate(), ref setting.allowMilkingSelf);
		GUI.color = Color.gray;
		listing.Label("EM.RestrictionsAllowSelf_MilkingTip".Translate(), -1f);
		GUI.color = Color.white;
		listing.Gap(2f);

		listing.CheckboxLabeled("EM.RestrictionsAllowSelf_Consume".Translate(), ref setting.allowSelfConsumeProducts);
		GUI.color = Color.gray;
		listing.Label("EM.RestrictionsAllowSelf_ConsumeTip".Translate(), -1f);
		GUI.color = Color.white;
		listing.Gap(2f);

		listing.CheckboxLabeled("EM.DefaultSetting_CanBeFed".Translate(), ref setting.canBeFed);
		GUI.color = Color.gray;
		listing.Label("EM.DefaultSetting_CanBeFedTip".Translate(), -1f);
		GUI.color = Color.white;
		listing.End();
		return listing.MaxColumnHeightSeen;
	}
}
