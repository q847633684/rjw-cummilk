using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>设计原则 1：耐受/成瘾交给原版。本补丁仅挂接服用催乳剂后的「水池模型」逻辑（移除刚加的 Lactating、入队延迟、AddFromDrug）；成瘾判定与概率、耐受增减由原版 ChemicalDef + CompProperties_Drug + outcomeDoers/SeverityPerDay 驱动，此处不手写。</summary>
public static class ProlactinAddictionPatch
{
    public static void ApplyIfPossible(HarmonyLib.Harmony harmony)
    {
        try
        {
            var prefix = typeof(ProlactinAddictionPatch).GetMethod(nameof(DoIngestionOutcome_Prefix), BindingFlags.Public | BindingFlags.Static);
            var postfix = typeof(ProlactinAddictionPatch).GetMethod(nameof(DoIngestionOutcome_Postfix), BindingFlags.Public | BindingFlags.Static);
            if (postfix == null) return;

            // Harmony 只能补到声明该方法的类型，不能补子类 override；故只 patch 基类 IngestionOutcomeDoer.DoIngestionOutcome。
            var method = AccessTools.Method(typeof(IngestionOutcomeDoer), nameof(IngestionOutcomeDoer.DoIngestionOutcome),
                new[] { typeof(Pawn), typeof(Thing), typeof(int) });
            if (method == null)
                return;
            harmony.Patch(method,
                prefix: prefix != null ? new HarmonyLib.HarmonyMethod(prefix) : null,
                postfix: new HarmonyLib.HarmonyMethod(postfix));
        }
        catch (System.Exception ex)
        {
            Verse.Log.Warning($"[EqualMilking] ProlactinAddictionPatch.ApplyIfPossible failed (ingestion postfix skipped): {ex.Message}");
        }
    }

    /// <summary>Lactating GiveHediff 前：清旧 pending，并打开吞服合并记录窗口。</summary>
    public static void DoIngestionOutcome_Prefix(IngestionOutcomeDoer __instance, Pawn pawn)
    {
        if (__instance is not IngestionOutcomeDoer_GiveHediff give || give.hediffDef != HediffDefOf.Lactating)
            return;
        if (pawn?.health?.hediffSet != null
            && pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) is HediffWithComps existing
            && existing.comps != null)
        {
            foreach (var c in existing.comps)
                if (c is HediffComp_EqualMilkingLactating lc)
                {
                    lc.ClearPendingDrugMerge();
                    break;
                }
        }
        DrugMergeIngestionScope.Enter();
    }

    public static void DoIngestionOutcome_Postfix(IngestionOutcomeDoer __instance, Pawn pawn, Thing ingested, int ingestedCount)
    {
        bool enteredLactatingScope = __instance is IngestionOutcomeDoer_GiveHediff gh
            && gh.hediffDef == HediffDefOf.Lactating;
        try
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
            // TryMergeWith 已按 actualMergedSeverity 进水；此处用 targetΔs−actual 校正，且 L 不低于补药前 lBefore。
            HediffComp_EqualMilkingLactating lactComp = null;
            if (hediff.comps != null)
                foreach (var c in hediff.comps)
                    if (c is HediffComp_EqualMilkingLactating lc) { lactComp = lc; break; }
            if (lactComp != null && lactComp.CurrentLactationAmount > PoolModelConstants.LactationEndEpsilon)
            {
                float deltaS = rawSeverity * EqualMilkingSettings.GetProlactinToleranceFactor(tBefore) * EqualMilkingSettings.GetRaceDrugDeltaSMultiplier(pawn);
                // 有刚发生的合并：按 actual 校正；否则视为 L 侧尚未进水，整份 Δs 补入
                if (!lactComp.TryConsumePendingDrugMerge(out float actualMerged, out float lBefore))
                {
                    actualMerged = 0f;
                    lBefore = lactComp.CurrentLactationAmount;
                }
                float correction = LactationAmountMath.DrugCorrectionDeltaS(deltaS, actualMerged);
                lactComp.AddFromDrug(correction);
                lactComp.EnsureLactationAtLeast(lBefore);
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
        finally
        {
            if (enteredLactatingScope)
                DrugMergeIngestionScope.Exit();
        }
    }
}
