// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Hosting;
using AskiiArt.App.Theme;
using AskiiArt.Core.Tools;
using Avalonia.Controls;
using Avalonia.Input;

namespace AskiiArt.App.Canvas;

/// <summary>The platform's cursor for each <see cref="ToolCursor"/>, made when it's first needed (ADR 0090).</summary>
/// <param name="theme">Where the look of the ones the App draws is found.</param>
/// <param name="platform">The platform they're for.</param>
internal sealed class ToolCursors(IResourceHost theme, PlatformTraits platform)
{
    private readonly ResizeCursors _resizing = new(theme, platform);
    private readonly Dictionary<ToolCursor, Cursor> _made = [];

    /// <summary>The cursor for <paramref name="cursor"/>, or null for the normal arrow.</summary>
    public Cursor? For(ToolCursor cursor) => cursor switch
    {
        ToolCursor.Normal => null,
        ToolCursor.Move => Standard(cursor, platform.PanCursor),
        ToolCursor.ColumnDivider => Standard(cursor, StandardCursorType.SizeWestEast),
        ToolCursor.RowDivider => Standard(cursor, StandardCursorType.SizeNorthSouth),
        ToolCursor.SideEdge => _resizing.For(ResizeEdge.Side),
        ToolCursor.TopOrBottomEdge => _resizing.For(ResizeEdge.TopOrBottom),
        ToolCursor.TopLeftCorner => _resizing.For(ResizeEdge.TopLeftCorner),
        ToolCursor.TopRightCorner => _resizing.For(ResizeEdge.TopRightCorner),
        ToolCursor.BottomLeftCorner => _resizing.For(ResizeEdge.BottomLeftCorner),
        ToolCursor.BottomRightCorner => _resizing.For(ResizeEdge.BottomRightCorner),

        // No platform has one that turns, so a hand stands in for it (docs/TEMPORARY-UI.md).
        ToolCursor.Rotate => Standard(cursor, StandardCursorType.Hand),
        _ => throw new ArgumentOutOfRangeException(nameof(cursor), cursor, "It has no cursor.")
    };

    /// <summary>Lets go of the cursors made so far. They're made again if they're needed again.</summary>
    public void Release()
    {
        foreach (var cursor in _made.Values)
            cursor.Dispose();

        _made.Clear();
        _resizing.Release();
    }

    private Cursor Standard(ToolCursor cursor, StandardCursorType type)
    {
        if (!_made.TryGetValue(cursor, out var made))
        {
            made = new Cursor(type);
            _made.Add(cursor, made);
        }

        return made;
    }
}
