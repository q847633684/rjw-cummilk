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

/// <summary>
/// 禁用原版 CompMilkable.Active，并将 Gathered 重定向到 CompEquallyMilkable。
/// RimWorld 1.7：Active 在 CompMilkable 上 override；Gathered 只声明在 CompHasGatherableBodyResource。
/// 不走 PatchAll（属性/继承槽易成 null）；由 ApplyPatches 手动挂接。
/// </summary>
public static class CompMilkable_Patch
{
    public static void ApplyPatches(Harmony harmony)
    {
        if (harmony == null) return;
        try
        {
            // 1.7：CompMilkable override Active；先挂子类，再兜底基类虚属性
            var active = AccessTools.PropertyGetter(typeof(CompMilkable), "Active")
                ?? AccessTools.PropertyGetter(typeof(CompHasGatherableBodyResource), "Active");
            if (active != null)
            {
                harmony.Patch(active,
                    prefix: new HarmonyMethod(typeof(CompMilkable_Patch), nameof(Get_Active_Prefix)) { priority = Priority.First });
            }
            else
                Log.Warning("[MilkCum] CompMilkable.Active getter not found; skip Active patch.");

            // 1.7：Gathered 仅在 CompHasGatherableBodyResource；勿对 CompMilkable 取继承槽
            var gathered = AccessTools.Method(typeof(CompHasGatherableBodyResource), nameof(CompHasGatherableBodyResource.Gathered), new[] { typeof(Pawn) });
            if (gathered != null)
            {
                harmony.Patch(gathered,
                    prefix: new HarmonyMethod(typeof(CompMilkable_Patch), nameof(Gathered_Prefix)) { priority = Priority.First });
            }
            else
                Log.Warning("[MilkCum] CompHasGatherableBodyResource.Gathered not found; skip Gathered redirect.");
        }
        catch (Exception ex)
        {
            Log.Error($"[MilkCum] CompMilkable_Patch.ApplyPatches failed: {ex.Message}");
        }
    }

    public static bool Get_Active_Prefix(CompHasGatherableBodyResource __instance, ref bool __result)
    {
        // 仅压掉原版 CompMilkable 本类；本模 CompEquallyMilkable 与其它模组自定义子类放行
        if (__instance.GetType() == typeof(CompMilkable))
        {
            __result = false;
            return false;
        }
        return true;
    }

    /// <summary>
    /// CompEquallyMilkable.Gathered 为 new 隐藏：月经 UI LactateSelf 等经 CompMilkable 引用调用时会打到基类。
    /// </summary>
    public static bool Gathered_Prefix(CompHasGatherableBodyResource __instance, Pawn doer)
    {
        if (__instance is CompEquallyMilkable eq)
        {
            eq.Gathered(doer);
            return false;
        }
        return true;
    }
}
[HarmonyPatch(typeof(CompProperties_Milkable))]
[HarmonyPatch(MethodType.Constructor)]
public static class CompProperties_Milkable_Patch
{
    /// <summary>Replace CompMilkable with CompEquallyMilkable；仅改 compClass，不阻止原构造执行，兼容未来原版/第三方构造逻辑。</summary>
    [HarmonyPostfix]
    public static void Postfix(CompProperties_Milkable __instance)
    {
        __instance.compClass = typeof(CompEquallyMilkable);
    }
}

