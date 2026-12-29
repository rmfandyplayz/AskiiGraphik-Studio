// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tests.Selection;
using AskiiArt.Core.Tests.Tools.Lines;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tests.Tools;

/// <summary>Drags of the knob that turns the Move tool's box (ADR 0097), in cells twice as tall as they're wide.</summary>
public sealed class MoveToolRotationTests
{
    private const double CellWidthToHeight = 0.5;

    private static readonly ToolMarkerReach _reach = new(0.6, 0.3);

    private static readonly string[] _box =
    [
        "··················",
        "··················",
        "··················",
        "····+--------+····",
        "····|·ab·····|····",
        "····|········|····",
        "····+--------+····",
        "··················",
        "··················",
        "··················"
    ];

    private static readonly string[] _boxSelected =
    [
        "··················",
        "··················",
        "··················",
        "····##########····",
        "····##########····",
        "····##########····",
        "····##########····",
        "··················",
        "··················",
        "··················"
    ];

    private EditingSession _session = null!;
    private ToolContext _context = null!;
    private MoveTool _tool = null!;

    private Layer Layer => _session.Document.ActiveFrame.Layers[0];

    private CommandHistory History => _session.History;

    private ToolKnob Knob => _tool.Overlay.Knob ?? throw new InvalidOperationException("There's no knob.");

    private CanvasPoint KnobPlace => Knob.PlaceFor(_reach);

    [Fact]
    public void AnAngle_DrawsTheArtAgain_WithItsTextUpright_AsOneRotateStep()
    {
        StartWithTheBox();

        Turn(30);

        Assert.Equal(
            [
                "··················",
                "··················",
                "······+_··········",
                "·····/··'-|_······",
                "····/··ab···'-+···",
                "···+-_·······/····",
                "······''-_··/·····",
                "··········'+······",
                "··················",
                "··················"
            ], Read());
        Assert.Equal(
            [
                "··················",
                "··················",
                "······##··········",
                "·····#######······",
                "····###########···",
                "···###########····",
                "······#######·····",
                "··········##······",
                "··················",
                "··················"
            ], Selected());
        Assert.Equal(2, History.UndoCount);
        Assert.Equal(UndoStepNames.Rotate, History.GetStepNameKey(1));
    }

    [Fact]
    public void WithAlt_CellsCountAsSquare_So45DegreesIsOneColumnPerRow()
    {
        StartWithTheBox();

        Turn(45, ToolModifiers.Alt);

        Assert.Equal(
            [
                "······+···········",
                "······/\\··········",
                "····+/··\\·········",
                "·····\\·ab\\········",
                "······\\···\\·······",
                "·······\\···\\······",
                "········\\···\\·····",
                "·········\\··/+····",
                "··········\\/······",
                "···········+······"
            ], Read());
    }

    [Theory]
    [InlineData(ToolModifiers.None, 38)]
    [InlineData(ToolModifiers.Shift, 45)]
    [InlineData(ToolModifiers.Command, 45)]
    [InlineData(ToolModifiers.Shift | ToolModifiers.Command, 45)]
    public void DuringADrag_TheOverlayTellsTheAngle_KeptToStepsWithShiftAndCtrl(ToolModifiers modifiers, double degrees)
    {
        StartWithTheBox();
        Assert.Null(_tool.Overlay.TurnDegrees);

        var end = PointAt(38.2, CellWidthToHeight);
        Press(KnobPlace);
        Assert.Equal(0, _tool.Overlay.TurnDegrees);

        Move(end, modifiers);
        Assert.Equal(degrees, _tool.Overlay.TurnDegrees);

        Release(end, modifiers);
        Assert.Null(_tool.Overlay.TurnDegrees);
    }

    [Fact]
    public void AModifierDuringADrag_CountsAtOnce_AndTheCanvasIsToldOfEachAngle()
    {
        StartWithTheBox();
        Press(KnobPlace);
        Move(PointAt(38.2, CellWidthToHeight));
        var free = Read();
        var changes = 0;
        _tool.OverlayChanged += (_, _) => changes++;
        Move(PointAt(38.3, CellWidthToHeight));
        Assert.Equal(0, changes);

        _tool.ModifiersChanged(ToolModifiers.Shift);
        Assert.NotEqual(0, changes);
        Assert.Equal(45, _tool.Overlay.TurnDegrees);
        Assert.NotEqual(free, Read());

        _tool.ModifiersChanged(ToolModifiers.None);
        Assert.Equal(38, _tool.Overlay.TurnDegrees);
        Assert.Equal(free, Read());
    }

