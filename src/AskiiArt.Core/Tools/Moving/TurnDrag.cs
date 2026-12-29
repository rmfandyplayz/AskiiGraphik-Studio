// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// A drag of the knob that turns a move's box about its middle (ADR 0097), in whole degrees. Shift takes it to the
/// nearest 15° and Ctrl (Cmd on a Mac) to the nearest 45°, counted from the box standing upright. With Alt (Option on a
/// Mac) the box is turned as though cells were square, as Ctrl+Shift moves along the diagonals of such cells.
/// </summary>
/// <param name="middle">What the box turns about.</param>
/// <param name="press">Where the drag started, so that the box turns only as far as the pointer goes round.</param>
/// <param name="start">How the drag found the box.</param>
/// <param name="cellWidthToHeight">How wide a cell looks next to its height.</param>
internal sealed class TurnDrag(CanvasPoint middle, CanvasPoint press, BoxTurn start, double cellWidthToHeight)
{
    private const double FineStep = 15;
    private const double CoarseStep = 45;

    /// <summary>
    /// How the box is turned with the pointer at <paramref name="pointer"/>, or null while it's as the drag found it,
    /// with the pointer where the drag started and no key held.
    /// </summary>
    public BoxTurn? TurnAt(CanvasPoint pointer, ToolModifiers modifiers)
    {
        if (pointer == press && modifiers == ToolModifiers.None)
            return null;

        var keepsLook = !modifiers.HasFlag(ToolModifiers.Alt);
        var degrees = StepFor(modifiers) is { } step
            ? RoundedTo(step, start.Degrees + PointerTurn(pointer, keepsLook: true))
            : RoundedTo(1, StartIn(keepsLook) + PointerTurn(pointer, keepsLook));
        return new BoxTurn(BoxTurn.Normalized(degrees), keepsLook);
    }

    // A step is chosen as the drag looks on screen, also with Alt, so that Alt gives the same angle the other way.
    private static double? StepFor(ToolModifiers modifiers)
    {
        if (modifiers.HasFlag(ToolModifiers.Command))
            return CoarseStep;

        return modifiers.HasFlag(ToolModifiers.Shift) ? FineStep : null;
    }

    private static double RoundedTo(double step, double degrees) =>
        step * Math.Round(degrees / step, MidpointRounding.AwayFromZero);

    // How far the pointer has gone round the middle.
    private double PointerTurn(CanvasPoint pointer, bool keepsLook) =>
        DirectionOf(pointer, keepsLook) - DirectionOf(press, keepsLook);

    // The clockwise angle from straight up to a point, seen from the middle.
    private double DirectionOf(CanvasPoint point, bool keepsLook) => AngleOf(
        (point.X - middle.X) * BoxTurn.CellWidthFor(keepsLook, cellWidthToHeight), middle.Y - point.Y);

    // The box's angle at the start, reckoned either way. The top of the box points the same way on screen, so that the
    // knob stays under the pointer when Alt goes down or up without a step.
    private double StartIn(bool keepsLook)
    {
        if (keepsLook == start.KeepsLook)
            return start.Degrees;

        var (sine, cosine) = Math.SinCos(start.Degrees * Math.PI / 180);
        return AngleOf(keepsLook ? sine * cellWidthToHeight : sine / cellWidthToHeight, cosine);
    }

    private static double AngleOf(double right, double up) => Math.Atan2(right, up) * 180 / Math.PI;
}
