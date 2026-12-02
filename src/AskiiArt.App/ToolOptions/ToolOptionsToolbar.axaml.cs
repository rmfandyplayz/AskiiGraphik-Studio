// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace AskiiArt.App.ToolOptions;

/// <summary>The Tool Options toolbar: the chosen tool's options, such as the brush size and shape (ADR 0047).</summary>
internal sealed partial class ToolOptionsToolbar : StackPanel
{
    public ToolOptionsToolbar()
    {
        InitializeComponent();

        // Only the pointer changes an option here, since nothing takes the keyboard. The controls handle its release.
        AddHandler(PointerReleasedEvent, OnPointerReleasedAnywhere, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void OnPointerReleasedAnywhere(object? sender, PointerReleasedEventArgs e) =>
        (DataContext as ToolOptionsViewModel)?.EndAdjustment();
}
