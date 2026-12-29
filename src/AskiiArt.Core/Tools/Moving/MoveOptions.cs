// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Tools.Options;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>The Move tool's options (ADRs 0096, 0097).</summary>
public static class MoveOptions
{
    /// <summary>The value for text that keeps its size.</summary>
    public const string KeepsText = "keep";

    /// <summary>The value for text that grows with the art by repeating each of its characters.</summary>
    public const string RepeatsText = "repeat";

    /// <summary>The value for text that stays upright and in one piece.</summary>
    public const string UprightText = "upright";

    /// <summary>The value for text whose letters follow the angle, each upright.</summary>
    public const string FollowingText = "follow";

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

    /// <summary>
    /// What happens to text in art that's turned: by the box's knob from its next drag on, and by a quarter turn that
    /// keeps the look, whichever tool is in use.
    /// </summary>
    public static ChoiceToolOption RotatedText { get; } = new("rotatedText", "ToolOptionRotatedText",
        [
            new ToolOptionChoice(UprightText, "ToolOptionRotatedTextUpright"),
            new ToolOptionChoice(FollowingText, "ToolOptionRotatedTextFollow")
        ],
        UprightText)
    {
        Look = ToolOptionChoiceLook.DropDown
    };

    /// <summary>The tool's options.</summary>
    public static ToolOptionGroup Group { get; } = new(MoveTool.Id, [ScaledText, RotatedText]);

    /// <summary>Whether <paramref name="values"/> say text grows by repeating its characters.</summary>
    internal static bool RepeatText(ToolOptionValues values) => values.Get(ScaledText) == RepeatsText;

    /// <summary>Whether <paramref name="values"/> say text stays upright and in one piece.</summary>
    internal static bool KeepTextUpright(ToolOptionValues values) => values.Get(RotatedText) == UprightText;
}
