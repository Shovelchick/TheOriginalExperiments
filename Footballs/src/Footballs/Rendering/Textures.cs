using Footballs.Config;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Footballs.Rendering;

/// <summary>Every texture in the game, painted on the CPU at start-up.</summary>
internal static class Textures
{
    public const float GroundHalfLength = 70f;
    public const float GroundHalfWidth = 43f;

    public static Texture2D Create(GraphicsDevice device, int width, int height, Color[] pixels, bool mipmaps = true)
    {
        var texture = new Texture2D(device, width, height, mipmaps, SurfaceFormat.Color);
        texture.SetData(0, null, pixels, 0, pixels.Length);
        for (int level = 1; level < texture.LevelCount; level++)
        {
            int w = Math.Max(1, width >> 1), h = Math.Max(1, height >> 1);
            var small = new Color[w * h];
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    int x0 = Math.Min(x * 2, width - 1), x1 = Math.Min(x * 2 + 1, width - 1);
                    int y0 = Math.Min(y * 2, height - 1), y1 = Math.Min(y * 2 + 1, height - 1);
                    var a = pixels[y0 * width + x0].ToVector4() + pixels[y0 * width + x1].ToVector4()
                        + pixels[y1 * width + x0].ToVector4() + pixels[y1 * width + x1].ToVector4();
                    small[y * w + x] = new Color(a * 0.25f);
                }
            });
            (pixels, width, height) = (small, w, h);
            texture.SetData(level, null, pixels, 0, pixels.Length);
        }

        return texture;
    }

    private static float Hash(int x, int y)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }
    }

    private static float Noise(float x, float y)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        return MathHelper.Lerp(
            MathHelper.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx),
            MathHelper.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy);
    }

    /// <summary>Turf with mowing stripes and both sports' markings, seen from above.</summary>
    public static Texture2D Field(GraphicsDevice device)
    {
        const int width = 4096, height = 2516;
        float perYard = width / (GroundHalfLength * 2f);
        var pixels = new Color[width * height];

        Parallel.For(0, height, py =>
        {
            float z = py / perYard - GroundHalfWidth;
            for (int px = 0; px < width; px++)
            {
                float x = px / perYard - GroundHalfLength;
                bool inside = MathF.Abs(x) <= FieldLayout.HalfLength && MathF.Abs(z) <= FieldLayout.HalfWidth;
                bool endZone = inside && MathF.Abs(x) > FieldLayout.GoalLineX;
                int stripe = (int)MathF.Floor((x + 200f) / 5f);
                var turf = (stripe & 1) == 0 ? new Vector3(0.22f, 0.45f, 0.10f) : new Vector3(0.28f, 0.53f, 0.12f);
                if (!inside)
                {
                    turf = new Vector3(0.17f, 0.34f, 0.09f);
                }
                else if (endZone)
                {
                    turf *= x < 0 ? new Vector3(0.9f, 0.92f, 0.9f) : new Vector3(0.95f, 0.97f, 0.95f);
                }

                // Clumps, blades and grain.
                float shade = 1f
                    + (Noise(x * 0.35f, z * 0.35f) - 0.5f) * 0.16f
                    + (Noise(x * 3.2f, z * 3.2f) - 0.5f) * 0.13f
                    + (Noise(x * 19f, z * 9f) - 0.5f) * 0.22f
                    + (Hash(px, py) - 0.5f) * 0.10f;
                // Worn patches in front of each goal and down the middle.
                float wear = 0f;
                foreach (var (wx, wz, r) in new[] { (-55f, 0f, 6f), (55f, 0f, 6f), (0f, 0f, 9f) })
                {
                    wear = MathF.Max(wear, 1f - MathF.Sqrt((x - wx) * (x - wx) + (z - wz) * (z - wz)) / r);
                }

                wear = MathF.Max(0f, wear) * Noise(x * 1.3f, z * 1.3f);
                var colour = Vector3.Lerp(turf, new Vector3(0.42f, 0.40f, 0.18f), wear * 0.55f) * shade;
                pixels[py * width + px] = new Color(colour);
            }
        });

        var white = new Color(236, 240, 232);

        void Paint(int px, int py, float coverage, Color colour)
        {
            if ((uint)px >= width || (uint)py >= height)
            {
                return;
            }

            ref var target = ref pixels[py * width + px];
            target = Color.Lerp(target, colour, coverage * (0.86f + Hash(px, py) * 0.14f));
        }

        // Shapes are given in yards and painted where their distance to the shape is within the line width.
        void Shape(float minX, float minZ, float maxX, float maxZ, Func<float, float, float> distance, float lineWidth)
        {
            int x0 = (int)((minX + GroundHalfLength - 1f) * perYard), x1 = (int)((maxX + GroundHalfLength + 1f) * perYard);
            int y0 = (int)((minZ + GroundHalfWidth - 1f) * perYard), y1 = (int)((maxZ + GroundHalfWidth + 1f) * perYard);
            for (int py = y0; py <= y1; py++)
            {
                for (int px = x0; px <= x1; px++)
                {
                    float d = distance((px + 0.5f) / perYard - GroundHalfLength, (py + 0.5f) / perYard - GroundHalfWidth);
                    float coverage = Math.Clamp((lineWidth * 0.5f - d) * perYard + 0.5f, 0f, 1f);
                    if (coverage > 0f)
                    {
                        Paint(px, py, coverage, white);
                    }
                }
            }
        }

        void Line(float ax, float az, float bx, float bz, float lineWidth = 0.16f)
        {
            var a = new Vector2(ax, az);
            var ab = new Vector2(bx, bz) - a;
            Shape(MathF.Min(ax, bx), MathF.Min(az, bz), MathF.Max(ax, bx), MathF.Max(az, bz), (x, z) =>
            {
                var p = new Vector2(x, z);
                float t = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f);
                return Vector2.Distance(p, a + ab * t);
            }, lineWidth);
        }

        void Box(float ax, float az, float bx, float bz)
        {
            Line(ax, az, bx, az);
            Line(bx, az, bx, bz);
            Line(bx, bz, ax, bz);
            Line(ax, bz, ax, az);
        }

        void Arc(float cx, float cz, float radius, Func<float, float, bool> keep) =>
            Shape(cx - radius, cz - radius, cx + radius, cz + radius, (x, z) =>
                keep(x, z) ? MathF.Abs(MathF.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) - radius) : 100f, 0.16f);

        void Spot(float cx, float cz, float radius) =>
            Shape(cx - radius, cz - radius, cx + radius, cz + radius,
                (x, z) => MathF.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) - radius + 0.08f, 0.16f);

        const float L = FieldLayout.HalfLength, W = FieldLayout.HalfWidth, G = FieldLayout.GoalLineX;

        // American football: yard lines every five yards, hash marks every yard, numbers every ten.
        for (int yard = -50; yard <= 50; yard += 5)
        {
            Line(yard, -W, yard, W, MathF.Abs(yard) == G ? 0.3f : 0.12f);
        }

        for (int yard = -49; yard <= 49; yard++)
        {
            foreach (float z in new[] { -W + 0.7f, -FieldLayout.HashZ, FieldLayout.HashZ, W - 0.7f })
            {
                Line(yard, z - 0.35f, yard, z + 0.35f, 0.1f);
            }
        }

        for (int yard = -40; yard <= 40; yard += 10)
        {
            string text = (50 - Math.Abs(yard)).ToString();
            const float tall = 2.2f;
            float wide = StrokeFont.Width(text, tall);
            foreach (float z in new[] { -FieldLayout.NumbersZ, FieldLayout.NumbersZ })
            {
                int cx = (int)((yard + GroundHalfLength) * perYard), cy = (int)((z + GroundHalfWidth) * perYard);
                bool flip = z < 0;
                StrokeFont.Rasterize(text, -wide * perYard / 2f, -tall * perYard / 2f, tall * perYard, 0.34f * perYard,
                    (px, py, coverage) => Paint(cx + (flip ? -px : px), cy + (flip ? -py : py), coverage, white));
            }
        }

        // End zone lettering, reading from the goal line.
        foreach (var (text, side) in new[] { ("AMERICAN", -1f), ("SOCCER", 1f) })
        {
            const float tall = 4.2f;
            float wide = StrokeFont.Width(text, tall) * perYard;
            int cx = (int)((side * (G + 5f) + GroundHalfLength) * perYard), cy = (int)(GroundHalfWidth * perYard);
            var ink = new Color(225, 232, 215);
            StrokeFont.Rasterize(text, -wide / 2f, -tall * perYard / 2f, tall * perYard, 0.62f * perYard,
                (px, py, coverage) => Paint(cx + (int)side * py, cy - (int)side * px, coverage * 0.55f, ink));
        }

        // Soccer: boundary, halfway line, centre circle, boxes, spots, arcs and corners.
        Box(-L, -W, L, W);
        Line(0, -W, 0, W, 0.24f);
        Arc(0, 0, FieldLayout.CenterCircleRadius, (_, _) => true);
        Spot(0, 0, 0.45f);
        foreach (float s in new[] { -1f, 1f })
        {
            float end = s * L, box = end - s * FieldLayout.PenaltyDepth, spot = end - s * FieldLayout.PenaltySpotDistance;
            Box(end, -FieldLayout.PenaltyHalfWidth, box, FieldLayout.PenaltyHalfWidth);
            Box(end, -FieldLayout.GoalAreaHalfWidth, end - s * FieldLayout.GoalAreaDepth, FieldLayout.GoalAreaHalfWidth);
            Spot(spot, 0, 0.3f);
            Arc(spot, 0, FieldLayout.CenterCircleRadius, (x, _) => (x - box) * s < 0);
            foreach (float t in new[] { -1f, 1f })
            {
                Arc(end, t * W, FieldLayout.CornerRadius, (x, z) => MathF.Abs(x) <= L && MathF.Abs(z) <= W);
            }
        }

        return Create(device, width, height, pixels);
    }

    public static Texture2D Crowd(GraphicsDevice device)
    {
        const int width = 1024, height = 256;
        var pixels = new Color[width * height];
        var random = new Random(7);
        Array.Fill(pixels, new Color(46, 50, 60));
        Color[] shirts =
        [
            new(200, 40, 40), new(30, 70, 160), new(235, 235, 235), new(240, 190, 30), new(20, 20, 24),
            new(40, 130, 70), new(150, 150, 160),
        ];
        Color[] skins = [new(234, 192, 160), new(198, 134, 96), new(141, 85, 56), new(250, 212, 180)];

        void Disc(int cx, int cy, int r, Color colour)
        {
            for (int y = -r; y <= r; y++)
            {
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y <= r * r)
                    {
                        pixels[((cy + y + height) % height) * width + (cx + x + width) % width] = colour;
                    }
                }
            }
        }

        for (int row = 0; row < 16; row++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[(row * 16 + 15) * width + x] = new Color(120, 122, 128);
            }

            for (int seat = 0; seat < width; seat += 10)
            {
                if (random.NextSingle() < 0.08f)
                {
                    continue;
                }

                int x = seat + random.Next(-2, 3), y = row * 16 + random.Next(-1, 2);
                Disc(x, y + 11, 4, shirts[random.Next(shirts.Length)] * 0.85f);
                Disc(x, y + 5, 3, skins[random.Next(skins.Length)] * 0.9f);
            }
        }

        return Create(device, width, height, pixels);
    }

    /// <summary>A truncated icosahedron look: black pentagons, white hexagons and dark seams.</summary>
    public static Texture2D SoccerBall(GraphicsDevice device)
    {
        const int width = 512, height = 256;
        float phi = (1f + MathF.Sqrt(5f)) / 2f;
        var pentagons = new List<Vector3>();
        foreach (float a in new[] { -1f, 1f })
        {
            foreach (float b in new[] { -phi, phi })
            {
                pentagons.Add(Vector3.Normalize(new(0, a, b)));
                pentagons.Add(Vector3.Normalize(new(a, b, 0)));
                pentagons.Add(Vector3.Normalize(new(b, 0, a)));
            }
        }

        var hexagons = new List<Vector3>();
        for (int i = 0; i < 12; i++)
        {
            for (int j = i + 1; j < 12; j++)
            {
                for (int k = j + 1; k < 12; k++)
                {
                    var (a, b, c) = (pentagons[i], pentagons[j], pentagons[k]);
                    if (Vector3.Dot(a, b) > 0.4f && Vector3.Dot(b, c) > 0.4f && Vector3.Dot(a, c) > 0.4f)
                    {
                        hexagons.Add(Vector3.Normalize(a + b + c));
                    }
                }
            }
        }

        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            float lat = MathF.PI * (y + 0.5f) / height;
            for (int x = 0; x < width; x++)
            {
                float lon = MathF.Tau * (x + 0.5f) / width;
                var n = new Vector3(MathF.Sin(lat) * MathF.Cos(lon), MathF.Cos(lat), MathF.Sin(lat) * MathF.Sin(lon));
                float best = -9f, next = -9f;
                bool dark = false;
                void Consider(Vector3 centre, float bias, bool pentagon)
                {
                    float score = MathF.Acos(Math.Clamp(Vector3.Dot(n, centre), -1f, 1f)) * -1f + bias;
                    if (score > best)
                    {
                        (next, best, dark) = (best, score, pentagon);
                    }
                    else if (score > next)
                    {
                        next = score;
                    }
                }

                foreach (var p in pentagons)
                {
                    Consider(p, -0.035f, true);
                }

                foreach (var h in hexagons)
                {
                    Consider(h, 0f, false);
                }

                pixels[y * width + x] = best - next < 0.018f ? new Color(70, 70, 75)
                    : dark ? new Color(24, 24, 28) : new Color(248, 248, 246);
            }
        }

        return Create(device, width, height, pixels);
    }

    /// <summary>A shirt number on a transparent background.</summary>
    public static Texture2D Number(GraphicsDevice device, int number, Color ink)
    {
        const int size = 64;
        var pixels = new Color[size * size];
        string text = number.ToString();
        float wide = StrokeFont.Width(text, 40f);
        StrokeFont.Rasterize(text, (size - wide) / 2f, 12f, 40f, 8f, (x, y, coverage) =>
        {
            if ((uint)x < size && (uint)y < size)
            {
                pixels[y * size + x] = ink * MathF.Max(coverage, pixels[y * size + x].A / 255f);
            }
        });
        return Create(device, size, size, pixels);
    }
}
