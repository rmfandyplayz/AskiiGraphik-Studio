// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tests.Tools.Lines;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Hand;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tests.Tools;

/// <summary>Turns that keep the art's look (ADR 0093), in cells twice as tall as they're wide.</summary>
public sealed class LookKeptTurnTests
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

    private Layer Layer => _session.Document.ActiveFrame.Layers[0];

    [Fact]
    public void ATurn_DrawsTheSelectedCellsAgain_AboutTheirMiddle()
    {
        Start(_box);
        TestTools.Select(_session, _boxSelected);

        Apply(Reorientation.TurnRight);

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
        Assert.Equal(UndoStepNames.TurnRight, _session.History.GetStepNameKey(1));
    }

    [Fact]
    public void ALineAcross_StandsHalfAsManyRowsTall()
    {
        Start("······", "······", "-----·", "······", "······");
        TestTools.Select(_session, "······", "······", "####··", "······", "······");

        Apply(Reorientation.TurnLeft);

        Assert.Equal(["······", "··|···", "··|·-·", "······", "······"], Read());
        Assert.Equal(UndoStepNames.TurnLeft, _session.History.GetStepNameKey(1));
    }

    [Theory]
    [InlineData(Reorientation.TurnRight)]
    [InlineData(Reorientation.TurnLeft)]
    public void FourTurns_GiveTheArtBackExactly_AndTwoAreTheSameAsTurningTheCells(Reorientation change)
    {
        string[] art = ["··········", "···/\\·ab··", "··/__\\····", "··|··|·#%·", "··········", "··········"];
        Start(art);
        TestTools.Select(_session, _boxSelected);

        Apply(change);
        Apply(change);
        var halfway = Read();
        Apply(change);
        Apply(change);
        Assert.Equal(art, Read());

        Apply(Reorientation.TurnCellsRight);
        Apply(Reorientation.TurnCellsRight);
        Assert.Equal(halfway, Read());
    }

    [Fact]
    public void AFlipOfTurnedArt_KeepsItsLook_AndTurningCellsBack_GivesTheArtBack()
    {
        string[] art = ["······", "·->···", "······", "······"];
        Start(art);
        TestTools.Select(_session, "####··", "####··", "####··", "······");

        Apply(Reorientation.TurnRight);
        Apply(Reorientation.FlipVertically);
        Assert.Contains(Read(), row => row.Contains('^'));

        Apply(Reorientation.FlipVertically);
        Apply(Reorientation.TurnCellsLeft);
        Assert.Equal(art, Read());
    }

    [Fact]
    public void UndoAndRedo_FollowTheTurn()
    {
        Start("······", "······", "####··", "······", "······");
        TestTools.Select(_session, "······", "······", "####··", "······", "······");
        var before = Read();
        Apply(Reorientation.TurnRight);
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

        Apply(Reorientation.TurnRight);

        var mask = _session.Selection.Mask;
        Assert.False(mask.IsRectangle);

        // The long side at the top is on the right now, and what stuck out at the bottom left is at the top left.
        Assert.True(mask.Contains(new CellPoint(5, 3)));
        Assert.True(mask.Contains(new CellPoint(0, 1)));
        Assert.False(mask.Contains(new CellPoint(0, 3)));
    }

    [Fact]
    public void AToolThatFloatsNoCells_LandsTheTurnAtOnce()
    {
        Start(_box);
        TestTools.Select(_session, _boxSelected);

        Assert.True(CellFlips.Apply(_session, new HandTool(), Reorientation.TurnRight, 0.5, () => PlainLineInk.Font));

        Assert.Equal(2, _session.History.UndoCount);
        Assert.Equal('+', Layer.GetCell(new CellPoint(2, 1)).Glyph.Value);
    }

    private void Start(params string[] art)
    {
        _session = new EditingSession(
            Document.Create(new CanvasSize(art[0].Length, art.Length), "Layer", CharacterSet.Ascii), new FakeClock());
        TestCells.Paint(Layer, art);
        _tool = new MoveTool(TestTools.Context(_session, 0.5, PlainLineInk.Font));
    }

    private void Apply(Reorientation change) =>
        Assert.True(CellFlips.Apply(_session, _tool, change, 0.5, () => PlainLineInk.Font));

    private string[] Read() => TestCells.Read(Layer);
}
