// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools;

namespace AskiiArt.Core.Tests.Tools;

// The undo and redo steps that the Gradient and the Table keep of their own while one is edited (ADR 0084, ADR 0089).
public sealed class ToolStepsTests
{
    private readonly ToolSteps<string> _steps = new("nothing");

    [Fact]
    public void ItStartsWithNothing_ToUndoOrRedo()
    {
        Assert.Equal("nothing", _steps.Current);
        Assert.False(_steps.CanUndo);
        Assert.False(_steps.CanRedo);
    }

    [Fact]
    public void UndoAndRedo_GoThroughTheSteps()
    {
        _steps.Push("one");
        _steps.Push("two");

        _steps.Undo();
        Assert.Equal("one", _steps.Current);
        Assert.True(_steps.CanRedo);

        _steps.Undo();
        Assert.Equal("nothing", _steps.Current);
        Assert.False(_steps.CanUndo);

        _steps.Redo();
        _steps.Redo();
        Assert.Equal("two", _steps.Current);
        Assert.False(_steps.CanRedo);
    }

    [Fact]
    public void ANewStep_DropsThoseThatCouldBeRedone()
    {
        _steps.Push("one");
        _steps.Push("two");
        _steps.Undo();

        _steps.Push("three");

        Assert.False(_steps.CanRedo);
        _steps.Undo();
        Assert.Equal("one", _steps.Current);
    }

    [Fact]
    public void Replacing_ChangesWhatTheLastStepLedTo()
    {
        _steps.Push("one");
        _steps.Push("two");

        _steps.Replace("two and a half");

        Assert.Equal("two and a half", _steps.Current);
        _steps.Undo();
        Assert.Equal("one", _steps.Current);
    }

    [Fact]
    public void Clearing_LeavesNothing()
    {
        _steps.Push("one");
        _steps.Push("two");
        _steps.Undo();

        _steps.Clear();

        Assert.Equal("nothing", _steps.Current);
        Assert.False(_steps.CanUndo);
        Assert.False(_steps.CanRedo);
    }
}
