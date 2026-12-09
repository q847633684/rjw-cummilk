using System.Linq;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class PawnColumnWorker_ProducerRestrictions : PawnColumnWorker
{
	public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
	{
		if (!ShouldShowFor(pawn)) return;
		CompEquallyMilkable comp = pawn.CompEquallyMilkable();
		comp?.EnsureAllowedLists();
		int suck = comp?.allowedSucklers?.Count(p => p != null && !p.Destroyed) ?? 0;
		int hand = comp?.allowedHandMilkers?.Count(p => p != null && !p.Destroyed) ?? 0;
		int mach = comp?.allowedMachineMilkers?.Count(p => p != null && !p.Destroyed) ?? 0;
		int eat = comp?.allowedConsumers?.Count(p => p != null && !p.Destroyed) ?? 0;
		bool showMilk = pawn.IsMilkable() || pawn.IsLactating()
			|| (pawn.GetBreastPoolEntries()?.Count ?? 0) > 0;
		// 数字占位走 string.Format。Translate(int×N) 在只匹配到双参数重载时，{2}/{3} 会被语法解析当成符号。
		string label = showMilk
			? string.Format("EM.RestrictColSummary".Translate(), suck, hand, mach, eat)
			: string.Format("EM.RestrictColSummaryEatOnly".Translate(), eat);
		if (Widgets.ButtonText(rect, label))
			Find.WindowStack.Add(new Window_ProducerRestrictions(pawn));
		TooltipHandler.TipRegion(rect, "EM.ProducerRestrictionsColumnTip".Translate()
			+ "\n\n" + (showMilk
				? string.Format("EM.RestrictColSummaryTip".Translate(), suck, hand, mach, eat)
				: string.Format("EM.RestrictColSummaryEatOnlyTip".Translate(), eat)));
	}

	/// <summary>泌乳者或任意人形均可指定。</summary>
	internal static bool ShouldShowFor(Pawn pawn)
	{
		if (pawn?.CompEquallyMilkable() == null) return false;
		if (pawn.IsLactating()) return true;
		if (pawn.RaceProps?.Humanlike == true)
			return true;
		return false;
	}

	protected override string GetHeaderTip(PawnTable table)
	{
		return "EM.ProducerRestrictionsColumnTip".Translate();
	}

	public override int GetMinWidth(PawnTable table) => 88;
	public override int GetOptimalWidth(PawnTable table) => 120;
}
