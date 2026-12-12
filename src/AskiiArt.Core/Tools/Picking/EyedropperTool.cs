// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Brush;

namespace AskiiArt.Core.Tools.Picking;

/// <summary>
/// The Eyedropper (ADR 0088): a click picks the cell's character, Shift+click its text colour and Ctrl+click
/// (Cmd+click on macOS) its background colour, the two together both colours, and Alt+click (Option+click)
/// everything. It picks what the canvas shows, every visible layer together, goes on picking while it's dragged, and
/// stays the active tool afterwards. A picked character is the one the Character Brush, the Line tool, the shapes and
/// Fill share. Esc while picking gives back what was chosen before. Nothing in the document changes.
/// </summary>
public sealed class EyedropperTool : ITool
{
    /// <summary>The tool's id.</summary>
    public const string Id = "askiiart.eyedropper";

    private readonly CellPicker _picker;

    /// <summary>Creates the tool for <paramref name="context"/>'s session.</summary>
    public EyedropperTool(ToolContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _picker = new CellPicker(context.Session, context.Colors, context.Settings.For(CharacterBrushOptions.Group));
    }

    /// <summary>Never raised: the tool draws nothing on the canvas.</summary>
    public event EventHandler? OverlayChanged
    {
        add { }
        remove { }
    }

    /// <summary>The tool's identity. The name key is the App's resource key.</summary>
    public static ToolDescriptor ToolDescriptor { get; } = new(Id, "ToolEyedropper", "tool.eyedropper", "paint");

    /// <summary>
    /// Registers the tool, as DI does. Its options show the character picked last, as the colours show beside the
    /// tools.
    /// </summary>
    public static ToolDefinition Definition { get; } = new(ToolDescriptor, context => new EyedropperTool(context))
    {
        OptionGroups = [CharacterBrushOptions.Group]
    };

    /// <inheritdoc/>
    public ToolDescriptor Descriptor => ToolDescriptor;

    /// <summary>True: Space + drag pans.</summary>
    public bool AllowsSpacePanning => true;

    /// <summary>False: clicking picks.</summary>
    public bool PansWithPrimaryButton => false;

    /// <summary>False: the tool takes no text.</summary>
    public bool IsTakingText => false;

    /// <summary>Nothing.</summary>
    public ToolOverlay Overlay => ToolOverlay.None;

    /// <summary>Starts picking what the modifiers held now say, which the rest of the drag picks too.</summary>
    public void PointerPressed(ToolPointerInput input) => _picker.Start(input.Cell, PartsFor(input.Modifiers));

    /// <summary>Picks from each cell a drag reaches.</summary>
    public void PointerMoved(ToolPointerInput input) => _picker.MoveTo(input.Cell);

    /// <inheritdoc/>
    public void PointerReleased(ToolPointerInput input) => _picker.End();

    /// <summary>
    /// Esc while picking gives back what was chosen before. Otherwise Esc isn't the tool's, so the App switches to the
    /// Hand tool (ADR 0041).
    /// </summary>
    public bool KeyPressed(ToolKey key, ToolModifiers modifiers)
    {
        if (key != ToolKey.Escape || !_picker.IsPicking)
            return false;

        _picker.Cancel();
        return true;
    }

    /// <summary>The tool takes no text.</summary>
    public bool TextEntered(string text) => false;

    /// <summary>Keeps what was picked so far.</summary>
    public void Deactivate() => _picker.End();

    private static PickedParts PartsFor(ToolModifiers modifiers)
    {
        if (modifiers.HasFlag(ToolModifiers.Alt))
            return PickedParts.All;

        var parts = PickedParts.None;
        if (modifiers.HasFlag(ToolModifiers.Shift))
            parts |= PickedParts.Foreground;

        if (modifiers.HasFlag(ToolModifiers.Command))
            parts |= PickedParts.Background;

        return parts == PickedParts.None ? PickedParts.Character : parts;
    }
}
