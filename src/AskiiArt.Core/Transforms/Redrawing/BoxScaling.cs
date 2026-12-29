// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Works out where the points of some art go when its box is scaled, so that what's at the box's edges stays at them. A
/// line is one character thick at any size, and runs through the middle of its cells, half a cell from an edge it's
/// along. That half has to stay half a cell while the rest is scaled, or a box drawn right along the edges would come
/// away from them. What reaches all the way to an edge, such as shading or a slope's end, is scaled with the box.
/// </summary>
/// <param name="box">The box the art is in.</param>
/// <param name="width">How wide the box gets, in cells as wide as the old ones, before the turn.</param>
/// <param name="height">How tall the box gets, before the turn.</param>
/// <param name="turn">What happens to the art once it's scaled about the box's middle.</param>
internal sealed class BoxScaling(CellRect box, double width, double height, ArtTransform turn)
{
    // Less than this between the margins is nothing but rounding.
    private const double Least = 1e-6;

    // How far from each edge the art's nearest point is, up to half a cell.
    private double _left = 0.5;
    private double _top = 0.5;
    private double _right = 0.5;
    private double _bottom = 0.5;

    /// <summary>Notes a point of a line.</summary>
    public void Reach(CanvasPoint point)
    {
        _left = Math.Clamp(point.X - box.Left, 0, _left);
        _right = Math.Clamp(box.Right - point.X, 0, _right);
        _top = Math.Clamp(point.Y - box.Top, 0, _top);
        _bottom = Math.Clamp(box.Bottom - point.Y, 0, _bottom);
    }

    /// <summary>Notes cells that are scaled as a whole.</summary>
    public void ReachAll(IEnumerable<CellPoint> cells)
    {
        foreach (var (x, y) in cells)
        {
            Reach(new CanvasPoint(x, y));
            Reach(new CanvasPoint(x + 1, y + 1));
        }
    }

    /// <summary>
    /// Notes cells that <see cref="SpotRedrawer"/> redraws, where one with none beside it stays one cell thick.
    /// </summary>
    public void ReachSpots(IReadOnlyCollection<CellPoint> cells)
    {
        var all = cells.ToHashSet();
        foreach (var (x, y) in cells)
        {
            var across = Holds(x - 1, y) || Holds(x + 1, y) ? 0.5 : 0;
            var down = Holds(x, y - 1) || Holds(x, y + 1) ? 0.5 : 0;
            Reach(new CanvasPoint(x + 0.5 - across, y + 0.5 - down));
            Reach(new CanvasPoint(x + 0.5 + across, y + 0.5 + down));
        }

        bool Holds(int x, int y) => all.Contains(new CellPoint(x, y));
    }

    /// <summary>
    /// Where the points noted so far go, and everything between them, before the turn. It only scales and moves.
    /// </summary>
    public ArtTransform ToScaling()
    {
        // How much of the box, before the turn, one of the new cells takes up along its width and its height.
        var cellAcross = 1 / Math.Max(Math.Abs(turn.XToX), Math.Abs(turn.XToY));
        var cellDown = 1 / Math.Max(Math.Abs(turn.YToX), Math.Abs(turn.YToY));
        var newLeft = box.X + (box.Width - width) / 2;
        var newTop = box.Y + (box.Height - height) / 2;
        var (xToX, moveX) = Scale(box.X, box.Width, newLeft, width, _left, _right, cellAcross);
        var (yToY, moveY) = Scale(box.Y, box.Height, newTop, height, _top, _bottom, cellDown);
        return new ArtTransform(xToX, 0, 0, yToY, moveX, moveY);
    }

    // Takes what's between the two margins to what's between them in the new box, where they're as many cells wide.
    private static (double Scale, double Move) Scale(double start, double size, double newStart, double newSize,
        double before, double after, double cell)
    {
        var inside = size - before - after;
        var newInside = newSize - (before + after) * cell;
        if (inside < Least || newInside < Least)
        {
            var even = newSize / size;
            return (even, newStart - start * even);
        }

        var scale = newInside / inside;
        return (scale, newStart + before * cell - (start + before) * scale);
    }
}
