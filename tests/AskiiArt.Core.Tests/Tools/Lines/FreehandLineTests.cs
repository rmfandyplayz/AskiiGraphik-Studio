// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Lines;

namespace AskiiArt.Core.Tests.Tools.Lines;

// The Line Brush's freehand line (ADR 0091). Cells here are half as wide as they're tall, as in most fonts.
public sealed class FreehandLineTests
{
    private const double HalfAsWide = 0.5;
    private const int Columns = 14;
    private const int Rows = 8;

    [Fact]
    public void ACornerCell_IsLeftOut_WhenPixelPerfect()
    {
        var line = Line(isPixelPerfect: true);
        Draw(line, (0, 0), (1, 0), (1, 1), (2, 1), (2, 2));

        Assert.Equal([new(0, 0), new(1, 1), new(2, 2)], line.Glyphs.Select(glyph => glyph.Cell));
    }

    [Fact]
    public void ACornerCell_IsKept_WhenNotPixelPerfect()
    {
        var line = Line(isPixelPerfect: false);
        Draw(line, (0, 0), (1, 0), (1, 1), (2, 1), (2, 2));

        Assert.Equal([new(0, 0), new(1, 0), new(1, 1), new(2, 1), new(2, 2)],
            line.Glyphs.Select(glyph => glyph.Cell));
    }

    // The owner's rule: no cell of the line has one neighbour beside it and another above or below it.
    [Fact]
    public void NoThreeCellsInARow_MakeAnL_WhenPixelPerfect()
    {
        var line = Line(isPixelPerfect: true);
        var random = new Random(5);
        var (x, y) = (50, 50);
        for (var step = 0; step < 2000; step++)
        {
            var (across, down) = (random.Next(-1, 2), random.Next(-1, 2));
            x += across;
            y += down;
            line.MoveTo(new CanvasPoint(x + 0.5, y + 0.5));
        }

        for (var index = 2; index < line.Glyphs.Count; index++)
        {
            var first = line.Glyphs[index - 2].Cell;
            var middle = line.Glyphs[index - 1].Cell;
            var last = line.Glyphs[index].Cell;
            var isL = (first.X == middle.X && middle.Y == last.Y) || (first.Y == middle.Y && middle.X == last.X);
            Assert.False(isL && first.X != last.X && first.Y != last.Y, $"{first}, {middle}, {last}");
        }
    }

    // The line crosses into the next row near the end of a column, so it only touches that row's cell there. Leaving
    // out the other one, which it runs through, made Precise draw a slash or a flat dash in the cell it touched.
    [Fact]
    public void OfTheTwoCellsWhereASlopeSteps_TheOneItRunsThroughMoreIsKept()
    {
        var line = Line(isPixelPerfect: true);
        MoveThrough(line, (0.5, 0.5), (1.1, 0.7), (1.9, 0.98), (1.95, 1.02), (2.1, 1.1), (2.9, 1.3));
        Assert.Equal([new(0, 0), new(1, 0), new(2, 1)], line.Glyphs.Select(glyph => glyph.Cell));

        line = Line(isPixelPerfect: true);
        MoveThrough(line, (0.5, 0.8), (1.1, 0.98), (1.15, 1.02), (1.9, 1.2), (2.1, 1.3), (2.9, 1.5));
        Assert.Equal([new(0, 0), new(1, 1), new(2, 1)], line.Glyphs.Select(glyph => glyph.Cell));
    }

    // By hand or with the Line tool, a straight line is the same, however fast it's drawn.
    [Theory]
    [InlineData(true, 0.05)]
    [InlineData(true, 0.7)]
    [InlineData(true, 3.3)]
    [InlineData(false, 0.05)]
    public void ASteadyStroke_TakesTheCellsAndCharactersOfTheLine(bool isPixelPerfect, double cellsPerMove)
    {
        for (var degrees = 4; degrees < 360; degrees += 7)
        {
            var line = Line(isPixelPerfect);
            var path = DrawStraight(line, degrees, cellsPerMove);

            // The Line takes an end's cell however little of it there is.
            var straight = Picker.Pick(path, LineStyle.Standard, new Rune('#'));
            var drawn = line.Glyphs.ToHashSet();
            Assert.All(straight.Skip(2).SkipLast(2), glyph =>
                Assert.True(drawn.Contains(glyph), $"At {degrees}°, {glyph} isn't in the line."));
            if (isPixelPerfect)
                Assert.InRange(line.Glyphs.Count, straight.Count - 2, straight.Count + 2);
        }
    }

