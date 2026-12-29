// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// The words of art that's turned cell for cell, taken out of it so that they can go back in upright and in one piece
/// (ADR 0097), as they do where the art is drawn again.
/// </summary>
public sealed class UprightTexts
{
    private readonly List<ArtText> _texts;
    private readonly Dictionary<CellPoint, Cell> _cells;

    private UprightTexts(List<ArtText> texts, Dictionary<CellPoint, Cell> cells, IReadOnlyList<PlacedCell> rest)
    {
        _texts = texts;
        _cells = cells;
        Rest = rest;
    }

    /// <summary>
    /// The art without its words, in the same order. A background that's part of a larger painted area stays in it.
    /// </summary>
    public IReadOnlyList<PlacedCell> Rest { get; }

    /// <summary>Takes the words out of <paramref name="cells"/>.</summary>
    public static UprightTexts TakeOutOf(IReadOnlyCollection<PlacedCell> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var art = cells.ToDictionary(cell => cell.Point, cell => cell.Cell);
        var texts = ArtParts.Sort(GlyphsOf(cells)).Texts;
        var areas = PaintedAreas.Find(art, growing: []);
        var words = new Dictionary<CellPoint, Cell>();
        foreach (var point in texts.SelectMany(text => text.Glyphs.Keys))
            words.Add(point, areas.Contains(point) ? art[point].WithBackground(CellColor.Unset) : art[point]);

        return new UprightTexts(texts, words,
        [
            .. cells.Where(cell => !words.ContainsKey(cell.Point) || areas.Contains(cell.Point)).Select(cell =>
                words.ContainsKey(cell.Point) ? cell with { Cell = cell.Cell.WithoutGlyph() } : cell)
        ]);
    }

    /// <summary>
    /// The words' cells, each about where its middle goes, next to the rest of the art or over it.
    /// </summary>
    /// <param name="turned">The rest of the art, turned.</param>
    /// <param name="turn">Where the turn takes the art.</param>
    public IReadOnlyList<PlacedCell> PutInto(IReadOnlyCollection<PlacedCell> turned, ArtTransform turn)
    {
        ArgumentNullException.ThrowIfNull(turned);
        var under = turned.ToDictionary(cell => cell.Point, cell => cell.Cell);
        var placer = new TextPlacer(ArtParts.Sort(GlyphsOf(turned)).Lines);
        var placed = new Dictionary<CellPoint, Cell>();
        foreach (var text in _texts)
        {
            var moved = placer.Place([.. text.Glyphs.Keys], turn.Map(text.Middle));
            foreach (var point in text.Glyphs.Keys)
            {
                var (cell, landing) = (_cells[point], point.Offset(moved));
                var background = cell.HasBackground ? cell.Background : under.GetValueOrDefault(landing).Background;
                placed[landing] = cell.WithBackground(background);
            }
        }

        return [.. placed.Select(cell => new PlacedCell(cell.Key, cell.Value))];
    }

    private static Dictionary<CellPoint, Rune> GlyphsOf(IEnumerable<PlacedCell> cells) => cells
        .Where(cell => cell.Cell.HasGlyph && !PaintedAreas.IsSpace(cell.Cell))
        .ToDictionary(cell => cell.Point, cell => cell.Cell.Glyph);
}
