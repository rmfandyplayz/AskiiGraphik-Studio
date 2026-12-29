// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Tools.Lines;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// Flips and turns a move's cells (ADR 0092): each goes to its new place with its colours, and a character with a twin
/// that looks like it flipped or turned is swapped for it. The box they fill turns about its middle.
/// <para>
/// Three things need more than the character itself. A <c>v</c> in a word is a letter, but on its own it points down, as
/// <c>^</c> points up. The rounded corners <c>.</c> and <c>'</c> belong above and below a line, so after a quarter turn
/// each goes by where its line is. And ASCII has no high <c>_</c>, but the bottom of the cell above looks the same as
/// the top of its own, so upside down a run of them goes up a row if there's room for all of it.
/// </para>
/// <para>
/// Words can also stay upright and in one piece, about where their middle goes, rather than being read from the end
/// (ADR 0097).
/// </para>
/// </summary>
/// <param name="original">The cells as they were when the move began, or scaled since, row by row.</param>
/// <param name="characterSet">What the document can hold.</param>
/// <param name="twins">Which characters are swapped.</param>
internal sealed class CellReorienter(FloatingCells original, CharacterSet characterSet, GlyphTwins twins)
{
    private static readonly Rune _space = new(' ');
    private static readonly Rune _underscore = new('_');
    private static readonly Rune _highLine = new('‾');
    private static readonly Rune _topCorner = new('.');
    private static readonly Rune _bottomCorner = new('\'');

    /// <summary>The original cells, standing as <paramref name="orientation"/> says.</summary>
    /// <param name="orientation">How they stand.</param>
    /// <param name="box">
    /// The box that keeps its middle. It's usually the one round the cells' shape, which can stick out of it where a
    /// word in art that got smaller has kept its size.
    /// </param>
    /// <param name="isTextUpright">Whether words stay upright and in one piece.</param>
    /// <param name="isFree">
    /// Whether a cell that isn't one of the moving ones is on the canvas and empty, so an underscore can go up into it.
    /// </param>
    public FloatingCells Reorient(CellOrientation orientation, CellRect box, bool isTextUpright,
        Func<CellPoint, bool> isFree)
    {
        ArgumentNullException.ThrowIfNull(isFree);
        if (orientation == CellOrientation.Original)
            return original;

        var newBox = orientation.Place(box);
        var bounds = original.Shape.Bounds;
        var block = new Block(CellRect.Around(
            [Place(bounds.Position), Place(new CellPoint(bounds.Right - 1, bounds.Bottom - 1))]));
        var texts = isTextUpright ? UprightTexts.TakeOutOf(original.Cells) : null;
        var cells = texts?.Rest ?? original.Cells;
        var isLetter = FindLetters(cells);
        for (var index = 0; index < cells.Count; index++)
        {
            var (point, cell) = cells[index];
            if (cell.HasGlyph)
            {
                var twin = twins.Find(cell.Glyph, orientation, characterSet, isLetter[index]);
                cell = Cell.FromGlyph(twin, cell.Foreground, cell.Background);
            }

            block[Place(point)] = cell;
        }

        var shape = Reoriented(original.Shape, block.Box, Place);
        if (orientation.SwapsSides && twins.Kinds.HasFlag(TwinKinds.Dots))
            FaceCornersToTheirLines(block);

        if (orientation.IsUpsideDown && twins.Kinds.HasFlag(TwinKinds.Underscores) && !characterSet.Allows(_highLine))
            shape = LiftUnderscores(block, shape, isFree);

        var reoriented = new FloatingCells(block.ToCells(), shape);
        if (texts is null)
            return reoriented;

        var turn = ArtTransform.Of(orientation, tilt: 0, FloatingPose.MiddleOf(box), FloatingPose.MiddleOf(newBox),
            cellWidthToHeight: 1);
        return WithTexts(reoriented, texts.PutInto(reoriented.Cells, turn));

        CellPoint Place(CellPoint point) =>
            Offset(orientation.Place(new CellPoint(point.X - box.X, point.Y - box.Y), box.Width, box.Height),
                newBox.Position);
    }

    private static CellPoint Offset(CellPoint point, CellPoint by) => new(point.X + by.X, point.Y + by.Y);

    // The cells with words over them. The shape takes in words that stick out.
    private static FloatingCells WithTexts(FloatingCells cells, IReadOnlyList<PlacedCell> texts)
    {
        var all = cells.Cells.ToDictionary(cell => cell.Point);
        foreach (var cell in texts)
            all[cell.Point] = cell;

        List<CellPoint> outside = [.. texts.Select(cell => cell.Point).Where(point => !cells.Shape.Contains(point))];
        return new FloatingCells([.. all.Values.OrderBy(cell => cell.Point.Y).ThenBy(cell => cell.Point.X)],
            outside.Count == 0 ? cells.Shape : WithAdded(cells.Shape, outside));
    }

    // Whether each cell's character is part of a run of letters and digits along its row that isn't only v's.
    private static bool[] FindLetters(IReadOnlyList<PlacedCell> cells)
    {
        var isLetter = new bool[cells.Count];
        var start = 0;
        var hasOthers = false;
        for (var index = 0; index <= cells.Count; index++)
        {
            var isInWord = index < cells.Count && cells[index].Cell.HasGlyph &&
                           Rune.IsLetterOrDigit(cells[index].Cell.Glyph);
            var carriesOn = isInWord && index > start &&
                            cells[index].Point == Offset(cells[index - 1].Point, new CellPoint(1, 0));
            if (!carriesOn)
            {
                Array.Fill(isLetter, hasOthers, start, index - start);
                start = index;
                hasOthers = false;
            }

            if (isInWord)
                hasOthers |= cells[index].Cell.Glyph != GlyphTwins.DownwardV;
            else
                start = index + 1;
        }

        return isLetter;
    }

