// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Gradients;

namespace AskiiArt.Core.Tests.Tools.Gradients;

public sealed class MidpointCurveTests
{
    [Fact]
    public void WithoutAMidpoint_TheGradientGoesEvenly() => Assert.Equal(0.3, MidpointCurve.MixAt(0.3, null));

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.2)]
    [InlineData(0.5)]
    [InlineData(0.95)]
    public void WithOne_ItIsHalfwayThere_AndGoesFromOneNodeToTheOther(double midpoint)
    {
        Assert.Equal(0, MidpointCurve.MixAt(0, midpoint));
        Assert.Equal(0.5, MidpointCurve.MixAt(midpoint, midpoint), 12);
        Assert.Equal(1, MidpointCurve.MixAt(1, midpoint));

        var mixes = Enumerable.Range(0, 101).Select(step => MidpointCurve.MixAt(step / 100.0, midpoint)).ToArray();
        Assert.Equal(mixes.Order(), mixes);
    }

    [Theory]
    [InlineData(0.8, 0.3)]
    [InlineData(0.8, 0.8)]
    [InlineData(0.1, 0.6)]
    [InlineData(0.5, 0.25)]
    public void Splitting_LeavesTheCurveAsItWas(double midpoint, double fraction)
    {
        var atNode = MidpointCurve.MixAt(fraction, midpoint);

        var (before, after) = MidpointCurve.Split(midpoint, fraction);

        for (var at = 0.0; at <= 1; at += 0.05)
        {
            var first = MidpointCurve.MixAt(at * fraction, midpoint);
            Assert.Equal(first, atNode * MidpointCurve.MixAt(at, before), 12);

            var second = MidpointCurve.MixAt(double.Lerp(fraction, 1, at), midpoint);
            Assert.Equal(second, double.Lerp(atNode, 1, MidpointCurve.MixAt(at, after)), 12);
        }

        Assert.Equal(midpoint, MidpointCurve.Join(before, after)!.Value, 12);
    }

    [Fact]
    public void SplittingOnANode_LeavesTheWholeCurveOnTheOtherSide()
    {
        Assert.Equal((null, 0.8), MidpointCurve.Split(0.8, 0));
        Assert.Equal((0.8, null), MidpointCurve.Split(0.8, 1));
        Assert.Equal((null, null), MidpointCurve.Split(null, 0.4));
        Assert.Null(MidpointCurve.Join(null, null));
    }

    // Two midpoints hard against one node would make one even harder.
    [Fact]
    public void Joining_KeepsTheMidpointClearOfTheNodes()
    {
        Assert.Equal(MidpointCurve.Highest, MidpointCurve.Join(0.95, 0.95));
        Assert.Equal(MidpointCurve.Lowest, MidpointCurve.Join(0.05, 0.05));
    }
}
