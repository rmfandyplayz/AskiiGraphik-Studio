// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tools.Selecting;

/// <summary>
/// The Polygonal Lasso (ARCHITECTURE §10, ADR 0060): each click adds a corner, and a line follows the pointer from the
/// last one. Clicking the first corner's marker, double-clicking or pressing Enter selects every cell whose centre the
/// shape goes round, combined with the selection by the mode, as one undo step. Backspace or Undo takes the last
/// corner away (ADR 0083), and Esc cancels. While it's drawn, the canvas shows a marker on each corner, faintly how the shape would close, and
/// what a double-click where the pointer is would select (ADR 0061). A shape of fewer than three corners goes round
/// nothing and counts as a click, which deselects when replacing.
/// </summary>
public sealed class PolygonalLassoTool : ITool
{
    /// <summary>The tool's id.</summary>
    public const string Id = "askiiart.select.polygon";

    // A shape needs this many corners to go round anything; one with fewer is a click.
    private const int FewestCornersOfAShape = 3;

    private readonly EditingSession _session;
    private readonly SelectionCombiner _combiner;
    private readonly SelectionArrows _arrows;
    private readonly List<CanvasPoint> _corners = [];
    private CanvasPoint _pointer;
    private ToolMarkerReach _reach;
    private ToolOverlay _overlay = ToolOverlay.None;

    /// <summary>Creates the tool for <paramref name="context"/>'s session.</summary>
    public PolygonalLassoTool(ToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _session = context.Session;
        _combiner = new SelectionCombiner(context.Session, context.Settings.For(SelectionToolOptions.Group),
            ShowPreview);
        _arrows = new SelectionArrows(context);
    }

    /// <summary>
    /// Raised when a corner is added or taken away, the pointer moves while there are corners, an undo or redo
    /// changes what finishing would select, or the shape ends.
    /// </summary>
    public event EventHandler? OverlayChanged;

    /// <summary>The tool's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor ToolDescriptor { get; } =
        new(Id, "ToolPolygonalLasso", "tool.select.polygon", "select");

    /// <summary>Registers the Polygonal Lasso, as DI does.</summary>
    public static ToolDefinition Definition { get; } = new(ToolDescriptor, context => new PolygonalLassoTool(context))
    {
        OptionGroups = [SelectionToolOptions.Group]
    };

    /// <inheritdoc/>
    public ToolDescriptor Descriptor => ToolDescriptor;

    /// <summary>True: Space + drag pans, between clicks too.</summary>
    public bool AllowsSpacePanning => true;

    /// <summary>False: clicking adds corners.</summary>
    public bool PansWithPrimaryButton => false;

    /// <summary>False: the tool takes no text.</summary>
    public bool IsTakingText => false;

    /// <summary>True while a shape is being drawn, so Enter, Backspace and Esc are the tool's.</summary>
    public bool IsDrawing => _corners.Count > 0;

    /// <summary>True while a shape is being drawn, when Undo takes the last corner away, as Backspace does.</summary>
    public bool TakesUndo => IsDrawing;

    /// <summary>The corners, the line from the last one to the pointer, and what the shape would select.</summary>
    public ToolOverlay Overlay => _overlay;

    // True when a click now would finish the shape on its first corner: there are enough corners to make one, and the
    // pointer is on the first corner's marker.
    private bool IsPointerOnFinish => _corners.Count >= FewestCornersOfAShape && _reach.Covers(_corners[0], _pointer);

    /// <summary>
    /// Adds a corner where the pointer is, starting a shape if there's none. The second click of a double-click, or a
    /// click on the first corner's marker, finishes the shape instead.
    /// </summary>
    public void PointerPressed(ToolPointerInput input)
    {
        _pointer = input.Position;
        _reach = input.MarkerReach;
        if (!IsDrawing)
        {
            _arrows.EndMove();
            _combiner.Start(input.Modifiers);
            _corners.Add(_pointer);
            ShowPath();
            return;
        }

        if (input.ClickCount >= 2 || IsPointerOnFinish)
        {
            Finish();
            return;
        }

        _corners.Add(_pointer);
        ShowPath();
    }

    /// <summary>
    /// Moves the line from the last corner to the pointer. On the first corner's marker, the line joins it instead.
    /// </summary>
    public void PointerMoved(ToolPointerInput input)
    {
        _pointer = input.Position;
        _reach = input.MarkerReach;
        if (IsDrawing)
            ShowPath();
    }

