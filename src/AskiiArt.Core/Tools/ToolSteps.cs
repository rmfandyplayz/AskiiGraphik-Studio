// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.Core.Tools;

/// <summary>
/// The undo and redo steps of a tool that keeps its own while something is edited, such as a gradient (ADR 0084) or a
/// table (ADR 0089). Each step is everything there was after it. The document's history has none of them, only what's
/// drawn now.
/// </summary>
/// <param name="nothing">What there is before the first step.</param>
internal sealed class ToolSteps<T>(T nothing)
{
    // What there was after each step, the oldest first. The first is always nothing.
    private readonly List<T> _states = [nothing];
    private int _index;

    /// <summary>What there is now.</summary>
    public T Current => _states[_index];

    public bool CanUndo => _index > 0;

    public bool CanRedo => _index < _states.Count - 1;

    /// <summary>Makes <paramref name="state"/> the next step, dropping any that could be redone.</summary>
    public void Push(T state)
    {
        _index++;
        _states.RemoveRange(_index, _states.Count - _index);
        _states.Add(state);
    }

    /// <summary>Makes <paramref name="state"/> what the last step led to, for changes that count as one.</summary>
    public void Replace(T state)
    {
        _index--;
        Push(state);
    }

    public void Undo() => _index--;

    public void Redo() => _index++;

    /// <summary>Forgets every step, leaving nothing.</summary>
    public void Clear()
    {
        _states.RemoveRange(1, _states.Count - 1);
        _index = 0;
    }
}
