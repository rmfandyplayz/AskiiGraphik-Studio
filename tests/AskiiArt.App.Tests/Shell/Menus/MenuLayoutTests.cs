// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Actions;
using AskiiArt.App.Canvas;
using AskiiArt.App.Documents;
using AskiiArt.App.Editing;
using AskiiArt.App.Hosting;
using AskiiArt.App.Layers;
using AskiiArt.App.Ramps;
using AskiiArt.App.Resources;
using AskiiArt.App.Selection;
using AskiiArt.App.Shell;
using AskiiArt.App.Shell.Docking;
using AskiiArt.App.Shell.Menus;
using AskiiArt.App.Shell.Toolbars;
using AskiiArt.App.Tests.Fakes;
using AskiiArt.App.Transforms;

namespace AskiiArt.App.Tests.Shell.Menus;

public sealed class MenuLayoutTests
{
    private static string[] FileActionIds { get; } =
    [
        DocumentActionIds.New, DocumentActionIds.Open, DocumentActionIds.Save, DocumentActionIds.SaveAs,
        DocumentActionIds.ExportAsText, DocumentActionIds.ExportAsAnsi
    ];

    [Fact]
    public void WindowsAndLinux_HaveTheirMenus_AndHelpWithOpenLogFolderAndAbout()
    {
        var layout = MenuLayout.CreateDefault(PlatformTraits.Windows, includeDebugMenu: false);

        Assert.False(layout.IsSystemMenuBar);
        Assert.Empty(layout.ApplicationMenu);
        Assert.Collection(
            layout.WindowMenus,
            file =>
            {
                Assert.Equal(nameof(Strings.MenuFile), file.LabelKey);
                Assert.Equal([.. FileActionIds, ShellActionIds.Quit], ActionIdsIn(file.Entries));
            },
            AssertIsEditMenu,
            AssertIsSelectMenu,
            AssertIsDocumentMenu,
            AssertIsLayerMenu,
            AssertIsToolsMenu,
            AssertIsViewMenu,
            AssertIsWindowMenu,
            help =>
            {
                Assert.Equal(nameof(Strings.MenuHelp), help.LabelKey);
                Assert.Equal([ShellActionIds.OpenLogFolder, ShellActionIds.About], ActionIdsIn(help.Entries));
            });
    }

    [Fact]
    public void MacOS_PutsAboutInTheApplicationMenu_AndNoQuitInTheFileMenu()
    {
        var layout = MenuLayout.CreateDefault(PlatformTraits.MacOS, includeDebugMenu: false);

        Assert.True(layout.IsSystemMenuBar);
        var about = Assert.IsType<ActionMenuEntry>(Assert.Single(layout.ApplicationMenu));
        Assert.Equal(ShellActionIds.About, about.ActionId);
        Assert.Equal(nameof(Strings.MenuAboutAppFormat), about.LabelWithAppNameKey);

        Assert.Collection(
            layout.WindowMenus,
            file =>
            {
                Assert.Equal(nameof(Strings.MenuFile), file.LabelKey);
                Assert.Equal(
                [
                    DocumentActionIds.New, DocumentActionIds.Open, ShellActionIds.CloseWindow, DocumentActionIds.Save,
                    DocumentActionIds.SaveAs, DocumentActionIds.ExportAsText, DocumentActionIds.ExportAsAnsi
                ], ActionIdsIn(file.Entries));
            },
            AssertIsEditMenu,
            AssertIsSelectMenu,
            AssertIsDocumentMenu,
            AssertIsLayerMenu,
            AssertIsToolsMenu,
            AssertIsViewMenu,
            AssertIsWindowMenu,
            help =>
            {
                Assert.Equal(nameof(Strings.MenuHelp), help.LabelKey);
                Assert.Equal([ShellActionIds.OpenLogFolder], ActionIdsIn(help.Entries));
            });
    }

