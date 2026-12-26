using Footballs.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Footballs.Input;

/// <summary>Keyboard and gamepad turned into one command per frame.</summary>
internal sealed class InputReader
{
    private KeyboardState _keys, _lastKeys;
    private GamePadState _pad, _lastPad;

    public void Poll()
    {
        (_lastKeys, _keys) = (_keys, Keyboard.GetState());
        (_lastPad, _pad) = (_pad, GamePad.GetState(PlayerIndex.One));
    }

    public bool Pressed(Keys key) => _keys.IsKeyDown(key) && _lastKeys.IsKeyUp(key);

    private bool Pressed(Buttons button) => _pad.IsButtonDown(button) && _lastPad.IsButtonUp(button);

    private bool Down(Keys a, Keys b) => _keys.IsKeyDown(a) || _keys.IsKeyDown(b);

    public bool Confirm => Pressed(Keys.Enter) || Pressed(Keys.Space) || Pressed(Buttons.A) || Pressed(Buttons.Start);
    public bool Left => Pressed(Keys.Left) || Pressed(Keys.A) || Pressed(Buttons.DPadLeft) || Pressed(Buttons.LeftThumbstickLeft);
    public bool Right => Pressed(Keys.Right) || Pressed(Keys.D) || Pressed(Buttons.DPadRight) || Pressed(Buttons.LeftThumbstickRight);
    public bool Pause => Pressed(Keys.Escape) || Pressed(Buttons.Start);

    public Command Command()
    {
        // Screen up is -Z.
        var move = new Vector2(
            (Down(Keys.D, Keys.Right) ? 1f : 0f) - (Down(Keys.A, Keys.Left) ? 1f : 0f),
            (Down(Keys.S, Keys.Down) ? 1f : 0f) - (Down(Keys.W, Keys.Up) ? 1f : 0f));
        var stick = _pad.ThumbSticks.Left;
        if (stick.LengthSquared() > 0.06f)
        {
            move = new Vector2(stick.X, -stick.Y);
        }

        bool shoot = Down(Keys.F, Keys.Enter) || _pad.IsButtonDown(Buttons.X);
        bool shot = _lastKeys.IsKeyDown(Keys.F) || _lastKeys.IsKeyDown(Keys.Enter) || _lastPad.IsButtonDown(Buttons.X);
        PlayCall? call = Pressed(Keys.D1) ? PlayCall.Pass
            : Pressed(Keys.D2) || Pressed(Buttons.B) ? PlayCall.Run
            : Pressed(Keys.D3) || Pressed(Buttons.Y) ? PlayCall.FieldGoal
            : Pressed(Keys.D4) || Pressed(Buttons.RightShoulder) ? PlayCall.Punt
            : null;

        return new Command(
            move,
            Down(Keys.LeftShift, Keys.RightShift) || _pad.Triggers.Right > 0.4f,
            Pressed(Keys.Space) || Pressed(Buttons.A),
            shoot,
            !shoot && shot,
            Pressed(Keys.Q) || Pressed(Keys.Tab) || Pressed(Buttons.LeftShoulder),
            call);
    }
}
