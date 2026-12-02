// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// What character a gradient has at a node (ADR 0084): one the user chose, or how dark it is along the gradient's ramp,
/// so that it follows the ramp when another one is chosen. A node added to a gradient can have both: the character
/// chosen for the node it took its values from, and how dark the gradient was just there.
/// </summary>
public readonly record struct GradientInk
{
    private GradientInk(Rune? character, double? darkness)
    {
        Character = character;
        Darkness = darkness;
    }

    /// <summary>The ramp's darkest character.</summary>
    public static GradientInk Darkest { get; } = AtDarkness(1);

    /// <summary>The ramp's lightest character. An empty cell is the text density's job, not a character's.</summary>
    public static GradientInk Lightest { get; } = AtDarkness(0);

    /// <summary>The chosen character, or null for the ramp's.</summary>
    public Rune? Character { get; }

    /// <summary>
    /// How far along the ramp it is, from 0 for its lightest character to 1 for its darkest, or null to go by how dark
    /// the <see cref="Character"/> looks.
    /// </summary>
    public double? Darkness { get; }

    /// <summary>The character <paramref name="character"/>, whatever the ramp.</summary>
    public static GradientInk Of(Rune character) => new(character, null);

    /// <summary>
    /// The ramp's character at <paramref name="darkness"/>, from 0 for its lightest to 1 for its darkest, or
    /// <paramref name="character"/> in its place when one is given.
    /// </summary>
    public static GradientInk AtDarkness(double darkness, Rune? character = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(darkness);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(darkness, 1);

        return new GradientInk(character, darkness);
    }
}
