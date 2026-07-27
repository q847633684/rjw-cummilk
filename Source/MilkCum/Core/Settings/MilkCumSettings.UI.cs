using System.Collections.Generic;
using MilkCum.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Core.Settings;

/// <summary>`MilkCumSettings` 的设置窗口状态与 UI 渲染分块。主/子 Tab 元数据见 SettingsTabDefs。</summary>
internal partial class MilkCumSettings
{
	private int mainTabIndex = 0;
	private int subTabIndex = 0;
	private static readonly float unitSize = 32f;

	private static Widget_MilkableTable milkableTable;
	private static Widget_MilkTagsTable milkTagsTable;
	private static Widget_AdvancedSettings advancedSettings;
	private static Widget_BreastfeedSettings breastfeedSettings;
	private static Widget_GeneSetting geneSetting;
	private static Widget_CumpilationSettings cumpilationSettings;
	private static Widget_NectarSettings nectarSettings;
	private static Widget_RaceOverrides raceOverridesWidget;
	private int _prevMainTabForPawnCache = int.MinValue;

	/// <summary>每个主 Tab 记住上次子页，切换回来时还原。</summary>
	private readonly Dictionary<int, int> _lastSubByMain = new();

	private readonly List<(int index, string label)> _mainTabsScratch = new();
	private readonly List<string> _subLabelsScratch = new();

	public void DoWindowContents(Rect inRect)
	{
		DrawAdvancedModeToggle(ref inRect);
		EnsureTabVisible();

		bool needPawnCache = pawnDefs == null
			|| (mainTabIndex == (int)MainTabIndex.Data && _prevMainTabForPawnCache != (int)MainTabIndex.Data);
		if (needPawnCache)
		{
			pawnDefs = GetMilkablePawns();
			defaultMilkProducts = GetDefaultMilkProducts();
		}
		_prevMainTabForPawnCache = mainTabIndex;

		BuildMainTabList(_mainTabsScratch);
		float mainH = SettingsTabChrome.DrawMainTabs(inRect, _mainTabsScratch, mainTabIndex, idx =>
		{
			if (idx == mainTabIndex) return;
			_lastSubByMain[mainTabIndex] = subTabIndex;
			mainTabIndex = idx;
			subTabIndex = _lastSubByMain.TryGetValue(idx, out int remembered) ? remembered : 0;
			EnsureTabVisible();
		});
		inRect.yMin += mainH;

		BuildSubLabelList(_subLabelsScratch);
		if (_subLabelsScratch.Count > 0)
		{
			float subH = SettingsTabChrome.DrawSubChips(inRect, _subLabelsScratch, subTabIndex, i =>
			{
				subTabIndex = i;
				_lastSubByMain[mainTabIndex] = i;
			});
			inRect.yMin += subH;
		}

		Widgets.DrawMenuSection(inRect);
		Rect contentRect = inRect.ContractedBy(unitSize / 2);

		bool useAdvancedSettings =
			(mainTabIndex == (int)MainTabIndex.Lactation && subTabIndex > 0)
			|| mainTabIndex == (int)MainTabIndex.Integrations
			|| mainTabIndex == (int)MainTabIndex.Debug;
		if (useAdvancedSettings)
			advancedSettings ??= new Widget_AdvancedSettings();

		switch (mainTabIndex)
		{
			case (int)MainTabIndex.Lactation:
				breastfeedSettings ??= new Widget_BreastfeedSettings();
				if (subTabIndex == SettingsTabDefs.LactationSub.Breastfeed)
					breastfeedSettings.DrawBreastfeedSystemFull(contentRect);
				else
					advancedSettings.DrawSection(contentRect, (int)MainTabIndex.Lactation, subTabIndex);
				break;
			case (int)MainTabIndex.Semen:
				cumpilationSettings ??= new Widget_CumpilationSettings();
				cumpilationSettings.Draw(contentRect);
				break;
			case (int)MainTabIndex.Nectar:
				nectarSettings ??= new Widget_NectarSettings();
				nectarSettings.Draw(contentRect);
				break;
			case (int)MainTabIndex.Integrations:
				advancedSettings.DrawSection(contentRect, (int)MainTabIndex.Integrations, subTabIndex);
				break;
			case (int)MainTabIndex.Data:
				milkableTable ??= new Widget_MilkableTable(namesToProducts);
				milkTagsTable ??= new Widget_MilkTagsTable(namesToProducts, productsToTags);
				raceOverridesWidget ??= new Widget_RaceOverrides();
				geneSetting ??= new Widget_GeneSetting(genes);
				if (subTabIndex == 0) milkableTable.Draw(contentRect);
				else if (subTabIndex == 1) milkTagsTable.Draw(contentRect);
				else if (subTabIndex == 2) raceOverridesWidget.Draw(contentRect);
				else geneSetting.Draw(contentRect);
				break;
			case (int)MainTabIndex.Debug:
				advancedSettings.DrawDevModeSection(contentRect);
				break;
		}
	}

	private void DrawAdvancedModeToggle(ref Rect inRect)
	{
		const float modeRowH = 28f;
		Rect row = new Rect(inRect.x, inRect.y, inRect.width, modeRowH);
		bool adv = settingsAdvancedMode;
		Widgets.CheckboxLabeled(row, "EM.SettingsAdvancedMode".Translate(), ref adv);
		TooltipHandler.TipRegion(row, "EM.SettingsAdvancedModeDesc".Translate());
		if (adv != settingsAdvancedMode)
		{
			settingsAdvancedMode = adv;
			EnsureTabVisible();
		}
		inRect.yMin = row.yMax + 4f;
	}

	/// <summary>简易模式下隐藏的主/子 Tab 被选中时，钳回可见项（mainTabIndex 为枚举值，不能用列表 Count 比较）。</summary>
	private void EnsureTabVisible()
	{
		if (!SettingsTabDefs.IsMainTabVisible(mainTabIndex, settingsAdvancedMode))
		{
			mainTabIndex = (int)MainTabIndex.Lactation;
			subTabIndex = 0;
			return;
		}
		string[] keys = SettingsTabDefs.GetSubTabKeys(mainTabIndex, settingsAdvancedMode);
		if (keys.Length == 0 || subTabIndex >= keys.Length || subTabIndex < 0)
			subTabIndex = 0;
	}

	private void BuildMainTabList(List<(int index, string label)> into)
	{
		into.Clear();
		void Add(MainTabIndex tab, string key)
		{
			int idx = (int)tab;
			if (!SettingsTabDefs.IsMainTabVisible(idx, settingsAdvancedMode))
				return;
			into.Add((idx, key.Translate()));
		}

		Add(MainTabIndex.Lactation, "EM.Tab.Lactation");
		Add(MainTabIndex.Semen, "EM.Tab.Semen");
		Add(MainTabIndex.Nectar, "EM.Tab.Nectar");
		Add(MainTabIndex.Data, "EM.Tab.Data");
		Add(MainTabIndex.Integrations, "EM.Tab.Integrations");
		Add(MainTabIndex.Debug, "EM.Tab.Debug");
	}

	private void BuildSubLabelList(List<string> into)
	{
		into.Clear();
		string[] keys = SettingsTabDefs.GetSubTabKeys(mainTabIndex, settingsAdvancedMode);
		for (int i = 0; i < keys.Length; i++)
			into.Add(keys[i].Translate());
	}
}
