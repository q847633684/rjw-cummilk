using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>
/// 设置导航外壳：主 Tab 对齐 RJW（等宽 DrawOptionBackground + 图标）；
/// 子 Tab 用次级芯片条（无图标、可换行），避免多层 TabDrawer 叠压与过挤。
/// 见 记忆库/design/设置UI-RJW风格.md。
/// </summary>
public static class SettingsTabChrome
{
	public const float MainTabHeight = 36f;
	public const float SubChipHeight = 28f;
	public const float TabSpacing = 5f;
	public const float RowPad = 5f;

	private static readonly Dictionary<int, Texture2D> MainIconCache = new();

	private static readonly Dictionary<int, string> MainIconPaths = new()
	{
		{ (int)Core.Settings.MainTabIndex.Lactation, "UI/Icons/Milk" },
		{ (int)Core.Settings.MainTabIndex.Semen, "UI/Icons/Options/OptionsGeneral" },
		{ (int)Core.Settings.MainTabIndex.Nectar, "UI/Icons/ThingCategories/Foods" },
		{ (int)Core.Settings.MainTabIndex.Data, "UI/Icons/ThingCategories/Items" },
		{ (int)Core.Settings.MainTabIndex.Integrations, "UI/Icons/Options/OptionsGameplay" },
		{ (int)Core.Settings.MainTabIndex.Debug, "UI/Icons/Options/OptionsDev" },
	};

	public static Texture2D GetMainTabIcon(int mainTabIndex)
	{
		if (MainIconCache.TryGetValue(mainTabIndex, out Texture2D cached) && cached != null)
			return cached;
		string path = MainIconPaths.TryGetValue(mainTabIndex, out string p) ? p : "UI/Icons/Options/OptionsGeneral";
		Texture2D tex = ContentFinder<Texture2D>.Get(path, reportFailure: false)
			?? ContentFinder<Texture2D>.Get("UI/Icons/Options/OptionsGeneral", reportFailure: false)
			?? BaseContent.BadTex;
		MainIconCache[mainTabIndex] = tex;
		return tex;
	}

	/// <summary>
	/// 绘制 RJW 式主 Tab 行。返回占用高度（含上下边距）。
	/// <paramref name="tabs"/> 为 (枚举下标, 已翻译标签)。
	/// </summary>
	public static float DrawMainTabs(Rect inRect, IReadOnlyList<(int index, string label)> tabs, int selectedIndex, System.Action<int> onSelect)
	{
		if (tabs == null || tabs.Count == 0) return 0f;

		float tabY = inRect.y + RowPad;
		float availableWidth = inRect.width - 2f * RowPad;
		float tabWidth = (availableWidth - (tabs.Count - 1) * TabSpacing) / tabs.Count;
		float startX = inRect.x + RowPad;

		for (int i = 0; i < tabs.Count; i++)
		{
			(int index, string label) = tabs[i];
			bool selected = selectedIndex == index;
			Rect tabRect = new(startX + i * (tabWidth + TabSpacing), tabY, tabWidth, MainTabHeight);
			Widgets.DrawOptionBackground(tabRect, selected);
			if (Widgets.ButtonInvisible(tabRect))
			{
				onSelect?.Invoke(index);
				SoundDefOf.Click.PlayOneShotOnCamera();
			}

			Rect iconRect = new(tabRect.x + 8f, tabRect.y + (tabRect.height - 20f) / 2f, 20f, 20f);
			GUI.DrawTexture(iconRect, GetMainTabIcon(index));
			using (new UiScope(anchor: TextAnchor.MiddleLeft))
			{
				Widgets.LabelFit(new Rect(iconRect.xMax + 8f, tabRect.y, tabRect.width - (iconRect.width + 16f), tabRect.height), label);
			}
		}

		return MainTabHeight + 2f * RowPad;
	}

	/// <summary>
	/// 子 Tab 芯片条：等分一行；过窄时 LabelFit。返回占用高度。
	/// 多于 6 个时自动略缩间距，仍保持单行（泌乳专业最多 7）。
	/// </summary>
	public static float DrawSubChips(Rect inRect, IReadOnlyList<string> labels, int selectedIndex, System.Action<int> onSelect)
	{
		if (labels == null || labels.Count == 0) return 0f;

		float y = inRect.y + 2f;
		float availableWidth = inRect.width - 2f * RowPad;
		float spacing = labels.Count > 5 ? 3f : TabSpacing;
		float chipW = (availableWidth - (labels.Count - 1) * spacing) / labels.Count;
		float startX = inRect.x + RowPad;

		Text.Font = GameFont.Tiny;
		for (int i = 0; i < labels.Count; i++)
		{
			bool selected = selectedIndex == i;
			Rect chip = new(startX + i * (chipW + spacing), y, chipW, SubChipHeight);
			Widgets.DrawOptionBackground(chip, selected);
			if (Widgets.ButtonInvisible(chip))
			{
				onSelect?.Invoke(i);
				SoundDefOf.Click.PlayOneShotOnCamera();
			}
			using (new UiScope(font: GameFont.Tiny, anchor: TextAnchor.MiddleCenter))
				Widgets.LabelFit(chip.ContractedBy(2f), labels[i]);
		}
		Text.Font = GameFont.Small;
		return SubChipHeight + 6f;
	}
}
