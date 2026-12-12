// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Filling;
using AskiiArt.Core.Tools.Matching;
using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tests.Tools.Filling;

public sealed class FillToolTests
{
    // A cell 10 logical pixels wide, so moving one cell sideways moves the tolerance by 5.
    private const double CellWidth = 10;

    private static readonly CellColor _red = TestCells.Ansi(AnsiColor.Red);
    private static readonly CellColor _blue = TestCells.Ansi(AnsiColor.Blue);
    private static readonly CellColor _green = TestCells.Ansi(AnsiColor.Green);

    private readonly EditingSession _session = new(TestCells.CreateDocument(5, 3, ColorMode.Ansi));
    private readonly ToolContext _context;
    private readonly FillTool _tool;

    public FillToolTests()
    {
        _context = TestTools.Context(_session, densities: TestTools.RampSteps);
        _context.Colors.Foreground = _red;
        _context.Colors.Background = _blue;
        _tool = new FillTool(_context);
    }

    private ToolOptionValues Options => _context.Settings.For(FillOptions.Group);

    private ToolOptionValues Character => _context.Settings.For(CharacterBrushOptions.Group);

    private Layer Layer => _session.ActiveLayer;

    private CommandHistory History => _session.History;

    [Fact]
    public void AClick_FillsTheJoinedMatchingCells_WithTheCharacterInTheFgColor_AsOneUndoStep()
    {
        TestCells.Paint(Layer, "··b··", "··b··", "bbb··");

        Click(0, 0);

        Assert.Equal(["##b··", "##b··", "bbb··"], TestCells.Read(Layer));
        Assert.Equal(TestCells.Glyph('#', _red, default), CellAt(0, 0));
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(UndoStepNames.Fill, History.GetStepNameKey(0));

        History.Undo();

        Assert.Equal(["··b··", "··b··", "bbb··"], TestCells.Read(Layer));
    }

    [Fact]
    public void Global_FillsEveryMatchingCell()
    {
        TestCells.Paint(Layer, "a·a·a", "·····", "a····");
        Options.Set(CellMatchOptions.Area, "global");

        Click(0, 0);

        Assert.Equal(["#·#·#", "·····", "#····"], TestCells.Read(Layer));
    }

    [Fact]
    public void SameCell_TheDefault_FillsOnlyCellsWithTheSameCharacterAndColors()
    {
        Set(0, 0, 'a', _green);
        Set(1, 0, 'a', _green);
        Set(2, 0, 'a', _blue);
        Set(3, 0, 'a', _green, _blue);
        Set(0, 1, 'b', _green);

        Click(0, 0);

        Assert.Equal(["##aa·", "b····", "·····"], TestCells.Read(Layer));
    }

    [Fact]
    public void WhateverIsOff_StaysAsItWas()
    {
        Set(0, 0, 'a', _green, _blue);
        Options.Set(FillOptions.Foreground, false);

        Click(0, 0);

        Assert.Equal(TestCells.Glyph('#', _green, _blue), CellAt(0, 0));
    }

    [Fact]
    public void FgColorAlone_ColorsTheText_AndLeavesCellsWithNoCharacterAlone()
    {
        Set(0, 0, 'a', _green, _blue);
        Layer.SetCell(new CellPoint(1, 0), Cell.FromBackground(_blue));
        Options.Set(FillOptions.Character, false);
        Options.Set(CellMatchOptions.Area, "global");
        Options.Set(FillOptions.Match, "background-color");

        Click(0, 0);

        Assert.Equal(TestCells.Glyph('a', _red, _blue), CellAt(0, 0));
        Assert.Equal(Cell.FromBackground(_blue), CellAt(1, 0));
    }

    [Fact]
    public void BgColorAlone_GivesEveryMatchingCellTheBackground_EmptyOnesToo()
    {
        Set(0, 0, 'a', _green);
        Options.Set(FillOptions.Character, false);
        Options.Set(FillOptions.Foreground, false);
        Options.Set(FillOptions.Background, true);

        Click(1, 0);
        Click(0, 0);

        Assert.Equal(TestCells.Glyph('a', _green, _blue), CellAt(0, 0));
        Assert.Equal(Cell.FromBackground(_blue), CellAt(4, 2));
    }

    [Fact]
    public void ABgColorOfNone_TakesTheBackgroundsAway()
    {
        Set(0, 0, 'a', _green, _blue);
        Options.Set(FillOptions.Character, false);
        Options.Set(FillOptions.Background, true);
        _context.Colors.Background = default;

        Click(0, 0);

        Assert.Equal(TestCells.Glyph('a', _red, default), CellAt(0, 0));
    }

    [Fact]
    public void InAMonochromeDocument_ColorsDontCount()
    {
        var session = new EditingSession(TestCells.CreateDocument(2, 1));
        var context = TestTools.Context(session);
        context.Colors.Foreground = _red;
        context.Settings.For(FillOptions.Group).Set(FillOptions.Background, true);
        var tool = new FillTool(context);

        tool.PointerPressed(Input(0, 0));

        Assert.Equal(TestCells.Glyph('#'), session.ActiveLayer.GetCell(new CellPoint(0, 0)));
    }

