using System.Collections.Generic;
using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class FluidStratificationMathTests
{
    [Fact]
    public void DensityOrder_AllKinds_HeavyAtBottomLightAtTop()
    {
        var inputs = new List<FluidStratumInput>
        {
            new() { Kind = FluidStratumKind.GirlCum, Fraction = 0.1f, IsSelf = true, SourceId = 1 },
            new() { Kind = FluidStratumKind.Urine, Fraction = 0.1f, IsSelf = true, SourceId = 1 },
            new() { Kind = FluidStratumKind.Milk, Fraction = 0.1f, IsSelf = true, SourceId = 1 },
            new() { Kind = FluidStratumKind.Cum, Fraction = 0.1f, IsSelf = true, SourceId = 1 },
            new() { Kind = FluidStratumKind.Blood, Fraction = 0.1f, IsSelf = true, SourceId = 1 },
            new() { Kind = FluidStratumKind.LivingLatex, Fraction = 0.1f, IsSelf = true, SourceId = 1 },
        };

        var bands = new List<FluidStratumBand>();
        float total = FluidStratificationMath.ComputeStratifiedLayout(inputs, bands);

        Assert.Equal(0.6f, total, 4);
        Assert.Equal(6, bands.Count);
        Assert.Equal(FluidStratumKind.LivingLatex, inputs[bands[0].OriginalIndex].Kind);
        Assert.Equal(FluidStratumKind.Blood, inputs[bands[1].OriginalIndex].Kind);
        Assert.Equal(FluidStratumKind.Cum, inputs[bands[2].OriginalIndex].Kind);
        Assert.Equal(FluidStratumKind.Milk, inputs[bands[3].OriginalIndex].Kind);
        Assert.Equal(FluidStratumKind.Urine, inputs[bands[4].OriginalIndex].Kind);
        Assert.Equal(FluidStratumKind.GirlCum, inputs[bands[5].OriginalIndex].Kind);
    }

    [Fact]
    public void SameDensity_OwnBelowOthers_MixedWithMilkAndCum()
    {
        var inputs = new List<FluidStratumInput>
        {
            new() { Kind = FluidStratumKind.Urine, Fraction = 0.15f, IsSelf = false, SourceId = 42 },
            new() { Kind = FluidStratumKind.Urine, Fraction = 0.20f, IsSelf = true, SourceId = 1 },
            new() { Kind = FluidStratumKind.Milk, Fraction = 0.10f, IsSelf = false, SourceId = 12 },
            new() { Kind = FluidStratumKind.Cum, Fraction = 0.05f, IsSelf = false, SourceId = 7 },
        };

        var bands = new List<FluidStratumBand>();
        float total = FluidStratificationMath.ComputeStratifiedLayout(inputs, bands);

        Assert.Equal(0.50f, total, 4);
        Assert.Equal(FluidStratumKind.Cum, inputs[bands[0].OriginalIndex].Kind);
        Assert.Equal(FluidStratumKind.Milk, inputs[bands[1].OriginalIndex].Kind);
        Assert.Equal(FluidStratumKind.Urine, inputs[bands[2].OriginalIndex].Kind);
        Assert.True(inputs[bands[2].OriginalIndex].IsSelf);
        Assert.Equal(FluidStratumKind.Urine, inputs[bands[3].OriginalIndex].Kind);
        Assert.False(inputs[bands[3].OriginalIndex].IsSelf);
        Assert.Equal(0.50f, bands[3].Top01, 4);
    }

    [Fact]
    public void VolumeProportionality_HalfFullFullAndOverfill()
    {
        var emptyBands = new List<FluidStratumBand>();
        Assert.Equal(0f, FluidStratificationMath.ComputeStratifiedLayout(new List<FluidStratumInput>(), emptyBands), 4);
        Assert.Empty(emptyBands);

        var halfInputs = new List<FluidStratumInput>
        {
            new() { Kind = FluidStratumKind.Urine, Fraction = 0.50f, IsSelf = true, SourceId = 1 },
        };
        var halfBands = new List<FluidStratumBand>();
        Assert.Equal(0.50f, FluidStratificationMath.ComputeStratifiedLayout(halfInputs, halfBands), 4);
        Assert.Equal(0f, halfBands[0].Bottom01, 4);
        Assert.Equal(0.50f, halfBands[0].Top01, 4);

        var overInputs = new List<FluidStratumInput>
        {
            new() { Kind = FluidStratumKind.Cum, Fraction = 0.70f, IsSelf = false, SourceId = 2 },
            new() { Kind = FluidStratumKind.Urine, Fraction = 0.70f, IsSelf = true, SourceId = 1 },
        };
        var overBands = new List<FluidStratumBand>();
        Assert.Equal(1.0f, FluidStratificationMath.ComputeStratifiedLayout(overInputs, overBands), 4);
        Assert.Equal(0.50f, overBands[0].Top01, 4);
        Assert.Equal(1.00f, overBands[1].Top01, 4);
    }
}
