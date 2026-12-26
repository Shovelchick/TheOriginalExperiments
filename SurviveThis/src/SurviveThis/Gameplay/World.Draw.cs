using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SurviveThis;

public sealed partial class World
{
    /// <summary>Draws the world (everything under the HUD). Caller owns the screen-space HUD batch.</summary>
    private void DrawProcedural(SpriteBatch sb, PixelFont font)
    {
        var cam = Matrix.CreateTranslation(-MathF.Round(Cam.X), -MathF.Round(Cam.Y), 0f);

        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, null, cam);
        DrawGround(sb);
        foreach (var g in Gems) DrawGem(sb, g);
        foreach (var e in Enemies) DrawEnemyShadow(sb, e);
        foreach (var e in Enemies) DrawEnemy(sb, e);
        DrawPlayer(sb);
        foreach (var p in Projectiles) DrawProjectile(sb, p);
        foreach (var w in P.Weapons) w.DrawWorld(sb, this);
        sb.End();

        sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, null, null, null, cam);
        sb.Glow(P.Pos, 230f, new Color(120, 70, 25) * 0.55f);
        sb.Glow(P.Pos, 90f, new Color(255, 170, 70) * 0.35f);
        foreach (var g in Gems) DrawGemGlow(sb, g);
        foreach (var e in Enemies) DrawEnemyGlow(sb, e);
        foreach (var p in Projectiles) sb.Glow(p.Pos, p.Radius * 4.5f, p.Color * 0.8f);
        foreach (var w in P.Weapons) w.DrawGlow(sb, this);
        foreach (var p in Particles)
        {
            float t = p.Life / p.MaxLife;
            sb.Glow(p.Pos, p.Size * 3f * (0.4f + t), p.Color * t);
        }
        sb.End();

        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, cam);
        foreach (var e in Enemies) DrawEnemyBar(sb, e);
        foreach (var t in Texts)
        {
            float a = Math.Min(1f, t.Life / t.MaxLife * 2f);
            font.DrawCentered(sb, t.Text, t.Pos, t.Scale, t.Color * a);
        }
        sb.End();
    }

    private void DrawVignetteProcedural(SpriteBatch sb)
    {
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        sb.Draw(Art.Vignette, new Rectangle(0, 0, ViewW, ViewH), Color.White);
        if (P.Hp < P.MaxHp * 0.3f && !PlayerDead)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(Time * 6f);
            sb.Draw(Art.Vignette, new Rectangle(0, 0, ViewW, ViewH), new Color(255, 40, 40) * (0.35f * pulse));
        }
        sb.End();
    }

    private static uint Hash(int x, int y)
    {
        uint h = (uint)x * 374761393u + (uint)y * 668265263u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }

    private void DrawGround(SpriteBatch sb)
    {
        const int T = 64;
        int x0 = (int)MathF.Floor(Cam.X / T) - 1, y0 = (int)MathF.Floor(Cam.Y / T) - 1;
        int x1 = x0 + ViewW / T + 3, y1 = y0 + ViewH / T + 3;
        for (int cy = y0; cy <= y1; cy++)
        {
            for (int cx = x0; cx <= x1; cx++)
            {
                uint h = Hash(cx, cy);
                int v = (int)(h & 7) + (((cx + cy) & 1) == 0 ? 2 : 0);
                sb.Rect(new Rectangle(cx * T, cy * T, T, T), new Color(17 + v, 25 + v, 28 + v));
                Vector2 c = new(cx * T + 8 + (h >> 4) % 48, cy * T + 8 + (h >> 10) % 48);
                if ((h >> 3) % 9 == 0) sb.Ellipse(c, 8f, 4.5f, new Color(36, 44, 50));
                else if ((h >> 7) % 5 == 0)
                {
                    var blade = new Color(30, 52, 42);
                    sb.Line(c, c + new Vector2(-4, -9), 2f, blade);
                    sb.Line(c, c + new Vector2(0, -12), 2f, blade);
                    sb.Line(c, c + new Vector2(5, -8), 2f, blade);
                }
                else if ((h >> 13) % 37 == 0) sb.Circle(c, 2.5f, new Color(150, 130, 190));
            }
        }
    }

    private void DrawGem(SpriteBatch sb, Gem g)
    {
        Vector2 p = g.Pos + new Vector2(0, MathF.Sin(g.Bob) * 2f);
        switch (g.Kind)
        {
            case GemKind.Xp:
                float s = g.Value > 6f ? 8f : g.Value > 2.5f ? 6.5f : 5f;
                sb.Ellipse(p, s * 0.8f, s * 1.1f, new Color(110, 240, 190), MathF.PI / 4f);
                sb.Circle(p + new Vector2(-1, -1), s * 0.35f, Color.White);
                break;
            case GemKind.Heart:
                sb.Circle(p + new Vector2(-4, -2), 5f, new Color(255, 90, 120));
                sb.Circle(p + new Vector2(4, -2), 5f, new Color(255, 90, 120));
                sb.Ellipse(p + new Vector2(0, 3), 6f, 6.5f, new Color(255, 90, 120));
                break;
            case GemKind.Cache:
                sb.Rect(new Rectangle((int)p.X - 14, (int)p.Y - 10, 28, 20), new Color(150, 100, 40));
                sb.Rect(new Rectangle((int)p.X - 14, (int)p.Y - 10, 28, 7), new Color(190, 135, 55));
                sb.Rect(new Rectangle((int)p.X - 3, (int)p.Y - 4, 6, 8), new Color(255, 225, 100));
                break;
        }
    }

    private void DrawGemGlow(SpriteBatch sb, Gem g)
    {
        Color c = g.Kind switch { GemKind.Xp => new Color(40, 170, 120), GemKind.Heart => new Color(180, 40, 70), _ => new Color(230, 170, 50) };
        float r = g.Kind == GemKind.Cache ? 44f : 18f;
        sb.Glow(g.Pos, r, c * 0.8f);
    }

    private void DrawEnemyShadow(SpriteBatch sb, Enemy e) =>
        sb.Ellipse(e.Pos + new Vector2(0, e.Radius * 0.85f), e.Radius * 1.05f, e.Radius * 0.42f, Color.Black * 0.38f);

    private void DrawEnemy(SpriteBatch sb, Enemy e)
    {
        Color body = e.Flash > 0f ? Color.White : e.Slow > 0f ? Color.Lerp(e.Def.Body, new Color(150, 210, 255), 0.55f) : e.Def.Body;
        Color dark = Color.Lerp(body, Color.Black, 0.35f);
        Vector2 dir = Vec.Dir(P.Pos - e.Pos);
        float bob = MathF.Sin(e.Anim * 8f);
        float r = e.Radius;
        Vector2 p = e.Pos;

        if (ReferenceEquals(e.Def, EnemyDefs.Moth))
        {
            float flap = 0.35f + 0.65f * MathF.Abs(MathF.Sin(e.Anim * 18f));
            sb.Ellipse(p + new Vector2(-r * 1.1f, 0), r * 1.3f * flap, r * 0.9f, dark, -0.3f);
            sb.Ellipse(p + new Vector2(r * 1.1f, 0), r * 1.3f * flap, r * 0.9f, dark, 0.3f);
            sb.Circle(p, r, body);
        }
        else if (ReferenceEquals(e.Def, EnemyDefs.Wraith))
        {
            for (int i = 3; i >= 1; i--)
                sb.Circle(p - dir * i * r * 0.55f, r * (1f - i * 0.2f), body * (0.55f - i * 0.1f));
            sb.Circle(p, r, body * 0.92f);
        }
        else if (ReferenceEquals(e.Def, EnemyDefs.Brute))
        {
            sb.Circle(p + new Vector2(-r * 0.85f, -r * 0.2f), r * 0.5f, dark);
            sb.Circle(p + new Vector2(r * 0.85f, -r * 0.2f), r * 0.5f, dark);
            sb.Ellipse(p, r, r * (1f + bob * 0.03f), body);
            sb.Ellipse(p + new Vector2(0, r * 0.35f), r * 0.7f, r * 0.45f, dark);
        }
        else if (e.IsBoss)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = -MathF.PI / 2f + (i - 2) * 0.42f;
                Vector2 tip = p + Vec.FromAngle(a) * (r + 18f + (i % 2 == 0 ? 8f : 0f));
                sb.Line(p + Vec.FromAngle(a) * (r - 4f), tip, 7f, new Color(230, 180, 60));
            }
            sb.Circle(p, r, body);
            sb.Ellipse(p + new Vector2(0, r * 0.45f), r * 0.75f, r * 0.45f, dark);
            sb.Circle(p, r * 0.18f, Color.Transparent);
        }
        else if (ReferenceEquals(e.Def, EnemyDefs.Spitter))
        {
            sb.Ellipse(p, r, r * (1f + bob * 0.06f), body);
            sb.Circle(p + dir * r * 0.45f, r * 0.45f, new Color(40, 60, 30));
        }
        else
        {
            sb.Ellipse(p, r * (1f - bob * 0.04f), r * (1f + bob * 0.05f), body);
            sb.Circle(p + new Vector2(-r * 0.4f, r * 0.35f), r * 0.22f, dark);
            sb.Circle(p + new Vector2(r * 0.45f, r * 0.4f), r * 0.18f, dark);
        }

        // Eyes look towards the player.
        Vector2 eye = dir * r * 0.18f + new Vector2(0, -r * 0.18f);
        float er = Math.Max(2f, r * 0.2f);
        float sep = r * 0.38f;
        sb.Circle(p + eye + new Vector2(-sep, 0), er, e.Def.Accent);
        sb.Circle(p + eye + new Vector2(sep, 0), er, e.Def.Accent);
    }

    private void DrawEnemyGlow(SpriteBatch sb, Enemy e)
    {
        float r = e.Radius;
        Vector2 dir = Vec.Dir(P.Pos - e.Pos);
        Vector2 eye = dir * r * 0.18f + new Vector2(0, -r * 0.18f);
        float sep = r * 0.38f;
        Color c = e.Def.Accent * 0.7f;
        sb.Glow(e.Pos + eye + new Vector2(-sep, 0), Math.Max(6f, r * 0.55f), c);
        sb.Glow(e.Pos + eye + new Vector2(sep, 0), Math.Max(6f, r * 0.55f), c);
        if (e.IsBoss) sb.Glow(e.Pos, r * 2.4f, new Color(120, 20, 50) * 0.7f);
        if (ReferenceEquals(e.Def, EnemyDefs.Wraith)) sb.Glow(e.Pos, r * 2f, new Color(60, 90, 140) * 0.5f);
    }

    private void DrawEnemyBar(SpriteBatch sb, Enemy e)
    {
        if (e.Hp >= e.MaxHp || (e.Radius < 20f && !e.IsBoss)) return;
        int w = (int)(e.Radius * 2f);
        int x = (int)(e.Pos.X - w / 2f), y = (int)(e.Pos.Y - e.Radius - 12f);
        sb.Rect(new Rectangle(x - 1, y - 1, w + 2, 6), Color.Black * 0.7f);
        sb.Rect(new Rectangle(x, y, (int)(w * Math.Clamp(e.Hp / e.MaxHp, 0f, 1f)), 4), new Color(230, 70, 70));
    }

    private void DrawProjectile(SpriteBatch sb, Projectile p)
    {
        sb.Circle(p.Pos, p.Radius, p.Color);
        sb.Circle(p.Pos, p.Radius * 0.55f, Color.White);
    }

    private void DrawPlayer(SpriteBatch sb)
    {
        Vector2 p = P.Pos;
        bool blink = P.Invuln > 0f && ((int)(P.Invuln * 20f) % 2 == 0);
        float bob = P.Moving ? MathF.Sin(P.Anim) * 1.8f : MathF.Sin(Time * 2f) * 0.8f;
        p.Y += bob;

        sb.Ellipse(P.Pos + new Vector2(0, 14), 14f, 6f, Color.Black * 0.4f);
        Color cloak = blink ? Color.White : new Color(40, 90, 110);
        sb.Ellipse(p + new Vector2(0, 3), 13f, 15f, cloak);
        sb.Circle(p + new Vector2(0, -8), 9f, blink ? Color.White : new Color(60, 125, 145));
        sb.Circle(p + new Vector2(P.Face.X * 2.5f, -7 + P.Face.Y * 1.5f), 5f, new Color(20, 30, 40));
        sb.Circle(p + new Vector2(P.Face.X * 3.5f - 2, -8 + P.Face.Y * 1.5f), 1.4f, new Color(255, 230, 160));
        sb.Circle(p + new Vector2(P.Face.X * 3.5f + 2, -8 + P.Face.Y * 1.5f), 1.4f, new Color(255, 230, 160));

        // Lantern swinging on a pole.
        Vector2 hand = p + new Vector2(P.Face.X >= 0 ? 12f : -12f, 2f);
        Vector2 lamp = hand + new Vector2(P.Face.X >= 0 ? 6f : -6f, -10f + MathF.Sin(Time * 3f) * 1.5f);
        sb.Line(hand, lamp, 2f, new Color(110, 80, 50));
        sb.Circle(lamp + new Vector2(0, 4), 5f, new Color(255, 210, 110));
        sb.Circle(lamp + new Vector2(0, 4), 2.5f, Color.White);
    }
}
