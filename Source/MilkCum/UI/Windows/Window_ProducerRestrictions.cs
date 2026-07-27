using System.Collections.Generic;
using System.Linq;
using Verse.Sound;
using MilkCum.Fluids.Cum.Leaking;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

using static MilkCum.Fluids.Lactation.Helpers.Categories;

namespace MilkCum.UI;

/// <summary>
/// 产主指定：唯一 who-gate。见 记忆库/design/权限系统收敛方案.md
/// </summary>
public class Window_ProducerRestrictions : Window
{
	private readonly Pawn producer;
	private readonly CompEquallyMilkable comp;
	private const float EntryHeight = 28f;
	private const float HeaderHeight = 24f;
	private const float CheckboxColWidth = 36f;
	private const float IconSize = 24f;

	private Vector2 tableScrollPosition;
	private static readonly List<Pawn> tmpFiltered = new();

	private enum FilterKind { Colonist, Prisoner, Slave, Animal, Mechanoid }
	private FilterKind filterKind;

	public Window_ProducerRestrictions(Pawn pawn)
	{
		producer = pawn;
		comp = pawn?.CompEquallyMilkable();
		closeOnClickedOutside = true;
		draggable = true;
		optionalTitle = "EM.ProducerRestrictionsTitle".Translate(producer?.LabelShort ?? "");
		absorbInputAroundWindow = true;
		filterKind = DefaultFilterFor(producer);
	}

	static FilterKind DefaultFilterFor(Pawn p)
	{
		if (p == null) return FilterKind.Colonist;
		if (p.RaceProps?.IsMechanoid == true) return FilterKind.Mechanoid;
		if (p.RaceProps?.Animal == true) return FilterKind.Animal;
		if (p.IsPrisonerOfColony) return FilterKind.Prisoner;
		if (p.IsSlaveOfColony) return FilterKind.Slave;
		return FilterKind.Colonist;
	}

	bool MatchesFilter(Pawn p)
	{
		if (p == null || p.Destroyed) return false;
		return filterKind switch
		{
			FilterKind.Prisoner => p.IsPrisonerOfColony,
			FilterKind.Slave => p.IsSlaveOfColony,
			FilterKind.Animal => p.RaceProps?.Animal == true,
			FilterKind.Mechanoid => p.RaceProps?.IsMechanoid == true,
			_ => GetPawnCategory(p) == PawnCategory.Colonist
		};
	}

	void FillFilteredPawns(List<Pawn> outList)
	{
		if (producer?.Map == null || outList == null) return;
		foreach (Pawn p in producer.Map.mapPawns.AllPawnsSpawned)
		{
			if (p == null || p == producer || p.Destroyed) continue;
			if (!MatchesFilter(p)) continue;
			outList.Add(p);
		}
	}

	static string GetRelationLabel(Pawn producer, Pawn other)
	{
		if (producer == null || other == null) return "—";
		var rel = PawnRelationUtility.GetMostImportantRelation(producer, other);
		if (rel == null) return "—";
		try { return rel.GetGenderSpecificLabel(producer); }
		catch { return rel.label ?? "—"; }
	}

	bool IsExplicit(List<Pawn> list) => list != null && list.Count > 0;

	bool GetChannel(Pawn p, List<Pawn> list, System.Func<Pawn, Pawn, bool> defaultFn)
	{
		if (list == null) return false;
		if (list.Count == 0) return defaultFn(producer, p);
		return list.Contains(p);
	}

	void SetChannel(List<Pawn> list, Pawn p, bool allow, System.Func<Pawn, List<Pawn>> defaults)
	{
		if (comp == null || list == null || p == null) return;
		comp.EnsureAllowedLists();
		if (allow)
		{
			if (list.Count == 0)
			{
				foreach (Pawn x in defaults(producer))
				{
					if (x == null || x.Destroyed) continue;
					if (!list.Contains(x)) list.Add(x);
				}
			}
			if (!list.Contains(p))
			{
				list.Add(p);
				SoundDefOf.Click.PlayOneShotOnCamera();
			}
			return;
		}
		if (list.Count == 0)
		{
			foreach (Pawn x in defaults(producer))
			{
				if (x == null || x.Destroyed) continue;
				if (!list.Contains(x)) list.Add(x);
			}
		}
		if (list.Remove(p))
			SoundDefOf.Click.PlayOneShotOnCamera();
	}

