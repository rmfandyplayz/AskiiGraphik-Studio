// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Diagnostics;
using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Ramps;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>Where a place along a gradient's line is between its nodes.</summary>
/// <param name="From">The index of the node before it.</param>
/// <param name="To">The index of the node after it, or the same one past the line's ends.</param>
/// <param name="Mix">How much of the next node the gradient is there, from 0 for none of it to 1 for all of it.</param>
internal readonly record struct GradientPlace(int From, int To, double Mix);

/// <summary>A gradient's character at one place along its line.</summary>
/// <param name="Glyph">Its character.</param>
/// <param name="Level">How dark the character counts as, as a level of the gradient's ramp. Never 0, the empty cell's.
/// </param>
/// <param name="Density">How much of the gradient shows over what it fades to, from 0 to 1.</param>
internal readonly record struct GradientSample(Rune Glyph, int Level, double Density);

/// <summary>
/// Works out a gradient's characters between its nodes, along a ramp (ADR 0084). Between two nodes, the character goes
/// through the ramp's from as dark as the one to as dark as the other, and a node's own character stands in for the
/// ramp's at its level. Two nodes of the same level switch characters halfway. Past the ends, the end nodes carry on.
/// A midpoint says where halfway is (<see cref="MidpointCurve"/>).
/// </summary>
internal sealed class GradientSampler
{
    private readonly Gradient _gradient;
    private readonly Ramp _ramp;
    private readonly IGlyphDensityProvider _densities;
    private readonly ResolvedNode[] _nodes;

    public GradientSampler(Gradient gradient, Ramp ramp, IGlyphDensityProvider densities)
    {
        _gradient = gradient;
        _ramp = ramp;
        _densities = densities;
        _nodes = [.. gradient.Nodes.Select(Resolve)];
    }

    /// <summary>The character <paramref name="node"/> shows at its place: its own, or the ramp's at its darkness.
    /// </summary>
    public Rune GlyphOf(GradientNode node) => Resolve(node).Glyph;

    /// <summary>
    /// Where <paramref name="position"/> along the line is between the nodes. Of nodes at one place, the last is the one
    /// the gradient goes on from.
    /// </summary>
    public GradientPlace PlaceAt(double position)
    {
        var next = 0;
        while (next < _nodes.Length && _nodes[next].Position <= position)
            next++;

        if (next == 0)
            return new GradientPlace(0, 0, 0);

        if (next == _nodes.Length)
            return new GradientPlace(next - 1, next - 1, 0);

        ref readonly var from = ref _nodes[next - 1];
        var fraction = (position - from.Position) / (_nodes[next].Position - from.Position);
        return new GradientPlace(next - 1, next, MidpointCurve.MixAt(fraction, from.Midpoint));
    }

    /// <summary>The gradient's character at <paramref name="place"/>.</summary>
    public GradientSample At(in GradientPlace place)
    {
        ref readonly var from = ref _nodes[place.From];
        ref readonly var to = ref _nodes[place.To];
        var level = LevelAt(double.Lerp(from.Darkness, to.Darkness, place.Mix));
        return new GradientSample(GlyphBetween(from, to, place.Mix, level), level,
            double.Lerp(from.Density, to.Density, place.Mix));
    }

    /// <summary>
    /// The values of a node put at <paramref name="position"/> that leave the gradient as it is, in a document in
    /// <paramref name="colorMode"/>. A node has one colour, so where two are mixed cell by cell it gets the nearer, which
    /// does change the mix.
    /// </summary>
    public GradientNodeValues NodeValuesAt(double position, ColorMode colorMode)
    {
        var place = PlaceAt(position);
        var sample = At(place);
        var darkness = double.Lerp(_nodes[place.From].Darkness, _nodes[place.To].Darkness, place.Mix);
        Rune? chosen = sample.Glyph == _ramp.GlyphOf(sample.Level) ? null : sample.Glyph;

        var from = _gradient.Nodes[place.From].Values;
        var to = _gradient.Nodes[place.To].Values;
        return new GradientNodeValues(GradientInk.AtDarkness(Math.Clamp(darkness, 0, 1), chosen), sample.Density,
            GradientColors.Between(colorMode.Convert(from.Foreground), colorMode.Convert(to.Foreground), place.Mix),
            GradientColors.Between(colorMode.Convert(from.Background), colorMode.Convert(to.Background), place.Mix));
    }

    private Rune GlyphBetween(in ResolvedNode from, in ResolvedNode to, double mix, int level)
    {
        if (from.Level == to.Level)
            return mix < 0.5 ? from.Glyph : to.Glyph;

        if (level == from.Level)
            return from.Glyph;

        return level == to.Level ? to.Glyph : RampGlyphOf(level);
    }

    private ResolvedNode Resolve(GradientNode node)
    {
        var ink = node.Values.Ink;
        var darkness = ink.Darkness ?? DarknessOf(ink.Character!.Value);
        var level = LevelAt(darkness);
        return new ResolvedNode(node.Position, node.Midpoint, darkness, level, ink.Character ?? RampGlyphOf(level),
            node.Values.Density);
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

    private readonly record struct ResolvedNode(
        double Position,
        double? Midpoint,
        double Darkness,
        int Level,
        Rune Glyph,
        double Density);
}
