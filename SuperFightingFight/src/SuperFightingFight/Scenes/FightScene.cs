using Microsoft.Xna.Framework;
using SuperFightingFight.Core;
using SuperFightingFight.Rendering;

namespace SuperFightingFight.Scenes;

/// <summary>Who fights, where, and under which mode.</summary>
public sealed record FightSetup(GameMode Mode, Difficulty Difficulty, Character Left, Character Right, Stage Stage, int ArcadeStep = 0)
{
    public const int ArcadeLength = 5;

    /// <summary>The ladder is every second fighter after the player's choice, one per stage.</summary>
    public static FightSetup Arcade(Difficulty difficulty, Character player, int step)
    {
        var start = Roster.All.ToList().IndexOf(player);
        var rival = Roster.All[(start + 1 + (step * 2)) % Roster.All.Count];
        return new(GameMode.Arcade, difficulty, player, rival, Core.Stage.All[step], step);
    }
}

/// <summary>Runs a match and presents it.</summary>
public sealed class FightScene : Scene
{
    private const float GroundY = 650;

    private readonly FightSetup _setup;
    private readonly Match _match;
    private readonly CpuPlayer?[] _cpu = new CpuPlayer?[2];
    private readonly Effects _effects = new();
    private float _cameraX;
    private float _zoom = 1;
    private string _banner = "";
    private int _bannerFrames;
    private string _moveName = "";
    private int _moveNameFrames;
    private int _moveNameSide;
    private int _flash;
    private bool _paused;
    private bool _moveList;
    private int _menu;

    public FightScene(FightingGame game, FightSetup setup) : base(game)
    {
        _setup = setup;
        _match = new Match(setup.Left, setup.Right, new MatchRules(Training: setup.Mode == GameMode.Training));
        var seed = Environment.TickCount;
        if (setup.Mode is GameMode.Watch)
        {
            _cpu[0] = new CpuPlayer(setup.Difficulty, seed);
        }

        if (setup.Mode is GameMode.Watch or GameMode.VersusCpu or GameMode.Arcade)
        {
            _cpu[1] = new CpuPlayer(setup.Difficulty, seed + 1);
        }
    }

    private bool Finished => _match.Phase == MatchPhase.Finished;

    private bool PlayerWon => _match.Winner == _match.Fighters[0];

    private string[] MenuItems
    {
        get
        {
            if (!Finished)
            {
                return ["RESUME", "MOVE LIST", "RESTART", "CHARACTER SELECT", "MAIN MENU"];
            }

            if (_setup.Mode != GameMode.Arcade)
            {
                return ["REMATCH", "CHARACTER SELECT", "MAIN MENU"];
            }

            if (!PlayerWon)
            {
                return ["CONTINUE", "MAIN MENU"];
            }

            return _setup.ArcadeStep + 1 < FightSetup.ArcadeLength ? ["NEXT OPPONENT", "MAIN MENU"] : ["MAIN MENU"];
        }
    }

    public override void Update()
    {
        Game.Audio.Music(_setup.Stage);
        if (_paused)
        {
            Time++;
            UpdatePause();
            return;
        }

        if (!Finished && Controls.Pause)
        {
            _paused = true;
            _menu = 0;
            return;
        }

        Advance(Controls.Held(0), Controls.Held(1));
        if (Finished && _match.PhaseFrame > 90)
        {
            UpdateMenu();
        }
    }

    private void Advance(Buttons left, Buttons right)
    {
        Time++;
        _match.Step(_cpu[0]?.Next(_match, 0) ?? left, _cpu[1]?.Next(_match, 1) ?? right);
        foreach (var e in _match.Events)
        {
            React(e);
        }

        _effects.Update();
        _bannerFrames--;
        _moveNameFrames--;
        _flash--;
        FollowCamera();
        foreach (var fighter in _match.Fighters)
        {
            if (fighter.State == FighterState.ChargeSpirit && Time % 3 == 0)
            {
                _effects.Burst(new(fighter.Position.X, -40), fighter.Character.Palette.Energy.ToColor(), 3, 3);
            }
        }
    }

