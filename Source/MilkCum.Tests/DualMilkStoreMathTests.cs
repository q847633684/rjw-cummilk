using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class DualMilkStoreMathTests
{
    [Fact]
    public void ComputePoolNutrition_FoodAndNonFood()
    {
        Assert.Equal(0.85f, DualMilkStoreMath.ComputePoolNutrition(1f, 0.85f, nonFood: false), precision: 5);
        Assert.Equal(0f, DualMilkStoreMath.ComputePoolNutrition(-0.5f, 0.85f, nonFood: false), precision: 5);
        Assert.Equal(0.9f, DualMilkStoreMath.ComputePoolNutrition(0.9f, 0.05f, nonFood: true), precision: 5);
        Assert.Equal(0.6f, DualMilkStoreMath.ComputePoolNutrition(0.6f, 0f, nonFood: false), precision: 5);
    }

    [Fact]
    public void ComputeMirroredCharge_ClampsToFullChargeAmount()
    {
        Assert.Equal(0.51f, DualMilkStoreMath.ComputeMirroredCharge(0.51f, 1f), precision: 5);
        Assert.Equal(1f, DualMilkStoreMath.ComputeMirroredCharge(2.3f, 1f), precision: 5);
        Assert.Equal(0f, DualMilkStoreMath.ComputeMirroredCharge(-0.2f, 1f), precision: 5);
        Assert.Equal(0f, DualMilkStoreMath.ComputeMirroredCharge(0.5f, 0f), precision: 5);
    }

    [Fact]
    public void ComputeDynamicSuckleMinNutrition_SmallBreastScalesDown_LargeStaysBase()
    {
        // 大胸（满池 1.2 营养）：维持原版 0.248
        Assert.Equal(0.248f, DualMilkStoreMath.ComputeDynamicSuckleMinNutrition(0.248f, 1.2f), precision: 5);
        // 小胸（满池 0.20 营养）：45% = 0.09
        Assert.Equal(0.09f, DualMilkStoreMath.ComputeDynamicSuckleMinNutrition(0.248f, 0.20f), precision: 5);
        // 极小胸（满池 0.05 营养）：兜底 0.04
        Assert.Equal(0.04f, DualMilkStoreMath.ComputeDynamicSuckleMinNutrition(0.248f, 0.05f), precision: 5);
        // 无有效容量时回退 baseMin
        Assert.Equal(0.248f, DualMilkStoreMath.ComputeDynamicSuckleMinNutrition(0.248f, 0f), precision: 5);
    }

    [Fact]
    public void CapDrainByWithdrawalStock_CapsLargeWantNotSmallWant()
    {
        // 大 want（全抽 10）在 0.85 效率下被封顶至可用库存 2 * 0.85 = 1.7
        Assert.Equal(1.7f, DualMilkStoreMath.CapDrainByWithdrawalStock(10f, 2f, 0.85f), precision: 4);
        // 小 want（婴儿吸 0.3）不被误扣
        Assert.Equal(0.3f, DualMilkStoreMath.CapDrainByWithdrawalStock(0.3f, 2f, 0.85f), precision: 4);
    }

    [Fact]
    public void ComputeHindmilkRatio_HighFillIsForemilk_LowFillIsHindmilk()
    {
        float fore = DualMilkStoreMath.ComputeHindmilkRatio(0.8f, 0.6f);
        float hind = DualMilkStoreMath.ComputeHindmilkRatio(0.3f, 0.1f);
        Assert.InRange(fore, 0f, 0.15f);
        Assert.InRange(hind, 0.75f, 1f);
        Assert.True(hind > fore);
    }
}
