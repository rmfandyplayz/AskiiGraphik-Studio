// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tests.Tools;

/// <summary>The box a move's handles are on, upright and tilted (ADR 0097), in cells twice as tall as they're wide.</summary>
public sealed class MoveBoxTests
{
    private const double HalfAsWide = 0.5;

    private static readonly CellRect _cells = new(4, 3, 10, 4);

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(45, 0, 45)]
    [InlineData(46, 1, -44)]
    [InlineData(90, 1, 0)]
    [InlineData(135, 1, 45)]
    [InlineData(180, 2, 0)]
    [InlineData(-30, 0, -30)]
    [InlineData(-45, 3, 45)]
    [InlineData(-90, 3, 0)]
    [InlineData(-179, 2, 1)]
    public void ATurn_IsTheNearestQuarterTurns_AndTheRest(double degrees, int quarterTurns, double tilt)
    {
        var turn = new BoxTurn(degrees, KeepsLook: true);

        Assert.Equal((quarterTurns, tilt), (turn.QuarterTurns, turn.Tilt));
    }

    [Theory]
    [InlineData(180, 180)]
    [InlineData(-180, 180)]
    [InlineData(190, -170)]
    [InlineData(-500, -140)]
    [InlineData(720, 0)]
    public void Angles_RunFromMoreThanMinus180To180(double degrees, double expected)
    {
        Assert.Equal(expected, BoxTurn.Normalized(degrees));
    }

    [Fact]
    public void AnUprightBox_IsItsCells()
    {
        var box = MoveBox.Upright(_cells);

        Assert.False(box.IsTilted);
        Assert.Equal([new(4, 3), new(14, 3), new(14, 7), new(4, 7)], box.Corners);
        Assert.Equal([(3, 4, 10), (4, 4, 10), (5, 4, 10), (6, 4, 10)], box.RunsInRows());
        Assert.Equal(new CanvasPoint(2.5, 9), box.ToCells(new CanvasPoint(2.5, 9)));
    }

    // Four rows look as long as eight columns, so at 45° the ten columns go as far down as 3.5 rows.
    [Fact]
    public void ATiltedBox_KeepsItsSizeOnScreen_AndItsMiddle()
    {
        var box = Tilted(45);

        Assert.Equal(new CanvasPoint(9, 5), box.Middle);
        var corners = box.Corners;
        Assert.Equal(10, LengthOnScreen(corners[0], corners[1]), 1e-9);
        Assert.Equal(8, LengthOnScreen(corners[1], corners[2]), 1e-9);
        Assert.Equal(corners[0].Y + 10 / Math.Sqrt(2) * HalfAsWide, corners[1].Y, 1e-9);
    }

    [Fact]
    public void ItsPlacesInCells_AreThoseWithoutTheTilt()
    {
        var box = Tilted(30);

        foreach (var (corner, upright) in box.Corners.Zip(MoveBox.Upright(_cells).Corners))
        {
            var place = box.ToCells(corner);
            Assert.Equal(upright.X, place.X, 1e-9);
            Assert.Equal(upright.Y, place.Y, 1e-9);
        }
    }

    [Fact]
    public void ItsRuns_AreTheCellsWithTheirMiddleInIt()
    {
        var box = Tilted(30);
        var cells = box.RunsInRows()
            .SelectMany(run => Enumerable.Range(run.Column, run.Length).Select(x => new CellPoint(x, run.Row)))
            .ToHashSet();

        for (var y = -5; y < 15; y++)
        {
            for (var x = -5; x < 25; x++)
            {
                var middle = box.ToCells(new CanvasPoint(x + 0.5, y + 0.5));
                var isInside = middle.X > 4 && middle.X < 14 && middle.Y > 3 && middle.Y < 7;
                Assert.Equal(isInside, cells.Contains(new CellPoint(x, y)));
            }
        }
    }

    [Fact]
    public void Moved_ItIsTheSameBoxElsewhere()
    {
        var box = Tilted(30);
        var moved = box.Offset(new CellPoint(5, -2));

        Assert.Equal(_cells.Offset(new CellPoint(5, -2)), moved.Cells);
        foreach (var (before, after) in box.Corners.Zip(moved.Corners))
        {
            Assert.Equal(before.X + 5, after.X, 1e-9);
            Assert.Equal(before.Y - 2, after.Y, 1e-9);
        }
    }

    // Turning on past 45° counts from the next quarter turn, and the box mustn't jump there.
    [Fact]
    public void PastTheMiddleOfAQuarterTurn_TheBoxDoesNotJump()
    {
        var before = Tilted(45).Corners;
        var after = Tilted(45.001).Corners;

        // The corners are told from the top left without the tilt, so they've moved on by one.
        for (var index = 0; index < before.Length; index++)
        {
            Assert.Equal(before[index].X, after[(index + 1) % 4].X, 0.01);
            Assert.Equal(before[index].Y, after[(index + 1) % 4].Y, 0.01);
        }
    }

    [Theory]
    [InlineData(Reorientation.FlipHorizontally, -30)]
    [InlineData(Reorientation.FlipVertically, 150)]
    [InlineData(Reorientation.RotateRightPerceptually, 120)]
    [InlineData(Reorientation.RotateLeftMathematically, -60)]
    public void AFlip_MirrorsTheTilt_AndAQuarterTurnKeepsIt(Reorientation change, double degrees)
    {
        var pose = FloatingPose.Original(_cells).TurnedTo(new BoxTurn(30, KeepsLook: true), isTextUpright: true);

        Assert.Equal(degrees, pose.Then(change, isTextUpright: true).Turn.Degrees);
    }

    private static MoveBox Tilted(double degrees) => FloatingPose.Original(_cells)
        .TurnedTo(new BoxTurn(degrees, KeepsLook: true), isTextUpright: true).PlacedIn(HalfAsWide);

    private static double LengthOnScreen(CanvasPoint from, CanvasPoint to) =>
        double.Hypot(to.X - from.X, (to.Y - from.Y) / HalfAsWide);
}
