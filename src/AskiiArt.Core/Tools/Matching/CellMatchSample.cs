// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Compositing;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Selection;

namespace AskiiArt.Core.Tools.Matching;

/// <summary>
/// What a click compares cells by, for every cell of the canvas, taken once when it starts (ADR 0063), so a drag that
/// changes the tolerance only compares again and spreads. The Magic Wand and Fill use it (ADR 0088). Read it on the UI
/// thread.
/// </summary>
internal sealed class CellMatchSample
{
    // A colour key for a cell with no colour to compare: no background, or a text colour left as the default.
    private const int Unset = -1;

    // A glyph or text colour key for a blank cell, empty or holding a space, whose text colour doesn't show.
    private const int NoInk = -2;

    private static readonly Rune _space = new(' ');

    private readonly CellMatch _match;
    private readonly int[] _keys;
    private readonly float[] _lightness;
    private bool[] _matches = [];
    private bool[] _visited = [];

    private CellMatchSample(CanvasSize canvasSize, CellMatch match, int[] keys, float[] lightness)
    {
        CanvasSize = canvasSize;
        _match = match;
        _keys = keys;
        _lightness = lightness;
    }

    /// <summary>The size of the canvas the sample was taken from.</summary>
    public CanvasSize CanvasSize { get; }

    /// <summary>
    /// Takes a sample of <paramref name="session"/>'s active layer, or of its visible layers together, for comparing
    /// cells by <paramref name="match"/>. Glyphs' lightness comes from <paramref name="densities"/>.
    /// </summary>
    public static CellMatchSample Take(EditingSession session, bool samplesVisibleLayers, CellMatch match,
        IGlyphDensityProvider densities)
    {
        var canvasSize = session.Document.CanvasSize;
        var width = canvasSize.Width;
        var keys = match == CellMatch.Lightness ? [] : new int[canvasSize.CellCount];
        var lightness = match == CellMatch.Lightness ? new float[canvasSize.CellCount] : [];

        var looks = match == CellMatch.SameCell ? new Dictionary<Cell, int>() : [];

        // A row at a time, so the sample never holds a copy of every cell.
        var row = new Cell[width];
        for (var y = 0; y < canvasSize.Height; y++)
        {
            var rowRect = new CellRect(0, y, width, 1);
            if (samplesVisibleLayers)
                Compositor.CompositeRegion(session.Document.ActiveFrame, rowRect, row);
            else
                session.ActiveLayer.CopyCells(rowRect, row);

            var rowStart = y * width;
            for (var x = 0; x < width; x++)
            {
                var cell = row[x];
                switch (match)
                {
                    case CellMatch.SameCell:
                        keys[rowStart + x] = KeyOf(cell, looks);
                        break;
                    case CellMatch.Lightness:
                        lightness[rowStart + x] = HasInk(cell) ? (float)densities.GetDensity(cell.Glyph) : 0;
                        break;
                    case CellMatch.TextColor:
                        keys[rowStart + x] = HasInk(cell) ? KeyOf(cell.Foreground) : NoInk;
                        break;
                    case CellMatch.BackgroundColor:
                        keys[rowStart + x] = KeyOf(cell.Background);
                        break;
                    default:
                        keys[rowStart + x] = HasInk(cell) ? cell.Glyph.Value : NoInk;
                        break;
                }
            }
        }

        return new CellMatchSample(canvasSize, match, keys, lightness);
    }

    /// <summary>
    /// The cells that match the one at <paramref name="seed"/> within <paramref name="tolerance"/> percent: only those
    /// joined to it along their sides when <paramref name="isContiguous"/>, otherwise every one. With
    /// <paramref name="area"/>, only cells in it count, so none are joined through cells outside it.
    /// </summary>
    public SelectionMask Select(CellPoint seed, int tolerance, bool isContiguous, SelectionMask? area = null)
    {
        var width = CanvasSize.Width;
        var count = width * CanvasSize.Height;
        if (_matches.Length < count)
            _matches = new bool[count];

        var matches = _matches.AsSpan(0, count);
        FindMatches(seed.Y * width + seed.X, tolerance, matches);
        if (area is not null)
            KeepWithin(area, matches);

        var builder = new SelectionMaskBuilder(CanvasSize);
        if (isContiguous)
            Spread(seed, matches, builder);
        else
            AddAll(matches, builder);

        return builder.Build();
    }

    // A space and an empty cell both leave their cell blank.
    private static bool HasInk(Cell cell) => cell.HasGlyph && cell.Glyph != _space;

    // A number for how the cell looks, the same for every cell that looks the same.
    private static int KeyOf(Cell cell, Dictionary<Cell, int> looks)
    {
        var look = HasInk(cell) ? cell : Cell.FromBackground(cell.Background);
        if (looks.TryGetValue(look, out var known))
            return known;

        var key = looks.Count;
        looks.Add(look, key);
        return key;
    }

