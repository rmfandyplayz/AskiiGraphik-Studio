// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Matching;
using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tools.Filling;

/// <summary>
/// Fill's options (ADR 0088): what it puts in its cells, and which cells match the one clicked
/// (<see cref="CellMatchOptions"/>), with values of its own. The character it puts is the Character Brush's. The tool
/// shows only those that count at the moment (<see cref="ITool.ShownOptions"/>).
/// </summary>
public static class FillOptions
{
    /// <summary>The App's resource key for the warning shown while there's nothing to fill with.</summary>
    public const string NothingToFillWithWarningKey = "ToolWarningFillNothing";

    /// <summary>
    /// The App's resource key for that warning in a monochrome document, where only a character is left to fill with.
    /// </summary>
    public const string NeedsCharacterWarningKey = "ToolWarningFillNeedsCharacter";

    /// <summary>Whether it puts the Character Brush's character in the cells.</summary>
    public static ToggleToolOption Character { get; } = new("character", "ToolOptionFillCharacter", true);

    /// <summary>Whether it gives the text the FG colour, its own characters and the art's.</summary>
    public static ToggleToolOption Foreground { get; } = new("foreground", "ToolOptionFillForeground", true);

    /// <summary>Whether it gives the cells the BG colour.</summary>
    public static ToggleToolOption Background { get; } = new("background", "ToolOptionFillBackground", false);

    /// <summary>What cells are compared by, their characters and colours by default.</summary>
    public static ChoiceToolOption Match { get; } = CellMatchOptions.CreateMatch(CellMatch.SameCell);

    /// <summary>Fill's own options.</summary>
    public static ToolOptionGroup Group { get; } = new("askiiart.fill",
        [
            Character, Foreground, Background, CellMatchOptions.Area, CellMatchOptions.Sample, Match,
            CellMatchOptions.Tolerance
        ]);

    /// <summary>
    /// What <paramref name="values"/> say to fill with, in a document in <paramref name="colorMode"/>. Colours count
    /// only in a document that has them.
    /// </summary>
    public static FillParts PartsIn(ToolOptionValues values, ColorMode colorMode)
    {
        ArgumentNullException.ThrowIfNull(values);

        var hasColors = colorMode != ColorMode.Monochrome;
        return new FillParts(values.Get(Character), hasColors && values.Get(Foreground),
            hasColors && values.Get(Background));
    }

    /// <summary>Which cells match the clicked one, as <paramref name="values"/> say.</summary>
    public static CellMatchSettings ReadMatch(ToolOptionValues values) => CellMatchOptions.Read(values, Match);

    /// <summary>
    /// The warning the Tool Options toolbar shows for <paramref name="document"/>: there's nothing to fill with, or the
    /// document can't hold the character. Null when it can be filled.
    /// </summary>
    public static string? WarningFor(ToolSettings settings, Document document)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(document);

        var parts = PartsIn(settings.For(Group), document.ColorMode);
        if (parts.IsNone)
            return document.ColorMode == ColorMode.Monochrome ? NeedsCharacterWarningKey : NothingToFillWithWarningKey;

        return parts.Character ? CharacterBrushOptions.WarningFor(settings, document) : null;
    }

    /// <summary>
    /// The options that count in a document in <paramref name="colorMode"/>, in the order they're shown: what to fill
    /// with first, then which cells.
    /// </summary>
    internal static IEnumerable<ShownToolOption> ShownIn(ToolSettings settings, ColorMode colorMode)
    {
        var values = settings.For(Group);
        yield return new ShownToolOption(values, Character);
        if (colorMode != ColorMode.Monochrome)
        {
            yield return new ShownToolOption(values, Foreground);
            yield return new ShownToolOption(values, Background);
        }

        if (values.Get(Character))
            yield return new ShownToolOption(settings.For(CharacterBrushOptions.Group), CharacterBrushOptions.Character);

        yield return new ShownToolOption(values, CellMatchOptions.Area);
        yield return new ShownToolOption(values, CellMatchOptions.Sample);
        yield return new ShownToolOption(values, Match);
        if (ReadMatch(values).UsesTolerance)
            yield return new ShownToolOption(values, CellMatchOptions.Tolerance);
    }
}
