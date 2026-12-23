// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Lines;

/// <summary>
/// A line drawn by hand (ADR 0091): the cells the pointer goes through, in order, each with its character. A hand
/// wobbles, so the way the line runs through a cell is measured from a few cells before it to a few after, along where
/// the pointer really went rather than from cell to cell. That's why the last few characters can still change as the
/// line goes on.
/// </summary>
/// <param name="picker">Chooses the characters.</param>
/// <param name="style">The style they're in.</param>
/// <param name="singleCharacter">The character of <see cref="LineStyle.SingleCharacter"/>.</param>
/// <param name="isPixelPerfect">
/// Whether a cell where the line turns from one side of it to the next is left out, so that the line steps diagonally.
/// </param>
/// <param name="cellWidthToHeight">How wide a cell looks next to its height.</param>
internal sealed class FreehandLine(
    LineGlyphPicker picker,
    LineStyle style,
    Rune singleCharacter,
    bool isPixelPerfect,
    double cellWidthToHeight)
{
    // How many cells before and after a cell say which way the line runs there, not counting those past a corner.
    private const int Reach = 2;

    // How far back a new cell can change characters: it can make a corner of the cell that far before it, which then
    // cuts short what the cells up to that far before the corner go by.
    private const int CellsThatCanChange = 2 * Reach;

    // A cell where the line turns from one side to the next is a corner when the line really turns there, by at least
    // this much as it looks on screen, rather than taking one of a slope's steps. Turning back the way it came isn't.
    private const double CornerFromDegrees = 70;
    private const double CornerToDegrees = 150;

    private readonly LineStyle _style = picker.Drawn(style);
    private readonly List<LinePathCell> _cells = [];
    private readonly List<LineGlyph> _glyphs = [];

    // Where the pointer was as it went through each cell.
    private readonly List<CanvasPoint> _points = [];
    private readonly Dictionary<CellPoint, int> _timesPassed = [];
    private readonly HashSet<CellPoint> _changed = [];
    private CanvasPoint _pointer;

    /// <summary>
    /// The line's cells in the order it goes, each with its character. A cell it crosses again is there twice.
    /// </summary>
    public IReadOnlyList<LineGlyph> Glyphs => _glyphs;

    /// <summary>
    /// Goes on to <paramref name="cell"/>, straight from where it was, or starts there. The pointer is at
    /// <paramref name="point"/> in it.
    /// </summary>
    /// <returns>
    /// Every cell that may look different now, those left out again included. It's reused by the next call.
    /// </returns>
    public IReadOnlySet<CellPoint> MoveTo(CellPoint cell, CanvasPoint point)
    {
        _changed.Clear();
        var firstNew = _cells.Count;
        if (_cells.Count == 0)
        {
            Append(cell, point);
        }
        else if (cell != _cells[^1].Cell)
        {
            var steps = CellLine.Between(_cells[^1].Cell, cell).Skip(1).ToList();
            for (var step = 0; step < steps.Count; step++)
                firstNew = Math.Min(firstNew, Append(steps[step], Lerp(_pointer, point, (step + 1.0) / steps.Count)));
        }
        else if (_cells.Count > 1)
        {
            // The line starts where it was pressed, but its last cell follows the pointer.
            firstNew--;
            _points[^1] = point;
        }

        _pointer = point;
        Refresh(Math.Max(firstNew - CellsThatCanChange, 0));
        return _changed;
    }

    /// <summary>Where in <see cref="Glyphs"/> the line goes through <paramref name="cell"/>, in order.</summary>
    public IReadOnlyList<int> PassesThrough(CellPoint cell)
    {
        // From the end, as it's asked about the cells that changed, which are there.
        var passes = new int[_timesPassed.GetValueOrDefault(cell)];
        var missing = passes.Length;
        for (var index = _glyphs.Count - 1; missing > 0; index--)
        {
            if (_glyphs[index].Cell == cell)
                passes[--missing] = index;
        }

        return passes;
    }

    private int Append(CellPoint cell, CanvasPoint point)
    {
        if (isPixelPerfect && _cells.Count >= 2 && TouchOnlyAtACorner(_cells[^2].Cell, cell))
            RemoveLast();

        _cells.Add(new LinePathCell(cell, 1, 0, IsCorner: false));
        _points.Add(point);
        _glyphs.Add(new LineGlyph(cell, default));
        _timesPassed[cell] = _timesPassed.GetValueOrDefault(cell) + 1;
        return _cells.Count - 1;
    }

    private void RemoveLast()
    {
        var cell = _cells[^1].Cell;
        _timesPassed[cell]--;
        _changed.Add(cell);
        _cells.RemoveAt(_cells.Count - 1);
        _points.RemoveAt(_points.Count - 1);
        _glyphs.RemoveAt(_glyphs.Count - 1);
    }

    // Two such cells of a line that aren't next to each other in it have one between them that turns a corner.
    private static bool TouchOnlyAtACorner(CellPoint first, CellPoint second) =>
        Math.Abs(first.X - second.X) == 1 && Math.Abs(first.Y - second.Y) == 1;

    private void Refresh(int from)
    {
        for (var index = from; index < _cells.Count; index++)
            _cells[index] = _cells[index] with { IsCorner = IsCorner(index) };

        for (var index = from; index < _cells.Count; index++)
        {
            var (across, down) = DirectionAt(index);
            var point = _points[index];
            var onLine = LinePathCells.CellOnPiece(_cells[index].Cell, point,
                new CanvasPoint(point.X + across, point.Y + down));
            _cells[index] = onLine with { IsCorner = _cells[index].IsCorner };
        }

        // Only the part these cells are on, which is all that can lie in them, apart from where the line crosses itself.
        var nearby = LinePath.Through(_points.Skip(from - Reach), closed: false);
        var precise = picker.PrepareToMatch(nearby, _style);
        for (var index = from; index < _cells.Count; index++)
        {
            var cell = _cells[index].Cell;
            var glyph = picker.GlyphFor(_cells, index, isClosed: false, _style, singleCharacter, precise);
            _glyphs[index] = new LineGlyph(cell, glyph);
            _changed.Add(cell);
        }
    }

    private (double Across, double Down) DirectionAt(int index)
    {
        var before = Reached(index, -1);
        var after = Reached(index, 1);
        var across = _points[after].X - _points[before].X;
        var down = _points[after].Y - _points[before].Y;
        if (Math.Max(Math.Abs(across), Math.Abs(down)) >= 1)
            return (across, down);

        // Too short to say, as where the line has only just begun or turns back the way it came. The cells say more.
        var steps = Between(before, after);
        if (steps == default)
            steps = Between(before, index);

        return steps == default ? (1, 0) : steps;
    }

    // The cell `Reach` cells from the one at `index`, or a nearer one where the line ends or turns a corner first.
    private int Reached(int index, int step)
    {
        var reached = index;
        for (var count = 0; count < Reach; count++)
        {
            var next = reached + step;
            if (next < 0 || next >= _cells.Count)
                break;

            reached = next;
            if (_cells[reached].IsCorner)
                break;
        }

        return reached;
    }

    private (double Across, double Down) Between(int first, int second)
    {
        var from = _cells[first].Cell;
        var to = _cells[second].Cell;
        return (to.X - from.X, to.Y - from.Y);
    }

    private bool IsCorner(int index)
    {
        if (index < Reach || index + Reach >= _cells.Count)
            return false;

        if (!TouchOnlyAtACorner(_cells[index - 1].Cell, _cells[index + 1].Cell))
            return false;

        var turn = LinePathCells.TurnInDegrees(_points[index - Reach], _points[index], _points[index + Reach],
            cellWidthToHeight);
        return turn is >= CornerFromDegrees and <= CornerToDegrees;
    }

    private static CanvasPoint Lerp(CanvasPoint from, CanvasPoint to, double share) =>
        new(from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share);
}
