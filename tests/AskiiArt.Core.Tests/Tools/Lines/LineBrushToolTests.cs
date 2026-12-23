// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Lines;
using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tests.Tools.Lines;

// The Line Brush (ADR 0091): freehand lines in the line characters. Cells here are half as wide as they're tall.
public sealed class LineBrushToolTests
{
    private const double HalfAsWide = 0.5;
    private static readonly CellColor _red = TestCells.Ansi(AnsiColor.Red);
    private static readonly CellColor _blue = TestCells.Ansi(AnsiColor.Blue);
    private static readonly string[] _untouched = ["abcdefghij", "··········", "··········", "··········"];

    private readonly EditingSession _session;
    private readonly ToolContext _context;
    private readonly LineBrushTool _tool;

    public LineBrushToolTests()
    {
        _session = new EditingSession(
            Document.Create(new CanvasSize(10, 4), "Layer", CharacterSet.Ascii, colorMode: ColorMode.Ansi));
        TestCells.Paint(Layer, _untouched);
        _context = TestTools.Context(_session, HalfAsWide);
        _tool = new LineBrushTool(_context);
        _context.Colors.Foreground = _red;
        _context.Colors.Background = _blue;
    }

    private Layer Layer => _session.Document.ActiveFrame.Layers[0];

    private CommandHistory History => _session.History;

    private ToolOptionValues Style => _context.Settings.For(LineStyleOptions.Group);

    private ToolOptionValues Character => _context.Settings.For(CharacterBrushOptions.Group);

    [Fact]
    public void AStroke_DrawsLineCharacters_InTheCurrentColors_AsOneStep()
    {
        Draw((1, 1), (2, 1), (3, 1), (6, 1));

        Assert.Equal(["abcdefghij", "·------···", "··········", "··········"], TestCells.Read(Layer));
        Assert.Equal(TestCells.Glyph('-', _red, _blue), CellAt(1, 1));
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(UndoStepNames.Paint, History.GetStepNameKey(0));

        History.Undo();
        Assert.Equal(_untouched, TestCells.Read(Layer));
    }

    [Fact]
    public void AnUnsetBackground_KeepsTheCellsOwn()
    {
        Draw((1, 1));
        _context.Colors.Background = CellColor.Unset;
        Draw((1, 1), (2, 1));

        Assert.Equal(_blue, CellAt(1, 1).Background);
        Assert.Equal(CellColor.Unset, CellAt(2, 1).Background);
    }

    [Fact]
    public void AClick_DrawsOneCell()
    {
        Draw((5, 2));

        Assert.Equal(["abcdefghij", "··········", "·····-····", "··········"], TestCells.Read(Layer));
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void PixelPerfect_IsOnAtFirst_AndGivesALeftOutCellBackWhatItHeld()
    {
        Assert.True(_context.Settings.For(LineBrushOptions.Group).Get(LineBrushOptions.PixelPerfect));

        Press(1, 0);
        Move(2, 0);
        Assert.NotEqual(TestCells.Glyph('c'), CellAt(2, 0));
        Move(2, 1);
        Release(2, 1);

        Assert.Equal('c', TestCells.Read(Layer)[0][2]);
        Assert.NotEqual('·', TestCells.Read(Layer)[1][2]);
    }

    [Fact]
    public void WithoutPixelPerfect_EveryCellStays()
    {
        _context.Settings.For(LineBrushOptions.Group).Set(LineBrushOptions.PixelPerfect, false);
        Draw((1, 1), (2, 1), (2, 2));

        Assert.NotEqual('·', TestCells.Read(Layer)[1][2]);
    }

    // Only the stroke's own cells count, so an earlier one next to it changes nothing.
    [Fact]
    public void EarlierStrokes_AreNeverChangedByPixelPerfect()
    {
        Style.Set(LineStyleOptions.Style, "singleCharacter");
        Draw((2, 1), (3, 1), (4, 1));
        Draw((4, 2), (4, 3));

        Assert.Equal(["abcdefghij", "··###·····", "····#·····", "····#·····"], TestCells.Read(Layer));
    }

    [Fact]
    public void IncludeJoins_JoinsTheLinesItCrosses()
    {
        TestCells.Paint(Layer, "··········", "··········", "----------", "··········");
        _context.Settings.For(LineStyleOptions.JoinsGroup).Set(LineStyleOptions.IncludeJoins, true);
        Draw((4, 0), (4, 1), (4, 2), (4, 3));

        Assert.Equal(["····|·····", "····|·····", "----+-----", "····|·····"], TestCells.Read(Layer));
    }

    [Fact]
    public void IncludeJoins_JoinsTheLineWhereItCrossesItself()
    {
        _context.Settings.For(LineStyleOptions.JoinsGroup).Set(LineStyleOptions.IncludeJoins, true);
        Draw((1, 2), (8, 2), (8, 0), (4, 0), (4, 3));

        Assert.Equal(new Rune('+'), CellAt(4, 2).Glyph);
    }

    [Fact]
    public void WithoutJoins_TheLineReplacesWhatItCrosses()
    {
        TestCells.Paint(Layer, "··········", "··········", "----------", "··········");
        Draw((4, 0), (4, 1), (4, 2), (4, 3));

        Assert.Equal("----|-----", TestCells.Read(Layer)[2]);
    }

    [Fact]
    public void Esc_TakesTheStrokeBack_AndIsOnlyUsedDuringOne()
    {
        Assert.False(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Press(1, 1);
        Move(5, 2);
        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));
        Move(8, 3);
        Release(8, 3);

        Assert.Equal(_untouched, TestCells.Read(Layer));
        Assert.Equal(0, History.UndoCount);
    }