    [Theory]
    [InlineData(17, ToolModifiers.None)]
    [InlineData(-120, ToolModifiers.None)]
    [InlineData(90, ToolModifiers.None)]
    [InlineData(180, ToolModifiers.None)]
    [InlineData(60, ToolModifiers.Alt)]
    public void TurningBackUpright_GivesTheExactArtBack(double degrees, ToolModifiers modifiers)
    {
        StartWithTheBox();
        Turn(degrees, modifiers);
        Assert.NotEqual(_box, Read());

        Turn(45);
        Turn(0);

        Assert.Equal(_box, Read());
        Assert.Equal(_boxSelected, Selected());
    }

    [Theory]
    [InlineData(90, ToolModifiers.None, Reorientation.RotateRightPerceptually)]
    [InlineData(-90, ToolModifiers.None, Reorientation.RotateLeftPerceptually)]
    [InlineData(90, ToolModifiers.Alt, Reorientation.RotateRightMathematically)]
    [InlineData(-90, ToolModifiers.Alt, Reorientation.RotateLeftMathematically)]
    public void AQuarterTurn_IsTheSameAsTheCommands(double degrees, ToolModifiers modifiers, Reorientation change)
    {
        // Without words, which only the knob keeps upright when cells count as square.
        string[] art = [.. _box.Select(row => row.Replace("ab", "··", StringComparison.Ordinal))];
        Start(art);
        TestTools.Select(_session, _boxSelected);
        Turn(degrees, modifiers);
        var (turned, selected) = (Read(), Selected());

        Start(art);
        TestTools.Select(_session, _boxSelected);
        _tool.Reorient(change);

        Assert.Equal(Read(), turned);
        Assert.Equal(Selected(), selected);
    }

    [Fact]
    public void EachDrag_IsAStep_WorkedOutFromTheOriginalArt()
    {
        StartWithTheBox();
        Turn(30);
        var once = Read();
        Turn(75);
        var twice = Read();
        Assert.Equal(3, History.UndoCount);

        History.Undo();
        Assert.Equal(once, Read());

        History.Undo();
        Assert.Equal(_box, Read());
        Assert.Equal(_boxSelected, Selected());

        History.Redo();
        History.Redo();
        Assert.Equal(twice, Read());

        StartWithTheBox();
        Turn(75);
        Assert.Equal(twice, Read());
    }

    [Fact]
    public void Escape_TakesBackOnlyTheDragUnderWay()
    {
        StartWithTheBox();
        Turn(30);
        var once = Read();
        Press(KnobPlace);
        Move(PointAt(80, CellWidthToHeight));
        Assert.NotEqual(once, Read());

        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Assert.Equal(once, Read());
        Assert.Equal(2, History.UndoCount);
        Assert.Null(_tool.Overlay.TurnDegrees);
    }

    [Fact]
    public void BackWhereTheDragBegan_ThereIsNoStep()
    {
        StartWithTheBox();
        var start = KnobPlace;

        Press(start);
        Move(PointAt(80, CellWidthToHeight));
        Move(start);
        Release(start);

        Assert.Equal(1, History.UndoCount);
        Assert.Equal(_box, Read());
    }

    [Fact]
    public void ATiltedBox_IsMovedByADragInsideIt()
    {
        StartWithTheBox();
        Turn(30);
        var turned = Read();

        Drag(new CanvasPoint(9.5, 5.5), new CanvasPoint(11.5, 6.5));

        Assert.Equal(["··················", .. turned[..^1].Select(row => "··" + row[..^2])], Read());

        Turn(0);
        Assert.Equal(["··················", .. _box[..^1].Select(row => "··" + row[..^2])], Read());
    }

    [Fact]
    public void ATiltedBox_IsScaledAlongItsOwnSides_AndBackExactly()
    {
        StartWithTheBox();
        Turn(30);
        var (turned, selected) = (Read(), Selected());
        var corners = _tool.Overlay.Path!;
        var side = Halfway(corners[1], corners[2]);

        // Three columns narrower, along the box's own rows, which go down by the angle's slope as it looks on screen.
        var (sine, cosine) = Math.SinCos(Math.PI / 6);
        var nearer = new CanvasPoint(side.X - 3 * cosine, side.Y - 3 * sine * CellWidthToHeight);
        Drag(side, nearer);

        Assert.Equal(UndoStepNames.Scale, History.GetStepNameKey(2));
        var scaled = _tool.Overlay.Path!;
        AssertClose(corners[0], scaled[0]);
        AssertClose(corners[3], scaled[3]);
        AssertClose(nearer, Halfway(scaled[1], scaled[2]));
        Assert.NotEqual(turned, Read());

        Drag(nearer, side);
        Assert.Equal(turned, Read());
        Assert.Equal(selected, Selected());
    }

