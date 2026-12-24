// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.Tables;

namespace AskiiArt.Core.Tests.Tools.Tables;

// The Table tool (ADR 0089): a drag places a table, and its lines are dragged, added and removed until Enter, the table
// showing in the document all along. Cells here are half as wide as they're tall, as in most fonts. Most tables go from
// (1, 1) to (13, 7), so their upright lines are in columns 1, 5, 9 and 13, and their flat ones in rows 1, 3, 5 and 7.
// The other part of this class is about how tables look.
public sealed partial class TableToolTests
{
    private const double HalfAsWide = 0.5;
    private const string Nothing = "················";

    private static readonly ToolMarkerReach _reach = new(0.4, 0.4);
    private static readonly CellColor _red = TestCells.Ansi(AnsiColor.Red);
    private static readonly CellColor _blue = TestCells.Ansi(AnsiColor.Blue);

    private static readonly string[] _threeByThree =
    [
        Nothing,
        "·+---+---+---+··",
        "·|···|···|···|··",
        "·+---+---+---+··",
        "·|···|···|···|··",
        "·+---+---+---+··",
        "·|···|···|···|··",
        "·+---+---+---+··",
        Nothing
    ];

    private EditingSession _session;
    private ToolContext _context;
    private TableTool _tool;

    public TableToolTests() => UseDocument(CharacterSet.Unicode);

    private Layer Layer => _session.Document.ActiveFrame.Layers[0];

    private CommandHistory History => _session.History;

    private ToolOptionValues Options => _context.Settings.For(TableOptions.Group);

    private string[] Rows => TestCells.Read(Layer);

    private IReadOnlyList<ToolMarker> Markers => _tool.Overlay.Markers ?? [];

    // Placing

    [Fact]
    public void ADrag_PlacesATable_OfThreeByThree_AndEnterMakesItOneStep()
    {
        PlaceTable();

        Assert.Equal(_threeByThree, Rows);
        Assert.True(_tool.IsEditing);
        Assert.True(_tool.TakesUndo);

        Assert.True(_tool.KeyPressed(ToolKey.Enter, ToolModifiers.None));

        Assert.False(_tool.IsEditing);
        Assert.False(_tool.TakesUndo);
        Assert.Equal(ToolOverlay.None, _tool.Overlay);
        Assert.Equal(_threeByThree, Rows);
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(UndoStepNames.Table, History.GetStepNameKey(0));

        History.Undo();
        Assert.All(Rows, row => Assert.Equal(Nothing, row));
    }

    [Fact]
    public void ADragUpAndLeft_PlacesTheSameTable()
    {
        Drag((13, 7), (1, 1));

        Assert.Equal(_threeByThree, Rows);
    }

    [Fact]
    public void TheTable_ShowsAsItsDragged_EachBoxReplacingTheLast()
    {
        Press(1, 1);
        Move(15, 8);
        Move(13, 7);

        Assert.Equal(_threeByThree, Rows);
        Assert.True(_tool.IsEditing);
        Assert.False(_tool.TakesUndo);
        Assert.Empty(Markers);
    }

    [Fact]
    public void AClick_OrABoxTooSmallForACell_PlacesNothing()
    {
        Click(4, 4);
        Drag((4, 4), (5, 8));
        Drag((4, 4), (12, 5));

        Assert.All(Rows, row => Assert.Equal(Nothing, row));
        Assert.False(_tool.IsEditing);
        Assert.False(_tool.TakesUndo);
        Assert.Equal(0, History.UndoCount);
    }

