// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;

namespace AskiiArt.Core.Tests.Documents;

public sealed class OklabColorTests
{
    // The values OKLab's author gives for these.
    [Theory]
    [InlineData(0, 0, 0, 0, 0, 0)]
    [InlineData(255, 255, 255, 1, 0, 0)]
    [InlineData(255, 0, 0, 0.628, 0.225, 0.126)]
    [InlineData(0, 255, 0, 0.866, -0.234, 0.179)]
    [InlineData(0, 0, 255, 0.452, -0.032, -0.312)]
    public void AnRgbColour_HasItsOklabValues(byte red, byte green, byte blue, double lightness, double greenToRed,
        double blueToYellow)
    {
        var color = OklabColor.FromRgb(new RgbColor(red, green, blue));

        Assert.Equal(lightness, color.Lightness, 3);
        Assert.Equal(greenToRed, color.GreenToRed, 3);
        Assert.Equal(blueToYellow, color.BlueToYellow, 3);
    }

    [Fact]
    public void EveryRgbColour_ComesBackAsItWas()
    {
        for (var red = 0; red <= 255; red += 15)
        {
            for (var green = 0; green <= 255; green += 15)
            {
                for (var blue = 0; blue <= 255; blue += 15)
                {
                    var color = new RgbColor((byte)red, (byte)green, (byte)blue);
                    Assert.Equal(color, OklabColor.FromRgb(color).ToRgb());
                }
            }
        }
    }

    // The middle of the RGB values of blue and yellow is a grey, and of red and green a dark brown.
    [Fact]
    public void AMix_StaysAsLightAsWhatItsMixedFrom()
    {
        var red = OklabColor.FromRgb(new RgbColor(255, 0, 0));
        var green = OklabColor.FromRgb(new RgbColor(0, 255, 0));

        var middle = OklabColor.FromRgb(OklabColor.Lerp(red, green, 0.5).ToRgb());

        Assert.Equal((red.Lightness + green.Lightness) / 2, middle.Lightness, 2);
        Assert.Equal(red, OklabColor.Lerp(red, green, 0));
        Assert.Equal(green, OklabColor.Lerp(red, green, 1));
    }

    [Fact]
    public void WhatRgbCantShow_IsCutOff()
    {
        Assert.Equal(new RgbColor(255, 255, 255), new OklabColor(1.2, 0, 0).ToRgb());
        Assert.Equal(new RgbColor(0, 0, 0), new OklabColor(-0.2, 0, 0).ToRgb());
    }
}