	void RestoreAllDefaults()
	{
		if (comp == null) return;
		comp.EnsureAllowedLists();
		comp.allowedBreastfeeders?.Clear();
		comp.allowedMilkers?.Clear();
		comp.allowedMachineMilkers?.Clear();
		comp.allowedConsumers?.Clear();
		comp.allowedCumConsumers?.Clear();
		if (comp.MilkSettings != null)
			producer.ApplyFactoryAccessDefaults(comp.MilkSettings);
		SoundDefOf.Click.PlayOneShotOnCamera();
	}

	void OneClickFreeColonistsMilkAccess()
	{
		if (comp == null || producer?.Map == null) return;
		comp.EnsureAllowedLists();
		void Ensure(List<Pawn> list)
		{
			if (list.Count == 0)
			{
				foreach (Pawn x in MilkPermissionExtensions.GetDefaultMilkers(producer))
					if (x != null && !list.Contains(x)) list.Add(x);
			}
			foreach (Pawn p in producer.Map.mapPawns.FreeColonistsSpawned)
			{
				if (p == null || p.Destroyed || p == producer) continue;
				if (!p.IsFreeColonistHuman()) continue;
				if (!list.Contains(p)) list.Add(p);
			}
		}
		Ensure(comp.allowedMilkers);
		Ensure(comp.allowedMachineMilkers);
		Ensure(comp.allowedConsumers);
		SoundDefOf.Click.PlayOneShotOnCamera();
	}

	bool ShowBreastfeed => producer != null && (producer.gender == Gender.Female || producer.IsInLactatingState());
	bool ShowCumColumn => producer != null && producer.gender == Gender.Male;
	bool ShowMilkProductColumn => true;

	public override Vector2 InitialSize => new(920f, 640f);

