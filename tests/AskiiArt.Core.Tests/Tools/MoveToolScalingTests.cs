// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tests.Selection;
using AskiiArt.Core.Tests.Tools.Lines;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tests.Tools;

/// <summary>Drags of the handles of the Move tool's box (ADR 0096), in cells twice as tall as they're wide.</summary>
public sealed class MoveToolScalingTests
{
    private const double CellWidthToHeight = 0.5;

    private static readonly ToolMarkerReach _reach = new(0.6, 0.3);

    private static readonly string[] _box =
    [
        "············",
        "·+---+······",
        "·|ab·|······",
        "·|···|······",
        "·+---+······",
        "············",
        "············"
    ];

    private static readonly string[] _boxSelected =
    [
        "············",
        "·#####······",
        "·#####······",
        "·#####······",
        "·#####······",
        "············",
        "············"
    ];

    private EditingSession _session = null!;
    private ToolContext _context = null!;
    private MoveTool _tool = null!;

    private Layer Layer => _session.Document.ActiveFrame.Layers[0];

    private CommandHistory History => _session.History;

    [Fact]
    public void ACorner_DrawsTheArtAgainAtTheNewSize_AsOneScaleStep()
    {
        StartWithTheBox();

        Drag((6, 5), (10, 6));

        Assert.Equal(
            [
                "············",
                "·+-------+··",
                "·|··ab···|··",
                "·|·······|··",
                "·|·······|··",
                "·+-------+··",
                "············"
            ], Read());
        Assert.Equal(new CellRect(1, 1, 9, 5), _session.Selection.Mask.Bounds);
        Assert.True(_session.Selection.Mask.IsRectangle);
        Assert.Equal(2, History.UndoCount);
        Assert.Equal(UndoStepNames.Scale, History.GetStepNameKey(1));
    }

    [Fact]
    public void EachDrag_IsAStep_ThatUndoAndRedoGoThrough()
    {
        StartWithTheBox();
        Drag((6, 5), (10, 6));
        var once = Read();
        Drag((10, 6), (8, 3));
        var twice = Read();

        History.Undo();
        Assert.Equal(once, Read());

        History.Undo();
        Assert.Equal(_box, Read());
        Assert.Equal(_boxSelected, Selected());

        History.Redo();
        History.Redo();
        Assert.Equal(twice, Read());
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(12, 7)]
    [InlineData(2, 6)]
    public void ScalingBackToTheOldSize_GivesTheExactArtBack(int x, int y)
    {
        StartWithTheBox();

        Drag((6, 5), (x, y));
        Assert.NotEqual(_box, Read());

        Drag((x, y), (6, 5));
        Assert.Equal(_box, Read());
        Assert.Equal(_boxSelected, Selected());
    }

    [Fact]
    public void AfterAMove_ScalingBack_GivesTheExactArtThere()
    {
        StartWithTheBox();
        Drag((6, 5), (9, 6));

        // From inside the box, two columns on.
        Drag((4.5, 3.5), (6.5, 3.5));
        Drag((11, 6), (8, 5));

        Assert.Equal([.. _box.Select(row => "··" + row[..^2])], Read());
    }

    [Fact]
    public void BackWhereTheDragBegan_ThereIsNoStep()
    {
        StartWithTheBox();

        Press(6, 5);
        Move(9, 6);
        Move(6, 5);
        Release(6, 5);

        Assert.Equal(1, History.UndoCount);
        Assert.Equal(_box, Read());
    }

    [Fact]
    public void AClickOnAHandle_ChangesNothing_AndKeepsTheSelection()
    {
        StartWithTheBox();

        Press(6.2, 5.1);
        Release(6.2, 5.1);

        Assert.Equal(1, History.UndoCount);
        Assert.Equal(_boxSelected, Selected());
    }

    [Fact]
    public void Esc_PutsTheArtBack_AsThatDragFoundIt()
    {
        StartWithTheBox();
        Drag((6, 5), (10, 6));
        var once = Read();

        Press(10, 6);
        Move(4, 3);
        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Assert.Equal(once, Read());
        Assert.Equal(2, History.UndoCount);

        // The rest of the drag does nothing.
        Move(3, 3);
        Release(3, 3);
        Assert.Equal(once, Read());
    }

