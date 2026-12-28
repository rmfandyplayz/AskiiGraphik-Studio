// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Editing;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// Flips and turns the active layer's selected cells, or the whole layer when nothing is selected, whichever tool is in
/// use (ADR 0092). In a tool that moves cells they float afterwards, so a drag or an arrow carries them on without
/// harming what they pass over. In any other tool, the next flip or turn still starts from the cells as they were and
/// puts back what they passed over, for as long as nothing else has changed (ADR 0095).
/// </summary>
public static class CellFlips
{
    /// <summary>False while the active layer is locked or hidden.</summary>
    public static bool CanApply(EditingSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session.CanEditActiveLayer;
    }

    /// <summary>Makes <paramref name="change"/>, as one undo step.</summary>
    /// <param name="session">What's being edited.</param>
    /// <param name="activeTool">The tool in use, which may keep the cells floating.</param>
    /// <param name="change">The flip or turn.</param>
    /// <param name="cellWidthToHeight">How wide the document's cells are for their height.</param>
    /// <param name="glyphs">Measures the document's font, for a turn that keeps the look.</param>
    /// <returns>False, changing nothing, when <see cref="CanApply"/> is false.</returns>
    public static bool Apply(EditingSession session, ITool activeTool, Reorientation change,
        double cellWidthToHeight, Func<IGlyphDensityProvider> glyphs)
    {
        ArgumentNullException.ThrowIfNull(activeTool);
        if (!CanApply(session))
            return false;

        if (activeTool.Reorient(change))
            return true;

        var mover = new CellMover(session, () => cellWidthToHeight, glyphs);
        mover.Reorient(change);
        mover.Detach();
        return true;
    }
}
