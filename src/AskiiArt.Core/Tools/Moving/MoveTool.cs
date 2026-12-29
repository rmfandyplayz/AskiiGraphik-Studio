// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Clipboard;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// The Move tool (ARCHITECTURE §10, ADR 0066). A drag that starts anywhere on the canvas moves the selected cells of
/// the active layer, or the whole layer when nothing is selected, a cell at a time, and the selection goes with them.
/// The arrow keys nudge them one cell, and Shift and an arrow ten. Alt+drag (Option+drag on a Mac) moves a copy.
/// During a drag, Shift keeps the move to left and right or up and down, Ctrl (Cmd on a Mac) to the diagonals that look
/// like 45°, and Ctrl+Shift to the diagonals of one column per row (ADR 0069). A click that stays in an
/// unselected cell deselects when the button comes up, as Rectangle Select's does.
/// <para>
/// Each drag is an undo step, and so is each run of arrow presses and each Shift and arrow (ADR 0070). The moved cells
/// float: over several drags and nudges, and undos and redos of them, they pass over other art without harming it.
/// Enter ends the move and deselects, and another tool, another layer or any other change ends it too; then the cells
/// replace what they're on, though empty ones don't. Esc during a drag puts the cells back where the drag found them.
/// The selection can go past the canvas's edges for as long as it still touches the zone around it (ADRs 0071, 0072),
/// and stays there when the move ends, while cells moved off the canvas are kept only while the move lasts. Moving the
/// whole layer selects it as it moves. It does nothing on a locked or hidden layer.
/// </para>
/// <para>
/// The box round what would move has handles at its corners and edges, which scale the cells (ADR 0096). Shift keeps the
/// proportions, and Alt scales about the middle. The round knob on a line out of the box's top turns the cells about the
/// box's middle to any whole degree (ADR 0097), and the box stands tilted with them until the move ends. Shift takes it
/// to every 15° and Ctrl to every 45°, and Alt turns as though cells were square. Each drag of either is an undo step of
/// the move, too.
/// </para>
/// </summary>
public sealed class MoveTool : ITool
{
    /// <summary>The tool's id.</summary>
    public const string Id = "askiiart.move";

    private readonly EditingSession _session;
    private readonly Func<double> _cellWidthToHeight;
    private readonly CellMover _mover;

    // Where the drag started, and how far the cells had moved then; no cell while no drag is under way.
    private CellPoint? _pressCell;
    private CellPoint _offsetAtPress;

    // The drag of a handle under way, or null, the box as it found it, and what it has made of that.
    private ScaleDrag? _scaling;
    private MoveBox _boxAtPress;
    private ScaledBox _scaled;

    // The drag of the knob under way, or null.
    private TurnDrag? _turning;

    // Where the pointer was last, and the modifiers held during a drag, which keep it to a few directions.
    private CellPoint _pointerCell;
    private CanvasPoint _pointer;
    private ToolMarkerReach _reach;
    private ToolModifiers _modifiers;

    // The handle the canvas last showed the pointer on, whether it was the knob, and the angle it last showed.
    private ScaleHandle? _shownHandle;
    private bool _showsKnobInUse;
    private double? _shownDegrees;

    // Whether the drag has left its first cell, which makes it a drag rather than a click, and whether that cell was
    // outside the selection, where a click deselects.
    private bool _hasLeftPressCell;
    private bool _pressedOutsideSelection;

    /// <summary>Creates the tool for <paramref name="context"/>'s session.</summary>
    public MoveTool(ToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _session = context.Session;
        _cellWidthToHeight = context.CellWidthToHeight;
        _mover = new CellMover(context);

        // An undo or redo, or the move ending, ends a drag under way.
        _mover.GestureInterrupted += (_, _) => EndDrag();

        // The box follows whatever changes the selection, the cells or whether they can move.
        _session.History.StateChanged += OnSessionChanged;
        _session.ActiveLayerChanged += OnSessionChanged;
    }

    /// <inheritdoc/>
    public event EventHandler? OverlayChanged;

    /// <summary>The tool's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor ToolDescriptor { get; } = new(Id, "ToolMove", "tool.move", "select");

    /// <summary>
    /// How long after the last arrow was let go another press still carries a run of presses on, as one step
    /// (ADR 0070). The canvas waits as long before the view settles after arrows (ADR 0072).
    /// </summary>
    public static TimeSpan ArrowRunPause => NudgeRun.Pause;

    /// <summary>Registers the Move tool, as DI does.</summary>
    public static ToolDefinition Definition { get; } = new(ToolDescriptor, context => new MoveTool(context))
    {
        OptionGroups = [MoveOptions.Group]
    };

    /// <inheritdoc/>
    public ToolDescriptor Descriptor => ToolDescriptor;

    /// <summary>True: Space + drag pans.</summary>
    public bool AllowsSpacePanning => true;

    /// <summary>False: dragging moves cells.</summary>
    public bool PansWithPrimaryButton => false;

    /// <summary>False: the tool takes no text.</summary>
    public bool IsTakingText => false;

