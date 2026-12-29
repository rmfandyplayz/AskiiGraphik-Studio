// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Clipboard;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// One floating move of the Move tool (ADRs 0066, 0070): the selected cells of the active layer, or the whole layer when
/// nothing is selected, taken from where they were when the move began. Each gesture, such as a drag or a run of arrow
/// presses, is a Move step of its own, from where the gesture found the cells to where it leaves them. The cells float:
/// each step puts back what lay under them before they go on, so while the move lasts, also across undos and redos of
/// its own steps, they pass over other art without harming it. The selection moves with them, so moving the whole layer
/// selects it (ADR 0069), and it can go past the canvas's edges for as long as it still touches the zone around it
/// (ADRs 0071, 0072). A paste floats the same way, with cells it brings, from a Paste step of its own (ADR 0067). A flip
/// or a turn is a step as well, and so is a drag that scales the cells (ADR 0096) or turns them to any angle (ADR 0097),
/// always worked out from the cells as they were when the move began (ADR 0092), also when it takes up a move that had
/// ended (ADR 0095).
/// </summary>
internal sealed class FloatingMove
{
    private readonly EditingSession _session;
    private readonly bool _isPaste;

    // The canvas and the zone around it, which the selection must still touch (ADR 0072).
    private readonly CellRect _zone;

    // The cells that move, as they were and where they were when the move began: the whole canvas when nothing was
    // selected. A paste's are where they landed.
    private readonly FloatingCells _original;

    // Where the cells are, and what lies under them there, after each of the move's steps, oldest first. A move's first
    // is where they began, after no step of its own; a paste's is after its Paste step. Undos and redos go back and
    // forth among them.
    private readonly List<FloatState> _states = [];
    private int _stateIndex;

    // What the step of the gesture under way leaves, once it has changed the cells.
    private FloatState? _gesture;

    /// <summary>
    /// Takes the selected cells of <paramref name="session"/>'s active layer, or all of its cells when nothing is
    /// selected (<see cref="ShapeToMove"/>). A copy leaves the cells where they were as well. The document's cells are
    /// <paramref name="cellWidthToHeight"/> as wide as tall, which says how large the zone is.
    /// </summary>
    public FloatingMove(EditingSession session, bool isCopy, double cellWidthToHeight)
    {
        _session = session;
        CellWidthToHeight = cellWidthToHeight;
        _zone = SelectionZone.Around(session.Document.CanvasSize, cellWidthToHeight);
        LayerId = session.ActiveLayer.Id;
        var shape = ShapeToMove(session);

        // The selection's cells past the canvas's edges hold nothing.
        var cells = TakeCells(session.ActiveLayer, shape.CutToCanvas());
        _original = new FloatingCells(cells, shape);

        // A cell that moves leaves an empty one where it was; under a copied cell lies the cell itself.
        var under = new Cell[cells.Length];
        if (isCopy)
        {
            for (var index = 0; index < cells.Length; index++)
                under[index] = cells[index].Cell;
        }

        _states.Add(new FloatState(session.History.NewestStep, OriginalPose, _original, default, under));
    }

    private FloatingMove(EditingSession session, CellClip clip, CellPoint topLeft, double cellWidthToHeight)
    {
        _session = session;
        _isPaste = true;
        CellWidthToHeight = cellWidthToHeight;
        _zone = SelectionZone.Around(session.Document.CanvasSize, cellWidthToHeight);
        LayerId = session.ActiveLayer.Id;
        var fitted = clip.FittedTo(session.Document.CharacterSet, session.Document.ColorMode);
        var shape = fitted.Shape.MovedWithin(session.Document.CanvasSize, topLeft, fitted.Shape.Bounds.Offset(topLeft));
        _original = new FloatingCells(BringCells(fitted, topLeft), shape);
    }

    /// <summary>
    /// Pastes <paramref name="clip"/> with its top-left corner at <paramref name="topLeft"/>: its cells, fitted to
    /// the document, float on the active layer with its shape selected, as a Paste step. Cells off the canvas are kept
    /// while the paste floats, as a move's are. The document's cells are <paramref name="cellWidthToHeight"/> as wide as
    /// tall.
    /// </summary>
    public static FloatingMove Paste(EditingSession session, CellClip clip, CellPoint topLeft, double cellWidthToHeight)
    {
        var paste = new FloatingMove(session, clip, topLeft, cellWidthToHeight);
        paste.Change(() =>
        {
            var state = paste.BuildStep(null, paste.OriginalPose, paste._original, default, UndoStepNames.Paste);
            session.History.Execute(state.Step!);
            paste._states.Add(state);
        });
        return paste;
    }

