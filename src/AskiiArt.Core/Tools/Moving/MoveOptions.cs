// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>The Move tool's options (ADR 0096).</summary>
public static class MoveOptions
{
    /// <summary>The value for text that keeps its size.</summary>
    public const string KeepsText = "keep";

    /// <summary>The value for text that grows with the art by repeating each of its characters.</summary>
    public const string RepeatsText = "repeat";

    /// <summary>What happens to text in art that's made larger. It counts from the next drag of a handle.</summary>
    public static ChoiceToolOption ScaledText { get; } = new("scaledText", "ToolOptionScaledText",
        [
            new ToolOptionChoice(KeepsText, "ToolOptionScaledTextKeep"),
            new ToolOptionChoice(RepeatsText, "ToolOptionScaledTextRepeat")
        ],
        KeepsText)
    {
        Look = ToolOptionChoiceLook.DropDown
    };

    /// <summary>The tool's options.</summary>
    public static ToolOptionGroup Group { get; } = new(MoveTool.Id, [ScaledText]);

    /// <summary>Whether <paramref name="values"/> say text grows by repeating its characters.</summary>
    internal static bool RepeatText(ToolOptionValues values) => values.Get(ScaledText) == RepeatsText;
}
