using System;
using System.Collections.Generic;

namespace MilkCum.Milk.Data;

/// <summary>
/// 选侧排水纯规则（无 Pawn）：同对满度优先、相同时先左；多对时健康对优先再按总满度。
/// </summary>
public static class BreastDrainMath
{
    /// <summary>同对内是否先扣左：左更满，或两侧相等。</summary>
    public static bool PreferLeftFirst(float leftFullness, float rightFullness)
    {
        const float eps = 1E-5f;
        return leftFullness > rightFullness + eps
            || Math.Abs(leftFullness - rightFullness) <= eps;
    }

    /// <summary>
    /// 模拟同对排水顺序，返回 (key, taken) 列表；keys 为 leftKey/rightKey。
    /// </summary>
    public static List<(string key, float taken)> DrainPairOrder(
        string leftKey, float leftFullness,
        string rightKey, float rightFullness,
        float amount)
    {
        var result = new List<(string key, float taken)>(2);
        if (amount <= 0f) return result;
        bool leftFirst = PreferLeftFirst(leftFullness, rightFullness);
        string firstKey = leftFirst ? leftKey : rightKey;
        string secondKey = leftFirst ? rightKey : leftKey;
        float firstF = leftFirst ? leftFullness : rightFullness;
        float secondF = leftFirst ? rightFullness : leftFullness;
        float remaining = amount;
        float take1 = Math.Min(remaining, Math.Max(0f, firstF));
        if (take1 > 0f)
        {
            result.Add((firstKey, take1));
            remaining -= take1;
        }
        if (remaining > 0f && secondF > 0f)
        {
            float take2 = Math.Min(remaining, secondF);
            if (take2 > 0f)
                result.Add((secondKey, take2));
        }
        return result;
    }

    /// <summary>
    /// 多对排序键：unhealthy 越大越后；同档 totalFullness 越大越前。
    /// 返回比较用元组，可用于 OrderBy。
    /// </summary>
    public static (int unhealthyRank, float negTotalFullness) PairDrainSortKey(bool unhealthy, float totalFullness)
        => (unhealthy ? 1 : 0, -totalFullness);
}
