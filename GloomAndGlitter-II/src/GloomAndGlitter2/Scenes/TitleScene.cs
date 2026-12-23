using GloomAndGlitter2.Art;
using GloomAndGlitter2.Audio;
using GloomAndGlitter2.Core;
using GloomAndGlitter2.Entities;
using GloomAndGlitter2.Save;
using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Scenes;

/// <summary>
/// The title screen: a full Pride revue. Waving flags, a mirrorball, a flashing dance floor,
/// a chorus line of the undead, fireworks, and a logo that cannot sit still. All of it moves on the beat.
/// </summary>
public sealed class TitleScene : Scene
{
    /// <summary>Tempo of the title track, so the whole stage can dance to it.</summary>
    private const float Bpm = 122;

    private static readonly string VersionLabel = $"v{typeof(TitleScene).Assembly.GetName().Version?.ToString(3)}";

    private readonly string[] _rows = ["New Game", "Continue", "Settings", "Quit"];
    private readonly Particles _fx = new();
    private int _sel;
    private float _time, _fireworkTimer = 0.9f;
    private int _lastBeat = -1;
    private bool _confirmOverwrite;
    private IOverlay? _overlay;
    private readonly bool _hasSave;

    public TitleScene(GlitterGame game) : base(game)
    {
        _hasSave = SaveSystem.HasSave;
        _sel = _hasSave ? 1 : 0;
        game.Post.Reset();
        game.Audio.PlayMusic("title");
    }

    private float Beat => _time * Bpm / 60f;

    public override void Update(float dt)
    {
        _time += dt;
        _fx.Update(dt);

        _fireworkTimer -= dt;
        if (_fireworkTimer <= 0)
        {
            _fireworkTimer = _fx.R(0.45f, 1.0f);
            float side = _fx.R(0, 1) < 0.5f ? _fx.R(20, 130) : _fx.R(350, 460);
            _fx.Firework(new Vector2(side, _fx.R(24, 120)), _fx.R(0, 1), 56, 95);
            if (_time > 1) Game.Audio.Play(Sfx.Firework, 0.22f, _fx.R(-0.2f, 0.4f), side / 240 - 1);
        }
        if ((int)Beat != _lastBeat)
        {
            _lastBeat = (int)Beat;
            if (_lastBeat % 8 == 0)
                foreach (var x in new[] { 6f, 474f })
                    for (int i = 0; i < 46; i++)
                        _fx.Spawn(new Vector2(x, 232), new Vector2((x < 240 ? 1 : -1) * _fx.R(20, 230), _fx.R(-330, -90)),
                            ColorUtil.Pride[i % 6], _fx.R(1.6f, 2.8f), ParticleKind.Confetti, 1, 140);
        }
        if (Random.Shared.Next(3) == 0)
            _fx.Spawn(new Vector2(_fx.R(0, 480), 276), new Vector2(_fx.R(-8, 8), _fx.R(-46, -18)),
                ColorUtil.Rainbow(_fx.R(0, 1)), 5, ParticleKind.Heart, _fx.R(0.6f, 1.2f), additive: false);
        if (Random.Shared.Next(2) == 0)
            _fx.Spawn(new Vector2(_fx.R(40, 440), _fx.R(20, 130)), new Vector2(0, _fx.R(4, 14)), Color.White, _fx.R(0.4f, 1),
                ParticleKind.Sparkle, _fx.R(0.6f, 1.4f), rainbow: true, additive: true);

        if (_overlay != null)
        {
            if (!_overlay.Update(dt)) { _overlay = null; Game.Input.Consume(); }
            return;
        }
        var i2 = Game.Input;
        if (i2.Pressed(GameAction.Up) || i2.Pressed(GameAction.Left)) Move(-1);
        if (i2.Pressed(GameAction.Down) || i2.Pressed(GameAction.Right)) Move(1);
        if (i2.Pressed(GameAction.Confirm)) Choose();
    }

    private void Choose()
    {
        Game.Audio.Play(Sfx.MenuSelect);
        switch (_sel)
        {
            case 0:
                if (_hasSave && !_confirmOverwrite) { _confirmOverwrite = true; return; }
                var state = GameState.NewGame();
                SaveSystem.Save(state);
                Game.Audio.Play(Sfx.Pose);
                Game.Post.Flash(Color.White, 0.9f);
                Game.Post.Impact(1);
                Game.ChangeScene(new GameplayScene(Game, state, WorldData.StartLevel, 'P', intro: true));
                break;
            case 1:
                var loaded = SaveSystem.Load();
                if (loaded == null) { Game.Audio.Play(Sfx.Hurt, 0.4f); return; }
                Game.ChangeScene(new GameplayScene(Game, loaded, loaded.SaveLevel, loaded.SaveMarker));
                break;
            case 2:
                _overlay = new SettingsMenu(Game);
                break;
            case 3:
                Game.Exit();
                break;
        }
    }

