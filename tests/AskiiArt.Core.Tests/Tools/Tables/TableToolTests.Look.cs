// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Eraser;
using AskiiArt.Core.Tools.Lines;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.Shapes;
using AskiiArt.Core.Tools.Tables;

namespace AskiiArt.Core.Tests.Tools.Tables;

// How a table looks (ADR 0089): its styles, what fills its cells, its corners and what it joins. Tables here are 2 × 2,
// from (1, 1) to (9, 5), so their middle lines cross at (5, 3).
public sealed partial class TableToolTests
{
    private ToolOptionValues Fill => _context.Settings.For(ShapeOptions.FillGroup);

    private ToolOptionValues Character => _context.Settings.For(CharacterBrushOptions.Group);

    [Theory]
    [InlineData("box", "┌───┬───┐", "│···│···│", "├───┼───┤", "└───┴───┘")]
    [InlineData("heavyBox", "┏━━━┳━━━┓", "┃···┃···┃", "┣━━━╋━━━┫", "┗━━━┻━━━┛")]
    [InlineData("doubleBox", "╔═══╦═══╗", "║···║···║", "╠═══╬═══╣", "╚═══╩═══╝")]
    [InlineData("singleCharacter", "#########", "#···#···#", "#########", "#########")]
    public void EveryLine_JoinsTheOthers_InTheChosenStyle(string style, string top, string between, string middle,
        string bottom)
    {
        Options.Set(TableOptions.Style, style);
        Character.Set(CharacterBrushOptions.Character, new Rune('#'));

        PlaceTwoByTwo();

        Assert.Equal([top, between, middle, between, bottom], Drawn);
    }

    [Fact]
    public void DividersOfAnotherStyle_JoinTheBorder()
    {
        Options.Set(TableOptions.Style, "box");
        Options.Set(TableOptions.BoxDividers, "heavyBox");
        PlaceTwoByTwo();
        Assert.Equal(["┌───┰───┐", "│···┃···│", "┝━━━╋━━━┥", "│···┃···│", "└───┸───┘"], Drawn);

        Options.Set(TableOptions.BoxDividers, "doubleBox");
        Assert.Equal(["┌───╥───┐", "│···║···│", "╞═══╬═══╡", "│···║···│", "└───╨───┘"], Drawn);

        Options.Set(TableOptions.Style, "heavyBox");
        Options.Set(TableOptions.HeavyBoxDividers, "box");
        Assert.Equal(["┏━━━┯━━━┓", "┃···│···┃", "┠───┼───┨", "┃···│···┃", "┗━━━┷━━━┛"], Drawn);

        Options.Set(TableOptions.Style, "doubleBox");
        Options.Set(TableOptions.DoubleBoxDividers, "box");
        Assert.Equal(["╔═══╤═══╗", "║···│···║", "╟───┼───╢", "║···│···║", "╚═══╧═══╝"], Drawn);
    }

    // Unicode has no characters that join heavy lines with double ones, so those two can't be chosen together.
    [Fact]
    public void HeavyAndDouble_AreNeverOfferedTogether()
    {
        Assert.Equal(["standard", "box", "heavyBox", "doubleBox", "singleCharacter"], ValuesOf(TableOptions.Style));
        Assert.Equal(["sameAsBorder", "heavyBox", "doubleBox"], ValuesOf(TableOptions.BoxDividers));
        Assert.Equal(["sameAsBorder", "box"], ValuesOf(TableOptions.HeavyBoxDividers));
        Assert.Equal(["sameAsBorder", "box"], ValuesOf(TableOptions.DoubleBoxDividers));

        static IEnumerable<string> ValuesOf(ChoiceToolOption option) => option.Choices.Select(choice => choice.Value);
    }

    [Fact]
    public void TheLines_AreInTheCurrentColors()
    {
        PlaceTwoByTwo();

        Assert.Equal(TestCells.Glyph('+', _red, _blue), Layer.GetCell(new CellPoint(1, 1)));
        Assert.Equal(Cell.Empty, Layer.GetCell(new CellPoint(2, 2)));
    }

    [Fact]
    public void RoundedCorners_RoundOnlyTheTablesOwnCorners()
    {
        _context.Settings.For(ShapeOptions.RectangleGroup).Set(ShapeOptions.RoundedCorners, true);
        PlaceTwoByTwo();
        Assert.Equal([".---+---.", "|···|···|", "+---+---+", "|···|···|", "'---+---'"], Drawn);

        Options.Set(TableOptions.Style, "box");
        Assert.Equal(["╭───┬───╮", "│···│···│", "├───┼───┤", "│···│···│", "╰───┴───╯"], Drawn);

        Options.Set(TableOptions.Style, "heavyBox");
        Assert.Equal("┏━━━┳━━━┓", Drawn[0]);

        Options.Set(TableOptions.Style, "singleCharacter");
        Character.Set(CharacterBrushOptions.Character, new Rune('#'));
        Assert.Equal("·#######·", Drawn[0]);
    }