    [Fact]
    public void ColumnsAndRows_SayHowManyATableStartsWith_AsFarAsTheyFit()
    {
        Options.Set(TableOptions.Columns, 6);
        Options.Set(TableOptions.Rows, 1);
        Drag((1, 1), (13, 3));
        Assert.Equal([Nothing, "·+-+-+-+-+-+-+··", "·|·|·|·|·|·|·|··", "·+-+-+-+-+-+-+··"], Rows[..4]);

        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);
        Drag((1, 1), (5, 3));
        Assert.Equal([Nothing, "·+-+-+··········", "·|·|·|··········", "·+-+-+··········"], Rows[..4]);
        Assert.Equal(6, Options.Get(TableOptions.Columns));
    }

    [Fact]
    public void ShiftAndAlt_ShapeTheBox_AsTheyDoARectangles_AtOnce()
    {
        Options.Set(TableOptions.Columns, 1);
        Options.Set(TableOptions.Rows, 1);

        Press(4, 4);
        Move(8, 5);
        _tool.ModifiersChanged(ToolModifiers.Shift);
        Assert.Equal("····+---+·······", Rows[4]);
        Assert.Equal("····+---+·······", Rows[6]);

        _tool.ModifiersChanged(ToolModifiers.Shift | ToolModifiers.Alt);
        Assert.Equal("+-------+·······", Rows[2]);
        Assert.Equal("+-------+·······", Rows[6]);
    }

    [Fact]
    public void NothingStarts_OnALockedLayer()
    {
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));

        PlaceTable();

        Assert.False(_tool.IsEditing);
        Assert.All(Rows, row => Assert.Equal(Nothing, row));
    }

    [Fact]
    public void EscWhilePlacing_DropsTheTable_WithNothingToBringBack()
    {
        Press(1, 1);
        Move(13, 7);

        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Assert.All(Rows, row => Assert.Equal(Nothing, row));
        Assert.False(_tool.TakesUndo);
        Assert.Equal(0, History.UndoCount);

        // The rest of that drag places nothing.
        Move(12, 7);
        Release(12, 7);
        Assert.False(_tool.IsEditing);
        Assert.Equal(0, History.UndoCount);
    }

    // Dragging lines

    [Fact]
    public void ADraggedDivider_MovesWithThePointer_AsOneStep()
    {
        PlaceTable();

        Press(5, 2);
        Move(6, 2);
        Move(7, 6);
        Assert.Equal("·+-----+-+---+··", Rows[1]);
        Release(7, 6);

        Assert.Equal("·|·····|·|···|··", Rows[2]);
        Assert.Equal(1, History.UndoCount);

        _tool.Undo();
        Assert.Equal(_threeByThree, Rows);
        _tool.Redo();
        Assert.Equal("·+-----+-+---+··", Rows[1]);
    }

    [Fact]
    public void ADivider_StopsACellBeforeTheNextLine()
    {
        PlaceTable();

        Drag((5, 2), (15, 2));
        Assert.Equal("·+-----+-+---+··", Rows[1]);

        Drag((7, 2), (0, 2));
        Assert.Equal("·+-+-----+---+··", Rows[1]);
    }

    [Fact]
    public void ADraggedEdge_ResizesTheTable_AndItsDividersFollow()
    {
        PlaceTable();

        Drag((13, 2), (7, 2));
        Assert.Equal("·+-+-+-+········", Rows[1]);

        Drag((7, 2), (15, 4));
        Assert.Equal("·+----+---+----+", Rows[1]);

        Drag((3, 1), (3, 0));
        Assert.Equal("·+----+---+----+", Rows[0]);
        Assert.Equal("·+----+---+----+", Rows[7]);
    }

    [Fact]
    public void ADraggedCorner_ResizesBothWays_AndShiftMakesItLookSquare()
    {
        Options.Set(TableOptions.Columns, 1);
        Options.Set(TableOptions.Rows, 1);
        PlaceTable();

        Drag((13, 7), (5, 3));
        Assert.Equal([Nothing, "·+---+··········", "·|···|··········", "·+---+··········", Nothing], Rows[..5]);

        Press(5, 3);
        Move(11, 4);
        _tool.ModifiersChanged(ToolModifiers.Shift);
        Release(11, 4, ToolModifiers.Shift);
        Assert.Equal("·+---------+····", Rows[1]);
        Assert.Equal("·+---------+····", Rows[6]);
    }

    [Fact]
    public void AClickOnALine_WithoutCommand_ChangesNothing()
    {
        PlaceTable();

        Click(3, 1);
        Click(1, 2);
        Click(1, 1);
        Click(5, 2);

        Assert.Equal(_threeByThree, Rows);
        _tool.Undo();
        Assert.False(_tool.TakesUndo);
    }

    // Moving the whole table (ADR 0090)

    [Fact]
    public void ADragFromACell_MovesTheWholeTable_AsOneStep()
    {
        PlaceTable();

        Press(3, 2);
        Move(4, 3);
        Move(5, 3);
        Assert.Equal(Nothing, Rows[1]);
        Assert.Equal("···+---+---+---+", Rows[2]);
        Assert.Equal("···|···|···|···|", Rows[3]);
        Release(5, 3);

        Assert.Equal("···+---+---+---+", Rows[8]);
        Assert.Equal(1, History.UndoCount);

        _tool.Undo();
        Assert.Equal(_threeByThree, Rows);
        Assert.True(_tool.TakesUndo);
    }

    [Fact]
    public void AMovedTable_KeepsWhatGoesPastTheCanvas()
    {
        PlaceTable();

        Drag((3, 2), (-1, 2));
        Assert.Equal("-+---+---+······", Rows[1]);

        Drag((3, 2), (7, 2));
        Assert.Equal(_threeByThree, Rows);
    }

    [Fact]
    public void Shift_KeepsAMovedTableToOneDirection_AtOnce()
    {
        PlaceTable();

        Press(3, 2);
        Move(5, 3);
        _tool.ModifiersChanged(ToolModifiers.Shift);
        Release(5, 3, ToolModifiers.Shift);

        Assert.Equal("···+---+---+---+", Rows[1]);
        Assert.Equal("···+---+---+---+", Rows[7]);
    }

    [Fact]
    public void AClickInACell_OrADragBackToIt_MovesNothing()
    {
        PlaceTable();

        Click(3, 2);
        Press(3, 2);
        Move(5, 2);
        Release(3, 2);

        Assert.Equal(_threeByThree, Rows);
        _tool.Undo();
        Assert.False(_tool.TakesUndo);
    }

    [Fact]
    public void ADragFromBesideTheTable_MovesItToo()
    {
        PlaceTable();

        Drag((15, 8), (14, 7));

        Assert.True(_tool.IsEditing);
        Assert.Equal("+---+---+---+···", Rows[0]);
        _tool.Undo();
        Assert.Equal(_threeByThree, Rows);
    }

    // It finishes when it's let go, since the press could be the start of a drag.
    [Fact]
    public void AClickBesideTheTable_FinishesIt_AsEnterDoes()
    {
        PlaceTable();

        Press(15, 8);
        Assert.True(_tool.IsEditing);
        Release(15, 8);

        Assert.False(_tool.IsEditing);
        Assert.False(_tool.TakesUndo);
        Assert.Equal(_threeByThree, Rows);
        Assert.Equal(1, _session.History.UndoCount);
    }

    [Fact]
    public void ADragFromBesideTheTable_BackToWhereItBegan_NeitherMovesNorFinishesIt()
    {
        PlaceTable();

        Press(15, 8);
        Move(12, 8);
        Release(15, 8);

        Assert.True(_tool.IsEditing);
        Assert.Equal(_threeByThree, Rows);
    }

    // Ctrl or Cmd is for dividers, so missing the edge with it can't end the table.
    [Fact]
    public void ACommandClickBesideTheTable_DoesNothing()
    {
        PlaceTable();

        CommandClick(15, 8);

        Assert.True(_tool.IsEditing);
        Assert.Equal(_threeByThree, Rows);
    }

    [Fact]
    public void TheCursor_SaysWhatADragWouldDo()
    {
        Assert.Equal(ToolCursor.Normal, CursorAt(3, 2));
        PlaceTable();

        Assert.Equal(ToolCursor.Move, CursorAt(3, 2));
        Assert.Equal(ToolCursor.Move, CursorAt(15, 8));
        Assert.Equal(ToolCursor.ColumnDivider, CursorAt(5, 2));
        Assert.Equal(ToolCursor.RowDivider, CursorAt(3, 3));
        Assert.Equal(ToolCursor.SideEdge, CursorAt(1, 2));
        Assert.Equal(ToolCursor.SideEdge, CursorAt(13, 2));
        Assert.Equal(ToolCursor.TopOrBottomEdge, CursorAt(3, 1));
        Assert.Equal(ToolCursor.TopOrBottomEdge, CursorAt(3, 7));
        Assert.Equal(ToolCursor.TopLeftCorner, CursorAt(1, 1));
        Assert.Equal(ToolCursor.BottomRightCorner, CursorAt(13, 7));
        Assert.Equal(ToolCursor.TopRightCorner, CursorAt(13, 1));
        Assert.Equal(ToolCursor.BottomLeftCorner, CursorAt(1, 7));
    }

    [Theory]
    [InlineData(3, 2)]
    [InlineData(5, 2)]
    [InlineData(3, 1)]
    [InlineData(15, 8)]
    public void TheCursor_IsTheNormalOne_WhileAClickIsForDividers(int x, int y)
    {
        PlaceTable();

        Assert.Equal(ToolCursor.Normal, CursorAt(x, y, ToolModifiers.Command));
    }

    [Fact]
    public void TheCursor_StaysTheSameDuringADrag()
    {
        PlaceTable();

        Press(3, 2);
        Assert.Equal(ToolCursor.Move, CursorAt(5, 1));
        Release(3, 2);

        Press(5, 2);
        Assert.Equal(ToolCursor.ColumnDivider, CursorAt(6, 4));
        Assert.Equal(ToolCursor.ColumnDivider, CursorAt(15, 8));
        Release(5, 2);

        Press(13, 7);
        Assert.Equal(ToolCursor.BottomRightCorner, CursorAt(3, 2));
    }

    // Adding and removing dividers

    [Fact]
    public void ACommandClickOnAnEdge_AddsADividerThere()
    {
        PlaceTable();

        CommandClick(3, 1);
        Assert.Equal("·+-+-+---+---+··", Rows[1]);
        Assert.Equal("·|·|·|···|···|··", Rows[2]);
        Assert.Equal("·+-+-+---+---+··", Rows[7]);

        _tool.Undo();
        Assert.Equal(_threeByThree, Rows);
    }

    [Fact]
    public void ACommandClickOnAnUprightEdge_AddsARow()
    {
        Options.Set(TableOptions.Rows, 1);
        PlaceTable();

        CommandClick(13, 4);

        Assert.Equal("·+---+---+---+··", Rows[4]);
        Assert.Equal("·|···|···|···|··", Rows[3]);
    }

    [Fact]
    public void ACommandClickOnADivider_TakesItAway()
    {
        PlaceTable();

        CommandClick(5, 2);
        Assert.Equal("·+-------+---+··", Rows[1]);

        // Where a divider meets the edge it's the divider.
        CommandClick(9, 1);
        Assert.Equal("·+-----------+··", Rows[1]);
        CommandClick(3, 5);
        Assert.Equal("·|···········|··", Rows[5]);

        _tool.Undo();
        _tool.Undo();
        _tool.Undo();
        Assert.Equal(_threeByThree, Rows);
    }

    [Fact]
    public void ACommandClickWhereNoDividerFits_OrOnACorner_OrInACell_DoesNothing()
    {
        PlaceTable();

        CommandClick(2, 1);
        CommandClick(1, 2);
        CommandClick(1, 1);
        CommandClick(3, 2);

        Assert.Equal(_threeByThree, Rows);
        _tool.Undo();
        Assert.False(_tool.TakesUndo);
    }

    // So that missing a line can't move the table.
    [Fact]
    public void ACommandDrag_HoldsNothing()
    {
        PlaceTable();

        Press(3, 2, ToolModifiers.Command);
        Move(5, 4, ToolModifiers.Command);
        Release(5, 4);
        Assert.Equal(_threeByThree, Rows);

        Press(3, 1, ToolModifiers.Command);
        Move(3, 0);
        Release(3, 0);
        Assert.Equal("·+-+-+---+---+··", Rows[1]);
    }

    [Fact]
    public void ARightClick_RemovesADivider_AndUndoBringsItBack()
    {
        PlaceTable();

        RightClick(5, 2);
        Assert.Equal("·+-------+---+··", Rows[1]);
        Assert.Equal("·|·······|···|··", Rows[2]);

        RightClick(3, 5);
        Assert.Equal("·|·······|···|··", Rows[5]);

        _tool.Undo();
        _tool.Undo();
        Assert.Equal(_threeByThree, Rows);
    }

    [Theory]
    [InlineData(ToolKey.Backspace)]
    [InlineData(ToolKey.Delete)]
    public void BackspaceOrDelete_RemovesTheDividerUnderThePointer_AndDoesNothingElsewhere(ToolKey key)
    {
        PlaceTable();

        Move(3, 2);
        Assert.True(_tool.KeyPressed(key, ToolModifiers.None));
        Move(1, 2);
        Assert.True(_tool.KeyPressed(key, ToolModifiers.None));
        Assert.Equal(_threeByThree, Rows);

        Move(9, 2);
        Assert.True(_tool.KeyPressed(key, ToolModifiers.None));
        Assert.Equal("·+---+-------+··", Rows[1]);
    }

    // Columns and Rows of the table being edited

    [Fact]
    public void ColumnsAndRows_ShowTheTablesOwn_OnceItsPlaced()
    {
        PlaceTable();
        Assert.Equal(3, Edited(TableOptions.EditedColumns));

        CommandClick(3, 1);
        Assert.Equal(4, Edited(TableOptions.EditedColumns));
        Assert.Equal(3, Edited(TableOptions.EditedRows));

        _tool.Undo();
        Assert.Equal(3, Edited(TableOptions.EditedColumns));
        Assert.Equal(3, Options.Get(TableOptions.Columns));
    }

    [Fact]
    public void AnotherNumberOfColumns_SpacesThemEvenly_AndTheNextTableStartsWithIt()
    {
        PlaceTable();
        Drag((5, 2), (6, 2));

        SetEdited(TableOptions.EditedColumns, 4);
        Assert.Equal("·+--+--+--+--+··", Rows[1]);
        SetEdited(TableOptions.EditedRows, 2);
        Assert.Equal("·+--+--+--+--+··", Rows[4]);

        Assert.Equal(4, Options.Get(TableOptions.Columns));
        Assert.Equal(2, Options.Get(TableOptions.Rows));
    }

    [Fact]
    public void MoreColumnsThanFit_AreAsManyAsFit_AndTheOptionShowsHowMany()
    {
        PlaceTable();

        SetEdited(TableOptions.EditedColumns, 20);

        Assert.Equal("·+-+-+-+-+-+-+··", Rows[1]);
        Assert.Equal(6, Edited(TableOptions.EditedColumns));
        Assert.Equal(6, Options.Get(TableOptions.Columns));
    }

    // Asking for more than fit when there are already that many changes nothing, so it's no step, and what the slider
    // does next is one of its own rather than part of the step before.
    [Fact]
    public void AskingForMoreThanFit_WhenTheyreAllThere_IsNoStep()
    {
        Options.Set(TableOptions.Columns, 6);
        PlaceTable();

        SetEdited(TableOptions.EditedColumns, 20);
        SetEdited(TableOptions.EditedColumns, 2);
        Assert.Equal("·+-----+-----+··", Rows[1]);

        _tool.Undo();
        Assert.Equal("·+-+-+-+-+-+-+··", Rows[1]);
        _tool.Undo();
        Assert.False(_tool.TakesUndo);
    }

    [Fact]
    public void AnAddedDivider_DoesNotChangeWhatTheNextTableStartsWith()
    {
        PlaceTable();

        CommandClick(3, 1);
        SetEdited(TableOptions.EditedRows, 2);

        Assert.Equal(3, Options.Get(TableOptions.Columns));
        Assert.Equal(2, Options.Get(TableOptions.Rows));
    }

    [Fact]
    public void TheChangesOfColumns_UntilTheAdjustmentEnds_AreOneStep()
    {
        PlaceTable();

        SetEdited(TableOptions.EditedColumns, 4);
        SetEdited(TableOptions.EditedColumns, 5);
        SetEdited(TableOptions.EditedColumns, 6);
        EditedValues.EndAdjustment();
        SetEdited(TableOptions.EditedColumns, 2);

        _tool.Undo();
        Assert.Equal("·+-+-+-+-+-+-+··", Rows[1]);
        _tool.Undo();
        Assert.Equal(_threeByThree, Rows);
    }

    // Undo, Esc and what ends a table

    [Fact]
    public void UndoDuringADrag_LetsGoOfTheLine_AndTakesNothingElseBack()
    {
        PlaceTable();
        Press(5, 2);
        Move(7, 2);

        _tool.Undo();

        Assert.Equal(_threeByThree, Rows);
        Move(7, 2);
        Release(7, 2);
        Assert.Equal(_threeByThree, Rows);
        Assert.True(_tool.TakesUndo);
    }

    [Fact]
    public void Esc_TakesTheTableAway_AndUndoBringsItBack()
    {
        PlaceTable();

        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Assert.False(_tool.IsEditing);
        Assert.Equal(0, History.UndoCount);
        Assert.All(Rows, row => Assert.Equal(Nothing, row));
        Assert.False(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Assert.True(_tool.TakesUndo);
        _tool.Undo();
        Assert.Equal(_threeByThree, Rows);
        Assert.Equal(4, Markers.Count);
    }

    [Fact]
    public void AfterEsc_AnotherTable_LeavesNothingToBringBack()
    {
        PlaceTable();
        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);

        Drag((1, 1), (13, 3));
        _tool.Undo();

        Assert.False(_tool.TakesUndo);
        Assert.All(Rows, row => Assert.Equal(Nothing, row));
    }

    [Fact]
    public void AChangeFromElsewhere_EndsTheTable_WhereItIs()
    {
        PlaceTable();
        var other = TestCells.AddLayer(_session.Document);

        History.Execute(new SetLayerPropertiesCommand(other.Id, other.Properties with { Name = "Renamed" }));

        Assert.False(_tool.IsEditing);
        Assert.False(_tool.TakesUndo);
        Assert.Equal(_threeByThree, Rows);
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void SwitchingTools_OrLayers_FinishesTheTable()
    {
        PlaceTable();
        _tool.Deactivate();
        Assert.Equal(_threeByThree, Rows);
        Assert.Equal(1, History.UndoCount);

        var other = TestCells.AddLayer(_session.Document);
        _tool = new TableTool(_context);
        Drag((1, 1), (5, 3));
        _session.SetActiveLayer(other.Id);
        Assert.False(_tool.IsEditing);
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void BeforeATable_TheKeysAreNotTheTools()
    {
        foreach (var key in (ToolKey[])[ToolKey.Enter, ToolKey.Escape, ToolKey.Backspace, ToolKey.Delete])
            Assert.False(_tool.KeyPressed(key, ToolModifiers.None));
    }

    // The overlay

    [Fact]
    public void APlacedTable_HasAMarkerOnEachCorner_AndTheOneUnderThePointerIsMarked()
    {
        PlaceTable();
        Move(13, 7);

        Assert.Equal([new(1.5, 1.5), new(1.5, 7.5), new(13.5, 1.5), new(13.5, 7.5)],
            Markers.Select(marker => marker.Position));
        Assert.Equal(
            [ToolMarkerKind.Node, ToolMarkerKind.Node, ToolMarkerKind.Node, ToolMarkerKind.NodeUnderPointer],
            Markers.Select(marker => marker.Kind));
        Assert.Null(_tool.Overlay.Path);
    }

    [Fact]
    public void ALineShows_AlongTheDividerOrEdgeUnderThePointer()
    {
        PlaceTable();

        Move(5, 2);
        Assert.Equal([new(5.5, 1.5), new(5.5, 7.5)], _tool.Overlay.Path!);
        Assert.False(_tool.Overlay.IsPathFaded);

        Move(3, 1);
        Assert.Equal([new(1.5, 1.5), new(13.5, 1.5)], _tool.Overlay.Path!);
        Assert.False(_tool.Overlay.IsPathFaded);

        Move(3, 2);
        Assert.Null(_tool.Overlay.Path);
    }

    [Fact]
    public void WhileCommandIsHeld_AFadedLineShows_WhereAClickWouldAddADivider_OrTakeOneAway()
    {
        PlaceTable();

        Move(3, 7);
        _tool.ModifiersChanged(ToolModifiers.Command);
        Assert.Equal([new(3.5, 1.5), new(3.5, 7.5)], _tool.Overlay.Path!);
        Assert.True(_tool.Overlay.IsPathFaded);

        Move(5, 2, ToolModifiers.Command);
        Assert.Equal([new(5.5, 1.5), new(5.5, 7.5)], _tool.Overlay.Path!);
        Assert.True(_tool.Overlay.IsPathFaded);

        // No divider fits right beside a corner, so a click would do nothing.
        Move(2, 1, ToolModifiers.Command);
        Assert.Null(_tool.Overlay.Path);

        Move(3, 7, ToolModifiers.Command);
        _tool.ModifiersChanged(ToolModifiers.None);
        Assert.Equal([new(1.5, 7.5), new(13.5, 7.5)], _tool.Overlay.Path!);
        Assert.False(_tool.Overlay.IsPathFaded);
    }

    [Fact]
    public void TheOverlayChanges_OnlyWhenItLooksDifferent()
    {
        PlaceTable();
        Move(3, 2);
        var changes = 0;
        _tool.OverlayChanged += (_, _) => changes++;

        Move(4, 2);
        Assert.Equal(0, changes);

        Move(5, 2);
        Assert.Equal(1, changes);
    }

    private ToolOptionValues EditedValues =>
        _tool.ShownOptions.Single(shown => shown.Option == TableOptions.EditedColumns).Values;

    private int Edited(NumberToolOption option) => EditedValues.Get(option);

    private void SetEdited(NumberToolOption option, int value) => EditedValues.Set(option, value);

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(_session), nameof(_context), nameof(_tool))]
    private void UseDocument(CharacterSet characterSet, ColorMode colorMode = ColorMode.Ansi)
    {
        _session = new EditingSession(
            Document.Create(new CanvasSize(16, 9), "Layer", characterSet, colorMode: colorMode));
        _context = TestTools.Context(_session, HalfAsWide);
        _context.Colors.Foreground = _red;
        _context.Colors.Background = _blue;
        _tool = new TableTool(_context);
    }

    private void PlaceTable() => Drag((1, 1), (13, 7));

    private void Click(int x, int y)
    {
        Press(x, y);
        Release(x, y);
    }

    private void CommandClick(int x, int y)
    {
        Press(x, y, ToolModifiers.Command);
        Release(x, y, ToolModifiers.Command);
    }

    // As the canvas asks, once it has told the tool where the pointer is.
    private ToolCursor CursorAt(int x, int y, ToolModifiers modifiers = ToolModifiers.None)
    {
        Move(x, y, modifiers);
        return _tool.CursorAt(new CellPoint(x, y));
    }

    private void RightClick(int x, int y) => _tool.SecondaryPressed(Input(x, y, ToolModifiers.None));

    private void Drag((int X, int Y) from, (int X, int Y) to)
    {
        Press(from.X, from.Y);
        Move(to.X, to.Y);
        Release(to.X, to.Y);
    }

    private void Press(int x, int y, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerPressed(Input(x, y, modifiers));

    private void Move(int x, int y, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerMoved(Input(x, y, modifiers));

    private void Release(int x, int y, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerReleased(Input(x, y, modifiers));

    // In the middle of the cell.
    private static ToolPointerInput Input(int x, int y, ToolModifiers modifiers) =>
        new(new CellPoint(x, y), 0.5, 0.5, modifiers, MarkerReach: _reach);
}
