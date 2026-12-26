// 261207_code
// 261207_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Scenes;
using Xunit;

namespace TheVampireAndHisDog.Tests;

/// <summary>Tests the painted wall torch.</summary>
public class TorchArtTests
{
    private const int Width = 64, Height = 128;

    private static Color At(Color[] pixels, float x, float y) => pixels[(int)(y * Height) * Width + (int)(x * Width)];

    /// <summary>The corners are clear, so the wall shows round the torch, and the same call paints the same torch.</summary>
    [Fact]
    public void CornersAreClearAndThePictureIsSteady()
    {
        Color[] pixels = TorchArt.Paint(Width, Height);

        Assert.Equal(Width * Height, pixels.Length);
        Assert.Equal(0, At(pixels, 0.01f, 0.01f).A);
        Assert.Equal(0, At(pixels, 0.99f, 0.01f).A);
        Assert.Equal(0, At(pixels, 0.01f, 0.6f).A);
        Assert.Equal(pixels, TorchArt.Paint(Width, Height));
    }

    /// <summary>The flame is hot, opaque and bright at its heart; the handle is brown wood; the plate at the foot is dark iron.</summary>
    [Fact]
    public void FlameHandleAndPlateHaveTheirColours()
    {
        Color[] pixels = TorchArt.Paint(Width, Height);

        Color heart = At(pixels, 0.5f, 0.24f);
        Assert.Equal(255, heart.A);
        Assert.True(heart.R > 230 && heart.G > 170 && heart.B > 40);

        Color wood = At(pixels, 0.5f, 0.68f);
        Assert.Equal(255, wood.A);
        Assert.True(wood.R > wood.G && wood.G > wood.B && wood.R < 200);

        Color iron = At(pixels, 0.5f, 0.93f);
        Assert.Equal(255, iron.A);
        Assert.True(iron.R < 110 && iron.B < 130);
    }

    // The top row, from 0 to 1 down the picture, that has a bright flame pixel (red high, green well above blue).
    private static float FlameTop(Color[] pixels)
    {
        for (int row = 0; row < Height / 2; row++)
        {
            for (int column = 0; column < Width; column++)
            {
                Color c = pixels[row * Width + column];
                if (c.A > 200 && c.R > 200 && c.G > 90)
                    return row / (float)Height;
            }
        }

        return 1;
    }

    /// <summary>A tall flame reaches higher than a low one, and a leaning flame has its tip to the side it leans.</summary>
    [Fact]
    public void TheFlameRisesAndSways()
    {
        Assert.True(FlameTop(TorchArt.Paint(Width, Height, 1, 0.5f)) < FlameTop(TorchArt.Paint(Width, Height, 0, 0.5f)));

        float Lean(float sway)
        {
            Color[] pixels = TorchArt.Paint(Width, Height, 0.5f, sway);
            float sum = 0;
            int count = 0;
            for (int row = (int)(0.08f * Height); row < (int)(0.16f * Height); row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    Color c = pixels[row * Width + column];
                    if (c.A > 200 && c.R > 200 && c.G > 90)
                    {
                        sum += column;
                        count++;
                    }
                }
            }

            return count == 0 ? Width / 2f : sum / count;
        }

        Assert.True(Lean(1) > Lean(0.5f) + 1);
        Assert.True(Lean(0) < Lean(0.5f) - 1);
    }

    /// <summary>The glow is brightest where the flame is, nothing at the picture's corners, and warm.</summary>
    [Fact]
    public void TheWallGlowFadesAwayFromTheFlame()
    {
        Color[] glow = TorchArt.PaintGlow(64);

        Color centre = glow[16 * 64 + 32], nearer = glow[16 * 64 + 40], corner = glow[0];
        Assert.True(centre.A > nearer.A && nearer.A > 0);
        Assert.Equal(0, corner.A);
        Assert.True(centre.R > centre.B);
    }

    /// <summary>A soft glow of orange lies round the flame, faint and not opaque.</summary>
    [Fact]
    public void AGlowSurroundsTheFlame()
    {
        Color glow = At(TorchArt.Paint(Width, Height), 0.5f + 0.2f, 0.2f);

        Assert.InRange(glow.A, 1, 120);
        Assert.True(glow.R > glow.B);
    }
}
