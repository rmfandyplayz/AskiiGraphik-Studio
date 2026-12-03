// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Gradients;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// The gradient's line, its nodes (ADR 0084) and its midpoints (ADR 0085), apart from how they're drawn.
public sealed class GradientTests
{
    private const int StartId = 0;
    private const int EndId = 1;

    private static readonly GradientNodeValues _dark = new(GradientInk.Darkest);
    private static readonly GradientNodeValues _light = new(GradientInk.Lightest);

    private readonly Gradient _gradient = Gradient.Between(new(0.5, 0.5), new(8.5, 0.5), GradientEnds.DarkToLight);

    [Fact]
    public void ANewGradient_HasANodeAtEachEnd_WithTheEndsValues()
    {
        var gradient = Gradient.Between(new(1.5, 2.5), new(3.5, 4.5), GradientEnds.FadeOut);

        Assert.Equal(
            [new GradientNode(StartId, 0, _dark), new GradientNode(EndId, 1, _dark with { Density = 0 })],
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
        var (withOne, first) = _gradient.Add(0.75, _dark);
        var (withTwo, second) = withOne.Add(0.25, _light);

        Assert.Equal([StartId, second.Id, first.Id, EndId], withTwo.Nodes.Select(node => node.Id));
        Assert.Equal(0.25, withTwo.Find(second.Id)!.Value.Position);
        Assert.Equal(2, _gradient.Nodes.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ANodeAddedOnAnEnd_IsStillAMiddleNode(double position)
    {
        var (gradient, added) = _gradient.Add(position, _dark);

        Assert.False(gradient.IsEnd(added.Id));
        Assert.Equal([StartId, added.Id, EndId], gradient.Nodes.Select(node => node.Id));
    }

    [Fact]
    public void ASlidNode_PassesOtherMiddleNodes_ButNotTheEnds()
    {
        var (withOne, first) = _gradient.Add(0.25, _dark);
        var (gradient, second) = withOne.Add(0.5, _light);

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
        var (gradient, middle) = _gradient.Add(0.5, _dark);

        var moved = gradient.MoveEnd(EndId, new(0.5, 4.5));

        Assert.Equal(new CanvasPoint(0.5, 4.5), moved.End);
        Assert.Equal(new CanvasPoint(0.5, 2.5), moved.PointAt(moved.Find(middle.Id)!.Value.Position));
        Assert.Equal(new CanvasPoint(2.5, 0.5), gradient.MoveEnd(StartId, new(2.5, 0.5)).Start);
        Assert.Throws<ArgumentException>(() => gradient.MoveEnd(middle.Id, new(1, 1)));
    }

    [Fact]
    public void WithoutAnEnd_TheLineEndsAtTheNextNode_AndTheOthersStayWhereTheyAre()
    {
        var (withOne, first) = _gradient.Add(0.25, _dark);
        var (gradient, second) = withOne.Add(0.5, _light);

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
        var (gradient, added) = _gradient.Add(0.25, _dark);

        Assert.Equal(_gradient, gradient.Remove(added.Id));
    }

    // Once every other node has been slid right onto the far end, there'd be no line left to keep.
    [Fact]
    public void WithoutAnEnd_WhenTheNextNodeIsOnTheOther_TheLineStays()
    {
        var (gradient, added) = _gradient.Add(1, _dark);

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
        var changed = _gradient.With(EndId, _dark);

        Assert.Equal(new GradientNode(EndId, 1, _dark), changed.Nodes[1]);
        Assert.Throws<ArgumentException>(() => _gradient.With(7, _dark));
    }

    [Fact]
    public void AMidpoint_IsPlacedBetweenTwoNodes_AndPlacingAnotherMovesIt()
    {
        var (gradient, middle) = _gradient.Add(0.5, _dark);
        Assert.Empty(gradient.Midpoints);

        Assert.Equal(StartId, gradient.NodeBefore(0.2).Id);
        Assert.Equal(middle.Id, gradient.NodeBefore(0.6).Id);

        var placed = gradient.PlaceMidpoint(middle.Id, 0.6);
        Assert.Equal(0.6, placed.MidpointAfter(middle.Id)!.Value, 9);
        Assert.Null(placed.MidpointAfter(StartId));
        Assert.Null(placed.MidpointAfter(EndId));

        var moved = placed.PlaceMidpoint(middle.Id, 0.9);
        var midpoint = Assert.Single(moved.Midpoints);
        Assert.Equal(middle.Id, midpoint.NodeId);
        Assert.Equal(0.9, midpoint.Position, 9);

        Assert.Equal(gradient, moved.RemoveMidpoint(middle.Id));
        Assert.Throws<ArgumentException>(() => gradient.PlaceMidpoint(EndId, 0.9));
    }

    // Right on a node, there'd be nothing of the gradient on one side of it.
    [Fact]
    public void AMidpoint_StaysClearOfTheNodes()
    {
        Assert.Equal(0.05, _gradient.PlaceMidpoint(StartId, -2).MidpointAfter(StartId)!.Value, 9);
        Assert.Equal(0.95, _gradient.PlaceMidpoint(StartId, 1).MidpointAfter(StartId)!.Value, 9);
    }

    // Nodes slid onto each other leave nothing of the line between them.
    [Fact]
    public void BetweenTwoNodesAtOnePlace_ThereIsNoMidpointToSee_OrToPlace()
    {
        var (withOne, first) = _gradient.Add(0.5, _dark);
        var (withTwo, second) = withOne.Add(0.75, _light);
        var gradient = withTwo.PlaceMidpoint(first.Id, 0.6).Slide(second.Id, 0.5);

        Assert.Empty(gradient.Midpoints);
        Assert.Equal(second.Id, gradient.NodeBefore(0.5).Id);
        Assert.Equal(gradient, gradient.PlaceMidpoint(first.Id, 0.5));
        Assert.Equal(second.Id, gradient.Slide(first.Id, 1).NodeBefore(1).Id);
    }

    [Fact]
    public void AMidpoint_GoesWithTheNodeBeforeIt_AsFarAlongTheWayToTheNext()
    {
        var (withMiddle, middle) = _gradient.Add(0.5, _dark);
        var gradient = withMiddle.PlaceMidpoint(StartId, 0.4).PlaceMidpoint(middle.Id, 0.75);

        var slid = gradient.Slide(middle.Id, 0.25);

        Assert.Equal(0.2, slid.MidpointAfter(StartId)!.Value, 9);
        Assert.Equal(0.625, slid.MidpointAfter(middle.Id)!.Value, 9);
        Assert.Equal(0.4, gradient.MoveEnd(EndId, new(0.5, 4.5)).MidpointAfter(StartId)!.Value, 9);
    }

    [Fact]
    public void RemovingANodeJustAdded_BringsBackTheMidpointAsItWas()
    {
        var gradient = _gradient.PlaceMidpoint(StartId, 0.8);

        var (withNode, added) = gradient.Add(0.3, _dark);
        Assert.Equal(2, withNode.Midpoints.Count());

        Assert.Equal(0.8, withNode.Remove(added.Id).MidpointAfter(StartId)!.Value, 9);
    }

    [Fact]
    public void WithoutItsEnd_ANodeThatBecomesTheLast_LosesItsMidpoint()
    {
        var (withMiddle, middle) = _gradient.Add(0.5, _dark);
        var gradient = withMiddle.PlaceMidpoint(StartId, 0.1).PlaceMidpoint(middle.Id, 0.75).Remove(EndId);

        Assert.Equal(StartId, Assert.Single(gradient.Midpoints).NodeId);
        Assert.Equal(0.2, gradient.MidpointAfter(StartId)!.Value, 9);
        Assert.Null(gradient.Find(middle.Id)!.Value.Midpoint);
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
