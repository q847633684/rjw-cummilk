using System;
using System.Collections.Generic;

namespace MilkCum.Milk.Data;

/// <summary>X-Ray 与 Nice Health Tab 纸娃娃的图层槽位（支持第三方 XML + PNG 扩展）。</summary>
public enum XRayOverlaySlot : byte
{
    PelvisBase = 0,
    WombFetus = 1,
    WombOvum = 2,
    WombDevice = 3,
    WombParasite = 4,
    BladderDevice = 5,
    RectumDevice = 6,
    MammaryDetail = 7,
    DollOuter = 8,
    DollOrgan = 9,
    MammaryFront = 10,
    HeadOral = 11,
}

/// <summary>图层性别筛选。</summary>
public enum XRayOverlaySexFilter : byte
{
    Any = 0,
    FemaleOnly = 1,
    MaleOnly = 2,
}

/// <summary>
/// XRayOverlayDef 纯匹配与排版算法（无 RimWorld/Unity 运行时依赖，供 MilkCum.Tests 直接单测）。
/// </summary>
public static class XRayOverlayMatchMath
{
    public static bool MatchesSex(XRayOverlaySexFilter filter, bool isMale)
    {
        return filter switch
        {
            XRayOverlaySexFilter.FemaleOnly => !isMale,
            XRayOverlaySexFilter.MaleOnly => isMale,
            _ => true,
        };
    }

    public static bool MatchesProgress(float progress01, float minProgress, float maxProgress)
    {
        if (minProgress >= 0f && progress01 < minProgress)
            return false;
        if (maxProgress <= 1.5f && progress01 > maxProgress)
            return false;
        return true;
    }

    public static bool MatchesStringList(IReadOnlyList<string> allowList, string actual)
    {
        if (allowList == null || allowList.Count == 0)
            return true;
        if (string.IsNullOrEmpty(actual))
            return false;
        for (int i = 0; i < allowList.Count; i++)
        {
            string entry = allowList[i];
            if (!string.IsNullOrEmpty(entry) && string.Equals(entry, actual, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static bool MatchesMultiCount(int multiCount, int minMultiCount, int maxMultiCount)
    {
        if (minMultiCount > 0 && multiCount < minMultiCount)
            return false;
        if (maxMultiCount > 0 && multiCount > maxMultiCount)
            return false;
        return true;
    }

    public static int ComputeAnimFrameIndex(int frameCount, float fps, float realtimeSeconds, bool pingPong = false)
    {
        if (frameCount <= 1 || fps <= 0.001f)
            return 0;
        double rawD = Math.Floor(Math.Max(0.0, realtimeSeconds * fps));
        if (!pingPong)
        {
            int raw = (int)(rawD % frameCount);
            return raw < 0 ? 0 : raw;
        }
        int period = (frameCount - 1) * 2;
        int step = (int)(rawD % period);
        if (step < 0) step = 0;
        return step < frameCount ? step : period - step;
    }

    public static int ComputeSpecificityScore(bool hasRace, bool hasXenotype, bool hasHediff, bool hasGene, int priority)
    {
        return ComputeSpecificityScore(hasRace, hasXenotype, hasHediff, hasGene, false, false, priority);
    }

    public static int ComputeSpecificityScore(
        bool hasRace,
        bool hasXenotype,
        bool hasHediff,
        bool hasGene,
        bool hasBuilding,
        bool hasMultiBounds,
        int priority)
    {
        return (hasXenotype ? 40 : 0)
            + (hasRace ? 30 : 0)
            + (hasBuilding ? 25 : 0)
            + (hasHediff ? 20 : 0)
            + (hasGene ? 15 : 0)
            + (hasMultiBounds ? 10 : 0)
            + priority;
    }

    public static float ComputeProgressScale(float progress01, bool scaleWithProgress, float minScale, float maxScale)
    {
        if (!scaleWithProgress)
            return 1f;
        float t = progress01 < 0f ? 0f : (progress01 > 1f ? 1f : progress01);
        return minScale + (maxScale - minScale) * t;
    }

    /// <summary>
    /// 按当前帧腔室 Mask 归一化包围盒（top-down UV）自动锚定中心并自适应尺寸，防止多档扩张后叠层偏离腔室被裁空。
    /// </summary>
    public static void ComputeClipAnchoredPlacement(
        float cavMinU,
        float cavMinVTop,
        float cavMaxU,
        float cavMaxVTop,
        float scale,
        float offsetU,
        float offsetV,
        out float outCenterU,
        out float outCenterVTop,
        out float outUvW,
        out float outUvH)
    {
        float cavW = Math.Max(0.01f, cavMaxU - cavMinU);
        float cavH = Math.Max(0.01f, cavMaxVTop - cavMinVTop);
        outCenterU = (cavMinU + cavMaxU) * 0.5f + offsetU;
        outCenterVTop = (cavMinVTop + cavMaxVTop) * 0.5f + offsetV;
        float s = scale < 0.05f ? 0.05f : scale;
        float fit = Math.Min(cavW, cavH);
        float target = fit * s;
        outUvW = Math.Min(cavW * 1.05f, Math.Max(target, cavW * s * 0.88f));
        outUvH = Math.Min(cavH * 1.05f, Math.Max(target, cavH * s * 0.88f));
    }

    public static void ComputeMultiInstanceOffset(
        int index,
        int totalCount,
        float spreadX,
        float spreadY,
        out float dx,
        out float dy)
    {
        if (totalCount <= 1)
        {
            dx = 0f;
            dy = 0f;
            return;
        }
        if (totalCount == 2)
        {
            float sign = index == 0 ? -1f : 1f;
            dx = sign * spreadX * 0.5f;
            dy = sign * spreadY * 0.25f;
            return;
        }
        double angle = (Math.PI * 2.0 * index) / totalCount - Math.PI * 0.5;
        dx = (float)Math.Cos(angle) * spreadX;
        dy = (float)Math.Sin(angle) * spreadY;
    }

    public static float ComputePulseAlpha(float baseAlpha, float pulseSpeed, float pulseAmplitude, float realtimeSeconds)
    {
        float alpha = baseAlpha;
        if (pulseSpeed > 0.001f && pulseAmplitude > 0.0001f)
            alpha += (float)Math.Sin(realtimeSeconds * pulseSpeed) * pulseAmplitude;
        if (alpha < 0f) return 0f;
        if (alpha > 1f) return 1f;
        return alpha;
    }

    public static float ComputeCycleTimelinePos01(string stageName, float stageProgress01)
    {
        float p = stageProgress01 < 0f ? 0f : (stageProgress01 > 1f ? 1f : stageProgress01);
        if (string.IsNullOrEmpty(stageName))
            return p;

        if (string.Equals(stageName, "Bleeding", StringComparison.OrdinalIgnoreCase))
            return 0.00f + 0.18f * p;
        if (string.Equals(stageName, "Follicular", StringComparison.OrdinalIgnoreCase))
            return 0.18f + 0.32f * p;
        if (string.Equals(stageName, "Ovulatory", StringComparison.OrdinalIgnoreCase))
            return 0.50f + 0.12f * p;
        if (string.Equals(stageName, "Luteal", StringComparison.OrdinalIgnoreCase))
            return 0.62f + 0.38f * p;
        return p;
    }
}
