using RimWorld;
using UnityEngine;

namespace MilkCum.Milk.Helpers;

/// <summary>通电回冷、断电按余冷天数衰减。床边站与冻精罐共用。</summary>
public static class ColdReserveUtility
{
    public static float TickDays(float daysRemaining, bool powered, float deltaDays, float maxDays, float rechargeDaysFactor = 3f)
    {
        if (powered)
            return Mathf.Min(maxDays, daysRemaining + deltaDays * rechargeDaysFactor);
        return Mathf.Max(0f, daysRemaining - deltaDays);
    }

    public static float TickCharge01(float charge, bool powered, int deltaTicks, float chargeHours, float bufferDays)
    {
        if (deltaTicks <= 0) return charge;
        if (powered)
        {
            float chargeTicks = Mathf.Max(1f, chargeHours * GenDate.TicksPerHour);
            return Mathf.Min(1f, charge + deltaTicks / chargeTicks);
        }
        float bufferTicks = Mathf.Max(1f, bufferDays * GenDate.TicksPerDay);
        return Mathf.Max(0f, charge - deltaTicks / bufferTicks);
    }
}