    /// <summary>
    /// The box's handles and its knob, and a faint line round it unless the selection's outline is already there. None
    /// while the active layer is locked or hidden. The document itself shows the move.
    /// </summary>
    public ToolOverlay Overlay
    {
        get
        {
            if (!_session.CanEditActiveLayer)
                return ToolOverlay.None;

            var box = _mover.Box;
            var isKnobInUse = IsKnobInUse();
            var used = HandleInUse();
            ToolMarker[] handles =
            [
                .. ScaleHandle.Of(box, _reach).Select(handle => new ToolMarker(handle.PlaceOn(box),
                    handle == used ? ToolMarkerKind.ScaleHandleUnderPointer : ToolMarkerKind.ScaleHandle))
            ];
            var selection = _session.Selection.Mask;
            var isOutlined = !box.IsTilted && selection.IsRectangle && selection.Bounds == box.Cells;
            return new ToolOverlay(Caret: null, Path: isOutlined ? null : [.. box.Corners, box.Corners[0]],
                IsPathFaded: true, Markers: handles, Knob: TurnKnob.Of(box, isKnobInUse),
                TurnDegrees: TurnDegrees);
        }
    }

    // How far the box is turned, while the knob is dragged.
    private double? TurnDegrees => _turning is null ? null : _mover.Box.Turn.Degrees;

    private bool IsDragging => _pressCell is not null || _scaling is not null || _turning is not null;

    /// <summary>True while a move is under way and has made a step: its cells float, or a paste's do.</summary>
    public bool IsMoving => _mover.IsMoving;

    /// <summary>
    /// The move cursor over the selected cells, which a drag moves, or anywhere on the canvas while nothing is selected,
    /// as a drag then moves the whole layer. On a handle of the box, the cursor that resizes by it, and on the knob, the
    /// one that turns. Never while the active layer is locked or hidden (ADR 0067).
    /// </summary>
    public ToolCursor CursorAt(CellPoint cell)
    {
        if (!_session.CanEditActiveLayer)
            return ToolCursor.Normal;

        var isPointerThere = IsDragging || cell == _pointerCell;
        if (isPointerThere && IsKnobInUse())
            return ToolCursor.Rotate;

        if (isPointerThere && HandleInUse() is { } handle)
            return handle.CursorOn(_mover.Box);

        var selection = _session.Selection;
        var moves = selection.IsEmpty ? _session.Document.CanvasSize.Contains(cell) : selection.Mask.Contains(cell);
        return moves ? ToolCursor.Move : ToolCursor.Normal;
    }

    /// <summary>
    /// Starts a drag that carries on the move under way, or starts one. With Alt it always starts one that moves a
    /// copy, which ends the move before it where its cells are. On a handle, it starts one that scales the cells, and on
    /// the knob, one that turns them.
    /// </summary>
    public void PointerPressed(ToolPointerInput input)
    {
        EndDrag();
        _mover.StopNudging();
        Follow(input);
        if (!_session.CanEditActiveLayer)
            return;

        if (IsKnobInUse())
        {
            var turned = _mover.BeginTransform();
            _turning = new TurnDrag(turned.Box.Middle, _pointer, turned.Box.Turn, turned.CellWidthToHeight);
            RefreshOverlay();
            return;
        }

        if (HandleInUse() is { } handle)
        {
            var scaled = _mover.BeginTransform();
            _boxAtPress = scaled.Box;
            _scaling = new ScaleDrag(handle, _boxAtPress.Cells, scaled.Reach, _boxAtPress.ToCells(_pointer));
            _scaled = new ScaledBox(_boxAtPress.Cells, IsFlippedAcross: false, IsFlippedDown: false);
            RefreshOverlay();
            return;
        }

        var move = _mover.BeginGesture(copies: input.Modifiers.HasFlag(ToolModifiers.Alt));
        _pressCell = input.Cell;
        _offsetAtPress = move.Offset;
        _hasLeftPressCell = false;
        _pressedOutsideSelection = !_session.Selection.IsEmpty && !_session.Selection.Mask.Contains(input.Cell);
    }

    /// <summary>
    /// During a drag, moves the cells as far as the pointer has come from where the drag started, kept to a few
    /// directions while Shift or Ctrl is held, or scales or turns them.
    /// </summary>
    public void PointerMoved(ToolPointerInput input)
    {
        Follow(input);
        if (_pressCell is { } press)
            _hasLeftPressCell |= input.Cell != press;

        FollowDrag();
        RefreshChangedOverlay();
    }

    /// <summary>
    /// Ends the drag and its step. The move goes on, so the next drag or nudge carries it on. A click that stayed in an
    /// unselected cell ends the move and deselects instead.
    /// </summary>
    public void PointerReleased(ToolPointerInput input)
    {
        if (!IsDragging)
            return;

        PointerMoved(input);
        var deselects = !_hasLeftPressCell && _pressedOutsideSelection;
        EndDrag();
        _mover.Move?.EndGesture();
        RefreshOverlay();
        if (!deselects)
            return;

        _mover.End();
        SelectionEdits.Deselect(_session);
    }

