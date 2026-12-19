// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Lines;
using AskiiArt.Core.Tools.Shapes;

namespace AskiiArt.Core.Tools.Tables;

/// <summary>
/// Puts a table's characters in its cells (ADR 0089). Every cell on a line is worked out from the arms the lines give
/// it (<see cref="LineArms"/>), so wherever lines meet they join, such as <c>╤</c> where a light divider meets a double
/// border.
/// </summary>
internal sealed class TablePainter
{
    private readonly ShapeCells _cells;
    private readonly Table _table;
    private readonly TableLook _look;

    private TablePainter(ShapeCells cells, Table table, TableLook look)
    {
        _cells = cells;
        _table = table;
        _look = look;
    }

    /// <summary>Puts <paramref name="table"/>, looking like <paramref name="look"/>, into <paramref name="cells"/>.</summary>
    public static void Paint(ShapeCells cells, Table table, TableLook look)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(look);
        new TablePainter(cells, table, look).Paint();
    }

    private void Paint()
    {
        var visible = _table.Box.Intersect(_cells.Canvas);
        for (var y = visible.Top; y < visible.Bottom; y++)
        {
            var row = _table.Rows.IndexAt(y);
            if (row is null && _look.Fill == ShapeFill.None)
            {
                PutUprightLines(y);
                continue;
            }

            for (var x = visible.Left; x < visible.Right; x++)
            {
                var column = _table.Columns.IndexAt(x);
                if (column is null && row is null)
                    Fill(new CellPoint(x, y));
                else
                    PutLine(new CellPoint(x, y), column, row);
            }
        }
    }

    // A row of the canvas that only upright lines cross, with nothing to fill between them.
    private void PutUprightLines(int y)
    {
        for (var column = 0; column < _table.Columns.Positions.Count; column++)
            PutLine(new CellPoint(_table.Columns[column], y), column, row: null);
    }

    private void Fill(CellPoint point)
    {
        if (_look.Fill == ShapeFill.Character)
            _cells.PutGlyph(point, _look.Character);
        else
            _cells.PutBackground(point);
    }

    // A cell on the upright line `column`, the flat line `row`, or both.
    private void PutLine(CellPoint point, int? column, int? row)
    {
        var arms = ArmsAt(column, row);
        if (GlyphFor(arms, column, row) is not { } glyph)
            return;

        if (_look.Joins)
            _cells.PutJoined(point, glyph, arms, CoveredSidesAt(column, row));
        else
            _cells.PutGlyph(point, glyph);
    }

    // The character for the arms, or null for a cell that's left as it is: a rounded corner in Single character.
    private Rune? GlyphFor(LineArms arms, int? column, int? row)
    {
        var isSingleCharacter = _look.Border == LineStyle.SingleCharacter;
        if (_look.IsRounded && IsCorner(column, row))
        {
            if (isSingleCharacter)
                return null;

            if (RoundedCorners.For(_look.Border, isTop: row == 0, isLeft: column == 0) is { } rounded)
                return rounded;
        }

        if (isSingleCharacter)
            return _look.Character;

        if (!_look.Border.IsBox())
            return LineJoins.AsciiFor(arms);

        // Every mix of weights the options offer has a character. Were there one without, it would be light all round.
        return LineJoins.BoxCharacterFor(arms) ?? LineJoins.BoxCharacterFor(arms.At(LineWeight.Light));
    }

    private bool IsCorner(int? column, int? row) =>
        column is { } upright && row is { } flat && _table.Columns.IsBorder(upright) && _table.Rows.IsBorder(flat);

    // A line runs both ways through its cells, except where it ends at the border.
    private LineArms ArmsAt(int? column, int? row)
    {
        var upright = WeightOf(column, _table.Columns);
        var flat = WeightOf(row, _table.Rows);
        var isTop = row == 0;
        var isBottom = row == _table.Rows.CellCount;
        var isLeft = column == 0;
        var isRight = column == _table.Columns.CellCount;
        return new LineArms(
            Up: isTop ? LineWeight.None : upright,
            Right: isRight ? LineWeight.None : flat,
            Down: isBottom ? LineWeight.None : upright,
            Left: isLeft ? LineWeight.None : flat);
    }

    private LineWeight WeightOf(int? line, TableLines lines)
    {
        if (line is not { } index)
            return LineWeight.None;

        return (lines.IsBorder(index) ? _look.Border : _look.Dividers).Weight();
    }

    // The sides where the table's own cells are, when a character fills them: an old line there is gone, so nothing
    // joins it (ADR 0082). Where two lines cross, every side has another line of the table, or is outside it.
    private LineSides CoveredSidesAt(int? column, int? row)
    {
        if (_look.Fill != ShapeFill.Character || (column is not null && row is not null))
            return LineSides.None;

        var sides = LineSides.None;
        if (row is not null && row != 0)
            sides |= LineSides.Up;

        if (row is not null && row != _table.Rows.CellCount)
            sides |= LineSides.Down;

        if (column is not null && column != 0)
            sides |= LineSides.Left;

        if (column is not null && column != _table.Columns.CellCount)
            sides |= LineSides.Right;

        return sides;
    }
}
