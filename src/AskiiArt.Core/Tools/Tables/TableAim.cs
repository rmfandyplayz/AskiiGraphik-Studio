// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Tables;

/// <summary>What a press on a table does, by where the pointer is and whether Ctrl (Cmd on a Mac) is held.</summary>
internal enum TableAimKind
{
    /// <summary>Nothing.</summary>
    Nothing,

    /// <summary>Takes hold of a divider, an edge or a corner.</summary>
    MoveLine,

    /// <summary>
    /// Takes hold of the whole table, by one of its cells or from beside it. Let go beside it without having been
    /// dragged, it finishes the table.
    /// </summary>
    MoveTable,

    /// <summary>Adds a divider that meets the edge under the pointer there.</summary>
    AddDivider,

    /// <summary>Takes away the divider under the pointer.</summary>
    RemoveDivider
}

/// <summary>What the pointer is on, on a table (ADR 0090), and what a press there does.</summary>
/// <param name="Kind">What a press does.</param>
/// <param name="Grip">The line or corner the pointer is on, if that's what the press is about.</param>
/// <param name="AddsAt">The cell a divider would be added at, if one would.</param>
internal readonly record struct TableAim(TableAimKind Kind, TableGrip Grip = default, CellPoint AddsAt = default)
{
    /// <summary>
    /// What a press on <paramref name="table"/> does with the pointer in <paramref name="cell"/> and on
    /// <paramref name="grip"/>, if it's on one. While <paramref name="changesDividers"/>, dividers are added and
    /// removed and nothing is held, so reaching for a line and missing it can't move the table.
    /// </summary>
    public static TableAim At(Table table, TableGrip? grip, CellPoint cell, bool changesDividers)
    {
        if (grip is not { } pointedAt)
            return changesDividers ? default : new TableAim(TableAimKind.MoveTable);

        if (!changesDividers)
            return new TableAim(TableAimKind.MoveLine, pointedAt);

        if (table.IsDivider(pointedAt))
            return new TableAim(TableAimKind.RemoveDivider, pointedAt);

        var isRoom = table.AddDivider(pointedAt, cell) is not null;
        return isRoom ? new TableAim(TableAimKind.AddDivider, pointedAt, cell) : default;
    }

    /// <summary>The pointer's shape while this is what it's on, or holds, on <paramref name="table"/>.</summary>
    public ToolCursor CursorOn(Table table) => Kind switch
    {
        TableAimKind.MoveTable => ToolCursor.Move,
        TableAimKind.MoveLine => CursorOfLine(table),
        _ => ToolCursor.Normal
    };

    private ToolCursor CursorOfLine(Table table)
    {
        if (Grip.IsCorner)
            return CursorOfCorner();

        var isDivider = table.IsDivider(Grip);
        if (Grip.Column is not null)
            return isDivider ? ToolCursor.ColumnDivider : ToolCursor.SideEdge;

        return isDivider ? ToolCursor.RowDivider : ToolCursor.TopOrBottomEdge;
    }

    private ToolCursor CursorOfCorner()
    {
        if (Grip.Row == 0)
            return Grip.Column == 0 ? ToolCursor.TopLeftCorner : ToolCursor.TopRightCorner;

        return Grip.Column == 0 ? ToolCursor.BottomLeftCorner : ToolCursor.BottomRightCorner;
    }
}
