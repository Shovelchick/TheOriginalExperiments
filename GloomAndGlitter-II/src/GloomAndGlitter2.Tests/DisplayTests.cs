using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Tests;

public sealed class DisplayTests
{
    [Theory]
    [InlineData(1440, 810, 0, 0, 1440, 810)]
    [InlineData(1920, 1080, 0, 0, 1920, 1080)]
    [InlineData(1205, 731, 2, 28, 1200, 675)]
    [InlineData(480, 200, 64, 1, 352, 198)]
    [InlineData(1, 1, 0, 0, 1, 1)]
    [InlineData(0, 0, 0, 0, 0, 0)]
    public void PresentationFitsTheBackbuffer(int width, int height, int x, int y, int viewWidth, int viewHeight) =>
        Assert.Equal(new Rectangle(x, y, viewWidth, viewHeight), GlitterGame.PresentationBounds(width, height));
}
