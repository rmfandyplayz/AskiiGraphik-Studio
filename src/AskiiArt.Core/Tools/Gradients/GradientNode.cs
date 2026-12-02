// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>One of a gradient's nodes: a place on its line and what the gradient is there.</summary>
/// <param name="Id">Tells the node from the gradient's others, whatever happens to its place and values.</param>
/// <param name="Position">Where along the line it is, from 0 at its start to 1 at its end.</param>
/// <param name="Ink">Its character.</param>
/// <param name="Density">
/// How much of the gradient shows over what it fades to, from 0 for none of it to 1 for all of it. It counts only while
/// the gradient applies to the text's density.
/// </param>
public readonly record struct GradientNode(int Id, double Position, GradientInk Ink, double Density = 1);
