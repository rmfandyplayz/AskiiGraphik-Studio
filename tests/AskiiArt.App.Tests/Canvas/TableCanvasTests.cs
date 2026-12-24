// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Canvas;
using AskiiArt.App.Hosting;
using AskiiArt.App.Shell.NumberBoxes;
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

    private static string MoveCursor => PlatformTraits.Current.PanCursor.ToString();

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
    public void ItsDividers_CanBeDragged_AddedAndRemovedWithCtrlClick_AndRemovedWithARightClickOrBackspace()
    {
        PlaceTable();

        Drag(new CellPoint(5, 2), new CellPoint(6, 2));
        Assert.Equal("·+----+--+---+······", Top);

        Click(new CellPoint(3, 1), MouseButton.Left, RawInputModifiers.Control);
        Assert.Equal("·+-+--+--+---+······", Top);

        Click(new CellPoint(3, 2), MouseButton.Left, RawInputModifiers.Control);
        Assert.Equal("·+----+--+---+······", Top);

        Click(new CellPoint(3, 1), MouseButton.Left, RawInputModifiers.Control);
        Click(new CellPoint(3, 2), MouseButton.Right);
        Assert.Equal("·+----+--+---+······", Top);

        _window.MouseMove(CentreOf(new CellPoint(9, 2)));
        PressKey(Key.Back, PhysicalKey.Backspace);
        Assert.Equal("·+----+------+······", Top);
        Assert.Equal(1, History.UndoCount);
    }

    [AvaloniaFact]
    public void ADragFromOneOfItsCells_OrBesideIt_MovesIt_WithTheMoveCursor()
    {
        PlaceTable();
        _window.MouseMove(CentreOf(new CellPoint(5, 2)));
        Assert.NotEqual(MoveCursor, _control.Cursor?.ToString());

        _window.MouseMove(CentreOf(new CellPoint(3, 2)));
        Assert.Equal(MoveCursor, _control.Cursor?.ToString());
        Drag(new CellPoint(3, 2), new CellPoint(5, 2));
        Assert.Equal("···+---+---+---+····", Top);

        _window.MouseMove(CentreOf(new CellPoint(19, 9)));
        Assert.Equal(MoveCursor, _control.Cursor?.ToString());
        Drag(new CellPoint(19, 9), new CellPoint(18, 9));
        Assert.Equal("··+---+---+---+·····", Top);
    }

    [AvaloniaFact]
    public void AClickBesideIt_FinishesIt_AndTheCursorIsTheNormalOneAgain()
    {
        PlaceTable();

        Click(new CellPoint(19, 9), MouseButton.Left);

        Assert.False(_canvas.ViewModel.ActiveTool.TakesUndo);
        Assert.Equal("·+---+---+---+······", Top);
        Assert.Equal(1, History.UndoCount);
        Assert.Null(_control.Cursor);
    }

    // The pasteboard around the canvas is beside the table too.
    [AvaloniaFact]
    public void AClickPastTheCanvas_FinishesIt()
    {
        PlaceTable();

        Click(new CellPoint(22, 5), MouseButton.Left);

        Assert.False(_canvas.ViewModel.ActiveTool.TakesUndo);
        Assert.Equal(1, History.UndoCount);
    }

    // Pressing Ctrl changes what a click does before the pointer moves.
    [AvaloniaFact]
    public void PressingCtrl_OverACell_TakesTheMoveCursorAway_UntilItsLetGo()
    {
        PlaceTable();
        _window.MouseMove(CentreOf(new CellPoint(3, 2)));

        _window.KeyPress(Key.LeftCtrl, RawInputModifiers.Control, PhysicalKey.ControlLeft, null);
        Assert.Null(_control.Cursor);

        _window.KeyRelease(Key.LeftCtrl, RawInputModifiers.None, PhysicalKey.ControlLeft, null);
        Assert.NotNull(_control.Cursor);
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

    // The box is set by the user and by the table at once, so it's checked in the real toolbar.
    [AvaloniaFact]
    public void TheColumnsBox_ShowsAsManyAsFit_AndEachChangeIsAStep()
    {
        using var options = _canvas.CreateToolOptionsViewModel();
        var toolbar = new ToolOptionsToolbar { DataContext = options };
        var window = new Window { Width = 1200, Height = 100, Content = toolbar };
        window.Show();
        PlaceTable();
        var box = toolbar.GetVisualDescendants().OfType<NumberBox>().First(shown => shown.IsEffectivelyVisible);
        var text = box.GetVisualDescendants().OfType<TextBox>().Single();

        TypeColumns("30");
        Assert.Equal("·+-+-+-+-+-+-+······", Top);
        Assert.Equal("6", text.Text);

        // No more fit, so this is no step.
        TypeColumns("28");
        Assert.Equal("6", text.Text);

        TypeColumns("2");
        Assert.Equal("·+-----+-----+······", Top);

        ClickButton(0);
        ClickButton(0);
        Assert.Equal("·+--+--+--+--+······", Top);
        Assert.Equal("4", text.Text);

        // A divider added on the canvas shows in the box, which goes on from there.
        _canvas.ViewModel.ActiveTool.Undo();
        Assert.Equal("·+---+---+---+······", Top);
        Click(new CellPoint(3, 1), MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("4", text.Text);
        ClickButton(1);
        Assert.Equal("·+---+---+---+······", Top);

        foreach (var columns in (string[])["4", "3", "2", "6", "3"])
        {
            _canvas.ViewModel.ActiveTool.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(columns, text.Text);
        }

        window.Close();

        void TypeColumns(string typed)
        {
            text.Focus();
            text.SelectAll();
            window.KeyTextInput(typed);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }

        void ClickButton(int index)
        {
            var button = box.GetVisualDescendants().OfType<RepeatButton>().ElementAt(index);
            var middle = new Point(button.Bounds.Width / 2, button.Bounds.Height / 2);
            var point = button.TranslatePoint(middle, window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }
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
