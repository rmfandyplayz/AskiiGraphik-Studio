// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

/// <summary>Art turned to angles between quarter turns (ADR 0097), in cells twice as tall as they're wide.</summary>
public sealed class ArtAtAnglesTests
{
    // At 45° on screen, a line goes one row down for every two columns.
    [Fact]
    public void ALineAcross_RunsAtTheAngleItHasOnScreen()
    {
        Assert.Equal(["'_", "  '_", "    '_", "      '_", "        '_"], RedrawnArt.Turned(45, "------------"));
        Assert.Equal(["        _'", "      _'", "    _'", "  _'", "_'"], RedrawnArt.Turned(-45, "------------"));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(45)]
    [InlineData(-75)]
    [InlineData(150)]
    public void Text_StaysUprightAndWhole(double degrees)
    {
        Assert.Equal(["Hello, you"], RedrawnArt.Turned(degrees, "Hello, you"));
    }

    [Fact]
    public void FollowingText_StepsAlongTheAngle_WithEveryLetter()
    {
        Assert.Equal(["Hel", "   lo,", "       you"], RedrawnArt.TurnedWithText(30, "Hello, you"));
        Assert.Equal(["He", "  llo, y", "        ou"], RedrawnArt.TurnedWithText(18, "Hello, you"));
    }

    [Fact]
    public void FollowingText_ReadsDownwardsAfterAQuarterTurn_AndUpwardsTheOtherWay()
    {
        Assert.Equal(["a", "b", "c"], RedrawnArt.TurnedWithText(90, "abc"));
        Assert.Equal(["c", "b", "a"], RedrawnArt.TurnedWithText(-90, "abc"));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(30)]
    [InlineData(45)]
    [InlineData(63)]
    [InlineData(-20)]
    [InlineData(100)]
    [InlineData(170)]
    public void FollowingText_NeverLosesALetter_AndItsRowsNeverMeet(double degrees)
    {
        string[] text = ["some words here", "and more of them", "so this is text"];

        var turned = string.Concat(RedrawnArt.TurnedWithText(degrees, text));

        Assert.Equal(Letters(string.Concat(text)), Letters(turned));
    }

    [Fact]
    public void Shading_StaysAsDark_AndHasNoHoles()
    {
        string[] art = [.. Enumerable.Repeat(new string('#', 20), 10)];

        var turned = RedrawnArt.Turned(30, art);

        Assert.InRange(turned.Sum(row => row.Count(glyph => glyph != ' ')), 190, 215);
        Assert.All(turned, row => Assert.DoesNotContain(' ', row.Trim()));
    }

    [Fact]
    public void APaintedArea_TurnsWithoutHoles_AndColoursGoWithTheirCells()
    {
        var red = CellColor.FromAnsi(AnsiColor.Red);
        var cells = Enumerable.Range(0, 200)
            .Select(index => new PlacedCell(new CellPoint(index % 20, index / 20), Cell.Empty.WithBackground(red)))
            .ToArray();
        var middle = new CanvasPoint(10, 5);

        var turned = RedrawnArt.CreateRedrawer(CharacterSet.Ascii).Redraw(cells,
            ArtTransform.Turned(middle, middle, 30, 1, RedrawnArt.CellWidthToHeight), isTextUpright: true);

        Assert.InRange(turned.Count, 195, 205);
        Assert.All(turned, cell => Assert.Equal(red, cell.Cell.Background));
        foreach (var row in turned.GroupBy(cell => cell.Point.Y))
            Assert.Equal(row.Count(), row.Max(cell => cell.Point.X) - row.Min(cell => cell.Point.X) + 1);
    }

    [Fact]
    public void WordsOfTurnedCells_GoBackUpright_WithWhatWasUnderThem()
    {
        var blue = CellColor.FromAnsi(AnsiColor.Blue);
        var painted = RedrawnArt.Cells("#hi  #").Select(cell =>
            cell.Cell.Glyph == new Rune('i') ? cell with { Cell = cell.Cell.WithBackground(blue) } : cell).ToArray();
        var texts = UprightTexts.TakeOutOf(painted);
        Assert.Equal(["#    #"], RedrawnArt.Rows(texts.Rest));

        // Turned upside down in place: a column goes to the one as far from the other end.
        var turned = texts.Rest.Select(cell => cell with { Point = new CellPoint(5 - cell.Point.X, 0) }).ToArray();
        var words = texts.PutInto(turned, new ArtTransform(-1, 0, 0, -1, 6, 1));

        Assert.Equal(["#  hi#"], RedrawnArt.Rows([.. turned, .. words]));
        Assert.Equal(blue, words.Single(cell => cell.Cell.Glyph == new Rune('i')).Cell.Background);
    }

    private static string Letters(string text) => string.Concat(text.Where(glyph => glyph != ' ').Order());
}
