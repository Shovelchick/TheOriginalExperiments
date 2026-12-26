using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshesII.Graphics;

/// <summary>
/// Modern anti-aliased procedural geometric sans-serif font rendered from a startup-baked
/// SDF glyph atlas, supporting smooth fractional scaling and proportional character widths
/// with zero MGCB / external font asset dependencies.
/// </summary>
public sealed class BitmapFont : IDisposable
{
    private const int CellW = 32;
    private const int CellH = 40;
    private const int AtlasCols = 16;

    // Reference metrics aligned with the original 5x7 scale convention (scale 2f ~= 14px cap height)
    private const float BaseGlyphHeight = 7.0f;
    private const float BaseLineAdvance = 9.4f;
    private const float BaseTracking = 0.85f;

    private readonly Texture2D _atlas;
    private readonly Dictionary<char, GlyphInfo> _glyphs = [];

    private readonly record struct GlyphInfo(Rectangle SourceRect, float AdvanceUnits);

    private readonly record struct StrokeSeg(float X0, float Y0, float X1, float Y1);
    private readonly record struct StrokeArc(float Cx, float Cy, float Rx, float Ry, float StartDeg, float EndDeg);
    private readonly record struct StrokeDot(float X, float Y, float R);

    private sealed class GlyphDef
    {
        public float WidthUnits { get; init; } = 4.9f;
        public StrokeSeg[] Segs { get; init; } = [];
        public StrokeArc[] Arcs { get; init; } = [];
        public StrokeDot[] Dots { get; init; } = [];
    }

    public BitmapFont(GraphicsDevice device)
    {
        var defs = BuildGlyphDefinitions();
        int count = defs.Count;
        int rows = (count + AtlasCols - 1) / AtlasCols;
        int atlasW = AtlasCols * CellW;
        int atlasH = rows * CellH;

        _atlas = new Texture2D(device, atlasW, atlasH);
        var pixels = new Color[atlasW * atlasH];

        int index = 0;
        foreach (var (ch, def) in defs)
        {
            int col = index % AtlasCols;
            int row = index / AtlasCols;
            int ox = col * CellW;
            int oy = row * CellH;

            RasterizeGlyph(pixels, atlasW, ox, oy, def);
            _glyphs[ch] = new GlyphInfo(new Rectangle(ox, oy, CellW, CellH), def.WidthUnits);
            index++;
        }

        _atlas.SetData(pixels);
    }

