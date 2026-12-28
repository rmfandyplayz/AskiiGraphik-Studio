// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// Draws a move's cells again when moving them wouldn't do: when a quarter turn has to keep the art's look (ADR 0093),
/// and when the art is scaled (ADR 0096). The art goes about the same middle, in the box its pose says.
/// </summary>
internal static class CellRedrawer
{
    /// <summary>
    /// <paramref name="original"/>'s cells as large as <paramref name="pose"/> says, and turned as well if the turn
    /// keeps the look. Otherwise they're upright, to be flipped or turned cell for cell.
    /// </summary>
    public static FloatingCells Redraw(FloatingCells original, FloatingPose pose, ArtRedrawer redrawer)
    {
        var cellWidthToHeight = redrawer.CellWidthToHeight;
        var oldBox = original.Shape.Bounds;
        var newBox = pose.TurnsTheLook ? pose.BoxIn(cellWidthToHeight) : pose.UprightBoxIn(cellWidthToHeight);
        var orientation = pose.TurnsTheLook ? pose.Orientation : CellOrientation.Original;
        var turn = ArtTransform.Of(orientation, MiddleOf(oldBox), MiddleOf(newBox), cellWidthToHeight);
        if (pose.SetBox == oldBox)
        {
            PlacedCell[] turned = [.. redrawer.Redraw(original.Cells, turn)];
            return new FloatingCells(turned, ShapeFor(original.Shape, newBox, turn, turned, isScaled: false));
        }

        var (width, height) = SizeBeforeTurn(pose, newBox, cellWidthToHeight);
        PlacedCell[] cells =
            [.. redrawer.Scale(original.Cells, oldBox, width, height, turn, pose.RepeatsText)];
        var transform = turn.After(ArtTransform.Scaled(MiddleOf(oldBox), MiddleOf(oldBox), width / oldBox.Width,
            height / oldBox.Height));
        return new FloatingCells(cells, ShapeFor(original.Shape, newBox, transform, cells, isScaled: true));
    }

    // How large the art gets before the turn. When it was scaled on its side, that may be no whole number of cells.
    private static (double Width, double Height) SizeBeforeTurn(FloatingPose pose, CellRect newBox,
        double cellWidthToHeight)
    {
        if (pose.TurnsTheLook && pose.IsSetOnItsSide)
            return (newBox.Height / cellWidthToHeight, newBox.Width * cellWidthToHeight);

        var upright = pose.UprightBoxIn(cellWidthToHeight);
        return (upright.Width, upright.Height);
    }

    private static CanvasPoint MiddleOf(CellRect box) => new(box.X + box.Width / 2.0, box.Y + box.Height / 2.0);

    // A rectangle stays one. Any other shape is redrawn spot by spot, and scaled as an area. Either takes in every
    // redrawn cell, since a word that stays upright, or keeps its size, can be wider than what it was in.
    private static SelectionMask ShapeFor(SelectionMask shape, CellRect newBox, ArtTransform transform,
        PlacedCell[] cells, bool isScaled)
    {
        CellPoint[] taken = [.. cells.Select(cell => cell.Point)];
        if (!shape.IsRectangle)
        {
            var points = PointsOf(shape);
            taken = [.. taken, .. SpotRedrawer.Redraw(points, transform, isScaled ? points : null).Keys];
        }

        // A shape with gaps can shrink to nothing, and then the box stands for it.
        var isRectangle = shape.IsRectangle || taken.Length == 0;
        var box = CellRect.Around(taken);
        if (isRectangle)
            box = box.Union(newBox);

        var builder = SelectionMaskBuilder.Within(shape.CanvasSize, box);
        if (isRectangle)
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

    private static HashSet<CellPoint> PointsOf(SelectionMask shape)
    {
        var points = new HashSet<CellPoint>();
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
