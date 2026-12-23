// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Lines;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.Shapes;

namespace AskiiArt.Core.Tools.Tables;

/// <summary>
/// The Table tool's options (ADR 0089): its lines' style, how many columns and rows the next table starts with, and the
/// same two for the table being edited. It shares Include joins with the Line and the Rectangle, Rounded corners with
/// the Rectangle and Fill with the Rectangle and the Ellipse. The tool shows only those that count at the moment
/// (<see cref="ITool.ShownOptions"/>).
/// </summary>
public static class TableOptions
{
    private const string ColumnsNameKey = "ToolOptionTableColumns";
    private const string RowsNameKey = "ToolOptionTableRows";
    private const int DefaultCells = 3;

    private static readonly ToolOptionChoice _sameAsBorder = new("sameAsBorder", "ToolOptionTableDividersSame");

    /// <summary>
    /// The style of the border, and of the dividers unless they have another. Standard by step and Precise aren't
    /// offered, since straight lines look the same in them as in Standard.
    /// </summary>
    public static ChoiceToolOption Style { get; } = LineStyleOptions.CreateStyle(
        [LineStyle.Standard, LineStyle.Box, LineStyle.HeavyBox, LineStyle.DoubleBox, LineStyle.SingleCharacter]);

    /// <summary>The dividers' style inside a Box border.</summary>
    public static ChoiceToolOption BoxDividers { get; } =
        CreateDividers("boxDividers", LineStyle.HeavyBox, LineStyle.DoubleBox);

    /// <summary>
    /// The dividers' style inside a Heavy box border. Double isn't offered, since Unicode has no characters that join
    /// heavy lines with double ones.
    /// </summary>
    public static ChoiceToolOption HeavyBoxDividers { get; } = CreateDividers("heavyBoxDividers", LineStyle.Box);

    /// <summary>The dividers' style inside a Double box border, where Heavy isn't offered for the same reason.</summary>
    public static ChoiceToolOption DoubleBoxDividers { get; } = CreateDividers("doubleBoxDividers", LineStyle.Box);

    /// <summary>How many columns a new table has.</summary>
    public static NumberToolOption Columns { get; } = CreateCount("columns", ColumnsNameKey);

    /// <summary>How many rows a new table has.</summary>
    public static NumberToolOption Rows { get; } = CreateCount("rows", RowsNameKey);

    /// <summary>The tool's own options.</summary>
    public static ToolOptionGroup Group { get; } = new("askiiart.shapes.table",
        [Style, BoxDividers, HeavyBoxDividers, DoubleBoxDividers, Columns, Rows]);

    /// <summary>How many columns the table being edited has.</summary>
    public static NumberToolOption EditedColumns { get; } = CreateCount("columns", ColumnsNameKey);

    /// <summary>How many rows the table being edited has.</summary>
    public static NumberToolOption EditedRows { get; } = CreateCount("rows", RowsNameKey);

    /// <summary>
    /// The options of the table being edited. The tool fills their values in from the table, so unlike other groups'
    /// they're never saved.
    /// </summary>
    public static ToolOptionGroup EditedGroup { get; } = new("askiiart.shapes.table.edited", [EditedColumns, EditedRows]);

    /// <summary>Every group whose values a table's look comes from, in the order their options are shown.</summary>
    public static IReadOnlyList<ToolOptionGroup> AllGroups { get; } =
    [
        Group, LineStyleOptions.JoinsGroup, ShapeOptions.FillGroup, ShapeOptions.RectangleGroup,
        CharacterBrushOptions.Group
    ];

    /// <summary>
    /// The warning the Tool Options toolbar shows for <paramref name="document"/>, as it does for the Rectangle.
    /// </summary>
    public static string? WarningFor(ToolSettings settings, Document document) =>
        ShapeOptions.WarningFor(Group, settings, document);

    /// <summary>
    /// How <paramref name="settings"/> and <paramref name="colors"/> say a table looks in <paramref name="document"/>.
    /// </summary>
    internal static TableLook LookIn(Document document, ToolSettings settings, PaintColors colors)
    {
        var values = settings.For(Group);
        var style = LineStyleOptions.ReadStyle(values);
        var border = LineStyleOptions.DrawnIn(document.CharacterSet, style);
        return new TableLook(
            border,
            DividersIn(values, border),
            LineStyleOptions.ReadJoins(settings.For(LineStyleOptions.JoinsGroup), border),
            ShapeOptions.FillIn(document, settings),
            settings.For(ShapeOptions.RectangleGroup).Get(ShapeOptions.RoundedCorners),
            settings.For(CharacterBrushOptions.Group).Get(CharacterBrushOptions.Character),
            colors.ForegroundIn(document.ColorMode),
            colors.BackgroundIn(document.ColorMode));
    }

    /// <summary>
    /// The options that count in <paramref name="document"/>, in the order they're shown. The columns and rows are
    /// those of <paramref name="edited"/>, the table being edited, or the next table's while it's null.
    /// </summary>
    internal static IEnumerable<ShownToolOption> ShownIn(Document document, ToolSettings settings,
        ToolOptionValues? edited)
    {
        var values = settings.For(Group);
        var border = LineStyleOptions.DrawnIn(document.CharacterSet, LineStyleOptions.ReadStyle(values));
        yield return new ShownToolOption(values, Style);
        if (DividersFor(border) is { } dividers)
            yield return new ShownToolOption(values, dividers);

        if (edited is not null)
        {
            yield return new ShownToolOption(edited, EditedColumns);
            yield return new ShownToolOption(edited, EditedRows);
        }
        else
        {
            yield return new ShownToolOption(values, Columns);
            yield return new ShownToolOption(values, Rows);
        }

        if (border != LineStyle.SingleCharacter)
            yield return new ShownToolOption(settings.For(LineStyleOptions.JoinsGroup), LineStyleOptions.IncludeJoins);

        yield return new ShownToolOption(settings.For(ShapeOptions.FillGroup), ShapeOptions.Fill);

        // Heavy and double lines have no rounded corners.
        if (border is not (LineStyle.HeavyBox or LineStyle.DoubleBox))
            yield return new ShownToolOption(settings.For(ShapeOptions.RectangleGroup), ShapeOptions.RoundedCorners);

        if (ShapeOptions.UsesTheCharacter(Group, settings))
            yield return new ShownToolOption(settings.For(CharacterBrushOptions.Group), CharacterBrushOptions.Character);
    }

    private static NumberToolOption CreateCount(string id, string nameKey) =>
        new(id, nameKey, 1, TableLines.MostCells, DefaultCells) { Look = ToolOptionNumberLook.Box };

    private static ChoiceToolOption CreateDividers(string id, params LineStyle[] otherStyles) =>
        new(id, "ToolOptionTableDividers", [_sameAsBorder, .. otherStyles.Select(LineStyleOptions.ChoiceOf)],
            _sameAsBorder.Value)
        {
            Look = ToolOptionChoiceLook.DropDown
        };

    // The option that says the dividers' style inside a border drawn in this style, or null when they always match it.
    private static ChoiceToolOption? DividersFor(LineStyle border) => border switch
    {
        LineStyle.Box => BoxDividers,
        LineStyle.HeavyBox => HeavyBoxDividers,
        LineStyle.DoubleBox => DoubleBoxDividers,
        _ => null
    };

    private static LineStyle DividersIn(ToolOptionValues values, LineStyle border)
    {
        if (DividersFor(border) is not { } option)
            return border;

        var chosen = values.Get(option);
        return chosen == _sameAsBorder.Value ? border : LineStyleOptions.StyleWith(chosen);
    }
}
