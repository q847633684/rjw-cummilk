using System.Collections.Generic;
using System.Linq;
using System.Text;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Fluids.Shared.Data;
using MilkCum.Core.Utils;
using MilkCum.Integration;
using MilkCum.Integration.DubsBadHygiene;
using MilkCum.Integration.RjwBallsOvaries;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

using static MilkCum.Core.Constants.Constants;

namespace MilkCum.UI;
public partial class Widget_AdvancedSettings
{

	/// <summary>DevMode: selected pawn lactation debug. Only when playing and map active; avoids InvalidCastException in Mod settings.</summary>
	public void DrawDevModeSection(Rect inRect)
	{
		if (!Prefs.DevMode) return;
		var list = new Listing_Standard { maxOneColumn = true, ColumnWidth = inRect.width - 20f };
		list.Begin(inRect);
		list.Gap(6f);
		list.Label("EM.DevModeLactationPanel".Translate());
		list.Gap(4f);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.LactationLog".Translate(), ref MilkCumSettings.lactationLog);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.LactationPoolTickLog".Translate(), ref MilkCumSettings.lactationPoolTickLog);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.MilkingActionLog".Translate(), ref MilkCumSettings.milkingActionLog);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.LogExternalFullnessBridge".Translate(), ref MilkCumSettings.logExternalFullnessBridge);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.LactationDrugIntakeLog".Translate(), ref MilkCumSettings.lactationDrugIntakeLog);
		Widgets.CheckboxLabeled(list.GetRect(UNIT_SIZE), "EM.LogRjwCouplingFallback".Translate(), ref MilkCumSettings.logRjwCouplingFallback);
		SettingsScrollHelper.CheckboxLabeledWithTip(list,
			"cumpilation_settings_enable_debug_logging_key",
			"cumpilation_settings_enable_debug_logging_desc",
			ref MilkCumSettings.Cum_EnableDebugLogging);
		list.CheckboxLabeled("EM.Nectar.EnableDebugLogging".Translate(), ref MilkCumSettings.Nectar_EnableDebugLogging);
		list.Gap(4f);
		DrawOptionalModsDevBlock(list);
		list.Gap(6f);
		if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
		{
			list.Label("EM.DevModeNoGame".Translate());
			list.End();
			return;
		}
		Pawn sel = Find.Selector.SingleSelectedThing as Pawn;
		if (sel == null)
			list.Label("EM.DevModeNoPawnSelected".Translate());
		else
		{
			DrawDevBreastPoolTopologyBlock(list, sel);
			DrawDevRjwCouplingInflowBlock(list, sel);
			list.Gap(4f);
			var hediff = sel.LactatingHediffWithComps();
			var comp = hediff?.comps?.OfType<HediffComp_EqualMilkingLactating>().FirstOrDefault();
			if (comp == null)
				list.Label("EM.DevModeNotLactating".Translate(sel.LabelShort));
			else
			{
				string debug = comp.CompDebugString();
				var milkComp = sel.CompEquallyMilkable();
				if (milkComp != null)
				{
					int now = Find.TickManager?.TicksGame ?? -1;
					int age = milkComp.IsCachedFlowValid() && now >= 0 ? now - milkComp.CachedFlowTick : -1;
					debug += $"\n\n[MilkCum.Cache]\n" +
					         $"  TotalFlowPerDay = {milkComp.CachedFlowPerDayForDisplay:F3} (age {age} ticks)\n" +
					         $"  Pressure = {milkComp.CachedPressureForDisplay:F3}, Letdown = {milkComp.CachedLetdownForDisplay:F3}, Conditions = {milkComp.CachedConditionsForDisplay:F3}";
					debug += "\n\n" + milkComp.BuildDuctDebugString();
				}
				float h = Text.CalcHeight(debug, list.ColumnWidth);
				Rect rDebug = list.GetRect(Mathf.Min(h, 200f));
				Widgets.Label(rDebug, debug);
			}
		}
		list.End();
	}

	/// <summary>与 RJW「Supported mods」类似：左列名称，右列已检测/未找到。</summary>
	private static void DrawOptionalModsDevBlock(Listing_Standard list)
	{
		list.Gap(4f);
		GUI.color = Color.gray;
		Rect title = list.Label("EM.OptionalModsSectionTitle".Translate());
		GUI.color = Color.white;
		TooltipHandler.TipRegion(title, "EM.OptionalModsSectionTip".Translate());
		foreach ((string labelKey, bool active) in OptionalModDevRows())
		{
			Rect rect = list.GetRect(Text.LineHeight);
			rect.SplitVertically(rect.width / 2f, out Rect leftCell, out Rect rightCell);
			Widgets.Label(leftCell, labelKey.Translate());
			GUI.contentColor = active ? new Color(0.35f, 0.85f, 0.4f) : new Color(1f, 0.82f, 0.25f);
			Widgets.Label(rightCell, active ? "EM.ModStatusDetected".Translate() : "EM.ModStatusNotFound".Translate());
			GUI.contentColor = Color.white;
		}
	}

	private static IEnumerable<(string LabelKey, bool Active)> OptionalModDevRows()
	{
		yield return ("EM.OptionalMod_RJW", ModIntegrationGates.RjwModActive);
		yield return ("EM.OptionalMod_DBH", ModIntegrationGates.DubsBadHygieneActive);
		yield return ("EM.OptionalMod_VEFCore", ModIntegrationGates.PipeSystemActive);
		yield return ("EM.OptionalMod_RJWGenes", ModIntegrationGates.RjwGenesActive);
		yield return ("EM.OptionalMod_RJWMenstruation", ModIntegrationGates.RjwMenstruationPackActive);
		yield return ("EM.OptionalMod_BallzGonads", ModIntegrationGates.RjwBallsOvariesActive);
		yield return ("EM.OptionalMod_Onahole", ModIntegrationGates.OnaholeActive);
		yield return ("EM.OptionalMod_VNPE", ModIntegrationGates.VnpeActive);
		yield return ("EM.OptionalMod_UnleashedGastronomy", ModIntegrationGates.UnleashedGastronomyActive);
	}

	private static string AbbrevPoolKeyForDev(string key)
	{
		if (string.IsNullOrEmpty(key)) return "∅";
		if (key.Length <= 32) return key;
		return key.Substring(0, 18) + "…" + key.Substring(key.Length - 12);
	}

	/// <summary>Dev：RJW 扩展进水乘数「即时分解」+ 最近一次进水子步缓存。</summary>
	private static void DrawDevRjwCouplingInflowBlock(Listing_Standard list, Pawn pawn)
	{
		list.Gap(4f);
		GUI.color = Color.gray;
		list.Label("EM.DevRjwCouplingInflowTitle".Translate());
		GUI.color = Color.white;
		if (!ModIntegrationGates.RjwModActive)
		{
			list.Label("EM.DevRjwCouplingInflowNoRjw".Translate());
			return;
		}

		RjwExtendedCouplings.GetAdditionalInflowDebugSnapshot(pawn, out var f, out float clampIfOn, out bool rjw, out bool master);
		string Yn(bool b) => b ? "EM.BoolYes".Translate() : "EM.BoolNo".Translate();
		float effectiveNow = rjw && master ? clampIfOn : 1f;
		string liveBody = "EM.DevRjwCouplingInflowLiveBody".Translate(
			Yn(rjw),
			Yn(master),
			effectiveNow.ToString("F3"),
			f.Pregnancy.ToString("F3"),
			f.Menstruation.ToString("F3"),
			f.Gene.ToString("F3"),
			f.BreastDamage.ToString("F3"),
			f.HediffBoost.ToString("F3"),
			f.Product.ToString("F3"),
			clampIfOn.ToString("F3"));
		float liveH = Text.CalcHeight(liveBody, list.ColumnWidth);
		Rect liveR = list.GetRect(Mathf.Min(liveH + 4f, 140f));
		Widgets.Label(liveR, liveBody);

		if (RjwExtendedCouplings.TryGetLastInflowSnapshotFromTick(pawn, out _, out float snapC, out int snapT))
		{
			int now = Find.TickManager?.TicksGame ?? 0;
			int age = snapT >= 0 ? Mathf.Max(0, now - snapT) : -1;
			list.Gap(2f);
			list.Label("EM.DevRjwCouplingInflowTickSnapshot".Translate(age, snapC.ToString("F3")));
		}
		else
		{
			list.Gap(2f);
			list.Label("EM.DevRjwCouplingInflowNoTickSnapshot".Translate());
		}
	}

	/// <summary>Dev：当前选中小人的全局拓扑模式 + 各池条目 Key/Site 缩写，便于与日志自检对照。</summary>
	private static void DrawDevBreastPoolTopologyBlock(Listing_Standard list, Pawn pawn)
	{
		GUI.color = Color.gray;
		list.Label("EM.DevModeBreastPoolTopology".Translate());
		GUI.color = Color.white;
		if (!ModIntegrationGates.RjwModActive)
		{
			list.Label("EM.DevModeBreastPoolTopologyDisabled".Translate());
			return;
		}

		list.Label(MilkCumSettings.breastVirtualSideSplitEnabled
			? (MilkCumSettings.breastVirtualSideSplitMultiPair
				? "EM.BreastPoolLayoutVirtualLROptional".Translate()
				: "EM.BreastPoolLayoutVirtualLRHumanLike".Translate())
			: "EM.BreastPoolLayoutGroupOnly".Translate());
		var entries = pawn.GetResolvedBreastPoolEntries();
		if (entries == null || entries.Count == 0)
		{
			list.Label("EM.DevModeBreastPoolTopologyNoEntries".Translate());
			return;
		}

		var sb = new StringBuilder();
		sb.AppendLine("EM.DevModeBreastPoolTopologyEntriesHeader".Translate(entries.Count));
		for (int i = 0; i < entries.Count; i++)
		{
			FluidPoolEntry e = entries[i];
			string part = e.SourcePart?.def?.defName ?? "-";
			sb.AppendLine($"  #{i} Site={e.Site} anatomL={e.IsLeft} idx={e.PoolIndex} cap={e.Capacity:F3} {part} key=`{AbbrevPoolKeyForDev(e.Key)}`");
		}

		sb.AppendLine();
		sb.Append("EM.DevModeBreastPoolUiHint".Translate());
		string body = sb.ToString();
		float h = Text.CalcHeight(body, list.ColumnWidth);
		const float maxDevTopologyHeight = 240f;
		Rect r = list.GetRect(Mathf.Min(h, maxDevTopologyHeight));
		Widgets.Label(r, body);
		if (h > maxDevTopologyHeight)
			list.Label("EM.DevModeBreastPoolTopologyTruncated".Translate());
	}
}
