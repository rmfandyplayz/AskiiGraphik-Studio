// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Globalization;
using AskiiArt.App.Documents;
using AskiiArt.App.Resources;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Options;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskiiArt.App.Painting;

/// <summary>
/// What the Colors toolbar and the Color and Swatches windows show and change (ADR 0042): the two
/// current colours, shown as the active document would hold them, and which of the two the Color and Swatches
/// windows change, or the tool's own colour they change in their place, such as a gradient node's (ADR 0085). It lives as
/// long as the app, like the other windows' content, and follows the active document's colour mode.
/// </summary>
internal sealed class PaintColorsViewModel : ObservableObject
{
    private readonly ActiveDocument _activeDocument;
    private Document _followedDocument;
    private ColorOptionTarget? _followedOption;

    // What the picker shows while the colour it changes is none, so it stays where it was last dragged.
    private RgbColor _pickerColorForNone = AnsiPalette.Vga[AnsiColor.White];

    public PaintColorsViewModel(PaintColors colors, ActiveDocument activeDocument)
    {
        ArgumentNullException.ThrowIfNull(colors);
        ArgumentNullException.ThrowIfNull(activeDocument);

        Colors = colors;
        _activeDocument = activeDocument;
        _followedDocument = activeDocument.Session.Document;
        _followedDocument.Changed += OnDocumentChanged;
        activeDocument.SessionChanged += OnSessionChanged;
        colors.Changed += (_, _) => NotifyColorsChanged();
        colors.TargetChanged += (_, _) => OnTargetChanged();

        Swatches =
        [
            .. Enum.GetValues<AnsiColor>().Select(color => new SwatchItem(ToBrush(AnsiPalette.Vga[color]),
                AnsiColorNames.Get(color), new RelayCommand(() => ChooseSwatch(CellColor.FromAnsi(color))))),
        ];
        ChooseNoneCommand = new RelayCommand(() => ChooseSwatch(CellColor.Unset));
        ChooseForegroundCommand = new RelayCommand(() => Target = PaintColorTarget.Foreground);
        ChooseBackgroundCommand = new RelayCommand(() => Target = PaintColorTarget.Background);
        FollowOptionTarget();
    }

    public PaintColors Colors { get; }

    /// <summary>
    /// Which colour the Color and Swatches windows change, which is also the one the Brush paints (ADR 0043). The
    /// Colors toolbar, the Brush's sub-toolbar and keys 1 and 2 choose it. Choosing either takes the windows back from a
    /// tool's own colour.
    /// </summary>
    public PaintColorTarget Target
    {
        get => Colors.Target;
        set => Colors.Target = value;
    }

    // One radio button binds to each. A button being unticked is the other being ticked, so false is ignored.
    public bool IsForegroundTarget
    {
        get => Target == PaintColorTarget.Foreground;
        set => ChooseTargetIf(value, PaintColorTarget.Foreground);
    }

    public bool IsBackgroundTarget
    {
        get => Target == PaintColorTarget.Background;
        set => ChooseTargetIf(value, PaintColorTarget.Background);
    }

    /// <summary>
    /// Whether the windows change a tool's own colour though the FG colour is the chosen one. Its swatch is darkened.
    /// </summary>
    public bool IsForegroundOverridden => IsForegroundTarget && Colors.OptionTarget is not null;

    /// <summary>Whether they do though the BG colour is the chosen one.</summary>
    public bool IsBackgroundOverridden => IsBackgroundTarget && Colors.OptionTarget is not null;

    public ColorMode ColorMode => _activeDocument.Session.Document.ColorMode;

    public bool IsMonochrome => ColorMode == ColorMode.Monochrome;

    public bool CanChooseSwatches => !IsMonochrome;

    /// <summary>
    /// The picker works in RGB documents only: in an ANSI one, it would show colours that can't be used.
    /// </summary>
    public bool CanUsePicker => ColorMode == ColorMode.Rgb;

    /// <summary>The FG colour as the active document would hold it, or null for none.</summary>
    public IBrush? ForegroundBrush => BrushOf(Colors.Foreground);

    /// <summary>The BG colour as the active document would hold it, or null for none.</summary>
    public IBrush? BackgroundBrush => BrushOf(Colors.Background);

    public string ForegroundText => Describe(Strings.PaintColorForegroundFormat, Colors.Foreground);

    public string BackgroundText => Describe(Strings.PaintColorBackgroundFormat, Colors.Background);

    /// <summary>The FG button's tooltip: the colour, and what the button and the X and D keys do.</summary>
    public string ForegroundTip => Tip(ForegroundText);

    /// <summary>The BG button's tooltip: the colour, and what the button and the X and D keys do.</summary>
    public string BackgroundTip => Tip(BackgroundText);

    /// <summary>
    /// Which colour the Color and Swatches windows change, for when the Colors toolbar isn't showing.
    /// </summary>
    public string TargetText
    {
        get
        {
            if (Colors.OptionTarget is { Option: var option })
            {
                return string.Format(CultureInfo.CurrentCulture, Strings.PaintColorTargetOptionFormat,
                    UiText.Get(option.NameKey));
            }

            return IsForegroundTarget ? Strings.PaintColorTargetForeground : Strings.PaintColorTargetBackground;
        }
    }

    /// <summary>The colour the picker shows: the one it changes, as RGB.</summary>
    public Color PickerColor
    {
        get
        {
            var rgb = ToRgb(Colors.TargetColorIn(ColorMode)) ?? _pickerColorForNone;
            return Color.FromRgb(rgb.Red, rgb.Green, rgb.Blue);
        }
    }

