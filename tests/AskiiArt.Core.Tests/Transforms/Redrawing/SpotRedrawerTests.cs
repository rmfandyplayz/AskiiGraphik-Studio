// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

public sealed class SpotRedrawerTests
{
    [Fact]
    public void AFullArea_HasNoHoles_WhicheverWayItsTurned()
    {
        CellPoint[] cells = [.. Enumerable.Range(0, 200).Select(index => new CellPoint(index % 20, index / 20))];
        for (var degrees = 0; degrees < 360; degrees += 15)
        {
            var transform = ArtTransform.Turned(new CanvasPoint(10, 5), new CanvasPoint(10, 5), degrees, 1, 0.5);

            var drawn = SpotRedrawer.Redraw(cells, transform);

            foreach (var row in drawn.Keys.GroupBy(cell => cell.Y))
                Assert.Equal(row.Max(cell => cell.X) - row.Min(cell => cell.X) + 1, row.Count());
        }
    }

    [Fact]
    public void AThinRow_StaysOneCellThick_AndALoneCellSingle()
    {
        var transform = ArtTransform.Turned(default, default, 0, 3, 0.5);

        var row = SpotRedrawer.Redraw([new CellPoint(0, 0), new CellPoint(1, 0), new CellPoint(2, 0)], transform);
        var lone = SpotRedrawer.Redraw([new CellPoint(4, 4)], transform);

        Assert.Single(row.Keys.Select(cell => cell.Y).Distinct());
        Assert.Equal(9, row.Count);
        Assert.Single(lone);
    }

    [Fact]
    public void AnArea_IsAsThickAsItComesOut_ButNeverThinnerThanACell()
    {
        HashSet<CellPoint> area = [new(0, 0), new(1, 0)];

        var grown = SpotRedrawer.Redraw(area, ArtTransform.Turned(default, default, 0, 3, 0.5), area);
        var shrunk = SpotRedrawer.Redraw(area, ArtTransform.Turned(default, default, 0, 0.4, 0.5), area);

        Assert.Equal(18, grown.Count);
        Assert.Equal(new CellPoint(1, 0), grown[new CellPoint(5, 2)]);
        Assert.Single(shrunk);
    }
}
