// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Reads line characters as the lines they draw: each character's strokes (<see cref="LineStrokes"/>), joined to those
/// in the cells around where their ends come near, then followed from end to end and smoothed. What it gives can be
/// turned or scaled and drawn again, which moving the characters themselves can't do.
/// </summary>
internal sealed class LineArtReader
{
    // How near a stroke's end has to come to another stroke, in cell heights, to be joined to it. Enough for the - and
    // the | of a corner with no character of its own.
    private const double StrokeReach = 0.56;

    // The same where a dot, a quote or an arrowhead is one of the two, whose place in the cell is less certain.
    private const double PointReach = 0.66;

    // The same between two of those: .' is a slope.
    private const double PointToPointReach = 0.8;

    // Strokes nearer than this touch, and need no other partner.
    private const double Touching = 0.02;

    // How far a line may stray from the straight one that replaces its small steps, in cell heights.
    private const double SmoothingTolerance = 0.3;

    private readonly double _cellWidthToHeight;
    private readonly List<Stroke> _strokes = [];
    private readonly Dictionary<CellPoint, List<int>> _strokesInCell = [];
    private readonly List<Node> _nodes = [];
    private readonly List<int> _parents = [];

    private LineArtReader(double cellWidthToHeight) => _cellWidthToHeight = cellWidthToHeight;

    /// <summary>Reads <paramref name="glyphs"/>, all of them line characters.</summary>
    /// <param name="glyphs">The characters and where they are.</param>
    /// <param name="cellWidthToHeight">How wide a cell looks next to its height.</param>
    /// <param name="alone">Gets the cells of dots, quotes, arrowheads and pluses that no line meets at.</param>
    public static LineArt Read(IReadOnlyDictionary<CellPoint, Rune> glyphs, double cellWidthToHeight,
        ICollection<CellPoint> alone)
    {
        var reader = new LineArtReader(cellWidthToHeight);
        foreach (var (cell, glyph) in glyphs.OrderBy(entry => entry.Key.Y).ThenBy(entry => entry.Key.X))
            reader.AddStrokes(cell, LineStrokes.Find(glyph)!);

        reader.JoinStrokes();
        return reader.Build(glyphs, alone);
    }

    private double Distance(CanvasPoint one, CanvasPoint other) =>
        Math.Sqrt(Square((one.X - other.X) * _cellWidthToHeight) + Square(one.Y - other.Y));

    private static double Square(double value) => value * value;

    private void AddStrokes(CellPoint cell, LineReading reading)
    {
        var inCell = new List<int>();
        var nodeAt = new Dictionary<CanvasPoint, int>();
        foreach (var (kind, from, to) in reading.Strokes)
        {
            inCell.Add(_strokes.Count);
            _strokes.Add(new Stroke(cell, kind, reading, NodeAt(from, kind), NodeAt(to, kind)));
        }

        _strokesInCell.Add(cell, inCell);

        int NodeAt(CanvasPoint point, StrokeKind kind)
        {
            if (!nodeAt.TryGetValue(point, out var node))
            {
                node = AddNode(new CanvasPoint(cell.X + point.X, cell.Y + point.Y), kind);
                nodeAt.Add(point, node);
            }

            return node;
        }
    }

    private int AddNode(CanvasPoint point, StrokeKind kind)
    {
        _nodes.Add(new Node(point, kind));
        _parents.Add(_parents.Count);
        return _nodes.Count - 1;
    }

    private void JoinStrokes()
    {
        List<(double Distance, int Node, Target Target)> joins = [];
        for (var index = 0; index < _strokes.Count; index++)
        {
            var stroke = _strokes[index];
            if (stroke.Kind == StrokeKind.Point)
            {
                AddPointJoins(index, joins);
                continue;
            }

            foreach (var node in new[] { stroke.From, stroke.To })
            {
                if (IsMiddleOfJunction(stroke, node))
                    continue;

                if (NearestTo(index, node, avoid: null) is { } target)
                    joins.Add((target.Distance, node, target));
            }
        }

        foreach (var (_, node, target) in joins.OrderBy(join => join.Distance))
            Join(node, target);
    }

