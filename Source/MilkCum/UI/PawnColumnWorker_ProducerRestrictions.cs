using System.Collections.Generic;
using System.Linq;
using System.Text;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 指定列：左自挤手/机亮灭，右他人名单非零摘要（全零显示「空」）。点开 Window_ProducerRestrictions。
/// </summary>
public class PawnColumnWorker_ProducerRestrictions : PawnColumnWorker
{
	const float BadgeGap = 2f;
	const float BadgePad = 3f;
	static readonly Color BadgeOnBg = new(0.42f, 0.62f, 0.32f, 0.55f);
	static readonly Color BadgeOffBg = new(0.28f, 0.28f, 0.28f, 0.55f);
	static readonly Color ButtonBg = new(0.32f, 0.26f, 0.18f, 0.92f);
	static readonly Color ButtonBorder = new(0.48f, 0.38f, 0.26f, 1f);

	public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
	{
		if (!TryGetShowFlags(pawn, out bool showMilk, out bool hasCum)) return;
		CompEquallyMilkable comp = pawn.CompEquallyMilkable();
		comp?.EnsureAllowedLists();
		comp?.EnsureMilkSettings();
		int suck = CountAlive(comp?.allowedSucklers);
		int hand = CountAlive(comp?.allowedHandMilkers);
		int mach = CountAlive(comp?.allowedMachineMilkers);
		int eat = CountAlive(comp?.allowedConsumers);
		bool selfHand = comp?.MilkSettings?.allowSelfHand ?? true;
		bool selfMach = comp?.MilkSettings?.allowSelfMachine ?? true;
		string listSummary = BuildListSummary(showMilk, suck, hand, mach, eat);

		Rect inner = rect.ContractedBy(1f);
		Widgets.DrawBoxSolid(inner, ButtonBg);
		GUI.color = ButtonBorder;
		Widgets.DrawBox(inner, 1);
		GUI.color = Color.white;
		if (Mouse.IsOver(rect))
			Widgets.DrawHighlight(rect);

		GameFont oldFont = Text.Font;
		TextAnchor oldAnchor = Text.Anchor;
		Color oldColor = GUI.color;

		Text.Font = GameFont.Tiny;
		float x = inner.x + BadgePad;
		if (showMilk)
		{
			float badgeH = Mathf.Min(16f, inner.height - 4f);
			float badgeW = Mathf.Max(16f, Text.CalcSize("EM.RestrictColSelfHandShort".Translate()).x + 6f);
			float badgeW2 = Mathf.Max(16f, Text.CalcSize("EM.RestrictColSelfMachineShort".Translate()).x + 6f);
			float by = inner.y + (inner.height - badgeH) * 0.5f;
			DrawSelfBadge(new Rect(x, by, badgeW, badgeH), "EM.RestrictColSelfHandShort".Translate(), selfHand);
			x += badgeW + BadgeGap;
			DrawSelfBadge(new Rect(x, by, badgeW2, badgeH), "EM.RestrictColSelfMachineShort".Translate(), selfMach);
			x += badgeW2 + BadgePad + 2f;
		}

		Text.Font = GameFont.Tiny;
		Text.Anchor = TextAnchor.MiddleLeft;
		GUI.color = Color.white;
		Widgets.Label(new Rect(x, inner.y, inner.xMax - x - BadgePad, inner.height), listSummary);

		Text.Font = oldFont;
		Text.Anchor = oldAnchor;
		GUI.color = oldColor;

		if (Widgets.ButtonInvisible(rect))
			Find.WindowStack.Add(new Window_ProducerRestrictions(pawn));

		if (Mouse.IsOver(rect))
		{
			string listTip;
			if (showMilk)
				listTip = string.Format("EM.RestrictColSummaryTip".Translate(), suck, hand, mach, eat);
			else if (hasCum)
				listTip = string.Format("EM.RestrictColSummaryEatOnlyCumTip".Translate(), eat);
			else
				listTip = string.Format("EM.RestrictColSummaryEatOnlyTip".Translate(), eat);
			string tip = "EM.ProducerRestrictionsColumnTip".Translate();
			if (showMilk)
			{
				string selfTip = string.Format(
					"EM.RestrictColSelfTip".Translate(),
					selfHand ? "EM.RestrictColOn".Translate() : "EM.RestrictColOff".Translate(),
					selfMach ? "EM.RestrictColOn".Translate() : "EM.RestrictColOff".Translate());
				tip += "\n" + selfTip;
			}
			if (hasCum && showMilk)
				tip += "\n" + "EM.RestrictColBothPartsTip".Translate();
			TooltipHandler.TipRegion(rect, tip + "\n\n" + listTip);
		}
	}

	static int CountAlive(IEnumerable<Pawn> list)
		=> list?.Count(p => p != null && !p.Destroyed) ?? 0;

	static void DrawSelfBadge(Rect r, string text, bool on)
	{
		Widgets.DrawBoxSolid(r, on ? BadgeOnBg : BadgeOffBg);
		Color old = GUI.color;
		GUI.color = on ? Color.white : new Color(0.65f, 0.65f, 0.65f);
		Text.Anchor = TextAnchor.MiddleCenter;
		Text.Font = GameFont.Tiny;
		Widgets.Label(r, text);
		GUI.color = old;
		Text.Anchor = TextAnchor.UpperLeft;
	}

	/// <summary>只显示非零段；全零为「空」。数字占位用 string.Format，避免 Translate(int×N) 吃掉 {2}。</summary>
	internal static string BuildListSummary(bool showMilk, int suck, int hand, int mach, int eat)
	{
		if (!showMilk)
		{
			if (eat <= 0) return "EM.RestrictColEmpty".Translate();
			return string.Format("EM.RestrictColPartEat".Translate(), eat);
		}
		var parts = new List<string>(4);
		if (suck > 0) parts.Add(string.Format("EM.RestrictColPartSuckle".Translate(), suck));
		if (hand > 0) parts.Add(string.Format("EM.RestrictColPartHand".Translate(), hand));
		if (mach > 0) parts.Add(string.Format("EM.RestrictColPartMachine".Translate(), mach));
		if (eat > 0) parts.Add(string.Format("EM.RestrictColPartEat".Translate(), eat));
		if (parts.Count == 0) return "EM.RestrictColEmpty".Translate();
		string sep = "EM.RestrictColSep".Translate();
		var sb = new StringBuilder();
		for (int i = 0; i < parts.Count; i++)
		{
			if (i > 0) sb.Append(sep);
			sb.Append(parts[i]);
		}
		return sb.ToString();
	}

	/// <summary>人形，或有产奶部位/动物预配置，或有射液生殖器 → 可开指定。</summary>
	internal static bool ShouldShowFor(Pawn pawn)
		=> TryGetShowFlags(pawn, out _, out _);

	static bool TryGetShowFlags(Pawn pawn, out bool showMilk, out bool hasCum)
	{
		showMilk = false;
		hasCum = false;
		if (pawn?.CompEquallyMilkable() == null) return false;
		showMilk = pawn.ShowsMilkRestrictionColumns();
		hasCum = pawn.HasOrgasmFluidGenitals();
		if (pawn.RaceProps?.Humanlike == true) return true;
		return showMilk || hasCum;
	}

	protected override string GetHeaderTip(PawnTable table)
		=> "EM.ProducerRestrictionsColumnTip".Translate();

	public override int GetMinWidth(PawnTable table) => 108;
	public override int GetOptimalWidth(PawnTable table) => 140;
}
