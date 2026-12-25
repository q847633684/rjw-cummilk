namespace MilkCum.Milk.Data;

/// <summary>
/// 纯公式：统一体液 mL 基准、双性单尿道路由与睾丸活力缩放（无 Pawn/Unity 依赖，可单测）。
/// </summary>
public static class AnatomyRoutingMath
{
    public const float MilkBottleMl = 500f;
    public const float CumUnitMl = 10f;
    public const float GirlCumUnitMl = 5f;
    public const float LivingLatexBottleMl = 250f;
    public const float UrineUnitMl = 250f;
    public const float RjwFluidPerUnit = 20f;
    /// <summary>1 单位精液(20 fluid) = 10 mL → 0.5 mL / fluid。</summary>
    public const float RjwFluidToCumMlFactor = CumUnitMl / RjwFluidPerUnit;
    /// <summary>1 单位高潮液(20 fluid) = 5 mL → 0.25 mL / fluid。</summary>
    public const float RjwFluidToGirlCumMlFactor = GirlCumUnitMl / RjwFluidPerUnit;

    /// <summary>每瓶/每单位真实毫升（1=Cum 10 / 2=Milk 500 / 3=GirlCum 5 / 4=LivingLatex 250 / 5=Urine 250）。</summary>
    public static float MlPerBottledItem(int fluidKindCode) => fluidKindCode switch
    {
        1 => CumUnitMl,
        2 => MilkBottleMl,
        3 => GirlCumUnitMl,
        4 => LivingLatexBottleMl,
        5 => UrineUnitMl,
        _ => MilkBottleMl,
    };

    /// <summary>按真实 mL 与单瓶营养严格 1:1 计算吸收营养 / 同化 HP。</summary>
    public static float ComputeNutritionForMl(float absorbedMl, float mlPerBottle, float nutritionPerBottle)
    {
        if (absorbedMl <= 0f || mlPerBottle <= 0.001f || nutritionPerBottle <= 0f) return 0f;
        return (absorbedMl / mlPerBottle) * nutritionPerBottle;
    }

    // Batch 4A：三腔室共享 XML mL 上限、1:1:1 同化、活性催化剂与 13.4/13.7 每小时流速常数
    public const float BladderMaxMl = 1000f;
    public const float RectumComfortMl = 300f;
    public const float RectumMaxMl = 500f;
    public const float UterusNonPregnantMaxMl = 100f;
    public const float UterusPregnancyMaxMl = 5000f;
    public const float DbhUrgeToMl = 10f;

    public const float CatalystThresholdMl = 10f;
    public const int CatalystDurationTicks = 30000;
    public const float CatalystRateBonus = 0.15f;

    public const float DefaultTransferMlPerHour = 100f;
    public const float DefaultAbsorbMlPerHour = 80f;
    public const float LinkedTransferMlPerHour = 300f;
    public const float LinkedAbsorbMlPerHour = 280f;
    public const float LinkedBedTransferMlPerHour = 400f;
    public const float LinkedBedAbsorbMlPerHour = 480f;

    /// <summary>孕期子宫容积曲线：非孕 100 mL → 足月 5000 mL（平滑二次曲线）。</summary>
    public static float ComputeUterusCapacityMl(float pregnancyProgress01)
    {
        if (pregnancyProgress01 <= 0f) return UterusNonPregnantMaxMl;
        float p = pregnancyProgress01 > 1f ? 1f : pregnancyProgress01;
        return UterusNonPregnantMaxMl + (UterusPregnancyMaxMl - UterusNonPregnantMaxMl) * p * p;
    }

    /// <summary>三腔室共享上限：剩余容量 = 上限 - 本系统已占 - 其他系统(Cumpilation等)已占。</summary>
    public static float ComputeSharedChamberRemainingMl(float maxCapMl, float infusionMl, float otherSystemMl)
    {
        float inf = infusionMl < 0f ? 0f : infusionMl;
        float oth = otherSystemMl < 0f ? 0f : otherSystemMl;
        float rem = maxCapMl - inf - oth;
        return rem > 0f ? rem : 0f;
    }

    /// <summary>13.7 每小时互传流速与吸收上限（默认 100/80、互绑 300/280、互绑+同床 400/480 mL/h）。</summary>
    public static void ResolveHourlyRates(bool isLinked, bool sameLatexBed, out float transferMlPerHour, out float absorbMlPerHour)
    {
        if (isLinked && sameLatexBed)
        {
            transferMlPerHour = LinkedBedTransferMlPerHour;
            absorbMlPerHour = LinkedBedAbsorbMlPerHour;
        }
        else if (isLinked)
        {
            transferMlPerHour = LinkedTransferMlPerHour;
            absorbMlPerHour = LinkedAbsorbMlPerHour;
        }
        else
        {
            transferMlPerHour = DefaultTransferMlPerHour;
            absorbMlPerHour = DefaultAbsorbMlPerHour;
        }
    }

    /// <summary>1:1:1 同化换算：1 营养 = 1 同化 HP = 1 活性衣耐久。</summary>
    public static float FluidMlToAssimilationHp(float ml, float unitMl, float thingNutrition)
    {
        if (ml <= 0f || unitMl <= 0f || thingNutrition <= 0f) return 0f;
        return (ml / unitMl) * thingNutrition;
    }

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