    private void Move(int d)
    {
        _confirmOverwrite = false;
        do _sel = (_sel + d + _rows.Length) % _rows.Length;
        while (_sel == 1 && !_hasSave);
        Game.Audio.Play(Sfx.MenuMove);
    }

    // ------------------------------------------------------------------ drawing

    public override void Draw(SpriteBatch sb)
    {
        var a = Game.Assets;
        float pulse = MathF.Pow(1 - (Beat - MathF.Floor(Beat)), 3);

        sb.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: Game.RenderTransform);
        DrawSky(sb, a, pulse);
        sb.End();

        sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: Game.RenderTransform);
        DrawSunburst(sb, a, pulse);
        sb.End();

        sb.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: Game.RenderTransform);
        DrawCastle(sb, a);
        DrawFlag(sb, a, new Vector2(14, 74), 84, 50, 0);
        DrawFlag(sb, a, new Vector2(382, 74), 84, 50, 2.1f);
        DrawBunting(sb, a);
        // the mirrorball makes an entrance
        float drop = MathHelper.SmoothStep(-60, 27, MathF.Min(1, _time / 1.6f));
        Scenery.MirrorBall(sb, a, new Vector2(240, drop), 20, _time, 0.55f + pulse * 0.45f);
        DrawFloor(sb, a, pulse);
        DrawChorusLine(sb, a);
        sb.End();

        sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: Game.RenderTransform);
        _fx.Draw(sb, a, _time, additivePass: true);
        sb.End();

        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Game.RenderTransform);
        _fx.Draw(sb, a, _time, additivePass: false);
        DrawLogo(sb, a);
        DrawMenu(sb, a, pulse);
        _overlay?.Draw(sb);
        sb.End();
    }

    private void DrawSky(SpriteBatch sb, Assets a, float pulse)
    {
        float drift = _time * 0.025f;
        for (int y = 0; y < 270; y += 3)
        {
            float t = y / 270f;
            var color = ColorUtil.Hsv(0.70f + t * 0.24f + MathF.Sin(drift * 6) * 0.05f, 0.78f, 0.10f + t * t * 0.38f + pulse * 0.015f);
            Ui.Rect(sb, a, new Rectangle(0, y, 480, 3), color);
        }
        for (int i = 0; i < 60; i++)
        {
            float twinkle = MathF.Max(0, MathF.Sin(_time * (1 + i % 4) + i * 2.3f));
            sb.Draw(a.Pixel, new Vector2(i * 97 % 480, i * 53 % 150), null, Color.White * (0.2f + twinkle * 0.6f), 0, Vector2.Zero,
                1 + (i % 7 == 0 ? 1 : 0), SpriteEffects.None, 0);
        }
    }

    private void DrawSunburst(SpriteBatch sb, Assets a, float pulse)
    {
        var centre = new Vector2(240, 96);
        for (int i = 0; i < 18; i++)
        {
            float angle = i * MathHelper.TwoPi / 18 + _time * 0.16f;
            var color = ColorUtil.Pride[i % 6];
            var dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            FancyArt.Disc(sb, a.Light, centre + dir * 165, new Vector2(400, 46), color * (0.20f + pulse * 0.10f), angle);
        }
        FancyArt.Disc(sb, a.Light, centre, new Vector2(330, 190), ColorUtil.Rainbow(_time * 0.12f) * 0.30f);
    }

    private void DrawCastle(SpriteBatch sb, Assets a)
    {
        var stone = new Color(22, 8, 38);
        for (int i = 0; i < 17; i++)
        {
            int x = i * 30 - 8;
            int h = 34 + i * 41 % 46 + (Math.Abs(i - 8) > 4 ? 14 : 0);
            Ui.Rect(sb, a, new Rectangle(x, 208 - h, 26, h), stone);
            for (int k = 0; k < 13; k++)
                Ui.Rect(sb, a, new Rectangle(x + k, 208 - h - 13 + Math.Abs(k - 6) * 2, 2, 13 - Math.Abs(k - 6) * 2), stone);
            // every window in the Valley is throwing its own party
            var light = ColorUtil.Rainbow(i * 0.17f + MathF.Floor(Beat) * 0.21f);
            for (int w = 0; w < h / 18; w++)
                Ui.Rect(sb, a, new Rectangle(x + 9 + (w + i) % 2 * 6, 214 - h + w * 16, 4, 8), light * 0.8f);
        }
    }

    /// <summary>The Progress Pride flag, rippling on its pole.</summary>
    private void DrawFlag(SpriteBatch sb, Assets a, Vector2 at, int width, int height, float phase)
    {
        Ui.Rect(sb, a, new Rectangle((int)at.X - 3, (int)at.Y - 6, 3, 134), new Color(214, 178, 100));
        FancyArt.Disc(sb, a.Light, at + new Vector2(-1.5f, -7), new Vector2(9), new Color(255, 225, 150));
        Color[] chevron = [Color.White, new(245, 169, 184), new(91, 206, 250), new(97, 57, 21), new(10, 10, 12)];
        for (int x = 0; x < width; x++)
        {
            float loose = x / (float)width;
            float wave = x * 0.11f - _time * 5.5f + phase;
            float dy = MathF.Sin(wave) * 5 * loose + loose * loose * 3;
            float shade = 1 + MathF.Cos(wave) * 0.28f * MathF.Min(1, loose * 3);
            for (int y = 0; y < height; y++)
            {
                int reach = x + Math.Abs(y - height / 2);
                var color = reach < 45 ? chevron[reach < 17 ? 0 : reach < 24 ? 1 : reach < 31 ? 2 : reach < 38 ? 3 : 4]
                    : ColorUtil.Pride[y * 6 / height];
                sb.Draw(a.Pixel, new Vector2(at.X + x, at.Y + y + dy), ColorUtil.Mul(color, shade));
            }
        }
    }

    /// <summary>Strings of pennants: trans, bisexual, pansexual, lesbian, nonbinary and asexual colours.</summary>
    private void DrawBunting(SpriteBatch sb, Assets a)
    {
        Color C(uint rgb) => ColorUtil.Hex(rgb);
        Color[][] flags =
        [
            [C(0x5BCEFA), C(0xF5A9B8), C(0xFFFFFF)],
            [C(0xD60270), C(0x9B4F96), C(0x0038A8)],
            [C(0xFF218C), C(0xFFD800), C(0x21B1FF)],
            [C(0xD52D00), C(0xFF9A56), C(0xA30262)],
            [C(0xFCF434), C(0xFFFFFF), C(0x9C59D1)],
            [C(0x222222), C(0xA3A3A3), C(0x800080)],
        ];
        for (int side = 0; side < 2; side++)
            for (int i = 0; i < 11; i++)
            {
                float t = (i + 0.5f) / 11f;
                float x = side == 0 ? t * 208 : 480 - t * 208;
                float y = 2 + MathF.Sin(t * MathF.PI) * 20 + t * 3;
                float swing = MathF.Sin(_time * 3 + i * 0.7f + side) * 0.16f;
                var flag = flags[(i + side * 3) % flags.Length];
                sb.Draw(a.Pixel, new Vector2(x, y), null, new Color(230, 210, 240) * 0.6f, 0, new Vector2(0.5f, 0), new Vector2(20, 0.7f), SpriteEffects.None, 0);
                for (int row = 0; row < 15; row++)
                {
                    float w = 13 * (1 - row / 15f);
                    var centre = new Vector2(x - MathF.Sin(swing) * row, y + row);
                    sb.Draw(a.Pixel, centre, null, flag[row * 3 / 15], 0, new Vector2(0.5f, 0), new Vector2(w, 1), SpriteEffects.None, 0);
                }
            }
    }

    private void DrawFloor(SpriteBatch sb, Assets a, float pulse)
    {
        const int top = 204, bottom = 270;
        int step = (int)Beat;
        float y = top;
        for (int row = 0; row < 6; row++)
        {
            float height = 5 + row * 2.6f;
            for (int line = 0; line < height; line++)
            {
                float depth = (y + line - top) / (bottom - top);
                float tile = 26 + depth * 52;
                for (int col = -10; col < 10; col++)
                {
                    bool lit = ((col * 5 + row * 3 + step * 7) % 11 + 11) % 11 < 4;
                    var color = lit ? ColorUtil.Rainbow((col + row) * 0.09f + step * 0.13f) * (0.55f + pulse * 0.45f)
                        : ((col + row) & 1) == 0 ? new Color(34, 12, 52) : new Color(58, 22, 80);
                    color.A = 255;
                    float x = 240 + col * tile;
                    sb.Draw(a.Pixel, new Vector2(x, y + line), null, line < 1 ? Color.Black : color, 0, Vector2.Zero,
                        new Vector2(tile - 1, 1.05f), SpriteEffects.None, 0);
                }
            }
            y += height;
        }
    }

    private void DrawChorusLine(SpriteBatch sb, Assets a)
    {
        var fancy = a.Art;
        float beat = Beat;
        int count = (int)beat;
        float hop = MathF.Abs(MathF.Sin(beat * MathF.PI));
        int facing = count % 4 < 2 ? 1 : -1;
        // backup dancers step in one after another, hopping on alternate beats
        (string id, float x, float height)[] villains = [("swatch", 42, 42), ("critic", 112, 58), ("chancellor", 368, 58), ("dirge", 438, 56)];
        for (int i = 0; i < villains.Length; i++)
        {
            var (id, x, height) = villains[i];
            float enter = MathHelper.SmoothStep(0, 1, Math.Clamp((_time - 0.5f - i * 0.25f) * 1.4f, 0, 1));
            float lift = i % 2 == count % 2 ? hop * 11 : 0;
            var feet = new Vector2(x + (1 - enter) * (x < 240 ? -140 : 140) + MathF.Sin(beat * MathF.PI / 2) * 6, 230 - lift);
            var tint = ColorUtil.Lerp(Color.White, ColorUtil.Rainbow(i * 0.25f + count * 0.17f), 0.34f);
            fancy.DrawBoss(sb, BossDefs.All[id], feet, height, i % 2 == 0 ? facing : -facing, _time * 1.6f, hop > 0.6f, false, tint);
        }
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 160 : 320;
            fancy.DrawEnemy(sb, i == 0 ? EnemyKind.Skeleton : EnemyKind.Ghoul, new Vector2(x + MathF.Sin(beat * MathF.PI) * 7, 232 - hop * 7),
                (count + i) % 2 == 0 ? 1 : -1, _time * 1.3f, 38, false, true, 90, ColorUtil.Lerp(Color.White, ColorUtil.Rainbow(i * 0.5f + count * 0.11f), 0.45f));
        }

        // and the star: poses change on the bar
        var spot = new Vector2(240, 236);
        FancyArt.Disc(sb, a.Light, spot - new Vector2(0, 30), new Vector2(120, 120), new Color(255, 220, 250, 0) * 0.45f);
        FancyArt.Disc(sb, a.Light, spot, new Vector2(100, 14), ColorUtil.Rainbow(_time * 0.3f) * 0.9f);
        var anim = (count / 4 % 4) switch { 0 => PlayerAnim.Pose, 1 => PlayerAnim.Run, 2 => PlayerAnim.Pose, _ => PlayerAnim.Twirl };
        var at = spot - new Vector2(0, anim == PlayerAnim.Run ? 0 : hop * 5);
        for (int echo = 3; echo > 0; echo--)
        {
            var ghost = ColorUtil.Rainbow(_time + echo * 0.2f) * (0.5f - echo * 0.12f);
            ghost.A = 0;
            float spread = hop * echo * 9;
            fancy.DrawLux(sb, anim, at - new Vector2(spread, 0), facing, _time, 66, ghost);
            fancy.DrawLux(sb, anim, at + new Vector2(spread, 0), facing, _time, 66, ghost);
        }
        fancy.DrawLux(sb, anim, at, facing, _time, 66, Color.White, pulseSquash(beat));

        static float pulseSquash(float b) => MathF.Pow(1 - (b - MathF.Floor(b)), 4) * 0.07f;
    }

    /// <summary>Draws a word letter by letter: each one drops in, then bounces in a travelling wave.</summary>
    private void DrawWord(SpriteBatch sb, Assets a, string word, float y, int scale, float delay, Func<int, Color> face)
    {
        var font = a.Font;
        float x = 240 - font.Measure(word, scale).X / 2;
        for (int i = 0; i < word.Length; i++)
        {
            var letter = word[i].ToString();
            float arrive = Math.Clamp((_time - delay - i * 0.055f) * 2.6f, 0, 1);
            float overshoot = arrive < 1 ? MathF.Sin(arrive * MathF.PI) * 9 : 0;
            float dy = -(1 - arrive * arrive) * 130 + overshoot + MathF.Sin(_time * 4 - i * 0.55f) * (scale * 0.55f);
            var at = new Vector2(MathF.Round(x), MathF.Round(y + dy));
            // a six-colour extrusion behind every letter
            for (int depth = 6; depth >= 1; depth--)
                font.Draw(sb, letter, at + new Vector2(depth, depth), ColorUtil.Pride[(depth - 1 + (int)(_time * 6)) % 6], scale);
            foreach (var edge in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) })
                font.Draw(sb, letter, at + edge, new Color(36, 0, 56), scale);
            font.Draw(sb, letter, at, face(i), scale);
            x += font.Measure(letter + "|", scale).X - font.Measure("|", scale).X + scale;
        }
    }

    private void DrawLogo(SpriteBatch sb, Assets a)
    {
        // a band of white light sweeps across the lettering
        float sweep = _time * 9 % 30 - 6;
        Color Shine(Color c, int i) => ColorUtil.Lerp(c, Color.White, MathF.Max(0, 1 - MathF.Abs(i - sweep) * 0.6f));

        DrawWord(sb, a, "GLOOM & GLITTER II", 44, 3, 0.2f, i =>
            Shine(i < 5 ? new Color(214, 196, 240) : ColorUtil.Hsv(0.86f + MathF.Sin(_time * 1.5f + i * 0.4f) * 0.12f, 0.45f, 1), i));
        DrawWord(sb, a, GameInfo.Subtitle.ToUpperInvariant(), 82, 5, 1.2f, i => Shine(ColorUtil.Hsv(i / 11f - _time * 0.35f, 0.55f, 1), i));

        if (_time > 2.1f)
        {
            const string line = "A very gay gothic Metroidvania";
            var size = a.Font.Measure(line);
            var box = new Rectangle((int)(240 - size.X / 2) - 8, 130, (int)size.X + 16, 14);
            Ui.Rect(sb, a, box, new Color(24, 4, 40) * 0.82f);
            for (int x = 0; x < box.Width; x++)
            {
                var c = ColorUtil.Pride[((x + (int)(_time * 30)) / 9) % 6];
                sb.Draw(a.Pixel, new Vector2(box.X + x, box.Y - 1), c);
                sb.Draw(a.Pixel, new Vector2(box.X + x, box.Bottom), c);
            }
            a.Font.DrawCentered(sb, line, 240, 133, Color.White);
        }
    }

    private void DrawMenu(SpriteBatch sb, Assets a, float pulse)
    {
        var font = a.Font;
        if (_confirmOverwrite)
            font.DrawCentered(sb, "Overwrite save? Confirm again", 240, 234, new Color(255, 180, 220));
        for (int index = 0; index < _rows.Length; index++)
        {
            int centre = 96 + index * 96;
            bool selected = index == _sel, disabled = index == 1 && !_hasSave;
            var tab = new Rectangle(centre - 42, 246, 84, 17);
            if (selected) tab.Inflate((int)(pulse * 3), (int)(pulse * 2));
            Ui.Rect(sb, a, tab, (selected ? new Color(70, 14, 88) : new Color(24, 8, 40)) * 0.92f);
            if (selected)
            {
                for (int x = 0; x < tab.Width; x += 2)
                {
                    var c = ColorUtil.Rainbow(x / (float)tab.Width + _time);
                    Ui.Rect(sb, a, new Rectangle(tab.X + x, tab.Y, 2, 2), c);
                    Ui.Rect(sb, a, new Rectangle(tab.X + x, tab.Bottom - 2, 2, 2), c);
                }
                font.DrawRainbow(sb, _rows[index], new Vector2(centre - font.Measure(_rows[index]).X / 2, 251), _time, 1, wave: false);
                foreach (var x in new[] { tab.Left - 7, tab.Right + 7 })
                    a.Art.DrawProp(sb, FancyArt.Prop.Heart, new Vector2(x, tab.Center.Y), 8 + pulse * 4, Color.White, anchor: 0.5f);
            }
            else font.DrawCentered(sb, _rows[index], centre, 251, disabled ? new Color(110, 94, 134) : new Color(255, 232, 250));
        }
        font.DrawShadow(sb, VersionLabel, new Vector2(480 - 6 - font.Measure(VersionLabel).X, 30), new Color(190, 170, 215));
    }
}

