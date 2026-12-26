namespace SuperFightingFight.Core;

/// <summary>The buttons one player holds during a single simulation frame.</summary>
[Flags]
public enum Buttons
{
    None = 0,
    Left = 1 << 0,
    Right = 1 << 1,
    Up = 1 << 2,
    Down = 1 << 3,
    LightPunch = 1 << 4,
    MediumPunch = 1 << 5,
    HeavyPunch = 1 << 6,
    LightKick = 1 << 7,
    MediumKick = 1 << 8,
    HeavyKick = 1 << 9,

    Punches = LightPunch | MediumPunch | HeavyPunch,
    Kicks = LightKick | MediumKick | HeavyKick,
    Attacks = Punches | Kicks,
}

/// <summary>Command motions, written in numpad notation relative to the fighter's facing.</summary>
public enum Motion
{
    QuarterForward,   // 236
    QuarterBack,      // 214
    DragonPunch,      // 623
    HalfForward,      // 41236
    ChargeBackForward,// [4]6
    ChargeDownUp,     // [2]8
    DoubleQuarter,    // 236236
}

/// <summary>Rolling history of one player's input, used to recognise presses and command motions.</summary>
public sealed class InputBuffer
{
    private const int Size = 90;
    private const int ChargeFrames = 36;

    private readonly Buttons[] _history = new Buttons[Size];
    private int _head;

    /// <summary>Records the buttons held this frame.</summary>
    public void Push(Buttons buttons)
    {
        _head = (_head + 1) % Size;
        _history[_head] = buttons;
    }

    /// <summary>Forgets all history.</summary>
    public void Clear() => Array.Clear(_history);

    /// <summary>Buttons held <paramref name="age"/> frames ago (0 is the current frame).</summary>
    public Buttons At(int age) => _history[(_head - age + Size) % Size];

    public Buttons Held => At(0);

    public bool IsHeld(Buttons buttons) => (Held & buttons) != 0;

    /// <summary>Buttons that went down within the last <paramref name="window"/> frames.</summary>
    public Buttons Pressed(int window = 1)
    {
        var pressed = Buttons.None;
        for (var age = 0; age < window; age++)
        {
            pressed |= At(age) & ~At(age + 1);
        }

        return pressed;
    }

    /// <summary>Numpad direction (1-9, 5 neutral) held at <paramref name="age"/>, mirrored by facing.</summary>
    public int Direction(int facing, int age = 0)
    {
        var held = At(age);
        var x = (held.HasFlag(Buttons.Right) ? 1 : 0) - (held.HasFlag(Buttons.Left) ? 1 : 0);
        var y = (held.HasFlag(Buttons.Up) ? 1 : 0) - (held.HasFlag(Buttons.Down) ? 1 : 0);
        return 5 + (x * facing) + (y * 3);
    }

    /// <summary>True when the motion was completed recently enough to pair with a button press now.</summary>
    public bool Performed(Motion motion, int facing) => motion switch
    {
        Motion.QuarterForward => Sequence(facing, 20, [2, 3, 6]),
        Motion.QuarterBack => Sequence(facing, 20, [2, 1, 4]),
        Motion.DragonPunch => Sequence(facing, 22, [6, 2, 3]),
        Motion.HalfForward => Sequence(facing, 28, [4, 2, 6]),
        Motion.DoubleQuarter => Sequence(facing, 45, [2, 6, 2, 6]),
        Motion.ChargeBackForward => Charged(facing, static d => d is 1 or 4 or 7, static d => d is 6 or 9 or 3),
        Motion.ChargeDownUp => Charged(facing, static d => d is 1 or 2 or 3, static d => d is 7 or 8 or 9),
        _ => false,
    };

    /// <summary>True on the frame a direction is tapped twice in quick succession.</summary>
    public bool DoubleTapped(int facing, int direction)
    {
        if (Direction(facing) != direction || Direction(facing, 1) == direction)
        {
            return false;
        }

        var released = false;
        for (var age = 1; age < 14; age++)
        {
            var d = Direction(facing, age);
            if (d != direction)
            {
                if (d != 5)
                {
                    return false;
                }

                released = true;
            }
            else if (released)
            {
                return true;
            }
        }

        return false;
    }

    // Walks backwards through history looking for the steps in reverse order.
    private bool Sequence(int facing, int window, ReadOnlySpan<int> steps)
    {
        var next = steps.Length - 1;
        for (var age = 0; age < window && next >= 0; age++)
        {
            if (Direction(facing, age) == steps[next])
            {
                next--;
            }
        }

        return next < 0;
    }

    private bool Charged(int facing, Func<int, bool> charge, Func<int, bool> release)
    {
        for (var age = 0; age < 12; age++)
        {
            if (!release(Direction(facing, age)))
            {
                continue;
            }

            for (var start = age + 1; start < age + 12; start++)
            {
                var count = 0;
                while (start + count < Size - 1 && charge(Direction(facing, start + count)))
                {
                    count++;
                }

                if (count >= ChargeFrames)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
