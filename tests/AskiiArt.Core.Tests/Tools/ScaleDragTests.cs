// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Moving;

namespace AskiiArt.Core.Tests.Tools;

/// <summary>What a drag of a handle makes of a box of 8 × 4 cells with its top left at (10, 10).</summary>
public sealed class ScaleDragTests
{
    private const ToolModifiers Shift = ToolModifiers.Shift;
    private const ToolModifiers Alt = ToolModifiers.Alt;

    private static readonly CellRect _start = new(10, 10, 8, 4);
    private static readonly CellRect _reach = new(0, 0, 40, 30);

    [Theory]
    [InlineData(1, 0, 3, 5, 10, 10, 11, 4)]
    [InlineData(-1, 0, 3, 5, 13, 10, 5, 4)]
    [InlineData(0, 1, 3, 5, 10, 10, 8, 9)]
    [InlineData(0, -1, 3, -5, 10, 5, 8, 9)]
    [InlineData(1, 1, 3, 5, 10, 10, 11, 9)]
    [InlineData(-1, -1, 2, 1, 12, 11, 6, 3)]
    public void TheSidesItHolds_FollowThePointer_AndTheOthersStay(int across, int down, double x, double y, int left,
        int top, int width, int height)
    {
        Assert.Equal(Unflipped(left, top, width, height), Drag(across, down, x, y));
    }

    [Theory]
    [InlineData(0.4, 8)]
    [InlineData(0.6, 9)]
    [InlineData(-0.4, 8)]
    [InlineData(-0.6, 7)]
    public void TheBox_SnapsToWholeCells(double x, int width)
    {
        Assert.Equal(Unflipped(10, 10, width, 4), Drag(1, 0, x, 0));
    }

    [Theory]
    [InlineData(1, -8, 10, 1, false)]
    [InlineData(1, -9, 9, 1, true)]
    [InlineData(1, -12, 6, 4, true)]
    [InlineData(-1, 8, 17, 1, false)]
    [InlineData(-1, 11, 18, 3, true)]
    public void PastTheSideAcross_TheBoxFlips_AndIsNeverEmpty(int side, double x, int left, int width, bool isFlipped)
    {
        Assert.Equal(new ScaledBox(new CellRect(left, 10, width, 4), isFlipped, false), Drag(side, 0, x, 0));
        Assert.Equal(width, Drag(side, 0, x, 0).Box.Width);
    }

    [Theory]
    [InlineData(2, 8, 12)]
    [InlineData(-3, 13, 2)]
    public void WithAlt_BothSidesMoveAboutTheMiddle(double x, int left, int width)
    {
        Assert.Equal(Unflipped(left, 10, width, 4), Drag(1, 0, x, 0, Alt));
    }

    [Fact]
    public void WithAlt_PastTheMiddle_TheBoxFlips()
    {
        Assert.Equal(Unflipped(13, 10, 2, 4), Drag(1, 0, -4, 0, Alt));
        Assert.Equal(new ScaledBox(new CellRect(13, 10, 2, 4), true, false), Drag(1, 0, -5, 0, Alt));
    }

    [Theory]
    [InlineData(1, 1, 8, 0, 10, 10, 16, 8)]
    [InlineData(1, 1, 0, 2, 10, 10, 12, 6)]
    [InlineData(-1, -1, 4, 2, 14, 12, 4, 2)]
    [InlineData(-1, 1, -8, 0, 2, 10, 16, 8)]
    public void WithShift_ACornerKeepsTheProportions(int across, int down, double x, double y, int left, int top,
        int width, int height)
    {
        Assert.Equal(Unflipped(left, top, width, height), Drag(across, down, x, y, Shift));
    }

    [Fact]
    public void WithShift_AnEdgeScalesTheOtherWayAboutTheMiddle()
    {
        Assert.Equal(Unflipped(10, 8, 16, 8), Drag(1, 0, 8, 0, Shift));
        Assert.Equal(Unflipped(6, 6, 16, 8), Drag(0, -1, 0, -4, Shift));
    }

    [Fact]
    public void WithShiftAndAlt_ItKeepsTheProportions_AboutTheMiddle()
    {
        Assert.Equal(Unflipped(6, 8, 16, 8), Drag(1, 1, 4, 0, Shift | Alt));
    }

