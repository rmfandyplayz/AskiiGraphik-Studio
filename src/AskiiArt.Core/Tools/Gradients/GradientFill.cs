// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Buffers;
using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Ramps;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>How a gradient is drawn, apart from its line and nodes.</summary>
/// <param name="Ramp">The characters it goes through between its nodes'.</param>
/// <param name="Parts">What it applies to.</param>
/// <param name="FadesToEmpty">
/// Whether a low density fades to an empty cell, as the ramp's level 0 is, rather than to the art already there.
/// </param>
/// <param name="DithersAnsi">
/// Whether an ANSI document's colours are mixed cell by cell, rather than change halfway.
/// </param>
/// <param name="ColorMode">The document's colour mode, which its nodes' colours are converted to.</param>
/// <param name="Foreground">The colour of its characters while it doesn't apply to text colours.</param>
/// <param name="Background">
/// The colour behind its characters while it doesn't apply to backgrounds. While it's unset, cells keep their own.
/// </param>
/// <param name="CellWidthToHeight">A cell's width divided by its height, which sets how the line looks.</param>
internal sealed record GradientLook(
    Ramp Ramp,
    GradientParts Parts,
    bool FadesToEmpty,
    bool DithersAnsi,
    ColorMode ColorMode,
    CellColor Foreground,
    CellColor Background,
    double CellWidthToHeight);

/// <summary>
/// Draws a gradient over the selected cells of the active layer, or over all of them when nothing is selected
/// (ADRs 0084 and 0085). It's redrawn while it's edited, over up to every cell of the canvas, so it makes the cell
/// edits itself rather than through a <see cref="CellEditBuilder"/>, which looks each one up.
/// </summary>
internal sealed class GradientFill
{
    private readonly Layer _layer;
    private readonly GradientSampler _sampler;
    private readonly GradientLook _look;
    private readonly IGlyphDensityProvider _densities;
    private readonly Dictionary<Rune, int> _levels = [];
    private readonly GradientColors? _foregrounds;
    private readonly GradientColors? _backgrounds;

    private GradientFill(Layer layer, Gradient gradient, GradientLook look, IGlyphDensityProvider densities)
    {
        _layer = layer;
        _sampler = new GradientSampler(gradient, look.Ramp, densities);
        _look = look;
        _densities = densities;
        if (look.Parts.Foreground)
            _foregrounds = ColorsOf(gradient, values => values.Foreground, look);

        if (look.Parts.Background)
            _backgrounds = ColorsOf(gradient, values => values.Background, look);
    }

    /// <summary>The step that draws the gradient, or null when no cell would change.</summary>
    public static CellEditCommand? Create(EditingSession session, Gradient gradient, GradientLook look,
        IGlyphDensityProvider densities)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(gradient);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(densities);

        var layer = session.ActiveLayer;
        var fill = new GradientFill(layer, gradient, look, densities);

