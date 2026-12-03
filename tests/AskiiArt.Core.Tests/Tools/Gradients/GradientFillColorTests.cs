// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools.Gradients;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// How a gradient colours text and backgrounds (ADR 0085). As in GradientFillTests, this one goes from the second cell of
// a row to the tenth, so it's halfway in the sixth.
public sealed class GradientFillColorTests
{
    private const int Width = 12;
    private const int HalfwayColumn = 5;

    private static readonly CellColor _red = TestCells.Ansi(AnsiColor.Red);
    private static readonly CellColor _blue = TestCells.Ansi(AnsiColor.Blue);
    private static readonly CellColor _green = TestCells.Ansi(AnsiColor.Green);
    private static readonly CellColor _black = TestCells.Rgb(0, 0, 0);
    private static readonly CellColor _white = TestCells.Rgb(255, 255, 255);

    private static readonly GradientParts _text = new(Text: true, Density: false, Foreground: false, Background: false);
    private static readonly GradientParts _foreground = new(false, false, Foreground: true, Background: false);
    private static readonly GradientParts _background = new(false, false, Foreground: false, Background: true);

    // Where each colour of a row is, so that a mix of two can be read: R for red, B for blue and · for none.
    private static readonly Dictionary<CellColor, char> _letters = new()
    {
        [_red] = 'R',
        [_blue] = 'B',
        [_green] = 'G',
        [CellColor.Unset] = '·'
    };

    [Fact]
    public void InAnRgbDocument_TheColoursAreBlended_AsTheyLook()
    {
        var layer = Draw(ColorMode.Rgb, _background, Backgrounds(_black, _white));

        var backgrounds = Row(layer).Select(cell => Lightness(cell.Background)).ToArray();
        Assert.Equal(0, backgrounds[0]);
        Assert.Equal(0, backgrounds[1]);
        Assert.Equal(255, backgrounds[9]);
        Assert.Equal(255, backgrounds[11]);

        // Half as light as white looks, where the middle of the RGB values would be 128.
        Assert.Equal(99, backgrounds[HalfwayColumn]);
        Assert.Equal(backgrounds.Order(), backgrounds);
        Assert.Equal(9, backgrounds.Distinct().Count());
    }

    [Fact]
    public void InAnAnsiDocument_TheColoursAreMixedCellByCell()
    {
        var layer = Draw(ColorMode.Ansi, _background, Backgrounds(_red, _blue));

        Assert.Equal("RRRRBRBBBBBB", Letters(layer, 0, cell => cell.Background));
        Assert.Equal("RRRRRBRBBBBB", Letters(layer, 1, cell => cell.Background));
    }

    [Fact]
    public void WithoutDithering_AnAnsiColourChangesHalfway()
    {
        var layer = Draw(ColorMode.Ansi, _background, Backgrounds(_red, _blue), dithers: false);

        Assert.Equal("RRRRRBBBBBBB", Letters(layer, 0, cell => cell.Background));
        Assert.Equal("RRRRRBBBBBBB", Letters(layer, 1, cell => cell.Background));
    }

    [Fact]
    public void ANodesRgbColour_IsTheNearestAnsiOne_InAnAnsiDocument()
    {
        var layer = Draw(ColorMode.Ansi, _background, Backgrounds(TestCells.Rgb(180, 5, 5), _blue));

        Assert.Equal(_red, layer.GetCell(new CellPoint(0, 0)).Background);
    }

    [Fact]
    public void TextColoursAlone_ColourOnlyTheTextThatsThere()
    {
        var layer = Draw(ColorMode.Ansi, _foreground, Foregrounds(_red, _blue), dithers: false,
            paint: painted =>
            {
                painted.SetCell(new CellPoint(0, 0), TestCells.Glyph('a', _green, _green));
                painted.SetCell(new CellPoint(1, 0), Cell.Empty.WithBackground(_green));
                painted.SetCell(new CellPoint(9, 0), TestCells.Glyph('b'));
            });

        Assert.Equal(TestCells.Glyph('a', _red, _green), layer.GetCell(new CellPoint(0, 0)));
        Assert.Equal(Cell.Empty.WithBackground(_green), layer.GetCell(new CellPoint(1, 0)));
        Assert.Equal(Cell.Empty, layer.GetCell(new CellPoint(2, 0)));
        Assert.Equal(TestCells.Glyph('b', _blue, CellColor.Unset), layer.GetCell(new CellPoint(9, 0)));
    }

    [Fact]
    public void BackgroundsAlone_FillEveryCell_AndLeaveTheText()
    {
        var layer = Draw(ColorMode.Ansi, _background, Backgrounds(_red, _blue),
            paint: painted => painted.SetCell(new CellPoint(0, 0), TestCells.Glyph('a', _green, _green)));

        Assert.Equal(TestCells.Glyph('a', _green, _red), layer.GetCell(new CellPoint(0, 0)));
        Assert.Equal(Cell.Empty.WithBackground(_red), layer.GetCell(new CellPoint(0, 1)));
        Assert.Equal(Cell.Empty.WithBackground(_blue), layer.GetCell(new CellPoint(11, 1)));
    }

