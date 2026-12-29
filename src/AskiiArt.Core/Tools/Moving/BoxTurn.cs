// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Moving;

/// <summary>How far a move's box is turned, and which way it's reckoned (ADR 0097).</summary>
/// <param name="Degrees">How far, clockwise, from more than -180 to 180.</param>
/// <param name="KeepsLook">
/// Whether that's the angle seen on screen, where the box keeps its look. Otherwise it's reckoned as though cells were
/// square, so that 45° is one column per row, and on screen the box is slanted too.
/// </param>
internal readonly record struct BoxTurn(double Degrees, bool KeepsLook)
{
    /// <summary>The quarter turns nearest to it, from 0 to 3.</summary>
    public int QuarterTurns => ((int)Math.Ceiling(Degrees / 90 - 0.5) + 4) % 4;

    /// <summary>What's left over them, from more than -45 to 45 degrees.</summary>
    public double Tilt => Degrees - 90 * Math.Ceiling(Degrees / 90 - 0.5);

    /// <summary><paramref name="degrees"/> as the same turn from more than -180 to 180.</summary>
    public static double Normalized(double degrees) => degrees - 360 * Math.Ceiling(degrees / 360 - 0.5);

    /// <summary>
    /// How wide a cell counts for its height: as wide as it looks in cells <paramref name="cellWidthToHeight"/> as wide
    /// as tall, or as wide as tall.
    /// </summary>
    public static double CellWidthFor(bool keepsLook, double cellWidthToHeight) => keepsLook ? cellWidthToHeight : 1;
}
