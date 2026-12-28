// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Ramps;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Turns or scales art by drawing it again, with the characters that look most like it afterwards (ADR 0093). Moving
/// the characters can't keep the look of a turned drawing, since each is a whole picture of its own in a cell that's
/// taller than it's wide.
/// <para>
/// Line characters are read as the lines they draw, and those are turned and drawn again. Text stays upright and whole,
/// about where its middle goes. Shading is drawn again as dark as it was, with the characters it had (ADR 0094), and
/// everything else goes along character by character. It knows nothing of layers or selections.
/// </para>
/// </summary>
public sealed class ArtRedrawer
{
    private static readonly Rune _space = new(' ');

    private readonly IGlyphDensityProvider _glyphs;
    private readonly CharacterSet _characterSet;
    private readonly GlyphTwins _twins;
    private readonly LineArtDrawer _lineDrawer;

    /// <summary>Creates a redrawer for a document.</summary>
    /// <param name="cellWidthToHeight">How wide a cell looks next to its height.</param>
    /// <param name="glyphs">Measures where each character's ink lies in the document's font.</param>
    /// <param name="characterSet">What the document can hold.</param>
    /// <param name="twins">Which characters are swapped for ones that look like them turned.</param>
    public ArtRedrawer(double cellWidthToHeight, IGlyphDensityProvider glyphs, CharacterSet characterSet,
        GlyphTwins twins)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        ArgumentNullException.ThrowIfNull(twins);
        CellWidthToHeight = cellWidthToHeight;
        _glyphs = glyphs;
        _characterSet = characterSet;
        _twins = twins;
        _lineDrawer = new LineArtDrawer(cellWidthToHeight, glyphs, characterSet);
    }

    /// <summary>How wide a cell looks next to its height.</summary>
    public double CellWidthToHeight { get; }

    /// <summary>
    /// The cells that look like <paramref name="cells"/> as <paramref name="transform"/> leaves them, row by row. Each
    /// takes its colours from the old cells nearest where it comes from.
    /// </summary>
    public IReadOnlyList<PlacedCell> Redraw(IReadOnlyCollection<PlacedCell> cells, ArtTransform transform)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var old = cells.ToDictionary(cell => cell.Point, cell => cell.Cell);
        var glyphs = cells.Where(cell => cell.Cell.HasGlyph && cell.Cell.Glyph != _space)
            .ToDictionary(cell => cell.Point, cell => cell.Cell.Glyph);
        var colors = new NearestCells(glyphs.Keys, transform, CellWidthToHeight);

        var drawn = new Dictionary<CellPoint, Cell>();
        foreach (var (point, glyph) in DrawGlyphs(ArtParts.Sort(glyphs), transform))
        {
            var foreground = colors.Find(point) is { } near ? old[near].Foreground : CellColor.Unset;
            drawn[point] = Cell.FromGlyph(glyph, foreground, CellColor.Unset);
        }

        // Backgrounds, and spaces that cover what's under them, are redrawn on their own, spot by spot.
        foreach (var (point, from) in SpotRedrawer.Redraw(old.Keys, transform))
        {
            var cell = old[from];
            if (drawn.TryGetValue(point, out var glyph))
                drawn[point] = glyph.WithBackground(cell.Background);
            else if (cell.HasGlyph && cell.Glyph == _space)
                drawn[point] = cell;
            else if (cell.HasBackground)
                drawn[point] = cell.WithoutGlyph();
        }

        return
        [
            .. drawn.OrderBy(entry => entry.Key.Y).ThenBy(entry => entry.Key.X)
                .Select(entry => new PlacedCell(entry.Key, entry.Value))
        ];
    }

    // What's drawn later goes over what's drawn earlier: text over lines, and lines over shading.
    private Dictionary<CellPoint, Rune> DrawGlyphs(ArtParts parts, ArtTransform transform)
    {
        var orientation = NearestOrientation(transform);
        List<CellPoint> alone = [];
        var lines = LineArtReader.Read(parts.Lines, CellWidthToHeight, alone);
        var marks = parts.Marks.Concat(alone.Select(cell => KeyValuePair.Create(cell, TwinOf(parts.Lines[cell]))))
            .ToDictionary();

        var drawn = new Dictionary<CellPoint, Rune>();
        if (parts.Shading.Count > 0)
            drawn = new ShadingRedrawer(parts.Shading, _glyphs).Redraw(transform);

        foreach (var (point, from) in SpotRedrawer.Redraw(marks.Keys, transform))
            drawn[point] = marks[from];

        var taken = new HashSet<CellPoint>();
        foreach (var (point, glyph) in _lineDrawer.Draw(lines, transform, TwinOf))
        {
            drawn[point] = glyph;
            taken.Add(point);
        }

        foreach (var text in parts.Texts)
            PlaceText(text, transform, drawn, taken);

        return drawn;

        Rune TwinOf(Rune glyph) => _twins.Find(glyph, orientation, _characterSet);
    }

    private static void PlaceText(ArtText text, ArtTransform transform, Dictionary<CellPoint, Rune> drawn,
        HashSet<CellPoint> taken)
    {
        var box = CellRect.Around(text.Glyphs.Keys);
        var middle = transform.Map(new CanvasPoint(box.X + box.Width / 2.0, box.Y + box.Height / 2.0));
        var moved = FindRoom(text, box.Width, taken, new CellPoint(
            (int)Math.Round(middle.X - box.Width / 2.0, MidpointRounding.AwayFromZero) - box.X,
            (int)Math.Floor(middle.Y - (box.Height - 1) / 2.0) - box.Y));
        foreach (var (cell, glyph) in text.Glyphs)
        {
            drawn[cell.Offset(moved)] = glyph;
            taken.Add(cell.Offset(moved));
        }
    }

    // The nearest way to the side in which text covers no line and no other text, such as inside the wall of a box that
    // got narrower. It goes no further than half its width, so it stays over its middle, and where there's no room it
    // covers what's there.
    private static CellPoint FindRoom(ArtText text, int width, HashSet<CellPoint> taken, CellPoint wanted)
    {
        for (var shift = 0; shift <= width / 2; shift++)
        {
            foreach (var x in new[] { wanted.X - shift, wanted.X + shift })
            {
                var moved = wanted with { X = x };
                if (!text.Glyphs.Keys.Any(cell => taken.Contains(cell.Offset(moved))))
                    return moved;
            }
        }

        return wanted;
    }

    // The flips and quarter turns that come nearest to the transform.
    private CellOrientation NearestOrientation(ArtTransform transform)
    {
        var isMirrored = transform.XToX * transform.YToY - transform.YToX * transform.XToY < 0;
        var (across, down) = (transform.XToX * CellWidthToHeight, transform.XToY);
        if (isMirrored)
            (across, down) = (-across, -down);

        var turns = (int)Math.Round(Math.Atan2(down, across) / (Math.PI / 2));
        return new CellOrientation(isMirrored, (turns + 4) % 4);
    }

    // Finds the old character nearest where a new cell comes from. Redrawn characters lie at most about a cell from
    // where the old ones went, so it only looks at the cells around.
    private sealed class NearestCells(
        IReadOnlyCollection<CellPoint> cells,
        ArtTransform transform,
        double cellWidthToHeight)
    {
        private const int Reach = 3;

        private readonly HashSet<CellPoint> _cells = [.. cells];
        private readonly ArtTransform _back = transform.Inverted();

        public CellPoint? Find(CellPoint point)
        {
            var from = _back.Map(new CanvasPoint(point.X + 0.5, point.Y + 0.5));
            CellPoint? nearest = null;
            var least = double.PositiveInfinity;
            for (var y = from.Cell.Y - Reach; y <= from.Cell.Y + Reach; y++)
            {
                for (var x = from.Cell.X - Reach; x <= from.Cell.X + Reach; x++)
                {
                    var across = (x + 0.5 - from.X) * cellWidthToHeight;
                    var down = y + 0.5 - from.Y;
                    var distance = across * across + down * down;
                    if (distance >= least || !_cells.Contains(new CellPoint(x, y)))
                        continue;

                    least = distance;
                    nearest = new CellPoint(x, y);
                }
            }

            return nearest;
        }
    }
}
