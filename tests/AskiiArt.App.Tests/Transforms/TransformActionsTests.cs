// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.App.Actions;
using AskiiArt.App.Canvas;
using AskiiArt.App.Tests.Fakes;
using AskiiArt.App.Transforms;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Tools.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;

namespace AskiiArt.App.Tests.Transforms;

/// <summary>
/// Flipping and turning the selected cells from the Edit menu and with Shift and a letter, with the real canvas view
/// (ADR 0092).
/// </summary>
public sealed class TransformActionsTests : IDisposable
{
    private readonly TestCanvas _canvas = new(new CanvasSize(20, 10));
    private readonly Window _window;
    private readonly CanvasControl _control;
    private readonly Dictionary<string, AppAction> _actions;

    public TransformActionsTests()
    {
        var view = new CanvasView { DataContext = _canvas.ViewModel };
        _window = new Window { Width = 800, Height = 600, Content = view };
        _window.Show();
        Dispatcher.UIThread.RunJobs();
        _control = view.FindControl<CanvasControl>("Canvas")!;
        view.FocusCanvas();
        Dispatcher.UIThread.RunJobs();
        _actions = new TransformActions(_canvas.ActiveDocument, _canvas.ViewModel).CreateActions()
            .ToDictionary(action => action.Id);

        // "/ab" with all three selected, about a middle at the second column and row.
        var cells = new CellEditBuilder(_canvas.Document, Layer.Id);
        for (var x = 0; x < 3; x++)
            cells.Set(new CellPoint(x, 1), Cell.FromGlyph(new Rune("/ab"[x])));

        History.Execute(cells.Build(UndoStepNames.Typing)!);
        SelectionEdits.Select(Session, SelectionMask.Rectangle(_canvas.Document.CanvasSize, new CellRect(0, 1, 3, 1)),
            UndoStepNames.RectangleSelect);
    }

    private EditingSession Session => _canvas.Session;

    private CommandHistory History => Session.History;

    private Layer Layer => _canvas.Document.ActiveFrame.Layers[0];

    public void Dispose()
    {
        _window.Close();
        Dispatcher.UIThread.RunJobs();
        _canvas.Dispose();
    }

    [AvaloniaTheory]
    [InlineData(TransformActionIds.FlipHorizontally, "···|ba\\|···")]
    [InlineData(TransformActionIds.FlipVertically, "···|\\ab|···")]
    [InlineData(TransformActionIds.RotateRightMathematically, "·\\·|·a·|·b·")]
    [InlineData(TransformActionIds.RotateLeftMathematically, "·b·|·a·|·\\·")]
    public void AMenuItem_ChangesTheSelectedCells(string actionId, string expected)
    {
        Assert.True(_actions[actionId].Command.CanExecute(null));

        _actions[actionId].Command.Execute(null);

        Assert.Equal(expected, ReadCorner());
    }

    // Which characters draw the turned slash depends on the font's ink, which each platform measures a little
    // differently, so ~ stands for any of them.
    [AvaloniaTheory]
    [InlineData(TransformActionIds.RotateRightPerceptually, "~~~|ab·|···")]
    [InlineData(TransformActionIds.RotateLeftPerceptually, "ab·|~~~|···")]
    public void AMenuItemThatRedraws_LaysTheSlashDown_AndKeepsTheLettersUpright(string actionId, string expected)
    {
        Assert.True(_actions[actionId].Command.CanExecute(null));

        _actions[actionId].Command.Execute(null);

        Assert.Equal(expected, string.Concat(ReadCorner().Select(glyph => "ab·|".Contains(glyph) ? glyph : '~')));
    }

    [AvaloniaTheory]
    [InlineData(Key.H, PhysicalKey.H, "H", UndoStepNames.FlipHorizontally)]
    [InlineData(Key.V, PhysicalKey.V, "V", UndoStepNames.FlipVertically)]
    [InlineData(Key.R, PhysicalKey.R, "R", UndoStepNames.RotateRightPerceptually)]
    [InlineData(Key.L, PhysicalKey.L, "L", UndoStepNames.RotateLeftPerceptually)]
    public void ShiftAndALetter_DoesTheSame(Key key, PhysicalKey physicalKey, string symbol, string stepName)
    {
        _canvas.ViewModel.SelectTool(MoveTool.Id);

        Press(key, physicalKey, symbol);

        Assert.Equal(stepName, History.GetStepNameKey(History.UndoCount - 1));
        Assert.IsType<MoveTool>(_canvas.ViewModel.ActiveTool);
    }

