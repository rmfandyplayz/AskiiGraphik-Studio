// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Diagnostics;
using System.Text;
using AskiiArt.Core.Ramps;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>What a gradient is at one place along its line.</summary>
/// <param name="Glyph">Its character.</param>
/// <param name="Level">How dark the character counts as, as a level of the gradient's ramp. Never 0, the empty cell's.
/// </param>
/// <param name="Density">How much of the gradient shows over what it fades to, from 0 to 1.</param>
internal readonly record struct GradientSample(Rune Glyph, int Level, double Density);

/// <summary>
/// Works out what a gradient is between its nodes, along a ramp (ADR 0084). Between two nodes, the character goes
/// through the ramp's from as dark as the one to as dark as the other, and a node's own character stands in for the
/// ramp's at its level. Two nodes of the same level switch characters halfway. Past the ends, the end nodes carry on.
/// </summary>
internal sealed class GradientSampler
{
    private readonly Ramp _ramp;
    private readonly IGlyphDensityProvider _densities;
    private readonly ResolvedNode[] _nodes;

    public GradientSampler(Gradient gradient, Ramp ramp, IGlyphDensityProvider densities)
    {
        _ramp = ramp;
        _densities = densities;
        _nodes = [.. gradient.Nodes.Select(Resolve)];
    }

    /// <summary>The character <paramref name="node"/> shows at its place: its own, or the ramp's at its darkness.
    /// </summary>
    public Rune GlyphOf(GradientNode node) => Resolve(node).Glyph;

    /// <summary>What the gradient is at <paramref name="position"/> along its line.</summary>
    public GradientSample At(double position)
    {
        var (from, to, fraction) = Between(position);
        var level = LevelAt(double.Lerp(from.Darkness, to.Darkness, fraction));
        return new GradientSample(GlyphBetween(from, to, fraction, level), level,
            double.Lerp(from.Density, to.Density, fraction));
    }

    /// <summary>The values of a node put at <paramref name="position"/> that leave the gradient as it is.</summary>
    public (GradientInk Ink, double Density) NodeValuesAt(double position)
    {
        var (from, to, fraction) = Between(position);
        var sample = At(position);
        var darkness = double.Lerp(from.Darkness, to.Darkness, fraction);
        Rune? chosen = sample.Glyph == _ramp.GlyphOf(sample.Level) ? null : sample.Glyph;
        return (GradientInk.AtDarkness(Math.Clamp(darkness, 0, 1), chosen), sample.Density);
    }

    // The nodes on either side of a position, and how far it is from the first to the second. Past an end, both are the
    // end's node. Of nodes at one place, the last is the one the gradient goes on from.
    private (ResolvedNode From, ResolvedNode To, double Fraction) Between(double position)
    {
        var next = 0;
        while (next < _nodes.Length && _nodes[next].Position <= position)
            next++;

        if (next == 0)
            return (_nodes[0], _nodes[0], 0);

        if (next == _nodes.Length)
            return (_nodes[^1], _nodes[^1], 0);

        var from = _nodes[next - 1];
        var to = _nodes[next];
        return (from, to, (position - from.Position) / (to.Position - from.Position));
    }

    private Rune GlyphBetween(in ResolvedNode from, in ResolvedNode to, double fraction, int level)
    {
        if (from.Level == to.Level)
            return fraction < 0.5 ? from.Glyph : to.Glyph;

        if (level == from.Level)
            return from.Glyph;

        return level == to.Level ? to.Glyph : RampGlyphOf(level);
    }

    private ResolvedNode Resolve(GradientNode node)
    {
        var darkness = node.Ink.Darkness ?? DarknessOf(node.Ink.Character!.Value);
        var level = LevelAt(darkness);
        return new ResolvedNode(node.Position, darkness, level, node.Ink.Character ?? RampGlyphOf(level), node.Density);
    }

    // A ramp's characters are its levels from 1 up, so those are what a gradient goes through. A character too faint for
    // even the first counts as it.
    private double DarknessOf(Rune glyph)
    {
        if (_ramp.TopLevel == 1)
            return 0;

        var level = Math.Max(1, _ramp.NearestLevel(glyph, _densities));
        return (double)(level - 1) / (_ramp.TopLevel - 1);
    }

    private int LevelAt(double darkness) =>
        1 + (int)Math.Round(darkness * (_ramp.TopLevel - 1), MidpointRounding.AwayFromZero);

    private Rune RampGlyphOf(int level)
    {
        Debug.Assert(level > 0, "Only level 0 can be an empty cell.");
        return _ramp.Glyphs[level - 1];
    }

    private readonly record struct ResolvedNode(double Position, double Darkness, int Level, Rune Glyph, double Density);
}
