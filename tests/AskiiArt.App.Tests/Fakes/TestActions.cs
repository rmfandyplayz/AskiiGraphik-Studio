// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Actions;
using AskiiArt.App.Canvas;
using AskiiArt.App.Characters;
using AskiiArt.App.Documents;
using AskiiArt.App.Editing;
using AskiiArt.App.Hosting;
using AskiiArt.App.Layers;
using AskiiArt.App.Ramps;
using AskiiArt.App.Selection;
using AskiiArt.App.Shell;
using AskiiArt.App.Shell.Docking;
using AskiiArt.App.Transforms;
using Microsoft.Extensions.Logging.Abstractions;

namespace AskiiArt.App.Tests.Fakes;

/// <summary>Every action provider the real app registers, wired to fakes and a test canvas.</summary>
internal static class TestActions
{
    public static IActionProvider[] CreateProviders(TestCanvas canvas, FakeAppShell shell,
        FakeDocumentDialogs? dialogs = null, bool includeDebugActions = false, PlatformTraits? platform = null,
        LayersPanelViewModel? layers = null, RampsPanelViewModel? ramps = null,
        CharactersPanelViewModel? characters = null) =>
    [
        new ShellActions(shell, new AppDataLocations("root"), includeDebugActions,
            platform ?? PlatformTraits.Windows),
        new CanvasActions(canvas.ViewModel, includeDebugActions),
        new ToolActions(canvas.ViewModel),
        new EditActions(canvas.ActiveDocument, canvas.ViewModel, canvas.TextExporter, canvas.AnsiExporter, shell),
        new ClipboardActions(canvas.ActiveDocument, canvas.ViewModel, shell),
        new SelectionActions(canvas.ActiveDocument),
        new TransformActions(canvas.ActiveDocument, canvas.ViewModel),
        new WindowMenuActions(new ShellDocking(new FakeAppSettings(), NullLogger<ShellDocking>.Instance)),
        new ToolbarMenuActions(new ShellDocking(new FakeAppSettings(), NullLogger<ShellDocking>.Instance)),
        new WindowFrameActions(new ShellDocking(new FakeAppSettings(), NullLogger<ShellDocking>.Instance)),
        new WindowSampleActions(new ShellDocking(new FakeAppSettings(), NullLogger<ShellDocking>.Instance),
            includeDebugActions),
        new LayerActions(layers ?? new LayersPanelViewModel(canvas.ActiveDocument)),
        new ColorModeActions(canvas.ActiveDocument, shell),
        new RampActions(ramps ?? canvas.CreateRampsPanelViewModel(shell), canvas.ActiveDocument,
            canvas.CreateDocumentFiles(dialogs ?? new FakeDocumentDialogs(), shell), canvas.Fonts, canvas.Densities,
            includeDebugActions),
        new CharacterActions(characters ?? canvas.CreateCharactersPanelViewModel(shell)),
        CreateDocumentActions(canvas, shell, dialogs ?? new FakeDocumentDialogs(), includeDebugActions)
    ];

    public static DocumentActions CreateDocumentActions(TestCanvas canvas, FakeAppShell shell,
        FakeDocumentDialogs dialogs, bool includeDebugActions = false) =>
        new(canvas.ActiveDocument, canvas.CreateDocumentFiles(dialogs, shell), dialogs, shell, includeDebugActions);
}