    [Fact]
    public void AnUndoDuringTheStroke_EndsIt()
    {
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { Name = "Art" }));
        Press(1, 1);
        Move(4, 1);
        History.Undo();
        Move(8, 1);
        Release(8, 1);

        Assert.Equal(_untouched, TestCells.Read(Layer));
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(1, History.RedoCount);
    }

    [Fact]
    public void TheStroke_KeepsToTheSelectionAndTheCanvas()
    {
        TestTools.Select(_session, "··········", "···####···", "··········", "··········");
        Draw((-3, 1), (13, 1));

        Assert.Equal("···----···", TestCells.Read(Layer)[1]);
    }

    [Fact]
    public void ALockedLayer_IsntDrawnOn()
    {
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));
        Draw((1, 1), (6, 1));

        Assert.Equal(_untouched, TestCells.Read(Layer));
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void SingleCharacter_DrawsNothing_WhileTheDocumentCantHoldTheCharacter()
    {
        Style.Set(LineStyleOptions.Style, "singleCharacter");
        Character.Set(CharacterBrushOptions.Character, new Rune('█'));
        Draw((0, 3), (4, 3));

        Assert.Equal(0, History.UndoCount);
        Assert.Equal(CharacterBrushOptions.CharacterDoesNotFitWarningKey,
            LineBrushTool.Definition.WarningFor!(_context.Settings, _session.Document));
    }

    [Fact]
    public void SingleCharacter_MakesTheCharacterRecent_AndAChosenCharacterChoosesTheStyle()
    {
        LineBrushTool.Definition.CharacterChosen!(_context.Settings);
        Assert.Equal(LineStyle.SingleCharacter, LineStyleOptions.ReadStyle(Style));

        Character.Set(CharacterBrushOptions.Character, new Rune('*'));
        Draw((0, 3), (4, 3));

        Assert.Equal("*****·····", TestCells.Read(Layer)[3]);
        Assert.Equal(new Rune('*'), _context.Settings.RecentGlyphs.Glyphs[0]);
    }

    [Fact]
    public void AltClick_PicksTheColors_AndTheCharacterOnlyInSingleCharacter()
    {
        Layer.SetCell(new CellPoint(2, 2), TestCells.Glyph('x', _blue, _red));
        Press(2, 2, ToolModifiers.Alt);
        Release(2, 2);

        Assert.Equal((_blue, _red), (_context.Colors.Foreground, _context.Colors.Background));
        Assert.Equal(new Rune('#'), Character.Get(CharacterBrushOptions.Character));

        Style.Set(LineStyleOptions.Style, "singleCharacter");
        Press(2, 2, ToolModifiers.Alt);
        Release(2, 2);

        Assert.Equal(new Rune('x'), Character.Get(CharacterBrushOptions.Character));
        Assert.Equal(0, History.UndoCount);
    }

    [Fact]
    public void TheBrush_HasNoTip_AndSharesTheLinesStyleAndJoins()
    {
        Assert.Null(_tool.Overlay.Footprint);
        Assert.False(_tool.TextEntered("]"));
        Assert.Equal(
            [LineStyleOptions.Group, LineBrushOptions.Group, LineStyleOptions.JoinsGroup, CharacterBrushOptions.Group],
            LineBrushTool.Definition.OptionGroups);
    }

    private Cell CellAt(int x, int y) => Layer.GetCell(new CellPoint(x, y));

    private void Draw(params (int X, int Y)[] cells)
    {
        Press(cells[0].X, cells[0].Y);
        foreach (var (x, y) in cells.Skip(1))
            Move(x, y);

        Release(cells[^1].X, cells[^1].Y);
    }

    private void Press(int x, int y, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerPressed(Input(x, y, modifiers));

    private void Move(int x, int y) => _tool.PointerMoved(Input(x, y));

    private void Release(int x, int y) => _tool.PointerReleased(Input(x, y));

    private static ToolPointerInput Input(int x, int y, ToolModifiers modifiers = ToolModifiers.None) =>
        new(new CellPoint(x, y), 0.5, 0.5, modifiers);
}
