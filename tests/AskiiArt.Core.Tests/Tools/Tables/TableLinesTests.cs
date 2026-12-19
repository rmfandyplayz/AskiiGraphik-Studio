// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Tables;

namespace AskiiArt.Core.Tests.Tools.Tables;

// Where a table's lines are in one direction (ADR 0089).
public sealed class TableLinesTests
{
    [Theory]
    [InlineData(0, 12, 3, new[] { 0, 4, 8, 12 })]
    [InlineData(5, 15, 3, new[] { 5, 9, 12, 15 })]
    [InlineData(0, 11, 3, new[] { 0, 4, 8, 11 })]
    [InlineData(2, 9, 1, new[] { 2, 9 })]
    [InlineData(-4, 4, 2, new[] { -4, 0, 4 })]
    public void EvenLines_AreSpacedEvenly_WithTheFirstCellsWiderByWhatIsLeftOver(int first, int last, int cells,
        int[] expected) =>
        Assert.Equal(expected, Even(first, last, cells).Positions);

    [Fact]
    public void EvenLines_AreAsManyAsFit()
    {
        Assert.Equal([0, 2, 4, 6], Even(0, 6, 20).Positions);
        Assert.Equal([0, 3, 5], Even(0, 5, 20).Positions);
        Assert.Equal([0, 2], Even(0, 2, 20).Positions);
        Assert.Null(TableLines.Even(0, 1, 1));
        Assert.Null(TableLines.Even(0, 0, 1));
        Assert.Equal(TableLines.MostCells, Even(0, 500, 400).CellCount);
    }

    [Fact]
    public void ADivider_MovesBetweenTheLinesBesideIt()
    {
        var lines = Even(0, 12, 3);

        Assert.Equal([0, 5, 8, 12], lines.Move(1, 5).Positions);
        Assert.Equal([0, 6, 8, 12], lines.Move(1, 20).Positions);
        Assert.Equal([0, 2, 8, 12], lines.Move(1, -20).Positions);
        Assert.Equal([0, 4, 8, 12], lines.Positions);
    }

    [Fact]
    public void MovingTheBorder_SpreadsTheDividersAsTheyWere()
    {
        var lines = Even(0, 12, 3).Move(1, 2);

        Assert.Equal([0, 4, 16, 24], lines.Move(3, 24).Positions);
        Assert.Equal([-12, -8, 4, 12], lines.Move(0, -12).Positions);
    }

    [Fact]
    public void TheBorder_StaysFarEnoughApartForEveryCell()
    {
        var lines = Even(0, 12, 3).Move(1, 2);

        Assert.Equal([0, 2, 4, 6], lines.Move(3, 1).Positions);
        Assert.Equal([0, 2, 4, 6], lines.Move(3, -50).Positions);
        Assert.Equal([6, 8, 10, 12], lines.Move(0, 50).Positions);
    }

    // However it's squeezed, no two lines get closer than one cell apart.
    [Fact]
    public void ResizingALopsidedTable_NeverCrowdsTheLines()
    {
        var lines = Even(0, 40, 8);
        for (var index = 1; index < 8; index++)
            lines = lines.Move(index, 0);

        for (var last = 60; last >= 10; last--)
        {
            var positions = lines.Move(8, last).Positions;
            Assert.All(positions.Skip(1).Zip(positions), pair => Assert.True(pair.First - pair.Second >= 2));
            Assert.Equal(0, positions[0]);
            Assert.Equal(Math.Max(last, 16), positions[^1]);
        }
    }

    [Fact]
    public void ADivider_FitsWhereItLeavesACellOnBothSides()
    {
        var lines = Even(0, 12, 3);

        Assert.Equal([2, 6, 10], Enumerable.Range(-3, 20).Where(lines.CanAddAt));
        Assert.Equal([0, 4, 6, 8, 12], lines.AddAt(6).Positions);
        Assert.Throws<ArgumentOutOfRangeException>(() => lines.AddAt(5));
    }

    [Fact]
    public void NoDividerFits_OnceThereAreTheMostCells()
    {
        var lines = Even(0, 300, TableLines.MostCells);

        Assert.DoesNotContain(Enumerable.Range(0, 300), lines.CanAddAt);
    }

    [Fact]
    public void ADividerCanBeRemoved_ButNotTheBorder()
    {
        var lines = Even(0, 12, 3);

        Assert.Equal([0, 8, 12], lines.Remove(1).Positions);
        Assert.Throws<ArgumentOutOfRangeException>(() => lines.Remove(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => lines.Remove(3));
    }

    [Fact]
    public void AnotherNumberOfCells_SpacesThemEvenlyAgain()
    {
        var lines = Even(0, 12, 3).Move(1, 2);

        Assert.Equal([0, 3, 6, 9, 12], lines.WithCells(4).Positions);
        Assert.Equal([0, 4, 8, 12], lines.WithCells(3).Positions);
    }

    [Fact]
    public void LinesAreEqual_WhenTheyreInTheSamePlaces()
    {
        Assert.Equal(Even(0, 12, 3), Even(0, 12, 3));
        Assert.Equal(Even(0, 12, 3).GetHashCode(), Even(0, 12, 3).GetHashCode());
        Assert.NotEqual(Even(0, 12, 3), Even(0, 12, 3).Move(1, 5));
        Assert.NotEqual(Even(0, 12, 3), Even(0, 12, 2));
    }

    private static TableLines Even(int first, int last, int cells) =>
        TableLines.Even(first, last, cells) ?? throw new InvalidOperationException("No cell fits.");
}
