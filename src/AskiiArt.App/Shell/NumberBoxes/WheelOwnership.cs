// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Canvas;
using Avalonia;

namespace AskiiArt.App.Shell.NumberBoxes;

/// <summary>
/// Decides whether a scroll is meant for a control the pointer is over, such as a number box, or for what's around it
/// (ADR 0090). A scroll belongs to what it began on until it stops, its glide included, so one that carries the control
/// under the pointer never changes it. The next scroll doesn't either while the pointer stays where it was, since the
/// user is then most likely still scrolling. Moving the pointer is what says that the control is meant.
/// </summary>
internal sealed class WheelOwnership
{
    // How far the pointer can go, in logical pixels, and still count as staying where it was: a hand on a wheel is never
    // quite still.
    internal const double StillDistance = 4;

    private ulong? _lastTimestamp;
    private Point _lastElsewhere;
    private bool _wasElsewhere;
    private bool _isOwned;

    /// <summary>Whether the last event tracked began a scroll, rather than carried one on.</summary>
    public bool HasJustBegun { get; private set; }

    /// <summary>
    /// Whether the control may take the wheel event at <paramref name="timestamp"/>, in milliseconds. It has to be told
    /// of every event in the window, over the control or not.
    /// </summary>
    /// <param name="timestamp">When the event happened, in milliseconds.</param>
    /// <param name="pointer">Where the pointer is in the window.</param>
    /// <param name="isOverControl">Whether that's over the control.</param>
    public bool Track(ulong timestamp, Point pointer, bool isOverControl)
    {
        HasJustBegun = _lastTimestamp is not { } last || timestamp < last ||
                       timestamp - last > WheelGestureTracker.GestureGapMilliseconds;
        _lastTimestamp = timestamp;
        if (HasJustBegun)
        {
            var isStill = _wasElsewhere && Point.Distance(pointer, _lastElsewhere) <= StillDistance;
            _isOwned = isOverControl && !isStill;
        }

        _wasElsewhere = !_isOwned;
        if (_wasElsewhere)
            _lastElsewhere = pointer;

        return _isOwned && isOverControl;
    }
}
