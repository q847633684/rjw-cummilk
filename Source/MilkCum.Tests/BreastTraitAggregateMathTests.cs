using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class BreastTraitAggregateMathTests
{
    [Fact]
    public void CapacityWeightedAverage_MixedBreasts_UsesCapacityWeights()
    {
        // 仿生 0.4 clog × 容量 2；自然 1.0 × 容量 1 → (0.8+1)/3 ≈ 0.6
        float[] caps = { 2f, 1f };
        float[] vals = { 0.4f, 1f };
        Assert.Equal(0.6f, BreastTraitAggregateMath.CapacityWeightedAverage(caps, vals, 1f), precision: 4);
    }

    [Fact]
    public void CapacityWeightedReabsorbOverride_BlendsFallbackAndReturnsMinusOneWhenNone()
    {
        float[] caps = { 1f, 1f };
        float[] none = { -1f, -1f };
        Assert.Equal(-1f, BreastTraitAggregateMath.CapacityWeightedReabsorbOverride(caps, none, 0.5f));

        float[] mixed = { -1f, 1f };
        Assert.Equal(0.75f, BreastTraitAggregateMath.CapacityWeightedReabsorbOverride(caps, mixed, 0.5f), precision: 4);
    }

    [Fact]
    public void CapacityWeightedAllow_RequiresHalfCapacity()
    {
        Assert.True(BreastTraitAggregateMath.CapacityWeightedAllow(new[] { 1f, 1f }, new[] { true, false }));
        Assert.False(BreastTraitAggregateMath.CapacityWeightedAllow(new[] { 1f, 3f }, new[] { true, false }));
        Assert.False(BreastTraitAggregateMath.CapacityWeightedAllow(new[] { 2f, 2f }, new[] { false, false }));
    }

    [Fact]
    public void CapacityWeightedAverage_EqualBlend_QualityFloorAndCap()
    {
        // 左仿生 floor 0.65 / cap 0.85；右自然 0 / 1；等容量 → 0.325 / 0.925
        float[] caps = { 1f, 1f };
        Assert.Equal(0.325f, BreastTraitAggregateMath.CapacityWeightedAverage(caps, new[] { 0.65f, 0f }, 0f), precision: 4);
        Assert.Equal(0.925f, BreastTraitAggregateMath.CapacityWeightedAverage(caps, new[] { 0.85f, 1f }, 1f), precision: 4);
    }

    [Fact]
    public void SlimeStretch_VisualCurve_ReachesPeakAt1_5WithoutTruncation()
    {
        const float slime = 1.5f;
        float atBase = LactationPhysiologyMath.BreastVisualSeverityDelta(1f, slime);
        float atNaturalCap = LactationPhysiologyMath.BreastVisualSeverityDelta(1.2f, slime);
        float atSlimeCap = LactationPhysiologyMath.BreastVisualSeverityDelta(1.5f, slime);
        Assert.Equal(0.10f, atBase, precision: 4);
        Assert.True(atNaturalCap > atBase);
        Assert.True(atSlimeCap > atNaturalCap);
        Assert.Equal(0.28f, atSlimeCap, precision: 4);
        Assert.Equal(0.28f, BreastTraitAggregateMath.ExpectedVisualDeltaAtStretchCap(slime), precision: 4);
    }
}
