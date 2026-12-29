// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Lays a text out along the angle its art is turned to (ADR 0097). The letters stay upright and each has a cell of its
/// own: one per column, on the row where the slope is by then, or one per row once the slope is steeper than a cell down
/// for each cell across. That makes the text longer than it was on screen, but it never loses a letter or has a gap.
/// </summary>
internal static class SlantedText
{
    /// <summary>Where the cells of <paramref name="text"/> go, about <paramref name="middle"/>.</summary>
    /// <param name="text">The text's cells, in rows as it reads.</param>
    /// <param name="transform">Where the art goes, which says which way the text runs.</param>
    /// <param name="scaleDown">
    /// How much of the distance between two rows of the text is due to the art having got taller, since the rows keep
    /// theirs.
    /// </param>
    /// <param name="middle">Where the text's middle goes.</param>
    public static Dictionary<CellPoint, CellPoint> LayOut(IReadOnlyCollection<CellPoint> text, ArtTransform transform,
        double scaleDown, CanvasPoint middle)
    {
        var box = CellRect.Around(text);
        var isFlat = Math.Abs(transform.XToX) >= Math.Abs(transform.XToY);
        var longest = isFlat ? Math.Abs(transform.XToX) : Math.Abs(transform.XToY);
        var (across, down) = (transform.XToX / longest, transform.XToY / longest);

        // How far the next row of the text is from this one in the same column, or in the same row when it's steep. In
        // whole cells, so the rows run side by side and never get in each other's way.
        var gap = isFlat
            ? transform.YToY - transform.YToX / across * down
            : transform.YToX - transform.YToY / down * across;
        var apart = Math.Sign(gap) * Math.Max(1, Math.Round(Math.Abs(gap / scaleDown), MidpointRounding.AwayFromZero));
        var cells = new Dictionary<CellPoint, CellPoint>();
        foreach (var cell in text)
        {
            var along = cell.X - box.X - (box.Width - 1) / 2.0;
            var beside = (cell.Y - box.Y - (box.Height - 1) / 2.0) * apart;
            var x = middle.X + along * across + (isFlat ? 0 : beside);
            var y = middle.Y + along * down + (isFlat ? beside : 0);
            cells.Add(cell, new CanvasPoint(x, y).Cell);
        }

        return cells;
    }
}
