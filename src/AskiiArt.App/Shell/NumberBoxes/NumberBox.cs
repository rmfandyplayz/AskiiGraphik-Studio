// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Globalization;
using AskiiArt.App.Canvas;
using AskiiArt.App.Shell.Docking;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace AskiiArt.App.Shell.NumberBoxes;

/// <summary>
/// A box for a whole number, with buttons that change it by one (ADR 0090). It's Avalonia's, except that a typed number
/// counts once it's finished, with Enter or by leaving the box, rather than after each digit. Esc brings back the number
/// there was, and both keys give the keyboard back to the canvas. The wheel changes it by one too, when the scroll is
/// meant for it (<see cref="WheelOwnership"/>).
/// </summary>
internal sealed class NumberBox : NumericUpDown
{
    /// <summary>
    /// Raised between changes that aren't part of one another, so that each can be an undo step of its own. The changes
    /// of one scroll are part of one another. Pressing and letting go of a button are for whoever hosts the box to watch.
    /// </summary>
    public static readonly RoutedEvent<RoutedEventArgs> AdjustmentEndedEvent =
        RoutedEvent.Register<NumberBox, RoutedEventArgs>("AdjustmentEnded", RoutingStrategies.Bubble);

    private readonly WheelOwnership _wheel = new();
    private readonly WheelSteps _wheelSteps = new();
    private TopLevel? _window;
    private TextBox? _textBox;

    public NumberBox()
    {
        Focusable = false;
        Increment = 1;
        FormatString = "0";
        ParsingNumberStyle = NumberStyles.Integer;
    }

    protected override Type StyleKeyOverride => typeof(NumericUpDown);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _textBox = e.NameScope.Find<TextBox>("PART_TextBox");

        // Only the text box takes the keyboard, when it's clicked. A click on a button leaves it where it is.
        if (e.NameScope.Find<ButtonSpinner>("PART_Spinner") is not { } spinner)
            return;

        spinner.Focusable = false;
        spinner.TemplateApplied += (_, applied) =>
        {
            applied.NameScope.Find<Button>("PART_IncreaseButton")?.Focusable = false;
            applied.NameScope.Find<Button>("PART_DecreaseButton")?.Focusable = false;
        };
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // On its way down, so this sees every scroll in the window first, whatever handles it.
        _window = TopLevel.GetTopLevel(this);
        _window?.AddHandler(PointerWheelChangedEvent, OnWheelInWindow, RoutingStrategies.Tunnel,
            handledEventsToo: true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _window?.RemoveHandler(PointerWheelChangedEvent, OnWheelInWindow);
        _window = null;
    }

    // Avalonia's takes the number up at each digit. This one waits until it's finished.
    protected override void OnTextChanged(string? oldValue, string? newValue)
    {
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        TakeTypedNumber();
        base.OnLostFocus(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Escape))
        {
            base.OnKeyDown(e);
            return;
        }

        if (e.Key == Key.Enter)
            TakeTypedNumber();
        else
            ShowNumber();

        e.Handled = true;
        _window?.FocusManager.Focus(null);
        RaiseEvent(new RoutedEventArgs(PanelEvents.DoneTypingEvent));
    }

    // The buttons, and the up and down arrow keys. The wheel is this class's own.
    protected override void OnSpin(SpinEventArgs e)
    {
        if (e.UsingMouseWheel)
            return;

        TakeTypedNumber();
        StepBy(e.Direction == SpinDirection.Increase ? 1 : -1);
    }

    private void OnWheelInWindow(object? sender, PointerWheelEventArgs e)
    {
        var isOver = new Rect(Bounds.Size).Contains(e.GetPosition(this)) && IsPointerOver;
        if (!_wheel.Track(e.Timestamp, e.GetPosition(_window), isOver) || e.Delta.Y == 0)
            return;

        if (_wheel.HasJustBegun)
        {
            _wheelSteps.Start();
            TakeTypedNumber();
            EndAdjustment();
        }

        StepBy(_wheelSteps.Take(e.Delta.Y));
        e.Handled = true;
    }

    private void StepBy(int steps)
    {
        if (steps != 0 && Value is { } value)
            ChangeTo(value + steps * Increment);
    }

    // What isn't a number is dropped, and the one there was comes back.
    private void TakeTypedNumber()
    {
        var isNumber = decimal.TryParse(Text, ParsingNumberStyle, CultureInfo.CurrentCulture, out var typed);
        if (isNumber && typed != Value)
        {
            EndAdjustment();
            ChangeTo(typed);
            EndAdjustment();
        }

        ShowNumber();
    }

    // What the box is bound to may take another number than it's given, as a table with no room for as many columns does.
    // A binding doesn't bring that back by itself when it's the number there was before.
    private void ChangeTo(decimal number)
    {
        SetCurrentValue(ValueProperty, Math.Clamp(number, Minimum, Maximum));
        BindingOperations.GetBindingExpressionBase(this, ValueProperty)?.UpdateTarget();
    }

    private void ShowNumber()
    {
        var number = Value?.ToString(FormatString, CultureInfo.CurrentCulture);
        SetCurrentValue(TextProperty, number);
        _textBox?.Text = number;
    }

    private void EndAdjustment() => RaiseEvent(new RoutedEventArgs(AdjustmentEndedEvent));
}