    /// <summary>The layer whose cells move.</summary>
    public Guid LayerId { get; }

    /// <summary>How wide the document's cells were for their height when the move began.</summary>
    public double CellWidthToHeight { get; }

    /// <summary>How far the cells are from where they began, in cells.</summary>
    public CellPoint Offset => Shown.Offset;

    /// <summary>
    /// The box the cells are in, where they are now, tilted if they are. The selection can stick out of it, as where a
    /// word in art that got smaller has kept its size.
    /// </summary>
    public MoveBox Box => BoxOf(Shown);

    /// <summary>
    /// How far a side of the box can be taken, on the box as it'd be without its tilt: anywhere in the zone around the
    /// canvas, or where the gesture found it.
    /// </summary>
    public CellRect Reach => BoxOf(Current).ToCells(_zone).Union(BoxOf(Current).Cells);

    /// <summary>
    /// True when the document shows a step of the move's own: the cells are somewhere other than where they began, or
    /// they're a paste.
    /// </summary>
    public bool HasStep => _isPaste || _stateIndex > 0 || _gesture is not null;

    /// <summary>
    /// True while a gesture is under way, whose step <see cref="MoveTo"/>, <see cref="ScaleTo"/> or
    /// <see cref="TurnTo"/> changes.
    /// </summary>
    public bool IsInGesture { get; private set; }

    /// <summary>True while the move is changing the history itself.</summary>
    public bool IsChanging { get; private set; }

    // Where the cells are after the newest step, not counting a gesture under way, and counting it.
    private FloatState Current => _states[_stateIndex];

    private FloatState Shown => _gesture ?? Current;

    private FloatingPose OriginalPose => FloatingPose.Original(_original.Shape.Bounds);

    /// <summary>
    /// The cells a new move takes: the selected ones, or, when nothing is selected, the whole canvas. This is the one
    /// place that decides that, for the Move tool's box too, so that a setting can offer the art's bounds instead.
    /// </summary>
    public static SelectionMask ShapeToMove(EditingSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session.Selection.IsEmpty ? SelectionMask.All(session.Document.CanvasSize) : session.Selection.Mask;
    }

    /// <summary>
    /// <paramref name="offset"/>, kept to where the box round the cells' shape still touches the zone, sharing at least
    /// an edge or a corner with it (ADR 0072). Its nearest side stops at the zone's outer edge, so a drag past it slides
    /// along it. Where the gesture began is always within reach, so nothing jumps.
    /// </summary>
    public CellPoint Limit(CellPoint offset)
    {
        var shape = Current.Cells.Shape.Bounds;
        if (shape.IsEmpty)
            return offset;

        var start = Current.Offset;
        return new CellPoint(
            LimitAlong(offset.X, start.X, _zone.Left - shape.Right, _zone.Right - shape.Left),
            LimitAlong(offset.Y, start.Y, _zone.Top - shape.Bottom, _zone.Bottom - shape.Top));
    }

    /// <summary>
    /// The box the cells are in if the history is now at a step of the move's own, or null. Unlike
    /// <see cref="FollowHistory"/> it carries nothing on.
    /// </summary>
    public MoveBox? FindBox()
    {
        var newest = _session.History.NewestStep;
        var index = _states.FindLastIndex(state => ReferenceEquals(state.Step, newest));
        return index > 0 || (_isPaste && index == 0) ? BoxOf(_states[index]) : null;
    }

    /// <summary>Starts a gesture from where the cells are. Its moves make one step.</summary>
    public void BeginGesture()
    {
        EndGesture();
        IsInGesture = true;
    }

    /// <summary>
    /// During a gesture, shows the cells <paramref name="offset"/> from where they began, as the gesture's step. Cells
    /// that go off the canvas aren't written, but come back if a later offset brings them back on. Back where the
    /// gesture began, it has no step.
    /// </summary>
    public void MoveTo(CellPoint offset)
    {
        if (!IsInGesture || offset == Offset)
            return;

        ChangeGesture(() => offset == Current.Offset
            ? null
            : BuildStep(Current, Current.Pose, Current.Cells, offset, UndoStepNames.Move));
    }

