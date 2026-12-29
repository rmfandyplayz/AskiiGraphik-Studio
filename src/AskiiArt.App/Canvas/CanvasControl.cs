// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Diagnostics;
using AskiiArt.App.Canvas.FrameRate;
using AskiiArt.App.Canvas.Rendering;
using AskiiArt.App.Hosting;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Tools;
using AskiiArt.Imaging.Fonts;
using AskiiArt.Imaging.Glyphs;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;
using SkiaSharp;

namespace AskiiArt.App.Canvas;

/// <summary>
/// The one control that draws the whole canvas (ARCHITECTURE §12): only the visible cells, from
/// the composite cache and the glyph atlas, at the display's real pixel size. It also handles
/// zooming (Ctrl/Cmd + wheel), panning (wheel, middle-drag, Space + drag when the tool allows it)
/// and the hover highlight, and passes everything else to the active tool in cell terms.
/// Scrollbars bind to its offset properties, which are in device pixels.
/// </summary>
internal sealed partial class CanvasControl : Control, ICustomHitTest
{
    public static readonly StyledProperty<CompositeCache?> CompositeProperty =
        AvaloniaProperty.Register<CanvasControl, CompositeCache?>(nameof(Composite));

    public static readonly StyledProperty<LoadedFont?> FontProperty =
        AvaloniaProperty.Register<CanvasControl, LoadedFont?>(nameof(Font));

    public static readonly StyledProperty<GlyphAtlasCache?> AtlasesProperty =
        AvaloniaProperty.Register<CanvasControl, GlyphAtlasCache?>(nameof(Atlases));

    public static readonly StyledProperty<double> BaseFontSizeProperty =
        AvaloniaProperty.Register<CanvasControl, double>(nameof(BaseFontSize), 16);

    public static readonly StyledProperty<double> ZoomFactorProperty =
        AvaloniaProperty.Register<CanvasControl, double>(nameof(ZoomFactor), ZoomLevels.ActualSize,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsGridVisibleProperty =
        AvaloniaProperty.Register<CanvasControl, bool>(nameof(IsGridVisible));

    public static readonly StyledProperty<bool> IsMouseActingAsPenProperty =
        AvaloniaProperty.Register<CanvasControl, bool>(nameof(IsMouseActingAsPen));

    public static readonly StyledProperty<double> CanvasMarginProperty =
        AvaloniaProperty.Register<CanvasControl, double>(nameof(CanvasMargin), 64);

    public static readonly StyledProperty<Thickness> SafeAreaProperty =
        AvaloniaProperty.Register<CanvasControl, Thickness>(nameof(SafeArea));

    public static readonly StyledProperty<IBrush?> PasteboardBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(PasteboardBrush));

