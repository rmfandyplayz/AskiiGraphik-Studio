// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Transforms.Redrawing;

/// <summary>What happens to the words in art that's drawn again.</summary>
/// <param name="IsUpright">
/// Whether they stay upright and in one piece in art that's turned, about where their middle goes (ADR 0093), rather than
/// each letter going along on its own, so that the words follow the angle (ADR 0097). The letters are upright either way.
/// </param>
/// <param name="IsRepeated">
/// Whether they grow with art that's made larger by repeating each character, rather than keeping their size (ADR 0096).
/// </param>
public readonly record struct RedrawnText(bool IsUpright, bool IsRepeated)
{
    /// <summary>Words that stay just as they are, whatever happens to the art.</summary>
    public static RedrawnText Unchanged { get; } = new(IsUpright: true, IsRepeated: false);
}
