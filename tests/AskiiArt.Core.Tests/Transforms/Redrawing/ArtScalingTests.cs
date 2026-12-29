// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

/// <summary>What art looks like with its box scaled to a size (ADR 0096), in cells twice as tall as they're wide.</summary>
public sealed class ArtScalingTests
{
    private static readonly CellColor _red = TestCells.Rgb(200, 0, 0);
    private static readonly CellColor _blue = TestCells.Rgb(0, 0, 200);

    [Theory]
    [InlineData(3, 2)]
    [InlineData(5, 3)]
    [InlineData(6, 4)]
    [InlineData(7, 4)]
    [InlineData(11, 9)]
    [InlineData(40, 5)]
    public void ABoxAlongTheEdges_StaysAlongThem(int width, int height)
    {
        var scaled = Scale(["+----+", "|    |", "|    |", "+----+"], width, height);

        Assert.Equal(BoxOf(width, height), scaled);
    }

    [Fact]
    public void ABox_BeyondItsWord_KeepsTheWordsSize_InTheMiddle() =>
        Assert.Equal(
            [
                "+----------+",
                "|          |",
                "|    hi    |",
                "|          |",
                "+----------+"
            ],
            Scale(["+----+", "| hi |", "+----+"], 12, 5));

    [Fact]
    public void Text_GrowsByRepeatingEachCharacter() =>
        Assert.Equal(
            [
                "hhii  yyoouu",
                "hhii  yyoouu"
            ],
            Scale(["hi you"], 12, 2, repeatsText: true));

    [Theory]
    [InlineData(6, "hi you")]
    [InlineData(5, "hi yo")]
    [InlineData(4, "hi y")]
    [InlineData(1, "h")]
    public void Text_WithNoRoomForAllOfIt_KeepsItsStart(int width, string expected)
    {
        Assert.Equal([expected], Scale(["hi you"], width, 1));
        Assert.Equal([expected], Scale(["hi you"], width, 1, repeatsText: true));
    }

    [Theory]
    [InlineData(11, "|   hi you|")]
    [InlineData(8, "|hi you|")]
    [InlineData(7, "|hi yo|")]
    [InlineData(5, "|hi |")]
    [InlineData(3, "|h|")]
    [InlineData(2, "||")]
    public void Text_InABox_StaysBetweenItsSides(int width, string expected) =>
        Assert.Equal([BoxOf(width, 3)[0], expected, BoxOf(width, 3)[0]],
            Scale(["+-------------+", "|      hi you |", "+-------------+"], width, 3));

    // The side of a box is a line even when only the row with the text is scaled.
    [Fact]
    public void Text_BetweenTwoSingleStrokes_StaysBetweenThem() =>
        Assert.Equal(["|hel|"], Scale(["|  hello  |"], 5, 1));

    [Fact]
    public void Text_InABoxWithNoRowsLeft_IsGone() =>
        Assert.Equal(["+----+", "+----+"], Scale(["+----+", "| hi |", "+----+"], 6, 2));

    [Fact]
    public void Rows_WithNoRoom_GoFromTheEnd() =>
        Assert.Equal(["+-----+", "| one |", "+-----+"],
            Scale(["+-----+", "| one |", "| two |", "+-----+"], 7, 3));

    [Fact]
    public void ATitle_InALine_CoversItsDashes_ButNotTheBoxesCorners() =>
        Assert.Equal(["+title+", "|     |", "+-----+"],
            Scale(["+-- title --+", "|           |", "+-----------+"], 7, 3));

    [Fact]
    public void ATitle_LeftWithOneRow_CoversTheLineUnderIt() =>
        Assert.Equal(["title"], Scale(["title", "-----"], 5, 1));

    [Fact]
    public void Texts_WithRoomForOne_DontMix() =>
        Assert.Equal(["one"], Scale(["one", "", "three"], 5, 1));

    // A line that's drawn where text was is covered, as long as it wasn't beside the text.
    [Fact]
    public void Text_InArtThatGrows_IsAllThere() =>
        Assert.Contains(Scale(["  /\\_/\\", " ( o.o )", "  > ^ <"], 18, 3),
            row => row.Contains("o.o", StringComparison.Ordinal));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Text_FitsInAnyTurn(int quarterTurns)
    {
        string[] art = ["+----------+", "| some way |", "| of words |", "|          |", "+----------+"];
        var newBox = new CellRect(2, 1, 6, 4);
        var turn = ArtTransform.Of(new CellOrientation(false, quarterTurns), 0, new CanvasPoint(6, 2.5),
            new CanvasPoint(5, 3), RedrawnArt.CellWidthToHeight);

        // As large as the new box before the turn, in cells twice as tall as they're wide.
        var (width, height) = quarterTurns == 2 ? (6, 4) : (8, 3);

        var scaled = RedrawnArt.CreateRedrawer(CharacterSet.Ascii)
            .Scale(RedrawnArt.Cells(art), new CellRect(0, 0, 12, 5), width, height, turn, RedrawnText.Unchanged);

        Assert.All(scaled, cell => Assert.True(newBox.Contains(cell.Point)));
        Assert.Contains(RedrawnArt.Rows(scaled), row => row.StartsWith("|some|", StringComparison.Ordinal));
    }

