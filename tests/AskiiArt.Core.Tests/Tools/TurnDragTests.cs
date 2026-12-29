// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Moving;

namespace AskiiArt.Core.Tests.Tools;

/// <summary>What the pointer makes of a drag of the knob (ADR 0097), about a middle at (10, 10).</summary>
public sealed class TurnDragTests
{
    private const double HalfAsWide = 0.5;

    private static readonly CanvasPoint _middle = new(10, 10);
    private static readonly CanvasPoint _above = new(10, 6);

    // Two columns look as long as one row, so (18, 6) looks like 45° from (10, 10).
    [Theory]
    [InlineData(18, 6, 45)]
    [InlineData(18, 10, 90)]
    [InlineData(18, 14, 135)]
    [InlineData(10, 14, 180)]
    [InlineData(2, 14, -135)]
    [InlineData(2, 10, -90)]
    [InlineData(10, 2, 0)]
    public void TheBox_TurnsAsFarAsThePointerGoesRound_OnScreen(double x, double y, double degrees)
    {
        Assert.Equal(new BoxTurn(degrees, KeepsLook: true), TurnTo(x, y, ToolModifiers.None));
    }

    [Theory]
    [InlineData(14, 6, 45)]
    [InlineData(18, 6, 63)]
    [InlineData(18, 10, 90)]
    public void WithAlt_AnglesAreReckonedInSquareCells(double x, double y, double degrees)
    {
        Assert.Equal(new BoxTurn(degrees, KeepsLook: false), TurnTo(x, y, ToolModifiers.Alt));
    }

    [Theory]
    [InlineData(ToolModifiers.None, 27)]
    [InlineData(ToolModifiers.Shift, 30)]
    [InlineData(ToolModifiers.Command, 45)]
    [InlineData(ToolModifiers.Command | ToolModifiers.Shift, 45)]
    public void ShiftKeepsToEvery15Degrees_AndCtrlToEvery45(ToolModifiers modifiers, double degrees)
    {
        Assert.Equal(new BoxTurn(degrees, KeepsLook: true), TurnTo(14, 6, modifiers));
    }

    // The last two places look like 53° and 63°, which would be 69° and 76° in square cells.
    [Theory]
    [InlineData(18, 6, ToolModifiers.Shift, 45)]
    [InlineData(18, 6, ToolModifiers.Command, 45)]
    [InlineData(18, 7, ToolModifiers.Shift, 60)]
    [InlineData(18, 7, ToolModifiers.Command, 45)]
    [InlineData(18, 8, ToolModifiers.Shift, 60)]
    public void WithAltToo_ItsTheSameStep_InSquareCells(double x, double y, ToolModifiers modifiers, double degrees)
    {
        Assert.Equal(new BoxTurn(degrees, KeepsLook: true), TurnTo(x, y, modifiers));
        Assert.Equal(new BoxTurn(degrees, KeepsLook: false), TurnTo(x, y, modifiers | ToolModifiers.Alt));
    }

    [Fact]
    public void Steps_AreCountedFromUpright_NotFromWhereTheDragFoundTheBox()
    {
        var drag = new TurnDrag(_middle, _above, new BoxTurn(20, KeepsLook: true), HalfAsWide);

        Assert.Equal(new BoxTurn(15, KeepsLook: true), drag.TurnAt(_above, ToolModifiers.Shift));
        Assert.Equal(new BoxTurn(65, KeepsLook: true), drag.TurnAt(new CanvasPoint(18, 6), ToolModifiers.None));
    }

    [Fact]
    public void WherePressed_WithNoKeys_NothingIsTurned()
    {
        Assert.Null(TurnTo(_above.X, _above.Y, ToolModifiers.None));
    }

    // At 45° in square cells the top looks 27° off straight up, so that's where it stays without Alt. Steps keep to the
    // angle itself.
    [Fact]
    public void AChangeOfKind_LeavesTheTopPointingTheSameWayOnScreen_UnlessItsInSteps()
    {
        var place = new CanvasPoint(14, 6);
        var drag = new TurnDrag(_middle, place, new BoxTurn(45, KeepsLook: false), HalfAsWide);

        Assert.Equal(new BoxTurn(45, KeepsLook: false), drag.TurnAt(place, ToolModifiers.Alt));
        Assert.Equal(new BoxTurn(27, KeepsLook: true), drag.TurnAt(new CanvasPoint(12, 8), ToolModifiers.None));
        Assert.Equal(new BoxTurn(45, KeepsLook: true), drag.TurnAt(place, ToolModifiers.Shift));
        Assert.Equal(new BoxTurn(45, KeepsLook: false),
            drag.TurnAt(place, ToolModifiers.Shift | ToolModifiers.Alt));
    }

    private static BoxTurn? TurnTo(double x, double y, ToolModifiers modifiers) =>
        new TurnDrag(_middle, _above, default(BoxTurn) with { KeepsLook = true }, HalfAsWide)
            .TurnAt(new CanvasPoint(x, y), modifiers);
}
