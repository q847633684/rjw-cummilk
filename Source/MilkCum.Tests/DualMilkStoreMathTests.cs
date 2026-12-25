using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class DualMilkStoreMathTests
{
    [Fact]
    public void SplitDrain_Food_ProportionalByNutrition()
    {
        // Charge 0.5 nut + pool 1×0.85 = 0.85 → total 1.35; want 0.675 → half each store
        DualMilkStoreMath.SplitDrain(0.675f, charge: 0.5f, poolFullness: 1f, perUnit: 0.85f, nonFood: false,
            out float c, out float p);
        Assert.InRange(c, 0.24f, 0.26f);
        Assert.InRange(p, 0.49f, 0.51f);
    }

    [Fact]
    public void SplitDrain_NonFood_IgnoresPerUnitFallback()
    {
        DualMilkStoreMath.SplitDrain(0.5f, charge: 0.5f, poolFullness: 0.5f, perUnit: 0.05f, nonFood: true,
            out float c, out float p);
        Assert.Equal(0.25f, c, precision: 5);
        Assert.Equal(0.25f, p, precision: 5);
    }

    [Fact]
    public void SplitDrain_ZeroPerUnit_DegradesToPoolUnits()
    {
        DualMilkStoreMath.SplitDrain(1f, charge: 0.4f, poolFullness: 0.6f, perUnit: 0f, nonFood: false,
            out float c, out float p);
        Assert.Equal(0.4f, c, precision: 5);
        Assert.Equal(0.6f, p, precision: 5);
    }

    [Fact]
    public void TotalNutrition_And_PoolEquivalent_RoundTrip()
    {
        float charge = 0.85f;
        float pool = 1f;
        float per = 0.85f;
        float nut = DualMilkStoreMath.TotalNutrition(charge, pool, per, nonFood: false);
        float eq = DualMilkStoreMath.TotalPoolEquivalent(charge, pool, per, nonFood: false);
        Assert.Equal(1.7f, nut, precision: 5);
        Assert.Equal(2f, eq, precision: 5);
    }

    [Fact]
    public void SplitDrain_Empty_ReturnsZero()
    {
        DualMilkStoreMath.SplitDrain(1f, 0f, 0f, 0.85f, false, out float c, out float p);
        Assert.Equal(0f, c);
        Assert.Equal(0f, p);
    }

    [Fact]
    public void TotalNutrition_NonFood_IncludesPool()
    {
        float nut = DualMilkStoreMath.TotalNutrition(0.1f, poolFullness: 0.9f, perUnit: 0.05f, nonFood: true);
        Assert.Equal(1f, nut, precision: 5);
    }

    [Fact]
    public void SplitDrain_Food_PoolTakeNeverExceedsFullness()
    {
        DualMilkStoreMath.SplitDrain(10f, charge: 0f, poolFullness: 0.01f, perUnit: 0.85f, nonFood: false,
            out float c, out float p);
        Assert.Equal(0f, c, precision: 5);
        Assert.True(p <= 0.01f + DualMilkStoreMath.Epsilon);
    }

    [Fact]
    public void ComputeChargeRelease_RespectsRoomAndCharge()
    {
        DualMilkStoreMath.ComputeChargeRelease(
            chargeNutrition: 0.17f, roomPoolUnits: 0.5f, perUnit: 0.85f,
            nonFood: false, maxReleasePoolUnits: 0.4f,
            out float used, out float added);
        Assert.Equal(0.2f, added, precision: 4); // 0.17 / 0.85 = 0.2
        Assert.Equal(0.17f, used, precision: 4);

        DualMilkStoreMath.ComputeChargeRelease(
            chargeNutrition: 2f, roomPoolUnits: 0.15f, perUnit: 0.85f,
            nonFood: false, maxReleasePoolUnits: 0.4f,
            out float used2, out float added2);
        Assert.Equal(0.15f, added2, precision: 4);
        Assert.True(used2 <= 2f);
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
