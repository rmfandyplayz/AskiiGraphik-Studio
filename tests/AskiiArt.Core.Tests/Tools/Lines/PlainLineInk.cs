// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tests.Ramps;

namespace AskiiArt.Core.Tests.Tools.Lines;

/// <summary>
/// A font whose line characters are inked in plain places: - across the middle, _ along the bottom, ' at the top, | down
/// the middle, and / and \ corner to corner. Others show no ink, so a precise match never picks them.
/// </summary>
internal static class PlainLineInk
{
    public static IGlyphDensityProvider Font { get; } = new FakeGlyphDensities(
        new Dictionary<char, double>(),
        new Dictionary<char, GlyphShape>
        {
            ['-'] = ShapeWhere((column, row) => row is 3 or 4 && column is 1 or 2),
            ['_'] = ShapeWhere((_, row) => row is 6 or 7),
            ['\''] = ShapeWhere((column, row) => row <= 2 && column is 1 or 2),
            ['|'] = ShapeWhere((column, _) => column is 1 or 2),
            ['/'] = ShapeWhere((column, row) => column == (7 - row) / 2),
            ['\\'] = ShapeWhere((column, row) => column == row / 2)
        });

    private static GlyphShape ShapeWhere(Func<int, int, bool> inked)
    {
        var parts = new double[GlyphShape.PartCount];
        for (var row = 0; row < GlyphShape.Rows; row++)
        {
            for (var column = 0; column < GlyphShape.Columns; column++)
                parts[row * GlyphShape.Columns + column] = inked(column, row) ? 1 : 0;
        }

        return new GlyphShape(parts);
    }
}
