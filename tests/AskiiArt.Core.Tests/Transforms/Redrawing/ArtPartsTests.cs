// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

/// <summary>Which characters are redrawn as lines (L), as text (T) and as shading (S).</summary>
public sealed class ArtPartsTests
{
    [Fact]
    public void LinesAndLabels_AreToldApart() =>
        Check(
            [
                "+------+   +----+",
                "| go!  |-->| ok |",
                "+------+   +----+"
            ],
            [
                "LLLLLLLL   LLLLLL",
                "L TTT  LLLLL TT L",
                "LLLLLLLL   LLLLLL"
            ]);

    [Fact]
    public void WordsOneSpaceApart_AreOneText_AndThoseFurtherApartAreNot()
    {
        Assert.Single(Sort("so many words").Texts);
        Assert.Equal(2, Sort("so  many").Texts.Count);
    }

    [Fact]
    public void RowsOfTextThatTouch_AreOneText()
    {
        Assert.Single(Sort("some words", "and more").Texts);
        Assert.Equal(2, Sort("some words", "", "and more").Texts.Count);
    }

    [Fact]
    public void AFace_IsText() => Check(["( o.o )"], ["L TTT L"]);

    [Fact]
    public void AnArrowheadV_IsPartOfItsLine() => Check(["|", "v"], ["L", "L"]);

    [Fact]
    public void LineCharactersInAGradient_AreShading() =>
        Check(
            ["..::--==++##", "..::--==++##"],
            ["SSSSSSSSSSSS", "SSSSSSSSSSSS"]);

    [Fact]
    public void RowsOfDots_AreShading_ButTwoCanBePartOfACurve()
    {
        Check(["....."], ["SSSSS"]);
        Check(["'-..-'"], ["LLLLLL"]);
    }

    [Fact]
    public void TheSidesOfAFilledShape_AreLines()
    {
        Check(
            ["+----+", "|####|", "|####|", "|####|", "+----+"],
            ["LLLLLL", "LSSSSL", "LSSSSL", "LSSSSL", "LLLLLL"]);
        Check(
            ["  /\\  ", " /##\\ ", "/####\\"],
            ["  LL  ", " LSSL ", "LSSSSL"]);
    }

    private static ArtParts Sort(params string[] art) => ArtParts.Sort(RedrawnArt.Glyphs(art));

    private static void Check(string[] art, string[] expected)
    {
        var parts = Sort(art);
        var texts = parts.Texts.SelectMany(text => text.Glyphs.Keys).ToHashSet();
        var actual = art.Select((row, y) => new StringBuilder().AppendJoin("", row.Select((_, x) =>
        {
            var cell = new CellPoint(x, y);
            if (texts.Contains(cell))
                return 'T';

            if (parts.Lines.ContainsKey(cell))
                return 'L';

            return parts.Shading.ContainsKey(cell) ? 'S' : ' ';
        })).ToString());
        Assert.Equal(expected, actual);
    }
}
