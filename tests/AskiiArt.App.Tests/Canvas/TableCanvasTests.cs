// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Canvas;
using AskiiArt.App.Tests.Fakes;
using AskiiArt.App.ToolOptions;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Tables;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace AskiiArt.App.Tests.Canvas;

/// <summary>
/// The Table tool through the real canvas view (ADR 0089): placing a table with the pointer, dragging, adding and
/// removing its dividers, its Columns in the Tool Options toolbar, and the keys that end it.
/// </summary>
public sealed class TableCanvasTests : IDisposable
{
    private readonly TestCanvas _canvas = new(new CanvasSize(20, 10));
    private readonly Window _window;
    private readonly CanvasControl _control;

    public TableCanvasTests()
    {
        var view = new CanvasView { DataContext = _canvas.ViewModel };
        _window = new Window { Width = 800, Height = 600, Content = view };
        _window.Show();
        Dispatcher.UIThread.RunJobs();
        _control = view.FindControl<CanvasControl>("Canvas")!;
        view.FocusCanvas();
        Dispatcher.UIThread.RunJobs();
        _canvas.ViewModel.SelectTool(TableTool.Id);
        Dispatcher.UIThread.RunJobs();
    }

    private CommandHistory History => _canvas.Session.History;

    // The table's top edge.
    private string Top
    {
        get
        {
            var layer = _canvas.Document.ActiveFrame.Layers[0];
            return string.Concat(Enumerable.Range(0, 20).Select(x =>
                layer.GetCell(new CellPoint(x, 1)) is { HasGlyph: true } cell ? cell.Glyph.ToString() : "·"));
        }
    }

    public void Dispose()
    {
        _window.Close();
        Dispatcher.UIThread.RunJobs();
        _canvas.Dispose();
    }

    [AvaloniaFact]
    public void ADrag_PlacesATable_AndEnterMakesItOneStep()
    {
        PlaceTable();
        Assert.Equal("·+---+---+---+······", Top);

        PressKey(Key.Enter, PhysicalKey.Enter);

        Assert.Equal("·+---+---+---+······", Top);
        Assert.False(_canvas.ViewModel.ActiveTool.TakesUndo);
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(UndoStepNames.Table, History.GetStepNameKey(0));
    }

    [AvaloniaFact]
    public void ItsDividers_CanBeDragged_AddedWithAClick_AndRemovedWithARightClickOrBackspace()
    {
        PlaceTable();

        Drag(new CellPoint(5, 2), new CellPoint(6, 2));
        Assert.Equal("·+----+--+---+······", Top);

        Click(new CellPoint(3, 1), MouseButton.Left);
        Assert.Equal("·+-+--+--+---+······", Top);

        Click(new CellPoint(3, 2), MouseButton.Right);
        Assert.Equal("·+----+--+---+······", Top);

        _window.MouseMove(CentreOf(new CellPoint(9, 2)));
        PressKey(Key.Back, PhysicalKey.Backspace);
        Assert.Equal("·+----+------+······", Top);
        Assert.Equal(1, History.UndoCount);
    }

    [AvaloniaFact]
    public void ItsColumns_CanBeChangedInTheToolOptions()
    {
        using var options = _canvas.CreateToolOptionsViewModel();
        PlaceTable();
        var columns = options.Items.OfType<NumberToolOptionItem>().First();

        columns.Value = 4;
        columns.Value = 2;
        options.EndAdjustment();
        Assert.Equal("·+-----+-----+······", Top);

        columns.Value = 30;
        options.EndAdjustment();
        Assert.Equal("·+-+-+-+-+-+-+······", Top);
        Assert.Equal(6, columns.Value);

        _canvas.ViewModel.ActiveTool.Undo();
        _canvas.ViewModel.ActiveTool.Undo();
        Assert.Equal("·+---+---+---+······", Top);
        Assert.Equal(3, columns.Value);
    }

    // The slider is set by the pointer and by the table at once, so it's checked in the real toolbar.
    [AvaloniaFact]
    public void TheColumnsSlider_GoesBackToAsManyAsFit()
    {
        using var options = _canvas.CreateToolOptionsViewModel();
        var toolbar = new ToolOptionsToolbar { DataContext = options };
        var window = new Window { Width = 1200, Height = 100, Content = toolbar };
        window.Show();
        PlaceTable();
        var slider = toolbar.GetVisualDescendants().OfType<Slider>().First();

        slider.Value = 30;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("·+-+-+-+-+-+-+······", Top);
        Assert.Equal(6, slider.Value);

        slider.Value = 28;
        slider.Value = 2;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("·+-----+-----+······", Top);
        Assert.Equal(2, slider.Value);
        window.Close();
    }

    [AvaloniaFact]
    public void Esc_TakesTheTableAway_AndKeepsTheTool()
    {
        PlaceTable();

        PressKey(Key.Escape, PhysicalKey.Escape);

        Assert.Equal("····················", Top);
        Assert.Equal(0, History.UndoCount);
        Assert.IsType<TableTool>(_canvas.ViewModel.ActiveTool);
    }

    private void PlaceTable() => Drag(new CellPoint(1, 1), new CellPoint(13, 7));

    private void Drag(CellPoint from, CellPoint to)
    {
        _window.MouseMove(CentreOf(from));
        _window.MouseDown(CentreOf(from), MouseButton.Left);
        _window.MouseMove(CentreOf(to));
        _window.MouseUp(CentreOf(to), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private void Click(CellPoint cell, MouseButton button)
    {
        _window.MouseMove(CentreOf(cell));
        _window.MouseDown(CentreOf(cell), button);
        _window.MouseUp(CentreOf(cell), button);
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