/// <summary>Ending: every colour comes home, followed by credits and stats.</summary>
public sealed class CreditsScene : Scene
{
    private readonly GameState _state;
    private readonly Particles _fx = new();
    private float _time, _firework;

    private static readonly string[] Lines =
    [
        "GLOOM & GLITTER II", GameInfo.Subtitle.ToUpperInvariant(), "", "Starring", "LUX VALENTINE", "as herself", "",
        "With", "Sir Swatch", "Reverend Eggshell", "The Velvet Bouncer", "DJ Dirge", "Chrome Hound", "Mother Tidepool",
        "The Critic", "Beige Lux", "The Chancellor", "and The Beige Baroness", "",
        "Madame Hemlock as the shopkeeper", "Count Vauclair as the friend who texts", "",
        "Built with MonoGame", "", "Thank you for playing.", "Be loud. Be kind. Never be beige.",
    ];

    public CreditsScene(GlitterGame game, GameState state) : base(game)
    {
        _state = state;
        state.Flags.Add("game:complete");
        SaveSystem.Save(state);
        game.Post.Reset();
        game.Audio.PlayMusic("title");
        game.Audio.Play(Sfx.Fanfare);
    }

    public override void Update(float dt)
    {
        _time += dt;
        _fx.Update(dt);
        if ((_firework -= dt) <= 0)
        {
            _firework = 0.6f;
            _fx.Firework(new Vector2(_fx.R(30, 450), _fx.R(20, 130)), _fx.R(0, 1));
        }
        if (Random.Shared.Next(2) == 0)
            _fx.Spawn(new Vector2(_fx.R(0, 480), -4), new Vector2(_fx.R(-20, 20), _fx.R(20, 50)), ColorUtil.Rainbow(_fx.R(0, 1)), 6, ParticleKind.Confetti, 1, 10);
        if (_time > 4 && (Game.Input.Pressed(GameAction.Confirm) || Game.Input.Pressed(GameAction.Pause)) || _time > 75)
            Game.ChangeScene(new TitleScene(Game));
    }

