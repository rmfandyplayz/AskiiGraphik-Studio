// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Transforms;

/// <summary>
/// One of the eight ways a block of cells can stand after any number of flips and quarter turns (ADR 0092): mirrored
/// left to right or not, then turned clockwise. Working out cells from their original ones and this, rather than from
/// what the last flip left, means that flipping twice or turning four times gives the original back exactly.
/// </summary>
/// <param name="IsMirrored">Whether left and right trade places, before any turn.</param>
/// <param name="QuarterTurns">How many quarter turns clockwise follow, from 0 to 3.</param>
public readonly record struct CellOrientation(bool IsMirrored, int QuarterTurns)
{
    /// <summary>The way the cells stood at first.</summary>
    public static CellOrientation Original => default;

    /// <summary>True when a block's width becomes its height.</summary>
    public bool SwapsSides => QuarterTurns % 2 == 1;

    /// <summary>True when what was at the top is at the bottom.</summary>
    public bool IsUpsideDown => QuarterTurns == 2;

    /// <summary>The way the cells stand after <paramref name="change"/> on top of this.</summary>
    public CellOrientation Then(Reorientation change) => change switch
    {
        // A flip after some turns is the same as a flip before as many turns the other way.
        Reorientation.FlipHorizontally => new CellOrientation(!IsMirrored, (4 - QuarterTurns) % 4),
        Reorientation.FlipVertically => new CellOrientation(!IsMirrored, (6 - QuarterTurns) % 4),
        Reorientation.RotateRightPerceptually or Reorientation.RotateRightMathematically =>
            this with { QuarterTurns = (QuarterTurns + 1) % 4 },
        Reorientation.RotateLeftPerceptually or Reorientation.RotateLeftMathematically =>
            this with { QuarterTurns = (QuarterTurns + 3) % 4 },
        _ => throw new ArgumentOutOfRangeException(nameof(change), change, null)
    };

    /// <summary>
    /// Where the cell at <paramref name="point"/> of a block of <paramref name="width"/> × <paramref name="height"/>
    /// cells goes in the block that stands this way, both counted from their top left.
    /// </summary>
    public CellPoint Place(CellPoint point, int width, int height)
    {
        var x = IsMirrored ? width - 1 - point.X : point.X;
        var y = point.Y;
        return QuarterTurns switch
        {
            0 => new CellPoint(x, y),
            1 => new CellPoint(height - 1 - y, x),
            2 => new CellPoint(width - 1 - x, height - 1 - y),
            _ => new CellPoint(y, width - 1 - x)
        };
    }

    /// <summary>
    /// The box that <paramref name="box"/> becomes, about the same middle. Where half a cell is left over it goes toward
    /// the original's top left, so every way the same sides stand has the same box, and turning back returns to it.
    /// </summary>
    public CellRect Place(CellRect box)
    {
        if (!SwapsSides)
            return box;

        var spare = (box.Width - box.Height) / 2;
        return new CellRect(box.X + spare, box.Y - spare, box.Height, box.Width);
    }
}
