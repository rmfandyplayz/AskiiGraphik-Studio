// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Actions;
using AskiiArt.App.Canvas;
using AskiiArt.App.Editing;
using AskiiArt.App.Hosting;
using AskiiArt.App.Layers;
using AskiiArt.App.Resources;
using AskiiArt.App.Settings;
using AskiiArt.App.Shell;
using AskiiArt.App.Shell.Docking;
using AskiiArt.App.Shell.Menus;
using AskiiArt.App.Shell.Toolbars;
using AskiiArt.App.Tests.Fakes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AskiiArt.App.Tests;

public sealed class AppTests : IDisposable
{
    private readonly TestCanvas _canvas = new();

    [AvaloniaFact]
    public void Initialize_SetsTheMacOSApplicationMenu()
    {
        // Avalonia's macOS menu exporter reads the application menu once, after Initialize and before
        // OnFrameworkInitializationCompleted, and never looks again. A menu set any later is ignored and
        // the user sees Avalonia's default "About Avalonia" menu instead.
        using var services = ServicesWithMenuLayout(
            MenuLayout.CreateDefault(PlatformTraits.MacOS, includeDebugMenu: false));
        var app = new App(services);

        app.Initialize();

        var applicationMenu = NativeMenu.GetMenu(app);
        Assert.NotNull(applicationMenu);
        var about = Assert.IsType<NativeMenuItem>(Assert.Single(applicationMenu.Items));
        Assert.Equal(UiText.GetWithAppName(nameof(Strings.MenuAboutAppFormat)), about.Header);
    }

    [AvaloniaFact]
    public void Initialize_OnWindowsAndLinux_SetsNoApplicationMenu()
    {
        using var services = ServicesWithMenuLayout(
            MenuLayout.CreateDefault(PlatformTraits.Windows, includeDebugMenu: false));
        var app = new App(services);

        app.Initialize();

        Assert.Null(NativeMenu.GetMenu(app));
    }

    public void Dispose() => _canvas.Dispose();

    private ServiceProvider ServicesWithMenuLayout(MenuLayout layout)
    {
        var services = new ServiceCollection();
        var shell = new FakeAppShell();
        var dialogs = new FakeDocumentDialogs();
        var ramps = _canvas.CreateRampsPanelViewModel(shell);
        var characters = _canvas.CreateCharactersPanelViewModel(shell);
        var providers = TestActions.CreateProviders(_canvas, shell, dialogs, ramps: ramps, characters: characters);
        foreach (var provider in providers)
            services.AddSingleton(provider);

        services.AddSingleton(_canvas.ViewModel);
        services.AddSingleton(new WindowTitle(_canvas.ActiveDocument));
        services.AddSingleton(_canvas.CreateDocumentFiles(dialogs, shell));
        services.AddSingleton<IAppShell>(shell);
        var settings = new FakeAppSettings();
        services.AddSingleton<IAppSettings>(settings);
        services.AddSingleton(new ShellDocking(settings, NullLogger<ShellDocking>.Instance));
        services.AddSingleton(new HistoryPanelViewModel(_canvas.ActiveDocument));
        services.AddSingleton(new LayersPanelViewModel(_canvas.ActiveDocument));
        services.AddSingleton(_canvas.CreatePaintColorsViewModel());
        services.AddSingleton(_canvas.CreateToolOptionsViewModel());
        services.AddSingleton(ramps);
        services.AddSingleton(characters);
        services.AddSingleton<RememberedToolState>();
        services.AddSingleton<ActionRegistry>();
        services.AddSingleton(layout);
        services.AddSingleton(ShellToolbars.CreateDefault());
        services.AddSingleton<MainWindowBuilder>();
        return services.BuildServiceProvider();
    }
}
