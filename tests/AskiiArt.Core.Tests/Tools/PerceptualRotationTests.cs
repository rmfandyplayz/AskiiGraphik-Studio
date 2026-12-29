// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Tests.Tools.Lines;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Hand;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Tools.Selecting;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tests.Tools;

/// <summary>Turns that keep the art's look (ADR 0093), mostly in cells twice as tall as they're wide.</summary>
public sealed class PerceptualRotationTests
{
    private static readonly string[] _box =
    [
        "··········",
        "·+------+·",
        "·|······|·",
        "·|······|·",
        "·+------+·",
        "··········"
    ];

    private static readonly string[] _boxSelected =
        ["··········", "·########·", "·########·", "·########·", "·########·", "··········"];

    private EditingSession _session = null!;
    private ITool _tool = null!;
    private double _cellWidthToHeight;

    private Layer Layer => _session.Document.ActiveFrame.Layers[0];

    [Fact]
    public void ATurn_DrawsTheSelectedCellsAgain_AboutTheirMiddle()
    {
        Start(_box);
        TestTools.Select(_session, _boxSelected);

        Apply(Reorientation.RotateRightPerceptually);

        // Its sides were three rows apart, which look as far apart as six columns.
        Assert.Equal(
            [
                "··········",
                "··+-----+·",
                "··|·····|·",
                "··|·····|·",
                "··+-----+·",
                "··········"
            ], Read());
        Assert.Equal(new CellRect(1, 1, 8, 4), _session.Selection.Mask.Bounds);
        Assert.Equal(UndoStepNames.RotateRightPerceptually, _session.History.GetStepNameKey(1));
    }

    [Fact]
    public void ALineAcross_StandsHalfAsManyRowsTall()
    {
        Start("······", "······", "-----·", "······", "······");
        TestTools.Select(_session, "······", "······", "####··", "······", "······");

        Apply(Reorientation.RotateLeftPerceptually);

        Assert.Equal(["······", "··|···", "··|·-·", "······", "······"], Read());
        Assert.Equal(UndoStepNames.RotateLeftPerceptually, _session.History.GetStepNameKey(1));
    }

    [Theory]
    [InlineData(Reorientation.RotateRightPerceptually)]
    [InlineData(Reorientation.RotateLeftPerceptually)]
    public void FourTurns_GiveTheArtBackExactly_AndTwoAreTheSameAsTurningTheCells(Reorientation change)
    {
        string[] art = ["··········", "···/\\·····", "··/__\\····", "··|··|·#%·", "··········", "··········"];
        Start(art);
        TestTools.Select(_session, _boxSelected);

        Apply(change);
        Apply(change);
        var halfway = Read();
        Apply(change);
        Apply(change);
        Assert.Equal(art, Read());

        Apply(Reorientation.RotateRightMathematically);
        Apply(Reorientation.RotateRightMathematically);
        Assert.Equal(halfway, Read());
    }

    [Fact]
    public void TwoTurns_KeepAWordReadable_WhereTurningTheCellsTwiceReversesIt()
    {
        Start("··········", "···hello··", "··········", "··········", "··········", "··········");
        TestTools.Select(_session, _boxSelected);

        Apply(Reorientation.RotateRightPerceptually);
        Apply(Reorientation.RotateRightPerceptually);
        Assert.Contains(Read(), row => row.Contains("hello", StringComparison.Ordinal));

        Apply(Reorientation.RotateRightPerceptually);
        Apply(Reorientation.RotateRightPerceptually);
        Assert.Equal("···hello··", Read()[1]);

        Apply(Reorientation.RotateRightMathematically);
        Apply(Reorientation.RotateRightMathematically);
        Assert.Contains(Read(), row => row.Contains("olleh", StringComparison.Ordinal));
    }

    [Fact]
    public void AFlipOfTurnedArt_KeepsItsLook_AndTurningCellsBack_GivesTheArtBack()
    {
        string[] art = ["······", "·->···", "······", "······"];
        Start(art);
        TestTools.Select(_session, "####··", "####··", "####··", "······");

        Apply(Reorientation.RotateRightPerceptually);
        Apply(Reorientation.FlipVertically);
        Assert.Contains(Read(), row => row.Contains('^'));

        Apply(Reorientation.FlipVertically);
        Apply(Reorientation.RotateLeftMathematically);
        Assert.Equal(art, Read());
    }

