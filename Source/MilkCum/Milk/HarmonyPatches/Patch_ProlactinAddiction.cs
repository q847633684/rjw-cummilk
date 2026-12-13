using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Defs;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>设计原则 1：耐受/成瘾交给原版。本补丁仅挂接服用催乳剂后的激素层逻辑（移除刚加的 Lactating、入队延迟、写入 Severity 与 U）；成瘾判定与概率、耐受增减由原版 ChemicalDef + CompProperties_Drug + outcomeDoers/SeverityPerDay 驱动，此处不手写。</summary>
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
            Verse.Log.Warning($"[MilkCum] ProlactinAddictionPatch.ApplyIfPossible failed (ingestion postfix skipped): {ex.Message}");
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
                if (c is HediffComp_MilkCumLactating lc)
                {
                    lc.ClearPendingDrugMerge();
                    lc.MarkExistedBeforeIngest();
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
                && tolGiver.hediffDef == MilkCumDefOf.MilkCum_Prolactin_Tolerance
                && pawn?.health?.hediffSet != null)
            {
                float geneMult = pawn.GetProlactinToleranceGainGeneMultiplier();
                if (geneMult < 0.999f)
                {
                    var tol = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_Prolactin_Tolerance);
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
            float tBefore = MilkCumSettings.GetProlactinTolerance(pawn);
            // 与耐受退回同口径：多份吞服时乘 ingestedCount
            float rawSeverity = giveHediff.severity * Mathf.Max(1, ingestedCount);

            // 已在泌乳时再次注射：直接生效，不走吸收延迟。U 只在此处加一次。
            HediffComp_MilkCumLactating lactComp = null;
            if (hediff.comps != null)
                foreach (var c in hediff.comps)
                    if (c is HediffComp_MilkCumLactating lc) { lactComp = lc; break; }
            bool ignoreTolerance = giveHediff.toleranceChemical == null;
            var drugExt = MilkCumLactatingDrugExtension.Get(ingested?.def);
            float baselineDays = drugExt?.ResolvedBaseline(MilkCumSettings.baselineMilkDurationDays)
                ?? MilkCumSettings.baselineMilkDurationDays;
            bool marksInduced = drugExt?.marksDrugInduced ?? true;
            bool appliesBurden = drugExt?.appliesDrugLactationBurden ?? true;
            float highMoodTh = drugExt?.ResolvedHighMoodThreshold() ?? 2f;
            float gainPct = drugExt?.ResolvedLactatingGainCapModPercent(MilkCumSettings.lactatingGainCapModPercent)
                ?? MilkCumSettings.lactatingGainCapModPercent;
            bool skipDelay = drugExt?.skipAbsorptionDelay ?? false;
            float delayFactor = drugExt?.ResolvedAbsorptionDelayFactor() ?? 1f;

            if (lactComp != null && lactComp.ConsumeExistedBeforeIngest())
            {
                float deltaU = MilkCumSettings.ComputeDoseReserveDays(pawn, rawSeverity, tBefore, ignoreTolerance, baselineDays);
                lactComp.ApplyExistingDose(rawSeverity, deltaU, marksInduced, appliesBurden, gainPct);
                WorldComponent_MilkCumAbsorptionDelay.ApplyProlactinMoodEffects(pawn, rawSeverity, highMoodTh);
                return;
            }

            // 吸收延迟：先移除刚加的 Lactating，到点时再挂并写入 Severity 与 U（药可跳过延迟）。
            pawn.health.RemoveHediff(hediff);
            var world = Find.World;
            var delayComp = world?.GetComponent<WorldComponent_MilkCumAbsorptionDelay>();
            if (!skipDelay && delayComp != null)
            {
                int delayTicks = WorldComponent_MilkCumAbsorptionDelay.GetAbsorptionDelayTicks(pawn, delayFactor);
                int endTick = Find.TickManager.TicksGame + delayTicks;
                delayComp.ScheduleLactating(
                    pawn, rawSeverity, endTick, tBefore, ignoreTolerance, baselineDays,
                    marksInduced, appliesBurden, highMoodTh, gainPct);
            }
            else
            {
                float deltaU = MilkCumSettings.ComputeDoseReserveDays(pawn, rawSeverity, tBefore, ignoreTolerance, baselineDays);
                var reapply = pawn.health.GetOrAddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart()) as HediffWithComps;
                if (reapply?.comps != null)
                    foreach (var c in reapply.comps)
                        if (c is HediffComp_MilkCumLactating comp)
                        {
                            comp.ApplySettledDose(
                                rawSeverity, deltaU, newlyCreated: !comp.ReserveInitialized,
                                marksInduced, appliesBurden, gainPct);
                            break;
                        }
                WorldComponent_MilkCumAbsorptionDelay.ApplyProlactinMoodEffects(pawn, rawSeverity, highMoodTh);
            }
        }
        finally
        {
            if (enteredLactatingScope)
                DrugMergeIngestionScope.Exit();
        }
    }
}
