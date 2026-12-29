// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// The columns and rows of the new art where the lines around a text go, or none on a side where it had no line.
/// </summary>
internal readonly record struct TextRoom(int? Left, int? Top, int? Right, int? Bottom);

/// <summary>
/// Finds the lines that close a text in, such as the sides of a box it's in, so that it can stay between them in art
/// that got smaller. It looks in the old art, where they're beside the text and not under it. A line that the text is
/// part of, such as the dashes on both sides of a title, doesn't close it in.
/// </summary>
/// <param name="lines">The old art's line characters.</param>
/// <param name="transform">Where the old art goes: scaled and turned by quarter turns at most.</param>
internal sealed class TextWalls(IReadOnlyDictionary<CellPoint, Rune> lines, ArtTransform transform)
{
    private readonly CellRect _box = CellRect.Around(lines.Keys);

    /// <summary>Whether a line character is something to stop at when going along a row.</summary>
    public static bool StopsRow(Rune glyph) =>
        LineStrokes.Find(glyph) is { } reading && reading.Strokes.Any(stroke => stroke.Kind != StrokeKind.Flat);

    /// <summary>What closes in a text that's in <paramref name="text"/> in the old art.</summary>
    public TextRoom Around(CellRect text)
    {
        var room = new TextRoom();
        foreach (var (stepX, stepY) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
        {
            if (FindNearest(text, stepX, stepY) is not { } wall)
                continue;

            var middle = transform.Map(new CanvasPoint(wall.X + 0.5, wall.Y + 0.5)).Cell;
            var across = stepX * transform.XToX + stepY * transform.YToX;
            var down = stepX * transform.XToY + stepY * transform.YToY;
            if (Math.Abs(across) > Math.Abs(down))
                room = across < 0 ? room with { Left = middle.X } : room with { Right = middle.X };
            else
                room = down < 0 ? room with { Top = middle.Y } : room with { Bottom = middle.Y };
        }

        return room;
    }

    // Goes out from one of the text's sides, a whole side at a time.
    private CellPoint? FindNearest(CellRect text, int stepX, int stepY)
    {
        Func<Rune, bool> stops = stepX != 0 ? StopsRow : StopsColumn;
        var side = stepX != 0
            ? new CellRect(stepX < 0 ? text.Left - 1 : text.Right, text.Top, 1, text.Height)
            : new CellRect(text.Left, stepY < 0 ? text.Top - 1 : text.Bottom, text.Width, 1);
        for (; side.Intersects(_box); side = side.Offset(new CellPoint(stepX, stepY)))
        {
            for (var y = side.Top; y < side.Bottom; y++)
            {
                for (var x = side.Left; x < side.Right; x++)
                {
                    if (lines.TryGetValue(new CellPoint(x, y), out var glyph) && stops(glyph))
                        return new CellPoint(x, y);
                }
            }
        }

        return null;
    }

    // Whether a line character is something to stop at when going along a column.
    private static bool StopsColumn(Rune glyph) => LineStrokes.Find(glyph) is { } reading &&
        reading.Strokes.Any(stroke => stroke.Kind is StrokeKind.Flat or StrokeKind.Point);
}
