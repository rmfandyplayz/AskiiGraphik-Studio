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
/// Line characters are read as the lines they draw, and those are turned and drawn again. Text stays upright, about where
/// its middle goes, and keeps its size unless it's told to grow with the art, or art that's scaled has no room for all of
/// it (ADR 0096). Shading is drawn again as dark as it was, with the characters it had (ADR 0094), and everything else
/// goes along character by character. It knows nothing of layers or selections.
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
    /// takes its colours from the old cell it shows, or, in a line, from the one nearest where it comes from.
    /// </summary>
    public IReadOnlyList<PlacedCell> Redraw(IReadOnlyCollection<PlacedCell> cells, ArtTransform transform)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var art = Read(cells);
        return Draw(art, transform, new PaintRedraw(PaintedAreas(art, repeatsText: false), transform, IsScaled: false),
            repeatsText: false, newBox: null);
    }

    /// <summary>
    /// The cells that look like <paramref name="cells"/> once the box they're in is <paramref name="width"/> ×
    /// <paramref name="height"/> cells large about the same middle, and <paramref name="turn"/> has taken it from there.
    /// A line stays one character thick, so one along the box's edge goes on running along it, where scaling its middle
    /// would leave a gap (ADR 0096). Nothing sticks out of the new box: text that has no room in it loses its end.
    /// </summary>
    /// <param name="cells">The art.</param>
    /// <param name="box">The box it's in, which can be larger than the art.</param>
    /// <param name="width">How wide the box gets, before the turn.</param>
    /// <param name="height">How tall the box gets, before the turn.</param>
    /// <param name="turn">Where the scaled art goes: a flip, a quarter turn or a move, but nothing that scales.</param>
    /// <param name="repeatsText">
    /// Whether text in art that's made larger grows too, by repeating each character, rather than keeping its size.
    /// </param>
    public IReadOnlyList<PlacedCell> Scale(IReadOnlyCollection<PlacedCell> cells, CellRect box, double width,
        double height, ArtTransform turn, bool repeatsText)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var art = Read(cells);
        var scaling = new BoxScaling(box, width, height, turn);
        foreach (var node in art.Lines.Lines.SelectMany(line => line.Nodes))
            scaling.Reach(art.Lines.Nodes[node]);

        scaling.ReachAll(art.Parts.Shading.Keys);
        scaling.ReachSpots(art.Parts.Marks.Keys);
        scaling.ReachSpots(art.Alone);
        if (repeatsText)
            scaling.ReachAll(art.Parts.Texts.SelectMany(text => text.Glyphs.Keys));

        var glyphTransform = scaling.ToTransform();
        var areas = PaintedAreas(art, repeatsText);
        scaling.ReachAll(areas);
        return Draw(art, glyphTransform, new PaintRedraw(areas, scaling.ToTransform(), IsScaled: true), repeatsText,
            NewBox(box, width, height, turn));
    }

    private static CellRect NewBox(CellRect box, double width, double height, ArtTransform turn)
    {
        var (left, top) = (box.X + (box.Width - width) / 2, box.Y + (box.Height - height) / 2);
        var (from, to) = (turn.Map(new CanvasPoint(left, top)), turn.Map(new CanvasPoint(left + width, top + height)));
        return CellRect.FromEdges(Round(Math.Min(from.X, to.X)), Round(Math.Min(from.Y, to.Y)),
            Round(Math.Max(from.X, to.X)), Round(Math.Max(from.Y, to.Y)));

        static int Round(double edge) => (int)Math.Round(edge, MidpointRounding.AwayFromZero);
    }

    private static bool IsPainted(Cell cell) => cell.HasBackground || IsSpace(cell);

    private static bool IsSpace(Cell cell) => cell.HasGlyph && cell.Glyph == _space;

    // The painted cells that are redrawn on their own: those with no character, and what's painted beside them. What's
    // only painted behind characters goes where they go, such as the background of a line, or of text that keeps its
    // size.
    private static HashSet<CellPoint> PaintedAreas(ReadArt art, bool repeatsText)
    {
        var rest = art.Cells.Where(cell => IsPainted(cell.Value)).Select(cell => cell.Key).ToHashSet();
        var growingText = repeatsText ? art.Parts.Texts.SelectMany(text => text.Glyphs.Keys).ToHashSet() : [];
        var areas = new HashSet<CellPoint>();
        var toVisit = new Stack<CellPoint>(rest.Where(cell =>
            !art.Cells[cell].HasGlyph || IsSpace(art.Cells[cell]) || growingText.Contains(cell)));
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

    private ReadArt Read(IReadOnlyCollection<PlacedCell> cells)
    {
        var glyphs = cells.Where(cell => cell.Cell.HasGlyph && cell.Cell.Glyph != _space)
            .ToDictionary(cell => cell.Point, cell => cell.Cell.Glyph);
        var parts = ArtParts.Sort(glyphs);
        List<CellPoint> alone = [];
        var lines = LineArtReader.Read(parts.Lines, CellWidthToHeight, alone);
        return new ReadArt(cells.ToDictionary(cell => cell.Point, cell => cell.Cell), glyphs.Keys, parts, lines, alone);
    }

    // Text has to fit in the new box, if there is one.
    private PlacedCell[] Draw(ReadArt art, ArtTransform transform, PaintRedraw paint, bool repeatsText,
        CellRect? newBox)
    {
        var old = art.Cells;
        var colors = new NearestCells(art.GlyphCells, transform, CellWidthToHeight);
        var drawn = new Dictionary<CellPoint, Cell>();
        foreach (var (point, (glyph, from)) in DrawGlyphs(art, transform, repeatsText, newBox))
        {
            var source = from ?? colors.Find(point);
            var shown = source is { } cell ? old[cell] : default;
            var isInArea = source is { } painted && paint.Areas.Contains(painted);
            drawn[point] = Cell.FromGlyph(glyph, shown.Foreground, isInArea ? CellColor.Unset : shown.Background);
        }

        // Areas of backgrounds, and spaces that cover what's under them, are redrawn on their own, spot by spot.
        var scaledAreas = paint.IsScaled ? paint.Areas : null;
        foreach (var (point, from) in SpotRedrawer.Redraw(old.Keys, paint.Transform, scaledAreas))
        {
            if (!paint.Areas.Contains(from))
                continue;

            var cell = old[from];
            if (drawn.TryGetValue(point, out var glyph))
                drawn[point] = glyph.HasBackground ? glyph : glyph.WithBackground(cell.Background);
            else if (IsSpace(cell))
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
    private Dictionary<CellPoint, DrawnGlyph> DrawGlyphs(ReadArt art, ArtTransform transform, bool repeatsText,
        CellRect? newBox)
    {
        var orientation = NearestOrientation(transform);
        var parts = art.Parts;
        var marks = parts.Marks.Concat(art.Alone.Select(cell => KeyValuePair.Create(cell, TwinOf(parts.Lines[cell]))))
            .ToDictionary();

        var drawn = new Dictionary<CellPoint, DrawnGlyph>();
        if (parts.Shading.Count > 0)
        {
            foreach (var (point, glyph) in new ShadingRedrawer(parts.Shading, _glyphs).Redraw(transform))
                drawn[point] = new DrawnGlyph(glyph, From: null);
        }

        // A single stroke, such as a box's side when only one row of it is redrawn, is a line to the text too. Other
        // characters on their own aren't, so text goes over them.
        var alone = art.Alone.Where(cell => !LineStrokes.IsStroke(parts.Lines[cell])).ToHashSet();
        var oldLines = parts.Lines.Where(line => !alone.Contains(line.Key)).ToDictionary();
        var lines = new Dictionary<CellPoint, Rune>();
        foreach (var (point, from) in SpotRedrawer.Redraw(marks.Keys, transform))
        {
            drawn[point] = new DrawnGlyph(marks[from], from);
            if (oldLines.ContainsKey(from))
                lines[point] = marks[from];
        }

        foreach (var (point, glyph) in _lineDrawer.Draw(art.Lines, transform, TwinOf))
        {
            drawn[point] = new DrawnGlyph(glyph, From: null);
            lines[point] = glyph;
        }

        var scale = repeatsText ? ScaleOf(transform, orientation) : (1, 1);
        DrawTexts(parts.Texts, scale, transform, new TextPlacer(lines), new TextWalls(oldLines, transform), newBox,
            drawn);
        return drawn;

        Rune TwinOf(Rune glyph) => _twins.Find(glyph, orientation, _characterSet);
    }

    // Puts the texts' cells, each with the old cell it shows, about where the texts' middles go.
    private static void DrawTexts(IEnumerable<ArtText> texts, (double Across, double Down) scale,
        ArtTransform transform, TextPlacer placer, TextWalls walls, CellRect? newBox,
        Dictionary<CellPoint, DrawnGlyph> drawn)
    {
        foreach (var text in texts)
        {
            var cells = text.Repeated(scale.Across, scale.Down);
            var box = CellRect.Around(text.Glyphs.Keys);
            var middle = transform.Map(new CanvasPoint(box.X + box.Width / 2.0, box.Y + box.Height / 2.0));
            var (kept, moved) = newBox is { } inside
                ? placer.Fit(cells.Keys, middle, inside, walls.Around(box))
                : (cells.Keys, placer.Place(cells.Keys, middle));
            foreach (var cell in kept)
                drawn[cell.Offset(moved)] = new DrawnGlyph(text.Glyphs[cells[cell]], cells[cell]);
        }
    }

    // How much larger the transform makes art, across and down on screen, given the way it then stands.
    private (double Across, double Down) ScaleOf(ArtTransform transform, CellOrientation orientation)
    {
        var alongRows = LengthOf(transform.XToX, transform.XToY) / CellWidthToHeight;
        var alongColumns = LengthOf(transform.YToX, transform.YToY);
        return orientation.SwapsSides ? (alongColumns, alongRows) : (alongRows, alongColumns);

        double LengthOf(double across, double down) => Math.Sqrt(Square(across * CellWidthToHeight) + Square(down));
    }

    private static double Square(double value) => value * value;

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

    // Some art, sorted by how it's redrawn: all its cells, those with a character other than a space, and what's in them.
    // The characters that are alone are among the line characters, but no line meets at them.
    private sealed record ReadArt(Dictionary<CellPoint, Cell> Cells, IReadOnlyCollection<CellPoint> GlyphCells,
        ArtParts Parts, LineArt Lines, List<CellPoint> Alone);

    // Which old cells are painted areas and where they go. One that's a cell thick stays so unless it's scaled.
    private sealed record PaintRedraw(HashSet<CellPoint> Areas, ArtTransform Transform, bool IsScaled);

    // A character of the new art, with the old cell it shows if it's one in particular.
    private readonly record struct DrawnGlyph(Rune Glyph, CellPoint? From);

    // Finds the old character nearest where a new cell comes from. Redrawn characters lie at most about a cell from
    // where the old ones went, so it only looks at the cells around, which in art that got smaller are more old cells.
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
            var reachAcross = ReachFor(Math.Max(Math.Abs(_back.XToX), Math.Abs(_back.YToX)));
            var reachDown = ReachFor(Math.Max(Math.Abs(_back.XToY), Math.Abs(_back.YToY)));
            CellPoint? nearest = null;
            var least = double.PositiveInfinity;
            for (var y = from.Cell.Y - reachDown; y <= from.Cell.Y + reachDown; y++)
            {
                for (var x = from.Cell.X - reachAcross; x <= from.Cell.X + reachAcross; x++)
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

        private static int ReachFor(double oldCells) => (int)Math.Ceiling(Reach * Math.Max(1, oldCells));
    }
}
