// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Canvas;
using AskiiArt.App.Documents;
using AskiiArt.App.Editing;
using AskiiArt.App.Hosting;
using AskiiArt.App.Layers;
using AskiiArt.App.Ramps;
using AskiiArt.App.Resources;
using AskiiArt.App.Selection;
using AskiiArt.App.Shell.Docking;
using AskiiArt.App.Transforms;

namespace AskiiArt.App.Shell.Menus;

/// <summary>An entry in a menu: an action, or a separator.</summary>
internal abstract record MenuEntry;

/// <summary>
/// A menu item that invokes an action.
/// </summary>
/// <param name="ActionId">The action to invoke.</param>
/// <param name="LabelWithAppNameKey">
/// Optional. The key of a label that replaces the action's own label here, where <c>{0}</c> is
/// the app's display name (for example "About {0}" in the macOS application menu).
/// </param>
internal sealed record ActionMenuEntry(string ActionId, string? LabelWithAppNameKey = null) : MenuEntry;

internal sealed record SeparatorMenuEntry : MenuEntry;

/// <summary>A top-level menu, such as File or Help.</summary>
internal sealed record MenuDefinition(string LabelKey, IReadOnlyList<MenuEntry> Entries);

/// <summary>
/// Which menus exist and which actions they contain. This is plain data, so it can be tested
/// without a UI and later replaced by the owner's design or by user customization.
/// </summary>
/// <param name="ApplicationMenu">
/// The macOS application menu (the one named after the app). Avalonia adds the standard macOS
/// items below these entries: Services, Hide, Hide Others, Show All and Quit. Empty elsewhere.
/// </param>
/// <param name="WindowMenus">The menu bar: the macOS menu bar, or the bar inside the window.</param>
/// <param name="IsSystemMenuBar">
/// True on macOS, where the menus live in the system menu bar and it handles their shortcuts.
/// </param>
internal sealed record MenuLayout(
    IReadOnlyList<MenuEntry> ApplicationMenu,
    IReadOnlyList<MenuDefinition> WindowMenus,
    bool IsSystemMenuBar)
{
    /// <summary>
    /// The macOS Dock icon's menu. Its items work with no window open, which the menu bar can't
    /// offer: on macOS the File menu belongs to the window (ADR 0023). Empty elsewhere.
    /// </summary>
    public IReadOnlyList<MenuEntry> DockMenu { get; init; } = [];

    public static MenuLayout CreateDefault(PlatformTraits platform, bool includeDebugMenu)
    {
        var windowMenus = new List<MenuDefinition>();
        IReadOnlyList<MenuEntry> applicationMenu;

        var editMenu = new MenuDefinition(nameof(Strings.MenuEdit),
        [
            new ActionMenuEntry(EditActionIds.Undo),
            new ActionMenuEntry(EditActionIds.Redo),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(EditActionIds.Cut),
            new ActionMenuEntry(EditActionIds.Copy),
            new ActionMenuEntry(EditActionIds.Paste),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(EditActionIds.CopyAsText),
            new ActionMenuEntry(EditActionIds.CopyAsAnsi),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(SelectionActionIds.DeleteSelectedCells),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(TransformActionIds.FlipHorizontally),
            new ActionMenuEntry(TransformActionIds.FlipVertically),
            new ActionMenuEntry(TransformActionIds.RotateRightPerceptually),
            new ActionMenuEntry(TransformActionIds.RotateLeftPerceptually),
            new ActionMenuEntry(TransformActionIds.RotateRightMathematically),
            new ActionMenuEntry(TransformActionIds.RotateLeftMathematically)
        ]);

        var selectMenu = new MenuDefinition(nameof(Strings.MenuSelect),
        [
            new ActionMenuEntry(SelectionActionIds.SelectAll),
            new ActionMenuEntry(SelectionActionIds.Deselect),
            new ActionMenuEntry(SelectionActionIds.Invert),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(SelectionActionIds.Grow),
            new ActionMenuEntry(SelectionActionIds.Shrink),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(SelectionActionIds.SelectCellsWithGlyphs),
            new ActionMenuEntry(SelectionActionIds.SelectCellsWithBackground)
        ]);

        // ASCII Only and the colour modes sit here until the owner designs document options.
        var documentMenu = new MenuDefinition(nameof(Strings.MenuDocument),
        [
            new ActionMenuEntry(DocumentActionIds.ResizeCanvas),
            new ActionMenuEntry(DocumentActionIds.Font),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(DocumentActionIds.AsciiOnly),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(ColorModeActionIds.Monochrome),
            new ActionMenuEntry(ColorModeActionIds.Ansi),
            new ActionMenuEntry(ColorModeActionIds.Rgb)
        ]);

        var layerMenu = new MenuDefinition(nameof(Strings.MenuLayer),
        [
            new ActionMenuEntry(LayerActionIds.New),
            new ActionMenuEntry(LayerActionIds.Duplicate),
            new ActionMenuEntry(LayerActionIds.Delete),
            new ActionMenuEntry(LayerActionIds.Rename),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(LayerActionIds.MoveUp),
            new ActionMenuEntry(LayerActionIds.MoveDown),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(LayerActionIds.MergeDown)
        ]);

        var toolsMenu = new MenuDefinition(nameof(Strings.MenuTools),
        [
            new ActionMenuEntry(ToolActionIds.Hand),
            new ActionMenuEntry(ToolActionIds.Move),
            new ActionMenuEntry(ToolActionIds.RectangleSelect),
            new ActionMenuEntry(ToolActionIds.EllipseSelect),
            new ActionMenuEntry(ToolActionIds.Lasso),
            new ActionMenuEntry(ToolActionIds.PolygonalLasso),
            new ActionMenuEntry(ToolActionIds.MagicWand),
            new ActionMenuEntry(ToolActionIds.Text),
            new ActionMenuEntry(ToolActionIds.Brush),
            new ActionMenuEntry(ToolActionIds.ForegroundBrush),
            new ActionMenuEntry(ToolActionIds.BackgroundBrush),
            new ActionMenuEntry(ToolActionIds.CharacterBrush),
            new ActionMenuEntry(ToolActionIds.LineBrush),
            new ActionMenuEntry(ToolActionIds.Eraser),
            new ActionMenuEntry(ToolActionIds.SoftEraser),
            new ActionMenuEntry(ToolActionIds.BackgroundEraser),
            new ActionMenuEntry(ToolActionIds.Line),
            new ActionMenuEntry(ToolActionIds.Curve),
            new ActionMenuEntry(ToolActionIds.Rectangle),
            new ActionMenuEntry(ToolActionIds.Ellipse),
            new ActionMenuEntry(ToolActionIds.Table),
            new ActionMenuEntry(ToolActionIds.Fill),
            new ActionMenuEntry(ToolActionIds.Gradient),
            new ActionMenuEntry(ToolActionIds.Eyedropper)
        ]);

        var viewMenu = new MenuDefinition(nameof(Strings.MenuView),
        [
            new ActionMenuEntry(CanvasActionIds.ZoomIn),
            new ActionMenuEntry(CanvasActionIds.ZoomOut),
            new ActionMenuEntry(CanvasActionIds.ActualSize),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(CanvasActionIds.ShowGrid)
        ]);

        var panelMenu = new MenuDefinition(nameof(Strings.MenuWindow),
        [
            new ActionMenuEntry(WindowMenuActionIds.ToggleLayers),
            new ActionMenuEntry(WindowMenuActionIds.ToggleHistory),
            new ActionMenuEntry(WindowMenuActionIds.ToggleColor),
            new ActionMenuEntry(WindowMenuActionIds.ToggleSwatches),
            new ActionMenuEntry(WindowMenuActionIds.ToggleRamps),
            new ActionMenuEntry(WindowMenuActionIds.ToggleCharacters),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(WindowMenuActionIds.ToggleFileToolbar),
            new ActionMenuEntry(WindowMenuActionIds.ToggleToolsToolbar),
            new ActionMenuEntry(WindowMenuActionIds.ToggleEditToolbar),
            new ActionMenuEntry(WindowMenuActionIds.ToggleViewToolbar),
            new ActionMenuEntry(WindowMenuActionIds.ToggleToolOptionsToolbar),
            new ActionMenuEntry(WindowMenuActionIds.ToggleColorsToolbar),
            new SeparatorMenuEntry(),
            new ActionMenuEntry(WindowMenuActionIds.ResetLayout)
        ]);

        if (platform.HasSystemMenuBar)
        {
            // macOS convention: About and Quit live in the application menu. Avalonia supplies
            // the Quit item there (with Cmd+Q), so the Quit action isn't listed again.
            applicationMenu = [new ActionMenuEntry(ShellActionIds.About, nameof(Strings.MenuAboutAppFormat))];
            windowMenus.Add(new MenuDefinition(nameof(Strings.MenuFile), [.. FileEntries(platform)]));
            windowMenus.Add(editMenu);
            windowMenus.Add(selectMenu);
            windowMenus.Add(documentMenu);
            windowMenus.Add(layerMenu);
            windowMenus.Add(toolsMenu);
            windowMenus.Add(viewMenu);
            windowMenus.Add(panelMenu);
            windowMenus.Add(new MenuDefinition(nameof(Strings.MenuHelp),
                [new ActionMenuEntry(ShellActionIds.OpenLogFolder)]));
        }
        else
        {
            applicationMenu = [];
            windowMenus.Add(new MenuDefinition(nameof(Strings.MenuFile),
            [
                .. FileEntries(platform),
                new SeparatorMenuEntry(),
                new ActionMenuEntry(ShellActionIds.Quit)
            ]));
            windowMenus.Add(editMenu);
            windowMenus.Add(selectMenu);
            windowMenus.Add(documentMenu);
            windowMenus.Add(layerMenu);
            windowMenus.Add(toolsMenu);
            windowMenus.Add(viewMenu);
            windowMenus.Add(panelMenu);
            windowMenus.Add(new MenuDefinition(nameof(Strings.MenuHelp),
            [
                new ActionMenuEntry(ShellActionIds.OpenLogFolder),
                new SeparatorMenuEntry(),
                new ActionMenuEntry(ShellActionIds.About),
            ]));
        }

        if (includeDebugMenu)
        {
            windowMenus.Add(new MenuDefinition(nameof(Strings.MenuDebug),
            [
                new ActionMenuEntry(DocumentActionIds.OpenSampleDocument),
                new ActionMenuEntry(DocumentActionIds.OpenColorSample),
                new ActionMenuEntry(DocumentActionIds.OpenAnsiTestSample),
                new ActionMenuEntry(DocumentActionIds.OpenRgbTestSample),
                new ActionMenuEntry(RampActionIds.OpenDensitySample),
                new ActionMenuEntry(ShellActionIds.ThrowTestException),
                new ActionMenuEntry(ShellActionIds.AllowTinyWindow),
                new ActionMenuEntry(CanvasActionIds.ShowFrameRate),
                new ActionMenuEntry(CanvasActionIds.MouseActsAsPen),
                new SeparatorMenuEntry(),
                new ActionMenuEntry(WindowSampleActionIds.First),
                new ActionMenuEntry(WindowSampleActionIds.Second),
                new ActionMenuEntry(WindowSampleActionIds.Third),
            ]));
        }

        IReadOnlyList<MenuEntry> dockMenu = [];
        if (platform.KeepsRunningWithoutWindow)
            dockMenu = [new ActionMenuEntry(DocumentActionIds.New), new ActionMenuEntry(DocumentActionIds.Open)];

        return new MenuLayout(applicationMenu, windowMenus, platform.HasSystemMenuBar) { DockMenu = dockMenu };
    }

    // The File menu's own items; on Windows and Linux, Quit follows them. On macOS, Close sits where
    // Mac apps put it.
    private static IEnumerable<MenuEntry> FileEntries(PlatformTraits platform)
    {
        yield return new ActionMenuEntry(DocumentActionIds.New);
        yield return new ActionMenuEntry(DocumentActionIds.Open);
        yield return new SeparatorMenuEntry();
        if (platform.KeepsRunningWithoutWindow)
            yield return new ActionMenuEntry(ShellActionIds.CloseWindow);

        yield return new ActionMenuEntry(DocumentActionIds.Save);
        yield return new ActionMenuEntry(DocumentActionIds.SaveAs);
        yield return new SeparatorMenuEntry();
        yield return new ActionMenuEntry(DocumentActionIds.ExportAsText);
        yield return new ActionMenuEntry(DocumentActionIds.ExportAsAnsi);
    }

    /// <summary>Every action id that appears in any menu, the Dock menu included.</summary>
    public IEnumerable<string> ActionIds()
    {
        return ApplicationMenu
            .Concat(WindowMenus.SelectMany(menu => menu.Entries))
            .Concat(DockMenu)
            .OfType<ActionMenuEntry>()
            .Select(entry => entry.ActionId);
    }
}
