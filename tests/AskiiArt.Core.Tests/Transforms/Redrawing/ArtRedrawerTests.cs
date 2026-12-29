// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

/// <summary>What art looks like turned by a quarter or scaled, in a font whose cells are twice as tall as wide.</summary>
public sealed class ArtRedrawerTests
{
    [Fact]
    public void ABox_KeepsItsLook_AndItsWordStaysUpright() =>
        Assert.Equal(
            [
                "+-----+",
                "|     |",
                "|  hi |",
                "|     |",
                "+-----+"
            ],
            RedrawnArt.TurnedRight(
                "+--------+",
                "|  hi    |",
                "|        |",
                "+--------+"));

    [Fact]
    public void RoundedCorners_FaceTheirSides() =>
        Assert.Equal(
            [
                ".-----.",
                "|     |",
                "|     |",
                "'-----'"
            ],
            RedrawnArt.TurnedRight(
                ".------.",
                "|      |",
                "|      |",
                "'------'"));

    [Fact]
    public void ABoxOfUnderscores_StaysOne() =>
        Assert.Equal(
            [
                " ___",
                "|   |",
                "|   |",
                "|   |",
                "|___|"
            ],
            RedrawnArt.TurnedRight(
                " ______ ",
                "|      |",
                "|______|"));

    [Fact]
    public void BoxDrawingCharacters_KeepTheirJoins() =>
        Assert.Equal(
            [
                "┌───┬───┐",
                "│   │   │",
                "├───┼───┤",
                "│   │   │",
                "│   │   │",
                "└───┴───┘"
            ],
            RedrawnArt.TurnedRight(
                "┌────┬────┐",
                "│    │    │",
                "├────┼────┤",
                "│    │    │",
                "└────┴────┘"));

    [Fact]
    public void Arrows_PointTheNewWay() =>
        Assert.Equal(
            [
                "    ^",
                "    |",
                "<---+",
                "    |",
                "    v"
            ],
            RedrawnArt.TurnedRight(
                "<---+--->",
                "    |    ",
                "    v    "));

    [Fact]
    public void Shading_KeepsItsCharacters_LinesAmongThemToo() =>
        Assert.Equal(
            ["......", "::::::", "------", "======", "++++++", "******", "######", "@@@@@@"],
            RedrawnArt.TurnedRight(
                "..::--==++**##@@",
                "..::--==++**##@@",
                "..::--==++**##@@"));

    [Fact]
    public void RowsOfText_StayTogether() =>
        Assert.Equal(["Hello, world!", "It's a note.", "Bye."],
            RedrawnArt.TurnedRight("Hello, world!", "It's a note.", "Bye."));

    [Fact]
    public void Letters_UsedAsShading_TurnWithIt() =>
        Assert.Equal(["MMMMMM", "MMMMMM", "WWWWWW", "WWWWWW"],
            RedrawnArt.TurnedRight("MMMMWWWW", "MMMMWWWW", "MMMMWWWW"));

    [Fact]
    public void AWord_StepsAsideForAWall() =>
        Assert.Equal(
            [
                "+-------+",
                "|       |",
                "|  words|",
                "|       |",
                "+-------+"
            ],
            RedrawnArt.TurnedRight(
                "+--------+",
                "| words  |",
                "|        |",
                "|        |",
                "+--------+"));

    [Fact]
    public void ScaledArt_KeepsItsLinesThin_AndItsLoneMarksSingle()
    {
        Assert.Equal(
            [
                "+-----------+",
                "|           |",
                "|           |",
                "|           |",
                "+-----------+"
            ],
            RedrawnArt.Scaled(2, "+-----+", "|     |", "+-----+"));

        Assert.Equal(["*       #", "", "", "", "    *"], RedrawnArt.Scaled(2, "*   #", "", "  *"));
    }

    [Fact]
    public void SlopesAndBases_MeetInTheirCorners()
    {
        string[] tree = ["   /\\", "  /  \\", " /    \\", "/______\\", "   ||"];

        Assert.Equal(tree, RedrawnArt.Scaled(1, tree));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(45)]
    [InlineData(200)]
    public void InAnAsciiDocument_EveryCharacterIsAscii(double degrees) =>
        Assert.All(RedrawnArt.Turned(degrees, "+------+", "|  /\\  |", "| /__\\ |", "+------+"),
            row => Assert.True(row.All(char.IsAscii), row));

    [Fact]
    public void Colours_Backgrounds_AndSpaces_GoAlong()
    {
        var red = TestCells.Rgb(255, 0, 0);
        var blue = TestCells.Rgb(0, 0, 255);
        PlacedCell[] cells =
        [
            new(new CellPoint(0, 0), TestCells.Glyph('#', red, blue)),
            new(new CellPoint(2, 0), Cell.FromBackground(blue)),
            new(new CellPoint(4, 0), TestCells.Glyph(' ')),
            new(new CellPoint(6, 0), TestCells.Glyph('|', red, CellColor.Unset))
        ];
        var transform = ArtTransform.Turned(new CanvasPoint(0.5, 0.5), new CanvasPoint(0.5, 0.5), 90, 1,
            RedrawnArt.CellWidthToHeight);

        var turned = RedrawnArt.CreateRedrawer(CharacterSet.Ascii).Redraw(cells, transform, isTextUpright: true);

        // Two cells across are as far as one down, and the lone | is a mark that lies down.
        Assert.Contains(new PlacedCell(new CellPoint(0, 0), TestCells.Glyph('#', red, blue)), turned);
        Assert.Contains(new PlacedCell(new CellPoint(0, 1), Cell.FromBackground(blue)), turned);
        Assert.Contains(new PlacedCell(new CellPoint(0, 2), TestCells.Glyph(' ')), turned);
        Assert.All(turned.Where(cell => cell.Point.Y == 3), cell =>
        {
            Assert.Equal('-', cell.Cell.Glyph.Value);
            Assert.Equal(red, cell.Cell.Foreground);
        });
    }

    [Fact]
    public void WithNoCells_ThereAreNone() =>
        Assert.Empty(RedrawnArt.CreateRedrawer(CharacterSet.Ascii).Redraw([],
            ArtTransform.Turned(default, default, 30, 2, RedrawnArt.CellWidthToHeight), isTextUpright: true));
}
