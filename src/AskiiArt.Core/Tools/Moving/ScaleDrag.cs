// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>What a <see cref="ScaleDrag"/> makes of a box.</summary>
/// <param name="Box">The box, in whole cells and at least one each way.</param>
/// <param name="IsFlippedAcross">Whether a side went past the one across from it, so left and right have swapped.</param>
/// <param name="IsFlippedDown">The same for top and bottom.</param>
internal readonly record struct ScaledBox(CellRect Box, bool IsFlippedAcross, bool IsFlippedDown);

/// <summary>
/// A drag of one of a box's handles (ADR 0096), as in Adobe Illustrator: the sides it holds follow the pointer in whole
/// cells while the ones across from them stay. Shift keeps the box's proportions, and Alt (Option on a Mac) scales it
/// about its middle. A side dragged past the one across from it flips the box.
/// </summary>
/// <param name="handle">The handle.</param>
/// <param name="start">The box as the drag found it.</param>
/// <param name="reach">Where the box can go, which holds <paramref name="start"/>.</param>
/// <param name="press">Where the drag started, so that the sides move as far as the pointer has.</param>
internal sealed class ScaleDrag(ScaleHandle handle, CellRect start, CellRect reach, CanvasPoint press)
{
    private readonly Axis _across = new(start.Left, start.Right, reach.Left, reach.Right, handle.Across);
    private readonly Axis _down = new(start.Top, start.Bottom, reach.Top, reach.Bottom, handle.Down);

    /// <summary>The handle that's dragged, as it was at the start.</summary>
    public ScaleHandle Handle => handle;

    /// <summary>The box with the pointer at <paramref name="pointer"/>.</summary>
    public ScaledBox BoxAt(CanvasPoint pointer, ToolModifiers modifiers)
    {
        var across = pointer.X - press.X;
        var down = pointer.Y - press.Y;
        var isAboutMiddle = modifiers.HasFlag(ToolModifiers.Alt);
        var (left, right) = (0, 0);
        var (top, bottom) = (0, 0);
        var (flipsAcross, flipsDown) = (false, false);
        if (modifiers.HasFlag(ToolModifiers.Shift))
        {
            var ratioAcross = _across.RatioAt(across, isAboutMiddle);
            var ratioDown = _down.RatioAt(down, isAboutMiddle);
            flipsAcross = ratioAcross < 0;
            flipsDown = ratioDown < 0;

            // The side that's dragged farthest says how large the box gets, as far as it has room both ways.
            var ratio = Math.Max(Math.Abs(ratioAcross ?? 0), Math.Abs(ratioDown ?? 0));
            ratio = Math.Min(ratio, _across.MostRatio(flipsAcross, isAboutMiddle));
            ratio = Math.Min(ratio, _down.MostRatio(flipsDown, isAboutMiddle));
            (left, right) = _across.Scaled(ratio, flipsAcross, isAboutMiddle);
            (top, bottom) = _down.Scaled(ratio, flipsDown, isAboutMiddle);
        }
        else
        {
            (left, right, flipsAcross) = _across.Dragged(across, isAboutMiddle);
            (top, bottom, flipsDown) = _down.Dragged(down, isAboutMiddle);
        }

        return new ScaledBox(CellRect.FromEdges(left, top, right, bottom), flipsAcross, flipsDown);
    }

    // The box along one axis, from Low to High, with the side that's dragged: the low one (-1), the high one (1) or
    // neither (0).
    private readonly record struct Axis(int Low, int High, int Least, int Most, int Side)
    {
        private int Size => High - Low;

        // The side across from the dragged one, which stays where it is.
        private int Fixed => Side > 0 ? Low : High;

        // The sides once the dragged one has moved by a distance.
        public (int Low, int High, bool IsFlipped) Dragged(double distance, bool isAboutMiddle)
        {
            if (Side == 0)
                return (Low, High, false);

            if (isAboutMiddle)
                return DraggedAboutMiddle(distance);

            var moved = Math.Clamp(Whole((Side > 0 ? High : Low) + distance), Least, Most);
            if (moved == Fixed)
                moved = Fixed + Side;

            return moved > Fixed ? (Fixed, moved, Side < 0) : (moved, Fixed, Side > 0);
        }

        // Both sides move as many cells, so the middle stays exactly where it is.
        private (int Low, int High, bool IsFlipped) DraggedAboutMiddle(double distance)
        {
            var cells = Math.Clamp(Whole(distance * Side), Math.Max(Least - High, Low - Most),
                Math.Min(Low - Least, Most - High));
            if (Size + 2 * cells == 0)
                cells++;

            var (low, high) = (Low - cells, High + cells);
            return low < high ? (low, high, false) : (high, low, true);
        }

        // How large the size gets against what it was, below zero once the side is past the other, or null when neither
        // side is dragged.
        public double? RatioAt(double distance, bool isAboutMiddle)
        {
            if (Side == 0)
                return null;

            return 1 + distance * Side * (isAboutMiddle ? 2 : 1) / Size;
        }

        // The largest ratio there's room for.
        public double MostRatio(bool isFlipped, bool isAboutMiddle)
        {
            if (Side == 0 || isAboutMiddle)
                return Math.Min(Low + High - 2.0 * Least, 2.0 * Most - Low - High) / Size;

            var goesUp = Side > 0 != isFlipped;
            return (double)(goesUp ? Most - Fixed : Fixed - Least) / Size;
        }

        // The sides at a ratio, from the fixed side, or about the middle, where half a cell left over goes back.
        public (int Low, int High) Scaled(double ratio, bool isFlipped, bool isAboutMiddle)
        {
            var size = Math.Max(1, Whole(Size * ratio));
            if (Side == 0 || isAboutMiddle)
            {
                var low = Math.Clamp((int)Math.Floor((Low + High - size) / 2.0), Least, Math.Max(Least, Most - size));
                return (low, low + size);
            }

            var goesUp = Side > 0 != isFlipped;
            return goesUp ? (Fixed, Fixed + size) : (Fixed - size, Fixed);
        }

        private static int Whole(double value) => (int)Math.Floor(value + 0.5);
    }
}
