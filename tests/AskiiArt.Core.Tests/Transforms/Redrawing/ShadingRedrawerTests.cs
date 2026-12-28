// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tests.Ramps;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

/// <summary>
/// Shading turned and scaled, in a font where _ and " have their ink at the bottom and the top, [ and ] at the left and
/// the right, and : and # are even, one light and one dark.
/// </summary>
public sealed class ShadingRedrawerTests
{
    private const double CellWidthToHeight = 0.5;

    private static readonly FakeGlyphDensities _font = new(
        new Dictionary<char, double> { [':'] = 0.3, ['#'] = 0.9 },
        new Dictionary<char, GlyphShape>
        {
            ['_'] = ShapeWhere((_, row) => row >= 4),
            ['"'] = ShapeWhere((_, row) => row < 4),
            ['['] = ShapeWhere((column, _) => column < 2),
            [']'] = ShapeWhere((column, _) => column >= 2)
        });

    // As wide as it's tall in this font, and all around, its edges have their ink towards the middle.
    private static readonly string[] _patch =
    [
        "  ________  ",
        "]]########[[",
        "]]########[[",
        "]]########[[",
        "]]########[[",
        "  \"\"\"\"\"\"\"\"  "
    ];

    [Fact]
    public void WithNoTransform_ShadingStaysAsItIs() => Assert.Equal(_patch, Redraw(_patch, 0));

    [Fact]
    public void AnArea_StaysEven_WhicheverWayItsTurned()
    {
        string[] area = [.. Enumerable.Repeat(new string(':', 24), 12)];
        for (var degrees = 0; degrees < 360; degrees += 15)
            Assert.All(Redraw(area, degrees), row => Assert.Equal("", row.Trim().Trim(':')));
    }

    [Fact]
    public void AfterATurn_CharactersAlongTheEdgesStillLeanToTheMiddle() =>
        Assert.Equal(_patch.Select(row => row.TrimEnd()), Redraw(_patch, 90));

    [Fact]
    public void LighterAndDarkerParts_KeepTheirPlaces()
    {
        string[] halves = [.. Enumerable.Repeat("::::::::########", 8)];

        var turned = Redraw(halves, 90);

        Assert.Equal(8, turned.Length);
        Assert.All(turned[..4], row => Assert.Equal(new string(':', 16), row));
        Assert.All(turned[4..], row => Assert.Equal(new string('#', 16), row));
    }

    // Nineteen columns are nine and a half rows, so the last one is half full.
    [Fact]
    public void AnEdgeThatFillsACellPartly_KeepsItsCharacter()
    {
        var turned = Redraw([.. Enumerable.Repeat("::::::::::#########", 4)], 90);

        Assert.Equal(10, turned.Length);
        Assert.Equal("::::::::", turned[0]);
        Assert.Equal("########", turned[^1]);
    }

    [Fact]
    public void ScaledUp_ItCoversAsMuchMore() =>
        Assert.Equal([.. Enumerable.Repeat("::::::::", 4)], Redraw(["::::", "::::"], 0, 2));

    private static string[] Redraw(string[] art, double degrees, double scale = 1)
    {
        var width = art.Max(row => row.Length);
        var from = new CanvasPoint(width / 2.0, art.Length / 2.0);
        var to = degrees == 90 ? new CanvasPoint(art.Length, width * CellWidthToHeight / 2) : from;
        var transform = ArtTransform.Turned(from, to, degrees, scale, CellWidthToHeight);
        var drawn = new ShadingRedrawer(RedrawnArt.Glyphs(art), _font).Redraw(transform);
        return RedrawnArt.Rows([.. drawn.Select(cell => new PlacedCell(cell.Key, Cell.FromGlyph(cell.Value)))])
            .Select((row, index) => degrees == 0 && scale == 1 ? row.PadRight(art[index].Length) : row).ToArray();
    }

    private static GlyphShape ShapeWhere(Func<int, int, bool> inked)
    {
        var parts = new double[GlyphShape.PartCount];
        for (var part = 0; part < parts.Length; part++)
            parts[part] = inked(part % GlyphShape.Columns, part / GlyphShape.Columns) ? 0.9 : 0;

        return new GlyphShape(parts);
    }
}
