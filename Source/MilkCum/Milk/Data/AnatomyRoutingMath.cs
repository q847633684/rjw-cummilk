namespace MilkCum.Milk.Data;

/// <summary>
/// 纯公式：统一体液 mL 基准、双性单尿道路由与睾丸活力缩放（无 Pawn/Unity 依赖，可单测）。
/// </summary>
public static class AnatomyRoutingMath
{
    public const float MilkBottleMl = 500f;
    public const float CumUnitMl = 10f;
    public const float GirlCumUnitMl = 5f;
    public const float RjwFluidPerUnit = 20f;
    /// <summary>1 单位精液(20 fluid) = 10 mL → 0.5 mL / fluid。</summary>
    public const float RjwFluidToCumMlFactor = CumUnitMl / RjwFluidPerUnit;
    /// <summary>1 单位高潮液(20 fluid) = 5 mL → 0.25 mL / fluid。</summary>
    public const float RjwFluidToGirlCumMlFactor = GirlCumUnitMl / RjwFluidPerUnit;

    /// <summary>
    /// 节点激活条件：宿主器官存在，且未因双性人存在阴茎而被禁用（如尿道(女)）。
    /// </summary>
    public static bool ShouldActivateNode(bool requiredPartPresent, bool disableWhenPenisPresent, bool hasPenis)
    {
        if (!requiredPartPresent) return false;
        if (disableWhenPenisPresent && hasPenis) return false;
        return true;
    }

    /// <summary>
    /// 双性单尿道通量路由：有阴茎时固定走男尿道通量(0.8)；仅阴道时走女尿道通量(1.0)；均无返回 0。
    /// </summary>
    public static float ResolveActiveUrethraFlowCoeff(
        bool hasPenis,
        bool hasVagina,
        float maleFlowCoeff = 0.8f,
        float femaleFlowCoeff = 1.0f)
    {
        if (hasPenis) return maleFlowCoeff;
        if (hasVagina) return femaleFlowCoeff;
        return 0f;
    }

    /// <summary>
    /// 左右睾丸完好度对精子活力的缩放：结扎或双侧均缺 → 0；单侧缺损 → 0.65；双侧完好 → 1.0。
    /// </summary>
    public static float ComputeTestisVitalityScale(bool leftIntact, bool rightIntact, bool anyVasectomized)
    {
        if (anyVasectomized) return 0f;
        if (leftIntact && rightIntact) return 1f;
        if (leftIntact || rightIntact) return 0.65f;
        return 0f;
    }
}
