// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Runtime.InteropServices;
using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Ramps;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Redraws shading by how dark it is and where its ink lies, with the characters it's made of (ADR 0094). Moving those
/// spot by spot leaves the edge of a round patch ragged: its characters lean towards the middle, as _ does along the
/// top and " along the bottom, and turned they'd lean the wrong way.
/// </summary>
internal sealed class ShadingRedrawer
{
    private const int Columns = GlyphShape.Columns;
    private const int Rows = GlyphShape.Rows;

    // A cell and the eight around it.
    private const int Sides = 9;

    // How much of a new cell the old shading has to cover for it to be shaded: a bit less than half, so that an area
    // that fills its box no better than two thirds of a cell at each side keeps its corners.
    private const double LeastCover = 0.43;

    // How far ink is spread across and down before it counts, in parts of a cell: enough for the strokes of the
    // characters to blend into the shading they make.
    private const double SpreadAcross = 2;
    private const double SpreadDown = 3;

    // How much it counts that a character's ink leans the way the shading does, next to being as dark.
    private const double LeanWeight = 8;

    // How much it counts for a character that it was in the old cells a new one covers. It decides between characters
    // that are nearly alike, so an even area stays even.
    private const double KeptWeight = 0.0015;

    // How much of a part's ink goes to the parts beside it, which reach no further than the next cell.
    private static readonly double[] _sharesAcross = CreateShares(SpreadAcross, Columns);
    private static readonly double[] _sharesDown = CreateShares(SpreadDown, Rows);

    // What a full cell's ink gives to the cells around it.
    private static readonly double[] _spreadFull = Spread(GlyphShape.Even(1));

    private readonly IReadOnlyDictionary<CellPoint, Rune> _shading;
    private readonly Dictionary<Rune, GlyphShape> _shapes;
    private readonly Dictionary<Rune, double[]> _spreadGlyphs;
    private readonly (Rune Glyph, double Ink, Lean Lean)[] _palette;
    private readonly Dictionary<CellPoint, SpreadCell> _spreadCells = [];

    /// <summary>Creates a redrawer for some shading.</summary>
    /// <param name="shading">The characters, by the cells they're in.</param>
    /// <param name="glyphs">Measures where each character's ink lies in the document's font.</param>
    public ShadingRedrawer(IReadOnlyDictionary<CellPoint, Rune> shading, IGlyphDensityProvider glyphs)
    {
        _shading = shading;
        _shapes = shading.Values.Distinct().ToDictionary(glyph => glyph, glyphs.GetShape);
        _spreadGlyphs = _shapes.ToDictionary(entry => entry.Key, entry => Spread(entry.Value));
        _palette =
        [
            .. _shapes.OrderBy(entry => entry.Key.Value)
                .Select(entry => (entry.Key, entry.Value.Ink, Lean.Of(entry.Value.Parts)))
        ];
    }

    /// <summary>
    /// The new cells the shading covers once <paramref name="transform"/> has taken it, with their characters.
    /// </summary>
    public Dictionary<CellPoint, Rune> Redraw(ArtTransform transform)
    {
        var back = transform.Inverted();
        var drawn = new Dictionary<CellPoint, Rune>();
        var from = new CanvasPoint[GlyphShape.PartCount];
        foreach (var point in CellsAround(transform))
        {
            for (var part = 0; part < from.Length; part++)
            {
                from[part] = back.Map(new CanvasPoint(point.X + (part % Columns + 0.5) / Columns,
                    point.Y + (part / Columns + 0.5) / Rows));
            }

            if (PickGlyph(from) is { } glyph)
                drawn[point] = glyph;
        }

        return drawn;
    }

    // The new cells any old one might reach.
    private HashSet<CellPoint> CellsAround(ArtTransform transform)
    {
        var across = (Math.Abs(transform.XToX) + Math.Abs(transform.YToX)) / 2;
        var down = (Math.Abs(transform.XToY) + Math.Abs(transform.YToY)) / 2;
        var cells = new HashSet<CellPoint>();
        foreach (var cell in _shading.Keys)
        {
            var middle = transform.Map(new CanvasPoint(cell.X + 0.5, cell.Y + 0.5));
            for (var y = (int)Math.Floor(middle.Y - down); y <= Math.Floor(middle.Y + down); y++)
            {
                for (var x = (int)Math.Floor(middle.X - across); x <= Math.Floor(middle.X + across); x++)
                    cells.Add(new CellPoint(x, y));
            }
        }

        return cells;
    }

