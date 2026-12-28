// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Transforms;

/// <summary>A flip, or a turn by 90° (ADRs 0092, 0093).</summary>
public enum Reorientation
{
    /// <summary>Left and right trade places.</summary>
    FlipHorizontally,

    /// <summary>Top and bottom trade places.</summary>
    FlipVertically,

    /// <summary>A quarter turn clockwise, drawing the art again so that it keeps its look.</summary>
    RotateRightPerceptually,

    /// <summary>A quarter turn anticlockwise, drawing the art again so that it keeps its look.</summary>
    RotateLeftPerceptually,

    /// <summary>
    /// A quarter turn clockwise that takes each cell to a cell of its own. The art looks wider or narrower after it,
    /// since cells are taller than they're wide.
    /// </summary>
    RotateRightMathematically,

    /// <summary>A quarter turn anticlockwise that takes each cell to a cell of its own.</summary>
    RotateLeftMathematically
}
