// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Tools.Lines;

namespace AskiiArt.Core.Tools.Shapes;

/// <summary>The characters of a rectangle's or a table's rounded corners (ADR 0080, ADR 0081).</summary>
internal static class RoundedCorners
{
    private static readonly Rune _top = new('.');
    private static readonly Rune _bottom = new('\'');
    private static readonly Rune _boxTopLeft = new('╭');
    private static readonly Rune _boxTopRight = new('╮');
    private static readonly Rune _boxBottomRight = new('╯');
    private static readonly Rune _boxBottomLeft = new('╰');

    /// <summary>
    /// The rounded corner of an outline drawn in <paramref name="style"/>: <c>.</c> at the top and <c>'</c> at the
    /// bottom, or the rounded box-drawing corners in Box. Null in Heavy and Double box, which have no rounded corners
    /// in Unicode, so theirs stay square.
    /// </summary>
    public static Rune? For(LineStyle style, bool isTop, bool isLeft) => style switch
    {
        LineStyle.HeavyBox or LineStyle.DoubleBox => null,
        LineStyle.Box when isTop => isLeft ? _boxTopLeft : _boxTopRight,
        LineStyle.Box => isLeft ? _boxBottomLeft : _boxBottomRight,
        _ => isTop ? _top : _bottom
    };
}
