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

public partial class HediffComp_EqualMilkingLactating : HediffComp_Lactating
{

    /// <summary>流速因子显示用：整数显示为 "1"，否则保留 1～2 位小数。</summary>
    private static string FormatFlowFactor(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return "0";
        if (Mathf.Approximately(v, Mathf.Floor(v))) return ((int)v).ToString();
        return v <= 10f ? v.ToString("F2").TrimEnd('0').TrimEnd('.') : v.ToString("F1");
    }
    /// <summary>当前产奶流速（池单位/天）= 左池流速 + 右池流速；与 CompEquallyMilkable 一致。驱动为 0.5 × yieldMult(Severity)。</summary>
    internal float GetFlowPerDay()
    {
        var b = GetFlowPerDayBreakdown();
        return b.TotalFlow;
    }

    /// <summary>产奶流速拆解：总流速与各乘数因子，用于悬停显示「产奶效率：1(300%)/天」及「驱动×1 饥饿×1 状态×1 …」。</summary>
    internal FlowBreakdown GetFlowPerDayBreakdown()
    {
        var r = new FlowBreakdown();
        if (CompEquallyMilkable == null) return r;
        float maxF = Mathf.Max(0.001f, CompEquallyMilkable.maxFullness);
        float fullness = CompEquallyMilkable.Fullness;
        float hungerFactor = PawnUtility.BodyResourceGrowthSpeed(Pawn);
        // 只读查询：不调用 EnsureReserveInitialized，与 RemainingDays / FertilityRemainingRatio 口径一致
        if ((!IsPermanentLactation && RemainingDays <= 0f) || hungerFactor <= 0f) return r;
        r.Drive = MilkCum.Milk.Data.LactationHormoneMath.Drive(parent?.Severity ?? 0f);
        r.Hunger = hungerFactor;
        r.Conditions = Pawn.GetMilkFlowMultiplierFromConditions();
        r.Genes = Pawn.GetMilkFlowMultiplierFromGenes();
        r.Setting = EqualMilkingSettings.defaultFlowMultiplierForHumanlike;
        r.Menstruation = MenstruationCompat.GetFlowMultiplier(Pawn);
        r.Gonadz = GonadzCompat.GetEstrogenFlowMultiplier(Pawn);
        var milkComp = CompEquallyMilkable;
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
                float pressureE = EqualMilkingSettings.enablePressureFactor
                    ? EqualMilkingSettings.GetPressureFactor(fullE / Mathf.Max(0.001f, stretch))
                    : (fullE >= stretch ? 0f : 1f);
                float letdownE = EqualMilkingSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier(e.Key) : 1f;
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
            r.Pressure = sumWeightedLetdown >= 1E-5f ? sumWeightedPressure / sumWeightedLetdown : (EqualMilkingSettings.enablePressureFactor ? EqualMilkingSettings.GetPressureFactor(fullness / Mathf.Max(0.001f, stretchTotal)) : (fullness >= stretchTotal ? 0f : 1f));
            r.Letdown = r.RjwSum >= 1E-5f ? sumWeightedLetdown / r.RjwSum : (EqualMilkingSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier() : 1f);
            r.Conditions = sumWeightForConditions >= 1E-5f ? sumWeightedConditions / sumWeightForConditions : r.Conditions;
            if (flowWithAllFactors >= 1E-5f)
                flow = baseWithoutConditions * flowWithAllFactors;
            else
            {
                float basePerDayFallback = r.Drive * r.Hunger * r.Conditions * r.Genes * r.Setting * r.Menstruation * r.Gonadz * r.Environment;
                flow = basePerDayFallback * r.RjwSum;
                // 回退支与实装一致：关压力时按撑大硬顶停，不用 maxFullness
                if (!EqualMilkingSettings.enablePressureFactor && fullness >= stretchTotal) flow = 0f;
                else if (EqualMilkingSettings.enablePressureFactor) flow *= r.Pressure;
                if (EqualMilkingSettings.enableLetdownReflex) flow *= r.Letdown;
            }
        }
        else
        {
            float stretchTotal = milkComp != null ? milkComp.GetStretchTotalCapacity() : maxF;
            float basePerDay = r.Drive * r.Hunger * r.Conditions * r.Genes * r.Setting * r.Menstruation * r.Gonadz * r.Environment;
            if (EqualMilkingSettings.enablePressureFactor)
            {
                r.Pressure = EqualMilkingSettings.GetPressureFactor(fullness / Mathf.Max(0.001f, stretchTotal));
                flow = basePerDay * r.RjwSum * r.Pressure;
            }
            else
            {
                r.Pressure = fullness >= stretchTotal ? 0f : 1f;
                flow = fullness >= stretchTotal ? 0f : basePerDay * r.RjwSum;
            }
            r.Letdown = EqualMilkingSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier() : 1f;
            if (EqualMilkingSettings.enableLetdownReflex) flow *= r.Letdown;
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
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowDrive".Translate(), FormatFlowFactor(b.Drive)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowHunger".Translate(), FormatFlowFactor(b.Hunger)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowConditions".Translate(), FormatFlowFactor(conditions)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowGenes".Translate(), FormatFlowFactor(b.Genes)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowSetting".Translate(), FormatFlowFactor(b.Setting)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowMenstruation".Translate(), FormatFlowFactor(b.Menstruation)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowGonadz".Translate(), FormatFlowFactor(b.Gonadz)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowEnvironment".Translate(), FormatFlowFactor(b.Environment)));
        parts.Add("EM.MilkFlowFactorItem".Translate(leftSide ? "EM.PoolLeftBreast".Translate() : "EM.PoolRightBreast".Translate(), FormatFlowFactor(sideMult)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowPressure".Translate(), FormatFlowFactor(pressure)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowLetdown".Translate(), FormatFlowFactor(letdown)));
        return string.Join(" ", parts);
    }

    /// <summary>健康页乳房悬停 DevMode：返回「生产机制」顺序的因子行（乳房体积、基因、设置、月经、Gonadz、状态、驱动、饥饿、压力、喷乳反射）。</summary>
    public static System.Collections.Generic.List<string> BuildBreastEfficiencyFactorLinesForDevMode(FlowBreakdown b, float sideMult, bool leftSide, float? letdownForSide = null, float? pressureForSide = null, float? conditionsForSide = null)
    {
        float letdown = letdownForSide ?? b.Letdown;
        float pressure = pressureForSide ?? b.Pressure;
        float conditions = conditionsForSide ?? b.Conditions;
        var list = new System.Collections.Generic.List<string>();
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowBreastVolume".Translate(), FormatFlowFactor(sideMult)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowGenes".Translate(), FormatFlowFactor(b.Genes)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowSetting".Translate(), FormatFlowFactor(b.Setting)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowMenstruation".Translate(), FormatFlowFactor(b.Menstruation)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowGonadz".Translate(), FormatFlowFactor(b.Gonadz)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowEnvironment".Translate(), FormatFlowFactor(b.Environment)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowConditions".Translate(), FormatFlowFactor(conditions)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowDrive".Translate(), FormatFlowFactor(b.Drive)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowHunger".Translate(), FormatFlowFactor(b.Hunger)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowPressure".Translate(), FormatFlowFactor(pressure)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowLetdown".Translate(), FormatFlowFactor(letdown)));
        return list;
    }

    /// <summary>流速非 1.0 因子短注（|x-1|≥0.02）。Setting 故意省略，避免默认 ×2 常驻。</summary>
    private static string BuildFlowModSummary(FlowBreakdown b)
    {
        var parts = new List<string>();
        void AddIf(string key, float v)
        {
            if (Mathf.Abs(v - 1f) < 0.02f) return;
            parts.Add("EM.TipModItem".Translate(key.Translate(), FormatFlowFactor(v)));
        }
        AddIf("EM.TipModHunger", b.Hunger);
        AddIf("EM.TipModLetdown", b.Letdown);
        AddIf("EM.TipModPressure", b.Pressure);
        AddIf("EM.TipModConditions", b.Conditions);
        AddIf("EM.TipModGenes", b.Genes);
        AddIf("EM.TipModMenstruation", b.Menstruation);
        AddIf("EM.TipModGonadz", b.Gonadz);
        AddIf("EM.TipModEnvironment", b.Environment);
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
            if (CompEquallyMilkable != null)
            {
                stringBuilder.AppendLine("pool L: " + CompEquallyMilkable.LeftFullness.ToString("F3") + " R: " + CompEquallyMilkable.RightFullness.ToString("F3"));
                stringBuilder.AppendLine("overflowAccumulator: " + CompEquallyMilkable.OverflowAccumulator.ToString("F3"));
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