        // The cells that change are only known at the end, so they're gathered in a borrowed array first.
        var edits = ArrayPool<CellEdit>.Shared.Rent(layer.Size.CellCount);
        try
        {
            var count = fill.Collect(gradient, session, edits);
            if (count == 0)
                return null;

            return new CellEditCommand(layer.Id, edits.AsSpan(0, count).ToArray(), UndoStepNames.Gradient);
        }
        finally
        {
            ArrayPool<CellEdit>.Shared.Return(edits);
        }
    }

    // Two RGB colours are blended, so in an RGB document only no colour is ever mixed cell by cell, and it always is.
    private static GradientColors ColorsOf(Gradient gradient, Func<GradientNodeValues, CellColor> colorOf,
        GradientLook look)
    {
        CellColor[] nodes = [.. gradient.Nodes.Select(node => look.ColorMode.Convert(colorOf(node.Values)))];
        return new GradientColors(nodes, dithers: look.ColorMode == ColorMode.Rgb || look.DithersAnsi);
    }

    // In the order of the cells' indexes, as a cell edit command needs them.
    private int Collect(Gradient gradient, EditingSession session, CellEdit[] edits)
    {
        var (atOrigin, perColumn, perRow) = gradient.Along(_look.CellWidthToHeight);
        var count = 0;
        for (var y = 0; y < _layer.Size.Height; y++)
        {
            var atRow = atOrigin + (y + 0.5) * perRow;
            if (session.Selection.IsEmpty)
            {
                CollectRun(y, 0, _layer.Size.Width, atRow, perColumn, edits, ref count);
                continue;
            }

            // The selection can reach off the canvas once its cells have been moved there.
            foreach (var (column, length) in session.Selection.Mask.RunsInRow(y))
            {
                var left = Math.Max(0, column);
                var right = Math.Min(_layer.Size.Width, column + length);
                CollectRun(y, left, right, atRow, perColumn, edits, ref count);
            }
        }

        return count;
    }

    private void CollectRun(int y, int left, int right, double atRow, double perColumn, CellEdit[] edits,
        ref int count)
    {
        var row = _layer.GetRow(y);
        var rowIndex = y * _layer.Size.Width;
        for (var x = left; x < right; x++)
        {
            var cell = row[x];
            var place = _sampler.PlaceAt(atRow + (x + 0.5) * perColumn);
            var changed = Draw(cell, place, DitherPattern.ThresholdAt(x, y));
            if (changed == cell)
                continue;

            edits[count] = new CellEdit(rowIndex + x, cell, changed);
            count++;
        }
    }

    // The text's colour and the background go by the same threshold, so where both are mixed cell by cell, a cell has
    // both from the same node, and they go together as the user chose them.
    private Cell Draw(in Cell cell, in GradientPlace place, double threshold)
    {
        var foreground = _foregrounds?.At(place, threshold);
        var drawn = cell;
        if (_look.Parts.Text)
            drawn = DrawText(cell, _sampler.At(place), foreground ?? _look.Foreground);
        else if (cell.HasGlyph && foreground is { IsUnset: false } color)
            drawn = cell.WithForeground(color);

        if (_backgrounds is null)
            return drawn;

        var background = _backgrounds.At(place, threshold);
        return background.IsUnset ? drawn : drawn.WithBackground(background);
    }

    // With density, the cell is as far from what it fades to towards the gradient's character as the density says,
    // counted in the ramp's levels, so what's in between comes from the ramp.
    private Cell DrawText(in Cell cell, in GradientSample sample, CellColor foreground)
    {
        if (!_look.Parts.Density)
            return Put(cell, sample.Glyph, foreground);

        var fadedLevel = _look.FadesToEmpty ? 0 : LevelOf(cell);
        var level = (int)Math.Round(double.Lerp(fadedLevel, sample.Level, sample.Density),
            MidpointRounding.AwayFromZero);
        var isFaded = fadedLevel == sample.Level ? sample.Density < 0.5 : level == fadedLevel;
        if (isFaded)
            return Fade(cell, foreground);

        return Put(cell, level == sample.Level ? sample.Glyph : _look.Ramp.Glyphs[level - 1], foreground);
    }

    // Where the art shows, it keeps its own colour.
    private Cell Fade(in Cell cell, CellColor foreground)
    {
        if (!_look.FadesToEmpty)
            return cell;

        // A ramp can have a space for its level 0, which hides the layers below as an empty cell doesn't.
        if (_look.Ramp.GlyphOf(0) is { } space)
            return Put(cell, space, foreground);

        return cell.WithoutGlyph();
    }

    // As typing puts a character: with no background chosen, the cell keeps its own. The gradient's own backgrounds take
    // the place of the chosen one.
    private Cell Put(in Cell cell, Rune glyph, CellColor foreground)
    {
        var background = cell.Background;
        if (!_look.Parts.Background && !_look.Background.IsUnset)
            background = _look.Background;

        return Cell.FromGlyph(glyph, foreground, background);
    }

    // Looking up how dark a character is measures every character of the ramp, so it's done once for each.
    private int LevelOf(in Cell cell)
    {
        if (!cell.HasGlyph)
            return 0;

        if (_levels.TryGetValue(cell.Glyph, out var known))
            return known;

        var level = _look.Ramp.NearestLevel(cell.Glyph, _densities);
        _levels.Add(cell.Glyph, level);
        return level;
    }
}
