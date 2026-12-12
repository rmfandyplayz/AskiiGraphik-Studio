// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.App.Canvas;
using AskiiArt.App.Tests.Fakes;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Filling;
using AskiiArt.Core.Tools.Gradients;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;

namespace AskiiArt.App.Tests.Canvas;

/// <summary>
/// The Gradient tool through the real canvas view (ADR 0084): its letter key, placing a gradient with the pointer,
/// taking a node away with a right click or Backspace, and placing a midpoint with Ctrl, or Cmd on a Mac (ADR 0085).
/// </summary>
public sealed class GradientCanvasTests : IDisposable
{
    private static readonly CellPoint _start = new(2, 1);
    private static readonly CellPoint _middle = new(8, 1);
    private static readonly CellPoint _end = new(14, 1);

    private readonly TestCanvas _canvas = new(new CanvasSize(20, 10));
    private readonly Window _window;
    private readonly CanvasControl _control;

    public GradientCanvasTests()
    {
        var view = new CanvasView { DataContext = _canvas.ViewModel };
        _window = new Window { Width = 800, Height = 600, Content = view };
        _window.Show();
        Dispatcher.UIThread.RunJobs();
        _control = view.FindControl<CanvasControl>("Canvas")!;
        view.FocusCanvas();
        Dispatcher.UIThread.RunJobs();
    }

    private Layer Layer => _canvas.Document.ActiveFrame.Layers[0];

    private CommandHistory History => _canvas.Session.History;

    private int NodeCount => _canvas.ViewModel.ActiveTool.Overlay.Markers?.Count ?? 0;

    public void Dispose()
    {
        _window.Close();
        Dispatcher.UIThread.RunJobs();
        _canvas.Dispose();
    }

    [AvaloniaFact]
    public void TheGKey_ChoosesFill_AndThen2TheGradientTool()
    {
        PressLetter(Key.G, PhysicalKey.G, "g");
        Assert.IsType<FillTool>(_canvas.ViewModel.ActiveTool);

        PressLetter(Key.D2, PhysicalKey.Digit2, "2");
        Assert.IsType<GradientTool>(_canvas.ViewModel.ActiveTool);

        PressLetter(Key.V, PhysicalKey.V, "v");
        PressLetter(Key.G, PhysicalKey.G, "g");
        Assert.IsType<GradientTool>(_canvas.ViewModel.ActiveTool);

        PressLetter(Key.D1, PhysicalKey.Digit1, "1");
        Assert.IsType<FillTool>(_canvas.ViewModel.ActiveTool);

        void PressLetter(Key key, PhysicalKey physicalKey, string text)
        {
            _window.KeyPress(key, RawInputModifiers.None, physicalKey, text);
            _window.KeyTextInput(text);
            _window.KeyRelease(key, RawInputModifiers.None, physicalKey, text);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void ADrag_FillsTheCanvas_FromDarkToLight_AndEnterMakesItOneStep()
    {
        PlaceGradient();

        Assert.Equal(new Rune('@'), Layer.GetCell(new CellPoint(0, 0)).Glyph);
        Assert.Equal(new Rune('.'), Layer.GetCell(new CellPoint(19, 9)).Glyph);
        Assert.Equal(2, NodeCount);

        PressKey(Key.Enter, PhysicalKey.Enter);

        Assert.Equal(0, NodeCount);
        Assert.Equal(new Rune('@'), Layer.GetCell(new CellPoint(0, 0)).Glyph);
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(UndoStepNames.Gradient, History.GetStepNameKey(0));
    }

    [AvaloniaFact]
    public void ARightClickOnANode_RemovesIt_AndElsewhereDoesNothing()
    {
        PlaceGradient();
        Click(_middle, MouseButton.Left);
        Assert.Equal(3, NodeCount);

        Click(new CellPoint(8, 6), MouseButton.Right);
        Assert.Equal(3, NodeCount);

        Click(_middle, MouseButton.Right);
        Assert.Equal(2, NodeCount);

        _canvas.ViewModel.ActiveTool.Undo();
        Assert.Equal(3, NodeCount);
    }

    // With something selected, Backspace away from a node mustn't empty the selected cells.
    [AvaloniaFact]
    public void Backspace_RemovesTheNodeUnderThePointer_AndNeverTheArt()
    {
        PlaceGradient();
        Click(_middle, MouseButton.Left);

        PressKey(Key.Back, PhysicalKey.Backspace);
        Assert.Equal(2, NodeCount);

        _window.MouseMove(CentreOf(new CellPoint(8, 6)));
        PressKey(Key.Back, PhysicalKey.Backspace);

        Assert.Equal(2, NodeCount);
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(new Rune('@'), Layer.GetCell(new CellPoint(0, 0)).Glyph);
    }

    [AvaloniaFact]
    public void ACtrlClickOnTheLine_PlacesAMidpoint_AndARightClickRemovesIt()
    {
        PlaceGradient();
        var middle = Layer.GetCell(_middle);
        var place = new CellPoint(11, 1);

        Click(place, MouseButton.Left, RawInputModifiers.Control);
        Assert.Equal([ToolMarkerKind.MidpointUnderPointer, ToolMarkerKind.Node, ToolMarkerKind.Node],
            _canvas.ViewModel.ActiveTool.Overlay.Markers!.Select(marker => marker.Kind));
        Assert.Equal(middle.Glyph, Layer.GetCell(place).Glyph);
        Assert.NotEqual(middle.Glyph, Layer.GetCell(_middle).Glyph);

        Click(place, MouseButton.Right);
        Assert.Equal(2, NodeCount);
        Assert.Equal(middle.Glyph, Layer.GetCell(_middle).Glyph);
    }

    [AvaloniaFact]
    public void ARightClickDuringADrag_ChangesNothing()
    {
        PlaceGradient();
        Click(_middle, MouseButton.Left);

        _window.MouseDown(CentreOf(_middle), MouseButton.Left);
        _window.MouseDown(CentreOf(_middle), MouseButton.Right);
        _window.MouseUp(CentreOf(_middle), MouseButton.Right);
        _window.MouseUp(CentreOf(_middle), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(3, NodeCount);
    }

    [AvaloniaFact]
    public void Esc_TakesTheGradientAway_AndKeepsTheTool()
    {
        PlaceGradient();

        PressKey(Key.Escape, PhysicalKey.Escape);

        Assert.True(Layer.GetCell(new CellPoint(0, 0)).IsEmpty);
        Assert.Equal(0, History.UndoCount);
        Assert.IsType<GradientTool>(_canvas.ViewModel.ActiveTool);
    }

    private void PlaceGradient()
    {
        _canvas.ViewModel.SelectTool(GradientTool.Id);
        Dispatcher.UIThread.RunJobs();
        _window.MouseDown(CentreOf(_start), MouseButton.Left);
        _window.MouseMove(CentreOf(_end));
        _window.MouseUp(CentreOf(_end), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private void Click(CellPoint cell, MouseButton button, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _window.MouseMove(CentreOf(cell), modifiers);
        _window.MouseDown(CentreOf(cell), button, modifiers);
        _window.MouseUp(CentreOf(cell), button, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private void PressKey(Key key, PhysicalKey physicalKey)
    {
        _window.KeyPress(key, RawInputModifiers.None, physicalKey, null);
        _window.KeyRelease(key, RawInputModifiers.None, physicalKey, null);
        Dispatcher.UIThread.RunJobs();
    }

    private Point CentreOf(CellPoint cell)
    {
        var inControl = _control.Viewport!.GetCellBounds(cell).ToRect(1).Center;
        return _control.TranslatePoint(inControl, _window)!.Value;
    }
}
