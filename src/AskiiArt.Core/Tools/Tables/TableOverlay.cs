// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Tables;

/// <summary>What the canvas draws on top of a table while it's edited (ADR 0089).</summary>
internal static class TableOverlay
{
    /// <summary>
    /// A marker on each corner of <paramref name="table"/>, the one <paramref name="aim"/> is at marked, and a line
    /// along the divider or edge it's at. The line is faded where a press would add a divider, and along one that a
    /// press would take away.
    /// </summary>
    public static ToolOverlay Of(Table table, TableAim aim)
    {
        var markers = MarkersOf(table, aim);
        if (aim.Kind is TableAimKind.Nothing or TableAimKind.MoveTable || aim.Grip.IsCorner)
            return new ToolOverlay(Caret: null, Markers: markers);

        var isFaded = aim.Kind is TableAimKind.AddDivider or TableAimKind.RemoveDivider;
        return new ToolOverlay(Caret: null, Path: LineOf(table, aim), IsPathFaded: isFaded, Markers: markers);
    }

    private static List<ToolMarker> MarkersOf(Table table, TableAim aim)
    {
        var markers = new List<ToolMarker>();
        foreach (var column in (int[])[0, table.Columns.CellCount])
        {
            foreach (var row in (int[])[0, table.Rows.CellCount])
            {
                var isPointedAt = aim.Kind == TableAimKind.MoveLine && aim.Grip == new TableGrip(column, row);
                markers.Add(new ToolMarker(MiddleOf(table.Columns[column], table.Rows[row]),
                    isPointedAt ? ToolMarkerKind.NodeUnderPointer : ToolMarkerKind.Node));
            }
        }

        return markers;
    }

    // Along the line that's pointed at, or, for a divider to add, across the table from the edge that is.
    private static CanvasPoint[] LineOf(Table table, TableAim aim)
    {
        var isAdding = aim.Kind == TableAimKind.AddDivider;
        var isUpright = aim.Grip.Column is null == isAdding;
        if (isUpright)
        {
            var x = isAdding ? aim.AddsAt.X : table.Columns[aim.Grip.Column!.Value];
            return [MiddleOf(x, table.Rows.First), MiddleOf(x, table.Rows.Last)];
        }

        var y = isAdding ? aim.AddsAt.Y : table.Rows[aim.Grip.Row!.Value];
        return [MiddleOf(table.Columns.First, y), MiddleOf(table.Columns.Last, y)];
    }

    private static CanvasPoint MiddleOf(int x, int y) => new(x + 0.5, y + 0.5);
}
