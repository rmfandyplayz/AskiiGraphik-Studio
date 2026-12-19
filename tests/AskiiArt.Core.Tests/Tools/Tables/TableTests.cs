// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Tables;

namespace AskiiArt.Core.Tests.Tools.Tables;

// What the pointer takes hold of on a table, and what that does (ADR 0089). The table's upright lines are in columns
// 0, 4, 8 and 12, and its flat ones in rows 0, 3 and 6. Cells are half as wide as they're tall.
public sealed class TableTests
{
    private const double HalfAsWide = 0.5;
    private static readonly ToolMarkerReach _zoomedIn = new(0.2, 0.1);

    private readonly Table _table = Table.In(new CellRect(0, 0, 13, 7), 3, 2)!;

    [Fact]
    public void ATable_FillsItsBox()
    {
        Assert.Equal([0, 4, 8, 12], _table.Columns.Positions);
        Assert.Equal([0, 3, 6], _table.Rows.Positions);
        Assert.Equal(new CellRect(0, 0, 13, 7), _table.Box);
        Assert.Null(Table.In(new CellRect(0, 0, 13, 2), 3, 2));
        Assert.Null(Table.In(new CellRect(0, 0, 2, 7), 3, 2));
    }

    [Theory]
    [InlineData(4.1, 1.5, 1, null)]
    [InlineData(4.9, 1.5, 1, null)]
    [InlineData(2.5, 3.1, null, 1)]
    [InlineData(0.5, 1.5, 0, null)]
    [InlineData(12.9, 4.5, 3, null)]
    [InlineData(6.5, 6.9, null, 2)]
    [InlineData(0.1, 0.1, 0, 0)]
    [InlineData(12.5, 6.5, 3, 2)]
    public void TheWholeCellOfALine_HoldsIt(double x, double y, int? column, int? row) =>
        Assert.Equal(new TableGrip(column, row), GripAt(x, y));

    [Theory]
    [InlineData(2.5, 1.5)]
    [InlineData(5.1, 1.5)]
    [InlineData(-0.1, 1.5)]
    [InlineData(13.1, 6.5)]
    [InlineData(4.5, 7.1)]
    [InlineData(40, 3.5)]
    public void ElsewhereThereIsNothingToHold(double x, double y) => Assert.Null(GripAt(x, y));

    // Zoomed out, where a cell is smaller than a marker, a line can still be held from a little further off.
    [Fact]
    public void ALine_IsAtLeastAsWideAsAMarker()
    {
        var zoomedOut = new ToolMarkerReach(1.2, 0.6);

        Assert.Equal(new TableGrip(1, null), _table.GripAt(new CanvasPoint(5.6, 1.5), zoomedOut, HalfAsWide));
        Assert.Equal(new TableGrip(0, null), _table.GripAt(new CanvasPoint(-0.6, 1.5), zoomedOut, HalfAsWide));
        Assert.Null(_table.GripAt(new CanvasPoint(-0.8, 1.5), zoomedOut, HalfAsWide));
    }

    [Fact]
    public void WhereADividerMeetsTheBorder_TheDividerIsHeld()
    {
        Assert.Equal(new TableGrip(1, null), GripAt(4.5, 0.5));
        Assert.Equal(new TableGrip(null, 1), GripAt(12.5, 3.5));
    }

    // At a distance of 0.3 across and 0.2 down, the pointer is nearer the upright line on screen, where 0.3 of a cell
    // across is as far as 0.15 down.
    [Fact]
    public void WhereTwoDividersCross_TheNearerOnScreenIsHeld()
    {
        Assert.Equal(new TableGrip(1, null), GripAt(4.8, 3.7));
        Assert.Equal(new TableGrip(null, 1), GripAt(4.9, 3.6));
    }

    [Fact]
    public void OnlyTheLinesInside_AreDividers()
    {
        Assert.True(_table.IsDivider(new TableGrip(1, null)));
        Assert.True(_table.IsDivider(new TableGrip(null, 1)));
        Assert.False(_table.IsDivider(new TableGrip(3, null)));
        Assert.False(_table.IsDivider(new TableGrip(null, 0)));
        Assert.False(_table.IsDivider(new TableGrip(0, 0)));
    }

    [Fact]
    public void ACorner_MovesBothLines()
    {
        var resized = _table.Move(new TableGrip(0, 2), -12, 6);

        Assert.Equal([-12, -4, 4, 12], resized.Columns.Positions);
        Assert.Equal([0, 6, 12], resized.Rows.Positions);
    }

    [Fact]
    public void AFlatEdge_TakesUprightDividers_AndAnUprightEdgeFlatOnes()
    {
        var withColumn = _table.AddDivider(new TableGrip(null, 0), new CellPoint(2, 0))!;
        Assert.Equal([0, 2, 4, 8, 12], withColumn.Columns.Positions);

        var tall = Table.In(new CellRect(0, 0, 13, 9), 3, 1)!;
        Assert.Equal([0, 5, 8], tall.AddDivider(new TableGrip(0, null), new CellPoint(0, 5))!.Rows.Positions);

        Assert.Null(_table.AddDivider(new TableGrip(null, 0), new CellPoint(3, 0)));
        Assert.Null(_table.AddDivider(new TableGrip(null, 1), new CellPoint(2, 3)));
        Assert.Null(_table.AddDivider(new TableGrip(0, 0), new CellPoint(0, 0)));
    }

    private TableGrip? GripAt(double x, double y) => _table.GripAt(new CanvasPoint(x, y), _zoomedIn, HalfAsWide);
}
