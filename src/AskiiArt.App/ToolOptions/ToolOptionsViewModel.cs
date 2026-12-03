// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Collections.ObjectModel;
using System.ComponentModel;
using AskiiArt.App.Canvas;
using AskiiArt.App.Painting;
using AskiiArt.App.Resources;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Options;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AskiiArt.App.ToolOptions;

/// <summary>
/// What the Tool Options toolbar shows: the chosen tool's options, built from its option groups as data (ADR 0047), or
/// the ones the tool says count now, such as a gradient's selected node's (ADR 0084), and a warning when the tool can't
/// be used with them in this document. Changing an option changes the value that every tool of its group shares. One
/// lives as long as the app does.
/// </summary>
internal sealed class ToolOptionsViewModel : ObservableObject, IDisposable
{
    private readonly CanvasViewModel _canvas;
    private readonly PaintColorsViewModel _colors;
    private readonly Action? _showGlyphPicker;
    private readonly ObservableCollection<ToolOptionItem> _items = [];

    // What each item shows, in the items' order.
    private readonly List<ShownToolOption> _shown = [];
    private IReadOnlyList<ToolOptionValues> _values = [];
    private Document? _document;

    /// <summary>Creates what the toolbar shows for <paramref name="canvas"/>'s chosen tool.</summary>
    /// <param name="canvas">The canvas, whose chosen tool and document the toolbar follows.</param>
    /// <param name="colors">
    /// What the Color and Swatches windows change, which the swatch of a colour option takes over (ADR 0085).
    /// </param>
    /// <param name="showGlyphPicker">
    /// Shows where a character option's character is chosen, the Characters window (ADR 0053), or null if nowhere.
    /// </param>
    public ToolOptionsViewModel(CanvasViewModel canvas, PaintColorsViewModel colors, Action? showGlyphPicker = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(colors);

        _canvas = canvas;
        _colors = colors;
        _showGlyphPicker = showGlyphPicker;
        Items = new ReadOnlyObservableCollection<ToolOptionItem>(_items);
        canvas.PropertyChanged += OnCanvasChanged;
        colors.PropertyChanged += OnColorsChanged;
        FollowDocument(canvas.Session.Document);
        Update();
    }

    /// <summary>
    /// The chosen tool's options, in order. Empty when it has none. Items come and go one by one, so an option that
    /// stays keeps its control, and so whatever the user is in the middle of with it.
    /// </summary>
    public ReadOnlyObservableCollection<ToolOptionItem> Items { get; }

    /// <summary>Whether the chosen tool has any options.</summary>
    public bool HasOptions => Items.Count > 0;

    /// <summary>Why the chosen tool can't be used with these options in this document, or null when it can.</summary>
    public string? Warning { get; private set; }

    /// <summary>Whether there's a <see cref="Warning"/>.</summary>
    public bool HasWarning => Warning is not null;

    /// <summary>
    /// Says that the user let go of the control that was changing an option, so the changes it made can count as one.
    /// </summary>
    public void EndAdjustment()
    {
        foreach (var values in _values)
            values.EndAdjustment();
    }

    public void Dispose()
    {
        _canvas.PropertyChanged -= OnCanvasChanged;
        _colors.PropertyChanged -= OnColorsChanged;
        FollowValues([]);
        FollowDocument(null);
    }

    // The warning goes by the options of the tool's groups, whether they're shown now or not.
    private void Update()
    {
        var shown = _canvas.ShownToolOptions;
        var values = _canvas.SelectedTool.OptionGroups.Select(group => _canvas.ToolSettings.For(group));
        FollowValues([.. values.Concat(shown.Select(option => option.Values)).Distinct()]);
        if (!shown.SequenceEqual(_shown))
        {
            ShowItems(shown);
            OnPropertyChanged(nameof(HasOptions));
        }

        UpdateWarning();
    }

    private void ShowItems(IReadOnlyList<ShownToolOption> shown)
    {
        for (var index = _shown.Count - 1; index >= 0; index--)
        {
            if (!shown.Contains(_shown[index]))
                RemoveItem(index);
        }

        for (var index = 0; index < shown.Count; index++)
        {
            if (index < _shown.Count && _shown[index] == shown[index])
                continue;

            var (values, option) = shown[index];
            _shown.Insert(index, shown[index]);
            _items.Insert(index, ToolOptionItem.Create(option, values, _colors, _showGlyphPicker));
        }

        // Options keep their order, so this only removes any if one moved, whose item was made anew above.
        while (_shown.Count > shown.Count)
            RemoveItem(_shown.Count - 1);
    }

    private void RemoveItem(int index)
    {
        _shown.RemoveAt(index);
        _items.RemoveAt(index);
    }

    private void UpdateWarning()
    {
        var warningKey = _canvas.SelectedTool.WarningFor?.Invoke(_canvas.ToolSettings, _canvas.Session.Document);
        var warning = warningKey is null ? null : UiText.Get(warningKey);
        if (warning == Warning)
            return;

        Warning = warning;
        OnPropertyChanged(nameof(Warning));
        OnPropertyChanged(nameof(HasWarning));
    }

    private void FollowValues(IReadOnlyList<ToolOptionValues> values)
    {
        foreach (var followed in _values)
        {
            followed.Changed -= OnValuesChanged;
            followed.ChoicesChanged -= OnValuesChanged;
        }

        _values = values;
        foreach (var followed in _values)
        {
            followed.Changed += OnValuesChanged;
            followed.ChoicesChanged += OnValuesChanged;
        }
    }

    private void FollowDocument(Document? document)
    {
        if (_document is not null)
            _document.Changed -= OnDocumentChanged;

        _document = document;
        if (_document is not null)
            _document.Changed += OnDocumentChanged;
    }

    private void OnCanvasChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CanvasViewModel.SelectedTool) or nameof(CanvasViewModel.ShownToolOptions))
        {
            Update();
        }
        else if (e.PropertyName == nameof(CanvasViewModel.Session))
        {
            FollowDocument(_canvas.Session.Document);
            UpdateWarning();
        }
    }

    // What the windows change, and how the document holds colours, show on the colour options' swatches.
    private void OnColorsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(PaintColorsViewModel.Target) or nameof(PaintColorsViewModel.ColorMode)))
            return;

        foreach (var item in Items.OfType<ColorToolOptionItem>())
            item.Refresh();
    }

    // A value can change from elsewhere too, such as the [ and ] keys on the canvas, and so can the choices, such as
    // the user's ramps in the Ramps window. A ramp's characters decide whether it fits.
    private void OnValuesChanged(object? sender, EventArgs e)
    {
        foreach (var item in Items)
            item.Refresh();

        UpdateWarning();
    }

    // Such as the character set, which decides whether a ramp fits.
    private void OnDocumentChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (e.SettingsChanged)
            UpdateWarning();
    }
}