    /// <summary>
    /// During a gesture, shows the cells as large as <paramref name="box"/> and in it, flipped as it says against how
    /// the gesture found them, as the gesture's step. If they're tilted, that's on their box without its tilt. They're
    /// worked out from the cells as they were when the move began, so at the size they had then they're exactly those.
    /// As the gesture found them, it has no step.
    /// </summary>
    /// <param name="box">The box the cells get, and whether a side went past the one across from it.</param>
    /// <param name="repeatsText">Whether text in larger art grows with it by repeating its characters.</param>
    /// <param name="createRedrawer">Creates what draws art again, when it's needed.</param>
    public void ScaleTo(ScaledBox box, bool repeatsText, Func<ArtRedrawer> createRedrawer)
    {
        if (!IsInGesture)
            return;

        var pose = Current.Pose;
        if (box.IsFlippedAcross)
            pose = pose.FlippedInItsBox(Reorientation.FlipHorizontally);

        if (box.IsFlippedDown)
            pose = pose.FlippedInItsBox(Reorientation.FlipVertically);

        pose = pose.ScaledTo(box.Box, repeatsText, _original.Shape.Bounds, CellWidthToHeight);
        (pose, var offset) = InBox(pose, box.Box);
        if (pose == Shown.Pose && offset == Offset)
            return;

        ChangeGesture(() => pose == Current.Pose && offset == Current.Offset
            ? null
            : BuildStep(Current, pose, CellsIn(pose, offset, createRedrawer), offset, UndoStepNames.Scale));
    }

    /// <summary>
    /// During a gesture, shows the cells turned about the middle of their box to <paramref name="turn"/>, counted from how
    /// they stood when the move began, as the gesture's step. With null, or as the gesture found them, it has no step.
    /// </summary>
    /// <param name="turn">The angle, or null to go back to how the gesture found them.</param>
    /// <param name="isTextUpright">Whether words stay upright and in one piece, or follow the angle.</param>
    /// <param name="createRedrawer">Creates what draws art again, when it's needed.</param>
    public void TurnTo(BoxTurn? turn, bool isTextUpright, Func<ArtRedrawer> createRedrawer)
    {
        if (!IsInGesture)
            return;

        var pose = turn is { } wanted ? Current.Pose.TurnedTo(wanted, isTextUpright) : Current.Pose;
        if (pose == Shown.Pose)
            return;

        ChangeGesture(() => pose == Current.Pose
            ? null
            : BuildStep(Current, pose, CellsIn(pose, Current.Offset, createRedrawer), Current.Offset,
                UndoStepNames.Rotate));
    }

    /// <summary>Ends the gesture under way, keeping its step.</summary>
    public void EndGesture()
    {
        IsInGesture = false;
        if (_gesture is null)
            return;

        Push(_gesture);
        _gesture = null;
    }

    /// <summary>Ends the gesture under way, putting the cells back where it found them, and leaving no step.</summary>
    public void CancelGesture()
    {
        IsInGesture = false;
        Change(TakeBackGestureStep);
    }

    /// <summary>
    /// Flips or turns the cells where they are, as a step of its own, which ends a gesture under way. It's worked out
    /// from the cells as they were when the move began, so flipping twice or turning four times brings them back
    /// exactly. Where nothing was selected and the cells still fill the canvas, as after a flip, nothing is selected
    /// afterwards either. With nothing in the cells it changes at most the selection's shape.
    /// <para>
    /// Cells that stand on their side do so the way the last turn was made: drawn again by
    /// <paramref name="createRedrawer"/>'s redrawer so that they keep their look, or just turned.
    /// </para>
    /// </summary>
    /// <param name="change">The flip or turn.</param>
    /// <param name="isTextUpright">Whether a turn that keeps the look keeps words upright and in one piece.</param>
    /// <param name="createRedrawer">Creates what draws art again, when it's needed.</param>
    public void Reorient(Reorientation change, bool isTextUpright, Func<ArtRedrawer> createRedrawer)
    {
        EndGesture();
        var pose = Current.Pose.Then(change, isTextUpright);
        var cells = CellsIn(pose, Offset, createRedrawer);
        var nothingIsSelected = _session.Selection.IsEmpty;
        if (cells.Cells.Length == 0 && Current.Cells.Cells.Length == 0 &&
            (nothingIsSelected || cells.Shape.Equals(Current.Cells.Shape)))
        {
            return;
        }

        var fillsCanvas = Offset == default && cells.Shape.Equals(SelectionMask.All(_session.Document.CanvasSize));
        Change(() =>
        {
            var state = BuildStep(Current, pose, cells, Offset, NameOf(change),
                selects: !nothingIsSelected || !fillsCanvas);
            _session.History.Execute(state.Step!);
            Push(state);
        });
    }

