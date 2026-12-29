// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;
using AskiiArt.Imaging.Fonts;
using AskiiArt.Imaging.Glyphs;

namespace AskiiArt.Imaging.Tests.Glyphs;

/// <summary>Brush dabs turned by a quarter as the app does it, measured in a real font (ADR 0094).</summary>
public sealed class TurnedShadingTests
{
    // A dab of the Brush with the Fine ramp, which holds line characters, brackets and letters.
    private static readonly string[] _dab =
    [
        "   `,,,`   ",
        "`,;/)?)/;,`",
        ",<vi]u]iv<,",
        ",<vi]u]iv<,",
        "`,;/)?)/;,`",
        "  ``'''``  "
    ];

    [Theory]
    [MemberData(nameof(TestFonts.BundledFamilyNames), MemberType = typeof(TestFonts))]
    public void ARoundDab_StaysRound_AndDarkestInTheMiddle(string familyName)
    {
        using var font = TestFonts.Load(familyName);
        using var meter = new GlyphDensityMeter(font, FixedFallbackFontProvider.None);
        var cell = CellMetrics.Measure(font, 100);
        var cellWidthToHeight = (double)cell.Width / cell.Height;
        PlacedCell[] cells =
        [
            .. _dab.SelectMany((row, y) => row.Select((glyph, x) => (x, y, glyph)))
                .Where(entry => entry.glyph != ' ')
                .Select(entry => new PlacedCell(new CellPoint(entry.x, entry.y), Cell.FromGlyph(new Rune(entry.glyph))))
        ];
        var middle = new CanvasPoint(5.5, 3);
        var transform = ArtTransform.Of(new CellOrientation(false, 1), 0, middle, middle, cellWidthToHeight);

        var turned = new ArtRedrawer(cellWidthToHeight, meter, CharacterSet.Ascii, GlyphTwins.All)
            .Redraw(cells, transform, isTextUpright: true);

        var (oldAcross, oldDown) = SpreadOf(cells, meter, cellWidthToHeight);
        var (across, down) = SpreadOf(turned, meter, cellWidthToHeight);
        Assert.Equal(oldDown, across, 0.15);
        Assert.Equal(oldAcross, down, 0.15);

        // Every row gets darker towards the middle and lighter after it, but for the small steps between characters.
        var rows = turned.GroupBy(placed => placed.Point.Y).OrderBy(row => row.Key)
            .Select(row => row.Sum(placed => meter.GetDensity(placed.Cell.Glyph))).ToArray();
        var darkest = Array.IndexOf(rows, rows.Max());
        Assert.InRange(darkest, 1, rows.Length - 2);
        Assert.Equal(rows[..darkest].Order(), rows[..darkest]);
        Assert.Equal(rows[(darkest + 1)..].OrderDescending(), rows[(darkest + 1)..]);
    }

    // How far the ink lies from its middle, across and down, in heights of a cell.
    private static (double Across, double Down) SpreadOf(IEnumerable<PlacedCell> cells, GlyphDensityMeter meter,
        double cellWidthToHeight)
    {
        List<(double X, double Y, double Ink)> spots =
        [
            .. cells.SelectMany(cell => meter.GetShape(cell.Cell.Glyph).Parts.ToArray().Select((ink, part) => (
                (cell.Point.X + (part % GlyphShape.Columns + 0.5) / GlyphShape.Columns) * cellWidthToHeight,
                cell.Point.Y + (part / GlyphShape.Columns + 0.5) / GlyphShape.Rows,
                ink)))
        ];
        var total = spots.Sum(spot => spot.Ink);
        return (SpreadAlong(spot => spot.X), SpreadAlong(spot => spot.Y));

        double SpreadAlong(Func<(double X, double Y, double Ink), double> place)
        {
            var middle = spots.Sum(spot => place(spot) * spot.Ink) / total;
            return Math.Sqrt(spots.Sum(spot => Math.Pow(place(spot) - middle, 2) * spot.Ink) / total);
        }
    }
}
