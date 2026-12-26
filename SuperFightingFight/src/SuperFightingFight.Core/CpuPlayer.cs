namespace SuperFightingFight.Core;

public enum Difficulty
{
    Easy,
    Normal,
    Hard,
}

/// <summary>A computer opponent. It plays by producing the same button input a human would.</summary>
public sealed class CpuPlayer(Difficulty difficulty, int seed)
{
    private readonly Random _random = new(seed);
    private readonly Queue<Buttons> _queue = new();
    private int _wait;

    /// <summary>Chooses the buttons to hold for the next frame.</summary>
    public Buttons Next(Match match, int side)
    {
        ArgumentNullException.ThrowIfNull(match);
        var me = match.Fighters[side];
        var them = match.Opponent(me);
        if (match.Phase != MatchPhase.Fighting)
        {
            _queue.Clear();
            return Buttons.None;
        }

        if (me.State == FighterState.Dizzy)
        {
            return match.Frame % 6 == 0 ? Buttons.LightPunch : Buttons.None;
        }

        if (_queue.TryDequeue(out var queued))
        {
            return queued;
        }

        if (--_wait > 0)
        {
            return Buttons.None;
        }

        _wait = difficulty switch { Difficulty.Easy => 16, Difficulty.Normal => 8, _ => 3 };
        Plan(match, me, them);
        return _queue.TryDequeue(out var next) ? next : Buttons.None;
    }

    private bool Chance(double easy, double normal, double hard) =>
        _random.NextDouble() < difficulty switch { Difficulty.Easy => easy, Difficulty.Normal => normal, _ => hard };

    private void Plan(Match match, Fighter me, Fighter them)
    {
        var distance = MathF.Abs(them.Position.X - me.Position.X);
        var forward = them.Position.X >= me.Position.X ? Buttons.Right : Buttons.Left;
        var back = forward == Buttons.Right ? Buttons.Left : Buttons.Right;

        var threatened = (them.State is FighterState.Attack or FighterState.Special && distance < 260)
            || match.Shots.Any(s => s.Owner == them && MathF.Abs(s.Position.X - me.Position.X) < 240)
            || match.Eruptions.Any(e => e.Owner == them && !e.Spent);

        if (threatened && Chance(0.15, 0.45, 0.75))
        {
            var low = them.Crouching || Chance(0.2, 0.1, 0.05);
            Hold(low ? back | Buttons.Down : back, 14);
            return;
        }

        if (me.SuperReady && distance < 450 && !them.Airborne && Chance(0.05, 0.2, 0.5))
        {
            Perform(me.Character.Super, forward);
            return;
        }

        // Anti-air.
        if (them.Airborne && distance < 230 && Chance(0.1, 0.35, 0.7))
        {
            var rising = me.Character.Specials.FirstOrDefault(s => s.Action is Rising);
            if (rising is not null)
            {
                Perform(rising, forward);
            }
            else
            {
                Tap(Buttons.Down | Buttons.HeavyPunch);
            }

            return;
        }

        if (distance > 380)
        {
            var roll = _random.Next(10);
            if (roll < 3 && me.Spirit >= 25)
            {
                var ranged = me.Character.Specials.Where(s => s.Action is Projectile or Pillar or Teleport).ToArray();
                if (ranged.Length > 0)
                {
                    Perform(ranged[_random.Next(ranged.Length)], forward);
                    return;
                }
            }

            if (roll == 3 && me.Spirit < 60)
            {
                Hold(Buttons.HeavyPunch | Buttons.HeavyKick, 45);
            }
            else if (roll == 4)
            {
                Hold(forward | Buttons.Up, 6);
                Hold(Buttons.None, 16);
                Tap(Buttons.HeavyKick);
            }
            else
            {
                Hold(forward, 18);
            }
        }
        else if (distance > 170)
        {
            switch (_random.Next(8))
            {
                case 0:
                    Perform(me.Character.Specials[_random.Next(me.Character.Specials.Count)], forward);
                    break;
                case 1:
                    Hold(forward | Buttons.Up, 6);
                    Hold(Buttons.None, 14);
                    Tap(Buttons.HeavyKick);
                    break;
                case 2:
                    Tap(Buttons.MediumKick);
                    break;
                case 3:
                    Hold(back, 12);
                    break;
                default:
                    Hold(forward, 10);
                    break;
            }
        }
        else
        {
            switch (_random.Next(8))
            {
                case 0:
                    Tap(forward | Buttons.HeavyPunch);
                    break;
                case 1:
                    Tap(Buttons.Down | Buttons.HeavyKick);
                    break;
                case 2:
                    Perform(me.Character.Specials[_random.Next(me.Character.Specials.Count)], forward);
                    break;
                case 3:
                    Hold(back, 10);
                    break;
                default:
                    // A basic chain.
                    var crouch = Chance(0.3, 0.4, 0.5) ? Buttons.Down : Buttons.None;
                    Tap(crouch | Buttons.LightPunch);
                    Hold(crouch, 6);
                    Tap(crouch | Buttons.MediumPunch);
                    Hold(crouch, 9);
                    Tap(crouch | Buttons.HeavyKick);
                    break;
            }
        }
    }

    private void Hold(Buttons buttons, int frames)
    {
        for (var i = 0; i < frames; i++)
        {
            _queue.Enqueue(buttons);
        }
    }

    private void Tap(Buttons buttons)
    {
        Hold(buttons, 3);
        _queue.Enqueue(Buttons.None);
    }

    /// <summary>Queues the stick motion and button for a command move.</summary>
    private void Perform(Special special, Buttons forward)
    {
        var back = forward == Buttons.Right ? Buttons.Left : Buttons.Right;
        var button = special.Button == Buttons.Punches ? Buttons.HeavyPunch : Buttons.HeavyKick;
        const Buttons down = Buttons.Down;
        _queue.Enqueue(Buttons.None);
        Buttons[] steps = special.Motion switch
        {
            Motion.QuarterForward => [down, down | forward, forward],
            Motion.QuarterBack => [down, down | back, back],
            Motion.DragonPunch => [forward, down, down | forward],
            Motion.HalfForward => [back, down, forward],
            Motion.DoubleQuarter => [down, forward, down, forward],
            Motion.ChargeBackForward => [.. Enumerable.Repeat(back, 40), forward],
            Motion.ChargeDownUp => [.. Enumerable.Repeat(down, 40), Buttons.Up],
            _ => [],
        };
        for (var i = 0; i < steps.Length - 1; i++)
        {
            _queue.Enqueue(steps[i]);
        }

        Hold(steps[^1] | button, 2);
        _queue.Enqueue(Buttons.None);
    }
}
