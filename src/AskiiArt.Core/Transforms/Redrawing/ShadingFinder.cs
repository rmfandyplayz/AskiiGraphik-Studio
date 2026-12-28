// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// Finds the shading in some art: patches of characters that fill their cells side by side and above each other. Ramps
/// are full of line characters, and a faint patch may have nothing else, so a character is judged by the patch it's in.
/// </summary>
/// <param name="glyphs">The art's characters, without spaces and text.</param>
internal sealed class ShadingFinder(Dictionary<CellPoint, Rune> glyphs)
{
    // The least share of a patch's characters that shade for sure. A patch with less is lines drawn close together,
    // such as bricks.
    private const double LeastTones = 0.25;

    // How many strokes in a row make a line beside shading, such as the side of a filled box.
    private const int Run = 3;

    private static readonly (int X, int Y)[] _around =
        [(-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1)];

    /// <summary>The cells that hold shading.</summary>
    public HashSet<CellPoint> Find()
    {
        var shading = new HashSet<CellPoint>();
        foreach (var patch in FindPatches())
        {
            if (patch.Count(IsTone) < LeastTones * patch.Count)
                continue;

            shading.UnionWith(patch.Where(cell => !IsAlongLine(cell)));
        }

        // A character that sticks out of a patch, with nothing else around it, is the patch's too.
        CellPoint[] stickingOut =
        [
            .. glyphs.Keys.Where(cell => !shading.Contains(cell) && !IsAlongLine(cell) && IsOnlyBeside(cell, shading))
        ];
        shading.UnionWith(stickingOut);
        return shading;
    }

    // Whether a character shades rather than draws a line: no stroke, as dots and # aren't, or a stroke with the same one
    // on every side of it, as in an area filled with dashes.
    private bool IsTone(CellPoint cell)
    {
        return !LineStrokes.IsStroke(glyphs[cell]) ||
               (HoldsSame(cell, new CellPoint(1, 0)) && HoldsSame(cell, new CellPoint(-1, 0)) &&
                HoldsSame(cell, new CellPoint(0, 1)) && HoldsSame(cell, new CellPoint(0, -1)));
    }

    // The cells of every two by two that's full, in one patch where they share a cell.
    private List<HashSet<CellPoint>> FindPatches()
    {
        var full = glyphs.Keys.Where(corner => Square(corner).All(glyphs.ContainsKey)).ToHashSet();
        var patches = new List<HashSet<CellPoint>>();
        var seen = new HashSet<CellPoint>();
        foreach (var start in full)
        {
            if (!seen.Add(start))
                continue;

            var patch = new HashSet<CellPoint>();
            var corners = new Stack<CellPoint>([start]);
            while (corners.TryPop(out var corner))
            {
                patch.UnionWith(Square(corner));
                foreach (var (x, y) in _around)
                {
                    var next = new CellPoint(corner.X + x, corner.Y + y);
                    if (full.Contains(next) && seen.Add(next))
                        corners.Push(next);
                }
            }

            patches.Add(patch);
        }

        return patches;
    }

    private static CellPoint[] Square(CellPoint corner) =>
    [
        corner, corner with { X = corner.X + 1 }, corner with { Y = corner.Y + 1 },
        new(corner.X + 1, corner.Y + 1)
    ];

    private bool IsOnlyBeside(CellPoint cell, HashSet<CellPoint> shading)
    {
        var beside = _around.Select(way => new CellPoint(cell.X + way.X, cell.Y + way.Y)).Where(glyphs.ContainsKey)
            .ToList();
        return beside.Count > 0 && beside.TrueForAll(shading.Contains);
    }

