using System.Collections.Generic;
using System.Linq;
using Verse.Sound;
using MilkCum.Core.Settings;
using MilkCum.Core.Utils;
using MilkCum.Fluids.Cum.Leaking;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 产奶者指定：直接吸 / 挤奶 / 制品三条通道（ADR-008/010）。
/// 空名单=继承默认；非空=显式名单。见 记忆库/design/谁能喝-权限规格.md。
/// </summary>
public class Window_ProducerRestrictions : Window
{
	private readonly Pawn producer;
	private readonly CompEquallyMilkable comp;
	private const float EntryHeight = 28f;
	private const float HeaderHeight = 24f;
	private const float CheckboxColWidth = 28f;
	private const float IconSize = 24f;
	private const float ScrollGap = 16f;
	private const float AllowSelfNarrowThreshold = 520f;

	private Vector2 tableScrollPosition;
	private static readonly List<Pawn> tmpFiltered = new();

	public Window_ProducerRestrictions(Pawn pawn)
	{
		producer = pawn;
		comp = pawn?.CompEquallyMilkable();
		closeOnClickedOutside = true;
		draggable = true;
		optionalTitle = "EM.ProducerRestrictionsTitle".Translate(producer?.LabelShort ?? "");
		absorbInputAroundWindow = true;
	}

	private void FillFilteredPawns(List<Pawn> outList)
	{
		if (producer?.Map == null || outList == null) return;
		List<Pawn> source = producer.Map.mapPawns.FreeColonistsAndPrisoners;
		for (int i = 0; i < source.Count; i++)
		{
			Pawn p = source[i];
			if (p != producer && p != null && !p.Destroyed)
				outList.Add(p);
		}
	}

	private List<Pawn> GetFilteredPawnsSorted()
	{
		tmpFiltered.Clear();
		FillFilteredPawns(tmpFiltered);
		tmpFiltered.SortBy(x => x.LabelShort);
		return tmpFiltered;
	}

	private static string GetRelationLabel(Pawn producer, Pawn other)
	{
		if (producer == null || other == null) return "—";
		var rel = PawnRelationUtility.GetMostImportantRelation(producer, other);
		if (rel == null) return "—";
		try { return rel.GetGenderSpecificLabel(producer); }
		catch { return rel.label ?? "—"; }
	}

	private bool IsAllowedBreastfeed(Pawn p, ISet<Pawn> defaultBreastfeedersWhenEmpty)
	{
		if (comp?.allowedBreastfeeders == null) return false;
		if (comp.allowedBreastfeeders.Count > 0) return comp.allowedBreastfeeders.Contains(p);
		if (defaultBreastfeedersWhenEmpty != null) return defaultBreastfeedersWhenEmpty.Contains(p);
		return MilkPermissionExtensions.GetDefaultSucklers(producer).Contains(p);
	}

	private void SetAllowedBreastfeed(Pawn p, bool allow)
	{
		if (comp == null) return;
		SetAllowedWithDefaults(comp.allowedBreastfeeders, p, allow, MilkPermissionExtensions.GetDefaultSucklers(producer));
	}

	private bool IsAllowedMilking(Pawn p, ISet<Pawn> defaultMilkersWhenEmpty)
	{
		if (comp?.allowedMilkers == null) return false;
		if (comp.allowedMilkers.Count > 0) return comp.allowedMilkers.Contains(p);
		if (defaultMilkersWhenEmpty != null) return defaultMilkersWhenEmpty.Contains(p);
		return MilkPermissionExtensions.GetDefaultMilkers(producer).Contains(p);
	}

	private void SetAllowedMilking(Pawn p, bool allow)
	{
		if (comp == null) return;
		SetAllowedWithDefaults(comp.allowedMilkers, p, allow, MilkPermissionExtensions.GetDefaultMilkers(producer));
	}

	private void SetAllowedWithDefaults(List<Pawn> allowedList, Pawn p, bool allow, IEnumerable<Pawn> defaults)
	{
		if (comp == null || allowedList == null || p == null) return;
		comp.EnsureAllowedLists();

		if (allow)
		{
			if (!allowedList.Contains(p))
			{
				allowedList.Add(p);
				SoundDefOf.Click.PlayOneShotOnCamera();
			}
			return;
		}

		if (allowedList.Count == 0)
		{
			foreach (Pawn x in defaults)
			{
				if (x == null || x.Destroyed) continue;
				if (!(producer.MapHeld == null || x.MapHeld == null || x.MapHeld == producer.MapHeld)) continue;
				if (!allowedList.Contains(x))
					allowedList.Add(x);
			}
		}

		if (allowedList.Remove(p))
			SoundDefOf.Click.PlayOneShotOnCamera();
	}