    [Theory]
    [InlineData(ToolModifiers.None, 10, 10, 30, 20)]
    [InlineData(Alt, 0, 0, 28, 24)]
    [InlineData(Shift, 10, 10, 30, 15)]
    [InlineData(Shift | Alt, 0, 5, 28, 14)]
    public void ItStaysWithinReach(ToolModifiers modifiers, int left, int top, int width, int height)
    {
        Assert.Equal(Unflipped(left, top, width, height), Drag(1, 1, 500, 500, modifiers));
    }

    [Theory]
    [InlineData(ToolModifiers.None)]
    [InlineData(Shift)]
    [InlineData(Alt)]
    [InlineData(Shift | Alt)]
    public void WithThePointerWhereItWas_TheBoxIsAsItWas(ToolModifiers modifiers)
    {
        foreach (var handle in ScaleHandle.Of(MoveBox.Upright(_start), default))
            Assert.Equal(Unflipped(10, 10, 8, 4), Drag(handle.Across, handle.Down, 0, 0, modifiers));
    }

    // Whatever the pointer does, the box has at least a cell each way and stays within reach.
    [Theory]
    [InlineData(ToolModifiers.None)]
    [InlineData(Shift)]
    [InlineData(Alt)]
    [InlineData(Shift | Alt)]
    public void WhereverThePointerGoes_TheBoxHasCells_WithinReach(ToolModifiers modifiers)
    {
        foreach (var handle in ScaleHandle.Of(MoveBox.Upright(_start), default))
        {
            for (var x = -60; x <= 60; x += 3)
            {
                for (var y = -60; y <= 60; y += 3)
                {
                    var box = Drag(handle.Across, handle.Down, x / 1.7, y / 1.7, modifiers).Box;
                    Assert.True(box is { Width: > 0, Height: > 0 } && _reach.Contains(box),
                        $"{handle} at {x}, {y}: {box}");
                }
            }
        }
    }

    [Fact]
    public void ABox_HasEightHandles_AndLeavesOutThoseOfShortEdges()
    {
        Assert.Equal(8, ScaleHandle.Of(MoveBox.Upright(_start), new ToolMarkerReach(1, 0.5)).Count());

        // Handles this wide leave no room for one between the corners of the top and the bottom.
        var few = ScaleHandle.Of(MoveBox.Upright(_start), new ToolMarkerReach(2.1, 0.5)).ToList();
        Assert.Equal(6, few.Count);
        Assert.DoesNotContain(few, handle => handle.Across == 0);
    }

    [Theory]
    [InlineData(9.5, 9.7, -1, -1)]
    [InlineData(18.4, 14.2, 1, 1)]
    [InlineData(14.6, 9.8, 0, -1)]
    [InlineData(18, 12.4, 1, 0)]
    public void ThePointer_IsOnTheNearestHandle(double x, double y, int across, int down)
    {
        Assert.Equal(new ScaleHandle(across, down),
            ScaleHandle.At(MoveBox.Upright(_start), new CanvasPoint(x, y), new ToolMarkerReach(1, 0.5)));
    }

    [Theory]
    [InlineData(14, 12)]
    [InlineData(8, 8)]
    [InlineData(12, 10)]
    public void AwayFromThem_ItIsOnNone(double x, double y)
    {
        Assert.Null(ScaleHandle.At(MoveBox.Upright(_start), new CanvasPoint(x, y), new ToolMarkerReach(1, 0.5)));
    }

    [Fact]
    public void TheMiddleOfATinyBox_IsNoHandle_SoItCanStillBeMoved()
    {
        var cell = new CellRect(3, 3, 1, 1);
        var reach = new ToolMarkerReach(3, 3);

        Assert.Null(ScaleHandle.At(MoveBox.Upright(cell), new CanvasPoint(3.5, 3.5), reach));
        Assert.Equal(new ScaleHandle(1, 1), ScaleHandle.At(MoveBox.Upright(cell), new CanvasPoint(4.5, 4.5), reach));
    }

    private static ScaledBox Unflipped(int left, int top, int width, int height) =>
        new(new CellRect(left, top, width, height), IsFlippedAcross: false, IsFlippedDown: false);

    private static ScaledBox Drag(int across, int down, double x, double y,
        ToolModifiers modifiers = ToolModifiers.None)
    {
        var handle = new ScaleHandle(across, down);
        var press = handle.PlaceOn(MoveBox.Upright(_start));
        return new ScaleDrag(handle, _start, _reach, press)
            .BoxAt(new CanvasPoint(press.X + x, press.Y + y), modifiers);
    }
}
