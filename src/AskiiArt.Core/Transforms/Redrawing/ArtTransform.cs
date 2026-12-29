// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Where each point of some art goes when it's turned, scaled, slanted and moved, as an affine map of points measured in
/// cells: <c>x' = XToX·x + YToX·y + MoveX</c>, and <c>y'</c> likewise. Cells aren't square, so a turn on screen isn't a
/// turn in cells; <see cref="Turned"/> takes care of that.
/// </summary>
public readonly record struct ArtTransform(double XToX, double YToX, double XToY, double YToY, double MoveX,
    double MoveY)
{
    /// <summary>Whether rows go along rows or columns, as they do after flips and quarter turns, and aren't slanted.</summary>
    public bool IsAlongCells => (XToY == 0 && YToX == 0) || (XToX == 0 && YToY == 0);

    /// <summary>
    /// Turns art clockwise by <paramref name="degrees"/>, as it looks on screen, and scales it, taking
    /// <paramref name="from"/>, its middle, to <paramref name="to"/>.
    /// </summary>
    /// <param name="from">The middle to turn about.</param>
    /// <param name="to">Where that middle goes.</param>
    /// <param name="degrees">How far to turn, clockwise.</param>
    /// <param name="scale">How much larger the art gets, 1 being its own size.</param>
    /// <param name="cellWidthToHeight">
    /// How wide a cell looks next to its height, or 1 to turn it as though cells were square, which on screen slants it too.
    /// </param>
    public static ArtTransform Turned(CanvasPoint from, CanvasPoint to, double degrees, double scale,
        double cellWidthToHeight)
    {
        // A quarter turn is exact, so a flat line stays exactly upright rather than nearly so.
        var (sine, cosine) = (degrees % 360) switch
        {
            0 => (0.0, 1.0),
            90 or -270 => (1.0, 0.0),
            180 or -180 => (0.0, -1.0),
            270 or -90 => (-1.0, 0.0),
            _ => Math.SinCos(degrees * Math.PI / 180)
        };
        var xToX = cosine * scale;
        var yToX = -sine * scale / cellWidthToHeight;
        var xToY = sine * scale * cellWidthToHeight;
        var yToY = cosine * scale;
        return new ArtTransform(xToX, yToX, xToY, yToY, to.X - xToX * from.X - yToX * from.Y,
            to.Y - xToY * from.X - yToY * from.Y);
    }

    /// <summary>
    /// Flips and turns art to stand as <paramref name="orientation"/> says, and then <paramref name="tilt"/> degrees
    /// further, taking <paramref name="from"/>, its middle, to <paramref name="to"/>. See <see cref="Turned"/>.
    /// </summary>
    public static ArtTransform Of(CellOrientation orientation, double tilt, CanvasPoint from, CanvasPoint to,
        double cellWidthToHeight)
    {
        var turned = Turned(from, to, 90 * orientation.QuarterTurns + tilt, 1, cellWidthToHeight);
        if (!orientation.IsMirrored)
            return turned;

        return turned with
        {
            XToX = -turned.XToX,
            XToY = -turned.XToY,
            MoveX = turned.MoveX + 2 * turned.XToX * from.X,
            MoveY = turned.MoveY + 2 * turned.XToY * from.X
        };
    }

    /// <summary>
    /// Makes art <paramref name="across"/> times as wide and <paramref name="down"/> times as tall, taking
    /// <paramref name="from"/> to <paramref name="to"/>.
    /// </summary>
    public static ArtTransform Scaled(CanvasPoint from, CanvasPoint to, double across, double down) =>
        new(across, 0, 0, down, to.X - across * from.X, to.Y - down * from.Y);

    /// <summary>The transform that does <paramref name="first"/>, and then this.</summary>
    public ArtTransform After(ArtTransform first)
    {
        var moved = Map(new CanvasPoint(first.MoveX, first.MoveY));
        return new ArtTransform(
            XToX * first.XToX + YToX * first.XToY,
            XToX * first.YToX + YToX * first.YToY,
            XToY * first.XToX + YToY * first.XToY,
            XToY * first.YToX + YToY * first.YToY,
            moved.X, moved.Y);
    }

    /// <summary>Where <paramref name="point"/> goes.</summary>
    public CanvasPoint Map(CanvasPoint point) => new(
        XToX * point.X + YToX * point.Y + MoveX,
        XToY * point.X + YToY * point.Y + MoveY);

    /// <summary>The transform that takes every point back to where it came from.</summary>
    /// <exception cref="InvalidOperationException">This flattens the art to a line, so there's no way back.</exception>
    public ArtTransform Inverted()
    {
        var area = XToX * YToY - YToX * XToY;
        if (area == 0)
            throw new InvalidOperationException("A transform that flattens the art has no inverse.");

        var (xToX, yToX) = (YToY / area, -YToX / area);
        var (xToY, yToY) = (-XToY / area, XToX / area);
        return new ArtTransform(xToX, yToX, xToY, yToY, -xToX * MoveX - yToX * MoveY, -xToY * MoveX - yToY * MoveY);
    }
}
