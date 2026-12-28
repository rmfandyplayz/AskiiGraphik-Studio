// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools.Lines;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Draws a <see cref="LineArt"/> turned or scaled, with the characters the Line tool would use: Precise for ASCII lines
/// and the box styles for box-drawing ones (ADRs 0078 and 0081). Lines that come out flat or upright are moved to the
/// middles of their cells first, all of a line's cells the same way, so that they come out clean and still meet.
/// </summary>
internal sealed class LineArtDrawer(double cellWidthToHeight, IGlyphDensityProvider glyphs, CharacterSet characterSet)
{
    // A piece leaning less than this many degrees on screen from flat or upright is taken as flat or upright.
    private const double StraightDegrees = 5;

    // How far a node is taken off the border between two cells, and how near one counts as on it.
    private const double OffBorder = 1e-3;

    private static readonly Rune _low = new('_');
    private static readonly Rune _cornerBelow = new('.');
    private static readonly Rune _cornerAbove = new('\'');

    private readonly LineGlyphPicker _picker = new(cellWidthToHeight, glyphs, characterSet);

    /// <summary>The characters of <paramref name="art"/> as <paramref name="transform"/> leaves it.</summary>
    /// <param name="art">The lines, as they were.</param>
    /// <param name="transform">Where they go.</param>
    /// <param name="findTwin">What a character that stands where lines meet becomes.</param>
    public Dictionary<CellPoint, Rune> Draw(LineArt art, ArtTransform transform, Func<Rune, Rune> findTwin)
    {
        var points = art.Nodes.Select(transform.Map).ToArray();
        Straighten(art, points);
        var drawn = new Dictionary<CellPoint, Rune>();
        var arms = new Dictionary<CellPoint, (LineArms Arms, bool IsLow)>();
        foreach (var line in art.Lines)
        {
            if (line.Weight == LineWeight.None)
            {
                DrawSlants(line, points, drawn);
                AddStraights(line, points, arms);
            }
            else
            {
                DrawBoxLine(line, points, drawn);
            }
        }

        foreach (var (cell, (joined, isLow)) in arms)
        {
            // The end of a flat line gives way to a slope that begins there, as in \__/.
            var isFlatEnd = !joined.HasUpright &&
                            (joined.Left == LineWeight.None || joined.Right == LineWeight.None);
            if (isFlatEnd && drawn.ContainsKey(cell))
                continue;

            if (CharacterFor(joined, isLow) is { } glyph)
                drawn[cell] = glyph;
        }

        foreach (var (node, glyph) in art.Marks)
            drawn[points[node].Cell] = findTwin(glyph);

        foreach (var line in art.Lines)
            KeepShortLine(line, points, drawn);

        return drawn;
    }

    // A flat or upright line that begins and ends in one cell goes from none to another, so nothing has drawn it yet.
    private void KeepShortLine(ArtLine line, CanvasPoint[] points, Dictionary<CellPoint, Rune> drawn)
    {
        var cell = points[line.Nodes[0]].Cell;
        if (drawn.ContainsKey(cell) || line.Nodes.Any(node => points[node].Cell != cell))
            return;

        var (from, to) = (points[line.Nodes[0]], points[line.Nodes[^1]]);
        var isFlat = Math.Abs(to.X - from.X) * cellWidthToHeight >= Math.Abs(to.Y - from.Y);
        var arms = isFlat
            ? new LineArms { Left = LineWeight.Light, Right = LineWeight.Light }
            : new LineArms { Up = LineWeight.Light, Down = LineWeight.Light };
        if (CharacterFor(arms, line.IsLow && isFlat) is { } glyph)
            drawn[cell] = glyph;
    }

    // Everything joined by flat pieces goes to the middle of one row, and by upright ones to the middle of one column.
    private void Straighten(LineArt art, CanvasPoint[] points)
    {
        var rows = new Groups(points.Length);
        var columns = new Groups(points.Length);
        foreach (var (from, to) in art.Lines.SelectMany(PiecesOf))
        {
            var across = Math.Abs(points[to].X - points[from].X) * cellWidthToHeight;
            var down = Math.Abs(points[to].Y - points[from].Y);
            var degrees = Math.Atan2(down, across) * 180 / Math.PI;
            if (degrees < StraightDegrees)
                rows.Join(from, to);
            else if (degrees > 90 - StraightDegrees)
                columns.Join(from, to);
        }

        var straightRows = rows.OfSeveral();
        var straightColumns = columns.OfSeveral();
        MoveOffBorders(art, points, straightRows, straightColumns);
        var low = art.Lines.Where(line => line.IsLow).SelectMany(line => line.Nodes).ToHashSet();
        foreach (var row in straightRows)
        {
            var average = row.Average(node => points[node].Y);
            var middle = low.Contains(row[0]) ? BottomNear(average) : MiddleNear(average);
            foreach (var node in row)
                points[node] = points[node] with { Y = middle };
        }

        foreach (var column in straightColumns)
        {
            var middle = MiddleNear(column.Average(node => points[node].X));
            foreach (var node in column)
                points[node] = points[node] with { X = middle };
        }
    }

