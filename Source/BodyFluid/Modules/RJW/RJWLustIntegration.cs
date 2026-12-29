using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using BodyFluid.Core;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>哺乳/吸奶时增加 RJW 性需求 (Need_Sex.CurLevel)；泌乳期对性需求有持续小幅正向影响。</summary>
public static class RJWLustIntegration
{
    private const float SexNeedPerSuckleTick = 0.006f;
    private const float SexNeedPerBreastfeedComplete = 0.08f;
    private const float SexNeedLactatingBonusPerInterval = 0.004f;

    /// <summary>他人吸奶/被哺乳：仅双方均为成年人时增加性需求，婴儿亲喂不触发。</summary>
    public static void OnSuckleFromLactatingPawn(Pawn feeder, Pawn baby)
    {
        if (feeder == null || baby == null || !BodyFluidSettings.rjwLustFromNursingEnabled) return;
        if (!baby.IsAdult()) return;
        AddSexNeed(feeder, SexNeedPerSuckleTick);
        AddSexNeed(baby, SexNeedPerSuckleTick);
    }

    /// <summary>一次完整哺乳结束时增加性需求，并记录“刚哺乳”用于性行为额外满足（仅成年人互喂）。</summary>
    public static void OnBreastfeedComplete(Pawn mother, Pawn baby)
    {
        if (mother == null || baby == null || !baby.IsAdult()) return;
        if (BodyFluidSettings.rjwLustFromNursingEnabled)
        {
            AddSexNeed(mother, SexNeedPerBreastfeedComplete);
            AddSexNeed(baby, SexNeedPerBreastfeedComplete);
        }
        if (BodyFluidSettings.rjwSexSatisfactionAfterNursingEnabled)
        {
            int now = Find.TickManager.TicksGame;
            LastNursedTick[mother.thingIDNumber] = now;
            LastNursedTick[baby.thingIDNumber] = now;
        }
    }

    /// <summary>刚哺乳/吸奶的 tick（键为 thingIDNumber，避免持有已销毁 Pawn）。</summary>
    static readonly Dictionary<int, int> LastNursedTick = new();
    private const int RecentlyNursedTicks = 2500; // ~1 小时
    static int _lastPruneTick = -99999;

    public static bool WasRecentlyNursed(Pawn p)
    {
        if (p == null) return false;
        PruneExpiredIfDue();
        if (!LastNursedTick.TryGetValue(p.thingIDNumber, out int t)) return false;
        int now = Find.TickManager.TicksGame;
        return now >= t && now - t < RecentlyNursedTicks;
    }

    internal static void ClearTransientCaches()
    {
        LastNursedTick.Clear();
        _lastPruneTick = -99999;
    }

    internal static void PruneTransientCaches(int now)
        => EmTransientCache.PruneByLastTick(LastNursedTick, now, RecentlyNursedTicks * 2);

    static void PruneExpiredIfDue()
    {
        int now = Find.TickManager.TicksGame;
        if (now >= _lastPruneTick && now - _lastPruneTick < 2500) return;
        _lastPruneTick = now;
        PruneTransientCaches(now);
    }

    static NeedDef _sexNeedDef;
    static bool _sexNeedResolved;

    static NeedDef SexNeedDef
    {
        get
        {
            if (!_sexNeedResolved)
            {
                _sexNeedDef = DefDatabase<NeedDef>.GetNamedSilentFail("Sex");
                _sexNeedResolved = true;
            }
            return _sexNeedDef;
        }
    }

    /// <summary>调整 Need_Sex：正=满足，负=加剧饥渴/发情（RJW：1 满足、0 饥渴）。</summary>
    public static void AddSexNeed(Pawn pawn, float amount)
    {
        if (pawn?.needs == null || amount == 0f) return;
        NeedDef sexDef = SexNeedDef;
        if (sexDef == null) return;
        Need need = pawn.needs.TryGetNeed(sexDef);
        if (need == null) return;
        float cur = need.CurLevel;
        need.CurLevel = Mathf.Clamp01(cur + amount);
    }

    /// <summary>泌乳期时每 NeedInterval 给性需求加一点（减缓衰减/略提升）。</summary>
    public static void ApplyLactatingSexNeedBonus(Pawn pawn, Need need)
    {
        if (pawn == null || need == null || !BodyFluidSettings.rjwSexNeedLactatingBonusEnabled || !pawn.IsInLactatingState()) return;
        float cur = need.CurLevel;
        need.CurLevel = Mathf.Clamp01(cur + SexNeedLactatingBonusPerInterval);
    }
}

[HarmonyPatch(typeof(ChildcareHelper), nameof(ChildcareHelper.SuckleFromLactatingPawn))]
public static class ChildcareHelper_SuckleFromLactatingPawn_Patch
{
    [HarmonyPostfix]
    static void Postfix(bool __result, Pawn baby, Pawn feeder)
    {
        if (!__result || feeder == null) return;
        RJWLustIntegration.OnSuckleFromLactatingPawn(feeder, baby);
    }
}

[HarmonyPatch(typeof(ChildcareHelper), nameof(ChildcareHelper.Breastfeed))]
public static class ChildcareHelper_Breastfeed_Patch
{
    [HarmonyPostfix]
    static void Postfix(ref Verse.AI.Toil __result, Pawn pawn, Pawn baby)
    {
        if (__result == null || pawn == null) return;
        __result.AddFinishAction(() => RJWLustIntegration.OnBreastfeedComplete(pawn, baby));
    }
}

[HarmonyPatch]
public static class Need_Sex_NeedInterval_Patch
{
    static System.Reflection.MethodBase TargetMethod()
    {
        // RJW 程序集类型，保留反射
        return AccessTools.Method(AccessTools.TypeByName("rjw.Need_Sex"), "NeedInterval");
    }

    /// <summary>RJW 未加载或 Need_Sex.NeedInterval 不存在时静默跳过补丁。</summary>
    static bool Prepare() => TargetMethod() != null;

    [HarmonyPostfix]
    static void Postfix(Need __instance)
    {
        if (__instance?.pawn == null) return;
        RJWLustIntegration.ApplyLactatingSexNeedBonus(__instance.pawn, __instance);
    }
}
