using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>
/// 设置窗共用绘制：图标主 Tab、芯片子导航、可搜索 Listing 行。风格对齐 RJW（搜索 + 一行一项 + Tooltip）。
/// 见 记忆库/design/设置UI-RJW风格导航。
/// </summary>
public static class SettingsUi
{
	public const float TabHeight = 32f;
	public const float ChipHeight = 28f;
	public const float Row = 30f;

	public static bool Matches(QuickSearchFilter filter, params string[] texts)
	{
		if (filter == null || !filter.Active)
			return true;
		foreach (string t in texts)
		{
			if (string.IsNullOrEmpty(t))
				continue;
			if (filter.Matches(t))
				return true;
		}
		return false;
	}

	public static bool MatchesKeys(QuickSearchFilter filter, params string[] translateKeys)
	{
		if (filter == null || !filter.Active)
			return true;
		foreach (string key in translateKeys)
		{
			if (string.IsNullOrEmpty(key))
				continue;
			if (Matches(filter, key.Translate()))
				return true;
		}
		return false;
	}

	/// <summary>等宽图标 Tab（RJW 式）。返回是否点中了新 Tab。</summary>
	public static void DrawIconTabs(Rect inRect, IReadOnlyList<SettingsTabSpec> tabs, ref int selected)
	{
		if (tabs == null || tabs.Count == 0)
			return;
		float spacing = 5f;
		float available = inRect.width - 10f;
		float tabW = (available - (tabs.Count - 1) * spacing) / tabs.Count;
		float x = inRect.x + 5f;
		float y = inRect.y + 2f;
		for (int i = 0; i < tabs.Count; i++)
		{
			SettingsTabSpec tab = tabs[i];
			Rect tabRect = new(x + i * (tabW + spacing), y, tabW, TabHeight);
			bool isSelected = selected == i;
			Widgets.DrawOptionBackground(tabRect, isSelected);
			if (Widgets.ButtonInvisible(tabRect))
			{
				selected = i;
				SoundDefOf.Click.PlayOneShotOnCamera();
			}
			Texture2D icon = tab.Icon;
			Rect iconR = new(tabRect.x + 8f, tabRect.y + (tabRect.height - 20f) / 2f, 20f, 20f);
			if (icon != null)
				GUI.DrawTexture(iconR, icon);
			Rect labelR = new(iconR.xMax + 8f, tabRect.y, tabRect.width - (iconR.width + 16f), tabRect.height);
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.LabelFit(labelR, tab.Label);
			Text.Anchor = TextAnchor.UpperLeft;
		}
	}

	/// <summary>扁芯片子导航（替代第二层 TabDrawer）。</summary>
	public static void DrawChips(Rect inRect, IReadOnlyList<string> labels, ref int selected)
	{
		if (labels == null || labels.Count == 0)
			return;
		float gap = 4f;
		float x = inRect.x;
		float y = inRect.y;
		float maxX = inRect.xMax;
		Text.Font = GameFont.Tiny;
		for (int i = 0; i < labels.Count; i++)
		{
			string label = labels[i];
			Vector2 size = Text.CalcSize(label);
			float w = Mathf.Max(size.x + 16f, 56f);
			if (x + w > maxX && x > inRect.x)
			{
				x = inRect.x;
				y += ChipHeight + 2f;
			}
			Rect r = new(x, y, w, ChipHeight);
			bool on = selected == i;
			Widgets.DrawOptionBackground(r, on);
			if (Widgets.ButtonInvisible(r))
			{
				selected = i;
				SoundDefOf.Click.PlayOneShotOnCamera();
			}
			Text.Anchor = TextAnchor.MiddleCenter;
			Widgets.Label(r, label);
			Text.Anchor = TextAnchor.UpperLeft;
			x += w + gap;
		}
		Text.Font = GameFont.Small;
	}

	public static float ChipsHeight(IReadOnlyList<string> labels, float width)
	{
		if (labels == null || labels.Count == 0)
			return 0f;
		float gap = 4f;
		float x = 0f;
		int rows = 1;
		Text.Font = GameFont.Tiny;
		for (int i = 0; i < labels.Count; i++)
		{
			float w = Mathf.Max(Text.CalcSize(labels[i]).x + 16f, 56f);
			if (x + w > width && x > 0f)
			{
				rows++;
				x = 0f;
			}
			x += w + gap;
		}
		Text.Font = GameFont.Small;
		return rows * (ChipHeight + 2f);
	}

	public static void SectionHeader(Listing_Standard list, string titleKey, string tipKey = null)
	{
		list.GapLine(6f);
		list.Gap(4f);
		GUI.color = Color.gray;
		Rect r = list.GetRect(Text.LineHeight);
		Widgets.Label(r, titleKey.Translate());
		GUI.color = Color.white;
		if (!string.IsNullOrEmpty(tipKey))
			TooltipHandler.TipRegion(r, tipKey.Translate());
		list.Gap(2f);
	}

	public static bool Checkbox(Listing_Standard list, QuickSearchFilter filter, string labelKey, ref bool value, string tipKey = null)
	{
		if (!MatchesKeys(filter, labelKey, tipKey))
			return false;
		Rect r = list.GetRect(Row);
		Widgets.CheckboxLabeled(r, labelKey.Translate(), ref value, false);
		if (!string.IsNullOrEmpty(tipKey))
			TooltipHandler.TipRegion(r, tipKey.Translate());
		list.Gap(2f);
		return true;
	}

	public static bool Slider(Listing_Standard list, QuickSearchFilter filter, string labelKey, ref float value, FloatRange range, float roundTo, string tipKey = null, Func<float, string> labelFmt = null)
	{
		if (!MatchesKeys(filter, labelKey, tipKey))
			return false;
		string label = labelFmt != null ? labelFmt(value) : labelKey.Translate(value);
		Rect r = list.GetRect(Row);
		Widgets.HorizontalSlider(r, ref value, range, label, roundTo);
		if (!string.IsNullOrEmpty(tipKey))
			TooltipHandler.TipRegion(r, tipKey.Translate());
		list.Gap(2f);
		return true;
	}

	static readonly Dictionary<string, Texture2D> iconCache = new();

	public static Texture2D Icon(string path)
	{
		if (string.IsNullOrEmpty(path))
			return BaseContent.BadTex;
		if (iconCache.TryGetValue(path, out Texture2D cached))
			return cached;
		Texture2D tex = ContentFinder<Texture2D>.Get(path, false);
		if (tex == null)
			tex = BaseContent.BadTex;
		iconCache[path] = tex;
		return tex;
	}
}

public readonly struct SettingsTabSpec
{
	public readonly string Label;
	public readonly Texture2D Icon;

	public SettingsTabSpec(string label, Texture2D icon)
	{
		Label = label;
		Icon = icon;
	}
}
