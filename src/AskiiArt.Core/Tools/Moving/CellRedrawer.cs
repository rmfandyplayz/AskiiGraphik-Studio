// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// Draws a move's cells again when moving them wouldn't do: when a turn has to keep the art's look (ADR 0093), or isn't a
/// quarter turn (ADR 0097), and when the art is scaled (ADR 0096). The art goes in the box its pose says.
/// </summary>
internal static class CellRedrawer
{
    /// <summary>
    /// <paramref name="original"/>'s cells as large as <paramref name="pose"/> says, and turned as well if the pose says
    /// that's done in one go. Otherwise they're upright, to be flipped or turned cell for cell.
    /// </summary>
    public static FloatingCells Redraw(FloatingCells original, FloatingPose pose, ArtRedrawer redrawer)
    {
        var oldBox = original.Shape.Bounds;
        var middle = FloatingPose.MiddleOf(oldBox);
        var cellWidth = BoxTurn.CellWidthFor(pose.KeepsLook, redrawer.CellWidthToHeight);
        var (newBox, turn, text) = (MoveBox.Upright(pose.UprightBox), default(ArtTransform), pose.Text);
        if (pose.IsDrawnTurned)
        {
            newBox = pose.PlacedIn(redrawer.CellWidthToHeight);
            turn = ArtTransform.Of(pose.Orientation, pose.Tilt, middle, newBox.Middle, cellWidth);
        }
        else
        {
            turn = ArtTransform.Scaled(middle, newBox.Middle, 1, 1);
            text = text with { IsUpright = true };
        }

        if (!pose.IsScaled(oldBox))
        {
            PlacedCell[] turned = [.. redrawer.Redraw(original.Cells, turn, text.IsUpright)];
            return new FloatingCells(turned,
                ShapeFor(original.Shape, newBox, turn, turned, isScaled: false, IsRoomy(pose.UprightSize)));
        }

        // Art that was scaled on its side may be no whole number of cells large before the turn.
        var (width, height) = pose.IsDrawnTurned
            ? pose.UprightSize
            : (pose.UprightBox.Width, pose.UprightBox.Height);
        PlacedCell[] cells = [.. redrawer.Scale(original.Cells, oldBox, width, height, turn, text)];
        var transform = turn.After(ArtTransform.Scaled(middle, middle, width / oldBox.Width, height / oldBox.Height));
        return new FloatingCells(cells,
            ShapeFor(original.Shape, newBox, transform, cells, isScaled: true, IsRoomy((width, height))));

        // Whether a box has a cell's middle in every row and column it goes through once it's tilted, near enough.
        bool IsRoomy((double Width, double Height) size) =>
            Math.Min(size.Width * cellWidth, size.Height) >= Math.Max(1, cellWidth);
    }

    // A rectangle stays one unless it's tilted, when it's the cells whose middles are in it. Any other shape is redrawn
    // spot by spot, as is a tilted box too thin for that, and scaled as an area. Each takes in every redrawn cell, since
    // a word that stays upright in a turn can be wider than what it was in.
    private static SelectionMask ShapeFor(SelectionMask shape, MoveBox newBox, ArtTransform transform,
        PlacedCell[] cells, bool isScaled, bool isRoomy)
    {
        List<CellPoint> taken = [.. cells.Select(cell => cell.Point)];
        if (shape.IsRectangle && !newBox.IsTilted)
            return RectangleAround(shape, CellRect.Around(taken).Union(newBox.Cells));

        if (shape.IsRectangle && isRoomy)
        {
            foreach (var (row, column, length) in newBox.RunsInRows())
                taken.AddRange(Enumerable.Range(column, length).Select(x => new CellPoint(x, row)));
        }
        else
        {
            var points = PointsOf(shape);
            taken.AddRange(SpotRedrawer.Redraw(points, transform, isScaled ? points : null).Keys);
        }

        // A shape with gaps can shrink to nothing, and then the box stands for it.
        if (taken.Count == 0)
            return RectangleAround(shape, newBox.IsTilted ? CellRect.FromPoint(newBox.Middle.Cell) : newBox.Cells);

        var builder = SelectionMaskBuilder.Within(shape.CanvasSize, CellRect.Around(taken));
        foreach (var point in taken)
            builder.Add(point);

        return builder.Build();
    }

    private static SelectionMask RectangleAround(SelectionMask shape, CellRect box)
    {
        var builder = SelectionMaskBuilder.Within(shape.CanvasSize, box);
        for (var row = box.Top; row < box.Bottom; row++)
            builder.AddRun(row, box.Left, box.Width);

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