    // The gradient's own colours take the place of the current ones, each on its own.
    [Fact]
    public void WithText_TheCharactersTakeTheGradientsColours_AndTheCurrentOnesForTheRest()
    {
        var parts = _text with { Foreground = true };
        var layer = Draw(ColorMode.Ansi, parts, Foregrounds(_red, _blue), dithers: false, currentBackground: _green);

        Assert.Equal(TestCells.Glyph('@', _red, _green), layer.GetCell(new CellPoint(0, 0)));
        Assert.Equal(TestCells.Glyph('.', _blue, _green), layer.GetCell(new CellPoint(11, 0)));

        parts = _text with { Background = true };
        layer = Draw(ColorMode.Ansi, parts, Backgrounds(_red, _blue), dithers: false, currentBackground: _green);

        Assert.Equal(TestCells.Glyph('@', _green, _red), layer.GetCell(new CellPoint(0, 0)));
        Assert.Equal(TestCells.Glyph('.', _green, _blue), layer.GetCell(new CellPoint(11, 0)));
    }

    // Otherwise the text could be the same colour as what's behind it here and there.
    [Fact]
    public void WhereBothAreMixedCellByCell_ACellHasBothColoursFromTheSameNode()
    {
        var start = new GradientNodeValues(GradientInk.Darkest, 1, _red, _blue);
        var end = new GradientNodeValues(GradientInk.Darkest, 1, _blue, _red);
        var parts = _text with { Foreground = true, Background = true };

        var layer = Draw(ColorMode.Ansi, parts, new GradientEnds(start, end));

        Assert.All(Row(layer), cell => Assert.NotEqual(cell.Foreground, cell.Background));
    }

    [Theory]
    [InlineData(ColorMode.Ansi)]
    [InlineData(ColorMode.Rgb)]
    public void TowardsNone_MoreAndMoreCellsKeepTheirOwnBackground(ColorMode colorMode)
    {
        var blue = colorMode.Convert(_blue);
        var layer = Draw(colorMode, _background, Backgrounds(blue, CellColor.Unset));

        var isBlue = Row(layer).Select(cell => cell.Background == blue ? 'B' : '·');
        Assert.Equal("BBBB·B······", string.Concat(isBlue));
    }

    [Fact]
    public void TowardsNone_TheArtsTextKeepsItsColour_AndTheGradientsOwnHasTheCanvassInk()
    {
        var overArt = Draw(ColorMode.Ansi, _foreground, Foregrounds(_red, CellColor.Unset), dithers: false,
            paint: painted =>
            {
                painted.SetCell(new CellPoint(0, 0), TestCells.Glyph('a', _green, CellColor.Unset));
                painted.SetCell(new CellPoint(11, 0), TestCells.Glyph('a', _green, CellColor.Unset));
            });
        Assert.Equal(_red, overArt.GetCell(new CellPoint(0, 0)).Foreground);
        Assert.Equal(_green, overArt.GetCell(new CellPoint(11, 0)).Foreground);

        var drawn = Draw(ColorMode.Ansi, _text with { Foreground = true }, Foregrounds(_red, CellColor.Unset));
        Assert.True(drawn.GetCell(new CellPoint(11, 0)).Foreground.IsUnset);
        Assert.Equal('.', (char)drawn.GetCell(new CellPoint(11, 0)).Glyph.Value);
    }

    [Fact]
    public void WhereTheTextFadesToTheArt_TheArtKeepsItsColour_OnTheGradientsBackground()
    {
        var start = new GradientNodeValues(GradientInk.Darkest, 1, _red, _red);
        var end = new GradientNodeValues(GradientInk.Darkest, 0, _red, _blue);
        var parts = new GradientParts(Text: true, Density: true, Foreground: true, Background: true);

        var layer = Draw(ColorMode.Ansi, parts, new GradientEnds(start, end),
            paint: painted => painted.SetCell(new CellPoint(11, 0), TestCells.Glyph('a', _green, _green)));

        Assert.Equal(TestCells.Glyph('@', _red, _red), layer.GetCell(new CellPoint(0, 0)));
        Assert.Equal(TestCells.Glyph('a', _green, _blue), layer.GetCell(new CellPoint(11, 0)));
        Assert.Equal(Cell.Empty.WithBackground(_blue), layer.GetCell(new CellPoint(11, 1)));
    }

    private static Layer Draw(ColorMode colorMode, GradientParts parts, GradientEnds ends, bool dithers = true,
        CellColor currentBackground = default, Action<Layer>? paint = null)
    {
        var session = new EditingSession(Document.Create(new CanvasSize(Width, 2), "Layer", colorMode: colorMode));
        paint?.Invoke(session.ActiveLayer);
        var look = new GradientLook(BuiltInRamps.Standard.Ramp, parts, FadesToEmpty: false, dithers, colorMode,
            currentBackground, currentBackground, CellWidthToHeight: 0.5);
        var gradient = Gradient.Between(new(1.5, 0.5), new(9.5, 0.5), ends);
        session.History.Execute(GradientFill.Create(session, gradient, look, TestTools.RampSteps)!);
        return session.ActiveLayer;
    }

    private static GradientEnds Foregrounds(CellColor start, CellColor end) =>
        new(new(GradientInk.Darkest, Foreground: start), new(GradientInk.Lightest, Foreground: end));

    private static GradientEnds Backgrounds(CellColor start, CellColor end) =>
        new(new(GradientInk.Darkest, Background: start), new(GradientInk.Lightest, Background: end));

    private static Cell[] Row(Layer layer, int y = 0) =>
        [.. Enumerable.Range(0, Width).Select(x => layer.GetCell(new CellPoint(x, y)))];

    private static string Letters(Layer layer, int y, Func<Cell, CellColor> colorOf) =>
        string.Concat(Row(layer, y).Select(cell => _letters[colorOf(cell)]));

    // Of a grey, whose three channels are the same.
    private static int Lightness(CellColor color)
    {
        Assert.True(color.TryGetRgb(out var rgb));
        Assert.Equal((rgb.Red, rgb.Red), (rgb.Green, rgb.Blue));
        return rgb.Red;
    }
}
