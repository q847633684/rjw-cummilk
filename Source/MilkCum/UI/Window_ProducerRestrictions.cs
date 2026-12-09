using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>
/// 指定：顶栏自己手/机；表 吸/手/机/吃。见 记忆库/要点.md。
/// </summary>
public class Window_ProducerRestrictions : Window
{
	const float RowH = 30f;
	const float IconH = 28f;
	const float CheckColW = 52f;
	const float RelColW = 80f;
	const float HeaderH = 22f;
	const float HintH = 36f;
	const float SelfBarH = 28f;
	/// <summary>filterChipKinds: 0全部 1人形 2动物 3机械 4仅已勾选</summary>
	const int KindCheckedOnly = 4;

	readonly Pawn producer;
	readonly CompEquallyMilkable comp;
	readonly QuickSearchWidget searchWidget = new();
	readonly List<string> filterChipLabels = new();
	readonly List<int> filterChipKinds = new();

	Vector2 scrollPos;
	int filterChipIndex;
	List<Pawn> cachedRows;
	string cachedRowsKey;

	public Window_ProducerRestrictions(Pawn pawn)
	{
		producer = pawn;
		comp = pawn?.CompEquallyMilkable();
		closeOnClickedOutside = true;
		draggable = true;
		doCloseX = true;
		comp?.EnsureAllowedLists();
		RebuildFilterChips();
	}

	void InvalidateRows()
	{
		cachedRows = null;
		cachedRowsKey = null;
	}

	string RowsCacheKey()
	{
		int kind = filterChipKinds.Count > 0
			? filterChipKinds[Mathf.Clamp(filterChipIndex, 0, filterChipKinds.Count - 1)]
			: 0;
		string q = searchWidget.filter is { Active: true } ? (searchWidget.filter.Text ?? "") : "";
		return kind.ToString() + "|" + q;
	}

	List<Pawn> GetRowsCached()
	{
		string key = RowsCacheKey();
		if (cachedRows == null || cachedRowsKey != key)
		{
			cachedRows = BuildRows();
			cachedRowsKey = key;
		}
		return cachedRows;
	}

	public override Vector2 InitialSize => new(720f, 640f);

	bool ShowMilkColumns => producer != null
		&& (producer.IsMilkable() || producer.IsLactating()
			|| (producer.GetBreastPoolEntries()?.Count ?? 0) > 0);

	bool ForCumProducts => producer != null && producer.gender == Gender.Male && !producer.IsLactating();

	static Breastfeed PolicyFor(Pawn producer, out bool overseerBreastfeed)
	{
		overseerBreastfeed = false;
		if (producer?.RaceProps == null) return null;
		if (producer.RaceProps.Humanlike)
		{
			overseerBreastfeed = EqualMilkingSettings.humanlikeBreastfeed?.OverseerBreastfeed == true;
			return EqualMilkingSettings.humanlikeBreastfeed;
		}
		if (producer.RaceProps.Animal)
			return EqualMilkingSettings.animalBreastfeed;
		if (producer.RaceProps.IsMechanoid)
			return EqualMilkingSettings.mechanoidBreastfeed;
		return null;
	}

	static IEnumerable<Pawn> EnumerateColonyPawns()
	{
		if (Find.Maps == null) yield break;
		foreach (Map map in Find.Maps)
		{
			if (map?.mapPawns == null) continue;
			foreach (Pawn p in map.mapPawns.PawnsInFaction(Faction.OfPlayer))
			{
				if (p != null && !p.Destroyed)
					yield return p;
			}
			foreach (Pawn p in map.mapPawns.PrisonersOfColony)
			{
				if (p != null && !p.Destroyed)
					yield return p;
			}
		}
	}

	void RebuildFilterChips()
	{
		filterChipLabels.Clear();
		filterChipKinds.Clear();
		filterChipLabels.Add("EM.RestrictFilterAll".Translate());
		filterChipKinds.Add(0);
		filterChipLabels.Add("EM.RestrictFilterHumanlike".Translate());
		filterChipKinds.Add(1);
		if (ShowMilkColumns)
		{
			Breastfeed bf = PolicyFor(producer, out bool overseerBf);
			if (bf is { AllowBreastfeeding: true, BreastfeedAnimal: true })
			{
				filterChipLabels.Add("EM.RestrictFilterAnimal".Translate());
				filterChipKinds.Add(2);
			}
			if (bf is { AllowBreastfeeding: true, BreastfeedMechanoid: true } || overseerBf)
			{
				filterChipLabels.Add("EM.RestrictFilterMechanoid".Translate());
				filterChipKinds.Add(3);
			}
		}
		filterChipLabels.Add("EM.RestrictFilterChecked".Translate());
		filterChipKinds.Add(KindCheckedOnly);
		if (filterChipIndex >= filterChipLabels.Count)
			filterChipIndex = 0;
	}

