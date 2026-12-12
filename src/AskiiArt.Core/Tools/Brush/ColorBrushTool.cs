// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tools.Footprints;
using AskiiArt.Core.Tools.Picking;

namespace AskiiArt.Core.Tools.Brush;

/// <summary>
/// The FG Brush and the BG Brush (ADR 0043, ADR 0049): two tools of the Brush group, each painting one of the current
/// colours on the cells under its tip on the active layer. The FG Brush colours the text of cells that have a glyph,
/// and the BG Brush colours the background. A colour of none takes the colour away. Their tip is the Brush group's
/// (ADR 0047), and [ and ] change its size. The moves of one stroke coalesce into one undo step, as the eraser's do.
/// Alt+click (Option+click) picks the brush's colour up from what the canvas shows instead.
/// </summary>
public sealed class ColorBrushTool : ITool
{
    /// <summary>The FG Brush's id.</summary>
    public const string ForegroundId = "askiiart.brush.foreground";

    /// <summary>The BG Brush's id.</summary>
    public const string BackgroundId = "askiiart.brush.background";

    /// <summary>The FG Brush's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor ForegroundDescriptor { get; } =
        new(ForegroundId, "ToolForegroundBrush", "tool.brush.foreground", "paint");

    /// <summary>The BG Brush's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor BackgroundDescriptor { get; } =
        new(BackgroundId, "ToolBackgroundBrush", "tool.brush.background", "paint");

    /// <summary>Registers the FG Brush, as DI does.</summary>
    public static ToolDefinition ForegroundDefinition { get; } = CreateDefinition(PaintColorTarget.Foreground);

    /// <summary>Registers the BG Brush, as DI does.</summary>
    public static ToolDefinition BackgroundDefinition { get; } = CreateDefinition(PaintColorTarget.Background);

    private readonly PaintColorTarget _target;
    private readonly EditingSession _session;
    private readonly PaintColors _colors;
    private readonly BrushTipSource _tip;
    private readonly CellPicker _picker;
    private ToolOverlay _overlay = ToolOverlay.None;

    // The stroke keeps the colour and tip it starts with.
    private FootprintStroke? _stroke;

    /// <summary>
    /// Creates a brush for <paramref name="session"/> that paints the <paramref name="target"/> colour of
    /// <paramref name="colors"/> with <paramref name="tip"/>'s footprint. Call <see cref="Deactivate"/> when done with
    /// it, so it stops following the tip's settings.
    /// </summary>
    public ColorBrushTool(PaintColorTarget target, EditingSession session, PaintColors colors, BrushTipSource tip)
    {
        if (!Enum.IsDefined(target))
            throw new ArgumentOutOfRangeException(nameof(target), target, null);

        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(colors);
        ArgumentNullException.ThrowIfNull(tip);

        _target = target;
        _session = session;
        _colors = colors;
        _tip = tip;
        _picker = new CellPicker(session, colors);
        _tip.Values.Changed += OnTipChanged;
    }

    /// <summary>Raised when the tip's size or shape changes, so the canvas outlines the new one.</summary>
    public event EventHandler? OverlayChanged;

    /// <inheritdoc/>
    public ToolDescriptor Descriptor =>
        _target == PaintColorTarget.Foreground ? ForegroundDescriptor : BackgroundDescriptor;

    /// <summary>True: Space + drag pans.</summary>
    public bool AllowsSpacePanning => true;

    /// <summary>False: dragging paints.</summary>
    public bool PansWithPrimaryButton => false;

    /// <summary>False: the brush takes no text, apart from its keys.</summary>
    public bool IsTakingText => false;

    /// <summary>The tip's footprint, for the canvas to outline under the pointer.</summary>
    public ToolOverlay Overlay
    {
        get
        {
            var footprint = _stroke?.Footprint ?? _tip.Footprint;
            if (_overlay.Footprint != footprint)
                _overlay = new ToolOverlay(Caret: null, footprint);

            return _overlay;
        }
    }

    /// <summary>
    /// With Alt, picks the brush's colour up from the cell. Otherwise starts a stroke, unless the active layer is
    /// locked or hidden, or the document is monochrome and so holds no colours. A stroke may start outside the canvas.
    /// </summary>
    public void PointerPressed(ToolPointerInput input)
    {
        if (input.Modifiers.HasFlag(ToolModifiers.Alt))
        {
            _picker.Start(input.Cell, PickedPart);
            return;
        }

        var colorMode = _session.Document.ColorMode;
        if (!_session.CanEditActiveLayer || colorMode == ColorMode.Monochrome)
            return;

        var color = _target == PaintColorTarget.Foreground
            ? _colors.ForegroundIn(colorMode)
            : _colors.BackgroundIn(colorMode);
        _stroke = new FootprintStroke(_session, _tip.Footprint, cell => Paint(cell, color), UndoStepNames.Paint,
            input);
    }

    /// <summary>
    /// Continues the stroke in a straight line, because a fast drag reports cells far apart. While picking, picks
    /// from each cell the pointer reaches.
    /// </summary>
    public void PointerMoved(ToolPointerInput input)
    {
        _picker.MoveTo(input.Cell);
        _stroke?.MoveTo(input);
    }

    /// <inheritdoc/>
    public void PointerReleased(ToolPointerInput input) => EndGesture();

    /// <summary>
    /// Esc during a stroke takes it back as if it never happened, and Esc while picking gives back the colour from
    /// before. Otherwise Esc isn't the brush's, so the App switches to the Hand tool (ADR 0041).
    /// </summary>
    public bool KeyPressed(ToolKey key, ToolModifiers modifiers)
    {
        if (key != ToolKey.Escape || (_stroke is null && !_picker.IsPicking))
            return false;

        _stroke?.Cancel();
        _picker.Cancel();
        EndGesture();
        return true;
    }

    /// <summary>
    /// [ makes the tip a cell smaller and ] a cell bigger. They're typed text rather than keys, so they work with any
    /// keyboard layout that types them.
    /// </summary>
    public bool TextEntered(string text) => BrushTipOptions.TryUseSizeKey(_tip.Values, text);

    /// <summary>Keeps what the stroke has painted, or the colour picked, so far, and stops following the tip.</summary>
    public void Deactivate()
    {
        EndGesture();
        _tip.Values.Changed -= OnTipChanged;
    }

    private PickedParts PickedPart =>
        _target == PaintColorTarget.Foreground ? PickedParts.Foreground : PickedParts.Background;

    private static ToolDefinition CreateDefinition(PaintColorTarget target)
    {
        var descriptor = target == PaintColorTarget.Foreground ? ForegroundDescriptor : BackgroundDescriptor;
        return new ToolDefinition(descriptor, context => new ColorBrushTool(target, context.Session, context.Colors,
            new BrushTipSource(context.Settings.For(BrushTool.TipOptions), context.CellWidthToHeight)))
        {
            OptionGroups = [BrushTool.TipOptions]
        };
    }

    private void OnTipChanged(object? sender, EventArgs e) => OverlayChanged?.Invoke(this, EventArgs.Empty);

    private void EndGesture()
    {
        var hadStroke = _stroke is not null;
        _stroke = null;
        _picker.End();

        // A size changed during the stroke shows only now.
        if (hadStroke && _overlay.Footprint != _tip.Footprint)
            OverlayChanged?.Invoke(this, EventArgs.Empty);
    }

    private Cell Paint(Cell cell, CellColor color)
    {
        if (_target == PaintColorTarget.Background)
            return cell.WithBackground(color);

        return cell.HasGlyph ? cell.WithForeground(color) : cell;
    }
}
