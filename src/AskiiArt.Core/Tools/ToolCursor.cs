// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools;

/// <summary>
/// What the pointer's shape says that a drag from where it is would do (ADR 0090). How each looks is the App's, by
/// platform.
/// </summary>
public enum ToolCursor
{
    /// <summary>Nothing of its own: the normal arrow.</summary>
    Normal,

    /// <summary>Moves something as a whole, such as the selected cells or a table.</summary>
    Move,

    /// <summary>Moves the upright line between two columns sideways.</summary>
    ColumnDivider,

    /// <summary>Moves the flat line between two rows up or down.</summary>
    RowDivider,

    /// <summary>Resizes something by its left or right edge.</summary>
    SideEdge,

    /// <summary>Resizes something by its top or bottom edge.</summary>
    TopOrBottomEdge,

    /// <summary>Resizes something by its top-left corner.</summary>
    TopLeftCorner,

    /// <summary>Resizes something by its top-right corner.</summary>
    TopRightCorner,

    /// <summary>Resizes something by its bottom-left corner.</summary>
    BottomLeftCorner,

    /// <summary>Resizes something by its bottom-right corner.</summary>
    BottomRightCorner,

    /// <summary>Turns something about its middle.</summary>
    Rotate
}
