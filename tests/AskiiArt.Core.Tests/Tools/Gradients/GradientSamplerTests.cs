// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools.Gradients;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// What a gradient is between its nodes (ADRs 0084 and 0085), in the Standard ramp: . : - = + * # % @
public sealed class GradientSamplerTests
{
    private static readonly GradientInk _a = GradientInk.Of(new Rune('A'));
    private static readonly GradientInk _w = GradientInk.Of(new Rune('W'));

    [Fact]
    public void BetweenTwoNodes_TheCharacterGoesThroughTheRamp()
    {
        Assert.Equal("@%#*+=-:.", Read(Between(GradientInk.Darkest, GradientInk.Lightest)));
    }

    [Fact]
    public void PastTheEnds_TheEndNodesCarryOn()
    {
        var sampler = SamplerOf(Between(GradientInk.Darkest, GradientInk.Lightest));

        Assert.Equal(new Rune('@'), At(sampler, -3).Glyph);
        Assert.Equal(new Rune('.'), At(sampler, 1.01).Glyph);
    }

    // 'A' is as dark as '*', so the characters between come from below it in the ramp.
    [Fact]
    public void AChosenCharacter_StandsInForTheRampsAsDarkAsIt()
    {
        Assert.Equal("A++==-::.", Read(Between(_a, GradientInk.Lightest)));
        Assert.Equal("WW%%%##AA", Read(Between(_w, _a)));
    }

    [Fact]
    public void TwoCharactersOfOneDarkness_SwitchHalfway()
    {
        Assert.Equal("AAAA*****", Read(Between(_a, GradientInk.Of(new Rune('*')))));
    }

    [Fact]
    public void ANodeBetween_IsGoneTo_ThenFrom()
    {
        var (gradient, _) = Between(GradientInk.Darkest, GradientInk.Darkest).Add(0.5, new(GradientInk.Lightest));

        Assert.Equal("@#+-.-+#@", Read(gradient));
    }

    // Such as after one has been slid onto another: the character jumps there from the one to the other.
    [Fact]
    public void WithTwoNodesAtOnePlace_TheGradientGoesToTheFirst_AndOnFromTheSecond()
    {
        var (withOne, _) = Between(GradientInk.Darkest, GradientInk.Darkest).Add(0.5, new(GradientInk.Lightest));
        var (gradient, _) = withOne.Add(0.5, new(GradientInk.Darkest));

        Assert.Equal("@#+-@@@@@", Read(gradient));
    }

    [Fact]
    public void TheDensity_GoesEvenlyFromNodeToNode()
    {
        var sampler = SamplerOf(Gradient.Between(new(0, 0), new(8, 0), GradientEnds.FadeOut));

        Assert.Equal(1, At(sampler, -1).Density);
        Assert.Equal(0.75, At(sampler, 0.25).Density);
        Assert.Equal(0, At(sampler, 2).Density);
    }

    // Halfway through the ramp is '+', and halfway to nothing is a half.
    [Fact]
    public void AMidpoint_IsWhereTheGradientIsHalfway()
    {
        var late = Between(GradientInk.Darkest, GradientInk.Lightest).PlaceMidpoint(0, 0.75);
        Assert.Equal("@@%%#*+-.", Read(late));

        var early = Between(GradientInk.Darkest, GradientInk.Lightest).PlaceMidpoint(0, 0.25);
        Assert.Equal("@#+=-::..", Read(early));

        var fading = Gradient.Between(new(0, 0), new(8, 0), GradientEnds.FadeOut).PlaceMidpoint(0, 0.75);
        Assert.Equal(0.5, At(SamplerOf(fading), 0.75).Density, 9);
    }

