// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Clipboard;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// A move of the active layer's selected cells, or of the whole layer while nothing is selected, whose cells float
/// until it ends (ADRs 0066, 0070). The Move tool's drags carry it on, and the arrows do, in the Move tool and in the
/// selection tools alike (ADR 0073): one cell per arrow and ten with Shift, a run of presses making one step and each
/// Shift and arrow its own. The selection can go as far as it still touches the zone around the canvas (ADR 0072).
/// Flips and turns carry it on too, each a step (ADRs 0092, 0093), and so do the Move tool's drags of a handle, which
/// scale the cells (ADR 0096) or turn them to any angle (ADR 0097). These take up again the last move that ended when
/// nothing has changed since (ADR 0095).
/// An undo or redo of the move's own steps carries it on from where they put its cells; any other change, or another
/// active layer, ends it where its cells are.
/// </summary>
internal sealed class CellMover
{
    // How many cells Shift and an arrow move the cells.
    private const int FarStep = 10;

    private readonly EditingSession _session;
    private readonly ToolContext _context;
    private readonly ToolOptionValues _options;
    private readonly NudgeRun _nudges;

    public CellMover(ToolContext context)
    {
        _context = context;
        _session = context.Session;
        _options = context.Settings.For(MoveOptions.Group);
        _nudges = new NudgeRun(_session.Clock);
        _session.History.StateChanged += OnHistoryChanged;
        _session.ActiveLayerChanged += OnActiveLayerChanged;
    }

    /// <summary>
    /// Raised when something other than the gesture's owner ended a gesture under way: an undo or redo, or the move
    /// itself ending.
    /// </summary>
    public event EventHandler? GestureInterrupted;

    /// <summary>The move under way, or null.</summary>
    public FloatingMove? Move { get; private set; }

    /// <summary>True while a move is under way and has made a step: its cells float, or a paste's do.</summary>
    public bool IsMoving => Move is { HasStep: true };

    /// <summary>
    /// The box that a gesture which scales or turns would start from: the one the move's cells are in, or, when none is
    /// under way, the last one's when it would be taken up again, and otherwise the box round what a new move would take.
    /// </summary>
    public MoveBox Box => Move?.Box ?? FindLastMove()?.FindBox() ??
        MoveBox.Upright(FloatingMove.ShapeToMove(_session).Bounds);

    /// <summary>True for the keys that nudge the cells: the arrows, and the arrows with Shift.</summary>
    public static bool IsArrow(ToolKey key) => NudgeOf(key) is not null;

    /// <summary>
    /// Starts a gesture, such as a drag, that carries on the move under way, or starts a move. With
    /// <paramref name="copies"/> it always starts a new one that moves a copy, ending the move before it.
    /// </summary>
    public FloatingMove BeginGesture(bool copies)
    {
        _nudges.Stop();
        if (copies || Move is null)
        {
            End();
            Move = new FloatingMove(_session, copies, _context.CellWidthToHeight());
        }

        Move.BeginGesture();
        return Move;
    }

    /// <summary>
    /// Starts a gesture that scales the cells with <see cref="ScaleTo"/> or turns them with <see cref="TurnTo"/>. If no
    /// move is under way, it takes up the last one again, as <see cref="Reorient"/> does, or starts one.
    /// </summary>
    public FloatingMove BeginTransform()
    {
        _nudges.Stop();
        Move ??= TakeUpLastMove() ?? StartMove();
        Move.BeginGesture();
        return Move;
    }

    /// <summary>During a gesture, shows the cells scaled to <paramref name="box"/>.</summary>
    public void ScaleTo(ScaledBox box) => Move?.ScaleTo(box, MoveOptions.RepeatText(_options), CreateRedrawer);

    /// <summary>
    /// During a gesture, shows the cells turned to <paramref name="turn"/>, or as it found them with null.
    /// </summary>
    public void TurnTo(BoxTurn? turn) => Move?.TurnTo(turn, MoveOptions.KeepTextUpright(_options), CreateRedrawer);

    /// <summary>
    /// Nudges the cells as <paramref name="key"/> says, starting a move if none is under way.
    /// </summary>
    /// <returns>False, moving nothing, when the key isn't an arrow or the active layer is locked or hidden.</returns>
    public bool Nudge(ToolKey key)
    {
        if (NudgeOf(key) is not { } nudge || !_session.CanEditActiveLayer)
            return false;

        var move = Move ??= StartMove();
        var target = move.Limit(new CellPoint(move.Offset.X + nudge.X, move.Offset.Y + nudge.Y));
        if (IsFar(key))
        {
            _nudges.Stop();
            move.BeginGesture();
            move.MoveTo(target);
            move.EndGesture();
            return true;
        }

        if (!_nudges.Continues(key, nudge) || !move.IsInGesture)
            move.BeginGesture();

        move.MoveTo(target);
        return true;
    }

