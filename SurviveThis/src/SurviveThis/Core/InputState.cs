using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace SurviveThis;

/// <summary>Keyboard, mouse and gamepad sampling with edge detection.</summary>
public sealed class InputState
{
    private KeyboardState _k, _pk;
    private MouseState _m, _pm;
    private GamePadState _g, _pg;

    public void Update()
    {
        _pk = _k; _k = Keyboard.GetState();
        _pm = _m; _m = Mouse.GetState();
        _pg = _g; _g = GamePad.GetState(PlayerIndex.One);
    }

    public bool Pressed(Keys key) => _k.IsKeyDown(key) && _pk.IsKeyUp(key);

    public Vector2 Move
    {
        get
        {
            var v = Vector2.Zero;
            if (_k.IsKeyDown(Keys.A) || _k.IsKeyDown(Keys.Left)) v.X -= 1;
            if (_k.IsKeyDown(Keys.D) || _k.IsKeyDown(Keys.Right)) v.X += 1;
            if (_k.IsKeyDown(Keys.W) || _k.IsKeyDown(Keys.Up)) v.Y -= 1;
            if (_k.IsKeyDown(Keys.S) || _k.IsKeyDown(Keys.Down)) v.Y += 1;
            v += new Vector2(_g.ThumbSticks.Left.X, -_g.ThumbSticks.Left.Y);
            if (v.LengthSquared() > 1f) v.Normalize();
            return v;
        }
    }

    public bool Confirm => Pressed(Keys.Enter) || Pressed(Keys.Space) || GamePadPressed(Buttons.A);
    public bool Back => Pressed(Keys.Escape) || Pressed(Keys.P) || GamePadPressed(Buttons.Start);
    public bool NavLeft => Pressed(Keys.A) || Pressed(Keys.Left) || GamePadPressed(Buttons.DPadLeft);
    public bool NavRight => Pressed(Keys.D) || Pressed(Keys.Right) || GamePadPressed(Buttons.DPadRight);
    public Point MousePos => _m.Position;
    public bool MouseMoved => _m.Position != _pm.Position;
    public bool Clicked => _m.LeftButton == ButtonState.Pressed && _pm.LeftButton == ButtonState.Released;

    /// <summary>Returns 0-based index of a pressed number key 1..9, or -1.</summary>
    public int NumberPressed()
    {
        for (int i = 0; i < 9; i++)
            if (Pressed(Keys.D1 + i) || Pressed(Keys.NumPad1 + i)) return i;
        return -1;
    }

    private bool GamePadPressed(Buttons b) => _g.IsButtonDown(b) && _pg.IsButtonUp(b);
}
