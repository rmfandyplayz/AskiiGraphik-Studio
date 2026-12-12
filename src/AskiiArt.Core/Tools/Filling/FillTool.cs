// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Matching;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.Picking;
using AskiiArt.Core.Tools.Shapes;

namespace AskiiArt.Core.Tools.Filling;

/// <summary>
/// Fill (ADR 0088), which fills the cells that match the one clicked, as the Magic Wand would select them
/// (<see cref="CellMatchOptions"/>), with the Character Brush's character, the FG colour, the BG colour, or any of those
/// together. It stays inside the selection, and a click outside it fills nothing. The fill shows as soon as the button
/// goes down; dragging left or right before letting go lowers or raises the tolerance, where what cells are compared by
/// has one, and the fill follows. Letting go makes it one undo step, and Esc before then takes it back and puts the
/// tolerance back. It fills nothing on a locked or hidden layer, or while the document can't hold its character.
/// Alt+click (Option+click) picks the character and both colours up from what the canvas shows instead.
/// </summary>
public sealed class FillTool : ITool
{
    /// <summary>The tool's id.</summary>
    public const string Id = "askiiart.fill";

    private readonly EditingSession _session;
    private readonly PaintColors _colors;
    private readonly ToolSettings _settings;
    private readonly ToolOptionValues _options;
    private readonly Func<IGlyphDensityProvider> _densities;
    private readonly CellPicker _picker;

    // The fill in progress, or null when there's none.
    private Drag? _drag;

    // Whether the document is changing because the fill is being drawn again, not from elsewhere.
    private bool _isDrawing;

    /// <summary>
    /// Creates the tool for <paramref name="context"/>'s session. Call <see cref="Deactivate"/> when done with it, so it
    /// stops following the document and its options.
    /// </summary>
    public FillTool(ToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _session = context.Session;
        _colors = context.Colors;
        _settings = context.Settings;
        _options = context.Settings.For(FillOptions.Group);
        _densities = context.Densities;
        _picker = new CellPicker(context.Session, context.Colors, context.Settings.For(CharacterBrushOptions.Group));

        ShownOptions = OptionsToShow();
        _options.Changed += OnOptionsChanged;
        _session.Document.Changed += OnDocumentChanged;
    }

    /// <summary>Never raised: the fill shows in the document itself.</summary>
    public event EventHandler? OverlayChanged
    {
        add { }
        remove { }
    }

    /// <summary>Raised when <see cref="ShownOptions"/> changes.</summary>
    public event EventHandler? ShownOptionsChanged;

    /// <summary>The tool's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor ToolDescriptor { get; } = new(Id, "ToolFill", "tool.fill", "paint");

    /// <summary>
    /// Registers the tool, as DI does. Choosing a character in the Characters window turns its Character option on, so
    /// that it fills with it.
    /// </summary>
    public static ToolDefinition Definition { get; } = new(ToolDescriptor, context => new FillTool(context))
    {
        OptionGroups = [FillOptions.Group, CharacterBrushOptions.Group],
        WarningFor = FillOptions.WarningFor,
        CharacterChosen = settings => settings.For(FillOptions.Group).Set(FillOptions.Character, true)
    };

    /// <inheritdoc/>
    public ToolDescriptor Descriptor => ToolDescriptor;

    /// <summary>True: Space + drag pans.</summary>
    public bool AllowsSpacePanning => true;

    /// <summary>False: clicking fills.</summary>
    public bool PansWithPrimaryButton => false;

    /// <summary>False: the tool takes no text.</summary>
    public bool IsTakingText => false;

    /// <summary>Nothing: the fill shows in the document itself.</summary>
    public ToolOverlay Overlay => ToolOverlay.None;

    /// <summary>
    /// The options that count now: the colours only in a document that has them, the character only while it's filled
    /// with, and the tolerance only where what cells are compared by has one.
    /// </summary>
    public IReadOnlyList<ShownToolOption> ShownOptions { get; private set; }

    /// <summary>
    /// With Alt, picks the character and both colours up from the cell. Otherwise fills the cells that match the one
    /// pressed. The options and colours are kept for the whole drag, apart from the tolerance, which it changes.
    /// </summary>
    public void PointerPressed(ToolPointerInput input)
    {
        _drag = null;
        if (input.Modifiers.HasFlag(ToolModifiers.Alt))
        {
            _picker.Start(input.Cell, PickedParts.All);
            return;
        }

        var document = _session.Document;
        var selection = _session.Selection;
        var isInReach = document.CanvasSize.Contains(input.Cell)
            && (selection.IsEmpty || selection.Mask.Contains(input.Cell));
        if (!isInReach || !_session.CanEditActiveLayer || FillOptions.WarningFor(_settings, document) is not null)
            return;

        var parts = FillOptions.PartsIn(_options, document.ColorMode);
        var character = _settings.For(CharacterBrushOptions.Group).Get(CharacterBrushOptions.Character);
        if (parts.Character)
            _settings.RecentGlyphs.Use(character);

        var look = new FillLook(parts, character, _colors.ForegroundIn(document.ColorMode),
            _colors.BackgroundIn(document.ColorMode));
        var settings = FillOptions.ReadMatch(_options);
        var sample = CellMatchSample.Take(_session, settings.SamplesVisibleLayers, settings.Match, _densities());
        _drag = new Drag(MatchClick.At(input, settings), sample, look, _session.ActiveLayer.Id,
            new LiveShape(_session, UndoStepNames.Fill));
        Redraw(_drag, settings.Tolerance);
    }