	public override void DoWindowContents(Rect inRect)
	{
		if (comp?.MilkSettings == null) return;
		Text.Font = GameFont.Small;
		float y = inRect.y;
		var ms = comp.MilkSettings;

		// 泄精 / 塞住
		DrawSealCumRow(inRect.x, ref y, inRect.width);

		if (ShowBreastfeed)
		{
			Rect er = new(inRect.x, y, inRect.width, 28f);
			bool em = ms.enableEmergencyOtherInfantNursing;
			Widgets.CheckboxLabeled(er, "EM.RestrictionsEmergencyNursing".Translate(), ref em);
			ms.enableEmergencyOtherInfantNursing = em;
			y += 30f;

			Rect ar = new(inRect.x, y, inRect.width, 28f);
			bool adult = ms.allowBreastFeedingAdult;
			Widgets.CheckboxLabeled(ar, "EM.RestrictionsAllowAdultNonRelativeSuckle".Translate(), ref adult);
			ms.allowBreastFeedingAdult = adult;
			y += 30f;
		}

		if (producer.IsColonyResourceMilkProducer())
		{
			if (Widgets.ButtonText(new Rect(inRect.x, y, Mathf.Min(420f, inRect.width), 28f),
				"EM.RestrictionsOneClickColonistMilk".Translate()))
				OneClickFreeColonistsMilkAccess();
			y += 32f;
		}

		if (Widgets.ButtonText(new Rect(inRect.xMax - 160f, y - (producer.IsColonyResourceMilkProducer() ? 32f : 0f), 152f, 28f),
			"EM.RestrictionsRestoreDefaults".Translate()))
			RestoreAllDefaults();

		// 筛选
		GUI.color = Color.gray;
		Widgets.Label(new Rect(inRect.x, y, 80f, 28f), "EM.RestrictionsFilter".Translate());
		GUI.color = Color.white;
		float fx = inRect.x + 80f;
		fx = DrawFilterChip(fx, y, FilterKind.Colonist, "EM.FilterColonist");
		fx = DrawFilterChip(fx, y, FilterKind.Prisoner, "EM.FilterPrisoner");
		fx = DrawFilterChip(fx, y, FilterKind.Slave, "EM.FilterSlave");
		fx = DrawFilterChip(fx, y, FilterKind.Animal, "EM.FilterAnimal");
		DrawFilterChip(fx, y, FilterKind.Mechanoid, "EM.FilterMechanoid");
		y += 34f;

		comp.EnsureAllowedLists();

		bool showBf = ShowBreastfeed;
		bool showCum = ShowCumColumn;
		int cols = 2 + (showBf ? 1 : 0) + 2 + (ShowMilkProductColumn ? 1 : 0) + (showCum ? 1 : 0);
		// name + rel + channels
		float nameW = 120f;
		float relW = 90f;
		float checkW = CheckboxColWidth;
		float tableW = inRect.width;

		// header
		float hx = inRect.x;
		Widgets.Label(new Rect(hx, y, nameW, HeaderHeight), "EM.RestrictionsColName".Translate());
		hx += nameW;
		Widgets.Label(new Rect(hx, y, relW, HeaderHeight), "EM.RestrictionsColRelation".Translate());
		hx += relW;
		if (showBf) { Widgets.Label(new Rect(hx, y, checkW + 8f, HeaderHeight), "EM.RestrictionsColSuckle".Translate()); hx += checkW + 8f; }
		Widgets.Label(new Rect(hx, y, checkW + 8f, HeaderHeight), "EM.RestrictionsColHandMilk".Translate()); hx += checkW + 8f;
		Widgets.Label(new Rect(hx, y, checkW + 8f, HeaderHeight), "EM.RestrictionsColMachineMilk".Translate()); hx += checkW + 8f;
		if (ShowMilkProductColumn) { Widgets.Label(new Rect(hx, y, checkW + 8f, HeaderHeight), "EM.RestrictionsColMilkProduct".Translate()); hx += checkW + 8f; }
		if (showCum) Widgets.Label(new Rect(hx, y, checkW + 8f, HeaderHeight), "EM.RestrictionsColCumProduct".Translate());
		y += HeaderHeight + 4f;

		// self row
		DrawSelfRow(inRect.x, ref y, nameW, relW, checkW, showBf, showCum, ms);

		tmpFiltered.Clear();
		FillFilteredPawns(tmpFiltered);
		tmpFiltered.SortBy(p => p.LabelShort);

		Rect viewOut = new(inRect.x, y, tableW, inRect.yMax - y - 8f);
		float viewH = Mathf.Max(viewOut.height, tmpFiltered.Count * EntryHeight + 8f);
		Rect viewIn = new(0, 0, tableW - 16f, viewH);
		Widgets.BeginScrollView(viewOut, ref tableScrollPosition, viewIn);
		float rowY = 0f;
		foreach (Pawn p in tmpFiltered)
		{
			DrawOtherRow(0f, rowY, nameW, relW, checkW, showBf, showCum, p);
			rowY += EntryHeight;
		}
		Widgets.EndScrollView();
	}

	float DrawFilterChip(float x, float y, FilterKind kind, string key)
	{
		bool on = filterKind == kind;
		Rect r = new(x, y, 72f, 26f);
		if (Widgets.ButtonText(r, key.Translate(), true, true, true))
			filterKind = kind;
		if (on)
		{
			GUI.color = new Color(1f, 1f, 0.4f, 0.35f);
			Widgets.DrawBox(r, 2);
			GUI.color = Color.white;
		}
		return x + 76f;
	}

	void DrawSealCumRow(float x, ref float y, float width)
	{
		// 与旧窗一致：有泄精/塞住时显示（若类型存在）
		try
		{
			var seal = producer?.GetComp<Comp_SealCum>();
			if (seal == null) return;
			Rect r = new(x, y, width, 28f);
			Widgets.Label(r, "EM.RestrictionsSealCumHint".Translate());
			y += 30f;
		}
		catch { /* Comp 可选 */ }
	}

