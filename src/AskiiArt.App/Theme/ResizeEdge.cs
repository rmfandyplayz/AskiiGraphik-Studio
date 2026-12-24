// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.App.Theme;

/// <summary>Which edge or corner of something resizes it, for the pointer's shape.</summary>
internal enum ResizeEdge
{
    /// <summary>The left or right edge.</summary>
    Side,

    /// <summary>The top or bottom edge.</summary>
    TopOrBottom,

    // One for each corner, since Linux's cursors for two opposite corners aren't the same.
    TopLeftCorner,
    TopRightCorner,
    BottomLeftCorner,
    BottomRightCorner
}
