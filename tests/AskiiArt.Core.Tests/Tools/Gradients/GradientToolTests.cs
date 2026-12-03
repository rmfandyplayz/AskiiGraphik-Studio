// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using System.Text;
using AskiiArt.Core.Commands;
using AskiiArt.Core.Documents;
using AskiiArt.Core.Editing;
using AskiiArt.Core.Ramps;
using AskiiArt.Core.Tools;
using AskiiArt.Core.Tools.Gradients;
using AskiiArt.Core.Tools.Options;
using AskiiArt.Core.Tools.RampStrokes;

namespace AskiiArt.Core.Tests.Tools.Gradients;

// The Gradient tool (ADR 0084): two clicks or a drag place its line, nodes are added, dragged and removed on it, and
// the gradient shows in the document all along. Cells here are half as wide as they're tall, as in most fonts, and a
// marker reaches 0.4 of a cell. Most gradients go from the second cell of the second row to the tenth, so each cell
// between is an eighth of the way. The other parts of this class are about its midpoints and colours (ADR 0085).
public sealed partial class GradientToolTests
{
    private const double HalfAsWide = 0.5;
    private const string DarkToLight = "@@%#*+=-:...";
    private const string Nothing = "············";

    private static readonly ToolMarkerReach _reach = new(0.4, 0.4);
    private static readonly CellColor _red = TestCells.Ansi(AnsiColor.Red);
    private static readonly CanvasPoint _start = new(1.5, 1.5);
    private static readonly CanvasPoint _end = new(9.5, 1.5);

    private readonly EditingSession _session;
    private readonly ToolContext _context;
    private readonly GradientTool _tool;

    public GradientToolTests()
    {
        _session = new EditingSession(
            Document.Create(new CanvasSize(12, 4), "Layer", CharacterSet.Ascii, colorMode: ColorMode.Ansi));
        _context = TestTools.Context(_session, HalfAsWide, TestTools.RampSteps);
        _tool = new GradientTool(_context);
    }

    private Layer Layer => _session.Document.ActiveFrame.Layers[0];

    private CommandHistory History => _session.History;

    private ToolOptionValues Options => _context.Settings.For(GradientOptions.Group);

    private string Row => TestCells.Read(Layer)[1];

    private IReadOnlyList<ToolMarker> Markers => _tool.Overlay.Markers ?? [];

    // Placing

    [Fact]
    public void TwoClicks_PlaceAGradient_WhichFillsTheCanvas_AndEnterMakesItOneStep()
    {
        Click(_start);
        Assert.Equal(Nothing, Row);
        Click(_end);

        Assert.Equal([DarkToLight, DarkToLight, DarkToLight, DarkToLight], TestCells.Read(Layer));
        Assert.Equal([_start, _end], _tool.Overlay.Path!);
        Assert.Equal([_start, _end], Markers.Select(marker => marker.Position));

        Assert.True(_tool.KeyPressed(ToolKey.Enter, ToolModifiers.None));

        Assert.False(_tool.IsEditing);
        Assert.False(_tool.TakesUndo);
        Assert.Equal(ToolOverlay.None, _tool.Overlay);
        Assert.Equal(DarkToLight, Row);
        Assert.Equal(1, History.UndoCount);
        Assert.Equal(UndoStepNames.Gradient, History.GetStepNameKey(0));

        History.Undo();
        Assert.Equal(Nothing, Row);
    }

    [Fact]
    public void ADrag_PlacesAGradient_AsOneStepOfItsOwn()
    {
        Press(_start);
        Move(_end);
        Assert.Equal(DarkToLight, Row);
        Release(_end);

        Assert.Equal(DarkToLight, Row);
        _tool.Undo();

        Assert.False(_tool.IsEditing);
        Assert.Equal(Nothing, Row);
        Assert.Equal(0, History.UndoCount);
    }

    [Fact]
    public void AfterTheFirstClick_TheGradientFollowsThePointer()
    {
        Click(_start);

        Move(new(5.5, 1.5));
        Assert.Equal("@@#+-.......", Row);

        Move(_end);
        Assert.Equal(DarkToLight, Row);

        Move(_start);
        Assert.Equal(Nothing, Row);
        Assert.Equal([new ToolMarker(_start, ToolMarkerKind.Node)], Markers);
    }

