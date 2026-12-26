using Microsoft.Xna.Framework;
using SuperFightingFight.Core;
using SuperFightingFight.Rendering;

namespace SuperFightingFight.Scenes;

public enum GameMode
{
    Arcade,
    Versus,
    VersusCpu,
    Training,
    Watch,
}

public sealed class TitleScene(FightingGame game, Difficulty difficulty = Difficulty.Normal) : Scene(game)
{
    private Difficulty _difficulty = difficulty;
    private int _index;
    private bool _controls;

    private string[] Items =>
    [
        "ARCADE", "VERSUS - 2 PLAYERS", "VERSUS CPU", "TRAINING", "WATCH CPU FIGHT",
        $"< CPU: {_difficulty.ToString().ToUpperInvariant()} >", "CONTROLS", "QUIT",
    ];

    public override void Update()
    {
        base.Update();
        Game.Audio.Music(null);
        if (_controls)
        {
            _controls = !(Controls.Cancel || Controls.Confirm(0) || Controls.Confirm(1));
            return;
        }

        _index = Scroll(_index, Items.Length, Buttons.Up, Buttons.Down);
        if (_index == 5)
        {
            _difficulty = (Difficulty)Scroll((int)_difficulty, 3, Buttons.Left, Buttons.Right);
        }

        if (!Controls.Confirm(0) && !Controls.Confirm(1))
        {
            return;
        }

        Game.Audio.Play(Sound.Select);
        switch (_index)
        {
            case 5:
                _difficulty = (Difficulty)(((int)_difficulty + 1) % 3);
                break;
            case 6:
                _controls = true;
                break;
            case 7:
                Game.Exit();
                break;
            default:
                Game.Show(new SelectScene(Game, (GameMode)_index, _difficulty));
                break;
        }
    }

    public override void Draw(Canvas canvas)
    {
        DrawBackdrop(canvas, StageTheme.NeonHarbor, MathF.Sin(Time * 0.005f) * 200);
        canvas.Rect(0, 0, 1280, 720, Color.Black * 0.45f);
        if (_controls)
        {
            DrawControls(canvas);
            return;
        }

        canvas.Centered("SUPER", 640, 46, 8, Color.White);
        canvas.Centered("FIGHTING FIGHT", 640, 116, 13, Gold);
        var items = Items;
        for (var i = 0; i < items.Length; i++)
        {
            var selected = i == _index;
            var y = 260 + (i * 48);
            if (selected)
            {
                canvas.Rect(430, y - 9, 420, 40, new Color(190, 40, 70) * 0.85f);
            }

            canvas.Centered(items[i], 640, y, 3, selected ? Color.White : Dim);
        }

        Game.Fighters.Draw(canvas, Roster.All[0], new(210, 660), 1, Poses.Stance, Time);
        Game.Fighters.Draw(canvas, Roster.All[5], new(1070, 660), -1, Poses.Stance, Time);
        var version = typeof(TitleScene).Assembly.GetName().Version?.ToString(3);
        canvas.Text($"V{version}", 16, 16, 2, Dim);
        canvas.Centered("UP/DOWN TO CHOOSE, ENTER OR PUNCH TO CONFIRM.  M: SOUND  F10: FANCY  F11: FULL SCREEN", 640, 692, 2, Dim);
        if (Game.Fancy)
        {
            canvas.Centered("STAGE MUSIC BY KEVIN MACLEOD (INCOMPETECH.COM), CC BY 4.0", 640, 668, 2, Dim);
        }
    }

    private static void DrawControls(Canvas canvas)
    {
        canvas.Centered("CONTROLS", 640, 34, 6, Gold);
        string[][] rows =
        [
            ["", "PLAYER 1", "PLAYER 2", "GAMEPAD"],
            ["MOVE", "W A S D", "ARROWS", "STICK / D-PAD"],
            ["PUNCH L M H", "F G H", "K L ;", "X Y RB"],
            ["KICK L M H", "V B N", ", . /", "A B RT"],
        ];
        for (var r = 0; r < rows.Length; r++)
        {
            for (var col = 0; col < 4; col++)
            {
                canvas.Text(rows[r][col], 150 + (col * 270), 112 + (r * 38), 3, r == 0 || col == 0 ? Gold : Color.White);
            }
        }

        string[] tips =
        [
            "BLOCK: HOLD AWAY. LOW ATTACKS NEED A CROUCH GUARD, JUMP ATTACKS A STANDING ONE.",
            "THROW: NEXT TO THEM, HOLD LEFT OR RIGHT AND PRESS HEAVY PUNCH.",
            "DASH: TAP A DIRECTION TWICE. SOME FIGHTERS CAN ALSO DASH IN THE AIR.",
            "CHAIN: ON HIT, LIGHT > MEDIUM > HEAVY > SPECIAL.",
            "SPIRIT: SPECIALS DRAIN IT. HOLD HEAVY PUNCH + HEAVY KICK TO RECHARGE.",
            "TAUNT: MEDIUM PUNCH + MEDIUM KICK DRAINS THEIR SPIRIT.",
            "ENHANCED SPECIAL: PRESS TWO PUNCHES OR KICKS. COSTS 1/4 OF THE SUPER BAR.",
            "SUPER: NEEDS A FULL BAR, OR ONCE A ROUND WHEN YOUR HEALTH IS LOW.",
            "ESC: PAUSE AND MOVE LIST.",
        ];
        for (var i = 0; i < tips.Length; i++)
        {
            canvas.Text(tips[i], 150, 292 + (i * 38), 2, Color.White);
        }

        canvas.Centered("PRESS ENTER TO GO BACK", 640, 676, 2, Dim);
    }
}