    /// <summary>
    /// Dragging right raises the tolerance and dragging left lowers it, one percent every
    /// <see cref="CellMatchOptions.PixelsPerToleranceStep"/> logical pixels from where the button went down. While
    /// picking, picks from each cell the pointer reaches.
    /// </summary>
    public void PointerMoved(ToolPointerInput input)
    {
        _picker.MoveTo(input.Cell);
        if (_drag is not { } drag || !drag.Click.Settings.UsesTolerance)
            return;

        _options.Set(CellMatchOptions.Tolerance, drag.Click.ToleranceAt(input));
        Redraw(drag, _options.Get(CellMatchOptions.Tolerance));
    }

    /// <summary>Ends the fill where it is, as one undo step.</summary>
    public void PointerReleased(ToolPointerInput input)
    {
        PointerMoved(input);
        EndGesture();
    }

    /// <summary>
    /// Esc while filling takes the fill back and puts the tolerance back, and Esc while picking gives back the character
    /// and colours from before. Otherwise Esc isn't the tool's, so the App switches to the Hand tool (ADR 0041).
    /// </summary>
    public bool KeyPressed(ToolKey key, ToolModifiers modifiers)
    {
        if (key != ToolKey.Escape || (_drag is null && !_picker.IsPicking))
            return false;

        _picker.Cancel();
        if (_drag is { } drag)
        {
            _drag = null;
            drag.Shape.TakeBack();
            _options.Set(CellMatchOptions.Tolerance, drag.Click.Settings.Tolerance);
        }

        return true;
    }

    /// <summary>The tool takes no text.</summary>
    public bool TextEntered(string text) => false;

    /// <summary>Keeps the fill made or what was picked so far, and stops following the document and the options.</summary>
    public void Deactivate()
    {
        EndGesture();
        _options.Changed -= OnOptionsChanged;
        _session.Document.Changed -= OnDocumentChanged;
    }

    private void EndGesture()
    {
        _drag = null;
        _picker.End();
    }

    // Takes back the last fill's step and fills again at the tolerance. The sample is from before any of them. Anything
    // else that changed the history or the active layer since, such as an undo during the drag, ends the fill where it is.
    private void Redraw(Drag drag, int tolerance)
    {
        if (drag.DrawnTolerance == tolerance)
            return;

        if (drag.Shape.IsInterrupted || _session.ActiveLayer.Id != drag.LayerId)
        {
            _drag = null;
            return;
        }

        _isDrawing = true;
        try
        {
            drag.Shape.TakeBack();
            var area = _session.Selection.IsEmpty ? null : _session.Selection.Mask;
            var cells = drag.Sample.Select(drag.Click.Cell, tolerance, drag.Click.Settings.IsContiguous, area);
            drag.Shape.Show(drag.Look.Fill(_session.ActiveLayer, cells));
            drag.DrawnTolerance = tolerance;
        }
        finally
        {
            _isDrawing = false;
        }
    }

    private ShownToolOption[] OptionsToShow() =>
        [.. FillOptions.ShownIn(_settings, _session.Document.ColorMode)];

    private void ShowOptions()
    {
        var options = OptionsToShow();
        if (options.SequenceEqual(ShownOptions))
            return;

        ShownOptions = options;
        ShownOptionsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnOptionsChanged(object? sender, EventArgs e) => ShowOptions();

    // A change from elsewhere during a drag, such as an undo, makes the sample out of date, so it ends the fill where it
    // is. The colour mode says which options there are.
    private void OnDocumentChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (!_isDrawing)
            _drag = null;

        if (e.SettingsChanged)
            ShowOptions();
    }

    // A fill in progress: the click that started it, what the cells were then, what it puts in them and where.
    private sealed class Drag(MatchClick click, CellMatchSample sample, FillLook look, Guid layerId, LiveShape shape)
    {
        public MatchClick Click { get; } = click;

        public CellMatchSample Sample { get; } = sample;

        public FillLook Look { get; } = look;

        public Guid LayerId { get; } = layerId;

        public LiveShape Shape { get; } = shape;

        // The tolerance the fill is drawn at, or null before it's drawn.
        public int? DrawnTolerance { get; set; }
    }
}
