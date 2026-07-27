using System;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 保存/恢复 GUI 状态；风格对齐 RJW <c>rjw.UiScope</c>（黄 Medium 分区标题）。
/// </summary>
readonly struct UiScope : IDisposable
{
	private readonly GameFont savedFont;
	private readonly TextAnchor savedAnchor;
	private readonly Color savedColor;
	private readonly bool savedWordWrap;
	private readonly Color savedBackgroundColor;
	private readonly Color savedContentColor;

	private readonly bool restoreFont;
	private readonly bool restoreAnchor;
	private readonly bool restoreColor;
	private readonly bool restoreWordWrap;
	private readonly bool restoreBackgroundColor;
	private readonly bool restoreContentColor;

	public UiScope(
		GameFont? font = null,
		TextAnchor? anchor = null,
		Color? color = null,
		bool? wordWrap = null,
		Color? backgroundColor = null,
		Color? contentColor = null)
	{
		savedFont = Text.Font;
		savedAnchor = Text.Anchor;
		savedColor = GUI.color;
		savedWordWrap = Text.WordWrap;
		savedBackgroundColor = GUI.backgroundColor;
		savedContentColor = GUI.contentColor;

		restoreFont = font.HasValue;
		restoreAnchor = anchor.HasValue;
		restoreColor = color.HasValue;
		restoreWordWrap = wordWrap.HasValue;
		restoreBackgroundColor = backgroundColor.HasValue;
		restoreContentColor = contentColor.HasValue;

		if (font.HasValue) Text.Font = font.Value;
		if (anchor.HasValue) Text.Anchor = anchor.Value;
		if (color.HasValue) GUI.color = color.Value;
		if (wordWrap.HasValue) Text.WordWrap = wordWrap.Value;
		if (backgroundColor.HasValue) GUI.backgroundColor = backgroundColor.Value;
		if (contentColor.HasValue) GUI.contentColor = contentColor.Value;
	}

	/// <summary>RJW 分区标题：Medium + 左对齐 + 黄色。</summary>
	public static UiScope title => new(font: GameFont.Medium, anchor: TextAnchor.MiddleLeft, color: Color.yellow);

	public void Dispose()
	{
		if (restoreFont) Text.Font = savedFont;
		if (restoreAnchor) Text.Anchor = savedAnchor;
		if (restoreColor) GUI.color = savedColor;
		if (restoreWordWrap) Text.WordWrap = savedWordWrap;
		if (restoreBackgroundColor) GUI.backgroundColor = savedBackgroundColor;
		if (restoreContentColor) GUI.contentColor = savedContentColor;
	}
}
