using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using Verse;
using UnityEngine;
using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using rjw;
using MilkCum.Compat;

public partial class HediffComp_MilkCumLactating : HediffComp_Lactating
{

    /// <summary>流速因子显示用：整数显示为 "1"，否则保留 1～2 位小数。</summary>
    private static string FormatFlowFactor(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return "0";
        if (Mathf.Approximately(v, Mathf.Floor(v))) return ((int)v).ToString();
        return v <= 10f ? v.ToString("F2").TrimEnd('0').TrimEnd('.') : v.ToString("F1");
    }
    /// <summary>当前产奶流速（池单位/天）= 左池流速 + 右池流速；与 CompMilkCumMilkable 一致。驱动为 0.5 × yieldMult(Severity)。</summary>
    internal float GetFlowPerDay()
    {
        var b = GetFlowPerDayBreakdown();
        return b.TotalFlow;
    }

    /// <summary>产奶流速拆解：总流速与各乘数因子，用于悬停显示「产奶效率：1(300%)/天」及「驱动×1 饥饿×1 状态×1 …」。</summary>
    internal FlowBreakdown GetFlowPerDayBreakdown()
    {
        var r = new FlowBreakdown();
        if (CompMilkCumMilkable == null) return r;
        float maxF = Mathf.Max(0.001f, CompMilkCumMilkable.maxFullness);
        float fullness = CompMilkCumMilkable.Fullness;
        float hungerFactor = PawnUtility.BodyResourceGrowthSpeed(Pawn);
        // 只读查询：不调用 EnsureReserveInitialized，与 RemainingDays / FertilityRemainingRatio 口径一致
        if ((!IsPermanentLactation && RemainingDays <= 0f) || hungerFactor <= 0f) return r;
        r.Drive = MilkCum.Milk.Data.LactationHormoneMath.Drive(parent?.Severity ?? 0f);
        r.Hunger = hungerFactor;
        r.Conditions = Pawn.GetMilkFlowMultiplierFromConditions();
        r.Genes = Pawn.GetMilkFlowMultiplierFromGenes();
        r.Setting = MilkCumSettings.defaultFlowMultiplierForHumanlike;
        r.Menstruation = MenstruationCompat.GetFlowMultiplier(Pawn);
        r.Gonadz = GonadzCompat.GetEstrogenFlowMultiplier(Pawn);
        var milkComp = CompMilkCumMilkable;
        r.Environment = LactationPhysiologyHelper.GetEffectiveEnvironmentFlowMultiplier(Pawn, milkComp);
        float flowLeftMult = Pawn.GetMilkFlowMultiplierFromRJW_Left();
        float flowRightMult = Pawn.GetMilkFlowMultiplierFromRJW_Right();
        r.RjwSum = flowLeftMult + flowRightMult;
        float flow = r.Drive * r.Hunger * r.Conditions * r.Genes * r.Setting * r.Menstruation * r.Gonadz * r.Environment * r.RjwSum;
        var entries = Pawn.GetBreastPoolEntries();
        // 压力、喷乳反射、状态（如乳腺炎）均按「哪对乳房的哪一侧」分别计算
        if (entries.Count > 0 && milkComp != null)
        {
            float baseWithoutConditions = r.Drive * r.Hunger * r.Genes * r.Setting * r.Menstruation * r.Gonadz * r.Environment;
            float flowWithAllFactors = 0f;
            float sumWeightedLetdown = 0f;
            float sumWeightedPressure = 0f;
            // Conditions 加权：权重不含 conditions 本身，否则 sum(w·C)/sum(w·C) 恒≈1
            float sumWeightForConditions = 0f;
            float sumWeightedConditions = 0f;
            float baseMax = entries.Sum(e => e.Capacity);
            float adaptMult = milkComp.GetAdaptationCapacityMultiplier(baseMax);
            r.SideWeights = new List<(string key, float weight, float flowMult)>(entries.Count);
            foreach (var e in entries)
            {
                float conditionsE = Pawn.GetConditionsForSide(e.Key);
                float stretch = e.Capacity * adaptMult * PoolModelConstants.StretchCapFactor;
                float fullE = milkComp.GetFullnessForKey(e.Key);
                float pressureE = MilkCumSettings.enablePressureFactor
                    ? MilkCumSettings.GetPressureFactor(fullE / Mathf.Max(0.001f, stretch))
                    : (fullE >= stretch ? 0f : 1f);
                float letdownE = MilkCumSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier(e.Key) : 1f;
                float weightSansConditions = e.FlowMultiplier * pressureE * letdownE * milkComp.GetSideWeaningFlowRatio(e.Key);
                float contrib = conditionsE * weightSansConditions;
                flowWithAllFactors += contrib;
                sumWeightedLetdown += e.FlowMultiplier * letdownE;
                sumWeightedPressure += e.FlowMultiplier * pressureE * letdownE;
                sumWeightForConditions += weightSansConditions;
                sumWeightedConditions += weightSansConditions * conditionsE;
                r.SideWeights.Add((e.Key, contrib, e.FlowMultiplier));
            }
            float stretchTotal = milkComp.GetStretchTotalCapacity(entries, adaptMult);
            r.Pressure = sumWeightedLetdown >= 1E-5f ? sumWeightedPressure / sumWeightedLetdown : (MilkCumSettings.enablePressureFactor ? MilkCumSettings.GetPressureFactor(fullness / Mathf.Max(0.001f, stretchTotal)) : (fullness >= stretchTotal ? 0f : 1f));
            r.Letdown = r.RjwSum >= 1E-5f ? sumWeightedLetdown / r.RjwSum : (MilkCumSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier() : 1f);
            r.Conditions = sumWeightForConditions >= 1E-5f ? sumWeightedConditions / sumWeightForConditions : r.Conditions;
            if (flowWithAllFactors >= 1E-5f)
                flow = baseWithoutConditions * flowWithAllFactors;
            else
            {
                float basePerDayFallback = r.Drive * r.Hunger * r.Conditions * r.Genes * r.Setting * r.Menstruation * r.Gonadz * r.Environment;
                flow = basePerDayFallback * r.RjwSum;
                // 回退支与实装一致：关压力时按撑大硬顶停，不用 maxFullness
                if (!MilkCumSettings.enablePressureFactor && fullness >= stretchTotal) flow = 0f;
                else if (MilkCumSettings.enablePressureFactor) flow *= r.Pressure;
                if (MilkCumSettings.enableLetdownReflex) flow *= r.Letdown;
            }
        }
        else
        {
            float stretchTotal = milkComp != null ? milkComp.GetStretchTotalCapacity() : maxF;
            float basePerDay = r.Drive * r.Hunger * r.Conditions * r.Genes * r.Setting * r.Menstruation * r.Gonadz * r.Environment;
            if (MilkCumSettings.enablePressureFactor)
            {
                r.Pressure = MilkCumSettings.GetPressureFactor(fullness / Mathf.Max(0.001f, stretchTotal));
                flow = basePerDay * r.RjwSum * r.Pressure;
            }
            else
            {
                r.Pressure = fullness >= stretchTotal ? 0f : 1f;
                flow = fullness >= stretchTotal ? 0f : basePerDay * r.RjwSum;
            }
            r.Letdown = MilkCumSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier() : 1f;
            if (MilkCumSettings.enableLetdownReflex) flow *= r.Letdown;
        }
        r.TotalFlow = flow;
        return r;
    }