    [Fact]
    public void UndoAndRedo_FollowTheTurn()
    {
        Start("······", "······", "####··", "······", "······");
        TestTools.Select(_session, "······", "······", "####··", "······", "······");
        var before = Read();
        Apply(Reorientation.RotateRightPerceptually);
        var after = Read();

        _session.History.Undo();
        Assert.Equal(before, Read());

        _session.History.Redo();
        Assert.Equal(after, Read());
    }

    [Fact]
    public void AShapedSelection_TurnsWithItsCells()
    {
        Start("······", "······", "······", "······", "······", "······");
        TestTools.Select(_session, "······", "######", "######", "##····", "##····", "······");

        Apply(Reorientation.RotateRightPerceptually);

        var mask = _session.Selection.Mask;
        Assert.False(mask.IsRectangle);

        // The long side at the top is on the right now, and what stuck out at the bottom left is at the top left.
        Assert.True(mask.Contains(new CellPoint(5, 3)));
        Assert.True(mask.Contains(new CellPoint(0, 1)));
        Assert.False(mask.Contains(new CellPoint(0, 3)));
    }

    [Theory]
    [InlineData(Reorientation.RotateRightPerceptually)]
    [InlineData(Reorientation.RotateLeftPerceptually)]
    public void InAToolThatMovesNoCells_FourTurnsGiveTheArtBack_AndLeaveTheArtAroundIt(Reorientation change)
    {
        string[] art = ["xxxxxxxxxx", "x··/\\·abxx", "x·/__\\··xx", "x·|··|#%xx", "x·······xx", "xxxxxxxxxx"];
        Start(art);
        TestTools.Select(_session, "··········", "·#######··", "·#######··", "·#######··", "·#######··", "··········");
        var selected = _session.Selection.Mask;
        _tool = new HandTool();

        for (var round = 0; round < 3; round++)
        {
            for (var turn = 0; turn < 4; turn++)
                Apply(change);

            Assert.Equal(art, Read());
            Assert.Equal(selected, _session.Selection.Mask);
        }
    }

    [Fact]
    public void SwitchingToolsBetweenTurns_ChangesNothingAboutThem()
    {
        string[] art = ["··········", "···/\\·ab··", "··/__\\····", "··|··|·#%·", "x········x", "xxxxxxxxxx"];
        Start(art);
        TestTools.Select(_session, _boxSelected);
        Apply(Reorientation.RotateRightPerceptually);
        var once = Read();

        for (var turn = 1; turn <= 8; turn++)
        {
            _tool.Deactivate();
            var context = TestTools.Context(_session, 0.5, PlainLineInk.Font);
            _tool = (turn % 3) switch
            {
                0 => new MoveTool(context),
                1 => new HandTool(),
                _ => new RectangleSelectTool(context)
            };
            Apply(Reorientation.RotateRightPerceptually);
            if (turn % 4 == 0)
                Assert.Equal(once, Read());

            if (turn % 4 == 3)
                Assert.Equal(art, Read());
        }
    }

    [Theory]
    [InlineData(8, 4, 9, 4)]
    [InlineData(11, 6, 13, 5)]
    [InlineData(13, 5, 11, 6)]
    [InlineData(1, 1, 2, 1)]
    [InlineData(3, 1, 2, 2)]
    public void ATurnedBox_HasRoomForItsArt_AndHardlyMore(int width, int height, int turnedWidth, int turnedHeight)
    {
        Start(0.4545, [.. Enumerable.Repeat(new string('·', 20), 12)]);
        var box = new CellRect(4, 3, width, height);
        _session.History.Execute(new SetSelectionCommand(_session.Selection,
            SelectionMask.Rectangle(_session.Document.CanvasSize, box), UndoStepNames.RectangleSelect));

        Apply(Reorientation.RotateRightPerceptually);

        Assert.Equal((turnedWidth, turnedHeight),
            (_session.Selection.Mask.Bounds.Width, _session.Selection.Mask.Bounds.Height));
    }

    private void Start(params string[] art) => Start(0.5, art);

    private void Start(double cellWidthToHeight, string[] art)
    {
        _cellWidthToHeight = cellWidthToHeight;
        _session = new EditingSession(
            Document.Create(new CanvasSize(art[0].Length, art.Length), "Layer", CharacterSet.Ascii), new FakeClock());
        TestCells.Paint(Layer, art);
        _tool = new MoveTool(TestTools.Context(_session, cellWidthToHeight, PlainLineInk.Font));
    }

    private void Apply(Reorientation change) =>
        Assert.True(CellFlips.Apply(TestTools.Context(_session, _cellWidthToHeight, PlainLineInk.Font), _tool,
            change));

    private string[] Read() => TestCells.Read(Layer);
}