	private bool IsAllowedConsumer(Pawn p, ISet<Pawn> defaultConsumersWhenEmpty)
	{
		if (comp?.allowedConsumers == null) return false;
		if (comp.allowedConsumers.Count > 0) return comp.allowedConsumers.Contains(p);
		if (defaultConsumersWhenEmpty != null) return defaultConsumersWhenEmpty.Contains(p);
		return MilkPermissionExtensions.GetDefaultConsumers(producer).Contains(p);
	}

	private void SetAllowedConsumer(Pawn p, bool allow)
	{
		if (comp == null) return;
		SetAllowedWithDefaults(comp.allowedConsumers, p, allow, MilkPermissionExtensions.GetDefaultConsumers(producer));
	}

	private void RestoreAllListDefaults()
	{
		if (comp == null) return;
		comp.EnsureAllowedLists();
		comp.allowedBreastfeeders?.Clear();
		comp.allowedMilkers?.Clear();
		comp.allowedConsumers?.Clear();
		SoundDefOf.Click.PlayOneShotOnCamera();
	}

	private string BuildRuleSummary()
	{
		if (producer == null) return "";
		if (producer.IsColonyResourceMilkProducer())
			return "EM.RestrictionsRuleSummarySlavePrisoner".Translate(producer.LabelShort);
		return "EM.RestrictionsRuleSummaryColonist".Translate(producer.LabelShort);
	}

	private static string ListModeLabel(List<Pawn> list)
	{
		if (list == null || list.Count == 0)
			return "EM.RestrictionsListModeInherited".Translate();
		return "EM.RestrictionsListModeExplicit".Translate(list.Count);
	}