    /// <summary>产奶流速拆解：总流速与各乘数因子（与 GetFlowPerDay 一致），用于 UI 显示。</summary>
    public struct FlowBreakdown
    {
        public float TotalFlow;
        public float Drive;
        public float Hunger;
        public float Conditions;
        public float Genes;
        public float Setting;
        public float Menstruation;
        public float Gonadz;
        /// <summary>退奶平均值/应激/Cum/泵/产后曲线/昼夜/失血 × 口渴；与 UpdateMilkPools 同调。</summary>
        public float Environment;
        public float RjwSum;
        public float Pressure;
        public float Letdown;
        /// <summary>各侧权重（conditions×flow×pressure×letdown）与流速倍率；供分对分配总流速，避免再扫一遍。</summary>
        public List<(string key, float weight, float flowMult)> SideWeights;
    }

    /// <summary>健康页乳房行悬停：构建单侧（左或右）产奶效率的因子拆解行；状态、压力、喷乳反射按该侧显示（null 时用总览 b 的值）。</summary>
    public static string BuildBreastEfficiencyFactorLine(FlowBreakdown b, float sideMult, bool leftSide, float? letdownForSide = null, float? pressureForSide = null, float? conditionsForSide = null)
    {
        float letdown = letdownForSide ?? b.Letdown;
        float pressure = pressureForSide ?? b.Pressure;
        float conditions = conditionsForSide ?? b.Conditions;
        var parts = new List<string>();
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowDrive".Translate(), FormatFlowFactor(b.Drive)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowHunger".Translate(), FormatFlowFactor(b.Hunger)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowConditions".Translate(), FormatFlowFactor(conditions)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowGenes".Translate(), FormatFlowFactor(b.Genes)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowSetting".Translate(), FormatFlowFactor(b.Setting)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowMenstruation".Translate(), FormatFlowFactor(b.Menstruation)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowGonadz".Translate(), FormatFlowFactor(b.Gonadz)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowEnvironment".Translate(), FormatFlowFactor(b.Environment)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate(leftSide ? "MilkCum.PoolLeftBreast".Translate() : "MilkCum.PoolRightBreast".Translate(), FormatFlowFactor(sideMult)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowPressure".Translate(), FormatFlowFactor(pressure)));
        parts.Add("MilkCum.MilkFlowFactorItem".Translate("MilkCum.MilkFlowLetdown".Translate(), FormatFlowFactor(letdown)));
        return string.Join(" ", parts);
    }

    /// <summary>健康页乳房悬停 DevMode：返回「生产机制」顺序的因子行（乳房体积、基因、设置、月经、Gonadz、状态、驱动、饥饿、压力、喷乳反射）。</summary>
    public static System.Collections.Generic.List<string> BuildBreastEfficiencyFactorLinesForDevMode(FlowBreakdown b, float sideMult, bool leftSide, float? letdownForSide = null, float? pressureForSide = null, float? conditionsForSide = null)
    {
        float letdown = letdownForSide ?? b.Letdown;
        float pressure = pressureForSide ?? b.Pressure;
        float conditions = conditionsForSide ?? b.Conditions;
        var list = new System.Collections.Generic.List<string>();
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowBreastVolume".Translate(), FormatFlowFactor(sideMult)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowGenes".Translate(), FormatFlowFactor(b.Genes)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowSetting".Translate(), FormatFlowFactor(b.Setting)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowMenstruation".Translate(), FormatFlowFactor(b.Menstruation)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowGonadz".Translate(), FormatFlowFactor(b.Gonadz)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowEnvironment".Translate(), FormatFlowFactor(b.Environment)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowConditions".Translate(), FormatFlowFactor(conditions)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowDrive".Translate(), FormatFlowFactor(b.Drive)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowHunger".Translate(), FormatFlowFactor(b.Hunger)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowPressure".Translate(), FormatFlowFactor(pressure)));
        list.Add("MilkCum.MilkFlowFactorLine".Translate("MilkCum.MilkFlowLetdown".Translate(), FormatFlowFactor(letdown)));
        return list;
    }

    /// <summary>流速非 1.0 因子短注（|x-1|≥0.02）。Setting 故意省略，避免默认 ×2 常驻。</summary>
    private static string BuildFlowModSummary(FlowBreakdown b)
    {
        var parts = new List<string>();
        void AddIf(string key, float v)
        {
            if (Mathf.Abs(v - 1f) < 0.02f) return;
            parts.Add("MilkCum.TipModItem".Translate(key.Translate(), FormatFlowFactor(v)));
        }
        AddIf("MilkCum.TipModHunger", b.Hunger);
        AddIf("MilkCum.TipModLetdown", b.Letdown);
        AddIf("MilkCum.TipModPressure", b.Pressure);
        AddIf("MilkCum.TipModConditions", b.Conditions);
        AddIf("MilkCum.TipModGenes", b.Genes);
        AddIf("MilkCum.TipModMenstruation", b.Menstruation);
        AddIf("MilkCum.TipModGonadz", b.Gonadz);
        AddIf("MilkCum.TipModEnvironment", b.Environment);
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }
    public override string CompDebugString()
    {
        StringBuilder stringBuilder = new();
        stringBuilder.Append(base.CompDebugString());
        if (!base.Pawn.Dead)
        {
            EnsureReserveInitialized();
            stringBuilder.AppendLine("remainingReserveDays(U): " + RemainingDays.ToString("F2"));
            stringBuilder.AppendLine("severity: " + (parent?.Severity ?? 0f).ToString("F3"));
            stringBuilder.AppendLine("yieldMult: " + MilkCum.Milk.Data.LactationHormoneMath.YieldMult(parent?.Severity ?? 0f).ToString("F3"));
            stringBuilder.AppendLine("maintained: " + IsMaintained);
            stringBuilder.AppendLine("effectiveDrugFactor(E): " + GetEffectiveDrugFactor().ToString("F3"));
            if (CompMilkCumMilkable != null)
            {
                stringBuilder.AppendLine("pool L: " + CompMilkCumMilkable.LeftFullness.ToString("F3") + " R: " + CompMilkCumMilkable.RightFullness.ToString("F3"));
                stringBuilder.AppendLine("overflowAccumulator: " + CompMilkCumMilkable.OverflowAccumulator.ToString("F3"));
            }
            if (Pawn?.RaceProps?.Humanlike == true)
            {
                float hygieneRisk = DubsBadHygieneCompat.GetHygieneRiskFactorForMastitis(Pawn);
                stringBuilder.AppendLine("hygieneRisk(mastitis): " + hygieneRisk.ToString("F2"));
            }
        }
        return stringBuilder.ToString().TrimEndNewlines();
    }
}