    public override void Draw(SpriteBatch sb)
    {
        var a = Game.Assets;
        var f = a.Font;
        sb.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: Game.RenderTransform);
        for (int y = 0; y < 270; y += 2)
        {
            float t = y / 270f;
            var col = ColorUtil.Lerp(new Color(20, 10, 50), ColorUtil.Hsv(0.9f - t * 0.25f, 0.6f, 0.25f + t * 0.4f), MathF.Min(1, _time / 6));
            Ui.Rect(sb, a, new Rectangle(0, y, 480, 2), col);
        }
        // a rainbow sun cresting the hills
        float rise = MathF.Min(1, _time / 8);
        for (int i = 0; i < 6; i++)
            sb.Draw(a.Light, new Vector2(240, 300 - rise * 90), null, ColorUtil.Pride[i] * 0.5f, 0, new Vector2(64), 3.2f - i * 0.35f, SpriteEffects.None, 0);
        Ui.Rect(sb, a, new Rectangle(0, 240, 480, 30), new Color(20, 10, 30));
        a.Art.DrawLux(sb, PlayerAnim.Pose, new Vector2(70, 240), 1, _time, 72, Color.White);
        a.Art.DrawBoss(sb, BossDefs.All["baroness"], new Vector2(414, 240), 76, -1, _time, false, false, new Color(255, 160, 170));
        sb.End();

        sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: Game.RenderTransform);
        _fx.Draw(sb, a, _time, true);
        sb.End();
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Game.RenderTransform);
        _fx.Draw(sb, a, _time, false);
        float scroll = _time * 16;
        for (int n = 0; n < Lines.Length; n++)
        {
            float y = 280 + n * 14 - scroll;
            if (y < -10 || y > 230) continue;
            if (n <= 1 || Lines[n] == "LUX VALENTINE") f.DrawRainbow(sb, Lines[n], new Vector2(240 - f.Measure(Lines[n]).X / 2, y), _time);
            else f.DrawCentered(sb, Lines[n], 240, y, Ui.Bone);
        }
        if (scroll > Lines.Length * 14 + 60)
        {
            int items = _state.Inventory.Counts.Count;
            f.DrawCentered(sb, $"Time {TimeSpan.FromSeconds(_state.PlayTime):h\\:mm\\:ss}   Items {items}/{Items.ItemDatabase.All.Count}   Deaths {_state.Deaths}", 240, 100, Color.White);
            f.DrawCentered(sb, "Press Confirm", 240, 120, Ui.Dim);
        }
        sb.End();
    }
}