    /// <summary>Runs ahead without input, or holding each given input in turn, for screen captures.</summary>
    public void Simulate(int frames, params ReadOnlySpan<Buttons> script)
    {
        for (var i = 0; i < frames; i++)
        {
            var held = i / 2 < script.Length ? script[i / 2] : Buttons.None;
            if (script.Length > 0)
            {
                // Scripted frames drive the left fighter directly.
                _cpu[0] = null;
                _cpu[1] = null;
            }

            Advance(held, Buttons.None);
        }
    }

    public void ShowMoveList() => (_paused, _moveList) = (true, true);

    private static Vector2 Draw2D(System.Numerics.Vector2 p) => new(p.X, -p.Y);

    private void React(MatchEvent matchEvent)
    {
        var audio = Game.Audio;
        switch (matchEvent)
        {
            case Hit hit:
                var strength = (int)hit.Strength + 1;
                _effects.Impact(Draw2D(hit.Position), strength, new Color(255, 190, 60));
                audio.Play(hit.Strength == Strength.Light ? Sound.HitLight : Sound.HitHeavy);
                break;
            case Blocked blocked:
                _effects.Impact(Draw2D(blocked.Position), 1, new Color(110, 190, 255));
                audio.Play(Sound.Block);
                break;
            case Swing swing:
                audio.Play(Sound.Swing, 0.4f + (0.3f * (int)swing.Strength));
                break;
            case SpecialStarted started:
                _moveName = (started.Enhanced ? "EX " : "") + started.Name;
                _moveNameFrames = started.Super ? 100 : 60;
                _moveNameSide = started.Fighter.Side;
                audio.Play(started.Super ? Sound.Super : Sound.Special);
                if (started.Super)
                {
                    _flash = 45;
                }

                break;
            case Landed landed:
                _effects.Burst(Draw2D(landed.Position), new Color(200, 190, 180) * 0.7f, landed.Hard ? 14 : 5, landed.Hard ? 6 : 3);
                if (landed.Hard)
                {
                    _effects.Jolt(8);
                    audio.Play(Sound.Land);
                }

                break;
            case Vanished vanished:
                _effects.Burst(Draw2D(vanished.Position) + new Vector2(0, -100), new Color(190, 120, 255), 24, 6);
                audio.Play(Sound.Vanish);
                break;
            case Announce announce:
                _banner = announce.Text;
                _bannerFrames = announce.Frames;
                if (announce.Text == "FIGHT!")
                {
                    audio.Play(Sound.Bell);
                }

                break;
            case KnockOut:
                audio.Play(Sound.Knockout);
                _effects.Jolt(18);
                break;
        }
    }

    // Closes in when the fighters are near each other and pulls back when they separate.
    private void FollowCamera()
    {
        var a = _match.Fighters[0].Position;
        var b = _match.Fighters[1].Position;
        var gap = MathF.Abs(a.X - b.X);
        var height = MathF.Max(a.Y, b.Y);
        var zoom = MathHelper.Clamp(1.42f - ((gap - 260) / 900), 1.05f, 1.42f);
        zoom = MathF.Max(1.05f, MathF.Min(zoom, (GroundY - 130) / (240 + height)));
        _zoom = MathHelper.Lerp(_zoom, zoom, 0.08f);
        var half = 640 / _zoom;
        var limit = MathF.Max(0, Match.HalfWidth + 80 - half);
        _cameraX = MathHelper.Lerp(_cameraX, MathHelper.Clamp((a.X + b.X) / 2, -limit, limit), 0.15f);
    }

    private void UpdatePause()
    {
        if (_moveList)
        {
            if (Controls.Cancel || Controls.Confirm(0) || Controls.Confirm(1))
            {
                _moveList = false;
            }

            return;
        }

        if (Controls.Cancel || Controls.Pause)
        {
            _paused = false;
            return;
        }

        UpdateMenu();
    }

