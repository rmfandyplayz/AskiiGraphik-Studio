// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// The corner a text reads from, which is the part of it that's kept when it has no room: the top left, unless it follows
/// art that's flipped or on its side.
/// </summary>
internal readonly record struct TextStart(bool IsAtRight, bool IsAtBottom)
{
    /// <summary>The one of a text that runs along with art that <paramref name="transform"/> takes along the cells.</summary>
    public static TextStart Along(ArtTransform transform) =>
        new(transform.XToX + transform.YToX < 0, transform.XToY + transform.YToY < 0);
}

/// <summary>
/// Puts the texts of redrawn art, one after another, where their middles go. A text steps aside for lines and for other
/// texts, such as inside the wall of a box that got narrower.
/// </summary>
/// <param name="lines">The new art's lines.</param>
internal sealed class TextPlacer(IReadOnlyDictionary<CellPoint, Rune> lines)
{
    private readonly HashSet<CellPoint> _texts = [];

    /// <summary>
    /// How far to move <paramref name="text"/> so that its middle comes to <paramref name="middle"/>, or as near as it
    /// covers nothing, up to half its width to a side. Where there's no room it covers what's there.
    /// </summary>
    public CellPoint Place(IReadOnlyCollection<CellPoint> text, CanvasPoint middle)
    {
        var box = CellRect.Around(text);
        var wanted = new CellPoint(LeftOf(box.Width, middle) - box.X, TopOf(box.Height, middle) - box.Y);
        var moved = FindClear(text, wanted, within: null) ?? wanted;
        Take(text, moved);
        return moved;
    }

    /// <summary>
    /// The same inside <paramref name="box"/>, and between the walls of <paramref name="room"/>. A text that has no room
    /// there keeps only the rows and columns that do, from its start. Nothing is left of it where two walls meet, or
    /// where there's another text already.
    /// </summary>
    /// <returns>What's left of the text, as cells of <paramref name="text"/>, and how far to move them.</returns>
    public (IReadOnlyCollection<CellPoint> Text, CellPoint Moved) Fit(IReadOnlyCollection<CellPoint> text,
        CanvasPoint middle, CellRect box, TextRoom room, TextStart start)
    {
        var size = CellRect.Around(text);
        var down = Gap.Between(box.Top, box.Bottom, room.Top, room.Bottom);
        var (top, height) = down.Fit(TopOf(size.Height, middle), size.Height);
        var across = AcrossAt(top, height);
        var (left, width) = across.Fit(LeftOf(size.Width, middle), size.Width);
        if (width == size.Width)
        {
            var (rows, toPlace) = Cut(text, size, new CellRect(left, top, width, height), start);
            var within = new CellRect(across.Start, top, across.Length, height);
            if (FindClear(rows, toPlace, within) is { } clear)
            {
                Take(rows, clear);
                return (rows, clear);
            }
        }

        // Lines that weren't beside the text get covered, but not other texts.
        var column = Math.Clamp((int)Math.Floor(middle.X), box.Left, box.Right - 1);
        (top, height) = down.Around(middle.Y, y => _texts.Contains(new CellPoint(column, y)))
            .Fit(TopOf(size.Height, middle), size.Height);
        across = AcrossAt(top, height).Around(middle.X,
            x => Enumerable.Range(top, height).Any(y => _texts.Contains(new CellPoint(x, y))));
        (left, width) = across.Fit(LeftOf(size.Width, middle), size.Width);
        var (kept, moved) = Cut(text, size, new CellRect(left, top, width, height), start);
        Take(kept, moved);
        return (kept, moved);

        Gap AcrossAt(int firstRow, int count)
        {
            var rows = Enumerable.Range(firstRow, count).ToList();
            return Gap.Between(box.Left, box.Right, FindWall(room.Left, rows), FindWall(room.Right, rows));
        }
    }

