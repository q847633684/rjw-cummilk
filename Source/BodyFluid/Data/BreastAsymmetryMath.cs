namespace BodyFluid.Data;

/// <summary>左右固有不对称纯算（可单测）。</summary>
public static class BreastAsymmetryMath
{
    public const float MinLeftWeight = 0.85f;
    public const float MaxLeftWeight = 1.15f;

    /// <summary>loadID 尚未分配时的稳定种子：按 defName 字符与列表下标计算，不依赖进程内字符串哈希。</summary>
    public static int StableSeed(string defName, int index)
    {
        unchecked
        {
            int hash = 17;
            if (defName != null)
            {
                for (int i = 0; i < defName.Length; i++)
                    hash = hash * 31 + defName[i];
            }
            return hash * 397 ^ index;
        }
    }

    /// <summary>由稳定种子得到左侧重权 ∈ [0.85, 1.15]；右侧重权 = 2 − left，总容量守恒。</summary>
    public static float LeftWeightFromSeed(int seed)
    {
        float t = Hash01(seed);
        return MinLeftWeight + (MaxLeftWeight - MinLeftWeight) * t;
    }

    public static float RightWeightFromLeft(float leftWeight) => 2f - leftWeight;

    public static void SplitCapacity(float hediffCap, float leftWeight, out float leftCap, out float rightCap)
    {
        if (!float.IsFinite(hediffCap) || hediffCap < 0f) hediffCap = 0f;
        if (!float.IsFinite(leftWeight)) leftWeight = 1f;
        if (leftWeight < MinLeftWeight) leftWeight = MinLeftWeight;
        if (leftWeight > MaxLeftWeight) leftWeight = MaxLeftWeight;
        leftCap = hediffCap * leftWeight;
        rightCap = hediffCap * RightWeightFromLeft(leftWeight);
    }

    /// <summary>满度相对撑大硬顶 → 侧状态 Severity ∈ [0,1]。</summary>
    public static float SideSeverityFromFill(float fullness, float baseCap, float stretchCapFactor)
    {
        if (!float.IsFinite(fullness) || !float.IsFinite(baseCap) || baseCap <= 1e-5f) return 0f;
        float stretch = float.IsFinite(stretchCapFactor) && stretchCapFactor > 0.01f ? stretchCapFactor : 1.2f;
        float stretchCap = baseCap * stretch;
        if (stretchCap <= 1e-5f) return 0f;
        float v = fullness / stretchCap;
        if (v < 0f) return 0f;
        if (v > 1f) return 1f;
        return v;
    }

    static float Hash01(int seed)
    {
        unchecked
        {
            uint x = (uint)seed;
            x ^= x >> 16;
            x *= 0x7feb352du;
            x ^= x >> 15;
            x *= 0x846ca68bu;
            x ^= x >> 16;
            return (x & 0xFFFFFFu) / 16777215f;
        }
    }
}
