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
/// <remarks>
/// The pointer crosses from cell to cell through their sides, so a slope turns a corner at each of its steps, where two
/// cells share a column, or a row where the line is steep. One of the two can be left out: the one the line runs
/// through less of, which is only known when it goes on to the next column. So the line takes the cells that the Line
/// tool takes, and no character is picked for a cell that the line barely touches.
/// </remarks>
/// <param name="picker">Chooses the characters.</param>
/// <param name="style">The style they're in.</param>
/// <param name="singleCharacter">The character of <see cref="LineStyle.SingleCharacter"/>.</param>
/// <param name="isPixelPerfect">
/// Whether one of the cells is left out wherever the line turns from one side of a cell to the next, so that it steps
/// diagonally. Otherwise that's only done for cells it passed over between two of the pointer's positions.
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

    // The pointer's last bit of way in a cell it has only just entered, or left the first one by, is too short to say
    // which way the line runs on from its end.
    private const double ShortestEndPiece = 0.75;

    // How far from the top and the bottom of a cell the line is always measured, in cell heights. Nearer than that it
    // would only show in a corner of the cell, and what's inked there is a slash, whichever way the line runs.
    private const double MeasuredInside = 0.1;

    private readonly LineStyle _style = picker.Drawn(style);
    private readonly List<Passed> _passed = [];
    private readonly List<LinePathCell> _cells = [];
    private readonly List<LineGlyph> _glyphs = [];
    private readonly Dictionary<CellPoint, int> _timesPassed = [];
    private readonly HashSet<CellPoint> _changed = [];

    // Where the line has got to, in its last cell.
    private CanvasPoint _end;

    // The cell left out where the line last turned a corner, while it may still turn out to be the better one to keep
    // than the last cell.
    private Passed? _leftOut;

    // The first of the cells that the call going on has added or changed.
    private int _firstNew;

    /// <summary>
    /// The line's cells in the order it goes, each with its character. A cell it crosses again is there twice.
    /// </summary>
    public IReadOnlyList<LineGlyph> Glyphs => _glyphs;

    /// <summary>Goes on straight to <paramref name="pointer"/>, or starts there.</summary>
    /// <returns>
    /// Every cell that may look different now, those left out again included. It's reused by the next call.
    /// </returns>
    public IReadOnlySet<CellPoint> MoveTo(CanvasPoint pointer)
    {
        _changed.Clear();
        _firstNew = Math.Max(_passed.Count - 1, 0);
        if (_passed.Count == 0)
        {
            _end = pointer;
            Add(new Passed(pointer.Cell, pointer));
        }
        else
        {
            foreach (var (next, crossing) in CellsOnTheWay(_passed[^1].Cell, _end, pointer))
            {
                MoveInLastCell(crossing);
                GoOnTo(new Passed(next, crossing));
            }

            MoveInLastCell(pointer);
        }

        _passed[^1] = _passed[^1] with { HeldThePointer = true };
        Refresh(Math.Max(_firstNew - CellsThatCanChange, 0));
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

    // Each cell after `cell` that the straight way from `from`, in it, to `to` goes through, with where it enters it.
    // Each is beside, above or below the one before.
    private static IEnumerable<(CellPoint Cell, CanvasPoint Crossing)> CellsOnTheWay(CellPoint cell, CanvasPoint from,
        CanvasPoint to)
    {
        var lastCell = to.Cell;
        var stepX = Math.Sign(lastCell.X - cell.X);
        var stepY = Math.Sign(lastCell.Y - cell.Y);
        while (cell != lastCell)
        {
            var shareToSide = double.PositiveInfinity;
            if (cell.X != lastCell.X)
                shareToSide = (cell.X + Math.Max(stepX, 0) - from.X) / (to.X - from.X);

            var shareToTopOrBottom = double.PositiveInfinity;
            if (cell.Y != lastCell.Y)
                shareToTopOrBottom = (cell.Y + Math.Max(stepY, 0) - from.Y) / (to.Y - from.Y);

            if (shareToSide <= shareToTopOrBottom)
                cell = cell with { X = cell.X + stepX };
            else
                cell = cell with { Y = cell.Y + stepY };

            var share = Math.Min(shareToSide, shareToTopOrBottom);
            yield return (cell, Lerp(from, to, Math.Clamp(share, 0, 1)));
        }
    }

    // The line's end goes straight to `point` without leaving the last cell.
    private void MoveInLastCell(CanvasPoint point)
    {
        var last = _passed[^1];
        _passed[^1] = last with
        {
            Across = last.Across + point.X - _end.X,
            Down = last.Down + point.Y - _end.Y
        };
        _end = point;
    }

    private void GoOnTo(Passed next)
    {
        var last = _passed[^1];
        if (_leftOut is { } leftOut && CanLeaveOut(last))
        {
            if (next.Cell == leftOut.Cell)
            {
                // Back again, as a line does that runs along the side between the two.
                ReplaceLastWith(leftOut);
                _leftOut = last;
                return;
            }

            if (IsBetterThan(last, leftOut, _passed[^2].Cell, next.Cell))
            {
                ReplaceLastWith(leftOut);
                last = leftOut;
            }
        }

        _leftOut = null;
        if (_passed.Count >= 2 && CanLeaveOut(last) && TurnACorner(_passed[^2].Cell, last.Cell, next.Cell))
        {
            LeaveOutLastFor(next, last);
            if (_passed.Count >= 3 && CanLeaveOut(_passed[^2]) && IsBetweenACorner(_passed.Count - 2))
            {
                // Now it's the cell before that one where the line turns.
                RemoveLast();
                LeaveOutLastFor(next, _passed[^1]);
            }

            return;
        }

        Add(next);
    }

    // The new cell takes the last one's place, so the line enters it where it entered that one.
    private void LeaveOutLastFor(Passed next, Passed last)
    {
        ReplaceLastWith(next with { Entry = last.Entry });
        _leftOut = last;
    }

    private bool CanLeaveOut(Passed passed) => isPixelPerfect || !passed.HeldThePointer;

    // Whether the line ran through more of `leftOut` than of `last`, of the two cells in the column it has just crossed
    // from `before` to `next`, or the row. Where it turned instead, only `last` joins the cells on both sides.
    private static bool IsBetterThan(Passed last, Passed leftOut, CellPoint before, CellPoint next)
    {
        if (!Touch(leftOut.Cell, before) || !Touch(leftOut.Cell, next))
            return false;

        if (leftOut.Cell.X == last.Cell.X && Math.Abs(next.X - before.X) == 2)
            return (leftOut.Across - last.Across) * (next.X - before.X) > 0;

        if (leftOut.Cell.Y == last.Cell.Y && Math.Abs(next.Y - before.Y) == 2)
            return (leftOut.Down - last.Down) * (next.Y - before.Y) > 0;

        return false;
    }

    // Whether the cells, one after the other in the line, are three of the four around one point, so that one of them
    // has another beside it and the third above or below it.
    private static bool TurnACorner(CellPoint before, CellPoint last, CellPoint next) =>
        before != next && Touch(before, next) &&
        (TouchOnlyAtACorner(before, next) || TouchOnlyAtACorner(before, last));

    // Whether the cell has the one before beside it and the one after above or below it, or the other way round.
    private bool IsBetweenACorner(int index)
    {
        var (before, cell, after) = (_passed[index - 1].Cell, _passed[index].Cell, _passed[index + 1].Cell);
        return TouchOnlyAtACorner(before, after) && !TouchOnlyAtACorner(before, cell) &&
               !TouchOnlyAtACorner(cell, after);
    }

    private static bool Touch(CellPoint first, CellPoint second) =>
        Math.Abs(first.X - second.X) <= 1 && Math.Abs(first.Y - second.Y) <= 1;

    private static bool TouchOnlyAtACorner(CellPoint first, CellPoint second) =>
        Math.Abs(first.X - second.X) == 1 && Math.Abs(first.Y - second.Y) == 1;

    private void Add(Passed passed)
    {
        _passed.Add(passed);
        _cells.Add(default);
        _glyphs.Add(default);
        CountPass(passed.Cell, 1);
    }

    private void RemoveLast()
    {
        CountPass(_passed[^1].Cell, -1);
        _passed.RemoveAt(_passed.Count - 1);
        _cells.RemoveAt(_cells.Count - 1);
        _glyphs.RemoveAt(_glyphs.Count - 1);
    }

    private void ReplaceLastWith(Passed passed)
    {
        CountPass(_passed[^1].Cell, -1);
        CountPass(passed.Cell, 1);
        _passed[^1] = passed;
        _firstNew = Math.Min(_firstNew, _passed.Count - 1);
    }

    private void CountPass(CellPoint cell, int change)
    {
        _timesPassed[cell] = _timesPassed.GetValueOrDefault(cell) + change;
        _changed.Add(cell);
    }

    private void Refresh(int from)
    {
        for (var index = from; index < _passed.Count; index++)
            _cells[index] = new LinePathCell(_passed[index].Cell, 1, 0, IsCorner(index));

        for (var index = from; index < _passed.Count; index++)
            _cells[index] = Measured(index) with { IsCorner = _cells[index].IsCorner };

        var precise = picker.PrepareToMatch(PathFrom(from), _style);
        for (var index = from; index < _passed.Count; index++)
        {
            var glyph = picker.GlyphFor(_cells, index, isClosed: false, _style, singleCharacter, precise);
            _glyphs[index] = new LineGlyph(_passed[index].Cell, glyph);
            _changed.Add(_passed[index].Cell);
        }
    }

    // Which way the line runs through the cell, and how far a precise match measures it from where it lies: as for any
    // line, and enough that it's measured inside the cell, where a line that wobbles or turns may only touch it.
    private LinePathCell Measured(int index)
    {
        var middle = MiddleOf(index);
        var (across, down) = DirectionAt(index);
        var cell = LinePathCells.CellOnPiece(_passed[index].Cell, middle,
            new CanvasPoint(middle.X + across, middle.Y + down));
        if (Math.Abs(across) < Math.Abs(down))
            return cell;

        var lies = middle.Y + (cell.Cell.X + 0.5 - middle.X) * down / across - cell.Cell.Y;
        var measured = Math.Clamp(lies - cell.Offset.Y, MeasuredInside, 1 - MeasuredInside);
        return cell with { Offset = new CanvasPoint(0, lies - measured) };
    }

    // The part of the line that the cells at `from` and on are matched with, which is all that can lie in them, apart
    // from where the line crosses itself. It starts well before them, since a match carries a path's ends on.
    private LinePath PathFrom(int from)
    {
        var first = Math.Max(from - CellsThatCanChange, 0);
        var points = _passed.Skip(first).Select(passed => passed.Entry).Append(_end).ToList();
        while (points.Count > 2 && IsShort(points[^2], points[^1]))
            points.RemoveAt(points.Count - 2);

        while (points.Count > 2 && IsShort(points[0], points[1]))
            points.RemoveAt(1);

        return LinePath.Through(points, closed: false);
    }

    private static bool IsShort(CanvasPoint from, CanvasPoint to) =>
        Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)) < ShortestEndPiece;

    private CanvasPoint ExitOf(int index) => index + 1 < _passed.Count ? _passed[index + 1].Entry : _end;

    private CanvasPoint MiddleOf(int index) => Lerp(_passed[index].Entry, ExitOf(index), 0.5);

    // From the middle of the first cell that counts to the middle of the last, as a line that wobbles clips the sides of
    // its cells anywhere, but from a corner itself.
    private (double Across, double Down) DirectionAt(int index)
    {
        var before = Reached(index, -1);
        var after = Reached(index, 1);
        var from = before == index ? _passed[index].Entry : MiddleOf(before);
        if (_cells[before].IsCorner && before != index)
            from = ExitOf(before);

        var to = after == index ? ExitOf(index) : MiddleOf(after);
        if (_cells[after].IsCorner && after != index)
            to = _passed[after].Entry;

        var across = to.X - from.X;
        var down = to.Y - from.Y;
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
            if (next < 0 || next >= _passed.Count)
                break;

            reached = next;
            if (_cells[reached].IsCorner)
                break;
        }

        return reached;
    }

    private (double Across, double Down) Between(int first, int second)
    {
        var from = _passed[first].Cell;
        var to = _passed[second].Cell;
        return (to.X - from.X, to.Y - from.Y);
    }

    private bool IsCorner(int index)
    {
        if (index < Reach || index + Reach >= _passed.Count)
            return false;

        if (!IsBetweenACorner(index))
            return false;

        // From the way it comes into the cell to the way it goes on from it, as if it did both in one point.
        var (entry, exit) = (_passed[index].Entry, ExitOf(index));
        var (start, end) = (_passed[index - Reach].Entry, ExitOf(index + Reach));
        var after = new CanvasPoint(entry.X + end.X - exit.X, entry.Y + end.Y - exit.Y);
        var turn = LinePathCells.TurnInDegrees(start, entry, after, cellWidthToHeight);
        return turn is >= CornerFromDegrees and <= CornerToDegrees;
    }

    private static CanvasPoint Lerp(CanvasPoint from, CanvasPoint to, double share) =>
        new(from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share);

    // A cell the line goes through. The line enters it, or the cell that it took the place of, at `Entry`. `Across` and
    // `Down` are how far the pointer got in it, and `HeldThePointer` says whether the pointer was ever seen there,
    // rather than passing over it between two of its positions.
    private readonly record struct Passed(
        CellPoint Cell,
        CanvasPoint Entry,
        double Across = 0,
        double Down = 0,
        bool HeldThePointer = false);
}