    // At 45° on screen, a cell down is two across.
    [Fact]
    public void Shift_KeepsTheSecondNodeInLine_AsItDoesTheLineToolsEnd()
    {
        Click(_start);
        Move(new(9.5, 2.5), ToolModifiers.Shift);

        Assert.Equal(_end, _tool.Overlay.Path![1]);

        _tool.ModifiersChanged(ToolModifiers.None);
        Assert.Equal(new CanvasPoint(9.5, 2.5), _tool.Overlay.Path![1]);
    }

    [Fact]
    public void OneNode_IsNoGradient_SoEnterAndEscTakeItAway()
    {
        Click(_start);
        Move(_end);
        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);
        Assert.False(_tool.IsEditing);
        Assert.Equal(0, History.UndoCount);

        Click(_start);
        Move(_end);
        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);
        Assert.False(_tool.IsEditing);
        Assert.False(_tool.TakesUndo);
        Assert.Equal(Nothing, Row);
    }

    [Fact]
    public void NothingStarts_OnALockedLayer_OrWhenItAppliesToNothing_OrTheDocumentCantHoldTheRamp()
    {
        Options.Set(GradientOptions.Text, false);
        Click(_start);
        Assert.False(_tool.IsEditing);

        Options.Set(GradientOptions.Text, true);
        Options.Set(RampOptions.Ramp, BuiltInRamps.Blocks.Id);
        Click(_start);
        Assert.False(_tool.IsEditing);

        Options.Set(RampOptions.Ramp, BuiltInRamps.Standard.Id);
        History.Execute(new SetLayerPropertiesCommand(Layer.Id, Layer.Properties with { IsLocked = true }));
        Click(_start);
        Assert.False(_tool.IsEditing);
    }

    // Nodes

    [Fact]
    public void AClickOnTheLine_AddsANode_ThatChangesNothing_AndSelectsIt()
    {
        PlaceGradient();

        Click(new(5.6, 1.7));

        Assert.Equal(3, Markers.Count);
        Assert.Equal(ToolMarkerKind.SelectedNode, Markers[1].Kind);
        Assert.Equal(5.6, Markers[1].Position.X, 9);
        Assert.Equal(1.5, Markers[1].Position.Y, 9);
        Assert.Equal(DarkToLight, Row);
    }

    [Fact]
    public void AClickAwayFromTheLine_AddsNothing_AndSelectsNoNode()
    {
        PlaceGradient();
        Click(_start);
        Assert.Equal(ToolMarkerKind.SelectedNode, Markers[0].Kind);

        Click(new(5.5, 2.5));

        Assert.Equal([ToolMarkerKind.Node, ToolMarkerKind.Node], Markers.Select(marker => marker.Kind));
        Click(new(11.5, 1.5));
        Assert.Equal(2, Markers.Count);
    }

    [Fact]
    public void AMiddleNode_SlidesAlongTheLine_WhereverThePointerGoes()
    {
        PlaceGradient();
        Click(new(5.5, 1.5));

        Drag(new(5.5, 1.5), new(7.5, 3.5));

        Assert.Equal(new CanvasPoint(7.5, 1.5), Markers[1].Position);
        Assert.Equal("@@%%#**+-...", Row);
        Drag(new(7.5, 1.5), new(30.5, 1.5));
        Assert.Equal(_end, Markers[1].Position);
    }

    [Fact]
    public void AddingANodeAndSlidingIt_IsOneStep()
    {
        PlaceGradient();

        Drag(new(5.5, 1.5), new(7.5, 1.5));
        Assert.Equal("@@%%#**+-...", Row);

        _tool.Undo();
        Assert.Equal(2, Markers.Count);
        Assert.Equal(DarkToLight, Row);
    }

    [Fact]
    public void AnEnd_CanBeDraggedAnywhere_ToTheMiddleOfACell_ButNotOntoTheOther()
    {
        PlaceGradient();

        Drag(_end, new(5.2, 1.9));
        Assert.Equal(new CanvasPoint(5.5, 1.5), _tool.Overlay.Path![1]);
        Assert.Equal("@@#+-.......", Row);

        Press(new(5.5, 1.5));
        Move(new(2.5, 1.5));
        Move(_start);
        Release(_start);
        Assert.Equal(new CanvasPoint(2.5, 1.5), _tool.Overlay.Path![1]);
    }

    [Fact]
    public void AClickOnANode_MovesNothing_AndIsNoStep()
    {
        PlaceGradient();

        Drag(_end, new(9.7, 1.3));
        Assert.Equal(_end, _tool.Overlay.Path![1]);

        _tool.Undo();
        _tool.Undo();
        Assert.False(_tool.TakesUndo);
    }

    [Fact]
    public void TheNodeUnderThePointer_IsMarked()
    {
        PlaceGradient();

        Move(new(9.6, 1.6));
        Assert.Equal([ToolMarkerKind.Node, ToolMarkerKind.NodeUnderPointer], Markers.Select(marker => marker.Kind));

        Move(new(5.5, 3.5));
        Assert.Equal([ToolMarkerKind.Node, ToolMarkerKind.Node], Markers.Select(marker => marker.Kind));
    }

    [Fact]
    public void ARightClick_RemovesANode_AndUndoBringsItBack()
    {
        PlaceGradient();
        Drag(new(5.5, 1.5), new(7.5, 1.5));

        _tool.SecondaryPressed(Input(new(7.5, 1.5)));
        Assert.Equal(2, Markers.Count);
        Assert.Equal(DarkToLight, Row);

        _tool.Undo();
        Assert.Equal(3, Markers.Count);
        Assert.Equal("@@%%#**+-...", Row);
    }

    [Theory]
    [InlineData(ToolKey.Backspace)]
    [InlineData(ToolKey.Delete)]
    public void BackspaceOrDelete_RemovesTheNodeUnderThePointer_AndDoesNothingElsewhere(ToolKey key)
    {
        PlaceGradient();
        Click(new(5.5, 1.5));

        Move(new(5.5, 3.5));
        Assert.True(_tool.KeyPressed(key, ToolModifiers.None));
        Assert.Equal(3, Markers.Count);

        Move(new(5.5, 1.5));
        Assert.True(_tool.KeyPressed(key, ToolModifiers.None));
        Assert.Equal(2, Markers.Count);
    }

    [Fact]
    public void WithoutAnEnd_TheLineEndsAtTheNextNode_AndTheLastTwoStay()
    {
        PlaceGradient();
        Click(new(5.5, 1.5));

        _tool.SecondaryPressed(Input(_end));
        Assert.Equal([_start, new CanvasPoint(5.5, 1.5)], _tool.Overlay.Path!);
        Assert.Equal("@@%#*+++++++", Row);

        _tool.SecondaryPressed(Input(_start));
        Assert.Equal(2, Markers.Count);
    }

    [Fact]
    public void ARightClickOnTheOnlyNode_TakesItAway()
    {
        Click(_start);

        _tool.SecondaryPressed(Input(_start));

        Assert.False(_tool.IsEditing);
    }

    // Undo, redo, Esc and Enter

    [Fact]
    public void UndoAndRedo_GoThroughEveryChange_AndTheHistoryHasOneStepAllAlong()
    {
        PlaceGradient();
        Drag(new(5.5, 1.5), new(7.5, 1.5));
        Drag(_end, new(8.5, 1.5));
        var last = Row;
        Assert.Equal(1, History.UndoCount);

        _tool.Undo();
        Assert.Equal("@@%%#**+-...", Row);
        _tool.Undo();
        Assert.Equal(DarkToLight, Row);
        _tool.Undo();
        Move(_start);
        Assert.Equal([_start], Markers.Select(marker => marker.Position));
        _tool.Undo();
        Assert.False(_tool.TakesUndo);
        Assert.Equal(0, History.UndoCount);

        for (var step = 0; step < 4; step++)
        {
            Assert.True(_tool.TakesRedo);
            _tool.Redo();
        }

        Assert.False(_tool.TakesRedo);
        Assert.Equal(last, Row);
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void AChangeAfterUndo_LeavesNothingToRedo()
    {
        PlaceGradient();
        Click(new(5.5, 1.5));
        _tool.Undo();

        Drag(_end, new(8.5, 1.5));

        Assert.False(_tool.TakesRedo);
    }

    [Fact]
    public void UndoDuringADrag_LetsGoOfTheNode_AndTakesNothingElseBack()
    {
        PlaceGradient();
        Press(_end);
        Move(new(5.5, 1.5));

        _tool.Undo();
        Release(new(5.5, 1.5));

        Assert.Equal(DarkToLight, Row);
        Assert.Equal(_end, _tool.Overlay.Path![1]);
    }

    [Fact]
    public void Esc_TakesTheGradientAway_AndUndoBringsItBack()
    {
        PlaceGradient();
        Assert.True(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Assert.False(_tool.IsEditing);
        Assert.Equal(Nothing, Row);
        Assert.Equal(0, History.UndoCount);
        Assert.Equal(ToolOverlay.None, _tool.Overlay);
        Assert.False(_tool.KeyPressed(ToolKey.Escape, ToolModifiers.None));

        Assert.True(_tool.TakesUndo);
        _tool.Undo();
        Assert.True(_tool.IsEditing);
        Assert.Equal(DarkToLight, Row);
        Assert.Equal(2, Markers.Count);
    }

    [Fact]
    public void AfterEsc_AnotherGradient_OrAChangeFromElsewhere_LeavesNothingToBringBack()
    {
        PlaceGradient();
        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);
        Click(new(3.5, 3.5));
        _tool.Undo();
        Assert.False(_tool.TakesUndo);

        PlaceGradient();
        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);
        TestTools.Select(_session, "############", "············", "············", "············");
        Assert.False(_tool.TakesUndo);
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void AChangeFromElsewhere_SuchAsAClickInTheHistoryWindow_EndsTheGradient()
    {
        PlaceGradient();

        History.Undo();

        Assert.False(_tool.IsEditing);
        Assert.False(_tool.TakesUndo);
        Assert.Equal(ToolOverlay.None, _tool.Overlay);
        Assert.Equal(Nothing, Row);

        History.Redo();
        Assert.Equal(DarkToLight, Row);
    }

    [Fact]
    public void SwitchingTools_KeepsTheGradient_ButNotASingleNode()
    {
        PlaceGradient();
        _tool.Deactivate();
        Assert.Equal(DarkToLight, Row);
        Assert.Equal(1, History.UndoCount);

        var another = new GradientTool(_context);
        another.PointerPressed(Input(_start));
        another.PointerReleased(Input(_start));
        another.PointerMoved(Input(new(1.5, 3.5)));
        another.Deactivate();
        Assert.Equal(DarkToLight, Row);
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void ChoosingAnotherLayer_FinishesTheGradient()
    {
        var other = TestCells.AddLayer(_session.Document);
        PlaceGradient();

        _session.SetActiveLayer(other.Id);

        Assert.False(_tool.IsEditing);
        Assert.Equal(DarkToLight, Row);
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void BeforeAGradient_TheKeysAreNotTheTools()
    {
        foreach (var key in new[] { ToolKey.Enter, ToolKey.Escape, ToolKey.Backspace, ToolKey.Delete })
            Assert.False(_tool.KeyPressed(key, ToolModifiers.None));
    }

    // The options

    [Fact]
    public void TheOptionsShown_AreOnlyThoseThatCount()
    {
        ToolOption[] appliesTo =
        [
            GradientOptions.Text, GradientOptions.Density, GradientOptions.Foreground, GradientOptions.Background
        ];
        Assert.Equal([.. appliesTo, RampOptions.Ramp], ShownOptions());

        Options.Set(GradientOptions.Density, true);
        Assert.Equal([.. appliesTo, GradientOptions.FadeTo, RampOptions.Ramp], ShownOptions());

        Options.Set(GradientOptions.Text, false);
        Assert.Equal([GradientOptions.Text, GradientOptions.Foreground, GradientOptions.Background], ShownOptions());
    }

    [Fact]
    public void ASelectedNodesOptions_ShowInTheirPlace_WithItsDensityOnlyWhileItCounts()
    {
        var changes = 0;
        PlaceGradient();
        _tool.ShownOptionsChanged += (_, _) => changes++;

        Click(_end);
        Assert.Equal([GradientOptions.NodeCharacter], ShownOptions());
        Assert.Equal(new Rune('.'), Node(GradientOptions.NodeCharacter));
        Assert.Equal(1, changes);

        Click(_start);
        Assert.Equal(new Rune('@'), Node(GradientOptions.NodeCharacter));
        Assert.Equal(1, changes);

        Options.Set(GradientOptions.Density, true);
        Assert.Equal([GradientOptions.NodeCharacter, GradientOptions.NodeDensity], ShownOptions());

        Click(new(5.5, 3.5));
        Assert.Equal(GradientOptions.Text, ShownOptions()[0]);
    }

    [Fact]
    public void ChoosingANodesCharacter_IsAStep()
    {
        PlaceGradient();
        Click(_start);

        SetCharacter('A');
        Assert.Equal("AA++==-::...", Row);

        _tool.Undo();
        Assert.Equal(DarkToLight, Row);
        Assert.Equal(new Rune('@'), Node(GradientOptions.NodeCharacter));
        Assert.Equal(ToolMarkerKind.SelectedNode, Markers[0].Kind);
    }

    [Fact]
    public void ACharacterTheDocumentCantHold_ChangesNothing()
    {
        PlaceGradient();
        Click(_start);

        _tool.ShownOptions[0].Values.Set(GradientOptions.NodeCharacter, new Rune('█'));

        Assert.Equal(DarkToLight, Row);
        Assert.Equal(new Rune('@'), Node(GradientOptions.NodeCharacter));
    }

    [Fact]
    public void ANodesDensity_FadesTheGradient_AndADragOfItsSliderIsOneStep()
    {
        Options.Set(GradientOptions.Density, true);
        PlaceGradient();
        Assert.Equal("@@%#*+-:.···", Row);
        Click(_end);
        Assert.Equal(0, Node(GradientOptions.NodeDensity));

        SetDensity(30);
        SetDensity(60);
        SetDensity(100);
        Assert.Equal("@@@@@@@@@@@@", Row);
        _tool.ShownOptions[0].Values.EndAdjustment();
        SetDensity(0);

        _tool.Undo();
        Assert.Equal("@@@@@@@@@@@@", Row);
        Assert.Equal(100, Node(GradientOptions.NodeDensity));
        _tool.Undo();
        Assert.Equal("@@%#*+-:.···", Row);
    }

    [Fact]
    public void ANodesExactDensity_IsKept_ThoughTheOptionsShowItRounded()
    {
        Options.Set(GradientOptions.Density, true);
        PlaceGradient();
        var row = Row;

        Click(new(4.2, 1.5));

        Assert.Equal(66, Node(GradientOptions.NodeDensity));
        Assert.Equal(row, Row);
    }

    [Fact]
    public void ChangingTheToolsOptions_RedrawsTheGradient()
    {
        TestCells.Paint(Layer, "AAAAAAAAAAAA", "AAAAAAAAAAAA");
        PlaceGradient();
        Assert.Equal(DarkToLight, Row);

        Options.Set(GradientOptions.Density, true);
        Assert.Equal(DarkToLight, Row);

        Options.Set(GradientOptions.Text, false);
        Assert.Equal("AAAAAAAAAAAA", Row);
        Assert.Equal(2, Markers.Count);

        Options.Set(GradientOptions.Text, true);
        _context.Colors.Foreground = _red;
        Assert.Equal(DarkToLight, Row);
        Assert.Equal(_red, Layer.GetCell(new CellPoint(0, 1)).Foreground);
        Assert.Equal(1, History.UndoCount);
    }

    [Fact]
    public void ALowDensity_FadesToTheArt_OrToEmpty_AsChosen()
    {
        TestCells.Paint(Layer, "AAAAAAAAAAAA", "AAAAAAAAAAAA");
        Options.Set(GradientOptions.Density, true);
        PlaceGradient();
        Assert.Equal("@@@%%%##AAAA", Row);

        Options.Set(GradientOptions.FadeTo, GradientOptions.FadeTo.Choices[1].Value);
        Assert.Equal("@@%#*+-:.···", Row);
    }

    // The next gradient

    [Fact]
    public void TheNextGradient_StartsWithTheLastOnesEnds()
    {
        PlaceGradient();
        Click(_start);
        SetCharacter('A');
        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);
        History.Undo();

        PlaceGradient();

        Assert.Equal("AA++==-::...", Row);
    }

    [Fact]
    public void ThrowingAGradientAway_KeepsNothingForTheNext()
    {
        PlaceGradient();
        Click(_start);
        SetCharacter('A');
        _tool.KeyPressed(ToolKey.Escape, ToolModifiers.None);

        PlaceGradient();

        Assert.Equal(DarkToLight, Row);
    }

    [Fact]
    public void ACharacterTheDocumentCantHold_IsNotTakenFromTheLastGradient()
    {
        var blocks = new GradientEnds(new(GradientInk.Of(new Rune('█'))), new(GradientInk.Lightest));
        _context.Settings.LastGradientEnds.Keep(Gradient.Between(_start, _end, blocks),
            new GradientParts(Text: true, Density: false, Foreground: false, Background: false));

        PlaceGradient();

        Assert.Equal(DarkToLight, Row);
    }

    [Fact]
    public void ChosenCharacters_GoToRecent_OnceTheGradientIsFinished()
    {
        PlaceGradient();
        Click(_start);
        SetCharacter('A');
        Assert.Empty(_context.Settings.RecentGlyphs.Glyphs);

        _tool.KeyPressed(ToolKey.Enter, ToolModifiers.None);

        Assert.Equal([new Rune('A')], _context.Settings.RecentGlyphs.Glyphs);
    }

    [Fact]
    public void TheOverlayChanges_OnlyWhenItLooksDifferent()
    {
        PlaceGradient();
        Move(new(5.5, 3.5));
        var changes = 0;
        _tool.OverlayChanged += (_, _) => changes++;

        Move(new(6.5, 3.5));
        Assert.Equal(0, changes);

        Move(_start);
        Assert.Equal(1, changes);
    }

    private void PlaceGradient()
    {
        Click(_start);
        Click(_end);
    }

    private ToolOption[] ShownOptions() => [.. _tool.ShownOptions.Select(shown => shown.Option)];

    private Rune Node(GlyphToolOption option) => _tool.ShownOptions[0].Values.Get(option);

    private int Node(NumberToolOption option) => _tool.ShownOptions[0].Values.Get(option);

    private void SetCharacter(char character) =>
        _tool.ShownOptions[0].Values.Set(GradientOptions.NodeCharacter, new Rune(character));

    private void SetDensity(int percent) =>
        _tool.ShownOptions[0].Values.Set(GradientOptions.NodeDensity, percent);

    private void Click(CanvasPoint point)
    {
        Press(point);
        Release(point);
    }

    private void Drag(CanvasPoint from, CanvasPoint to)
    {
        Press(from);
        Move(to);
        Release(to);
    }

    private void Press(CanvasPoint point, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerPressed(Input(point, modifiers));

    private void Move(CanvasPoint point, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerMoved(Input(point, modifiers));

    private void Release(CanvasPoint point, ToolModifiers modifiers = ToolModifiers.None) =>
        _tool.PointerReleased(Input(point, modifiers));

    private static ToolPointerInput Input(CanvasPoint point, ToolModifiers modifiers = ToolModifiers.None)
    {
        var cell = new CellPoint((int)Math.Floor(point.X), (int)Math.Floor(point.Y));
        return new ToolPointerInput(cell, point.X - cell.X, point.Y - cell.Y, modifiers, MarkerReach: _reach);
    }
}
