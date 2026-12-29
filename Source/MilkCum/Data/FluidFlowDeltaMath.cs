using System;

namespace MilkCum.Milk.Data;

/// <summary>单个腔室/乳房的实时液量差分流向状态（纯数学，无 Unity/Verse 依赖）。</summary>
public struct FluidFlowChannelState
{
    public float LastMl;
    public bool Initialized;
    /// <summary>+1 = 流入，-1 = 流出，0 = 静止。</summary>
    public sbyte Direction;
    /// <summary>流强 [0, 1]，在 holdSeconds 内平滑衰减。</summary>
    public float Intensity01;
    public float LastEventTimeSec;
}

/// <summary>
/// 基于实时体积变化 dV/dt 的流入/流出双模检测器。
/// </summary>
public static class FluidFlowDeltaMath
{
    public static sbyte UpdateFlow(
        ref FluidFlowChannelState state,
        float currentMl,
        float nowSec,
        float holdSeconds = 2.0f,
        float minDeltaMl = 0.05f)
    {
        if (!state.Initialized)
        {
            state.LastMl = currentMl;
            state.Initialized = true;
            state.Direction = 0;
            state.Intensity01 = 0f;
            state.LastEventTimeSec = nowSec;
            return 0;
        }

        float delta = currentMl - state.LastMl;
        if (delta >= minDeltaMl)
        {
            state.Direction = 1;
            state.LastEventTimeSec = nowSec;
            state.Intensity01 = Math.Clamp(0.45f + delta / 25f, 0f, 1f);
            state.LastMl = currentMl;
            return 1;
        }
        if (delta <= -minDeltaMl)
        {
            state.Direction = -1;
            state.LastEventTimeSec = nowSec;
            state.Intensity01 = Math.Clamp(0.45f + (-delta) / 25f, 0f, 1f);
            state.LastMl = currentMl;
            return -1;
        }

        float elapsed = Math.Max(0f, nowSec - state.LastEventTimeSec);
        if (state.Direction != 0 && holdSeconds > 0.001f && elapsed < holdSeconds)
        {
            float decay = 1f - elapsed / holdSeconds;
            state.Intensity01 = Math.Clamp(state.Intensity01, 0f, 1f) * decay;
            if (state.Intensity01 > 0.02f)
                return state.Direction;
        }

        state.Direction = 0;
        state.Intensity01 = 0f;
        return 0;
    }

    /// <summary>射精脉冲总时长（秒），随单次射精量在 3.2s..6.5s 之间平滑伸缩。</summary>
    public static float ComputeBurstDurationSec(float amountMl)
    {
        float clamped = Math.Clamp(amountMl, 0f, 300f);
        return Math.Clamp(3.2f + (clamped / 120f) * 2.2f, 3.2f, 6.5f);
    }

    /// <summary>单次射精内的节奏性喷射脉冲强弱 [0, 1]（3..5 次搏动，首波最强随后衰减）。</summary>
    public static float ComputeSpurtPulse01(float progress01, float amountMl)
    {
        if (progress01 <= 0f || progress01 >= 1f) return 0f;
        int spurts = amountMl >= 60f ? 5 : (amountMl >= 20f ? 4 : 3);
        float phase = progress01 * spurts;
        float wave = (float)Math.Sin(phase * Math.PI);
        if (wave <= 0f) return 0f;
        float sharp = wave * wave;
        float env = 1f - 0.55f * progress01;
        return Math.Clamp(sharp * env, 0f, 1f);
    }

    /// <summary>液位在射精爆发期内的平滑上升系数（ease-out 0→1，配合脉冲感）。</summary>
    public static float ComputeSmoothFill01(float progress01)
    {
        if (progress01 <= 0f) return 0f;
        if (progress01 >= 1f) return 1f;
        float inv = 1f - progress01;
        return Math.Clamp(1f - inv * inv * inv, 0f, 1f);
    }
}
