// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// Works out a gradient's text colours or its backgrounds between its nodes (ADR 0085). Two RGB colours are blended, in
/// OKLab. Any other two have nothing in between that the document can hold, as two ANSI colours don't and no colour
/// never does, so each cell takes one or the other: mixed by the <see cref="DitherPattern"/>, or changing halfway.
/// </summary>
internal sealed class GradientColors
{
    // Each RGB channel has 256 values, so finer steps than these wouldn't show.
    private const int BlendSteps = 512;
    private const double Halfway = 0.5;

    private readonly CellColor[] _nodes;

    // The colours from each node to the next, worked out once, since there can be many cells to fill. Null where the two
    // aren't blended.
    private readonly CellColor[]?[] _blends;
    private readonly bool _dithers;

    /// <summary>Creates the colours between nodes.</summary>
    /// <param name="nodes">The nodes' colours in order, as the document would hold them.</param>
    /// <param name="dithers">Whether two colours that can't be blended are mixed cell by cell.</param>
    public GradientColors(CellColor[] nodes, bool dithers)
    {
        _nodes = nodes;
        _dithers = dithers;
        _blends = new CellColor[]?[nodes.Length];
        for (var index = 0; index < nodes.Length - 1; index++)
            _blends[index] = Blend(nodes[index], nodes[index + 1]);
    }

    /// <summary>The colour at <paramref name="place"/>, in a cell with this threshold in the dither pattern.</summary>
    public CellColor At(in GradientPlace place, double threshold)
    {
        if (_blends[place.From] is { } blend)
            return blend[(int)Math.Round(place.Mix * (blend.Length - 1))];

        var needed = _dithers ? threshold : Halfway;
        return _nodes[place.Mix < needed ? place.From : place.To];
    }

    /// <summary>
    /// The one colour nearest to what's <paramref name="mix"/> of the way from one to the other: blended when both are
    /// RGB, or else the nearer of the two.
    /// </summary>
    public static CellColor Between(CellColor from, CellColor to, double mix)
    {
        if (from != to && from.TryGetRgb(out var fromRgb) && to.TryGetRgb(out var toRgb))
        {
            var blended = OklabColor.Lerp(OklabColor.FromRgb(fromRgb), OklabColor.FromRgb(toRgb), mix);
            return CellColor.FromRgb(blended.ToRgb());
        }

        return mix < Halfway ? from : to;
    }

    private static CellColor[]? Blend(CellColor from, CellColor to)
    {
        if (from == to || !from.TryGetRgb(out var fromRgb) || !to.TryGetRgb(out var toRgb))
            return null;

        var start = OklabColor.FromRgb(fromRgb);
        var end = OklabColor.FromRgb(toRgb);
        var colors = new CellColor[BlendSteps];
        for (var step = 0; step < colors.Length; step++)
        {
            var mix = (double)step / (colors.Length - 1);
            colors[step] = CellColor.FromRgb(OklabColor.Lerp(start, end, mix).ToRgb());
        }

        return colors;
    }
}