    [Fact]
    public void TheFill_StaysInsideTheSelection_AndDoesntSpreadThroughCellsOutsideIt()
    {
        TestTools.Select(_session, "##·##", "##·##", "·····");
        var stepsBefore = History.UndoCount;

        Click(0, 0);

        Assert.Equal(["##···", "##···", "·····"], TestCells.Read(Layer));
        Assert.Equal(stepsBefore + 1, History.UndoCount);
    }

    [Fact]
    public void AClickOutsideTheSelectionOrTheCanvas_FillsNothing()
    {
        TestTools.Select(_session, "##···", "·····", "·····");
        Options.Set(CellMatchOptions.Area, "global");
        var stepsBefore = History.UndoCount;

        Click(4, 2);
        Click(9, 0);

        Assert.Equal(stepsBefore, History.UndoCount);
        Assert.Empty(_context.Settings.RecentGlyphs.Glyphs);
    }

    [Fact]
    public void VisibleLayers_ComparesWhatTheCanvasShows_ButFillsTheActiveLayer()
    {
        TestCells.Paint(Layer, "aa···", "·····", "·····");
        _session.SetActiveLayer(TestCells.AddLayer(_session.Document).Id);
        Options.Set(CellMatchOptions.Sample, "visible-layers");

        Click(0, 0);

        Assert.Equal(["##···", "·····", "·····"], TestCells.Read(Layer));
        Assert.Equal(["aa···", "·····", "·····"], TestCells.Read(_session.Document.ActiveFrame.Layers[0]));
    }

    [Fact]
    public void ThePress_ShowsTheFill_BeforeLettingGo()
    {
        Press(0, 0);

        Assert.Equal("#####", TestCells.Read(Layer)[0]);
    }

    [Fact]
    public void DraggingSideways_ChangesTheTolerance_AndTheFillFollows_AsOneUndoStep()
    {
        // In the test font, '*' is 0.6, 'A' 0.62, '#' 0.7 and '@' 0.9.
        TestCells.Paint(Layer, "*A%@·", "·····", "·····");
        Options.Set(FillOptions.Match, "lightness");
        Options.Set(CellMatchOptions.Tolerance, 5);

        Press(0, 0);
        Assert.Equal("##%@·", TestCells.Read(Layer)[0]);

        Move(4, 0);
        Assert.Equal(25, Options.Get(CellMatchOptions.Tolerance));
        Assert.Equal("###@·", TestCells.Read(Layer)[0]);

        Move(-1, 0);
        Assert.Equal(0, Options.Get(CellMatchOptions.Tolerance));
        Assert.Equal("#A%@·", TestCells.Read(Layer)[0]);

        Release(2, 0);
        Assert.Equal(15, Options.Get(CellMatchOptions.Tolerance));
        Assert.Equal("##%@·", TestCells.Read(Layer)[0]);
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void DraggingSideways_DoesNothing_WhereTheToleranceDoesntCount()
    {
        Press(0, 0);
        Move(4, 0);
        Release(4, 0);

        Assert.Equal(10, Options.Get(CellMatchOptions.Tolerance));
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void Escape_TakesTheFillBack_AndPutsTheToleranceBack()
    {
        TestCells.Paint(Layer, "*A%@·", "·····", "·····");
        Options.Set(FillOptions.Match, "lightness");

        Press(0, 0);
        Move(4, 0);
        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));
        Move(1, 0);
        Release(1, 0);

        Assert.Equal("*A%@·", TestCells.Read(Layer)[0]);
        Assert.Equal(10, Options.Get(CellMatchOptions.Tolerance));
        Assert.False(History.CanUndo);
        Assert.False(History.CanRedo);
    }

