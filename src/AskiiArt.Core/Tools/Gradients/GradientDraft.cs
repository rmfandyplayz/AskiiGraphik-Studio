// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Gradients;

/// <summary>
/// How far a gradient being edited has got: nothing yet, its first node's cell, or a whole gradient.
/// </summary>
internal sealed record GradientDraft
{
    private GradientDraft(CellPoint? firstCell, Gradient? gradient)
    {
        FirstCell = firstCell;
        Gradient = gradient;
    }

    /// <summary>Nothing placed, as before the first node and after Esc.</summary>
    public static GradientDraft Nothing { get; } = new(null, null);

    /// <summary>The cell of the first node, while it's the only one.</summary>
    public CellPoint? FirstCell { get; }

    /// <summary>The gradient, once it has two nodes.</summary>
    public Gradient? Gradient { get; }

    public static GradientDraft OfFirstNode(CellPoint cell) => new(cell, null);

    public static GradientDraft Of(Gradient gradient) => new(null, gradient);
}
