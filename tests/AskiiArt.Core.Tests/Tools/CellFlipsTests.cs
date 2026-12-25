// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Clipboard;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tests.Selection;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Hand;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Tools.Selecting;
using AskiiArt.Core.Tools.Tables;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tests.Tools;

/// <summary>Flips and turns through <see cref="CellFlips"/>, in the tools that float cells and in one that doesn't.</summary>
public sealed class CellFlipsTests
{
    private readonly FakeClock _clock = new();
    private EditingSession _session = null!;
    private ITool _tool = null!;

    private Layer Layer => _session.ActiveLayer;

    private CommandHistory History => _session.History;

    private string[] Selected => TestMasks.Describe(_session.Selection.Mask);

    [Fact]
    public void AFlip_ChangesOnlyTheSelectedCells_SwappingTheirCharacters_AsOneStep()
    {
        Start("/=>·x", "ab··y");
        Select("###··", "###··");

        Apply(Reorientation.FlipHorizontally);

        Assert.Equal(["<=\\·x", "·ba·y"], Read());
        Assert.Equal(["###··", "###··"], Selected);
        Assert.Equal(2, History.UndoCount);
        Assert.Equal(UndoStepNames.FlipHorizontally, History.GetStepNameKey(1));

        History.Undo();
        Assert.Equal(["/=>·x", "ab··y"], Read());
        History.Redo();
        Assert.Equal(["<=\\·x", "·ba·y"], Read());
    }

    [Fact]
    public void FlippingUpsideDown_SwapsRows()
    {
        Start(".-.", "|x|", "^v^");
        Select("###", "###", "###");

        Apply(Reorientation.FlipVertically);

        Assert.Equal(["v^v", "|x|", "'-'"], Read());
        Assert.Equal(UndoStepNames.FlipVertically, History.GetStepNameKey(1));
    }

    [Fact]
    public void ATurn_SwapsTheSelectionsSides_AboutItsMiddle()
    {
        Start("·····", "·a-b·", "·····");
        Select("·····", "·###·", "·····");

        Apply(Reorientation.TurnCellsRight);

        Assert.Equal(["··a··", "··|··", "··b··"], Read());
        Assert.Equal(["··#··", "··#··", "··#··"], Selected);
        Assert.Equal(UndoStepNames.TurnCellsRight, History.GetStepNameKey(1));
    }

    [Fact]
    public void TurningLeft_PutsTheRightSideAtTheTop()
    {
        Start("·····", "·a-b·", "·····");
        Select("·····", "·###·", "·····");

        Apply(Reorientation.TurnCellsLeft);

        Assert.Equal(["··b··", "··|··", "··a··"], Read());
        Assert.Equal(UndoStepNames.TurnCellsLeft, History.GetStepNameKey(1));
    }

    [Theory]
    [InlineData(Reorientation.TurnCellsRight, 4)]
    [InlineData(Reorientation.TurnCellsLeft, 4)]
    [InlineData(Reorientation.FlipHorizontally, 2)]
    [InlineData(Reorientation.FlipVertically, 2)]
    public void WhileTheCellsFloat_ChangesThatCancelOut_GiveTheArtBackExactly(Reorientation change, int times)
    {
        string[] art = ["_/'⌐⠓.╓", "v_ov._x", "(~=·┼`a"];
        Start(art);
        Select("#####··", "######·", "··####·");
        var selected = Selected;

        for (var time = 0; time < times; time++)
            Apply(change);

        Assert.Equal(art, Read());
        Assert.Equal(selected, Selected);
        Assert.Equal(1 + times, History.UndoCount);
    }

    [Fact]
    public void WhatATurnPassesOver_ComesBack_AsDoCellsThatWentOffTheCanvas()
    {
        Start("1···5", "abcde", "3···7");
        Select("·····", "#####", "·····");

        Apply(Reorientation.TurnCellsRight);
        Assert.Equal(["1·b·5", "··c··", "3·d·7"], Read());

        Apply(Reorientation.TurnCellsRight);
        Assert.Equal(["1···5", "edcba", "3···7"], Read());
    }

