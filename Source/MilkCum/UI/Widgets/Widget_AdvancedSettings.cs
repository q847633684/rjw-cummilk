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
	/// <summary>泌乳相关设置页内二级标题：灰标题 + 可选说明，与下方控件成组。</summary>
	private static void DrawEmUISectionHeading(Listing_Standard list, string titleKey, string descKey = null, float gapBefore = 10f)
	{
		if (gapBefore > 0f)
			list.Gap(gapBefore);
		GUI.color = Color.gray;
		list.Label(titleKey.Translate());
		if (descKey != null)
		{
			string d = descKey.Translate();
			if (!string.IsNullOrEmpty(d))
				list.Label(d);
		}
		GUI.color = Color.white;
		list.Gap(4f);
	}

	/// <summary>与 RJW / 原版习惯一致：每子区段在视口高度之上额外需要的高度（上一帧由 Listing 测量）。</summary>
	private readonly Dictionary<int, float> _advancedSectionScrollExtras = new();

	private int _lastAdvancedScrollKey = -1;
	private Vector2 _sectionScrollPosition = Vector2.zero;

	// 数值平衡子 Tab（拟真 SYS 与导管/适应数值分栏，避免混在同一页）
	private const int SubTabBalance_Core = 0;
	private const int SubTabBalance_Realism = 1;
	private const int SubTabBalance_AdvancedModel = 2;
	private const int SubTabBalance_ColonistExtras = 3;

	private static int MakeAdvancedScrollKey(int mainTab, int subTab) => unchecked(mainTab * 256 + subTab);

	/// <summary>按 mainTab 分发到泌乳子页、权限菜单、联动等（泌乳哺乳子 Tab 由 UI 直接绘制；精液 Ballz 已折叠进 Cum 页）。</summary>
	public void DrawSection(Rect inRect, int mainTab, int subTab)
	{
		int sectionKey = MakeAdvancedScrollKey(mainTab, subTab);
		if (sectionKey != _lastAdvancedScrollKey)
		{
			_sectionScrollPosition = Vector2.zero;
			_lastAdvancedScrollKey = sectionKey;
		}

		float topMargin = 36f;
		Rect scrollViewRect = new Rect(inRect.x, inRect.y + topMargin, inRect.width, inRect.height - topMargin);
		_advancedSectionScrollExtras.TryGetValue(sectionKey, out float scrollExtra);
		SettingsWidgets.DrawScrollable(scrollViewRect, ref _sectionScrollPosition, ref scrollExtra,
			c => DrawAdvancedMainContent(c, mainTab, subTab));
		_advancedSectionScrollExtras[sectionKey] = scrollExtra;
	}

	private float DrawAdvancedMainContent(Rect content, int mainTab, int subTab)
	{
		if (mainTab == (int)MainTabIndex.Lactation)
		{
			// 下标与 SettingsTabDefs.LactationSubsAdvanced / LactationSub 对齐
			if (subTab == SettingsTabDefs.LactationSub.Core)
				return DrawBreastPoolMain(content, SubTabBalance_Core);
			if (subTab == SettingsTabDefs.LactationSub.HealthRisk)
				return DrawHealthSection(content);
			if (subTab == SettingsTabDefs.LactationSub.Realism)
				return DrawBreastPoolMain(content, SubTabBalance_Realism);
			if (subTab == SettingsTabDefs.LactationSub.AdvancedModel)
				return DrawBreastPoolMain(content, SubTabBalance_AdvancedModel);
			if (subTab == SettingsTabDefs.LactationSub.ColonistExtras)
				return DrawBreastPoolMain(content, SubTabBalance_ColonistExtras);
			if (subTab == SettingsTabDefs.LactationSub.Cattle)
				return DrawCattleConditioningSection(content);
			return content.height;
		}
		if (mainTab == (int)MainTabIndex.Permissions && subTab == 0)
			return DrawPermissionsMenuSection(content);
		if (mainTab == (int)MainTabIndex.Integrations)
			return DrawIntegrationSectionExtended(content);
		return content.height;
	}
}