    [Fact]
    public void OnlyMacOS_HasADockMenu_WithNewAndOpen()
    {
        var mac = MenuLayout.CreateDefault(PlatformTraits.MacOS, includeDebugMenu: false);
        var windows = MenuLayout.CreateDefault(PlatformTraits.Windows, includeDebugMenu: false);

        Assert.Equal([DocumentActionIds.New, DocumentActionIds.Open], ActionIdsIn(mac.DockMenu));
        Assert.Empty(windows.DockMenu);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DebugMenu_IsLastAndOnlyThereWhenRequested(bool isMacOS)
    {
        var platform = isMacOS ? PlatformTraits.MacOS : PlatformTraits.Windows;
        var withDebug = MenuLayout.CreateDefault(platform, includeDebugMenu: true);
        var withoutDebug = MenuLayout.CreateDefault(platform, includeDebugMenu: false);

        Assert.Equal(nameof(Strings.MenuDebug), withDebug.WindowMenus[^1].LabelKey);
        Assert.Equal(
            [
                DocumentActionIds.OpenSampleDocument,
                DocumentActionIds.OpenColorSample,
                DocumentActionIds.OpenAnsiTestSample,
                DocumentActionIds.OpenRgbTestSample,
                RampActionIds.OpenDensitySample,
                ShellActionIds.ThrowTestException,
                ShellActionIds.AllowTinyWindow,
                CanvasActionIds.ShowFrameRate,
                CanvasActionIds.MouseActsAsPen,
                WindowSampleActionIds.First,
                WindowSampleActionIds.Second,
                WindowSampleActionIds.Third,
            ],
            ActionIdsIn(withDebug.WindowMenus[^1].Entries));
        Assert.DoesNotContain(withoutDebug.WindowMenus, menu => menu.LabelKey == nameof(Strings.MenuDebug));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void EveryMenuEntry_RefersToARegisteredAction_AndHasALabel(bool isMacOS, bool includeDebugMenu)
    {
        var platform = isMacOS ? PlatformTraits.MacOS : PlatformTraits.Windows;
        var layout = MenuLayout.CreateDefault(platform, includeDebugMenu);
        using var canvas = new TestCanvas();
        var registry = new ActionRegistry(TestActions.CreateProviders(canvas, new FakeAppShell(),
            includeDebugActions: includeDebugMenu, platform: platform));

        foreach (var actionId in layout.ActionIds().Concat(ShellToolbars.CreateDefault().ActionIds()))
        {
            Assert.True(registry.Contains(actionId),
                $"A menu or the toolbar uses the unregistered action '{actionId}'.");
        }

        foreach (var menu in layout.WindowMenus)
            Assert.False(string.IsNullOrWhiteSpace(UiText.Get(menu.LabelKey)));
    }

    private static void AssertIsWindowMenu(MenuDefinition window)
    {
        Assert.Equal(nameof(Strings.MenuWindow), window.LabelKey);
        Assert.Equal(
        [
            WindowMenuActionIds.ToggleLayers, WindowMenuActionIds.ToggleHistory,
            WindowMenuActionIds.ToggleColor, WindowMenuActionIds.ToggleSwatches, WindowMenuActionIds.ToggleRamps,
            WindowMenuActionIds.ToggleCharacters, WindowMenuActionIds.ToggleFileToolbar,
            WindowMenuActionIds.ToggleToolsToolbar, WindowMenuActionIds.ToggleEditToolbar,
            WindowMenuActionIds.ToggleViewToolbar,
            WindowMenuActionIds.ToggleToolOptionsToolbar, WindowMenuActionIds.ToggleColorsToolbar,
            WindowMenuActionIds.ResetLayout
        ], ActionIdsIn(window.Entries));
    }

    private static void AssertIsEditMenu(MenuDefinition edit)
    {
        Assert.Equal(nameof(Strings.MenuEdit), edit.LabelKey);
        Assert.Equal(
            [
                EditActionIds.Undo, EditActionIds.Redo, EditActionIds.Cut, EditActionIds.Copy, EditActionIds.Paste,
                EditActionIds.CopyAsText, EditActionIds.CopyAsAnsi, SelectionActionIds.DeleteSelectedCells,
                TransformActionIds.FlipHorizontally, TransformActionIds.FlipVertically,
                TransformActionIds.RotateRightPerceptually, TransformActionIds.RotateLeftPerceptually,
                TransformActionIds.RotateRightMathematically, TransformActionIds.RotateLeftMathematically
            ],
            ActionIdsIn(edit.Entries));
    }

    private static void AssertIsSelectMenu(MenuDefinition select)
    {
        Assert.Equal(nameof(Strings.MenuSelect), select.LabelKey);
        Assert.Equal(
            [
                SelectionActionIds.SelectAll, SelectionActionIds.Deselect, SelectionActionIds.Invert,
                SelectionActionIds.Grow, SelectionActionIds.Shrink, SelectionActionIds.SelectCellsWithGlyphs,
                SelectionActionIds.SelectCellsWithBackground
            ],
            ActionIdsIn(select.Entries));
    }

    private static void AssertIsDocumentMenu(MenuDefinition document)
    {
        Assert.Equal(nameof(Strings.MenuDocument), document.LabelKey);
        Assert.Equal(
        [
            DocumentActionIds.ResizeCanvas, DocumentActionIds.Font, DocumentActionIds.AsciiOnly,
            ColorModeActionIds.Monochrome, ColorModeActionIds.Ansi, ColorModeActionIds.Rgb
        ], ActionIdsIn(document.Entries));
    }

    private static void AssertIsLayerMenu(MenuDefinition menu)
    {
        Assert.Equal(nameof(Strings.MenuLayer), menu.LabelKey);
        Assert.Equal(
        [
            LayerActionIds.New,
            LayerActionIds.Duplicate,
            LayerActionIds.Delete,
            LayerActionIds.Rename,
            LayerActionIds.MoveUp,
            LayerActionIds.MoveDown,
            LayerActionIds.MergeDown
        ], ActionIdsIn(menu.Entries));
    }

    private static void AssertIsToolsMenu(MenuDefinition menu)
    {
        Assert.Equal(nameof(Strings.MenuTools), menu.LabelKey);
        Assert.Equal(
            [
                ToolActionIds.Hand,
                ToolActionIds.Move,
                ToolActionIds.RectangleSelect,
                ToolActionIds.EllipseSelect,
                ToolActionIds.Lasso,
                ToolActionIds.PolygonalLasso,
                ToolActionIds.MagicWand,
                ToolActionIds.Text,
                ToolActionIds.Brush,
                ToolActionIds.ForegroundBrush,
                ToolActionIds.BackgroundBrush,
                ToolActionIds.CharacterBrush,
                ToolActionIds.LineBrush,
                ToolActionIds.Eraser,
                ToolActionIds.SoftEraser,
                ToolActionIds.BackgroundEraser,
                ToolActionIds.Line,
                ToolActionIds.Curve,
                ToolActionIds.Rectangle,
                ToolActionIds.Ellipse,
                ToolActionIds.Table,
                ToolActionIds.Fill,
                ToolActionIds.Gradient,
                ToolActionIds.Eyedropper
            ],
            ActionIdsIn(menu.Entries));
    }

    private static void AssertIsViewMenu(MenuDefinition view)
    {
        Assert.Equal(nameof(Strings.MenuView), view.LabelKey);
        Assert.Equal(
            [CanvasActionIds.ZoomIn, CanvasActionIds.ZoomOut, CanvasActionIds.ActualSize, CanvasActionIds.ShowGrid],
            ActionIdsIn(view.Entries));
    }

    private static string[] ActionIdsIn(IEnumerable<MenuEntry> entries)
    {
        return entries.OfType<ActionMenuEntry>().Select(entry => entry.ActionId).ToArray();
    }
}