    [Fact]
    public void ShiftAndAlt_CountAtOnce_WithThePointerStill()
    {
        StartWithTheBox();
        Press(6, 3);
        Move(11, 3);
        Assert.Equal(new CellRect(1, 1, 10, 4), Bounds());

        _tool.ModifiersChanged(ToolModifiers.Shift);
        Assert.Equal(new CellRect(1, -1, 10, 8), Bounds());

        _tool.ModifiersChanged(ToolModifiers.Alt);
        Assert.Equal(new CellRect(-4, 1, 15, 4), Bounds());

        _tool.ModifiersChanged(ToolModifiers.None);
        Assert.Equal(new CellRect(1, 1, 10, 4), Bounds());
    }

    [Fact]
    public void PastTheSideAcross_TheArtIsMirrored()
    {
        Start("········", "···/->··", "········");
        TestTools.Select(_session, "········", "···###··", "········");

        // Its right side goes to three columns left of the left one.
        Drag((6, 2), (0, 2));

        Assert.Equal(["········", "<-\\·····", "········"], Read());
        Assert.Equal(new CellRect(0, 1, 3, 1), Bounds());
    }

    [Fact]
    public void TextKeepsItsSize_UnlessItRepeatsItsCharacters()
    {
        Start("········", "·ab·····", "········", "········");
        TestTools.Select(_session, "········", "·##·····", "········", "········");

        Drag((3, 2), (5, 3));
        Assert.Equal(["········", "········", "··ab····", "········"], Read());

        History.Undo();
        RepeatText();
        Drag((3, 2), (5, 3));
        Assert.Equal(["········", "·aabb···", "·aabb···", "········"], Read());
    }

    [Theory]
    [InlineData(4, "·|a|········")]
    [InlineData(3, "·||·········")]
    public void TextWithNoRoom_IsCutOff_SoTheSelectionIsTheBox_AndComesBackWithIt(int right, string row)
    {
        StartWithTheBox();

        Drag((6, 3), (right, 3));
        Assert.Equal(row, Read()[2]);
        Assert.Equal(new CellRect(1, 1, right - 1, 4), Bounds());

        Drag((right, 3), (6, 3));
        Assert.Equal(_box, Read());
        Assert.Equal(_boxSelected, Selected());
    }

    [Fact]
    public void AnotherTextOption_CountsFromTheNextDragThatChangesTheSize()
    {
        Start("········", "·ab·····", "········", "········");
        TestTools.Select(_session, "········", "·##·····", "········", "········");
        Drag((3, 2), (5, 3));
        RepeatText();

        Drag((5, 3), (5, 3));
        Assert.Equal(["········", "········", "··ab····", "········"], Read());

        Drag((5, 3), (7, 3));
        Assert.Equal(["········", "·aaabbb·", "·aaabbb·", "········"], Read());
    }

    [Fact]
    public void WithNothingSelected_TheHandlesAreTheCanvass_AndTheWholeLayerIsScaled()
    {
        Start("+--+", "|··|", "|··|", "+--+");
        Assert.Contains(_tool.Overlay.Markers!, marker => marker.Position == new CanvasPoint(4, 4));
        Assert.NotNull(_tool.Overlay.Path);

        Drag((4, 4), (3, 3));

        Assert.Equal(["+-+·", "|·|·", "+-+·", "····"], Read());
        Assert.Equal(new CellRect(0, 0, 3, 3), Bounds());
    }

    [Fact]
    public void ArtItPassesOver_ComesBackOnceItsSmallerAgain()
    {
        Start("--··xx", "······", "······");
        TestTools.Select(_session, "##····", "······", "······");

        Drag((2, 1), (6, 1));
        Assert.Equal("------", Read()[0]);

        Drag((6, 1), (3, 1));
        Assert.Equal("---·xx", Read()[0]);
    }

    [Fact]
    public void AfterAnotherTool_ScalingStillStartsFromTheOriginal()
    {
        StartWithTheBox();
        Drag((6, 5), (3, 3));
        _tool.Deactivate();
        _tool = new MoveTool(_context);

        Drag((3, 3), (6, 5));

        Assert.Equal(_box, Read());
    }

