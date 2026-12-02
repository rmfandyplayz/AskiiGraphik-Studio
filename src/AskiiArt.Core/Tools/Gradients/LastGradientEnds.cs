// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// The ends of the last gradient drawn, which the next one starts with (ADR 0084). Gradients that apply to the text's
/// density keep theirs apart from those that don't: without it, a fade to nothing would leave one character
/// throughout. Shared by every document, and forgotten when the app closes.
/// </summary>
public sealed class LastGradientEnds
{
    private GradientEnds _withDensity = GradientEnds.FadeOut;
    private GradientEnds _withoutDensity = GradientEnds.DarkToLight;

    /// <summary>The last gradient's ends, or the first one's when there's been none.</summary>
    /// <param name="appliesDensity">Whether the new gradient applies to the text's density.</param>
    public GradientEnds Get(bool appliesDensity) => appliesDensity ? _withDensity : _withoutDensity;

    /// <summary>Keeps the values <paramref name="gradient"/> starts and ends with for the next one.</summary>
    /// <param name="gradient">The gradient just drawn.</param>
    /// <param name="appliesDensity">Whether it applied to the text's density.</param>
    public void Keep(Gradient gradient, bool appliesDensity)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        var start = gradient.Nodes[0];
        var end = gradient.Nodes[^1];
        if (appliesDensity)
            _withDensity = new GradientEnds(start.Ink, end.Ink, start.Density, end.Density);
        else
            _withoutDensity = new GradientEnds(start.Ink, end.Ink);
    }
}