	public override void DoWindowContents(Rect inRect)
	{
		if (comp == null) return;
		Text.Font = GameFont.Small;
		float y = inRect.y;

		DrawAllowSelfSection(inRect.x, ref y, inRect.width);

		if (comp?.MilkSettings != null && producer.gender == Gender.Female)
			DrawBreastfeedGates(inRect.x, ref y, inRect.width);

		// 规则摘要（谁能喝）
		GUI.color = new Color(0.85f, 0.85f, 0.55f);
		Rect summaryRect = new(inRect.x, y, inRect.width, Text.CalcHeight(BuildRuleSummary(), inRect.width));
		Widgets.Label(summaryRect, BuildRuleSummary());
		GUI.color = Color.white;
		y = summaryRect.yMax + 4f;

		GUI.color = Color.gray;
		Widgets.Label(new Rect(inRect.x, y, inRect.width, HeaderHeight), "EM.RestrictionsAllowOthersSection".Translate());
		GUI.color = Color.white;
		y += HeaderHeight + 2f;

		bool showBreastfeedColumn = producer.gender == Gender.Female;
		bool showMilkingColumn = showBreastfeedColumn;
		bool forCumProducts = producer.gender == Gender.Male && !producer.IsLactating();
		bool showConsumersColumn = forCumProducts
			? MilkCumSettings.IsProducerRestrictionConsumersEffectiveForCumProducts()
			: MilkCumSettings.IsProducerRestrictionConsumersEffectiveForMilkProducts();

		comp.EnsureAllowedLists();

		// 名单模式行 + 恢复默认
		string modeParts = "";
		if (showBreastfeedColumn)
			modeParts += "EM.RestrictionsChannelBreastfeed".Translate() + ": " + ListModeLabel(comp.allowedBreastfeeders) + "  ";
		if (showMilkingColumn)
			modeParts += "EM.RestrictionsChannelMilking".Translate() + ": " + ListModeLabel(comp.allowedMilkers) + "  ";
		if (showConsumersColumn)
			modeParts += "EM.RestrictionsChannelConsume".Translate() + ": " + ListModeLabel(comp.allowedConsumers);
		GUI.color = Color.gray;
		float modeH = Text.CalcHeight(modeParts, inRect.width - 140f);
		Widgets.Label(new Rect(inRect.x, y, inRect.width - 140f, modeH), modeParts);
		GUI.color = Color.white;
		if (Widgets.ButtonText(new Rect(inRect.xMax - 136f, y, 132f, 28f), "EM.RestrictionsRestoreDefaults".Translate()))
			RestoreAllListDefaults();
		y += Mathf.Max(modeH, 28f) + 6f;

		ISet<Pawn> cachedDefaultBreastfeeders = null;
		ISet<Pawn> cachedDefaultMilkers = null;
		ISet<Pawn> cachedDefaultConsumers = null;
		bool inheritBreast = showBreastfeedColumn && comp.allowedBreastfeeders.Count == 0;
		bool inheritMilk = showMilkingColumn && comp.allowedMilkers.Count == 0;
		bool inheritConsume = showConsumersColumn && comp.allowedConsumers.Count == 0;
		if (inheritBreast)
			cachedDefaultBreastfeeders = MilkPermissionExtensions.GetDefaultSucklers(producer).Where(x => !x.IsUnfreeColonyHuman()).ToHashSet();
		if (inheritMilk)
			cachedDefaultMilkers = MilkPermissionExtensions.GetDefaultMilkers(producer).ToHashSet();
		if (inheritConsume)
			cachedDefaultConsumers = MilkPermissionExtensions.GetDefaultConsumers(producer).ToHashSet();

		float nameW = Mathf.Max(80f, inRect.width * 0.35f);
		float relW = Mathf.Min(80f, inRect.width * 0.2f);
		float breastfeedW = showBreastfeedColumn ? CheckboxColWidth + 4f : 0f;
		float milkingW = showMilkingColumn ? CheckboxColWidth + 4f : 0f;
		float consumeW = showConsumersColumn ? CheckboxColWidth + 4f : 0f;
		float rest = inRect.width - nameW - relW - breastfeedW - milkingW - consumeW;
		if (rest < 0f) { relW += rest; rest = 0f; }
		else { relW += rest; }

		GUI.color = Color.gray;
		Rect hName = new(inRect.x, y, nameW, HeaderHeight);
		Widgets.Label(hName, "EM.RestrictionsTableHeaderName".Translate());
		Rect hRel = new(hName.xMax, y, relW, HeaderHeight);
		Widgets.Label(hRel, "EM.RestrictionsTableHeaderRelation".Translate());
		float cx = hRel.xMax;
		if (showBreastfeedColumn)
		{
			Rect hBreastfeed = new(cx, y, breastfeedW, HeaderHeight);
			Widgets.Label(hBreastfeed, "EM.RestrictionsTableHeaderBreastfeed".Translate());
			TooltipHandler.TipRegion(hBreastfeed, "EM.RestrictionsTableHeaderBreastfeedTip".Translate());
			cx = hBreastfeed.xMax;
		}
		if (showMilkingColumn)
		{
			Rect hMilking = new(cx, y, milkingW, HeaderHeight);
			Widgets.Label(hMilking, "EM.RestrictionsTableHeaderMilking".Translate());
			TooltipHandler.TipRegion(hMilking, "EM.RestrictionsTableHeaderMilkingTip".Translate());
			cx = hMilking.xMax;
		}
		if (showConsumersColumn)
		{
			Rect hConsume = new(cx, y, consumeW, HeaderHeight);
			Widgets.Label(hConsume, "EM.RestrictionsTableHeaderConsume".Translate());
			TooltipHandler.TipRegion(hConsume, "EM.RestrictionsTableHeaderConsumeTip".Translate());
		}
		GUI.color = Color.white;
		y += HeaderHeight + 2f;

		Widgets.DrawLineHorizontal(inRect.x, y, inRect.width);
		y += 4f;

		List<Pawn> pawns = GetFilteredPawnsSorted();
		if (pawns.Count == 0)
		{
			GUI.color = Color.gray;
			Widgets.Label(new Rect(inRect.x, y, inRect.width, EntryHeight), "EM.RestrictionsFilterEmpty".Translate());
			Widgets.Label(new Rect(inRect.x, y + EntryHeight, inRect.width, EntryHeight), "EM.RestrictionsFilterEmptyHint".Translate());
			GUI.color = Color.white;
			return;
		}

		float bodyWidth = inRect.width - ScrollGap;
		float nW = Mathf.Max(80f, bodyWidth * 0.35f);
		float rW = Mathf.Min(80f, bodyWidth * 0.2f);
		float bW = showBreastfeedColumn ? CheckboxColWidth + 4f : 0f;
		float mW = showMilkingColumn ? CheckboxColWidth + 4f : 0f;
		float cW = showConsumersColumn ? CheckboxColWidth + 4f : 0f;
		float remainder = bodyWidth - nW - rW - bW - mW - cW;
		if (remainder < 0f) rW += remainder;
		else rW += remainder;

		float contentHeight = pawns.Count * EntryHeight;
		float availableHeight = Mathf.Max(0f, inRect.yMax - y);
		float maxVisibleRows = Mathf.Floor(availableHeight / EntryHeight);
		float viewportRowsHeight = Mathf.Max(EntryHeight, maxVisibleRows * EntryHeight);
		float scrollOutHeight = contentHeight <= viewportRowsHeight ? contentHeight : viewportRowsHeight;
		scrollOutHeight = Mathf.Max(EntryHeight, scrollOutHeight);
		Rect scrollOutRect = new(inRect.x, y, inRect.width, scrollOutHeight);
		Rect scrollViewRect = new(0f, 0f, bodyWidth, contentHeight);
		Widgets.BeginScrollView(scrollOutRect, ref tableScrollPosition, scrollViewRect);
		try
		{
			for (int i = 0; i < pawns.Count; i++)
			{
				Pawn p = pawns[i];
				float rowY = i * EntryHeight;
				Rect row = new(0f, rowY, bodyWidth, EntryHeight);
				if (Mouse.IsOver(row))
					Widgets.DrawHighlight(row);
				Rect rName = new(0f, rowY, nW, EntryHeight);
				Rect rRel = new(nW, rowY, rW, EntryHeight);
				Widgets.ThingIcon(new Rect(rName.x, rName.y + (rName.height - IconSize) / 2f, IconSize, IconSize), p);
				Widgets.Label(new Rect(rName.x + IconSize + 4f, rName.y, rName.width - IconSize - 4f, rName.height), p.LabelCap);
				Widgets.Label(rRel, GetRelationLabel(producer, p));

				float checkX = rRel.xMax;
				if (showBreastfeedColumn)
				{
					Rect rBreastfeed = new(checkX, rowY + (EntryHeight - CheckboxColWidth) / 2f, CheckboxColWidth, CheckboxColWidth);
					bool breastfeedChecked = IsAllowedBreastfeed(p, cachedDefaultBreastfeeders);
					bool oldBreastfeed = breastfeedChecked;
					Widgets.Checkbox(rBreastfeed.position, ref breastfeedChecked, CheckboxColWidth);
					if (inheritBreast)
						TooltipHandler.TipRegion(rBreastfeed, "EM.RestrictionsInheritCellTip".Translate());
					if (breastfeedChecked != oldBreastfeed)
						SetAllowedBreastfeed(p, breastfeedChecked);
					checkX = rBreastfeed.xMax;
				}
				if (showMilkingColumn)
				{
					Rect rMilking = new(checkX, rowY + (EntryHeight - CheckboxColWidth) / 2f, CheckboxColWidth, CheckboxColWidth);
					bool milkingChecked = IsAllowedMilking(p, cachedDefaultMilkers);
					bool oldMilking = milkingChecked;
					Widgets.Checkbox(rMilking.position, ref milkingChecked, CheckboxColWidth);
					if (inheritMilk)
						TooltipHandler.TipRegion(rMilking, "EM.RestrictionsInheritCellTip".Translate());
					if (milkingChecked != oldMilking)
						SetAllowedMilking(p, milkingChecked);
					checkX = rMilking.xMax;
				}
				if (showConsumersColumn)
				{
					Rect rConsume = new(checkX, rowY + (EntryHeight - CheckboxColWidth) / 2f, CheckboxColWidth, CheckboxColWidth);
					bool consumeChecked = IsAllowedConsumer(p, cachedDefaultConsumers);
					bool oldConsume = consumeChecked;
					Widgets.Checkbox(rConsume.position, ref consumeChecked, CheckboxColWidth);
					if (inheritConsume)
						TooltipHandler.TipRegion(rConsume, "EM.RestrictionsInheritCellTip".Translate());
					if (consumeChecked != oldConsume)
						SetAllowedConsumer(p, consumeChecked);
				}
			}
		}
		finally
		{
			Widgets.EndScrollView();
		}
	}

