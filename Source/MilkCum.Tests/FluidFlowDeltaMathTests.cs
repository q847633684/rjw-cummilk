using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class FluidFlowDeltaMathTests
{
    [Fact]
    public void FirstSample_IsNeutral()
    {
        var st = new FluidFlowChannelState();
        sbyte dir = FluidFlowDeltaMath.UpdateFlow(ref st, 120f, 1.0f);
        Assert.Equal((sbyte)0, dir);
        Assert.Equal(0f, st.Intensity01, 4);
        Assert.True(st.Initialized);
    }

    [Fact]
    public void InflowAndOutflow_DetectedAndDecay()
    {
        var st = new FluidFlowChannelState();
        FluidFlowDeltaMath.UpdateFlow(ref st, 100f, 0f);

        // 噪声忽略
        Assert.Equal((sbyte)0, FluidFlowDeltaMath.UpdateFlow(ref st, 100.01f, 0.2f));

        // 流入
        Assert.Equal((sbyte)1, FluidFlowDeltaMath.UpdateFlow(ref st, 115f, 0.5f));
        Assert.True(st.Intensity01 >= 0.45f);

        // 保持期内平滑衰减
        Assert.Equal((sbyte)1, FluidFlowDeltaMath.UpdateFlow(ref st, 115f, 1.5f));

        // 超过保持期归零
        Assert.Equal((sbyte)0, FluidFlowDeltaMath.UpdateFlow(ref st, 115f, 3.0f));
        Assert.Equal(0f, st.Intensity01, 4);

        // 流出
        Assert.Equal((sbyte)-1, FluidFlowDeltaMath.UpdateFlow(ref st, 90f, 3.2f));
        Assert.True(st.Intensity01 >= 0.45f);
    }

    [Fact]
    public void EjaculationBurstMath_ScalesAndPulses()
    {
        float dSmall = FluidFlowDeltaMath.ComputeBurstDurationSec(5f);
        float dLarge = FluidFlowDeltaMath.ComputeBurstDurationSec(180f);
        Assert.InRange(dSmall, 3.2f, 6.5f);
        Assert.InRange(dLarge, 3.2f, 6.5f);
        Assert.True(dLarge > dSmall);

        Assert.Equal(0f, FluidFlowDeltaMath.ComputeSpurtPulse01(0f, 30f), 4);
        Assert.Equal(0f, FluidFlowDeltaMath.ComputeSpurtPulse01(1f, 30f), 4);
        Assert.True(FluidFlowDeltaMath.ComputeSpurtPulse01(0.125f, 30f) > 0.5f);

        Assert.Equal(0f, FluidFlowDeltaMath.ComputeSmoothFill01(0f), 4);
        Assert.Equal(1f, FluidFlowDeltaMath.ComputeSmoothFill01(1f), 4);
        Assert.True(FluidFlowDeltaMath.ComputeSmoothFill01(0.5f) > 0.7f);
    }
}