    // The middle of a + or a ┌ is joined to its own arms, and those to the cells around.
    private static bool IsMiddleOfJunction(Stroke stroke, int node) =>
        stroke.Reading.IsJunction && node == stroke.From;

    // A dot is where up to two lines go on, on different sides of it.
    private void AddPointJoins(int index, List<(double Distance, int Node, Target Target)> joins)
    {
        var node = _strokes[index].From;
        if (NearestTo(index, node, avoid: null) is not { } first)
            return;

        joins.Add((first.Distance, node, first));
        if (NearestTo(index, node, avoid: _strokes[first.Stroke].Cell) is { } second)
            joins.Add((second.Distance, node, second));
    }

    // The nearest other stroke in the cells around for one of a stroke's ends to join, within reach. What's nearer the
    // stroke's other end is left to that one. The start of a - is within reach of the - after it, and joining that would
    // leave nothing of the first.
    private Target? NearestTo(int index, int node, CellPoint? avoid)
    {
        var stroke = _strokes[index];
        var end = _nodes[node].Point;
        var otherEnd = _nodes[node == stroke.From ? stroke.To : stroke.From].Point;
        Target? best = null;
        for (var y = stroke.Cell.Y - 1; y <= stroke.Cell.Y + 1; y++)
        {
            for (var x = stroke.Cell.X - 1; x <= stroke.Cell.X + 1; x++)
            {
                var cell = new CellPoint(x, y);
                if (cell == stroke.Cell || !_strokesInCell.TryGetValue(cell, out var others))
                    continue;

                if (avoid is { } taken && !IsOnAnotherSide(stroke.Cell, taken, cell))
                    continue;

                foreach (var other in others)
                {
                    if (CanJoin(stroke, _strokes[other]) && NearestOn(other, end, stroke.Kind) is var target &&
                        target.Distance <= ReachOf(stroke, _strokes[other]) &&
                        target.Distance <= Distance(otherEnd, target.Point) &&
                        (best is null || target.Distance < best.Value.Distance - Touching))
                    {
                        best = target;
                    }
                }
            }
        }

        return best;
    }

    // Whether two neighbours of a cell aren't next to each other.
    private static bool IsOnAnotherSide(CellPoint cell, CellPoint one, CellPoint other)
    {
        var (oneX, oneY) = (one.X - cell.X, one.Y - cell.Y);
        var (otherX, otherY) = (other.X - cell.X, other.Y - cell.Y);
        return Math.Abs(oneX - otherX) + Math.Abs(oneY - otherY) >= 2;
    }

    private static double ReachOf(Stroke one, Stroke other) => (one.Kind, other.Kind) switch
    {
        (StrokeKind.Point, StrokeKind.Point) => PointToPointReach,
        (StrokeKind.Point, _) or (_, StrokeKind.Point) => PointReach,
        _ => StrokeReach
    };

    // Two of the same character side by side, such as ||, are two lines. Only end to end are they one.
    private static bool CanJoin(Stroke one, Stroke other)
    {
        if (one.Kind != other.Kind)
            return true;

        var isBeside = one.Cell.Y == other.Cell.Y;
        var isAbove = one.Cell.X == other.Cell.X;
        return one.Kind switch
        {
            StrokeKind.Flat => !isAbove,
            StrokeKind.Upright => !isBeside,
            _ => true
        };
    }

