// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.RampStrokes;
using AskiiArt.Core.Tools.Shapes;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// The Gradient tool (ADRs 0084 and 0085). Clicking two cells, or dragging from one to the other, places two nodes with a
/// line between them, and the gradient fills the selection, or the whole canvas, with its ramp's characters, its text
/// colours, its background colours, or any of those together. A click on the line adds a node there, and a Ctrl+click
/// (Cmd+click on macOS) places a midpoint, which says where the gradient is halfway between two nodes. A right click or
/// Backspace on either takes it away. Nodes can be dragged, the line's ends anywhere and the others along the line, as
/// midpoints can. Clicking a node selects it, so the Tool Options toolbar shows its own character, text density and
/// colours; clicking empty canvas brings the tool's options back.
/// The gradient shows in the document as it's edited. Every change is a step of the tool's own, which Undo and Redo go
/// through. Enter makes it one undo step of the document, as switching tools does. Esc takes it away, and Undo brings it
/// back until something else changes.
/// </summary>
public sealed class GradientTool : ITool
{
    /// <summary>The tool's id.</summary>
    public const string Id = "askiiart.gradient";

    private readonly EditingSession _session;
    private readonly PaintColors _colors;
    private readonly ToolSettings _settings;
    private readonly ToolOptionValues _options;
    private readonly ToolOptionValues _nodeOptions = new(GradientOptions.NodeGroup);
    private readonly RampSource _ramp;
    private readonly Func<double> _cellWidthToHeight;
    private readonly Func<IGlyphDensityProvider> _densities;
    private readonly GradientSteps _steps = new();

    // What the gradient draws in the document, from its first node until it's finished or something else changes.
    private LiveShape? _shape;
    private Drawing? _drawn;

    // The document's newest undo step as this gradient left it, so a change from elsewhere can be told from its own.
    private IDocumentCommand? _newestStep;
    private bool _isDrawing;

    private bool _isPlacing;

    // Whether the button is still down from placing the first node, so that a drag to the second is one step.
    private bool _isStarting;
    private Drag? _drag;
    private int? _selectedId;

    // The character the options show for the selected node, which changes only when the user chooses another.
    private Rune _shownCharacter;
    private bool _isFillingNodeOptions;

    // The option of the selected node's that the last step changed, while that's still going on, as while its slider is
    // dragged. The next change of it belongs to the same step.
    private ToolOption? _adjusted;

    private CanvasPoint _pointer;
    private CellPoint _pointerCell;
    private ToolModifiers _modifiers;
    private ToolMarkerReach _reach;
    private Shown _shown;

    /// <summary>Creates the tool for <paramref name="context"/>'s session.</summary>
    public GradientTool(ToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _session = context.Session;
        _colors = context.Colors;
        _settings = context.Settings;
        _options = context.Settings.For(GradientOptions.Group);
        _ramp = GradientOptions.RampIn(context.Settings);
        _cellWidthToHeight = context.CellWidthToHeight;
        _densities = context.Densities;

        ShownOptions = OptionsToShow();
        _options.Changed += OnOptionsChanged;
        _options.ChoicesChanged += OnOptionsChanged;
        _colors.Changed += OnOptionsChanged;
        _session.Document.Changed += OnDocumentChanged;
        _nodeOptions.Changed += OnNodeOptionsChanged;
        _nodeOptions.AdjustmentEnded += OnNodeAdjustmentEnded;
    }

    /// <summary>Raised when the line or the nodes' markers change, or whether Undo or Redo is the tool's.</summary>
    public event EventHandler? OverlayChanged;

    /// <summary>Raised when <see cref="ShownOptions"/> changes.</summary>
    public event EventHandler? ShownOptionsChanged;

    /// <summary>The tool's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor ToolDescriptor { get; } = new(Id, "ToolGradient", "tool.gradient", "paint");

    /// <summary>Registers the tool, as DI does.</summary>
    public static ToolDefinition Definition { get; } = new(ToolDescriptor, context => new GradientTool(context))
    {
        OptionGroups = [GradientOptions.Group],
        WarningFor = GradientOptions.WarningFor
    };

