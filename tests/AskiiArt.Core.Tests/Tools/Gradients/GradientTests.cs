// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Gradients;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// The gradient's line and its nodes (ADR 0084), apart from how they're drawn.
public sealed class GradientTests
{
    private const int StartId = 0;
    private const int EndId = 1;

    private readonly Gradient _gradient = Gradient.Between(new(0.5, 0.5), new(8.5, 0.5), GradientEnds.DarkToLight);

    [Fact]
    public void ANewGradient_HasANodeAtEachEnd_WithTheEndsValues()
    {
        var gradient = Gradient.Between(new(1.5, 2.5), new(3.5, 4.5), GradientEnds.FadeOut);

        Assert.Equal(
            [new GradientNode(StartId, 0, GradientInk.Darkest), new GradientNode(EndId, 1, GradientInk.Darkest, 0)],
            gradient.Nodes);
        Assert.Equal(new CanvasPoint(1.5, 2.5), gradient.PointAt(0));
        Assert.Equal(new CanvasPoint(3.5, 4.5), gradient.PointAt(1));
        Assert.True(gradient.IsEnd(StartId));
        Assert.True(gradient.IsEnd(EndId));
    }

    [Theory]
    [InlineData(0.5, 0)]
    [InlineData(4.5, 0.5)]
    [InlineData(8.5, 1)]
    [InlineData(-3.5, -0.5)]
    [InlineData(12.5, 1.5)]
    public void APointsPosition_IsHowFarAlongTheLineItIs_PastTheEndsToo(double x, double expected)
    {
        Assert.Equal(expected, _gradient.PositionOf(new(x, 0.5), 0.5), 9);
        Assert.Equal(expected, _gradient.PositionOf(new(x, 7.5), 0.5), 9);
    }

    // Cells half as wide as they're tall make this line run at 45° on screen, so a point straight above its end is
    // halfway along it.
    [Fact]
    public void APointsPosition_GoesStraightAcrossToTheLine_AsItLooksOnScreen()
    {
        var gradient = Gradient.Between(new(0, 0), new(4, 2), GradientEnds.DarkToLight);

        Assert.Equal(0.5, gradient.PositionOf(new(4, 0), 0.5), 9);
        Assert.Equal(0.8, gradient.PositionOf(new(4, 0), 1), 9);
    }