    /// <summary>Does nothing: corners are added when the button goes down.</summary>
    public void PointerReleased(ToolPointerInput input)
    {
    }

    /// <summary>
    /// While drawing, Enter finishes the shape, Backspace takes the last corner away (the first, too, which cancels)
    /// and Esc cancels. Otherwise none of them is the tool's, so Esc switches to the Hand tool (ADR 0041).
    /// With something selected and no shape being drawn, the arrows move the selected cells as the Move tool's do, and
    /// Enter ends that move and deselects (ADR 0073).
    /// </summary>
    public bool KeyPressed(ToolKey key, ToolModifiers modifiers)
    {
        if (!IsDrawing)
            return _arrows.KeyPressed(key, isGestureUnderWay: false);

        switch (key)
        {
            case ToolKey.Enter:
                Finish();
                return true;
            case ToolKey.Backspace:
                RemoveLastCorner();
                return true;
            case ToolKey.Escape:
                Cancel();
                return true;
            default:
                return _arrows.KeyPressed(key, isGestureUnderWay: true);
        }
    }

    /// <summary>
    /// Flips or turns the selected cells, or the whole layer when nothing is selected, and leaves them floating
    /// (ADR 0092). Does nothing while a selection is being made.
    /// </summary>
    public bool Reorient(Reorientation change) => _arrows.Reorient(change, IsDrawing);

    /// <summary>Notes when an arrow is let go, which decides whether the next press starts a new step.</summary>
    public void ArrowReleased(ToolKey arrow) => _arrows.ArrowReleased(arrow);

    /// <summary>Takes no text.</summary>
    public bool TextEntered(string text) => false;

    /// <summary>Takes the last corner away, as Backspace does; the first, too, which cancels.</summary>
    public void Undo()
    {
        if (IsDrawing)
            RemoveLastCorner();
    }

    /// <summary>Cancels a shape in progress, leaving the selection as it was, and ends a move the arrows made.</summary>
    public void Deactivate()
    {
        Cancel();
        _arrows.Detach();
    }

    private void RemoveLastCorner()
    {
        _corners.RemoveAt(_corners.Count - 1);
        if (!IsDrawing)
        {
            Cancel();
            return;
        }

        ShowPath();
    }

    private void Finish()
    {
        var shape = ShapeOf(_session.Document.CanvasSize, _corners);
        Cancel();
        _combiner.Finish(shape, UndoStepNames.PolygonalLasso);
    }

    private void Cancel()
    {
        _corners.Clear();
        _combiner.Stop();
        ShowPath();
    }

    // The shape is the corners and the pointer, as a double-click there would make it, or the corners alone when a
    // click would finish it on the first corner. The canvas works it out only if it draws this overlay.
    private void ShowPath()
    {
        if (!IsDrawing)
        {
            SetOverlay(ToolOverlay.None);
            return;
        }

        var isClosing = IsPointerOnFinish;
        IReadOnlyList<CanvasPoint> outline = isClosing ? [.. _corners] : [.. _corners, _pointer];
        SetOverlay(new ToolOverlay(Caret: null,
            SelectionPreview: _combiner.Preview(() => ShapeOf(_session.Document.CanvasSize, outline)),
            Path: isClosing ? [.. _corners, _corners[0]] : outline,
            ShowsPathClosing: !isClosing && outline.Count > 2,
            Markers: Markers(isClosing)));
    }

    // An undo or redo during the shape changed the selection it combines with.
    private void ShowPreview(SelectionPreview preview) => SetOverlay(_overlay with { SelectionPreview = preview });

    private static SelectionMask? ShapeOf(CanvasSize canvasSize, IReadOnlyList<CanvasPoint> corners)
    {
        if (corners.Count < FewestCornersOfAShape)
            return null;

        return SelectionShapes.Polygon(canvasSize, corners);
    }

    private ToolMarker[] Markers(bool isClosing)
    {
        var markers = new ToolMarker[_corners.Count];
        markers[0] = new ToolMarker(_corners[0], isClosing ? ToolMarkerKind.FinishUnderPointer : ToolMarkerKind.Finish);
        for (var index = 1; index < _corners.Count; index++)
            markers[index] = new ToolMarker(_corners[index], ToolMarkerKind.Corner);

        return markers;
    }

    private void SetOverlay(ToolOverlay overlay)
    {
        if (overlay == _overlay)
            return;

        _overlay = overlay;
        OverlayChanged?.Invoke(this, EventArgs.Empty);
    }
}
