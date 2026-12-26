// 261207_code
// 261207_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Rules;
using TheVampireAndHisDog.Scenes;
using Xunit;

namespace TheVampireAndHisDog.Tests;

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
