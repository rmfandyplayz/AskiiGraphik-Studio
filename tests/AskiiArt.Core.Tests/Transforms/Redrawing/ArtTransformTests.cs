// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

public sealed class ArtTransformTests
{
    public static TheoryData<bool, int> Orientations { get; } = new()
    {
        { false, 0 }, { false, 1 }, { false, 2 }, { false, 3 }, { true, 0 }, { true, 1 }, { true, 2 }, { true, 3 }
    };

    [Theory]
    [MemberData(nameof(Orientations))]
    public void InSquareCells_AnOrientation_TakesCellsWhereMovingThemWould(bool isMirrored, int quarterTurns)
    {
        var orientation = new CellOrientation(isMirrored, quarterTurns);
        var (width, height) = orientation.SwapsSides ? (2, 5) : (5, 2);
        var transform = ArtTransform.Of(orientation, 0, new CanvasPoint(2.5, 1),
            new CanvasPoint(width / 2.0, height / 2.0), cellWidthToHeight: 1);

        for (var y = 0; y < 2; y++)
        {
            for (var x = 0; x < 5; x++)
            {
                Assert.Equal(orientation.Place(new CellPoint(x, y), 5, 2),
                    transform.Map(new CanvasPoint(x + 0.5, y + 0.5)).Cell);
            }
        }
    }

    [Fact]
    public void ATurn_GoesClockwise_AndKeepsLengthsAsTheyLook()
    {
        var transform = ArtTransform.Turned(default, default, 90, 1, cellWidthToHeight: 0.5);

        // Four cells across are as long as two down.
        Assert.Equal(new CanvasPoint(0, 2), transform.Map(new CanvasPoint(4, 0)));
        Assert.Equal(new CanvasPoint(-4, 0), transform.Map(new CanvasPoint(0, 2)));
    }

    [Fact]
    public void Inverted_TakesPointsBack()
    {
        var transform = ArtTransform.Turned(new CanvasPoint(3, 4), new CanvasPoint(-2, 7), 37, 1.6, 0.45);

        var back = transform.Inverted().Map(transform.Map(new CanvasPoint(10, -5)));

        Assert.Equal(10, back.X, 9);
        Assert.Equal(-5, back.Y, 9);
    }
}
