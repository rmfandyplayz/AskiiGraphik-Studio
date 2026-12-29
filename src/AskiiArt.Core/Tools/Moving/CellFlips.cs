// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Editing;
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
    /// <param name="context">What's being edited, and the tools' options, of which the Move tool's count here.</param>
    /// <param name="activeTool">The tool in use, which may keep the cells floating.</param>
    /// <param name="change">The flip or turn.</param>
    /// <returns>False, changing nothing, when <see cref="CanApply"/> is false.</returns>
    public static bool Apply(ToolContext context, ITool activeTool, Reorientation change)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(activeTool);
        if (!CanApply(context.Session))
            return false;

        if (activeTool.Reorient(change))
            return true;

        var mover = new CellMover(context);
        mover.Reorient(change);
        mover.Detach();
        return true;
    }
}
