// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.App.Canvas;

/// <summary>
/// Turns how far a mouse wheel or a touchpad scrolls into whole steps, such as a zoom level's or a number's. A gesture's
/// first event always makes one step, so a single notch counts however small a delta the platform reports for it. After
/// that, steps follow the distance scrolled, one per notch's worth, so a touchpad's stream of small events doesn't race
/// through every step.
/// </summary>
internal sealed class WheelSteps
{
    private bool _hasStepped;
    private double _remainder;

    /// <summary>Begins a gesture, forgetting what was left over of the last one.</summary>
    public void Start()
    {
        _hasStepped = false;
        _remainder = 0;
    }

    /// <summary>How many steps a wheel event makes, up or down by sign.</summary>
    public int Take(double delta)
    {
        if (delta == 0)
            return 0;

        if (!_hasStepped)
        {
            _hasStepped = true;
            return Math.Sign(delta);
        }

        _remainder += delta;
        var steps = (int)Math.Truncate(_remainder);
        _remainder -= steps;
        return steps;
    }
}
