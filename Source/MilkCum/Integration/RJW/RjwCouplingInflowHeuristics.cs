using System;
using System.Collections.Generic;
using MilkCum.Fluids.Cum.Common;
using MilkCum.Integration;
using RimWorld;
using static MilkCum.Core.Constants.Constants;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// RJW 扩展耦合中与「阶段表 / 基因白名单 / 猜测 defName」相关的纯判定与计数。
/// 月经阶段名与妹汁 <c>NectarUtility.GetCycleWetnessFloor</c> 对齐；基因表见记忆库 design/RJW-Genes与月经深集成。
/// </summary>
internal static class RjwCouplingInflowHeuristics
{
	/// <summary>rjw-genes：计入泌乳进水的加权 hit（尺寸/改类型基因不计，已由池容量/流速体现）。</summary>
	static readonly Dictionary<string, int> RjwGenesInflowWeights = new(StringComparer.OrdinalIgnoreCase)
	{
		["rjw_genes_much_fluid"] = 1,
		["rjw_genes_very_much_fluid"] = 2,
		["rjw_genes_udder"] = 1,
		["rjw_genes_extra_breasts"] = 1,
	};

	/// <summary>含 milk/breast 子串但不应走关键词兜底的基因（误伤源）。</summary>
	static readonly HashSet<string> GeneKeywordDenylist = new(StringComparer.OrdinalIgnoreCase)
	{
		"rjw_genes_big_breasts",
		"rjw_genes_small_breasts",
		"rjw_genes_no_breasts",
		"rjw_genes_featureless_chest",
		"rjw_genes_fluid_cum_breasts",
		"rjw_genes_fluid_milk_penis",
		"rjw_genes_fluid_insect_spunk",
		"rjw_genes_gender_fluid",
		"rjw_genes_generous_donor",
		"rjw_genes_no_fluid",
	};

	public static float PhaseBandTilt(float severity01, float extent)
	{
		float phase = Mathf.Clamp01(severity01);
		float band = Mathf.Abs(phase - 0.4f);
		return Mathf.Clamp(1f + extent * (0.35f - band), 1f - extent, 1f + extent);
	}

	/// <summary>
	/// 月经可见阶段 → 泌乳进水乘数。阶段名与妹汁周期基线一致；
	/// <paramref name="extent"/> 为设置夹断后的幅度（约 0～0.2）。
	/// </summary>
	public static float StageInflowFactor(string stageName, float extent)
	{
		float e = Mathf.Clamp(extent, 0f, 0.2f);
		if (e <= 0f || string.IsNullOrEmpty(stageName)) return 1f;
		return stageName switch
		{
			"Ovulatory" => 1f + e,
			"Pregnant" => 1f + 0.75f * e,
			"Follicular" => 1f + 0.4f * e,
			"Luteal" => 1f,
			"Recover" => 1f - 0.25f * e,
			"Bleeding" => 1f - 0.5f * e,
			"Anestrus" or "Infertile" or "None" => 1f,
			_ => 1f
		};
	}

	public static bool TryMenstruationFactorFromComp(HediffSet set, float extent, out float factor)
	{
		factor = 1f;
		if (set == null) return false;

		// 优先可见阶段（与妹汁基线同源）；失败再 Severity 带状倾斜
		if (set.pawn != null
			&& RjwMenstruationCoreReflection.TryGetVisibleStageName(set.pawn, out string stage)
			&& !string.IsNullOrEmpty(stage))
		{
			factor = StageInflowFactor(stage, extent);
			return true;
		}

		for (int i = 0; i < set.hediffs.Count; i++)
		{
			var h = set.hediffs[i];
			if (RjwMenstruationCoreReflection.TryGetMenstruationComp(h) == null) continue;
			factor = PhaseBandTilt(h.Severity, extent);
			return true;
		}

		return false;
	}

	public static bool TryMenstruationFactorFromLooseCycleHediffs(HediffSet set, float extent, out float factor, out string matchedDefName)
	{
		factor = 1f;
		matchedDefName = null;
		if (set == null) return false;
		for (int i = 0; i < set.hediffs.Count; i++)
		{
			var h = set.hediffs[i];
			var def = h?.def;
			if (def == null || !IsLooseCycleHediff(def)) continue;
			matchedDefName = def.defName;
			factor = PhaseBandTilt(h.Severity, extent);
			return true;
		}

		return false;
	}

	public static bool IsLooseCycleHediff(HediffDef def)
	{
		bool pack = def.modContentPack?.PackageIdPlayerFacing?.IndexOf("menstruation", StringComparison.OrdinalIgnoreCase) >= 0;
		string dn = def.defName ?? "";
		bool nameHit = dn.IndexOf("Menstru", StringComparison.OrdinalIgnoreCase) >= 0
			|| dn.IndexOf("Cycle", StringComparison.OrdinalIgnoreCase) >= 0
			|| dn.IndexOf("Womb", StringComparison.OrdinalIgnoreCase) >= 0;
		return pack || nameHit;
	}

	/// <summary>
	/// 统计进水相关基因 hit：
	/// <list type="number">
	/// <item><c>milkType_*</c>（本 mod 约定）</item>
	/// <item>rjw-genes 白名单加权（仅当 <see cref="ModIntegrationGates.RjwGenesActive"/>）</item>
	/// <item>关键词兜底（排除 denylist；仅当上两项皆 0 且 genes 包活跃时计入 fallback 供日志）</item>
	/// </list>
	/// </summary>
	public static void CountMilkRelatedActiveGenes(
		Pawn pawn,
		out int milkTypePrefixHits,
		out int rjwGenesWeightedHits,
		out int keywordFallbackHits)
	{
		milkTypePrefixHits = 0;
		rjwGenesWeightedHits = 0;
		keywordFallbackHits = 0;
		if (pawn?.genes?.GenesListForReading == null) return;

		bool genesPack = ModIntegrationGates.RjwGenesActive;

		foreach (var g in pawn.genes.GenesListForReading)
		{
			if (g?.Active != true || g.def == null) continue;
			string n = g.def.defName ?? "";
			if (n.Length == 0) continue;

			if (n.StartsWith(MILK_TYPE_PREFIX, StringComparison.OrdinalIgnoreCase))
			{
				milkTypePrefixHits++;
				continue;
			}

			if (genesPack && RjwGenesInflowWeights.TryGetValue(n, out int w))
			{
				rjwGenesWeightedHits += w;
				continue;
			}

			if (!genesPack) continue;
			if (GeneKeywordDenylist.Contains(n)) continue;
			if (n.IndexOf("milk", StringComparison.OrdinalIgnoreCase) >= 0
				|| n.IndexOf("lact", StringComparison.OrdinalIgnoreCase) >= 0
				|| n.IndexOf("breast", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				keywordFallbackHits++;
			}
		}

		milkTypePrefixHits = Mathf.Min(milkTypePrefixHits, 5);
		rjwGenesWeightedHits = Mathf.Min(rjwGenesWeightedHits, 5);
		keywordFallbackHits = Mathf.Min(keywordFallbackHits, 5);
	}

	/// <summary>供单测：白名单权重查询。</summary>
	internal static bool TryGetRjwGeneInflowWeight(string defName, out int weight)
		=> RjwGenesInflowWeights.TryGetValue(defName ?? "", out weight);

	/// <summary>供单测：是否在关键词 denylist。</summary>
	internal static bool IsGeneKeywordDenied(string defName)
		=> !string.IsNullOrEmpty(defName) && GeneKeywordDenylist.Contains(defName);
}
