// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// One of the eight handles of the Move tool's box (ADR 0096): a corner, or the middle of an edge. On a tilted box, the
/// sides are those it'd have without the tilt.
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

    // The cursors for pulling each way, an eighth of a turn apart, clockwise from straight up.
    private static readonly ToolCursor[] _cursors =
    [
        ToolCursor.TopOrBottomEdge, ToolCursor.TopRightCorner, ToolCursor.SideEdge, ToolCursor.BottomRightCorner,
        ToolCursor.TopOrBottomEdge, ToolCursor.BottomLeftCorner, ToolCursor.SideEdge, ToolCursor.TopLeftCorner
    ];

    /// <summary>
    /// The handles of <paramref name="box"/>: its corners, and the edges long enough on screen for one of their own.
    /// </summary>
    public static IEnumerable<ScaleHandle> Of(MoveBox box, ToolMarkerReach reach)
    {
        var hasRoomAcross = IsLongEnough(box.PointAt(-1, -1), box.PointAt(1, -1));
        var hasRoomDown = IsLongEnough(box.PointAt(-1, -1), box.PointAt(-1, 1));
        return _all.Where(handle => (handle.Across != 0 || hasRoomAcross) && (handle.Down != 0 || hasRoomDown));

        bool IsLongEnough(CanvasPoint from, CanvasPoint to) =>
            reach.DistanceSquared(from, to) >= LeastEdgeInReaches * LeastEdgeInReaches;
    }

    /// <summary>The handle of <paramref name="box"/> nearest to <paramref name="point"/> that it's on, or null.</summary>
    public static ScaleHandle? At(MoveBox box, CanvasPoint point, ToolMarkerReach reach)
    {
        ScaleHandle? nearest = null;
        var nearestDistance = 1.0;
        foreach (var handle in Of(box, reach))
        {
            var place = handle.PlaceOn(box);
            var distance = reach.DistanceSquared(place, point);
            if (distance > nearestDistance || (nearest is not null && distance.Equals(nearestDistance)))
                continue;

            if (handle.IsDeepIn(box, point))
                continue;

            nearest = handle;
            nearestDistance = distance;
        }

        return nearest;
    }

    /// <summary>Where it is on <paramref name="box"/>.</summary>
    public CanvasPoint PlaceOn(MoveBox box) => box.PointAt(Across, Down);

    /// <summary>The cursor over it on <paramref name="box"/>, whose tilt turns it to the nearest one there is.</summary>
    public ToolCursor CursorOn(MoveBox box)
    {
        var angle = Math.Atan2(Across, -Down) * 180 / Math.PI + box.Tilt;
        return _cursors[((int)Math.Round(angle / 45) + _cursors.Length) % _cursors.Length];
    }

    /// <summary>The handle it has become once the box is flipped as <paramref name="box"/> says.</summary>
    public ScaleHandle On(ScaledBox box) =>
        new(box.IsFlippedAcross ? -Across : Across, box.IsFlippedDown ? -Down : Down);

    private bool IsDeepIn(MoveBox box, CanvasPoint point)
    {
        // From -1 at the left or top side to 1 at the other, as the handles' own places are.
        var (cells, at) = (box.Cells, box.ToCells(point));
        var across = 2 * (at.X - cells.X) / cells.Width - 1;
        var down = 2 * (at.Y - cells.Y) / cells.Height - 1;
        return Math.Abs(across) < 1 && Math.Abs(down) < 1 &&
               (Math.Abs(across - Across) > 2 * DeepestInBox || Math.Abs(down - Down) > 2 * DeepestInBox);
    }
}
