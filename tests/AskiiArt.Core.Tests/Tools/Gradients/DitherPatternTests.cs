// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Gradients;

namespace AskiiArt.Core.Tests.Tools.Gradients;

public sealed class DitherPatternTests
{
    private const int Size = 8;

    // So that as much of the second colour shows as the gradient has there, whatever that is.
    [Fact]
    public void ItsCells_ChangeColourOneByOne_AsTheMixGoesFromNoneToAll()
    {
        var thresholds = Thresholds().Order().ToArray();

        for (var index = 0; index < thresholds.Length; index++)
            Assert.Equal((index + 0.5) / thresholds.Length, thresholds[index], 12);
    }

    [Fact]
    public void ItRepeats_AcrossAndDown()
    {
        Assert.Equal(DitherPattern.ThresholdAt(3, 5), DitherPattern.ThresholdAt(3 + Size, 5));
        Assert.Equal(DitherPattern.ThresholdAt(3, 5), DitherPattern.ThresholdAt(3, 5 + 2 * Size));
    }

    // The most even mix of two colours there is.
    [Fact]
    public void AHalfAndHalfMix_IsAChequerboard()
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
                Assert.Equal((x + y) % 2 == 0, DitherPattern.ThresholdAt(x, y) < 0.5);
        }
    }

    private static IEnumerable<double> Thresholds() =>
        from y in Enumerable.Range(0, Size)
        from x in Enumerable.Range(0, Size)
        select DitherPattern.ThresholdAt(x, y);
}
