// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Tools.Lines;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>Straight pieces between nodes, which it follows into whole lines.</summary>
internal sealed class LineGraph
{
    private readonly List<Piece> _pieces = [];
    private readonly Dictionary<int, List<int>> _piecesAt = [];
    private HashSet<int> _lowNodes = [];

    /// <summary>
    /// Adds a piece of <paramref name="glyph"/>, unless there's already one between the two nodes.
    /// </summary>
    public void Add(int from, int to, LineWeight weight, Rune glyph)
    {
        if (PiecesAt(from).Any(index => _pieces[index].Other(from) == to))
            return;

        _pieces.Add(new Piece(from, to, weight, glyph));
        PiecesAt(from).Add(_pieces.Count - 1);
        PiecesAt(to).Add(_pieces.Count - 1);
    }

    /// <summary>Whether no piece ends at <paramref name="node"/>.</summary>
    public bool IsEmptyAt(int node) => PiecesAt(node).Count == 0;

    /// <summary>
    /// The pieces as lines, each piece in one: a line goes on through a node where just two pieces of one weight meet,
    /// and ends anywhere else.
    /// </summary>
    public IEnumerable<ArtLine> Lines()
    {
        _lowNodes = FindLowNodes();
        var used = new bool[_pieces.Count];
        foreach (var node in _piecesAt.Keys.Where(node => !GoesOnThrough(node)).Order())
        {
            foreach (var first in PiecesAt(node))
            {
                if (!used[first])
                    yield return Follow(node, first, used);
            }
        }

        for (var piece = 0; piece < _pieces.Count; piece++)
        {
            if (!used[piece])
                yield return Follow(_pieces[piece].From, piece, used);
        }
    }

    // The nodes of drawings whose flat lines are all _, with no - or + among what they join.
    private HashSet<int> FindLowNodes()
    {
        var low = new HashSet<int>();
        var seen = new HashSet<int>();
        foreach (var start in _piecesAt.Keys)
        {
            if (!seen.Add(start))
                continue;

            List<int> joined = [start];
            var glyphs = new HashSet<int>();
            for (var index = 0; index < joined.Count; index++)
            {
                foreach (var piece in PiecesAt(joined[index]).Select(piece => _pieces[piece]))
                {
                    glyphs.Add(piece.Glyph.Value);
                    if (seen.Add(piece.Other(joined[index])))
                        joined.Add(piece.Other(joined[index]));
                }
            }

            if (glyphs.Contains('_') && !glyphs.Contains('-') && !glyphs.Contains('+'))
                low.UnionWith(joined);
        }

        return low;
    }

    private ArtLine Follow(int start, int first, bool[] used)
    {
        var isLow = _lowNodes.Contains(start);
        List<int> nodes = [start];
        var node = start;
        var piece = first;
        while (true)
        {
            used[piece] = true;
            node = _pieces[piece].Other(node);
            if (node == start)
                return new ArtLine(nodes, IsClosed: nodes.Count > 2, _pieces[first].Weight, isLow);

            nodes.Add(node);
            if (!GoesOnThrough(node))
                return new ArtLine(nodes, IsClosed: false, _pieces[first].Weight, isLow);

            var pieces = PiecesAt(node);
            piece = pieces[0] == piece ? pieces[1] : pieces[0];
        }
    }

    private bool GoesOnThrough(int node)
    {
        var pieces = PiecesAt(node);
        return pieces.Count == 2 && _pieces[pieces[0]].Weight == _pieces[pieces[1]].Weight;
    }

    private List<int> PiecesAt(int node)
    {
        if (!_piecesAt.TryGetValue(node, out var pieces))
            _piecesAt[node] = pieces = [];

        return pieces;
    }

    private readonly record struct Piece(int From, int To, LineWeight Weight, Rune Glyph)
    {
        public int Other(int node) => node == From ? To : From;
    }
}
