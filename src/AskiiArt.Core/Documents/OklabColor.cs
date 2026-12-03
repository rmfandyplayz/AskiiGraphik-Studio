// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Documents;

/// <summary>
/// A colour in OKLab, Björn Ottosson's colour space where equal steps look equally big. Colours are mixed in it, since
/// mixing RGB values gives muddy, too dark colours in between.
/// </summary>
/// <param name="Lightness">How light it looks, from 0 for black to 1 for white.</param>
/// <param name="GreenToRed">Negative towards green and positive towards red.</param>
/// <param name="BlueToYellow">Negative towards blue and positive towards yellow.</param>
internal readonly record struct OklabColor(double Lightness, double GreenToRed, double BlueToYellow)
{
    private const double MaxChannel = byte.MaxValue;

    // sRGB stores dark values in more detail than light: a straight line up to a point, then a power curve.
    private const double LargestStoredOnLine = 0.04045;
    private const double LargestLinearOnLine = 0.0031308;
    private const double LineSlope = 12.92;
    private const double CurveOffset = 0.055;
    private const double CurvePower = 2.4;

    /// <summary><paramref name="color"/> in OKLab.</summary>
    public static OklabColor FromRgb(RgbColor color)
    {
        var red = ToLinear(color.Red);
        var green = ToLinear(color.Green);
        var blue = ToLinear(color.Blue);

        var longCone = Math.Cbrt(0.4122214708 * red + 0.5363325363 * green + 0.0514459929 * blue);
        var mediumCone = Math.Cbrt(0.2119034982 * red + 0.6806995451 * green + 0.1073969566 * blue);
        var shortCone = Math.Cbrt(0.0883024619 * red + 0.2817188376 * green + 0.6299787005 * blue);

        return new OklabColor(
            0.2104542553 * longCone + 0.7936177850 * mediumCone - 0.0040720468 * shortCone,
            1.9779984951 * longCone - 2.4285922050 * mediumCone + 0.4505937099 * shortCone,
            0.0259040371 * longCone + 0.7827717662 * mediumCone - 0.8086757660 * shortCone);
    }

    /// <summary>The colour <paramref name="amount"/> of the way from one to another, from 0 to 1.</summary>
    public static OklabColor Lerp(OklabColor from, OklabColor to, double amount) =>
        new(double.Lerp(from.Lightness, to.Lightness, amount),
            double.Lerp(from.GreenToRed, to.GreenToRed, amount),
            double.Lerp(from.BlueToYellow, to.BlueToYellow, amount));

    /// <summary>The nearest RGB colour. What RGB can't show is cut off at the edge of what it can.</summary>
    public RgbColor ToRgb()
    {
        var longCone = Cube(Lightness + 0.3963377774 * GreenToRed + 0.2158037573 * BlueToYellow);
        var mediumCone = Cube(Lightness - 0.1055613458 * GreenToRed - 0.0638541728 * BlueToYellow);
        var shortCone = Cube(Lightness - 0.0894841775 * GreenToRed - 1.2914855480 * BlueToYellow);

        return new RgbColor(
            ToStored(4.0767416621 * longCone - 3.3077115913 * mediumCone + 0.2309699292 * shortCone),
            ToStored(-1.2684380046 * longCone + 2.6097574011 * mediumCone - 0.3413193965 * shortCone),
            ToStored(-0.0041960863 * longCone - 0.7034186147 * mediumCone + 1.7076147010 * shortCone));
    }

    private static double Cube(double value) => value * value * value;

    private static double ToLinear(byte stored)
    {
        var value = stored / MaxChannel;
        if (value <= LargestStoredOnLine)
            return value / LineSlope;

        return Math.Pow((value + CurveOffset) / (1 + CurveOffset), CurvePower);
    }

    private static byte ToStored(double linear)
    {
        var clamped = Math.Clamp(linear, 0, 1);
        var value = LineSlope * clamped;
        if (clamped > LargestLinearOnLine)
            value = (1 + CurveOffset) * Math.Pow(clamped, 1 / CurvePower) - CurveOffset;

        return (byte)Math.Round(value * MaxChannel, MidpointRounding.AwayFromZero);
    }
}