    [Fact]
    public void TheCharacterFill_FillsEveryCell_ButNotTheLines()
    {
        Fill.Set(ShapeOptions.Fill, "character");
        Character.Set(CharacterBrushOptions.Character, new Rune('#'));

        PlaceTwoByTwo();

        Assert.Equal(["+---+---+", "|###|###|", "+---+---+", "|###|###|", "+---+---+"], Drawn);
    }

    [Fact]
    public void TheBackgroundFill_ColorsTheCells_AndKeepsTheirCharacters()
    {
        Layer.SetCell(new CellPoint(3, 2), TestCells.Glyph('x'));
        Fill.Set(ShapeOptions.Fill, "background");

        PlaceTwoByTwo();

        Assert.Equal("|·x·|···|", Drawn[1]);
        Assert.Equal(_blue, Layer.GetCell(new CellPoint(3, 2)).Background);
        Assert.Equal(_blue, Layer.GetCell(new CellPoint(8, 4)).Background);
        Assert.Equal(Cell.Empty, Layer.GetCell(new CellPoint(10, 4)));
    }

    [Fact]
    public void WithIncludeJoins_TheLinesJoinThoseAlreadyThere()
    {
        Options.Set(TableOptions.Style, "box");
        PaintRow(2, "┃··");
        PaintRow(3, "────────────────");
        _context.Settings.For(LineStyleOptions.JoinsGroup).Set(LineStyleOptions.IncludeJoins, true);

        PlaceTwoByTwo();

        Assert.Equal("─┼───┼───┼──────", Rows[3]);

        _context.Settings.For(LineStyleOptions.JoinsGroup).Set(LineStyleOptions.IncludeJoins, false);
        Assert.Equal("─├───┼───┤──────", Rows[3]);
    }

    // The character fill covers what's inside, so the table's lines only join what's still there outside.
    [Fact]
    public void LinesUnderTheCharacterFill_AreNotJoined()
    {
        Options.Set(TableOptions.Style, "box");
        PaintRow(2, "────────────────");
        _context.Settings.For(LineStyleOptions.JoinsGroup).Set(LineStyleOptions.IncludeJoins, true);
        Fill.Set(ShapeOptions.Fill, "character");
        Character.Set(CharacterBrushOptions.Character, new Rune('#'));

        PlaceTwoByTwo();

        Assert.Equal("─┤###│###├──────", Rows[2]);
    }