[HarmonyPatch(typeof(ThingWithComps))]
public static class ThingWithComps_Patch
{
    /// <summary>Ensure EquallyMilkable Comp on Pawn；ExtensionHelper.CompEquallyMilkable() 内部已 if (TryGetComp==null) AddComp，不会重复添加。</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(ThingWithComps.InitializeComps))]
    public static void InitializeComps_Post(ThingWithComps __instance)
    {
        if (__instance is not Pawn) return;
        __instance.CompEquallyMilkable();
    }

}
/// <summary>1.7：Hediff_Pregnant 在 Verse（不再在 RimWorld）。</summary>
[HarmonyPatch(typeof(Hediff_Pregnant))]
public static class Hediff_Pregnant_Patch
{
    /// <summary>
    /// 设计原则 2/7：仅 Postfix 挂接，不替换原版 DoBirthSpawn。分娩成功结束后再为母亲添加 Lactating / 初始化水池，避免 Prefix 在中途被其它模组拦截时误加，也减少与原版事后 AddHediff 的双次合并。
    /// 1.7 签名：DoBirthSpawn(Pawn mother, Pawn father)。
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Hediff_Pregnant.DoBirthSpawn))]
    public static void DoBirthSpawn_Postfix(Pawn mother, Pawn father)
    {
        if (mother?.health?.hediffSet == null) return;
        if (mother.IsNormalAnimal())
        {
            mother.health.GetOrAddHediff(HediffDefOf.Lactating, mother.GetBreastOrChestPart());
            PoolModelBirthHelper.ApplyBirthPoolValues(mother);
            return;
        }
        if (mother.RaceProps?.Humanlike == true
            && !mother.health.hediffSet.HasHediff(HediffDefOf.Lactating))
        {
            mother.health.GetOrAddHediff(HediffDefOf.Lactating, mother.GetBreastOrChestPart());
        }
        // 人类分娩：若已有 Lactating（如药物）也叠加剩余天数+10、当前泌乳量+基础值
        if (mother.RaceProps?.Humanlike == true)
            PoolModelBirthHelper.ApplyBirthPoolValues(mother);
        ExtensionHelper.TryGiveFirstLactationBirthMemory(mother);
        LactationPhysiologyHelper.NotifyBirthLactation(mother);
    }
}
[HarmonyPatch(typeof(Need_Food))]
public static class Need_Food_Patch
{
    /// <summary>
    /// 饱食度悬停：原版饥饿倍率段（若尚未有）+ 泌乳 CurLevel 额外扣除（与 NeedInterval 补丁同口径）。
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Need_Food.GetTipString))]
    public static void GetTipString_PostFix(Need_Food __instance, ref string __result)
    {
        try
        {
            if (__instance?.pawn is not Pawn pawn || !pawn.IsMilkable()) return;
            if (pawn.health?.hediffSet == null || pawn.needs?.food == null) return;

            string hungerLabel = Lang.HungerRate;
            bool alreadyHasHungerBlock = !string.IsNullOrEmpty(__result) && !string.IsNullOrEmpty(hungerLabel) && __result.Contains(hungerLabel);
            if (!alreadyHasHungerBlock)
            {
                __result += "\n" + hungerLabel + ": ";
                HungerCategory curCategory = pawn.needs.food.CurCategory;
                if (curCategory != HungerCategory.Fed)
                {
                    __result += "\n   -" + curCategory.Label() + ": x" + HungerLevelUtility.HungerMultiplier(curCategory).ToStringPercent();
                }
                foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
                {
                    HediffStage curStage = hediff?.CurStage;
                    if (curStage == null) { continue; }
                    if (curStage.hungerRateFactor != 1f)
                    {
                        __result += "\n   -" + hediff.LabelCap + ": x" + hediff.CurStage.hungerRateFactor.ToStringPercent();
                    }
                    if (curStage.hungerRateFactorOffset != 0f)
                    {
                        if (curStage.hungerRateFactorOffset > 0f)
                            __result += "\n   -" + hediff.LabelCap + ": +" + hediff.CurStage.hungerRateFactorOffset.ToStringByStyle(ToStringStyle.PercentZero);
                        else
                            __result += "\n   -" + hediff.LabelCap + ": " + hediff.CurStage.hungerRateFactorOffset.ToStringByStyle(ToStringStyle.PercentZero);
                    }
                }
                __result += "\n" + "StatsReport_FinalValue".Translate() + " " + (pawn.health.hediffSet.GetHungerRateFactor() * HungerLevelUtility.HungerMultiplier(pawn.needs.food.CurCategory)).ToStringPercent();
            }

            // 泌乳额外：一行说清（瞬时/池满 + 灌满约计；有回缩再附带）
            if (pawn.IsLactating())
            {
                float applied = FoodEnergyHelper.GetAppliedLactationExtraNutritionPerDay(pawn, out _, out bool poolFull);
                float fillOnce = FoodEnergyHelper.GetFillCycleNutritionEstimate(pawn);
                string fillStr = fillOnce.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                var milkable = pawn.CompEquallyMilkable();
                float reabsorbed = milkable != null
                    ? milkable.GetReabsorbedNutritionPerDay() * FoodEnergyHelper.LactationExtraNutritionBasisFactor()
                    : 0f;
                if (poolFull)
                    __result += "\n" + "EM.FoodTipLactationCompactFull".Translate(fillStr);
                else if (applied > 1E-5f)
                    __result += "\n" + "EM.FoodTipLactationCompactFilling".Translate(
                        applied.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
                        fillStr);
                else if (fillOnce > 1E-5f)
                    __result += "\n" + "EM.FoodTipLactationCompactIdle".Translate(fillStr);
                if (reabsorbed > 1E-5f)
                    __result += " · " + "EM.FoodTipLactationReabsorbShort".Translate(
                        reabsorbed.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Need_Food.GetTipString postfix: {ex.Message}");
        }
    }
}

/// <summary>泌乳灌满期间按 ExtraNutritionPerDay 施加额外饥饿；basis 控制倍率(150=1:1)。统一使用 comp.ExtraNutritionPerDay() 避免与 HediffComp 逻辑分叉。池满时 ExtraNutritionPerDay 已为 0，此处再按当前 Fullness 做一次满池判断，避免执行顺序导致多扣。回缩吸收：满池回缩时 GetReabsorbedNutritionPerDay &gt; 0，本补丁按同样 basis 将吸收量加回饱食度。设计原则 6：仅 Postfix 追加，不替换原版 NeedInterval 主逻辑。</summary>
[HarmonyPatch(typeof(Need_Food))]
[HarmonyPatch(nameof(Need_Food.NeedInterval))]
public static class Need_Food_LactatingNutrition_Patch
{
    /// <summary>Need_Food.NeedInterval 的调用间隔（tick），用于将每日流速折算为每间隔的饱食度变化。</summary>
    private const int NeedTicksInterval = 150;

    [HarmonyPostfix]
    public static void Postfix(Need_Food __instance)
    {
        Pawn pawn = __instance.pawn;
        if (pawn?.health?.hediffSet == null) return;
        if (pawn.LactatingHediffComp() == null) return;
        var milkable = pawn.CompEquallyMilkable();
        if (milkable == null) return;
        float factor = FoodEnergyHelper.LactationExtraNutritionBasisFactor();
        // 与饥饿条 Tooltip 同一数据源
        float appliedPerDay = FoodEnergyHelper.GetAppliedLactationExtraNutritionPerDay(pawn, out _, out _);
        if (appliedPerDay > 0f)
        {
            float extraFall = appliedPerDay * (NeedTicksInterval / 60000f);
            __instance.CurLevel = Mathf.Max(0f, __instance.CurLevel - extraFall);
        }
        // 回缩吸收：满池回缩时未溢出部分折算为营养，加回饱食度
        float reabsorbedPerDay = milkable.GetReabsorbedNutritionPerDay();
        if (reabsorbedPerDay > 0f)
        {
            float reabsorbedPerInterval = reabsorbedPerDay * factor * (NeedTicksInterval / 60000f);
            __instance.CurLevel = Mathf.Min(__instance.MaxLevel, __instance.CurLevel + reabsorbedPerInterval);
        }
    }
}

/// <summary>Lactating 被任意方式移除时（含其他 mod 直接 RemoveHediff）同步清空双池，保证池与 hediff 一致。本 mod 内通过 ResetAndRemoveLactating 会先 ClearPools 再 RemoveHediff，此处兜底。</summary>
[HarmonyPatch(typeof(Pawn_HealthTracker))]
[HarmonyPatch(nameof(Pawn_HealthTracker.RemoveHediff))]
public static class HediffSet_Remove_Patch
{
    [HarmonyPostfix]
    public static void Postfix(Pawn_HealthTracker __instance, Hediff hediff)
    {
        if (hediff?.def != HediffDefOf.Lactating) return;
        Pawn pawn = hediff.pawn;
        if (pawn == null) return;
        var comp = pawn.CompEquallyMilkable();
        if (comp != null)
            comp.ClearPools();
        ExtensionHelper.ClearLactatingStateCache(pawn);
    }
}

// AnimalProductionUtility_Patch 已移除：原用于隐藏原版产奶统计行（Transpiler 替换 GetCompProperties 为返回 null），
// 但该替换在信息卡构建 AnimalProductionStats 时易导致 NRE/越界，故改为不 patch。产奶类型/价值见主表格列。见 记忆库/要点.md。
// RaceProperties.SpecialDisplayStats 补丁已移除：与信息卡统计构建流程冲突，导致物品/小人信息卡均无法打开。产奶类型与价值改由主表格列等展示。
/// <summary>设计原则 1：耐受/成瘾交给原版。本补丁仅挂接服用催乳剂后的「水池模型」逻辑（移除刚加的 Lactating、入队延迟、AddFromDrug）；成瘾判定与概率、耐受增减由原版 ChemicalDef + CompProperties_Drug + outcomeDoers/SeverityPerDay 驱动，此处不手写。</summary>
public static class ProlactinAddictionPatch
{
    public static void ApplyIfPossible(HarmonyLib.Harmony harmony)
    {
        try
        {
            var postfix = typeof(ProlactinAddictionPatch).GetMethod(nameof(DoIngestionOutcome_Postfix), BindingFlags.Public | BindingFlags.Static);
            if (postfix == null) return;

            // Harmony 只能补到声明该方法的类型，不能补子类 override；故只 patch 基类 IngestionOutcomeDoer.DoIngestionOutcome。
            var method = AccessTools.Method(typeof(IngestionOutcomeDoer), nameof(IngestionOutcomeDoer.DoIngestionOutcome),
                new[] { typeof(Pawn), typeof(Thing), typeof(int) });
            if (method == null)
                return;
            harmony.Patch(method, postfix: new HarmonyLib.HarmonyMethod(postfix));
        }
        catch (System.Exception ex)
        {
            Verse.Log.Warning($"[EqualMilking] ProlactinAddictionPatch.ApplyIfPossible failed (ingestion postfix skipped): {ex.Message}");
        }
    }

    public static void DoIngestionOutcome_Postfix(IngestionOutcomeDoer __instance, Pawn pawn, Thing ingested, int ingestedCount)
    {
        // 稳定催乳素基因：按本剂 outcome 实际 severity × 份数退回（勿写死普通催乳素单剂）
        if (__instance is IngestionOutcomeDoer_GiveHediff tolGiver
            && tolGiver.hediffDef == EMDefOf.EM_Prolactin_Tolerance
            && pawn?.health?.hediffSet != null)
        {
            float geneMult = pawn.GetProlactinToleranceGainGeneMultiplier();
            if (geneMult < 0.999f)
            {
                var tol = pawn.health.hediffSet.GetFirstHediffOfDef(EMDefOf.EM_Prolactin_Tolerance);
                if (tol != null)
                {
                    float doseSev = Mathf.Max(0f, tolGiver.severity) * Mathf.Max(1, ingestedCount);
                    float refund = doseSev * (1f - geneMult);
                    tol.Severity = Mathf.Max(0f, tol.Severity - refund);
                }
            }
        }

        if (__instance is not IngestionOutcomeDoer_GiveHediff giveHediff || giveHediff.hediffDef != HediffDefOf.Lactating || pawn?.health?.hediffSet == null)
            return;
        var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
        if (hediff == null)
            return;
        // Lactating doer 在 XML 里排在 Tolerance 之前：本 Postfix 触发时本剂耐受尚未加上，当前值即 t_before。
        float tBefore = EqualMilkingSettings.GetProlactinTolerance(pawn);
        // 与耐受退回同口径：多份吞服时乘 ingestedCount
        float rawSeverity = giveHediff.severity * Mathf.Max(1, ingestedCount);

        // 已在产奶（L>ε）时再次注射：直接生效，不走吸收延迟。
        // TryMergeWith 已按 other.Severity（常≈rawSeverity）AddFromDrug；此处校正到目标 Δs（耐受公式），差值可正可负但不得把 L 打穿。
        HediffComp_EqualMilkingLactating lactComp = null;
        if (hediff.comps != null)
            foreach (var c in hediff.comps)
                if (c is HediffComp_EqualMilkingLactating lc) { lactComp = lc; break; }
        if (lactComp != null && lactComp.CurrentLactationAmount > PoolModelConstants.LactationEndEpsilon)
        {
            float deltaS = rawSeverity * EqualMilkingSettings.GetProlactinToleranceFactor(tBefore) * EqualMilkingSettings.GetRaceDrugDeltaSMultiplier(pawn);
            float deltaLOnly = deltaS - rawSeverity;
            float lBefore = lactComp.CurrentLactationAmount;
            lactComp.AddFromDrug(deltaLOnly);
            if (lactComp.CurrentLactationAmount < PoolModelConstants.LactationEndEpsilon
                && lBefore > PoolModelConstants.LactationEndEpsilon)
                lactComp.AddLactationBias(PoolModelConstants.LactationEndEpsilon + 0.01f - lactComp.CurrentLactationAmount);
            WorldComponent_EqualMilkingAbsorptionDelay.ApplyProlactinMoodEffects(pawn, rawSeverity);
            return;
        }

        // 水池模型吸收延迟：先移除刚加的 Lactating，到点时再挂并 AddFromDrug(Δs, t_before)
        pawn.health.RemoveHediff(hediff);
        var world = Find.World;
        var delayComp = world?.GetComponent<WorldComponent_EqualMilkingAbsorptionDelay>();
        if (delayComp != null)
        {
            int endTick = Find.TickManager.TicksGame + WorldComponent_EqualMilkingAbsorptionDelay.GetAbsorptionDelayTicks(pawn);
            delayComp.ScheduleLactating(pawn, rawSeverity, endTick, tBefore);
        }
        else
        {
            // 无 World 时（如测试）立即生效：Δs = raw × E_tol(t_before)，进水 ΔL = Δs × C_dose。3.3 动物差异化：乘种族药物倍率。
            float deltaS = rawSeverity * EqualMilkingSettings.GetProlactinToleranceFactor(tBefore) * EqualMilkingSettings.GetRaceDrugDeltaSMultiplier(pawn);
            var reapply = pawn.health.GetOrAddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart()) as HediffWithComps;
            if (reapply?.comps != null)
                foreach (var c in reapply.comps)
                    if (c is HediffComp_EqualMilkingLactating comp) { comp.AddFromDrug(deltaS); break; }
            WorldComponent_EqualMilkingAbsorptionDelay.ApplyProlactinMoodEffects(pawn, rawSeverity);
        }
    }
}

