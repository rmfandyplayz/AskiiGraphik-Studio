// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Finds the words in some art. Letters are also used for shading, so they're only text where they read as words: apart
/// from any shading, or as varied as writing is.
/// </summary>
/// <param name="glyphs">The art's characters, without spaces.</param>
internal sealed class TextFinder(Dictionary<CellPoint, Rune> glyphs)
{
    // How many different small letters make letters that touch others above or below them text, rather than shading
    // such as MMM888.
    private const int LettersOfText = 5;

    // The largest share of letters beside or above the same letter, and of letters in words such as xY9, that writing
    // has. Letters used as shading go over both: neighbours are as dark as each other, or a ramp mixes the kinds.
    private const double MostRepeated = 0.25;
    private const double MostMixed = 0.33;

    /// <summary>The words, with those one space apart, and those on rows that touch, in one.</summary>
    public List<ArtText> Find()
    {
        var rowAt = new Dictionary<CellPoint, TextRow>();
        var rows = new List<TextRow>();
        foreach (var cell in glyphs.Keys.Where(IsLetter).OrderBy(cell => cell.Y).ThenBy(cell => cell.X))
        {
            if (rowAt.ContainsKey(cell))
                continue;

            var row = new TextRow(cell, FindLength(cell));
            rows.Add(row);
            foreach (var point in row.Cells)
                rowAt.Add(point, row);
        }

        var texts = new List<ArtText>();
        var seen = new HashSet<TextRow>();
        foreach (var row in rows)
        {
            if (!seen.Add(row))
                continue;

            var joined = Join(row, rowAt, seen);
            HashSet<CellPoint> cells = [.. joined.SelectMany(line => line.Cells).Where(glyphs.ContainsKey)];
            if (IsText(cells, joined.Count))
                texts.Add(new ArtText(cells.ToDictionary(cell => cell, cell => glyphs[cell])));
        }

        return texts;
    }

