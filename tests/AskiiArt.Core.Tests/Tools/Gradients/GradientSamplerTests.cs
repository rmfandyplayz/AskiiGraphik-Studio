// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools.Gradients;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// What a gradient is between its nodes (ADR 0084), in the Standard ramp: . : - = + * # % @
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

        Assert.Equal(new Rune('@'), sampler.At(-3).Glyph);
        Assert.Equal(new Rune('.'), sampler.At(1.01).Glyph);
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
        var (gradient, _) = Between(GradientInk.Darkest, GradientInk.Darkest).Add(0.5, GradientInk.Lightest, 1);

        Assert.Equal("@#+-.-+#@", Read(gradient));
    }

    // Such as after one has been slid onto another: the character jumps there from the one to the other.
    [Fact]
    public void WithTwoNodesAtOnePlace_TheGradientGoesToTheFirst_AndOnFromTheSecond()
    {
        var (withOne, _) = Between(GradientInk.Darkest, GradientInk.Darkest).Add(0.5, GradientInk.Lightest, 1);
        var (gradient, _) = withOne.Add(0.5, GradientInk.Darkest, 1);

        Assert.Equal("@#+-@@@@@", Read(gradient));
    }

    [Fact]
    public void TheDensity_GoesEvenlyFromNodeToNode()
    {
        var sampler = SamplerOf(Gradient.Between(new(0, 0), new(8, 0), GradientEnds.FadeOut));

        Assert.Equal(1, sampler.At(-1).Density);
        Assert.Equal(0.75, sampler.At(0.25).Density);
        Assert.Equal(0, sampler.At(2).Density);
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.3)]
    [InlineData(0.5)]
    [InlineData(0.71)]
    [InlineData(0.95)]
    public void ANodeAddedWithTheValuesThere_ChangesNothing(double position)
    {
        var gradient = Gradient.Between(new(0, 0), new(8, 0), new GradientEnds(_w, _a, StartDensity: 0.2));
        var (ink, density) = SamplerOf(gradient).NodeValuesAt(position);

        var (withNode, _) = gradient.Add(position, ink, density);

        var before = SamplerOf(gradient);
        var after = SamplerOf(withNode);
        for (var at = 0.005; at < 1; at += 0.01)
        {
            Assert.Equal(before.At(at).Glyph, after.At(at).Glyph);
            Assert.Equal(before.At(at).Density, after.At(at).Density, 9);
        }
    }

    [Fact]
    public void ARampOfOneCharacter_IsThatCharacterThroughout()
    {
        var sampler = new GradientSampler(Between(GradientInk.Darkest, GradientInk.Lightest), Ramp.FromText("#"),
            TestTools.RampSteps);

        Assert.Equal(new Rune('#'), sampler.At(0).Glyph);
        Assert.Equal(new Rune('#'), sampler.At(1).Glyph);
    }

    private static Gradient Between(GradientInk start, GradientInk end) =>
        Gradient.Between(new(0, 0), new(8, 0), new GradientEnds(start, end));

    private static GradientSampler SamplerOf(Gradient gradient) =>
        new(gradient, BuiltInRamps.Standard.Ramp, TestTools.RampSteps);

    // The characters at nine places evenly along the line, its ends among them.
    private static string Read(Gradient gradient)
    {
        var sampler = SamplerOf(gradient);
        return string.Concat(Enumerable.Range(0, 9).Select(index => sampler.At(index / 8.0).Glyph.ToString()));
    }
}