    // Whether a character is part of a line that shading lies beside: a run of the same stroke, none beside it, that
    // ends where lines do, or a side of a filled shape.
    private bool IsAlongLine(CellPoint cell)
    {
        return glyphs[cell].Value switch
        {
            '-' or '_' or '─' or '━' or '═' => IsLine(new CellPoint(1, 0), new CellPoint(0, 1)),
            '|' or '│' or '┃' or '║' => IsLine(new CellPoint(0, 1), new CellPoint(1, 0)),
            '/' or '╱' => IsLine(new CellPoint(-1, 1), new CellPoint(1, 0)),
            '\\' or '╲' => IsLine(new CellPoint(1, 1), new CellPoint(1, 0)),
            _ => IsCorner(cell)
        };

        bool IsLine(CellPoint along, CellPoint across)
        {
            // Checked first, since an area of one character is all long runs.
            if (HoldsSame(cell, across) || HoldsSame(cell, Opposite(across)))
                return false;

            var run = FindRun(cell, along);
            if (run.Count < Run || run.Exists(point => HoldsSame(point, across) || HoldsSame(point, Opposite(across))))
                return false;

            return (IsLineEnd(run[0], Opposite(along)) && IsLineEnd(run[^1], along)) || (along.Y != 0 && IsSide(run));
        }
    }

    // The cells that hold the same character as this one without a gap, from the first to the last along the way given.
    private List<CellPoint> FindRun(CellPoint cell, CellPoint along)
    {
        var first = cell;
        while (HoldsSame(first, Opposite(along)))
            first = first.Offset(Opposite(along));

        List<CellPoint> run = [first];
        while (HoldsSame(run[^1], along))
            run.Add(run[^1].Offset(along));

        return run;
    }

    private bool HoldsSame(CellPoint cell, CellPoint way) =>
        glyphs.TryGetValue(cell.Offset(way), out var other) && other == glyphs[cell];

    private static CellPoint Opposite(CellPoint way) => new(-way.X, -way.Y);

    // Whether a run going down is all of a filled shape's left or right side: with nothing beside it there, above it or
    // below it.
    private bool IsSide(List<CellPoint> run)
    {
        return IsClear(run[0], -1) && IsClear(run[^1], 1) &&
               (run.TrueForAll(cell => !glyphs.ContainsKey(cell with { X = cell.X - 1 })) ||
                run.TrueForAll(cell => !glyphs.ContainsKey(cell with { X = cell.X + 1 })));

        bool IsClear(CellPoint end, int down) =>
            !Enumerable.Range(end.X - 1, 3).Any(x => glyphs.ContainsKey(new CellPoint(x, end.Y + down)));
    }

    // Whether a run of strokes ends as a line does: going on as another stroke or around a corner, or in the open, with
    // a stroke that meets it there or with nothing around it. The rim of a patch has more of the patch around it.
    private bool IsLineEnd(CellPoint end, CellPoint onward)
    {
        var next = end.Offset(onward);
        if (glyphs.TryGetValue(next, out var following))
            return LineStrokes.IsStroke(following) || IsCorner(next);

        var isOpen = true;
        foreach (var (x, y) in _around)
        {
            if (!glyphs.TryGetValue(new CellPoint(end.X + x, end.Y + y), out var other) || other == glyphs[end])
                continue;

            if (Meets(other, x, y))
                return true;

            isOpen = false;
        }

        return isOpen;
    }

    // Whether a stroke that lies this way from the end of a line leads to it.
    private static bool Meets(Rune glyph, int x, int y) => glyph.Value switch
    {
        '/' or '╱' => x != y,
        '\\' or '╲' => x != -y,
        '+' => false,
        _ => LineStrokes.IsStroke(glyph)
    };

    private bool IsCorner(CellPoint cell)
    {
        if (!glyphs.TryGetValue(cell, out var glyph))
            return false;

        if (LineStrokes.Find(glyph) is { IsJunction: true })
            return HasStrokeAcross() && HasStrokeUpright();

        return glyph.Value is '.' or '\'' or ',' or '`' && HasStrokeAcross() && HasStrokeUpright();

        bool HasStrokeAcross() => Is(-1, 0, "-_─━═") || Is(1, 0, "-_─━═");

        bool HasStrokeUpright() => Is(0, -1, "|│┃║") || Is(0, 1, "|│┃║");

        bool Is(int x, int y, string strokes) =>
            glyphs.TryGetValue(new CellPoint(cell.X + x, cell.Y + y), out var other) &&
            strokes.Contains(other.ToString(), StringComparison.Ordinal);
    }
}
