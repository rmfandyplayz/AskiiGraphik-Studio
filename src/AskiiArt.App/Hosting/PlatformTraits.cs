// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using Avalonia.Input;

namespace AskiiArt.App.Hosting;

/// <summary>
/// What's different about the platform the app runs on (ADR 0087). Everything that differs asks for a trait here, so
/// nothing else asks which OS this is.
/// </summary>
internal sealed record PlatformTraits
{
    /// <summary>
    /// Whether the app stays open with no window, as Mac apps do (ADR 0023). Closing the window is then an action of
    /// its own rather than the same as Quit, and the Dock icon's menu opens a new one.
    /// </summary>
    public required bool KeepsRunningWithoutWindow { get; init; }

    /// <summary>Whether the menus live in the system menu bar, with About and Quit in the application menu.</summary>
    public required bool HasSystemMenuBar { get; init; }

    /// <summary>
    /// Whether the caret moves by Mac keys: Option+arrow jumps and Cmd+arrow goes to an end. Elsewhere Ctrl+arrow jumps
    /// and Home and End go to the ends (ADR 0017).
    /// </summary>
    public required bool HasMacCaretKeys { get; init; }

    /// <summary>
    /// The modifier of the platform's shortcuts, Cmd or Ctrl, for when Avalonia's platform settings don't say.
    /// </summary>
    public required KeyModifiers CommandModifiers { get; init; }

    /// <summary>
    /// The pointer's shape while the canvas pans, while the chosen tool pans with a left-drag, and over the cells the
    /// Move tool would move (ADR 0067). Avalonia has no open hand of its own: its Hand is the pointing finger shown over
    /// links. On a Mac its DragMove is the system's open hand. Elsewhere DragMove is the drag-and-drop arrow, so the
    /// four-way move arrows stand in.
    /// </summary>
    public required StandardCursorType PanCursor { get; init; }

    /// <summary>
    /// Whether Avalonia can show the cursors that resize a window. On a Mac it can't: it shows a crosshair for the
    /// corners, and for the edges the arrows with a bar between them that move a divider. So the App draws them there
    /// (ADR 0090).
    /// </summary>
    public required bool HasResizeCursors { get; init; }

    /// <summary>
    /// The folder settings go in. On macOS, .NET's roaming folder is ~/.config, which Mac apps don't use, and its local
    /// one is the Application Support folder they do (ADR 0026).
    /// </summary>
    public required Environment.SpecialFolder SettingsFolder { get; init; }

    public static PlatformTraits Windows { get; } = new()
    {
        KeepsRunningWithoutWindow = false,
        HasSystemMenuBar = false,
        HasMacCaretKeys = false,
        CommandModifiers = KeyModifiers.Control,
        PanCursor = StandardCursorType.SizeAll,
        HasResizeCursors = true,
        SettingsFolder = Environment.SpecialFolder.ApplicationData
    };

    public static PlatformTraits MacOS { get; } = new()
    {
        KeepsRunningWithoutWindow = true,
        HasSystemMenuBar = true,
        HasMacCaretKeys = true,
        CommandModifiers = KeyModifiers.Meta,
        PanCursor = StandardCursorType.DragMove,
        HasResizeCursors = false,
        SettingsFolder = Environment.SpecialFolder.LocalApplicationData
    };

    /// <summary>Linux has nothing of its own so far.</summary>
    public static PlatformTraits Linux { get; } = Windows;

    /// <summary>The traits of the platform the app is running on.</summary>
    public static PlatformTraits Current { get; } = ForCurrentPlatform();

    private static PlatformTraits ForCurrentPlatform()
    {
        if (OperatingSystem.IsMacOS())
            return MacOS;

        return OperatingSystem.IsLinux() ? Linux : Windows;
    }
}
