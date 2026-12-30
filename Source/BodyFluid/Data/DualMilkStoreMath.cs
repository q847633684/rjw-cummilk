using UnityEngine;

namespace BodyFluid.Data;

/// <summary>
/// 唯一乳池主库纯函数（原版 Charge 仅作只读镜像）。
/// </summary>
public static class DualMilkStoreMath
{
    public const float Epsilon = 1e-6f;

    /// <summary>计算乳池总营养：食物奶 = fullness × perUnit；nonFood / perUnit≤ε 时直接返回 poolFullness。</summary>
    public static float ComputePoolNutrition(float poolFullness, float perUnit, bool nonFood)
    {
        if (!float.IsFinite(poolFullness)) return 0f;
        poolFullness = Mathf.Max(0f, poolFullness);
        if (nonFood || !float.IsFinite(perUnit) || perUnit <= Epsilon)
            return poolFullness;
        return poolFullness * perUnit;
    }

    /// <summary>计算单向镜像到原版 Charge 的只读值：钳制在 [0, fullChargeAmount]。</summary>
    public static float ComputeMirroredCharge(float poolNutrition, float fullChargeAmount)
    {
        if (!float.IsFinite(poolNutrition) || !float.IsFinite(fullChargeAmount) || fullChargeAmount <= Epsilon) return 0f;
        return Mathf.Clamp(Mathf.Max(0f, poolNutrition), 0f, fullChargeAmount);
    }

    /// <summary>
    /// 动态哺乳启动门槛：大胸（poolMaxNutrition ≥ baseMin / 0.45）维持原版 baseMin；
    /// 小胸按满池 45%（最低 0.04）放行，防止 AA/A 罩杯卡死无法亲喂。
    /// </summary>
    public static float ComputeDynamicSuckleMinNutrition(float baseMin, float poolMaxNutrition)
    {
        baseMin = float.IsFinite(baseMin) ? Mathf.Max(0f, baseMin) : 0f;
        if (!float.IsFinite(poolMaxNutrition) || poolMaxNutrition <= 0.01f) return baseMin;
        return Mathf.Min(baseMin, Mathf.Max(0.04f, poolMaxNutrition * 0.45f));
    }

    /// <summary>
    /// 停药粘滞封顶：限制「单次最多可抽走当前库存的比例」，避免大 want 绕过失效或小口喂婴被误扣。
    /// </summary>
    public static float CapDrainByWithdrawalStock(float wantPoolEq, float availablePoolEq, float withdrawalEfficiency)
    {
        if (!float.IsFinite(wantPoolEq) || !float.IsFinite(availablePoolEq) || !float.IsFinite(withdrawalEfficiency)) return 0f;
        if (wantPoolEq <= Epsilon || availablePoolEq <= Epsilon) return 0f;
        float eff = Mathf.Clamp01(withdrawalEfficiency);
        float maxDrainable = availablePoolEq * eff;
        return Mathf.Min(wantPoolEq, maxDrainable);
    }

    /// <summary>
    /// 前奶/后奶比例：返回 0（纯前奶，高水位清淡补水）.. 1（纯后奶，低水位高脂高营养）。
    /// </summary>
    public static float ComputeHindmilkRatio(float fillRatioBefore, float fillRatioAfter)
    {
        if (!float.IsFinite(fillRatioBefore) || !float.IsFinite(fillRatioAfter)) return 0f;
        float avg = Mathf.Clamp01(0.5f * (fillRatioBefore + fillRatioAfter));
        return Mathf.Clamp01(Mathf.InverseLerp(0.65f, 0.25f, avg));
    }
}
