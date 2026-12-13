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
}