    [Fact]
    public void AFlipAfterADrag_FlipsTheCellsWhereTheyAre_AndADragCarriesThemOn()
    {
        Start("ab···", "·····");
        Select("##···", "·····");

        Drag((0, 0), (2, 1));
        Apply(Reorientation.FlipHorizontally);
        Assert.Equal(["·····", "··ba·"], Read());

        Drag((0, 0), (1, -1));
        Assert.Equal(["···ba", "·····"], Read());

        History.Undo();
        History.Undo();
        Assert.Equal(["·····", "··ab·"], Read());
        History.Undo();
        Assert.Equal(["ab···", "·····"], Read());
        History.Redo();
        History.Redo();
        Assert.Equal(["·····", "··ba·"], Read());
    }

    [Fact]
    public void DuringADrag_AFlipDoesNothing()
    {
        Start("ab···");
        Select("##···");
        _tool.PointerPressed(Input(0, 0));
        _tool.PointerMoved(Input(1, 0));

        Apply(Reorientation.FlipHorizontally);
        _tool.PointerReleased(Input(1, 0));

        Assert.Equal(["·ab··"], Read());
    }

    [Fact]
    public void AnArrowAfterAFlip_MovesTheFlippedCells_InASelectionTool()
    {
        Start("ab·x·");
        _tool = new RectangleSelectTool(TestTools.Context(_session));
        Select("##···");

        Apply(Reorientation.FlipHorizontally);
        for (var press = 0; press < 3; press++)
        {
            _tool.KeyPressed(ToolKey.Right, ToolModifiers.None);
            _tool.ArrowReleased(ToolKey.Right);
        }

        Assert.Equal(["···ba"], Read());
        _tool.KeyPressed(ToolKey.Left, ToolModifiers.None);
        Assert.Equal(["··ba·"], Read());
    }

    [Fact]
    public void InAToolThatMovesNoCells_TheyLandAtOnce()
    {
        Start("1·2", "a-b", "3·4");
        Select("···", "###", "···");
        var hand = new HandTool();

        Assert.True(CellFlips.Apply(_session, hand, Reorientation.TurnCellsRight, 0.5, () => TestTools.NoInk));
        Assert.Equal(["1a2", "·|·", "3b4"], Read());
        Assert.Equal(["·#·", "·#·", "·#·"], Selected);
        Assert.Equal(2, History.UndoCount);

        CellFlips.Apply(_session, hand, Reorientation.FlipVertically, 0.5, () => TestTools.NoInk);
        Assert.Equal(["1b2", "·|·", "3a4"], Read());
    }

