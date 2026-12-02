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
/// The Gradient tool (ADR 0084). Clicking two cells, or dragging from one to the other, places two nodes with a line
/// between them, and the gradient fills the selection, or the whole canvas, through its ramp's characters. A click on the
/// line adds a node there; a right click or Backspace on a node takes it away. Nodes can be dragged, the line's ends
/// anywhere and the others along the line. Clicking a node selects it, so the Tool Options toolbar shows its own
/// character and text density; clicking empty canvas brings the tool's options back.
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
    private NodeDrag? _drag;
    private int? _selectedId;

    // The character the options show for the selected node, which changes only when the user chooses another.
    private Rune _shownCharacter;
    private bool _isFillingNodeOptions;

    // Whether the last step was a change of the selected node's density that's still going on, as while its slider is
    // dragged, so the next change of it belongs to the same step.
    private bool _isAdjustingDensity;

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

    private bool AppliesDensity => GradientOptions.AppliesDensity(_options);

    /// <summary>
    /// Places the first node in the pressed cell, unless the active layer is locked or hidden, or the options apply to
    /// nothing or the document can't hold the ramp. With one node placed, the press starts placing the second. Then it
    /// takes hold of a node, adds one on the line, or selects none.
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

        if (NodeUnderPointer(gradient) is { } node)
            Grab(gradient, node);
        else if (PositionUnderPointer(gradient) is { } position)
            AddNode(gradient, position);
        else
            Select(null);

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

    /// <summary>Places the second node, unless it would be on the first, or lets go of the node held.</summary>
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
    /// Takes away the node under the pointer, unless the line's ends are the only two left. The first node goes too
    /// while it's the only one.
    /// </summary>
    public void SecondaryPressed(ToolPointerInput input)
    {
        Follow(input);
        if (IsEditing)
            RemoveNodeUnderPointer();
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
    /// While a gradient is edited, Enter finishes it, Esc takes it away, and Backspace or Delete takes away the node
    /// under the pointer. With no node there they do nothing, rather than empty the selected cells. Otherwise none of
    /// them is the tool's, so Esc switches to the Hand tool (ADR 0041).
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
                RemoveNodeUnderPointer();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Takes no text.</summary>
    public bool TextEntered(string text) => false;

    /// <summary>Takes back the last step, or just lets go of a node being dragged, which goes back.</summary>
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

    private bool CanDraw() => _options.Get(GradientOptions.Text) && _ramp.FitsIn(_session.Document);

    private void Grab(Gradient gradient, GradientNode node)
    {
        Select(node.Id);
        _drag = new NodeDrag(node.Id, gradient, _pointer);
    }

    // The new node takes the values the gradient has there, and can be dragged at once. It's all one step.
    private void AddNode(Gradient gradient, double position)
    {
        var (ink, density) = SamplerOf(gradient).NodeValuesAt(position);
        var (withNode, added) = gradient.Add(position, ink, density);
        Grab(withNode, added);
    }

    // An end goes to the middle of the pointer's cell, kept in line with the other end by Shift and Ctrl, but never onto
    // it. A middle node slides along the line as far as the pointer has gone since the press, once that's further than a
    // click's jitter.
    private void FollowDrag()
    {
        if (_drag is not { } drag)
            return;

        var pressed = drag.Pressed;
        if (!pressed.IsEnd(drag.NodeId))
        {
            if (!drag.HasMoved && _reach.Covers(drag.PressedAt, _pointer))
                return;

            drag.HasMoved = true;
            var cellWidthToHeight = _cellWidthToHeight();
            var moved = pressed.PositionOf(_pointer, cellWidthToHeight) -
                        pressed.PositionOf(drag.PressedAt, cellWidthToHeight);
            drag.Gradient = pressed.Slide(drag.NodeId, pressed.Find(drag.NodeId)!.Value.Position + moved);
            return;
        }

        if (!drag.HasMoved && _pointerCell == drag.PressedAt.Cell)
            return;

        drag.HasMoved = true;
        var other = pressed.Nodes[0].Id == drag.NodeId ? pressed.End : pressed.Start;
        var target = MiddleOf(InLineWith(other.Cell));
        if (target != other)
            drag.Gradient = pressed.MoveEnd(drag.NodeId, target);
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
        return second == first ? null : Gradient.Between(MiddleOf(first), MiddleOf(second), NewEnds());
    }

    // The last gradient's, unless the document can't hold one of its characters.
    private GradientEnds NewEnds()
    {
        var ends = _settings.LastGradientEnds.Get(AppliesDensity);
        if (CanHold(ends.StartInk) && CanHold(ends.EndInk))
            return ends;

        return AppliesDensity ? GradientEnds.FadeOut : GradientEnds.DarkToLight;
    }

    private bool CanHold(GradientInk ink) =>
        ink.Character is not { } character || _session.Document.CharacterSet.Allows(character);

    private void RemoveNodeUnderPointer()
    {
        if (_drag is not null)
            return;

        if (_steps.Current.FirstCell is { } first)
        {
            if (_reach.Covers(MiddleOf(first), _pointer))
                Undo();

            return;
        }

        if (_steps.Current.Gradient is not { } gradient || gradient.Nodes.Count <= Gradient.FewestNodes ||
            NodeUnderPointer(gradient) is not { } node)
        {
            return;
        }

        Push(gradient.Remove(node.Id));
        Refresh();
    }

    private void Select(int? nodeId)
    {
        if (nodeId != _selectedId)
            _isAdjustingDensity = false;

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
        _isAdjustingDensity = false;
        _steps.Push(GradientDraft.Of(gradient));
    }

    private void LetGo()
    {
        _drag = null;
        _isPlacing = false;
        _isStarting = false;
        _isAdjustingDensity = false;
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
        if (!_options.Get(GradientOptions.Text))
            return;

        _settings.LastGradientEnds.Keep(gradient, AppliesDensity);
        foreach (var node in gradient.Nodes)
        {
            if (node.Ink.Character is { } character)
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

    // The gradient as it shows now: with the node being dragged where it is, or following the pointer to where its
    // second node would go.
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

    private GradientLook LookNow()
    {
        var colorMode = _session.Document.ColorMode;
        return new GradientLook(_ramp.Ramp, AppliesDensity, GradientOptions.FadesToEmpty(_options),
            _colors.ForegroundIn(colorMode), _colors.BackgroundIn(colorMode), _cellWidthToHeight());
    }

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

            _nodeOptions.Set(GradientOptions.NodeDensity, ToPercent(node.Density));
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
        ShownOptionsChanged?.Invoke(this, EventArgs.Empty);
    }

    // A node has nothing to set while the gradient doesn't apply to text, so the tool's options stay then.
    private ShownToolOption[] OptionsToShow()
    {
        if (_selectedId is null || !_options.Get(GradientOptions.Text))
            return [.. GradientOptions.ShownFor(_options).Select(option => new ShownToolOption(_options, option))];

        var character = new ShownToolOption(_nodeOptions, GradientOptions.NodeCharacter);
        if (!AppliesDensity)
            return [character];

        return [character, new ShownToolOption(_nodeOptions, GradientOptions.NodeDensity)];
    }

    private void ShowOverlay(Gradient? gradient)
    {
        var pointedAt = _drag?.NodeId;
        if (pointedAt is null && _steps.Current.Gradient is not null && gradient is not null)
            pointedAt = NodeUnderPointer(gradient)?.Id;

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
            var markers = gradient.Nodes
                .Select(node => new ToolMarker(gradient.PointAt(node.Position), MarkerKindOf(node.Id, shown)))
                .ToArray();
            return new ToolOverlay(Caret: null, Path: [gradient.Start, gradient.End], Markers: markers);
        }

        if (shown.FirstCell is not { } first)
            return ToolOverlay.None;

        return new ToolOverlay(Caret: null, Markers: [new ToolMarker(MiddleOf(first), ToolMarkerKind.Node)]);
    }

    private static ToolMarkerKind MarkerKindOf(int nodeId, Shown shown)
    {
        if (nodeId == shown.SelectedId)
            return ToolMarkerKind.SelectedNode;

        return nodeId == shown.PointedAtId ? ToolMarkerKind.NodeUnderPointer : ToolMarkerKind.Node;
    }

    // The node whose marker the pointer is on, the nearest where several are. Of nodes at one place, a middle one comes
    // before an end, since it can be slid out of the way.
    private GradientNode? NodeUnderPointer(Gradient gradient)
    {
        GradientNode? nearest = null;
        var nearestDistance = double.MaxValue;
        foreach (var node in gradient.Nodes.OrderBy(node => gradient.IsEnd(node.Id)))
        {
            var position = gradient.PointAt(node.Position);
            if (!_reach.Covers(position, _pointer))
                continue;

            var distance = _reach.DistanceSquared(position, _pointer);
            if (distance < nearestDistance)
            {
                nearest = node;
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

    // The user changed the selected node's character or density. The changes a drag of the density's slider makes are
    // one step.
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
                Push(gradient.With(node with { Ink = GradientInk.Of(character) }));

            Refresh();
            return;
        }

        var percent = _nodeOptions.Get(GradientOptions.NodeDensity);
        if (percent == ToPercent(node.Density))
            return;

        var changed = GradientDraft.Of(gradient.With(node with { Density = percent / 100.0 }));
        if (_isAdjustingDensity)
            _steps.Replace(changed);
        else
            _steps.Push(changed);

        _isAdjustingDensity = true;
        Refresh();
    }

    private void OnNodeAdjustmentEnded(object? sender, EventArgs e) => _isAdjustingDensity = false;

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

    // A node held by the pointer: the gradient and the pointer as they were when it was pressed, and the gradient with
    // the node where it is now.
    private sealed class NodeDrag(int nodeId, Gradient pressed, CanvasPoint pressedAt)
    {
        public int NodeId { get; } = nodeId;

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
        int? PointedAtId,
        int? SelectedId,
        bool TakesUndo,
        bool TakesRedo);
}