    /// <summary>
    /// Shift, Ctrl or Alt going down or up during a drag changes where the cells are, or how large or how far turned, at
    /// once.
    /// </summary>
    public void ModifiersChanged(ToolModifiers modifiers)
    {
        _modifiers = modifiers;
        FollowDrag();
        RefreshChangedOverlay();
    }

    /// <summary>
    /// The arrows nudge the cells, also when no move is under way, a run of presses making one step and each Shift and
    /// arrow its own. Enter ends the move and deselects. Esc during a drag puts the cells back as it found them;
    /// otherwise it isn't the tool's, so the App switches to the Hand tool (ADR 0041).
    /// </summary>
    public bool KeyPressed(ToolKey key, ToolModifiers modifiers)
    {
        if (key == ToolKey.Escape)
            return CancelDrag();

        if (key == ToolKey.Enter)
            return _mover.Finish();

        if (!CellMover.IsArrow(key))
            return false;

        // A nudge during a drag would fight the pointer.
        return IsDragging || _mover.Nudge(key);
    }

    /// <summary>Notes when an arrow is let go, which decides whether the next press starts a new step.</summary>
    public void ArrowReleased(ToolKey arrow) => _mover.LetGo(arrow);

    /// <summary>
    /// Flips or turns the cells a drag would move, as a step that carries the move under way on or starts one
    /// (ADR 0092). During a drag it does nothing, since it would fight the pointer.
    /// </summary>
    public bool Reorient(Reorientation change)
    {
        if (!IsDragging)
            _mover.Reorient(change);

        return true;
    }

    /// <summary>Takes no text.</summary>
    public bool TextEntered(string text) => false;

    /// <summary>
    /// Pastes <paramref name="clip"/> with its top-left corner at <paramref name="topLeft"/> (ADR 0067). Its cells
    /// float on the active layer, selected, as a move's do, so drags and nudges carry them on as one Paste step until
    /// the move ends, and Esc takes the paste away. A move under way ends first.
    /// </summary>
    /// <returns>False, pasting nothing, when the active layer is locked or hidden.</returns>
    public bool Paste(CellClip clip, CellPoint topLeft)
    {
        ArgumentNullException.ThrowIfNull(clip);

        if (!_session.CanEditActiveLayer)
            return false;

        _mover.Paste(clip, topLeft);
        return true;
    }

    /// <summary>Ends the move where its cells are.</summary>
    public void Deactivate()
    {
        _session.History.StateChanged -= OnSessionChanged;
        _session.ActiveLayerChanged -= OnSessionChanged;
        _mover.Detach();
    }

    private void Follow(ToolPointerInput input)
    {
        _pointerCell = input.Cell;
        _pointer = input.Position;
        _reach = input.MarkerReach;
        _modifiers = input.Modifiers;
    }

    // The handle that's dragged, as it is now that the box may be flipped, or the one under the pointer. None during a
    // drag that moves the cells.
    private ScaleHandle? HandleInUse()
    {
        if (_scaling is { } scaling)
            return scaling.Handle.On(_scaled);

        if (IsDragging || !_session.CanEditActiveLayer)
            return null;

        return ScaleHandle.At(_mover.Box, _pointer, _reach);
    }

    // Whether the knob is dragged, or under the pointer with no drag under way.
    private bool IsKnobInUse()
    {
        if (IsDragging)
            return _turning is not null;

        return _session.CanEditActiveLayer && TurnKnob.IsAt(_mover.Box, _pointer, _reach);
    }

    private void OnSessionChanged(object? sender, EventArgs e) => RefreshOverlay();

    // The canvas follows the cells and the selection by itself, so it's only told of what the box shows besides.
    private void RefreshChangedOverlay()
    {
        if (HandleInUse() != _shownHandle || IsKnobInUse() != _showsKnobInUse || TurnDegrees != _shownDegrees)
            RefreshOverlay();
    }

    private void RefreshOverlay()
    {
        _shownHandle = HandleInUse();
        _showsKnobInUse = IsKnobInUse();
        _shownDegrees = TurnDegrees;
        OverlayChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EndDrag()
    {
        _pressCell = null;
        _scaling = null;
        _turning = null;
    }

    private void FollowDrag()
    {
        if (_scaling is { } scaling)
        {
            _scaled = scaling.BoxAt(_boxAtPress.ToCells(_pointer), _modifiers);
            _mover.ScaleTo(_scaled);
            return;
        }

        if (_turning is { } turning)
        {
            _mover.TurnTo(turning.TurnAt(_pointer, _modifiers));
            return;
        }

        if (_pressCell is not { } press || _mover.Move is not { } move)
            return;

        var distance = MoveConstraint.Apply(new CellPoint(_pointerCell.X - press.X, _pointerCell.Y - press.Y),
            _modifiers, _cellWidthToHeight());
        move.MoveTo(move.Limit(new CellPoint(_offsetAtPress.X + distance.X, _offsetAtPress.Y + distance.Y)));
    }

    private bool CancelDrag()
    {
        if (!IsDragging || _mover.Move is not { } move)
            return false;

        EndDrag();
        move.CancelGesture();
        RefreshOverlay();
        return true;
    }
}