    [Fact]
    public void AnAddedNode_GoesBetweenTheOthers_WithAnIdOfItsOwn()
    {
        var (withOne, first) = _gradient.Add(0.75, GradientInk.Darkest, 1);
        var (withTwo, second) = withOne.Add(0.25, GradientInk.Lightest, 0.5);

        Assert.Equal([StartId, second.Id, first.Id, EndId], withTwo.Nodes.Select(node => node.Id));
        Assert.Equal(0.25, withTwo.Find(second.Id)!.Value.Position);
        Assert.Equal(2, _gradient.Nodes.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ANodeAddedOnAnEnd_IsStillAMiddleNode(double position)
    {
        var (gradient, added) = _gradient.Add(position, GradientInk.Darkest, 1);

        Assert.False(gradient.IsEnd(added.Id));
        Assert.Equal([StartId, added.Id, EndId], gradient.Nodes.Select(node => node.Id));
    }

    [Fact]
    public void ASlidNode_PassesOtherMiddleNodes_ButNotTheEnds()
    {
        var (withOne, first) = _gradient.Add(0.25, GradientInk.Darkest, 1);
        var (gradient, second) = withOne.Add(0.5, GradientInk.Lightest, 1);

        var passed = gradient.Slide(first.Id, 0.75);
        Assert.Equal([StartId, second.Id, first.Id, EndId], passed.Nodes.Select(node => node.Id));

        var pastTheEnd = gradient.Slide(first.Id, 1.5);
        Assert.Equal([StartId, second.Id, first.Id, EndId], pastTheEnd.Nodes.Select(node => node.Id));
        Assert.Equal(1, pastTheEnd.Find(first.Id)!.Value.Position);

        Assert.Throws<ArgumentException>(() => gradient.Slide(StartId, 0.5));
    }

    [Fact]
    public void MovingAnEnd_KeepsTheMiddleNodes_WhereTheyAreAlongTheLine()
    {
        var (gradient, middle) = _gradient.Add(0.5, GradientInk.Darkest, 1);

        var moved = gradient.MoveEnd(EndId, new(0.5, 4.5));

        Assert.Equal(new CanvasPoint(0.5, 4.5), moved.End);
        Assert.Equal(new CanvasPoint(0.5, 2.5), moved.PointAt(moved.Find(middle.Id)!.Value.Position));
        Assert.Equal(new CanvasPoint(2.5, 0.5), gradient.MoveEnd(StartId, new(2.5, 0.5)).Start);
        Assert.Throws<ArgumentException>(() => gradient.MoveEnd(middle.Id, new(1, 1)));
    }

    [Fact]
    public void WithoutAnEnd_TheLineEndsAtTheNextNode_AndTheOthersStayWhereTheyAre()
    {
        var (withOne, first) = _gradient.Add(0.25, GradientInk.Darkest, 1);
        var (gradient, second) = withOne.Add(0.5, GradientInk.Lightest, 1);

        var withoutStart = gradient.Remove(StartId);
        Assert.Equal([first.Id, second.Id, EndId], withoutStart.Nodes.Select(node => node.Id));
        Assert.Equal(new CanvasPoint(2.5, 0.5), withoutStart.Start);
        Assert.Equal(new CanvasPoint(4.5, 0.5), withoutStart.PointAt(withoutStart.Nodes[1].Position));
        Assert.Equal(new CanvasPoint(8.5, 0.5), withoutStart.End);

        var withoutEnd = gradient.Remove(EndId);
        Assert.Equal([StartId, first.Id, second.Id], withoutEnd.Nodes.Select(node => node.Id));
        Assert.Equal(new CanvasPoint(2.5, 0.5), withoutEnd.PointAt(withoutEnd.Nodes[1].Position));
        Assert.Equal(new CanvasPoint(4.5, 0.5), withoutEnd.End);
    }

    [Fact]
    public void WithoutAMiddleNode_TheLineStays()
    {
        var (gradient, added) = _gradient.Add(0.25, GradientInk.Darkest, 1);

        Assert.Equal(_gradient, gradient.Remove(added.Id));
    }

    // Once every other node has been slid right onto the far end, there'd be no line left to keep.
    [Fact]
    public void WithoutAnEnd_WhenTheNextNodeIsOnTheOther_TheLineStays()
    {
        var (gradient, added) = _gradient.Add(1, GradientInk.Darkest, 1);

        var rest = gradient.Remove(StartId);

        Assert.Equal(_gradient.Start, rest.Start);
        Assert.Equal(_gradient.End, rest.End);
        Assert.Equal([(added.Id, 0.0), (EndId, 1.0)], rest.Nodes.Select(node => (node.Id, node.Position)));
    }

    [Fact]
    public void TheLastTwoNodes_CantBeRemoved() =>
        Assert.Throws<InvalidOperationException>(() => _gradient.Remove(StartId));

    [Fact]
    public void ChangingANode_LeavesItWhereItIs()
    {
        var changed = _gradient.With(new GradientNode(EndId, 0.2, GradientInk.Darkest, 0.5));

        Assert.Equal(new GradientNode(EndId, 1, GradientInk.Darkest, 0.5), changed.Nodes[1]);
        Assert.Throws<ArgumentException>(() => _gradient.With(new GradientNode(7, 0, GradientInk.Darkest)));
    }

    [Fact]
    public void GradientsThatAreTheSame_AreEqual()
    {
        var same = Gradient.Between(new(0.5, 0.5), new(8.5, 0.5), GradientEnds.DarkToLight);

        Assert.Equal(_gradient, same);
        Assert.Equal(_gradient.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(_gradient, same.MoveEnd(EndId, new(7.5, 0.5)));
    }
}
