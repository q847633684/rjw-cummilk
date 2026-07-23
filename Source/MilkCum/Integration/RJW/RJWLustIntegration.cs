using System;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using MilkCum.Core;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;

namespace MilkCum.RJW;

/// <summary>哺乳/吸奶时增加 RJW 性需求 (Need_Sex.CurLevel)；泌乳期对性需求有持续小幅正向影响。</summary>
public static class RJWLustIntegration
{
    private const float SexNeedPerSuckleTick = 0.006f;
    private const float SexNeedPerBreastfeedComplete = 0.08f;

    /// <summary>他人吸奶/被哺乳：每次 SuckleFromLactatingPawn 成功时给母亲与婴儿增加一点性需求。</summary>
    public static void OnSuckleFromLactatingPawn(Pawn feeder, Pawn baby)
    {
        if (feeder == null || !ModIntegrationGates.RjwModActive) return;
        AddSexNeed(feeder, SexNeedPerSuckleTick);
        if (baby != null)
            AddSexNeed(baby, SexNeedPerSuckleTick);
        int now = Find.TickManager.TicksGame;
        LastNursedTick[feeder] = now;
        if (baby != null) LastNursedTick[baby] = now;
    }

    /// <summary>性交过程中吸奶：只加 Need_Sex，<b>不</b>写 LastNursedTick（避免房事结束再叠「哺乳后性满足」）。</summary>
    public static void OnSexSuckle(Pawn feeder, Pawn suckler)
    {
        if (feeder == null || !ModIntegrationGates.RjwModActive) return;
        AddSexNeed(feeder, SexNeedPerSuckleTick);
        if (suckler != null)
            AddSexNeed(suckler, SexNeedPerSuckleTick);
    }

    /// <summary>一次完整哺乳结束时增加性需求，并记录“刚哺乳”用于性行为额外满足。</summary>
    public static void OnBreastfeedComplete(Pawn mother, Pawn baby)
    {
        if (mother == null) return;
        if (!ModIntegrationGates.RjwModActive) return;
        // Only award "completion" bonus after a real nursing event happened recently.
        if (!WasRecentlyNursed(mother) && (baby == null || !WasRecentlyNursed(baby))) return;
        AddSexNeed(mother, SexNeedPerBreastfeedComplete);
        if (baby != null) AddSexNeed(baby, SexNeedPerBreastfeedComplete);
        int now = Find.TickManager.TicksGame;
        LastNursedTick[mother] = now;
        if (baby != null) LastNursedTick[baby] = now;
    }

    /// <summary>刚哺乳/吸奶的 tick 记录，用于性行为结束时额外满足 Need_Sex。</summary>
    public static readonly System.Collections.Generic.Dictionary<Pawn, int> LastNursedTick = new();
    private const int RecentlyNursedTicks = 2500; // ~1 小时
    public static bool WasRecentlyNursed(Pawn p)
    {
        if (p == null) return false;
        if (!LastNursedTick.TryGetValue(p, out int t)) return false;
        return Find.TickManager.TicksGame - t < RecentlyNursedTicks;
    }

    public static void AddSexNeed(Pawn pawn, float amount)
    {
        if (pawn?.needs == null || amount <= 0f) return;
        NeedDef sexDef = DefDatabase<NeedDef>.GetNamedSilentFail("Sex");
        if (sexDef == null) return;
        Need need = pawn.needs.TryGetNeed(sexDef);
        if (need == null) return;
        float cur = need.CurLevel;
        need.CurLevel = Mathf.Clamp01(cur + amount);
    }
}

[HarmonyPatch]
public static class ChildcareHelper_SuckleFromLactatingPawn_Patch
{
    static bool Prepare() => TargetMethod() != null;

    static System.Reflection.MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(ChildcareHelper), nameof(ChildcareHelper.SuckleFromLactatingPawn));
    }

    [HarmonyPrefix]
    static void Prefix(Pawn feeder, out float __state)
    {
        __state = feeder?.CompEquallyMilkable()?.breastfedAmount ?? -1f;
    }

    [HarmonyPostfix]
    static void Postfix(Pawn baby, Pawn feeder, float __state)
    {
        if (feeder == null) return;
        CompEquallyMilkable comp = feeder.CompEquallyMilkable();
        if (comp == null) return;
        if (__state >= 0f && comp.breastfedAmount <= __state + 0.0001f) return;
        RJWLustIntegration.OnSuckleFromLactatingPawn(feeder, baby);
    }
}

[HarmonyPatch]
public static class ChildcareHelper_Breastfeed_Patch
{
    static bool Prepare() => TargetMethod() != null;

    static System.Reflection.MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(ChildcareHelper), nameof(ChildcareHelper.Breastfeed));
    }

    [HarmonyPostfix]
    static void Postfix(ref Verse.AI.Toil __result, Pawn pawn, Pawn baby)
    {
        if (__result == null || pawn == null) return;
        __result.AddFinishAction(() => RJWLustIntegration.OnBreastfeedComplete(pawn, baby));
    }
}

