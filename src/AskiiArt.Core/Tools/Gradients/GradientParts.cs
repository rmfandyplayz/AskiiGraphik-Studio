// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>What a gradient applies to in its cells.</summary>
/// <param name="Text">It puts characters in them.</param>
/// <param name="Density">Its nodes say how strongly the characters show. Only with <paramref name="Text"/>.</param>
/// <param name="Foreground">It gives the text its colours.</param>
/// <param name="Background">It gives the cells its background colours.</param>
public readonly record struct GradientParts(bool Text, bool Density, bool Foreground, bool Background)
{
    /// <summary>Whether it applies to nothing, so there's nothing to draw.</summary>
    public bool IsNone => !Text && !Foreground && !Background;
}