    /// <inheritdoc/>
    public ToolDescriptor Descriptor => ToolDescriptor;

    /// <summary>True: Space + drag pans, between clicks too.</summary>
    public bool AllowsSpacePanning => true;

    /// <summary>False: clicking places nodes.</summary>
    public bool PansWithPrimaryButton => false;

    /// <summary>False: the tool takes no text.</summary>
    public bool IsTakingText => false;

    /// <summary>True from the first node until the gradient is finished or taken away.</summary>
    public bool IsEditing => _steps.Current != GradientDraft.Nothing;

    /// <summary>True while there's a step of the gradient's to take back, Esc's too.</summary>
    public bool TakesUndo => _steps.CanUndo;

    /// <summary>True while there's a step of the gradient's to do again.</summary>
    public bool TakesRedo => _steps.CanRedo;

    /// <summary>The line and the nodes' markers, while a gradient is edited.</summary>
    public ToolOverlay Overlay { get; private set; } = ToolOverlay.None;

    /// <summary>
    /// The selected node's options, or the tool's own while none is selected, with those that count for nothing now left
    /// out, such as the ramp while the gradient doesn't apply to text.
    /// </summary>
    public IReadOnlyList<ShownToolOption> ShownOptions { get; private set; }

    private ColorMode ColorMode => _session.Document.ColorMode;

    private GradientParts Parts => GradientOptions.PartsIn(_options, ColorMode);

    /// <summary>
    /// Places the first node in the pressed cell, unless the active layer is locked or hidden, or the options apply to
    /// nothing or the document can't hold the ramp. With one node placed, the press starts placing the second. Then it
    /// takes hold of a node or a midpoint, adds a node on the line or places a midpoint, or selects no node.
    /// </summary>
    public void PointerPressed(ToolPointerInput input)
    {
        Follow(input);
        if (!IsEditing && !TryStart())
            return;

        if (_steps.Current.Gradient is not { } gradient)
        {
            _isPlacing = true;
            Refresh();
            return;
        }

        PressOn(gradient);
        Refresh();
    }

    /// <summary>Moves what's held, or the end of the line that follows the pointer until it's placed.</summary>
    public void PointerMoved(ToolPointerInput input)
    {
        Follow(input);
        if (!IsEditing)
            return;

        FollowDrag();
        Refresh();
    }

    /// <summary>Places the second node, unless it would be on the first, or lets go of the node or midpoint held.
    /// </summary>
    public void PointerReleased(ToolPointerInput input)
    {
        Follow(input);
        if (!IsEditing)
            return;

        if (_isPlacing)
        {
            if (GradientToPointer() is { } placed)
                Place(placed);

            _isPlacing = false;
            _isStarting = false;
        }
        else if (_drag is { } drag)
        {
            FollowDrag();
            _drag = null;
            if (!drag.Gradient.Equals(_steps.Current.Gradient))
                Push(drag.Gradient);
        }

        Refresh();
    }

    /// <summary>
    /// Takes away the midpoint under the pointer, or the node, unless the line's ends are the only two left. The first
    /// node goes too while it's the only one.
    /// </summary>
    public void SecondaryPressed(ToolPointerInput input)
    {
        Follow(input);
        if (IsEditing)
            RemoveUnderPointer();
    }

    /// <summary>Follows Shift and Ctrl at once while a node is placed or dragged, though the pointer hasn't moved.</summary>
    public void ModifiersChanged(ToolModifiers modifiers)
    {
        if (modifiers == _modifiers)
            return;

        _modifiers = modifiers;
        if (!IsEditing)
            return;

        FollowDrag();
        Refresh();
    }

