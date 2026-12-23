using GloomAndGlitter2.Art;
using GloomAndGlitter2.Items;

namespace GloomAndGlitter2.Tests;

public class ArtTests
{
    [Fact]
    public void EveryItemHasAnIcon() =>
        Assert.All(ItemDatabase.All, item => Assert.True(ItemIcons.Build(item).OpaqueCount() > 10, item.Id));

    [Fact]
    public void FontGlyphsAreWellFormed()
    {
        var font = Core.PixelFont.MetricsOnly();
        Assert.True(font.Measure("Slay, queen!").X > 30);
        Assert.True(font.Wrap("one two three four five six seven", 80).Count > 1);
    }

    [Fact]
    public void RoomNamesFitOnTwoLinesOfTheMap()
    {
        var font = Core.PixelFont.MetricsOnly();
        Assert.All(World.WorldData.Levels, l => Assert.True(font.Wrap(l.Name, 56).Count <= 2, l.Name));
    }
}
