using System;
using System.Collections.Generic;

namespace MilkCum.Milk.Data;

/// <summary>物理密度分层液种标识（纯数学层，零 Unity/Verse 依赖，供单测与渲染共用）。</summary>
public enum FluidStratumKind : byte
{
    LivingLatex = 1,
    Blood = 2,
    Cum = 3,
    Milk = 4,
    Urine = 5,
    GirlCum = 6,
}

/// <summary>待分层的单个液体条目。</summary>
public struct FluidStratumInput
{
    public FluidStratumKind Kind;
    public float Fraction;
    public bool IsSelf;
    public int SourceId;
}

/// <summary>按物理密度（重→轻）与来源排布后的腔室归一化液层（0=底，1=顶）。</summary>
public struct FluidStratumBand
{
    public int OriginalIndex;
    public float Bottom01;
    public float Top01;
    public float DensityGPerMl;
}

/// <summary>
/// 腔室多液体物理密度分层与动态体积计算：
/// 1) 密度大者下沉到底层，密度小者上浮到表层（活性乳胶 > 经血 > 精液 > 乳汁 > 尿液 > 潮吹液）；
/// 2) 同密度（例如自己尿液与他人尿液）按「自身在下、他人在上」，多个他人按 SourceId 稳定排序；
/// 3) 总高度严格按实际容量占比缩放：0% 空、50% 半满、100% 满额；溢出时按比例归一至 100%。
/// </summary>
public static class FluidStratificationMath
{
    public const float DensityLivingLatex = 1.120f;
    public const float DensityBlood = 1.055f;
    public const float DensityCum = 1.035f;
    public const float DensityMilk = 1.030f;
    public const float DensityUrine = 1.015f;
    public const float DensityGirlCum = 1.004f;

    public static float GetDensityGPerMl(FluidStratumKind kind) => kind switch
    {
        FluidStratumKind.LivingLatex => DensityLivingLatex,
        FluidStratumKind.Blood => DensityBlood,
        FluidStratumKind.Cum => DensityCum,
        FluidStratumKind.Milk => DensityMilk,
        FluidStratumKind.Urine => DensityUrine,
        FluidStratumKind.GirlCum => DensityGirlCum,
        _ => 1.000f,
    };

    /// <summary>比较两个液层在腔室中自底向上的顺序（返回值 &lt; 0 表示 a 位于 b 下方）。</summary>
    public static int CompareBottomToTop(
        float densityA, bool isSelfA, int sourceIdA,
        float densityB, bool isSelfB, int sourceIdB)
    {
        // 密度大的排在底部
        if (Math.Abs(densityA - densityB) > 0.0001f)
            return densityB.CompareTo(densityA);
        // 同液种：自己的在下层，他人的在上层
        if (isSelfA != isSelfB)
            return isSelfA ? -1 : 1;
        // 多个他人来源：按 SourceId 升序保持帧间稳定
        return sourceIdA.CompareTo(sourceIdB);
    }

    /// <summary>
    /// 计算腔室内各液层的归一化区间 [Bottom01, Top01]，返回总填充高度 [0, 1]。
    /// </summary>
    public static float ComputeStratifiedLayout(IReadOnlyList<FluidStratumInput> inputs, List<FluidStratumBand> outBands)
    {
        if (outBands == null) return 0f;
        outBands.Clear();
        if (inputs == null || inputs.Count == 0) return 0f;

        float rawSum = 0f;
        for (int i = 0; i < inputs.Count; i++)
        {
            float frac = inputs[i].Fraction;
            if (frac <= 0.0001f) continue;
            rawSum += frac;
            outBands.Add(new FluidStratumBand
            {
                OriginalIndex = i,
                DensityGPerMl = GetDensityGPerMl(inputs[i].Kind),
            });
        }

        if (rawSum <= 0.0001f || outBands.Count == 0)
        {
            outBands.Clear();
            return 0f;
        }

        outBands.Sort((a, b) =>
        {
            FluidStratumInput ia = inputs[a.OriginalIndex];
            FluidStratumInput ib = inputs[b.OriginalIndex];
            return CompareBottomToTop(
                a.DensityGPerMl, ia.IsSelf, ia.SourceId,
                b.DensityGPerMl, ib.IsSelf, ib.SourceId);
        });

        float totalFill01 = rawSum >= 1f ? 1f : rawSum;
        float scale = totalFill01 / rawSum;
        float cur = 0f;
        for (int i = 0; i < outBands.Count; i++)
        {
            FluidStratumBand band = outBands[i];
            float h = inputs[band.OriginalIndex].Fraction * scale;
            band.Bottom01 = cur;
            cur += h;
            band.Top01 = i == outBands.Count - 1 ? totalFill01 : cur;
            outBands[i] = band;
        }

        return totalFill01;
    }
}
