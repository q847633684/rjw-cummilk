using System;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 设置页共用：滚动测量、RJW 风格标题/滑条/嵌套区、带 tip 控件。
/// 见 记忆库/design/列表滚动与固定contentHeight.md、记忆库/design/设置UI-RJW风格.md。
/// </summary>
public static class SettingsWidgets
{
	private const float BottomPadding = 32f;

	/// <summary>RJW 常用双栏列宽系数（相对内容宽）。</summary>
	public const float TwoColumnWidthFactor = 2.05f;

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

	/// <summary>创建 Listing：可选 RJW 式双栏。</summary>
	public static Listing_Standard BeginListing(Rect content, bool twoColumn = false)
	{
		var list = new Listing_Standard { maxOneColumn = true };
		list.ColumnWidth = twoColumn
			? content.width / TwoColumnWidthFactor
			: Mathf.Max(1f, content.width - 20f);
		list.Begin(content);
		list.Gap(12f);
		return list;
	}

	/// <summary>RJW 黄 Medium 分区标题；desc 用灰色小字（非标题色）。</summary>
	public static void SectionHeading(Listing_Standard list, string titleKey, string descKey = null, float gapBefore = 10f)
	{
		if (gapBefore > 0f)
			list.Gap(gapBefore);
		using (UiScope.title)
			list.Label(titleKey.Translate());
		if (descKey != null)
		{
			string d = descKey.Translate();
			if (!string.IsNullOrEmpty(d))
			{
				GUI.color = Color.gray;
				list.Label(d);
				GUI.color = Color.white;
			}
		}
		list.Gap(4f);
	}

	/// <summary>已翻译字符串版标题（哺乳页等用 Lang 拼句时）。</summary>
	public static void SectionHeadingText(Listing_Standard list, string title, string desc = null, float gapBefore = 10f)
	{
		if (gapBefore > 0f)
			list.Gap(gapBefore);
		using (UiScope.title)
			list.Label(title);
		if (!string.IsNullOrEmpty(desc))
		{
			GUI.color = Color.gray;
			list.Label(desc);
			GUI.color = Color.white;
		}
		list.Gap(4f);
	}

	public static void GapLineSection(Listing_Standard list, float gapAfter = 12f)
	{
		list.GapLine();
		list.Gap(gapAfter);
	}

	/// <summary>对齐 RJW：CheckboxLabeled(label, ref, tip)。</summary>
	public static void CheckboxLabeledWithTip(Listing_Standard list, string labelKey, string descKey, ref bool value)
	{
		string tip = descKey != null ? descKey.Translate() : null;
		list.CheckboxLabeled(labelKey.Translate(), ref value, tip);
	}

	public static void CheckboxLabeledText(Listing_Standard list, string label, ref bool value, string tip = null)
	{
		list.CheckboxLabeled(label, ref value, tip);
	}

	public static void LabelValue(Listing_Standard list, string labelKey, string value)
	{
		list.Label("EM.LabelValue".Translate(labelKey.Translate(), value));
	}

	public static void LabelValueWithTip(Listing_Standard list, string labelKey, string descKey, string value)
	{
		string tip = descKey != null ? descKey.Translate() : null;
		list.Label("EM.LabelValue".Translate(labelKey.Translate(), value), -1f, tip != null ? new TipSignal(tip) : (TipSignal?)null);
	}

	/// <summary>RJW 式：先 Label（含当前值）再 Slider；tip 可选。</summary>
	public static float SliderLabeled(Listing_Standard list, string labelWithValue, float value, float min, float max, string tip = null)
	{
		if (tip != null)
			list.Label(labelWithValue, -1f, new TipSignal(tip));
		else
			list.Label(labelWithValue);
		return list.Slider(value, min, max);
	}

	/// <summary>Keyed 标签 + 数值格式；tip 用 descKey。</summary>
	public static float SliderKeyed(Listing_Standard list, string labelKey, string descKey, float value, float min, float max, string valueText)
	{
		string tip = descKey != null ? descKey.Translate() : null;
		string label = labelKey.Translate(valueText);
		// 部分键已把数值嵌进 Translate 参数；若键无占位符则 Translate(valueText) 仍可读，否则回退 LabelValue
		if (string.IsNullOrEmpty(label) || label == labelKey)
			label = "EM.LabelValue".Translate(labelKey.Translate(), valueText);
		return SliderLabeled(list, label, value, min, max, tip);
	}

	/// <summary>父开关下的嵌套区（RJW BeginSection）；返回后调用方须 EndNested。</summary>
	public static Listing_Standard BeginNested(Listing_Standard parent, float height)
	{
		return parent.BeginSection(height);
	}

	public static void EndNested(Listing_Standard parent, Listing_Standard section)
	{
		parent.EndSection(section);
		parent.Gap(4f);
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
		using (UiScope.title)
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
