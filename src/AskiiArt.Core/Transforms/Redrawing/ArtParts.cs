// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// The characters of some art sorted by how they're redrawn: line characters by the lines they draw, text as text, and
/// everything else, such as shading, spot by spot.
/// </summary>
internal sealed class ArtParts
{
    // How many of the eight cells around a line character hold shading when it's shading too, as the - and . of a
    // gradient are.
    private const int ShadedNeighbours = 3;

    // How many of the same character in a row settle what they are: a line where they run along it, such as | below |,
    // and shading for dots, quotes and pluses, which no line has as many of.
    private const int Run = 3;

    // How many different small letters make letters that touch others above or below them text, rather than shading
    // such as MMM888.
    private const int LettersOfText = 5;

    private static readonly (int X, int Y)[] _around =
        [(-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1)];

    private readonly Dictionary<CellPoint, Rune> _glyphs;
    private readonly HashSet<CellPoint> _inTexts = [];

    private ArtParts(Dictionary<CellPoint, Rune> glyphs) => _glyphs = glyphs;

    /// <summary>Characters read as lines.</summary>
    public Dictionary<CellPoint, Rune> Lines { get; } = [];

    /// <summary>Everything else, redrawn spot by spot.</summary>
    public Dictionary<CellPoint, Rune> Shading { get; } = [];

    /// <summary>Words, with those one space apart, and those on rows that touch, in one.</summary>
    public List<ArtText> Texts { get; } = [];

    /// <summary>Sorts <paramref name="glyphs"/>, which hold no spaces.</summary>
    public static ArtParts Sort(Dictionary<CellPoint, Rune> glyphs)
    {
        var parts = new ArtParts(glyphs);
        parts.FindTexts();
        foreach (var (cell, glyph) in glyphs)
        {
            if (parts._inTexts.Contains(cell))
                continue;

            if (LineStrokes.Find(glyph) is not null && !parts.IsShading(cell, glyph))
                parts.Lines.Add(cell, glyph);
            else
                parts.Shading.Add(cell, glyph);
        }

        return parts;
    }

    // How many of the same character there are in a row through a cell, along one axis.
    private int RunThrough(CellPoint cell, int x, int y, Rune glyph)
    {
        var length = 1;
        for (var step = 1; Holds(cell, step * x, step * y, glyph); step++)
            length++;

        for (var step = 1; Holds(cell, -step * x, -step * y, glyph); step++)
            length++;

        return length;
    }

    private bool Holds(CellPoint cell, int x, int y, Rune glyph) =>
        _glyphs.TryGetValue(new CellPoint(cell.X + x, cell.Y + y), out var other) && other == glyph;

    // Whether a line character is there for how dark it is: among shading, or repeated where a line wouldn't be.
    private bool IsShading(CellPoint cell, Rune glyph)
    {
        var shaded = _around.Select(way => new CellPoint(cell.X + way.X, cell.Y + way.Y)).Count(neighbour =>
            !_inTexts.Contains(neighbour) && _glyphs.TryGetValue(neighbour, out var other) &&
            LineStrokes.Find(other) is null);
        if (shaded >= ShadedNeighbours && !IsAlongLine(cell, glyph))
            return true;

        return glyph.Value switch
        {
            '-' => Holds(cell, 0, -1, glyph) || Holds(cell, 0, 1, glyph),
            '+' or '.' or ',' or '\'' or '`' => IsDotOfMany(RunThrough(cell, 1, 0, glyph), RunThrough(cell, 0, 1, glyph)),
            _ => false
        };

        static bool IsDotOfMany(int across, int down) => across >= Run || down >= Run || (across > 1 && down > 1);
    }

    // Whether a character is part of a long line, such as the side of a box full of shading.
    private bool IsAlongLine(CellPoint cell, Rune glyph) => glyph.Value switch
    {
        '-' or '_' => RunThrough(cell, 1, 0, glyph) >= Run && RunThrough(cell, 0, 1, glyph) == 1,
        '|' => RunThrough(cell, 0, 1, glyph) >= Run && RunThrough(cell, 1, 0, glyph) == 1,
        '/' => RunThrough(cell, 1, -1, glyph) >= Run && RunThrough(cell, 1, 0, glyph) == 1,
        '\\' => RunThrough(cell, 1, 1, glyph) >= Run && RunThrough(cell, 1, 0, glyph) == 1,
        _ => false
    };

