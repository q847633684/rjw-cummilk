using Cumpilation;
using Cumpilation.Bukkake;
using Cumpilation.Cumflation;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>三液体表湿度的统一读数：奶、精液（胀/覆）、潮吹液；驱动 Hediff 与地图微粒。</summary>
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
        var l = ReadBase(pawn);
        l.Milk01 = Mathf.Clamp01(l.Milk01 + PulseMilk(pawn));
        l.Cum01 = Mathf.Clamp01(l.Cum01 + PulseCum(pawn));
        l.GirlCum01 = Mathf.Clamp01(l.GirlCum01 + PulseGirl(pawn));
        return l;
    }

    /// <summary>不含活动脉冲的挂液读数。</summary>
    public static Levels ReadBase(Pawn pawn) => CollectBaseLevels(pawn);

    static Levels CollectBaseLevels(Pawn pawn)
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
            var bukkake = BukkakeCtrlDef;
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

            var girl = GirlCumCtrlDef;
            if (girl != null)
            {
                var gh = pawn.health.hediffSet.GetFirstHediffOfDef(girl);
                if (gh != null) l.GirlCum01 = Mathf.Max(l.GirlCum01, gh.Severity);
            }
        }

        return l;
    }

    static float PulseMilk(Pawn pawn) => PulseChannel(pawn, 0);
    static float PulseCum(Pawn pawn) => PulseChannel(pawn, 1);
    static float PulseGirl(Pawn pawn) => PulseChannel(pawn, 2);

    static float PulseChannel(Pawn pawn, int channel)
    {
        if (pawn.Map == null && channel == 0) return 0f;
        if (!EmTransientCache.TryGetBodyFluidPulse(pawn.thingIDNumber, out var p)) return 0f;
        int now = Find.TickManager.TicksGame;
        float amp;
        int until;
        switch (channel)
        {
            case 0:
                until = p.milkUntilTick;
                amp = p.milkAmp;
                break;
            case 1:
                until = p.cumUntilTick;
                amp = p.cumAmp;
                break;
            default:
                until = p.girlUntilTick;
                amp = p.girlAmp;
                break;
        }

        if (now > until || amp <= 0f) return 0f;
        return amp * ActivityFlicker01(pawn, now);
    }

    static HediffDef _bukkakeCtrlDef;
    static bool _bukkakeCtrlResolved;
    static HediffDef _girlCumCtrlDef;
    static bool _girlCumCtrlResolved;

    static HediffDef BukkakeCtrlDef
    {
        get
        {
            if (!_bukkakeCtrlResolved)
            {
                _bukkakeCtrlDef = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_BukkakeController");
                _bukkakeCtrlResolved = true;
            }
            return _bukkakeCtrlDef;
        }
    }

    static HediffDef GirlCumCtrlDef
    {
        get
        {
            if (!_girlCumCtrlResolved)
            {
                _girlCumCtrlDef = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_GirlcumkakeController");
                _girlCumCtrlResolved = true;
            }
            return _girlCumCtrlDef;
        }
    }

    /// <summary>活动脉冲下的 0～1 闪动系数（用于地图叠层 alpha）。</summary>
    public static float ActivityFlash01(Pawn pawn)
    {
        if (pawn == null) return 0f;
        if (!EmTransientCache.TryGetBodyFluidPulse(pawn.thingIDNumber, out var p)) return 0f;
        int now = Find.TickManager.TicksGame;
        bool active = now <= p.milkUntilTick && p.milkAmp > 0f
                      || now <= p.cumUntilTick && p.cumAmp > 0f
                      || now <= p.girlUntilTick && p.girlAmp > 0f;
        return active ? ActivityFlicker01(pawn, now) : 0f;
    }

    static float ActivityFlicker01(Pawn pawn, int now)
    {
        if (FuckMachineThrustVisualHelper.TryGetThrustFlicker01(pawn, out float thrustFlicker))
            return thrustFlicker;
        return 0.5f + 0.5f * Mathf.Sin((now + pawn.thingIDNumber) * 0.28f);
    }

    /// <summary>活动脉冲下的胸前/腹股挂液水平甩动偏移（乘 activityFlash）。</summary>
    public static Vector3 ActivitySwayOffset(Pawn pawn, float activityFlash01)
    {
        if (pawn == null || activityFlash01 <= 0f) return Vector3.zero;
        float amp = activityFlash01 * 0.026f;
        if (FuckMachineThrustVisualHelper.TryGetStroke01(pawn, out float stroke))
        {
            float side = stroke * Mathf.PI * 2f + pawn.thingIDNumber * 0.17f;
            return new Vector3(Mathf.Sin(side) * amp, 0f, Mathf.Cos(side * 0.85f) * amp * 0.65f);
        }
        int now = Find.TickManager.TicksGame;
        float phase = (now + pawn.thingIDNumber) * 0.24f;
        return new Vector3(Mathf.Sin(phase) * amp, 0f, Mathf.Cos(phase * 0.85f) * amp * 0.65f);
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

    /// <summary>器械使用中：身上已有奶/精液/潮吹液再闪一下（不增加挂液 Severity 来源）。</summary>
    public static void PulseActivityRemindExisting(Pawn pawn)
    {
        if (pawn == null || !pawn.Spawned || !pawn.IsAdult()) return;
        var b = ReadBase(pawn);
        float milk = b.Milk01 > 0.06f ? Mathf.Clamp(b.Milk01 * 0.3f, 0.07f, 0.32f) : 0f;
        float cum = b.Cum01 > 0.06f ? Mathf.Clamp(b.Cum01 * 0.3f, 0.07f, 0.32f) : 0f;
        float girl = b.GirlCum01 > 0.06f ? Mathf.Clamp(b.GirlCum01 * 0.3f, 0.07f, 0.32f) : 0f;
        if (milk + cum + girl < 0.01f) return;
        PulseActivity(pawn, milk, cum, girl);
    }

    /// <summary>身上已有奶/精液再闪一下（不含潮吹液）。</summary>
    public static void PulseActivityRemindExistingMilkCum(Pawn pawn)
    {
        if (pawn == null || !pawn.Spawned || !pawn.IsAdult()) return;
        var b = ReadBase(pawn);
        float milk = b.Milk01 > 0.06f ? Mathf.Clamp(b.Milk01 * 0.3f, 0.07f, 0.32f) : 0f;
        float cum = b.Cum01 > 0.06f ? Mathf.Clamp(b.Cum01 * 0.3f, 0.07f, 0.32f) : 0f;
        if (milk + cum < 0.01f) return;
        PulseActivity(pawn, milk, cum, 0f);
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

    public static void TickFacadeFor(Pawn pawn, int delta)
    {
        if (pawn == null || !pawn.IsHashIntervalTick(90, delta)) return;
        SyncFacadeHediff(pawn);
        if (pawn.Spawned && pawn.IsHashIntervalTick(180, delta))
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