// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Tables;

/// <summary>
/// What the pointer can take hold of on a table: an upright line, a flat line, or a corner, which is one of each. The
/// numbers are the lines' places in <see cref="Table.Columns"/> and <see cref="Table.Rows"/>.
/// </summary>
/// <param name="Column">The upright line, or null.</param>
/// <param name="Row">The flat line, or null.</param>
internal readonly record struct TableGrip(int? Column, int? Row)
{
    /// <summary>Whether it's one of the table's corners.</summary>
    public bool IsCorner => Column is not null && Row is not null;
}

/// <summary>
/// Where a table's lines are (ADR 0089): its border and the dividers between its columns and between its rows. It never
/// changes; every edit makes another, so the Table tool can keep each as an undo step. How it looks is
/// <see cref="TableLook"/>'s.
/// </summary>
/// <param name="Columns">The upright lines, from the left border to the right.</param>
/// <param name="Rows">The flat lines, from the top border to the bottom.</param>
internal sealed record Table(TableLines Columns, TableLines Rows)
{
    /// <summary>The cells the table covers, its border included.</summary>
    public CellRect Box => CellRect.FromEdges(Columns.First, Rows.First, Columns.Last + 1, Rows.Last + 1);

    /// <summary>
    /// A table filling <paramref name="box"/>, of <paramref name="columns"/> columns and <paramref name="rows"/> rows,
    /// or as many as fit, evenly spaced. Null when the box is too small for even one cell.
    /// </summary>
    public static Table? In(CellRect box, int columns, int rows)
    {
        var columnLines = TableLines.Even(box.Left, box.Right - 1, columns);
        var rowLines = TableLines.Even(box.Top, box.Bottom - 1, rows);
        if (columnLines is null || rowLines is null)
            return null;

        return new Table(columnLines, rowLines);
    }

    /// <summary>
    /// What the pointer at <paramref name="pointer"/> would take hold of, or null when it's on no line. A line is as
    /// wide as its cells, or as <paramref name="reach"/> when that's wider, so it can still be held when zoomed out.
    /// Where a divider meets the border it's the divider, since the border can be held elsewhere, and where two
    /// dividers cross it's the one nearer on screen.
    /// </summary>
    public TableGrip? GripAt(CanvasPoint pointer, ToolMarkerReach reach, double cellWidthToHeight)
    {
        const double halfACell = 0.5;
        var acrossReach = Math.Max(reach.Across, halfACell);
        var downReach = Math.Max(reach.Down, halfACell);
        var isBeside = pointer.X < Columns.First + halfACell - acrossReach ||
                       pointer.X > Columns.Last + halfACell + acrossReach ||
                       pointer.Y < Rows.First + halfACell - downReach ||
                       pointer.Y > Rows.Last + halfACell + downReach;
        if (isBeside)
            return null;

        var column = Columns.NearestTo(pointer.X);
        var row = Rows.NearestTo(pointer.Y);
        var across = Columns.DistanceTo(column, pointer.X);
        var down = Rows.DistanceTo(row, pointer.Y);
        var isOnColumn = across <= acrossReach;
        var isOnRow = down <= downReach;
        if (!isOnColumn && !isOnRow)
            return null;

        if (!isOnRow)
            return new TableGrip(column, null);

        if (!isOnColumn)
            return new TableGrip(null, row);

        var isColumnBorder = Columns.IsBorder(column);
        var isRowBorder = Rows.IsBorder(row);
        if (isColumnBorder && isRowBorder)
            return new TableGrip(column, row);

        var isColumn = isColumnBorder == isRowBorder ? across * cellWidthToHeight <= down : isRowBorder;
        return isColumn ? new TableGrip(column, null) : new TableGrip(null, row);
    }

    /// <summary>Whether <paramref name="grip"/> is a divider rather than part of the border.</summary>
    public bool IsDivider(TableGrip grip)
    {
        if (grip.IsCorner)
            return false;

        return grip.Column is { } column ? !Columns.IsBorder(column) : !Rows.IsBorder(grip.Row!.Value);
    }

    /// <summary>
    /// With what <paramref name="grip"/> holds moved <paramref name="across"/> columns and <paramref name="down"/>
    /// rows, each line as far as it can go (<see cref="TableLines.Move"/>).
    /// </summary>
    public Table Move(TableGrip grip, int across, int down)
    {
        var columns = Columns;
        if (grip.Column is { } column)
            columns = Columns.Move(column, Columns[column] + across);

        var rows = Rows;
        if (grip.Row is { } row)
            rows = Rows.Move(row, Rows[row] + down);

        return new Table(columns, rows);
    }

    /// <summary>All of it moved <paramref name="distance"/> columns and rows, past the canvas's edges too.</summary>
    public Table MovedBy(CellPoint distance) => new(Columns.MovedBy(distance.X), Rows.MovedBy(distance.Y));

    /// <summary>
    /// With another divider that meets the border line <paramref name="grip"/> holds at <paramref name="cell"/>, or
    /// null when none fits there or the grip isn't one line of the border.
    /// </summary>
    public Table? AddDivider(TableGrip grip, CellPoint cell)
    {
        if (grip.IsCorner || IsDivider(grip))
            return null;

        if (grip.Row is not null)
            return Columns.CanAddAt(cell.X) ? this with { Columns = Columns.AddAt(cell.X) } : null;

        return Rows.CanAddAt(cell.Y) ? this with { Rows = Rows.AddAt(cell.Y) } : null;
    }

    /// <summary>Without the divider <paramref name="grip"/> holds.</summary>
    public Table RemoveDivider(TableGrip grip)
    {
        if (grip.Column is { } column)
            return this with { Columns = Columns.Remove(column) };

        return this with { Rows = Rows.Remove(grip.Row!.Value) };
    }
}
