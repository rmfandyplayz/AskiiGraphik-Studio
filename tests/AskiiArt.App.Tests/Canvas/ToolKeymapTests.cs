// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Canvas;
using AskiiArt.App.Hosting;
using AskiiArt.Core.Tools;
using Avalonia.Input;

namespace AskiiArt.App.Tests.Canvas;

public sealed class ToolKeymapTests
{
    private static readonly ToolKeymap _windows = ToolKeymap.CreateDefault(PlatformTraits.Windows);
    private static readonly ToolKeymap _macOS = ToolKeymap.CreateDefault(PlatformTraits.MacOS);

    [Theory]
    [InlineData(Key.Left, ToolModifiers.None, ToolKey.Left)]
    [InlineData(Key.Right, ToolModifiers.Command, ToolKey.JumpRight)]
    [InlineData(Key.Up, ToolModifiers.Command | ToolModifiers.Shift, ToolKey.LongJumpUp)]
    [InlineData(Key.Home, ToolModifiers.None, ToolKey.Home)]
    [InlineData(Key.End, ToolModifiers.None, ToolKey.End)]
    [InlineData(Key.Home, ToolModifiers.Command, ToolKey.Top)]
    [InlineData(Key.End, ToolModifiers.Command, ToolKey.Bottom)]
    [InlineData(Key.Back, ToolModifiers.None, ToolKey.Backspace)]
    [InlineData(Key.Enter, ToolModifiers.None, ToolKey.Enter)]
    public void WindowsAndLinux(Key key, ToolModifiers modifiers, ToolKey expected)
    {
        Assert.Equal(expected, _windows.Find(key, modifiers));
    }

    [Theory]
    [InlineData(Key.Left, ToolModifiers.None, ToolKey.Left)]
    [InlineData(Key.Right, ToolModifiers.Alt, ToolKey.JumpRight)]
    [InlineData(Key.Up, ToolModifiers.Command | ToolModifiers.Alt, ToolKey.LongJumpUp)]
    [InlineData(Key.Left, ToolModifiers.Command, ToolKey.Home)]
    [InlineData(Key.Right, ToolModifiers.Command, ToolKey.End)]
    [InlineData(Key.Up, ToolModifiers.Command, ToolKey.Top)]
    [InlineData(Key.Down, ToolModifiers.Command, ToolKey.Bottom)]
    [InlineData(Key.Home, ToolModifiers.None, ToolKey.Home)]
    [InlineData(Key.Back, ToolModifiers.None, ToolKey.Backspace)]
    public void MacOS(Key key, ToolModifiers modifiers, ToolKey expected)
    {
        Assert.Equal(expected, _macOS.Find(key, modifiers));
    }

    [Theory]
    [InlineData(ToolModifiers.Shift | ToolModifiers.Alt)]
    [InlineData(ToolModifiers.Command | ToolModifiers.Alt)]
    public void OtherModifiers_DontMatch(ToolModifiers modifiers)
    {
        Assert.Null(_windows.Find(Key.Left, modifiers));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShiftArrow_IsABigStep_OnEveryPlatform(bool isMacOS)
    {
        var keymap = ToolKeymap.CreateDefault(isMacOS ? PlatformTraits.MacOS : PlatformTraits.Windows);

        Assert.Equal(
            [ToolKey.FarLeft, ToolKey.FarRight, ToolKey.FarUp, ToolKey.FarDown],
            new[] { Key.Left, Key.Right, Key.Up, Key.Down }.Select(key => keymap.Find(key, ToolModifiers.Shift)));
    }

    [Fact]
    public void WindowsAndLinux_AltArrow_DoesNothing_BecauseALoneAltOpensTheMenuBar()
    {
        Assert.Null(_windows.Find(Key.Left, ToolModifiers.Alt));
    }

    [Fact]
    public void KeysToolsDontUse_DontMatch()
    {
        Assert.Null(_windows.Find(Key.A, ToolModifiers.None));
        Assert.Null(_macOS.Find(Key.Home, ToolModifiers.Command));
    }
}