    private void UpdateMenu()
    {
        var items = MenuItems;
        _menu = Scroll(Math.Min(_menu, items.Length - 1), items.Length, Buttons.Up, Buttons.Down);
        if (!Controls.Confirm(0) && !Controls.Confirm(1))
        {
            return;
        }

        Game.Audio.Play(Sound.Select);
        switch (items[_menu])
        {
            case "RESUME":
                _paused = false;
                break;
            case "MOVE LIST":
                _moveList = true;
                break;
            case "RESTART" or "REMATCH" or "CONTINUE":
                Game.Show(new FightScene(Game, _setup));
                break;
            case "NEXT OPPONENT":
                Game.Show(new FightScene(Game, FightSetup.Arcade(_setup.Difficulty, _setup.Left, _setup.ArcadeStep + 1)));
                break;
            case "CHARACTER SELECT":
                Game.Show(new SelectScene(Game, _setup.Mode, _setup.Difficulty));
                break;
            default:
                Game.Show(new TitleScene(Game, _setup.Difficulty));
                break;
        }
    }

    public override void Draw(Canvas canvas)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        var shake = new Vector2(MathF.Sin(Time * 2.1f), MathF.Cos(Time * 2.7f)) * _effects.Shake;
        canvas.Camera(1.04f, shake - new Vector2(25, 14));
        DrawBackdrop(canvas, _setup.Stage.Theme, _cameraX);

        canvas.ResetCamera();
        if (_match.SuperFreeze > 0 || _flash > 0)
        {
            canvas.Rect(0, 0, 1280, 720, new Color(10, 0, 30) * 0.65f);
        }

        if (Game.Fancy)
        {
            var lighting = FancyArt.Lighting(_setup.Stage.Theme);
            Game.Fighters.Rim = lighting.RimColor;
            Game.Fighters.LightTint = lighting.FighterTint;
        }
        else
        {
            Game.Fighters.LightTint = Color.White;
            Game.Fighters.Rim = _setup.Stage.Theme switch
            {
                StageTheme.NeonHarbor => new(255, 80, 190),
                StageTheme.MapleTemple => new(255, 170, 90),
                StageTheme.FrozenShrine => new(150, 220, 255),
                StageTheme.MoonCathedral => new(200, 110, 190),
                _ => new(255, 220, 150),
            };
        }
        canvas.Camera(_zoom, new Vector2(640 - (_cameraX * _zoom), GroundY) + shake);
        DrawWorld(canvas);
        canvas.ResetCamera();
        DrawHud(canvas);

