// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// A gradient along a straight line (ADR 0084): where the line runs, and two or more nodes on it, one at each end. It
/// never changes; every edit makes another, so the Gradient tool can keep each as an undo step. Distances along the
/// line are as they look on screen, where a cell is usually narrower than it's tall.
/// </summary>
public sealed class Gradient : IEquatable<Gradient>
{
    /// <summary>A gradient keeps at least this many nodes, its two ends.</summary>
    public const int FewestNodes = 2;

    private readonly GradientNode[] _nodes;

    // The nodes are in order, the first at position 0 and the last at 1.
    private Gradient(CanvasPoint start, CanvasPoint end, GradientNode[] nodes)
    {
        Start = start;
        End = end;
        _nodes = nodes;
    }

    /// <summary>Where the line starts, in cells with fractions.</summary>
    public CanvasPoint Start { get; }

    /// <summary>Where the line ends.</summary>
    public CanvasPoint End { get; }

    /// <summary>The nodes, in order along the line. The first and the last are its ends.</summary>
    public IReadOnlyList<GradientNode> Nodes => _nodes;

    /// <summary>A gradient of two nodes, one at each end of the line, with the values in <paramref name="ends"/>.
    /// </summary>
    public static Gradient Between(CanvasPoint start, CanvasPoint end, GradientEnds ends)
    {
        ArgumentNullException.ThrowIfNull(ends);
        return new Gradient(start, end,
        [
            new GradientNode(0, 0, ends.StartInk, ends.StartDensity),
            new GradientNode(1, 1, ends.EndInk, ends.EndDensity)
        ]);
    }

    /// <summary>The node with <paramref name="id"/>, or null when the gradient has none.</summary>
    public GradientNode? Find(int id)
    {
        var index = IndexOf(id);
        return index < 0 ? null : _nodes[index];
    }

    /// <summary>Whether the node with <paramref name="id"/> is one of the line's ends.</summary>
    public bool IsEnd(int id) => _nodes[0].Id == id || _nodes[^1].Id == id;

    /// <summary>Where <paramref name="position"/> along the line is on the canvas.</summary>
    public CanvasPoint PointAt(double position) =>
        new(Start.X + (End.X - Start.X) * position, Start.Y + (End.Y - Start.Y) * position);

    /// <summary>
    /// How far along the line <paramref name="point"/> is, going straight across to the line as it looks on screen: 0
    /// beside its start and 1 beside its end, and less or more past them.
    /// </summary>
    public double PositionOf(CanvasPoint point, double cellWidthToHeight)
    {
        var along = Along(cellWidthToHeight);
        return along.AtOrigin + point.X * along.PerColumn + point.Y * along.PerRow;
    }

    /// <summary>
    /// <see cref="PositionOf"/> as a sum, for working out many points: the position at the canvas's top-left corner,
    /// and how much each column to the right and each row down adds.
    /// </summary>
    internal (double AtOrigin, double PerColumn, double PerRow) Along(double cellWidthToHeight)
    {
        var across = (End.X - Start.X) * cellWidthToHeight;
        var down = End.Y - Start.Y;
        var lengthSquared = across * across + down * down;
        if (lengthSquared == 0)
            return (0, 0, 0);

        var perColumn = across * cellWidthToHeight / lengthSquared;
        var perRow = down / lengthSquared;
        return (-(Start.X * perColumn + Start.Y * perRow), perColumn, perRow);
    }

    /// <summary>
    /// The gradient with <paramref name="changed"/>'s character and density for the node with its id, which stays where
    /// it is.
    /// </summary>
    public Gradient With(GradientNode changed)
    {
        var index = RequireIndexOf(changed.Id);
        var nodes = _nodes.ToArray();
        nodes[index] = changed with { Position = nodes[index].Position };
        return new Gradient(Start, End, nodes);
    }

