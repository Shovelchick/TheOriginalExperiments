using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aetherfall.Client.Gfx;

/// <summary>
/// Fancy title screen. It starts from Aetherfall's citadel painting and shows what happened next: the moon is
/// gathering itself inside the broken armillary, and something in it is waking up.
/// </summary>
internal sealed class TitleScene : IDisposable
{
    private readonly Gx _d;
    private readonly Texture2D? _painting;
    private readonly Texture2D _moon, _cracks, _fog, _eye;
    private readonly Texture2D[] _rocks;
    private const int MoonSize = 256;
    private static readonly Vector2 Hub = new(1236, 232);
    private static readonly Color Rift = new(120, 240, 230), Waking = new(235, 90, 215);

    public TitleScene(Gx d)
    {
        _d = d;
        _painting = FancyVisual.LoadTexture(d.Device, "menu.png");
        (_moon, _cracks) = BuildMoon(d.Device);
        _fog = BuildFog(d.Device);
        _eye = BuildEye(d.Device);
        _rocks = [BuildRock(d.Device, 3), BuildRock(d.Device, 17), BuildRock(d.Device, 41)];
    }

    private static float Noise(float x, float y)
    {
        static float Hash(int x, int y) { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xFFFF) / 65535f; }
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        return MathHelper.Lerp(MathHelper.Lerp(Hash(xi, yi), Hash(xi + 1, yi), fx), MathHelper.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), fx), fy);
    }

    private static float Fbm(float x, float y) => Noise(x, y) * 0.5f + Noise(x * 2.1f, y * 2.1f) * 0.25f + Noise(x * 4.3f, y * 4.3f) * 0.15f + Noise(x * 9, y * 9) * 0.1f;

    private static (Texture2D, Texture2D) BuildMoon(GraphicsDevice device)
    {
        var surface = new Color[MoonSize * MoonSize];
        var cracks = new Color[MoonSize * MoonSize];
        for (int y = 0; y < MoonSize; y++)
            for (int x = 0; x < MoonSize; x++)
            {
                float u = (x + 0.5f) / MoonSize * 2 - 1, v = (y + 0.5f) / MoonSize * 2 - 1;
                float r = MathF.Sqrt(u * u + v * v);
                float cover = Math.Clamp((0.97f - r) * MoonSize / 3, 0, 1);
                if (cover <= 0) continue;
                float z = MathF.Sqrt(MathF.Max(0, 1 - u * u - v * v));
                float light = Math.Clamp(-u * 0.55f - v * 0.45f + z * 0.55f, 0.06f, 1);
                // Craters tilt the light: a dark bowl with a bright far lip.
                float relief = 0;
                foreach (var (cu, cv, cr) in Craters)
                {
                    float du = u - cu, dv = v - cv, q = MathF.Sqrt(du * du + dv * dv) / cr;
                    if (q < 1) relief += (du + dv) / cr * 0.22f - 0.07f;
                    else if (q < 1.3f) relief += (1.3f - q) / 0.3f * -(du + dv) / cr * 0.14f;
                }
                float n = Fbm(u * 4 + 11, v * 4 + 3), grain = Fbm(u * 14 + 2, v * 14 + 7);
                var rock = Vector3.Lerp(new Vector3(0.16f, 0.17f, 0.25f), new Vector3(0.74f, 0.75f, 0.78f), Math.Clamp((n - 0.5f) * 1.7f + 0.5f, 0, 1));
                rock *= (0.82f + 0.36f * grain) * Math.Clamp(light + relief, 0.05f, 1);
                // A cold rim from the rift behind it.
                rock += new Vector3(0.18f, 0.55f, 0.58f) * (MathF.Pow(r, 6) * Math.Clamp(0.35f - u * 0.3f + v * 0.3f, 0, 1));
                surface[y * MoonSize + x] = new Color(rock) * cover;
            }
        PaintCracks(surface, cracks);
        var a = new Texture2D(device, MoonSize, MoonSize); a.SetData(surface);
        var b = new Texture2D(device, MoonSize, MoonSize); b.SetData(cracks);
        return (a, b);
    }

    /// <summary>Jagged seams walking outwards from the middle, forking as they go.</summary>
    private static void PaintCracks(Color[] surface, Color[] cracks)
    {
        var rnd = new Random(12);
        var glow = new float[cracks.Length];
        const float middle = MoonSize / 2f;

        void Walk(Vector2 at, float heading, int steps, float width)
        {
            for (int i = 0; i < steps; i++)
            {
                float a = heading + (rnd.NextSingle() - 0.5f) * 1.5f;
                var next = at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 13;
                for (int k = 0; k <= 13; k++)
                {
                    var p = Vector2.Lerp(at, next, k / 13f);
                    float thick = width * (1 - (i + k / 13f) / steps) + 0.6f;
                    for (int y = (int)(p.Y - thick - 2); y <= p.Y + thick + 2; y++)
                        for (int x = (int)(p.X - thick - 2); x <= p.X + thick + 2; x++)
                        {
                            if (x < 0 || y < 0 || x >= MoonSize || y >= MoonSize) continue;
                            float value = Math.Clamp(1 - (Vector2.Distance(p, new Vector2(x, y)) - thick * 0.5f) / 2f, 0, 1);
                            glow[y * MoonSize + x] = MathF.Max(glow[y * MoonSize + x], value);
                        }
                }
                at = next;
                if (width > 1.2f && i > 0 && rnd.Next(4) == 0) Walk(at, a + (rnd.Next(2) == 0 ? 0.9f : -0.9f), (steps - i) / 2 + 1, width * 0.55f);
            }
        }

        for (int i = 0; i < 7; i++)
        {
            float a = i * MathF.Tau / 7 + 0.4f;
            Walk(new Vector2(middle) + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 30, a, 7, 2.6f);
        }
        for (int i = 0; i < glow.Length; i++)
        {
            if (surface[i].A == 0 || glow[i] <= 0) continue;
            float cover = surface[i].A / 255f;
            cracks[i] = Color.White * (glow[i] * cover);
        }
    }

    private static readonly (float u, float v, float r)[] Craters =
        [(-0.42f, -0.36f, 0.2f), (0.38f, -0.5f, 0.12f), (-0.55f, 0.26f, 0.13f), (0.5f, 0.36f, 0.24f), (-0.1f, 0.6f, 0.15f),
         (0.12f, -0.68f, 0.09f), (0.68f, -0.1f, 0.1f), (-0.24f, 0.3f, 0.07f), (-0.7f, -0.08f, 0.07f), (0.14f, 0.42f, 0.06f)];

    /// <summary>An almond iris with a vertical slit, lit from inside.</summary>
    private static Texture2D BuildEye(GraphicsDevice device)
    {
        const int w = 192, h = 96;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2 - 1, v = (y + 0.5f) / h * 2 - 1;
                float lid = MathF.Pow(MathF.Max(0, 1 - u * u), 1.25f) * 0.86f;
                float cover = Math.Clamp((lid - MathF.Abs(v)) * 22, 0, 1);
                if (cover <= 0) continue;
                float iris = MathF.Sqrt(u * u * 4 + v * v), streak = Fbm(MathF.Atan2(v, u * 2) * 9 + 20, iris * 2);
                var c = Vector3.Lerp(new Vector3(1f, 0.88f, 0.66f), new Vector3(0.86f, 0.2f, 0.78f), Math.Clamp(iris * 1.25f - 0.1f + (streak - 0.5f) * 0.9f, 0, 1));
                c = Vector3.Lerp(c, new Vector3(0.2f, 0.02f, 0.24f), Math.Clamp((iris - 0.75f) * 1.6f, 0, 1));
                float slit = 0.1f * MathF.Max(0, 1 - v * v / 0.62f);
                c = Vector3.Lerp(c, new Vector3(0.05f, 0, 0.09f), Math.Clamp((slit - MathF.Abs(u)) * 60, 0, 1));
                px[y * w + x] = new Color(c) * cover;
            }
        var t = new Texture2D(device, w, h); t.SetData(px);
        return t;
    }

    /// <summary>A jagged lit boulder.</summary>
    private static Texture2D BuildRock(GraphicsDevice device, int seed)
    {
        const int n = 64;
        var rnd = new Random(seed);
        var radius = new float[9];
        for (int i = 0; i < radius.Length; i++) radius[i] = 0.55f + rnd.NextSingle() * 0.42f;
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1;
                float angle = (MathF.Atan2(v, u) + MathF.PI) / MathF.Tau * radius.Length;
                int k = (int)angle % radius.Length;
                float edge = MathHelper.Lerp(radius[k], radius[(k + 1) % radius.Length], angle - (int)angle);
                float cover = Math.Clamp((edge - MathF.Sqrt(u * u + v * v)) * 24, 0, 1);
                if (cover <= 0) continue;
                // Flat facets read as broken stone.
                float facet = Noise(u * 2.2f + seed, v * 2.2f);
                float light = Math.Clamp(0.5f - (u + v) * 0.42f + (facet - 0.5f) * 0.9f, 0.12f, 1);
                var c = Vector3.Lerp(new Vector3(0.09f, 0.09f, 0.15f), new Vector3(0.66f, 0.63f, 0.68f), light);
                px[y * n + x] = new Color(c) * cover;
            }
        var t = new Texture2D(device, n, n); t.SetData(px);
        return t;
    }

    private static Texture2D BuildFog(GraphicsDevice device)
    {
        const int w = 512, h = 128;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = x / (float)w * MathF.Tau, v = y / (float)h;
                float n = Fbm(MathF.Cos(a) * 3 + v * 3, MathF.Sin(a) * 3 + v * 5);
                float alpha = MathF.Sin(v * MathF.PI) * Math.Clamp((n - 0.35f) * 2.2f, 0, 1);
                px[y * w + x] = Color.White * alpha;
            }
        var t = new Texture2D(device, w, h); t.SetData(px);
        return t;
    }

    public void Draw(Vector2 mouse)
    {
        var d = _d;
        float t = d.Time;
        var screen = new Rectangle(0, 0, App.VW, App.VH);
        d.Rect(screen, new Color(6, 12, 19));
        // Slow parallax so the citadel has depth.
        var drift = new Vector2(MathF.Sin(t * 0.11f) * 9, MathF.Cos(t * 0.09f) * 5) - (mouse - new Vector2(800, 450)) * 0.008f;
        var view = new Rectangle((int)(-24 + drift.X), (int)(-14 + drift.Y), App.VW + 48, App.VH + 28);
        if (_painting is not null) d.Sb.Draw(_painting, view, new Color(225, 225, 240));
        var hub = Hub + drift;

        // Lightning, rarely.
        float strike = t % 11.3f;
        if (strike < 0.35f)
        {
            float a = (1 - strike / 0.35f) * (((int)(strike * 30)) % 2 == 0 ? 1 : 0.3f);
            d.Rect(screen, new Color(150, 190, 255) * (0.11f * a));
            var p = new Vector2(700 + (int)(t / 11.3f) % 4 * 230, 0) + drift;
            var rnd = new Random((int)(t / 11.3f));
            for (int i = 0; i < 9; i++)
            {
                var next = p + new Vector2(rnd.Next(-45, 46), rnd.Next(20, 48));
                d.Line(p, next, 2, Color.White * a);
                d.GlowAt(next, 34, new Color(160, 200, 255) * (0.6f * a));
                p = next;
            }
        }

        // Fragments orbiting behind the moon.
        Fragments(hub, t, behind: true);
        // The moon, knitting itself back together.
        float breathe = 0.5f + 0.5f * MathF.Sin(t * 0.9f);
        d.GlowAt(hub, 250, Rift * (0.16f + 0.1f * breathe));
        d.GlowAt(hub, 170, Waking * (0.12f + 0.14f * breathe));
        float size = 224 + breathe * 6;
        var origin = new Vector2(MoonSize / 2f);
        float spin = t * 0.025f;
        d.Sb.Draw(_moon, hub, null, Color.White, spin, origin, size / MoonSize, SpriteEffects.None, 0);
        var crackColor = Color.Lerp(Rift, Waking, 0.5f + 0.5f * MathF.Sin(t * 0.6f));
        d.Sb.Draw(_cracks, hub, null, crackColor * (0.55f + 0.45f * breathe), spin, origin, size / MoonSize, SpriteEffects.None, 0);
        Eye(hub, t);
        // Rune rings turning around it.
        RuneRing(hub, 142, 0.14f, 36, new Color(235, 200, 130) * 0.65f, t);
        RuneRing(hub, 172, -0.09f, 24, Rift * 0.4f, t);
        Fragments(hub, t, behind: false);

        // Light pouring down the rift and out of the gate.
        for (int i = 0; i < 26; i++)
        {
            float k = (t * 0.16f + i / 26f) % 1;
            var p = new Vector2(1150 - k * 110 + MathF.Sin(i * 2.7f) * 26, -20 + k * 230) + drift;
            d.GlowAt(p, 9 + i % 4 * 4, Rift * (0.5f * MathF.Sin(k * MathF.PI)));
        }
        var gate = new Vector2(1186, 480) + drift;
        d.GlowAt(gate, 90 + breathe * 22, Rift * 0.3f);
        // Falling water.
        foreach (var (at, height) in new[] { (new Vector2(908, 592), 90f), (new Vector2(588, 660), 130f) })
            for (int i = 0; i < 18; i++)
            {
                float k = (t * 0.8f + i * 0.137f) % 1;
                var p = at + drift + new Vector2(i % 5 * 5 - 10, k * height);
                d.Line(p, p + new Vector2(0, 9), 1.5f, new Color(190, 250, 250) * (0.45f * MathF.Sin(k * MathF.PI)));
            }
        // Splinters still falling.
        for (int i = 0; i < 9; i++)
        {
            float period = 4.5f + i % 4;
            float k = (t + i * 1.73f) / period % 1;
            var start = new Vector2(620 + i * 131 % 960, -60);
            var p = start + new Vector2(-190, 760) * k + drift;
            var col = i % 3 == 0 ? Waking : i % 3 == 1 ? Rift : new Color(255, 190, 120);
            float fade = MathF.Sin(k * MathF.PI);
            d.Line(p, p + new Vector2(16, -64), 2, col * (0.45f * fade));
            d.GlowAt(p, 20, col * (0.7f * fade));
            d.Dia(p, 9 + i % 3 * 3, t * 2 + i, Color.White * (0.8f * fade));
        }
        // Drifting fog in two layers.
        Fog(560, 230, t * 13, new Color(120, 170, 190) * 0.22f);
        Fog(690, 260, -t * 8, new Color(90, 110, 150) * 0.3f);
        // Embers.
        for (int i = 0; i < 60; i++)
        {
            float speed = 14 + i % 5 * 7;
            float x = (i * 173 + t * speed * 0.6f) % 1100 + 500;
            float y = App.VH - (i * 127 + t * speed) % App.VH;
            float pulse = 0.2f + 0.14f * MathF.Sin(i * 2.1f + t * 1.6f);
            var color = i % 3 == 0 ? Rift : i % 7 == 0 ? Waking : new Color(225, 187, 122);
            d.GlowAt(new Vector2(x, y), 6 + i % 4 * 2, color * pulse);
            d.Disc(new Vector2(x, y), 1.4f, color * (pulse * 2.2f));
        }
        // Readable space for the menu.
        for (int i = 0; i < 70; i++)
            d.Rect(new Rectangle(i * 12, 0, 12, App.VH), new Color(5, 9, 16) * (0.9f * MathF.Pow(1 - i / 70f, 1.3f)));
        d.Shade(new Rectangle(0, 700, App.VW, 200), new Color(4, 8, 14) * 0.85f);
    }

    /// <summary>A slit pupil that opens in the moon now and then.</summary>
    private void Eye(Vector2 hub, float t)
    {
        float cycle = t % 9f;
        float open = cycle < 4 ? 0 : MathF.Min(1, MathF.Min((cycle - 4) / 1.2f, (9 - cycle) / 0.5f));
        if (open <= 0.02f) return;
        _d.GlowAt(hub, 90, Waking * (0.55f * open));
        _d.Sb.Draw(_eye, hub, null, Color.White * MathF.Min(1, open * 3), 0, new Vector2(96, 48), new Vector2(0.56f, 0.56f * open), SpriteEffects.None, 0);
        _d.GlowAt(hub, 26, new Color(255, 210, 170) * (0.3f * open));
    }

    private void RuneRing(Vector2 c, float radius, float speed, int marks, Color color, float t)
    {
        for (int i = 0; i < 96; i++)
        {
            float a = i * MathF.Tau / 96 + t * speed, b = a + MathF.Tau / 96;
            if (i % 16 < 13) _d.Line(c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius, c + new Vector2(MathF.Cos(b), MathF.Sin(b)) * radius, 1, color);
        }
        for (int i = 0; i < marks; i++)
        {
            float a = i * MathF.Tau / marks + t * speed;
            var p = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (radius + 8);
            if (i % 3 == 0) _d.Dia(p, 8, a, color);
            else _d.Line(p, p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (4 + i % 2 * 5), 1, color);
        }
    }

    private void Fragments(Vector2 hub, float t, bool behind)
    {
        for (int i = 0; i < 34; i++)
        {
            float a = i * 2.399f + t * (0.09f + i % 5 * 0.018f);
            float depth = MathF.Sin(a);
            if (behind != depth < 0) continue;
            float rx = 150 + i * 37 % 190, tilt = -0.22f;
            var flat = new Vector2(MathF.Cos(a) * rx, depth * rx * 0.34f);
            var p = hub + new Vector2(flat.X * MathF.Cos(tilt) - flat.Y * MathF.Sin(tilt), flat.X * MathF.Sin(tilt) + flat.Y * MathF.Cos(tilt));
            float s = (6 + i % 6 * 3) * (1 + depth * 0.35f);
            if (i % 4 == 0) _d.GlowAt(p, s * 2, (i % 8 == 0 ? Waking : Rift) * 0.45f);
            // Rocks sway rather than spin, so the light stays on the same side.
            _d.Sb.Draw(_rocks[i % 3], p, null, depth < 0 ? new Color(150, 160, 190) : Color.White, MathF.Sin(t * 0.5f + i) * 0.5f, new Vector2(32), s * 1.15f / 64f, SpriteEffects.None, 0);
        }
    }

    private void Fog(int y, int height, float scroll, Color color)
    {
        int shift = (int)(scroll % 1024 + 1024) % 1024;
        for (int x = -shift; x < App.VW; x += 1024)
            _d.Sb.Draw(_fog, new Rectangle(x, y, 1024, height), color);
    }

    public void Dispose()
    {
        _painting?.Dispose();
        _moon.Dispose(); _cracks.Dispose(); _fog.Dispose(); _eye.Dispose();
        foreach (var rock in _rocks) rock.Dispose();
    }
}
