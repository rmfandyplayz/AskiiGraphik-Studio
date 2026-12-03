// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>One of a gradient's nodes: a place on its line and what the gradient is there.</summary>
/// <param name="Id">Tells the node from the gradient's others, whatever happens to its place and values.</param>
/// <param name="Position">Where along the line it is, from 0 at its start to 1 at its end.</param>
/// <param name="Values">What the gradient is there.</param>
/// <param name="Midpoint">
/// Where the gradient is halfway from this node to the next, as a part of the way there, or null for the middle
/// (<see cref="MidpointCurve"/>). The last node never has one.
/// </param>
public readonly record struct GradientNode(
    int Id,
    double Position,
    GradientNodeValues Values,
    double? Midpoint = null);

/// <summary>A midpoint on a gradient's line, between two of its nodes.</summary>
/// <param name="NodeId">The node before it, which it belongs to.</param>
/// <param name="Position">Where along the line it is, from 0 at its start to 1 at its end.</param>
public readonly record struct GradientMidpoint(int NodeId, double Position);
