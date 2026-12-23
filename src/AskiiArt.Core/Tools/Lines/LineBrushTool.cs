// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.Picking;

namespace AskiiArt.Core.Tools.Lines;

/// <summary>The Line Brush's own option (ADR 0091). Its Style and Include joins are the Line tool's.</summary>
public static class LineBrushOptions
{
    /// <summary>
    /// Whether a cell where the line turns from one side of it to the next is left out, so that the line steps
    /// diagonally. On by default.
    /// </summary>
    public static ToggleToolOption PixelPerfect { get; } = new("pixelPerfect", "ToolOptionPixelPerfect", true);

    /// <summary>The group holding just that.</summary>
    public static ToolOptionGroup Group { get; } = new("askiiart.brush.line", [PixelPerfect]);
}

/// <summary>
/// The Line Brush (ADR 0091), the Brush group's fifth tool: it draws freehand lines in the line characters, as if the
/// Line tool's lines were drawn by hand, in the <see cref="LineStyle"/> it shares with that tool and the current
/// colours, as typing gives them. It has no tip, so no size, intensity or softness. The stroke shows as it's drawn, is
/// one undo step, and Esc takes it back. It clips to the selection, and doesn't draw on a locked or hidden layer, or in
/// Single character while the document can't hold the character. Alt+click (Option+click) picks both colours up from
/// what the canvas shows instead, and the character too in Single character.
/// </summary>
public sealed class LineBrushTool : ITool
{
    /// <summary>The tool's id.</summary>
    public const string Id = "askiiart.brush.line";

    private readonly EditingSession _session;
    private readonly PaintColors _colors;
    private readonly ToolSettings _settings;
    private readonly Func<double> _cellWidthToHeight;
    private readonly ToolContext _context;
    private readonly CellPicker _picker;
    private LineBrushStroke? _stroke;

    /// <summary>Creates the brush for <paramref name="context"/>'s session.</summary>
    public LineBrushTool(ToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _session = context.Session;
        _colors = context.Colors;
        _settings = context.Settings;
        _cellWidthToHeight = context.CellWidthToHeight;
        _picker = new CellPicker(_session, _colors, _settings.For(CharacterBrushOptions.Group));
    }

    /// <summary>Never raised: the line shows in the document itself.</summary>
    public event EventHandler? OverlayChanged
    {
        add { }
        remove { }
    }

    /// <summary>The brush's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor ToolDescriptor { get; } = new(Id, "ToolLineBrush", "tool.brush.line", "paint");

    /// <summary>Registers the brush, as DI does.</summary>
    public static ToolDefinition Definition { get; } = new(ToolDescriptor, context => new LineBrushTool(context))
    {
        OptionGroups =
        [
            LineStyleOptions.Group, LineBrushOptions.Group, LineStyleOptions.JoinsGroup, CharacterBrushOptions.Group
        ],
        WarningFor = LineStyleOptions.WarningFor,
        CharacterChosen = LineStyleOptions.ChooseSingleCharacter
    };

    /// <inheritdoc/>
    public ToolDescriptor Descriptor => ToolDescriptor;

    /// <summary>True: Space + drag pans.</summary>
    public bool AllowsSpacePanning => true;

    /// <summary>False: dragging draws.</summary>
    public bool PansWithPrimaryButton => false;

    /// <summary>False: the brush takes no text.</summary>
    public bool IsTakingText => false;

    /// <summary>Nothing: the line shows in the document itself.</summary>
    public ToolOverlay Overlay => ToolOverlay.None;

    /// <summary>
    /// With Alt, picks what the cell shows. Otherwise starts a line in the pressed cell, unless the active layer is
    /// locked or hidden, or the style is Single character and the document can't hold the character. The options and
    /// colours are kept for the whole stroke. It may start outside the canvas.
    /// </summary>
    public void PointerPressed(ToolPointerInput input)
    {
        var style = LineStyleOptions.ReadStyle(_settings.For(LineStyleOptions.Group));
        if (input.Modifiers.HasFlag(ToolModifiers.Alt))
        {
            _picker.Start(input.Cell, style == LineStyle.SingleCharacter ? PickedParts.All : PickedParts.Colors);
            return;
        }

        if (_session.CanEditActiveLayer && StartLine(style) is { } line)
        {
            var document = _session.Document;
            _stroke = new LineBrushStroke(_session, line,
                LineStyleOptions.ReadJoins(_settings.For(LineStyleOptions.JoinsGroup), style),
                _colors.ForegroundIn(document.ColorMode), _colors.BackgroundIn(document.ColorMode));
            PointerMoved(input);
        }
    }

    /// <summary>
    /// Draws on to the pointer's cell, in a straight line because a fast drag reports cells far apart. While picking,
    /// picks from each cell the pointer reaches.
    /// </summary>
    public void PointerMoved(ToolPointerInput input)
    {
        _picker.MoveTo(input.Cell);
        if (_stroke?.MoveTo(input) == false)
            _stroke = null;
    }

    /// <inheritdoc/>
    public void PointerReleased(ToolPointerInput input)
    {
        PointerMoved(input);
        EndGesture();
    }

    /// <summary>
    /// Esc during a stroke takes it back as if it never happened, and Esc while picking gives back what was chosen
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

    /// <summary>The brush takes no text, and it has no size for [ and ] to change.</summary>
    public bool TextEntered(string text) => false;

    /// <summary>Keeps what the stroke has drawn or what was picked so far.</summary>
    public void Deactivate() => EndGesture();

    // Null when the document can't hold the character the line would be made of.
    private FreehandLine? StartLine(LineStyle style)
    {
        var characterSet = _session.Document.CharacterSet;
        var character = _settings.For(CharacterBrushOptions.Group).Get(CharacterBrushOptions.Character);
        if (style == LineStyle.SingleCharacter)
        {
            if (!characterSet.Allows(character))
                return null;

            _settings.RecentGlyphs.Use(character);
        }

        var cellWidthToHeight = _cellWidthToHeight();
        var picker = new LineGlyphPicker(cellWidthToHeight, _context.Densities(), characterSet);
        var isPixelPerfect = _settings.For(LineBrushOptions.Group).Get(LineBrushOptions.PixelPerfect);
        return new FreehandLine(picker, style, character, isPixelPerfect, cellWidthToHeight);
    }

    private void EndGesture()
    {
        _stroke = null;
        _picker.End();
    }
}
