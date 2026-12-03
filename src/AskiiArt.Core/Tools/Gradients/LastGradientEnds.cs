// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// The ends of the last gradient drawn, which the next one starts with (ADRs 0084 and 0085). Each part of a gradient is
/// kept only from gradients that applied to it. Characters are kept apart for gradients with and without text density:
/// without it, a fade to nothing would leave one character throughout. Shared by every document, and forgotten when the
/// app closes.
/// </summary>
public sealed class LastGradientEnds
{
    // The colours a first gradient has where the current one is none, which can't be blended with anything.
    private static readonly CellColor _light = CellColor.FromAnsi(AnsiColor.BrightWhite);
    private static readonly CellColor _dark = CellColor.FromAnsi(AnsiColor.Black);

    private GradientEnds? _withDensity;
    private GradientEnds? _withoutDensity;
    private ColorEnds? _foregrounds;
    private ColorEnds? _backgrounds;

    /// <summary>
    /// The last gradient's ends, with the first one's where there's been none. Without a last one, the text goes from
    /// the FG colour to the BG colour, and the backgrounds the other way, so that the text can be read all along.
    /// </summary>
    /// <param name="appliesDensity">Whether the new gradient applies to the text's density.</param>
    /// <param name="colors">The current colours.</param>
    /// <param name="characterSet">What the document can hold. An end's character it can't isn't used.</param>
    public GradientEnds Get(bool appliesDensity, PaintColors colors, CharacterSet characterSet)
    {
        ArgumentNullException.ThrowIfNull(colors);

        var first = appliesDensity ? GradientEnds.FadeOut : GradientEnds.DarkToLight;
        var ends = (appliesDensity ? _withDensity : _withoutDensity) ?? first;
        if (!CanHold(characterSet, ends.Start.Ink) || !CanHold(characterSet, ends.End.Ink))
            ends = first;

        var foreground = colors.Foreground.IsUnset ? _light : colors.Foreground;
        var background = colors.Background.IsUnset ? _dark : colors.Background;
        var foregrounds = _foregrounds ?? new ColorEnds(foreground, background);
        var backgrounds = _backgrounds ?? new ColorEnds(background, foreground);
        return new GradientEnds(
            ends.Start with { Foreground = foregrounds.Start, Background = backgrounds.Start },
            ends.End with { Foreground = foregrounds.End, Background = backgrounds.End });
    }

    /// <summary>Keeps the values <paramref name="gradient"/> starts and ends with for the next one.</summary>
    /// <param name="gradient">The gradient just drawn.</param>
    /// <param name="parts">What it applied to.</param>
    public void Keep(Gradient gradient, GradientParts parts)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        var start = gradient.Nodes[0].Values;
        var end = gradient.Nodes[^1].Values;
        if (parts.Density)
            _withDensity = new GradientEnds(start, end);
        else if (parts.Text)
            _withoutDensity = new GradientEnds(start with { Density = 1 }, end with { Density = 1 });

        if (parts.Foreground)
            _foregrounds = new ColorEnds(start.Foreground, end.Foreground);

        if (parts.Background)
            _backgrounds = new ColorEnds(start.Background, end.Background);
    }

    private static bool CanHold(CharacterSet characterSet, GradientInk ink) =>
        ink.Character is not { } character || characterSet.Allows(character);

    private readonly record struct ColorEnds(CellColor Start, CellColor End);
}
