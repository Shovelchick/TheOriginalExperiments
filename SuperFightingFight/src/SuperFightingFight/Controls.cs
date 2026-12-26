using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SuperFightingFight.Core;
using Buttons = SuperFightingFight.Core.Buttons;

namespace SuperFightingFight;

/// <summary>Reads both players from the keyboard and gamepads, and tracks fresh presses.</summary>
public sealed class Controls
{
    private static readonly (Keys Key, Buttons Button)[][] KeyMaps =
    [
        [
            (Keys.A, Buttons.Left), (Keys.D, Buttons.Right), (Keys.W, Buttons.Up), (Keys.S, Buttons.Down),
            (Keys.F, Buttons.LightPunch), (Keys.G, Buttons.MediumPunch), (Keys.H, Buttons.HeavyPunch),
            (Keys.V, Buttons.LightKick), (Keys.B, Buttons.MediumKick), (Keys.N, Buttons.HeavyKick),
        ],
        [
            (Keys.Left, Buttons.Left), (Keys.Right, Buttons.Right), (Keys.Up, Buttons.Up), (Keys.Down, Buttons.Down),
            (Keys.K, Buttons.LightPunch), (Keys.L, Buttons.MediumPunch), (Keys.OemSemicolon, Buttons.HeavyPunch),
            (Keys.OemComma, Buttons.LightKick), (Keys.OemPeriod, Buttons.MediumKick), (Keys.OemQuestion, Buttons.HeavyKick),
            (Keys.NumPad4, Buttons.LightPunch), (Keys.NumPad5, Buttons.MediumPunch), (Keys.NumPad6, Buttons.HeavyPunch),
            (Keys.NumPad1, Buttons.LightKick), (Keys.NumPad2, Buttons.MediumKick), (Keys.NumPad3, Buttons.HeavyKick),
        ],
    ];

    private readonly Buttons[] _held = new Buttons[2];
    private readonly Buttons[] _previous = new Buttons[2];
    private KeyboardState _keys;
    private KeyboardState _lastKeys;
    private bool _padStart, _lastPadStart, _padBack, _lastPadBack;

    public void Update()
    {
        _lastKeys = _keys;
        _keys = Keyboard.GetState();
        (_lastPadStart, _lastPadBack) = (_padStart, _padBack);
        _padStart = _padBack = false;

        for (var player = 0; player < 2; player++)
        {
            var buttons = Buttons.None;
            foreach (var (key, button) in KeyMaps[player])
            {
                if (_keys.IsKeyDown(key))
                {
                    buttons |= button;
                }
            }

            var pad = GamePad.GetState((PlayerIndex)player);
            if (pad.IsConnected)
            {
                buttons |= FromPad(pad);
                _padStart |= pad.Buttons.Start == ButtonState.Pressed;
                _padBack |= pad.Buttons.Back == ButtonState.Pressed;
            }

            _previous[player] = _held[player];
            _held[player] = buttons;
        }
    }

    private static Buttons FromPad(GamePadState pad)
    {
        var stick = pad.ThumbSticks.Left;
        var buttons = Buttons.None;
        void Add(bool down, Buttons button) => buttons |= down ? button : Buttons.None;

        Add(pad.DPad.Left == ButtonState.Pressed || stick.X < -0.4f, Buttons.Left);
        Add(pad.DPad.Right == ButtonState.Pressed || stick.X > 0.4f, Buttons.Right);
        Add(pad.DPad.Up == ButtonState.Pressed || stick.Y > 0.5f, Buttons.Up);
        Add(pad.DPad.Down == ButtonState.Pressed || stick.Y < -0.4f, Buttons.Down);
        Add(pad.Buttons.X == ButtonState.Pressed, Buttons.LightPunch);
        Add(pad.Buttons.Y == ButtonState.Pressed, Buttons.MediumPunch);
        Add(pad.Buttons.RightShoulder == ButtonState.Pressed, Buttons.HeavyPunch);
        Add(pad.Buttons.A == ButtonState.Pressed, Buttons.LightKick);
        Add(pad.Buttons.B == ButtonState.Pressed, Buttons.MediumKick);
        Add(pad.Triggers.Right > 0.4f, Buttons.HeavyKick);
        return buttons;
    }

    public Buttons Held(int player) => _held[player];

    public bool Tapped(int player, Buttons buttons) => (_held[player] & ~_previous[player] & buttons) != 0;

    public bool KeyTapped(Keys key) => _keys.IsKeyDown(key) && !_lastKeys.IsKeyDown(key);

    /// <summary>Menu confirmation by one player: a punch, a gamepad face button, or Enter for player one.</summary>
    public bool Confirm(int player) =>
        Tapped(player, Buttons.Punches | Buttons.LightKick) || (player == 0 && (KeyTapped(Keys.Enter) || (_padStart && !_lastPadStart)));

    public bool Cancel => KeyTapped(Keys.Escape) || KeyTapped(Keys.Back) || (_padBack && !_lastPadBack);

    public bool Pause => KeyTapped(Keys.Escape) || (_padStart && !_lastPadStart);
}
