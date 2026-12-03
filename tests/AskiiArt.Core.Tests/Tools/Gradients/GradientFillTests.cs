// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools.Gradients;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// How a gradient fills cells (ADR 0084). This one goes from the second cell of a row to the tenth.
public sealed class GradientFillTests
{
    private static readonly CellColor _red = TestCells.Ansi(AnsiColor.Red);
    private static readonly CellColor _blue = TestCells.Ansi(AnsiColor.Blue);
    private static readonly CellColor _green = TestCells.Ansi(AnsiColor.Green);

    private static readonly GradientLook _plain = new(BuiltInRamps.Standard.Ramp,
        new GradientParts(Text: true, Density: false, Foreground: false, Background: false), FadesToEmpty: false,
        DithersAnsi: true, ColorMode.Ansi, CellColor.Unset, CellColor.Unset, CellWidthToHeight: 0.5);

    private static readonly GradientLook _withDensity = _plain with { Parts = _plain.Parts with { Density = true } };

    private readonly EditingSession _session =
        new(Document.Create(new CanvasSize(12, 2), "Layer", colorMode: ColorMode.Ansi));

    private Layer Layer => _session.ActiveLayer;

    [Fact]
    public void WithNothingSelected_ItFillsTheCanvas_PastItsEndsToo()
    {
        Draw(GradientEnds.DarkToLight, _plain);

        Assert.Equal(["@@%#*+=-:...", "@@%#*+=-:..."], TestCells.Read(Layer));
    }

    [Fact]
    public void WithASelection_ItFillsOnlyTheSelectedCells()
    {
        TestTools.Select(_session, "##··####····", "····##····##");

        Draw(GradientEnds.DarkToLight, _plain);

        Assert.Equal(["@@··*+=-····", "····*+····.."], TestCells.Read(Layer));
    }

    [Fact]
    public void ItsCharacters_HaveTheColours()
    {
        Draw(GradientEnds.DarkToLight, _plain with { Foreground = _red, Background = _blue });

        Assert.Equal(TestCells.Glyph('@', _red, _blue), Layer.GetCell(new CellPoint(0, 0)));
    }

    [Fact]
    public void WithNoBackgroundChosen_CellsKeepTheirs()
    {
        Layer.SetCell(new CellPoint(0, 0), TestCells.Glyph('x', _red, _green));

        Draw(GradientEnds.DarkToLight, _plain with { Foreground = _blue });

        Assert.Equal(TestCells.Glyph('@', _blue, _green), Layer.GetCell(new CellPoint(0, 0)));
    }

    [Fact]
    public void WithoutDensity_TheNodesDensitiesDontCount()
    {
        Draw(GradientEnds.FadeOut, _plain);

        Assert.Equal("@@@@@@@@@@@@", TestCells.Read(Layer)[0]);
    }

    [Fact]
    public void OverEmptyCells_ALowDensity_FadesThroughTheRamp_ToEmpty()
    {
        Draw(GradientEnds.FadeOut, _withDensity);

        Assert.Equal("@@%#*+-:.···", TestCells.Read(Layer)[0]);
    }

    // 'A' is as dark as '*', two steps below '%'.
    [Fact]
    public void OverArt_ALowDensity_FadesToTheArt_AndLeavesItAsItIs()
    {
        var art = TestCells.Glyph('A', _green, _blue);
        for (var x = 0; x < Layer.Size.Width; x++)
            Layer.SetCell(new CellPoint(x, 0), art);

        Draw(GradientEnds.FadeOut, _withDensity with { Foreground = _red });

        Assert.Equal("@@@%%%##AAAA", TestCells.Read(Layer)[0]);
        Assert.Equal(art, Layer.GetCell(new CellPoint(8, 0)));
    }

    [Fact]
    public void OverArt_ALowDensity_CanFadeToEmptyInstead_KeepingTheBackgrounds()
    {
        for (var x = 0; x < Layer.Size.Width; x++)
            Layer.SetCell(new CellPoint(x, 0), TestCells.Glyph('A', _green, _blue));

        Draw(GradientEnds.FadeOut, _withDensity with { FadesToEmpty = true });

        Assert.Equal("@@%#*+-:.···", TestCells.Read(Layer)[0]);
        Assert.Equal(_blue, Layer.GetCell(new CellPoint(11, 0)).Background);
    }

    // '#' over '#' would be the same all along, so at half the density the gradient's own cell takes over.
    [Fact]
    public void OverArtAsDarkAsTheGradient_ItTakesOver_AtHalfTheDensity()
    {
        var art = TestCells.Glyph('#', _green, CellColor.Unset);
        for (var x = 0; x < Layer.Size.Width; x++)
            Layer.SetCell(new CellPoint(x, 0), art);

        var hash = new GradientNodeValues(GradientInk.Of(new('#')));
        Draw(new GradientEnds(hash, hash with { Density = 0 }), _withDensity with { Foreground = _red });

        Assert.Equal(_red, Layer.GetCell(new CellPoint(5, 0)).Foreground);
        Assert.Equal(art, Layer.GetCell(new CellPoint(6, 0)));
    }

    [Fact]
    public void WhenNoCellWouldChange_ThereIsNoStep()
    {
        Draw(GradientEnds.DarkToLight, _plain);

        Assert.Null(Create(GradientEnds.DarkToLight, _plain));
    }

    private void Draw(GradientEnds ends, GradientLook look) => _session.History.Execute(Create(ends, look)!);

    private CellEditCommand? Create(GradientEnds ends, GradientLook look) =>
        GradientFill.Create(_session, Gradient.Between(new(1.5, 0.5), new(9.5, 0.5), ends), look, TestTools.RampSteps);
}
