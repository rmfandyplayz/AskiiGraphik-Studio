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

/// <summary>
/// The Gradient tool's own undo and redo steps, while a gradient is edited and after Esc took it away (ADR 0084). The
/// document's history has none of them, only the gradient as it's drawn now.
/// </summary>
internal sealed class GradientSteps
{
    // What there was after each step, the oldest first. The first is always nothing.
    private readonly List<GradientDraft> _drafts = [GradientDraft.Nothing];
    private int _index;

    /// <summary>What there is now.</summary>
    public GradientDraft Current => _drafts[_index];

    public bool CanUndo => _index > 0;

    public bool CanRedo => _index < _drafts.Count - 1;

    /// <summary>Makes <paramref name="draft"/> the next step, dropping any that could be redone.</summary>
    public void Push(GradientDraft draft)
    {
        _index++;
        _drafts.RemoveRange(_index, _drafts.Count - _index);
        _drafts.Add(draft);
    }

    /// <summary>Makes <paramref name="draft"/> what the last step led to, for changes that count as one.</summary>
    public void Replace(GradientDraft draft)
    {
        _index--;
        Push(draft);
    }

    public void Undo() => _index--;

    public void Redo() => _index++;

    /// <summary>Forgets every step, leaving nothing.</summary>
    public void Clear()
    {
        _drafts.RemoveRange(1, _drafts.Count - 1);
        _index = 0;
    }
}
