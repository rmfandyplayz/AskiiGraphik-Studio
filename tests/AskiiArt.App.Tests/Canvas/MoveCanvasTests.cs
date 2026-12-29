// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.App.Canvas;
using AskiiArt.App.Canvas.Rendering;
using AskiiArt.App.Tests.Fakes;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Moving;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;

namespace AskiiArt.App.Tests.Canvas;

/// <summary>The Move tool's handles and knob through the real canvas view (ADRs 0096, 0097).</summary>
public sealed class MoveCanvasTests : IDisposable
{
    private static readonly CanvasPoint _corner = new(20, 10);

    private readonly TestCanvas _canvas = new(new CanvasSize(20, 10));
    private readonly Window _window;
    private readonly CanvasControl _control;

    public MoveCanvasTests()
    {
        var view = new CanvasView { DataContext = _canvas.ViewModel };
        _window = new Window { Width = 800, Height = 600, Content = view };
        _window.Show();
        Dispatcher.UIThread.RunJobs();
        _control = view.FindControl<CanvasControl>("Canvas")!;
        view.FocusCanvas();
        _canvas.ViewModel.SelectTool(MoveTool.Id);
        FillTheCanvas();
        Dispatcher.UIThread.RunJobs();
    }

    private Layer Layer => _canvas.Document.ActiveFrame.Layers[0];

    private CommandHistory History => _canvas.Session.History;

    private CellRect SelectedBox => _canvas.Session.Selection.Mask.Bounds;

    // Every step but the one that filled the canvas.
    private int StepCount => History.UndoCount - 1;

    public void Dispose()
    {
        _window.Close();
        Dispatcher.UIThread.RunJobs();
        _canvas.Dispose();
    }

    [AvaloniaFact]
    public void DraggingACorner_ScalesTheArt_AsOneStep()
    {
        Assert.Equal(8, _canvas.ViewModel.ActiveTool.Overlay.Markers!.Count);

        Drag(_corner, new CanvasPoint(10, 6));

        Assert.Equal(new CellRect(0, 0, 10, 6), SelectedBox);
        Assert.False(Layer.GetCell(new CellPoint(9, 5)).IsEmpty);
        Assert.True(Layer.GetCell(new CellPoint(10, 5)).IsEmpty);
        Assert.True(Layer.GetCell(new CellPoint(9, 6)).IsEmpty);
        Assert.Equal(UndoStepNames.Scale, History.GetStepNameKey(1));
        Assert.Equal(1, StepCount);
    }

    [AvaloniaFact]
    public void Shift_KeepsTheProportions_WhetherPressedBeforeOrDuringTheDrag()
    {
        Drag(_corner, new CanvasPoint(10, 9), RawInputModifiers.Shift);
        Assert.Equal(new CellRect(0, 0, 18, 9), SelectedBox);

        History.Undo();
        Press(_corner);
        MoveTo(new CanvasPoint(10, 9));
        Assert.Equal(new CellRect(0, 0, 10, 9), SelectedBox);

        _window.KeyPress(Key.LeftShift, RawInputModifiers.Shift, PhysicalKey.ShiftLeft, null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new CellRect(0, 0, 18, 9), SelectedBox);
    }

    [AvaloniaFact]
    public void Esc_DuringTheDrag_PutsTheArtBack_AndKeepsTheTool()
    {
        Press(_corner);
        MoveTo(new CanvasPoint(10, 6));

        _window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Dispatcher.UIThread.RunJobs();

        Assert.False(Layer.GetCell(new CellPoint(19, 9)).IsEmpty);
        Assert.Equal(0, StepCount);
        Assert.IsType<MoveTool>(_canvas.ViewModel.ActiveTool);
    }