    /// <summary>
    /// While a gradient is edited, Enter finishes it, Esc takes it away, and Backspace or Delete takes away the node or
    /// midpoint under the pointer. With neither there they do nothing, rather than empty the selected cells. Otherwise
    /// none of them is the tool's, so Esc switches to the Hand tool (ADR 0041).
    /// </summary>
    public bool KeyPressed(ToolKey key, ToolModifiers modifiers)
    {
        if (!IsEditing)
            return false;

        switch (key)
        {
            case ToolKey.Enter:
                Finish();
                return true;
            case ToolKey.Escape:
                TakeAway();
                return true;
            case ToolKey.Backspace:
            case ToolKey.Delete:
                RemoveUnderPointer();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Takes no text.</summary>
    public bool TextEntered(string text) => false;

    /// <summary>Takes back the last step, or just lets go of what's being dragged, which goes back.</summary>
    public void Undo()
    {
        var isDragging = _drag is not null;
        LetGo();
        if (!isDragging && _steps.CanUndo)
            _steps.Undo();

        Refresh();
    }

    /// <summary>Does again the step that was taken back last.</summary>
    public void Redo()
    {
        LetGo();
        if (_steps.CanRedo)
            _steps.Redo();

        Refresh();
    }

    /// <summary>Finishes the gradient as it is, so switching tools keeps it.</summary>
    public void Deactivate()
    {
        Finish();
        _options.Changed -= OnOptionsChanged;
        _options.ChoicesChanged -= OnOptionsChanged;
        _colors.Changed -= OnOptionsChanged;
        _session.Document.Changed -= OnDocumentChanged;
        _nodeOptions.Changed -= OnNodeOptionsChanged;
        _nodeOptions.AdjustmentEnded -= OnNodeAdjustmentEnded;
    }

    private void Follow(ToolPointerInput input)
    {
        _pointer = input.Position;
        _pointerCell = input.Cell;
        _modifiers = input.Modifiers;
        _reach = input.MarkerReach;
    }

    // A gradient that Esc took away, or that was undone to nothing, can't be brought back once another is started.
    private bool TryStart()
    {
        Clear();
        if (!_session.CanEditActiveLayer || !CanDraw())
            return false;

        _shape = new LiveShape(_session, UndoStepNames.Gradient);
        _newestStep = _session.History.NewestStep;
        _session.History.StateChanged += OnHistoryChanged;
        _session.ActiveLayerChanged += OnActiveLayerChanged;
        _steps.Push(GradientDraft.OfFirstNode(_pointerCell));
        _isStarting = true;
        return true;
    }

    private bool CanDraw()
    {
        var parts = Parts;
        return !parts.IsNone && (!parts.Text || _ramp.FitsIn(_session.Document));
    }

    // With Ctrl, a press places a midpoint where it would otherwise add a node. What it adds or places can be dragged at
    // once, all as one step, and a node it adds takes the values the gradient has there.
    private void PressOn(Gradient gradient)
    {
        var grip = GripUnderPointer(gradient);
        var position = PositionUnderPointer(gradient);
        if (grip is { IsMidpoint: false } node)
        {
            Select(node.NodeId);
            Hold(node, gradient);
        }
        else if (position is { } at && _modifiers.HasFlag(ToolModifiers.Command))
        {
            var before = gradient.NodeBefore(at);
            Hold(new Grip(before.Id, IsMidpoint: true), gradient.PlaceMidpoint(before.Id, at));
        }
        else if (grip is { } midpoint)
        {
            Hold(midpoint, gradient);
        }
        else if (position is { } clicked)
        {
            var (withNode, added) = gradient.Add(clicked, SamplerOf(gradient).NodeValuesAt(clicked, ColorMode));
            Select(added.Id);
            Hold(new Grip(added.Id, IsMidpoint: false), withNode);
        }
        else
        {
            Select(null);
        }
    }

    private void Hold(Grip grip, Gradient gradient) => _drag = new Drag(grip, gradient, _pointer);

    // An end goes to the middle of the pointer's cell, kept in line with the other end by Shift and Ctrl, but never onto
    // it. A middle node or a midpoint slides along the line as far as the pointer has gone since the press, once that's
    // further than a click's jitter.
    private void FollowDrag()
    {
        if (_drag is not { } drag)
            return;

        if (drag.Grip.IsMidpoint || !drag.Pressed.IsEnd(drag.Grip.NodeId))
            FollowAlongLine(drag);
        else
            FollowWithEnd(drag);
    }

    private void FollowAlongLine(Drag drag)
    {
        if (!drag.HasMoved && _reach.Covers(drag.PressedAt, _pointer))
            return;

        drag.HasMoved = true;
        var (nodeId, isMidpoint) = drag.Grip;
        var pressed = drag.Pressed;
        var cellWidthToHeight = _cellWidthToHeight();
        var moved = pressed.PositionOf(_pointer, cellWidthToHeight) -
                    pressed.PositionOf(drag.PressedAt, cellWidthToHeight);
        drag.Gradient = isMidpoint
            ? pressed.PlaceMidpoint(nodeId, pressed.MidpointAfter(nodeId)!.Value + moved)
            : pressed.Slide(nodeId, pressed.Find(nodeId)!.Value.Position + moved);
    }

    private void FollowWithEnd(Drag drag)
    {
        if (!drag.HasMoved && _pointerCell == drag.PressedAt.Cell)
            return;

        drag.HasMoved = true;
        var nodeId = drag.Grip.NodeId;
        var pressed = drag.Pressed;
        var other = pressed.Nodes[0].Id == nodeId ? pressed.End : pressed.Start;
        var target = MiddleOf(InLineWith(other.Cell));
        if (target != other)
            drag.Gradient = pressed.MoveEnd(nodeId, target);
    }

    // The pointer's cell, kept in line with another by Shift and Ctrl as the Line tool's end is.
    private CellPoint InLineWith(CellPoint cell)
    {
        var distance = new CellPoint(_pointerCell.X - cell.X, _pointerCell.Y - cell.Y);
        return cell.Offset(MoveConstraint.Apply(distance, _modifiers, _cellWidthToHeight()));
    }

    // The gradient from the only node to where the next would go, or null while that's the same cell.
    private Gradient? GradientToPointer()
    {
        if (_steps.Current.FirstCell is not { } first)
            return null;

        var second = InLineWith(first);
        if (second == first)
            return null;

        var ends = _settings.LastGradientEnds.Get(Parts.Density, _colors, _session.Document.CharacterSet);
        return Gradient.Between(MiddleOf(first), MiddleOf(second), ends);
    }

    private void RemoveUnderPointer()
    {
        if (_drag is not null)
            return;

        if (_steps.Current.FirstCell is { } first)
        {
            if (_reach.Covers(MiddleOf(first), _pointer))
                Undo();

            return;
        }

        if (_steps.Current.Gradient is not { } gradient || GripUnderPointer(gradient) is not { } grip)
            return;

        if (grip.IsMidpoint)
            Push(gradient.RemoveMidpoint(grip.NodeId));
        else if (gradient.Nodes.Count > Gradient.FewestNodes)
            Push(gradient.Remove(grip.NodeId));

        Refresh();
    }

    private void Select(int? nodeId)
    {
        if (nodeId != _selectedId)
            _adjusted = null;

        _selectedId = nodeId;
    }

    // Two clicks are a step each, and a drag is one.
    private void Place(Gradient gradient)
    {
        if (_isStarting)
            _steps.Replace(GradientDraft.Of(gradient));
        else
            Push(gradient);
    }

    private void Push(Gradient gradient)
    {
        _adjusted = null;
        _steps.Push(GradientDraft.Of(gradient));
    }

    private void LetGo()
    {
        _drag = null;
        _isPlacing = false;
        _isStarting = false;
        _adjusted = null;
    }

    // Enter, and switching tools. One node makes no gradient, so it goes.
    private void Finish()
    {
        if (ShownGradient() is { } gradient && _steps.Current.FirstCell is null)
            KeepForNext(gradient);
        else
            Draw(null);

        Clear();
    }

    private void KeepForNext(Gradient gradient)
    {
        var parts = Parts;
        _settings.LastGradientEnds.Keep(gradient, parts);
        if (!parts.Text)
            return;

        foreach (var node in gradient.Nodes)
        {
            if (node.Values.Ink.Character is { } character)
                _settings.RecentGlyphs.Use(character);
        }
    }

    // Esc. Undo brings a whole gradient back, so nothing is a step of its own.
    private void TakeAway()
    {
        LetGo();
        if (_steps.Current.FirstCell is not null)
        {
            Finish();
            return;
        }

        _steps.Push(GradientDraft.Nothing);
        Refresh();
    }

    // Ends the gradient and forgets its steps, leaving what it drew in the document.
    private void Clear()
    {
        _session.History.StateChanged -= OnHistoryChanged;
        _session.ActiveLayerChanged -= OnActiveLayerChanged;
        LetGo();
        _steps.Clear();
        _shape = null;
        _drawn = null;
        _newestStep = null;
        Refresh();
    }

    // The gradient as it shows now: with what's being dragged where it is, or following the pointer to where its second
    // node would go.
    private Gradient? ShownGradient() => _drag?.Gradient ?? _steps.Current.Gradient ?? GradientToPointer();

    // Brings everything that shows in line with the gradient as it is now.
    private void Refresh()
    {
        var gradient = ShownGradient();
        if (_selectedId is { } selectedId && gradient?.Find(selectedId) is null)
            Select(null);

        Draw(gradient);
        FillNodeOptions(gradient);
        ShowOptions();
        ShowOverlay(gradient);
    }

    // Takes back what the gradient drew last and draws it as it is now, unless nothing would change. The document says
    // it changed once for both.
    private void Draw(Gradient? gradient)
    {
        if (_shape is not { } shape)
            return;

        var drawing = gradient is not null && CanDraw() ? new Drawing(gradient, LookNow()) : null;
        if (drawing == _drawn)
            return;

        _isDrawing = true;
        try
        {
            using (_session.Document.BeginChanges())
            {
                shape.TakeBack();
                if (drawing is not null)
                    shape.Show(GradientFill.Create(_session, drawing.Gradient, drawing.Look, _densities()));
            }
        }
        finally
        {
            _isDrawing = false;
        }

        _drawn = drawing;
        _newestStep = _session.History.NewestStep;
    }

    private GradientLook LookNow() =>
        new(_ramp.Ramp, Parts, GradientOptions.FadesToEmpty(_options), _options.Get(GradientOptions.Dither), ColorMode,
            _colors.ForegroundIn(ColorMode), _colors.BackgroundIn(ColorMode), _cellWidthToHeight());

    private GradientSampler SamplerOf(Gradient gradient) => new(gradient, _ramp.Ramp, _densities());

    // The options show the selected node's values. Filling them in changes nothing about the node.
    private void FillNodeOptions(Gradient? gradient)
    {
        if (_selectedId is not { } selectedId || gradient?.Find(selectedId) is not { } node)
            return;

        var character = SamplerOf(gradient).GlyphOf(node);
        _isFillingNodeOptions = true;
        try
        {
            if (GlyphToolOption.Allows(character))
                _nodeOptions.Set(GradientOptions.NodeCharacter, character);

            _nodeOptions.Set(GradientOptions.NodeDensity, ToPercent(node.Values.Density));
            _nodeOptions.Set(GradientOptions.NodeForeground, node.Values.Foreground);
            _nodeOptions.Set(GradientOptions.NodeBackground, node.Values.Background);
            _shownCharacter = _nodeOptions.Get(GradientOptions.NodeCharacter);
        }
        finally
        {
            _isFillingNodeOptions = false;
        }
    }

    private void ShowOptions()
    {
        var options = OptionsToShow();
        if (options.SequenceEqual(ShownOptions))
            return;

        ShownOptions = options;

        // Once a node's swatch is gone, the Color and Swatches windows change the FG or BG colour again.
        if (_colors.OptionTarget is { } target && target.Values == _nodeOptions &&
            !options.Contains(new ShownToolOption(_nodeOptions, target.Option)))
        {
            _colors.OptionTarget = null;
        }

        ShownOptionsChanged?.Invoke(this, EventArgs.Empty);
    }

    // A node has nothing to set while the gradient applies to nothing, so the tool's options stay then.
    private ShownToolOption[] OptionsToShow()
    {
        var parts = Parts;
        if (_selectedId is null || parts.IsNone)
        {
            return
            [
                .. GradientOptions.ShownFor(parts, ColorMode).Select(option => new ShownToolOption(_options, option))
            ];
        }

        return [.. GradientOptions.ShownForNode(parts).Select(option => new ShownToolOption(_nodeOptions, option))];
    }

    private void ShowOverlay(Gradient? gradient)
    {
        var pointedAt = _drag?.Grip;
        if (pointedAt is null && _steps.Current.Gradient is not null && gradient is not null)
            pointedAt = GripUnderPointer(gradient);

        var shown = new Shown(gradient, _steps.Current.FirstCell, pointedAt, _selectedId, TakesUndo, TakesRedo);
        if (shown == _shown)
            return;

        _shown = shown;
        Overlay = OverlayOf(shown);
        OverlayChanged?.Invoke(this, EventArgs.Empty);
    }

    private static ToolOverlay OverlayOf(Shown shown)
    {
        if (shown.Gradient is { } gradient)
        {
            // The midpoints come first, so that a node near one is drawn over it.
            IEnumerable<Grip> grips =
            [
                .. gradient.Midpoints.Select(midpoint => new Grip(midpoint.NodeId, IsMidpoint: true)),
                .. gradient.Nodes.Select(node => new Grip(node.Id, IsMidpoint: false))
            ];
            var markers = grips
                .Select(grip => new ToolMarker(PointOf(grip, gradient), MarkerKindOf(grip, shown)))
                .ToArray();
            return new ToolOverlay(Caret: null, Path: [gradient.Start, gradient.End], Markers: markers);
        }

        if (shown.FirstCell is not { } first)
            return ToolOverlay.None;

        return new ToolOverlay(Caret: null, Markers: [new ToolMarker(MiddleOf(first), ToolMarkerKind.Node)]);
    }

    private static ToolMarkerKind MarkerKindOf(Grip grip, Shown shown)
    {
        var isPointedAt = grip == shown.PointedAt;
        if (grip.IsMidpoint)
            return isPointedAt ? ToolMarkerKind.MidpointUnderPointer : ToolMarkerKind.Midpoint;

        if (grip.NodeId == shown.SelectedId)
            return ToolMarkerKind.SelectedNode;

        return isPointedAt ? ToolMarkerKind.NodeUnderPointer : ToolMarkerKind.Node;
    }

    private static CanvasPoint PointOf(Grip grip, Gradient gradient)
    {
        var position = grip.IsMidpoint
            ? gradient.MidpointAfter(grip.NodeId)
            : gradient.Find(grip.NodeId)?.Position;
        return gradient.PointAt(position!.Value);
    }

    // What the pointer is on the marker of, the nearest where there are several. Of those at one place, a node comes
    // before a midpoint, and a middle node before an end, since it can be slid out of the way.
    private Grip? GripUnderPointer(Gradient gradient)
    {
        IEnumerable<Grip> grips =
        [
            .. gradient.Nodes
                .OrderBy(node => gradient.IsEnd(node.Id))
                .Select(node => new Grip(node.Id, IsMidpoint: false)),
            .. gradient.Midpoints.Select(midpoint => new Grip(midpoint.NodeId, IsMidpoint: true))
        ];

        Grip? nearest = null;
        var nearestDistance = double.MaxValue;
        foreach (var grip in grips)
        {
            var point = PointOf(grip, gradient);
            if (!_reach.Covers(point, _pointer))
                continue;

            var distance = _reach.DistanceSquared(point, _pointer);
            if (distance < nearestDistance)
            {
                nearest = grip;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    // Where along the line the pointer is, or null while it's further from the line than a marker reaches.
    private double? PositionUnderPointer(Gradient gradient)
    {
        var position = Math.Clamp(gradient.PositionOf(_pointer, _cellWidthToHeight()), 0, 1);
        return _reach.Covers(gradient.PointAt(position), _pointer) ? position : null;
    }

    private void OnOptionsChanged(object? sender, EventArgs e) => Refresh();

    // The colour mode says which options there are. Changing it is a step of the document's, which ends the gradient, so
    // there's nothing to redraw.
    private void OnDocumentChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (e.SettingsChanged)
            ShowOptions();
    }

    // The user changed one of the selected node's options.
    private void OnNodeOptionsChanged(object? sender, EventArgs e)
    {
        if (_isFillingNodeOptions || _drag is not null || _selectedId is not { } selectedId ||
            _steps.Current.Gradient is not { } gradient || gradient.Find(selectedId) is not { } node)
        {
            return;
        }

        // A character the document can't hold changes nothing, and the options go back to the node's.
        var character = _nodeOptions.Get(GradientOptions.NodeCharacter);
        if (character != _shownCharacter)
        {
            if (_session.Document.CharacterSet.Allows(character))
                Push(gradient.With(selectedId, node.Values with { Ink = GradientInk.Of(character) }));

            Refresh();
            return;
        }

        var percent = _nodeOptions.Get(GradientOptions.NodeDensity);
        var foreground = _nodeOptions.Get(GradientOptions.NodeForeground);
        var background = _nodeOptions.Get(GradientOptions.NodeBackground);
        if (percent != ToPercent(node.Values.Density))
            Adjust(GradientOptions.NodeDensity, node.Values with { Density = percent / 100.0 });
        else if (foreground != node.Values.Foreground)
            Adjust(GradientOptions.NodeForeground, node.Values with { Foreground = foreground });
        else if (background != node.Values.Background)
            Adjust(GradientOptions.NodeBackground, node.Values with { Background = background });

        // The changes that one drag makes to an option, of its slider or in the Color window, are one step.
        void Adjust(ToolOption option, GradientNodeValues values)
        {
            var changed = GradientDraft.Of(gradient.With(selectedId, values));
            if (_adjusted == option)
                _steps.Replace(changed);
            else
                _steps.Push(changed);

            _adjusted = option;
            Refresh();
        }
    }

    private void OnNodeAdjustmentEnded(object? sender, EventArgs e) => _adjusted = null;

    // Something other than the gradient changed the history, such as a click in the History window, so the gradient
    // ends where it is. Saving changes no step.
    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        if (!_isDrawing && !ReferenceEquals(_session.History.NewestStep, _newestStep))
            Clear();
    }

    // The gradient stays on the layer it was drawn on, whose art it fades to.
    private void OnActiveLayerChanged(object? sender, EventArgs e) => Finish();

    private static int ToPercent(double density) => (int)Math.Round(density * 100, MidpointRounding.AwayFromZero);

    private static CanvasPoint MiddleOf(CellPoint cell) => new(cell.X + 0.5, cell.Y + 0.5);

    // What the pointer can take hold of: a node, or the midpoint after it.
    private readonly record struct Grip(int NodeId, bool IsMidpoint);

    // What the pointer holds: the gradient and the pointer as they were when it was pressed, and the gradient with what's
    // held where it is now.
    private sealed class Drag(Grip grip, Gradient pressed, CanvasPoint pressedAt)
    {
        public Grip Grip { get; } = grip;

        public Gradient Pressed { get; } = pressed;

        public CanvasPoint PressedAt { get; } = pressedAt;

        public bool HasMoved { get; set; }

        public Gradient Gradient { get; set; } = pressed;
    }

    // What the document shows of the gradient now, so a pointer move that changes none of it draws nothing new.
    private sealed record Drawing(Gradient Gradient, GradientLook Look);

    // What the overlay shows now, and whose Undo and Redo are.
    private readonly record struct Shown(
        Gradient? Gradient,
        CellPoint? FirstCell,
        Grip? PointedAt,
        int? SelectedId,
        bool TakesUndo,
        bool TakesRedo);
}