    // A slash in a line that runs flatter or steeper than one stands out, and Precise drew them in cells that the line
    // only touched a corner of.
    [Theory]
    [InlineData(true, 0.05)]
    [InlineData(true, 0.7)]
    [InlineData(true, 3.3)]
    [InlineData(false, 0.7)]
    public void ASteadyStrokeInPrecise_HasNoSlashesOfTheOtherSlope(bool isPixelPerfect, double cellsPerMove)
    {
        var picker = new LineGlyphPicker(HalfAsWide, PlainLineInk.Font, CharacterSet.Ascii);
        for (var degrees = 4; degrees < 360; degrees += 7)
        {
            var line = new FreehandLine(picker, LineStyle.Precise, new Rune('#'), isPixelPerfect, HalfAsWide);
            DrawStraight(line, degrees, cellsPerMove);

            var isFalling = degrees % 180 < 90;
            var wrong = new Rune(isFalling ? '/' : '\\');
            Assert.All(line.Glyphs, glyph =>
                Assert.True(glyph.Glyph != wrong, $"At {degrees}°, {glyph} slopes the other way."));
        }
    }

    // A hand that draws along the side between two rows goes back and forth over it.
    [Fact]
    public void GoingBackAndForthOverTheSideOfCells_DrawsOneCellPerColumn()
    {
        var line = Line(isPixelPerfect: true);
        line.MoveTo(new CanvasPoint(0.5, 0.9));
        for (var step = 0; step < 100; step++)
            line.MoveTo(new CanvasPoint(1.05 + step * 0.1, step % 2 == 0 ? 0.95 : 1.05));

        Assert.Equal(Enumerable.Range(0, 11), line.Glyphs.Select(glyph => glyph.Cell.X));
    }

    [Fact]
    public void GoingStraightBack_KeepsTheLine()
    {
        var line = Line(isPixelPerfect: true);
        Draw(line, (0, 0), (6, 0), (0, 0));

        Assert.Equal(Enumerable.Range(0, 7), line.Glyphs.Select(glyph => glyph.Cell.X).Distinct());
    }

    [Fact]
    public void ALeftOutCell_IsReportedAsChanged()
    {
        var line = Line(isPixelPerfect: true);
        Draw(line, (0, 0), (1, 0));
        var changed = line.MoveTo(new CanvasPoint(1.5, 1.5));

        Assert.Contains(new CellPoint(1, 0), changed);
        Assert.Empty(line.PassesThrough(new CellPoint(1, 0)));
    }

    [Fact]
    public void AFastMove_LeavesNoGaps()
    {
        var line = Line(isPixelPerfect: true);
        Draw(line, (0, 0), (9, 3));

        Assert.Equal(10, line.Glyphs.Count);
        Assert.Equal(new CellPoint(9, 3), line.Glyphs[^1].Cell);
    }

    [Fact]
    public void ACellPassedTwice_IsThereTwice()
    {
        var line = Line(isPixelPerfect: false);
        Draw(line, (0, 0), (3, 0), (1, 0));

        Assert.Equal([1, 5], line.PassesThrough(new CellPoint(1, 0)));
        Assert.Equal([3], line.PassesThrough(new CellPoint(3, 0)));
    }

    // A hand that means to go straight across but strays into the next row for a cell shouldn't make a zigzag of
    // slashes: the way the line runs is measured over a few cells.
    [Fact]
    public void ASmallWobble_KeepsTheFlatCharacters()
    {
        var line = Line(isPixelPerfect: true);
        for (var x = 0; x < 12; x++)
        {
            var y = 1.0 + 0.12 * Math.Sin(x * 1.9);
            line.MoveTo(new CanvasPoint(x + 0.5, y));
        }

        Assert.All(line.Glyphs, glyph => Assert.Equal(new Rune('-'), glyph.Glyph));
    }

