using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>健康页乳房悬停：紧凑奶池块（总览 + 左右侧一行；DevMode 才展开乘数）。</summary>
internal static class BreastPoolTooltipHelper
{
    private const string Tab = "  ";
    private const float ModEps = 0.02f;

    /// <summary>构建一对乳房的 tooltip 块。sectionLabel 保留兼容，正文不再重复标题。</summary>
    public static string BuildBreastPairBlock(string sectionLabel, List<(string key, float fullness, float capacity, bool isLeft)> entries, string poolKey, Pawn pawn)
    {
        _ = sectionLabel;
        if ((entries?.Count ?? 0) == 0 || string.IsNullOrEmpty(poolKey) || pawn == null) return "";
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return "";
        var left = entries.FirstOrDefault(e => e.isLeft);
        var right = entries.FirstOrDefault(e => !e.isLeft);
        float leftFull = left.capacity >= 0.001f ? left.fullness : 0f;
        // entries.capacity 已是适应后基础容量（AggregatePoolPair）
        float leftCap = Mathf.Max(0.001f, left.capacity);
        float rightFull = right.capacity >= 0.001f ? right.fullness : 0f;
        float rightCap = Mathf.Max(0.001f, right.capacity);
        float totalMilk = leftFull + rightFull;
        float totalBaseCap = leftCap + rightCap;
        // 撑大 = 适应后基础 × StretchCapFactor（勿再乘 adaptMult）
        float leftStretch = leftCap * PoolModelConstants.StretchCapFactor;
        float rightStretch = rightCap * PoolModelConstants.StretchCapFactor;
        float totalStretchCap = leftStretch + rightStretch;

        // 一次 Breakdown：分对流速 + DevMode 因子共用
        var b = comp.GetFlowPerDayBreakdown();
        float flowL = 0f, flowR = 0f, multL = 0f, multR = 0f;
        if (b.SideWeights != null && b.SideWeights.Count > 0 && b.TotalFlow > 0f)
        {
            string keyL = poolKey + "_L";
            string keyR = poolKey + "_R";
            float sumW = 0f, wL = 0f, wR = 0f;
            for (int i = 0; i < b.SideWeights.Count; i++)
            {
                var sw = b.SideWeights[i];
                sumW += sw.weight;
                if (sw.key == keyL) { wL = sw.weight; multL = sw.flowMult; }
                else if (sw.key == keyR) { wR = sw.weight; multR = sw.flowMult; }
            }
            if (sumW >= 1E-5f)
            {
                flowL = b.TotalFlow * wL / sumW;
                flowR = b.TotalFlow * wR / sumW;
            }
        }
        float flowPair = flowL + flowR;

        float letdownL = comp.GetLetdownReflexFlowMultiplier(poolKey + "_L");
        float letdownR = comp.GetLetdownReflexFlowMultiplier(poolKey + "_R");
        // 压力用本块已有满度/撑大，勿再 GetPressureFactorForSide 扫池
        float pressureL = MilkCumSettings.enablePressureFactor
            ? MilkCumSettings.GetPressureFactor(leftFull / Mathf.Max(0.001f, leftStretch))
            : (leftFull >= leftStretch ? 0f : 1f);
        float pressureR = MilkCumSettings.enablePressureFactor
            ? MilkCumSettings.GetPressureFactor(rightFull / Mathf.Max(0.001f, rightStretch))
            : (rightFull >= rightStretch ? 0f : 1f);
        float conditionsL = pawn.GetConditionsForSide(poolKey + "_L");
        float conditionsR = pawn.GetConditionsForSide(poolKey + "_R");
        string leftPercent = leftCap >= 0.001f ? (leftFull / leftCap).ToStringPercent() : "0%";
        string rightPercent = rightCap >= 0.001f ? (rightFull / rightCap).ToStringPercent() : "0%";
        string totalPercent = totalBaseCap >= 0.001f ? (totalMilk / totalBaseCap).ToStringPercent() : "0%";

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("MilkCum.PoolBreastCompactMilk".Translate(
            totalMilk.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
            totalBaseCap.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
            totalPercent,
            totalStretchCap.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
        sb.AppendLine("MilkCum.PoolBreastCompactFlow".Translate(
            flowPair.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
        sb.AppendLine(Tab + BuildSideLine(
            "MilkCum.PoolLeftBreast".Translate(),
            leftFull, leftCap, leftPercent, flowL,
            letdownL, pressureL, conditionsL));
        sb.AppendLine(Tab + BuildSideLine(
            "MilkCum.PoolRightBreast".Translate(),
            rightFull, rightCap, rightPercent, flowR,
            letdownR, pressureR, conditionsR));

        if (Prefs.DevMode)
        {
            var factorLinesL = HediffComp_MilkCumLactating.BuildBreastEfficiencyFactorLinesForDevMode(b, multL, true, letdownL, pressureL, conditionsL);
            var factorLinesR = HediffComp_MilkCumLactating.BuildBreastEfficiencyFactorLinesForDevMode(b, multR, false, letdownR, pressureR, conditionsR);
            sb.AppendLine("MilkCum.PoolBreastDevModeOnly".Translate());
            sb.AppendLine("MilkCum.PoolLeftBreast".Translate() + "MilkCum.PoolBreastLabelSuffix".Translate());
            foreach (string line in factorLinesL)
                sb.Append(Tab).AppendLine(line);
            sb.AppendLine("MilkCum.PoolRightBreast".Translate() + "MilkCum.PoolBreastLabelSuffix".Translate());
            foreach (string line in factorLinesR)
                sb.Append(Tab).AppendLine(line);
        }

        return sb.ToString().TrimEnd();
    }

    private static string BuildSideLine(TaggedString sideLabel, float full, float cap, string percent, float flow,
        float letdown, float pressure, float conditions)
    {
        string line = "MilkCum.PoolBreastCompactSide".Translate(
            sideLabel,
            full.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
            cap.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
            percent,
            flow.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
        string note = BuildSideModNote(letdown, pressure, conditions);
        if (!string.IsNullOrEmpty(note))
            line += "MilkCum.PoolEfficiencyFactorsBracket".Translate(note);
        return line;
    }

    /// <summary>侧向非 1.0 短注：喷乳 / 压迫 / 状态（|x-1|≥0.02）。</summary>
    private static string BuildSideModNote(float letdown, float pressure, float conditions)
    {
        var parts = new List<string>();
        void AddIf(string key, float v)
        {
            if (Mathf.Abs(v - 1f) < ModEps) return;
            parts.Add("MilkCum.TipModItem".Translate(key.Translate(), FormatFactor(v)));
        }
        AddIf("MilkCum.TipModLetdown", letdown);
        AddIf("MilkCum.TipModPressure", pressure);
        AddIf("MilkCum.TipModConditions", conditions);
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    private static string FormatFactor(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return "0";
        if (Mathf.Approximately(v, Mathf.Floor(v))) return ((int)v).ToString();
        return v <= 10f ? v.ToString("F2").TrimEnd('0').TrimEnd('.') : v.ToString("F1");
    }
}

