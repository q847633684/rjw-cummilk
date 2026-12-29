using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>性爱机抽插节拍：活塞/软管与身上挂液闪动同一拍，非匀速计时器。</summary>
public static class FuckMachineThrustVisualHelper
{
    const int IdleLingerTicks = 8;

    /// <summary>一次抽插：同步活塞行程并闪动已有挂液。</summary>
    public static void NotifyThrustBeat(Pawn pawn, int periodTicks)
    {
        if (pawn == null || !pawn.Spawned || !pawn.RaceProps.Humanlike) return;
        int period = Mathf.Clamp(periodTicks, 20, 180);
        EmTransientCache.SetFuckMachineThrustBeat(pawn.thingIDNumber, Find.TickManager.TicksGame, period);
        BodyFluidVisualHelper.PulseActivityRemindExisting(pawn);
    }

    /// <summary>0～1 单程行程（抽出一拍内伸出再收回）；无近期节拍则 false、驻留 0。</summary>
    public static bool TryGetStroke01(Pawn pawn, out float stroke01)
    {
        stroke01 = 0f;
        if (pawn == null) return false;
        if (!EmTransientCache.TryGetFuckMachineThrustBeat(pawn.thingIDNumber, out var beat)) return false;
        int now = Find.TickManager.TicksGame;
        int elapsed = now - beat.lastThrustTick;
        int period = Mathf.Max(20, beat.periodTicks);
        if (elapsed < 0 || elapsed > period + IdleLingerTicks) return false;
        float t = Mathf.Clamp01(elapsed / (float)period);
        stroke01 = Mathf.Sin(t * Mathf.PI);
        return true;
    }

    /// <summary>挂液闪动：有抽插节拍时跟行程，否则 null 走原匀速闪动。</summary>
    public static bool TryGetThrustFlicker01(Pawn pawn, out float flicker01)
    {
        flicker01 = 0f;
        if (!TryGetStroke01(pawn, out float stroke)) return false;
        flicker01 = 0.22f + 0.78f * stroke;
        return true;
    }

    /// <summary>软管摆动相位（与电动台 progress 同思路：beat × 2π）。</summary>
    public static float HoseWigglePhase(Pawn pawn, int machineThingId)
    {
        if (TryGetStroke01(pawn, out float stroke) && stroke > 0.001f)
        {
            if (EmTransientCache.TryGetFuckMachineThrustBeat(pawn.thingIDNumber, out var beat))
            {
                int elapsed = Find.TickManager.TicksGame - beat.lastThrustTick;
                float beatIndex = elapsed / (float)Mathf.Max(20, beat.periodTicks);
                return beatIndex * Mathf.PI * 2f + machineThingId * 0.03f;
            }
        }
        return machineThingId * 0.01f;
    }
}