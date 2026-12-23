// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Shell.Docking;
using AskiiArt.App.Shell.NumberBoxes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace AskiiArt.App.Tests.Shell.NumberBoxes;

/// <summary>The number box (ADR 0090): when a typed number counts, its buttons, and the wheel.</summary>
public sealed class NumberBoxTests : IDisposable
{
    private readonly NumberBox _box = new()
    {
        Width = 110,
        Minimum = 1,
        Maximum = 30,
        Value = 3
    };

    private readonly Border _elsewhere = new() { Height = 100, Focusable = true };
    private readonly Window _window;
    private readonly List<decimal?> _values = [];
    private int _adjustmentsEnded;
    private int _doneTyping;

    public NumberBoxTests()
    {
        _box.ValueChanged += (_, e) => _values.Add(e.NewValue);
        _box.AddHandler(NumberBox.AdjustmentEndedEvent, (_, _) => _adjustmentsEnded++);
        _box.AddHandler(PanelEvents.DoneTypingEvent, (_, _) => _doneTyping++);
        _window = new Window { Width = 400, Height = 300, Content = new StackPanel { Children = { _box, _elsewhere } } };
        _window.Show();
        Dispatcher.UIThread.RunJobs();
        _values.Clear();
    }

    private TextBox Text => _box.GetVisualDescendants().OfType<TextBox>().Single();

    public void Dispose()
    {
        _window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void ATypedNumber_CountsOnEnter_WhichGivesTheKeyboardBack()
    {
        Type("12");
        Assert.Empty(_values);
        Assert.Equal("12", Text.Text);

        Press(PhysicalKey.Enter);

        Assert.Equal([12], _values);
        Assert.Equal("12", Text.Text);
        Assert.False(Text.IsFocused);
        Assert.Equal(1, _doneTyping);
    }

    [AvaloniaFact]
    public void ATypedNumber_CountsOnLeavingTheBox()
    {
        Type("7");

        _elsewhere.Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([7], _values);
    }

    [AvaloniaFact]
    public void Esc_BringsBackTheNumberThereWas()
    {
        Type("12");

        Press(PhysicalKey.Escape);

        Assert.Empty(_values);
        Assert.Equal("3", Text.Text);
        Assert.False(Text.IsFocused);
        Assert.Equal(1, _doneTyping);
    }

    [AvaloniaTheory]
    [InlineData("", "3", 3)]
    [InlineData("abc", "3", 3)]
    [InlineData("99", "30", 30)]
    [InlineData("0", "1", 1)]
    public void WhatDoesntFit_BecomesTheNearestNumber_OrTheOneThereWas(string typed, string shown, int value)
    {
        Type(typed);

        Press(PhysicalKey.Enter);

        Assert.Equal(shown, Text.Text);
        Assert.Equal(value, _box.Value);
    }

    [AvaloniaFact]
    public void TheButtons_ChangeItByOne_WithoutTakingTheKeyboard()
    {
        _elsewhere.Focus();
        var buttons = _box.GetVisualDescendants().OfType<RepeatButton>().ToList();

        Click(buttons[0]);
        Assert.Equal(4, _box.Value);
        Click(buttons[1]);
        Click(buttons[1]);

        Assert.Equal(2, _box.Value);
        Assert.Equal("2", Text.Text);
        Assert.True(_elsewhere.IsFocused);
    }

    [AvaloniaFact]
    public void TheArrowKeys_ChangeItByOne_FromTheNumberTyped()
    {
        Type("12");

        Press(PhysicalKey.ArrowUp);
        Assert.Equal(13, _box.Value);
        Assert.Equal("13", Text.Text);

        Press(PhysicalKey.ArrowDown);
        Press(PhysicalKey.ArrowDown);
        Assert.Equal(11, _box.Value);
    }

    [AvaloniaFact]
    public void AScrollOverIt_ChangesItByOneANotch_AsOneAdjustment()
    {
        _window.MouseMove(MiddleOf(_box));

        Scroll(_box, 1);
        Assert.Equal(4, _box.Value);
        Scroll(_box, 1);
        Scroll(_box, 1);
        Scroll(_box, -1);

        Assert.Equal(5, _box.Value);
        Assert.Equal("5", Text.Text);
        Assert.Equal(1, _adjustmentsEnded);
    }

    [AvaloniaFact]
    public void AScrollThatBeganElsewhere_LeavesItAlone_ThoughItsTypedIn()
    {
        Text.Focus();
        Scroll(_elsewhere, 1);

        Scroll(_box, 1);
        Scroll(_box, 1);

        Assert.Equal(3, _box.Value);
    }

    // Selects what's there first, as clicking into the box and pressing Ctrl+A would.
    private void Type(string text)
    {
        Text.Focus();
        Text.SelectAll();
        if (text.Length == 0)
            Press(PhysicalKey.Delete);
        else
            _window.KeyTextInput(text);

        Dispatcher.UIThread.RunJobs();
    }

    private void Press(PhysicalKey key)
    {
        _window.KeyPressQwerty(key, RawInputModifiers.None);
        _window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private void Click(Control control)
    {
        _window.MouseDown(MiddleOf(control), MouseButton.Left);
        _window.MouseUp(MiddleOf(control), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private void Scroll(Control control, double notches)
    {
        _window.MouseWheel(MiddleOf(control), new Vector(0, notches));
        Dispatcher.UIThread.RunJobs();
    }

    private Point MiddleOf(Control control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), _window)!.Value;
}
