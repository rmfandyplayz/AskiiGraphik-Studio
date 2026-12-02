// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.RampStrokes;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// The Gradient tool's options (ADR 0084): what a gradient applies to and how, and the selected node's own. The tool
/// shows only those that count at the moment (<see cref="ITool.ShownOptions"/>).
/// </summary>
public static class GradientOptions
{
    /// <summary>The App's resource key for the warning shown while the gradient applies to nothing.</summary>
    public const string AppliesToNothingWarningKey = "ToolWarningGradientAppliesToNothing";

    private const string FadesToArtValue = "art";
    private const string FadesToEmptyValue = "empty";

    /// <summary>Whether the gradient puts characters in its cells.</summary>
    public static ToggleToolOption Text { get; } = new("text", "ToolOptionGradientText", true);

    /// <summary>Whether the nodes say how strongly the characters show, from none of them to all. Only with text.
    /// </summary>
    public static ToggleToolOption Density { get; } = new("density", "ToolOptionGradientDensity", false);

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
        new("askiiart.gradient", [Text, Density, FadeTo, RampOptions.Ramp]);

    /// <summary>The selected node's character.</summary>
    public static GlyphToolOption NodeCharacter { get; } = new("character", "ToolOptionCharacter", new Rune('@'));

    /// <summary>The selected node's density.</summary>
    public static NumberToolOption NodeDensity { get; } = new("density", "ToolOptionGradientNodeDensity", 0, 100, 100)
    {
        Unit = ToolOptionUnit.Percent
    };

    /// <summary>
    /// The selected node's options. The tool fills their values in from the node, so unlike other groups' they're never
    /// saved.
    /// </summary>
    public static ToolOptionGroup NodeGroup { get; } = new("askiiart.gradient.node", [NodeCharacter, NodeDensity]);

    /// <summary>Whether <paramref name="values"/> say the nodes' densities count.</summary>
    public static bool AppliesDensity(ToolOptionValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.Get(Text) && values.Get(Density);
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
        if (!settings.For(Group).Get(Text))
            return AppliesToNothingWarningKey;

        return RampIn(settings).FitsIn(document) ? null : RampOptions.RampDoesNotFitWarningKey;
    }

    /// <summary>The options that count while no node is selected, in the order they're shown.</summary>
    internal static IEnumerable<ToolOption> ShownFor(ToolOptionValues values)
    {
        yield return Text;
        if (!values.Get(Text))
            yield break;

        yield return Density;
        if (values.Get(Density))
            yield return FadeTo;

        yield return RampOptions.Ramp;
    }
}
