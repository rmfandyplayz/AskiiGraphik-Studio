// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// Turns a move's cells by a quarter so that the art keeps its look (ADR 0093): the box they fill gets the size that
/// looks like the old one turned, about the same middle, and the art is drawn again in it.
/// </summary>
internal static class CellRedrawer
{
    // How much of a cell a box may stick out by without getting another row or column for it. With less, a selection
    // that's turned afresh again and again would grow each time. With half, a small one would lose room for its art.
    private const double Spare = 1.0 / 3;

    /// <summary>
    /// <paramref name="original"/>'s cells, standing as <paramref name="orientation"/> says, which swaps their sides.
    /// </summary>
    public static FloatingCells Redraw(FloatingCells original, CellOrientation orientation, ArtRedrawer redrawer)
    {
        var oldBox = original.Shape.Bounds;
        var newBox = BoxFor(oldBox, redrawer.CellWidthToHeight);
        var transform = ArtTransform.Of(orientation, MiddleOf(oldBox), MiddleOf(newBox), redrawer.CellWidthToHeight);
        PlacedCell[] cells = [.. redrawer.Redraw(original.Cells, transform)];
        return new FloatingCells(orientation, KeepsLook: true, cells, ShapeFor(original.Shape, newBox, transform, cells));
    }

    // Half a cell left over goes the same way for every box of this size here, so turning on and back returns to it.
    private static CellRect BoxFor(CellRect box, double cellWidthToHeight)
    {
        var width = WholeSize(box.Height / cellWidthToHeight);
        var height = WholeSize(box.Width * cellWidthToHeight);
        return new CellRect(
            (int)Math.Floor(box.X + (box.Width - width) / 2.0),
            (int)Math.Floor(box.Y + (box.Height - height) / 2.0),
            width, height);
    }

    private static int WholeSize(double size) => Math.Max(1, (int)Math.Ceiling(size - Spare));

    private static CanvasPoint MiddleOf(CellRect box) => new(box.X + box.Width / 2.0, box.Y + box.Height / 2.0);

    // A rectangle stays one. Any other shape is turned spot by spot. Either takes in every redrawn cell, since a word
    // that stays upright can be wider than what it was in.
    private static SelectionMask ShapeFor(SelectionMask shape, CellRect newBox, ArtTransform transform,
        PlacedCell[] cells)
    {
        CellPoint[] taken = [.. cells.Select(cell => cell.Point)];
        if (!shape.IsRectangle)
            taken = [.. taken, .. SpotRedrawer.Redraw(PointsOf(shape), transform).Keys];

        var box = CellRect.Around(taken);
        if (shape.IsRectangle)
            box = box.Union(newBox);

        var builder = SelectionMaskBuilder.Within(shape.CanvasSize, box);
        if (shape.IsRectangle)
        {
            for (var row = box.Top; row < box.Bottom; row++)
                builder.AddRun(row, box.Left, box.Width);
        }
        else
        {
            foreach (var point in taken)
                builder.Add(point);
        }

        return builder.Build();
    }

    private static List<CellPoint> PointsOf(SelectionMask shape)
    {
        var points = new List<CellPoint>();
        for (var row = shape.Bounds.Top; row < shape.Bounds.Bottom; row++)
        {
            foreach (var (column, length) in shape.RunsInRow(row))
            {
                for (var x = column; x < column + length; x++)
                    points.Add(new CellPoint(x, row));
            }
        }

        return points;
    }
}
