// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Picking;

namespace AskiiArt.Core.Tests.Tools.Picking;

public sealed class EyedropperToolTests
{
    private static readonly CellColor _red = TestCells.Ansi(AnsiColor.Red);
    private static readonly CellColor _blue = TestCells.Ansi(AnsiColor.Blue);
    private static readonly CellColor _green = TestCells.Ansi(AnsiColor.Green);
    private static readonly CellColor _cyan = TestCells.Ansi(AnsiColor.Cyan);

    private readonly EditingSession _session = new(TestCells.CreateDocument(4, 1, ColorMode.Ansi));
    private readonly ToolContext _context;
    private readonly EyedropperTool _tool;

    public EyedropperToolTests()
    {
        _context = TestTools.Context(_session);
        _context.Colors.Set(_red, _blue);
        _tool = new EyedropperTool(_context);
        _session.ActiveLayer.SetCell(new CellPoint(0, 0), TestCells.Glyph('x', _green, _cyan));
        _session.ActiveLayer.SetCell(new CellPoint(1, 0), TestCells.Glyph('y', _cyan, _green));
        _session.ActiveLayer.SetCell(new CellPoint(2, 0), Cell.FromBackground(_green));
    }

    private (char Character, CellColor Foreground, CellColor Background) Chosen =>
        ((char)_context.Settings.For(CharacterBrushOptions.Group).Get(CharacterBrushOptions.Character).Value,
            _context.Colors.Foreground, _context.Colors.Background);

    [Fact]
    public void AClick_PicksOnlyTheCharacter()
    {
        Click(0, ToolModifiers.None);

        Assert.Equal(('x', _red, _blue), Chosen);
    }

    [Fact]
    public void ShiftClick_PicksOnlyTheTextColor()
    {
        Click(0, ToolModifiers.Shift);

        Assert.Equal(('#', _green, _blue), Chosen);
    }

    [Fact]
    public void CtrlClick_PicksOnlyTheBackgroundColor()
    {
        Click(0, ToolModifiers.Command);

        Assert.Equal(('#', _red, _cyan), Chosen);
    }

    [Fact]
    public void CtrlShiftClick_PicksBothColors()
    {
        Click(0, ToolModifiers.Command | ToolModifiers.Shift);

        Assert.Equal(('#', _green, _cyan), Chosen);
    }

    [Fact]
    public void AltClick_PicksEverything()
    {
        Click(0, ToolModifiers.Alt);

        Assert.Equal(('x', _green, _cyan), Chosen);
    }

    [Fact]
    public void Picking_ChangesNothingInTheDocument_NorTheRecentCharacters()
    {
        Click(0, ToolModifiers.Alt);

        Assert.False(_session.History.CanUndo);
        Assert.Empty(_context.Settings.RecentGlyphs.Glyphs);
    }

    [Theory]
    [InlineData(ToolModifiers.None)]
    [InlineData(ToolModifiers.Alt)]
    public void ACellWithNoCharacter_GivesNothing_WhenTheCharacterIsPicked(ToolModifiers modifiers)
    {
        Click(2, modifiers);
        Click(3, modifiers);

        Assert.Equal(('#', _red, _blue), Chosen);
    }

    [Fact]
    public void ACellWithoutAColor_GivesNone()
    {
        Click(2, ToolModifiers.Shift);
        Click(3, ToolModifiers.Command);

        Assert.Equal(('#', default, default), Chosen);
    }

    [Fact]
    public void ADrag_PicksFromEachCellItReaches_WhatItStartedWith_UntilLetGo()
    {
        _tool.PointerPressed(Input(0, ToolModifiers.Shift));
        _tool.PointerMoved(Input(1, ToolModifiers.None));
        Assert.Equal(('#', _cyan, _blue), Chosen);

        _tool.PointerReleased(Input(1, ToolModifiers.None));
        _tool.PointerMoved(Input(0, ToolModifiers.None));
        Assert.Equal(('#', _cyan, _blue), Chosen);
    }

    [Fact]
    public void ItPicksWhatTheCanvasShows_FromEveryVisibleLayer()
    {
        _session.SetActiveLayer(TestCells.AddLayer(_session.Document).Id);

        Click(0, ToolModifiers.Alt);

        Assert.Equal(('x', _green, _cyan), Chosen);
    }

    [Fact]
    public void InAMonochromeDocument_ItPicksOnlyTheCharacter()
    {
        var session = new EditingSession(TestCells.CreateDocument(1, 1));
        TestCells.Paint(session.ActiveLayer, "q");
        var tool = new EyedropperTool(_context with { Session = session });

        tool.PointerPressed(Input(0, ToolModifiers.Shift));
        tool.PointerReleased(Input(0, ToolModifiers.Shift));
        Assert.Equal(('#', _red, _blue), Chosen);

        tool.PointerPressed(Input(0, ToolModifiers.Alt));
        Assert.Equal(('q', _red, _blue), Chosen);
    }

    [Fact]
    public void Escape_WhilePicking_GivesBackWhatWasChosen_AndOtherwiseIsntTheTools()
    {
        _tool.PointerPressed(Input(0, ToolModifiers.Alt));
        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));
        _tool.PointerMoved(Input(1, ToolModifiers.Alt));

        Assert.Equal(('#', _red, _blue), Chosen);
        Assert.False(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));
    }

    [Fact]
    public void ItsOptions_ShowTheSharedCharacter()
    {
        Assert.Equal([CharacterBrushOptions.Group], EyedropperTool.Definition.OptionGroups);
    }

    private static ToolPointerInput Input(int x, ToolModifiers modifiers) =>
        new(new CellPoint(x, 0), 0.5, 0.5, modifiers);

    private void Click(int x, ToolModifiers modifiers)
    {
        _tool.PointerPressed(Input(x, modifiers));
        _tool.PointerReleased(Input(x, modifiers));
    }
}
