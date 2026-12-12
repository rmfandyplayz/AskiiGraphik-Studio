// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Matching;
using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tools.Selecting;

/// <summary>
/// The Magic Wand's own options (ADR 0063), besides the mode every selection tool shares: which cells match the one
/// clicked (<see cref="CellMatchOptions"/>).
/// </summary>
public static class MagicWandOptions
{
    /// <summary>What cells are compared by, their characters by default.</summary>
    public static ChoiceToolOption Match { get; } = CellMatchOptions.CreateMatch(CellMatch.Glyph);

    /// <summary>The Magic Wand's options.</summary>
    public static ToolOptionGroup Group { get; } = new("askiiart.select.wand",
        [CellMatchOptions.Area, CellMatchOptions.Sample, Match, CellMatchOptions.Tolerance]);

    /// <summary>The settings <paramref name="values"/> hold.</summary>
    public static CellMatchSettings Read(ToolOptionValues values) => CellMatchOptions.Read(values, Match);
}
