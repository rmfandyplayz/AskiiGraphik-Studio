// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Gradients;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.RampStrokes;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// Colours (ADR 0085): a gradient can go through text colours and backgrounds, with or without characters, and a node's
// own colours are what the Color and Swatches windows change while one of its swatches is the chosen one.
public sealed partial class GradientToolTests
{
    private static readonly CellColor _blue = TestCells.Ansi(AnsiColor.Blue);
    private static readonly CellColor _green = TestCells.Ansi(AnsiColor.Green);

    private PaintColors Colors => _context.Colors;

    private Cell First => Layer.GetCell(new CellPoint(0, 1));

    private Cell Last => Layer.GetCell(new CellPoint(11, 1));

    // The options

    [Fact]
    public void Dither_ShowsOnlyWhileAnAnsiDocumentsColoursAreInTheGradient()
    {
        Assert.DoesNotContain(GradientOptions.Dither, ShownOptions());

        Options.Set(GradientOptions.Background, true);
        Assert.Equal(GradientOptions.Dither, ShownOptions()[^1]);

        History.Execute(new SetColorModeCommand(ColorMode.Rgb));
        Assert.DoesNotContain(GradientOptions.Dither, ShownOptions());
        Assert.Contains(GradientOptions.Background, ShownOptions());
    }

    [Fact]
    public void AMonochromeDocument_HasNoColourOptions_AndTheColoursDontCount()
    {
        Options.Set(GradientOptions.Foreground, true);
        Options.Set(GradientOptions.Background, true);

        History.Execute(new SetColorModeCommand(ColorMode.Monochrome));
        Assert.Equal([GradientOptions.Text, GradientOptions.Density, RampOptions.Ramp], ShownOptions());

        PlaceGradient();
        Assert.Equal(TestCells.Glyph('@'), First);
        Click(_start);
        Assert.Equal([GradientOptions.NodeCharacter], ShownOptions());
    }

    [Fact]
    public void TheWarning_SaysWhatCanBeTurnedOn_WhenTheGradientAppliesToNothing()
    {
        Assert.Null(Warning());

        Options.Set(GradientOptions.Text, false);
        Assert.Equal(GradientOptions.AppliesToNothingWarningKey, Warning());

        Options.Set(GradientOptions.Background, true);
        Assert.Null(Warning());

        History.Execute(new SetColorModeCommand(ColorMode.Monochrome));
        Assert.Equal(GradientOptions.NeedsTextWarningKey, Warning());
    }

    [Fact]
    public void ASelectedNode_ShowsTheColoursThatCount()
    {
        Options.Set(GradientOptions.Foreground, true);
        PlaceGradient();
        Click(_start);
        Assert.Equal([GradientOptions.NodeCharacter, GradientOptions.NodeForeground], ShownOptions());

        Options.Set(GradientOptions.Text, false);
        Options.Set(GradientOptions.Background, true);
        Assert.Equal([GradientOptions.NodeForeground, GradientOptions.NodeBackground], ShownOptions());
    }

    // Drawing

    [Fact]
    public void BackgroundsAlone_AreAGradient_WithTheRampLeftOut()
    {
        Colors.Set(_red, _blue);
        Options.Set(GradientOptions.Text, false);
        Options.Set(GradientOptions.Background, true);
        Options.Set(RampOptions.Ramp, BuiltInRamps.Blocks.Id);

        PlaceGradient();

        Assert.Equal(Nothing, Row);
        Assert.Equal(Cell.Empty.WithBackground(_blue), First);
        Assert.Equal(Cell.Empty.WithBackground(_red), Last);
    }

    [Fact]
    public void TheFirstGradient_GoesFromTheTextColourToTheBgColour_AndItsBackgroundsTheOtherWay()
    {
        Colors.Set(_red, _blue);
        Options.Set(GradientOptions.Foreground, true);
        Options.Set(GradientOptions.Background, true);

        PlaceGradient();

        Assert.Equal(TestCells.Glyph('@', _red, _blue), First);
        Assert.Equal(TestCells.Glyph('.', _blue, _red), Last);
    }

    [Fact]
    public void WithNoColoursChosen_TheFirstGradientIsWhiteAndBlack()
    {
        Options.Set(GradientOptions.Foreground, true);

        PlaceGradient();

        Assert.Equal(TestCells.Ansi(AnsiColor.BrightWhite), First.Foreground);
        Assert.Equal(TestCells.Ansi(AnsiColor.Black), Last.Foreground);
    }

    [Fact]
    public void OnceItsPlaced_TheCurrentColoursChangeOnlyThePartsTheGradientLeavesToThem()
    {
        Colors.Set(_red, _blue);
        Options.Set(GradientOptions.Foreground, true);
        PlaceGradient();

        Colors.Set(_green, _green);

        Assert.Equal(TestCells.Glyph('@', _red, _green), First);
    }

    [Fact]
    public void Dither_CanBeTurnedOff_WhileTheGradientIsEdited()
    {
        Colors.Set(_red, _blue);
        Options.Set(GradientOptions.Foreground, true);
        PlaceGradient();
        Assert.True(ColorChangesIn(Layer) > 1);

        Options.Set(GradientOptions.Dither, false);

        Assert.Equal(1, ColorChangesIn(Layer));
        Assert.Equal(1, History.UndoCount);
    }

    // A node's own colours