    [Fact]
    public void Escape_WithoutAFill_IsntTheTools()
    {
        Click(0, 0);

        Assert.False(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));
    }

    [Fact]
    public void AnUndoDuringTheDrag_EndsIt_WhereItIs()
    {
        TestCells.Paint(Layer, "*A%@·", "·····", "·····");
        Options.Set(FillOptions.Match, "lightness");

        Press(0, 0);
        History.Undo();
        Move(4, 0);
        Release(4, 0);

        Assert.Equal("*A%@·", TestCells.Read(Layer)[0]);
        Assert.False(History.CanUndo);
        Assert.True(History.CanRedo);
    }

    [Fact]
    public void AFillThatChangesNothing_MakesNoStep()
    {
        Click(0, 0);
        Click(0, 0);

        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void ALockedLayer_IsntFilled()
    {
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));
        var stepsBefore = History.UndoCount;

        Click(0, 0);

        Assert.Equal(stepsBefore, History.UndoCount);
        Assert.Empty(_context.Settings.RecentGlyphs.Glyphs);
    }

    [Fact]
    public void AFill_MakesItsCharacterTheNewestRecentOne_UnlessItPutsNone()
    {
        Options.Set(FillOptions.Character, false);
        Click(0, 0);
        Assert.Empty(_context.Settings.RecentGlyphs.Glyphs);

        Options.Set(FillOptions.Character, true);
        Click(0, 0);
        Assert.Equal([new Rune('#')], _context.Settings.RecentGlyphs.Glyphs);
    }

    [Fact]
    public void WithACharacterTheDocumentCantHold_ItWarns_AndFillsNothing()
    {
        Character.Set(CharacterBrushOptions.Character, new Rune('█'));
        History.Execute(new SetCharacterSetCommand(CharacterSet.Ascii));
        var stepsBefore = History.UndoCount;

        Click(0, 0);

        Assert.Equal(stepsBefore, History.UndoCount);
        Assert.Equal(CharacterBrushOptions.CharacterDoesNotFitWarningKey, Warning());

        // With the character off, whether it fits doesn't matter.
        Options.Set(FillOptions.Character, false);
        Assert.Null(Warning());
    }

    [Fact]
    public void WithNothingTurnedOn_ItWarns_AndFillsNothing()
    {
        Options.Set(FillOptions.Character, false);
        Options.Set(FillOptions.Foreground, false);
        Set(0, 0, 'a', _green);

        Click(0, 0);

        Assert.False(History.CanUndo);
        Assert.Equal(FillOptions.NothingToFillWithWarningKey, Warning());
        Assert.Equal(FillOptions.NeedsCharacterWarningKey,
            FillOptions.WarningFor(_context.Settings, TestCells.CreateDocument(1, 1)));
    }

    [Fact]
    public void AltClick_PicksTheCharacterAndBothColors_AndFillsNothing()
    {
        Set(1, 1, 'x', _green, _red);

        _tool.PointerPressed(Input(1, 1, ToolModifiers.Alt));
        Release(1, 1);

        Assert.Equal(new Rune('x'), Character.Get(CharacterBrushOptions.Character));
        Assert.Equal((_green, _red), (_context.Colors.Foreground, _context.Colors.Background));
        Assert.False(History.CanUndo);
    }

    [Fact]
    public void TheOptionsShown_AreThoseThatCount()
    {
        var changes = 0;
        _tool.ShownOptionsChanged += (_, _) => changes++;

        Assert.Equal(
            [
                FillOptions.Character, FillOptions.Foreground, FillOptions.Background,
                CharacterBrushOptions.Character, CellMatchOptions.Area, CellMatchOptions.Sample, FillOptions.Match
            ],
            Shown());

        Options.Set(FillOptions.Match, "text-color");
        Options.Set(FillOptions.Character, false);

        Assert.Equal(
            [
                FillOptions.Character, FillOptions.Foreground, FillOptions.Background, CellMatchOptions.Area,
                CellMatchOptions.Sample, FillOptions.Match, CellMatchOptions.Tolerance
            ],
            Shown());
        Assert.Equal(2, changes);

        History.Execute(new SetColorModeCommand(ColorMode.Monochrome));

        Assert.Equal(
            [
                FillOptions.Character, CellMatchOptions.Area, CellMatchOptions.Sample, FillOptions.Match,
                CellMatchOptions.Tolerance
            ],
            Shown());
    }

    [Fact]
    public void ChoosingACharacter_TurnsTheCharacterOn()
    {
        Options.Set(FillOptions.Character, false);

        FillTool.Definition.CharacterChosen!(_context.Settings);

        Assert.True(Options.Get(FillOptions.Character));
    }

    [Fact]
    public void Deactivating_KeepsTheFill_AndStopsFollowingTheOptions()
    {
        var changes = 0;
        _tool.ShownOptionsChanged += (_, _) => changes++;

        Press(0, 0);
        _tool.Deactivate();
        Options.Set(FillOptions.Character, false);

        Assert.Equal("#####", TestCells.Read(Layer)[0]);
        Assert.Equal(0, changes);
    }

    private static ToolPointerInput Input(int x, int y, ToolModifiers modifiers = ToolModifiers.None) =>
        new(new CellPoint(x, y), 0.5, 0.5, modifiers, CellWidthOnScreen: CellWidth);

    private IEnumerable<ToolOption> Shown() => _tool.ShownOptions.Select(shown => shown.Option);

    private string? Warning() => FillOptions.WarningFor(_context.Settings, _session.Document);

    private Cell CellAt(int x, int y) => Layer.GetCell(new CellPoint(x, y));

    private void Set(int x, int y, char character, CellColor foreground, CellColor background = default) =>
        Layer.SetCell(new CellPoint(x, y), TestCells.Glyph(character, foreground, background));

    private void Press(int x, int y) => _tool.PointerPressed(Input(x, y));

    private void Move(int x, int y) => _tool.PointerMoved(Input(x, y));

    private void Release(int x, int y) => _tool.PointerReleased(Input(x, y));

    private void Click(int x, int y)
    {
        Press(x, y);
        Release(x, y);
    }
}
