// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Hosting;
using Avalonia.Input;

namespace AskiiArt.App.Tests.Hosting;

public sealed class PlatformTraitsTests
{
    [Fact]
    public void Current_IsTheRunningPlatforms()
    {
        var expected = PlatformTraits.Windows;
        if (OperatingSystem.IsMacOS())
            expected = PlatformTraits.MacOS;
        else if (OperatingSystem.IsLinux())
            expected = PlatformTraits.Linux;

        Assert.Same(expected, PlatformTraits.Current);
    }

    [Fact]
    public void PanCursor_OnAMacIsTheOpenHand_AndElsewhereTheMoveArrows()
    {
        Assert.Equal(StandardCursorType.DragMove, PlatformTraits.MacOS.PanCursor);
        Assert.Equal(StandardCursorType.SizeAll, PlatformTraits.Windows.PanCursor);
        Assert.Equal(StandardCursorType.SizeAll, PlatformTraits.Linux.PanCursor);
    }

    [Fact]
    public void ResizeCursors_AreAvaloniasEverywhereButOnAMac()
    {
        Assert.False(PlatformTraits.MacOS.HasResizeCursors);
        Assert.True(PlatformTraits.Windows.HasResizeCursors);
        Assert.True(PlatformTraits.Linux.HasResizeCursors);
    }

    [Fact]
    public void SettingsFolder_OnMacOS_IsApplicationSupport_NotDotConfig()
    {
        if (!OperatingSystem.IsMacOS())
            return;

        Assert.EndsWith(Path.Combine("Library", "Application Support"),
            Environment.GetFolderPath(PlatformTraits.Current.SettingsFolder), StringComparison.Ordinal);
    }
}
