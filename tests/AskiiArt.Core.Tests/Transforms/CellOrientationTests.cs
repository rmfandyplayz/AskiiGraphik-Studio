// SPDX-License-Identifier: GPL-3.0-or-later
// Written with Claude Code (Anthropic).

using AskiiArt.Core.Documents;
using AskiiArt.Core.Transforms;

namespace AskiiArt.Core.Tests.Transforms;

public sealed class CellOrientationTests
{
    private const int Width = 3;
    private const int Height = 2;

    public static TheoryData<Reorientation> Changes => new(Enum.GetValues<Reorientation>());

    [Theory]
    [InlineData(Reorientation.FlipHorizontally, 1)]
    [InlineData(Reorientation.FlipVertically, 1)]
    [InlineData(Reorientation.RotateRightPerceptually, 3)]
    [InlineData(Reorientation.RotateLeftPerceptually, 3)]
    public void TheSameChange_AgainAndAgain_ComesBackToTheOriginal(Reorientation change, int more)
    {
        var orientation = CellOrientation.Original.Then(change);
        Assert.NotEqual(CellOrientation.Original, orientation);

        for (var time = 0; time < more; time++)
            orientation = orientation.Then(change);

        Assert.Equal(CellOrientation.Original, orientation);
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public void AChange_OnTopOfAnyOrientation_MovesEachCellAsTheTwoInTurnDo(Reorientation change)
    {
        foreach (var first in AllOrientations())
        {
            var both = first.Then(change);
            var alone = CellOrientation.Original.Then(change);
            var (width, height) = first.SwapsSides ? (Height, Width) : (Width, Height);
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var point = new CellPoint(x, y);
                    var inTurn = alone.Place(first.Place(point, Width, Height), width, height);
                    Assert.Equal(inTurn, both.Place(point, Width, Height));
                }
            }
        }
    }

    [Theory]
    [InlineData(Reorientation.FlipHorizontally, 2, 0)]
    [InlineData(Reorientation.FlipVertically, 0, 1)]
    [InlineData(Reorientation.RotateRightPerceptually, 1, 0)]
    [InlineData(Reorientation.RotateLeftPerceptually, 0, 2)]
    public void TheTopLeftCell_GoesToTheCornerTheChangeTakesItTo(Reorientation change, int x, int y)
    {
        var place = CellOrientation.Original.Then(change).Place(default, Width, Height);

        Assert.Equal(new CellPoint(x, y), place);
    }

    [Theory]
    [InlineData(6, 3)]
    [InlineData(3, 6)]
    [InlineData(5, 3)]
    [InlineData(4, 4)]
    [InlineData(1, 8)]
    public void ATurnedBox_HasTheSameMiddle_AndEveryOddTurnTheSameBox(int width, int height)
    {
        var box = new CellRect(10, 20, width, height);

        var right = CellOrientation.Original.Then(Reorientation.RotateRightPerceptually).Place(box);
        var left = CellOrientation.Original.Then(Reorientation.RotateLeftPerceptually).Place(box);

        Assert.Equal(right, left);
        Assert.Equal((height, width), (right.Width, right.Height));
        Assert.InRange((2 * right.X) + right.Width - (2 * box.X) - box.Width, -1, 1);
        Assert.InRange((2 * right.Y) + right.Height - (2 * box.Y) - box.Height, -1, 1);
    }

    [Fact]
    public void AFlippedBox_StaysWhereItIs()
    {
        var box = new CellRect(-2, 1, 5, 2);

        Assert.Equal(box, CellOrientation.Original.Then(Reorientation.FlipHorizontally).Place(box));
        Assert.Equal(box, CellOrientation.Original.Then(Reorientation.FlipVertically).Place(box));
    }

    private static IEnumerable<CellOrientation> AllOrientations() =>
        from number in Enumerable.Range(0, 8)
        select new CellOrientation(number >= 4, number % 4);
}