    private void FindTexts()
    {
        var rowAt = new Dictionary<CellPoint, TextRow>();
        var rows = new List<TextRow>();
        foreach (var cell in _glyphs.Keys.Where(IsLetter).OrderBy(cell => cell.Y).ThenBy(cell => cell.X))
        {
            if (rowAt.ContainsKey(cell))
                continue;

            var row = new TextRow(cell, FindLength(cell));
            rows.Add(row);
            foreach (var point in row.Cells)
                rowAt.Add(point, row);
        }

        var seen = new HashSet<TextRow>();
        foreach (var row in rows)
        {
            if (!seen.Add(row))
                continue;

            List<TextRow> joined = [row];
            for (var index = 0; index < joined.Count; index++)
            {
                foreach (var cell in joined[index].Cells.Where(_glyphs.ContainsKey))
                {
                    foreach (var way in new[] { -1, 1 })
                    {
                        if (rowAt.TryGetValue(cell with { Y = cell.Y + way }, out var other) && seen.Add(other))
                            joined.Add(other);
                    }
                }
            }

            HashSet<CellPoint> cells = [.. joined.SelectMany(line => line.Cells).Where(_glyphs.ContainsKey)];
            if (!IsText(cells, joined.Count))
                continue;

            Texts.Add(new ArtText(cells.ToDictionary(cell => cell, cell => _glyphs[cell])));
            _inTexts.UnionWith(cells);
        }
    }

    // How many cells a row of text that starts at a letter takes: words one space apart, with the marks in them, as in
    // don't, and after them.
    private int FindLength(CellPoint start)
    {
        var length = 1;
        while (true)
        {
            var next = start with { X = start.X + length };
            var following = next with { X = next.X + 1 };
            if (IsLetter(next))
                length++;
            else if ((!_glyphs.ContainsKey(next) || IsMark(next)) && IsLetter(following))
                length += 2;
            else if (length > 1 && IsMark(next) && !_glyphs.ContainsKey(following))
                length++;
            else
                return length;
        }
    }

    private bool IsLetter(CellPoint cell) => _glyphs.TryGetValue(cell, out var glyph) && Rune.IsLetterOrDigit(glyph);

    private bool IsMark(CellPoint cell) =>
        _glyphs.TryGetValue(cell, out var glyph) && glyph.Value is '.' or ',' or ':' or ';' or '!' or '?' or '\'';

    // Letters that touch nothing above or below but lines are text, except a v on its own, which is an arrowhead.
    // Others have to have as many kinds of small letters as only text has, with no shading right beside them.
    private bool IsText(HashSet<CellPoint> cells, int rowCount)
    {
        if (rowCount == 1 && !cells.Any(cell => TouchesShading(cell, 0, 1)))
            return cells.Count > 1 || _glyphs[cells.Single()] != GlyphTwins.DownwardV;

        var letters = cells.Select(cell => _glyphs[cell]).Where(Rune.IsLower).Distinct().Count();
        return letters >= LettersOfText &&
               !cells.Any(cell => TouchesShading(cell, 1, 0) || (rowCount > 1 && TouchesShading(cell, 0, 1)));

        bool TouchesShading(CellPoint cell, int x, int y) =>
            HoldsShading(new CellPoint(cell.X - x, cell.Y - y)) || HoldsShading(new CellPoint(cell.X + x, cell.Y + y));

        bool HoldsShading(CellPoint cell) =>
            _glyphs.TryGetValue(cell, out var glyph) && !cells.Contains(cell) && LineStrokes.Find(glyph) is null;
    }

    // A row's cells from its first letter to its last character, the empty ones between words included.
    private sealed record TextRow(CellPoint Start, int Length)
    {
        public IEnumerable<CellPoint> Cells =>
            Enumerable.Range(Start.X, Length).Select(x => Start with { X = x });
    }
}

/// <summary>A word, or a few on one row or on rows that touch.</summary>
/// <param name="Glyphs">Its characters, by the cells they were in.</param>
internal sealed record ArtText(IReadOnlyDictionary<CellPoint, Rune> Glyphs);
