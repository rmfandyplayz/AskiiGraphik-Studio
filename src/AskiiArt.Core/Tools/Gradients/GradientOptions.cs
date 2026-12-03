// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.RampStrokes;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// The Gradient tool's options (ADRs 0084 and 0085): what a gradient applies to and how, and the selected node's own.
/// The tool shows only those that count at the moment (<see cref="ITool.ShownOptions"/>). Colours count only in a
/// document that has them.
/// </summary>
public static class GradientOptions
{
    /// <summary>
    /// The App's resource key for the warning shown while the gradient applies to nothing, in a document with colours.
    /// </summary>
    public const string AppliesToNothingWarningKey = "ToolWarningGradientAppliesToNothing";

    /// <summary>
    /// The App's resource key for that warning in a monochrome document, where only text is left to apply to.
    /// </summary>
    public const string NeedsTextWarningKey = "ToolWarningGradientNeedsText";

    private const string FadesToArtValue = "art";
    private const string FadesToEmptyValue = "empty";

    /// <summary>Whether the gradient puts characters in its cells.</summary>
    public static ToggleToolOption Text { get; } = new("text", "ToolOptionGradientText", true);

    /// <summary>Whether the nodes say how strongly the characters show, from none of them to all. Only with text.
    /// </summary>
    public static ToggleToolOption Density { get; } = new("density", "ToolOptionGradientDensity", false);

    /// <summary>Whether the gradient gives the text its colours, its own characters and the art's.</summary>
    public static ToggleToolOption Foreground { get; } = new("foreground", "ToolOptionGradientForeground", false);

    /// <summary>Whether the gradient gives the cells its background colours.</summary>
    public static ToggleToolOption Background { get; } = new("background", "ToolOptionGradientBackground", false);

    /// <summary>
    /// Whether an ANSI document's colours are mixed cell by cell from one node to the next, rather than change halfway.
    /// </summary>
    public static ToggleToolOption Dither { get; } = new("dither", "ToolOptionGradientDither", true);

    /// <summary>What a low density fades to.</summary>
    public static ChoiceToolOption FadeTo { get; } = new("fadeTo", "ToolOptionGradientFadeTo",
        [
            new ToolOptionChoice(FadesToArtValue, "ToolOptionGradientFadeToArt"),
            new ToolOptionChoice(FadesToEmptyValue, "ToolOptionGradientFadeToEmpty")
        ],
        FadesToArtValue)
    {
        Look = ToolOptionChoiceLook.DropDown
    };

    /// <summary>
    /// The tool's options. The ramp is the Brush's option with a value of its own, so a gradient can use another ramp
    /// than the Brush.
    /// </summary>
    public static ToolOptionGroup Group { get; } =
        new("askiiart.gradient", [Text, Density, Foreground, Background, FadeTo, RampOptions.Ramp, Dither]);

    /// <summary>The selected node's character.</summary>
    public static GlyphToolOption NodeCharacter { get; } = new("character", "ToolOptionCharacter", new Rune('@'));

    /// <summary>The selected node's density.</summary>
    public static NumberToolOption NodeDensity { get; } = new("density", "ToolOptionGradientNodeDensity", 0, 100, 100)
    {
        Unit = ToolOptionUnit.Percent
    };

    /// <summary>The selected node's text colour.</summary>
    public static ColorToolOption NodeForeground { get; } = new("foreground", "ToolOptionGradientForeground");

    /// <summary>The selected node's background colour.</summary>
    public static ColorToolOption NodeBackground { get; } = new("background", "ToolOptionGradientBackground");

    /// <summary>
    /// The selected node's options. The tool fills their values in from the node, so unlike other groups' they're never
    /// saved.
    /// </summary>
    public static ToolOptionGroup NodeGroup { get; } =
        new("askiiart.gradient.node", [NodeCharacter, NodeDensity, NodeForeground, NodeBackground]);

    /// <summary>
    /// What <paramref name="values"/> say the gradient applies to, in a document in <paramref name="colorMode"/>.
    /// </summary>
    public static GradientParts PartsIn(ToolOptionValues values, ColorMode colorMode)
    {
        ArgumentNullException.ThrowIfNull(values);

        var hasColors = colorMode != ColorMode.Monochrome;
        var text = values.Get(Text);
        return new GradientParts(text, text && values.Get(Density), hasColors && values.Get(Foreground),
            hasColors && values.Get(Background));
    }

    /// <summary>Whether <paramref name="values"/> say a low density fades to empty cells.</summary>
    public static bool FadesToEmpty(ToolOptionValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.Get(FadeTo) == FadesToEmptyValue;
    }

    /// <summary>The ramp the gradient goes through, as <paramref name="settings"/> hold it.</summary>
    public static RampSource RampIn(ToolSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new RampSource(settings.For(Group), settings.Ramps);
    }

    /// <summary>
    /// The warning the Tool Options toolbar shows for <paramref name="document"/>: the gradient applies to nothing, or
    /// the document can't hold its ramp. Null when it can be drawn.
    /// </summary>
    public static string? WarningFor(ToolSettings settings, Document document)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(document);

        var parts = PartsIn(settings.For(Group), document.ColorMode);
        if (parts.IsNone)
            return document.ColorMode == ColorMode.Monochrome ? NeedsTextWarningKey : AppliesToNothingWarningKey;

        return parts.Text && !RampIn(settings).FitsIn(document) ? RampOptions.RampDoesNotFitWarningKey : null;
    }

    /// <summary>
    /// The options that count while no node is selected, in the order they're shown: what the gradient applies to first,
    /// then how.
    /// </summary>
    internal static IEnumerable<ToolOption> ShownFor(GradientParts parts, ColorMode colorMode)
    {
        yield return Text;
        if (parts.Text)
            yield return Density;

        if (colorMode != ColorMode.Monochrome)
        {
            yield return Foreground;
            yield return Background;
        }

        if (parts.Density)
            yield return FadeTo;

        if (parts.Text)
            yield return RampOptions.Ramp;

        if (colorMode == ColorMode.Ansi && (parts.Foreground || parts.Background))
            yield return Dither;
    }

    /// <summary>The selected node's options that count, in the order they're shown.</summary>
    internal static IEnumerable<ToolOption> ShownForNode(GradientParts parts)
    {
        if (parts.Text)
            yield return NodeCharacter;

        if (parts.Density)
            yield return NodeDensity;

        if (parts.Foreground)
            yield return NodeForeground;

        if (parts.Background)
            yield return NodeBackground;
    }
}