    private static SelectionMask Reoriented(SelectionMask shape, CellRect newBox, Func<CellPoint, CellPoint> place)
    {
        var oldBox = shape.Bounds;
        var builder = SelectionMaskBuilder.Within(shape.CanvasSize, newBox);
        if (shape.IsRectangle)
        {
            AddRows(builder, newBox);
            return builder.Build();
        }

        for (var row = oldBox.Top; row < oldBox.Bottom; row++)
        {
            foreach (var (column, length) in shape.RunsInRow(row))
            {
                for (var x = column; x < column + length; x++)
                    builder.Add(place(new CellPoint(x, row)));
            }
        }

        return builder.Build();
    }

    private static void AddRows(SelectionMaskBuilder builder, CellRect rows)
    {
        for (var row = rows.Top; row < rows.Bottom; row++)
            builder.AddRun(row, rows.Left, rows.Width);
    }

    // A rounded box's top left corner is at its top right after a turn, still a dot, but its bottom left one is at the
    // top left, where it has to become a dot. A corner between two lines, or by none, stays as it is.
    private static void FaceCornersToTheirLines(Block block)
    {
        foreach (var point in block.Points())
        {
            var cell = block[point];
            if (!cell.HasGlyph || (cell.Glyph != _topCorner && cell.Glyph != _bottomCorner))
                continue;

            var above = LineJoins.TryGetArms(block[Offset(point, new CellPoint(0, -1))].Glyph, out var over) &&
                        over.Down != LineWeight.None;
            var below = LineJoins.TryGetArms(block[Offset(point, new CellPoint(0, 1))].Glyph, out var under) &&
                        under.Up != LineWeight.None;
            if (above != below)
                block[point] = Cell.FromGlyph(below ? _topCorner : _bottomCorner, cell.Foreground, cell.Background);
        }
    }

    // Row by row from the top, so a run can go up to where the run above it was. A run goes up whole or not at all,
    // since half a line a row above the other half looks worse than all of it a row too low.
    private static SelectionMask LiftUnderscores(Block block, SelectionMask shape, Func<CellPoint, bool> isFree)
    {
        List<CellPoint> added = [];
        for (var y = block.Box.Top; y < block.Box.Bottom; y++)
        {
            var x = block.Box.Left;
            while (x < block.Box.Right)
            {
                var start = x;
                var hasRoom = true;
                while (x < block.Box.Right && block[new CellPoint(x, y)] is { HasGlyph: true } cell &&
                       cell.Glyph == _underscore)
                {
                    hasRoom &= HasRoom(new CellPoint(x, y - 1));
                    x++;
                }

                if (hasRoom)
                    LiftRun(y, start, x);

                if (x == start)
                    x++;
            }
        }

        return added.Count == 0 ? shape : WithAdded(shape, added);

        bool HasRoom(CellPoint above)
        {
            if (!shape.Contains(above))
                return isFree(above);

            var cell = block[above];
            return !cell.HasGlyph || cell.Glyph == _space;
        }

        // The two characters trade places, and each cell keeps its background.
        void LiftRun(int y, int start, int end)
        {
            for (var x = start; x < end; x++)
            {
                var place = new CellPoint(x, y);
                var above = new CellPoint(x, y - 1);
                var line = block[place];
                var over = block[above];
                block[above] = Cell.FromGlyph(line.Glyph, line.Foreground, over.Background);
                block[place] = over.WithBackground(line.Background);
                if (!shape.Contains(above))
                    added.Add(above);
            }
        }
    }

    // A rectangle grows by whole rows and columns, so that it stays one. Any other shape takes in just the cells.
    private static SelectionMask WithAdded(SelectionMask shape, List<CellPoint> added)
    {
        var box = shape.Bounds.Union(CellRect.Around(added));
        var builder = SelectionMaskBuilder.Within(shape.CanvasSize, box);
        if (shape.IsRectangle)
        {
            AddRows(builder, box);
            return builder.Build();
        }

        for (var row = shape.Bounds.Top; row < shape.Bounds.Bottom; row++)
        {
            foreach (var (column, length) in shape.RunsInRow(row))
                builder.AddRun(row, column, length);
        }

        foreach (var point in added)
            builder.Add(point);

        return builder.Build();
    }

    // The cells of a box, with a row above it that underscores can go up into. Cells outside both are empty.
    private sealed class Block(CellRect box)
    {
        private readonly CellRect _area = CellRect.FromEdges(box.Left, box.Top - 1, box.Right, box.Bottom);
        private readonly Cell[] _cells = new Cell[box.Width * (box.Height + 1)];

        public CellRect Box => box;

        public Cell this[CellPoint point]
        {
            get => _area.Contains(point) ? _cells[IndexOf(point)] : Cell.Empty;
            set => _cells[IndexOf(point)] = value;
        }

        public IEnumerable<CellPoint> Points()
        {
            for (var y = _area.Top; y < _area.Bottom; y++)
            {
                for (var x = _area.Left; x < _area.Right; x++)
                    yield return new CellPoint(x, y);
            }
        }

        public PlacedCell[] ToCells() =>
            [.. Points().Select(point => new PlacedCell(point, this[point])).Where(cell => !cell.Cell.IsEmpty)];

        private int IndexOf(CellPoint point) => ((point.Y - _area.Top) * _area.Width) + point.X - _area.Left;
    }
}
