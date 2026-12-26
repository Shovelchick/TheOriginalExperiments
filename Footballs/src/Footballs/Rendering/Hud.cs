using Footballs.Config;
using Footballs.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Footballs.Rendering;

/// <summary>Scoreboard, banners and menus. Laid out on a 1600x900 canvas and scaled to the window.</summary>
internal sealed class Hud : IDisposable
{
    public const float Width = 1600f;
    public const float Height = 900f;
    private const float GlyphHeight = 72f;
    private const int Pad = 8;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _batch;
    private readonly Texture2D _pixel;
    private readonly Dictionary<char, Texture2D> _glyphs = [];
    private static readonly Color Panel = new Color(10, 14, 24) * 0.84f;
    private static readonly Color Gold = new(255, 214, 60);
    private static readonly Color AmericanRed = new(196, 30, 46);
    private static readonly Color SoccerBlue = new(34, 100, 222);

    public Hud(GraphicsDevice device)
    {
        _device = device;
        _batch = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    private Texture2D Glyph(char c)
    {
        if (_glyphs.TryGetValue(c, out var texture))
        {
            return texture;
        }

        int width = (int)(GlyphHeight * 4 / 6) + Pad * 2, height = (int)GlyphHeight + Pad * 2;
        var pixels = new Color[width * height];
        StrokeFont.Rasterize(c.ToString(), Pad, Pad, GlyphHeight, 11f, (x, y, coverage) =>
        {
            if ((uint)x < width && (uint)y < height)
            {
                pixels[y * width + x] = Color.White * MathF.Max(coverage, pixels[y * width + x].A / 255f);
            }
        });
        return _glyphs[c] = Textures.Create(_device, width, height, pixels);
    }

    private float Scale => MathF.Min(_device.Viewport.Width / Width, _device.Viewport.Height / Height);

    private void Begin()
    {
        var viewport = _device.Viewport;
        var transform = Matrix.CreateScale(Scale) * Matrix.CreateTranslation(
            (viewport.Width - Width * Scale) / 2f, (viewport.Height - Height * Scale) / 2f, 0f);
        _batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);
    }

    /// <summary>Darkens the whole window, including any letterbox margin around the canvas.</summary>
    private void Dim(float amount)
    {
        _batch.Begin();
        _batch.Draw(_pixel, _device.Viewport.Bounds, new Color(6, 10, 18) * amount);
        _batch.End();
    }

    private void Box(float x, float y, float width, float height, Color colour) =>
        _batch.Draw(_pixel, new Vector2(x, y), null, colour, 0f, Vector2.Zero, new Vector2(width, height), SpriteEffects.None, 0f);

    /// <summary>align: 0 left, 0.5 centre, 1 right.</summary>
    private void Text(string text, float x, float y, float size, Color colour, float align = 0f)
    {
        float scale = size / GlyphHeight;
        x -= StrokeFont.Width(text, size) * align;
        foreach (char c in text.ToUpperInvariant())
        {
            if (c != ' ')
            {
                var glyph = Glyph(c);
                _batch.Draw(glyph, new Vector2(x - Pad * scale + 1.5f, y - Pad * scale + 2f), null, Color.Black * 0.45f, 0f,
                    Vector2.Zero, scale, SpriteEffects.None, 0f);
                _batch.Draw(glyph, new Vector2(x - Pad * scale, y - Pad * scale), null, colour, 0f, Vector2.Zero, scale,
                    SpriteEffects.None, 0f);
            }

            x += 5.6f * size / 6f;
        }
    }