    /// <summary>
    /// Flips or turns the cells where they are, as a step of its own. If no move is under way, it takes up the last one
    /// again, even one that another tool made, or starts one.
    /// </summary>
    /// <returns>False, changing nothing, when the active layer is locked or hidden.</returns>
    public bool Reorient(Reorientation change)
    {
        if (!_session.CanEditActiveLayer)
            return false;

        _nudges.Stop();
        Move ??= TakeUpLastMove() ?? StartMove();
        Move.Reorient(change, MoveOptions.KeepTextUpright(_options), CreateRedrawer);
        return true;
    }

    /// <summary>Notes when an arrow is let go, which decides whether the next press starts a new step.</summary>
    public void LetGo(ToolKey arrow) => _nudges.LetGo(arrow);

    /// <summary>Ends a run of arrow presses, so the next press starts a new step.</summary>
    public void StopNudging() => _nudges.Stop();

    /// <summary>Ends the move under way, then floats <paramref name="clip"/> with its top-left corner there.</summary>
    public void Paste(CellClip clip, CellPoint topLeft)
    {
        End();
        Move = FloatingMove.Paste(_session, clip, topLeft, _context.CellWidthToHeight());
    }

    /// <summary>Ends the move: its cells stay where they are, and stop floating.</summary>
    public void End()
    {
        var hadMove = Move is not null;
        Move?.EndGesture();
        if (IsMoving)
            _session.LastMove = Move;

        Move = null;
        _nudges.Stop();
        if (hadMove)
            GestureInterrupted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Ends the move and deselects, as Enter does.</summary>
    /// <returns>True when there was a move whose cells floated, or a selection.</returns>
    public bool Finish()
    {
        var wasMoving = IsMoving;
        End();
        return SelectionEdits.Deselect(_session) || wasMoving;
    }

    /// <summary>Ends the move and stops following the session, for a tool being put away.</summary>
    public void Detach()
    {
        End();
        _session.History.StateChanged -= OnHistoryChanged;
        _session.ActiveLayerChanged -= OnActiveLayerChanged;
    }

    private FloatingMove StartMove() => new(_session, isCopy: false, _context.CellWidthToHeight());

    // With the proportions the move goes by, so its box and its cells agree.
    private ArtRedrawer CreateRedrawer() =>
        new(Move?.CellWidthToHeight ?? _context.CellWidthToHeight(), _context.Densities(),
            _session.Document.CharacterSet, GlyphTwins.All);

    // The last move that ended, when its cells are still where it left them, on the active layer, and the selection is
    // too. A move whose steps are all undone has nothing to go on from.
    private FloatingMove? TakeUpLastMove() =>
        FindLastMove() is { } move && move.FollowHistory() && move.HasStep ? move : null;

    // The last move that ended, if it could be taken up on this layer and in this font.
    private FloatingMove? FindLastMove() =>
        _session.LastMove is { } move && move.LayerId == _session.ActiveLayer.Id &&
        move.CellWidthToHeight.Equals(_context.CellWidthToHeight())
            ? move
            : null;

    // An undo or redo of the move's own steps carries it on from where they put its cells, ending a drag or run of
    // nudges under way. Any other change ends the move where its cells are, since they no longer stand on what the move
    // took them from. A save leaves the history's steps as they were, so the move goes on.
    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        if (Move is null || Move.IsChanging)
            return;

        if (!Move.FollowHistory())
        {
            End();
            return;
        }

        if (Move.IsInGesture)
            return;

        _nudges.Stop();
        GestureInterrupted?.Invoke(this, EventArgs.Empty);
    }

    private void OnActiveLayerChanged(object? sender, EventArgs e) => End();

    private static bool IsFar(ToolKey key) =>
        key is ToolKey.FarLeft or ToolKey.FarRight or ToolKey.FarUp or ToolKey.FarDown;

    private static CellPoint? NudgeOf(ToolKey key) => key switch
    {
        ToolKey.Left => new CellPoint(-1, 0),
        ToolKey.Right => new CellPoint(1, 0),
        ToolKey.Up => new CellPoint(0, -1),
        ToolKey.Down => new CellPoint(0, 1),
        ToolKey.FarLeft => new CellPoint(-FarStep, 0),
        ToolKey.FarRight => new CellPoint(FarStep, 0),
        ToolKey.FarUp => new CellPoint(0, -FarStep),
        ToolKey.FarDown => new CellPoint(0, FarStep),
        _ => null
    };
}
