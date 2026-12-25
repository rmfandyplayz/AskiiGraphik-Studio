// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Selection;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// The cells of a <see cref="FloatingMove"/> as they stand after some flips and turns, where they are before the move
/// has taken them anywhere. Immutable.
/// </summary>
/// <param name="Orientation">How they stand, against how they were when the move began.</param>
/// <param name="KeepsLook">
/// Whether a quarter turn draws the art again so that it keeps its look (ADR 0093), rather than turning the cells.
/// </param>
/// <param name="Cells">
/// The cells with something in them. Empty ones don't cover what they land on, so they don't move.
/// </param>
/// <param name="Shape">Every cell that moves, empty ones too, which is what the selection becomes.</param>
internal sealed record FloatingCells(CellOrientation Orientation, bool KeepsLook, PlacedCell[] Cells,
    SelectionMask Shape);