        if (Finished)
        {
            DrawResult(canvas);
        }
        else if (_moveList)
        {
            DrawMoveList(canvas);
        }
        else if (_paused)
        {
            canvas.Rect(0, 0, 1280, 720, Color.Black * 0.6f);
            canvas.Centered("PAUSED", 640, 190, 8, Gold);
            DrawMenu(canvas, 320);
        }
    }

    private void DrawWorld(Canvas canvas)
    {
        var fighters = _match.Fighters;
        var lighting = FancyArt.Lighting(_setup.Stage.Theme);
        foreach (var f in fighters)
        {
            var heightFactor = MathF.Max(0.4f, 1 - (f.Position.Y / 500));
            var width = 70 * f.Character.Bulk * heightFactor;
            if (Game.Fancy)
            {
                // Directional cast shadow + tight soft ambient-occlusion contact shadow to ground the fighter.
                var castOffset = new Vector2(lighting.ShadowDirection.X * (22 + (f.Position.Y * 0.25f)), 4 + (lighting.ShadowDirection.Y * 14));
                canvas.Glow(new Vector2(f.Position.X, 4) + castOffset, width * 1.15f, width * 0.20f, Color.Black * (lighting.ShadowOpacity * 0.72f * heightFactor), Color.Transparent);
                canvas.Glow(new Vector2(f.Position.X, 4), width * 0.85f, width * 0.14f, Color.Black * (lighting.ShadowOpacity * heightFactor), Color.Transparent);
            }
            else
            {
                canvas.Ellipse(new(f.Position.X, 4), width, width * 0.16f, Color.Black * 0.45f);
            }
        }

        foreach (var e in _match.Eruptions)
        {
            DrawEruption(canvas, e);
        }

        // The attacker is drawn in front.
        var front = fighters[1].State is FighterState.Attack or FighterState.Special ? 1 : 0;
        foreach (var f in (Fighter[])[fighters[1 - front], fighters[front]])
        {
            DrawFighter(canvas, f);
        }

        foreach (var shot in _match.Shots)
        {
            if (shot.Delay == 0)
            {
                DrawShot(canvas, shot);
            }
        }

        _effects.Draw(canvas);
    }

    private void DrawFighter(Canvas canvas, Fighter f)
    {
        var feet = Draw2D(f.Position);
        var energy = f.Character.Palette.Energy.ToColor();
        var mirror = f.Side == 1 && f.Character == _match.Fighters[0].Character;
        var pose = Poses.For(f, Time);

        if (f.State == FighterState.ChargeSpirit || (f.Super && f.State == FighterState.Special) || f.Meter >= Fighter.MaxMeter && !_setup.Mode.Equals(GameMode.Training))
        {
            var pulse = 1 + (MathF.Sin(Time * 0.3f) * 0.12f);
            canvas.Glow(feet + new Vector2(0, -100), 80 * pulse, 130 * pulse, energy * 0.45f, Color.Transparent);
        }

        var teleporting = f.State == FighterState.Special && f.Special?.Action is Teleport && f.StateFrame > 6 && f.StateFrame < 20;

        var fast = f.State is FighterState.Dash or FighterState.BackDash || (f.State == FighterState.Special && f.Special?.Action is Rush or Rising or Dive);
        if (!teleporting)
        {
            var hurt = f.State is FighterState.Hitstun or FighterState.Juggled && f.StateFrame < 4;
            var sprite = Game.Fighters.Draw(canvas, f.Character, feet, f.Facing, pose, Time, mirror, hurt ? Color.White : null);

            // Afterimages for fast movement, then the figure again on top of them.
            if (fast)
            {
                for (var i = 2; i >= 1; i--)
                {
                    var offset = Draw2D(f.Velocity * (i * 3)) * canvas.Scale;
                    canvas.Image(sprite.Texture, sprite.Position - offset, Color.Lerp(energy, Color.White, 0.3f) * (0.5f / i), sprite.Scale, sprite.Flip);
                }

                var topTint = Game.Fancy
                    ? mirror
                        ? new Color(Game.Fighters.LightTint.ToVector3() * new Vector3(0.65f, 0.75f, 1f))
                        : Game.Fighters.LightTint
                    : Color.White;
                canvas.Image(sprite.Texture, sprite.Position, topTint, sprite.Scale, sprite.Flip);
            }
        }

        if (f.State == FighterState.Dizzy)
        {
            for (var i = 0; i < 3; i++)
            {
                var (sin, cos) = MathF.SinCos((Time * 0.12f) + (i * MathF.Tau / 3));
                canvas.Text("+", feet.X + (cos * 40) - 5, feet.Y - (195 * f.Character.Height) + (sin * 10), 3, Color.Yellow);
            }
        }

        if (f.State == FighterState.Special && f.Special?.Action is Beam beam && f.Move is { } move && f.StateFrame >= move.Startup && f.StateFrame < move.Startup + move.Active)
        {
            var start = feet + new Vector2(f.Facing * 60, -beam.Height * f.Character.Height);
            var end = start + new Vector2(f.Facing * 900, 0);
            var wobble = 1 + (MathF.Sin(Time * 0.9f) * 0.08f);
            var radius = beam.Thickness / 2 * wobble;
            canvas.Capsule(start, end, radius, radius * 1.15f, energy * 0.55f);
            canvas.Capsule(start, end, radius * 0.65f, radius * 0.75f, energy);
            canvas.Capsule(start, end, radius * 0.3f, radius * 0.35f, Color.White);
            canvas.Circle(start, radius * 1.3f, energy * 0.7f);
        }
    }

    private void DrawShot(Canvas canvas, Shot shot)
    {
        var p = Draw2D(shot.Position);
        var energy = shot.Owner.Character.Palette.Energy.ToColor();
        var r = shot.Radius;
        var back = new Vector2(-Math.Sign(shot.Velocity.X) * r * 2.4f, shot.Velocity.Y * 2);
        canvas.Glow(p, r * 2, r * 2, energy * 0.6f, Color.Transparent);
        canvas.Capsule(p, p + back, r * 0.8f, 1, energy * 0.7f);
        canvas.Circle(p, r * 0.85f, energy);
        canvas.Circle(p, r * 0.45f, Color.White);
        for (var i = 0; i < 3; i++)
        {
            var (sin, cos) = MathF.SinCos((shot.Age * 0.4f) + (i * 2.1f));
            canvas.Circle(p + (new Vector2(cos, sin) * r * 1.2f), r * 0.16f, Color.White);
        }
    }

    private void DrawEruption(Canvas canvas, Eruption e)
    {
        var energy = e.Owner.Character.Palette.Energy.ToColor();
        if (e.Delay > 0)
        {
            canvas.Ellipse(new(e.X, 0), e.Width * 0.6f, 12, energy * (Time / 3 % 2 == 0 ? 0.8f : 0.4f));
            return;
        }

        var grow = MathF.Min(1, e.Age / 6f);
        var fade = MathF.Min(1, (30 - e.Age) / 12f);
        for (var i = -2; i <= 2; i++)
        {
            var x = e.X + (i * e.Width * 0.2f);
            var height = e.Height * grow * (1 - (MathF.Abs(i) * 0.22f));
            var half = e.Width * 0.17f;
            canvas.Triangle(new(x - half, 0), new(x, -height), new(x + half, 0), energy * fade);
            canvas.Triangle(new(x - (half * 0.4f), 0), new(x, -height * 0.7f), new(x + (half * 0.4f), 0), Color.White * (0.8f * fade));
        }
    }

    private void DrawHud(Canvas canvas)
    {
        foreach (var f in _match.Fighters)
        {
            var right = f.Side == 1;
            const float Width = 500;
            var x = right ? 1280 - 40 - Width : 40;

            // Bars drain towards the centre of the screen.
            void Bar(float y, float height, float fraction, Color color)
            {
                var w = (Width - 6) * Math.Clamp(fraction, 0, 1);
                canvas.Rect(right ? x + 3 : x + Width - 3 - w, y + 3, w, height - 6, color);
            }

            canvas.Rect(x, 26, Width, 32, new Color(10, 8, 16) * 0.85f);
            Bar(26, 32, f.TrailingHealth / f.Character.Health, new(220, 60, 50));
            Bar(26, 32, f.Health / (float)f.Character.Health, f.Desperate && Time / 8 % 2 == 0 ? new Color(255, 120, 40) : new Color(255, 214, 60));
            canvas.Frame(x, 26, Width, 32, 3, Color.White);

            canvas.Rect(x, 62, Width, 16, new Color(10, 8, 16) * 0.85f);
            var tired = f.Spirit < 25;
            Bar(62, 16, f.Spirit / Fighter.MaxSpirit, tired ? new Color(150, 90, 170) : new Color(70, 200, 240));
            canvas.Frame(x, 62, Width, 16, 2, Color.White * 0.7f);

            var name = f.Character.Name;
            canvas.Text(name, right ? x + Width - Canvas.Measure(name, 3) : x, 88, 3, Color.White);
            for (var i = 0; i < _match.Rules.RoundsToWin; i++)
            {
                var cx = right ? x + 14 + (i * 30) : x + Width - 14 - (i * 30);
                canvas.Circle(new(cx, 98), 10, i < f.RoundsWon ? Gold : new Color(40, 34, 50));
                canvas.Ring(new(cx, 98), 11, 2, Color.White);
            }

            // Super meter.
            var meterX = right ? 1280 - 40 - 330 : 40;
            canvas.Rect(meterX, 678, 330, 22, new Color(10, 8, 16) * 0.85f);
            var fill = 324 * f.Meter / Fighter.MaxMeter;
            var ready = f.SuperReady && Time / 6 % 2 == 0;
            canvas.Rect(right ? meterX + 327 - fill : meterX + 3, 681, fill, 16, ready ? Color.White : new Color(240, 90, 170));
            for (var i = 1; i < 4; i++)
            {
                canvas.Rect(meterX + (i * 82.5f), 678, 2, 22, Color.White * 0.6f);
            }

            canvas.Frame(meterX, 678, 330, 22, 2, Color.White);
            var label = f.SuperReady ? "SUPER READY" : "SUPER";
            canvas.Text(label, right ? meterX + 330 - Canvas.Measure(label, 2) : meterX, 658, 2, f.SuperReady ? Gold : Color.White);

            if (f.ComboDisplay > 0)
            {
                var hits = $"{f.ComboCount} HITS";
                canvas.Text(hits, right ? 1280 - 50 - Canvas.Measure(hits, 4) : 50, 190, 4, Gold);
            }
        }

        canvas.Rect(548, 22, 184, 86, new Color(10, 8, 16) * 0.55f);
        var clock = _match.Rules.Training ? "--" : _match.SecondsLeft.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        canvas.Centered(clock, 640, 30, 6, _match.SecondsLeft <= 10 && !_match.Rules.Training ? Color.OrangeRed : Color.White);
        var stage = _setup.Mode == GameMode.Arcade ? $"ARCADE {_setup.ArcadeStep + 1}/{FightSetup.ArcadeLength}" : _setup.Stage.Name;
        canvas.Centered(stage, 640, 88, 2, Color.White * 0.85f);

        if (_moveNameFrames > 0)
        {
            var width = Canvas.Measure(_moveName, 3);
            canvas.Text(_moveName, _moveNameSide == 0 ? 50 : 1280 - 50 - width, 140, 3, new Color(255, 240, 160));
        }

        if (_bannerFrames > 0 && !Finished)
        {
            var size = 11 + MathF.Max(0, _bannerFrames - 70) * 0.4f;
            canvas.Centered(_banner, 640, 270, size, Gold);
        }
    }

    private void DrawMenu(Canvas canvas, float top)
    {
        var items = MenuItems;
        for (var i = 0; i < items.Length; i++)
        {
            var selected = i == Math.Min(_menu, items.Length - 1);
            var y = top + (i * 52);
            if (selected)
            {
                canvas.Rect(430, y - 10, 420, 42, new Color(190, 40, 70));
            }

            canvas.Centered(items[i], 640, y, 3, selected ? Color.White : Dim);
        }
    }

    private void DrawResult(Canvas canvas)
    {
        canvas.Rect(0, 130, 1280, 510, Color.Black * 0.7f);
        var winner = _match.Winner;
        var champion = _setup.Mode == GameMode.Arcade && PlayerWon && _setup.ArcadeStep + 1 == FightSetup.ArcadeLength;
        canvas.Centered(champion ? "YOU ARE THE CHAMPION!" : winner is null ? "DRAW GAME" : $"{winner.Character.Name} WINS", 640, 170, 7, Gold);
        if (winner is not null)
        {
            canvas.Camera(1.2f, new Vector2(230, 600));
            Game.Fighters.Draw(canvas, winner.Character, Vector2.Zero, 1, Poses.For(winner, Time), Time);
            canvas.ResetCamera();
        }

        if (_match.PhaseFrame > 90)
        {
            DrawMenu(canvas, 320);
        }
    }

    private void DrawMoveList(Canvas canvas)
    {
        canvas.Rect(0, 0, 1280, 720, Color.Black * 0.88f);
        canvas.Centered("MOVE LIST", 640, 30, 6, Gold);
        for (var side = 0; side < 2; side++)
        {
            var character = _match.Fighters[side].Character;
            var x = 60 + (side * 620);
            canvas.Text(character.Name, x, 110, 5, side == 0 ? new Color(255, 120, 120) : new Color(120, 180, 255));
            var y = 180;
            foreach (var special in character.Specials.Append(character.Super))
            {
                var super = special == character.Super;
                canvas.Text((super ? "SUPER: " : "") + special.Move.Name, x, y, 3, super ? Gold : Color.White);
                canvas.Text(special.Command, x, y + 30, 2, Dim);
                y += 86;
            }
        }

        canvas.Centered("DIRECTIONS ASSUME YOU FACE RIGHT", 640, 610, 2, Color.White);
        canvas.Centered("PRESS ENTER TO GO BACK", 640, 660, 2, Dim);
    }
}
