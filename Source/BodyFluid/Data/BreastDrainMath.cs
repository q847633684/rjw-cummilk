using System;
using System.Collections.Generic;

namespace BodyFluid.Data;

/// <summary>
/// 选侧排水纯规则（无 Pawn）：同对满度优先、相同时先左；多对时健康对优先再按总满度。
/// </summary>
public static class BreastDrainMath
{
    public const float FullnessCloseEps = 1E-5f;

    /// <summary>同对内是否先扣左：左更满，或两侧相等（可被偏好覆盖）。</summary>
    public static bool PreferLeftFirst(float leftFullness, float rightFullness)
        => PreferLeftFirst(leftFullness, rightFullness, BreastSidePreference.Auto, leftInflamed: false, rightInflamed: false, preferHealthy: false);

    /// <summary>
    /// 同对选侧：明显更满者优先；接近时用 SidePreference；preferHealthy 且仅一侧炎时优先健侧。
    /// priorityPreferLeft 非 null 时强制该侧先（护理强制炎侧）。
    /// </summary>
    public static bool PreferLeftFirst(
        float leftFullness,
        float rightFullness,
        BreastSidePreference sidePreference,
        bool leftInflamed,
        bool rightInflamed,
        bool preferHealthy,
        bool? priorityPreferLeft = null)
    {
        if (priorityPreferLeft.HasValue)
            return priorityPreferLeft.Value;

        if (preferHealthy && leftInflamed != rightInflamed)
            return !leftInflamed;

        if (!float.IsFinite(leftFullness)) leftFullness = 0f;
        if (!float.IsFinite(rightFullness)) rightFullness = 0f;
        if (leftFullness > rightFullness + FullnessCloseEps) return true;
        if (rightFullness > leftFullness + FullnessCloseEps) return false;

        return sidePreference != BreastSidePreference.Right;
    }

    /// <summary>
    /// 模拟同对排水顺序，返回 (key, taken) 列表；keys 为 leftKey/rightKey。
    /// </summary>
    public static List<(string key, float taken)> DrainPairOrder(
        string leftKey, float leftFullness,
        string rightKey, float rightFullness,
        float amount)
        => DrainPairOrder(leftKey, leftFullness, rightKey, rightFullness, amount,
            BreastSidePreference.Auto, leftInflamed: false, rightInflamed: false, preferHealthy: false);

    public static List<(string key, float taken)> DrainPairOrder(
        string leftKey, float leftFullness,
        string rightKey, float rightFullness,
        float amount,
        BreastSidePreference sidePreference,
        bool leftInflamed,
        bool rightInflamed,
        bool preferHealthy,
        bool? priorityPreferLeft = null)
    {
        var result = new List<(string key, float taken)>(2);
        if (!float.IsFinite(amount) || amount <= 0f) return result;
        if (!float.IsFinite(leftFullness)) leftFullness = 0f;
        if (!float.IsFinite(rightFullness)) rightFullness = 0f;
        bool leftFirst = PreferLeftFirst(leftFullness, rightFullness, sidePreference, leftInflamed, rightInflamed, preferHealthy, priorityPreferLeft);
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
    /// 单侧排奶优先级档位：护理/指定优先侧(-1) &lt; 健康普通侧(0) &lt; 乳腺炎侧(1，仅在 preferHealthy 时后置)。
    /// </summary>
    public static int SideDrainPriorityTier(bool isPriority, bool isInflamed, bool preferHealthy)
    {
        if (isPriority) return -1;
        if (preferHealthy && isInflamed) return 1;
        return 0;
    }

    /// <summary>
    /// 逐侧 (parentLoadID, L/R) 排序比较：同对某侧发炎不会拖累其健康对侧。
    /// </summary>
    public static int CompareSidesForDrain(
        bool aPriority, bool aInflamed, float aFullness, bool aIsLeft,
        bool bPriority, bool bInflamed, float bFullness, bool bIsLeft,
        BreastSidePreference sidePreference,
        bool preferHealthy)
    {
        int tierA = SideDrainPriorityTier(aPriority, aInflamed, preferHealthy);
        int tierB = SideDrainPriorityTier(bPriority, bInflamed, preferHealthy);
        if (tierA != tierB) return tierA.CompareTo(tierB);

        if (!float.IsFinite(aFullness)) aFullness = 0f;
        if (!float.IsFinite(bFullness)) bFullness = 0f;
        if (Math.Abs(aFullness - bFullness) > FullnessCloseEps)
            return bFullness.CompareTo(aFullness);

        if (aIsLeft != bIsLeft)
        {
            bool preferLeft = sidePreference != BreastSidePreference.Right;
            return (aIsLeft == preferLeft) ? -1 : 1;
        }
        return 0;
    }
}
