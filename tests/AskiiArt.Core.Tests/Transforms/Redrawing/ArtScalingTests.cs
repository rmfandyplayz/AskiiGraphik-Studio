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
    [InlineData(6, 1)]
    [InlineData(4, 1)]
    public void Text_NeverShrinks(int width, int height) =>
        Assert.Equal(["hi you"], Scale(["hi you"], width, height, repeatsText: true));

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
        var turn = ArtTransform.Of(CellOrientation.Original,
            new CanvasPoint(box.Width / 2.0, box.Height / 2.0), new CanvasPoint(width / 2.0, height / 2.0),
            RedrawnArt.CellWidthToHeight);
        var redrawer = RedrawnArt.CreateRedrawer(CharacterSet.Ascii);
        return redrawer.Scale(cells, box, width, height, turn, repeatsText);
    }
}