    /// <summary>The gradient with a node added at <paramref name="position"/> along the line, and the new node.</summary>
    public (Gradient Gradient, GradientNode Added) Add(double position, GradientInk ink, double density)
    {
        var added = new GradientNode(_nodes.Max(node => node.Id) + 1, Math.Clamp(position, 0, 1), ink, density);
        var index = 1;
        while (index < _nodes.Length - 1 && _nodes[index].Position <= added.Position)
            index++;

        return (new Gradient(Start, End, [.. _nodes[..index], added, .. _nodes[index..]]), added);
    }

    /// <summary>
    /// The gradient with a middle node slid to <paramref name="position"/>, kept between the line's ends. It can pass
    /// other middle nodes; sliding it right onto one leaves them in the order they were in.
    /// </summary>
    public Gradient Slide(int id, double position)
    {
        if (IsEnd(id))
            throw new ArgumentException("The node is one of the line's ends.", nameof(id));

        var from = RequireIndexOf(id);
        var slid = _nodes[from] with { Position = Math.Clamp(position, 0, 1) };
        var before = new List<GradientNode> { _nodes[0] };
        var after = new List<GradientNode>();
        for (var index = 1; index < _nodes.Length - 1; index++)
        {
            if (index == from)
                continue;

            var other = _nodes[index];
            if (other.Position < slid.Position || (other.Position == slid.Position && index < from))
                before.Add(other);
            else
                after.Add(other);
        }

        return new Gradient(Start, End, [.. before, slid, .. after, _nodes[^1]]);
    }

    /// <summary>
    /// The gradient with the end of the line that has <paramref name="id"/> moved to <paramref name="point"/>. The
    /// middle nodes keep their places along the line.
    /// </summary>
    public Gradient MoveEnd(int id, CanvasPoint point)
    {
        if (id == _nodes[0].Id)
            return new Gradient(point, End, _nodes);

        if (id == _nodes[^1].Id)
            return new Gradient(Start, point, _nodes);

        throw new ArgumentException("The node isn't one of the line's ends.", nameof(id));
    }

    /// <summary>
    /// The gradient without the node that has <paramref name="id"/>. Without one of its ends, the line starts or ends
    /// at the next node instead, and the others stay where they are on the canvas.
    /// </summary>
    /// <exception cref="InvalidOperationException">The gradient has only its ends.</exception>
    public Gradient Remove(int id)
    {
        if (_nodes.Length <= FewestNodes)
            throw new InvalidOperationException("A gradient keeps at least two nodes.");

        var index = RequireIndexOf(id);
        GradientNode[] rest = [.. _nodes[..index], .. _nodes[(index + 1)..]];
        if (index == 0)
            return KeepPart(rest, rest[0].Position, 1);

        if (index == _nodes.Length - 1)
            return KeepPart(rest, 0, rest[^1].Position);

        return new Gradient(Start, End, rest);
    }

    /// <inheritdoc/>
    public bool Equals(Gradient? other) =>
        other is not null && Start == other.Start && End == other.End && _nodes.AsSpan().SequenceEqual(other._nodes);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Gradient);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Start);
        hash.Add(End);
        foreach (var node in _nodes)
            hash.Add(node);

        return hash.ToHashCode();
    }

    // The part of the line between two positions, with these nodes. Where the two are one point, as once a node has been
    // slid right onto the other end, the line stays as it is rather than shrink to nothing.
    private Gradient KeepPart(GradientNode[] nodes, double from, double to)
    {
        var length = to - from;
        for (var index = 1; index < nodes.Length - 1 && length > 0; index++)
            nodes[index] = nodes[index] with { Position = (nodes[index].Position - from) / length };

        nodes[0] = nodes[0] with { Position = 0 };
        nodes[^1] = nodes[^1] with { Position = 1 };
        if (length <= 0)
            return new Gradient(Start, End, nodes);

        return new Gradient(PointAt(from), PointAt(to), nodes);
    }

    private int IndexOf(int id) => Array.FindIndex(_nodes, node => node.Id == id);

    private int RequireIndexOf(int id)
    {
        var index = IndexOf(id);
        if (index < 0)
            throw new ArgumentException($"The gradient has no node {id}.", nameof(id));

        return index;
    }
}
