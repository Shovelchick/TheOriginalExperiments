using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Tests;

public sealed class DisplayTests
{
    [Theory]
    [InlineData(1440, 810, true, 0, 0, 1440, 810)]
    [InlineData(1920, 1080, true, 0, 0, 1920, 1080)]
    [InlineData(1205, 731, true, 2, 28, 1200, 675)]
    [InlineData(1205, 731, false, 122, 95, 960, 540)]
    [InlineData(320, 200, false, 0, 10, 320, 180)]
    [InlineData(480, 200, true, 64, 1, 352, 198)]
    [InlineData(1, 1, true, 0, 0, 1, 1)]
    [InlineData(0, 0, true, 0, 0, 0, 0)]
    public void PresentationFitsTheBackbuffer(int width, int height, bool fancy,
        int x, int y, int viewWidth, int viewHeight)
    {
        Assert.Equal(new Rectangle(x, y, viewWidth, viewHeight),
            GlitterGame.PresentationBounds(width, height, fancy));
    }
}

