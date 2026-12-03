// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// Says which cells take which of two colours where a gradient is between them and there's no colour in between to use,
/// as in an ANSI document (ADR 0085). It's the ordered dithering of Bayer's 8 × 8 pattern: each cell has a threshold,
/// and takes the second colour once there's that much of it. Neighbouring cells' thresholds are far apart, so the two
/// colours mix evenly.
/// </summary>
internal static class DitherPattern
{
    private const int Size = 8;
    private const int BitCount = 3;

    private static readonly double[] _thresholds = CreateThresholds();

    /// <summary>How much of the second colour it takes for the cell to have it, from just above 0 to just below 1.
    /// </summary>
    public static double ThresholdAt(int x, int y) => _thresholds[y % Size * Size + x % Size];

    private static double[] CreateThresholds()
    {
        var thresholds = new double[Size * Size];
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
                thresholds[y * Size + x] = (RankOf((uint)x, (uint)y) + 0.5) / thresholds.Length;
        }

        return thresholds;
    }

    // Where the cell comes in the order they change colour: its coordinates' bits, the lowest first, each as the two bits
    // x ^ y and y.
    private static int RankOf(uint x, uint y)
    {
        var rank = 0;
        for (var bit = 0; bit < BitCount; bit++)
        {
            var across = (x >> bit) & 1;
            var down = (y >> bit) & 1;
            rank = (rank << 2) | (int)(((across ^ down) << 1) | down);
        }

        return rank;
    }
}