    public Vector2 Measure(string text, float scale = 2f)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Vector2.Zero;
        }

        float maxWidth = 0f;
        float currentWidth = 0f;
        int lines = 1;

        for (int i = 0; i < text.Length; i++)
        {
            char raw = text[i];
            if (raw == '\n')
            {
                maxWidth = MathF.Max(maxWidth, currentWidth);
                currentWidth = 0f;
                lines++;
                continue;
            }

            char c = char.ToUpperInvariant(raw);
            float adv = _glyphs.TryGetValue(c, out var g) ? g.AdvanceUnits : 3.2f;
            currentWidth += adv;
            if (i + 1 < text.Length && text[i + 1] != '\n')
            {
                currentWidth += BaseTracking;
            }
        }

        maxWidth = MathF.Max(maxWidth, currentWidth);
        float height = (lines - 1) * BaseLineAdvance + BaseGlyphHeight;
        return new Vector2(maxWidth * scale, height * scale);
    }

    public void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale = 2f, bool shadow = true)
    {
        if (string.IsNullOrEmpty(text) || color.A == 0)
        {
            return;
        }

        if (shadow)
        {
            float shadowOffset = MathF.Max(1f, scale * 0.65f);
            DrawRaw(spriteBatch, text, position + new Vector2(0f, shadowOffset), new Color(0, 0, 0, (int)(color.A * 0.68f)), scale);
        }

        DrawRaw(spriteBatch, text, position, color, scale);
    }

    public void DrawCentered(SpriteBatch spriteBatch, string text, Vector2 center, Color color, float scale = 2f, bool shadow = true)
    {
        Vector2 size = Measure(text, scale);
        Draw(
            spriteBatch,
            text,
            new Vector2(MathF.Round(center.X - size.X * 0.5f), MathF.Round(center.Y - size.Y * 0.5f)),
            color,
            scale,
            shadow);
    }

    private void DrawRaw(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale)
    {
        float cursorX = position.X;
        float cursorY = position.Y;
        float startX = position.X;

        // Map the normalized glyph height (inner 0.12..0.88 of CellH) to BaseGlyphHeight * scale
        float drawScale = (BaseGlyphHeight * scale) / (CellH * 0.72f);
        float yPadOffset = CellH * 0.14f * drawScale;

        for (int i = 0; i < text.Length; i++)
        {
            char raw = text[i];
            if (raw == '\n')
            {
                cursorX = startX;
                cursorY += BaseLineAdvance * scale;
                continue;
            }

            char c = char.ToUpperInvariant(raw);
            if (!_glyphs.TryGetValue(c, out var g))
            {
                cursorX += (3.2f + BaseTracking) * scale;
                continue;
            }

            if (c != ' ')
            {
                // Center the glyph horizontally inside its proportional advance box
                float cellDrawW = CellW * drawScale;
                float glyphBoxW = g.AdvanceUnits * scale;
                float xOffset = (glyphBoxW - cellDrawW) * 0.5f;

                spriteBatch.Draw(
                    _atlas,
                    new Vector2(cursorX + xOffset, cursorY - yPadOffset),
                    g.SourceRect,
                    color,
                    0f,
                    Vector2.Zero,
                    drawScale,
                    SpriteEffects.None,
                    0f);
            }

            cursorX += (g.AdvanceUnits + BaseTracking) * scale;
        }
    }

    private static void RasterizeGlyph(Color[] pixels, int atlasW, int ox, int oy, GlyphDef def)
    {
        // Stroke radius in normalized [0..1] glyph space
        const float strokeRadius = 0.082f;
        const float aaWidth = 0.062f;

        for (int py = 0; py < CellH; py++)
        {
            // Map pixel into normalized glyph coordinates where [0..1]x[0..1] sits comfortably inside the cell
            float v = ((py + 0.5f) / CellH - 0.14f) / 0.72f;
            for (int px = 0; px < CellW; px++)
            {
                float u = ((px + 0.5f) / CellW - 0.16f) / 0.68f;
                var p = new Vector2(u, v);

                float d = 10f;

                foreach (var s in def.Segs)
                {
                    float sd = DistToSegment(p, new Vector2(s.X0, s.Y0), new Vector2(s.X1, s.Y1)) - strokeRadius;
                    if (sd < d) d = sd;
                }

                foreach (var a in def.Arcs)
                {
                    float ad = DistToArc(p, a) - strokeRadius;
                    if (ad < d) d = ad;
                }

                foreach (var dot in def.Dots)
                {
                    float dd = (p - new Vector2(dot.X, dot.Y)).Length() - dot.R;
                    if (dd < d) d = dd;
                }

                float alpha = Math.Clamp(0.5f - d / aaWidth, 0f, 1f);
                if (alpha > 0.004f)
                {
                    pixels[(oy + py) * atlasW + (ox + px)] = new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255f));
                }
            }
        }
    }

    private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Math.Clamp(Vector2.Dot(pa, ba) / MathF.Max(Vector2.Dot(ba, ba), 1e-6f), 0f, 1f);
        return (pa - ba * h).Length();
    }

    private static float DistToArc(Vector2 p, StrokeArc arc)
    {
        // Sample polyline along the elliptical arc for exact, artifact-free distance
        const int steps = 14;
        float startRad = MathHelper.ToRadians(arc.StartDeg);
        float endRad = MathHelper.ToRadians(arc.EndDeg);
        float minDist = 10f;

        Vector2 prev = new(arc.Cx + MathF.Cos(startRad) * arc.Rx, arc.Cy + MathF.Sin(startRad) * arc.Ry);
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            float ang = MathHelper.Lerp(startRad, endRad, t);
            Vector2 curr = new(arc.Cx + MathF.Cos(ang) * arc.Rx, arc.Cy + MathF.Sin(ang) * arc.Ry);
            float d = DistToSegment(p, prev, curr);
            if (d < minDist) minDist = d;
            prev = curr;
        }
        return minDist;
    }

    private static Dictionary<char, GlyphDef> BuildGlyphDefinitions()
    {
        static StrokeSeg S(float x0, float y0, float x1, float y1) => new(x0, y0, x1, y1);
        static StrokeArc A(float cx, float cy, float rx, float ry, float a0, float a1) => new(cx, cy, rx, ry, a0, a1);
        static StrokeDot D(float x, float y, float r = 0.095f) => new(x, y, r);

        return new Dictionary<char, GlyphDef>
        {
            [' '] = new() { WidthUnits = 2.8f },
            ['!'] = new() { WidthUnits = 2.0f, Segs = [S(0.5f, 0.05f, 0.5f, 0.68f)], Dots = [D(0.5f, 0.92f)] },
            ['%'] = new()
            {
                WidthUnits = 5.4f,
                Segs = [S(0.15f, 0.94f, 0.85f, 0.06f)],
                Arcs = [A(0.24f, 0.22f, 0.14f, 0.14f, 0f, 360f), A(0.76f, 0.78f, 0.14f, 0.14f, 0f, 360f)]
            },
            ['('] = new() { WidthUnits = 2.6f, Arcs = [A(0.85f, 0.50f, 0.45f, 0.52f, 125f, 235f)] },
            [')'] = new() { WidthUnits = 2.6f, Arcs = [A(0.15f, 0.50f, 0.45f, 0.52f, -55f, 55f)] },
            ['+'] = new() { WidthUnits = 4.4f, Segs = [S(0.15f, 0.50f, 0.85f, 0.50f), S(0.50f, 0.20f, 0.50f, 0.80f)] },
            [','] = new() { WidthUnits = 2.0f, Segs = [S(0.52f, 0.86f, 0.40f, 1.06f)], Dots = [D(0.52f, 0.86f, 0.085f)] },
            ['-'] = new() { WidthUnits = 3.6f, Segs = [S(0.20f, 0.50f, 0.80f, 0.50f)] },
            ['.'] = new() { WidthUnits = 2.0f, Dots = [D(0.50f, 0.91f)] },
            ['/'] = new() { WidthUnits = 3.6f, Segs = [S(0.22f, 0.96f, 0.78f, 0.04f)] },
            [':'] = new() { WidthUnits = 2.0f, Dots = [D(0.50f, 0.34f), D(0.50f, 0.78f)] },
            ['['] = new() { WidthUnits = 2.8f, Segs = [S(0.68f, 0.04f, 0.38f, 0.04f), S(0.38f, 0.04f, 0.38f, 0.96f), S(0.38f, 0.96f, 0.68f, 0.96f)] },
            [']'] = new() { WidthUnits = 2.8f, Segs = [S(0.32f, 0.04f, 0.62f, 0.04f), S(0.62f, 0.04f, 0.62f, 0.96f), S(0.62f, 0.96f, 0.32f, 0.96f)] },
            ['|'] = new() { WidthUnits = 2.0f, Segs = [S(0.50f, 0.02f, 0.50f, 0.98f)] },
            ['\''] = new() { WidthUnits = 1.8f, Segs = [S(0.50f, 0.04f, 0.48f, 0.28f)] },
            ['•'] = new() { WidthUnits = 2.8f, Dots = [D(0.50f, 0.52f, 0.14f)] },
            ['×'] = new() { WidthUnits = 4.2f, Segs = [S(0.22f, 0.28f, 0.78f, 0.78f), S(0.78f, 0.28f, 0.22f, 0.78f)] },
            ['#'] = new()
            {
                WidthUnits = 4.8f,
                Segs = [S(0.32f, 0.08f, 0.24f, 0.92f), S(0.76f, 0.08f, 0.68f, 0.92f), S(0.12f, 0.34f, 0.88f, 0.34f), S(0.10f, 0.66f, 0.86f, 0.66f)]
            },
            ['?'] = new()
            {
                WidthUnits = 4.4f,
                Arcs = [A(0.50f, 0.26f, 0.28f, 0.22f, 185f, 410f)],
                Segs = [S(0.70f, 0.42f, 0.50f, 0.56f), S(0.50f, 0.56f, 0.50f, 0.70f)],
                Dots = [D(0.50f, 0.92f)]
            },
            ['>'] = new() { WidthUnits = 3.8f, Segs = [S(0.24f, 0.22f, 0.76f, 0.50f), S(0.76f, 0.50f, 0.24f, 0.78f)] },
            ['&'] = new()
            {
                WidthUnits = 5.0f,
                Arcs = [A(0.45f, 0.24f, 0.18f, 0.18f, 130f, 440f), A(0.42f, 0.72f, 0.26f, 0.23f, 35f, 255f)],
                Segs = [S(0.32f, 0.38f, 0.82f, 0.92f), S(0.78f, 0.52f, 0.56f, 0.86f)]
            },
            ['_'] = new() { WidthUnits = 4.4f, Segs = [S(0.10f, 0.95f, 0.90f, 0.95f)] },

            // Digits 0-9
            ['0'] = new() { WidthUnits = 4.6f, Arcs = [A(0.50f, 0.50f, 0.34f, 0.45f, 0f, 360f)] },
            ['1'] = new() { WidthUnits = 3.2f, Segs = [S(0.30f, 0.22f, 0.52f, 0.06f), S(0.52f, 0.06f, 0.52f, 0.94f), S(0.28f, 0.94f, 0.76f, 0.94f)] },
            ['2'] = new()
            {
                WidthUnits = 4.6f,
                Arcs = [A(0.48f, 0.28f, 0.32f, 0.23f, 195f, 395f)],
                Segs = [S(0.76f, 0.40f, 0.16f, 0.94f), S(0.16f, 0.94f, 0.84f, 0.94f)]
            },
            ['3'] = new()
            {
                WidthUnits = 4.6f,
                Arcs = [A(0.48f, 0.27f, 0.30f, 0.22f, 200f, 450f), A(0.48f, 0.71f, 0.32f, 0.24f, -90f, 165f)]
            },
            ['4'] = new()
            {
                WidthUnits = 4.8f,
                Segs = [S(0.66f, 0.94f, 0.66f, 0.06f), S(0.66f, 0.06f, 0.14f, 0.66f), S(0.14f, 0.66f, 0.86f, 0.66f)]
            },
            ['5'] = new()
            {
                WidthUnits = 4.6f,
                Segs = [S(0.78f, 0.06f, 0.24f, 0.06f), S(0.24f, 0.06f, 0.20f, 0.46f), S(0.20f, 0.46f, 0.52f, 0.44f)],
                Arcs = [A(0.48f, 0.69f, 0.32f, 0.25f, -85f, 165f)]
            },
            ['6'] = new()
            {
                WidthUnits = 4.6f,
                Arcs = [A(0.52f, 0.50f, 0.34f, 0.45f, 130f, 320f), A(0.50f, 0.68f, 0.31f, 0.26f, 0f, 360f)]
            },
            ['7'] = new() { WidthUnits = 4.5f, Segs = [S(0.16f, 0.06f, 0.84f, 0.06f), S(0.84f, 0.06f, 0.38f, 0.94f)] },
            ['8'] = new()
            {
                WidthUnits = 4.6f,
                Arcs = [A(0.50f, 0.27f, 0.27f, 0.21f, 0f, 360f), A(0.50f, 0.71f, 0.32f, 0.24f, 0f, 360f)]
            },
            ['9'] = new()
            {
                WidthUnits = 4.6f,
                Arcs = [A(0.50f, 0.32f, 0.31f, 0.26f, 0f, 360f), A(0.48f, 0.50f, 0.34f, 0.45f, -50f, 140f)]
            },

            // Uppercase A-Z
            ['A'] = new() { WidthUnits = 5.0f, Segs = [S(0.12f, 0.94f, 0.50f, 0.06f), S(0.50f, 0.06f, 0.88f, 0.94f), S(0.25f, 0.66f, 0.75f, 0.66f)] },
            ['B'] = new()
            {
                WidthUnits = 4.8f,
                Segs = [S(0.20f, 0.06f, 0.20f, 0.94f), S(0.20f, 0.06f, 0.56f, 0.06f), S(0.20f, 0.48f, 0.58f, 0.48f), S(0.20f, 0.94f, 0.58f, 0.94f)],
                Arcs = [A(0.56f, 0.27f, 0.24f, 0.21f, -90f, 90f), A(0.58f, 0.71f, 0.26f, 0.23f, -90f, 90f)]
            },
            ['C'] = new() { WidthUnits = 4.8f, Arcs = [A(0.54f, 0.50f, 0.36f, 0.45f, 42f, 318f)] },
            ['D'] = new()
            {
                WidthUnits = 5.0f,
                Segs = [S(0.20f, 0.06f, 0.20f, 0.94f), S(0.20f, 0.06f, 0.46f, 0.06f), S(0.20f, 0.94f, 0.46f, 0.94f)],
                Arcs = [A(0.46f, 0.50f, 0.38f, 0.44f, -90f, 90f)]
            },
            ['E'] = new()
            {
                WidthUnits = 4.4f,
                Segs = [S(0.20f, 0.06f, 0.20f, 0.94f), S(0.20f, 0.06f, 0.82f, 0.06f), S(0.20f, 0.49f, 0.72f, 0.49f), S(0.20f, 0.94f, 0.82f, 0.94f)]
            },
            ['F'] = new()
            {
                WidthUnits = 4.2f,
                Segs = [S(0.20f, 0.06f, 0.20f, 0.94f), S(0.20f, 0.06f, 0.82f, 0.06f), S(0.20f, 0.49f, 0.72f, 0.49f)]
            },
            ['G'] = new()
            {
                WidthUnits = 5.0f,
                Arcs = [A(0.52f, 0.50f, 0.36f, 0.45f, 15f, 322f)],
                Segs = [S(0.54f, 0.54f, 0.86f, 0.54f), S(0.86f, 0.54f, 0.86f, 0.92f)]
            },
            ['H'] = new()
            {
                WidthUnits = 4.9f,
                Segs = [S(0.18f, 0.06f, 0.18f, 0.94f), S(0.82f, 0.06f, 0.82f, 0.94f), S(0.18f, 0.49f, 0.82f, 0.49f)]
            },
            ['I'] = new() { WidthUnits = 2.2f, Segs = [S(0.50f, 0.06f, 0.50f, 0.94f)] },
            ['J'] = new()
            {
                WidthUnits = 3.8f,
                Segs = [S(0.72f, 0.06f, 0.72f, 0.70f)],
                Arcs = [A(0.46f, 0.70f, 0.26f, 0.24f, 0f, 165f)]
            },
            ['K'] = new()
            {
                WidthUnits = 4.7f,
                Segs = [S(0.20f, 0.06f, 0.20f, 0.94f), S(0.82f, 0.06f, 0.22f, 0.54f), S(0.40f, 0.42f, 0.84f, 0.94f)]
            },
            ['L'] = new() { WidthUnits = 4.1f, Segs = [S(0.22f, 0.06f, 0.22f, 0.94f), S(0.22f, 0.94f, 0.82f, 0.94f)] },
            ['M'] = new()
            {
                WidthUnits = 5.8f,
                Segs = [S(0.12f, 0.94f, 0.12f, 0.06f), S(0.12f, 0.06f, 0.50f, 0.64f), S(0.50f, 0.64f, 0.88f, 0.06f), S(0.88f, 0.06f, 0.88f, 0.94f)]
            },
            ['N'] = new()
            {
                WidthUnits = 5.0f,
                Segs = [S(0.18f, 0.94f, 0.18f, 0.06f), S(0.18f, 0.06f, 0.82f, 0.94f), S(0.82f, 0.94f, 0.82f, 0.06f)]
            },
            ['O'] = new() { WidthUnits = 5.2f, Arcs = [A(0.50f, 0.50f, 0.37f, 0.45f, 0f, 360f)] },
            ['P'] = new()
            {
                WidthUnits = 4.6f,
                Segs = [S(0.20f, 0.06f, 0.20f, 0.94f), S(0.20f, 0.06f, 0.56f, 0.06f), S(0.20f, 0.54f, 0.56f, 0.54f)],
                Arcs = [A(0.56f, 0.30f, 0.26f, 0.24f, -90f, 90f)]
            },
            ['Q'] = new()
            {
                WidthUnits = 5.2f,
                Arcs = [A(0.50f, 0.48f, 0.36f, 0.43f, 0f, 360f)],
                Segs = [S(0.58f, 0.68f, 0.88f, 0.98f)]
            },
            ['R'] = new()
            {
                WidthUnits = 4.8f,
                Segs = [S(0.20f, 0.06f, 0.20f, 0.94f), S(0.20f, 0.06f, 0.56f, 0.06f), S(0.20f, 0.52f, 0.56f, 0.52f), S(0.54f, 0.52f, 0.84f, 0.94f)],
                Arcs = [A(0.56f, 0.29f, 0.25f, 0.23f, -90f, 90f)]
            },
            ['S'] = new()
            {
                WidthUnits = 4.6f,
                Arcs = [A(0.50f, 0.28f, 0.30f, 0.22f, 110f, 330f), A(0.50f, 0.71f, 0.32f, 0.23f, -75f, 155f)]
            },
            ['T'] = new() { WidthUnits = 4.5f, Segs = [S(0.12f, 0.06f, 0.88f, 0.06f), S(0.50f, 0.06f, 0.50f, 0.94f)] },
            ['U'] = new()
            {
                WidthUnits = 4.9f,
                Segs = [S(0.18f, 0.06f, 0.18f, 0.64f), S(0.82f, 0.06f, 0.82f, 0.64f)],
                Arcs = [A(0.50f, 0.64f, 0.32f, 0.30f, 0f, 180f)]
            },
            ['V'] = new() { WidthUnits = 4.9f, Segs = [S(0.14f, 0.06f, 0.50f, 0.94f), S(0.50f, 0.94f, 0.86f, 0.06f)] },
            ['W'] = new()
            {
                WidthUnits = 6.2f,
                Segs = [S(0.08f, 0.06f, 0.28f, 0.94f), S(0.28f, 0.94f, 0.50f, 0.34f), S(0.50f, 0.34f, 0.72f, 0.94f), S(0.72f, 0.94f, 0.92f, 0.06f)]
            },
            ['X'] = new() { WidthUnits = 4.7f, Segs = [S(0.16f, 0.06f, 0.84f, 0.94f), S(0.84f, 0.06f, 0.16f, 0.94f)] },
            ['Y'] = new() { WidthUnits = 4.7f, Segs = [S(0.14f, 0.06f, 0.50f, 0.52f), S(0.86f, 0.06f, 0.50f, 0.52f), S(0.50f, 0.52f, 0.50f, 0.94f)] },
            ['Z'] = new()
            {
                WidthUnits = 4.6f,
                Segs = [S(0.16f, 0.06f, 0.84f, 0.06f), S(0.84f, 0.06f, 0.16f, 0.94f), S(0.16f, 0.94f, 0.84f, 0.94f)]
            },
        };
    }

    public void Dispose()
    {
        _atlas.Dispose();
    }
}
