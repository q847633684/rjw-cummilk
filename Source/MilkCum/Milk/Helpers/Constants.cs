using Verse;

namespace MilkCum.Milk.Helpers;

public static class Constants
{
    public const string MILK_TYPE_PREFIX = "milkType_";
    public const float UNIT_SIZE = 32f;
    public const float MILK_CHARGE_FACTOR = 8f / 3f; // Max 0.125 => 1, 3 Milk full charge
}

/// <summary>水池模型常量：规格第七节、第一节、十四节已定。详见 记忆库/domain/代码常量与公式对应。</summary>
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

    /// <summary>吸收延迟：基准 tick 数（0.25 游戏日）。实际延迟 = BaseAbsorptionDelayTicks × factor，factor = Lerp(1.5, 0.5, InverseLerp(0.25, 2, Clamp(代谢率, 0.25, 2)))，不做除法避免爆炸。见 记忆库/decisions/ADR-002-吸收延迟基准。</summary>
    public const int BaseAbsorptionDelayTicks = 15000;

    /// <summary>满池撑大：单侧最大水位 = HalfPool × StretchCapFactor（规格：暂时允许超过基础容量）。</summary>
    public const float StretchCapFactor = 1.2f;
    /// <summary>溢出污物：累计溢出量达到此阈值时生成 1 格地面污物（不扣水位）。改小则更容易出污物。</summary>
    public const float OverflowFilthThreshold = 0.02f;
    /// <summary>排水后回缩：每 60 tick 超出基础容量部分乘以 (1 - ShrinkPerStep)，约 1 游戏日回缩到基础容量。</summary>
    public const float ShrinkPerStep = 0.009f;
    /// <summary>剂量转 L 系数 C_dose：ΔL = Δs × C_dose × E_tol(t_before)。默认 1。</summary>
    public const float DoseToLFactor = 1f;
    /// <summary>
    /// 回退值：与原版 <c>Milk</c> 的 Nutrition（0.05）一致。
    /// 实际换算请用 <see cref="MilkNutrition.PerPoolUnit(Pawn)"/>——1 池单位 = 1 份奶物品 = 该物品 CachedNutrition。
    /// </summary>
    public const float NutritionPerPoolUnit = 0.05f;

    /// <summary>工单可挤的最低池量（约半件量级，RoundRandom 仍可能出 1）。避免浮点残渣触发挤奶。</summary>
    public const float MinGatherablePool = 0.25f;
    /// <summary>小乳「近满」比例：总容量&lt;1 时，达到 maxFullness×本值即可 ActiveAndFull（不再要求绝对 ≥1）。</summary>
    public const float MilkReadyNearlyFullRatio = 0.95f;

    /// <summary>流速弱同比参考 Severity（×容量系数 = 单侧参考容量）。标准 0.5×coeff → 单侧 ref；倍率 = √(cap/ref)，避免大乳流速/耗粮完全翻倍。</summary>
    public const float ReferenceBreastSeverityForFlow = 0.5f;
    /// <summary>容量→流速弱同比倍率下限。</summary>
    public const float BreastSizeFlowScaleMin = 0.5f;
    /// <summary>容量→流速弱同比倍率上限（√4=2，再钳到此值防极端）。</summary>
    public const float BreastSizeFlowScaleMax = 2f;
}

/// <summary>
/// 池单位 ↔ 挤出物品 ↔ 吸奶获得营养 的统一换算。
/// 约定：1 池单位 → Gathered 产出 1 件奶；能耗与吸奶均按该件 <c>CachedNutrition</c> 计（与原版动物奶同数量级）。
/// 见 记忆库/docs/灌满双乳能量消耗模拟、记忆库/domain/代码常量与公式对应。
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
