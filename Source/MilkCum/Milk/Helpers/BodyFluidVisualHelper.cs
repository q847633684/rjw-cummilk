using Cumpilation;
using Cumpilation.Bukkake;
using Cumpilation.Cumflation;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>三液体表湿度的统一读数：奶、精液（胀/覆）、妹汁；驱动 Hediff 与地图微粒。</summary>
public static class BodyFluidVisualHelper
{
    public struct Levels
    {
        public float Milk01;
        public float Cum01;
        public float GirlCum01;
        public float Max01 => Mathf.Max(Milk01, Mathf.Max(Cum01, GirlCum01));
    }

    public static Levels Read(Pawn pawn)
    {
        var l = new Levels();
        if (pawn == null || !pawn.RaceProps.Humanlike || pawn.Dead) return l;
        if (!pawn.IsAdult()) return l;

        var milk = pawn.CompMilkCumMilkable();
        if (milk != null && pawn.IsLactating())
        {
            float fill = milk.GetCombinedFill01();
            float leak = Mathf.Clamp01(milk.OverflowAccumulator / PoolModelConstants.OverflowFilthThreshold);
            l.Milk01 = Mathf.Clamp01(fill * 0.55f + leak * 0.65f);
        }

        if (pawn.health?.hediffSet != null)
        {
            var bukkake = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_BukkakeController");
            if (bukkake != null)
            {
                var h = pawn.health.hediffSet.GetFirstHediffOfDef(bukkake);
                if (h != null) l.Cum01 = Mathf.Max(l.Cum01, h.Severity);
            }
            try
            {
                var cumflation = CumflationUtility.TryGetCumflationHediff(pawn);
                if (cumflation != null)
                    l.Cum01 = Mathf.Max(l.Cum01, Mathf.Clamp01(cumflation.Severity * 0.85f));
            }
            catch { /* Cumpilation optional path */ }

            var girl = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_GirlCumController");
            if (girl == null)
                girl = DefDatabase<HediffDef>.GetNamedSilentFail("MilkCum_GirlCumWet");
            if (girl != null)
            {
                var gh = pawn.health.hediffSet.GetFirstHediffOfDef(girl);
                if (gh != null) l.GirlCum01 = Mathf.Max(l.GirlCum01, gh.Severity);
            }
        }

        l.Milk01 = Mathf.Clamp01(l.Milk01 + PulseMilk(pawn));
        l.Cum01 = Mathf.Clamp01(l.Cum01 + PulseCum(pawn));
        l.GirlCum01 = Mathf.Clamp01(l.GirlCum01 + PulseGirl(pawn));
        return l;
    }

    static float PulseMilk(Pawn pawn)
    {
        var map = pawn.Map;
        if (map == null) return 0f;
        if (!EmTransientCache.TryGetBodyFluidPulse(pawn.thingIDNumber, out var p)) return 0f;
        int now = Find.TickManager.TicksGame;
        if (now > p.milkUntilTick) return 0f;
        return p.milkAmp;
    }

    static float PulseCum(Pawn pawn)
    {
        if (!EmTransientCache.TryGetBodyFluidPulse(pawn.thingIDNumber, out var p)) return 0f;
        int now = Find.TickManager.TicksGame;
        if (now > p.cumUntilTick) return 0f;
        return p.cumAmp;
    }

    static float PulseGirl(Pawn pawn)
    {
        if (!EmTransientCache.TryGetBodyFluidPulse(pawn.thingIDNumber, out var p)) return 0f;
        int now = Find.TickManager.TicksGame;
        if (now > p.girlUntilTick) return 0f;
        return p.girlAmp;
    }

    /// <summary>做爱/上机/泵工作时的短暂挂液高亮（约 4 秒）。</summary>
    public static void PulseActivity(Pawn pawn, float milk = 0f, float cum = 0f, float girl = 0f)
    {
        if (pawn == null || !pawn.Spawned) return;
        int until = Find.TickManager.TicksGame + 240;
        EmTransientCache.SetBodyFluidPulse(pawn.thingIDNumber, milk, cum, girl, until);
        SyncFacadeHediff(pawn);
        MaybeSpawnFleck(pawn, Read(pawn));
    }

    public static void SyncFacadeHediff(Pawn pawn)
    {
        if (pawn?.health == null || MilkCumDefOf.MilkCum_BodyFluidFacade == null) return;
        if (!pawn.IsAdult()) return;
        var levels = Read(pawn);
        float max = levels.Max01;
        if (max < 0.04f)
        {
            var existing = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_BodyFluidFacade);
            if (existing != null)
                pawn.health.RemoveHediff(existing);
            return;
        }
        var h = pawn.health.GetOrAddHediff(MilkCumDefOf.MilkCum_BodyFluidFacade);
        if (h == null) return;
        h.Severity = Mathf.Clamp(max, 0.05f, 1f);
        var comp = h.TryGetComp<HediffComp_MilkCumBodyFluid>();
        comp?.SetLevels(levels);
    }

    public static void TickFacadeFor(Pawn pawn)
    {
        if (pawn == null || !pawn.IsHashIntervalTick(90)) return;
        SyncFacadeHediff(pawn);
        if (pawn.Spawned && pawn.IsHashIntervalTick(180))
            MaybeSpawnFleck(pawn, Read(pawn));
    }

    public static void MaybeSpawnFleck(Pawn pawn, Levels l)
    {
        if (pawn?.Map == null || !pawn.Spawned) return;
        Vector3 pos = pawn.DrawPos;
        if (l.Milk01 > 0.28f && Rand.Chance(0.08f * l.Milk01))
            FleckMaker.ThrowAirPuffUp(pos, pawn.Map);
        if (l.Cum01 > 0.25f && Rand.Chance(0.07f * l.Cum01))
            FleckMaker.ThrowAirPuffUp(pos + new Vector3(0.08f, 0f, -0.04f), pawn.Map);
        if (l.GirlCum01 > 0.22f && Rand.Chance(0.07f * l.GirlCum01))
            FleckMaker.ThrowAirPuffUp(pos + new Vector3(-0.06f, 0f, 0.03f), pawn.Map);
    }
}