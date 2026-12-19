// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Lines;
using AskiiArt.Core.Tools.Shapes;

namespace AskiiArt.Core.Tools.Tables;

/// <summary>How a table is drawn (ADR 0089), as the options and colours say.</summary>
/// <param name="Border">The style of the border. Only a box-drawing one can differ from the dividers'.</param>
/// <param name="Dividers">The style of the dividers.</param>
/// <param name="Joins">Whether the lines join the line characters already there.</param>
/// <param name="Fill">What goes in the cells.</param>
/// <param name="IsRounded">Whether the table's corners are rounded, where the style has rounded corners.</param>
/// <param name="Character">The character of the Single character style and the Character fill.</param>
/// <param name="Foreground">The colour of what's drawn.</param>
/// <param name="Background">The colour behind what's drawn, and of the Background fill.</param>
internal sealed record TableLook(
    LineStyle Border,
    LineStyle Dividers,
    bool Joins,
    ShapeFill Fill,
    bool IsRounded,
    Rune Character,
    CellColor Foreground,
    CellColor Background);