    // The part of a text in some box that there's room for, from where it reads, and how far to move it there.
    private static (CellPoint[] Kept, CellPoint Moved) Cut(IReadOnlyCollection<CellPoint> text, CellRect box,
        CellRect room, TextStart start)
    {
        var kept = new CellRect(
            start.IsAtRight ? box.Right - room.Width : box.Left,
            start.IsAtBottom ? box.Bottom - room.Height : box.Top,
            room.Width, room.Height);
        return ([.. text.Where(kept.Contains)], new CellPoint(room.X - kept.X, room.Y - kept.Y));
    }

    private void Take(IReadOnlyCollection<CellPoint> text, CellPoint moved) =>
        _texts.UnionWith(text.Select(cell => cell.Offset(moved)));

    // The nearest place to the side where nothing is in the way, the gaps between words included: a line that shows
    // between two words has cut the text in two.
    private CellPoint? FindClear(IReadOnlyCollection<CellPoint> text, CellPoint wanted, CellRect? within)
    {
        CellRect[] rows = [.. text.GroupBy(cell => cell.Y).Select(CellRect.Around)];
        for (var shift = 0; shift <= CellRect.Around(text).Width / 2; shift++)
        {
            foreach (var x in new[] { wanted.X - shift, wanted.X + shift })
            {
                var moved = wanted with { X = x };
                if (rows.All(row => IsClear(row.Offset(moved)) && within?.Contains(row.Offset(moved)) != false))
                    return moved;
            }
        }

        return null;
    }

    private bool IsClear(CellRect row) => !Enumerable.Range(row.X, row.Width)
        .Select(x => new CellPoint(x, row.Y)).Any(cell => lines.ContainsKey(cell) || _texts.Contains(cell));

    // Where a wall is drawn in some rows. A line is straightened as it's drawn, so that can be a cell from where it goes.
    private int? FindWall(int? column, List<int> rows)
    {
        if (column is not { } at)
            return null;

        foreach (var x in new[] { at, at - 1, at + 1 })
        {
            if (rows.Exists(y => lines.TryGetValue(new CellPoint(x, y), out var glyph) && TextWalls.StopsRow(glyph)))
                return x;
        }

        return at;
    }

    private static int LeftOf(int width, CanvasPoint middle) =>
        (int)Math.Round(middle.X - width / 2.0, MidpointRounding.AwayFromZero);

    private static int TopOf(int height, CanvasPoint middle) => (int)Math.Floor(middle.Y - (height - 1) / 2.0);

    // Some columns or rows next to each other that a text can be in.
    private readonly record struct Gap(int Start, int End)
    {
        public int Length => End - Start;

        // What's between two walls. Where they meet there's nothing, but a single one at the box's edge gives way to
        // the text, as when a title and the line under it are left with one row.
        public static Gap Between(int least, int end, int? before, int? after)
        {
            var start = Math.Clamp(before + 1 ?? least, least, end);
            var stop = Math.Clamp(after ?? end, least, end);
            if (start < stop)
                return new Gap(start, stop);

            if (before is null)
                return new Gap(least, least + 1);

            return after is null ? new Gap(end - 1, end) : new Gap(start, start);
        }

        // The part of the gap around the text's middle that isn't taken. When the middle is, the text can still be right
        // beside what's there, on the side that the middle is nearer to.
        public Gap Around(double middle, Func<int, bool> isTaken)
        {
            if (Length == 0)
                return this;

            var at = Math.Clamp((int)Math.Floor(middle), Start, End - 1);
            if (isTaken(at))
                at = middle < at + 0.5 ? at - 1 : at + 1;

            if (at < Start || at >= End || isTaken(at))
                return new Gap(Start, Start);

            var (first, last) = (at, at);
            while (first > Start && !isTaken(first - 1))
                first--;

            while (last < End - 1 && !isTaken(last + 1))
                last++;

            return new Gap(first, last + 1);
        }

        // Where something as long as size starts, as near to wanted as it fits, and how much of it fits.
        public (int Start, int Size) Fit(int wanted, int size)
        {
            var fitting = Math.Min(size, Length);
            return (Math.Clamp(wanted, Start, End - fitting), fitting);
        }
    }
}
