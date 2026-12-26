using Microsoft.Xna.Framework;
using RacingStreet.Sim;
using RacingStreet.World;

namespace RacingStreet.Gfx;

public static class Hud
{
    private static readonly Color Gold = new(255, 214, 80);
    private static readonly Color Panel = new(0, 0, 0, 120);

    public static void Draw(Canvas c, Session s, int stageNumber, int stageCount)
    {
        var track = s.Track;

        // Score (top left).
        c.Rect(14, 10, 250, 78, Panel);
        c.Text("SCORE", 24, 16, 2, Gold);
        c.Text(s.Score.ToString("D8"), 24, 38, 4, Color.White);
        c.Text($"STAGE {stageNumber}/{stageCount}  {track.Name.ToUpperInvariant()}", 24, 74, 1.5f, new Color(200, 210, 230));

        // Time (top centre).
        float t = Math.Max(0f, s.TimeLeft);
        bool low = t < 10f && !s.Demo;
        var tc = low && ((int)(t * 4f) & 1) == 0 ? new Color(255, 80, 70) : Color.White;
        c.Rect(Cfg.W / 2 - 100, 10, 200, 76, Panel);
        c.TextCentered("TIME", Cfg.W / 2f, 16, 2, Gold);
        c.TextCentered(((int)Math.Ceiling(t)).ToString("D2"), Cfg.W / 2f, 36, 7, tc);

        // Street name just under the time.
        string street = track.StreetName(track.SegmentAt(s.PlayerWorldZ).Street);
        if (street.Length > 0)
            c.TextCentered(street.ToUpperInvariant(), Cfg.W / 2f, 98, 3, new Color(255, 255, 255, 230));

        DrawMiniMap(c, s);

        // Speed and armour (bottom left).
        int mph = (int)(s.SpeedPercent * 186f);
        c.Rect(14, Cfg.H - 104, 300, 92, Panel);
        c.Text(mph.ToString("D3"), 24, Cfg.H - 96, 7, Color.White);
        c.Text("MPH", 24 + 3 * 6 * 7 + 6, Cfg.H - 56, 3, Gold);
        c.Text("ARMOR", 24, Cfg.H - 34, 2, Gold);
        float a = Math.Clamp(s.Armor / 100f, 0f, 1f);
        c.Rect(112, Cfg.H - 34, 190, 14, new Color(40, 40, 50));
        c.Rect(114, Cfg.H - 32, 186 * a, 10, a > 0.35f ? new Color(80, 220, 110) : new Color(240, 70, 60));

        // Attribution is required by the ODbL for the map data.
        c.TextRight(Cfg.Attribution, Cfg.W - 10, Cfg.H - 16, 1.5f, new Color(255, 255, 255, 190));

        // Banners.
        if (s.Countdown > 0f)
            c.TextCentered(s.Countdown > 0.8f ? "READY" : "GO!", Cfg.W / 2f, 230, 10, Gold);
        else if (s.Banner != null && s.BannerTimer > 0f)
            c.TextCentered(s.Banner, Cfg.W / 2f, 230, 5, Gold);
    }

    private static void DrawMiniMap(Canvas c, Session s)
    {
        var route = s.Track.Route;
        if (route.Length < 4) return;

        const float bx = Cfg.W - 250f, by = 10f, bw = 236f, bh = 160f;
        c.Rect(bx, by, bw, bh, Panel);

        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (var p in route)
        {
            minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X);
            minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
        }
        float spanX = Math.Max(maxX - minX, 1f), spanY = Math.Max(maxY - minY, 1f);
        float scale = Math.Min((bw - 20f) / spanX, (bh - 20f) / spanY);
        float ox = bx + (bw - spanX * scale) * 0.5f, oy = by + (bh - spanY * scale) * 0.5f;

        Vector2 Map(Vector2 p) => new(ox + (p.X - minX) * scale, oy + (maxY - p.Y) * scale);

        int step = Math.Max(1, route.Length / 160);
        int cur = Math.Clamp((int)(s.PlayerWorldZ / Cfg.SegLen), 0, route.Length - 1);
        var prev = Map(route[0]);
        for (int i = step; i < route.Length; i += step)
        {
            var q = Map(route[i]);
            c.Line(prev.X, prev.Y, q.X, q.Y, 3f, i <= cur ? new Color(120, 120, 140) : new Color(240, 240, 250));
            prev = q;
        }

        foreach (int cp in s.Track.Checkpoints)
        {
            var q = Map(route[Math.Clamp(cp, 0, route.Length - 1)]);
            c.Disc(q.X, q.Y, 4f, cp >= s.Track.FinishIndex ? new Color(255, 255, 255) : Gold, 6);
        }
        var me = Map(route[cur]);
        c.Disc(me.X, me.Y, 6f, new Color(255, 50, 60), 10);
    }
}
