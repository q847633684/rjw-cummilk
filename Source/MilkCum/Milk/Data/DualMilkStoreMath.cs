using UnityEngine;

namespace MilkCum.Milk.Data;

/// <summary>
/// Charge（营养）+ 乳池（池单位）双库纯函数。食物奶按营养比例拆；nonFood 按池当量比例拆。
/// </summary>
public static class DualMilkStoreMath
{
    public const float Epsilon = 1e-6f;

    /// <summary>合计营养 = Charge + Fullness×perUnit；nonFood / perUnit≤ε 时 Charge+池同单位相加（供 CanActivate）。</summary>
    public static float TotalNutrition(float charge, float poolFullness, float perUnit, bool nonFood)
    {
        charge = Mathf.Max(0f, charge);
        poolFullness = Mathf.Max(0f, poolFullness);
        if (nonFood || perUnit <= Epsilon)
            return charge + poolFullness;
        return charge + poolFullness * perUnit;
    }

    /// <summary>合计池当量 = Fullness + Charge/perUnit（nonFood 时 Charge 与池同单位相加）。</summary>
    public static float TotalPoolEquivalent(float charge, float poolFullness, float perUnit, bool nonFood)
    {
        charge = Mathf.Max(0f, charge);
        poolFullness = Mathf.Max(0f, poolFullness);
        if (nonFood || perUnit <= Epsilon)
            return poolFullness + charge;
        return poolFullness + charge / perUnit;
    }

    /// <summary>按两库存量比例拆 want；takeA/takeB 不超出库存。</summary>
    public static void SplitProportional(float want, float a, float b, out float takeA, out float takeB)
    {
        takeA = 0f;
        takeB = 0f;
        if (want <= Epsilon) return;
        a = Mathf.Max(0f, a);
        b = Mathf.Max(0f, b);
        float total = a + b;
        if (total <= Epsilon) return;
        float take = Mathf.Min(want, total);
        takeA = take * (a / total);
        takeB = take - takeA;
        if (takeA > a) { takeB += takeA - a; takeA = a; }
        if (takeB > b) { takeA = Mathf.Min(a, takeA + (takeB - b)); takeB = b; }
    }

    /// <summary>
    /// 按存量比例拆分要扣除的量。
    /// food：want 为营养；nonFood / perUnit≤ε：want、charge、pool 均按池当量。
    /// </summary>
    public static void SplitDrain(
        float want,
        float charge,
        float poolFullness,
        float perUnit,
        bool nonFood,
        out float chargeTake,
        out float poolTake)
    {
        chargeTake = 0f;
        poolTake = 0f;
        if (want <= Epsilon) return;
        charge = Mathf.Max(0f, charge);
        poolFullness = Mathf.Max(0f, poolFullness);

        if (nonFood || perUnit <= Epsilon)
        {
            SplitProportional(want, charge, poolFullness, out chargeTake, out poolTake);
            return;
        }

        float poolNut = poolFullness * perUnit;
        SplitProportional(want, charge, poolNut, out chargeTake, out float poolNutTake);
        // 非 2 的幂 perUnit 时除法可能 1e-7 级超界，钳回库存
        poolTake = perUnit > Epsilon ? Mathf.Min(poolFullness, poolNutTake / perUnit) : 0f;
    }

    /// <summary>
    /// 路线 A：计算从上游深层储备 Charge（营养）向单侧下游乳池（池单位）释放的量。
    /// 保证 chargeUsed ≤ chargeNutrition 且 poolAdded ≤ roomPoolUnits（零超扣、零超容）。
    /// </summary>
    public static void ComputeChargeRelease(
        float chargeNutrition,
        float roomPoolUnits,
        float perUnit,
        bool nonFood,
        float maxReleasePoolUnits,
        out float chargeUsed,
        out float poolAdded)
    {
        chargeUsed = 0f;
        poolAdded = 0f;
        if (chargeNutrition <= Epsilon || roomPoolUnits <= Epsilon || maxReleasePoolUnits <= Epsilon)
            return;

        float capPool = Mathf.Min(roomPoolUnits, maxReleasePoolUnits);
        if (nonFood || perUnit <= Epsilon)
        {
            poolAdded = Mathf.Min(capPool, chargeNutrition);
            chargeUsed = poolAdded;
            return;
        }

        float chargeAsPool = chargeNutrition / perUnit;
        poolAdded = Mathf.Min(capPool, chargeAsPool);
        chargeUsed = Mathf.Min(chargeNutrition, poolAdded * perUnit);
    }

    /// <summary>
    /// 路线 A 停药粘滞封顶：限制「单次最多可抽走当前库存的比例」，避免大 want 绕过失效或小口喂婴被误扣。
    /// </summary>
    public static float CapDrainByWithdrawalStock(float wantPoolEq, float availablePoolEq, float withdrawalEfficiency)
    {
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
        float avg = Mathf.Clamp01(0.5f * (fillRatioBefore + fillRatioAfter));
        return Mathf.Clamp01(Mathf.InverseLerp(0.65f, 0.25f, avg));
    }
}
