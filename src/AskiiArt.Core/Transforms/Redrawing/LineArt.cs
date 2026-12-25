// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Lines;

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>
/// A line drawing read from characters: the points its lines go through, the lines, and what stands where they meet.
/// </summary>
/// <param name="Nodes">The points, measured in cells.</param>
/// <param name="Lines">The lines, each from point to point.</param>
/// <param name="Marks">The characters that stand at a point rather than being part of a line.</param>
internal sealed record LineArt(IReadOnlyList<CanvasPoint> Nodes, IReadOnlyList<ArtLine> Lines,
    IReadOnlyList<LineMark> Marks);

/// <summary>A line through some nodes, straight from each to the next.</summary>
/// <param name="Nodes">The nodes, by index. A closed line doesn't repeat its first.</param>
/// <param name="IsClosed">Whether it goes on from its last node to its first.</param>
/// <param name="Weight">The weight of a line drawn in box-drawing characters, or none for an ASCII one.</param>
/// <param name="IsLow">Whether its flat pieces, and those of all it meets, are drawn with <c>_</c>.</param>
internal sealed record ArtLine(IReadOnlyList<int> Nodes, bool IsClosed, LineWeight Weight, bool IsLow);

/// <summary>A corner, a junction or an arrowhead, at a node.</summary>
internal readonly record struct LineMark(int Node, Rune Glyph);
