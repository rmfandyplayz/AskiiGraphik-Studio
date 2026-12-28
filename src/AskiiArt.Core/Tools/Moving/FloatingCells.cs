// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Selection;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// The cells of a <see cref="FloatingMove"/> in one pose, where they are before the move has taken them anywhere.
/// Immutable.
/// </summary>
/// <param name="Cells">
/// The cells with something in them. Empty ones don't cover what they land on, so they don't move.
/// </param>
/// <param name="Shape">Every cell that moves, empty ones too, which is what the selection becomes.</param>
internal sealed record FloatingCells(PlacedCell[] Cells, SelectionMask Shape);