	private void DrawBreastfeedGates(float x, ref float y, float width)
	{
		float rowH = 24f;
		float half = (width - 12f) / 2f;
		bool baby = producer.AllowBreastFeeding();
		bool oldBaby = baby;
		Rect rBaby = new(x, y, half, rowH);
		Widgets.CheckboxLabeled(rBaby, "EM.RestrictionsAllowOthers_Breastfeed".Translate(), ref baby);
		TooltipHandler.TipRegion(rBaby, "EM.RestrictionsAllowOthers_BreastfeedTip".Translate());
		if (baby != oldBaby) producer.SetAllowBreastFeeding(baby);

		bool adult = producer.AllowBreastFeedingAdult();
		bool oldAdult = adult;
		Rect rAdult = new(x + half + 12f, y, half, rowH);
		Widgets.CheckboxLabeled(rAdult, "EM.RestrictionsAllowOthers_BreastfeedAdult".Translate(), ref adult);
		TooltipHandler.TipRegion(rAdult, "EM.RestrictionsAllowOthers_BreastfeedAdultTip".Translate());
		if (adult != oldAdult) producer.SetAllowBreastFeedingAdult(adult);

		y += rowH + 6f;
		Widgets.DrawLineHorizontal(x, y, width);
		y += 6f;
	}