    [Theory]
    [InlineData(0.05, null)]
    [InlineData(0.3, null)]
    [InlineData(0.5, null)]
    [InlineData(0.71, null)]
    [InlineData(0.95, null)]
    [InlineData(0.05, 0.8)]
    [InlineData(0.3, 0.2)]
    [InlineData(0.5, 0.9)]
    [InlineData(0.8, 0.8)]
    [InlineData(0.95, 0.1)]
    public void ANodeAddedWithTheValuesThere_ChangesNothing(double position, double? midpoint)
    {
        var start = new GradientNodeValues(_w, Density: 0.2, TestCells.Rgb(255, 80, 0), TestCells.Rgb(0, 0, 60));
        var end = new GradientNodeValues(_a, Density: 1, TestCells.Rgb(0, 90, 255), TestCells.Rgb(250, 250, 200));
        var gradient = Gradient.Between(new(0, 0), new(8, 0), new GradientEnds(start, end));
        if (midpoint is { } middle)
            gradient = gradient.PlaceMidpoint(0, middle);

        var (withNode, _) = gradient.Add(position, SamplerOf(gradient).NodeValuesAt(position, ColorMode.Rgb));

        var before = SamplerOf(gradient);
        var after = SamplerOf(withNode);
        for (var at = 0.005; at < 1; at += 0.01)
        {
            Assert.Equal(At(before, at).Glyph, At(after, at).Glyph);
            Assert.Equal(At(before, at).Density, At(after, at).Density, 9);
            AssertLooksTheSame(ForegroundAt(gradient, at), ForegroundAt(withNode, at));
        }
    }

    // There's no colour between two ANSI ones, so the node can only have one of them.
    [Theory]
    [InlineData(0.4, AnsiColor.Red)]
    [InlineData(0.6, AnsiColor.Blue)]
    public void WhereTwoColoursCantBeBlended_ANodeAddedThereHasTheNearer(double position, AnsiColor expected)
    {
        var red = new GradientNodeValues(_a, Foreground: TestCells.Ansi(AnsiColor.Red));
        var blue = new GradientNodeValues(_a, Foreground: TestCells.Ansi(AnsiColor.Blue));
        var sampler = SamplerOf(Gradient.Between(new(0, 0), new(8, 0), new GradientEnds(red, blue)));

        var values = sampler.NodeValuesAt(position, ColorMode.Ansi);

        Assert.Equal(TestCells.Ansi(expected), values.Foreground);
        Assert.True(values.Background.IsUnset);
    }

    [Fact]
    public void ARampOfOneCharacter_IsThatCharacterThroughout()
    {
        var sampler = new GradientSampler(Between(GradientInk.Darkest, GradientInk.Lightest), Ramp.FromText("#"),
            TestTools.RampSteps);

        Assert.Equal(new Rune('#'), At(sampler, 0).Glyph);
        Assert.Equal(new Rune('#'), At(sampler, 1).Glyph);
    }

    private static Gradient Between(GradientInk start, GradientInk end) =>
        Gradient.Between(new(0, 0), new(8, 0), new GradientEnds(new(start), new(end)));

    private static GradientSample At(GradientSampler sampler, double position) => sampler.At(sampler.PlaceAt(position));

    private static RgbColor ForegroundAt(Gradient gradient, double position)
    {
        var colors = new GradientColors([.. gradient.Nodes.Select(node => node.Values.Foreground)], dithers: true);
        Assert.True(colors.At(SamplerOf(gradient).PlaceAt(position), threshold: 0.5).TryGetRgb(out var rgb));
        return rgb;
    }

    // A node's own colour is rounded to whole RGB values, so the ones near it can be a step off.
    private static void AssertLooksTheSame(RgbColor expected, RgbColor actual)
    {
        Assert.InRange(actual.Red, expected.Red - 3, expected.Red + 3);
        Assert.InRange(actual.Green, expected.Green - 3, expected.Green + 3);
        Assert.InRange(actual.Blue, expected.Blue - 3, expected.Blue + 3);
    }

    private static GradientSampler SamplerOf(Gradient gradient) =>
        new(gradient, BuiltInRamps.Standard.Ramp, TestTools.RampSteps);

    // The characters at nine places evenly along the line, its ends among them.
    private static string Read(Gradient gradient)
    {
        var sampler = SamplerOf(gradient);
        return string.Concat(Enumerable.Range(0, 9).Select(index => At(sampler, index / 8.0).Glyph.ToString()));
    }
}