    private static int KeyOf(CellColor color)
    {
        if (color.IsUnset)
            return Unset;

        if (!color.TryGetRgb(out var rgb) && color.TryGetAnsi(out var ansi))
            rgb = AnsiPalette.Vga[ansi];

        return rgb.Red << 16 | rgb.Green << 8 | rgb.Blue;
    }

    private void FindMatches(int seedIndex, int tolerance, Span<bool> matches)
    {
        var share = Math.Clamp(tolerance, 0, 100) / 100.0;
        if (_match == CellMatch.Lightness)
        {
            // A hair over the share, so lightnesses that differ by exactly the tolerance match despite rounding.
            var seedLightness = _lightness[seedIndex];
            var reachOfLightness = (float)share + 1e-5f;
            for (var index = 0; index < matches.Length; index++)
                matches[index] = Math.Abs(_lightness[index] - seedLightness) <= reachOfLightness;

            return;
        }

        var seedKey = _keys[seedIndex];
        if (_match is CellMatch.SameCell or CellMatch.Glyph || seedKey < 0)
        {
            for (var index = 0; index < matches.Length; index++)
                matches[index] = _keys[index] == seedKey;

            return;
        }

        var reach = (int)Math.Round(share * byte.MaxValue);
        for (var index = 0; index < matches.Length; index++)
            matches[index] = _keys[index] >= 0 && IsWithin(_keys[index], seedKey, reach);
    }

    // Each of red, green and blue differs by at most the reach.
    private static bool IsWithin(int key, int seedKey, int reach) =>
        Math.Abs((key >> 16) - (seedKey >> 16)) <= reach
        && Math.Abs((key >> 8 & 0xFF) - (seedKey >> 8 & 0xFF)) <= reach
        && Math.Abs((key & 0xFF) - (seedKey & 0xFF)) <= reach;

    private void KeepWithin(SelectionMask area, Span<bool> matches)
    {
        var width = CanvasSize.Width;
        for (var row = 0; row < CanvasSize.Height; row++)
        {
            var cells = matches.Slice(row * width, width);
            var next = 0;

            // The selection can reach off the canvas once its cells have been moved there.
            foreach (var (column, length) in area.RunsInRow(row))
            {
                cells[next..Math.Clamp(column, next, width)].Clear();
                next = Math.Clamp(column + length, next, width);
            }

            cells[next..].Clear();
        }
    }

    private void AddAll(ReadOnlySpan<bool> matches, SelectionMaskBuilder builder)
    {
        var width = CanvasSize.Width;
        for (var row = 0; row < CanvasSize.Height; row++)
        {
            var cells = matches.Slice(row * width, width);
            var column = 0;
            while (column < width)
            {
                if (!cells[column])
                {
                    column++;
                    continue;
                }

                var start = column;
                while (column < width && cells[column])
                    column++;

                builder.AddRun(row, start, column - start);
            }
        }
    }

    // A scanline fill: each run of matching cells is added whole, and the rows above and below are searched along it
    // for runs to add next. Cells meet only along their sides.
    private void Spread(CellPoint seed, ReadOnlySpan<bool> matches, SelectionMaskBuilder builder)
    {
        var width = CanvasSize.Width;
        var height = CanvasSize.Height;
        if (_visited.Length < matches.Length)
            _visited = new bool[matches.Length];

        var visited = _visited.AsSpan(0, matches.Length);
        visited.Clear();
        var pending = new Stack<CellPoint>();
        pending.Push(seed);
        while (pending.TryPop(out var point))
        {
            var rowStart = point.Y * width;
            if (visited[rowStart + point.X] || !matches[rowStart + point.X])
                continue;

            var left = point.X;
            while (left > 0 && matches[rowStart + left - 1] && !visited[rowStart + left - 1])
                left--;

            var right = point.X;
            while (right < width - 1 && matches[rowStart + right + 1] && !visited[rowStart + right + 1])
                right++;

            visited.Slice(rowStart + left, right - left + 1).Fill(true);
            builder.AddRun(point.Y, left, right - left + 1);
            if (point.Y > 0)
                PushRuns(matches, visited, point.Y - 1, left, right, pending);

            if (point.Y < height - 1)
                PushRuns(matches, visited, point.Y + 1, left, right, pending);
        }
    }

    // Pushes the first cell of each run of matching cells not yet added in the row, between the columns.
    private void PushRuns(ReadOnlySpan<bool> matches, ReadOnlySpan<bool> visited, int row, int left, int right,
        Stack<CellPoint> pending)
    {
        var rowStart = row * CanvasSize.Width;
        var isInRun = false;
        for (var column = left; column <= right; column++)
        {
            var isOpen = matches[rowStart + column] && !visited[rowStart + column];
            if (isOpen && !isInRun)
                pending.Push(new CellPoint(column, row));

            isInRun = isOpen;
        }
    }
}
