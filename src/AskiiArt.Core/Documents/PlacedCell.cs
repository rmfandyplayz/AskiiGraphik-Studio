// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Documents;

/// <summary>A cell and where it is, for cells taken off a layer, such as ones being moved.</summary>
public readonly record struct PlacedCell(CellPoint Point, Cell Cell);