/// <summary>水池模型：分娩时对 Lactating 应用剩余天数+=10、当前泌乳量+=基础值。</summary>
internal static class PoolModelBirthHelper
{
    public static void ApplyBirthPoolValues(Pawn mother)
    {
        var hediff = mother?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
        if (hediff?.comps == null) return;
        foreach (var c in hediff.comps)
        {
            if (c is HediffComp_EqualMilkingLactating comp)
            {
                comp.AddFromBirth();
                break;
            }
        }
        // 哺育型：略灌池；透支型：保持空/低池（默认不灌）
        float birthMult = mother.GetBirthLactationGeneMultiplier();
        if (birthMult > 1.05f)
        {
            var milk = mother.CompEquallyMilkable();
            if (milk != null)
            {
                // 分娩瞬间可能尚未 CompTick 同步 maxFullness；空池 SetFullness 按容量比例灌入
                milk.EnsureMaxFullnessFromEntries();
                if (milk.maxFullness > 0.01f)
                {
                    float target = milk.maxFullness * Mathf.Clamp(0.25f * birthMult, 0.2f, 0.55f);
                    if (milk.Fullness < target)
                        milk.SetFullness(target);
                }
            }
        }
    }
}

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
        float pressureL = EqualMilkingSettings.enablePressureFactor
            ? EqualMilkingSettings.GetPressureFactor(leftFull / Mathf.Max(0.001f, leftStretch))
            : (leftFull >= leftStretch ? 0f : 1f);
        float pressureR = EqualMilkingSettings.enablePressureFactor
            ? EqualMilkingSettings.GetPressureFactor(rightFull / Mathf.Max(0.001f, rightStretch))
            : (rightFull >= rightStretch ? 0f : 1f);
        float conditionsL = pawn.GetConditionsForSide(poolKey + "_L");
        float conditionsR = pawn.GetConditionsForSide(poolKey + "_R");
        string leftPercent = leftCap >= 0.001f ? (leftFull / leftCap).ToStringPercent() : "0%";
        string rightPercent = rightCap >= 0.001f ? (rightFull / rightCap).ToStringPercent() : "0%";
        string totalPercent = totalBaseCap >= 0.001f ? (totalMilk / totalBaseCap).ToStringPercent() : "0%";

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("EM.PoolBreastCompactMilk".Translate(
            totalMilk.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
            totalBaseCap.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
            totalPercent,
            totalStretchCap.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
        sb.AppendLine("EM.PoolBreastCompactFlow".Translate(
            flowPair.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
        sb.AppendLine(Tab + BuildSideLine(
            "EM.PoolLeftBreast".Translate(),
            leftFull, leftCap, leftPercent, flowL,
            letdownL, pressureL, conditionsL));
        sb.AppendLine(Tab + BuildSideLine(
            "EM.PoolRightBreast".Translate(),
            rightFull, rightCap, rightPercent, flowR,
            letdownR, pressureR, conditionsR));

        if (Prefs.DevMode)
        {
            var factorLinesL = HediffComp_EqualMilkingLactating.BuildBreastEfficiencyFactorLinesForDevMode(b, multL, true, letdownL, pressureL, conditionsL);
            var factorLinesR = HediffComp_EqualMilkingLactating.BuildBreastEfficiencyFactorLinesForDevMode(b, multR, false, letdownR, pressureR, conditionsR);
            sb.AppendLine("EM.PoolBreastDevModeOnly".Translate());
            sb.AppendLine("EM.PoolLeftBreast".Translate() + "EM.PoolBreastLabelSuffix".Translate());
            foreach (string line in factorLinesL)
                sb.Append(Tab).AppendLine(line);
            sb.AppendLine("EM.PoolRightBreast".Translate() + "EM.PoolBreastLabelSuffix".Translate());
            foreach (string line in factorLinesR)
                sb.Append(Tab).AppendLine(line);
        }

        return sb.ToString().TrimEnd();
    }

    private static string BuildSideLine(TaggedString sideLabel, float full, float cap, string percent, float flow,
        float letdown, float pressure, float conditions)
    {
        string line = "EM.PoolBreastCompactSide".Translate(
            sideLabel,
            full.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
            cap.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
            percent,
            flow.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
        string note = BuildSideModNote(letdown, pressure, conditions);
        if (!string.IsNullOrEmpty(note))
            line += "EM.PoolEfficiencyFactorsBracket".Translate(note);
        return line;
    }

    /// <summary>侧向非 1.0 短注：喷乳 / 压迫 / 状态（|x-1|≥0.02）。</summary>
    private static string BuildSideModNote(float letdown, float pressure, float conditions)
    {
        var parts = new List<string>();
        void AddIf(string key, float v)
        {
            if (Mathf.Abs(v - 1f) < ModEps) return;
            parts.Add("EM.TipModItem".Translate(key.Translate(), FormatFactor(v)));
        }
        AddIf("EM.TipModLetdown", letdown);
        AddIf("EM.TipModPressure", pressure);
        AddIf("EM.TipModConditions", conditions);
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    private static string FormatFactor(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return "0";
        if (Mathf.Approximately(v, Mathf.Floor(v))) return ((int)v).ToString();
        return v <= 10f ? v.ToString("F2").TrimEnd('0').TrimEnd('.') : v.ToString("F1");
    }
}

/// <summary>在 RJW 乳房行悬停（HediffComp_SexPart.CompTipStringExtra）后追加奶池块，保证「人类乳房」等 RJW 乳房 hediff 悬停时一定显示储量/流速。</summary>
[HarmonyPatch(typeof(HediffComp_SexPart), "get_CompTipStringExtra")]
public static class HediffComp_SexPart_CompTipStringExtra_Patch
{
    [HarmonyPostfix]
    public static void Postfix(HediffComp_SexPart __instance, ref string __result)
    {
        if (__instance?.parent == null) return;
        if (__instance.Def.genitalFamily != GenitalFamily.Breasts) return;
        Hediff parent = __instance.parent;
        if (parent?.pawn == null) return;
        try
        {
            Pawn pawn = parent.pawn;
            if (pawn.CompEquallyMilkable() == null || !pawn.IsLactating()) return;
            string poolKey = pawn.GetPoolKeyForBreastHediff(parent);
            if (string.IsNullOrEmpty(poolKey)) return;
            var entries = pawn.GetPoolEntriesForBreastHediff(parent);
            if (entries.Count == 0) return;
            string sectionLabel = parent.LabelCap;
            string block = BreastPoolTooltipHelper.BuildBreastPairBlock(sectionLabel, entries, poolKey, pawn);
            if (!string.IsNullOrEmpty(block))
                __result = (__result ?? "") + "\n" + block;
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] HediffComp_SexPart CompTipStringExtra breast pool append: {ex.Message}");
        }
    }
}
