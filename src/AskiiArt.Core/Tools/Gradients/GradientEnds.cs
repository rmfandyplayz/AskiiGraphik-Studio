// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>What a new gradient's two nodes are: the values its line starts and ends with.</summary>
/// <param name="Start">The first node's values.</param>
/// <param name="End">The second node's values.</param>
public sealed record GradientEnds(GradientNodeValues Start, GradientNodeValues End)
{
    /// <summary>From the ramp's darkest character to its lightest, with no colours.</summary>
    public static GradientEnds DarkToLight { get; } = new(new(GradientInk.Darkest), new(GradientInk.Lightest));

    /// <summary>The ramp's darkest character, fading to nothing, with no colours.</summary>
    public static GradientEnds FadeOut { get; } =
        new(new(GradientInk.Darkest), new(GradientInk.Darkest, Density: 0));
}
