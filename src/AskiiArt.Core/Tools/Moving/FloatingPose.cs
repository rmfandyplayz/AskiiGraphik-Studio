// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms;
using AskiiArt.Core.Transforms.Redrawing;

namespace AskiiArt.Core.Tools.Moving;

/// <summary>
/// How the cells of a <see cref="FloatingMove"/> stand and how large their box is, against how they were when the move
/// began. The cells are always worked out from the original ones and this, so that whatever is done and undone again
/// gives them back exactly (ADRs 0092, 0096, 0097).
/// </summary>
/// <param name="Orientation">How they stand, to the nearest quarter turn.</param>
/// <param name="Tilt">How far they're turned from there, in degrees clockwise: from more than -45 to 45.</param>
/// <param name="KeepsLook">
/// Whether the turn draws the art again so that it keeps its look (ADR 0093), rather than turning it as though cells were
/// square.
/// </param>
/// <param name="Text">
/// What happens to the words. They're only kept upright when they've been turned, as a flip takes each character along.
/// </param>
/// <param name="SetBox">
/// The box as it was last scaled, or the original one. The box after a quarter turn follows from it, so turning on until
/// the cells stand the same way brings back exactly this size.
/// </param>
/// <param name="SideCellWidth">
/// Null if the cells stood upright or upside down when the box was scaled. If they stood on their side, how wide a cell
/// counted for its height in the turn that took them there.
/// </param>
/// <param name="Nudge">
/// How far the middle of a tilted box is from that of <paramref name="SetBox"/>: up to half a cell, as scaling it can
/// take its sides anywhere.
/// </param>
internal readonly record struct FloatingPose(CellOrientation Orientation, double Tilt, bool KeepsLook,
    RedrawnText Text, CellRect SetBox, double? SideCellWidth, CanvasPoint Nudge)
{
    // How much of a cell a box may stick out by without getting another row or column for it. With less, a selection
    // that's turned afresh again and again would grow each time. With half, a small one would lose room for its art.
    private const double Spare = 1.0 / 3;

    private static readonly CellOrientation _onItsSide = new(IsMirrored: false, QuarterTurns: 1);

    /// <summary>Whether the art is turned to an angle between two quarter turns.</summary>
    public bool IsTilted => Tilt != 0;

    /// <summary>Whether the art is drawn again in one go with the turn, rather than turned cell for cell.</summary>
    public bool IsDrawnTurned => IsTilted || (KeepsLook && Orientation.SwapsSides);

    /// <summary>How far the art is turned, quarter turns included.</summary>
    public BoxTurn Turn => new(BoxTurn.Normalized(90 * Orientation.QuarterTurns + Tilt), KeepsLook);

    /// <summary>The middle of a tilted box, before the move has taken it anywhere.</summary>
    public CanvasPoint TiltedMiddle
    {
        get
        {
            var middle = MiddleOf(SetBox);
            return new CanvasPoint(middle.X + Nudge.X, middle.Y + Nudge.Y);
        }
    }

    /// <summary>How large the box is with the cells upright, which can be a part of a cell more than a whole number.</summary>
    public (double Width, double Height) UprightSize => SideCellWidth is { } cellWidth
        ? (SetBox.Height / cellWidth, SetBox.Width * cellWidth)
        : (SetBox.Width, SetBox.Height);

    /// <summary>The box with the cells upright, or upside down, before the move has taken them anywhere.</summary>
    public CellRect UprightBox => SideCellWidth switch
    {
        null => SetBox,
        1 => _onItsSide.Place(SetBox),
        _ => WholeBox(UprightSize)
    };

    /// <summary>The pose of cells in <paramref name="box"/> that nothing has been done to.</summary>
    public static FloatingPose Original(CellRect box) => new(CellOrientation.Original, Tilt: 0, KeepsLook: false,
        Text: default, box, SideCellWidth: null, Nudge: default);

    /// <summary>The middle of <paramref name="box"/>.</summary>
    public static CanvasPoint MiddleOf(CellRect box) => new(box.X + box.Width / 2.0, box.Y + box.Height / 2.0);

    /// <summary>Whether the box has another size than <paramref name="originalBox"/>, not counting its turn.</summary>
    public bool IsScaled(CellRect originalBox) => SideCellWidth is not null || SetBox != originalBox;

    /// <summary>
    /// The pose after <paramref name="change"/>. Flips leave it as it is how a turn is made, and turn a tilted box the
    /// other way.
    /// </summary>
    /// <param name="change">The flip or quarter turn.</param>
    /// <param name="isTextUpright">
    /// Whether a turn that keeps the look keeps words upright and whole. The other kind takes each character along.
    /// </param>
    public FloatingPose Then(Reorientation change, bool isTextUpright)
    {
        var changed = FlippedInItsBox(change);
        return change switch
        {
            Reorientation.RotateRightPerceptually or Reorientation.RotateLeftPerceptually =>
                (changed with { KeepsLook = true }).TurnedTo(changed.Turn.Degrees, isTextUpright),
            Reorientation.RotateRightMathematically or Reorientation.RotateLeftMathematically =>
                (changed with { KeepsLook = false }).TurnedTo(changed.Turn.Degrees, isTextUpright: false),
            _ => changed.TurnedTo(BoxTurn.Normalized(90 * changed.Orientation.QuarterTurns - Tilt), Text.IsUpright)
        };
    }

    /// <summary>The pose after a flip of what's in the box, left to right or upside down as the box stands.</summary>
    public FloatingPose FlippedInItsBox(Reorientation flip) => this with { Orientation = Orientation.Then(flip) };

    /// <summary>
    /// The pose turned to <paramref name="turn"/>, counted from the art standing upright. As far as it already is,
    /// nothing changes, the text included. Upright, or upside down, both ways to turn come to the same.
    /// </summary>
    public FloatingPose TurnedTo(BoxTurn turn, bool isTextUpright)
    {
        var isSameWay = turn.KeepsLook == KeepsLook || turn.Degrees % 180 == 0;
        if (turn.Degrees.Equals(Turn.Degrees) && isSameWay)
            return this;

        return (this with { KeepsLook = turn.KeepsLook }).TurnedTo(turn.Degrees, isTextUpright);
    }

    /// <summary>
    /// The pose once the box has the size of <paramref name="box"/>, for cells <paramref name="cellWidthToHeight"/> as
    /// wide as tall. As large as the original box would be, standing this way, it's the original one again. As large as
    /// it already is, nothing changes, the text included.
    /// </summary>
    public FloatingPose ScaledTo(CellRect box, bool repeatsText, CellRect originalBox, double cellWidthToHeight)
    {
        if (IsSameSize(box, BoxIn(cellWidthToHeight)))
            return this;

        var unscaled = this with
        {
            SetBox = originalBox,
            SideCellWidth = null,
            Text = Text with { IsRepeated = false }
        };
        if (IsSameSize(box, unscaled.BoxIn(cellWidthToHeight)))
            return unscaled;

        return this with
        {
            SetBox = new CellRect(originalBox.X, originalBox.Y, box.Width, box.Height),
            SideCellWidth = Orientation.SwapsSides ? BoxTurn.CellWidthFor(KeepsLook, cellWidthToHeight) : null,
            Text = Text with { IsRepeated = repeatsText }
        };
    }

    /// <summary>
    /// The pose with the middle of its tilted box at <paramref name="middle"/>, and how many whole cells the move has to
    /// take it for that.
    /// </summary>
    public (FloatingPose Pose, CellPoint Offset) WithTiltedMiddleAt(CanvasPoint middle)
    {
        var from = MiddleOf(SetBox);
        var (across, down) = (middle.X - from.X, middle.Y - from.Y);
        var offset = new CellPoint((int)Math.Round(across), (int)Math.Round(down));
        return (this with { Nudge = new CanvasPoint(across - offset.X, down - offset.Y) }, offset);
    }

    /// <summary>
    /// The box the cells are in without its tilt, before the move has taken them anywhere, for cells
    /// <paramref name="cellWidthToHeight"/> as wide as tall.
    /// </summary>
    public CellRect BoxIn(double cellWidthToHeight)
    {
        if (!Orientation.SwapsSides)
            return UprightBox;

        var cellWidth = BoxTurn.CellWidthFor(KeepsLook, cellWidthToHeight);
        if (SideCellWidth is { } setWidth && setWidth.Equals(cellWidth))
            return SetBox;

        return KeepsLook ? WholeBox(SizeOnItsSide(cellWidth)) : _onItsSide.Place(UprightBox);
    }

    /// <summary>The box with its tilt, for the handles on it, before the move has taken it anywhere.</summary>
    public MoveBox PlacedIn(double cellWidthToHeight)
    {
        var box = BoxIn(cellWidthToHeight);
        if (!IsTilted)
            return MoveBox.Along(box, Turn);

        // The tilted box needn't be whole cells large, so nothing jumps where it's nearer the next quarter turn.
        var cellWidth = BoxTurn.CellWidthFor(KeepsLook, cellWidthToHeight);
        var (width, height) = Orientation.SwapsSides ? SizeOnItsSide(cellWidth) : UprightSize;
        var middle = MiddleOf(box);
        var sizing = ArtTransform.Scaled(middle, middle, width / box.Width, height / box.Height);
        var tilting = ArtTransform.Turned(middle, TiltedMiddle, Tilt, 1, cellWidth);
        return new MoveBox(box, tilting.After(sizing), Turn, Tilt);
    }

    private static bool IsSameSize(CellRect one, CellRect other) =>
        one.Width == other.Width && one.Height == other.Height;

    // Turned as far as told, mirrored as it is. Art that isn't turned at all has no use for upright words.
    private FloatingPose TurnedTo(double degrees, bool isTextUpright)
    {
        var turn = new BoxTurn(degrees, KeepsLook);
        return this with
        {
            Orientation = Orientation with { QuarterTurns = turn.QuarterTurns },
            Tilt = turn.Tilt,
            Text = Text with { IsUpright = isTextUpright && degrees != 0 }
        };
    }

    private (double Width, double Height) SizeOnItsSide(double cellWidth) =>
        (UprightSize.Height / cellWidth, UprightSize.Width * cellWidth);

    // A box of about a size in whole cells, about the same middle as the set one. Half a cell left over goes the same
    // way for every box of one size here, so turning on and back returns to it.
    private CellRect WholeBox((double Width, double Height) size)
    {
        var width = WholeSize(size.Width);
        var height = WholeSize(size.Height);
        return new CellRect(
            (int)Math.Floor(SetBox.X + (SetBox.Width - width) / 2.0),
            (int)Math.Floor(SetBox.Y + (SetBox.Height - height) / 2.0),
            width, height);
    }

    private static int WholeSize(double size) => Math.Max(1, (int)Math.Ceiling(size - Spare));
}
