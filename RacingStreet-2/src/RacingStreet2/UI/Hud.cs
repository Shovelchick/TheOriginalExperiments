using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using RacingStreet2.Sim;
using RacingStreet2.World;

namespace RacingStreet2.UI;

/// <summary>2D overlay: instruments, messages and menus, laid out on a 1600 x 900 virtual screen.</summary>
public sealed class Hud : IDisposable
{
    public const int W = 1600, H = 900;

    private static readonly Color Amber = new(255, 188, 72);
    private static readonly Color Cyan = new(96, 220, 255);
    private static readonly Color Panel = new Color(8, 10, 18) * 0.55f;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _batch;
    private readonly Texture2D _pixel;
    private readonly SpriteFont _small, _medium, _large, _huge;

    public Hud(GraphicsDevice device, ContentManager content)
    {
        _device = device;
        _batch = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _small = content.Load<SpriteFont>("Fonts/Small");
        _medium = content.Load<SpriteFont>("Fonts/Medium");
        _large = content.Load<SpriteFont>("Fonts/Large");
        _huge = content.Load<SpriteFont>("Fonts/Huge");
    }

    public void Begin()
    {
        var viewport = _device.Viewport;
        float scale = MathF.Min(viewport.Width / (float)W, viewport.Height / (float)H);
        var offset = new Vector3((viewport.Width - W * scale) / 2, (viewport.Height - H * scale) / 2, 0);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            transformMatrix: Matrix.CreateScale(scale, scale, 1) * Matrix.CreateTranslation(offset));
    }

    public void End() => _batch.End();

    // ------------------------------------------------------------------ primitives
    private void Rect(float x, float y, float w, float h, Color color) =>
        _batch.Draw(_pixel, new Vector2(x, y), null, color, 0, Vector2.Zero, new Vector2(w, h), SpriteEffects.None, 0);

    private void Line(Vector2 a, Vector2 b, float width, Color color)
    {
        var d = b - a;
        _batch.Draw(_pixel, a, null, color, MathF.Atan2(d.Y, d.X), new Vector2(0, 0.5f), new Vector2(d.Length(), width), SpriteEffects.None, 0);
    }

    private enum Align { Left, Centre, Right }

    private float Text(SpriteFont font, string text, float x, float y, Color color, Align align = Align.Left, float scale = 1f)
    {
        float width = font.MeasureString(text).X * scale;
        if (align == Align.Centre) x -= width / 2;
        else if (align == Align.Right) x -= width;
        _batch.DrawString(font, text, new Vector2(x + 2, y + 3), Color.Black * (color.A / 255f * 0.6f), 0, Vector2.Zero, scale, SpriteEffects.None, 0);
        _batch.DrawString(font, text, new Vector2(x, y), color, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
        return width;
    }

    // ------------------------------------------------------------------ in-race
    public void Race(Session s, int stage, int stageCount, float time)
    {
        Rect(32, 26, 330, 104, Panel);
        Text(_small, "SCORE", 48, 34, Amber);
        Text(_large, s.Score.ToString("N0"), 48, 54, Color.White);
        Text(_small, $"STAGE {stage + 1}/{stageCount}   {s.Route.Name.ToUpperInvariant()}", 40, 138, Color.White * 0.85f);

        bool urgent = s.TimeLeft < 10 && !s.Ended;
        Rect(W / 2 - 92, 26, 184, 104, Panel);
        Text(_small, "TIME", W / 2, 34, Amber, Align.Centre);
        Text(_large, MathF.Ceiling(s.TimeLeft).ToString("0"), W / 2, 54, urgent && time % 0.5f < 0.25f ? new Color(255, 70, 50) : Color.White, Align.Centre, 1.15f);

        Map(s, W - 292, 26, 260, 210);

        var here = s.Route.At(s.Distance);
        var street = s.Route.StreetName(here.Street).ToUpperInvariant();
        if (street.Length > 0) Text(_medium, street, W / 2, 140, Color.White * 0.9f, Align.Centre);

        // Speed dial.
        var centre = new Vector2(W - 170, H - 150);
        float speed = s.Speed / Session.BoostSpeed;
        for (int i = 0; i <= 44; i++)
        {
            float t = i / 44f;
            float a = MathHelper.ToRadians(140 + t * 260);
            var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
            var color = t > speed ? Color.White * 0.18f : (t > Session.TopSpeed / Session.BoostSpeed ? new Color(255, 80, 60) : s.Boosting ? Cyan : Amber);
            Line(centre + dir * 96, centre + dir * 122, 5, color);
        }
        Text(_large, ((int)(s.Speed * 2.237f)).ToString(), centre.X, centre.Y - 44, Color.White, Align.Centre, 1.2f);
        Text(_small, "MPH", centre.X, centre.Y + 30, Amber, Align.Centre);

        Rect(32, H - 124, 380, 94, Panel);
        Meter("ARMOR", s.Armor / 100, H - 110, s.Armor < 30 ? new Color(255, 70, 50) : new Color(96, 230, 130));
        Meter("BOOST", s.Boost, H - 70, Cyan);

        if (s.Combo > 1) Text(_medium, $"NEAR MISS  x{s.Combo}", W / 2, 690, Cyan * MathHelper.Clamp(s.ComboTimer, 0, 1), Align.Centre);

        var boss = s.Boss;
        if (boss != null)
        {
            Text(_small, "THE BREAKER", W / 2, 178, new Color(255, 110, 90), Align.Centre);
            Rect(W / 2 - 250, 204, 500, 10, Panel);
            Rect(W / 2 - 250, 204, 500f * boss.Hp / boss.MaxHp, 10, new Color(255, 70, 50));
        }

        if (s.Countdown > 0)
            Text(_huge, MathF.Ceiling(s.Countdown).ToString("0"), W / 2, 250, Amber, Align.Centre, 1.3f);
        else if (s.Elapsed < 1 && !s.Demo)
            Text(_huge, "GO!", W / 2, 260, new Color(120, 255, 150) * (1 - s.Elapsed), Align.Centre, 1.3f);
        else if (s.BannerTimer > 0 && !s.Ended)
            Text(_large, s.Banner, W / 2, 250, Amber * MathHelper.Clamp(s.BannerTimer * 2, 0, 1), Align.Centre);

        Text(_small, GameInfo.Attribution, W - 16, H - 24, Color.White * 0.55f, Align.Right, 0.8f);
    }

    private void Meter(string label, float value, float y, Color color)
    {
        Text(_small, label, 48, y, Color.White * 0.9f);
        for (int i = 0; i < 25; i++)
            Rect(132 + i * 10.8f, y + 3, 8, 18, i < value * 25 ? color : Color.White * 0.12f);
    }

    private void Map(Session s, float x, float y, float w, float h)
    {
        Rect(x, y, w, h, Panel);
        var samples = s.Route.Samples;
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        for (int i = 0; i < samples.Length; i += 10)
        {
            var p = new Vector2(samples[i].Position.X, samples[i].Position.Z);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        float scale = MathF.Min((w - 28) / MathF.Max(1, max.X - min.X), (h - 28) / MathF.Max(1, max.Y - min.Y));
        var origin = new Vector2(x + w / 2, y + h / 2) - (min + max) / 2 * scale;
        Vector2 At(float distance)
        {
            var p = s.Route.At(distance).Position;
            return origin + new Vector2(p.X, p.Z) * scale;
        }
        for (float d = 0; d < s.Route.Length; d += 24)
            Line(At(d), At(d + 24), 3.5f, d < s.Distance ? Amber : Color.White * 0.7f);
        foreach (float c in s.Checkpoints)
        {
            var p = At(c);
            Rect(p.X - 3, p.Y - 3, 7, 7, Cyan);
        }
        var me = At(s.Distance);
        Rect(me.X - 5, me.Y - 5, 11, 11, new Color(255, 60, 50));
    }

    // ------------------------------------------------------------------ menus
    public void Title(IReadOnlyList<Route> routes, int selected, int[] best, float time)
    {
        Rect(0, 0, W, 330, Color.Black * 0.25f);
        Text(_huge, GameInfo.Title, W / 2 + 4, 66, new Color(255, 40, 110), Align.Centre);
        Text(_huge, GameInfo.Title, W / 2, 60, Color.White, Align.Centre);
        Text(_medium, GameInfo.Tagline, W / 2, 232, Amber, Align.Centre);

        const float card = 292, gap = 12;
        float x = (W - routes.Count * card - (routes.Count - 1) * gap) / 2;
        for (int i = 0; i < routes.Count; i++)
        {
            bool on = i == selected;
            float y = on ? 604 : 620;
            Rect(x, y, card, 168, on ? new Color(30, 14, 36) * 0.86f : Panel);
            if (on) Rect(x, y, card, 5, Amber);
            Text(_small, $"STAGE {i + 1}", x + 16, y + 16, on ? Amber : Color.White * 0.6f);
            Text(_medium, routes[i].Name.ToUpperInvariant(), x + 16, y + 42, Color.White, Align.Left, 0.76f);
            Text(_small, Render.Atmosphere.For(routes[i].Theme).Name, x + 16, y + 84, Cyan);
            Text(_small, $"{routes[i].Length / 1609.34f:0.0} MI", x + card - 16, y + 84, Color.White * 0.75f, Align.Right);
            Text(_small, best[i] > 0 ? $"BEST {best[i]:N0}" : "NOT YET DRIVEN", x + 16, y + 126, Color.White * 0.6f);
            x += card + gap;
        }
        Text(_medium, routes[selected].Description, W / 2, 802, Color.White, Align.Centre, 0.85f);
        if (time % 1.2f < 0.85f) Text(_medium, "ENTER / START TO RACE", W / 2, 844, Amber, Align.Centre);
        Text(_small, "A/D stage    H controls    ESC quit", 32, H - 30, Color.White * 0.7f);
        Text(_small, GameInfo.Attribution, W - 16, H - 24, Color.White * 0.55f, Align.Right, 0.8f);
    }

    public void Help()
    {
        Rect(330, 140, 940, 620, new Color(8, 10, 18) * 0.92f);
        Text(_large, "CONTROLS", W / 2, 170, Amber, Align.Centre);
        (string, string, string)[] rows =
        [
            ("Accelerate", "W / Up", "Right trigger"), ("Brake / drift", "S / Down", "Left trigger"), ("Steer", "A D / Left Right", "Left stick"),
            ("Fire", "Space / Ctrl", "X"), ("Boost", "Shift", "A"), ("Camera", "C", "Y"), ("Pause", "Esc / P", "Start"),
            ("Photo mode (paused)", "F", ""), ("Quality", "F9", ""), ("Fullscreen", "F11", ""), ("Mute", "M", ""),
        ];
        float y = 262;
        foreach (var (action, keys, pad) in rows)
        {
            Text(_medium, action, 390, y, Color.White);
            Text(_medium, keys, 800, y, Cyan);
            Text(_medium, pad, 1090, y, Color.White * 0.7f);
            y += 41;
        }
        Text(_small, "Tap the brake while steering hard to drift. Drifting and near misses refill the boost.", W / 2, 722, Color.White * 0.8f, Align.Centre);
    }

    public void Paused()
    {
        Rect(0, 0, W, H, Color.Black * 0.4f);
        Text(_huge, "PAUSED", W / 2, 300, Color.White, Align.Centre);
        Text(_medium, "ENTER resume      R restart      Q title      F photo mode      H controls", W / 2, 470, Amber, Align.Centre);
    }

    public void Results(Session s, bool last, int best, bool record)
    {
        float fade = MathHelper.Clamp(s.EndTimer - 0.6f, 0, 1);
        if (fade <= 0) return;
        Rect(440, 220, 720, 440, new Color(8, 10, 18) * (0.82f * fade));
        Text(_large, s.Complete ? (last ? "PROVIDENCE IS YOURS" : "STAGE COMPLETE") : s.FailReason, W / 2, 250, (s.Complete ? Amber : new Color(255, 90, 70)) * fade, Align.Centre);
        (string, string)[] rows =
        [
            ("SCORE", s.Score.ToString("N0")), ("TIME", $"{(int)s.Elapsed / 60}:{(int)s.Elapsed % 60:00}"), ("DISTANCE", $"{s.Distance / 1609.34f:0.00} MI"),
            ("ARMOR", $"{s.Armor:0}%"), ("TAKEDOWNS", s.Kills.ToString()), ("BEST", best.ToString("N0")),
        ];
        float y = 350;
        foreach (var (label, value) in rows)
        {
            Text(_medium, label, 560, y, Color.White * (0.7f * fade));
            Text(_medium, value, 1040, y, Color.White * fade, Align.Right);
            y += 38;
        }
        if (record) Text(_medium, "NEW BEST!", W / 2, 584, Cyan * fade, Align.Centre);
        Text(_small, s.Complete && !last ? "ENTER next stage      R retry      Q title" : "ENTER title      R retry", W / 2, 628, Amber * fade, Align.Centre);
    }

    public void Notice(string text) => Text(_medium, text, W / 2, H - 200, Color.White, Align.Centre);

    public void Loading(string text)
    {
        Text(_huge, GameInfo.Title, W / 2, 300, Color.White, Align.Centre, 0.8f);
        Text(_medium, text, W / 2, 500, Amber, Align.Centre);
    }

    public void Dispose()
    {
        _batch.Dispose();
        _pixel.Dispose();
    }
}
