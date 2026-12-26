using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SurviveThis;

public sealed partial class World
{
    /// <summary>Draws the world; picks the Procedural or Fancy renderer from <see cref="Settings.Fancy"/>.</summary>
    public void Draw(SpriteBatch sb, PixelFont font)
    {
        if (Settings.Fancy) DrawFancy(sb, font);
        else DrawProcedural(sb, font);
    }

    public void DrawVignette(SpriteBatch sb)
    {
        if (!Settings.Fancy) { DrawVignetteProcedural(sb); return; }

        // Fog drifting at a parallax rate, then a cold vignette, damage pulse and screen flashes.
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        for (int i = 0; i < 12; i++)
        {
            float speed = 6f + (i % 5) * 5f;
            float px = Mod(i * 211f + Time * speed - Cam.X * (0.25f + 0.05f * (i % 3)), ViewW + 700f) - 350f;
            float py = Mod(i * 97f + 40f * MathF.Sin(Time * 0.15f + i) - Cam.Y * (0.25f + 0.04f * (i % 4)), ViewH + 500f) - 250f;
            float r = 230f + (i % 4) * 70f;
            sb.Glow(new Vector2(px, py), r, new Color(70, 88, 120) * 0.10f);
        }
        sb.Draw(Art.Vignette, new Rectangle(0, 0, ViewW, ViewH), new Color(200, 215, 255));
        if (P.Hp < P.MaxHp * 0.3f && !PlayerDead)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(Time * 6f);
            sb.Draw(Art.Vignette, new Rectangle(0, 0, ViewW, ViewH), new Color(255, 40, 40) * (0.45f * pulse));
        }
        sb.End();

