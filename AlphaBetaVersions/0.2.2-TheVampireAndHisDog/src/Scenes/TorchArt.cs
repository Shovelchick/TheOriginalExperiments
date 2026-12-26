// 261207_code
// 261207_documentation

using Microsoft.Xna.Framework;

namespace TheVampireAndHisDog.Scenes;

/// <summary>
/// Paints the picture of a wall torch, pixel by pixel from numbers alone, so it needs no graphics device. The torch is
/// upright in an iron plate bolted to the wall: a tapering wooden handle with grain, two iron bands, a head of
/// pitch-soaked cloth with a glowing rim, a flame that is white-yellow at its heart and red at its edges, and a soft
/// orange glow around it. Everything outside the torch and its glow is clear.
/// </summary>
internal static class TorchArt
{
    /// <summary>Paints the torch.</summary>
    /// <param name="width">The picture's width in pixels.</param>
    /// <param name="height">The picture's height in pixels; the torch is tallest at twice its width.</param>
    /// <param name="rise">How tall the flame stands, from 0 (low, wide and dim) to 1 (tall, thin and bright); 0.5 is the usual.</param>
    /// <param name="sway">Which way the flame's tip leans, from 0 (left) to 1 (right); 0.5 is upright.</param>
    /// <returns>The pixels, row by row from the top left, with straight (not premultiplied) alpha.</returns>
    public static Color[] Paint(int width, int height, float rise = 0.5f, float sway = 0.5f)
    {
        var pixels = new Color[width * height];
        float edge = 1f / width;
        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                var p = new Vector2((column + 0.5f) / width, (row + 0.5f) / height);
                Vector4 pixel = Vector4.Zero;
                Glow(ref pixel, p, rise);
                Plate(ref pixel, p, edge);
                Handle(ref pixel, p, edge);
                Bands(ref pixel, p, edge);
                Head(ref pixel, p, edge);
                Flame(ref pixel, p, edge, rise, sway);
                pixels[row * width + column] = new Color(pixel.X, pixel.Y, pixel.Z, pixel.W);
            }
        }

        return pixels;
    }

    /// <summary>
    /// Paints the glow a torch throws on the wall round it: warm orange, brightest at a point a quarter of the way down
    /// the picture (where a torch's flame is on a wall) and fading to nothing half the picture's width away. It is
    /// drawn by adding it to the wall.
    /// </summary>
    /// <param name="size">The picture's width and height in pixels.</param>
    /// <returns>The pixels, row by row from the top left, with straight alpha.</returns>
    public static Color[] PaintGlow(int size)
    {
        var pixels = new Color[size * size];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                float distance = (new Vector2((column + 0.5f) / size, (row + 0.5f) / size) - new Vector2(0.5f, 0.25f)).Length() / 0.5f;
                float strength = distance >= 1 ? 0 : MathF.Pow(1 - distance, 2) * 0.55f;
                pixels[row * size + column] = new Color(1f, 0.6f, 0.2f, strength);
            }
        }

        return pixels;
    }

    // Lays a colour with some cover over what is there, keeping the result straight-alpha.
    private static void Over(ref Vector4 below, Vector3 color, float cover)
    {
        cover = Math.Clamp(cover, 0, 1);
        if (cover <= 0)
            return;

        float alpha = cover + below.W * (1 - cover);
        Vector3 mixed = (color * cover + new Vector3(below.X, below.Y, below.Z) * below.W * (1 - cover)) / alpha;
        below = new Vector4(mixed, alpha);
    }

    // The cover of a shape from its signed distance (negative inside), with an edge about a pixel wide.
    private static float Cover(float distance, float edge) => Math.Clamp(0.5f - distance / edge, 0, 1);

    private static float Box(Vector2 p, Vector2 centre, Vector2 half, float round)
    {
        Vector2 q = new(MathF.Abs(p.X - centre.X) - half.X + round, MathF.Abs(p.Y - centre.Y) - half.Y + round);
        return Vector2.Max(q, Vector2.Zero).Length() + MathF.Min(MathF.Max(q.X, q.Y), 0) - round;
    }

    private static float Ellipse(Vector2 p, Vector2 centre, Vector2 radius) =>
        (((p - centre) / radius).Length() - 1) * MathF.Min(radius.X, radius.Y);

    // A steady scatter of numbers from 0 to 1 for a pair of whole numbers, for grain and pitting.
    private static float Hash(int a, int b)
    {
        uint h = (uint)(a * 374761393 + b * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
    }

    // The soft light the flame throws on the wall around it.
    private static void Glow(ref Vector4 pixel, Vector2 p, float rise)
    {
        float distance = (p - new Vector2(0.5f, 0.2f)).Length() / 0.5f;
        if (distance < 1)
            Over(ref pixel, new Vector3(1f, 0.62f, 0.2f), (0.26f + 0.16f * rise) * MathF.Pow(1 - distance, 2));
    }

    // The iron plate on the wall at the foot, with two rivets.
    private static void Plate(ref Vector4 pixel, Vector2 p, float edge)
    {
        float plate = Box(p, new Vector2(0.5f, 0.93f), new Vector2(0.21f, 0.05f), 0.025f);
        float shade = 0.75f + 0.25f * (1 - Math.Clamp((p.Y - 0.88f) / 0.1f, 0, 1));
        Over(ref pixel, new Vector3(0.2f, 0.2f, 0.23f) * shade + new Vector3(0.05f) * (1 - Math.Clamp(plate / -0.03f, 0, 1)), Cover(plate, edge));
        foreach (float x in new[] { 0.35f, 0.65f })
        {
            float rivet = (p - new Vector2(x, 0.93f)).Length() - 0.02f;
            Over(ref pixel, new Vector3(0.52f, 0.52f, 0.56f), Cover(rivet, edge));
        }
    }

    // The wooden handle, a little wider at its foot, shaded across and grained along it.
    private static void Handle(ref Vector4 pixel, Vector2 p, float edge)
    {
        const float top = 0.40f, bottom = 0.92f;
        if (p.Y < top - 0.02f || p.Y > bottom)
            return;

        float half = 0.048f + 0.018f * (p.Y - top) / (bottom - top);
        float across = (p.X - 0.5f) / half;
        float cover = Cover(MathF.Abs(p.X - 0.5f) - half, edge);
        float shade = Math.Clamp(0.5f + 0.5f * (1 - across) * 0.5f + 0.1f, 0.25f, 1);
        float grain = 0.88f + 0.12f * MathF.Sin(p.Y * 95 + p.X * 11) + 0.1f * (Hash((int)(p.X * 400), (int)(p.Y * 40)) - 0.5f);
        var wood = new Vector3(0.47f, 0.3f, 0.16f) * shade * grain;
        // The cloth's embers warm the wood just under the head.
        wood = Vector3.Lerp(wood, new Vector3(0.95f, 0.45f, 0.12f), 0.3f * MathF.Exp(-(p.Y - top) * 14));
        Over(ref pixel, wood, cover);
    }

    // Two iron bands round the handle.
    private static void Bands(ref Vector4 pixel, Vector2 p, float edge)
    {
        foreach (float y in new[] { 0.60f, 0.77f })
        {
            float half = 0.048f + 0.018f * (y - 0.40f) / 0.52f + 0.022f;
            float band = Box(p, new Vector2(0.5f, y), new Vector2(half, 0.02f), 0.008f);
            float across = (p.X - 0.5f) / half;
            Vector3 iron = new Vector3(0.2f, 0.2f, 0.23f) + new Vector3(0.3f) * MathF.Exp(-MathF.Pow(across + 0.45f, 2) * 14);
            Over(ref pixel, iron, Cover(band, edge));
        }
    }

    // The head: cloth soaked in pitch, bound in bands, glowing at the rim where the flame feeds on it.
    private static void Head(ref Vector4 pixel, Vector2 p, float edge)
    {
        float cup = Box(p, new Vector2(0.5f, 0.435f), new Vector2(0.095f, 0.022f), 0.01f);
        Over(ref pixel, new Vector3(0.2f, 0.2f, 0.23f) + new Vector3(0.12f) * (1 - Math.Clamp((p.X - 0.4f) / 0.2f, 0, 1)), Cover(cup, edge));

        float head = Ellipse(p, new Vector2(0.5f, 0.375f), new Vector2(0.115f, 0.085f));
        float cover = Cover(head, edge);
        if (cover <= 0)
            return;

        float across = (p.X - 0.5f) / 0.115f;
        float round = MathF.Sqrt(MathF.Max(0, 1 - across * across));
        float wrap = 0.85f + 0.15f * MathF.Sin((p.Y + across * 0.05f) * 120);
        float pitting = 0.85f + 0.3f * Hash((int)(p.X * 120), (int)(p.Y * 120));
        Vector3 cloth = new Vector3(0.2f, 0.13f, 0.09f) * (0.55f + 0.45f * round) * wrap * pitting;
        float rim = 1 - Math.Clamp((p.Y - 0.29f) / 0.07f, 0, 1);
        cloth = Vector3.Lerp(cloth, new Vector3(1f, 0.5f, 0.12f), 0.85f * rim * rim);
        Over(ref pixel, cloth, cover);
    }

    // The flame: a teardrop that leans at the tip, hot at the heart and red at its edges.
    private static void Flame(ref Vector4 pixel, Vector2 p, float edge, float rise, float sway)
    {
        const float baseY = 0.34f;
        float tipY = 0.05f - (rise - 0.5f) * 0.10f;
        float t = (baseY - p.Y) / (baseY - tipY);
        if (t < -0.05f || t > 1.02f)
            return;

        float tt = Math.Clamp(t, 0, 1);
        float centre = 0.5f + (sway - 0.5f) * 0.14f * tt * tt + 0.012f * MathF.Sin(tt * 9 + sway * 6);
        float half = (0.168f - 0.036f * rise) * MathF.Pow(1 - tt, 0.7f) * (0.55f + 0.45f * MathF.Min(1, tt * 7));
        float across = MathF.Abs(p.X - centre);
        float distance = (across - half) * 0.8f;
        if (t < 0)
            distance = MathF.Max(distance, -t * (baseY - tipY));
        float cover = Cover(distance, edge);
        if (cover <= 0)
            return;

        float heat = Math.Clamp((1 - across / MathF.Max(half, 0.001f)) * (1 - 0.55f * tt) * (1.05f + 0.2f * rise), 0, 1);
        Vector3 colour = Ramp(heat);
        // Nearly clear at the very edge, so the flame is soft.
        Over(ref pixel, colour, cover * (0.55f + 0.45f * MathF.Min(1, heat * 3)));
    }

    // From the red-orange edge, through orange and yellow, to the white-yellow heart.
    private static Vector3 Ramp(float heat)
    {
        Vector3 red = new(0.82f, 0.18f, 0.04f), orange = new(1f, 0.47f, 0.07f), yellow = new(1f, 0.78f, 0.2f), white = new(1f, 0.96f, 0.72f);
        return heat switch
        {
            < 0.25f => Vector3.Lerp(red, orange, heat / 0.25f),
            < 0.55f => Vector3.Lerp(orange, yellow, (heat - 0.25f) / 0.3f),
            _ => Vector3.Lerp(yellow, white, (heat - 0.55f) / 0.45f),
        };
    }
}
