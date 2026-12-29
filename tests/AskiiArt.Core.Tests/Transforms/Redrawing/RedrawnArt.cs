// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tests.Tools.Lines;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

/// <summary>Art as rows of text, redrawn in a font whose cells are twice as tall as they're wide.</summary>
internal static class RedrawnArt
{
    public const double CellWidthToHeight = 0.5;

    /// <summary>A quarter turn clockwise, about a middle that takes whole cells to whole cells.</summary>
    public static string[] TurnedRight(params string[] art) => Redraw(art, 90, 1);

    /// <summary>The art <paramref name="scale"/> times as big.</summary>
    public static string[] Scaled(double scale, params string[] art) => Redraw(art, 0, scale);

    /// <summary>The art turned by <paramref name="degrees"/>.</summary>
    public static string[] Turned(double degrees, params string[] art) => Redraw(art, degrees, 1);

    /// <summary>The same with its words following the angle.</summary>
    public static string[] TurnedWithText(double degrees, params string[] art) =>
        Redraw(art, degrees, 1, isTextUpright: false);

    public static ArtRedrawer CreateRedrawer(CharacterSet characterSet) =>
        new(CellWidthToHeight, PlainLineInk.Font, characterSet, GlyphTwins.All);

    /// <summary>The art's characters; spaces are empty cells.</summary>
    public static Dictionary<CellPoint, Rune> Glyphs(params string[] art) =>
        Cells(art).ToDictionary(cell => cell.Point, cell => cell.Cell.Glyph);

    /// <summary>The art's cells; spaces are empty cells.</summary>
    public static PlacedCell[] Cells(params string[] art) =>
    [
        .. art.SelectMany((row, y) => row.Select((glyph, x) => (x, y, glyph)))
            .Where(cell => cell.glyph != ' ')
            .Select(cell => new PlacedCell(new CellPoint(cell.x, cell.y), Cell.FromGlyph(new Rune(cell.glyph))))
    ];

    /// <summary>The cells' characters as rows, from the first row and column with any.</summary>
    public static string[] Rows(IReadOnlyCollection<PlacedCell> cells)
    {
        var left = cells.Min(cell => cell.Point.X);
        var top = cells.Min(cell => cell.Point.Y);
        var rows = new string[cells.Max(cell => cell.Point.Y) - top + 1];
        for (var y = 0; y < rows.Length; y++)
        {
            var row = new StringBuilder();
            foreach (var cell in cells.Where(cell => cell.Point.Y == top + y).OrderBy(cell => cell.Point.X))
                row.Append(' ', cell.Point.X - left - row.Length).Append(cell.Cell.Glyph.ToString());

            rows[y] = row.ToString();
        }

        return rows;
    }

    private static string[] Redraw(string[] art, double degrees, double scale, bool isTextUpright = true)
    {
        var characterSet = art.All(row => row.All(char.IsAscii)) ? CharacterSet.Ascii : CharacterSet.Unicode;
        var width = art.Max(row => row.Length);
        var from = new CanvasPoint(width / 2.0, art.Length / 2.0);
        var to = degrees == 90
            ? new CanvasPoint(art.Length, width * CellWidthToHeight / 2)
            : from;
        var transform = ArtTransform.Turned(from, to, degrees, scale, CellWidthToHeight);
        return Rows(CreateRedrawer(characterSet).Redraw(Cells(art), transform, isTextUpright));
    }
}
