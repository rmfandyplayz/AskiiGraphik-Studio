// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Eraser;
using AskiiArt.Core.Tools.Lines;
using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tools.Shapes;

/// <summary>What fills a rectangle, an ellipse or a table's cells inside the lines (ADR 0080, ADR 0089).</summary>
public enum ShapeFill
{
    /// <summary>Nothing: only the outline is drawn.</summary>
    None,

    /// <summary>The Character Brush's character, in the current colours.</summary>
    Character,

    /// <summary>The background colour, which leaves the cells' glyphs as they are.</summary>
    Background
}

/// <summary>
/// The rectangle's and ellipse's own options (ADR 0080, ADR 0082): Fill, which the two share, and the rectangle's
/// Style, with the box-drawing styles, and Rounded corners. The ellipse has the shared Style
/// (<see cref="LineStyleOptions"/>), and both have the Character Brush's character. The table shares Fill and Rounded
/// corners, with a Style of its own (<see cref="Tables.TableOptions"/>), so what a style group's shape draws and warns
/// about is worked out here for all three.
/// </summary>
public static class ShapeOptions
{
    private const string NoFill = "none";
    private const string CharacterFill = "character";
    private const string BackgroundFill = "background";

    /// <summary>What fills the shape, nothing by default.</summary>
    public static ChoiceToolOption Fill { get; } = new("fill", "ToolOptionShapeFill",
        [
            new(NoFill, "ToolOptionShapeFillNone"),
            new(CharacterFill, "ToolOptionShapeFillCharacter"),
            new(BackgroundFill, "ToolOptionShapeFillBackground")
        ],
        NoFill);

    /// <summary>The group holding just the fill, shared by the rectangle, the ellipse and the table.</summary>
    public static ToolOptionGroup FillGroup { get; } = new("askiiart.shapes.fill", [Fill]);

    /// <summary>The rectangle's own style: every style, the box-drawing ones included, Standard by default.</summary>
    public static ChoiceToolOption RectangleStyle { get; } = LineStyleOptions.CreateStyle(
    [
        LineStyle.Standard, LineStyle.StandardByStep, LineStyle.Precise, LineStyle.Box, LineStyle.HeavyBox,
        LineStyle.DoubleBox, LineStyle.SingleCharacter
    ]);

    /// <summary>The group holding the rectangle's style.</summary>
    public static ToolOptionGroup RectangleStyleGroup { get; } =
        new("askiiart.shapes.rectangle.style", [RectangleStyle]);

    /// <summary>Whether a rectangle's or a table's corners are rounded, off by default.</summary>
    public static ToggleToolOption RoundedCorners { get; } = new("roundedCorners", "ToolOptionRoundedCorners", false);

    /// <summary>The group holding Rounded corners, shared by the rectangle and the table.</summary>
    public static ToolOptionGroup RectangleGroup { get; } = new("askiiart.shapes.rectangle", [RoundedCorners]);

    /// <summary>The group holding the style <paramref name="shape"/> is drawn in.</summary>
    public static ToolOptionGroup StyleGroupOf(BoxShape shape) =>
        shape == BoxShape.Rectangle ? RectangleStyleGroup : LineStyleOptions.Group;

    /// <summary>The fill <paramref name="values"/> hold.</summary>
    public static ShapeFill ReadFill(ToolOptionValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.Get(Fill) switch
        {
            CharacterFill => ShapeFill.Character,
            BackgroundFill => ShapeFill.Background,
            _ => ShapeFill.None
        };
    }

    /// <summary>
    /// What fills the shape in <paramref name="document"/>: the fill <paramref name="settings"/> hold, or nothing when
    /// it's the background and the document has no colours.
    /// </summary>
    internal static ShapeFill FillIn(Document document, ToolSettings settings)
    {
        var fill = ReadFill(settings.For(FillGroup));
        return fill == ShapeFill.Background && document.ColorMode == ColorMode.Monochrome ? ShapeFill.None : fill;
    }

    /// <summary>
    /// Makes sure a character chosen in the Characters window is drawn by the shape whose style
    /// <paramref name="styleGroup"/> holds: when neither its style nor the fill uses the Character Brush's character,
    /// its style becomes Single character.
    /// </summary>
    public static void ChooseCharacter(ToolOptionGroup styleGroup, ToolSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!UsesTheCharacter(styleGroup, settings))
            LineStyleOptions.ChooseSingleCharacter(settings.For(styleGroup));
    }

    /// <summary>
    /// The warning the Tool Options toolbar shows in <paramref name="document"/> for the shape whose style
    /// <paramref name="styleGroup"/> holds: the Character Brush's while the shape uses its character and the document
    /// can't hold it, otherwise the box-drawing styles' while they're drawn in Standard, otherwise the BG Eraser's
    /// while the fill is the background and the document has no colours, otherwise null.
    /// </summary>
    public static string? WarningFor(ToolOptionGroup styleGroup, ToolSettings settings, Document document)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(document);
        if (UsesTheCharacter(styleGroup, settings) &&
            CharacterBrushOptions.WarningFor(settings, document) is { } warning)
        {
            return warning;
        }

        var style = LineStyleOptions.ReadStyle(settings.For(styleGroup));
        if (LineStyleOptions.BoxStyleWarningFor(style, document) is { } boxWarning)
            return boxWarning;

        if (ReadFill(settings.For(FillGroup)) == ShapeFill.Background && document.ColorMode == ColorMode.Monochrome)
            return EraserTool.NoBackgroundsWarningKey;

        return null;
    }

    /// <summary>
    /// Whether the lines or the fill draw the Character Brush's character, for the shape whose style
    /// <paramref name="styleGroup"/> holds.
    /// </summary>
    internal static bool UsesTheCharacter(ToolOptionGroup styleGroup, ToolSettings settings) =>
        LineStyleOptions.ReadStyle(settings.For(styleGroup)) == LineStyle.SingleCharacter
        || ReadFill(settings.For(FillGroup)) == ShapeFill.Character;
}
