// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Compositing;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tools.Picking;

/// <summary>What a pick takes from a cell.</summary>
[Flags]
internal enum PickedParts
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>The character, which becomes the one the Character Brush, the shapes and Fill share.</summary>
    Character = 1,

    /// <summary>The text colour, which becomes the FG colour.</summary>
    Foreground = 2,

    /// <summary>The background colour, which becomes the BG colour.</summary>
    Background = 4,

    /// <summary>Both colours.</summary>
    Colors = Foreground | Background,

    /// <summary>Everything.</summary>
    All = Character | Colors
}

/// <summary>
/// Picks characters and colours up from the canvas, for the Eyedropper and for the tools that pick with Alt+click
/// (ADR 0088). It takes what the canvas shows, every visible layer together, so it works on a locked or hidden layer
/// too. It goes on picking while it's dragged, and <see cref="Cancel"/> gives back what was chosen before.
/// </summary>
/// <param name="session">The document picked from.</param>
/// <param name="colors">The current colours, which picked ones replace.</param>
/// <param name="character">
/// The values of <see cref="CharacterBrushOptions.Group"/>, for a tool that picks characters, or null.
/// </param>
internal sealed class CellPicker(EditingSession session, PaintColors colors, ToolOptionValues? character = null)
{
    private PickedParts _parts;

    // The cell a pick last read, so moving within a cell doesn't read it again.
    private CellPoint _lastCell;

    // What the pick replaces, which Cancel gives back.
    private (Rune? Glyph, CellColor Foreground, CellColor Background) _before;

    /// <summary>Whether a pick is in progress.</summary>
    public bool IsPicking => _parts != PickedParts.None;

    /// <summary>
    /// Starts picking <paramref name="parts"/>, from <paramref name="point"/> first. A monochrome document shows no
    /// colours, and picking them there would only lose the ones chosen, so there's nothing to pick but the character.
    /// </summary>
    public void Start(CellPoint point, PickedParts parts)
    {
        if (session.Document.ColorMode == ColorMode.Monochrome)
            parts &= PickedParts.Character;

        _parts = parts;
        if (!IsPicking)
            return;

        _before = (character?.Get(CharacterBrushOptions.Character), colors.Foreground, colors.Background);
        Pick(point);
    }

    /// <summary>Picks from <paramref name="point"/> too, if a pick is in progress and it's another cell.</summary>
    public void MoveTo(CellPoint point)
    {
        if (IsPicking && point != _lastCell)
            Pick(point);
    }

    /// <summary>Ends the pick, keeping what it picked last.</summary>
    public void End() => _parts = PickedParts.None;

    /// <summary>Ends the pick and gives back what was chosen before it.</summary>
    public void Cancel()
    {
        if (!IsPicking)
            return;

        if (_before.Glyph is { } glyph)
            character?.Set(CharacterBrushOptions.Character, glyph);

        colors.Set(_before.Foreground, _before.Background);
        End();
    }

    private void Pick(CellPoint point)
    {
        _lastCell = point;
        var document = session.Document;
        if (!document.CanvasSize.Contains(point))
            return;

        var shown = Compositor.CompositeCell(document.ActiveFrame, point);
        if (_parts.HasFlag(PickedParts.Character))
        {
            // A cell with no character to draw with, such as an empty one or a space, gives nothing, not even its
            // colours, so a stray pick doesn't lose them.
            if (!shown.HasGlyph || !GlyphToolOption.Allows(shown.Glyph))
                return;

            character?.Set(CharacterBrushOptions.Character, shown.Glyph);
        }

        // A cell with no glyph shows no text colour, so it gives none, as does one in the canvas's own ink.
        var foreground = _parts.HasFlag(PickedParts.Foreground) ? shown.Foreground : colors.Foreground;
        var background = _parts.HasFlag(PickedParts.Background) ? shown.Background : colors.Background;
        colors.Set(foreground, background);
    }
}