    public void DrawMenu(Side selected)
    {
        Dim(0.62f);
        Begin();
        Text("FOOTBALLS", Width / 2, 110, 110, Color.White, 0.5f);
        Text("ONE BALL. TWO GAMES.", Width / 2, 250, 26, Gold, 0.5f);
        Text("PICK YOUR TEAM", Width / 2, 330, 30, Color.White, 0.5f);

        void Card(float x, Side side, string name, Color colour, params string[] lines)
        {
            bool on = side == selected;
            Box(x - 6, 394, 532, 292, on ? Gold : Color.Transparent);
            Box(x, 400, 520, 280, Panel);
            Box(x, 400, 520, 74, colour);
            Text(name, x + 260, 422, 32, Color.White, 0.5f);
            for (int i = 0; i < lines.Length; i++)
            {
                Text(lines[i], x + 260, 504 + i * 40, 19, on ? Color.White : Color.LightGray, 0.5f);
            }
        }

        Card(250, Side.American, "AMERICAN FOOTBALL", AmericanRed,
            "DOWNS, SNAPS AND PASSES", $"TOUCHDOWN {GameRules.TouchdownPoints} + KICK {GameRules.ConversionPoints}",
            $"FIELD GOAL {GameRules.FieldGoalPoints} INTO THE NET", "DEFEND THE UPRIGHTS");
        Card(830, Side.Soccer, "SOCCER", SoccerBlue,
            "PASS, DRIBBLE AND SHOOT", $"GOAL {GameRules.SoccerGoalPoints}",
            "SHOOT UNDER THE CROSSBAR", "DEFEND THE NET");

        Text("LEFT / RIGHT TO CHOOSE, ENTER TO KICK OFF", Width / 2, 740, 24, Color.White, 0.5f);
        Text("C CAMERA   M SOUND   F11 FULL SCREEN   ESC QUIT", Width / 2, 800, 18, Color.LightGray, 0.5f);
        Text($"VERSION {typeof(Hud).Assembly.GetName().Version?.ToString(3)}", Width - 24, Height - 34, 16, Color.LightGray, 1f);
        _batch.End();
    }

    public void Draw(Match match, SceneRenderer scene, Announcement? banner, float bannerAge, bool paused)
    {
        if (match.Phase is Phase.HalfTime or Phase.FullTime || paused)
        {
            Dim(0.6f);
        }

        Begin();
        DrawNameTag(match, scene);

        Box(420, 18, 760, 74, Panel);
        Box(420, 18, 290, 74, AmericanRed);
        Box(890, 18, 290, 74, SoccerBlue);
        Text("AMERICAN", 436, 45, 20, Color.White);
        Text(match.AmericanScore.ToString(), 695, 34, 42, Color.White, 1f);
        Text("SOCCER", 1164, 45, 20, Color.White, 1f);
        Text(match.SoccerScore.ToString(), 905, 34, 42, Color.White);
        int seconds = (int)MathF.Ceiling(match.Clock);
        Text($"{seconds / 60}:{seconds % 60:00}", 800, 30, 30, Color.White, 0.5f);
        Text(match.Half == 1 ? "1ST HALF" : "2ND HALF", 800, 68, 15, Gold, 0.5f);

        string situation = match.ShowsDowns
            ? $"{Ordinal(match.Down)} & {(match.FirstDownX >= FieldLayout.GoalLineX ? "GOAL" : MathF.Max(1, MathF.Ceiling(match.FirstDownX - match.LineOfScrimmage)).ToString())}  |  {Spot(match.LineOfScrimmage)}"
            : match.Phase == Phase.Restart ? RestartName(match.Restart) : "OPEN PLAY";
        Box(560, 92, 480, 34, Panel);
        Text(situation, 800, 101, 16, Color.White, 0.5f);

        if (match.HumanSide is { } side && match.Phase is not (Phase.HalfTime or Phase.FullTime))
        {
            string hint = Hint(match, side);
            Box(800 - StrokeFont.Width(hint, 18) / 2 - 20, 846, StrokeFont.Width(hint, 18) + 40, 38, Panel);
            Text(hint, 800, 856, 18, Color.White, 0.5f);
        }

        if (match.Phase == Phase.KickAim && match.HumanSide == Side.American)
        {
            Box(600, 780, 400, 18, Panel);
            Box(600 + 200 - 200 * 4f / 7f, 780, 400 * 4f / 7f, 18, Color.LimeGreen * 0.5f);
            Box(796 + match.Aim * 196f, 774, 8, 30, Gold);
        }

        if (match.ShotCharge > 0f)
        {
            Box(650, 786, 300, 18, Panel);
            Box(650, 786, 300 * match.ShotCharge, 18, Color.Lerp(Gold, Color.OrangeRed, match.ShotCharge));
        }

        if (banner is not null && bannerAge < 2.4f && match.Phase is not (Phase.HalfTime or Phase.FullTime))
        {
            float alpha = MathHelper.Clamp((2.4f - bannerAge) * 2.5f, 0f, 1f);
            float slide = MathF.Max(0f, 1f - bannerAge * 6f) * 80f;
            Box(0, 190, Width, 130, Panel * alpha);
            Text(banner.Title, 800 - slide, 208, 60, Gold * alpha, 0.5f);
            Text(banner.Detail, 800 + slide, 286, 22, Color.White * alpha, 0.5f);
        }

        if (match.Phase is Phase.HalfTime or Phase.FullTime || paused)
        {
            string title = paused ? "PAUSED" : match.Phase == Phase.HalfTime ? "HALF TIME" : "FULL TIME";
            Text(title, 800, 300, 80, Gold, 0.5f);
            Text($"AMERICAN {match.AmericanScore} - {match.SoccerScore} SOCCER", 800, 430, 36, Color.White, 0.5f);
            string next = paused ? "ESC TO RESUME, Q FOR THE MENU"
                : match.Phase == Phase.HalfTime ? "SPACE FOR THE SECOND HALF" : "ENTER FOR THE MENU";
            Text(next, 800, 540, 24, Color.White, 0.5f);
        }

        _batch.End();
    }

