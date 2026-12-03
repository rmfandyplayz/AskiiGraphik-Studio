// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// Midpoints (ADR 0085): a Ctrl+click on the line places one, which says where the gradient is halfway between two nodes.
public sealed partial class GradientToolTests
{
    private const string HalfwayLate = "@@@%%#*+-...";

    private static readonly CanvasPoint _late = new(7.5, 1.5);

    [Fact]
    public void ACtrlClickOnTheLine_PlacesAMidpoint_WhereTheGradientIsHalfway_AsOneStep()
    {
        PlaceGradient();

        CtrlClick(new(7.5, 1.7));

        Assert.Equal([ToolMarkerKind.MidpointUnderPointer, ToolMarkerKind.Node, ToolMarkerKind.Node],
            Markers.Select(marker => marker.Kind));
        Assert.Equal(_late, Markers[0].Position);
        Assert.Equal(HalfwayLate, Row);

        _tool.Undo();
        Assert.Equal(2, Markers.Count);
        Assert.Equal(DarkToLight, Row);

        _tool.Redo();
        Assert.Equal(HalfwayLate, Row);
    }

    [Fact]
    public void CtrlDuringADrag_PlacesAMidpointAndMovesIt_AsOneStep()
    {
        PlaceGradient();

        Press(new(3.5, 1.5), ToolModifiers.Command);
        Move(new(7.5, 3.5), ToolModifiers.Command);
        Release(new(7.5, 3.5), ToolModifiers.Command);
        Assert.Equal(HalfwayLate, Row);

        _tool.Undo();
        Assert.Equal(DarkToLight, Row);
    }

    [Fact]
    public void AMidpoint_IsDraggedAlongTheLine_WithoutCtrl_AndNeverOntoANode()
    {
        PlaceGradient();
        CtrlClick(new(3.5, 1.5));
        Move(new(5.5, 3.5));
        Assert.Equal(ToolMarkerKind.Midpoint, Markers[0].Kind);

        Drag(new(3.5, 1.5), new(7.5, 3.5));
        Assert.Equal(_late, Markers[0].Position);
        Assert.Equal(HalfwayLate, Row);
        Assert.Equal(3, Markers.Count);

        Drag(_late, new(30.5, 1.5));
        Assert.Equal(9.1, Markers[0].Position.X, 9);

        _tool.Undo();
        Assert.Equal(HalfwayLate, Row);
    }

    [Fact]
    public void AnotherCtrlClickBetweenTheSameNodes_MovesTheMidpoint()
    {
        PlaceGradient();
        CtrlClick(new(3.5, 1.5));

        CtrlClick(_late);

        Assert.Equal(3, Markers.Count);
        Assert.Equal(HalfwayLate, Row);
    }

    [Fact]
    public void EachPairOfNodes_HasAMidpointOfItsOwn()
    {
        PlaceGradient();
        Click(new(5.5, 1.5));

        CtrlClick(new(2.5, 1.5));
        CtrlClick(new(8.5, 1.5));

        Assert.Equal([new CanvasPoint(2.5, 1.5), new CanvasPoint(8.5, 1.5)],
            Markers.Take(2).Select(marker => marker.Position));
        Assert.Equal(5, Markers.Count);
    }

    [Fact]
    public void ACtrlClickOnANode_OnlySelectsIt_AndOneAwayFromTheLineSelectsNone()
    {
        PlaceGradient();

        CtrlClick(_start);
        Assert.Equal([ToolMarkerKind.SelectedNode, ToolMarkerKind.Node], Markers.Select(marker => marker.Kind));

        CtrlClick(new(5.5, 3.5));
        Assert.Equal([ToolMarkerKind.Node, ToolMarkerKind.Node], Markers.Select(marker => marker.Kind));
        Assert.Equal(DarkToLight, Row);
    }

    [Fact]
    public void PlacingAMidpoint_KeepsTheNodeSelected()
    {
        PlaceGradient();
        Click(_start);

        CtrlClick(_late);

        Assert.Equal(ToolMarkerKind.SelectedNode, Markers[1].Kind);
    }

    [Fact]
    public void ARightClickOrBackspaceOnAMidpoint_RemovesIt()
    {
        PlaceGradient();
        CtrlClick(_late);
        _tool.SecondaryPressed(Input(_late));
        Assert.Equal(2, Markers.Count);
        Assert.Equal(DarkToLight, Row);

        _tool.Undo();
        Assert.Equal(HalfwayLate, Row);

        Assert.True(_tool.KeyPressed(ToolKey.Backspace, ToolModifiers.None));
        Assert.Equal(2, Markers.Count);
        Assert.Equal(DarkToLight, Row);
    }

    [Theory]
    [InlineData(3.5)]
    [InlineData(5.5)]
    [InlineData(8.5)]
    public void ANodeAddedBesideAMidpoint_ChangesNothing_AndNeitherDoesRemovingIt(double x)
    {
        PlaceGradient();
        CtrlClick(_late);

        Click(new(x, 1.5));
        Assert.Equal(5, Markers.Count);
        Assert.Equal(HalfwayLate, Row);

        _tool.SecondaryPressed(Input(new(x, 1.5)));
        Assert.Equal(3, Markers.Count);
        Assert.Equal(HalfwayLate, Row);
    }

    private void CtrlClick(CanvasPoint point)
    {
        Press(point, ToolModifiers.Command);
        Release(point, ToolModifiers.Command);
    }
}
