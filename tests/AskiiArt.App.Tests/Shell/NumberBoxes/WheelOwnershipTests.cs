// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.App.Canvas;
using AskiiArt.App.Shell.NumberBoxes;
using Avalonia;

namespace AskiiArt.App.Tests.Shell.NumberBoxes;

/// <summary>Which scrolls a number box takes, so that scrolling something else never changes one by accident.</summary>
public sealed class WheelOwnershipTests
{
    private const ulong AShortWhile = 20;
    private const ulong APause = WheelGestureTracker.GestureGapMilliseconds + 1;

    private static readonly Point _onTheBox = new(100, 10);
    private static readonly Point _elsewhere = new(100, 200);

    private readonly WheelOwnership _wheel = new();
    private ulong _now = 1000;

    [Fact]
    public void AScrollThatBeginsOnTheBox_IsTheBoxs()
    {
        Assert.True(Scroll(APause, _onTheBox, isOver: true));
        Assert.True(_wheel.HasJustBegun);

        Assert.True(Scroll(AShortWhile, _onTheBox, isOver: true));
        Assert.False(_wheel.HasJustBegun);
    }

    [Fact]
    public void AScrollThatBeganElsewhere_IsNeverTheBoxs_HoweverLongItGlides()
    {
        Assert.False(Scroll(APause, _elsewhere, isOver: false));

        for (var glide = 0; glide < 50; glide++)
            Assert.False(Scroll(AShortWhile, _onTheBox, isOver: true));
    }

    [Fact]
    public void AfterAPause_AScrollIsTheBoxs_OnceThePointerWasMovedOntoIt()
    {
        Scroll(APause, _elsewhere, isOver: false);

        Assert.True(Scroll(APause, _onTheBox, isOver: true));
    }

    // As when scrolling the toolbar brings the box under a pointer that never moved.
    [Fact]
    public void WhileThePointerStaysWhereItWasScrolling_NoScrollIsTheBoxs_ThoughItsUnderIt()
    {
        Scroll(APause, _onTheBox, isOver: false);

        Assert.False(Scroll(APause, _onTheBox, isOver: true));
        Assert.False(Scroll(APause, _onTheBox + new Vector(WheelOwnership.StillDistance, 0), isOver: true));

        Assert.True(Scroll(APause, _onTheBox + new Vector(20, 0), isOver: true));
    }

    [Fact]
    public void AScrollOfTheBoxs_StopsAtItsEdge()
    {
        Scroll(APause, _onTheBox, isOver: true);

        Assert.False(Scroll(AShortWhile, _elsewhere, isOver: false));
        Assert.True(Scroll(AShortWhile, _onTheBox, isOver: true));
    }

    private bool Scroll(ulong after, Point pointer, bool isOver)
    {
        _now += after;
        return _wheel.Track(_now, pointer, isOver);
    }
}