    [AvaloniaFact]
    public void WithABrushInHand_FourTurnsGiveTheCellsBack()
    {
        _canvas.ViewModel.SelectTool(CharacterBrushTool.Id);

        for (var turn = 0; turn < 4; turn++)
            Press(Key.R, PhysicalKey.R, "R");

        Assert.Equal("···|/ab|···", ReadCorner());
        Assert.Equal(UndoStepNames.RotateRightPerceptually, History.GetStepNameKey(History.UndoCount - 1));
        Assert.IsType<CharacterBrushTool>(_canvas.ViewModel.ActiveTool);
    }

    [AvaloniaFact]
    public void WhileTheTextToolsCaretShows_ShiftAndALetter_TypesIt()
    {
        _canvas.ViewModel.SelectTool(TextTool.Id);
        _window.MouseDown(CentreOf(new CellPoint(1, 1)), MouseButton.Left);
        _window.MouseUp(CentreOf(new CellPoint(1, 1)), MouseButton.Left);
        var steps = History.UndoCount;

        Press(Key.H, PhysicalKey.H, "H");
        Assert.Equal(steps, History.UndoCount);

        _window.KeyTextInput("H");
        Assert.Equal("···|/Hb|···", ReadCorner());
    }

    [AvaloniaFact]
    public void DuringAStroke_ShiftAndALetter_DoesNothing()
    {
        _canvas.ViewModel.SelectTool(CharacterBrushTool.Id);
        _window.MouseDown(CentreOf(new CellPoint(5, 5)), MouseButton.Left);

        Press(Key.H, PhysicalKey.H, "H");
        _window.MouseUp(CentreOf(new CellPoint(5, 5)), MouseButton.Left);

        Assert.Equal("···|/ab|···", ReadCorner());
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void OnALockedOrHiddenLayer_TheMenuItemsAreGreyedOut_AndTheKeysDoNothing(bool isLocked, bool isHidden)
    {
        var changes = 0;
        foreach (var action in _actions.Values)
            action.Command.CanExecuteChanged += (_, _) => changes++;

        History.Execute(new SetLayerPropertiesCommand(Layer.Id,
            Layer.Properties with { IsLocked = isLocked, IsVisible = !isHidden }));
        Press(Key.H, PhysicalKey.H, "H");

        Assert.True(changes >= _actions.Count);
        Assert.All(_actions.Values, action => Assert.False(action.Command.CanExecute(null)));
        Assert.Equal("···|/ab|···", ReadCorner());
    }

    [AvaloniaFact]
    public void TheMenuItems_FollowANewDocument()
    {
        var replacement = new EditingSession(Document.Create(new CanvasSize(3, 1), "Layer"));
        _canvas.ActiveDocument.Replace(replacement);
        var layer = replacement.Document.ActiveFrame.Layers[0];
        var cells = new CellEditBuilder(replacement.Document, layer.Id);
        cells.Set(default, Cell.FromGlyph(new Rune('(')));
        replacement.History.Execute(cells.Build(UndoStepNames.Typing)!);

        _actions[TransformActionIds.FlipHorizontally].Command.Execute(null);

        Assert.Equal(new Rune(')'), layer.GetCell(new CellPoint(2, 0)).Glyph);
    }

    // The top left 3 × 3 cells, row by row.
    private string ReadCorner() =>
        string.Join('|', Enumerable.Range(0, 3).Select(y => string.Concat(Enumerable.Range(0, 3).Select(x =>
        {
            var cell = Layer.GetCell(new CellPoint(x, y));
            return cell.HasGlyph ? cell.Glyph.ToString() : "·";
        }))));

    private void Press(Key key, PhysicalKey physicalKey, string symbol)
    {
        _window.KeyPress(key, RawInputModifiers.Shift, physicalKey, symbol);
        _window.KeyRelease(key, RawInputModifiers.Shift, physicalKey, symbol);
        Dispatcher.UIThread.RunJobs();
    }

    private Point CentreOf(CellPoint cell)
    {
        var inControl = _control.Viewport!.GetCellBounds(cell).ToRect(1).Center;
        return _control.TranslatePoint(inControl, _window)!.Value;
    }
}
