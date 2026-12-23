using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace GloomAndGlitter2.Core;

/// <summary>Logical game actions, independent of device.</summary>
public enum GameAction
{
    Left, Right, Up, Down, Jump, Attack, Dash, Special, Pose, Interact,
    Inventory, Map, Pause, Confirm, Cancel, Count,
}

/// <summary>
/// Samples keyboard and the first gamepad once per frame and maps them to <see cref="GameAction"/>s.
/// Edge detection (pressed/released) is derived from the previous frame.
/// </summary>
public sealed class Input
{
    private static readonly Dictionary<GameAction, Keys[]> KeyMap = new()
    {
        [GameAction.Left] = [Keys.Left, Keys.A],
        [GameAction.Right] = [Keys.Right, Keys.D],
        [GameAction.Up] = [Keys.Up, Keys.W],
        [GameAction.Down] = [Keys.Down, Keys.S],
        [GameAction.Jump] = [Keys.Z, Keys.Space],
        [GameAction.Attack] = [Keys.X, Keys.J],
        [GameAction.Dash] = [Keys.C, Keys.K, Keys.LeftShift],
        [GameAction.Special] = [Keys.V, Keys.L],
        [GameAction.Pose] = [Keys.T, Keys.P],
        [GameAction.Interact] = [Keys.Up, Keys.W, Keys.E],
        [GameAction.Inventory] = [Keys.I, Keys.Tab],
        [GameAction.Map] = [Keys.M],
        [GameAction.Pause] = [Keys.Escape],
        [GameAction.Confirm] = [Keys.Enter, Keys.Z, Keys.Space],
        [GameAction.Cancel] = [Keys.Escape, Keys.X, Keys.Back],
    };

    private static readonly Dictionary<GameAction, Buttons[]> PadMap = new()
    {
        [GameAction.Left] = [Buttons.DPadLeft, Buttons.LeftThumbstickLeft],
        [GameAction.Right] = [Buttons.DPadRight, Buttons.LeftThumbstickRight],
        [GameAction.Up] = [Buttons.DPadUp, Buttons.LeftThumbstickUp],
        [GameAction.Down] = [Buttons.DPadDown, Buttons.LeftThumbstickDown],
        [GameAction.Jump] = [Buttons.A],
        [GameAction.Attack] = [Buttons.X],
        [GameAction.Dash] = [Buttons.RightTrigger, Buttons.RightShoulder],
        [GameAction.Special] = [Buttons.B],
        [GameAction.Pose] = [Buttons.Y],
        [GameAction.Interact] = [Buttons.DPadUp, Buttons.LeftThumbstickUp],
        [GameAction.Inventory] = [Buttons.Back],
        [GameAction.Map] = [Buttons.LeftShoulder],
        [GameAction.Pause] = [Buttons.Start],
        [GameAction.Confirm] = [Buttons.A, Buttons.Start],
        [GameAction.Cancel] = [Buttons.B, Buttons.Back],
    };

    private readonly bool[] _now = new bool[(int)GameAction.Count];
    private readonly bool[] _prev = new bool[(int)GameAction.Count];
    private KeyboardState _kb, _kbPrev;

    /// <summary>When set, input comes from this script instead of devices (used for attract/capture modes).</summary>
    public Func<GameAction, bool>? Override { get; set; }

    private bool _carry;

    /// <summary>Holds this frame.s presses over to the next one (used while the world is frozen).</summary>
    public void Carry() => _carry = true;

    public void Update(bool focused = true)
    {
        if (!_carry) Array.Copy(_now, _prev, _now.Length);
        _carry = false;
        _kbPrev = _kb;
        _kb = focused ? Keyboard.GetState() : default;
        var pad = focused ? GamePad.GetState(PlayerIndex.One) : default;
        for (int i = 0; i < _now.Length; i++)
        {
            var a = (GameAction)i;
            if (Override != null) { _now[i] = Override(a); continue; }
            bool down = false;
            foreach (var k in KeyMap[a]) down |= _kb.IsKeyDown(k);
            if (pad.IsConnected) foreach (var b in PadMap[a]) down |= pad.IsButtonDown(b);
            _now[i] = down;
        }
    }

    public bool Held(GameAction a) => _now[(int)a];
    public bool Pressed(GameAction a) => _now[(int)a] && !_prev[(int)a];
    public bool Released(GameAction a) => !_now[(int)a] && _prev[(int)a];
    public bool KeyPressed(Keys k) => _kb.IsKeyDown(k) && !_kbPrev.IsKeyDown(k);
    public bool KeyHeld(Keys k) => _kb.IsKeyDown(k);

    /// <summary>Clears edge state so a press that opened a menu does not also act inside it.</summary>
    public void Consume() => Array.Copy(_now, _prev, _now.Length);
}
