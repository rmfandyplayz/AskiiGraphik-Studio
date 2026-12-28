// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tests.Transforms;

public sealed class GlyphTwinsTests
{
    [Theory]
    [InlineData("/\\()[]{}<>^v|-_=+.',`#@", "\\/)(][}{><^v|-_=+.',`#@")]
    [InlineData("╭╮╰╯┌┐└┘├┤┬┴┼─│━┃═║╔╗", "╮╭╯╰┐┌┘└┤├┬┴┼─│━┃═║╗╔")]
    [InlineData("▌▐▀▄▘▝▖▗▛▜▙▟▚▞█░▒▓", "▐▌▀▄▝▘▗▖▜▛▟▙▞▚█░▒▓")]
    [InlineData("←→↑↓↖↗↙↘↔↕◀▶▲▼◢◣╱╲", "→←↑↓↗↖↘↙↔↕▶◀▲▼◣◢╲╱")]
    public void LeftToRight(string glyphs, string flipped)
    {
        AssertTwins(glyphs, flipped, CharacterSet.Unicode, Reorientation.FlipHorizontally);
        AssertTwins(flipped, glyphs, CharacterSet.Unicode, Reorientation.FlipHorizontally);
    }

    [Theory]
    [InlineData("/\\()[]{}<>^v|-_=+.',`#@", "\\/()[]{}<>v^|-‾=+'.`,#@")]
    [InlineData("╭╮╰╯┌┐└┘├┤┬┴┼─│━┃═║╔╚", "╰╯╭╮└┘┌┐├┤┴┬┼─│━┃═║╚╔")]
    [InlineData("▌▐▀▄▘▝▖▗▛▜▙▟▚▞█░▒▓", "▌▐▄▀▖▗▘▝▙▟▛▜▞▚█░▒▓")]
    [InlineData("←→↑↓↖↗↙↘↔↕◀▶▲▼◢◣╱╲", "←→↓↑↙↘↖↗↔↕◀▶▼▲◥◤╲╱")]
    public void UpsideDown(string glyphs, string flipped)
    {
        AssertTwins(glyphs, flipped, CharacterSet.Unicode, Reorientation.FlipVertically);
        AssertTwins(flipped, glyphs, CharacterSet.Unicode, Reorientation.FlipVertically);
    }

    [Theory]
    [InlineData("/\\<^>v|-+()[]#", "\\/^>v<-|+()[]#")]
    [InlineData("╭╮╯╰┌┐┘└├┬┤┴┼─│━┃═║╔╗", "╮╯╰╭┐┘└┌┬┤┴├┼│─┃━║═╗╝")]
    [InlineData("▌▀▐▄▘▝▗▖▛▜▟▙▚▞█░▒▓", "▀▐▄▌▝▗▖▘▜▟▙▛▞▚█░▒▓")]
    [InlineData("←↑→↓↖↗↘↙↔↕◀▲▶▼╱╲", "↑→↓←↗↘↙↖↕↔▲▶▼◀╲╱")]
    public void TurnedRight_AndBackLeft(string glyphs, string turned)
    {
        AssertTwins(glyphs, turned, CharacterSet.Unicode, Reorientation.RotateRightPerceptually);
        AssertTwins(turned, glyphs, CharacterSet.Unicode, Reorientation.RotateLeftPerceptually);
    }

    [Fact]
    public void AnUnderscore_TurnsIntoAnUprightLine()
    {
        AssertTwins("_", "|", CharacterSet.Ascii, Reorientation.RotateRightPerceptually);
        AssertTwins("_", "|", CharacterSet.Ascii, Reorientation.RotateLeftPerceptually);
    }

    [Fact]
    public void LettersAndDigits_NeverChange_AndNeitherDoesAVThatIsOne()
    {
        const string Glyphs = "bdpqBDMWnuSZ069";
        foreach (var change in Enum.GetValues<Reorientation>())
        {
            AssertTwins(Glyphs, Glyphs, CharacterSet.Unicode, change);
            Assert.Equal(new Rune('v'), Find('v', CharacterSet.Unicode, change, isLetter: true));
        }
    }

    [Fact]
    public void InAsciiOnly_ACharacterWhoseTwinIsUnicode_StaysAsItIs()
    {
        AssertTwins("_/.", "_\\'", CharacterSet.Ascii, Reorientation.FlipVertically);
    }

    [Theory]
    [InlineData('⡇', '⢸', '⡇')]
    [InlineData('⠁', '⠈', '⡀')]
    [InlineData('⠂', '⠐', '⠄')]
    [InlineData('⠛', '⠛', '⣤')]
    [InlineData('⡏', '⢹', '⣇')]
    public void Braille_MovesItsDots(char glyph, char mirrored, char upsideDown)
    {
        Assert.Equal(new Rune(mirrored), Find(glyph, CharacterSet.Unicode, Reorientation.FlipHorizontally));
        Assert.Equal(new Rune(upsideDown), Find(glyph, CharacterSet.Unicode, Reorientation.FlipVertically));
        Assert.Equal(new Rune(glyph), Find(glyph, CharacterSet.Unicode, Reorientation.RotateRightPerceptually));
    }

    [Fact]
    public void EveryTwin_HasATwinThatGivesTheCharacterBack()
    {
        foreach (var change in new[] { Reorientation.FlipHorizontally, Reorientation.FlipVertically })
        {
            var orientation = CellOrientation.Original.Then(change);
            for (var value = 0x20; value < 0x2900; value++)
            {
                if (!Rune.TryCreate(value, out var glyph))
                    continue;

                var twin = GlyphTwins.All.Find(glyph, orientation, CharacterSet.Unicode);
                Assert.Equal(glyph, GlyphTwins.All.Find(twin, orientation, CharacterSet.Unicode));
            }
        }
    }

    [Fact]
    public void KindsLeftOut_StayAsTheyAre()
    {
        var twins = new GlyphTwins(TwinKinds.All & ~TwinKinds.Brackets);
        var flipped = CellOrientation.Original.Then(Reorientation.FlipHorizontally);

        Assert.Equal(new Rune('('), twins.Find(new Rune('('), flipped, CharacterSet.Ascii));
        Assert.Equal(new Rune('\\'), twins.Find(new Rune('/'), flipped, CharacterSet.Ascii));
    }

    private static Rune Find(char glyph, CharacterSet characterSet, Reorientation change, bool isLetter = false) =>
        GlyphTwins.All.Find(new Rune(glyph), CellOrientation.Original.Then(change), characterSet, isLetter);

    private static void AssertTwins(string glyphs, string expected, CharacterSet characterSet, Reorientation change)
    {
        var twins = string.Concat(glyphs.Select(glyph => Find(glyph, characterSet, change).ToString()));
        Assert.Equal(expected, twins);
    }
}
