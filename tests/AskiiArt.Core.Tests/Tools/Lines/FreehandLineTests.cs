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
            line.MoveTo(new CellPoint(x, y), new CanvasPoint(x + 0.5, y + 0.5));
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

    [Fact]
    public void ALeftOutCell_IsReportedAsChanged()
    {
        var line = Line(isPixelPerfect: true);
        Draw(line, (0, 0), (1, 0));
        var changed = line.MoveTo(new CellPoint(1, 1), new CanvasPoint(1.5, 1.5));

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
            line.MoveTo(new CellPoint(x, (int)Math.Floor(y)), new CanvasPoint(x + 0.5, y));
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
            var cell = new CellPoint(20 + step * across, 20 + step * down);
            line.MoveTo(cell, new CanvasPoint(cell.X + 0.5, cell.Y + 0.5));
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

    private static FreehandLine Line(bool isPixelPerfect, LineStyle style = LineStyle.Standard) =>
        new(new LineGlyphPicker(HalfAsWide, TestTools.NoInk, CharacterSet.Ascii), style, new Rune('#'),
            isPixelPerfect, HalfAsWide);

    // Moves through the middles of `cells`.
    private static void Draw(FreehandLine line, params (int X, int Y)[] cells)
    {
        foreach (var (x, y) in cells)
            line.MoveTo(new CellPoint(x, y), new CanvasPoint(x + 0.5, y + 0.5));
    }

    private static string[] Read(FreehandLine line)
    {
        var rows = Enumerable.Range(0, Rows).Select(_ => new string('·', Columns).ToCharArray()).ToArray();
        foreach (var glyph in line.Glyphs)
            rows[glyph.Cell.Y][glyph.Cell.X] = (char)glyph.Glyph.Value;

        return [.. rows.Select(row => new string(row))];
    }
}
