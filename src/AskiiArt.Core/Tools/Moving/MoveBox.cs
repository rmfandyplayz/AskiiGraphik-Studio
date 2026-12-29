// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// The box that a move's cells are in, which its handles are on. It stands tilted while the cells are turned to an angle
/// (ADR 0097), and otherwise it's a rectangle of whole cells.
/// </summary>
/// <param name="Cells">The box as it'd be without the tilt, in whole cells. Its handles scale it as that.</param>
/// <param name="Placing">Where that rectangle's points are on the canvas.</param>
/// <param name="Turn">How the box is turned, quarter turns included, so the top of the art shows.</param>
/// <param name="Tilt">How far the box is off the nearest quarter turn, in degrees clockwise.</param>
internal readonly record struct MoveBox(CellRect Cells, ArtTransform Placing, BoxTurn Turn, double Tilt)
{
    /// <summary>Its middle.</summary>
    public CanvasPoint Middle => PointAt(0, 0);

    /// <summary>Whether its sides don't run along rows and columns.</summary>
    public bool IsTilted => Tilt != 0;

    /// <summary>Its corners, clockwise from the top left without the tilt.</summary>
    public CanvasPoint[] Corners => [PointAt(-1, -1), PointAt(1, -1), PointAt(1, 1), PointAt(-1, 1)];

    /// <summary>A box whose sides run along rows and columns, standing upright.</summary>
    public static MoveBox Upright(CellRect cells) => Along(cells, default);

    /// <summary>A box whose sides run along rows and columns, after <paramref name="turn"/>.</summary>
    public static MoveBox Along(CellRect cells, BoxTurn turn) =>
        new(cells, new ArtTransform(1, 0, 0, 1, 0, 0), turn, Tilt: 0);

    /// <summary>
    /// A point of the box, <paramref name="across"/> from -1 for its left side to 1 for its right one, and
    /// <paramref name="down"/> from -1 for its top to 1 for its bottom, without the tilt.
    /// </summary>
    public CanvasPoint PointAt(double across, double down) => Placing.Map(new CanvasPoint(
        Cells.X + (across + 1) * Cells.Width / 2, Cells.Y + (down + 1) * Cells.Height / 2));

    /// <summary>Where a point on the canvas is on <see cref="Cells"/>.</summary>
    public CanvasPoint ToCells(CanvasPoint point) => IsTilted ? Placing.Inverted().Map(point) : point;

    /// <summary>The smallest rectangle of cells beside <see cref="Cells"/> that holds the whole of an area.</summary>
    public CellRect ToCells(CellRect area)
    {
        if (!IsTilted)
            return area;

        var (left, top, right, bottom) = (area.Left, area.Top, area.Right, area.Bottom);
        CanvasPoint[] corners =
        [
            ToCells(new CanvasPoint(left, top)), ToCells(new CanvasPoint(right, top)),
            ToCells(new CanvasPoint(right, bottom)), ToCells(new CanvasPoint(left, bottom))
        ];
        return Around(corners);
    }

    /// <summary>The same box <paramref name="by"/> cells from here.</summary>
    public MoveBox Offset(CellPoint by) => this with
    {
        Cells = Cells.Offset(by),
        Placing = Placing with
        {
            MoveX = Placing.MoveX + by.X - Placing.XToX * by.X - Placing.YToX * by.Y,
            MoveY = Placing.MoveY + by.Y - Placing.XToY * by.X - Placing.YToY * by.Y
        }
    };

    /// <summary>The cells whose middles are in the box, as a run in each row that has any.</summary>
    public IEnumerable<(int Row, int Column, int Length)> RunsInRows()
    {
        var corners = Corners;
        var bounds = Around(corners);
        for (var row = bounds.Top; row < bounds.Bottom; row++)
        {
            var (from, to) = CrossingsAt(row + 0.5, corners);
            var column = (int)Math.Ceiling(from - 0.5);
            var length = (int)Math.Ceiling(to - 0.5) - column;
            if (from <= to && length > 0)
                yield return (row, column, length);
        }
    }

    // Where a flat line goes into the box and out of it, the other way round when it misses the box.
    private static (double From, double To) CrossingsAt(double y, CanvasPoint[] corners)
    {
        var (from, to) = (double.PositiveInfinity, double.NegativeInfinity);
        for (var index = 0; index < corners.Length; index++)
        {
            var (one, other) = (corners[index], corners[(index + 1) % corners.Length]);
            if (one.Y > y == other.Y > y)
                continue;

            var x = one.X + (other.X - one.X) * (y - one.Y) / (other.Y - one.Y);
            (from, to) = (Math.Min(from, x), Math.Max(to, x));
        }

        return (from, to);
    }

    private static CellRect Around(CanvasPoint[] points) => CellRect.FromEdges(
        (int)Math.Floor(points.Min(point => point.X)), (int)Math.Floor(points.Min(point => point.Y)),
        (int)Math.Ceiling(points.Max(point => point.X)), (int)Math.Ceiling(points.Max(point => point.Y)));
}