    // The nearest place on a stroke: one of its ends, or anywhere along a flat or an upright one that a stroke of
    // another kind comes to.
    private Target NearestOn(int index, CanvasPoint end, StrokeKind kind)
    {
        var stroke = _strokes[index];
        var from = _nodes[stroke.From].Point;
        var to = _nodes[stroke.To].Point;
        var toFrom = Distance(end, from);
        var toTo = Distance(end, to);
        var nearest = toFrom <= toTo
            ? new Target(index, stroke.From, from, toFrom)
            : new Target(index, stroke.To, to, toTo);
        if (stroke.Kind == kind || stroke.Kind is not (StrokeKind.Flat or StrokeKind.Upright))
            return nearest;

        CanvasPoint along;
        if (stroke.Kind == StrokeKind.Flat)
            along = new CanvasPoint(Math.Clamp(end.X, Math.Min(from.X, to.X), Math.Max(from.X, to.X)), from.Y);
        else
            along = new CanvasPoint(from.X, Math.Clamp(end.Y, Math.Min(from.Y, to.Y), Math.Max(from.Y, to.Y)));

        var distance = Distance(end, along);
        return distance < nearest.Distance - Touching ? new Target(index, null, along, distance) : nearest;
    }

    private void Join(int node, Target target)
    {
        var other = target.Node;
        if (other is null)
        {
            other = AddNode(target.Point, _strokes[target.Stroke].Kind);
            _strokes[target.Stroke].Between.Add(other.Value);
        }

        var (one, two) = (RootOf(node), RootOf(other.Value));
        if (one != two)
            _parents[Math.Max(one, two)] = Math.Min(one, two);
    }

    private int RootOf(int node)
    {
        while (_parents[node] != node)
            node = _parents[node];

        return node;
    }

    private LineArt Build(IReadOnlyDictionary<CellPoint, Rune> glyphs, ICollection<CellPoint> alone)
    {
        var members = new Dictionary<int, List<Node>>();
        for (var node = 0; node < _nodes.Count; node++)
        {
            var root = RootOf(node);
            if (!members.TryGetValue(root, out var group))
                members[root] = group = [];

            group.Add(_nodes[node]);
        }

        var points = new CanvasPoint[_nodes.Count];
        foreach (var (root, group) in members)
            points[root] = PlaceOf(group);

        var graph = new LineGraph();
        foreach (var stroke in _strokes)
        {
            if (stroke.Kind == StrokeKind.Point || IsLooseArm(stroke, glyphs, members))
                continue;

            if (glyphs[stroke.Cell].Value == '"' && members[RootOf(stroke.From)].Count == 1 &&
                members[RootOf(stroke.To)].Count == 1)
            {
                alone.Add(stroke.Cell);
                continue;
            }

            var stops = stroke.Between.Append(stroke.To)
                .OrderBy(node => Distance(_nodes[node].Point, _nodes[stroke.From].Point));
            var before = RootOf(stroke.From);
            foreach (var stop in stops.Select(RootOf))
            {
                if (stop != before)
                    graph.Add(before, stop, stroke.Reading.Weight, glyphs[stroke.Cell]);

                before = stop;
            }
        }

        var lines = graph.Lines().Select(line => Smoothed(line, points)).ToArray();
        return new LineArt(points, lines, [.. MarksOf(glyphs, members, graph, alone)]);
    }

    // An arm of a + that meets nothing isn't a line: +-- is only a line's end.
    private bool IsLooseArm(Stroke stroke, IReadOnlyDictionary<CellPoint, Rune> glyphs,
        Dictionary<int, List<Node>> members) =>
        glyphs[stroke.Cell].Value == '+' && members[RootOf(stroke.To)].Count == 1;

    // Where strokes meet: along the flat one and the upright one, which keep their places, so that long straight lines
    // stay straight and only slanted ones bend to them.
    private static CanvasPoint PlaceOf(List<Node> members)
    {
        var uprights = members.Where(member => member.Kind == StrokeKind.Upright).ToArray();
        var flats = members.Where(member => member.Kind == StrokeKind.Flat).ToArray();
        var others = members.Where(member => member.Kind is StrokeKind.Slanted or StrokeKind.Point).ToArray();
        var across = uprights.Length > 0 ? uprights : others.Length > 0 ? others : flats;
        var down = flats.Length > 0 ? flats : others.Length > 0 ? others : uprights;
        return new CanvasPoint(across.Average(member => member.Point.X), down.Average(member => member.Point.Y));
    }

