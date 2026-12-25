// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Finds which old cell each new one shows when cells are turned or scaled spot by spot: the one its middle comes from.
/// What was one cell thick stays one cell thick, so a lone character neither disappears nor repeats, and a row of
/// <c>#</c> stays a thin bar.
/// </summary>
internal static class SpotRedrawer
{
    // Allows for rounding where a new cell's middle comes from exactly between two old cells.
    private const double Tolerance = 1e-9;

    /// <summary>
    /// The new cells that show one of <paramref name="cells"/> once <paramref name="transform"/> has taken them, each
    /// with the one it shows.
    /// </summary>
    public static Dictionary<CellPoint, CellPoint> Redraw(IReadOnlyCollection<CellPoint> cells, ArtTransform transform)
    {
        if (cells.Count == 0)
            return [];

        var taken = cells.ToHashSet();
        var back = transform.Inverted();
        var thinAcross = 0.5 / Math.Max(Math.Abs(transform.XToX), Math.Abs(transform.XToY));
        var thinDown = 0.5 / Math.Max(Math.Abs(transform.YToX), Math.Abs(transform.YToY));
        var nearest = new Dictionary<CellPoint, (CellPoint Cell, double Distance)>();
        foreach (var cell in cells)
        {
            var reachAcross = HasBeside(cell, 1, 0) ? 0.5 : thinAcross;
            var reachDown = HasBeside(cell, 0, 1) ? 0.5 : thinDown;
            var middle = new CanvasPoint(cell.X + 0.5, cell.Y + 0.5);
            foreach (var point in CellsAround(middle, reachAcross, reachDown, transform))
            {
                var from = back.Map(new CanvasPoint(point.X + 0.5, point.Y + 0.5));
                var across = (from.X - middle.X) / reachAcross;
                var down = (from.Y - middle.Y) / reachDown;
                if (!IsWithin(across) || !IsWithin(down))
                    continue;

                var distance = Math.Max(Math.Abs(across), Math.Abs(down));
                if (!nearest.TryGetValue(point, out var other) || distance < other.Distance)
                    nearest[point] = (cell, distance);
            }
        }

        return nearest.ToDictionary(entry => entry.Key, entry => entry.Value.Cell);

        bool HasBeside(CellPoint cell, int x, int y) =>
            taken.Contains(new CellPoint(cell.X - x, cell.Y - y)) ||
            taken.Contains(new CellPoint(cell.X + x, cell.Y + y));
    }

    // One side counts and the other doesn't, so a middle exactly between two cells is in one of them.
    private static bool IsWithin(double distance) => distance is >= -1 - Tolerance and < 1 - Tolerance;

    // The new cells a spot might reach.
    private static IEnumerable<CellPoint> CellsAround(CanvasPoint middle, double reachAcross, double reachDown,
        ArtTransform transform)
    {
        var to = transform.Map(middle);
        var across = Math.Abs(transform.XToX) * reachAcross + Math.Abs(transform.YToX) * reachDown;
        var down = Math.Abs(transform.XToY) * reachAcross + Math.Abs(transform.YToY) * reachDown;
        for (var y = (int)Math.Floor(to.Y - down); y <= Math.Floor(to.Y + down); y++)
        {
            for (var x = (int)Math.Floor(to.X - across); x <= Math.Floor(to.X + across); x++)
                yield return new CellPoint(x, y);
        }
    }
}
