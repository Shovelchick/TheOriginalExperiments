// 261207_code
// 261207_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>
/// Paints the picture of a doorway, pixel by pixel from numbers alone, so it needs no graphics device: an arch of dressed
/// stone round a door of upright planks of old wood (<see cref="WornWood"/>) with two iron strap hinges, rivets and an iron
/// ring to pull it by. Everything outside the arch is clear, so the wall it stands in shows round it.
/// </summary>
internal static class DoorArt
{
    private const int Planks = 5;

    // The doorway as parts of the picture: half the opening's width, where the arch springs from the jambs, how far it
    // rises above that, and how wide the stone round it is.
    private const float HalfWidth = 0.31f, Spring = 0.34f, Rise = 0.2f, Frame = 0.07f;

    /// <summary>Paints the doorway.</summary>
    /// <param name="size">The picture's width and height in pixels; it covers a whole side of a cell.</param>
    /// <param name="wood">The colour of the planks.</param>
    /// <param name="iron">The colour of the hinges, rivets and ring.</param>
    /// <param name="stone">The colour of the stone round the doorway.</param>
    /// <returns>The pixels, row by row from the top left, premultiplied; clear outside the doorway.</returns>
    public static Color[] Paint(int size, Color wood, Color iron, Color stone)
    {
        // Each plank is a board of its own, painted lying down and stood on end.
        int left = (int)((0.5f - HalfWidth) * size), plankWidth = (int)MathF.Ceiling(2 * HalfWidth * size / Planks);
        var dark = new Color(wood.ToVector3() * 0.3f);
        Color[][] planks = [.. Enumerable.Range(0, Planks).Select(i => WornWood.Paint(size, plankWidth, 91 + i, wood, dark))];

        var pixels = new Color[size * size];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                var p = new Vector2((column + 0.5f) / size, (row + 0.5f) / size);
                if (Inside(p, 0))
                {
                    int across = Math.Clamp(column - left, 0, Planks * plankWidth - 1);
                    Vector3 colour = planks[across / plankWidth][across % plankWidth * size + row].ToVector3();
                    // The door sits back in its frame, in its shadow, more so under the arch.
                    if (!Inside(p, -0.02f))
                        colour *= 0.45f;
                    else if (!Inside(p, -0.05f))
                        colour *= p.Y < Spring ? 0.65f : 0.8f;
                    pixels[row * size + column] = new Color(Vector3.Clamp(Ironwork(p, colour, iron.ToVector3()), Vector3.Zero, Vector3.One));
                }
                else if (Inside(p, Frame))
                {
                    pixels[row * size + column] = new Color(Vector3.Clamp(Stone(p, column, row, stone.ToVector3()), Vector3.Zero, Vector3.One));
                }
            }
        }

        return pixels;
    }

    // Whether a point is in the opening, grown (or, below zero, shrunk) by a margin.
    private static bool Inside(Vector2 p, float margin)
    {
        float half = HalfWidth + margin;
        if (MathF.Abs(p.X - 0.5f) > half)
            return false;
        if (p.Y >= Spring)
            return true;

        float x = (p.X - 0.5f) / half, y = (p.Y - Spring) / (Rise + margin);
        return x * x + y * y <= 1;
    }

    // Dressed stone: blocks up the jambs and wedges round the arch, with dark joints and a lit inner edge.
    private static Vector3 Stone(Vector2 p, int column, int row, Vector3 stone)
    {
        float along = p.Y >= Spring
            ? (p.Y - Spring) / 0.165f
            : MathF.Atan2(Spring - p.Y, p.X - 0.5f) / (MathF.PI / 7);
        int block = (int)MathF.Floor(along) + (p.Y >= Spring ? 20 : p.X < 0.5f ? 40 : 60);
        float tone = 0.82f + 0.3f * WornWood.Hash(block, p.X < 0.5f ? 1 : 2, 5);
        Vector3 colour = stone * tone * (0.75f + 0.5f * WornWood.Fractal(column * 0.06f, row * 0.06f, 17));
        float fraction = along - MathF.Floor(along);
        if (fraction < 0.07f)
            colour *= 0.4f;
        if (!Inside(p, Frame - 0.008f))
            colour *= 0.5f;
        else if (Inside(p, 0.01f))
            colour *= 1.2f;
        return colour;
    }

    // The two strap hinges from the left jamb, each narrowing to a point, their rivets, and the ring on its plate.
    private static Vector3 Ironwork(Vector2 p, Vector3 wood, Vector3 iron)
    {
        const float hinge = 0.5f - HalfWidth, tip = 0.66f, half = 0.026f;
        foreach (float at in (ReadOnlySpan<float>)[0.42f, 0.8f])
        {
            float width = p.X < tip - 0.08f ? half : half * Math.Max(0, (tip - p.X) / 0.08f);
            float away = p.Y - at;
            if (p.X < tip && MathF.Abs(away) < width)
            {
                float rivet = new Vector2((p.X - hinge) % 0.085f - 0.045f, away).Length();
                if (p.X < tip - 0.07f && rivet < 0.012f)
                    return iron * (rivet < 0.005f ? 2.1f : 1.5f);
                return iron * (away < -width * 0.5f ? 1.3f : away > width * 0.5f ? 0.65f : 1);
            }

            // The strap's shadow on the wood.
            if (p.X < tip - 0.05f && away > 0 && away < half + 0.014f)
                wood *= 0.55f;
        }

        var plate = new Vector2(0.7f, 0.6f);
        if (MathF.Abs(p.X - plate.X) < 0.027f && MathF.Abs(p.Y - plate.Y) < 0.034f)
            return Vector2.Distance(p, plate) < 0.012f ? iron * 1.8f : iron * 0.8f;

        float ring = Vector2.Distance(p, plate + new Vector2(0, 0.055f));
        if (MathF.Abs(ring - 0.044f) < 0.01f)
            return iron * (p.Y < plate.Y + 0.045f ? 1.45f : 1.05f);
        return MathF.Abs(Vector2.Distance(p, plate + new Vector2(0.008f, 0.07f)) - 0.044f) < 0.011f ? wood * 0.55f : wood;
    }
}
