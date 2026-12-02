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
/// <param name="AppliesDensity">Whether its nodes' densities count.</param>
/// <param name="FadesToEmpty">
/// Whether a low density fades to an empty cell, as the ramp's level 0 is, rather than to the art already there.
/// </param>
/// <param name="Foreground">The colour of its characters.</param>
/// <param name="Background">The colour behind its characters. While it's unset, cells keep their own.</param>
/// <param name="CellWidthToHeight">A cell's width divided by its height, which sets how the line looks.</param>
internal sealed record GradientLook(
    Ramp Ramp,
    bool AppliesDensity,
    bool FadesToEmpty,
    CellColor Foreground,
    CellColor Background,
    double CellWidthToHeight);

/// <summary>
/// Draws a gradient over the selected cells of the active layer, or over all of them when nothing is selected
/// (ADR 0084). It's redrawn while it's edited, over up to every cell of the canvas, so it makes the cell edits itself
/// rather than through a <see cref="CellEditBuilder"/>, which looks each one up.
/// </summary>
internal sealed class GradientFill
{
    private readonly Layer _layer;
    private readonly GradientSampler _sampler;
    private readonly GradientLook _look;
    private readonly IGlyphDensityProvider _densities;
    private readonly Dictionary<Rune, int> _levels = [];

    private GradientFill(Layer layer, Gradient gradient, GradientLook look, IGlyphDensityProvider densities)
    {
        _layer = layer;
        _sampler = new GradientSampler(gradient, look.Ramp, densities);
        _look = look;
        _densities = densities;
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
            var changed = Draw(cell, _sampler.At(atRow + (x + 0.5) * perColumn));
            if (changed == cell)
                continue;

            edits[count] = new CellEdit(rowIndex + x, cell, changed);
            count++;
        }
    }

    // With density, the cell is as far from what it fades to towards the gradient's character as the density says,
    // counted in the ramp's levels, so what's in between comes from the ramp.
    private Cell Draw(in Cell cell, in GradientSample sample)
    {
        if (!_look.AppliesDensity)
            return Put(cell, sample.Glyph);

        var fadedLevel = _look.FadesToEmpty ? 0 : LevelOf(cell);
        var level = (int)Math.Round(double.Lerp(fadedLevel, sample.Level, sample.Density),
            MidpointRounding.AwayFromZero);
        var isFaded = fadedLevel == sample.Level ? sample.Density < 0.5 : level == fadedLevel;
        if (isFaded)
            return Fade(cell);

        return Put(cell, level == sample.Level ? sample.Glyph : _look.Ramp.Glyphs[level - 1]);
    }

    private Cell Fade(in Cell cell)
    {
        if (!_look.FadesToEmpty)
            return cell;

        // A ramp can have a space for its level 0, which hides the layers below as an empty cell doesn't.
        if (_look.Ramp.GlyphOf(0) is { } space)
            return Put(cell, space);

        return cell.WithoutGlyph();
    }

    // In the colours, as typing puts a character: with no background chosen, the cell keeps its own.
    private Cell Put(in Cell cell, Rune glyph)
    {
        var background = _look.Background.IsUnset ? cell.Background : _look.Background;
        return Cell.FromGlyph(glyph, _look.Foreground, background);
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
