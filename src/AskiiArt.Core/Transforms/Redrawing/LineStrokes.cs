// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Lines;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>Which way a stroke runs.</summary>
internal enum StrokeKind
{
    Flat,
    Upright,
    Slanted,

    /// <summary>A dot, a quote or an arrowhead: something lines meet at rather than a line.</summary>
    Point
}

/// <summary>A straight stroke of a character, from its cell's top left, in cells.</summary>
internal readonly record struct GlyphStroke(StrokeKind Kind, CanvasPoint From, CanvasPoint To);

/// <summary>How a character reads as part of a line drawing.</summary>
/// <param name="Strokes">Its strokes. A polyline's strokes follow on from each other.</param>
/// <param name="Weight">The weight of a box-drawing character's lines, or none for ASCII.</param>
/// <param name="IsJunction">Whether it's drawn to be where lines meet, as <c>+</c> and <c>┌</c> are.</param>
internal sealed record LineReading(GlyphStroke[] Strokes, LineWeight Weight, bool IsJunction);

/// <summary>
/// The strokes line characters are drawn with. They're idealized: carried to the cell's sides and corners, so that the
/// strokes of characters that make one line touch, whatever the font.
/// </summary>
internal static class LineStrokes
{
    private static readonly CanvasPoint _middle = new(0.5, 0.5);
    private static readonly Dictionary<Rune, LineReading> _readings = ReadAll();

    /// <summary>How <paramref name="glyph"/> reads as part of a line, or null when it isn't a line character.</summary>
    public static LineReading? Find(Rune glyph) => _readings.GetValueOrDefault(glyph);

    /// <summary>
    /// Whether <paramref name="glyph"/> is a plain stroke or a box-drawing character, which nearly always draws a line.
    /// Dots, quotes, brackets and arrowheads can be part of one too, but shade as often.
    /// </summary>
    public static bool IsStroke(Rune glyph) =>
        glyph.Value is '-' or '_' or '|' or '/' or '\\' or '+' or (>= 0x2500 and <= 0x257F);

    private static Dictionary<Rune, LineReading> ReadAll()
    {
        var readings = new Dictionary<Rune, LineReading>();
        Add('-', Line(StrokeKind.Flat, 0, 0.5, 1, 0.5));
        Add('_', Line(StrokeKind.Flat, 0, 1, 1, 1));
        Add('‾', Line(StrokeKind.Flat, 0, 0, 1, 0));
        Add('"', Line(StrokeKind.Flat, 0, 0.2, 1, 0.2));
        Add('|', Line(StrokeKind.Upright, 0.5, 0, 0.5, 1));
        Add('/', Line(StrokeKind.Slanted, 0, 1, 1, 0));
        Add('\\', Line(StrokeKind.Slanted, 0, 0, 1, 1));
        Add('╱', Line(StrokeKind.Slanted, 0, 1, 1, 0));
        Add('╲', Line(StrokeKind.Slanted, 0, 0, 1, 1));
        Add('(', Line(StrokeKind.Slanted, 0.8, 0, 0.3, 0.5), Line(StrokeKind.Slanted, 0.3, 0.5, 0.8, 1));
        Add(')', Line(StrokeKind.Slanted, 0.2, 0, 0.7, 0.5), Line(StrokeKind.Slanted, 0.7, 0.5, 0.2, 1));
        Add('.', Line(StrokeKind.Point, 0.5, 0.8, 0.5, 0.8));
        Add(',', Line(StrokeKind.Point, 0.5, 0.85, 0.5, 0.85));
        Add('\'', Line(StrokeKind.Point, 0.5, 0.2, 0.5, 0.2));
        Add('`', Line(StrokeKind.Point, 0.5, 0.2, 0.5, 0.2));
        foreach (var arrowhead in "<>^v")
            Add(arrowhead, Line(StrokeKind.Point, 0.5, 0.5, 0.5, 0.5));

        for (var value = 0x2500; value <= 0x257F; value++)
        {
            var glyph = new Rune(value);
            if (LineJoins.TryGetArms(glyph, out var arms))
                readings.Add(glyph, OfArms(arms, arms.Heaviest));
        }

        _ = LineJoins.TryGetArms(new Rune('+'), out var cross);
        readings.Add(new Rune('+'), OfArms(cross, LineWeight.None));
        return readings;

        void Add(char character, params GlyphStroke[] strokes) =>
            readings.Add(new Rune(character), new LineReading(strokes, LineWeight.None, IsJunction: false));
    }

    private static GlyphStroke Line(StrokeKind kind, double fromX, double fromY, double toX, double toY) =>
        new(kind, new CanvasPoint(fromX, fromY), new CanvasPoint(toX, toY));

    // A straight line across or down is one stroke. Anything else has a stroke for each arm, from the middle.
    private static LineReading OfArms(LineArms arms, LineWeight weight)
    {
        if (!arms.HasUpright && arms.Left != LineWeight.None && arms.Right != LineWeight.None)
            return new LineReading([Line(StrokeKind.Flat, 0, 0.5, 1, 0.5)], weight, IsJunction: false);

        if (!arms.HasAcross && arms.Up != LineWeight.None && arms.Down != LineWeight.None)
            return new LineReading([Line(StrokeKind.Upright, 0.5, 0, 0.5, 1)], weight, IsJunction: false);

        List<GlyphStroke> strokes = [];
        if (arms.Up != LineWeight.None)
            strokes.Add(new GlyphStroke(StrokeKind.Upright, _middle, new CanvasPoint(0.5, 0)));

        if (arms.Right != LineWeight.None)
            strokes.Add(new GlyphStroke(StrokeKind.Flat, _middle, new CanvasPoint(1, 0.5)));

        if (arms.Down != LineWeight.None)
            strokes.Add(new GlyphStroke(StrokeKind.Upright, _middle, new CanvasPoint(0.5, 1)));

        if (arms.Left != LineWeight.None)
            strokes.Add(new GlyphStroke(StrokeKind.Flat, _middle, new CanvasPoint(0, 0.5)));

        return new LineReading([.. strokes], weight, IsJunction: true);
    }
}
