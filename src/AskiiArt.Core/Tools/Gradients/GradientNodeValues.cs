// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// What a gradient is at one of its nodes. A node has all of these whatever the gradient applies to, so turning a part
/// of it off and on again loses nothing.
/// </summary>
/// <param name="Ink">Its character.</param>
/// <param name="Density">
/// How much of the gradient's characters shows over what they fade to, from 0 for none of it to 1 for all of it.
/// </param>
/// <param name="Foreground">
/// Its text colour, as chosen, and converted to the document's colour mode when it's used, as the current colours are.
/// Unset leaves the art's text as it is, and gives the gradient's own characters the canvas's ink.
/// </param>
/// <param name="Background">Its background colour, likewise. Unset leaves the cells' own backgrounds.</param>
public readonly record struct GradientNodeValues(
    GradientInk Ink,
    double Density = 1,
    CellColor Foreground = default,
    CellColor Background = default);