    public static readonly StyledProperty<IBrush?> PaperBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(PaperBrush));

    public static readonly StyledProperty<IBrush?> InkBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(InkBrush));

    public static readonly StyledProperty<IBrush?> GridLineBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(GridLineBrush));

    public static readonly StyledProperty<IBrush?> HoverBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(HoverBrush));

    public static readonly StyledProperty<IBrush?> FallbackGlyphBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(FallbackGlyphBrush));

    public static readonly StyledProperty<IBrush?> PlaceholderGlyphBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(PlaceholderGlyphBrush));

    public static readonly StyledProperty<IBrush?> CaretBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(CaretBrush));

    public static readonly StyledProperty<double> CaretThicknessProperty =
        AvaloniaProperty.Register<CanvasControl, double>(nameof(CaretThickness), 2);

    public static readonly StyledProperty<IBrush?> SelectionBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(SelectionBrush));

    public static readonly StyledProperty<IBrush?> SelectionBackdropBrushProperty =
        AvaloniaProperty.Register<CanvasControl, IBrush?>(nameof(SelectionBackdropBrush));

    public static readonly StyledProperty<double> SelectionThicknessProperty =
        AvaloniaProperty.Register<CanvasControl, double>(nameof(SelectionThickness), 1);

    public static readonly StyledProperty<double> SelectionDashLengthProperty =
        AvaloniaProperty.Register<CanvasControl, double>(nameof(SelectionDashLength), 4);

    public static readonly StyledProperty<double> SelectionAntsSpeedProperty =
        AvaloniaProperty.Register<CanvasControl, double>(nameof(SelectionAntsSpeed), 12);

    public static readonly StyledProperty<SessionSelection?> SelectionProperty =
        AvaloniaProperty.Register<CanvasControl, SessionSelection?>(nameof(Selection));

    public static readonly StyledProperty<ITool?> ToolProperty =
        AvaloniaProperty.Register<CanvasControl, ITool?>(nameof(Tool));

    public static readonly StyledProperty<FrameTimings?> FrameTimingsProperty =
        AvaloniaProperty.Register<CanvasControl, FrameTimings?>(nameof(FrameTimings));

    public static readonly DirectProperty<CanvasControl, CellPoint?> HoveredCellProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, CellPoint?>(nameof(HoveredCell),
            control => control.HoveredCell, (control, value) => control.HoveredCell = value);

    public static readonly DirectProperty<CanvasControl, double?> TurnDegreesProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, double?>(nameof(TurnDegrees),
            control => control.TurnDegrees, (control, value) => control.TurnDegrees = value);

    public static readonly DirectProperty<CanvasControl, CanvasPoint?> PointerCanvasPositionProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, CanvasPoint?>(nameof(PointerCanvasPosition),
            control => control.PointerCanvasPosition, (control, value) => control.PointerCanvasPosition = value);

    public static readonly DirectProperty<CanvasControl, CanvasPoint> ViewCentreProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, CanvasPoint>(nameof(ViewCentre),
            control => control.ViewCentre, (control, value) => control.ViewCentre = value);

    public static readonly DirectProperty<CanvasControl, double> HorizontalOffsetProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, double>(nameof(HorizontalOffset),
            control => control.HorizontalOffset, (control, value) => control.ScrollTo(value, control.VerticalOffset),
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<CanvasControl, double> VerticalOffsetProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, double>(nameof(VerticalOffset),
            control => control.VerticalOffset, (control, value) => control.ScrollTo(control.HorizontalOffset, value),
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly DirectProperty<CanvasControl, double> HorizontalMaximumProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, double>(nameof(HorizontalMaximum),
            control => control.HorizontalMaximum);

    public static readonly DirectProperty<CanvasControl, double> VerticalMaximumProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, double>(nameof(VerticalMaximum),
            control => control.VerticalMaximum);

    public static readonly DirectProperty<CanvasControl, double> HorizontalViewportProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, double>(nameof(HorizontalViewport),
            control => control.HorizontalViewport);

    public static readonly DirectProperty<CanvasControl, double> VerticalViewportProperty =
        AvaloniaProperty.RegisterDirect<CanvasControl, double>(nameof(VerticalViewport),
            control => control.VerticalViewport);

    // How far one notch of the mouse wheel scrolls, in logical pixels (the same as a ScrollViewer).
    private const double WheelScrollDistance = 50;

    private readonly CanvasSceneBuilder _sceneBuilder = new();
    private readonly WheelGestureTracker _wheelGesture = new();
    private readonly AltClickMenuGuard _altClickMenuGuard = new();
    private readonly Stopwatch _antsClock = Stopwatch.StartNew();
    private readonly PausableClock _unselectedHatchClock = new();
    private readonly ToolCursors _cursors;
    private CanvasViewport? _viewport;
    private double _renderScaling = 1;
    private Point? _pointerPosition;

    // The cell under the pointer, on the canvas or past its edges, where a moved selection can be (ADR 0071).
    private CellPoint? _pointerCell;
    private CellPoint? _brushTopLeft;
    private Point? _panStart;
    private PixelPoint _panStartOffset;
    private bool _isSpaceHeld;
    private bool _isToolGestureActive;
    private Point? _zoomAnchor;
    private CompositeCache? _subscribedComposite;
    private TopLevel? _topLevel;
    private double _horizontalOffset;
    private double _verticalOffset;
    private bool _isPublishingViewport;
    private bool _isMotionFrameRequested;
    private SelectionMotion _paintedMotion;
    private SelectionLook? _look;
    private Avalonia.Styling.ThemeVariant? _lookTheme;

    static CanvasControl()
    {
        FocusableProperty.OverrideDefaultValue<CanvasControl>(true);
        ClipToBoundsProperty.OverrideDefaultValue<CanvasControl>(true);
        AffectsRender<CanvasControl>(IsGridVisibleProperty, PasteboardBrushProperty, PaperBrushProperty,
            InkBrushProperty, GridLineBrushProperty, HoverBrushProperty, FallbackGlyphBrushProperty,
            PlaceholderGlyphBrushProperty, CaretBrushProperty, CaretThicknessProperty);
    }

    public CanvasControl() => _cursors = new ToolCursors(this, PlatformTraits.Current);

    public CompositeCache? Composite
    {
        get => GetValue(CompositeProperty);
        set => SetValue(CompositeProperty, value);
    }

    public LoadedFont? Font
    {
        get => GetValue(FontProperty);
        set => SetValue(FontProperty, value);
    }

    /// <summary>The shared glyph atlases; the control picks the one for its font and zoom.</summary>
    public GlyphAtlasCache? Atlases
    {
        get => GetValue(AtlasesProperty);
        set => SetValue(AtlasesProperty, value);
    }

    /// <summary>The font size at 100% zoom, in logical pixels.</summary>
    public double BaseFontSize
    {
        get => GetValue(BaseFontSizeProperty);
        set => SetValue(BaseFontSizeProperty, value);
    }

    public double ZoomFactor
    {
        get => GetValue(ZoomFactorProperty);
        set => SetValue(ZoomFactorProperty, value);
    }

    public bool IsGridVisible
    {
        get => GetValue(IsGridVisibleProperty);
        set => SetValue(IsGridVisibleProperty, value);
    }

    /// <summary>Whether the mouse presses like a pen at half pressure, from the Debug menu (ADR 0054).</summary>
    public bool IsMouseActingAsPen
    {
        get => GetValue(IsMouseActingAsPenProperty);
        set => SetValue(IsMouseActingAsPenProperty, value);
    }

    /// <summary>
    /// The empty space past the zone around the canvas, or past the room around a selection beyond it, when scrolled
    /// to an edge, in logical pixels (ADR 0072).
    /// </summary>
    public double CanvasMargin
    {
        get => GetValue(CanvasMarginProperty);
        set => SetValue(CanvasMarginProperty, value);
    }

    /// <summary>
    /// How much of each edge windows and toolbars cover, in logical pixels. The canvas centres itself and
    /// scrolls within the rest (ADR 0035).
    /// </summary>
    public Thickness SafeArea
    {
        get => GetValue(SafeAreaProperty);
        set => SetValue(SafeAreaProperty, value);
    }

    public IBrush? PasteboardBrush
    {
        get => GetValue(PasteboardBrushProperty);
        set => SetValue(PasteboardBrushProperty, value);
    }

    public IBrush? PaperBrush
    {
        get => GetValue(PaperBrushProperty);
        set => SetValue(PaperBrushProperty, value);
    }

    public IBrush? InkBrush
    {
        get => GetValue(InkBrushProperty);
        set => SetValue(InkBrushProperty, value);
    }

    public IBrush? GridLineBrush
    {
        get => GetValue(GridLineBrushProperty);
        set => SetValue(GridLineBrushProperty, value);
    }

    public IBrush? HoverBrush
    {
        get => GetValue(HoverBrushProperty);
        set => SetValue(HoverBrushProperty, value);
    }

    public IBrush? FallbackGlyphBrush
    {
        get => GetValue(FallbackGlyphBrushProperty);
        set => SetValue(FallbackGlyphBrushProperty, value);
    }

    public IBrush? PlaceholderGlyphBrush
    {
        get => GetValue(PlaceholderGlyphBrushProperty);
        set => SetValue(PlaceholderGlyphBrushProperty, value);
    }

    public IBrush? CaretBrush
    {
        get => GetValue(CaretBrushProperty);
        set => SetValue(CaretBrushProperty, value);
    }

    /// <summary>The text caret outline's thickness, in logical pixels.</summary>
    public double CaretThickness
    {
        get => GetValue(CaretThicknessProperty);
        set => SetValue(CaretThicknessProperty, value);
    }

    /// <summary>The dashes of the selection outline.</summary>
    public IBrush? SelectionBrush
    {
        get => GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    /// <summary>Between the dashes of the selection outline, so it shows on light and dark art alike.</summary>
    public IBrush? SelectionBackdropBrush
    {
        get => GetValue(SelectionBackdropBrushProperty);
        set => SetValue(SelectionBackdropBrushProperty, value);
    }

    /// <summary>The selection outline's thickness, in logical pixels.</summary>
    public double SelectionThickness
    {
        get => GetValue(SelectionThicknessProperty);
        set => SetValue(SelectionThicknessProperty, value);
    }

    /// <summary>The length of each dash of the selection outline, and of each gap, in logical pixels.</summary>
    public double SelectionDashLength
    {
        get => GetValue(SelectionDashLengthProperty);
        set => SetValue(SelectionDashLengthProperty, value);
    }

    /// <summary>
    /// How fast the dashes of the selection outline run around it, in logical pixels a second. They move a whole
    /// device pixel at a time, so the canvas repaints only that often.
    /// </summary>
    public double SelectionAntsSpeed
    {
        get => GetValue(SelectionAntsSpeedProperty);
        set => SetValue(SelectionAntsSpeedProperty, value);
    }

    /// <summary>
    /// The document's selection, which the canvas outlines, unless the tool is dragging out another (ADR 0055).
    /// </summary>
    public SessionSelection? Selection
    {
        get => GetValue(SelectionProperty);
        set => SetValue(SelectionProperty, value);
    }

    /// <summary>The active tool, which gets the pointer and keyboard input the canvas doesn't use itself.</summary>
    public ITool? Tool
    {
        get => GetValue(ToolProperty);
        set => SetValue(ToolProperty, value);
    }

    /// <summary>Where each painted frame is recorded for the Debug frame-rate readout, while it shows.</summary>
    public FrameTimings? FrameTimings
    {
        get => GetValue(FrameTimingsProperty);
        set => SetValue(FrameTimingsProperty, value);
    }

    /// <summary>The cell under the pointer, or null when the pointer isn't over the canvas.</summary>
    public CellPoint? HoveredCell
    {
        get;
        set => SetAndRaise(HoveredCellProperty, ref field, value);
    }

    /// <summary>How far the tool has turned what it's turning, in degrees clockwise, or null while it isn't.</summary>
    public double? TurnDegrees
    {
        get;
        set => SetAndRaise(TurnDegreesProperty, ref field, value);
    }

    /// <summary>
    /// Where the pointer is over the control, in cells from the canvas's top-left corner, or null when it's elsewhere: in
    /// a menu, over a window or part window, or outside the app. Paste centres on it (ADR 0067).
    /// </summary>
    public CanvasPoint? PointerCanvasPosition
    {
        get;
        set => SetAndRaise(PointerCanvasPositionProperty, ref field, value);
    }

    /// <summary>The spot of the canvas in the middle of the view, in cells, where a paste goes when nothing else fits.</summary>
    public CanvasPoint ViewCentre
    {
        get;
        set => SetAndRaise(ViewCentreProperty, ref field, value);
    }

    public double HorizontalOffset
    {
        get => _horizontalOffset;
        set => ScrollTo(value, VerticalOffset);
    }

    public double VerticalOffset
    {
        get => _verticalOffset;
        set => ScrollTo(HorizontalOffset, value);
    }

    public double HorizontalMaximum
    {
        get;
        private set => SetAndRaise(HorizontalMaximumProperty, ref field, value);
    }

    public double VerticalMaximum
    {
        get;
        private set => SetAndRaise(VerticalMaximumProperty, ref field, value);
    }

    public double HorizontalViewport
    {
        get;
        private set => SetAndRaise(HorizontalViewportProperty, ref field, value);
    }

    public double VerticalViewport
    {
        get;
        private set => SetAndRaise(VerticalViewportProperty, ref field, value);
    }

    /// <summary>Where the canvas currently sits; null until the control has a size and a document.</summary>
    internal CanvasViewport? Viewport => _viewport;

    /// <summary>True while the primary button is down in a tool.</summary>
    internal bool IsToolGestureActive => _isToolGestureActive;

    /// <summary>Where the brush outline's top-left is, or null when none shows.</summary>
    internal CellPoint? BrushTopLeft => _brushTopLeft;

    /// <summary>Which keys go to the tool, and as what. Tests swap in another platform's keys.</summary>
    internal ToolKeymap Keymap { get; set; } = ToolKeymap.CreateDefault(PlatformTraits.Current);

    // The whole control takes pointer input, including the pasteboard, before anything is drawn.
    public bool HitTest(Point point) => new Rect(Bounds.Size).Contains(point);

    public override void Render(DrawingContext context)
    {
        if (_viewport is null || Composite is null || GetAtlas() is not { } atlas)
            return;

        var caretThickness = Math.Max(1, (int)Math.Round(CaretThickness * _renderScaling));
        var overlay = Tool?.Overlay;
        var display = SelectionDisplay.For(Selection?.Mask, overlay?.SelectionPreview);
        _paintedMotion = MotionOf(display);
        var overlays = new CanvasOverlays(IsGridVisible, HoveredCell, overlay?.Caret, caretThickness,
            BrushOutlineOf(overlay), display, ToDeviceLength(SelectionThickness),
            ToDeviceLength(SelectionDashLength), _paintedMotion, overlay?.Path, overlay?.IsPathFaded ?? false,
            overlay?.ShowsPathClosing ?? false, overlay?.Markers, overlay?.Handles, overlay?.Knob,
            Look.ScaledBy(_renderScaling));
        var buildStarted = Stopwatch.GetTimestamp();
        var (drawnViewport, transform) = DrawnView(_viewport);
        var scene = _sceneBuilder.Build(Composite, atlas, drawnViewport, GetColors(), overlays, transform);
        var buildTicks = Stopwatch.GetTimestamp() - buildStarted;
        context.Custom(new CanvasDrawOperation(new Rect(Bounds.Size), scene, FrameTimings, buildTicks));

        // With motion reduced the dashes and hatching have no speed, so there's no frame to ask for.
        if (display is { IsMoving: true } && SelectionAntsSpeed > 0)
            RequestMotionFrame();
    }

    /// <summary>
    /// True while the selection's outline dashes or hatching are moving, which they do whenever something is selected.
    /// </summary>
    internal bool IsSelectionMoving => _isMotionFrameRequested;

    // What the canvas shows of the selection, or of what a selection tool's gesture would leave.
    private SelectionDisplay? CurrentSelectionDisplay =>
        SelectionDisplay.For(Selection?.Mask, Tool?.Overlay.SelectionPreview);

    // The hatching's, mode colours' and markers' look, in logical pixels, read from the theme's tokens once per theme.
    private SelectionLook Look
    {
        get
        {
            var theme = ActualThemeVariant;
            if (_look is { } look && Equals(_lookTheme, theme))
                return look;

            if (Application.Current is { } application)
                look = SelectionLook.FromResources(application, theme);
            else
                look = default;

            _look = look;
            _lookTheme = theme;
            return look;
        }
    }

    // How far the dashes and the hatching have moved now, in device pixels. The hatching over cells that aren't
    // selected moves only while the display says so, and carries on from where it stopped.
    private SelectionMotion MotionOf(SelectionDisplay? display)
    {
        var now = _antsClock.Elapsed;
        var hatchTime = _unselectedHatchClock.Elapsed(now, keepsRunning: display?.UnselectedHatchMoves ?? true);
        return SelectionMotion.At(now, hatchTime, display, Look.ScaledBy(_renderScaling),
            SelectionAntsSpeed * _renderScaling, ToDeviceLength(SelectionDashLength));
    }

    private void RequestMotionFrame()
    {
        if (_isMotionFrameRequested || _topLevel is null)
            return;

        _isMotionFrameRequested = true;
        _topLevel.RequestAnimationFrame(OnMotionFrame);
    }

    // Repaints only once the dashes have run a whole device pixel or the hatching has taken a step (ADR 0062); Render
    // then asks for the next frame. With nothing left that moves, they stop until there is something again.
    private void OnMotionFrame(TimeSpan frameTime)
    {
        _isMotionFrameRequested = false;
        if (_topLevel is null || CurrentSelectionDisplay is not { IsMoving: true } display)
            return;

        if (MotionOf(display) != _paintedMotion)
            InvalidateVisual();
        else
            RequestMotionFrame();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CompositeProperty)
            FollowComposite(change.GetNewValue<CompositeCache?>());

        if (change.Property == ToolProperty)
            FollowTool(change.GetOldValue<ITool?>(), change.GetNewValue<ITool?>());

        if (change.Property == SelectionProperty)
            FollowSelection(change.GetOldValue<SessionSelection?>(), change.GetNewValue<SessionSelection?>());

        if (change.Property == ZoomFactorProperty)
        {
            // A wheel zoom anchors on the pointer; any other zoom (a shortcut, say) on the centre. A glide to a paste
            // sets the view at the new zoom itself.
            if (!_isGlideSettingZoom)
                UpdateViewport(_zoomAnchor ?? ViewportCentre());

            _zoomAnchor = null;
        }
        else if (change.Property == CompositeProperty || change.Property == FontProperty ||
                 change.Property == AtlasesProperty || change.Property == BaseFontSizeProperty ||
                 change.Property == CanvasMarginProperty || change.Property == SafeAreaProperty ||
                 change.Property == CellWidthToHeightProperty)
        {
            UpdateViewport();
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateViewport();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
            _topLevel.ScalingChanged += OnScalingChanged;

        UpdateViewport();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_topLevel is not null)
            _topLevel.ScalingChanged -= OnScalingChanged;

        _topLevel = null;
        FollowComposite(null);
        FollowTool(Tool, null);
        FollowSelection(Selection, null);
        _sceneBuilder.ReleaseCachedPages();
        _cursors.Release();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        _pointerPosition = ToDevicePixels(e.GetPosition(this));

        if (_panStart is { } start && _viewport is not null)
        {
            StopGlide();
            var current = _pointerPosition.Value;
            var offset = new PixelPoint(
                _panStartOffset.X - (int)Math.Round(current.X - start.X),
                _panStartOffset.Y - (int)Math.Round(current.Y - start.Y));
            SetViewport(_viewport.ScrolledTo(offset));
        }
        else if (Tool is { } tool && ToToolInput(_pointerPosition.Value, e.KeyModifiers, PressureOf(e)) is { } input)
        {
            tool.PointerMoved(input);
        }

        UpdateHoveredCell();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _pointerPosition = null;
        UpdateHoveredCell();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        _altClickMenuGuard.OnPointerPressed(this, e.KeyModifiers);

        var point = e.GetCurrentPoint(this);
        if (_viewport is null)
            return;

        // The Hand tool pans with the primary button, as Space + drag does with any tool (ADR 0041).
        var primaryButtonPans = _isSpaceHeld || Tool?.PansWithPrimaryButton == true;
        var startsPan = point.Properties.IsMiddleButtonPressed ||
                        (primaryButtonPans && point.Properties.IsLeftButtonPressed);
        if (startsPan)
        {
            _panStart = ToDevicePixels(point.Position);
            _panStartOffset = _viewport.ScrollOffset;
            e.Pointer.Capture(this);
            UpdateCursor();
            e.Handled = true;
        }
        else if (point.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed)
        {
            // During a drag it would change what's being dragged.
            if (!_isToolGestureActive &&
                ToToolInput(ToDevicePixels(point.Position), e.KeyModifiers, PressureOf(e)) is { } secondaryInput)
            {
                Tool?.SecondaryPressed(secondaryInput);
            }

            e.Handled = true;
        }
        else if (point.Properties.IsLeftButtonPressed && Tool is { } tool &&
                 ToToolInput(ToDevicePixels(point.Position), e.KeyModifiers, PressureOf(e), e.ClickCount) is { } input)
        {
            _isToolGestureActive = true;
            e.Pointer.Capture(this);
            tool.PointerPressed(input);
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_panStart is not null)
        {
            EndPan(e.Pointer);
            e.Handled = true;
        }
        else if (_isToolGestureActive)
        {
            _isToolGestureActive = false;
            e.Pointer.Capture(null);
            if (Tool is { } tool &&
                ToToolInput(ToDevicePixels(e.GetPosition(this)), e.KeyModifiers, PressureOf(e)) is { } input)
            {
                tool.PointerReleased(input);
            }

            e.Handled = true;
            SettleView();
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _panStart = null;

        // Still active means the system took the pointer mid-gesture, so no release is coming.
        if (_isToolGestureActive)
        {
            _isToolGestureActive = false;
            if (Tool is { } tool && ToToolInput(_pointerPosition ?? default, KeyModifiers.None) is { } input)
                tool.PointerReleased(input);

            SettleView();
        }

        UpdateCursor();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (_viewport is null)
            return;

        var action = _wheelGesture.Track(e.Timestamp, e.KeyModifiers.HasFlag(PlatformCommandModifiers()),
            e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        switch (action)
        {
            case WheelAction.Zoom:
                ZoomByWheel(e);
                break;
            case WheelAction.Scroll:
                ScrollByWheel(e.Delta);
                break;
            case WheelAction.ScrollSideways:
                // Shift turns a vertical wheel into a horizontal one, as in most apps. macOS does
                // that itself, so a delta that's already sideways is left alone.
                ScrollByWheel(e.Delta.X == 0 ? new Vector(e.Delta.Y, 0) : e.Delta);
                break;
        }

        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        _altClickMenuGuard.OnKeyDown(this, e.Key, _isToolGestureActive);
        if (ModifierOf(e.Key) is { } pressed && Tool is { } shaped)
            shaped.ModifiersChanged(ToToolModifiers(e.KeyModifiers) | pressed);

        if (ArrowOf(e.Key) is { } arrowDown)
            HoldForArrow(arrowDown);

        // A text tool wants Space as a typed space, so it isn't handled here: on macOS a handled
        // key never reaches text input.
        if (e.Key == Key.Space && (Tool?.AllowsSpacePanning ?? true))
        {
            _isSpaceHeld = true;
            UpdateCursor();
            e.Handled = true;
        }
        else if (FindToolKey(e) is { } key && Tool is { } tool && tool.KeyPressed(key, ToToolModifiers(e.KeyModifiers)))
        {
            e.Handled = true;
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        _altClickMenuGuard.OnKeyUp(this, e.Key);
        if (ModifierOf(e.Key) is { } released && Tool is { } tool)
            tool.ModifiersChanged(ToToolModifiers(e.KeyModifiers) & ~released);
        if (ArrowOf(e.Key) is { } arrow)
        {
            Tool?.ArrowReleased(arrow);
            LetGoOfArrow(arrow);
        }

        if (e.Key != Key.Space || !_isSpaceHeld)
            return;

        _isSpaceHeld = false;
        UpdateCursor();
        e.Handled = true;
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (e.Text is { Length: > 0 } text && Tool is { } tool && tool.TextEntered(text))
            e.Handled = true;
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _altClickMenuGuard.OnLostFocus();
        _isSpaceHeld = false;
        LetGoOfAllArrows();
        UpdateCursor();
    }

    private static SKColor ToSkColor(IBrush? brush)
    {
        if (brush is not ISolidColorBrush solid)
            return SKColors.Transparent;

        var color = solid.Color;
        var alpha = (byte)Math.Round(color.A * Math.Clamp(solid.Opacity, 0, 1));
        return new SKColor(color.R, color.G, color.B, alpha);
    }

    private void ZoomByWheel(PointerWheelEventArgs e)
    {
        var steps = _wheelGesture.TakeZoomSteps(e.Delta.Y);
        if (steps != 0)
            ZoomAt(ToDevicePixels(e.GetPosition(this)), steps);
    }

    private void ScrollByWheel(Vector delta)
    {
        StopGlide();
        if (_viewport is null)
            return;

        var distance = WheelScrollDistance * _renderScaling;
        SetViewport(_viewport.ScrolledBy(-(int)Math.Round(delta.X * distance), -(int)Math.Round(delta.Y * distance)));
    }

    // Zooms in by positive steps and out by negative ones, unless the view is gliding to a paste.
    private void ZoomAt(Point anchor, int steps)
    {
        if (IsZoomLocked)
            return;

        var factor = ZoomFactor;
        for (var step = 0; step < Math.Abs(steps); step++)
            factor = steps > 0 ? ZoomLevels.StepIn(factor) : ZoomLevels.StepOut(factor);

        _zoomAnchor = anchor;
        SetCurrentValue(ZoomFactorProperty, factor);
        _zoomAnchor = null;
    }

    private void EndPan(IPointer pointer)
    {
        _panStart = null;
        pointer.Capture(null);
        UpdateCursor();
    }

    private void ScrollTo(double horizontal, double vertical)
    {
        if (_viewport is null || _isPublishingViewport)
            return;

        StopGlide();
        SetViewport(_viewport.ScrolledTo(new PixelPoint((int)Math.Round(horizontal), (int)Math.Round(vertical))));
    }

    /// <summary>
    /// Rebuilds the viewport after anything that changes the cell size, viewport size or canvas
    /// size. On a zoom, the canvas spot under <paramref name="zoomAnchor"/> stays put.
    /// </summary>
    private void UpdateViewport(Point? zoomAnchor = null)
    {
        _renderScaling = _topLevel?.RenderScaling ?? 1;
        if (Composite is null || GetAtlas() is not { } atlas)
        {
            SetViewport(null);
            return;
        }

        var cellSize = new PixelSize(atlas.Metrics.Width, atlas.Metrics.Height);
        var viewportSize = PixelSize.FromSize(Bounds.Size, _renderScaling);
        var margin = (int)Math.Round(CanvasMargin * _renderScaling);
        var insets = new CanvasInsets(ToDevicePixels(SafeArea.Left), ToDevicePixels(SafeArea.Top),
            ToDevicePixels(SafeArea.Right), ToDevicePixels(SafeArea.Bottom));

        StopGlide();
        var reach = CurrentReach();
        if (_viewport is null)
        {
            // A canvas too big for the view starts with its top-left corner in view, a margin in.
            var first = new CanvasViewport(Composite.Size, cellSize, viewportSize, margin, default, insets, reach);
            SetViewport(first.HeldAt(new PixelPoint(insets.Left + margin, insets.Top + margin)).Released());
            return;
        }

        var resized = _viewport.WithCanvasSize(Composite.Size).WithViewportSize(viewportSize).WithMargin(margin)
            .WithInsets(insets).WithReach(reach);
        SetViewport(cellSize == resized.CellSize ? resized : resized.Zoomed(cellSize, zoomAnchor ?? ViewportCentre()));
    }

    private void SetViewport(CanvasViewport? viewport)
    {
        _viewport = viewport;

        // A bound scrollbar clamps its old value as soon as its maximum shrinks, and writes the
        // clamped value back through the two-way binding before the new offset arrives. Those
        // writes are echoes of the old offset, so they're ignored here.
        _isPublishingViewport = true;
        try
        {
            HorizontalMaximum = viewport?.MaximumScrollOffset.X ?? 0;
            VerticalMaximum = viewport?.MaximumScrollOffset.Y ?? 0;
            HorizontalViewport = viewport?.UsableSize.Width ?? 0;
            VerticalViewport = viewport?.UsableSize.Height ?? 0;
            SetAndRaise(HorizontalOffsetProperty, ref _horizontalOffset, viewport?.ScrollOffset.X ?? 0);
            SetAndRaise(VerticalOffsetProperty, ref _verticalOffset, viewport?.ScrollOffset.Y ?? 0);
            ViewCentre = viewport?.CanvasPointAt(viewport.UsableCentre) ?? default;
        }
        finally
        {
            _isPublishingViewport = false;
        }

        UpdateHoveredCell();
        InvalidateVisual();
    }

    // The hovered cell and the brush outline both follow the pointer. A brush outline follows it outside the canvas
    // too, because a big tip still paints the cells it overlaps.
    private void UpdateHoveredCell()
    {
        PointerCanvasPosition = _pointerPosition is { } pointer ? _viewport?.CanvasPointAt(pointer) : null;

        var pointerCell = _pointerPosition is { } pointed ? ToToolInput(pointed, KeyModifiers.None)?.Cell : null;
        if (pointerCell != _pointerCell)
        {
            _pointerCell = pointerCell;
            UpdateCursor();
        }

        var hovered = _pointerPosition is { } position ? _viewport?.CellAt(position) : null;
        var brushTopLeft = FindBrushTopLeft();
        if (hovered == HoveredCell && brushTopLeft == _brushTopLeft)
            return;

        HoveredCell = hovered;
        _brushTopLeft = brushTopLeft;
        InvalidateVisual();
    }

    private CellPoint? FindBrushTopLeft()
    {
        if (Tool?.Overlay.Footprint is not { } footprint || _pointerPosition is not { } position)
            return null;

        return ToToolInput(position, KeyModifiers.None) is { } input ? footprint.TopLeftAt(input) : null;
    }

    private BrushOutline? BrushOutlineOf(ToolOverlay? overlay)
    {
        if (overlay?.Footprint is not { } footprint || _brushTopLeft is not { } topLeft)
            return null;

        return new BrushOutline(footprint, topLeft);
    }

    // Panning moves the view, so it has the shape that moving anything else has (ADR 0067). A tool's cursor shows past
    // the canvas's edges too, where a moved selection or a table can be (ADR 0071).
    private void UpdateCursor()
    {
        var pans = _panStart is not null || _isSpaceHeld || Tool?.PansWithPrimaryButton == true;
        var cursor = ToolCursor.Normal;
        if (pans)
            cursor = ToolCursor.Move;
        else if (_pointerCell is { } cell && Tool is { } tool)
            cursor = tool.CursorAt(cell);

        Cursor = _cursors.For(cursor);
    }

    private GlyphAtlas? GetAtlas()
    {
        if (Font is null || Atlases is null)
            return null;

        return Atlases.GetAtlas(Font, PixelSizeAt(ZoomFactor), GlyphRenderOptions.Default);
    }

    private CanvasColors GetColors() => new(
        ToSkColor(PasteboardBrush),
        ToSkColor(PaperBrush),
        ToSkColor(InkBrush),
        ToSkColor(GridLineBrush),
        ToSkColor(HoverBrush),
        ToSkColor(FallbackGlyphBrush),
        ToSkColor(PlaceholderGlyphBrush),
        ToSkColor(CaretBrush),
        ToSkColor(SelectionBrush),
        ToSkColor(SelectionBackdropBrush));

    // A length in logical pixels as whole device pixels, at least one.
    private int ToDeviceLength(double length) => Math.Max(1, (int)Math.Round(length * _renderScaling));

    private void FollowSelection(SessionSelection? oldSelection, SessionSelection? newSelection)
    {
        if (oldSelection is not null)
            oldSelection.Changed -= OnSelectionChanged;

        if (newSelection is not null)
            newSelection.Changed += OnSelectionChanged;

        UpdateReach();
        InvalidateVisual();
    }

    // The Move tool's cursor follows the selection, which a move or a paste takes away from under the pointer, and so
    // does how far the view can scroll.
    private void OnSelectionChanged(object? sender, SessionSelectionChangedEventArgs e)
    {
        if (IsArrowRunUnderWay)
            _hasArrowRunChangedSelection = true;

        UpdateReach();
        UpdateCursor();
        InvalidateVisual();
    }

    private void FollowTool(ITool? oldTool, ITool? newTool)
    {
        if (oldTool is not null)
            oldTool.OverlayChanged -= OnToolOverlayChanged;

        if (newTool is not null)
            newTool.OverlayChanged += OnToolOverlayChanged;

        UpdateCursor();
        UpdateHoveredCell();
        TurnDegrees = newTool?.Overlay.TurnDegrees;
        InvalidateVisual();
    }

    private void OnToolOverlayChanged(object? sender, EventArgs e)
    {
        TurnDegrees = Tool?.Overlay.TurnDegrees;
        ScrollCaretIntoView();
        UpdateHoveredCell();

        // What the pointer is on can change within a cell, or with a modifier key, as on a table's lines and cells.
        UpdateCursor();
        InvalidateVisual();
    }

    // Typing or arrow keys can move the caret off screen; scroll just far enough to show it.
    private void ScrollCaretIntoView()
    {
        if (_viewport is null || Tool?.Overlay.Caret is not { } caret || !_viewport.CanvasSize.Contains(caret))
            return;

        var cell = _viewport.GetCellBounds(caret);
        var insets = _viewport.Insets;
        var size = _viewport.UsableSize;
        var deltaX = DistanceToShow(cell.X, cell.Right, insets.Left, insets.Left + size.Width);
        var deltaY = DistanceToShow(cell.Y, cell.Bottom, insets.Top, insets.Top + size.Height);
        if (deltaX != 0 || deltaY != 0)
            SetViewport(_viewport.ScrolledBy(deltaX, deltaY));
    }

    // How far to scroll so the span from start to end is in the usable area, preferring its start.
    private static int DistanceToShow(int start, int end, int usableStart, int usableEnd)
    {
        if (start < usableStart)
            return start - usableStart;

        if (end > usableEnd)
            return Math.Min(end - usableEnd, start - usableStart);

        return 0;
    }

    private float PressureOf(PointerEventArgs e) =>
        PointerPressure.Of(e.Pointer.Type, e.GetCurrentPoint(this).Properties.Pressure, IsMouseActingAsPen);

    // Without a pressure, the pointer presses fully, as a mouse does.
    private ToolPointerInput? ToToolInput(Point devicePoint, KeyModifiers modifiers, float pressure = 1,
        int clickCount = 1)
    {
        if (_viewport is null)
            return null;

        var origin = _viewport.CanvasOrigin;
        var column = (devicePoint.X - origin.X) / _viewport.CellSize.Width;
        var row = (devicePoint.Y - origin.Y) / _viewport.CellSize.Height;
        var cell = new CellPoint((int)Math.Floor(column), (int)Math.Floor(row));
        return new ToolPointerInput(cell, column - cell.X, row - cell.Y, ToToolModifiers(modifiers), pressure,
            clickCount, MarkerReach(), _viewport.CellSize.Width / _renderScaling);
    }

    // A tool's marker keeps its size on screen, so how many cells it reaches across and down depends on the zoom.
    private ToolMarkerReach MarkerReach() =>
        _viewport is null ? default : Look.ScaledBy(_renderScaling).ReachIn(_viewport);

    // The modifier a key is, for the ones tools follow during a gesture, or null for any other key. A key's own
    // event may or may not count it among the modifiers held, depending on the platform, so it's added or taken away.
    private static ToolModifiers? ModifierOf(Key key) => key switch
    {
        Key.LeftShift or Key.RightShift => ToolModifiers.Shift,
        Key.LeftAlt or Key.RightAlt => ToolModifiers.Alt,
        _ when IsCommandKey(key) => ToolModifiers.Command,
        _ => null
    };

    // An arrow key as tools know it, whatever modifiers are held, or null for any other key.
    private static ToolKey? ArrowOf(Key key) => key switch
    {
        Key.Left => ToolKey.Left,
        Key.Right => ToolKey.Right,
        Key.Up => ToolKey.Up,
        Key.Down => ToolKey.Down,
        _ => null
    };

    // Ctrl, or Cmd on macOS: the key the platform's shortcuts use.
    private static bool IsCommandKey(Key key)
    {
        if (PlatformCommandModifiers().HasFlag(KeyModifiers.Meta))
            return key is Key.LWin or Key.RWin;

        return key is Key.LeftCtrl or Key.RightCtrl;
    }

    // A modifier tools don't know (Ctrl on a Mac, the Windows key) makes it a different shortcut.
    private ToolKey? FindToolKey(KeyEventArgs e)
    {
        var known = PlatformCommandModifiers() | KeyModifiers.Shift | KeyModifiers.Alt;
        if ((e.KeyModifiers & ~known) != 0)
            return null;

        return Keymap.Find(e.Key, ToToolModifiers(e.KeyModifiers));
    }

    private static ToolModifiers ToToolModifiers(KeyModifiers modifiers)
    {
        var toolModifiers = ToolModifiers.None;
        if ((modifiers & PlatformCommandModifiers()) != 0)
            toolModifiers |= ToolModifiers.Command;

        if (modifiers.HasFlag(KeyModifiers.Shift))
            toolModifiers |= ToolModifiers.Shift;

        if (modifiers.HasFlag(KeyModifiers.Alt))
            toolModifiers |= ToolModifiers.Alt;

        return toolModifiers;
    }

    private void FollowComposite(CompositeCache? composite)
    {
        if (_subscribedComposite is not null)
            _subscribedComposite.Changed -= OnCompositeChanged;

        _subscribedComposite = composite;
        if (composite is not null)
            composite.Changed += OnCompositeChanged;
    }

    private void OnCompositeChanged(object? sender, EventArgs e)
    {
        if (_viewport is not null && Composite is not null && _viewport.CanvasSize != Composite.Size)
            UpdateViewport();

        InvalidateVisual();
    }

    private void OnScalingChanged(object? sender, EventArgs e) => UpdateViewport();

    private Point ViewportCentre() => _viewport?.UsableCentre ?? default;

    private Point ToDevicePixels(Point logical) => logical * _renderScaling;

    private int ToDevicePixels(double logical) => (int)Math.Round(logical * _renderScaling);

    // Ctrl on Windows and Linux, Cmd on macOS.
    private static KeyModifiers PlatformCommandModifiers() =>
        Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ??
        PlatformTraits.Current.CommandModifiers;
}
