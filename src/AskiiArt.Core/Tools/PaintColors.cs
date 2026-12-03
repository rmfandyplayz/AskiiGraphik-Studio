// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tools;

/// <summary>
/// The two current colours tools paint with (ADR 0042): the FG colour for text, and the BG colour for
/// backgrounds. They're shared by every open document, so each is kept as chosen and converted to a
/// document's colour mode only when used. An unset colour means none: text in the canvas's own ink,
/// and no new background. One of the two is chosen (<see cref="Target"/>): it's the one the Color and Swatches
/// windows change (ADR 0049), unless one of a tool's own colours takes its place (<see cref="OptionTarget"/>).
/// </summary>
/// <remarks>Used on the UI thread only, like the tools.</remarks>
public sealed class PaintColors
{
    private CellColor _foreground;
    private CellColor _background;
    private PaintColorTarget _target;
    private ColorOptionTarget? _optionTarget;

    /// <summary>Raised once after either colour changes, including after a swap.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised after <see cref="Target"/> or <see cref="OptionTarget"/> changes.</summary>
    public event EventHandler? TargetChanged;

    /// <summary>The FG colour, as chosen. Text is typed in it, and the FG brush paints it.</summary>
    public CellColor Foreground
    {
        get => _foreground;
        set => SetColors(value, _background);
    }

    /// <summary>The BG colour, as chosen. Typing puts it behind the text, and the BG brush paints it.</summary>
    public CellColor Background
    {
        get => _background;
        set => SetColors(_foreground, value);
    }

    /// <summary>
    /// Which colour is chosen: the one the Color and Swatches windows change. Choosing the FG Brush or the BG Brush
    /// chooses its colour, and choosing the other colour while one of them is active switches to the other brush
    /// (ADR 0049). Choosing either, even the one that's chosen already, ends <see cref="OptionTarget"/>.
    /// </summary>
    public PaintColorTarget Target
    {
        get => _target;
        set
        {
            if (value == _target && _optionTarget is null)
                return;

            _target = value;
            _optionTarget = null;
            TargetChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// The tool's own colour that the Color and Swatches windows change in place of the FG or BG colour, such as a
    /// gradient node's (ADR 0085), or null for none. <see cref="Target"/> stays as it is meanwhile, and is what they
    /// change again after. The tool ends it once it doesn't show the option any more.
    /// </summary>
    public ColorOptionTarget? OptionTarget
    {
        get => _optionTarget;
        set
        {
            if (value == _optionTarget)
                return;

            _optionTarget = value;
            TargetChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The colour the Color and Swatches windows change, as chosen.</summary>
    public CellColor TargetColor
    {
        get
        {
            if (_optionTarget is { } target)
                return target.Values.Get(target.Option);

            return _target == PaintColorTarget.Foreground ? _foreground : _background;
        }
        set
        {
            if (_optionTarget is { } target)
                target.Values.Set(target.Option, value);
            else if (_target == PaintColorTarget.Foreground)
                Foreground = value;
            else
                Background = value;
        }
    }

    /// <summary>Sets both colours at once, raising <see cref="Changed"/> once.</summary>
    public void Set(CellColor foreground, CellColor background) => SetColors(foreground, background);

    /// <summary>Swaps the FG and BG colours.</summary>
    public void Swap() => SetColors(_background, _foreground);

    /// <summary>Sets both colours to none.</summary>
    public void Reset() => SetColors(CellColor.Unset, CellColor.Unset);

    /// <summary>The FG colour as a document in <paramref name="colorMode"/> would hold it.</summary>
    public CellColor ForegroundIn(ColorMode colorMode) => colorMode.Convert(_foreground);

    /// <summary>The BG colour as a document in <paramref name="colorMode"/> would hold it.</summary>
    public CellColor BackgroundIn(ColorMode colorMode) => colorMode.Convert(_background);

    /// <summary>
    /// The colour the Color and Swatches windows change, as a document in <paramref name="colorMode"/> would hold it.
    /// </summary>
    public CellColor TargetColorIn(ColorMode colorMode) => colorMode.Convert(TargetColor);

    private void SetColors(CellColor foreground, CellColor background)
    {
        if (foreground == _foreground && background == _background)
            return;

        _foreground = foreground;
        _background = background;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
