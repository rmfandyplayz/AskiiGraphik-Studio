// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// The knob that turns the Move tool's box (ADR 0097), on a line out of the middle of the box's top. That's the side the
/// top of the art has gone to, so the knob goes round with it and stays there when the box is flipped.
/// </summary>
internal static class TurnKnob
{
    /// <summary>The knob of <paramref name="box"/>.</summary>
    public static ToolKnob Of(MoveBox box, bool isUnderPointer)
    {
        var top = box.Turn.QuarterTurns switch
        {
            0 => box.PointAt(0, -1),
            1 => box.PointAt(1, 0),
            2 => box.PointAt(0, 1),
            _ => box.PointAt(-1, 0)
        };
        return new ToolKnob(top, box.Middle, isUnderPointer);
    }

    /// <summary>Whether <paramref name="point"/> is on the knob of <paramref name="box"/>.</summary>
    public static bool IsAt(MoveBox box, CanvasPoint point, ToolMarkerReach reach) =>
        reach.Covers(Of(box, isUnderPointer: false).PlaceFor(reach), point);
}
