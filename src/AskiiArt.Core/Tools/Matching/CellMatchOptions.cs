// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tools.Matching;

/// <summary>
/// The options that say which cells match a clicked one (ADR 0063), for the Magic Wand, which selects them, and Fill,
/// which fills them (ADR 0088): only the matching cells joined to the clicked one or every matching cell, the active
/// layer or every visible layer together, what's compared, and how far a cell may differ and still match. Each tool
/// has them in a group of its own, so it keeps its own values.
/// </summary>
public static class CellMatchOptions
{
    /// <summary>How far a drag goes sideways, in logical pixels, to change the tolerance by 1 percent.</summary>
    public const double PixelsPerToleranceStep = 2;

    private const string Contiguous = "contiguous";
    private const string Global = "global";
    private const string ActiveLayer = "active-layer";
    private const string VisibleLayers = "visible-layers";
    private const string SameCell = "cell";
    private const string Glyph = "glyph";
    private const string Lightness = "lightness";
    private const string TextColor = "text-color";
    private const string BackgroundColor = "background-color";

    /// <summary>Only the matching cells joined to the clicked one, or every matching cell.</summary>
    public static ChoiceToolOption Area { get; } = new("area", "ToolOptionMatchArea",
        [
            new(Contiguous, "ToolOptionMatchContiguous"),
            new(Global, "ToolOptionMatchGlobal")
        ],
        Contiguous);

    /// <summary>The active layer, or every visible layer as the canvas shows them together.</summary>
    public static ChoiceToolOption Sample { get; } = new("sample", "ToolOptionMatchSample",
        [
            new(ActiveLayer, "ToolOptionMatchActiveLayer"),
            new(VisibleLayers, "ToolOptionMatchVisibleLayers")
        ],
        ActiveLayer);

    /// <summary>How far a cell may differ and still match, in percent. Same Cell and Same Glyph ignore it.</summary>
    public static NumberToolOption Tolerance { get; } = new("tolerance", "ToolOptionMatchTolerance", 0, 100, 10)
    {
        Unit = ToolOptionUnit.Percent
    };

    /// <summary>The option for what cells are compared by, starting at <paramref name="defaultMatch"/>.</summary>
    public static ChoiceToolOption CreateMatch(CellMatch defaultMatch) => new("match", "ToolOptionMatch",
        [
            new(SameCell, "ToolOptionMatchSameCell"),
            new(Glyph, "ToolOptionMatchGlyph"),
            new(Lightness, "ToolOptionMatchLightness"),
            new(TextColor, "ToolOptionMatchTextColor"),
            new(BackgroundColor, "ToolOptionMatchBackgroundColor")
        ],
        ValueOf(defaultMatch));

    /// <summary>
    /// The settings <paramref name="values"/> hold, in a group with these options and <paramref name="match"/>, made by
    /// <see cref="CreateMatch"/>.
    /// </summary>
    public static CellMatchSettings Read(ToolOptionValues values, ChoiceToolOption match)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new CellMatchSettings(values.Get(Area) != Global, values.Get(Sample) == VisibleLayers,
            MatchOf(values.Get(match)), values.Get(Tolerance));
    }

    private static string ValueOf(CellMatch match) => match switch
    {
        CellMatch.SameCell => SameCell,
        CellMatch.Glyph => Glyph,
        CellMatch.Lightness => Lightness,
        CellMatch.TextColor => TextColor,
        CellMatch.BackgroundColor => BackgroundColor,
        _ => throw new ArgumentOutOfRangeException(nameof(match), match, null)
    };

    private static CellMatch MatchOf(string value) => value switch
    {
        SameCell => CellMatch.SameCell,
        Lightness => CellMatch.Lightness,
        TextColor => CellMatch.TextColor,
        BackgroundColor => CellMatch.BackgroundColor,
        _ => CellMatch.Glyph
    };
}