    [AvaloniaFact]
    public void DraggingTheKnob_TurnsTheArt_AndReportsTheAngleMeanwhile()
    {
        var knob = Knob;
        Assert.True(knob.Y < 0);
        Press(knob);
        Assert.True(_canvas.ViewModel.IsTurning);

        // Straight to the right of the middle, so a quarter turn whatever the font.
        MoveTo(new CanvasPoint(18, 5));
        Assert.Equal(90, _canvas.ViewModel.TurnDegrees);

        Release(new CanvasPoint(18, 5));
        Assert.False(_canvas.ViewModel.IsTurning);
        Assert.Equal(UndoStepNames.Rotate, History.GetStepNameKey(1));
        Assert.Equal(1, StepCount);
        Assert.True(Knob.X > 10);
    }

    // The line is as long on screen whatever the zoom, so it's half as long in cells at twice the size.
    [AvaloniaFact]
    public void TheKnob_IsAsFarFromTheBoxOnScreen_AtAnyZoom()
    {
        var before = KnobDistance();

        _canvas.ViewModel.ZoomFactor = 0.5;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(before, KnobDistance(), 0.5);
    }

    [AvaloniaFact]
    public void CommandAndOption_TurnBy45DegreesInSquareCells()
    {
        var usesCmd = Application.Current!.PlatformSettings!.HotkeyConfiguration.CommandModifiers
            .HasFlag(KeyModifiers.Meta);
        var modifiers = RawInputModifiers.Alt | (usesCmd ? RawInputModifiers.Meta : RawInputModifiers.Control);
        Press(Knob);

        MoveTo(new CanvasPoint(14, 1.5), modifiers);

        Assert.Equal(45, _canvas.ViewModel.TurnDegrees);
        var corners = _canvas.ViewModel.ActiveTool.Overlay.Path!;
        Assert.Equal(corners[1].X - corners[0].X, corners[1].Y - corners[0].Y, 0.001);
    }

    [AvaloniaFact]
    public void TheNumberKeysOfToolsToCome_DoNothing()
    {
        _window.KeyPress(Key.D2, RawInputModifiers.None, PhysicalKey.Digit2, "2");
        _window.KeyTextInput("2");
        Dispatcher.UIThread.RunJobs();

        Assert.IsType<MoveTool>(_canvas.ViewModel.ActiveTool);
        Assert.Equal(0, StepCount);
    }

    private CanvasPoint Knob => _canvas.ViewModel.ActiveTool.Overlay.Knob!.Value.PlaceFor(Reach);

    private ToolMarkerReach Reach
    {
        get
        {
            var look = SelectionLook.FromResources(Application.Current!, _control.ActualThemeVariant);
            return look.ReachIn(_control.Viewport!);
        }
    }

    private double KnobDistance() =>
        PlaceOf(_canvas.ViewModel.ActiveTool.Overlay.Knob!.Value.Anchor).Y - PlaceOf(Knob).Y;

    private void FillTheCanvas()
    {
        var cells = new CellEditBuilder(_canvas.Document, Layer.Id);
        for (var x = 0; x < 20; x++)
        {
            for (var y = 0; y < 10; y++)
                cells.Set(new CellPoint(x, y), Cell.FromGlyph(new Rune('#')));
        }

        History.Execute(cells.Build()!);
    }

    private void Drag(CanvasPoint from, CanvasPoint to, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        Press(from, modifiers);
        MoveTo(to, modifiers);
        Release(to, modifiers);
    }

    private void Release(CanvasPoint point, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _window.MouseUp(PlaceOf(point), MouseButton.Left, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private void Press(CanvasPoint point, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _window.MouseMove(PlaceOf(point), modifiers);
        _window.MouseDown(PlaceOf(point), MouseButton.Left, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private void MoveTo(CanvasPoint point, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _window.MouseMove(PlaceOf(point), modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private Point PlaceOf(CanvasPoint point)
    {
        var bounds = _control.Viewport!.GetCellBounds(new CellPoint(0, 0)).ToRect(1);
        var inControl = new Point(bounds.X + point.X * bounds.Width, bounds.Y + point.Y * bounds.Height);
        return _control.TranslatePoint(inControl, _window)!.Value;
    }
}
