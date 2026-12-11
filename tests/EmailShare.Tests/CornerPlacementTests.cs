using EmailShare.Models;
using EmailShare.Services;

namespace EmailShare.Tests;

public class CornerPlacementTests
{
    private static readonly PixelRect Work = new(100, 50, 1920, 1080);

    [Theory]
    [InlineData(ScreenCorner.TopLeft, 116, 66)]
    [InlineData(ScreenCorner.TopRight, 100 + 1920 - 16 - 112, 66)]
    [InlineData(ScreenCorner.BottomLeft, 116, 50 + 1080 - 16 - 112)]
    [InlineData(ScreenCorner.BottomRight, 100 + 1920 - 16 - 112, 50 + 1080 - 16 - 112)]
    public void Places_each_corner_inside_the_work_area(ScreenCorner corner, int x, int y)
    {
        var placed = CornerPlacement.Place(Work, corner, buttonSize: 112, margin: 16);

        Assert.Equal(x, placed.X);
        Assert.Equal(y, placed.Y);
        Assert.Equal(112, placed.Width);
        Assert.Equal(112, placed.Height);
        Assert.InRange(placed.X, Work.X, Work.Right - placed.Width);
        Assert.InRange(placed.Y, Work.Y, Work.Bottom - placed.Height);
        Assert.True(placed.Right <= Work.Right);
        Assert.True(placed.Bottom <= Work.Bottom);
    }

    [Fact]
    public void Huge_margin_stays_inside_the_work_area()
    {
        var work = new PixelRect(10, 20, 800, 600);

        var placed = CornerPlacement.Place(work, ScreenCorner.TopLeft, buttonSize: 100, margin: 5000);

        Assert.InRange(placed.X, work.X, work.Right - placed.Width);
        Assert.InRange(placed.Y, work.Y, work.Bottom - placed.Height);
    }
}
