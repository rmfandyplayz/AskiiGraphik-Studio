// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// How the cells of a <see cref="FloatingMove"/> stand and how large their box is, against how they were when the move
/// began. The cells are always worked out from the original ones and this, so that whatever is done and undone again
/// gives them back exactly (ADRs 0092, 0096).
/// </summary>
/// <param name="Orientation">How they stand.</param>
/// <param name="KeepsLook">
/// Whether a quarter turn draws the art again so that it keeps its look (ADR 0093), rather than turning the cells.
/// </param>
/// <param name="SetBox">
/// The box as it was last scaled, or the original one. The box after a quarter turn follows from it, so turning on until
/// the cells stand the same way brings back exactly this size.
/// </param>
/// <param name="IsSetOnItsSide">Whether the cells stood on their side when the box was scaled.</param>
/// <param name="RepeatsText">Whether text in larger art grows with it by repeating its characters.</param>
internal readonly record struct FloatingPose(CellOrientation Orientation, bool KeepsLook, CellRect SetBox,
    bool IsSetOnItsSide, bool RepeatsText)
{
    // How much of a cell a box may stick out by without getting another row or column for it. With less, a selection
    // that's turned afresh again and again would grow each time. With half, a small one would lose room for its art.
    private const double Spare = 1.0 / 3;

    /// <summary>Whether the art is drawn again in one go with the quarter turn, rather than turned cell for cell.</summary>
    public bool TurnsTheLook => KeepsLook && Orientation.SwapsSides;

    /// <summary>The pose of cells in <paramref name="box"/> that nothing has been done to.</summary>
    public static FloatingPose Original(CellRect box) =>
        new(CellOrientation.Original, KeepsLook: false, box, IsSetOnItsSide: false, RepeatsText: false);

    /// <summary>The pose after <paramref name="change"/>. Flips leave it as it is how a quarter turn is made.</summary>
    public FloatingPose Then(Reorientation change) => this with
    {
        Orientation = Orientation.Then(change),
        KeepsLook = change switch
        {
            Reorientation.RotateRightPerceptually or Reorientation.RotateLeftPerceptually => true,
            Reorientation.RotateRightMathematically or Reorientation.RotateLeftMathematically => false,
            _ => KeepsLook
        }
    };

    /// <summary>
    /// The pose once the box has the size of <paramref name="box"/>, for cells <paramref name="cellWidthToHeight"/> as
    /// wide as tall. As large as the original box would be, standing this way, it's the original one again. As large as
    /// it already is, nothing changes, the text included.
    /// </summary>
    public FloatingPose ScaledTo(CellRect box, bool repeatsText, CellRect originalBox, double cellWidthToHeight)
    {
        if (IsSameSize(box, BoxIn(cellWidthToHeight)))
            return this;

        var unscaled = this with { SetBox = originalBox, IsSetOnItsSide = false, RepeatsText = false };
        if (IsSameSize(box, unscaled.BoxIn(cellWidthToHeight)))
            return unscaled;

        return this with
        {
            SetBox = new CellRect(originalBox.X, originalBox.Y, box.Width, box.Height),
            IsSetOnItsSide = Orientation.SwapsSides,
            RepeatsText = repeatsText
        };
    }

    /// <summary>
    /// The box the cells are in, before the move has taken them anywhere, for cells
    /// <paramref name="cellWidthToHeight"/> as wide as tall.
    /// </summary>
    public CellRect BoxIn(double cellWidthToHeight) =>
        Orientation.SwapsSides == IsSetOnItsSide ? SetBox : OnOtherSide(SetBox, cellWidthToHeight);

    /// <summary>The same with the cells upright, or upside down.</summary>
    public CellRect UprightBoxIn(double cellWidthToHeight) =>
        IsSetOnItsSide ? OnOtherSide(SetBox, cellWidthToHeight) : SetBox;

    private static bool IsSameSize(CellRect one, CellRect other) =>
        one.Width == other.Width && one.Height == other.Height;

    // The box a quarter turn makes of another, about the same middle: the size that looks like the old one turned, or
    // with as many columns as the other has rows. Half a cell left over goes the same way for every box of one size
    // here, so turning on and back returns to it.
    private CellRect OnOtherSide(CellRect box, double cellWidthToHeight)
    {
        if (!KeepsLook)
            return new CellOrientation(IsMirrored: false, QuarterTurns: 1).Place(box);

        var width = WholeSize(box.Height / cellWidthToHeight);
        var height = WholeSize(box.Width * cellWidthToHeight);
        return new CellRect(
            (int)Math.Floor(box.X + (box.Width - width) / 2.0),
            (int)Math.Floor(box.Y + (box.Height - height) / 2.0),
            width, height);
    }

    private static int WholeSize(double size) => Math.Max(1, (int)Math.Ceiling(size - Spare));
}