    [Fact]
    public void ANodesColour_IsWhatTheWindowsChange_WhileItsSwatchIsChosen()
    {
        Colors.Set(_red, _blue);
        Options.Set(GradientOptions.Foreground, true);
        PlaceGradient();
        Click(_start);
        ChooseSwatch(GradientOptions.NodeForeground);
        Assert.Equal(_red, Colors.TargetColor);

        Colors.TargetColor = _green;

        Assert.Equal(_green, First.Foreground);
        Assert.Equal(_blue, Last.Foreground);
        Assert.Equal(_red, Colors.Foreground);

        _tool.Undo();
        Assert.Equal(_red, First.Foreground);
        Assert.Equal(_red, Colors.TargetColor);
    }

    [Fact]
    public void AnotherNode_KeepsTheSwatchChosen_AndSelectingNoneGivesTheWindowsBack()
    {
        Colors.Set(_red, _blue);
        Options.Set(GradientOptions.Foreground, true);
        PlaceGradient();
        Click(_start);
        ChooseSwatch(GradientOptions.NodeForeground);

        Click(_end);
        Assert.Equal(_blue, Colors.TargetColor);
        Colors.TargetColor = _green;
        Assert.Equal(_green, Last.Foreground);

        Click(new(5.5, 3.5));
        Assert.Null(Colors.OptionTarget);
        Assert.Equal(_red, Colors.TargetColor);
    }

    [Theory]
    [InlineData(ToolKey.Enter)]
    [InlineData(ToolKey.Escape)]
    public void EndingTheGradient_GivesTheWindowsBack(ToolKey key)
    {
        Options.Set(GradientOptions.Background, true);
        PlaceGradient();
        Click(_start);
        ChooseSwatch(GradientOptions.NodeBackground);

        _tool.KeyPressed(key, ToolModifiers.None);

        Assert.Null(Colors.OptionTarget);
    }

    [Fact]
    public void AnOptionOfAnotherTools_IsLeftAlone()
    {
        var option = new ColorToolOption("color", "Color");
        var target = new ColorOptionTarget(new ToolOptionValues(new ToolOptionGroup("test", [option])), option);
        PlaceGradient();
        Click(_start);
        Colors.OptionTarget = target;

        Click(new(5.5, 3.5));

        Assert.Equal(target, Colors.OptionTarget);
    }

    [Fact]
    public void ADragInThePicker_IsOneStep_AndSoIsTheNext()
    {
        Colors.Set(_red, _blue);
        Options.Set(GradientOptions.Foreground, true);
        Options.Set(GradientOptions.Background, true);
        PlaceGradient();
        Click(_start);
        ChooseSwatch(GradientOptions.NodeForeground);

        Colors.TargetColor = _blue;
        Colors.TargetColor = _green;
        Colors.OptionTarget!.Values.EndAdjustment();
        Colors.TargetColor = _blue;

        // Another colour is another step, though nothing was let go of in between.
        ChooseSwatch(GradientOptions.NodeBackground);
        Colors.TargetColor = _green;
        Assert.Equal(TestCells.Glyph('@', _blue, _green), First);

        _tool.Undo();
        Assert.Equal(TestCells.Glyph('@', _blue, _blue), First);
        _tool.Undo();
        Assert.Equal(TestCells.Glyph('@', _green, _blue), First);
        _tool.Undo();
        Assert.Equal(TestCells.Glyph('@', _red, _blue), First);
    }

    [Fact]
    public void ANodeAdded_HasTheColourThere()
    {
        History.Execute(new SetColorModeCommand(ColorMode.Rgb));
        Colors.Set(TestCells.Rgb(0, 0, 0), TestCells.Rgb(255, 255, 255));
        Options.Set(GradientOptions.Foreground, true);
        PlaceGradient();

        Click(new(5.5, 1.5));
        ChooseSwatch(GradientOptions.NodeForeground);

        Assert.Equal(TestCells.Rgb(99, 99, 99), Colors.TargetColor);
    }

    // The next gradient

    [Fact]
    public void TheNextGradient_StartsWithTheLastOnesColours()
    {
        Colors.Set(_red, _blue);
        Options.Set(GradientOptions.Foreground, true);
        PlaceGradient();
        Click(_start);
        ChooseSwatch(GradientOptions.NodeForeground);
        Colors.TargetColor = _green;
        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);

        PlaceGradient();

        Assert.Equal(_green, First.Foreground);
        Assert.Equal(_blue, Last.Foreground);
    }

    // Its nodes have colours all the same, but the user never saw them.
    [Fact]
    public void AGradientWithoutColours_LeavesNoneForTheNext()
    {
        Colors.Set(_red, _blue);
        PlaceGradient();
        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);

        Colors.Set(_green, _red);
        Options.Set(GradientOptions.Foreground, true);
        PlaceGradient();

        Assert.Equal(_green, First.Foreground);
        Assert.Equal(_red, Last.Foreground);
    }

    private string? Warning() => GradientTool.Definition.WarningFor!(_context.Settings, _session.Document);

    // What clicking one of the selected node's swatches does.
    private void ChooseSwatch(ColorToolOption option) =>
        Colors.OptionTarget = new ColorOptionTarget(_tool.ShownOptions[0].Values, option);

    // How often the text's colour changes along the row.
    private static int ColorChangesIn(Layer layer)
    {
        var colors = Enumerable.Range(0, layer.Size.Width)
            .Select(x => layer.GetCell(new CellPoint(x, 1)).Foreground)
            .ToArray();
        return colors.Zip(colors.Skip(1)).Count(pair => pair.First != pair.Second);
    }
}