    [Fact]
    public void ATable_IsKeptToTheCanvasAndTheSelection()
    {
        TestTools.Select(_session,
            "################", "################", "################", "····############", "····############",
            "················", "················", "················", "················");

        PlaceTwoByTwo();

        Assert.Equal(["+---+---+", "|···|···|", "···-+---+", "····|···|", "·········"], Drawn);

        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);
        Drag((10, 1), (22, 5));
        Assert.Equal("··········+-----", Rows[1]);
        Assert.Equal("··········|·····", Rows[2]);
    }

    [Fact]
    public void AnAsciiDocument_DrawsTheBoxStylesAsStandard_WithAWarning()
    {
        UseDocument(CharacterSet.Ascii);
        Options.Set(TableOptions.Style, "doubleBox");
        Options.Set(TableOptions.DoubleBoxDividers, "box");

        PlaceTwoByTwo();

        Assert.Equal(["+---+---+", "|···|···|", "+---+---+", "|···|···|", "+---+---+"], Drawn);
        Assert.Equal(LineStyleOptions.BoxNeedsUnicodeWarningKey, Warning());
    }

    [Fact]
    public void ACharacterTheDocumentCantHold_DrawsNothing_WithAWarning()
    {
        UseDocument(CharacterSet.Ascii);
        Options.Set(TableOptions.Style, "singleCharacter");
        Character.Set(CharacterBrushOptions.Character, new Rune('█'));

        PlaceTwoByTwo();

        Assert.False(_tool.IsEditing);
        Assert.Equal(0, History.UndoCount);
        Assert.Equal(CharacterBrushOptions.CharacterDoesNotFitWarningKey, Warning());
    }

    [Fact]
    public void AMonochromeDocument_HasNoBackgroundToFillWith_AndWarns()
    {
        UseDocument(CharacterSet.Unicode, ColorMode.Monochrome);
        Fill.Set(ShapeOptions.Fill, "background");

        PlaceTwoByTwo();

        Assert.Equal(Cell.Empty, Layer.GetCell(new CellPoint(2, 2)));
        Assert.Equal(EraserTool.NoBackgroundsWarningKey, Warning());
    }

    // The look can be changed until the table is finished. Only its lines are steps.
    [Fact]
    public void ChangingTheOptionsOrColors_RedrawsTheTable_WithoutAStepOfItsOwn()
    {
        PlaceTwoByTwo();

        Options.Set(TableOptions.Style, "box");
        _context.Colors.Foreground = _blue;

        Assert.Equal("┌───┬───┐", Drawn[0]);
        Assert.Equal(_blue, Layer.GetCell(new CellPoint(1, 1)).Foreground);
        Assert.Equal(1, History.UndoCount);

        _tool.Undo();
        Assert.False(_tool.TakesUndo);
    }

    [Fact]
    public void TheOptionsShown_AreOnlyThoseThatCount()
    {
        Assert.Equal(
            [TableOptions.Style, TableOptions.Columns, TableOptions.Rows, LineStyleOptions.IncludeJoins,
                ShapeOptions.Fill, ShapeOptions.RoundedCorners],
            ShownOptions());

        Options.Set(TableOptions.Style, "heavyBox");
        Assert.Equal(
            [TableOptions.Style, TableOptions.HeavyBoxDividers, TableOptions.Columns, TableOptions.Rows,
                LineStyleOptions.IncludeJoins, ShapeOptions.Fill],
            ShownOptions());

        Options.Set(TableOptions.Style, "singleCharacter");
        Assert.Equal(
            [TableOptions.Style, TableOptions.Columns, TableOptions.Rows, ShapeOptions.Fill,
                ShapeOptions.RoundedCorners, CharacterBrushOptions.Character],
            ShownOptions());

        PlaceTwoByTwo();
        Assert.Equal([TableOptions.EditedColumns, TableOptions.EditedRows], ShownOptions()[1..3]);
    }

    [Fact]
    public void AnAsciiDocument_ShowsNoDividersOption()
    {
        Options.Set(TableOptions.Style, "box");
        Assert.Contains(TableOptions.BoxDividers, ShownOptions());

        History.Execute(new SetCharacterSetCommand(CharacterSet.Ascii));

        Assert.DoesNotContain(TableOptions.BoxDividers, ShownOptions());
    }

    [Fact]
    public void ChoosingACharacter_MakesTheTablesStyleSingleCharacter_OnlyWhenNothingUsesIt()
    {
        TableTool.Definition.CharacterChosen!(_context.Settings);
        Assert.Equal("singleCharacter", Options.Get(TableOptions.Style));

        Options.Set(TableOptions.Style, "box");
        Fill.Set(ShapeOptions.Fill, "character");
        TableTool.Definition.CharacterChosen!(_context.Settings);
        Assert.Equal("box", Options.Get(TableOptions.Style));
    }

    [Fact]
    public void TheCharacterUsed_GoesToRecent_OnceTheTableIsFinished()
    {
        Options.Set(TableOptions.Style, "singleCharacter");
        Character.Set(CharacterBrushOptions.Character, new Rune('#'));
        PlaceTwoByTwo();
        Assert.DoesNotContain(new Rune('#'), _context.Settings.RecentGlyphs.Glyphs);

        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);

        Assert.Equal(new Rune('#'), _context.Settings.RecentGlyphs.Glyphs[0]);
    }

    // The table's rows as drawn, from (1, 1) to (9, 5).
    private string[] Drawn => [.. Rows[1..6].Select(row => row[1..10])];

    private void PlaceTwoByTwo()
    {
        Options.Set(TableOptions.Columns, 2);
        Options.Set(TableOptions.Rows, 2);
        Drag((1, 1), (9, 5));
    }

    private void PaintRow(int y, string row)
    {
        for (var x = 0; x < row.Length; x++)
            Layer.SetCell(new CellPoint(x, y), row[x] == TestCells.EmptyMarker ? Cell.Empty : TestCells.Glyph(row[x]));
    }

    private ToolOption[] ShownOptions() => [.. _tool.ShownOptions.Select(shown => shown.Option)];

    private string? Warning() => TableTool.Definition.WarningFor!(_context.Settings, _session.Document);
}