    [Fact]
    public void ScaledWhileTilted_ThenTurnedUpright_ItIsTheArtAtThatSize()
    {
        StartWithTheBox();
        Turn(30);
        var corners = _tool.Overlay.Path!;
        var side = Halfway(corners[1], corners[2]);
        var (sine, cosine) = Math.SinCos(Math.PI / 6);
        Drag(side, new CanvasPoint(side.X - 3 * cosine, side.Y - 3 * sine * CellWidthToHeight));
        Turn(0);
        var art = ArtAlone();
        var bounds = _session.Selection.Mask.Bounds;
        Assert.Equal((7, 4), (bounds.Width, bounds.Height));

        StartWithTheBox();
        Drag(new CanvasPoint(14, 5), new CanvasPoint(11, 5));
        Assert.Equal(ArtAlone(), art);
    }

    [Fact]
    public void AFlip_TiltsTheBoxTheOtherWay_AndTwoGiveItBack()
    {
        StartWithTheBox();
        Turn(30);
        var turned = Read();

        _tool.Reorient(Reorientation.FlipHorizontally);

        // Its top right corner is now where its top left one was, seen in a mirror.
        var corners = _tool.Overlay.Path!;
        Assert.True(corners[0].Y > corners[1].Y);
        Assert.NotEqual(turned, Read());

        _tool.Reorient(Reorientation.FlipHorizontally);
        Assert.Equal(turned, Read());
    }

    [Fact]
    public void AQuarterTurnOfATiltedBox_KeepsItsTilt()
    {
        StartWithTheBox();
        Turn(120);
        var turned = Read();

        StartWithTheBox();
        Turn(30);
        _tool.Reorient(Reorientation.RotateRightPerceptually);

        Assert.Equal(turned, Read());
    }

    [Fact]
    public void AfterAnotherTool_TheBoxIsStillTilted_WhileNothingHasChanged()
    {
        StartWithTheBox();
        Turn(30);
        var corners = _tool.Overlay.Path;
        _tool.Deactivate();

        _tool = new MoveTool(_context);
        Assert.Equal(corners, _tool.Overlay.Path);

        Turn(0);
        Assert.Equal(_box, Read());
    }

    [Fact]
    public void OnceSomethingElseIsSelected_TheBoxStandsUprightRoundIt()
    {
        StartWithTheBox();
        Turn(30);
        var turned = Read();

        TestTools.Select(_session, _boxSelected);

        Assert.Null(_tool.Overlay.Path);
        Assert.Equal(new CanvasPoint(9, 3), Knob.Anchor);
        Assert.Equal(turned, Read());
    }

    [Fact]
    public void WithNothingSelected_TheWholeLayerTurns()
    {
        Start(_box);

        Turn(90);

        Assert.Equal(1, History.UndoCount);
        Assert.Contains(Read(), row => row.Contains("+-----+", StringComparison.Ordinal));
        Assert.False(_session.Selection.IsEmpty);
    }

    [Fact]
    public void WordsFollowTheAngle_WhenRotatedTextSaysSo()
    {
        Start("·········", "·········", "··hello··", "·········", "·········");
        TestTools.Select(_session, "·········", "·········", "··#####··", "·········", "·········");
        Turn(90);
        Assert.Equal(["·········", "·········", "··hello··", "·········", "·········"], Read());

        FollowTheAngle();
        Turn(0);
        Turn(90);
        Assert.Equal(["····h····", "····e····", "····l····", "····l····", "····o····"], Read());
    }

    [Theory]
    [InlineData(false, "··hello··")]
    [InlineData(true, "····l····")]
    public void RotatedText_CountsForThePerceptualCommandsToo(bool follows, string middleRow)
    {
        Start("·········", "·········", "··hello··", "·········", "·········");
        TestTools.Select(_session, "·········", "·········", "··#####··", "·········", "·········");
        if (follows)
            FollowTheAngle();

        _tool.Reorient(Reorientation.RotateRightPerceptually);

        Assert.Equal(middleRow, Read()[2]);
    }

    [Fact]
    public void TextThatSticksOut_IsSelectedToo()
    {
        Start("·········", "·········", "··hello··", "·········", "·········");
        TestTools.Select(_session, "·········", "·········", "··#####··", "·········", "·········");

        Turn(60);

        Assert.Equal("··hello··", Read()[2]);
        Assert.Equal("··#####··", Selected()[2]);
    }

    [Fact]
    public void TheKnob_StandsOffTheSideTheArtsTopIsAt()
    {
        StartWithTheBox();
        Assert.Equal(new CanvasPoint(9, 3), Knob.Anchor);
        Assert.True(KnobPlace.Y < 3);

        Turn(90);
        Assert.Equal(Knob.Middle.Y, Knob.Anchor.Y);
        Assert.True(KnobPlace.X > Knob.Anchor.X);

        Turn(180);
        Assert.Equal(new CanvasPoint(9, 7), Knob.Anchor);
        Assert.True(KnobPlace.Y > 7);
    }

