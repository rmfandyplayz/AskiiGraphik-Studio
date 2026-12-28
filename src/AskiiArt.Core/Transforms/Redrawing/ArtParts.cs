// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// The characters of some art sorted by how they're redrawn: line characters by the lines they draw, text as text,
/// shading by how dark it is, and everything else, such as a lone star, character by character.
/// </summary>
internal sealed class ArtParts
{
    // How many dots, quotes or pluses in a row are more than a line has.
    private const int DotsOfMany = 3;

    private readonly Dictionary<CellPoint, Rune> _glyphs;

    private ArtParts(Dictionary<CellPoint, Rune> glyphs) => _glyphs = glyphs;

    /// <summary>Characters read as lines.</summary>
    public Dictionary<CellPoint, Rune> Lines { get; } = [];

    /// <summary>Patches of characters that are there for how dark they are.</summary>
    public Dictionary<CellPoint, Rune> Shading { get; } = [];

    /// <summary>Everything else.</summary>
    public Dictionary<CellPoint, Rune> Marks { get; } = [];

    /// <summary>Words, with those one space apart, and those on rows that touch, in one.</summary>
    public List<ArtText> Texts { get; private init; } = [];

    /// <summary>Sorts <paramref name="glyphs"/>, which hold no spaces.</summary>
    public static ArtParts Sort(Dictionary<CellPoint, Rune> glyphs)
    {
        var texts = new TextFinder(glyphs).Find();
        var rest = new Dictionary<CellPoint, Rune>(glyphs);
        foreach (var cell in texts.SelectMany(text => text.Glyphs.Keys))
            rest.Remove(cell);

        var parts = new ArtParts(rest) { Texts = texts };
        var shading = new ShadingFinder(rest).Find();
        foreach (var (cell, glyph) in rest)
        {
            if (shading.Contains(cell))
                parts.Shading.Add(cell, glyph);
            else if (LineStrokes.Find(glyph) is not null && !parts.IsOneOfMany(cell, glyph))
                parts.Lines.Add(cell, glyph);
            else
                parts.Marks.Add(cell, glyph);
        }

        return parts;
    }

    // Whether a line character is repeated where a line wouldn't be, as in a row of dots.
    private bool IsOneOfMany(CellPoint cell, Rune glyph)
    {
        return glyph.Value switch
        {
            '-' => Holds(0, -1) || Holds(0, 1),
            '+' or '.' or ',' or '\'' or '`' => RunAlong(1, 0) >= DotsOfMany || RunAlong(0, 1) >= DotsOfMany,
            _ => false
        };

        bool Holds(int x, int y) =>
            _glyphs.TryGetValue(new CellPoint(cell.X + x, cell.Y + y), out var other) && other == glyph;

        int RunAlong(int x, int y)
        {
            var length = 1;
            for (var step = 1; Holds(step * x, step * y); step++)
                length++;

            for (var step = 1; Holds(-step * x, -step * y); step++)
                length++;

            return length;
        }
    }
}