    /// <summary>
    /// After a change to the history that the move didn't make, carries the move on where the history has put its
    /// cells, as after an undo or a redo of one of its own steps. A gesture under way ends, keeping its step, unless
    /// the change left its step as it was, as a save does.
    /// </summary>
    /// <returns>
    /// False when the history is at none of the move's steps, so the move is over: something else changed the document
    /// or the selection, or the step before the move began was undone.
    /// </returns>
    public bool FollowHistory()
    {
        var newest = _session.History.NewestStep;
        if (ReferenceEquals(newest, Shown.Step))
            return true;

        EndGesture();
        var index = _states.FindLastIndex(state => ReferenceEquals(state.Step, newest));
        if (index < 0)
            return false;

        _stateIndex = index;
        return true;
    }

    private void Change(Action change)
    {
        IsChanging = true;
        try
        {
            change();
        }
        finally
        {
            IsChanging = false;
        }
    }

    // Replaces the gesture's step by the one that's built once the document is back as the gesture found it.
    private void ChangeGesture(Func<FloatState?> build)
    {
        Change(() =>
        {
            TakeBackGestureStep();
            if (build() is not { } state)
                return;

            _session.History.Execute(state.Step!);
            _gesture = state;
        });
    }

    private void TakeBackGestureStep()
    {
        if (_gesture is null)
            return;

        _session.History.CancelNewestStep();
        _gesture = null;
    }

    // Steps undone and then replaced by this one can't come back.
    private void Push(FloatState state)
    {
        _states.RemoveRange(_stateIndex + 1, _states.Count - _stateIndex - 1);
        _states.Add(state);
        _stateIndex = _states.Count - 1;
    }

    private MoveBox BoxOf(FloatState state) => state.Pose.PlacedIn(CellWidthToHeight).Offset(state.Offset);

    // The pose, and how far the move takes it, for its box to be in a rectangle on the box the gesture found, without the
    // tilt of either.
    private (FloatingPose Pose, CellPoint Offset) InBox(FloatingPose pose, CellRect cells)
    {
        if (pose.IsTilted)
            return pose.WithTiltedMiddleAt(BoxOf(Current).Placing.Map(FloatingPose.MiddleOf(cells)));

        var box = pose.BoxIn(CellWidthToHeight);
        return (pose with { Nudge = default }, new CellPoint(cells.X - box.X, cells.Y - box.Y));
    }

    // The original cells in a pose, for where the move has then taken them. The document has to be as the newest step
    // left it.
    private FloatingCells CellsIn(FloatingPose pose, CellPoint offset, Func<ArtRedrawer> createRedrawer)
    {
        if (pose.IsDrawnTurned)
            return CellRedrawer.Redraw(_original, pose, createRedrawer());

        var upright = pose.IsScaled(_original.Shape.Bounds)
            ? CellRedrawer.Redraw(_original, pose, createRedrawer())
            : _original;
        return new CellReorienter(upright, _session.Document.CharacterSet, GlyphTwins.All)
            .Reorient(pose.Orientation, pose.UprightBox, pose.Text.IsUpright, FindFreeCells(offset));
    }

    // What a step leaves that takes the cells from how and where they are in from, or from off the layer, to cells at
    // offset, with the selection unless told otherwise.
    private FloatState BuildStep(FloatState? from, FloatingPose pose, FloatingCells cells, CellPoint offset, string name,
        bool selects = true)
    {
        List<IDocumentCommand> commands = [];
        Cell[] covered = [];
        if (cells.Cells.Length > 0 || from?.Cells.Cells.Length > 0)
        {
            var lifted = from is null
                ? null
                : new LiftedCells(from.Cells.Cells, Landings(from.Cells.Cells, from.Offset), from.Under);
            var move = new MoveCellsCommand(LayerId, lifted, cells.Cells, Landings(cells.Cells, offset), name);
            commands.Add(move);
            covered = move.Covered;
        }

        if (selects)
        {
            var selection = cells.Shape.MovedWithin(_session.Document.CanvasSize, offset,
                cells.Shape.Bounds.Offset(offset));
            commands.Add(new SetSelectionCommand(_session.Selection, selection, name));
        }

        return new FloatState(new CompositeCommand(commands, name), pose, cells, offset, covered);
    }