    private void DrawNameTag(Match match, SceneRenderer scene)
    {
        var viewport = _device.Viewport;
        var offset = new Vector2((viewport.Width - Width * Scale) / 2f, (viewport.Height - Height * Scale) / 2f);
        foreach (var p in new[] { match.Controlled, match.Ball.Holder, match.Receiver }.Distinct())
        {
            if (p is null || scene.Project(new Vector3(p.Position.X, 3f, p.Position.Y)) is not { } screen)
            {
                continue;
            }

            var at = (screen - offset) / Scale;
            string label = $"{p.Role} {p.Number}";
            float width = StrokeFont.Width(label, 14) + 16;
            Box(at.X - width / 2, at.Y - 22, width, 24, Panel);
            Box(at.X - width / 2, at.Y + 2, width, 3, p == match.Controlled ? Gold : p.Side == Side.American ? AmericanRed : SoccerBlue);
            Text(label, at.X, at.Y - 17, 14, Color.White, 0.5f);
        }
    }

    private static string Ordinal(int down) => down switch { 1 => "1ST", 2 => "2ND", 3 => "3RD", _ => "4TH" };

    private static string Spot(float x) =>
        MathF.Round(x) == 0 ? "MIDFIELD" : $"{(x < 0 ? "OWN" : "SOCCER")} {50 - (int)MathF.Round(MathF.Abs(x))}";

    private static string RestartName(RestartKind kind) => kind switch
    {
        RestartKind.Kickoff => "KICK OFF",
        RestartKind.ThrowIn => "THROW-IN",
        RestartKind.GoalKick => "GOAL KICK",
        RestartKind.Corner => "CORNER KICK",
        RestartKind.FreeKick => "FREE KICK",
        _ => "PENALTY KICK",
    };

    private static string Hint(Match match, Side side)
    {
        bool american = side == Side.American;
        return match.Phase switch
        {
            Phase.PreSnap when american => "SPACE OR 1 PASS   2 RUN   3 FIELD GOAL   4 PUNT",
            Phase.PreSnap => "WASD MOVE   Q SWITCH PLAYER   SPACE SLIDE TACKLE AFTER THE SNAP",
            Phase.KickAim when american => "SPACE TO KICK WHEN THE MARKER IS IN THE GREEN",
            Phase.FootballLive when american && match.Call == PlayCall.Pass && match.Ball.Holder?.Index == 0 =>
                "Q PICK RECEIVER   SPACE THROW   WASD MOVE   SHIFT SPRINT",
            Phase.FootballLive when american => "WASD RUN   SHIFT SPRINT   SPACE DIVE",
            Phase.Restart when !american && match.Restart == RestartKind.Penalty => "HOLD F TO POWER THE SHOT, W/S TO AIM",
            Phase.Restart when !american => "SPACE PASS   W/S AIM   HOLD F TO SHOOT FROM FREE KICKS",
            Phase.SoccerLive when !american && match.HumanHasBall => "SPACE PASS   HOLD F TO SHOOT, W/S TO AIM   SHIFT SPRINT",
            _ => "WASD MOVE   SHIFT SPRINT   Q SWITCH PLAYER   SPACE TACKLE",
        };
    }

    public void Dispose()
    {
        _batch.Dispose();
        _pixel.Dispose();
        foreach (var glyph in _glyphs.Values)
        {
            glyph.Dispose();
        }
    }
}
