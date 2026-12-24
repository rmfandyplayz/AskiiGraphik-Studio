// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Clipboard;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tests.Selection;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Moving;

namespace AskiiArt.Core.Tests.Tools;

public sealed class MoveToolTests
{
    private static readonly string[] _art = ["abcdef", "ghijkl", "mnopqr"];

    private readonly FakeClock _clock = new();
    private readonly EditingSession _session;
    private readonly MoveTool _tool;

    public MoveToolTests()
    {
        _session = new EditingSession(TestCells.CreateDocument(6, 3), _clock);
        TestCells.Paint(Layer, _art);
        _tool = new MoveTool(TestTools.Context(_session));
    }

    private Layer Layer => _session.Document.ActiveFrame.Layers[0];

    private CommandHistory History => _session.History;

    private string[] Selected => TestMasks.Describe(_session.Selection.Mask);

    [Fact]
    public void ADrag_MovesTheSelectedCells_AndTheSelection_AsOneMoveStep()
    {
        SelectTheFirstTwoCells();

        Drag((0, 0), (2, 1));

        Assert.Equal(["··cdef", "ghabkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["······", "··##··", "······"], Selected);
        Assert.Equal(2, History.UndoCount);
        Assert.Equal(UndoStepNames.Move, History.GetStepNameKey(1));
        Assert.True(History.HasUnsavedChanges);
    }

    [Fact]
    public void AMoveAndItsUndo_ReportTheCellsTheyChange_AsTheRectThatHoldsThem()
    {
        SelectTheFirstTwoCells();
        List<LayerCellsChange> changes = [];
        _session.Document.Changed += (_, change) => changes.AddRange(change.CellChanges);

        Drag((0, 0), (2, 1));
        History.Undo();

        Assert.Equal(2, changes.Count);
        Assert.All(changes, change => Assert.Equal([new CellRect(0, 0, 4, 2)], change.Regions));
    }

    [Fact]
    public void ADragStartingAnywhere_MovesTheSelectedCells()
    {
        SelectTheFirstTwoCells();

        Drag((5, 1), (5, 2));

        Assert.Equal(["··cdef", "abijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void MovedCells_PassOverArt_WithoutHarmingIt()
    {
        SelectTheFirstTwoCells();

        Press(0, 0);
        Move(2, 0);
        Assert.Equal(["··abef", "ghijkl", "mnopqr"], TestCells.Read(Layer));

        Move(4, 0);
        Release(4, 0);

        Assert.Equal(["··cdab", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void EachDragAndRunOfNudges_IsAMoveStepOfItsOwn_ThatUndoAndRedoGoThrough()
    {
        SelectTheFirstTwoCells();

        Drag((0, 0), (1, 0));
        Drag((3, 2), (4, 2));
        _tool.KeyPressed(ToolKey.Down, ToolModifiers.None);

        Assert.Equal(["··cdef", "ghabkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(4, History.UndoCount);
        Assert.Equal(UndoStepNames.Move, History.GetStepNameKey(3));

        History.Undo();
        Assert.Equal(["··abef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["··##··", "······", "······"], Selected);
        History.Undo();
        Assert.Equal(["·abdef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        History.Undo();
        Assert.Equal(_art, TestCells.Read(Layer));
        Assert.Equal(["##····", "······", "······"], Selected);

        History.Redo();
        History.Redo();
        History.Redo();
        Assert.Equal(["··cdef", "ghabkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void AnUndoOfTheMovesOwnStep_KeepsTheCellsFloating()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));
        Drag((0, 0), (2, 0));

        History.Undo();
        Drag((0, 0), (1, 0));

        Assert.Equal(["··cabf", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.True(_tool.IsMoving);
        Assert.Equal(3, History.UndoCount);
    }

    [Fact]
    public void ARedoOfTheMovesOwnStep_KeepsTheCellsFloating()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));
        Drag((0, 0), (2, 0));

        History.Undo();
        History.Redo();
        Drag((1, 0), (0, 0));

        Assert.Equal(["··cabf", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void UndoingTheStepBeforeTheMove_EndsIt()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        History.Undo();
        History.Undo();

        Assert.False(_tool.IsMoving);
        Assert.Equal(_art, TestCells.Read(Layer));
    }

    [Fact]
    public void EmptyCells_DontCoverWhatTheyLandOn()
    {
        Layer.SetCell(new CellPoint(1, 0), Cell.Empty);
        SelectTheFirstTwoCells();

        Drag((0, 0), (2, 0));

        Assert.Equal(["··adef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["··##··", "······", "······"], Selected);
    }

    [Fact]
    public void EscAfterADrag_IsntTheTools_AndLeavesTheCellsWhereTheyAre()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 1));

        Assert.False(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Assert.Equal(["··cdef", "ghabkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void EscDuringADrag_PutsTheCellsBack_AndTheRestOfTheDragDoesNothing()
    {
        SelectTheFirstTwoCells();
        Press(0, 0);
        Move(2, 0);

        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);
        Move(3, 0);
        Release(3, 0);

        Assert.Equal(_art, TestCells.Read(Layer));
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void EscDuringALaterDrag_PutsTheCellsBackWhereThatDragFoundThem()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));
        Press(2, 0);
        Move(2, 1);

        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));
        Release(2, 1);

        Assert.Equal(["··abef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["··##··", "······", "······"], Selected);
        Assert.Equal(2, History.UndoCount);
        Assert.True(_tool.IsMoving);
    }

    [Fact]
    public void EscDuringADragOfTheWholeLayer_SelectsNothingAgain()
    {
        Press(0, 0);
        Move(1, 1);

        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);

        Assert.Equal(_art, TestCells.Read(Layer));
        Assert.True(_session.Selection.IsEmpty);
        Assert.Equal(0, History.UndoCount);
    }

    [Fact]
    public void Enter_EndsTheMove_AndDeselects_AsADeselectStep()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        Assert.True(_tool.KeyPressed(ToolKey.Enter, ToolModifiers.None));

        Assert.Equal(["··abef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.True(_session.Selection.IsEmpty);
        Assert.False(_tool.IsMoving);
        Assert.Equal(UndoStepNames.Deselect, History.GetStepNameKey(2));
    }

    [Fact]
    public void AfterEnter_TheCellsNoLongerFloat_SoTheyReplaceWhatTheyreOn()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));
        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);

        History.Undo();
        Assert.Equal(["··##··", "······", "······"], Selected);
        Drag((0, 0), (2, 0));

        Assert.Equal(["····ab", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void Enter_WithNoMoveUnderWay_Deselects()
    {
        SelectTheFirstTwoCells();

        Assert.True(_tool.KeyPressed(ToolKey.Enter, ToolModifiers.None));

        Assert.True(_session.Selection.IsEmpty);
        Assert.Equal(_art, TestCells.Read(Layer));
    }

    [Fact]
    public void AltDrag_MovesACopy_LeavingTheCellsWhereTheyWere()
    {
        SelectTheFirstTwoCells();

        Drag((0, 0), (2, 0), ToolModifiers.Alt);

        Assert.Equal(["ababef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["··##··", "······", "······"], Selected);
    }

    [Fact]
    public void AltDragDuringAMove_EndsIt_AndMovesACopyOnFromThere()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        Drag((0, 0), (0, 1), ToolModifiers.Alt);

        Assert.Equal(["··abef", "ghabkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(3, History.UndoCount);
    }

    [Fact]
    public void TheArrows_NudgeTheSelectedCellsOneCell()
    {
        Select("··#···", "······", "······");

        Assert.True(_tool.KeyPressed(ToolKey.Right, ToolModifiers.None));
        Assert.True(_tool.KeyPressed(ToolKey.Down, ToolModifiers.None));

        Assert.Equal(["ab·def", "ghickl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["······", "···#··", "······"], Selected);
    }

    [Fact]
    public void ArrowsPressedInTurn_AreOneStep()
    {
        Select("#·····", "······", "······");

        Nudge(ToolKey.Right, ToolKey.Down, ToolKey.Right, ToolKey.Down);

        Assert.Equal(["·bcdef", "ghijkl", "mnapqr"], TestCells.Read(Layer));
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void TwoPressesOneWayAndThenATurn_AreOneStep()
    {
        Select("#·····", "······", "······");

        Nudge(ToolKey.Right, ToolKey.Right, ToolKey.Down);

        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void ThreePressesOneWayAndThenATurn_AreTwoSteps()
    {
        Select("#·····", "······", "······");

        Nudge(ToolKey.Right, ToolKey.Right, ToolKey.Right, ToolKey.Down);

        Assert.Equal(3, History.UndoCount);
        History.Undo();
        Assert.Equal(["·bcaef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void APressFourTenthsOfASecondAfterTheLastArrowWasLetGo_StartsANewStep()
    {
        Select("#·····", "······", "······");
        Nudge(ToolKey.Right);

        _clock.Advance(TimeSpan.FromSeconds(0.39));
        Nudge(ToolKey.Right);
        Assert.Equal(2, History.UndoCount);

        _clock.Advance(TimeSpan.FromSeconds(0.4));
        Nudge(ToolKey.Right);
        Assert.Equal(3, History.UndoCount);
    }

    [Fact]
    public void AnArrowHeldDown_IsOneStep_HoweverLongItsHeld()
    {
        Select("#·····", "······", "······");

        _tool.KeyPressed(ToolKey.Right, ToolModifiers.None);
        _clock.Advance(TimeSpan.FromSeconds(1));
        _tool.KeyPressed(ToolKey.Right, ToolModifiers.None);
        _clock.Advance(TimeSpan.FromSeconds(1));
        _tool.KeyPressed(ToolKey.Right, ToolModifiers.None);
        _tool.ArrowReleased(ToolKey.Right);

        Assert.Equal(["·bcaef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void ADrag_EndsARunOfNudges()
    {
        Select("#·····", "······", "······");
        Nudge(ToolKey.Right);

        Drag((1, 0), (1, 1));
        Nudge(ToolKey.Right);

        Assert.Equal(4, History.UndoCount);
    }

    [Fact]
    public void ShiftAndAnArrow_NudgesTenCells_AsAStepOfItsOwn()
    {
        var session = new EditingSession(TestCells.CreateDocument(23, 1), _clock);
        var layer = session.Document.ActiveFrame.Layers[0];
        TestCells.Paint(layer, "a······················");
        TestTools.Select(session, "#······················");
        var tool = new MoveTool(TestTools.Context(session));

        Assert.True(tool.KeyPressed(ToolKey.Right, ToolModifiers.None));
        Assert.True(tool.KeyPressed(ToolKey.FarRight, ToolModifiers.None));
        Assert.True(tool.KeyPressed(ToolKey.FarRight, ToolModifiers.None));
        Assert.True(tool.KeyPressed(ToolKey.Right, ToolModifiers.None));

        Assert.Equal(["······················a"], TestCells.Read(layer));
        Assert.Equal(5, session.History.UndoCount);
    }

    [Fact]
    public void ANudgeDuringADrag_IsTakenButDoesNothing()
    {
        SelectTheFirstTwoCells();
        Press(0, 0);
        Move(1, 0);

        Assert.True(_tool.KeyPressed(ToolKey.Down, ToolModifiers.None));

        Assert.Equal(["·abdef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void CellsMovedOffTheCanvas_ComeBack_WhileTheMoveLasts()
    {
        SelectTheFirstTwoCells();

        Press(3, 0);
        Move(0, 0);
        Assert.Equal(["··cdef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(new CellRect(-3, 0, 2, 1), _session.Selection.Mask.Bounds);

        Move(4, 0);
        Release(4, 0);

        Assert.Equal(["·abdef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["·##···", "······", "······"], Selected);
    }

    [Fact]
    public void CellsOffTheCanvas_AreLost_WhenTheMoveEnds()
    {
        SelectTheFirstTwoCells();
        Drag((1, 0), (0, 0));

        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);
        History.Undo();
        Drag((0, 0), (1, 0));

        Assert.Equal(["·bcdef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void MovingBackToWhereItBegan_LeavesNoStep()
    {
        SelectTheFirstTwoCells();
        Press(0, 0);
        Move(2, 0);

        Move(0, 0);
        Release(0, 0);

        Assert.Equal(_art, TestCells.Read(Layer));
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void AClickOnASelectedCell_MakesNoStep()
    {
        SelectTheFirstTwoCells();

        Drag((1, 0), (1, 0));

        Assert.Equal(1, History.UndoCount);
        Assert.Equal(["##····", "······", "······"], Selected);
        Assert.False(_tool.IsMoving);
    }

    [Fact]
    public void AClickOnAnUnselectedCell_Deselects_WhenTheButtonComesUp()
    {
        SelectTheFirstTwoCells();

        Press(4, 2);
        Assert.Equal(["##····", "······", "······"], Selected);
        Release(4, 2);

        Assert.True(_session.Selection.IsEmpty);
        Assert.Equal(UndoStepNames.Deselect, History.GetStepNameKey(History.UndoCount - 1));
        Assert.Equal(_art, TestCells.Read(Layer));
    }

    [Fact]
    public void AClickOnAnUnselectedCell_EndsTheMove_WhereItsCellsAre()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        Drag((5, 2), (5, 2));

        Assert.Equal(["··abef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.True(_session.Selection.IsEmpty);
        Assert.False(_tool.IsMoving);
        Assert.Equal(3, History.UndoCount);
        History.Undo();
        Assert.Equal(["··##··", "······", "······"], Selected);
    }

    [Fact]
    public void ADragFromAnUnselectedCell_ThatComesBackToIt_IsntAClick()
    {
        SelectTheFirstTwoCells();

        Press(4, 2);
        Move(5, 2);
        Move(4, 2);
        Release(4, 2);

        Assert.Equal(["##····", "······", "······"], Selected);
        Assert.Equal(_art, TestCells.Read(Layer));
    }

    [Fact]
    public void WithNothingSelected_ADragMovesTheWholeLayer_AndSelectsIt_InTheMoveStep()
    {
        Drag((0, 0), (1, 1));

        Assert.Equal(["······", "·abcde", "·ghijk"], TestCells.Read(Layer));
        Assert.Equal(["······", "·#####", "·#####"], Selected);
        Assert.Equal(1, History.UndoCount);
        History.Undo();
        Assert.True(_session.Selection.IsEmpty);
    }

    [Fact]
    public void Shift_KeepsADragToTheAxisThePointerHasGoneFurtherAlong()
    {
        SelectTheFirstTwoCells();

        Drag((0, 0), (3, 1), ToolModifiers.Shift);

        Assert.Equal(["··cabf", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void ShiftGoingDownOrUpDuringADrag_MovesTheCellsAtOnce()
    {
        SelectTheFirstTwoCells();
        Press(0, 0);
        Move(2, 1);

        _tool.ModifiersChanged(ToolModifiers.Shift);
        Assert.Equal(["··abef", "ghijkl", "mnopqr"], TestCells.Read(Layer));

        _tool.ModifiersChanged(ToolModifiers.None);
        Assert.Equal(["··cdef", "ghabkl", "mnopqr"], TestCells.Read(Layer));
        Release(2, 1);
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void Ctrl_KeepsADragToTheDiagonals_FromWhereThatDragBegan()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (1, 0));

        Drag((3, 0), (5, 1), ToolModifiers.Command);

        Assert.Equal(["··cdef", "ghijkl", "mnoabr"], TestCells.Read(Layer));
    }

    [Fact]
    public void AnUndoOfAMovesOnlyStep_PutsTheCellsWhereTheyBegan()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));
        History.Undo();

        Drag((0, 0), (1, 0));

        Assert.Equal(["·abdef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void AnotherChange_EndsTheMove_SoTheCellsReplaceWhatTheyreOn()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        Select("···#··", "······", "······");
        Drag((0, 0), (1, 0));

        Assert.Equal(["··a·bf", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void ASave_DoesntEndTheMove()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        History.MarkSaved();
        Drag((0, 0), (2, 0));

        Assert.Equal(["··cdab", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(3, History.UndoCount);
        Assert.True(History.HasUnsavedChanges);
    }

    [Fact]
    public void ChoosingAnotherLayer_EndsTheMove()
    {
        var other = TestCells.AddLayer(_session.Document);
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        _session.SetActiveLayer(other.Id);
        _session.SetActiveLayer(Layer.Id);
        Drag((0, 0), (2, 0));

        Assert.Equal(["····ab", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void ChoosingAnotherTool_EndsTheMove_WhereItsCellsAre()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        _tool.Deactivate();

        Assert.Equal(["··abef", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(2, History.UndoCount);
        Assert.False(_tool.IsMoving);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ALockedOrHiddenLayer_IsLeftAlone(bool isLocked, bool isHidden)
    {
        SelectTheFirstTwoCells();
        History.Execute(new SetLayerPropertiesCommand(Layer.Id,
            Layer.Properties with { IsLocked = isLocked, IsVisible = !isHidden }));
        var stepsBefore = History.UndoCount;

        Drag((0, 0), (2, 0));

        Assert.False(_tool.KeyPressed(ToolKey.Right, ToolModifiers.None));
        Assert.Equal(_art, TestCells.Read(Layer));
        Assert.Equal(stepsBefore, History.UndoCount);
    }

    [Theory]
    [InlineData(ToolKey.Escape)]
    [InlineData(ToolKey.Enter)]
    public void EscAndEnter_WithNoMoveUnderWayAndNothingSelected_ArentTheTools(ToolKey key)
    {
        SelectTheFirstTwoCells();
        Drag((1, 1), (1, 1));

        Assert.False(_tool.KeyPressed(key, ToolModifiers.None));
    }

    [Fact]
    public void APaste_FloatsItsCellsOnTheLayer_Selected_AsOnePasteStep()
    {
        Assert.True(_tool.Paste(Clip("xy"), new CellPoint(2, 1)));

        Assert.Equal(["abcdef", "ghxykl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["······", "··##··", "······"], Selected);
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(UndoStepNames.Paste, History.GetStepNameKey(0));
        Assert.True(_tool.IsMoving);
    }

    [Fact]
    public void DragsAndNudges_CarryAPasteOn_OverArtUnharmed_AsMoveSteps()
    {
        _tool.Paste(Clip("xy"), new CellPoint(2, 1));

        Drag((0, 0), (1, 1));
        _tool.KeyPressed(ToolKey.Left, ToolModifiers.None);

        Assert.Equal(["abcdef", "ghijkl", "mnxyqr"], TestCells.Read(Layer));
        Assert.Equal(["······", "······", "··##··"], Selected);
        Assert.Equal(3, History.UndoCount);
        Assert.Equal(UndoStepNames.Paste, History.GetStepNameKey(0));
        Assert.Equal(UndoStepNames.Move, History.GetStepNameKey(1));
        Assert.Equal(UndoStepNames.Move, History.GetStepNameKey(2));
    }

    [Fact]
    public void AnUndoOfAPastesMoveStep_KeepsThePasteFloating()
    {
        _tool.Paste(Clip("xy"), new CellPoint(2, 1));
        Drag((0, 0), (1, 0));

        History.Undo();
        Drag((0, 0), (0, 1));

        Assert.Equal(["abcdef", "ghijkl", "mnxyqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void AnUndoOfThePaste_TakesItAway_AndPutsTheSelectionBack()
    {
        SelectTheFirstTwoCells();
        _tool.Paste(Clip("xy"), new CellPoint(2, 1));
        Drag((0, 0), (1, 0));

        History.Undo();
        History.Undo();

        Assert.Equal(_art, TestCells.Read(Layer));
        Assert.Equal(["##····", "······", "······"], Selected);
        Assert.False(_tool.IsMoving);
    }

    [Fact]
    public void Enter_EndsAPaste_SoItsCellsReplaceWhatTheyreOn()
    {
        _tool.Paste(Clip("xy"), new CellPoint(2, 1));

        Assert.True(_tool.KeyPressed(ToolKey.Enter, ToolModifiers.None));
        Assert.True(_session.Selection.IsEmpty);
        History.Undo();
        Drag((2, 1), (2, 2));

        Assert.Equal(["abcdef", "gh··kl", "mnxyqr"], TestCells.Read(Layer));
        Assert.Equal(UndoStepNames.Move, History.GetStepNameKey(1));
    }

    [Fact]
    public void PastedCellsOffTheCanvas_AreKeptWhileThePasteFloats()
    {
        _tool.Paste(Clip("xy"), new CellPoint(5, 0));
        Assert.Equal(["abcdex", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["·····#", "······", "······"], Selected);

        _tool.KeyPressed(ToolKey.Left, ToolModifiers.None);

        Assert.Equal(["abcdxy", "ghijkl", "mnopqr"], TestCells.Read(Layer));
        Assert.Equal(["····##", "······", "······"], Selected);
    }

    [Fact]
    public void APaste_EndsAMoveUnderWay_WhereItsCellsAre()
    {
        SelectTheFirstTwoCells();
        Drag((0, 0), (2, 0));

        _tool.Paste(Clip("z"), new CellPoint(0, 2));
        History.Undo();
        Drag((2, 0), (3, 0));

        Assert.Equal(["···abf", "ghijkl", "mnopqr"], TestCells.Read(Layer));
    }

    [Fact]
    public void APaste_OnALockedLayer_IsntMade()
    {
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));

        Assert.False(_tool.Paste(Clip("xy"), new CellPoint(0, 0)));

        Assert.Equal(_art, TestCells.Read(Layer));
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void APaste_LeavesOutCharactersTheDocumentCantHold_ButKeepsThemSelected()
    {
        var session = new EditingSession(Document.Create(new CanvasSize(4, 1), "Layer", CharacterSet.Ascii));
        var tool = new MoveTool(TestTools.Context(session));

        tool.Paste(Clip("aéb"), default);

        Assert.Equal(["a·b·"], TestCells.Read(session.Document.ActiveFrame.Layers[0]));
        Assert.Equal(["###·"], TestMasks.Describe(session.Selection.Mask));
    }

    [Fact]
    public void TheMoveCursor_ShowsOverTheSelectedCells()
    {
        SelectTheFirstTwoCells();

        Assert.Equal(ToolCursor.Move, _tool.CursorAt(new CellPoint(1, 0)));
        Assert.Equal(ToolCursor.Normal, _tool.CursorAt(new CellPoint(2, 0)));
    }

    [Fact]
    public void WithNothingSelected_TheMoveCursorShowsAnywhereOnTheCanvas()
    {
        Assert.Equal(ToolCursor.Move, _tool.CursorAt(new CellPoint(5, 2)));
        Assert.Equal(ToolCursor.Normal, _tool.CursorAt(new CellPoint(6, 2)));
    }

    [Fact]
    public void OnALockedLayer_TheMoveCursorDoesntShow()
    {
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));

        Assert.Equal(ToolCursor.Normal, _tool.CursorAt(new CellPoint(0, 0)));
    }

    private static CellClip Clip(string text) => PastedText.ToClip(text)!;

    private void SelectTheFirstTwoCells() => Select("##····", "······", "······");

    private void Select(params string[] rows) => TestTools.Select(_session, rows);

    private void Drag((int X, int Y) from, (int X, int Y) to, ToolModifiers modifiers = ToolModifiers.None)
    {
        _tool.PointerPressed(Input(from.X, from.Y, modifiers));
        _tool.PointerMoved(Input(to.X, to.Y, modifiers));
        _tool.PointerReleased(Input(to.X, to.Y, modifiers));
    }

    // Presses and lets go of each arrow in turn, with no time between.
    private void Nudge(params ToolKey[] arrows)
    {
        foreach (var arrow in arrows)
        {
            _tool.KeyPressed(arrow, ToolModifiers.None);
            _tool.ArrowReleased(arrow);
        }
    }

    private void Press(int x, int y) => _tool.PointerPressed(Input(x, y));

    private void Move(int x, int y) => _tool.PointerMoved(Input(x, y));

    private void Release(int x, int y) => _tool.PointerReleased(Input(x, y));

    private static ToolPointerInput Input(int x, int y, ToolModifiers modifiers = ToolModifiers.None) =>
        new(new CellPoint(x, y), 0.5, 0.5, modifiers);
}