    // These ended up shorter than a cell once, and disappeared.
    [Theory]
    [InlineData("-", 1, 1, "-")]
    [InlineData("-", 3, 1, "---")]
    [InlineData("--", 6, 1, "------")]
    [InlineData("-----", 1, 1, "-")]
    [InlineData("_", 3, 1, "___")]
    [InlineData("|", 1, 1, "|")]
    [InlineData("/", 1, 1, "/")]
    public void AShortLine_IsStillThere(string art, int width, int height, string expected) =>
        Assert.Equal([expected], Scale([art], width, height));

    [Theory]
    [InlineData("-", 1)]
    [InlineData("--", 1)]
    [InlineData("---", 2)]
    [InlineData("----", 2)]
    public void AShortFlatLine_TurnedUpright_IsStillThere(string art, int length) =>
        Assert.Equal(Enumerable.Repeat("|", length), RedrawnArt.TurnedRight(art));

    [Fact]
    public void ShadingFillsItsBox() =>
        Assert.Equal(Enumerable.Repeat("######", 4), Scale(["###", "###"], 6, 4));

    [Fact]
    public void AreasOfPaint_AreScaled_WithTheTextOnThem()
    {
        PlacedCell[] label =
        [
            new(new CellPoint(0, 0), Cell.FromBackground(_red)),
            new(new CellPoint(1, 0), Cell.FromGlyph(new Rune('h'), _blue, _red)),
            new(new CellPoint(2, 0), Cell.FromGlyph(new Rune('i'), _blue, _red)),
            new(new CellPoint(3, 0), Cell.FromBackground(_red))
        ];

        var scaled = Scale(label, new CellRect(0, 0, 4, 1), 8, 3);

        Assert.Equal(24, scaled.Count);
        Assert.All(scaled, cell => Assert.Equal(_red, cell.Cell.Background));
        Assert.Equal("hi", string.Concat(scaled.Where(cell => cell.Cell.HasGlyph).Select(cell => cell.Cell.Glyph)));
    }

    [Theory]
    [InlineData("hi")]
    [InlineData("--")]
    [InlineData("|")]
    [InlineData("*")]
    public void PaintBehindCharacters_GoesWhereTheyGo(string art)
    {
        PlacedCell[] cells =
        [
            .. art.Select((glyph, x) => new PlacedCell(new CellPoint(x, 0),
                Cell.FromGlyph(new Rune(glyph), _blue, _red)))
        ];

        var scaled = Scale(cells, new CellRect(0, 0, art.Length, 1), 6, 3);

        Assert.NotEmpty(scaled);
        Assert.All(scaled, cell =>
        {
            Assert.True(cell.Cell.HasGlyph);
            Assert.Equal((_blue, _red), (cell.Cell.Foreground, cell.Cell.Background));
        });
    }

    [Fact]
    public void CoveringSpaces_AreScaledAsAreas()
    {
        PlacedCell[] cells = [new(new CellPoint(0, 0), Cell.FromGlyph(new Rune(' ')))];

        var scaled = Scale(cells, new CellRect(0, 0, 1, 1), 3, 2);

        Assert.Equal(6, scaled.Count);
        Assert.All(scaled, cell => Assert.Equal(new Rune(' '), cell.Cell.Glyph));
    }

    private static string[] BoxOf(int width, int height)
    {
        var side = $"+{new string('-', width - 2)}+";
        return [side, .. Enumerable.Repeat($"|{new string(' ', width - 2)}|", height - 2), side];
    }

    private static string[] Scale(string[] art, int width, int height, bool repeatsText = false)
    {
        var box = new CellRect(0, 0, art.Max(row => row.Length), art.Length);
        return RedrawnArt.Rows(Scale(RedrawnArt.Cells(art), box, width, height, repeatsText));
    }

    // Keeps the box's top left where it is.
    private static IReadOnlyList<PlacedCell> Scale(PlacedCell[] cells, CellRect box, int width, int height,
        bool repeatsText = false)
    {
        var turn = ArtTransform.Of(CellOrientation.Original, 0,
            new CanvasPoint(box.Width / 2.0, box.Height / 2.0), new CanvasPoint(width / 2.0, height / 2.0),
            RedrawnArt.CellWidthToHeight);
        var redrawer = RedrawnArt.CreateRedrawer(CharacterSet.Ascii);
        return redrawer.Scale(cells, box, width, height, turn,
            RedrawnText.Unchanged with { IsRepeated = repeatsText });
    }
}
