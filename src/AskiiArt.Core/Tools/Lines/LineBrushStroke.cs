// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;

namespace AskiiArt.Core.Tools.Lines;

/// <summary>
/// One stroke of the Line Brush (ADR 0091): puts a <see cref="FreehandLine"/> in the document as it's drawn, as one
/// undo step. A character can still change after it's drawn, and a cell can be left out again, so the stroke remembers
/// what each of its cells held before.
/// </summary>
internal sealed class LineBrushStroke
{
    private readonly EditingSession _session;
    private readonly Guid _layerId;
    private readonly FreehandLine _line;
    private readonly bool _joins;
    private readonly CellColor _foreground;
    private readonly CellColor _background;
    private readonly CoalescingGroup _undo = new();
    private readonly Dictionary<CellPoint, Cell> _before = [];

    // The history's newest step after this stroke's last edit, or null before its first.
    private IDocumentCommand? _newestStep;

    /// <summary>Creates a stroke on the active layer. It's empty until <see cref="MoveTo"/> starts it.</summary>
    /// <param name="session">The session whose document it draws in.</param>
    /// <param name="line">The line, which has gone nowhere yet.</param>
    /// <param name="joins">Whether it joins the line characters it crosses, its own included (ADR 0081).</param>
    /// <param name="foreground">The text colour its cells get.</param>
    /// <param name="background">The background they get. While unset, they keep their own.</param>
    public LineBrushStroke(EditingSession session, FreehandLine line, bool joins, CellColor foreground,
        CellColor background)
    {
        _session = session;
        _layerId = session.ActiveLayer.Id;
        _line = line;
        _joins = joins;
        _foreground = foreground;
        _background = background;
    }

    /// <summary>
    /// Whether something else changed the document's steps or the active layer since the stroke's last edit, such as an
    /// undo while it's drawn. What its cells held before isn't sure any more then, so it can't go on.
    /// </summary>
    private bool IsInterrupted
    {
        get
        {
            if (!_session.CanEditActiveLayer || _session.ActiveLayer.Id != _layerId)
                return true;

            return _newestStep is not null && !ReferenceEquals(_session.History.NewestStep, _newestStep);
        }
    }

    /// <summary>Goes on to where the pointer is, or starts there.</summary>
    /// <returns>False when the stroke is over, since something else got in its way.</returns>
    public bool MoveTo(ToolPointerInput input)
    {
        if (IsInterrupted)
            return false;

        var layer = _session.ActiveLayer;
        var canvas = _session.Document.CanvasSize;
        var edits = _session.EditCellsInSelection(_layerId);
        foreach (var point in _line.MoveTo(input.Cell, input.Position))
        {
            if (!canvas.Contains(point))
                continue;

            var cell = layer.GetCell(point);
            _before.TryAdd(point, cell);
            var drawn = Drawn(point, _before[point]);
            if (drawn != cell)
                edits.Set(point, drawn);
        }

        if (edits.Build(UndoStepNames.Paint) is not { } command)
            return true;

        _session.History.Execute(command, _undo);
        _newestStep = _session.History.NewestStep;
        return true;
    }

    /// <summary>Takes the stroke back as if it never happened, unless another step has followed it.</summary>
    public void Cancel()
    {
        if (_newestStep is not null && ReferenceEquals(_session.History.NewestStep, _newestStep))
            _session.History.CancelNewestStep();
    }

    // What the cell at `point` holds with the line drawn over `before`, once for each time the line goes through it.
    private Cell Drawn(CellPoint point, Cell before)
    {
        var passes = _line.PassesThrough(point);
        if (passes.Count == 0)
            return before;

        Rune? glyph = before.HasGlyph ? before.Glyph : null;
        foreach (var index in passes)
        {
            var drawn = _line.Glyphs[index].Glyph;
            if (_joins && glyph is { } existing)
                drawn = LineJoins.Join(drawn, LineJoins.Along(_line.Glyphs, index, isClosed: false), existing);

            glyph = drawn;
        }

        return Cell.FromGlyph(glyph!.Value, _foreground, _background.IsUnset ? before.Background : _background);
    }
}