    private IEnumerable<LineMark> MarksOf(IReadOnlyDictionary<CellPoint, Rune> glyphs,
        Dictionary<int, List<Node>> members, LineGraph graph, ICollection<CellPoint> alone)
    {
        foreach (var (cell, strokes) in _strokesInCell)
        {
            var stroke = _strokes[strokes[0]];
            if (stroke.Kind != StrokeKind.Point && !stroke.Reading.IsJunction)
                continue;

            var root = RootOf(stroke.From);
            var glyph = glyphs[cell];
            if (graph.IsEmptyAt(root) && members[root].Count == 1)
            {
                alone.Add(cell);
                continue;
            }

            if (stroke.Reading.IsJunction || glyph.Value is '<' or '>' or '^' or 'v')
                yield return new LineMark(root, glyph);
        }
    }

    // Replaces a line's small steps, which come from drawing with characters, with straight pieces near them.
    private ArtLine Smoothed(ArtLine line, CanvasPoint[] points)
    {
        var nodes = line.Nodes;
        if (!line.IsClosed)
            return line with { Nodes = Simplify(nodes, points) };

        // A closed line is cut at the node farthest from its first, and each half smoothed.
        var farthest = Enumerable.Range(0, nodes.Count).MaxBy(index => Distance(points[nodes[index]], points[nodes[0]]));
        if (farthest == 0)
            return line;

        var there = Simplify([.. nodes.Take(farthest + 1)], points);
        var back = Simplify([.. nodes.Skip(farthest), nodes[0]], points);
        return line with { Nodes = [.. there.SkipLast(1), .. back.SkipLast(1)] };
    }

    // The Douglas-Peucker way: a line that strays too far from the straight one between its ends is cut where it
    // strays most, and each part taken in turn.
    private List<int> Simplify(IReadOnlyList<int> nodes, CanvasPoint[] points)
    {
        List<int> kept = [nodes[0]];
        KeepBetween(0, nodes.Count - 1);
        kept.Add(nodes[^1]);
        return kept;

        void KeepBetween(int first, int last)
        {
            var farthest = -1;
            var most = SmoothingTolerance;
            for (var index = first + 1; index < last; index++)
            {
                var distance = DistanceTo(points[nodes[index]], points[nodes[first]], points[nodes[last]]);
                if (distance <= most)
                    continue;

                most = distance;
                farthest = index;
            }

            if (farthest < 0)
                return;

            KeepBetween(first, farthest);
            kept.Add(nodes[farthest]);
            KeepBetween(farthest, last);
        }
    }

    private double DistanceTo(CanvasPoint point, CanvasPoint from, CanvasPoint to)
    {
        var (acrossLine, downLine) = ((to.X - from.X) * _cellWidthToHeight, to.Y - from.Y);
        var (across, down) = ((point.X - from.X) * _cellWidthToHeight, point.Y - from.Y);
        var length = Square(acrossLine) + Square(downLine);
        var share = length == 0 ? 0 : Math.Clamp((across * acrossLine + down * downLine) / length, 0, 1);
        return Math.Sqrt(Square(across - share * acrossLine) + Square(down - share * downLine));
    }

    private readonly record struct Node(CanvasPoint Point, StrokeKind Kind);

    // Where an end could join a stroke: at one of its nodes, or, with none, at a place along it.
    private readonly record struct Target(int Stroke, int? Node, CanvasPoint Point, double Distance);

    private sealed record Stroke(CellPoint Cell, StrokeKind Kind, LineReading Reading, int From, int To)
    {
        // Nodes along the stroke that others joined.
        public List<int> Between { get; } = [];
    }
}
