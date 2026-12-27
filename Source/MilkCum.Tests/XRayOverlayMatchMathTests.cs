using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class XRayOverlayMatchMathTests
{
    [Theory]
    [InlineData(XRayOverlaySexFilter.Any, true, true)]
    [InlineData(XRayOverlaySexFilter.Any, false, true)]
    [InlineData(XRayOverlaySexFilter.FemaleOnly, false, true)]
    [InlineData(XRayOverlaySexFilter.FemaleOnly, true, false)]
    [InlineData(XRayOverlaySexFilter.MaleOnly, true, true)]
    [InlineData(XRayOverlaySexFilter.MaleOnly, false, false)]
    public void MatchesSex_FiltersCorrectly(XRayOverlaySexFilter filter, bool isMale, bool expected)
    {
        Assert.Equal(expected, XRayOverlayMatchMath.MatchesSex(filter, isMale));
    }

    [Fact]
    public void MatchesProgress_RespectsOpenAndClosedBounds()
    {
        Assert.True(XRayOverlayMatchMath.MatchesProgress(0.0f, -1f, 2f));
        Assert.True(XRayOverlayMatchMath.MatchesProgress(1.0f, -1f, 2f));
        Assert.True(XRayOverlayMatchMath.MatchesProgress(0.25f, 0.25f, 0.75f));
        Assert.True(XRayOverlayMatchMath.MatchesProgress(0.75f, 0.25f, 0.75f));
        Assert.False(XRayOverlayMatchMath.MatchesProgress(0.24f, 0.25f, 0.75f));
        Assert.False(XRayOverlayMatchMath.MatchesProgress(0.76f, 0.25f, 0.75f));
    }

    [Fact]
    public void MatchesStringList_WildcardAndCaseInsensitive()
    {
        Assert.True(XRayOverlayMatchMath.MatchesStringList(null, "Human"));
        Assert.True(XRayOverlayMatchMath.MatchesStringList(System.Array.Empty<string>(), null));
        Assert.True(XRayOverlayMatchMath.MatchesStringList(new[] { "Human", "Ratkin" }, "ratkin"));
        Assert.False(XRayOverlayMatchMath.MatchesStringList(new[] { "Human", "Ratkin" }, "Kurin"));
        Assert.False(XRayOverlayMatchMath.MatchesStringList(new[] { "Human" }, null));
    }

    [Fact]
    public void ComputeSpecificityScore_OrdersMostSpecificFirst()
    {
        int generic = XRayOverlayMatchMath.ComputeSpecificityScore(false, false, false, false, 0);
        int hediff = XRayOverlayMatchMath.ComputeSpecificityScore(false, false, true, false, 0);
        int race = XRayOverlayMatchMath.ComputeSpecificityScore(true, false, false, false, 0);
        int raceXeno = XRayOverlayMatchMath.ComputeSpecificityScore(true, true, false, false, 0);
        int genericHighPrio = XRayOverlayMatchMath.ComputeSpecificityScore(false, false, false, false, 5);

        Assert.True(raceXeno > race);
        Assert.True(race > hediff);
        Assert.True(hediff > genericHighPrio);
        Assert.True(genericHighPrio > generic);
    }

    [Fact]
    public void ComputeProgressScale_ClampsAndHandlesDisabled()
    {
        Assert.Equal(1f, XRayOverlayMatchMath.ComputeProgressScale(0.5f, false, 0.2f, 2f));
        Assert.Equal(0.5f, XRayOverlayMatchMath.ComputeProgressScale(-0.3f, true, 0.5f, 1.5f), 3);
        Assert.Equal(1.0f, XRayOverlayMatchMath.ComputeProgressScale(0.5f, true, 0.5f, 1.5f), 3);
        Assert.Equal(1.5f, XRayOverlayMatchMath.ComputeProgressScale(1.8f, true, 0.5f, 1.5f), 3);
    }

    [Fact]
    public void ComputeMultiInstanceOffset_CentersSingleAndSpreadsMulti()
    {
        XRayOverlayMatchMath.ComputeMultiInstanceOffset(0, 1, 0.1f, 0.06f, out float dx1, out float dy1);
        Assert.Equal(0f, dx1, 4);
        Assert.Equal(0f, dy1, 4);

        XRayOverlayMatchMath.ComputeMultiInstanceOffset(0, 2, 0.1f, 0.06f, out float ax, out float ay);
        XRayOverlayMatchMath.ComputeMultiInstanceOffset(1, 2, 0.1f, 0.06f, out float bx, out float by);
        Assert.Equal(-ax, bx, 4);
        Assert.Equal(-ay, by, 4);
        Assert.True(bx > ax);

        XRayOverlayMatchMath.ComputeMultiInstanceOffset(0, 4, 0.1f, 0.06f, out float cx0, out float cy0);
        XRayOverlayMatchMath.ComputeMultiInstanceOffset(2, 4, 0.1f, 0.06f, out float cx2, out float cy2);
        Assert.Equal(cx0, cx2, 4);
        Assert.Equal(-cy0, cy2, 4);
    }

    [Fact]
    public void ComputePulseAlpha_ClampsToUnitInterval()
    {
        Assert.Equal(0.8f, XRayOverlayMatchMath.ComputePulseAlpha(0.8f, 0f, 0.5f, 1.2f), 4);
        float hi = XRayOverlayMatchMath.ComputePulseAlpha(0.9f, 1f, 0.5f, (float)(System.Math.PI * 0.5));
        float lo = XRayOverlayMatchMath.ComputePulseAlpha(0.1f, 1f, 0.5f, (float)(System.Math.PI * 1.5));
        Assert.Equal(1f, hi, 4);
        Assert.Equal(0f, lo, 4);
    }

    [Fact]
    public void ComputeCycleTimelinePos01_IsMonotonicAcrossStages()
    {
        float bStart = XRayOverlayMatchMath.ComputeCycleTimelinePos01("Bleeding", 0f);
        float bEnd = XRayOverlayMatchMath.ComputeCycleTimelinePos01("Bleeding", 1f);
        float fMid = XRayOverlayMatchMath.ComputeCycleTimelinePos01("Follicular", 0.5f);
        float oMid = XRayOverlayMatchMath.ComputeCycleTimelinePos01("Ovulatory", 0.5f);
        float lMid = XRayOverlayMatchMath.ComputeCycleTimelinePos01("Luteal", 0.5f);
        float lEnd = XRayOverlayMatchMath.ComputeCycleTimelinePos01("Luteal", 1.5f);

        Assert.Equal(0f, bStart, 4);
        Assert.True(bEnd > bStart);
        Assert.True(fMid > bEnd);
        Assert.True(oMid > fMid);
        Assert.True(lMid > oMid);
        Assert.Equal(1f, lEnd, 4);
    }
}
