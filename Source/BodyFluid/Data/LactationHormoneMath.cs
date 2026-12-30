using System;

namespace BodyFluid.Data;

/// <summary>激素层纯公式：产量倍率、回乳储备与 Severity 回落。无游戏运行态。</summary>
public static class LactationHormoneMath
{
    public const float BaseDrive = 0.5f;
    public const float SeverityCap = 3f;
    public const float SeverityAnchor = 0.5f;
    public const float SeverityFallbackHalfLifeDays = 2f;

    public static float YieldMult(float severity)
    {
        if (!float.IsFinite(severity)) return 0.1f;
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
        if (!float.IsFinite(baselineDays) || !float.IsFinite(rawSeverity) || baselineDays <= 0f || rawSeverity <= 0f) return 0f;
        float tol = float.IsFinite(toleranceFactor) && toleranceFactor > 0f ? toleranceFactor : 0f;
        float race = float.IsFinite(raceMultiplier) && raceMultiplier > 0f ? raceMultiplier : 0f;
        return baselineDays * (rawSeverity / SeverityAnchor) * tol * race;
    }

    public static float AddSeverity(float current, float intendedDelta)
    {
        if (!float.IsFinite(current)) current = 0f;
        if (!float.IsFinite(intendedDelta)) intendedDelta = 0f;
        float next = current + Math.Max(0f, intendedDelta);
        if (next > SeverityCap) next = SeverityCap;
        if (next < 0f) next = 0f;
        return next;
    }

    public static bool IsEffectiveEmptying(float drainedToday, float maxFullness, float fullnessBefore, float drainedNow)
    {
        if (!float.IsFinite(drainedToday)) drainedToday = 0f;
        if (!float.IsFinite(maxFullness)) maxFullness = 0f;
        if (!float.IsFinite(fullnessBefore)) fullnessBefore = 0f;
        if (!float.IsFinite(drainedNow)) drainedNow = 0f;
        if (drainedNow <= 0f && drainedToday <= 0f) return false;
        float cap = Math.Max(0.01f, maxFullness);
        float minPresent = Math.Max(0.1f, cap * 0.1f);
        if (fullnessBefore >= minPresent && drainedNow >= fullnessBefore * 0.95f)
            return true;
        return drainedToday >= cap * 0.35f;
    }

    public static bool InsideMaintenanceWindow(int nowTick, int lastEffectiveEmptyTick, float windowDays)
    {
        if (lastEffectiveEmptyTick < 0 || !float.IsFinite(windowDays)) return false;
        long elapsed = (long)nowTick - lastEffectiveEmptyTick;
        if (elapsed < 0) return false;
        double windowTicks = Math.Max(1.0, (double)windowDays * 60000.0);
        return elapsed <= windowTicks;
    }

    public static float DeclineReserve(float reserve, float elapsedDays, float stasisAccel, float inflammationMult)
    {
        if (!float.IsFinite(reserve) || reserve <= 0f) return 0f;
        if (!float.IsFinite(elapsedDays) || elapsedDays <= 0f) return reserve;
        float rate = 1f + (float.IsFinite(stasisAccel) ? Math.Max(0f, stasisAccel) : 0f);
        float infl = float.IsFinite(inflammationMult) && inflammationMult >= 1f ? inflammationMult : 1f;
        float next = reserve - elapsedDays * rate * infl;
        return next < 0f ? 0f : next;
    }

    public static float FallSeverity(float severity, float elapsedDays, bool floorAtAnchor)
    {
        if (!float.IsFinite(severity)) return floorAtAnchor ? SeverityAnchor : 0f;
        if (severity <= SeverityAnchor || !float.IsFinite(elapsedDays) || elapsedDays <= 0f)
            return floorAtAnchor && severity < SeverityAnchor ? SeverityAnchor : severity;
        float factor = (float)Math.Pow(0.5, elapsedDays / SeverityFallbackHalfLifeDays);
        float next = SeverityAnchor + (severity - SeverityAnchor) * factor;
        if (floorAtAnchor && next < SeverityAnchor) next = SeverityAnchor;
        return next;
    }

    public static float MaintenanceWindowDays(bool animal, float milkIntervalDays)
    {
        if (!animal) return 1f;
        return float.IsFinite(milkIntervalDays) ? Math.Max(1f, milkIntervalDays) : 1f;
    }
}
