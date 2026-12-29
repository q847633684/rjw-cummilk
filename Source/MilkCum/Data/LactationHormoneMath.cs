using System;

namespace MilkCum.Milk.Data;

/// <summary>激素层纯公式：产量倍率、回乳储备与 Severity 回落。无游戏运行态。</summary>
public static class LactationHormoneMath
{
    public const float BaseDrive = 0.5f;
    public const float SeverityCap = 3f;
    public const float SeverityAnchor = 0.5f;
    public const float SeverityFallbackHalfLifeDays = 2f;

    public static float YieldMult(float severity)
    {
        if (severity < SeverityAnchor)
        {
            float scaled = severity / SeverityAnchor;
            if (scaled < 0.1f) return 0.1f;
            if (scaled > 1f) return 1f;
            return scaled;
        }
        float mult = 1f + (severity - SeverityAnchor);
        return mult > 3.5f ? 3.5f : mult;
    }

    public static float Drive(float severity) => BaseDrive * YieldMult(severity);

    public static float DoseReserveDays(float baselineDays, float rawSeverity, float toleranceFactor, float raceMultiplier)
    {
        if (baselineDays <= 0f || rawSeverity <= 0f) return 0f;
        float tol = toleranceFactor < 0f ? 0f : toleranceFactor;
        float race = raceMultiplier < 0f ? 0f : raceMultiplier;
        return baselineDays * (rawSeverity / SeverityAnchor) * tol * race;
    }

    public static float AddSeverity(float current, float intendedDelta)
    {
        float next = current + Math.Max(0f, intendedDelta);
        if (next > SeverityCap) next = SeverityCap;
        if (next < 0f) next = 0f;
        return next;
    }

    public static bool IsEffectiveEmptying(float drainedToday, float maxFullness, float fullnessBefore, float drainedNow)
    {
        if (drainedNow <= 0f && drainedToday <= 0f) return false;
        float cap = Math.Max(0.01f, maxFullness);
        float minPresent = Math.Max(0.1f, cap * 0.1f);
        if (fullnessBefore >= minPresent && drainedNow >= fullnessBefore * 0.95f)
            return true;
        return drainedToday >= cap * 0.35f;
    }

    public static bool InsideMaintenanceWindow(int nowTick, int lastEffectiveEmptyTick, float windowDays)
    {
        if (lastEffectiveEmptyTick < 0) return false;
        int windowTicks = Math.Max(1, (int)(windowDays * 60000f));
        return nowTick >= lastEffectiveEmptyTick && nowTick - lastEffectiveEmptyTick <= windowTicks;
    }

    public static float DeclineReserve(float reserve, float elapsedDays, float stasisAccel, float inflammationMult)
    {
        if (reserve <= 0f || elapsedDays <= 0f) return Math.Max(0f, reserve);
        float rate = 1f + Math.Max(0f, stasisAccel);
        float infl = inflammationMult < 1f ? 1f : inflammationMult;
        float next = reserve - elapsedDays * rate * infl;
        return next < 0f ? 0f : next;
    }

    public static float FallSeverity(float severity, float elapsedDays, bool floorAtAnchor)
    {
        if (severity <= SeverityAnchor || elapsedDays <= 0f)
            return floorAtAnchor && severity < SeverityAnchor ? SeverityAnchor : severity;
        float factor = (float)Math.Pow(0.5, elapsedDays / SeverityFallbackHalfLifeDays);
        float next = SeverityAnchor + (severity - SeverityAnchor) * factor;
        if (floorAtAnchor && next < SeverityAnchor) next = SeverityAnchor;
        return next;
    }

    public static float MaintenanceWindowDays(bool animal, float milkIntervalDays)
    {
        if (!animal) return 1f;
        return Math.Max(1f, milkIntervalDays);
    }
}
