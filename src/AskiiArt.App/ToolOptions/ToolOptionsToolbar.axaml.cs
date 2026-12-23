// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Shell.NumberBoxes;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AskiiArt.App.ToolOptions;

/// <summary>The Tool Options toolbar: the chosen tool's options, such as the brush size and shape (ADR 0047).</summary>
internal sealed partial class ToolOptionsToolbar : StackPanel
{
    public ToolOptionsToolbar()
    {
        InitializeComponent();

        // What the pointer changes from a press to its release is one change. The controls handle the release, and a
        // press comes here before it reaches them. A number box says itself when the keyboard or the wheel changed it.
        AddHandler(PointerPressedEvent, (_, _) => EndAdjustment(), RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, (_, _) => EndAdjustment(), RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(NumberBox.AdjustmentEndedEvent, (_, _) => EndAdjustment());
    }

    private void EndAdjustment() => (DataContext as ToolOptionsViewModel)?.EndAdjustment();
}
