using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshesII.Graphics;

namespace SanctumOfAshesII.Core;

public sealed class InputState
{
    private KeyboardState _previousKeyboard;
    private KeyboardState _currentKeyboard;
    private MouseState _previousMouse;
    private MouseState _currentMouse;

    public Vector2 MousePosition => new(_currentMouse.X, _currentMouse.Y);
    public Vector3 MouseWorldPoint { get; private set; }
    public bool HasMouseWorldPoint { get; private set; }
    public int ScrollDelta => _currentMouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;

    public bool IsLeftMouseDown => _currentMouse.LeftButton == ButtonState.Pressed;
    public bool IsLeftMousePressed => _currentMouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;

    public bool IsRightMouseDown => _currentMouse.RightButton == ButtonState.Pressed;
    public bool IsRightMousePressed => _currentMouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;

    public bool IsKeyDown(Keys key) => _currentKeyboard.IsKeyDown(key);
    public bool IsKeyPressed(Keys key) => _currentKeyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);

    /// <summary>When set, replaces the real devices (used by the capture mode).</summary>
    public HashSet<Keys>? SyntheticKeys { get; set; }

    public void Update(IsometricCamera camera, Microsoft.Xna.Framework.Graphics.Viewport viewport, float groundY)
    {
        _previousKeyboard = _currentKeyboard;
        _previousMouse = _currentMouse;

        _currentKeyboard = SyntheticKeys is null ? Keyboard.GetState() : new KeyboardState([.. SyntheticKeys]);
        _currentMouse = SyntheticKeys is null
            ? Mouse.GetState()
            : new MouseState(viewport.Width / 2 + 170, viewport.Height / 2 - 70, 0, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);

        HasMouseWorldPoint = camera.TryScreenToGroundPlane(MousePosition, viewport, groundY, out var worldPoint);
        if (HasMouseWorldPoint)
        {
            MouseWorldPoint = worldPoint;
        }
    }

    public Vector2 GetMovementAxis()
    {
        float x = 0f;
        float y = 0f;
        if (IsKeyDown(Keys.W) || IsKeyDown(Keys.Up)) y -= 1f;
        if (IsKeyDown(Keys.S) || IsKeyDown(Keys.Down)) y += 1f;
        if (IsKeyDown(Keys.A) || IsKeyDown(Keys.Left)) x -= 1f;
        if (IsKeyDown(Keys.D) || IsKeyDown(Keys.Right)) x += 1f;

        var axis = new Vector2(x, y);
        if (axis.LengthSquared() > 1f)
        {
            axis.Normalize();
        }
        return axis;
    }
}