	private void DrawAllowSelfSection(float x, ref float y, float width)
	{
		Widgets.Label(new Rect(x, y, width, HeaderHeight), "EM.RestrictionsAllowSelfSection".Translate());
		y += HeaderHeight + 2f;

		float rowHeight = 24f;
		float gap = 12f;
		var sealComp = producer?.TryGetComp<Comp_SealCum>();

		bool narrow = width < AllowSelfNarrowThreshold;
		float rowY = y;
		float cx = x;
		float maxX = x + width;

		void EnsureRowStartIfNarrow(bool condition)
		{
			if (!condition) return;
			rowY += rowHeight + 4f;
			cx = x;
		}

		void DrawCheckbox(string labelKey, string tipKey, float desiredWidth, System.Func<bool> getter, System.Action<bool> setter)
		{
			if (desiredWidth <= 0f) return;
			if (cx + desiredWidth > maxX && cx > x)
			{
				rowY += rowHeight + 4f;
				cx = x;
			}

			float w = Mathf.Min(desiredWidth, maxX - cx);
			if (w <= 0.01f) return;

			Rect r = new(cx, rowY, w, rowHeight);
			bool val = getter();
			bool oldVal = val;
			Widgets.CheckboxLabeled(r, labelKey.Translate(), ref val);
			TooltipHandler.TipRegion(r, tipKey.Translate());
			if (val != oldVal) setter(val);
			cx = r.xMax + gap;
		}

		if (comp?.MilkSettings != null)
		{
			DrawCheckbox("EM.RestrictionsAllowSelf_Milking", "EM.RestrictionsAllowSelf_MilkingTip", 160f, producer.AllowMilkingSelf, v => producer.SetAllowMilkingSelf(v));
			DrawCheckbox("EM.RestrictionsAllowSelf_Consume", "EM.RestrictionsAllowSelf_ConsumeTip", 140f, producer.AllowSelfConsumeProducts, v => producer.SetAllowSelfConsumeProducts(v));
		}

		EnsureRowStartIfNarrow(narrow);

		if (sealComp != null)
		{
			DrawCheckbox("EM.Milk_AllowDeflate", "EM.Milk_AllowDeflateTip", 120f, sealComp.CanDeflate, v => sealComp.SetCanDeflate(v));
			if (sealComp.CanSeal())
				DrawCheckbox("EM.Milk_SealCum", "EM.Milk_SealCumTip", 100f, sealComp.IsSealed, v => sealComp.SetSealed(v));
		}

		y = rowY + rowHeight + 8f;
		Widgets.DrawLineHorizontal(x, y, width);
		y += 6f;
	}
}