    [Fact]
    public void ThePointerOnTheKnob_FillsIt_AndTurnsTheCursor()
    {
        StartWithTheBox();
        var place = KnobPlace;
        var changes = 0;
        _tool.OverlayChanged += (_, _) => changes++;

        Assert.False(Knob.IsUnderPointer);
        Move(place);
        Assert.True(Knob.IsUnderPointer);
        Assert.Equal(1, changes);
        Assert.Equal(ToolCursor.Rotate, _tool.CursorAt(place.Cell));

        Move(new CanvasPoint(place.X + 2, place.Y));
        Assert.False(Knob.IsUnderPointer);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void TheHandlesOfATiltedBox_ShowTheCursorTheyPullAlong()
    {
        StartWithTheBox();
        Turn(45);
        var corners = _tool.Overlay.Path!;
        var top = Halfway(corners[0], corners[1]);

        Move(top);

        Assert.Equal(ToolCursor.TopRightCorner, _tool.CursorAt(top.Cell));
    }

    [Fact]
    public void OnALockedLayer_ThereIsNoKnob()
    {
        StartWithTheBox();
        var place = KnobPlace;
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));

        Assert.Null(_tool.Overlay.Knob);
        Move(place);
        Assert.Equal(ToolCursor.Normal, _tool.CursorAt(place.Cell));
    }

    [Fact]
    public void DuringADrag_ArrowsAndFlipsWait()
    {
        StartWithTheBox();
        Press(KnobPlace);
        Move(PointAt(30, CellWidthToHeight));
        var turned = Read();

        Assert.True(_tool.KeyPressed(ToolKey.Left, ToolModifiers.None));
        Assert.True(_tool.Reorient(Reorientation.FlipVertically));

        Assert.Equal(turned, Read());
    }

    private static CanvasPoint Halfway(CanvasPoint one, CanvasPoint other) =>
        new((one.X + other.X) / 2, (one.Y + other.Y) / 2);

    private static void AssertClose(CanvasPoint expected, CanvasPoint actual)
    {
        Assert.Equal(expected.X, actual.X, 0.01);
        Assert.Equal(expected.Y, actual.Y, 0.01);
    }

    private void StartWithTheBox()
    {
        Start(_box);
        TestTools.Select(_session, _boxSelected);
    }

    private void Start(params string[] art)
    {
        var document = Document.Create(new CanvasSize(art[0].Length, art.Length), "Layer", CharacterSet.Ascii);
        _session = new EditingSession(document, new FakeClock());
        TestCells.Paint(Layer, art);
        _context = TestTools.Context(_session, CellWidthToHeight, PlainLineInk.Font);
        _tool = new MoveTool(_context);
    }

    private void FollowTheAngle() =>
        _context.Settings.For(MoveOptions.Group).Set(MoveOptions.RotatedText, MoveOptions.FollowingText);

    private string[] Read() => TestCells.Read(Layer);

    private string[] ArtAlone() =>
        [.. Read().Where(row => row.Any(glyph => glyph != '·')).Select(row => row.Trim('·'))];

    private string[] Selected() => TestMasks.Describe(_session.Selection.Mask);

    // Drags the knob until the box's top points at an angle from straight up.
    private void Turn(double degrees, ToolModifiers modifiers = ToolModifiers.None)
    {
        Press(KnobPlace);
        var end = PointAt(degrees, modifiers.HasFlag(ToolModifiers.Alt) ? 1 : CellWidthToHeight);
        Move(end, modifiers);
        Release(end, modifiers);
    }

    private CanvasPoint PointAt(double degrees, double cellWidth)
    {
        var middle = Knob.Middle;
        var (sine, cosine) = Math.SinCos(degrees * Math.PI / 180);
        return new CanvasPoint(middle.X + 4 * sine / cellWidth, middle.Y - 4 * cosine);
    }

    private void Drag(CanvasPoint from, CanvasPoint to)
    {
        Press(from);
        Move(to);
        Release(to);
    }

    private void Press(CanvasPoint point) => _tool.PointerPressed(Input(point, ToolModifiers.None));

    private void Move(CanvasPoint point, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerMoved(Input(point, modifiers));

    private void Release(CanvasPoint point, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerReleased(Input(point, modifiers));

    private static ToolPointerInput Input(CanvasPoint point, ToolModifiers modifiers)
    {
        var cell = point.Cell;
        return new ToolPointerInput(cell, point.X - cell.X, point.Y - cell.Y, modifiers, MarkerReach: _reach);
    }
}