	void DrawSelfRow(float x, ref float y, float nameW, float relW, float checkW, bool showBf, bool showCum, MilkCum.Fluids.Lactation.Data.MilkSettings ms)
	{
		float cx = x;
		Widgets.Label(new Rect(cx, y, nameW, EntryHeight), producer.LabelShort);
		cx += nameW;
		Widgets.Label(new Rect(cx, y, relW, EntryHeight), "EM.RestrictionsSelf".Translate());
		cx += relW;
		if (showBf)
		{
			Widgets.Label(new Rect(cx, y, checkW + 8f, EntryHeight), "—");
			cx += checkW + 8f;
		}
		bool hand = ms.allowMilkingSelf;
		DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref hand, explicitMod: true);
		ms.allowMilkingSelf = hand;
		cx += checkW + 8f;
		bool mach = ms.allowMachineMilkingSelf;
		DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref mach, explicitMod: true);
		ms.allowMachineMilkingSelf = mach;
		cx += checkW + 8f;
		bool consume = ms.allowSelfConsumeProducts;
		DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref consume, explicitMod: true);
		ms.allowSelfConsumeProducts = consume;
		cx += checkW + 8f;
		if (showCum)
		{
			bool cumSelf = ms.allowSelfConsumeProducts;
			DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref cumSelf, explicitMod: true);
			ms.allowSelfConsumeProducts = cumSelf;
		}
		y += EntryHeight + 4f;
	}

	void DrawOtherRow(float x, float y, float nameW, float relW, float checkW, bool showBf, bool showCum, Pawn p)
	{
		float cx = x;
		if (p.RaceProps?.Humanlike == true)
			Widgets.ThingIcon(new Rect(cx, y + 2f, IconSize, IconSize), p);
		Widgets.Label(new Rect(cx + IconSize + 2f, y, nameW - IconSize - 2f, EntryHeight), p.LabelShort);
		cx += nameW;
		Widgets.Label(new Rect(cx, y, relW, EntryHeight), GetRelationLabel(producer, p));
		cx += relW;

		if (showBf)
		{
			bool bf = GetChannel(p, comp.allowedBreastfeeders, MilkPermissionExtensions.IsDefaultAllowedBreastfeedTarget);
			bool bfEx = IsExplicit(comp.allowedBreastfeeders);
			bool bfBefore = bf;
			DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref bf, bfEx);
			if (bf != bfBefore)
				SetChannel(comp.allowedBreastfeeders, p, bf, MilkPermissionExtensions.GetDefaultSucklers);
			cx += checkW + 8f;
		}

		bool hand = GetChannel(p, comp.allowedMilkers, MilkPermissionExtensions.IsDefaultAllowedMilker);
		bool handEx = IsExplicit(comp.allowedMilkers);
		bool handBefore = hand;
		DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref hand, handEx);
		if (hand != handBefore)
			SetChannel(comp.allowedMilkers, p, hand, MilkPermissionExtensions.GetDefaultMilkers);
		cx += checkW + 8f;

		bool mach = GetChannel(p, comp.allowedMachineMilkers, MilkPermissionExtensions.IsDefaultAllowedMilker);
		bool machEx = IsExplicit(comp.allowedMachineMilkers);
		bool machBefore = mach;
		DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref mach, machEx);
		if (mach != machBefore)
			SetChannel(comp.allowedMachineMilkers, p, mach, MilkPermissionExtensions.GetDefaultMachineMilkers);
		cx += checkW + 8f;

		bool milkP = GetChannel(p, comp.allowedConsumers, MilkPermissionExtensions.IsDefaultAllowedConsumer);
		bool milkEx = IsExplicit(comp.allowedConsumers);
		bool milkBefore = milkP;
		DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref milkP, milkEx);
		if (milkP != milkBefore)
			SetChannel(comp.allowedConsumers, p, milkP, MilkPermissionExtensions.GetDefaultConsumers);
		cx += checkW + 8f;

		if (showCum)
		{
			bool cum = GetChannel(p, comp.allowedCumConsumers, MilkPermissionExtensions.IsDefaultAllowedCumConsumer);
			bool cumEx = IsExplicit(comp.allowedCumConsumers);
			bool cumBefore = cum;
			DrawModCheckbox(new Rect(cx + 4f, y + 2f, checkW, checkW), ref cum, cumEx);
			if (cum != cumBefore)
				SetChannel(comp.allowedCumConsumers, p, cum, MilkPermissionExtensions.GetDefaultCumConsumers);
		}
	}

	/// <summary>已改=亮勾；默认=灰勾。</summary>
	static void DrawModCheckbox(Rect r, ref bool value, bool explicitMod)
	{
		if (!explicitMod) GUI.color = new Color(0.75f, 0.75f, 0.75f);
		Widgets.Checkbox(r.position, ref value, Mathf.Min(r.width, r.height));
		GUI.color = Color.white;
	}
}