    // Where each cell lands, as a cell index, or -1 off the canvas.
    private int[] Landings(PlacedCell[] cells, CellPoint offset)
    {
        var landings = new int[cells.Length];
        for (var index = 0; index < cells.Length; index++)
            landings[index] = IndexOnCanvas(cells[index].Point.Offset(offset));

        return landings;
    }

    private int IndexOnCanvas(CellPoint point)
    {
        var canvas = _session.Document.CanvasSize;
        return canvas.Contains(point) ? (point.Y * canvas.Width) + point.X : -1;
    }

    // Tells whether a cell is on the canvas and holds nothing but, at most, one of the moving cells, given where it is
    // before the move has taken anything anywhere, as a FloatingCells is, and how far the move takes it.
    private Func<CellPoint, bool> FindFreeCells(CellPoint offset)
    {
        var layer = _session.Document.GetLayer(LayerId);
        var current = Current;
        Dictionary<int, Cell>? under = null;
        return point =>
        {
            var index = IndexOnCanvas(point.Offset(offset));
            if (index < 0)
                return false;

            under ??= UnderCells(current);
            return under.TryGetValue(index, out var cell) ? cell.IsEmpty : layer.GetCell(index).IsEmpty;
        };
    }

    private Dictionary<int, Cell> UnderCells(FloatState state)
    {
        var landings = Landings(state.Cells.Cells, state.Offset);
        var under = new Dictionary<int, Cell>(landings.Length);
        for (var index = 0; index < landings.Length; index++)
        {
            if (landings[index] >= 0)
                under.Add(landings[index], state.Under[index]);
        }

        return under;
    }

    private static string NameOf(Reorientation change) => change switch
    {
        Reorientation.FlipHorizontally => UndoStepNames.FlipHorizontally,
        Reorientation.FlipVertically => UndoStepNames.FlipVertically,
        Reorientation.RotateRightPerceptually => UndoStepNames.RotateRightPerceptually,
        Reorientation.RotateLeftPerceptually => UndoStepNames.RotateLeftPerceptually,
        Reorientation.RotateRightMathematically => UndoStepNames.RotateRightMathematically,
        Reorientation.RotateLeftMathematically => UndoStepNames.RotateLeftMathematically,
        _ => throw new ArgumentOutOfRangeException(nameof(change), change, null)
    };

    // Keeps an offset between the farthest it can go back and forth along one axis, or wherever the gesture began.
    private static int LimitAlong(int offset, int start, int farthestBack, int farthestOn) =>
        Math.Clamp(offset, Math.Min(farthestBack, start), Math.Max(farthestOn, start));

    private static PlacedCell[] TakeCells(Layer layer, SelectionMask mask)
    {
        List<PlacedCell> cells = [];
        for (var row = mask.Bounds.Top; row < mask.Bounds.Bottom; row++)
        {
            foreach (var (column, length) in mask.RunsInRow(row))
            {
                for (var x = column; x < column + length; x++)
                {
                    var point = new CellPoint(x, row);
                    var cell = layer.GetCell(point);
                    if (!cell.IsEmpty)
                        cells.Add(new PlacedCell(point, cell));
                }
            }
        }

        return [.. cells];
    }

    // The clip's cells with something in them, where they land at the paste's corner.
    private static PlacedCell[] BringCells(CellClip clip, CellPoint topLeft)
    {
        List<PlacedCell> cells = [];
        for (var row = clip.Shape.Bounds.Top; row < clip.Shape.Bounds.Bottom; row++)
        {
            foreach (var (column, length) in clip.Shape.RunsInRow(row))
            {
                for (var x = column; x < column + length; x++)
                {
                    var cell = clip.GetCell(new CellPoint(x, row));
                    var landing = new CellPoint(topLeft.X + x, topLeft.Y + row);
                    if (!cell.IsEmpty)
                        cells.Add(new PlacedCell(landing, cell));
                }
            }
        }

        return [.. cells];
    }

    // How and where the cells are after a step, and what lies under each of them there. The step is the history's newest
    // applied one while the document is in this state: one of the move's own, or the one before the move began.
    private sealed record FloatState(IDocumentCommand? Step, FloatingPose Pose, FloatingCells Cells, CellPoint Offset,
        Cell[] Under);
}
