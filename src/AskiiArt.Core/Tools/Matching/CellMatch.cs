// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools.Matching;

/// <summary>What cells are compared by, to find those that match a clicked one (ADR 0063, ADR 0088).</summary>
public enum CellMatch
{
    /// <summary>The same character in the same colours. A space and an empty cell look the same, so they match.</summary>
    SameCell,

    /// <summary>The same character. A space and an empty cell look the same, so they match.</summary>
    Glyph,

    /// <summary>How much ink a character puts on its cell, in the document's font, within the tolerance.</summary>
    Lightness,

    /// <summary>The text colour, within the tolerance.</summary>
    TextColor,

    /// <summary>The background colour, within the tolerance.</summary>
    BackgroundColor
}

/// <summary>Which cells match a clicked one, as the options say at the start of the click.</summary>
/// <param name="IsContiguous">True for only the matching cells joined to the clicked one along their sides.</param>
/// <param name="SamplesVisibleLayers">True to look at every visible layer together, false at the active layer.</param>
/// <param name="Match">What cells are compared by.</param>
/// <param name="Tolerance">How far a cell may differ and still match, from 0 (not at all) to 100 percent.</param>
public readonly record struct CellMatchSettings(
    bool IsContiguous,
    bool SamplesVisibleLayers,
    CellMatch Match,
    int Tolerance)
{
    /// <summary>Whether the tolerance counts: a cell or a character is either the same or it isn't.</summary>
    public bool UsesTolerance => Match is not (CellMatch.SameCell or CellMatch.Glyph);
}
