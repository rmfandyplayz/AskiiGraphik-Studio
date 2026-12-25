// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tools;

/// <summary>
/// A tool's identity, for menus, toolbars and settings (ARCHITECTURE §8.1).
/// </summary>
/// <param name="Id">A stable id, for example "askiiart.text". Never shown to the user.</param>
/// <param name="NameKey">The App's resource key for the tool's localized name.</param>
/// <param name="IconKey">The tool's icon key in the icon lookup (§14.5).</param>
/// <param name="Category">Groups tools in the tool palette, for example "text" or "paint".</param>
/// <remarks>A tool's letter key belongs to its <see cref="ToolGroup"/> (ADR 0049).</remarks>
public sealed record ToolDescriptor(string Id, string NameKey, string IconKey, string Category);

/// <summary>
/// A canvas tool (ARCHITECTURE §8.1). One instance edits one <see cref="Editing.EditingSession"/>,
/// receiving input in cell coordinates and changing the document only through commands.
/// </summary>
public interface ITool
{
    /// <summary>The tool's identity.</summary>
    ToolDescriptor Descriptor { get; }

    /// <summary>
    /// Whether Space + drag pans the canvas while this tool is active. A tool that types text
    /// says no, so Space types a space instead (ADR 0017).
    /// </summary>
    bool AllowsSpacePanning { get; }

    /// <summary>
    /// Whether dragging with the primary button pans the canvas instead of reaching the tool, as the
    /// Hand tool does (ADR 0041). The tool's pointer methods then aren't called for that button.
    /// </summary>
    bool PansWithPrimaryButton { get; }

    /// <summary>True while typed characters go to this tool, so letter keys can't pick another tool.</summary>
    bool IsTakingText { get; }

    /// <summary>
    /// The pointer's shape over <paramref name="cell"/>, which says what a drag from there would do, as over the cells
    /// that the Move tool would move (ADR 0067).
    /// </summary>
    ToolCursor CursorAt(CellPoint cell) => ToolCursor.Normal;

    /// <summary>What the canvas draws on top of the document for this tool.</summary>
    ToolOverlay Overlay { get; }

    /// <summary>Raised when <see cref="Overlay"/> changes.</summary>
    event EventHandler? OverlayChanged;

    /// <summary>The primary pointer button went down.</summary>
    void PointerPressed(ToolPointerInput input);

    /// <summary>The pointer moved, with or without the button held.</summary>
    void PointerMoved(ToolPointerInput input);

    /// <summary>The primary pointer button came up.</summary>
    void PointerReleased(ToolPointerInput input);

    /// <summary>
    /// The secondary pointer button went down (a right click). A tool whose points can be taken away with it, as the
    /// Gradient tool's nodes can (ADR 0084), uses it.
    /// </summary>
    void SecondaryPressed(ToolPointerInput input)
    {
    }

    /// <summary>A key went down. Returns true when the tool used it.</summary>
    bool KeyPressed(ToolKey key, ToolModifiers modifiers);

    /// <summary>
    /// An arrow key went up, reported as <see cref="ToolKey.Left"/>, <see cref="ToolKey.Right"/>,
    /// <see cref="ToolKey.Up"/> or <see cref="ToolKey.Down"/> whatever modifiers are held. A tool that groups presses by
    /// how they're held, as the Move tool's arrow presses are (ADR 0070), uses it.
    /// </summary>
    void ArrowReleased(ToolKey arrow)
    {
    }

    /// <summary>
    /// Shift, Alt or Ctrl (Cmd on macOS) went down or up, so <paramref name="modifiers"/> are held now, though the
    /// pointer hasn't moved. A tool whose gesture follows them, such as a selection drag that Shift makes square or a
    /// move that Shift keeps to an axis, uses it.
    /// </summary>
    void ModifiersChanged(ToolModifiers modifiers)
    {
    }

    /// <summary>
    /// Flips or turns the active layer's selected cells, or all of them when nothing is selected, for a tool that moves
    /// cells and so leaves them floating, as the Move tool and the selection tools do (ADR 0092).
    /// </summary>
    /// <returns>
    /// False for a tool that moves no cells: whoever asked then changes them at once (<see cref="Moving.CellFlips"/>).
    /// </returns>
    bool Reorient(Reorientation change) => false;

    /// <summary>The user typed <paramref name="text"/>. Returns true when the tool used it.</summary>
    bool TextEntered(string text);

    /// <summary>
    /// True while Undo (Ctrl+Z, Cmd+Z on macOS) is the tool's rather than the history's, as it is while a shape is
    /// built point by point: Undo then calls <see cref="Undo"/>, and Redo does nothing unless <see cref="TakesRedo"/>
    /// (ADR 0083). <see cref="OverlayChanged"/> is raised when either changes, even if <see cref="Overlay"/> stays the
    /// same.
    /// </summary>
    bool TakesUndo => false;

    /// <summary>Undo while <see cref="TakesUndo"/>, which takes back the last thing done, such as a point placed.</summary>
    void Undo()
    {
    }

    /// <summary>
    /// True while Redo is the tool's rather than the history's, calling <see cref="Redo"/>, as it is after
    /// <see cref="Undo"/> took back something the tool can do again (ADR 0084).
    /// </summary>
    bool TakesRedo => false;

    /// <summary>Redo while <see cref="TakesRedo"/>, which does again what the last <see cref="Undo"/> took back.</summary>
    void Redo()
    {
    }

    /// <summary>
    /// The options the Tool Options toolbar shows now, in order, for a tool where that depends on what it's doing, as
    /// the Gradient tool's do on its selected node (ADR 0084). Null for a tool that always shows its definition's
    /// (<see cref="ToolDefinition.OptionGroups"/>).
    /// </summary>
    IReadOnlyList<ShownToolOption>? ShownOptions => null;

    /// <summary>Raised when <see cref="ShownOptions"/> changes.</summary>
    event EventHandler? ShownOptionsChanged
    {
        add { }
        remove { }
    }

    /// <summary>Another tool is taking over. Ends any gesture in progress.</summary>
    void Deactivate();
}
