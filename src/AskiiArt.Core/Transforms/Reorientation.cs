// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Transforms;

/// <summary>A flip, or a turn by 90° (ADR 0092).</summary>
public enum Reorientation
{
    /// <summary>Left and right trade places.</summary>
    FlipHorizontally,

    /// <summary>Top and bottom trade places.</summary>
    FlipVertically,

    /// <summary>A quarter turn clockwise.</summary>
    TurnRight,

    /// <summary>A quarter turn anticlockwise.</summary>
    TurnLeft
}
