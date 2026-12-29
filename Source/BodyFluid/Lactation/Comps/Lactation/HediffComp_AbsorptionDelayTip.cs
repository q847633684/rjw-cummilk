using Verse;
using UnityEngine;
using System;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>吸收延迟 hediff 悬停时显示距最早一批泌乳生效的剩余时间。见 记忆库/逻辑.md。</summary>
public class HediffComp_AbsorptionDelayTip : HediffComp
{
    public override string CompTipStringExtra
    {
        get
        {
            try
            {
                if (parent?.pawn == null) return null;
                int remaining = WorldComponent_BodyFluidAbsorptionDelay.GetRemainingTicksForPawn(parent.pawn);
                if (remaining <= 0) return null;
                string timeStr = TicksToTimeString(remaining);
                return "BodyFluid.AbsorptionDelayRemaining".Translate(timeStr).Resolve();
            }
            catch (Exception ex)
            {
                Log.Warning($"[BodyFluid] HediffComp_AbsorptionDelayTip.CompTipStringExtra: {ex.Message}");
                return null;
            }
        }
    }

    /// <summary>游戏内 2500 tick = 1 小时。</summary>
    private static string TicksToTimeString(int ticks)
    {
        const int ticksPerHour = 2500;
        if (ticks < ticksPerHour)
        {
            int minutes = Mathf.Max(1, (int)(ticks * 60f / ticksPerHour));
            return "BodyFluid.AbsorptionDelayMinutes".Translate(minutes).Resolve();
        }
        float hours = ticks / (float)ticksPerHour;
        return "BodyFluid.AbsorptionDelayHours".Translate(hours.ToString("0.#")).Resolve();
    }
}

public class HediffCompProperties_AbsorptionDelayTip : HediffCompProperties
{
    public HediffCompProperties_AbsorptionDelayTip() => compClass = typeof(HediffComp_AbsorptionDelayTip);
}
