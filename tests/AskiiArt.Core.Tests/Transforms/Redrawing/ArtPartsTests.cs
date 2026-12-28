// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tests.Transforms.Redrawing;

/// <summary>Which characters are redrawn as lines (L), as text (T), as shading (S) and one by one (M).</summary>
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

    // It counted as shading once, and lost letters when it was scaled down.
    [Fact]
    public void AWordThatTouchesShadingWithAFewLetters_IsStillText() =>
        Check(
            [
                "hello",
                "   .:*#",
                "  .:*#%"
            ],
            [
                "TTTTT",
                "   SSSS",
                "  SSSSS"
            ]);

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
    public void ARowOfDots_IsNoLine_ButTwoCanBePartOfACurve()
    {
        Check(["....."], ["MMMMM"]);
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

    [Fact]
    public void ASideWithoutABase_IsALine() =>
        Check(["|##|", "|##|", "|##|"], ["LSSL", "LSSL", "LSSL"]);

    // A dab of a soft brush in the Fine ramp, which is full of line characters, brackets and letters.
    [Fact]
    public void ADab_IsAllShading_WhateverCharactersItsMadeOf()
    {
        Check(
            ["   `,,,`", "`,;/)?)/;,`", ",<vi]u]iv<,", ",<vi]u]iv<,", "`,;/)?)/;,`", "  ``'''``"],
            ["   SSSSS", "SSSSSSSSSSS", "SSSSSSSSSSS", "SSSSSSSSSSS", "SSSSSSSSSSS", "  SSSSSSS"]);
        Check(["  aXX5  ", " aXm0Xa ", "aXm00mXa", " aXm0Xa ", "  aXX5  "],
            ["  SSSS  ", " SSSSSS ", "SSSSSSSS", " SSSSSS ", "  SSSS  "]);
    }

    [Fact]
    public void AnAreaFilledWithOneStroke_IsShading() =>
        Check([" \\\\\\ ", "\\\\\\\\\\", "\\\\\\\\\\", " \\\\\\ "], [" SSS ", "SSSSS", "SSSSS", " SSS "]);

    [Fact]
    public void LinesCloseTogether_StayLines()
    {
        // Bricks, and a tree's trunk between its base and the ground.
        Check(["_|___|___|_", "___|___|___", "_|___|___|_"], ["LLLLLLLLLLL", "LLLLLLLLLLL", "LLLLLLLLLLL"]);
        Check([" /  \\ ", "/_||_\\", "  ||  ", "__||__"], [" L  L ", "LLLLLL", "  LL  ", "LLLLLL"]);
    }

    [Fact]
    public void AParagraph_IsText_AndLettersAmongShadingArent()
    {
        Check(["The quick brown", "fox jumps over"], ["TTT TTTTT TTTTT", "TTT TTTTT TTTT"]);
        Check(["######", "##MM##", "######"], ["SSSSSS", "SSSSSS", "SSSSSS"]);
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

            if (parts.Shading.ContainsKey(cell))
                return 'S';

            return parts.Marks.ContainsKey(cell) ? 'M' : ' ';
        })).ToString());
        Assert.Equal(expected, actual);
    }
}
