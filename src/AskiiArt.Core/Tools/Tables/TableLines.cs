// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Tables;

/// <summary>
/// A table's lines in one direction (ADR 0089): the canvas columns its upright lines are in, or the canvas rows its
/// flat ones are in. The first and the last are the table's border and the others its dividers. There's always at least
/// one cell of the canvas between two lines, and at least one cell of the table. It never changes; every edit makes
/// another.
/// </summary>
internal sealed class TableLines : IEquatable<TableLines>
{
    /// <summary>The most cells a table has in one direction.</summary>
    public const int MostCells = 30;

    // How far apart two lines are at least, which leaves one cell of the canvas between them.
    private const int ClosestDistance = 2;

    private readonly int[] _positions;

    private TableLines(int[] positions) => _positions = positions;

    /// <summary>Where the lines are, in order.</summary>
    public IReadOnlyList<int> Positions => _positions;

    /// <summary>Where the border's first line is.</summary>
    public int First => _positions[0];

    /// <summary>Where the border's last line is.</summary>
    public int Last => _positions[^1];

    /// <summary>How many of the table's cells the lines make, its columns or its rows.</summary>
    public int CellCount => _positions.Length - 1;

    /// <summary>Where the line at <paramref name="index"/> is.</summary>
    public int this[int index] => _positions[index];

    /// <summary>
    /// Lines from <paramref name="first"/> to <paramref name="last"/> that make <paramref name="cellCount"/> cells, or
    /// as many as fit, all as wide as each other. What's left over makes the first cells one wider each. Null when not
    /// even one cell fits.
    /// </summary>
    public static TableLines? Even(int first, int last, int cellCount)
    {
        var fitting = (last - first) / ClosestDistance;
        if (fitting < 1)
            return null;

        var cells = Math.Clamp(cellCount, 1, Math.Min(fitting, MostCells));
        var (distance, leftOver) = Math.DivRem(last - first, cells);
        var positions = new int[cells + 1];
        positions[0] = first;
        for (var index = 1; index < positions.Length; index++)
        {
            var isWider = index <= leftOver;
            positions[index] = positions[index - 1] + distance + (isWider ? 1 : 0);
        }

        return new TableLines(positions);
    }

    /// <summary>Whether the line at <paramref name="index"/> is the border's rather than a divider.</summary>
    public bool IsBorder(int index) => index == 0 || index == _positions.Length - 1;

    /// <summary>The line at <paramref name="position"/>, or null when there's none.</summary>
    public int? IndexAt(int position)
    {
        var index = Array.BinarySearch(_positions, position);
        return index >= 0 ? index : null;
    }

    /// <summary>The line whose middle is nearest to <paramref name="point"/>, in cells with fractions.</summary>
    public int NearestTo(double point)
    {
        var nearest = 0;
        for (var index = 1; index < _positions.Length; index++)
        {
            if (DistanceTo(index, point) < DistanceTo(nearest, point))
                nearest = index;
        }

        return nearest;
    }

    /// <summary>How far <paramref name="point"/> is from the middle of the line at <paramref name="index"/>.</summary>
    public double DistanceTo(int index, double point) => Math.Abs(point - (_positions[index] + 0.5));

    /// <summary>The same border with its cells all as wide as each other, as <see cref="Even"/> makes them.</summary>
    public TableLines WithCells(int cellCount) => Even(First, Last, cellCount)!;

    /// <summary>
    /// The line at <paramref name="index"/> moved to <paramref name="position"/>, or as near to it as it can go. A
    /// divider stays between the lines beside it. The border's lines take the dividers with them, spread as they were,
    /// and stay far enough apart for every cell.
    /// </summary>
    public TableLines Move(int index, int position)
    {
        if (index == 0)
            return Resize(Math.Min(position, Last - CellCount * ClosestDistance), Last);

        if (index == _positions.Length - 1)
            return Resize(First, Math.Max(position, First + CellCount * ClosestDistance));

        var moved = (int[])_positions.Clone();
        moved[index] = Math.Clamp(position, _positions[index - 1] + ClosestDistance,
            _positions[index + 1] - ClosestDistance);
        return new TableLines(moved);
    }

    /// <summary>All of them moved <paramref name="distance"/> columns or rows.</summary>
    public TableLines MovedBy(int distance) => new([.. _positions.Select(position => position + distance)]);

    /// <summary>Whether a divider fits at <paramref name="position"/>.</summary>
    public bool CanAddAt(int position) =>
        CellCount < MostCells && position > First && position < Last &&
        Array.TrueForAll(_positions, line => Math.Abs(line - position) >= ClosestDistance);

    /// <summary>With a divider at <paramref name="position"/>, where <see cref="CanAddAt"/> says one fits.</summary>
    public TableLines AddAt(int position)
    {
        if (!CanAddAt(position))
            throw new ArgumentOutOfRangeException(nameof(position), position, "No divider fits there.");

        return new TableLines([.. _positions.Append(position).Order()]);
    }

    /// <summary>Without the divider at <paramref name="index"/>.</summary>
    public TableLines Remove(int index)
    {
        if (IsBorder(index))
            throw new ArgumentOutOfRangeException(nameof(index), index, "The border can't be removed.");

        return new TableLines([.. _positions.Where((_, other) => other != index)]);
    }

    /// <inheritdoc/>
    public bool Equals(TableLines? other) => other is not null && _positions.AsSpan().SequenceEqual(other._positions);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as TableLines);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(CellCount, First, Last);

    // Each divider keeps its share of the way across, as near as whole cells allow, and leaves room for the lines on
    // either side of it.
    private TableLines Resize(int first, int last)
    {
        var positions = new int[_positions.Length];
        positions[0] = first;
        positions[^1] = last;
        for (var index = 1; index < positions.Length - 1; index++)
        {
            var share = (double)(_positions[index] - First) / (Last - First);
            var wanted = first + (int)Math.Round(share * (last - first), MidpointRounding.AwayFromZero);
            var linesAfter = positions.Length - 1 - index;
            positions[index] = Math.Clamp(wanted, positions[index - 1] + ClosestDistance,
                last - linesAfter * ClosestDistance);
        }

        return new TableLines(positions);
    }
}
