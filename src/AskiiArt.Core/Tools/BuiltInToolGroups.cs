// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Brush;
using AskiiArt.Core.Tools.Curves;
using AskiiArt.Core.Tools.Eraser;
using AskiiArt.Core.Tools.Filling;
using AskiiArt.Core.Tools.Gradients;
using AskiiArt.Core.Tools.Hand;
using AskiiArt.Core.Tools.Lines;
using AskiiArt.Core.Tools.Moving;
using AskiiArt.Core.Tools.Picking;
using AskiiArt.Core.Tools.Selecting;
using AskiiArt.Core.Tools.Shapes;
using AskiiArt.Core.Tools.Tables;
using AskiiArt.Core.Tools.Text;

namespace AskiiArt.Core.Tools;

/// <summary>The groups of the built-in tools (ADR 0049), which register the way a plugin's would.</summary>
public static class BuiltInToolGroups
{
    /// <summary>
    /// The Hand tool, which has no letter: Esc picks it whenever the active tool isn't using Esc (ADR 0041, ADR 0066).
    /// </summary>
    public static ToolGroup Hand { get; } = new("askiiart.group.hand", "ToolHand", "tool.hand", null, [HandTool.Id]);

    /// <summary>
    /// The Transform tools, on V (ADR 0066, ADR 0096): Move, which scales too, and the ones still to come. The group's
    /// id is from when Move was its only tool, and stays so that settings still know it.
    /// </summary>
    public static ToolGroup Transform { get; } = new("askiiart.group.move", "ToolGroupTransform", "tool.move", 'V',
        [MoveTool.Id])
    {
        PlannedTools =
        [
            new ToolDescriptor("askiiart.transform.rotate", "ToolRotate", "tool.transform.rotate", "transform"),
            new ToolDescriptor("askiiart.transform.scale", "ToolScale", "tool.transform.scale", "transform"),
            new ToolDescriptor("askiiart.transform.skew", "ToolSkew", "tool.transform.skew", "transform"),
            new ToolDescriptor("askiiart.transform.distort", "ToolDistort", "tool.transform.distort", "transform"),
            new ToolDescriptor("askiiart.transform.perspective", "ToolPerspective", "tool.transform.perspective",
                "transform")
        ]
    };

    /// <summary>The Text tool, on T.</summary>
    public static ToolGroup Text { get; } = new("askiiart.group.text", "ToolText", "tool.text", 'T', [TextTool.Id]);

    /// <summary>
    /// The selection tools, on M (ADR 0055, ADR 0060, ADR 0063): Rectangle Select, Ellipse Select, the Lasso, the
    /// Polygonal Lasso and the Magic Wand, which W also picks.
    /// </summary>
    public static ToolGroup Select { get; } = new("askiiart.group.select", "ToolGroupSelect", "tool.select", 'M',
        [RectangleSelectTool.Id, EllipseSelectTool.Id, LassoTool.Id, PolygonalLassoTool.Id, MagicWandTool.Id])
    {
        ToolLetters = new Dictionary<char, string> { ['W'] = MagicWandTool.Id }
    };

    /// <summary>
    /// The Brush, which paints ramps, then the FG Brush, the BG Brush, the Character Brush (ADR 0053) and the Line Brush
    /// (ADR 0091), on B.
    /// </summary>
    public static ToolGroup Brush { get; } = new("askiiart.group.brush", "ToolGroupBrush", "tool.brush", 'B',
        [
            BrushTool.Id, ColorBrushTool.ForegroundId, ColorBrushTool.BackgroundId, CharacterBrushTool.Id,
            LineBrushTool.Id
        ]);

    /// <summary>The Eraser, then the Soft Eraser and the BG Eraser, on E (ADR 0050).</summary>
    public static ToolGroup Eraser { get; } = new("askiiart.group.eraser", "ToolGroupEraser", "tool.eraser", 'E',
        [EraserTool.Id, SoftEraserTool.Id, EraserTool.BackgroundId]);

    /// <summary>
    /// The shape tools, on U (ADR 0079, ADR 0080, ADR 0083, ADR 0089): Line, Curve, Rectangle, Ellipse and Table.
    /// </summary>
    public static ToolGroup Shapes { get; } = new("askiiart.group.shapes", "ToolGroupShapes", "tool.shapes", 'U',
        [LineTool.Id, CurveTool.Id, BoxShapeTool.RectangleId, BoxShapeTool.EllipseId, TableTool.Id]);

    /// <summary>Fill, then the Gradient tool, on G (ADR 0084, ADR 0088).</summary>
    public static ToolGroup Fill { get; } =
        new("askiiart.group.fill", "ToolGroupFill", "tool.fill", 'G', [FillTool.Id, GradientTool.Id]);

    /// <summary>The Eyedropper, on I (ADR 0088).</summary>
    public static ToolGroup Eyedropper { get; } =
        new("askiiart.group.eyedropper", "ToolEyedropper", "tool.eyedropper", 'I', [EyedropperTool.Id]);

    /// <summary>Every built-in group, in the order the Tools toolbar shows them.</summary>
    public static IReadOnlyList<ToolGroup> All { get; } =
        [Hand, Transform, Select, Text, Brush, Eraser, Shapes, Fill, Eyedropper];
}
