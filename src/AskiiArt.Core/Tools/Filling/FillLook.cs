// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Buffers;
using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Selection;

namespace AskiiArt.Core.Tools.Filling;

/// <summary>What Fill puts in its cells. Whatever it doesn't put stays as it was.</summary>
/// <param name="Character">It puts the Character Brush's character in them.</param>
/// <param name="Foreground">It gives the text the FG colour.</param>
/// <param name="Background">It gives the cells the BG colour.</param>
public readonly record struct FillParts(bool Character, bool Foreground, bool Background)
{
    /// <summary>Whether it puts nothing, so there's nothing to fill with.</summary>
    public bool IsNone => this == default;
}

/// <summary>What a fill puts in each cell, kept for as long as the fill is being made (ADR 0088).</summary>
/// <param name="Parts">Which of the rest it puts.</param>
/// <param name="Character">The character.</param>
/// <param name="Foreground">The text's colour, as the document holds it. Unset is the canvas's own ink.</param>
/// <param name="Background">
/// The background colour, as the document holds it. Unset takes backgrounds away, as the BG Brush does.
/// </param>
internal sealed record FillLook(FillParts Parts, Rune Character, CellColor Foreground, CellColor Background)
{
    /// <summary>
    /// The step that fills <paramref name="cells"/> of <paramref name="layer"/>, or null when none would change. A fill
    /// can cover the whole canvas and is made again as it's dragged, so this makes the cell edits itself rather than
    /// through a <see cref="CellEditBuilder"/>, which looks each one up.
    /// </summary>
    public CellEditCommand? Fill(Layer layer, SelectionMask cells)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(cells);

        // The cells that change are only known at the end, so they're gathered in a borrowed array first.
        var edits = ArrayPool<CellEdit>.Shared.Rent(layer.Size.CellCount);
        try
        {
            // In the order of the cells' indexes, as a cell edit command needs them.
            var count = 0;
            for (var y = 0; y < layer.Size.Height; y++)
            {
                var row = layer.GetRow(y);
                foreach (var (column, length) in cells.RunsInRow(y))
                {
                    for (var x = column; x < column + length; x++)
                    {
                        var filled = Paint(row[x]);
                        if (filled == row[x])
                            continue;

                        edits[count] = new CellEdit(y * layer.Size.Width + x, row[x], filled);
                        count++;
                    }
                }
            }

            if (count == 0)
                return null;

            return new CellEditCommand(layer.Id, edits.AsSpan(0, count).ToArray(), UndoStepNames.Fill);
        }
        finally
        {
            ArrayPool<CellEdit>.Shared.Return(edits);
        }
    }

    /// <summary><paramref name="cell"/> once it's filled. A cell with no glyph has no text to colour.</summary>
    public Cell Paint(Cell cell)
    {
        var background = Parts.Background ? Background : cell.Background;
        if (Parts.Character)
            return Cell.FromGlyph(Character, Parts.Foreground ? Foreground : cell.Foreground, background);

        var filled = cell.WithBackground(background);
        return Parts.Foreground && cell.HasGlyph ? filled.WithForeground(Foreground) : filled;
    }
}