    // A slope often ends exactly where four cells meet, as / does at its cell's corner. It should end in the cell it
    // came through, not in the one past it.
    private static void MoveOffBorders(LineArt art, CanvasPoint[] points, List<int[]> rows, List<int[]> columns)
    {
        var inRows = rows.SelectMany(row => row).ToHashSet();
        var inColumns = columns.SelectMany(column => column).ToHashSet();
        var before = points.ToArray();
        var ways = new (double X, double Y)[points.Length];
        foreach (var (from, to) in art.Lines.SelectMany(PiecesOf))
        {
            var (x, y) = (before[to].X - before[from].X, before[to].Y - before[from].Y);
            ways[from] = (ways[from].X + x, ways[from].Y + y);
            ways[to] = (ways[to].X - x, ways[to].Y - y);
        }

        for (var node = 0; node < points.Length; node++)
        {
            var x = inColumns.Contains(node) ? points[node].X : Moved(points[node].X, ways[node].X);
            var y = inRows.Contains(node) ? points[node].Y : Moved(points[node].Y, ways[node].Y);
            points[node] = new CanvasPoint(x, y);
        }

        static double Moved(double value, double way)
        {
            var border = Math.Round(value);
            if (Math.Abs(value - border) >= OffBorder || Math.Abs(way) < OffBorder)
                return value;

            return border + Math.Sign(way) * OffBorder;
        }
    }

    // Allows for rounding where a line runs exactly between two cells.
    private static double MiddleNear(double value) => Math.Floor(value + 1e-6) + 0.5;

    // The bottom of the row whose bottom is nearest, a little inside it so that it counts as that row's.
    private static double BottomNear(double value) => Math.Round(value, MidpointRounding.AwayFromZero) - 1e-6;

    private static IEnumerable<(int From, int To)> PiecesOf(ArtLine line)
    {
        for (var index = 1; index < line.Nodes.Count; index++)
            yield return (line.Nodes[index - 1], line.Nodes[index]);

        if (line.IsClosed)
            yield return (line.Nodes[^1], line.Nodes[0]);
    }

    private void DrawBoxLine(ArtLine line, CanvasPoint[] points, Dictionary<CellPoint, Rune> drawn)
    {
        var path = PathOf(line, points);
        var picked = _picker.Pick(path, StyleOf(line.Weight), default);
        for (var index = 0; index < picked.Count; index++)
        {
            var (cell, glyph) = picked[index];
            if (drawn.TryGetValue(cell, out var existing))
                glyph = LineJoins.Join(glyph, LineJoins.Along(picked, index, path.IsClosed), existing);

            drawn[cell] = glyph;
        }
    }

    // The cells of the line's slopes, with the characters that follow them best. Each stretch between straight pieces is
    // a path of its own, so that a slope that ends on a flat line is still one in its last cell.
    private void DrawSlants(ArtLine line, CanvasPoint[] points, Dictionary<CellPoint, Rune> drawn)
    {
        foreach (var path in SlopesOf(line, points))
        {
            var cells = LinePathCells.Of(path, cellWidthToHeight);
            var precise = _picker.PrepareToMatch(path, LineStyle.Precise);
            for (var index = 0; index < cells.Count; index++)
            {
                cells[index] = cells[index] with { IsCorner = false };
                if (cells[index].DirectionX == 0 || cells[index].DirectionY == 0)
                    continue;

                drawn[cells[index].Cell] =
                    _picker.GlyphFor(cells, index, path.IsClosed, LineStyle.Precise, default, precise);
            }
        }
    }