        if (Flash > 0.01f)
        {
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive);
            sb.Rect(new Rectangle(0, 0, ViewW, ViewH), FlashColor * (Flash * 0.55f));
            sb.End();
        }
    }

    private static float Mod(float a, float m) => ((a % m) + m) % m;

    // ----------------------------------------------------------------- scene

    private void DrawFancy(SpriteBatch sb, PixelFont font)
    {
        int cx = (int)MathF.Round(Cam.X), cy = (int)MathF.Round(Cam.Y);
        var cam = Matrix.CreateTranslation(-cx, -cy, 0f);

        // Ground texture, tiled with wrapping.
        sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearWrap, null, null, null, cam);
        int sx = (int)Mod(cx, FancyArt.GroundSize), sy = (int)Mod(cy, FancyArt.GroundSize);
        sb.Draw(FancyArt.Ground, new Rectangle(cx, cy, ViewW, ViewH), new Rectangle(sx, sy, ViewW, ViewH), new Color(170, 175, 190));
        sb.End();

        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, cam);
        DrawProps(sb, cx, cy);
        foreach (var g in Gems) DrawGemFancy(sb, g);
        foreach (var e in Enemies) sb.SoftShadow(e.Pos + new Vector2(0, e.Radius * 0.8f), e.Radius * 1.5f, e.Radius * 0.7f, 0.6f);
        sb.SoftShadow(P.Pos + new Vector2(0, 14), 24f, 11f, 0.7f);
        // Painter's order: things lower on screen draw on top.
        foreach (var e in Enemies.OrderBy(x => x.Pos.Y)) DrawEnemyFancy(sb, e);
        DrawPlayerFancy(sb);
        foreach (var w in P.Weapons) w.DrawWorld(sb, this);
        foreach (var p in Particles)
            if (p.Kind == ParticleKind.Smoke)
            {
                float t = p.Life / p.MaxLife;
                sb.Glow(p.Pos, p.Size * (2.2f - t), p.Color * (0.5f * t));
            }
        sb.End();

        // Light pass.
        sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, null, null, null, cam);
        float flick = 0.92f + 0.08f * MathF.Sin(Time * 17f) * MathF.Sin(Time * 6.3f) + 0.04f * MathF.Sin(Time * 41f);
        sb.Glow(P.Pos, 380f * flick, new Color(130, 75, 28) * 0.7f);
        sb.Glow(P.Pos, 170f * flick, new Color(255, 170, 80) * 0.45f);
        sb.Glow(P.Pos, 60f, new Color(255, 220, 150) * 0.35f);
        sb.Glow(_lampPos, 46f * flick, new Color(255, 190, 90) * 0.7f);
        DrawPropGlows(sb, cx, cy);
        foreach (var g in Gems) DrawGemGlowFancy(sb, g);
        foreach (var e in Enemies) DrawEnemyGlowFancy(sb, e);
        foreach (var p in Projectiles) DrawProjectileFancy(sb, p);
        foreach (var w in P.Weapons) w.DrawGlow(sb, this);
        foreach (var s in Shocks)
        {
            float t = s.Age / s.Life;
            float r = s.MaxRadius * (1f - (1f - t) * (1f - t));
            float a = (1f - t);
            sb.Ring(s.Pos, r, s.Color * (a * 0.9f));
            sb.Ring(s.Pos, r * 0.94f, s.Color * (a * 0.4f));
            sb.Glow(s.Pos, r, s.Color * (a * 0.12f));
        }
        foreach (var p in Particles)
        {
            if (p.Kind == ParticleKind.Smoke) continue;
            float t = p.Life / p.MaxLife;
            if (p.Kind == ParticleKind.Spark)
            {
                Vector2 tail = p.Pos - p.Vel * 0.045f;
                sb.Line(tail, p.Pos, p.Size, p.Color * t);
                sb.Line(tail, p.Pos, p.Size * 0.4f, Color.White * t);
                sb.Glow(p.Pos, p.Size * 4f, p.Color * (t * 0.5f));
            }
            else sb.Glow(p.Pos, p.Size * 3f * (0.4f + t), p.Color * t);
        }
        foreach (var a in Ambient)
        {
            float t = a.Life / a.MaxLife;
            float fade = MathF.Min(1f, MathF.Min(t * 4f, (1f - t) * 4f));
            float tw = 0.6f + 0.4f * MathF.Sin(Time * 9f + a.MaxLife * 5f);
            sb.Glow(a.Pos, a.Size * 4f, a.Color * (fade * (a.Kind == ParticleKind.Spark ? tw : 0.35f)));
        }
        sb.End();

        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, cam);
        foreach (var e in Enemies) DrawEnemyBarFancy(sb, e);
        foreach (var t in Texts)
        {
            float a = Math.Min(1f, t.Life / t.MaxLife * 2f);
            font.DrawCentered(sb, t.Text, t.Pos, t.Scale, t.Color * a);
        }
        sb.End();
    }

    // ----------------------------------------------------------------- props

    private static uint H2(int x, int y, int salt)
    {
        uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)salt * 2246822519u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }

    private void DrawProps(SpriteBatch sb, int cx, int cy)
    {
        const int C = 128;
        int x0 = (int)MathF.Floor(cx / (float)C) - 1, y0 = (int)MathF.Floor(cy / (float)C) - 2;
        int x1 = x0 + ViewW / C + 3, y1 = y0 + ViewH / C + 5;
        for (int gy = y0; gy <= y1; gy++)
        {
            for (int gx = x0; gx <= x1; gx++)
            {
                uint h = H2(gx, gy, 5);
                var pos = new Vector2(gx * C + 14 + (h >> 8) % 100, gy * C + 14 + (h >> 16) % 100);
                switch (h % 44)
                {
                    case 0 or 1: Gravestone(sb, pos, h); break;
                    case 2 or 3 or 4 or 5: Rocks(sb, pos, h); break;
                    case 6 or 7: DeadTree(sb, pos, h); break;
                    case 8 or 9: Mushrooms(sb, pos, h, false); break;
                    case 10 or 11 or 12 or 13 or 14: Bones(sb, pos, h); break;
                    case 15 or 16 or 17 or 18 or 19 or 20: Tufts(sb, pos, h); break;
                }
            }
        }
    }

    private void DrawPropGlows(SpriteBatch sb, int cx, int cy)
    {
        const int C = 128;
        int x0 = (int)MathF.Floor(cx / (float)C) - 1, y0 = (int)MathF.Floor(cy / (float)C) - 2;
        int x1 = x0 + ViewW / C + 3, y1 = y0 + ViewH / C + 5;
        for (int gy = y0; gy <= y1; gy++)
            for (int gx = x0; gx <= x1; gx++)
            {
                uint h = H2(gx, gy, 5);
                if (h % 44 is 8 or 9)
                    Mushrooms(sb, new Vector2(gx * C + 14 + (h >> 8) % 100, gy * C + 14 + (h >> 16) % 100), h, true);
            }
    }

    private static void Gravestone(SpriteBatch sb, Vector2 p, uint h)
    {
        float w = 15f + h % 6, ht = 28f + h % 10;
        float lean = ((int)(h % 7) - 3) * 0.012f;
        sb.SoftShadow(p + new Vector2(4, 4), w * 1.5f, 7f, 0.55f);
        Color stone = new(104, 108, 118);
        for (int i = 0; i < (int)ht; i += 2)
        {
            float t = i / ht;
            float shade = 0.7f + 0.5f * (1f - t) * 0.5f + (h % 3) * 0.03f;
            sb.Rect(new Rectangle((int)(p.X - w + lean * i * 8), (int)(p.Y - i - 2), (int)(w * 2), 3), new Color((int)(stone.R * shade), (int)(stone.G * shade), (int)(stone.B * shade)));
        }
        sb.Ball(p + new Vector2(lean * ht * 8, -ht), w, w * 0.9f, new Color(150, 154, 166));
        sb.Ellipse(p + new Vector2(-w * 0.5f, -3), 9f, 4f, new Color(45, 80, 50) * 0.8f);
    }

    private static void Rocks(SpriteBatch sb, Vector2 p, uint h)
    {
        int n = 1 + (int)(h % 3);
        for (int i = 0; i < n; i++)
        {
            Vector2 q = p + new Vector2(i * 14 - 10, (i % 2) * 6 + (int)((h >> (i * 3)) % 5));
            float r = 9f + ((h >> (i * 4)) % 9);
            sb.SoftShadow(q + new Vector2(3, r * 0.5f), r * 1.6f, r * 0.6f, 0.5f);
            sb.Ball(q, r, r * 0.72f, new Color(86, 88, 96));
        }
    }

    private static void DeadTree(SpriteBatch sb, Vector2 p, uint h)
    {
        sb.SoftShadow(p + new Vector2(8, 4), 34f, 10f, 0.5f);
        Color bark = new(46, 36, 34), hi = new(86, 70, 62);
        float height = 70f + h % 30;
        Vector2 top = p + new Vector2(((int)(h % 9) - 4) * 2f, -height);
        sb.Line(p, top, 11f, bark);
        sb.Line(p + new Vector2(-2, 0), top + new Vector2(-2, 0), 3f, hi);
        for (int i = 0; i < 5; i++)
        {
            float t = 0.35f + i * 0.14f;
            Vector2 b = Vector2.Lerp(p, top, t);
            float dir = (i % 2 == 0 ? -1f : 1f) * (0.7f + ((h >> (i * 2)) % 5) * 0.12f);
            Vector2 end = b + new Vector2(dir * (26f - i * 3f), -12f - (h >> i) % 12);
            sb.Line(b, end, 5f - i * 0.6f, bark);
            sb.Line(end, end + new Vector2(dir * 10f, -9f), 2.5f, bark);
        }
    }

    private void Mushrooms(SpriteBatch sb, Vector2 p, uint h, bool glow)
    {
        for (int i = 0; i < 3; i++)
        {
            Vector2 q = p + new Vector2(i * 11 - 11, (i % 2) * 5);
            float r = 5f + ((h >> (i * 5)) % 4);
            float pulse = 0.75f + 0.25f * MathF.Sin(Time * 2.2f + i + h % 7);
            if (glow) { sb.Glow(q + new Vector2(0, -r), r * 5f, new Color(30, 150, 170) * (0.55f * pulse)); continue; }
            sb.Rect(new Rectangle((int)q.X - 1, (int)q.Y - (int)r, 3, (int)r), new Color(190, 200, 210));
            sb.Ball(q + new Vector2(0, -r), r * 1.3f, r * 0.8f, new Color(60, 190, 200));
        }
    }

    private static void Bones(SpriteBatch sb, Vector2 p, uint h)
    {
        float a = (h % 628) / 100f;
        Vector2 d = Vec.FromAngle(a) * 9f;
        sb.Line(p - d, p + d, 3f, new Color(190, 186, 170) * 0.8f);
        sb.Circle(p - d, 2.6f, new Color(200, 196, 180) * 0.85f);
        sb.Circle(p + d, 2.6f, new Color(200, 196, 180) * 0.85f);
        if (h % 3 == 0) sb.Ball(p + new Vector2(13, 5), 6f, new Color(196, 192, 176));
    }

    private static void Tufts(SpriteBatch sb, Vector2 p, uint h)
    {
        Color blade = new(34, 66, 48), tip = new(62, 108, 70);
        for (int i = 0; i < 5; i++)
        {
            float lean = ((int)((h >> (i * 3)) % 9) - 4) * 1.6f;
            float len = 8f + (h >> (i * 2)) % 8;
            Vector2 b = p + new Vector2(i * 3 - 6, (i % 2));
            sb.Line(b, b + new Vector2(lean, -len), 2f, blade);
            sb.Line(b + new Vector2(lean * 0.6f, -len * 0.6f), b + new Vector2(lean, -len), 1.2f, tip);
        }
    }

    // ------------------------------------------------------------------ gems

    private void DrawGemFancy(SpriteBatch sb, Gem g)
    {
        Vector2 p = g.Pos + new Vector2(0, MathF.Sin(g.Bob) * 2f);
        switch (g.Kind)
        {
            case GemKind.Xp:
                float s = g.Value > 6f ? 9f : g.Value > 2.5f ? 7f : 5.5f;
                sb.Ball(p, s * 0.85f, s * 1.15f, new Color(70, 230, 180), 1f, MathF.PI / 5f);
                break;
            case GemKind.Heart:
                sb.Ball(p + new Vector2(-4, -2), 5.5f, new Color(230, 50, 80));
                sb.Ball(p + new Vector2(4, -2), 5.5f, new Color(230, 50, 80));
                sb.Ball(p + new Vector2(0, 3), 6f, 7f, new Color(230, 50, 80));
                break;
            case GemKind.Cache:
                sb.SoftShadow(p + new Vector2(0, 11), 24f, 8f, 0.6f);
                for (int i = 0; i < 20; i += 2)
                {
                    float t = i / 20f;
                    sb.Rect(new Rectangle((int)p.X - 15, (int)p.Y - 11 + i, 30, 2), Color.Lerp(new Color(210, 150, 60), new Color(110, 70, 28), t));
                }
                sb.Ball(p + new Vector2(0, -10), 15f, 6f, new Color(215, 160, 70));
                sb.Rect(new Rectangle((int)p.X - 3, (int)p.Y - 6, 6, 9), new Color(255, 225, 120));
                sb.Rect(new Rectangle((int)p.X - 15, (int)p.Y - 3, 30, 2), new Color(70, 44, 20));
                break;
        }
    }

    private void DrawGemGlowFancy(SpriteBatch sb, Gem g)
    {
        Vector2 p = g.Pos + new Vector2(0, MathF.Sin(g.Bob) * 2f);
        Color c = g.Kind switch { GemKind.Xp => new Color(40, 190, 140), GemKind.Heart => new Color(200, 30, 60), _ => new Color(240, 180, 60) };
        sb.Glow(p, g.Kind == GemKind.Cache ? 60f : 22f, c * 0.8f);
        if (g.Kind == GemKind.Xp)
        {
            float tw = MathF.Abs(MathF.Sin(g.Bob * 0.9f));
            sb.Line(p + new Vector2(-8, 0), p + new Vector2(8, 0), 1.2f, Color.White * (0.7f * tw));
            sb.Line(p + new Vector2(0, -8), p + new Vector2(0, 8), 1.2f, Color.White * (0.7f * tw));
        }
    }

    // --------------------------------------------------------------- enemies

    private void DrawEnemyFancy(SpriteBatch sb, Enemy e)
    {
        Color Base(Color c) => e.Flash > 0f ? new Color(255, 250, 245) : e.Slow > 0f ? Color.Lerp(c, new Color(130, 200, 255), 0.55f) : c;
        Color body = Base(e.Def.Body);
        Color dark = Base(Color.Lerp(e.Def.Body, Color.Black, 0.45f));
        Vector2 dir = Vec.Dir(P.Pos - e.Pos);
        float bob = MathF.Sin(e.Anim * 8f);
        float r = e.Radius;
        Vector2 p = e.Pos;

        if (ReferenceEquals(e.Def, EnemyDefs.Moth))
        {
            float flap = 0.3f + 0.7f * MathF.Abs(MathF.Sin(e.Anim * 18f));
            sb.Ball(p + new Vector2(-r * 1.25f, -2), r * 1.5f * flap, r * 1.0f, Color.Lerp(body, new Color(200, 240, 255), 0.4f), 0.85f, -0.35f);
            sb.Ball(p + new Vector2(r * 1.25f, -2), r * 1.5f * flap, r * 1.0f, Color.Lerp(body, new Color(200, 240, 255), 0.4f), 0.85f, 0.35f);
            sb.Ball(p, r * 0.85f, r * 1.1f, body);
        }
        else if (ReferenceEquals(e.Def, EnemyDefs.Wraith))
        {
            for (int i = 4; i >= 1; i--)
                sb.Ball(p - dir * i * r * 0.5f + new Vector2(0, MathF.Sin(e.Anim * 6f + i) * 3f), r * (1f - i * 0.17f), body, 0.5f - i * 0.09f);
            sb.Ball(p, r, r * 1.1f, body, 0.95f);
        }
        else if (ReferenceEquals(e.Def, EnemyDefs.Brute))
        {
            sb.Ball(p + new Vector2(-r * 0.95f, -r * 0.15f), r * 0.55f, dark);
            sb.Ball(p + new Vector2(r * 0.95f, -r * 0.15f), r * 0.55f, dark);
            sb.Ball(p + new Vector2(-r * 0.5f, r * 0.8f), r * 0.4f, dark);
            sb.Ball(p + new Vector2(r * 0.5f, r * 0.8f), r * 0.4f, dark);
            sb.Ball(p, r, r * (1f + bob * 0.03f), body);
            sb.Line(p + new Vector2(-r * 0.3f, -r * 0.6f), p + new Vector2(r * 0.1f, -r * 0.1f), 2f, dark);
            sb.Line(p + new Vector2(r * 0.1f, -r * 0.1f), p + new Vector2(r * 0.4f, r * 0.2f), 2f, dark);
        }
        else if (e.IsBoss)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = e.Anim * 1.4f + i * MathHelper.PiOver2;
                sb.Ball(p + Vec.FromAngle(a) * (r + 26f) * new Vector2(1f, 0.55f), 8f, Base(new Color(180, 40, 90)));
            }
            for (int i = 0; i < 5; i++)
            {
                float a = -MathF.PI / 2f + (i - 2) * 0.42f;
                Vector2 b = p + Vec.FromAngle(a) * (r - 6f), tip = p + Vec.FromAngle(a) * (r + 20f + (i % 2 == 0 ? 10f : 0f));
                sb.Line(b, tip, 9f, new Color(150, 110, 30));
                sb.Line(b + new Vector2(-1.5f, 0), tip + new Vector2(-1f, 2), 3f, new Color(255, 225, 120));
            }
            sb.Ball(p, r, r * (1f + bob * 0.015f), body);
            sb.Ball(p + new Vector2(0, r * 0.5f), r * 0.7f, r * 0.4f, dark);
        }
        else if (ReferenceEquals(e.Def, EnemyDefs.Spitter))
        {
            sb.Ball(p, r, r * (1f + bob * 0.06f), body);
            sb.Ball(p + dir * r * 0.5f, r * 0.48f, new Color(35, 22, 20));
            sb.Ball(p + new Vector2(-r * 0.55f, r * 0.45f), r * 0.28f, dark);
        }
        else
        {
            // Crawler: stubby legs + shaded body.
            for (int i = 0; i < 3; i++)
            {
                float ph = MathF.Sin(e.Anim * 10f + i * 2.1f) * 3f;
                sb.Ball(p + new Vector2(-r * 0.95f, -r * 0.35f + i * r * 0.5f + ph * 0.3f), r * 0.28f, dark);
                sb.Ball(p + new Vector2(r * 0.95f, -r * 0.35f + i * r * 0.5f - ph * 0.3f), r * 0.28f, dark);
            }
            sb.Ball(p, r * (1f - bob * 0.04f), r * (1f + bob * 0.05f), body);
            sb.Ball(p + new Vector2(-r * 0.4f, r * 0.35f), r * 0.22f, dark);
        }

        // Eyes: dark socket, white of eye with highlight (glow added in light pass).
        Vector2 eye = dir * r * 0.18f + new Vector2(0, -r * 0.2f);
        float er = Math.Max(2.4f, r * 0.24f), sep = r * 0.4f;
        foreach (float sgn in new[] { -1f, 1f })
        {
            sb.Circle(p + eye + new Vector2(sgn * sep, 0), er * 1.35f, new Color(10, 6, 12));
            sb.Circle(p + eye + new Vector2(sgn * sep, 0), er, e.Def.Accent);
            sb.Circle(p + eye + new Vector2(sgn * sep - er * 0.25f, -er * 0.3f), er * 0.35f, Color.White);
        }
    }

    private void DrawEnemyGlowFancy(SpriteBatch sb, Enemy e)
    {
        float r = e.Radius;
        Vector2 dir = Vec.Dir(P.Pos - e.Pos);
        Vector2 eye = dir * r * 0.18f + new Vector2(0, -r * 0.2f);
        float sep = r * 0.4f;
        Color c = e.Def.Accent * 0.85f;
        sb.Glow(e.Pos + eye + new Vector2(-sep, 0), Math.Max(7f, r * 0.7f), c);
        sb.Glow(e.Pos + eye + new Vector2(sep, 0), Math.Max(7f, r * 0.7f), c);
        if (e.IsBoss)
        {
            float f = 0.8f + 0.2f * MathF.Sin(e.Anim * 9f);
            sb.Glow(e.Pos, r * 3.2f * f, new Color(140, 20, 60) * 0.7f);
            sb.Glow(e.Pos, r * 1.6f, new Color(255, 120, 40) * 0.25f);
            for (int i = 0; i < 4; i++)
                sb.Glow(e.Pos + Vec.FromAngle(e.Anim * 1.4f + i * MathHelper.PiOver2) * (r + 26f) * new Vector2(1f, 0.55f), 22f, new Color(255, 60, 110) * 0.8f);
        }
        if (ReferenceEquals(e.Def, EnemyDefs.Wraith)) sb.Glow(e.Pos, r * 2.4f, new Color(60, 100, 170) * 0.6f);
        if (ReferenceEquals(e.Def, EnemyDefs.Spitter)) sb.Glow(e.Pos + dir * r * 0.5f, r * 1.3f, new Color(120, 255, 70) * (0.3f + 0.3f * MathF.Max(0, MathF.Sin(e.ShotCd * 4f))));
        if (e.Flash > 0f) sb.Glow(e.Pos, r * 2.4f, Color.White * 0.5f);
    }

    private void DrawEnemyBarFancy(SpriteBatch sb, Enemy e)
    {
        if (e.Hp >= e.MaxHp || (e.Radius < 20f && !e.IsBoss)) return;
        int w = (int)(e.Radius * 2f);
        int x = (int)(e.Pos.X - w / 2f), y = (int)(e.Pos.Y - e.Radius - 14f);
        sb.Rect(new Rectangle(x - 1, y - 1, w + 2, 7), Color.Black * 0.75f);
        sb.Rect(new Rectangle(x, y, (int)(w * Math.Clamp(e.Hp / e.MaxHp, 0f, 1f)), 5), new Color(230, 60, 60));
        sb.Rect(new Rectangle(x, y, (int)(w * Math.Clamp(e.Hp / e.MaxHp, 0f, 1f)), 2), new Color(255, 140, 130));
    }

    // ---------------------------------------------------------------- player

    private void DrawPlayerFancy(SpriteBatch sb)
    {
        Vector2 p = P.Pos;
        bool blink = P.Invuln > 0f && ((int)(P.Invuln * 20f) % 2 == 0);
        float bob = P.Moving ? MathF.Sin(P.Anim) * 1.8f : MathF.Sin(Time * 2f) * 0.8f;
        float sway = P.Moving ? MathF.Sin(P.Anim * 0.5f) * 1.5f : 0f;
        p.Y += bob;
        Color cloak = blink ? new Color(255, 245, 235) : new Color(36, 84, 108);
        Color hood = blink ? new Color(255, 245, 235) : new Color(52, 116, 140);

        // Flowing cloak: layered shaded shapes trailing opposite the movement.
        Vector2 trail = P.Moving ? -P.Face * 5f : Vector2.Zero;
        sb.Ball(p + new Vector2(0, 9) + trail, 14f, 10f, Color.Lerp(cloak, Color.Black, 0.35f), 0.9f);
        sb.Ball(p + new Vector2(sway, 3), 12.5f, 16f, cloak);
        sb.Rect(new Rectangle((int)p.X - 6, (int)p.Y - 3, 12, 3), new Color(180, 50, 50)); // scarf
        sb.Ball(p + new Vector2(sway * 0.6f, -9), 9.5f, hood);
        sb.Ball(p + new Vector2(P.Face.X * 2.5f + sway * 0.6f, -8 + P.Face.Y * 1.5f), 6f, 5.5f, new Color(14, 18, 24));

        // Lantern held on a pole.
        float side = P.Face.X >= 0 ? 1f : -1f;
        Vector2 hand = p + new Vector2(side * 12f, 2f);
        Vector2 lamp = hand + new Vector2(side * 7f, -11f + MathF.Sin(Time * 3f) * 1.5f);
        sb.Line(hand, lamp, 2.5f, new Color(96, 70, 44));
        sb.Ball(lamp + new Vector2(0, 4), 6f, new Color(255, 200, 100));
        sb.Rect(new Rectangle((int)lamp.X - 4, (int)lamp.Y - 3, 8, 2), new Color(50, 36, 24));
        _lampPos = lamp + new Vector2(0, 4);
    }

    private Vector2 _lampPos;

    private void DrawProjectileFancy(SpriteBatch sb, Projectile p)
    {
        // Streaking trail through the last few positions.
        for (int i = 1; i < p.Trail.Count; i++)
        {
            float t = i / (float)p.Trail.Count;
            sb.Line(p.Trail[i - 1], p.Trail[i], p.Radius * 2f * t, p.Color * (t * 0.7f));
            sb.Line(p.Trail[i - 1], p.Trail[i], p.Radius * 0.7f * t, Color.White * (t * 0.5f));
        }
        if (p.Trail.Count > 0) sb.Line(p.Trail[^1], p.Pos, p.Radius * 2f, p.Color * 0.8f);
        sb.Glow(p.Pos, p.Radius * 6.5f, p.Color * 0.9f);
        sb.Glow(p.Pos, p.Radius * 2.4f, Color.White * 0.9f);
        if (!p.Hostile && Rand.Chance(0.3f)) Sparks(p.Pos, p.Color, 1, 60f);
    }
}
