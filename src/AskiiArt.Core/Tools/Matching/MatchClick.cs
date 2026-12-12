// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Matching;

/// <summary>
/// A click that looks for the cells that match the one it's on, whose drag sideways changes the tolerance before it's
/// let go (ADR 0063).
/// </summary>
/// <param name="Cell">The cell the button went down on.</param>
/// <param name="StartX">Where across the canvas the pointer was then, in cells.</param>
/// <param name="Settings">The options then.</param>
internal sealed record MatchClick(CellPoint Cell, double StartX, CellMatchSettings Settings)
{
    /// <summary>The click that starts with <paramref name="input"/>.</summary>
    public static MatchClick At(ToolPointerInput input, CellMatchSettings settings) =>
        new(input.Cell, input.Position.X, settings);

    /// <summary>
    /// The tolerance with the pointer now at <paramref name="input"/>: one percent more for every
    /// <see cref="CellMatchOptions.PixelsPerToleranceStep"/> logical pixels right of where the click started, and one
    /// less for every so many left. It can be out of range, which the option sees to.
    /// </summary>
    public int ToleranceAt(ToolPointerInput input)
    {
        var pixels = (input.Position.X - StartX) * input.CellWidthOnScreen;
        return Settings.Tolerance + (int)(pixels / CellMatchOptions.PixelsPerToleranceStep);
    }
}