    [Fact]
    public void AfterDrawingWithATableStillEditable_AFlipEndsIt_AndUndoGivesTheTableBack()
    {
        Start("·········", "·········", "·········", "·········", "·········");
        var context = TestTools.Context(_session);
        _tool = new TableTool(context);
        Drag((0, 0), (6, 4));
        var table = Read();
        var steps = History.UndoCount;

        Apply(Reorientation.FlipHorizontally);

        Assert.Equal(table.Select(row => new string([.. row.Reverse()])), Read());
        Assert.Equal(steps + 1, History.UndoCount);
        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);
        History.Undo();
        Assert.Equal(table, Read());
    }

    [Fact]
    public void WithNothingSelected_AFlipIsAcrossTheWholeCanvas_AndNothingIsSelectedAfterwards()
    {
        Start("ab··", "/···");

        Apply(Reorientation.FlipHorizontally);

        Assert.Equal(["··ba", "···\\"], Read());
        Assert.True(_session.Selection.IsEmpty);
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void WithNothingSelected_ATurnedCanvasThatNoLongerFits_IsSelected_AndTurnsBack()
    {
        Start("abcd", "efgh");

        Apply(Reorientation.TurnCellsRight);
        Assert.Equal(["·fb·", "·gc·"], Read());
        Assert.Equal(new CellRect(1, -1, 2, 4), _session.Selection.Mask.Bounds);

        Apply(Reorientation.TurnCellsLeft);
        Assert.Equal(["abcd", "efgh"], Read());
    }

    [Fact]
    public void WithNothingSelected_ASquareCanvas_TurnsWithNothingSelectedAfterwards()
    {
        Start("ab", "cd");

        Apply(Reorientation.TurnCellsRight);

        Assert.Equal(["ca", "db"], Read());
        Assert.True(_session.Selection.IsEmpty);
    }

    [Fact]
    public void WithNothingToChange_ThereIsNoStep()
    {
        Start("···", "···");
        Apply(Reorientation.FlipVertically);
        Assert.Equal(0, History.UndoCount);

        Select("##·", "##·");
        Apply(Reorientation.FlipVertically);
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void AnEmptySelectionOfAnotherShape_IsFlippedOnItsOwn()
    {
        Start("···", "···");
        Select("#··", "##·");

        Apply(Reorientation.FlipHorizontally);

        Assert.Equal(["·#·", "##·"], Selected);
    }

    [Fact]
    public void ALockedOrHiddenLayer_StaysAsItIs()
    {
        Start("ab");
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));

        Assert.False(CellFlips.CanApply(_session));
        Assert.False(CellFlips.Apply(_session, _tool, Reorientation.FlipHorizontally, 0.5, () => TestTools.NoInk));
        Assert.Equal(["ab"], Read());
    }

    [Fact]
    public void Colours_GoWithTheirCells()
    {
        _session = new EditingSession(TestCells.CreateDocument(3, 1, ColorMode.Rgb), _clock);
        _tool = new MoveTool(TestTools.Context(_session));
        var red = TestCells.Rgb(255, 0, 0);
        var blue = TestCells.Rgb(0, 0, 255);
        Layer.SetCell(new CellPoint(0, 0), TestCells.Glyph('(', red, blue));
        Layer.SetCell(new CellPoint(1, 0), Cell.Empty.WithBackground(red));

        Apply(Reorientation.FlipHorizontally);

        Assert.Equal(TestCells.Glyph(')', red, blue), Layer.GetCell(new CellPoint(2, 0)));
        Assert.Equal(Cell.Empty.WithBackground(red), Layer.GetCell(new CellPoint(1, 0)));
        Assert.True(Layer.GetCell(new CellPoint(0, 0)).IsEmpty);
    }

    [Fact]
    public void APaste_FlipsWhileItFloats()
    {
        Start("/a··", "····");
        Select("##··", "····");
        var clip = CellClip.Copy(Layer, _session.Selection.Mask);
        var move = (MoveTool)_tool;
        move.Paste(clip, new CellPoint(2, 1));

        Apply(Reorientation.FlipHorizontally);
        Assert.Equal(["/a··", "··a\\"], Read());

        History.Undo();
        Assert.Equal(["/a··", "··/a"], Read());
        History.Undo();
        Assert.Equal(["/a··", "····"], Read());
    }

    [Theory]
    [InlineData("v^", "^v")]
    [InlineData("vvv", "^^^")]
    [InlineData("·v·", "·^·")]
    [InlineData("(v)", "(^)")]
    [InlineData("over", "over")]
    [InlineData("v2", "v2")]
    [InlineData("a·v", "a·^")]
    [InlineData("a-v", "a-^")]
    public void AV_PointsUp_OnlyWhenItIsNotPartOfAWord(string row, string flipped)
    {
        Start(row);

        Apply(Reorientation.FlipVertically);

        Assert.Equal([flipped], Read());
    }

    [Fact]
    public void ARoundedBox_KeepsItsCorners_ThroughEveryChange()
    {
        string[] box = [".--.", "|··|", "|··|", "'--'"];
        foreach (var change in Enum.GetValues<Reorientation>())
        {
            Start(box);
            Apply(change);
            Assert.Equal(box, Read());
        }
    }

    [Fact]
    public void UpsideDown_InAscii_UnderscoresGoUpARow_SoABoxIsABoxAgain()
    {
        Start("······", "·____·", "|····|", "|____|", "······");
        Select("······", "######", "######", "######", "······");

        Apply(Reorientation.FlipVertically);

        Assert.Equal(["·____·", "|····|", "|____|", "······", "······"], Read());
        Assert.Equal(["######", "######", "######", "######", "······"], Selected);

        Apply(Reorientation.FlipVertically);
        Assert.Equal(["······", "·____·", "|····|", "|____|", "······"], Read());
        Assert.Equal(["······", "######", "######", "######", "······"], Selected);
    }

    [Fact]
    public void ADrawingOfManyKinds_ComesOutRight_FlippedAndTurned()
    {
        string[] art =
        [
            "···············", "·.------.······", "·| hi v |\\·····", "·|  ^_^ | \\····", "·'------'  >···",
            "(__[==]__) v···"
        ];
        Start(art);
        Select("···············", "############···", "############···", "############···", "############···",
            "############···");

        Apply(Reorientation.FlipVertically);
        Assert.Equal(
            [
                "·__····__······", "(··[==]··) ^···", "·.------.  >···", "·|  v_v | /····", "·| hi ^ |/·····",
                "·'------'······"
            ],
            Read());

        Apply(Reorientation.FlipVertically);
        Assert.Equal(art, Read());
    }

    [Fact]
    public void UpsideDown_InAscii_ABowlBecomesAHill()
    {
        Start("···", "\\_/");
        Select("···", "###");

        Apply(Reorientation.FlipVertically);

        Assert.Equal(["·_·", "/·\\"], Read());
    }

    [Fact]
    public void ARunOfUnderscores_StaysPut_WhereSomethingIsInTheWayOfPartOfIt()
    {
        Start("·x·", "___");
        Select("···", "###");

        Apply(Reorientation.FlipVertically);

        Assert.Equal(["·x·", "___"], Read());
        Assert.Equal(["···", "###"], Selected);
    }

    [Fact]
    public void ARunOfUnderscores_StaysPut_AtTheTopOfTheCanvas()
    {
        Start("___", "abc");

        Apply(Reorientation.FlipVertically);
        Assert.Equal(["abc", "___"], Read());

        Start("abc", "___");
        Apply(Reorientation.FlipVertically);
        Assert.Equal(["___", "abc"], Read());
    }

    [Fact]
    public void AnUnderscoreThatGoesUp_LeavesBackgroundsWhereTheyAre_AndJoinsTheSelection()
    {
        var document = Document.Create(new CanvasSize(2, 3), "Layer", CharacterSet.Ascii, colorMode: ColorMode.Rgb);
        _session = new EditingSession(document, _clock);
        _tool = new MoveTool(TestTools.Context(_session));
        var red = TestCells.Rgb(255, 0, 0);
        var blue = TestCells.Rgb(0, 0, 255);
        Layer.SetCell(new CellPoint(1, 1), TestCells.Glyph('_', red, blue));
        Select("··", "##", "#·");

        Apply(Reorientation.FlipVertically);

        // The underscore's cell is at the bottom right now, and the one above it wasn't part of the shape.
        Assert.Equal(TestCells.Glyph('_', red, CellColor.Unset), Layer.GetCell(new CellPoint(1, 1)));
        Assert.Equal(Cell.Empty.WithBackground(blue), Layer.GetCell(new CellPoint(1, 2)));
        Assert.Equal(["··", "##", "##"], Selected);
    }

    [Fact]
    public void UpsideDown_InUnicode_AnUnderscoreBecomesAHighLine()
    {
        Start(CharacterSet.Unicode, "···", "\\_/");
        Select("···", "###");

        Apply(Reorientation.FlipVertically);

        Assert.Equal(["···", "/‾\\"], Read());
    }

    private void Start(params string[] art)
    {
        var isAscii = art.All(row => row.All(glyph => glyph == TestCells.EmptyMarker || char.IsAscii(glyph)));
        Start(isAscii ? CharacterSet.Ascii : CharacterSet.Unicode, art);
    }

    private void Start(CharacterSet characterSet, params string[] art)
    {
        var size = new CanvasSize(art[0].Length, art.Length);
        _session = new EditingSession(Document.Create(size, "Layer", characterSet), _clock);
        TestCells.Paint(Layer, art);
        _tool = new MoveTool(TestTools.Context(_session));
    }

    private void Select(params string[] rows) => TestTools.Select(_session, rows);

    private void Apply(Reorientation change) => CellFlips.Apply(_session, _tool, change, 0.5, () => TestTools.NoInk);

    private string[] Read() => TestCells.Read(Layer);

    private static ToolPointerInput Input(int x, int y) => new(new CellPoint(x, y), 0.5, 0.5, ToolModifiers.None);

    private void Drag((int X, int Y) from, (int X, int Y) to)
    {
        _tool.PointerPressed(Input(from.X, from.Y));
        _tool.PointerMoved(Input(to.X, to.Y));
        _tool.PointerReleased(Input(to.X, to.Y));
    }
}
