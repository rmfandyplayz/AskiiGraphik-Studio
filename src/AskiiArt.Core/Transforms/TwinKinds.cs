// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Transforms;

/// <summary>
/// The kinds of characters that <see cref="GlyphTwins"/> swaps when cells are flipped or turned, so that swapping can be
/// limited to some of them. Letters and digits have no kind, since they're never swapped.
/// </summary>
[Flags]
public enum TwinKinds
{
    /// <summary>Nothing is swapped.</summary>
    None = 0,

    /// <summary><c>/ \</c> and other slanted lines.</summary>
    Slashes = 1,

    /// <summary><c>( )</c>, <c>[ ]</c>, <c>{ }</c> and other brackets.</summary>
    Brackets = 2,

    /// <summary><c>&lt; ^ > v</c>, arrows, and triangles and other shapes that point somewhere.</summary>
    Arrows = 4,

    /// <summary><c>- |</c> and box-drawing characters.</summary>
    Lines = 8,

    /// <summary>Block characters, such as <c>▀</c> and <c>▌</c>, and braille.</summary>
    Blocks = 16,

    /// <summary><c>. '</c> and <c>, `</c>, which trade places only when flipped upside down.</summary>
    Dots = 32,

    /// <summary><c>_ ‾</c>.</summary>
    Underscores = 64,

    /// <summary>Every kind.</summary>
    All = Slashes | Brackets | Arrows | Lines | Blocks | Dots | Underscores
}