    [Theory]
    [InlineData(1, 0, '-')]
    [InlineData(0, 1, '|')]
    [InlineData(1, 1, '\\')]
    [InlineData(-1, 1, '/')]
    public void AStraightStroke_GetsTheCharacterOfItsDirection(int across, int down, char expected)
    {
        var line = Line(isPixelPerfect: true);
        for (var step = 0; step < 6; step++)
        {
            line.MoveTo(new CanvasPoint(20.5 + step * across, 20.5 + step * down));
        }

        Assert.All(line.Glyphs, glyph => Assert.Equal(new Rune(expected), glyph.Glyph));
    }

    // Without Pixel perfect a square turn keeps its corner cell, which is a + as the Rectangle's is.
    [Fact]
    public void ARealCorner_IsAPlus_WhenItsCellIsKept()
    {
        var line = Line(isPixelPerfect: false);
        Draw(line, (0, 0), (5, 0), (5, 5));

        Assert.Equal(
        [
            "-----+········",
            "·····|········",
            "·····|········",
            "·····|········",
            "·····|········",
            "·····|········"
        ], Read(line).Take(6));
    }

    [Fact]
    public void StandardByStep_WithPixelPerfect_MakesEachStepASlash()
    {
        var line = Line(isPixelPerfect: true, LineStyle.StandardByStep);
        Draw(line, (0, 0), (1, 0), (2, 0), (2, 1), (3, 1), (4, 1), (4, 2), (5, 2));

        Assert.Equal('\\', (char)line.Glyphs.First(glyph => glyph.Cell == new CellPoint(3, 1)).Glyph.Value);
    }

    [Fact]
    public void SingleCharacter_IsTheSameEverywhere()
    {
        var line = Line(isPixelPerfect: true, LineStyle.SingleCharacter);
        Draw(line, (0, 0), (4, 2), (4, 6));

        Assert.All(line.Glyphs, glyph => Assert.Equal(new Rune('#'), glyph.Glyph));
    }

    [Fact]
    public void ASingleCell_IsAFlatCharacter()
    {
        var line = Line(isPixelPerfect: true);
        Draw(line, (3, 3));

        Assert.Equal([new LineGlyph(new CellPoint(3, 3), new Rune('-'))], line.Glyphs);
    }

    private static LineGlyphPicker Picker => new(HalfAsWide, TestTools.NoInk, CharacterSet.Ascii);

    private static FreehandLine Line(bool isPixelPerfect, LineStyle style = LineStyle.Standard) =>
        new(Picker, style, new Rune('#'), isPixelPerfect, HalfAsWide);

    // Moves through the middles of `cells`.
    private static void Draw(FreehandLine line, params (int X, int Y)[] cells)
    {
        foreach (var (x, y) in cells)
            line.MoveTo(new CanvasPoint(x + 0.5, y + 0.5));
    }

    // Draws a straight line of 30 cells by hand, and gives the same line as the Line tool has it.
    private static LinePath DrawStraight(FreehandLine line, double degrees, double cellsPerMove)
    {
        const double length = 30;
        var angle = degrees * Math.PI / 180;
        var from = new CanvasPoint(40.37, 40.81);
        var to = new CanvasPoint(from.X + length * Math.Cos(angle), from.Y + length * Math.Sin(angle));
        var moves = (int)Math.Ceiling(length / cellsPerMove);
        for (var move = 0; move <= moves; move++)
        {
            var share = (double)move / moves;
            line.MoveTo(new CanvasPoint(from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share));
        }

        return LinePath.Straight(from, to);
    }

    private static void MoveThrough(FreehandLine line, params (double X, double Y)[] points)
    {
        foreach (var (x, y) in points)
            line.MoveTo(new CanvasPoint(x, y));
    }

    private static string[] Read(FreehandLine line)
    {
        var rows = Enumerable.Range(0, Rows).Select(_ => new string('·', Columns).ToCharArray()).ToArray();
        foreach (var glyph in line.Glyphs)
            rows[glyph.Cell.Y][glyph.Cell.X] = (char)glyph.Glyph.Value;

        return [.. rows.Select(row => new string(row))];
    }
}