    private static List<LinePath> SlopesOf(ArtLine line, CanvasPoint[] points)
    {
        var pieces = PiecesOf(line).ToList();
        var firstStraight = pieces.FindIndex(IsStraight);
        if (firstStraight < 0)
            return [PathOf(line, points)];

        // A closed line starts at a straight piece, so that no stretch goes on past its end.
        if (line.IsClosed)
            pieces = [.. pieces[firstStraight..], .. pieces[..firstStraight]];

        var paths = new List<LinePath>();
        List<int> nodes = [];
        foreach (var piece in pieces)
        {
            if (IsStraight(piece))
            {
                EndStretch();
                continue;
            }

            if (nodes.Count == 0)
                nodes.Add(piece.From);

            nodes.Add(piece.To);
        }

        EndStretch();
        return paths;

        bool IsStraight((int From, int To) piece) =>
            points[piece.From].X == points[piece.To].X || points[piece.From].Y == points[piece.To].Y;

        void EndStretch()
        {
            if (nodes.Count > 0)
                paths.Add(LinePath.Through(nodes.Select(node => points[node]), closed: false));

            nodes = [];
        }
    }

    // Which way the line leaves each cell of its flat and upright pieces, on top of the lines before.
    private static void AddStraights(ArtLine line, CanvasPoint[] points,
        Dictionary<CellPoint, (LineArms Arms, bool IsLow)> arms)
    {
        const LineWeight light = LineWeight.Light;
        foreach (var (one, other) in PiecesOf(line))
        {
            var (from, to) = (points[one], points[other]);
            if ((from.X == to.X) == (from.Y == to.Y))
                continue;

            var first = new CellPoint((int)Math.Floor(Math.Min(from.X, to.X)), (int)Math.Floor(Math.Min(from.Y, to.Y)));
            var last = new CellPoint((int)Math.Floor(Math.Max(from.X, to.X)), (int)Math.Floor(Math.Max(from.Y, to.Y)));
            for (var x = first.X; x < last.X; x++)
            {
                Add(new CellPoint(x, first.Y), new LineArms { Right = light });
                Add(new CellPoint(x + 1, first.Y), new LineArms { Left = light });
            }

            for (var y = first.Y; y < last.Y; y++)
            {
                Add(new CellPoint(first.X, y), new LineArms { Down = light });
                Add(new CellPoint(first.X, y + 1), new LineArms { Up = light });
            }
        }

        void Add(CellPoint cell, LineArms added)
        {
            var (existing, isLow) = arms.GetValueOrDefault(cell);
            arms[cell] = (added.Over(existing), isLow || line.IsLow);
        }
    }

    // A corner is a dot above its upright line or a quote below it, as in a rounded box.
    private static Rune? CharacterFor(LineArms arms, bool isLow)
    {
        if (isLow && arms.HasAcross)
            return LowCharacterFor(arms);

        var isCorner = arms.HasAcross && arms.HasUpright &&
                       (arms.Left == LineWeight.None || arms.Right == LineWeight.None) &&
                       (arms.Up == LineWeight.None || arms.Down == LineWeight.None);
        if (!isCorner)
            return LineJoins.AsciiFor(arms);

        return arms.Down != LineWeight.None ? _cornerBelow : _cornerAbove;
    }

    // Underscores lie on their cell's bottom, so an upright line below one begins in the next row, with nothing over
    // it at a corner, and one above it ends beside it.
    private static Rune? LowCharacterFor(LineArms arms)
    {
        if (arms.Up != LineWeight.None)
            return LineJoins.AsciiFor(new LineArms { Up = LineWeight.Light });

        if (arms.Down != LineWeight.None && (arms.Left == LineWeight.None || arms.Right == LineWeight.None))
            return null;

        return _low;
    }

    private static LinePath PathOf(ArtLine line, CanvasPoint[] points) =>
        LinePath.Through(line.Nodes.Select(node => points[node]), line.IsClosed);

    private static LineStyle StyleOf(LineWeight weight) => weight switch
    {
        LineWeight.Heavy => LineStyle.HeavyBox,
        LineWeight.Double => LineStyle.DoubleBox,
        _ => LineStyle.Box
    };

    // Nodes in groups that grow as they're joined.
    private sealed class Groups(int count)
    {
        private readonly int[] _parents = [.. Enumerable.Range(0, count)];

        public void Join(int one, int other) => _parents[RootOf(one)] = RootOf(other);

        public List<int[]> OfSeveral() =>
        [
            .. Enumerable.Range(0, _parents.Length).GroupBy(RootOf).Select(group => group.ToArray())
                .Where(group => group.Length > 1)
        ];

        private int RootOf(int node)
        {
            while (_parents[node] != node)
                node = _parents[node];

            return node;
        }
    }
}
