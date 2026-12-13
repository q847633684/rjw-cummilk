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
            float total = charge + poolFullness;
            if (total <= Epsilon) return;
            float take = Mathf.Min(want, total);
            chargeTake = take * (charge / total);
            poolTake = take - chargeTake;
            if (chargeTake > charge) { poolTake += chargeTake - charge; chargeTake = charge; }
            if (poolTake > poolFullness) { chargeTake = Mathf.Min(charge, chargeTake + (poolTake - poolFullness)); poolTake = poolFullness; }
            return;
        }

        float poolNut = poolFullness * perUnit;
        float totalNut = charge + poolNut;
        if (totalNut <= Epsilon) return;
        float takeNut = Mathf.Min(want, totalNut);
        chargeTake = takeNut * (charge / totalNut);
        float poolNutTake = takeNut - chargeTake;
        poolTake = poolNutTake / perUnit;
        if (chargeTake > charge)
        {
            poolNutTake += chargeTake - charge;
            chargeTake = charge;
            poolTake = poolNutTake / perUnit;
        }
        if (poolTake > poolFullness)
        {
            float overflowNut = (poolTake - poolFullness) * perUnit;
            poolTake = poolFullness;
            chargeTake = Mathf.Min(charge, chargeTake + overflowNut);
        }
    }
}
