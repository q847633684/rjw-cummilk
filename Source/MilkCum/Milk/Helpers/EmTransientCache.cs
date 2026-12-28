using System.Collections.Generic;
using Cumpilation.Gathering;
using MilkCum.Milk.Givers;
using MilkCum.RJW;
using MilkCum.UI;
using Verse;
using MilkCum.Compat;
using MilkCum.Milk.HarmonyPatches;
using UnityEngine;

namespace MilkCum.Milk.Helpers;

/// <summary>会话级静态字典：周期修剪 + 读档/新局整表清空。</summary>
public static class EmTransientCache
{
    const int PruneIntervalTicks = 2500;
    static int _lastPruneTick = -99999;

    public struct BodyFluidPulse
    {
        public float milkAmp;
        public float cumAmp;
        public float girlAmp;
        public int milkUntilTick;
        public int cumUntilTick;
        public int girlUntilTick;
    }

    static readonly Dictionary<int, BodyFluidPulse> _bodyFluidPulse = new();

    public struct FuckMachineThrustBeat
    {
        public int lastThrustTick;
        public int periodTicks;
    }

    static readonly Dictionary<int, FuckMachineThrustBeat> _fmThrustBeat = new();

    public static void SetFuckMachineThrustBeat(int pawnId, int thrustTick, int periodTicks)
    {
        if (pawnId == 0) return;
        _fmThrustBeat[pawnId] = new FuckMachineThrustBeat
        {
            lastThrustTick = thrustTick,
            periodTicks = Mathf.Clamp(periodTicks, 20, 180)
        };
    }

    public static bool TryGetFuckMachineThrustBeat(int pawnId, out FuckMachineThrustBeat beat)
        => _fmThrustBeat.TryGetValue(pawnId, out beat);

    public static void SetBodyFluidPulse(int pawnId, float milk, float cum, float girl, int untilTick)
    {
        if (pawnId == 0) return;
        var p = _bodyFluidPulse.TryGetValue(pawnId, out var cur) ? cur : default;
        if (milk > 0f) { p.milkAmp = milk; p.milkUntilTick = untilTick; }
        if (cum > 0f) { p.cumAmp = cum; p.cumUntilTick = untilTick; }
        if (girl > 0f) { p.girlAmp = girl; p.girlUntilTick = untilTick; }
        _bodyFluidPulse[pawnId] = p;
    }

    public static bool TryGetBodyFluidPulse(int pawnId, out BodyFluidPulse pulse)
        => _bodyFluidPulse.TryGetValue(pawnId, out pulse);

    public static void PruneIfDue()
    {
        int now = Find.TickManager?.TicksGame ?? 0;
        // 读档/新开局 TicksGame 回退时强制再剪，避免 now - last 为负长期不修剪。
        if (now >= _lastPruneTick && now - _lastPruneTick < PruneIntervalTicks) return;
        _lastPruneTick = now;
        LactationSocialHelper.PruneTransientCaches(now);
        JobGiver_StealMilk.PruneTransientCaches(now);
        RjwBondageHelper.PruneTransientCaches(now);
        LactatingStateCache.PruneLactatingStateCache(now);
        RJWLustIntegration.PruneTransientCaches(now);
        DubsBadHygieneCompat.PruneTransientCaches(now);
        MilkCum.Milk.Jobs.JobDriver_KeyholderAdjustGear.PruneOrphanedActions();
        PruneByLastTick(MilkingChestDropVisualHelper.LastThrustDropTick, now, PruneIntervalTicks);
        RjwPartListCache.Prune(now);
    }

    /// <summary>新开局 / 读档：清空全部会话静态表，防止跨档串 tick 或残留 Pawn/Map 引用。</summary>
    public static void ClearAll()
    {
        _lastPruneTick = -99999;
        LactatingStateCache.ClearLactatingStateCache();
        LactationSocialHelper.ClearTransientCaches();
        JobGiver_StealMilk.ClearTransientCaches();
        RjwBondageHelper.ClearTransientCaches();
        RJWLustIntegration.ClearTransientCaches();
        DubsBadHygieneCompat.ClearTransientCaches();
        FilthProducerRegistry.Clear();
        Alert_FluidMultiplier.Culprits.Clear();
        PawnColumnWorker_ProducerRestrictions.ClearTransientCaches();
        PawnColumnWorker_MilkFullness.ClearTransientCaches();
        ListerAsync.ClearTransientCaches();
        FuckMachineRegistry.ClearTransientCaches();
        BreastPoolTooltipHelper.ClearTransientCaches();
        MilkRiskTipHelper.ClearTransientCaches();
        _bodyFluidPulse.Clear();
        _fmThrustBeat.Clear();
        PortablePumpDrawSync.ClearTransientCaches();
        OnaholeCompat.ClearTransientCaches();
        MilkCum.Milk.Jobs.JobDriver_KeyholderAdjustGear.ClearTransientCaches();
        LatexApparelVisualCache.ClearTransientCaches();
        MilkCum.Milk.Visuals.PawnRenderNode_LatexGloss.ClearCache();
        MilkCum.Milk.Comps.PawnAnatomyUtility.ClearTransientCaches();
        MilkCum.Milk.Fluids.FluidInfusionUtility.ClearTransientCaches();
        MilkingChestDropVisualHelper.ClearTransientCaches();
        RjwPartListCache.Clear();
        Window_ProducerRestrictions.ClearTransientCaches();
        NiceHealthTabDollOverlay.ClearTransientCaches();
        NiceHealthTabQuickMenu.ClearTransientCaches();
        SexXRayStateTracker.ClearTransientCaches();
        XRayV2Renderer.ClearTransientCaches();
        AnatomyXRayCanvas.ClearTransientCaches();
    }

    /// <summary>按「记录 tick」清理：now - value &gt;= maxAge 则删；now &lt; value 视为回退亦删。</summary>
    public static void PruneByLastTick(Dictionary<int, int> dict, int now, int maxAge)
    {
        if (dict == null || dict.Count == 0) return;
        List<int> stale = null;
        foreach (var kv in dict)
        {
            if (now < kv.Value || now - kv.Value >= maxAge)
            {
                stale ??= new List<int>();
                stale.Add(kv.Key);
            }
        }
        if (stale == null) return;
        for (int i = 0; i < stale.Count; i++)
            dict.Remove(stale[i]);
    }
}
