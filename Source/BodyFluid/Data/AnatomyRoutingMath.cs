namespace BodyFluid.Data;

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
    /// <summary>无菌袋满袋容量。与标准膀胱基准对齐。</summary>
    public const float SterileBagCapacityMl = 1000f;
    /// <summary>袋账里 1 瓶份额对应的毫升：0.2 × 1000 = 200。吸收/同化按此还原 1 瓶营养。</summary>
    public const float BagMlPerBottledShare = 200f;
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
        if (!float.IsFinite(absorbedMl) || !float.IsFinite(mlPerBottle) || !float.IsFinite(nutritionPerBottle)) return 0f;
        if (absorbedMl <= 0f || mlPerBottle <= 0.001f || nutritionPerBottle <= 0f) return 0f;
        return (absorbedMl / mlPerBottle) * nutritionPerBottle;
    }

    // Batch 4A：三腔室共享 XML mL 上限、1:1:1 同化、活性催化剂与 13.4/13.7 每小时流速常数
    public const float BladderMaxMl = 1000f;
    public const float RectumMaxMl = 500f;
    public const float UterusNonPregnantMaxMl = 100f;
    public const float UterusPregnancyMaxMl = 5000f;
    public const float DbhUrgeToMl = 10f;

    public const float CatalystThresholdMl = 10f;
    public const float CatalystRateBonus = 0.15f;

    public const float DefaultTransferMlPerHour = 100f;
    public const float DefaultAbsorbMlPerHour = 80f;
    public const float LinkedTransferMlPerHour = 300f;
    public const float LinkedAbsorbMlPerHour = 280f;
    public const float LinkedBedTransferMlPerHour = 400f;
    public const float LinkedBedAbsorbMlPerHour = 480f;

    /// <summary>三腔室共享上限：剩余容量 = 上限 - 本系统已占 - 其他系统(Cumpilation等)已占。</summary>
    public static float ComputeSharedChamberRemainingMl(float maxCapMl, float infusionMl, float otherSystemMl)
    {
        if (!float.IsFinite(maxCapMl) || maxCapMl <= 0f) return 0f;
        float inf = float.IsFinite(infusionMl) && infusionMl > 0f ? infusionMl : 0f;
        float oth = float.IsFinite(otherSystemMl) && otherSystemMl > 0f ? otherSystemMl : 0f;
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
        if (!float.IsFinite(ml) || !float.IsFinite(unitMl) || !float.IsFinite(thingNutrition)) return 0f;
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

    /// <summary>睾丸平均直径（cm），对应精液产量 ×1.0。</summary>
    public const float DefaultTestisDiameterCm = 4.5f;
    /// <summary>卵巢平均直径（cm），对应生育 ×1.0。</summary>
    public const float DefaultOvaryDiameterCm = 3.0f;
    /// <summary>阴囊默认松弛。</summary>
    public const float DefaultScrotumSlack = 1.3f;
    public const float SingleGonadScale = 0.65f;
    public const float MinGonadSizeFertilityScale = 0.70f;
    public const float MaxGonadSizeFertilityScale = 1.35f;

    static readonly float[] TestisDiameterTiersCm = { 1.5f, 3.0f, 4.5f, 6.5f, 9.0f, 12.0f };
    static readonly float[] TestisYieldTiers = { 0.5f, 0.75f, 1.0f, 1.5f, 2.0f, 3.0f };
    static readonly float[] OvaryDiameterTiersCm = { 1.0f, 2.0f, 3.0f, 4.5f, 6.5f, 9.0f };

    /// <summary>尺寸读取：实例值优先，缺省回落到 Def 默认；非法值归 0。</summary>
    public static float ResolveReservedMeasure(float instanceValue, float defDefault)
    {
        if (float.IsFinite(instanceValue) && instanceValue > 0f) return instanceValue;
        if (float.IsFinite(defDefault) && defDefault > 0f) return defDefault;
        return 0f;
    }

    /// <summary>按角色/宿主/节点生成稳定种子，保证同一角色左右尺寸可复现。</summary>
    public static int StableGonadSeed(int pawnThingId, int parentLoadId, string nodeDefName)
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + pawnThingId;
            hash = hash * 31 + parentLoadId;
            if (nodeDefName != null)
            {
                for (int i = 0; i < nodeDefName.Length; i++)
                    hash = hash * 31 + nodeDefName[i];
            }
            return hash;
        }
    }

    public static float RollTestisDiameterCm(int seed) => PickWeightedTier(TestisDiameterTiersCm, seed);

    public static float RollOvaryDiameterCm(int seed) => PickWeightedTier(OvaryDiameterTiersCm, seed);

    /// <summary>阴囊松弛落在 1.15–1.45，中位靠近默认 1.3。</summary>
    public static float RollScrotumSlack(int seed)
    {
        return 1.15f + 0.30f * Hash01(seed);
    }

    /// <summary>睾丸直径 → 单侧精液产量倍率。4.5 cm = 1.0，档位间线性插值。</summary>
    public static float MapTestisDiameterToYield(float diameterCm)
    {
        return InterpolateTiers(diameterCm, TestisDiameterTiersCm, TestisYieldTiers, 1f);
    }

    /// <summary>
    /// 左右睾丸合计精液产量：完好侧产量取平均；仅一侧完好再乘 0.65；双侧缺损为 0。
    /// 结扎不改产量，只让活力归零。
    /// </summary>
    public static float ComputeTestisYieldMultiplier(
        bool leftIntact, float leftDiameterCm,
        bool rightIntact, float rightDiameterCm)
    {
        int intactCount = 0;
        float yieldSum = 0f;
        if (leftIntact)
        {
            intactCount++;
            yieldSum += MapTestisDiameterToYield(ResolveReservedMeasure(leftDiameterCm, DefaultTestisDiameterCm));
        }
        if (rightIntact)
        {
            intactCount++;
            yieldSum += MapTestisDiameterToYield(ResolveReservedMeasure(rightDiameterCm, DefaultTestisDiameterCm));
        }
        if (intactCount <= 0) return 0f;
        float avg = yieldSum / intactCount;
        return intactCount == 1 ? avg * SingleGonadScale : avg;
    }

    /// <summary>尺寸相对平均值的生育缩放，夹在 0.70–1.35。</summary>
    public static float ComputeGonadSizeFertilityScale(float diameterCm, float averageDiameterCm)
    {
        if (!float.IsFinite(diameterCm) || diameterCm <= 0f) return 1f;
        if (!float.IsFinite(averageDiameterCm) || averageDiameterCm <= 0.01f) return 1f;
        float scale = diameterCm / averageDiameterCm;
        if (scale < MinGonadSizeFertilityScale) return MinGonadSizeFertilityScale;
        if (scale > MaxGonadSizeFertilityScale) return MaxGonadSizeFertilityScale;
        return scale;
    }

    /// <summary>睾丸生育倍率：完好度 × 完好侧平均直径。结扎不在这里归零。</summary>
    public static float ComputeTestisFertilityScale(
        bool leftIntact, float leftDiameterCm,
        bool rightIntact, float rightDiameterCm)
    {
        float intact = ComputeTestisVitalityScale(leftIntact, rightIntact, anyVasectomized: false);
        if (intact <= 0f) return 0f;
        float avg = AverageIntactDiameter(leftIntact, leftDiameterCm, rightIntact, rightDiameterCm, DefaultTestisDiameterCm);
        return intact * ComputeGonadSizeFertilityScale(avg, DefaultTestisDiameterCm);
    }

    /// <summary>卵巢生育倍率：完好度 × 完好侧平均直径。双侧完好平均 3.0 cm = 1.0。</summary>
    public static float ComputeOvaryFertilityScale(
        bool leftIntact, float leftDiameterCm,
        bool rightIntact, float rightDiameterCm)
    {
        float intact = ComputeTestisVitalityScale(leftIntact, rightIntact, anyVasectomized: false);
        if (intact <= 0f) return 0f;
        float avg = AverageIntactDiameter(leftIntact, leftDiameterCm, rightIntact, rightDiameterCm, DefaultOvaryDiameterCm);
        return intact * ComputeGonadSizeFertilityScale(avg, DefaultOvaryDiameterCm);
    }

    /// <summary>阴囊容积 mL ≈ 完好睾丸球体积之和 × 松弛。</summary>
    public static float ComputeScrotumVolumeMl(
        bool leftIntact, float leftDiameterCm,
        bool rightIntact, float rightDiameterCm,
        float slack)
    {
        float resolvedSlack = ResolveReservedMeasure(slack, DefaultScrotumSlack);
        if (resolvedSlack <= 0f) resolvedSlack = DefaultScrotumSlack;
        float volume = 0f;
        if (leftIntact)
            volume += SphereVolumeMl(ResolveReservedMeasure(leftDiameterCm, DefaultTestisDiameterCm));
        if (rightIntact)
            volume += SphereVolumeMl(ResolveReservedMeasure(rightDiameterCm, DefaultTestisDiameterCm));
        return volume * resolvedSlack;
    }

    /// <summary>松弛越低郁结越快；默认 1.3 时倍率为 1。</summary>
    public static float ComputeScrotumCongestionMult(float slack)
    {
        float resolved = ResolveReservedMeasure(slack, DefaultScrotumSlack);
        if (resolved <= 0.01f) return 1f;
        float mult = DefaultScrotumSlack / resolved;
        if (mult < 0.75f) return 0.75f;
        if (mult > 1.35f) return 1.35f;
        return mult;
    }

    /// <summary>
    /// 左右睾丸完好度对精子活力的缩放：结扎或双侧均缺 → 0；单侧缺损 → 0.65；双侧完好 → 1.0。
    /// </summary>
    public static float ComputeTestisVitalityScale(bool leftIntact, bool rightIntact, bool anyVasectomized)
    {
        if (anyVasectomized) return 0f;
        if (leftIntact && rightIntact) return 1f;
        if (leftIntact || rightIntact) return SingleGonadScale;
        return 0f;
    }

    static float AverageIntactDiameter(
        bool leftIntact, float leftDiameterCm,
        bool rightIntact, float rightDiameterCm,
        float fallback)
    {
        int count = 0;
        float sum = 0f;
        if (leftIntact)
        {
            count++;
            sum += ResolveReservedMeasure(leftDiameterCm, fallback);
        }
        if (rightIntact)
        {
            count++;
            sum += ResolveReservedMeasure(rightDiameterCm, fallback);
        }
        return count > 0 ? sum / count : fallback;
    }

    static float SphereVolumeMl(float diameterCm)
    {
        if (!float.IsFinite(diameterCm) || diameterCm <= 0f) return 0f;
        float radius = diameterCm * 0.5f;
        return (4f / 3f) * 3.14159265f * radius * radius * radius;
    }

    static float PickWeightedTier(float[] tiers, int seed)
    {
        if (tiers == null || tiers.Length == 0) return 0f;
        float t = Hash01(seed);
        int index;
        if (t < 0.08f) index = 0;
        else if (t < 0.22f) index = 1;
        else if (t < 0.72f) index = 2;
        else if (t < 0.88f) index = 3;
        else if (t < 0.96f) index = 4;
        else index = 5;
        if (index >= tiers.Length) index = tiers.Length - 1;
        return tiers[index];
    }

    static float InterpolateTiers(float value, float[] xs, float[] ys, float fallback)
    {
        if (!float.IsFinite(value) || xs == null || ys == null || xs.Length == 0 || xs.Length != ys.Length)
            return fallback;
        if (value <= xs[0]) return ys[0];
        int last = xs.Length - 1;
        if (value >= xs[last]) return ys[last];
        for (int i = 1; i < xs.Length; i++)
        {
            if (value > xs[i]) continue;
            float span = xs[i] - xs[i - 1];
            if (span <= 0.0001f) return ys[i];
            float t = (value - xs[i - 1]) / span;
            return ys[i - 1] + (ys[i] - ys[i - 1]) * t;
        }
        return fallback;
    }

    static float Hash01(int seed)
    {
        unchecked
        {
            uint x = (uint)seed;
            x ^= x >> 16;
            x *= 0x7feb352du;
            x ^= x >> 15;
            x *= 0x846ca68bu;
            x ^= x >> 16;
            return (x & 0xFFFFFFu) / 16777215f;
        }
    }
}
