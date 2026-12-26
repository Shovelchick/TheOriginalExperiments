using Microsoft.Xna.Framework;
using SuperFightingFight.Core;
using SuperFightingFight.Rendering;

namespace SuperFightingFight.Scenes;

/// <summary>Character select, followed by stage select except in arcade mode.</summary>
public sealed class SelectScene(FightingGame game, GameMode mode, Difficulty difficulty) : Scene(game)
{
    private const int Columns = 5;

    private readonly int[] _cursor = [0, 4];
    private readonly bool[] _locked = new bool[2];
    private int _stage;

    private bool ChoosingStage => _locked[0] && (_locked[1] || mode == GameMode.Arcade);

    // With one human, the first controller picks both fighters in turn.
    private bool Active(int side) => !_locked[side] && (mode == GameMode.Versus || side == 0 || (_locked[0] && mode != GameMode.Arcade));

    public override void Update()
    {
        base.Update();
        Game.Audio.Music(null);
        if (Controls.Cancel)
        {
            if (_locked[0] || _locked[1])
            {
                _locked[0] = _locked[1] = false;
            }
            else
            {
                Game.Show(new TitleScene(Game, difficulty));
            }

            return;
        }

        if (ChoosingStage)
        {
            _stage = Scroll(_stage, Stage.All.Count, Buttons.Left, Buttons.Right);
            if (Controls.Confirm(0) || Controls.Confirm(1))
            {
                Start(Stage.All[_stage]);
            }

            return;
        }

        // Decide who may act before anyone locks in, so one press cannot choose twice.
        bool[] active = [Active(0), Active(1)];
        for (var side = 0; side < 2; side++)
        {
            if (!active[side])
            {
                continue;
            }

            var player = mode == GameMode.Versus ? side : 0;
            var index = _cursor[side];
            index = Scroll(index, Roster.All.Count, Buttons.Left, Buttons.Right, player);
            index = Scroll(index, Roster.All.Count, Buttons.Up, Buttons.Down, player) is var vertical && vertical != index
                ? (index + Columns) % Roster.All.Count
                : index;
            _cursor[side] = index;
            if (Controls.Confirm(player))
            {
                _locked[side] = true;
                Game.Audio.Play(Sound.Select);
                if (mode == GameMode.Arcade)
                {
                    Start(Stage.All[0]);
                }
            }
        }
    }

    private void Start(Stage stage)
    {
        Game.Audio.Play(Sound.Select);
        var player = Roster.All[_cursor[0]];
        var setup = mode == GameMode.Arcade
            ? FightSetup.Arcade(difficulty, player, 0)
            : new FightSetup(mode, difficulty, player, Roster.All[_cursor[1]], stage);
        Game.Show(new FightScene(Game, setup));
    }

    public override void Draw(Canvas canvas)
    {
        canvas.Gradient(0, 0, 1280, 720, new(30, 16, 56), new(8, 8, 20));
        if (ChoosingStage)
        {
            var stage = Stage.All[_stage];
            DrawBackdrop(canvas, stage.Theme, MathF.Sin(Time * 0.01f) * 220);
            canvas.Rect(0, 0, 1280, 110, Color.Black * 0.6f);
            canvas.Centered("CHOOSE THE STAGE", 640, 34, 6, Gold);
            canvas.Rect(0, 600, 1280, 120, Color.Black * 0.6f);
            canvas.Centered($"<  {stage.Name}  >", 640, 626, 5, Color.White);
            canvas.Centered(stage.Location, 640, 682, 2, Dim);
            return;
        }

        canvas.Centered("CHOOSE YOUR FIGHTER", 640, 24, 5, Gold);
        for (var i = 0; i < Roster.All.Count; i++)
        {
            var character = Roster.All[i];
            var x = 330 + (i % Columns * 126);
            var y = 500 + (i / Columns * 104);
            canvas.Rect(x, y, 116, 96, character.Palette.Energy.ToColor() * 0.25f);

            Game.Fighters.Portrait(canvas, character, new Rectangle(x, y, 116, 80));
            canvas.Rect(x, y + 80, 116, 16, Color.Black * 0.75f);
            canvas.Centered(character.Name, x + 58, y + 82, 1.5f, Color.White);
            for (var side = 0; side < 2; side++)
            {
                if (_cursor[side] == i && (_locked[side] || Active(side)))
                {
                    var color = side == 0 ? new Color(255, 80, 80) : new Color(80, 160, 255);
                    canvas.Frame(x - 3 + (side * 4), y - 3 + (side * 4), 122 - (side * 8), 102 - (side * 8), 4, color * (_locked[side] || Time / 8 % 2 == 0 ? 1 : 0.5f));
                }
            }
        }

        Preview(canvas, 0, 170, 1);
        if (_locked[0] || mode == GameMode.Versus)
        {
            if (mode != GameMode.Arcade)
            {
                Preview(canvas, 1, 1110, -1);
            }
        }

        var prompt = mode switch
        {
            GameMode.Versus => "EACH PLAYER MOVES AND PRESSES A PUNCH",
            GameMode.Arcade => "BEAT FIVE RIVALS ACROSS FIVE STAGES",
            _ => _locked[0] ? "NOW CHOOSE THE OPPONENT" : "PRESS ENTER OR PUNCH TO LOCK IN",
        };
        canvas.Centered(prompt, 640, 466, 2, Dim);
    }

    private void Preview(Canvas canvas, int side, float x, int facing)
    {
        var character = Roster.All[_cursor[side]];
        var mirror = side == 1 && _cursor[0] == _cursor[1];
        canvas.Ellipse(new(x, 402), 100, 16, Color.Black * 0.5f);
        canvas.Camera(1.25f, new Vector2(x, 402));
        Game.Fighters.Draw(canvas, character, Vector2.Zero, facing, Poses.Stance, Time, mirror);
        canvas.ResetCamera();

        var centre = side == 0 ? 450 : 830;
        canvas.Centered(character.Name, centre, 96, 5, side == 0 ? new Color(255, 120, 120) : new Color(120, 180, 255));
        canvas.Centered(character.Title, centre, 140, 2, Gold);
        var words = character.Bio.Split(' ');
        var line = "";
        var y = 172;
        foreach (var word in words)
        {
            if ((line + word).Length > 28)
            {
                canvas.Centered(line.TrimEnd(), centre, y, 1.8f, Color.White);
                line = "";
                y += 20;
            }

            line += word + " ";
        }

        canvas.Centered(line.TrimEnd(), centre, y, 1.8f, Color.White);
        var moveY = 290;
        foreach (var special in character.Specials)
        {
            canvas.Centered(special.Move.Name, centre, moveY, 2, Dim);
            moveY += 26;
        }

        canvas.Centered(character.Super.Move.Name, centre, moveY + 6, 2, Gold);
    }
}
