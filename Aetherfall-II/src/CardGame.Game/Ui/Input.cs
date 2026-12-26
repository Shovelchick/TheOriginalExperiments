using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Aetherfall.Client.Ui;

/// <summary>Per-frame input in virtual (1600x900) coordinates, with edge detection.</summary>
public sealed class InputState
{
    private MouseState _prevMouse;
    private KeyboardState _prevKeys;

    public Point Mouse { get; private set; }
    public bool LeftPressed { get; private set; }
    public bool LeftDown { get; private set; }
    public bool LeftReleased { get; private set; }
    public bool RightPressed { get; private set; }
    public int Wheel { get; private set; }
    public List<char> Typed { get; } = [];
    private readonly HashSet<Keys> _pressed = [];
    public Point DragOrigin { get; private set; }
    public bool Active { get; set; } = true;

    public bool KeyPressed(Keys k) => _pressed.Contains(k);

    public void Update(MouseState ms, KeyboardState ks, Func<Point, Point> toVirtual)
    {
        Mouse = toVirtual(new Point(ms.X, ms.Y));
        LeftDown = ms.LeftButton == ButtonState.Pressed;
        LeftPressed = Active && LeftDown && _prevMouse.LeftButton == ButtonState.Released;
        LeftReleased = Active && !LeftDown && _prevMouse.LeftButton == ButtonState.Pressed;
        RightPressed = Active && ms.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released;
        Wheel = Active ? ms.ScrollWheelValue - _prevMouse.ScrollWheelValue : 0;
        if (LeftPressed) DragOrigin = Mouse;
        _pressed.Clear();
        if (Active)
            foreach (var k in ks.GetPressedKeys())
                if (_prevKeys.IsKeyUp(k)) _pressed.Add(k);
        _prevMouse = ms; _prevKeys = ks;
    }

    public void EndFrame() => Typed.Clear();
}

public sealed class Button
{
    public Rectangle Rect;
    public string Label;
    public bool Enabled = true;
    public bool Hover;
    public Color? Accent;

    public Button(Rectangle r, string label) { Rect = r; Label = label; }

    /// <summary>Returns true when clicked this frame.</summary>
    public bool Update(InputState input)
    {
        Hover = Enabled && Rect.Contains(input.Mouse);
        return Hover && input.LeftPressed;
    }

    public void Draw(Aetherfall.Client.Gfx.Gx d, int dot = 2)
    {
        if (d.IsFancy)
        {
            d.Fancy.DrawButton(Rect, Label, Accent, Enabled, Hover, dot);
            return;
        }

        var accent = Accent ?? new Color(120, 100, 200);
        var fill = !Enabled ? new Color(30, 30, 40) : Hover ? Color.Lerp(accent, Color.White, 0.2f) * 0.55f : accent * 0.35f;
        d.Panel(Rect, fill, Enabled ? accent : new Color(60, 60, 70), 4);
        d.TextC(Label, Rect, Enabled ? Aetherfall.Client.Gfx.Gx.Ink : Aetherfall.Client.Gfx.Gx.Dim, dot, shadow: Enabled);
    }
}