    [Theory]
    [InlineData(Reorientation.RotateRightPerceptually)]
    [InlineData(Reorientation.RotateRightMathematically)]
    [InlineData(Reorientation.FlipHorizontally)]
    [InlineData(Reorientation.FlipVertically)]
    public void FlipsAndTurnsOfScaledArt_ComeBackToIt_AndItToTheOriginal(Reorientation change)
    {
        StartWithTheBox();
        Drag((6, 5), (9, 6));
        var scaled = Read();
        var bounds = Bounds();

        for (var turn = 0; turn < 4; turn++)
            Assert.True(_tool.Reorient(change));

        Assert.Equal(scaled, Read());
        Assert.Equal(bounds, Bounds());

        Drag((9, 6), (6, 5));
        Assert.Equal(_box, Read());
    }

    [Theory]
    [InlineData(Reorientation.RotateRightPerceptually, Reorientation.RotateLeftPerceptually)]
    [InlineData(Reorientation.RotateRightMathematically, Reorientation.RotateLeftMathematically)]
    public void ScalingArtOnItsSide_AndBack_AndTurningItBack_GivesTheOriginal(Reorientation turn, Reorientation back)
    {
        StartWithTheBox();
        _tool.Reorient(turn);
        var turned = Read();
        var box = Bounds();
        var corner = (box.Right, box.Bottom);

        Drag(corner, (box.Right + 2, box.Bottom + 1));
        Assert.Equal(new CellRect(box.X, box.Y, box.Width + 2, box.Height + 1), Bounds());

        Drag((box.Right + 2, box.Bottom + 1), corner);
        Assert.Equal(turned, Read());

        _tool.Reorient(back);
        Assert.Equal(_box, Read());
        Assert.Equal(_boxSelected, Selected());
    }

    [Fact]
    public void ColoursGoAlong()
    {
        Start(ColorMode.Rgb, "····", "····", "····", "····");
        var red = TestCells.Rgb(200, 0, 0);
        var blue = TestCells.Rgb(0, 0, 200);
        Layer.SetCell(new CellPoint(0, 0), Cell.FromBackground(red));
        Layer.SetCell(new CellPoint(1, 0), Cell.FromGlyph(new Rune('-'), red, blue));
        TestTools.Select(_session, "#···", "····", "····", "····");

        Drag((1, 1), (2, 2));

        foreach (var point in new CellPoint[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) })
            Assert.Equal(Cell.FromBackground(red), Layer.GetCell(point));

        History.Undo();
        TestTools.Select(_session, "·#··", "····", "····", "····");

        Drag((2, 1), (4, 1));

