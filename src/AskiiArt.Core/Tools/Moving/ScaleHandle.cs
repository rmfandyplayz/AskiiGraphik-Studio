// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// One of the eight handles of the Move tool's box (ADR 0096): a corner, or the middle of an edge.
/// </summary>
/// <param name="Across">The side it scales: -1 for the left one, 1 for the right one, and 0 for neither.</param>
/// <param name="Down">The side it scales: -1 for the top, 1 for the bottom, and 0 for neither.</param>
internal readonly record struct ScaleHandle(int Across, int Down)
{
    // How long an edge has to be for its own handle, against how far a handle reaches: enough that it doesn't meet the
    // corners'.
    private const int LeastEdgeInReaches = 4;

    // How far into the box a handle can be hit, as a part of the box, so there's always room to drag the art itself.
    private const double DeepestInBox = 0.25;

    // The corners come first, so they win where a small box brings handles together.
    private static readonly ScaleHandle[] _all =
        [new(-1, -1), new(1, -1), new(-1, 1), new(1, 1), new(0, -1), new(0, 1), new(-1, 0), new(1, 0)];

    /// <summary>The cursor over it.</summary>
    public ToolCursor Cursor => (Across, Down) switch
    {
        (0, _) => ToolCursor.TopOrBottomEdge,
        (_, 0) => ToolCursor.SideEdge,
        (-1, -1) => ToolCursor.TopLeftCorner,
        (1, -1) => ToolCursor.TopRightCorner,
        (-1, _) => ToolCursor.BottomLeftCorner,
        _ => ToolCursor.BottomRightCorner
    };

    /// <summary>
    /// The handles of <paramref name="box"/>: its corners, and the edges long enough on screen for one of their own.
    /// </summary>
    public static IEnumerable<ScaleHandle> Of(CellRect box, ToolMarkerReach reach) =>
        _all.Where(handle => (handle.Across != 0 || box.Width >= LeastEdgeInReaches * reach.Across) &&
                             (handle.Down != 0 || box.Height >= LeastEdgeInReaches * reach.Down));

    /// <summary>The handle of <paramref name="box"/> nearest to <paramref name="point"/> that it's on, or null.</summary>
    public static ScaleHandle? At(CellRect box, CanvasPoint point, ToolMarkerReach reach)
    {
        ScaleHandle? nearest = null;
        var nearestDistance = 1.0;
        foreach (var handle in Of(box, reach))
        {
            var place = handle.PlaceOn(box);
            var distance = reach.DistanceSquared(place, point);
            if (distance > nearestDistance || (nearest is not null && distance.Equals(nearestDistance)))
                continue;

            if (IsDeepIn(box, place, point))
                continue;

            nearest = handle;
            nearestDistance = distance;
        }

        return nearest;
    }

    /// <summary>Where it is on <paramref name="box"/>.</summary>
    public CanvasPoint PlaceOn(CellRect box) =>
        new(box.X + (Across + 1) * box.Width / 2.0, box.Y + (Down + 1) * box.Height / 2.0);

    /// <summary>The handle it has become once the box is flipped as <paramref name="box"/> says.</summary>
    public ScaleHandle On(ScaledBox box) =>
        new(box.IsFlippedAcross ? -Across : Across, box.IsFlippedDown ? -Down : Down);

    private static bool IsDeepIn(CellRect box, CanvasPoint handle, CanvasPoint point)
    {
        var isInside = point.X > box.Left && point.X < box.Right && point.Y > box.Top && point.Y < box.Bottom;
        return isInside && (Math.Abs(point.X - handle.X) > box.Width * DeepestInBox ||
                            Math.Abs(point.Y - handle.Y) > box.Height * DeepestInBox);
    }
}
