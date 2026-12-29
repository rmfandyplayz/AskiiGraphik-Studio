// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Canvas;
using AskiiArt.App.Hosting;
using AskiiArt.Core.Tools;
using Avalonia;
using Avalonia.Headless.XUnit;

namespace AskiiArt.App.Tests.Canvas;

/// <summary>Which cursor each platform shows for what a drag would do (ADR 0090). A cursor's text is its name.</summary>
public sealed class ToolCursorsTests
{
    private const string Drawn = "BitmapCursor";

    [AvaloniaTheory]
    [InlineData(ToolCursor.Move, "SizeAll")]
    [InlineData(ToolCursor.ColumnDivider, "SizeWestEast")]
    [InlineData(ToolCursor.RowDivider, "SizeNorthSouth")]
    [InlineData(ToolCursor.SideEdge, "SizeWestEast")]
    [InlineData(ToolCursor.TopOrBottomEdge, "SizeNorthSouth")]
    [InlineData(ToolCursor.TopLeftCorner, "TopLeftCorner")]
    [InlineData(ToolCursor.TopRightCorner, "TopRightCorner")]
    [InlineData(ToolCursor.BottomLeftCorner, "BottomLeftCorner")]
    [InlineData(ToolCursor.BottomRightCorner, "BottomRightCorner")]
    [InlineData(ToolCursor.Rotate, "Hand")]
    public void OnWindows_TheyreAllTheSystems(ToolCursor cursor, string expected)
    {
        var cursors = new ToolCursors(Application.Current!, PlatformTraits.Windows);

        Assert.Equal(expected, cursors.For(cursor)!.ToString());
    }

    // The system's arrows with a bar are for dividers, as between docked windows, so an edge can't have them too.
    [AvaloniaTheory]
    [InlineData(ToolCursor.Move, "DragMove")]
    [InlineData(ToolCursor.ColumnDivider, "SizeWestEast")]
    [InlineData(ToolCursor.RowDivider, "SizeNorthSouth")]
    [InlineData(ToolCursor.SideEdge, Drawn)]
    [InlineData(ToolCursor.TopOrBottomEdge, Drawn)]
    [InlineData(ToolCursor.TopLeftCorner, Drawn)]
    [InlineData(ToolCursor.TopRightCorner, Drawn)]
    [InlineData(ToolCursor.BottomLeftCorner, Drawn)]
    [InlineData(ToolCursor.BottomRightCorner, Drawn)]
    [InlineData(ToolCursor.Rotate, "Hand")]
    public void OnAMac_ThoseThatResizeAreDrawn(ToolCursor cursor, string expected)
    {
        var cursors = new ToolCursors(Application.Current!, PlatformTraits.MacOS);

        Assert.Equal(expected, cursors.For(cursor)!.ToString());
    }

    [AvaloniaFact]
    public void TheNormalOne_IsNone_AndTheOthersAreMadeOnce()
    {
        var cursors = new ToolCursors(Application.Current!, PlatformTraits.MacOS);

        Assert.Null(cursors.For(ToolCursor.Normal));
        Assert.Same(cursors.For(ToolCursor.SideEdge), cursors.For(ToolCursor.SideEdge));
    }
}