        foreach (var point in new CellPoint[] { new(1, 0), new(2, 0), new(3, 0) })
            Assert.Equal(Cell.FromGlyph(new Rune('-'), red, blue), Layer.GetCell(point));
    }

    [Fact]
    public void AShapedSelection_IsScaledWithItsCells()
    {
        Start("······", "······", "······", "······");
        TestTools.Select(_session, "###···", "#·····", "······", "······");

        Drag((3, 2), (6, 4));

        Assert.Equal(["######", "######", "##····", "##····"], Selected());
        Assert.NotNull(_tool.Overlay.Path);
    }

    [Fact]
    public void TheHandles_AreRoundTheSelection_AndTheOneUnderThePointerStandsOut()
    {
        StartWithTheBox();

        Move(1, 1);

        var markers = _tool.Overlay.Markers!;
        Assert.Equal(8, markers.Count);
        var handle = Assert.Single(markers, marker => marker.Kind == ToolMarkerKind.ScaleHandleUnderPointer);
        Assert.Equal(new CanvasPoint(1, 1), handle.Position);
        Assert.Null(_tool.Overlay.Path);
    }

    [Fact]
    public void TheCursor_SaysWhatADragWouldDo()
    {
        StartWithTheBox();

        Assert.Equal(ToolCursor.TopLeftCorner, CursorAt(1.1, 1.1));
        Assert.Equal(ToolCursor.TopOrBottomEdge, CursorAt(3.5, 5.1));
        Assert.Equal(ToolCursor.SideEdge, CursorAt(6.1, 3));
        Assert.Equal(ToolCursor.Move, CursorAt(3.5, 3.5));
        Assert.Equal(ToolCursor.Normal, CursorAt(9, 5));
    }

    [Fact]
    public void TheCursor_FollowsAFlip()
    {
        StartWithTheBox();
        Press(6, 5);
        Assert.Equal(ToolCursor.BottomRightCorner, _tool.CursorAt(new CellPoint(6, 5)));

        Move(-2, 5);

        Assert.Equal(ToolCursor.BottomLeftCorner, _tool.CursorAt(new CellPoint(-2, 5)));
    }

    [Fact]
    public void TheOverlay_ChangesWithTheHandleUnderThePointer_AndNotOtherwise()
    {
        StartWithTheBox();
        var changes = 0;
        Move(9, 5.5);
        _tool.OverlayChanged += (_, _) => changes++;

        Move(9.2, 5.6);
        Assert.Equal(0, changes);

        Move(6, 5);
        Assert.Equal(1, changes);

        Move(9, 5.5);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void OnALockedLayer_ThereAreNoHandles()
    {
        StartWithTheBox();
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));

        Assert.Same(ToolOverlay.None, _tool.Overlay);
        Assert.Equal(ToolCursor.Normal, CursorAt(6, 5));

        Drag((6, 5), (9, 6));
        Assert.Equal(_box, Read());
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void DuringADrag_ArrowsAndFlipsWait()
    {
        StartWithTheBox();
        Press(6, 5);
        Move(9, 6);
        var scaled = Read();

        Assert.True(_tool.KeyPressed(ToolKey.Left, ToolModifiers.None));
        Assert.True(_tool.Reorient(Reorientation.FlipVertically));

        Assert.Equal(scaled, Read());
        Assert.Equal(2, History.UndoCount);
    }

    [Fact]
    public void AnUndoDuringADrag_EndsIt()
    {
        StartWithTheBox();
        Press(6, 5);
        Move(9, 6);

        History.Undo();
        Move(11, 6);
        Release(11, 6);

        Assert.Equal(_box, Read());
    }

    private void StartWithTheBox()
    {
        Start(_box);
        TestTools.Select(_session, _boxSelected);
    }

    private void Start(params string[] art) => Start(ColorMode.Monochrome, art);

    private void Start(ColorMode colorMode, params string[] art)
    {
        var document = Document.Create(new CanvasSize(art[0].Length, art.Length), "Layer", CharacterSet.Ascii,
            colorMode: colorMode);
        _session = new EditingSession(document, new FakeClock());
        TestCells.Paint(Layer, art);
        _context = TestTools.Context(_session, CellWidthToHeight, PlainLineInk.Font);
        _tool = new MoveTool(_context);
    }

    private void RepeatText() =>
        _context.Settings.For(MoveOptions.Group).Set(MoveOptions.ScaledText, MoveOptions.RepeatsText);

    private string[] Read() => TestCells.Read(Layer);

    private string[] Selected() => TestMasks.Describe(_session.Selection.Mask);

    private CellRect Bounds() => _session.Selection.Mask.Bounds;

    private void Drag((double X, double Y) from, (double X, double Y) to)
    {
        Press(from.X, from.Y);
        Move(to.X, to.Y);
        Release(to.X, to.Y);
    }

    private void Press(double x, double y) => _tool.PointerPressed(Input(x, y));

    private void Move(double x, double y) => _tool.PointerMoved(Input(x, y));

    private void Release(double x, double y) => _tool.PointerReleased(Input(x, y));

    private ToolCursor CursorAt(double x, double y)
    {
        Move(x, y);
        return _tool.CursorAt(Input(x, y).Cell);
    }

    private static ToolPointerInput Input(double x, double y)
    {
        var cell = new CellPoint((int)Math.Floor(x), (int)Math.Floor(y));
        return new ToolPointerInput(cell, x - cell.X, y - cell.Y, ToolModifiers.None, MarkerReach: _reach);
    }
}
