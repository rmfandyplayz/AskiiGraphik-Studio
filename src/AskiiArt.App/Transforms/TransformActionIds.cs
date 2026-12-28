// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

namespace AskiiArt.App.Transforms;

/// <summary>The ids of <see cref="TransformActions"/>. Menus refer to actions by these.</summary>
internal static class TransformActionIds
{
    public const string FlipHorizontally = "askiiart.transform.flipHorizontally";
    public const string FlipVertically = "askiiart.transform.flipVertically";
    public const string RotateRightPerceptually = "askiiart.transform.rotateRightPerceptually";
    public const string RotateLeftPerceptually = "askiiart.transform.rotateLeftPerceptually";
    public const string RotateRightMathematically = "askiiart.transform.rotateRightMathematically";
    public const string RotateLeftMathematically = "askiiart.transform.rotateLeftMathematically";
}
