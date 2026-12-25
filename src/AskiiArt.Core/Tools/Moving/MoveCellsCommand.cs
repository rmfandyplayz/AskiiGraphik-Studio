// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Runtime.CompilerServices;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// One step of a floating move (ADRs 0066, 0070): the moving cells are lifted from where they are, putting back what lies
/// under them there, and written where they land, replacing what was there, which the command keeps to put back in turn.
/// The cells that land are the ones lifted, unless the step flips or turns them (ADR 0092).
/// It works on plain arrays rather than a <see cref="CellEditBuilder"/>, and reports the cells it changes together as
/// the rect that holds them, because a move of a whole 500 × 500 layer makes a new one every time the pointer reaches
/// another cell.
/// </summary>
internal sealed class MoveCellsCommand : IDocumentCommand
{
    private const long FixedOverheadInBytes = 64;

    private readonly Guid _layerId;
    private readonly LiftedCells? _lifted;
    private readonly PlacedCell[] _cells;
    private readonly int[] _landings;
    private readonly Cell[] _covered;
    private readonly string _stepNameKey;

    /// <param name="layerId">The layer the cells are on.</param>
    /// <param name="lifted">
    /// The cells as they are before the step, or null when they aren't on the layer yet, as before a paste.
    /// </param>
    /// <param name="cells">The cells that land, with something in each. They aren't changed.</param>
    /// <param name="landings">Where each cell lands, as a cell index, or -1 when it lands off the canvas.</param>
    /// <param name="stepNameKey">The step's name, such as a Move or a Paste.</param>
    public MoveCellsCommand(Guid layerId, LiftedCells? lifted, PlacedCell[] cells, int[] landings, string stepNameKey)
    {
        _layerId = layerId;
        _lifted = lifted;
        _cells = cells;
        _landings = landings;
        _covered = new Cell[cells.Length];
        _stepNameKey = stepNameKey;
    }

    /// <inheritdoc/>
    public string StepNameKey => _stepNameKey;

    /// <summary>
    /// What lies under each cell where it lands, once the step is applied: what the next step puts back as it lifts the
    /// cell from there.
    /// </summary>
    public Cell[] Covered => _covered;

    /// <summary>
    /// The cells, where they're lifted from and land, and what they cover there. Cells that were flipped or turned are
    /// others than the ones lifted, so both count.
    /// </summary>
    public long EstimatedMemoryInBytes
    {
        get
        {
            var landing = (long)_cells.Length *
                          (Unsafe.SizeOf<PlacedCell>() + sizeof(int) + Unsafe.SizeOf<Cell>());
            if (_lifted is null)
                return FixedOverheadInBytes + landing;

            var liftedCellSize = ReferenceEquals(_lifted.Cells, _cells) ? 0 : Unsafe.SizeOf<PlacedCell>();
            return FixedOverheadInBytes + landing + ((long)_lifted.Cells.Length * (liftedCellSize + sizeof(int)));
        }
    }

    /// <inheritdoc/>
    public void Apply(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);

        // Every cell is lifted before any lands, since a cell can land where another one was.
        var layer = document.GetLayer(_layerId);
        var changed = new ChangedCells(layer.Size.Width);
        if (_lifted is not null)
            PutBack(layer, ref changed, _lifted.Places, _lifted.Under);

        for (var index = 0; index < _cells.Length; index++)
        {
            var landing = _landings[index];
            if (landing < 0)
                continue;

            _covered[index] = layer.GetCell(landing);
            changed.Set(layer, landing, _cells[index].Cell);
        }

        changed.Report(layer);
    }

    /// <inheritdoc/>
    public void Revert(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var layer = document.GetLayer(_layerId);
        var changed = new ChangedCells(layer.Size.Width);
        PutBack(layer, ref changed, _landings, _covered);
        if (_lifted is not null)
        {
            for (var index = 0; index < _lifted.Cells.Length; index++)
            {
                var from = _lifted.Places[index];
                if (from >= 0)
                    changed.Set(layer, from, _lifted.Cells[index].Cell);
            }
        }

        changed.Report(layer);
    }

    private static void PutBack(Layer layer, ref ChangedCells changed, int[] places, Cell[] under)
    {
        for (var index = 0; index < places.Length; index++)
        {
            if (places[index] >= 0)
                changed.Set(layer, places[index], under[index]);
        }
    }

    // Sets cells without reporting each, and keeps the rect that holds the ones that changed, to report once.
    private struct ChangedCells(int width)
    {
        private int _left = int.MaxValue;
        private int _top = int.MaxValue;
        private int _right = int.MinValue;
        private int _bottom = int.MinValue;

        public void Set(Layer layer, int index, Cell cell)
        {
            if (!layer.SetCellUnreported(index, cell))
                return;

            var (y, x) = Math.DivRem(index, width);
            _left = Math.Min(_left, x);
            _top = Math.Min(_top, y);
            _right = Math.Max(_right, x + 1);
            _bottom = Math.Max(_bottom, y + 1);
        }

        public readonly void Report(Layer layer)
        {
            if (_left <= _right)
                layer.ReportChangedCells(CellRect.FromEdges(_left, _top, _right, _bottom));
        }
    }
}

/// <summary>Where a move's cells are before a step of it lifts them.</summary>
/// <param name="Cells">The cells.</param>
/// <param name="Places">Where each is, as a cell index, or -1 when it's off the canvas.</param>
/// <param name="Under">What lies under each there, which is put back as it's lifted.</param>
internal sealed record LiftedCells(PlacedCell[] Cells, int[] Places, Cell[] Under);
