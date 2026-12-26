// 261207_code
// 261207_documentation

using Dungine.Rules;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the board of a message in the dungeon, which takes its size from its words, and the worn wood it is painted on.</summary>
public class DungeonSignTests
{
    /// <summary>A short message is one line; a long one wraps at spaces, never past the line length, and a word that is too long is broken.</summary>
    [Fact]
    public void MessagesWrapIntoShortLines()
    {
        Assert.Equal(["Hi there!"], DungeonSign.Wrap("Hi there!"));
        Assert.Equal([""], DungeonSign.Wrap(""));
        Assert.Equal([""], DungeonSign.Wrap("   "));
        Assert.Equal(["Beware the dog", "behind the", "door"], DungeonSign.Wrap("Beware the dog behind the door"));
        Assert.Equal(["Supercalifragi", "listicexpialid", "ocious"], DungeonSign.Wrap("Supercalifragilisticexpialidocious"));
        string[] long_ = DungeonSign.Wrap("one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen");
        Assert.Equal(DungeonSign.MaxLines, long_.Length);
        Assert.EndsWith("...", long_[^1]);
        Assert.All(long_, line => Assert.True(line.Length <= DungeonSign.MaxLineLength));
    }

    /// <summary>A board grows with its words, within the cell, and its picture is big enough to read.</summary>
    [Fact]
    public void BoardsGrowWithTheirWordsWithinTheCell()
    {
        DungeonSign small = DungeonSign.Of("Hi");
        DungeonSign wide = DungeonSign.Of("Beware the dog");
        DungeonSign tall = DungeonSign.Of("one two three four five six seven eight nine");

        Assert.True(wide.HalfWidth > small.HalfWidth);
        Assert.True(tall.Height > small.Height);
        foreach (DungeonSign sign in new[] { small, wide, tall, DungeonSign.Of(""), DungeonSign.Of(new string('x', 500)) })
        {
            Assert.InRange(sign.HalfWidth, 0.2f, 0.46f);
            Assert.InRange(sign.Height, 0.2f, 0.5f);
            Assert.True(sign.Top >= -0.5f && sign.Bottom <= 0.5f);
            (int width, int height) = sign.PixelSize;
            Assert.True(width >= 48 && height >= 48 && width <= 2 * 0.46f * DungeonSign.PixelsPerCell + 1);
        }
    }

    /// <summary>A sign sharing its wall with a torch leaves the torch's end of the wall clear and stays on the wall.</summary>
    [Theory]
    [InlineData("Hi")]
    [InlineData("Beware the dog")]
    [InlineData("one two three four five six seven eight nine")]
    public void SignMakesRoomForATorchOnItsWall(string message)
    {
        DungeonSign sign = DungeonSign.Of(message);
        (float centre, float scale) = DungeonViewGeometry.SignPlace(sign, besideTorch: true);

        // The torch takes the last 0.28 of the wall as it is read.
        Assert.True(centre + scale * sign.HalfWidth < 0.22f);
        Assert.True(centre - scale * sign.HalfWidth > -0.5f);
        Assert.InRange(scale, 0.7f, 1f);
        Assert.Equal((0f, 1f), DungeonViewGeometry.SignPlace(sign, besideTorch: false));
    }

    /// <summary>A gap between planks never runs through the lines of words on a board.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void PlankGapsKeepClearOfTheWords(int lines)
    {
        const int height = 122, lineHeight = 19;
        Rectangle[] words = [.. Enumerable.Range(0, lines).Select(i => new Rectangle(10, 14 + i * lineHeight, 150, 15))];
        int[] tops = WornWood.PlankTops(height, words);

        Assert.Equal(0, tops[0]);
        Assert.All(tops.Skip(1), top => Assert.All(words, line => Assert.True(top + WornWood.SeamRows <= line.Top || top >= line.Bottom)));
        Assert.Equal(2, WornWood.PlankTops(height, null).Length);
    }

    /// <summary>A doorway is clear round its arch and painted in wood, iron and stone inside it, premultiplied.</summary>
    [Fact]
    public void DoorwayHasClearSurroundsAndIronOnWood()
    {
        const int size = 128;
        Color[] door = DoorArt.Paint(size, new Color(122, 75, 42), new Color(74, 72, 78), new Color(142, 137, 124));
        Color At(float x, float y) => door[(int)(y * size) * size + (int)(x * size)];

        Assert.Equal(0, At(0.05f, 0.5f).A);
        Assert.Equal(0, At(0.2f, 0.1f).A);
        Assert.Equal(255, At(0.5f, 0.2f).A);
        // Planks are browner than the grey stone of the jamb and the iron of a hinge.
        Color wood = At(0.5f, 0.65f), jamb = At(0.155f, 0.65f), hinge = At(0.4f, 0.42f);
        Assert.True(wood.R > wood.B * 1.3f, $"wood {wood}");
        Assert.True(jamb.A == 255 && jamb.R < jamb.B * 1.3f, $"stone {jamb}");
        Assert.True(hinge.B >= hinge.R * 0.9f, $"iron {hinge}");
        Assert.All(door, pixel => Assert.True(pixel.A is 0 or 255));
    }

    /// <summary>The wood is painted the same for the same seed, differently for another, in a size asked for, opaque and neither flat nor black.</summary>
    [Fact]
    public void WornWoodIsDeterministicOpaqueAndVaried()
    {
        var wood = new Color(169, 116, 60);
        var dark = new Color(74, 46, 18);
        Color[] first = WornWood.Paint(180, 90, 7, wood, dark);

        Assert.Equal(180 * 90, first.Length);
        Assert.Equal(first, WornWood.Paint(180, 90, 7, wood, dark));
        Assert.NotEqual(first, WornWood.Paint(180, 90, 8, wood, dark));
        Assert.All(first, pixel => Assert.Equal(255, pixel.A));
        float[] light = [.. first.Select(pixel => (pixel.R + pixel.G + pixel.B) / 765f)];
        float mean = light.Average();
        double spread = Math.Sqrt(light.Average(value => (value - mean) * (value - mean)));
        Assert.InRange(mean, 0.15f, 0.8f);
        Assert.True(spread > 0.04, $"the wood is too flat ({spread})");

        // The rim is darker than the middle, as worn edges are.
        float rim = Enumerable.Range(0, 180).Average(x => (first[x].R + first[x].G + first[x].B) / 765f);
        float middle = Enumerable.Range(60, 60).Average(x => (first[30 * 180 + x].R + first[30 * 180 + x].G + first[30 * 180 + x].B) / 765f);
        Assert.True(rim < middle);
    }

    /// <summary>Boards of every size the signs use can be painted.</summary>
    [Theory]
    [InlineData(103, 51)]
    [InlineData(235, 128)]
    [InlineData(8, 8)]
    public void WornWoodPaintsEverySize(int width, int height) =>
        Assert.Equal(width * height, WornWood.Paint(width, height, 1, Color.Brown, Color.Black).Length);
}