    // The character for a new cell whose parts come from these spots, or null where there's too little shading.
    private Rune? PickGlyph(ReadOnlySpan<CanvasPoint> from)
    {
        var kept = new Dictionary<Rune, int>();
        var covered = 0;
        var cellInk = 0.0;
        foreach (var spot in from)
        {
            if (!_shading.TryGetValue(spot.Cell, out var glyph))
                continue;

            covered++;
            cellInk += _shapes[glyph].Ink;
            CollectionsMarshal.GetValueRefOrAddDefault(kept, glyph, out _)++;
        }

        if (covered < LeastCover * from.Length)
            return null;

        if (kept.Count == 1 && IsEven(from, kept.Keys.Single()))
            return kept.Keys.Single();

        var spreadInk = 0.0;
        var spreadCover = 0.0;
        Span<double> ink = stackalloc double[GlyphShape.PartCount];
        for (var part = 0; part < from.Length; part++)
        {
            (ink[part], var cover) = SpreadAt(from[part]);
            spreadInk += ink[part];
            spreadCover += cover;
        }

        // How dark the characters there are says how dark the shading is, and where their ink lies which part of it this
        // cell gets. Neither is enough alone: the first is too even, and the second takes over the characters' strokes.
        var target = (cellInk / covered + spreadInk / spreadCover) / 2;
        var lean = Lean.Of(ink);
        var best = _palette[0].Glyph;
        var lowest = double.PositiveInfinity;
        foreach (var candidate in _palette)
        {
            var off = candidate.Ink - target;
            var score = off * off + LeanWeight * candidate.Lean.SquaredDistanceTo(lean) -
                        KeptWeight * kept.GetValueOrDefault(candidate.Glyph) / from.Length;
            if (score >= lowest)
                continue;

            best = candidate.Glyph;
            lowest = score;
        }

        return best;
    }

    // Whether the old cells at these spots, and those beside them, hold no other character, so an area of one character
    // keeps it up to its edges.
    private bool IsEven(ReadOnlySpan<CanvasPoint> from, Rune glyph)
    {
        foreach (var spot in from)
        {
            var (x, y) = spot.Cell;
            if (!Holds(x - 1, y) || !Holds(x + 1, y) || !Holds(x, y - 1) || !Holds(x, y + 1))
                return false;
        }

        return true;

        bool Holds(int x, int y) => !_shading.TryGetValue(new CellPoint(x, y), out var other) || other == glyph;
    }

    // How much ink there is at a spot once all of it is spread, and how much there'd be if every old cell were full.
    private (double Ink, double Cover) SpreadAt(CanvasPoint spot)
    {
        var cell = spot.Cell;
        if (!_spreadCells.TryGetValue(cell, out var spread))
        {
            spread = SpreadOver(cell);
            _spreadCells.Add(cell, spread);
        }

        var column = Math.Clamp((int)((spot.X - cell.X) * Columns), 0, Columns - 1);
        var row = Math.Clamp((int)((spot.Y - cell.Y) * Rows), 0, Rows - 1);
        var part = row * Columns + column;
        return (spread.Ink[part], spread.Cover[part]);
    }

    // What each part of a cell gets of the ink in it and in the cells around it.
    private SpreadCell SpreadOver(CellPoint cell)
    {
        var ink = new double[GlyphShape.PartCount];
        var cover = new double[GlyphShape.PartCount];
        for (var side = 0; side < Sides; side++)
        {
            var from = new CellPoint(cell.X - (side % 3 - 1), cell.Y - (side / 3 - 1));
            if (!_shading.TryGetValue(from, out var glyph))
                continue;

            var given = _spreadGlyphs[glyph];
            for (var part = 0; part < ink.Length; part++)
            {
                ink[part] += given[side * ink.Length + part];
                cover[part] += _spreadFull[side * ink.Length + part];
            }
        }

        return new SpreadCell(ink, cover);
    }

    // What a character's ink gives, once it's spread, to the parts of its own cell and of the eight around it, row by
    // row. Worked out once for each character, since most of them are in many cells.
    private static double[] Spread(GlyphShape shape)
    {
        var parts = shape.Parts;
        var given = new double[Sides * GlyphShape.PartCount];
        for (var to = 0; to < given.Length; to++)
        {
            var side = to / GlyphShape.PartCount;
            var column = (side % 3 - 1) * Columns + to % Columns;
            var row = (side / 3 - 1) * Rows + to % GlyphShape.PartCount / Columns;
            for (var from = 0; from < parts.Length; from++)
            {
                given[to] += ShareOf(_sharesAcross, column - from % Columns) * ShareOf(_sharesDown, row - from / Columns) *
                             parts[from];
            }
        }

        return given;
    }

    private static double ShareOf(double[] shares, int step)
    {
        var distance = Math.Abs(step);
        return distance < shares.Length ? shares[distance] : 0;
    }

    // The share for each distance, up to a cell's size.
    private static double[] CreateShares(double spread, int size)
    {
        var shares = Enumerable.Range(0, size + 1).Select(step => Math.Exp(-step * step / (2 * spread * spread)))
            .ToArray();
        var total = 2 * shares.Sum() - shares[0];
        return [.. shares.Select(share => share / total)];
    }

    // What a cell's parts hold once all ink is spread.
    private sealed record SpreadCell(double[] Ink, double[] Cover);

    // How far ink lies to the right and the bottom of a cell's middle, for how much there is.
    private readonly record struct Lean(double X, double Y)
    {
        public static Lean Of(ReadOnlySpan<double> parts)
        {
            var x = 0.0;
            var y = 0.0;
            for (var part = 0; part < parts.Length; part++)
            {
                x += parts[part] * ((part % Columns + 0.5) / Columns - 0.5);
                y += parts[part] * ((part / Columns + 0.5) / Rows - 0.5);
            }

            return new Lean(x / parts.Length, y / parts.Length);
        }

        public double SquaredDistanceTo(Lean other) => (X - other.X) * (X - other.X) + (Y - other.Y) * (Y - other.Y);
    }
}
