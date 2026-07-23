using System;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 设置页共用：滚动测量、区块标题、带 tip 控件、父子灰显。
/// 见 记忆库/design/列表滚动与固定contentHeight.md。
/// </summary>
public static class SettingsWidgets
{
	private const float BottomPadding = 32f;

	public static void DrawScrollable(Rect viewRect, ref Vector2 scrollPos, ref float scrollExtra, Func<Rect, float> drawContent)
	{
		float viewH = Mathf.Max(1f, viewRect.height);
		float contentH = viewH + scrollExtra;
		Rect scrollContent = new(0f, 0f, Mathf.Max(1f, viewRect.width - 16f), contentH);

		float measuredH;
		Widgets.BeginScrollView(viewRect, ref scrollPos, scrollContent);
		try
		{
			measuredH = drawContent(scrollContent);
		}
		finally
		{
			Widgets.EndScrollView();
		}

		float scrollSlack = Mathf.Max(0f, measuredH + BottomPadding - viewH);
		scrollExtra = scrollSlack;
		if (scrollPos.y > scrollSlack)
			scrollPos.y = scrollSlack;
	}

	public static void SectionHeading(Listing_Standard list, string titleKey, string descKey = null, float gapBefore = 10f)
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

	public static void CheckboxLabeledWithTip(Listing_Standard list, string labelKey, string descKey, ref bool value)
	{
		Rect r = list.GetRect(Text.LineHeight);
		Widgets.CheckboxLabeled(r, labelKey.Translate(), ref value);
		string tip = descKey.Translate();
		if (!string.IsNullOrEmpty(tip))
			TooltipHandler.TipRegion(r, tip);
	}

	public static void LabelValue(Listing_Standard list, string labelKey, string value)
	{
		list.Label("EM.LabelValue".Translate(labelKey.Translate(), value));
	}

	public static void LabelValueWithTip(Listing_Standard list, string labelKey, string descKey, string value)
	{
		Rect r = list.GetRect(Text.LineHeight);
		Widgets.Label(r, "EM.LabelValue".Translate(labelKey.Translate(), value));
		string tip = descKey.Translate();
		if (!string.IsNullOrEmpty(tip))
			TooltipHandler.TipRegion(r, tip);
	}

	/// <summary>父开关关闭时灰显后续控件；返回后调用方须 EndDisabled。</summary>
	public static void BeginDisabled(bool disabled)
	{
		if (disabled)
			GUI.enabled = false;
	}

	public static void EndDisabled(bool wasDisabled)
	{
		if (wasDisabled)
			GUI.enabled = true;
	}

	/// <summary>可点击折叠标题；返回当前是否展开。</summary>
	public static bool FoldoutHeader(Listing_Standard list, ref bool expanded, string titleKey, string tipKey = null)
	{
		Rect r = list.GetRect(Text.LineHeight + 2f);
		string mark = expanded ? "▼ " : "▶ ";
		Widgets.DrawHighlightIfMouseover(r);
		if (Widgets.ButtonInvisible(r))
			expanded = !expanded;
		Widgets.Label(r, mark + titleKey.Translate());
		if (tipKey != null)
		{
			string tip = tipKey.Translate();
			if (!string.IsNullOrEmpty(tip))
				TooltipHandler.TipRegion(r, tip);
		}
		return expanded;
	}

	/// <summary>「恢复本页默认」按钮；点击时执行 resetAction。</summary>
	public static bool ResetPageButton(Listing_Standard list, Action resetAction)
	{
		Rect r = list.GetRect(28f);
		if (!Widgets.ButtonText(r, "EM.ResetPageDefaults".Translate()))
			return false;
		resetAction?.Invoke();
		return true;
	}

	/// <summary>搜索框一行：左侧标签 + 右侧 TextField。</summary>
	public static string SearchField(Rect row, string label, string filter)
	{
		float labelW = Mathf.Min(120f, row.width * 0.25f);
		Widgets.Label(new Rect(row.x, row.y, labelW, row.height), label);
		return Widgets.TextField(new Rect(row.x + labelW + 4f, row.y, row.width - labelW - 4f, row.height), filter ?? "");
	}
}

/// <summary>兼容旧名：转调 SettingsWidgets。</summary>
public static class SettingsScrollHelper
{
	public static void DrawScrollable(Rect viewRect, ref Vector2 scrollPos, ref float scrollExtra, Func<Rect, float> drawContent)
		=> SettingsWidgets.DrawScrollable(viewRect, ref scrollPos, ref scrollExtra, drawContent);

	public static void CheckboxLabeledWithTip(Listing_Standard list, string labelKey, string descKey, ref bool value)
		=> SettingsWidgets.CheckboxLabeledWithTip(list, labelKey, descKey, ref value);

	public static void LabelValue(Listing_Standard list, string labelKey, string value)
		=> SettingsWidgets.LabelValue(list, labelKey, value);

	public static void LabelValueWithTip(Listing_Standard list, string labelKey, string descKey, string value)
		=> SettingsWidgets.LabelValueWithTip(list, labelKey, descKey, value);
}
