// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// How a gradient gets from one node to the next when a midpoint says where it's halfway (ADR 0085). Without one it goes
/// evenly. With one at <c>m</c>, it has gone <c>t(1 − m) / (t(1 − m) + (1 − t)m)</c> of the way at <c>t</c>, which is 0
/// and 1 at the nodes and a half at the midpoint.
/// </summary>
/// <remarks>
/// Any stretch of such a curve is another one, so a node can be added anywhere along it without changing the gradient.
/// The power curve that other editors use doesn't have that, and is slower to work out.
/// </remarks>
internal static class MidpointCurve
{
    /// <summary>The nearest a midpoint can be to the node before it, as a part of the way to the next.</summary>
    public const double Lowest = 0.05;

    /// <summary>The furthest a midpoint can be from the node before it.</summary>
    public const double Highest = 0.95;

    private const double Middle = 0.5;

    /// <summary>How much of the next node the gradient is, <paramref name="fraction"/> of the way to it.</summary>
    public static double MixAt(double fraction, double? midpoint)
    {
        if (midpoint is not { } middle)
            return fraction;

        var next = fraction * (1 - middle);
        return next / (next + (1 - fraction) * middle);
    }

    /// <summary>
    /// The midpoints on either side of a node added <paramref name="fraction"/> of the way along, which leave the
    /// gradient as it was when the node has the gradient's values there.
    /// </summary>
    public static (double? Before, double? After) Split(double? midpoint, double fraction)
    {
        if (midpoint is not { } middle)
            return (null, null);

        if (fraction <= 0)
            return (null, middle);

        if (fraction >= 1)
            return (middle, null);

        // As odds, the midpoints of a curve's parts multiply to the whole curve's.
        var odds = OddsOf(middle);
        var oddsAfter = fraction + (1 - fraction) * odds;
        return (MidpointOf(odds / oddsAfter), MidpointOf(oddsAfter));
    }

    /// <summary>
    /// The midpoint once the node between two stretches is gone. It undoes <see cref="Split"/>, though it's kept within
    /// <see cref="Lowest"/> and <see cref="Highest"/>.
    /// </summary>
    public static double? Join(double? before, double? after)
    {
        if (before is null && after is null)
            return null;

        return Math.Clamp(MidpointOf(OddsOf(before ?? Middle) * OddsOf(after ?? Middle)), Lowest, Highest);
    }

    private static double OddsOf(double midpoint) => midpoint / (1 - midpoint);

    private static double MidpointOf(double odds) => odds / (1 + odds);
}
