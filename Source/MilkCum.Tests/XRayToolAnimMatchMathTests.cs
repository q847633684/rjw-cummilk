using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class XRayToolAnimMatchMathTests
{
    [Theory]
    [InlineData(0f, 1.4f, 0f)]
    [InlineData(1f, 1.4f, 1f)]
    [InlineData(3f, 1.4f, 1.4f)]
    [InlineData(6f, 1.4f, 1.4f)]
    public void ComputeClampedToolSpeedScale_CapsHighSpeedsAndPausesAtZero(float tickRate, float cap, float expected)
    {
        Assert.Equal(expected, XRayToolAnimMatchMath.ComputeClampedToolSpeedScale(tickRate, cap), 4);
    }

    [Fact]
    public void SelectToolFrameIndex_SupportsLoopPingPongAndEjacDwell()
    {
        Assert.Equal(0, XRayToolAnimMatchMath.SelectToolFrameIndex(0.0f, false, 12, pingPong: true));
        Assert.Equal(11, XRayToolAnimMatchMath.SelectToolFrameIndex(0.5f, false, 12, pingPong: true));
        Assert.Equal(6, XRayToolAnimMatchMath.SelectToolFrameIndex(0.75f, false, 12, pingPong: true));

        for (int i = 0; i < 40; i++)
        {
            float p = i * 0.07f;
            int idxNormal = XRayToolAnimMatchMath.SelectToolFrameIndex(p, false, 24, pingPong: false);
            int idxEjac = XRayToolAnimMatchMath.SelectToolFrameIndex(p, true, 24, pingPong: false);
            Assert.InRange(idxNormal, 0, 23);
            Assert.InRange(idxEjac, 9, 14);
        }
    }

    [Fact]
    public void ComputeToolSpecificityScore_PrioritizesBuildingAndJob()
    {
        int generic = XRayToolAnimMatchMath.ComputeToolSpecificityScore(false, false, false, false, false, 0);
        int hediff = XRayToolAnimMatchMath.ComputeToolSpecificityScore(false, true, false, false, false, 0);
        int apparel = XRayToolAnimMatchMath.ComputeToolSpecificityScore(false, false, true, false, false, 0);
        int job = XRayToolAnimMatchMath.ComputeToolSpecificityScore(true, false, false, false, false, 0);
        int building = XRayToolAnimMatchMath.ComputeToolSpecificityScore(false, false, false, false, true, 0);

        Assert.True(building > job);
        Assert.True(job > apparel);
        Assert.True(apparel > hediff);
        Assert.True(hediff > generic);
    }
}
