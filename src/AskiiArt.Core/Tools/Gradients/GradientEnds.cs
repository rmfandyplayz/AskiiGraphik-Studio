// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>What a new gradient's two nodes are: the values its line starts and ends with.</summary>
/// <param name="StartInk">The first node's character.</param>
/// <param name="EndInk">The second node's character.</param>
/// <param name="StartDensity">The first node's text density, from 0 to 1.</param>
/// <param name="EndDensity">The second node's text density, from 0 to 1.</param>
public sealed record GradientEnds(
    GradientInk StartInk,
    GradientInk EndInk,
    double StartDensity = 1,
    double EndDensity = 1)
{
    /// <summary>From the ramp's darkest character to its lightest.</summary>
    public static GradientEnds DarkToLight { get; } = new(GradientInk.Darkest, GradientInk.Lightest);

    /// <summary>The ramp's darkest character, fading to nothing.</summary>
    public static GradientEnds FadeOut { get; } = new(GradientInk.Darkest, GradientInk.Darkest, EndDensity: 0);
}