    // A row with every row that touches it above or below, and those that touch them.
    private List<TextRow> Join(TextRow row, Dictionary<CellPoint, TextRow> rowAt, HashSet<TextRow> seen)
    {
        List<TextRow> joined = [row];
        for (var index = 0; index < joined.Count; index++)
        {
            foreach (var cell in joined[index].Cells.Where(glyphs.ContainsKey))
            {
                foreach (var way in new[] { -1, 1 })
                {
                    if (rowAt.TryGetValue(cell with { Y = cell.Y + way }, out var other) && seen.Add(other))
                        joined.Add(other);
                }
            }
        }

        return joined;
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
            else if ((!glyphs.ContainsKey(next) || IsMark(next)) && IsLetter(following))
                length += 2;
            else if (length > 1 && IsMark(next) && !glyphs.ContainsKey(following))
                length++;
            else
                return length;
        }
    }

    private bool IsLetter(CellPoint cell) => glyphs.TryGetValue(cell, out var glyph) && Rune.IsLetterOrDigit(glyph);

    private bool IsMark(CellPoint cell) =>
        glyphs.TryGetValue(cell, out var glyph) && glyph.Value is '.' or ',' or ':' or ';' or '!' or '?' or '\'';

    // A row of letters is text when most of them touch nothing above or below but lines, so that a label close to some
    // shading stays one, except a v on its own, which is an arrowhead. Others have to be as varied as only writing is,
    // with no shading right beside them.
    private bool IsText(HashSet<CellPoint> cells, int rowCount)
    {
        if (rowCount == 1 && 2 * cells.Count(cell => TouchesShading(cell, 0, 1)) < cells.Count && !IsAmongMarks(cells))
            return cells.Count > 1 || glyphs[cells.Single()] != GlyphTwins.DownwardV;

        return IsVaried(cells) &&
               !cells.Any(cell => TouchesShading(cell, 1, 0) || (rowCount > 1 && TouchesShading(cell, 0, 1)));

        bool TouchesShading(CellPoint cell, int x, int y) =>
            HoldsShading(new CellPoint(cell.X - x, cell.Y - y)) || HoldsShading(new CellPoint(cell.X + x, cell.Y + y));

        bool HoldsShading(CellPoint cell) =>
            glyphs.TryGetValue(cell, out var glyph) && !cells.Contains(cell) && LineStrokes.Find(glyph) is null;
    }

    // Whether dots, brackets and such lie above and below, as in a faint patch of shading: as many of them as letters.
    private bool IsAmongMarks(HashSet<CellPoint> cells)
    {
        return cells.Count(cell => HoldsMark(cell, -1)) + cells.Count(cell => HoldsMark(cell, 1)) >= cells.Count;

        bool HoldsMark(CellPoint cell, int down) =>
            glyphs.TryGetValue(cell with { Y = cell.Y + down }, out var glyph) && !LineStrokes.IsStroke(glyph);
    }

    private bool IsVaried(HashSet<CellPoint> cells)
    {
        var letters = cells.Where(IsLetter).ToList();
        if (letters.Select(cell => glyphs[cell]).Where(Rune.IsLower).Distinct().Count() < LettersOfText)
            return false;

        var repeated = letters.Count(cell => Holds(cell, 1, 0) || Holds(cell, 0, 1));
        var mixed = letters.Where(cell => !IsLetter(cell with { X = cell.X - 1 })).Select(ReadWord).Where(IsMixed)
            .Sum(word => word.Count);
        return repeated <= MostRepeated * letters.Count && mixed <= MostMixed * letters.Count;

        bool Holds(CellPoint cell, int x, int y) =>
            glyphs.TryGetValue(new CellPoint(cell.X + x, cell.Y + y), out var other) && other == glyphs[cell];
    }

    private List<Rune> ReadWord(CellPoint start)
    {
        var word = new List<Rune>();
        for (var cell = start; IsLetter(cell); cell = cell with { X = cell.X + 1 })
            word.Add(glyphs[cell]);

        return word;
    }

    // Whether a word goes from a small letter to a capital, or has both letters and digits.
    private static bool IsMixed(List<Rune> word) =>
        word.Zip(word.Skip(1)).Any(pair => Rune.IsDigit(pair.First) != Rune.IsDigit(pair.Second) ||
                                           (Rune.IsLower(pair.First) && Rune.IsUpper(pair.Second)));

    // A row's cells from its first letter to its last character, the empty ones between words included.
    private sealed record TextRow(CellPoint Start, int Length)
    {
        public IEnumerable<CellPoint> Cells =>
            Enumerable.Range(Start.X, Length).Select(x => Start with { X = x });
    }
}

/// <summary>A word, or a few on one row or on rows that touch.</summary>
/// <param name="Glyphs">Its characters, by the cells they were in.</param>
internal sealed record ArtText(IReadOnlyDictionary<CellPoint, Rune> Glyphs)
{
    /// <summary>The middle of the box round it.</summary>
    public CanvasPoint Middle
    {
        get
        {
            var box = CellRect.Around(Glyphs.Keys);
            return new CanvasPoint(box.X + box.Width / 2.0, box.Y + box.Height / 2.0);
        }
    }

    /// <summary>
    /// The text's cells with each repeated to make it <paramref name="across"/> times as wide and
    /// <paramref name="down"/> times as tall, from the same top left, each with the cell it repeats. It's never made
    /// smaller, which would leave characters out.
    /// </summary>
    public Dictionary<CellPoint, CellPoint> Repeated(double across, double down)
    {
        var box = CellRect.Around(Glyphs.Keys);
        var width = SizeOf(box.Width, across);
        var height = SizeOf(box.Height, down);
        var cells = new Dictionary<CellPoint, CellPoint>();
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var from = new CellPoint(box.X + x * box.Width / width, box.Y + y * box.Height / height);
                if (Glyphs.ContainsKey(from))
                    cells.Add(new CellPoint(box.X + x, box.Y + y), from);
            }
        }

        return cells;
    }

    private static int SizeOf(int size, double scale) =>
        Math.Max(size, (int)Math.Round(size * scale, MidpointRounding.AwayFromZero));
}
