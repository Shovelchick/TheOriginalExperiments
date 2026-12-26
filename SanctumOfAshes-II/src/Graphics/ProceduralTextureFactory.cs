using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshesII.Graphics;

/// <summary>
/// Generates high-contrast procedural gothic textures at startup (dungeon flagstones,
/// carved stonework, sanctuary rune circle, brushed dark steel, radial shadows/glows).
/// </summary>
public static class ProceduralTextureFactory
{
    public static Texture2D CreateWhitePixel(GraphicsDevice device)
    {
        var tex = new Texture2D(device, 1, 1);
        tex.SetData([Color.White]);
        return tex;
    }

    public static Texture2D CreateWildernessFloor(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float macro = ValueNoise(x * 0.025f, y * 0.025f);
                float mid = ValueNoise(x * 0.085f + 17.3f, y * 0.085f + 9.1f);
                float fine = ValueNoise(x * 0.28f + 3.7f, y * 0.28f + 21.4f);
                float tuft = ValueNoise(x * 0.62f, y * 0.62f);

                // Dark-fantasy moss, weathered moor grass, and muted damp earth
                float mossMix = Math.Clamp((macro * 0.65f + mid * 0.35f - 0.32f) * 1.9f, 0f, 1f);

                float earthR = 64f + (mid - 0.5f) * 20f + (fine - 0.5f) * 12f;
                float earthG = 58f + (mid - 0.5f) * 18f + (fine - 0.5f) * 10f;
                float earthB = 54f + (mid - 0.5f) * 14f + (fine - 0.5f) * 8f;

                float grassR = 46f + (fine - 0.5f) * 16f + (tuft - 0.5f) * 10f;
                float grassG = 66f + (fine - 0.5f) * 20f + (tuft - 0.5f) * 12f;
                float grassB = 48f + (fine - 0.5f) * 12f + (tuft - 0.5f) * 8f;

                float r = MathHelper.Lerp(earthR, grassR, mossMix);
                float g = MathHelper.Lerp(earthG, grassG, mossMix);
                float b = MathHelper.Lerp(earthB, grassB, mossMix);

                // Occasional tiny pale pebbles
                if (tuft > 0.88f && fine > 0.65f)
                {
                    r += 24f;
                    g += 22f;
                    b += 20f;
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateTimberPlanks(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        int plankH = size / 8;

        for (int y = 0; y < size; y++)
        {
            int plank = y / plankH;
            int ly = y % plankH;
            float edge = Math.Min(ly, plankH - 1 - ly);
            float seam = edge < 2f ? MathHelper.Lerp(0.30f, 1f, edge / 2f) : 1f;
            float bevel = ly is >= 2 and <= 4 ? 7f : (ly >= plankH - 5 && ly <= plankH - 3 ? -8f : 0f);
            float plankTone = Hash2D(plank * 13 + 5, 19) * 20f;
            float knotU = Hash2D(plank * 29 + 3, 41);

            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float warp = (PeriodicNoise(u * 4f + plank * 1.7f, v * 12f, 16) - 0.5f) * 0.08f;
                float rings = MathF.Sin((v * 42f + warp * 18f + plank * 2.3f) * MathF.PI) * 0.5f + 0.5f;
                float grain = PeriodicNoise(u * 10f + plank * 3f, v * 64f, 64) * 18f;
                float fine = PeriodicNoise(u * 32f, v * 96f, 96) * 9f;

                // Occasional dark wood knot
                float kdx = MathF.Min(MathF.Abs(u - knotU), 1f - MathF.Abs(u - knotU)) * 6.5f;
                float kdy = (ly / (float)plankH - 0.5f) * 2.2f;
                float kDist = MathF.Sqrt(kdx * kdx + kdy * kdy);
                float knotShade = kDist < 0.42f ? MathHelper.Lerp(0.56f, 1f, kDist / 0.42f) : 1f;

                float tone = (58f + plankTone + rings * 12f + grain + fine + bevel) * seam * knotShade;

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(tone * 1.18f, 0f, 255f),
                    (byte)Math.Clamp(tone * 0.85f, 0f, 255f),
                    (byte)Math.Clamp(tone * 0.60f, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateStoneRoad(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        int rows = 10;
        int cols = 6;
        int rowH = size / rows;
        int colW = size / cols;

        for (int y = 0; y < size; y++)
        {
            int row = y / rowH;
            int ly = y % rowH;
            int xShift = (row % 2) * (colW / 2) + (int)(Hash2D(row, 91) * colW * 0.25f);

            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                int sx = (x + xShift) % size;
                int col = sx / colW;
                int lx = sx % colW;

                float wobble = (PeriodicNoise(u * 24f, v * 24f, 24) - 0.5f) * 3.8f;
                float edgeX = MathF.Min(lx, colW - 1 - lx) + wobble;
                float edgeY = MathF.Min(ly, rowH - 1 - ly) + wobble;
                float edge = MathF.Max(0f, MathF.Min(edgeX, edgeY));

                float mortarW = size * 0.011f;
                float mortar = edge < mortarW ? edge / mortarW : 1f;

                float hTone = Hash2D(col * 17 + row * 31, row * 13 + 7);
                float hWarm = Hash2D(col * 43 + 5, row * 29 + 11);

                float macro = PeriodicNoise(u * 12f, v * 12f, 12);
                float mid = PeriodicNoise(u * 32f, v * 32f, 32);
                float fine = PeriodicNoise(u * 96f, v * 96f, 96);

                float tone = 74f + hTone * 38f + (macro - 0.5f) * 22f + (mid - 0.5f) * 16f + (fine - 0.5f) * 12f;

                // Rounded cobble crown highlight & edge bevel
                float nx = (lx / (float)colW - 0.5f) * 2f;
                float ny = (ly / (float)rowH - 0.5f) * 2f;
                float crown = MathF.Max(0f, 1f - (nx * nx + ny * ny) * 0.55f);
                tone += (crown - 0.45f) * 18f;
                if (edge >= mortarW && edge < mortarW + 6f)
                {
                    bool topLeft = ly < rowH / 2 && edgeY <= edgeX || lx < colW / 2 && edgeX < edgeY;
                    tone += topLeft ? 10f : -14f;
                }

                float warm = (hWarm - 0.5f) * 0.14f;
                float r = tone * (1.00f + warm);
                float g = tone * (0.98f + warm * 0.45f);
                float b = tone * (0.96f - warm * 0.65f);

                // Earthy grit & faint moss tucked inside stone joints
                float moss = PeriodicNoise(u * 16f + 4.3f, v * 16f + 7.1f, 16);
                if (edge < mortarW * 2.5f)
                {
                    float jointT = 1f - edge / (mortarW * 2.5f);
                    if (moss > 0.60f)
                    {
                        float m = (moss - 0.60f) * 1.9f * jointT;
                        r = MathHelper.Lerp(r, 44f, m);
                        g = MathHelper.Lerp(g, 66f, m);
                        b = MathHelper.Lerp(b, 42f, m);
                    }
                    else
                    {
                        r = MathHelper.Lerp(r, 52f, jointT * 0.55f);
                        g = MathHelper.Lerp(g, 48f, jointT * 0.55f);
                        b = MathHelper.Lerp(b, 44f, jointT * 0.55f);
                    }
                }

                float jointShade = MathHelper.Lerp(0.32f, 1f, mortar * mortar);
                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r * jointShade, 0f, 255f),
                    (byte)Math.Clamp(g * jointShade, 0f, 255f),
                    (byte)Math.Clamp(b * jointShade, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateDirtRoad(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;

                float macro = PeriodicNoise(u * 6f, v * 6f, 6);
                float mid = PeriodicNoise(u * 18f, v * 18f, 18);
                float fine = PeriodicNoise(u * 64f, v * 64f, 64);
                float grit = PeriodicNoise(u * 128f, v * 128f, 128);

                // Subtle wagon wheel ruts running longitudinally along V
                float rutWarp = (PeriodicNoise(u * 4f, v * 8f, 8) - 0.5f) * 0.04f;
                float dRutL = MathF.Abs((u + rutWarp) - 0.27f);
                float dRutR = MathF.Abs((u - rutWarp) - 0.73f);
                float rut = MathF.Max(Math.Clamp(1f - dRutL / 0.11f, 0f, 1f), Math.Clamp(1f - dRutR / 0.11f, 0f, 1f));
                rut = rut * rut;

                // Packed warm woodland loam & clay
                float baseR = 96f + (macro - 0.5f) * 24f + (mid - 0.5f) * 18f + (fine - 0.5f) * 14f;
                float baseG = 78f + (macro - 0.5f) * 20f + (mid - 0.5f) * 15f + (fine - 0.5f) * 11f;
                float baseB = 58f + (macro - 0.5f) * 14f + (mid - 0.5f) * 11f + (fine - 0.5f) * 9f;

                // Darker damp compacted soil inside wheel ruts
                float r = MathHelper.Lerp(baseR, baseR * 0.72f, rut * 0.65f);
                float g = MathHelper.Lerp(baseG, baseG * 0.70f, rut * 0.65f);
                float b = MathHelper.Lerp(baseB, baseB * 0.68f, rut * 0.65f);

                // Scattered pale gravel & trail pebbles
                if (grit > 0.84f && fine > 0.58f)
                {
                    float peb = (grit - 0.84f) / 0.16f;
                    r = MathHelper.Lerp(r, 152f, peb * 0.75f);
                    g = MathHelper.Lerp(g, 142f, peb * 0.75f);
                    b = MathHelper.Lerp(b, 128f, peb * 0.75f);
                }

                // Subtle grassy verge / moss tufts near outer road margins
                float edgeDist = MathF.Min(u, 1f - u);
                if (edgeDist < 0.14f && macro > 0.44f)
                {
                    float verge = (1f - edgeDist / 0.14f) * Math.Clamp((macro - 0.44f) * 2.2f, 0f, 1f);
                    r = MathHelper.Lerp(r, 56f + fine * 14f, verge * 0.62f);
                    g = MathHelper.Lerp(g, 76f + fine * 18f, verge * 0.62f);
                    b = MathHelper.Lerp(b, 46f + fine * 10f, verge * 0.62f);
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateHouseWall(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;

                // Medieval Tudor half-timber framing (horizontal rails, vertical studs, diagonal braces)
                float beamW = 0.052f;
                float dH = MathF.Min(MathF.Min(v, 1f - v), MathF.Abs(v - 0.5f));
                float dV = MathF.Min(MathF.Min(u, 1f - u), MathF.Abs(u - 0.5f));

                // Local quadrant [0..1] inside each 2x2 timber bay for diagonal braces
                float qu = (u * 2f) % 1f;
                float qv = (v * 2f) % 1f;
                float dDiag1 = MathF.Abs(qu - qv) * 0.707f;
                float dDiag2 = MathF.Abs((1f - qu) - qv) * 0.707f;
                bool upperHalf = v < 0.5f;
                float dBrace = (upperHalf ? MathF.Min(dDiag1, dDiag2) : 1f);
                if (qu > 0.28f && qu < 0.72f && qv > 0.28f && qv < 0.72f) dBrace = 1f;

                float timberDist = MathF.Min(MathF.Min(dH, dV), dBrace * 0.85f);
                bool isTimber = timberDist < beamW;

                if (isTimber)
                {
                    bool horiz = dH <= dV && dH <= dBrace * 0.85f;
                    float grain = horiz
                        ? PeriodicNoise(u * 12f, v * 64f, 64)
                        : PeriodicNoise(u * 64f, v * 12f, 64);
                    float edgeBevel = Math.Clamp((beamW - timberDist) / 0.012f, 0f, 1f);
                    float tone = (46f + grain * 26f) * MathHelper.Lerp(0.62f, 1.0f, edgeBevel);
                    data[y * size + x] = new Color(
                        (byte)Math.Clamp(tone * 1.18f, 0f, 255f),
                        (byte)Math.Clamp(tone * 0.86f, 0f, 255f),
                        (byte)Math.Clamp(tone * 0.62f, 0f, 255f));
                }
                else
                {
                    // Aged whitewashed lime plaster with subtle trowel streaks & damp staining
                    float macro = PeriodicNoise(u * 8f, v * 8f, 8);
                    float mid = PeriodicNoise(u * 24f, v * 24f, 24);
                    float stucco = PeriodicNoise(u * 96f, v * 96f, 96);
                    float aoNearBeam = Math.Clamp((timberDist - beamW) / 0.035f, 0f, 1f);
                    float ao = MathHelper.Lerp(0.76f, 1f, aoNearBeam * aoNearBeam);

                    float damp = Math.Clamp((macro - 0.42f) * 1.2f, 0f, 1f) * 0.16f;
                    float baseTone = (206f + (macro - 0.5f) * 26f + (mid - 0.5f) * 16f + (stucco - 0.5f) * 12f) * ao;

                    float r = baseTone * (1.01f - damp * 0.25f);
                    float g = baseTone * (0.96f - damp * 0.35f);
                    float b = baseTone * (0.86f - damp * 0.45f);

                    data[y * size + x] = new Color(
                        (byte)Math.Clamp(r, 0f, 255f),
                        (byte)Math.Clamp(g, 0f, 255f),
                        (byte)Math.Clamp(b, 0f, 255f));
                }
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateSlateRoof(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        int rows = 10;
        int cols = 8;
        int rowH = size / rows;
        int colW = size / cols;

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            int row = y / rowH;
            int ly = y % rowH;
            int xShift = (row % 2) * (colW / 2);

            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                int sx = (x + xShift) % size;
                int col = sx / colW;
                int lx = sx % colW;

                float tileHash = Hash2D(col * 23 + row * 11, row * 37 + 5);
                float tileWarm = Hash2D(col * 19 + 7, row * 41 + 13);
                float grain = PeriodicNoise(u * 24f, v * 48f, 48);
                float fine = PeriodicNoise(u * 96f, v * 96f, 96);

                // Subtle staggered bottom lip for each overlapping slate shingle
                float lipOffset = (tileHash - 0.5f) * 4f;
                float distBottom = (rowH - 1 - ly) + lipOffset;
                float distSide = MathF.Min(lx, colW - 1 - lx);

                float tone = 56f + tileHash * 32f + (grain - 0.5f) * 16f + (fine - 0.5f) * 9f;

                // Overlap drop shadow at top of each course & crisp catchlight at bottom edge
                if (ly < 6)
                {
                    tone *= MathHelper.Lerp(0.42f, 1f, ly / 6f);
                }
                else if (distBottom < 4f)
                {
                    tone += 14f * (1f - Math.Clamp(distBottom / 4f, 0f, 1f));
                }
                if (distSide < 2.2f)
                {
                    tone *= MathHelper.Lerp(0.36f, 1f, distSide / 2.2f);
                }

                float r = tone * (0.90f + (tileWarm - 0.5f) * 0.12f);
                float g = tone * (0.96f + (tileWarm - 0.5f) * 0.06f);
                float b = tone * (1.12f - (tileWarm - 0.5f) * 0.10f);

                // Occasional weathered roof moss clinging to shingle edges
                float moss = PeriodicNoise(u * 14f + 3.1f, v * 14f + 5.7f, 14);
                if (moss > 0.72f && (ly < 10 || distSide < 6f))
                {
                    float m = Math.Clamp((moss - 0.72f) * 2.8f, 0f, 1f) * 0.55f;
                    r = MathHelper.Lerp(r, 48f, m);
                    g = MathHelper.Lerp(g, 74f, m);
                    b = MathHelper.Lerp(b, 46f, m);
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateLeadedWindow(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;

                // Outer wooden sash border & central cross mullions
                float edge = MathF.Min(MathF.Min(u, 1f - u), MathF.Min(v, 1f - v));
                float cross = MathF.Min(MathF.Abs(u - 0.5f), MathF.Abs(v - 0.5f));

                if (edge < 0.055f || cross < 0.026f)
                {
                    float wood = 34f + ValueNoise(x * 0.14f, y * 0.14f) * 18f;
                    data[y * size + x] = new Color((byte)(wood * 1.15f), (byte)(wood * 0.88f), (byte)(wood * 0.65f));
                    continue;
                }

                // Diamond leaded glass lattice (quarries)
                float p1 = (u + v) * 6f;
                float p2 = (u - v + 2f) * 6f;
                float f1 = MathF.Abs((p1 - MathF.Floor(p1)) - 0.5f);
                float f2 = MathF.Abs((p2 - MathF.Floor(p2)) - 0.5f);
                float leadDist = MathF.Min(0.5f - f1, 0.5f - f2);

                if (leadDist < 0.055f)
                {
                    data[y * size + x] = new Color(36, 34, 38);
                    continue;
                }

                // Individual diamond pane variation + warm hearth glow strongest at lower-center
                int id1 = (int)MathF.Floor(p1);
                int id2 = (int)MathF.Floor(p2);
                float paneVar = Hash2D(id1 * 17 + 3, id2 * 29 + 7);

                float dx = (u - 0.5f) * 1.35f;
                float dy = (v - 0.60f) * 1.25f;
                float hearth = Math.Clamp(1f - MathF.Sqrt(dx * dx + dy * dy), 0f, 1f);
                hearth = hearth * hearth;

                float ripple = (ValueNoise(x * 0.09f + paneVar * 12f, y * 0.09f) - 0.5f) * 26f;
                // Subtle diagonal specular reflection streak across the upper glass
                float specBand = Math.Clamp(1f - MathF.Abs((u * 0.85f + v * 0.65f) - 0.52f) * 6.5f, 0f, 1f);
                float spec = specBand * specBand * 38f;

                float r = MathHelper.Lerp(112f, 250f, hearth) + (paneVar - 0.5f) * 28f + ripple + spec;
                float g = MathHelper.Lerp(78f, 198f, hearth) + (paneVar - 0.5f) * 24f + ripple * 0.8f + spec * 0.9f;
                float b = MathHelper.Lerp(54f, 118f, hearth) + (paneVar - 0.5f) * 16f + ripple * 0.5f + spec * 0.85f;

                // Subtle lead-came bevel darkening right around each diamond
                float cameAO = Math.Clamp((leadDist - 0.055f) / 0.08f, 0f, 1f);
                float shade = MathHelper.Lerp(0.68f, 1f, cameAO);

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r * shade, 0f, 255f),
                    (byte)Math.Clamp(g * shade, 0f, 255f),
                    (byte)Math.Clamp(b * shade, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateOakDoor(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        int planks = 5;
        int plankW = size / planks;

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                int plank = Math.Min(planks - 1, x / plankW);
                int lx = x % plankW;

                float edgeX = Math.Min(lx, plankW - 1 - lx);
                float groove = edgeX < 2.5f ? MathHelper.Lerp(0.24f, 1f, edgeX / 2.5f) : 1f;
                float pTone = Hash2D(plank * 19 + 7, 31) * 20f;

                float grain = ValueNoise(x * 0.42f, y * 0.055f + plank * 11f) * 24f;
                float fine = ValueNoise(x * 0.85f, y * 0.22f) * 10f;
                float frameEdge = MathF.Min(MathF.Min(u, 1f - u), MathF.Min(v, 1f - v));
                float frameAO = frameEdge < 0.05f ? MathHelper.Lerp(0.55f, 1f, frameEdge / 0.05f) : 1f;

                float tone = (64f + pTone + grain + fine) * groove * frameAO;
                float r = tone * 1.18f;
                float g = tone * 0.84f;
                float b = tone * 0.56f;

                // Forged iron strap hinges at upper (v = 0.24) and lower (v = 0.76) bands
                float strapY = MathF.Min(MathF.Abs(v - 0.24f), MathF.Abs(v - 0.76f));
                float strapHalfH = u < 0.62f ? 0.036f : MathF.Max(0f, 0.036f * (1f - (u - 0.62f) / 0.14f));
                bool onStrap = u < 0.76f && strapY < strapHalfH;

                bool onStud = strapY < 0.022f && (MathF.Abs(u - 0.16f) < 0.018f || MathF.Abs(u - 0.38f) < 0.018f || MathF.Abs(u - 0.58f) < 0.018f);

                if (onStrap)
                {
                    float metalN = ValueNoise(x * 0.28f, y * 0.28f);
                    float bevel = Math.Clamp(1f - strapY / MathF.Max(0.005f, strapHalfH), 0f, 1f);
                    float m = (38f + metalN * 24f + bevel * 18f) * (onStud ? 1.38f : 1f);
                    r = m * 0.96f;
                    g = m * 0.98f;
                    b = m * 1.06f;
                }
                else if (u < 0.77f && strapY < strapHalfH + 0.014f)
                {
                    // Contact shadow beneath iron straps
                    r *= 0.68f;
                    g *= 0.68f;
                    b *= 0.68f;
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateFlame(GraphicsDevice device, int size = 256)
        => CreateFlameInternal(device, size, seedOffset: 0f, wider: false);

    public static Texture2D CreateFlameAlt(GraphicsDevice device, int size = 256)
        => CreateFlameInternal(device, size, seedOffset: 31.7f, wider: true);

    private static Texture2D CreateFlameInternal(GraphicsDevice device, int size, float seedOffset, bool wider)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            // v = 0 at bottom (base of fire), v = 1 at top (flame tip)
            float v = 1f - (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;

                // Domain-warped turbulence for licking organic flame tongues
                float n1 = ValueNoise(u * 2.8f + seedOffset, v * 3.6f - seedOffset * 0.4f);
                float n2 = ValueNoise(u * 6.2f + n1 * 1.8f + seedOffset, v * 7.8f + n1 * 1.5f);
                float n3 = ValueNoise(u * 13.5f + seedOffset * 1.3f, v * 15.0f);
                float turb = (n1 * 0.52f + n2 * 0.33f + n3 * 0.15f) - 0.5f;

                float sway = turb * (0.28f + v * 0.62f);
                float halfWidth = (wider ? 0.62f : 0.48f) * MathF.Pow(Math.Clamp(1f - v, 0f, 1f), 0.72f) * MathF.Sin(Math.Clamp(v * MathF.PI * 1.05f, 0f, MathF.PI));
                halfWidth = MathF.Max(halfWidth, 0.001f);

                float dist = MathF.Abs(u + sway) / halfWidth;
                float lick = MathF.Max(0f, n2 - 0.44f) * (1f - v) * (wider ? 0.95f : 0.65f);
                float intensity = Math.Clamp(1.12f - dist + lick + turb * 0.38f, 0f, 1.35f);

                // Smooth edge fade to pure black at all four borders (required for BlendState.Additive)
                float borderFade = Math.Clamp((1f - MathF.Abs(u)) * 3.8f, 0f, 1f)
                    * Math.Clamp(v * 6.0f, 0f, 1f)
                    * Math.Clamp((1f - v) * 3.6f, 0f, 1f);
                float heat = Math.Clamp(intensity * borderFade, 0f, 1.25f);

                // Blackbody-inspired color ramp: black -> deep crimson -> bright orange -> golden yellow -> white core
                float r = Math.Clamp(heat * 2.15f, 0f, 1f) * 255f;
                float g = Math.Clamp((heat - 0.22f) * 1.55f, 0f, 1f) * 255f;
                float b = Math.Clamp((heat - 0.64f) * 1.95f, 0f, 1f) * 255f;

                data[y * size + x] = new Color((byte)r, (byte)g, (byte)b, (byte)255);
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateGrassGround(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;

                float macro = PeriodicNoise(u * 6f, v * 6f, 6);
                float patch = PeriodicNoise(u * 14f + 3.7f, v * 14f + 8.2f, 14);
                float blade = PeriodicNoise(u * 64f, v * 128f, 128);
                float blade2 = PeriodicNoise(u * 128f + 5.1f, v * 64f + 2.3f, 128);
                float fine = blade * 0.55f + blade2 * 0.45f;

                // Rich natural medieval meadow turf (olive-emerald mix with occasional damp earth speckles)
                float lush = Math.Clamp(macro * 0.60f + patch * 0.40f, 0f, 1f);
                float r = MathHelper.Lerp(54f, 76f, lush) + (fine - 0.5f) * 28f;
                float g = MathHelper.Lerp(78f, 114f, lush) + (fine - 0.5f) * 34f;
                float b = MathHelper.Lerp(40f, 56f, lush) + (fine - 0.5f) * 18f;

                // Subtle sunlit blade tips
                if (fine > 0.72f)
                {
                    float tip = (fine - 0.72f) / 0.28f;
                    r += tip * 24f;
                    g += tip * 28f;
                    b += tip * 10f;
                }
                else if (fine < 0.22f && patch < 0.45f)
                {
                    float soil = (0.22f - fine) / 0.22f;
                    r = MathHelper.Lerp(r, 46f, soil * 0.55f);
                    g = MathHelper.Lerp(g, 44f, soil * 0.55f);
                    b = MathHelper.Lerp(b, 34f, soil * 0.55f);
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateGrassTuft(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        // Straight-alpha transparent cluster of 28 arching wild grass blades for BlendState.NonPremultiplied
        const int bladeCount = 28;
        var blades = new (float BaseU, float Height, float Lean, float Width, float Shade)[bladeCount];
        for (int i = 0; i < bladeCount; i++)
        {
            float t = i / (float)(bladeCount - 1);
            float jitter = (Hash2D(i * 13 + 7, 29) - 0.5f) * 0.08f;
            float baseU = Math.Clamp(0.14f + t * 0.72f + jitter, 0.08f, 0.92f);
            float centerBias = 1f - MathF.Abs(baseU - 0.5f) * 1.35f;
            float height = Math.Clamp(0.46f + centerBias * 0.36f + Hash2D(i * 19 + 3, 53) * 0.22f, 0.38f, 0.96f);
            float outward = (baseU - 0.5f) * 0.72f;
            float lean = outward + (Hash2D(i * 31 + 11, 71) - 0.5f) * 0.26f;
            float width = 0.024f + Hash2D(i * 23 + 5, 97) * 0.018f;
            float shade = 0.74f + Hash2D(i * 41 + 17, 13) * 0.42f;
            blades[i] = (baseU, height, lean, width, shade);
        }

        for (int y = 0; y < size; y++)
        {
            // h = 0 at root (bottom), h = 1 at top
            float h = 1f - (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float bestAlpha = 0f;
                float bestR = 0f, bestG = 0f, bestB = 0f;

                for (int i = 0; i < bladeCount; i++)
                {
                    var b = blades[i];
                    if (h > b.Height) continue;

                    float t = h / b.Height;
                    float centerU = b.BaseU + b.Lean * (t * t);
                    float halfW = b.Width * (1f - t * 0.92f);
                    float dist = MathF.Abs(u - centerU);
                    float edgeAA = 1.6f / size;

                    if (dist < halfW + edgeAA)
                    {
                        float alpha = Math.Clamp((halfW - dist) / edgeAA + 0.5f, 0f, 1f);
                        alpha *= Math.Clamp((1f - t) * 14f, 0f, 1f);
                        if (alpha > bestAlpha)
                        {
                            bestAlpha = alpha;
                            float rib = 1f - (dist / MathF.Max(halfW, 0.001f)) * 0.18f;
                            float r = MathHelper.Lerp(34f, 118f, t * t * 0.75f + t * 0.25f) * b.Shade * rib;
                            float g = MathHelper.Lerp(56f, 152f, t) * b.Shade * rib;
                            float bl = MathHelper.Lerp(26f, 64f, t) * b.Shade * rib;
                            bestR = r;
                            bestG = g;
                            bestB = bl;
                        }
                    }
                }

                if (bestAlpha > 0.01f)
                {
                    data[y * size + x] = new Color(
                        (byte)Math.Clamp(bestR, 0f, 255f),
                        (byte)Math.Clamp(bestG, 0f, 255f),
                        (byte)Math.Clamp(bestB, 0f, 255f),
                        (byte)Math.Clamp(bestAlpha * 255f, 0f, 255f));
                }
                else
                {
                    data[y * size + x] = Color.Transparent;
                }
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateLeather(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;

                float macro = PeriodicNoise(u * 6f, v * 6f, 6);
                float crease = MathF.Abs(PeriodicNoise(u * 12f + 2.1f, v * 12f + 4.7f, 12) - 0.5f);
                float pebble = PeriodicNoise(u * 48f, v * 48f, 48);
                float pore = PeriodicNoise(u * 96f, v * 96f, 96);

                float tone = 82f + (macro - 0.5f) * 26f + (pebble - 0.5f) * 20f + (pore - 0.5f) * 10f;
                if (crease < 0.035f)
                {
                    tone *= MathHelper.Lerp(0.72f, 1f, crease / 0.035f);
                }

                // Subtle stitched leather panel seam near borders
                float seamDist = MathF.Min(MathF.Abs(u - 0.06f), MathF.Abs(u - 0.94f));
                if (seamDist < 0.012f && (y % 12) < 6)
                {
                    tone += 34f;
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(tone * 1.24f, 0f, 255f),
                    (byte)Math.Clamp(tone * 0.86f, 0f, 255f),
                    (byte)Math.Clamp(tone * 0.62f, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateSkin(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;

                float macro = PeriodicNoise(u * 6f, v * 6f, 6);
                float mid = PeriodicNoise(u * 20f, v * 20f, 20);
                float pore = PeriodicNoise(u * 80f, v * 80f, 80);

                float r = 216f + (macro - 0.5f) * 14f + (mid - 0.5f) * 10f + (pore - 0.5f) * 6f;
                float g = 176f + (macro - 0.5f) * 14f + (mid - 0.5f) * 10f + (pore - 0.5f) * 6f;
                float b = 152f + (macro - 0.5f) * 12f + (mid - 0.5f) * 8f + (pore - 0.5f) * 5f;

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateDungeonFloor(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        int tiles = 4;
        int tileSize = size / tiles;

        for (int y = 0; y < size; y++)
        {
            int row = y / tileSize;
            int localY = y % tileSize;
            int xShift = (row % 2) * (tileSize / 2);

            for (int x = 0; x < size; x++)
            {
                int sx = (x + xShift) % size;
                int col = sx / tileSize;
                int localX = sx % tileSize;

                float edgeX = Math.Min(localX, tileSize - 1 - localX);
                float edgeY = Math.Min(localY, tileSize - 1 - localY);
                float edge = Math.Min(edgeX, edgeY);

                // Deterministic tile variation
                float tileHash = Hash2D(col + row * 17, row * 31 + 7);
                float noise1 = ValueNoise(x * 0.08f, y * 0.08f);
                float noise2 = ValueNoise(x * 0.24f + 13.7f, y * 0.24f + 5.2f);
                float micro = ValueNoise(x * 0.65f, y * 0.65f);

                float baseTone = 48f + tileHash * 22f + (noise1 - 0.5f) * 20f + (noise2 - 0.5f) * 12f + (micro - 0.5f) * 7f;

                // Subtle beveled stone highlight near top-left of each slab
                if (localX is >= 3 and <= 7 || localY is >= 3 and <= 7)
                {
                    baseTone += 7f;
                }
                if (localX >= tileSize - 7 && localX <= tileSize - 3 || localY >= tileSize - 7 && localY <= tileSize - 3)
                {
                    baseTone -= 8f;
                }

                // Deep dark mortar seam
                float mortar = edge < 3.5f ? edge / 3.5f : 1f;
                float moss = ValueNoise(x * 0.045f + 41f, y * 0.045f + 19f);

                float r = baseTone * (0.94f + tileHash * 0.08f);
                float g = baseTone * 0.96f;
                float b = baseTone * 1.08f;

                // Faint crypt moss in mortar cracks
                if (edge < 7f && moss > 0.58f)
                {
                    float m = (moss - 0.58f) * 1.6f * (1f - edge / 7f);
                    r = MathHelper.Lerp(r, 34f, m);
                    g = MathHelper.Lerp(g, 58f, m);
                    b = MathHelper.Lerp(b, 38f, m);
                }

                r *= MathHelper.Lerp(0.28f, 1f, mortar);
                g *= MathHelper.Lerp(0.28f, 1f, mortar);
                b *= MathHelper.Lerp(0.32f, 1f, mortar);

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateStoneWall(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        int rows = 6;
        int rowH = size / rows;
        int colW = size / 3;

        for (int y = 0; y < size; y++)
        {
            int row = y / rowH;
            int ly = y % rowH;
            int xShift = (row % 2) * (colW / 2);

            for (int x = 0; x < size; x++)
            {
                int sx = (x + xShift) % size;
                int col = sx / colW;
                int lx = sx % colW;

                // Subtle organic wobble along mortar seams so stones feel hand-dressed
                float seamWobble = (ValueNoise(x * 0.09f + 7.1f, y * 0.09f + 3.4f) - 0.5f) * 3.0f;
                float edgeX = Math.Min(lx, colW - 1 - lx) + seamWobble;
                float edgeY = Math.Min(ly, rowH - 1 - ly) + seamWobble;
                float edge = MathF.Max(0f, MathF.Min(edgeX, edgeY));

                float mortarWidth = size * 0.011f;
                float mortar = edge < mortarWidth ? edge / mortarWidth : 1f;

                float blockToneHash = Hash2D(col * 19 + row * 7, row * 23 + 3);
                float blockWarmth = Hash2D(col * 31 + 11, row * 17 + 19);

                // Multi-octave pitted limestone/granite texture + horizontal chisel marks
                float macro = ValueNoise(x * 0.045f + blockToneHash * 17f, y * 0.045f);
                float mid = ValueNoise(x * 0.14f + 5.2f, y * 0.14f + 13.7f);
                float fine = ValueNoise(x * 0.42f, y * 0.42f);
                float chisel = (ValueNoise(x * 0.06f, y * 0.55f) - 0.5f) * 10f;
                float pit = ValueNoise(x * 0.72f + 19f, y * 0.72f + 7f);

                float tone = 72f
                    + blockToneHash * 34f
                    + (macro - 0.5f) * 26f
                    + (mid - 0.5f) * 18f
                    + (fine - 0.5f) * 11f
                    + chisel;

                // Fine stone pitting & hairline fractures
                if (pit < 0.18f)
                {
                    tone -= (0.18f - pit) * 70f;
                }
                float crackNoise = MathF.Abs(ValueNoise(x * 0.12f + blockToneHash * 21f, y * 0.12f + 9f) - 0.5f);
                if (crackNoise < 0.014f && macro > 0.42f)
                {
                    tone *= 0.64f;
                }

                // Crisp baked directional bevel lighting (top-left catchlight, bottom-right undercut shadow)
                float bevelBand = size * 0.024f;
                if (edge >= mortarWidth && edge < mortarWidth + bevelBand)
                {
                    float bevelT = 1f - (edge - mortarWidth) / bevelBand;
                    bool topOrLeft = ly < rowH / 2 && edgeY <= edgeX || lx < colW / 2 && edgeX < edgeY;
                    tone += topOrLeft ? bevelT * 24f : -bevelT * 26f;
                }

                // Subtle warm/cool mineral variation across individual blocks
                float warmShift = (blockWarmth - 0.5f) * 0.12f;
                float r = tone * (0.97f + warmShift);
                float g = tone * (0.96f + warmShift * 0.4f);
                float b = tone * (1.03f - warmShift * 0.7f);

                // Weathered damp moss & soot creeping near mortar joints
                float mossNoise = ValueNoise(x * 0.038f + 37f, y * 0.038f + 14f);
                if (edge < mortarWidth * 3.2f && mossNoise > 0.62f)
                {
                    float m = (mossNoise - 0.62f) * 1.45f * (1f - edge / (mortarWidth * 3.2f));
                    r = MathHelper.Lerp(r, 38f, m);
                    g = MathHelper.Lerp(g, 60f, m);
                    b = MathHelper.Lerp(b, 40f, m);
                }

                // Deep dark recessed mortar crease
                float mortarShade = MathHelper.Lerp(0.24f, 1f, mortar * mortar);
                r *= mortarShade;
                g *= mortarShade;
                b *= mortarShade;

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateSanctuaryRuneDisc(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float angle = MathF.Atan2(dy, dx);

                float stone = 52f + ValueNoise(x * 0.08f, y * 0.08f) * 18f;
                float r = stone * 0.92f;
                float g = stone * 0.90f;
                float b = stone * 1.04f;

                // Concentric carved rings + radial spokes
                float outerRing = MathF.Abs(dist - 0.88f);
                float midRing = MathF.Abs(dist - 0.62f);
                float innerRing = MathF.Abs(dist - 0.30f);

                bool runeBand = dist > 0.64f && dist < 0.85f;
                float runePattern = MathF.Sin(angle * 16f) * MathF.Cos(dist * 34f);
                float spokes = MathF.Abs(MathF.Sin(angle * 4f));

                float glow = 0f;
                if (outerRing < 0.024f) glow = MathF.Max(glow, 1f - outerRing / 0.024f);
                if (midRing < 0.022f) glow = MathF.Max(glow, 1f - midRing / 0.022f);
                if (innerRing < 0.025f) glow = MathF.Max(glow, 1f - innerRing / 0.025f);
                if (runeBand && runePattern > 0.45f) glow = MathF.Max(glow, (runePattern - 0.45f) * 1.4f);
                if (dist > 0.30f && dist < 0.62f && spokes < 0.045f) glow = MathF.Max(glow, 0.7f);

                glow = Math.Clamp(glow, 0f, 1f);
                r = MathHelper.Lerp(r, 235f, glow * 0.85f);
                g = MathHelper.Lerp(g, 165f, glow * 0.82f);
                b = MathHelper.Lerp(b, 72f, glow * 0.75f);

                data[y * size + x] = new Color((byte)r, (byte)g, (byte)b, (byte)255);
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateMetalArmor(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            bool trimBand = y < 14 || y > size - 14;
            for (int x = 0; x < size; x++)
            {
                float hammered = ValueNoise(x * 0.11f, y * 0.11f);
                float streak = ValueNoise(x * 0.05f, y * 0.45f);
                float scratch = ValueNoise(x * 0.62f + y * 0.25f, y * 0.12f);
                float tone = 152f + (hammered - 0.5f) * 34f + (streak - 0.5f) * 42f + (scratch > 0.78f ? 28f : 0f);

                if (trimBand)
                {
                    tone -= 16f;
                    int rx = x % 32 - 16;
                    int ry = (y < 14 ? y : y - (size - 14)) - 7;
                    if (rx * rx + ry * ry < 9)
                    {
                        tone += 48f;
                    }
                }

                byte v = (byte)Math.Clamp(tone, 62f, 248f);
                data[y * size + x] = new Color(v, v, (byte)Math.Clamp(v + 10, 0, 255));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateClothFabric(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float hemFade = y > size - 26 ? 1f - (y - (size - 26)) / 26f * 0.35f : 1f;
            bool goldTrim = y >= size - 24 && y <= size - 18;

            for (int x = 0; x < size; x++)
            {
                float weave = ((x + y) % 2 == 0 ? 1f : -1f) * 6f;
                float fold = MathF.Sin(x * 0.18f + ValueNoise(x * 0.05f, y * 0.05f) * 2f) * 18f;
                float grit = (ValueNoise(x * 0.22f, y * 0.22f) - 0.5f) * 24f;
                float tone = (168f + weave + fold + grit) * hemFade;

                if (goldTrim)
                {
                    data[y * size + x] = new Color(225, 186, 98);
                }
                else
                {
                    byte v = (byte)Math.Clamp(tone, 64f, 235f);
                    data[y * size + x] = new Color(v, (byte)(v * 0.96f), (byte)(v * 0.96f));
                }
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateAgedBone(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float grain = ValueNoise(x * 0.08f, y * 0.36f);
                float mottling = ValueNoise(x * 0.14f + 11f, y * 0.14f + 7f);
                float crack = MathF.Abs(ValueNoise(x * 0.19f + 3f, y * 0.19f + 17f) - 0.5f);

                float tone = 192f + (grain - 0.5f) * 32f + (mottling - 0.5f) * 38f;
                if (crack < 0.022f)
                {
                    tone *= 0.55f;
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(tone * 1.02f, 55f, 245f),
                    (byte)Math.Clamp(tone * 0.97f, 50f, 235f),
                    (byte)Math.Clamp(tone * 0.85f, 45f, 212f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateDemonMagmaSkin(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float scaleNoise = ValueNoise(x * 0.18f, y * 0.18f);
                float ridge = MathF.Abs(ValueNoise(x * 0.09f + 5f, y * 0.09f + 13f) - 0.5f);
                float vein = Math.Clamp(1f - ridge / 0.075f, 0f, 1f);

                float rock = 48f + scaleNoise * 38f;
                float r = MathHelper.Lerp(rock * 1.05f, 255f, vein * vein);
                float g = MathHelper.Lerp(rock * 0.88f, 118f, vein * vein);
                float b = MathHelper.Lerp(rock * 0.96f, 28f, vein * vein);

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateRadialGlow(GraphicsDevice device, int size = 128, float falloff = 2.2f)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float alpha = MathF.Pow(Math.Clamp(1f - dist, 0f, 1f), falloff);
                byte a = (byte)(alpha * 255f);
                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, a);
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateCircleDisc(GraphicsDevice device, int size = 128, bool ringOnly = false)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);

                float alpha;
                if (ringOnly)
                {
                    float ringDist = MathF.Abs(dist - 0.88f);
                    alpha = Math.Clamp(1f - ringDist / 0.12f, 0f, 1f);
                }
                else
                {
                    alpha = Math.Clamp((1f - dist) * 16f, 0f, 1f);
                }

                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public enum SkillIconKind
    {
        Cleave,
        Whirlwind,
        Meteor,
        FrostNova,
        Dash,
        Potion,
        Lightning,
        Aegis,
        Wrath
    }

    /// <summary>
    /// Creates an anti-aliased white rounded rectangle texture suitable for 9-slice panel rendering.
    /// </summary>
    public static Texture2D CreateRoundedRect(GraphicsDevice device, int size = 64, float radius = 14f)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;
        float bx = half - radius - 1f;
        float by = half - radius - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = MathF.Abs(x + 0.5f - half) - bx;
                float py = MathF.Abs(y + 0.5f - half) - by;
                float d = MathF.Sqrt(MathF.Max(px, 0f) * MathF.Max(px, 0f) + MathF.Max(py, 0f) * MathF.Max(py, 0f))
                    + MathF.Min(MathF.Max(px, py), 0f) - radius;

                float alpha = Math.Clamp(0.5f - d, 0f, 1f);
                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates an anti-aliased white rounded border outline texture suitable for 9-slice rendering.
    /// </summary>
    public static Texture2D CreateRoundedBorder(GraphicsDevice device, int size = 64, float radius = 14f, float thickness = 1.6f)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;
        float bx = half - radius - 1f;
        float by = half - radius - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = MathF.Abs(x + 0.5f - half) - bx;
                float py = MathF.Abs(y + 0.5f - half) - by;
                float d = MathF.Sqrt(MathF.Max(px, 0f) * MathF.Max(px, 0f) + MathF.Max(py, 0f) * MathF.Max(py, 0f))
                    + MathF.Min(MathF.Max(px, py), 0f) - radius;

                // Crisp ring sitting right inside the outer edge
                float outer = Math.Clamp(0.5f - d, 0f, 1f);
                float inner = Math.Clamp(0.5f - (-d - thickness), 0f, 1f);
                float alpha = outer * inner;
                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates a soft SDF drop-shadow texture suitable for 9-slice elevation under floating cards.
    /// </summary>
    public static Texture2D CreateDropShadow(GraphicsDevice device, int size = 64, float radius = 12f, float blur = 12f)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;
        float inset = blur + 2f;
        float bx = half - inset - radius;
        float by = half - inset - radius;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = MathF.Abs(x + 0.5f - half) - bx;
                float py = MathF.Abs(y + 0.5f - half) - by;
                float d = MathF.Sqrt(MathF.Max(px, 0f) * MathF.Max(px, 0f) + MathF.Max(py, 0f) * MathF.Max(py, 0f))
                    + MathF.Min(MathF.Max(px, py), 0f) - radius;

                float t = Math.Clamp(1f - d / blur, 0f, 1f);
                float alpha = t * t * (3f - 2f * t);
                data[y * size + x] = new Color((byte)0, (byte)0, (byte)0, (byte)(alpha * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates a smooth vertical 1xN gradient texture for glass sheens, bars, and panel depth.
    /// </summary>
    public static Texture2D CreateVerticalGradient(GraphicsDevice device, int height = 64, Color? top = null, Color? bottom = null)
    {
        Color cTop = top ?? new Color(255, 255, 255, 255);
        Color cBot = bottom ?? new Color(255, 255, 255, 0);
        var tex = new Texture2D(device, 1, height);
        var data = new Color[height];
        for (int y = 0; y < height; y++)
        {
            float t = height > 1 ? y / (float)(height - 1) : 0f;
            data[y] = Color.Lerp(cTop, cBot, t);
        }
        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates a modern glass dome overlay with inner rim shading and curved specular crescent.
    /// </summary>
    public static Texture2D CreateGlassOrbOverlay(GraphicsDevice device, int size = 128)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);

                if (dist >= 0.98f)
                {
                    data[y * size + x] = Color.Transparent;
                    continue;
                }

                float edgeMask = Math.Clamp((0.98f - dist) * 24f, 0f, 1f);

                // Curved top-left specular crescent
                float sdx = (dx + 0.28f) / 0.52f;
                float sdy = (dy + 0.42f) / 0.26f;
                float specDist = MathF.Sqrt(sdx * sdx + sdy * sdy);
                float spec = MathF.Pow(Math.Clamp(1f - specDist, 0f, 1f), 2.1f) * 0.58f;

                // Subtle bottom-right bounce rim
                float bdx = (dx - 0.16f) / 0.65f;
                float bdy = (dy - 0.62f) / 0.22f;
                float bounceDist = MathF.Sqrt(bdx * bdx + bdy * bdy);
                float bounce = MathF.Pow(Math.Clamp(1f - bounceDist, 0f, 1f), 2.2f) * 0.16f;

                // Soft inner dark vignette near the rim for 3D curvature
                float vignette = MathF.Pow(Math.Clamp((dist - 0.52f) / 0.46f, 0f, 1f), 2.0f) * 0.62f;

                float highlight = Math.Clamp(spec + bounce, 0f, 1f);
                if (highlight > vignette * 0.45f)
                {
                    float a = Math.Clamp(highlight * edgeMask, 0f, 1f);
                    data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(a * 255f));
                }
                else
                {
                    float a = Math.Clamp(vignette * edgeMask, 0f, 1f);
                    data[y * size + x] = new Color((byte)6, (byte)8, (byte)14, (byte)(a * 255f));
                }
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates a sleek circular radar minimap backdrop with concentric range rings and cardinal ticks.
    /// </summary>
    public static Texture2D CreateRadarFrame(GraphicsDevice device, int size = 192)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);

                if (dist > 1f)
                {
                    data[y * size + x] = Color.Transparent;
                    continue;
                }

                float outerAA = Math.Clamp((1f - dist) * (size * 0.45f), 0f, 1f);

                // Base dark obsidian radar glass with subtle radial depth
                float shade = MathHelper.Lerp(18f, 10f, dist * dist);
                float r = shade * 0.85f;
                float g = shade * 0.95f;
                float b = shade * 1.35f;
                float a = 0.84f;

                // Subtle concentric range rings at 0.35 and 0.68
                float ring1 = Math.Clamp(1f - MathF.Abs(dist - 0.35f) * 85f, 0f, 1f);
                float ring2 = Math.Clamp(1f - MathF.Abs(dist - 0.68f) * 85f, 0f, 1f);
                float grid = MathF.Max(ring1, ring2) * 0.16f;

                // Subtle cardinal crosshairs near outer edge
                bool onAxis = (MathF.Abs(dx) < 0.015f || MathF.Abs(dy) < 0.015f) && dist > 0.82f && dist < 0.94f;
                if (onAxis) grid = MathF.Max(grid, 0.38f);

                // Sleek outer metallic bezel ring
                float bezel = Math.Clamp(1f - MathF.Abs(dist - 0.965f) * 42f, 0f, 1f);
                float innerHighlight = Math.Clamp(1f - MathF.Abs(dist - 0.935f) * 75f, 0f, 1f) * 0.25f;

                r = MathHelper.Lerp(r, 148f, grid);
                g = MathHelper.Lerp(g, 162f, grid);
                b = MathHelper.Lerp(b, 195f, grid);

                if (bezel > 0.01f)
                {
                    // Subtle top-to-bottom metallic sheen on rim
                    float sheen = MathHelper.Lerp(1.18f, 0.72f, (dy + 1f) * 0.5f);
                    r = MathHelper.Lerp(r, 132f * sheen, bezel);
                    g = MathHelper.Lerp(g, 140f * sheen, bezel);
                    b = MathHelper.Lerp(b, 164f * sheen, bezel);
                    a = MathHelper.Lerp(a, 0.96f, bezel);
                }

                r += innerHighlight * 120f;
                g += innerHighlight * 128f;
                b += innerHighlight * 150f;

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f),
                    (byte)Math.Clamp(a * outerAA * 255f, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates crisp anti-aliased white SDF skill icons for the modern action bar.
    /// </summary>
    public static Texture2D CreateSkillIcon(GraphicsDevice device, SkillIconKind kind, int size = 64)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Normalized [-1, 1] coordinates
                float u = ((x + 0.5f) / size) * 2f - 1f;
                float v = ((y + 0.5f) / size) * 2f - 1f;
                float alpha = EvaluateSkillIconAlpha(kind, u, v, 2.2f / size);
                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(Math.Clamp(alpha, 0f, 1f) * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    private static float EvaluateSkillIconAlpha(SkillIconKind kind, float u, float v, float aa)
    {
        static float Smooth(float d, float aa) => Math.Clamp(0.5f - d / aa, 0f, 1f);

        static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Math.Clamp(Vector2.Dot(pa, ba) / MathF.Max(Vector2.Dot(ba, ba), 1e-6f), 0f, 1f);
            return (pa - ba * h).Length() - r;
        }

        var p = new Vector2(u, v);

        switch (kind)
        {
            case SkillIconKind.Lightning:
            {
                float bolt = MathF.Min(
                    Seg(p, new Vector2(0.24f, -0.70f), new Vector2(-0.24f, 0.04f), 0.11f),
                    MathF.Min(
                        Seg(p, new Vector2(-0.24f, 0.04f), new Vector2(0.18f, -0.04f), 0.10f),
                        Seg(p, new Vector2(0.18f, -0.04f), new Vector2(-0.22f, 0.70f), 0.08f)));
                return Smooth(bolt, aa);
            }

            case SkillIconKind.Aegis:
            {
                // A kite shield outline with a central boss
                float top = -v - 0.62f;
                float sides = MathF.Abs(u) - (v < -0.05f ? 0.58f : 0.58f * MathF.Max(0f, 1f - (v + 0.05f) / 0.80f));
                float shield = MathF.Max(top, MathF.Max(sides, v - 0.72f));
                float ring = MathF.Abs(shield + 0.07f) - 0.065f;
                float boss = (p - new Vector2(0f, -0.14f)).Length() - 0.17f;
                return Smooth(MathF.Min(ring, boss), aa);
            }

            case SkillIconKind.Wrath:
            {
                // A tongue of flame with a hollow heart
                float body = (p - new Vector2(0f, 0.20f)).Length() - 0.46f;
                float tip = Seg(p, new Vector2(0.02f, 0.05f), new Vector2(0.14f, -0.68f), 0.06f);
                float left = Seg(p, new Vector2(-0.24f, 0.10f), new Vector2(-0.42f, -0.38f), 0.06f);
                float right = Seg(p, new Vector2(0.26f, 0.12f), new Vector2(0.48f, -0.26f), 0.05f);
                float flame = MathF.Min(body, MathF.Min(tip, MathF.Min(left, right)));
                float heart = (p - new Vector2(0.02f, 0.32f)).Length() - 0.19f;
                return Smooth(MathF.Max(flame, -heart), aa);
            }

            case SkillIconKind.Cleave:
            {
                // Sweeping crescent slash + diagonal blade handle
                float outer = (p - new Vector2(0.08f, 0.14f)).Length() - 0.72f;
                float inner = (p - new Vector2(-0.12f, 0.30f)).Length() - 0.62f;
                float crescent = MathF.Max(outer, -inner);
                float clip = -(u * 0.45f - v * 0.88f + 0.18f);
                float slash = MathF.Max(crescent, clip);
                float hilt = Seg(p, new Vector2(-0.56f, 0.56f), new Vector2(-0.18f, 0.18f), 0.065f);
                float guard = Seg(p, new Vector2(-0.44f, 0.24f), new Vector2(-0.20f, 0.48f), 0.045f);
                return Smooth(MathF.Min(slash, MathF.Min(hilt, guard)), aa);
            }

            case SkillIconKind.Whirlwind:
            {
                // Dual swirling vortex arcs around a core
                float r = p.Length();
                float ang = MathF.Atan2(v, u);
                float d = 1f;
                for (int arm = 0; arm < 2; arm++)
                {
                    float baseAng = ang + arm * MathF.PI;
                    float spiralR = 0.20f + (((baseAng + MathF.PI * 2f) % (MathF.PI * 2f)) / (MathF.PI * 2f)) * 0.56f;
                    float ring = MathF.Abs(r - spiralR) - 0.068f;
                    if (r > 0.14f && r < 0.78f)
                    {
                        d = MathF.Min(d, ring);
                    }
                }
                float core = r - 0.15f;
                return Smooth(MathF.Min(d, core), aa);
            }

            case SkillIconKind.Meteor:
            {
                // Blazing comet head at bottom-left + 3 diagonal fiery tail streaks toward top-right
                float core = (p - new Vector2(-0.22f, 0.24f)).Length() - 0.30f;
                float tail1 = Seg(p, new Vector2(-0.12f, 0.14f), new Vector2(0.58f, -0.56f), 0.085f);
                float tail2 = Seg(p, new Vector2(-0.34f, -0.02f), new Vector2(0.28f, -0.64f), 0.055f);
                float tail3 = Seg(p, new Vector2(0.06f, 0.36f), new Vector2(0.64f, -0.22f), 0.055f);
                return Smooth(MathF.Min(MathF.Min(core, tail1), MathF.Min(tail2, tail3)), aa);
            }

            case SkillIconKind.FrostNova:
            {
                // 6-point crystalline snowflake star
                float d = 1f;
                for (int i = 0; i < 3; i++)
                {
                    float a = i * (MathF.PI / 3f) + MathF.PI / 6f;
                    Vector2 dir = new(MathF.Cos(a), MathF.Sin(a));
                    Vector2 perp = new(-dir.Y, dir.X);
                    d = MathF.Min(d, Seg(p, -dir * 0.68f, dir * 0.68f, 0.055f));
                    // Crystal barbs near tips
                    foreach (float sign in new[] { -1f, 1f })
                    {
                        Vector2 tip = dir * (0.42f * sign);
                        d = MathF.Min(d, Seg(p, tip, tip + (dir * sign + perp * 0.85f) * 0.18f, 0.042f));
                        d = MathF.Min(d, Seg(p, tip, tip + (dir * sign - perp * 0.85f) * 0.18f, 0.042f));
                    }
                }
                float hexCore = p.Length() - 0.16f;
                return Smooth(MathF.Min(d, hexCore), aa);
            }

            case SkillIconKind.Dash:
            {
                // Double forward motion chevrons + trailing speed line
                float c1Top = Seg(p, new Vector2(-0.08f, -0.44f), new Vector2(0.38f, 0f), 0.075f);
                float c1Bot = Seg(p, new Vector2(-0.08f, 0.44f), new Vector2(0.38f, 0f), 0.075f);
                float c2Top = Seg(p, new Vector2(-0.48f, -0.36f), new Vector2(-0.08f, 0f), 0.062f);
                float c2Bot = Seg(p, new Vector2(-0.48f, 0.36f), new Vector2(-0.08f, 0f), 0.062f);
                float streak = Seg(p, new Vector2(-0.68f, 0f), new Vector2(-0.24f, 0f), 0.045f);
                return Smooth(MathF.Min(MathF.Min(c1Top, c1Bot), MathF.Min(MathF.Min(c2Top, c2Bot), streak)), aa);
            }

            case SkillIconKind.Potion:
            {
                // Rounded ruby flask body + neck + rim + cork
                float bulb = (p - new Vector2(0f, 0.22f)).Length() - 0.42f;
                float neck = Seg(p, new Vector2(0f, -0.18f), new Vector2(0f, -0.44f), 0.13f);
                float lip = Seg(p, new Vector2(-0.18f, -0.46f), new Vector2(0.18f, -0.46f), 0.055f);
                float cork = Seg(p, new Vector2(0f, -0.58f), new Vector2(0f, -0.62f), 0.095f);
                float flask = MathF.Min(MathF.Min(bulb, neck), MathF.Min(lip, cork));
                // Small crescent shine cutout inside bulb for glass readability
                float shine = (p - new Vector2(-0.16f, 0.16f)).Length() - 0.08f;
                return Smooth(MathF.Max(flask, -shine), aa);
            }

            default:
                return 0f;
        }
    }

    private static float Hash2D(int x, int y)
    {
        int n = x * 374761393 + y * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
    }

    private static float ValueNoise(float x, float y)
    {
        int x0 = (int)MathF.Floor(x);
        int y0 = (int)MathF.Floor(y);
        float tx = x - x0;
        float ty = y - y0;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);

        float v00 = Hash2D(x0, y0);
        float v10 = Hash2D(x0 + 1, y0);
        float v01 = Hash2D(x0, y0 + 1);
        float v11 = Hash2D(x0 + 1, y0 + 1);

        float a = MathHelper.Lerp(v00, v10, tx);
        float b = MathHelper.Lerp(v01, v11, tx);
        return MathHelper.Lerp(a, b, ty);
    }

    private static float PeriodicNoise(float x, float y, int period)
    {
        int x0 = (int)MathF.Floor(x);
        int y0 = (int)MathF.Floor(y);
        float tx = x - x0;
        float ty = y - y0;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);

        int p = Math.Max(1, period);
        int ix0 = ((x0 % p) + p) % p;
        int iy0 = ((y0 % p) + p) % p;
        int ix1 = (ix0 + 1) % p;
        int iy1 = (iy0 + 1) % p;

        float v00 = Hash2D(ix0, iy0);
        float v10 = Hash2D(ix1, iy0);
        float v01 = Hash2D(ix0, iy1);
        float v11 = Hash2D(ix1, iy1);

        float a = MathHelper.Lerp(v00, v10, tx);
        float b = MathHelper.Lerp(v01, v11, tx);
        return MathHelper.Lerp(a, b, ty);
    }
}