	bool IsSucklerCandidate(Pawn p, Breastfeed bf, bool overseerBf)
	{
		if (p == null || bf == null || !bf.AllowBreastfeeding) return false;
		if (p.RaceProps.Humanlike) return bf.BreastfeedHumanlike;
		if (p.RaceProps.Animal) return bf.BreastfeedAnimal;
		if (p.RaceProps.IsMechanoid)
		{
			if (bf.BreastfeedMechanoid) return true;
			return overseerBf && MechanitorUtility.IsMechanitor(producer)
				&& MechanitorUtility.GetOverseer(p) == producer;
		}
		return false;
	}

	static bool IsConsumerCandidate(Pawn p) => p?.RaceProps?.Humanlike == true;

	static bool IsMilkerCandidate(Pawn p) => p?.RaceProps?.Humanlike == true;

	static int KindOf(Pawn p)
	{
		if (p.RaceProps.Humanlike) return 1;
		if (p.RaceProps.Animal) return 2;
		if (p.RaceProps.IsMechanoid) return 3;
		return 0;
	}

	bool IsCheckedAny(Pawn p)
	{
		bool suck = ShowMilkColumns && (comp.allowedSucklers?.Contains(p) ?? false);
		bool hand = ShowMilkColumns && (comp.allowedHandMilkers?.Contains(p) ?? false);
		bool machine = ShowMilkColumns && (comp.allowedMachineMilkers?.Contains(p) ?? false);
		bool eat = comp.allowedConsumers != null && comp.allowedConsumers.Contains(p);
		return suck || hand || machine || eat;
	}

	void AddListMembers(HashSet<Pawn> set, List<Pawn> list)
	{
		if (list == null) return;
		foreach (Pawn p in list)
			if (p != null && !p.Destroyed && p != producer)
				set.Add(p);
	}

	List<Pawn> BuildRows()
	{
		Breastfeed bf = PolicyFor(producer, out bool overseerBf);
		var set = new HashSet<Pawn>();
		foreach (Pawn p in EnumerateColonyPawns())
		{
			if (p == producer) continue;
			bool suckle = ShowMilkColumns && IsSucklerCandidate(p, bf, overseerBf);
			bool milker = ShowMilkColumns && IsMilkerCandidate(p);
			bool consume = IsConsumerCandidate(p);
			if (suckle || milker || consume)
				set.Add(p);
		}
		AddListMembers(set, comp.allowedSucklers);
		AddListMembers(set, comp.allowedHandMilkers);
		AddListMembers(set, comp.allowedMachineMilkers);
		AddListMembers(set, comp.allowedConsumers);

		int kindFilter = filterChipKinds.Count > 0
			? filterChipKinds[Mathf.Clamp(filterChipIndex, 0, filterChipKinds.Count - 1)]
			: 0;
		QuickSearchFilter filter = searchWidget.filter;

		return set
			.Where(p =>
			{
				if (kindFilter == KindCheckedOnly)
				{
					if (!IsCheckedAny(p)) return false;
				}
				else if (kindFilter != 0 && KindOf(p) != kindFilter)
					return false;
				if (filter is { Active: true })
				{
					string rel = RelationLabel(producer, p);
					if (!filter.Matches(p.LabelCap) && !filter.Matches(p.LabelShort) && !filter.Matches(rel))
						return false;
				}
				return true;
			})
			.OrderBy(p => RelationLabel(producer, p))
			.ThenBy(p => p.LabelShort ?? "")
			.ToList();
	}

	void SetInList(List<Pawn> list, Pawn p, bool on)
	{
		if (list == null || p == null) return;
		if (on)
		{
			if (!list.Contains(p))
			{
				list.Add(p);
				SoundDefOf.Click.PlayOneShotOnCamera();
				InvalidateRows();
			}
		}
		else if (list.Remove(p))
		{
			SoundDefOf.Click.PlayOneShotOnCamera();
			InvalidateRows();
		}
	}

	static string RelationLabel(Pawn producer, Pawn other)
	{
		if (producer?.relations == null || other == null)
			return "EM.RestrictRelNone".Translate();
		PawnRelationDef def = producer.GetMostImportantRelation(other);
		if (def == null)
			return "EM.RestrictRelNone".Translate();
		return def.GetGenderSpecificLabelCap(other);
	}