    /// <summary>The 16 ANSI colours, in the order of their escape codes.</summary>
    public IReadOnlyList<SwatchItem> Swatches { get; }

    /// <summary>Sets the colour the windows change to none.</summary>
    public IRelayCommand ChooseNoneCommand { get; }

    /// <summary>
    /// Makes the FG colour the one the windows change. Clicking its button runs this even while the button is down,
    /// which ticks nothing, so it takes the windows back from a tool's own colour too.
    /// </summary>
    public IRelayCommand ChooseForegroundCommand { get; }

    /// <summary>Makes the BG colour the one the windows change, likewise.</summary>
    public IRelayCommand ChooseBackgroundCommand { get; }

    /// <summary><paramref name="color"/> as the active document would hold it, or null for none.</summary>
    public IBrush? BrushOf(CellColor color) => ToBrush(ColorMode.Convert(color));

    /// <summary>
    /// <paramref name="color"/>'s name as the active document would hold it, such as Red, #FF8800 or None, in
    /// <paramref name="format"/>.
    /// </summary>
    public string Describe(string format, CellColor color) =>
        string.Format(CultureInfo.CurrentCulture, format, NameOf(ColorMode.Convert(color)));

    /// <summary>
    /// The user chose <paramref name="color"/> in the picker. Its alpha is ignored: cells are opaque. While the picker is
    /// dragged, this runs many times, until <see cref="EndPicking"/>.
    /// </summary>
    public void PickColor(Color color)
    {
        var rgb = new RgbColor(color.R, color.G, color.B);
        _pickerColorForNone = rgb;
        Colors.TargetColor = CellColor.FromRgb(rgb);
    }

    /// <summary>
    /// Says that the user let go of the picker, so the colours it went through can count as one change of a tool's own
    /// colour.
    /// </summary>
    public void EndPicking() => Colors.OptionTarget?.Values.EndAdjustment();

    private static RgbColor? ToRgb(CellColor color)
    {
        if (color.TryGetRgb(out var rgb))
            return rgb;

        if (color.TryGetAnsi(out var ansi))
            return AnsiPalette.Vga[ansi];

        return null;
    }

    private static ImmutableSolidColorBrush? ToBrush(CellColor color) => ToRgb(color) is { } rgb ? ToBrush(rgb) : null;

    private static ImmutableSolidColorBrush ToBrush(RgbColor rgb) =>
        new(Color.FromRgb(rgb.Red, rgb.Green, rgb.Blue));

    private static string NameOf(CellColor color)
    {
        if (color.TryGetAnsi(out var ansi))
            return AnsiColorNames.Get(ansi);

        return color.TryGetRgb(out var rgb) ? rgb.ToString().ToUpperInvariant() : Strings.PaintColorNone;
    }

    // Each click is a change of its own.
    private void ChooseSwatch(CellColor color)
    {
        Colors.TargetColor = color;
        EndPicking();
    }

    private void ChooseTargetIf(bool isChosen, PaintColorTarget target)
    {
        if (isChosen)
            Target = target;
    }

    private void OnTargetChanged()
    {
        FollowOptionTarget();
        NotifyTargetChanged();
    }

    // A tool's own colour can change without the windows, such as when another of a gradient's nodes is selected.
    private void FollowOptionTarget()
    {
        if (_followedOption is not null)
            _followedOption.Values.Changed -= OnOptionValuesChanged;

        _followedOption = Colors.OptionTarget;
        if (_followedOption is not null)
            _followedOption.Values.Changed += OnOptionValuesChanged;
    }

    private void OnOptionValuesChanged(object? sender, EventArgs e) => OnPropertyChanged(nameof(PickerColor));

    private void OnSessionChanged(object? sender, EventArgs e)
    {
        _followedDocument.Changed -= OnDocumentChanged;
        _followedDocument = _activeDocument.Session.Document;
        _followedDocument.Changed += OnDocumentChanged;
        NotifyColorModeChanged();
    }

    // A colour mode change (or undoing one) changes how the colours are shown.
    private void OnDocumentChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (e.SettingsChanged)
            NotifyColorModeChanged();
    }

    private void NotifyColorModeChanged()
    {
        OnPropertyChanged(nameof(ColorMode));
        OnPropertyChanged(nameof(IsMonochrome));
        OnPropertyChanged(nameof(CanChooseSwatches));
        OnPropertyChanged(nameof(CanUsePicker));
        NotifyColorsChanged();
    }

    private void NotifyTargetChanged()
    {
        OnPropertyChanged(nameof(Target));
        OnPropertyChanged(nameof(IsForegroundTarget));
        OnPropertyChanged(nameof(IsBackgroundTarget));
        OnPropertyChanged(nameof(IsForegroundOverridden));
        OnPropertyChanged(nameof(IsBackgroundOverridden));
        OnPropertyChanged(nameof(TargetText));
        OnPropertyChanged(nameof(PickerColor));
    }

    private void NotifyColorsChanged()
    {
        OnPropertyChanged(nameof(ForegroundBrush));
        OnPropertyChanged(nameof(BackgroundBrush));
        OnPropertyChanged(nameof(ForegroundText));
        OnPropertyChanged(nameof(BackgroundText));
        OnPropertyChanged(nameof(ForegroundTip));
        OnPropertyChanged(nameof(BackgroundTip));
        OnPropertyChanged(nameof(PickerColor));
    }

    private static string Tip(string colorText) =>
        string.Format(CultureInfo.CurrentCulture, Strings.ColorsToolbarSwatchTipFormat, colorText);
}
