using Verse;

namespace MilkCum.Milk.Helpers;

public static class Constants
{
    public const string MILK_TYPE_PREFIX = "milkType_";
    public const float UNIT_SIZE = 32f;
    public const float MILK_CHARGE_FACTOR = 8f / 3f; // Max 0.125 => 1, 3 Milk full charge
}

/// <summary>水池模型常量。详见 记忆库/逻辑.md。</summary>
public static class PoolModelConstants
{
    /// <summary>基础值_T（B_T）：每日基础衰减 = 1/(B_T×有效药效系数)。</summary>
    public const float BaseValueT = 3f;
    /// <summary>分娩时 L 增量（不乘有效药效系数），单位与 L 一致（归一化容量）。</summary>
    public const float BaseValueTBirth = 10f;
    /// <summary>有效药效系数下限：max(1−耐受, 0.05)。</summary>
    public const float EffectiveDrugFactorMin = 0.05f;
    /// <summary>负反馈系数 k：每日衰减 = 1/(B_T×E) + k×L。τ≈1/k 游戏日。建议 [0.002, 0.05]。</summary>
    public const float NegativeFeedbackK = 0.01f;
    /// <summary>L 下限：L 小于此值时视为 0，泌乳结束。避免浮点长期接近 0 不结束。</summary>
    public const float LactationEndEpsilon = 1E-5f;

    /// <summary>吸收延迟：基准 tick 数（≈1 游戏小时）。实际延迟 = BaseAbsorptionDelayTicks × factor，factor = Lerp(1.5, 0.5, InverseLerp(0.25, 2, Clamp(BodyResourceGrowthSpeed, 0.25, 2)))，不做除法避免爆炸。见 记忆库/逻辑.md。</summary>
    public const int BaseAbsorptionDelayTicks = 2500;

    /// <summary>满池撑大默认倍率（自然胸）。实际按对读 <see cref="MilkCum.Milk.Data.BreastPoolEntry.StretchCapFactor"/>（Slime 1.5 等）。</summary>
    public const float StretchCapFactor = 1.2f;
    /// <summary>任一侧撑大满度 ≥ 此值：与走路溢奶同档；脚步略沉（加法 MoveSpeed）。</summary>
    public const float StretchWalkHeavyStart = 0.88f;
    /// <summary>撑大满度达 <see cref="StretchWalkHeavyStart"/> 时的 MoveSpeed 加法惩罚（与乳胶 StatPart、塞子×胀 statFactors 分开）。</summary>
    public const float BreastFullWalkMoveSpeedOffset = -0.04f;
    /// <summary>溢出污物：累计溢出量达到此阈值时生成 1 格地面污物（不扣水位）。0.10 配 filthNecessaryForOneUnit=12 → 溢出约 1.2 瓶最多回收 1 瓶（≈83%），防刷营养。</summary>
    public const float OverflowFilthThreshold = 0.10f;
    /// <summary>排水后回缩：每 60 tick 超出基础容量部分乘以 (1 - ShrinkPerStep)，约 1 游戏日回缩到基础容量。</summary>
    public const float ShrinkPerStep = 0.009f;
    /// <summary>剂量转 L 系数 C_dose：ΔL = Δs × C_dose × E_tol(t_before)。默认 1。</summary>
    public const float DoseToLFactor = 1f;
    /// <summary>
    /// 回退值：与原版 <c>Milk</c> 的 Nutrition（0.05）一致。
    /// 实际换算请用 <see cref="MilkNutrition.PerPoolUnit(Pawn)"/>——1 池单位 = 1 份奶物品 = 该物品 CachedNutrition（人奶默认 0.85）。
    /// </summary>
    public const float NutritionPerPoolUnit = 0.05f;

    /// <summary>工单可挤的最低池量。大乳整瓶门槛另见 IsMilkReadyToGather；本值防浮点残渣。</summary>
    public const float MinGatherablePool = 0.25f;
    /// <summary>极小乳房（maxFullness&lt;1）「近满」比例：达到 maxFullness×本值即可 ActiveAndFull。</summary>
    public const float MilkReadyNearlyFullRatio = 0.95f;

    /// <summary>流速弱同比参考 Severity（×容量系数 = 单侧参考容量）。标准 0.5×coeff → 单侧 ref；倍率 = √(cap/ref)，避免大乳流速/耗粮完全翻倍。</summary>
    public const float ReferenceBreastSeverityForFlow = 0.5f;
    /// <summary>容量→流速弱同比倍率下限。</summary>
    public const float BreastSizeFlowScaleMin = 0.5f;
    /// <summary>容量→流速弱同比倍率上限（√4=2，再钳到此值防极端）。</summary>
    public const float BreastSizeFlowScaleMax = 2f;

    /// <summary>泌乳期胃容量扩容上限（营养单位），防多对巨乳失控。</summary>
    public const float LactationFoodMaxBonusCap = 5f;
    /// <summary>扩容后饥饿线绝对值锚点（相对 MaxLevel 换算百分比）。</summary>
    public const float LactationHungryAbsoluteThreshold = 0.40f;
    /// <summary>泌乳扩容时单次进食允许连吃熟食的上限份数。</summary>
    public const int LactationMaxMealsAtOnce = 4;

    /// <summary>饥饿应急回吸收：CurLevel 绝对门槛（与 UrgentlyHungry 二选一触发）。勿用 0.30，否则会抢食堂。</summary>
    public const float EmergencyHungerTriggerLevel = 0.15f;
    /// <summary>饥饿应急回吸收：只托到此绝对营养（仍低于普通找饭线，不喂满）。</summary>
    public const float EmergencyHungerTargetLevel = 0.20f;
}

/// <summary>
/// 池单位 ↔ 挤出物品 ↔ 吸奶获得营养 的统一换算。
/// 约定：1 池单位 → Gathered 产出 1 件奶；能耗与吸奶均按该件 <c>CachedNutrition</c> 计（与原版动物奶同数量级）。
/// 1 池单位 = 1 件奶的 CachedNutrition。见 记忆库/要点.md。
/// </summary>
public static class MilkNutrition
{
    /// <summary>原版牛奶 Nutrition，作无 Def / 非食物奶时的回退。</summary>
    public const float VanillaMilkNutritionFallback = 0.05f;

    /// <summary>1 池单位对应的可食营养（= 该 pawn 奶物品的 CachedNutrition，≤0 时回退 0.05）。</summary>
    public static float PerPoolUnit(Pawn pawn)
    {
        if (pawn == null) return VanillaMilkNutritionFallback;
        return PerPoolUnit(pawn.MilkDef());
    }

    /// <summary>1 池单位对应的可食营养（= milkDef.CachedNutrition，≤0 时回退 0.05）。</summary>
    public static float PerPoolUnit(ThingDef milkDef)
    {
        float n = milkDef?.ingestible?.CachedNutrition ?? 0f;
        return n > 1E-6f ? n : VanillaMilkNutritionFallback;
    }
}