	void DrawCheckColumn(Rect box, List<Pawn> list, Pawn p, bool enabled)
	{
		if (enabled)
		{
			bool on = list != null && list.Contains(p);
			bool prev = on;
			Widgets.Checkbox(box.position, ref on, 24f, paintable: true);
			if (on != prev)
				SetInList(list, p, on);
		}
		else
		{
			bool off = false;
			Widgets.Checkbox(box.position, ref off, 24f, disabled: true);
		}
	}

	public override void DoWindowContents(Rect inRect)
	{
		if (comp == null) return;
		// EnsureAllowedLists / RebuildFilterChips / BuildRows：打开时与筛选变更时做，勿每帧 IMGUI 重跑

		float y = inRect.y;
		Text.Font = GameFont.Medium;
		Widgets.Label(new Rect(inRect.x, y, inRect.width, 32f), "EM.ProducerRestrictionsTitle".Translate(producer.LabelShort));
		Text.Font = GameFont.Small;
		y += 34f;

		if (ShowMilkColumns)
		{
			comp.EnsureMilkSettings();
			MilkSettings ms = comp.MilkSettings;
			float half = (inRect.width - 12f) / 2f;
			Rect handRect = new(inRect.x, y, half, SelfBarH);
			Rect machRect = new(inRect.x + half + 12f, y, half, SelfBarH);
			bool hand = ms.allowSelfHand;
			bool mach = ms.allowSelfMachine;
			Widgets.CheckboxLabeled(handRect, "EM.RestrictSelfHand".Translate(), ref hand);
			Widgets.CheckboxLabeled(machRect, "EM.RestrictSelfMachine".Translate(), ref mach);
			if (hand != ms.allowSelfHand) ms.allowSelfHand = hand;
			if (mach != ms.allowSelfMachine) ms.allowSelfMachine = mach;
			TooltipHandler.TipRegion(handRect, "EM.RestrictSelfHandTip".Translate());
			TooltipHandler.TipRegion(machRect, "EM.RestrictSelfMachineTip".Translate());
			y += SelfBarH + 4f;
		}

		GUI.color = Color.gray;
		Rect hintRect = new(inRect.x, y, inRect.width, HintH);
		string hintShort = ForCumProducts
			? "EM.RestrictUnifiedHintCumShort".Translate()
			: "EM.RestrictUnifiedHintShort".Translate();
		string hintFull = (ForCumProducts
				? "EM.RestrictUnifiedHintCum".Translate()
				: "EM.RestrictUnifiedHint".Translate())
			+ "\n\n" + "EM.WhoCanSuckleFromMeDefault".Translate()
			+ "\n\n" + (ForCumProducts
				? "EM.WhoCanUseMyCumProductsDefault".Translate()
				: "EM.WhoCanUseMyMilkProductsDefault".Translate());
		Widgets.Label(hintRect, hintShort);
		TooltipHandler.TipRegion(hintRect, hintFull);
		GUI.color = Color.white;
		y += HintH + 4f;

		float searchW = Mathf.Min(200f, inRect.width * 0.42f);
		Rect searchRect = new(inRect.xMax - searchW, y, searchW, QuickSearchWidget.WidgetHeight);
		float chipW = inRect.width - searchW - 8f;
		float chipH = SettingsUi.ChipsHeight(filterChipLabels, chipW);
		Rect chipRect = new(inRect.x, y, chipW, chipH);
		int prevChip = filterChipIndex;
		SettingsUi.DrawChips(chipRect, filterChipLabels, ref filterChipIndex);
		searchWidget.OnGUI(searchRect);
		if (filterChipIndex != prevChip)
			InvalidateRows();
		y += Mathf.Max(chipH, QuickSearchWidget.WidgetHeight) + 6f;

		int checkCols = ShowMilkColumns ? 4 : 1;
		float checksW = checkCols * CheckColW;
		float rightFixed = RelColW + checksW;
		Rect head = new(inRect.x, y, inRect.width, HeaderH);
		float nameW = head.width - rightFixed - IconH - 8f;
		Widgets.Label(new Rect(head.x + IconH + 4f, head.y, nameW, HeaderH), "Name".Translate());
		Rect relHead = new(head.xMax - rightFixed, head.y, RelColW, HeaderH);
		Widgets.Label(relHead, "EM.RestrictColRelation".Translate());
		TooltipHandler.TipRegion(relHead, "EM.RestrictColRelationTip".Translate());
		float cx = head.xMax - checksW;
		Text.Anchor = TextAnchor.MiddleCenter;
		if (ShowMilkColumns)
		{
			DrawHeaderCheck(ref cx, head.y, "EM.RestrictColSuckle".Translate(), "EM.WhoCanSuckleFromMe".Translate());
			DrawHeaderCheck(ref cx, head.y, "EM.RestrictColHand".Translate(), "EM.RestrictColHandTip".Translate());
			DrawHeaderCheck(ref cx, head.y, "EM.RestrictColMachine".Translate(), "EM.RestrictColMachineTip".Translate());
		}
		DrawHeaderCheck(ref cx, head.y,
			ForCumProducts ? "EM.RestrictColConsumeCum".Translate() : "EM.RestrictColConsume".Translate(),
			ForCumProducts ? "EM.WhoCanUseMyCumProducts".Translate() : "EM.WhoCanUseMyMilkProducts".Translate());
		Text.Anchor = TextAnchor.UpperLeft;
		y += HeaderH + 2f;
		Widgets.DrawLineHorizontal(inRect.x, y, inRect.width);
		y += 4f;

		List<Pawn> rows = GetRowsCached();
		Breastfeed bf = PolicyFor(producer, out bool overseerBf);
		Rect viewOuter = new(inRect.x, y, inRect.width, inRect.yMax - y);
		float viewH = Mathf.Max(viewOuter.height + 1f, rows.Count * RowH + 8f);
		Rect viewInner = new(0f, 0f, viewOuter.width - 16f, viewH);
		Widgets.BeginScrollView(viewOuter, ref scrollPos, viewInner);

		float rowY = 0f;
		foreach (Pawn p in rows)
		{
			Rect row = new(0f, rowY, viewInner.width, RowH);
			if (rowY % (RowH * 2f) < RowH)
				Widgets.DrawHighlight(row);

			float rowNameW = row.width - rightFixed - IconH - 8f;
			Widgets.ThingIcon(new Rect(row.x, row.y + 1f, IconH, IconH), p);
			Widgets.Label(new Rect(row.x + IconH + 4f, row.y, rowNameW, RowH), p.LabelCap);
			string rel = RelationLabel(producer, p);
			Rect relRect = new(row.xMax - rightFixed, row.y, RelColW, RowH);
			bool noRel = producer.GetMostImportantRelation(p) == null;
			GUI.color = noRel ? Color.gray : Color.white;
			Widgets.Label(relRect, rel);
			GUI.color = Color.white;

			float checkX = row.xMax - checksW;
			if (ShowMilkColumns)
			{
				bool canSuckle = IsSucklerCandidate(p, bf, overseerBf)
					|| (comp.allowedSucklers?.Contains(p) ?? false);
				DrawCheckColumn(new Rect(checkX + (CheckColW - 24f) / 2f, row.y + 3f, 24f, 24f),
					comp.allowedSucklers, p, canSuckle);
				checkX += CheckColW;

				bool canMilk = IsMilkerCandidate(p)
					|| (comp.allowedHandMilkers?.Contains(p) ?? false)
					|| (comp.allowedMachineMilkers?.Contains(p) ?? false);
				DrawCheckColumn(new Rect(checkX + (CheckColW - 24f) / 2f, row.y + 3f, 24f, 24f),
					comp.allowedHandMilkers, p, canMilk);
				checkX += CheckColW;
				DrawCheckColumn(new Rect(checkX + (CheckColW - 24f) / 2f, row.y + 3f, 24f, 24f),
					comp.allowedMachineMilkers, p, canMilk);
				checkX += CheckColW;
			}

			bool canConsume = IsConsumerCandidate(p)
				|| (comp.allowedConsumers?.Contains(p) ?? false);
			DrawCheckColumn(new Rect(checkX + (CheckColW - 24f) / 2f, row.y + 3f, 24f, 24f),
				comp.allowedConsumers, p, canConsume);

			rowY += RowH;
		}

		if (rows.Count == 0)
		{
			GUI.color = Color.gray;
			Widgets.Label(new Rect(0f, 4f, viewInner.width, RowH), "EM.RestrictEmpty".Translate());
			GUI.color = Color.white;
		}

		Widgets.EndScrollView();
	}

	void DrawHeaderCheck(ref float cx, float y, string label, string tip)
	{
		Rect c = new(cx, y, CheckColW, HeaderH);
		Widgets.Label(c, label);
		TooltipHandler.TipRegion(c, tip);
		cx += CheckColW;
	}
}
