// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Tells the painted cells that are redrawn on their own, as areas, from backgrounds that go where their characters do,
/// such as that of a line, or of text that keeps its size.
/// </summary>
internal static class PaintedAreas
{
    private static readonly Rune _space = new(' ');

    /// <summary>Whether <paramref name="cell"/> holds a space, which covers what's under it as paint does.</summary>
    public static bool IsSpace(Cell cell) => cell.HasGlyph && cell.Glyph == _space;

    /// <summary>The painted cells with no character, and what's painted beside them.</summary>
    /// <param name="cells">The art.</param>
    /// <param name="growing">Characters that get larger, whose backgrounds are areas too.</param>
    public static HashSet<CellPoint> Find(IReadOnlyDictionary<CellPoint, Cell> cells, IEnumerable<CellPoint> growing)
    {
        var rest = cells.Where(cell => cell.Value.HasBackground || IsSpace(cell.Value)).Select(cell => cell.Key)
            .ToHashSet();
        var areas = new HashSet<CellPoint>();
        var toVisit = new Stack<CellPoint>(rest.Where(cell => !cells[cell].HasGlyph || IsSpace(cells[cell]))
            .Concat(growing));
        while (toVisit.TryPop(out var cell))
        {
            if (!rest.Remove(cell))
                continue;

            areas.Add(cell);
            toVisit.Push(new CellPoint(cell.X - 1, cell.Y));
            toVisit.Push(new CellPoint(cell.X + 1, cell.Y));
            toVisit.Push(new CellPoint(cell.X, cell.Y - 1));
            toVisit.Push(new CellPoint(cell.X, cell.Y + 1));
        }

        return areas;
    }
}
