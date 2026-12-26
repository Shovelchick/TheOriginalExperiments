using System.Numerics;

namespace SuperFightingFight.Core;

public sealed partial class Match
{
    private const int PreJumpFrames = 4;
    private const int DashFrames = 16;
    private const float EnhancedCost = 25;

    private static readonly Buttons[] AttackPriority =
    [
        Buttons.HeavyPunch, Buttons.HeavyKick, Buttons.MediumPunch, Buttons.MediumKick, Buttons.LightPunch, Buttons.LightKick,
    ];

    private void Think(Fighter f)
    {
        f.StateFrame++;
        var other = Opponent(f);
        var input = f.Input;
        var direction = input.Direction(f.Facing);

        if (f.CanAct && !f.Airborne)
        {
            var delta = other.Position.X - f.Position.X;
            if (delta != 0)
            {
                f.Facing = MathF.Sign(delta);
            }
        }

        switch (f.State)
        {
            case FighterState.Idle or FighterState.WalkForward or FighterState.WalkBack or FighterState.Crouch:
                Neutral(f, direction);
                break;

            case FighterState.PreJump:
                if (f.StateFrame >= PreJumpFrames)
                {
                    var x = (input.IsHeld(Buttons.Right) ? 1 : 0) - (input.IsHeld(Buttons.Left) ? 1 : 0);
                    f.Velocity = new Vector2(x * f.Character.WalkSpeed * 1.35f, f.Character.JumpSpeed);
                    f.AirActionUsed = false;
                    f.SetState(FighterState.Jump);
                }

                break;

            case FighterState.Jump:
                AirNeutral(f);
                break;

            case FighterState.Dash or FighterState.BackDash:
                if (f.StateFrame > 6 && TryAttack(f))
                {
                    break;
                }

                if (f.StateFrame >= DashFrames)
                {
                    f.Velocity = default;
                    f.SetState(FighterState.Idle);
                }

                break;

            case FighterState.Attack:
                Attacking(f);
                break;

            case FighterState.Special:
                Performing(f);
                break;

            case FighterState.Hitstun or FighterState.Blockstun:
                if (--f.StunTimer <= 0)
                {
                    f.SetState(f.Crouching ? FighterState.Crouch : FighterState.Idle);
                }

                break;

            case FighterState.Knockdown:
                if (f.StateFrame >= 40 && f.Health > 0)
                {
                    f.SetState(FighterState.GetUp);
                }

                break;

            case FighterState.GetUp:
                if (f.StateFrame >= 22)
                {
                    f.Invulnerable = 6;
                    f.SetState(f.Stun >= Fighter.MaxStun ? FighterState.Dizzy : FighterState.Idle);
                }

                break;

            case FighterState.Dizzy:
                // Mashing shakes it off sooner.
                if (input.Pressed() != Buttons.None)
                {
                    f.StateFrame += 4;
                }

                if (f.StateFrame >= 150)
                {
                    f.Stun = 0;
                    f.SetState(FighterState.Idle);
                }

                break;

            case FighterState.ChargeSpirit:
                f.Spirit = Math.Min(Fighter.MaxSpirit, f.Spirit + 0.8f);
                if (!input.Held.HasFlag(Buttons.HeavyPunch | Buttons.HeavyKick))
                {
                    f.SetState(FighterState.Idle);
                }

                break;

            case FighterState.Taunt:
                if (f.StateFrame == 30)
                {
                    other.Spirit = Math.Max(0, other.Spirit - 30);
                }

                if (f.StateFrame >= 50)
                {
                    f.SetState(FighterState.Idle);
                }

                break;
        }
    }

    private void Neutral(Fighter f, int direction)
    {
        var input = f.Input;
        if (TrySpecial(f) || TryThrow(f, direction))
        {
            return;
        }

        if (input.Held.HasFlag(Buttons.HeavyPunch | Buttons.HeavyKick))
        {
            f.Velocity = default;
            f.Crouching = false;
            f.SetState(FighterState.ChargeSpirit);
            return;
        }

        if (input.Held.HasFlag(Buttons.MediumPunch | Buttons.MediumKick) && (input.Pressed(3) & (Buttons.MediumPunch | Buttons.MediumKick)) != 0)
        {
            f.Velocity = default;
            f.Crouching = false;
            f.SetState(FighterState.Taunt);
            return;
        }

        f.Crouching = direction <= 3;
        if (TryAttack(f))
        {
            return;
        }

        if (direction >= 7)
        {
            f.Velocity = default;
            f.Crouching = false;
            f.SetState(FighterState.PreJump);
        }
        else if (direction <= 3)
        {
            f.Velocity = default;
            if (f.State != FighterState.Crouch)
            {
                f.SetState(FighterState.Crouch);
            }
        }
        else if (input.DoubleTapped(f.Facing, 6))
        {
            f.Velocity = new Vector2(f.Facing * f.Character.WalkSpeed * 2.6f, 0);
            f.SetState(FighterState.Dash);
        }
        else if (input.DoubleTapped(f.Facing, 4))
        {
            f.Velocity = new Vector2(-f.Facing * f.Character.WalkSpeed * 2.2f, 0);
            f.Invulnerable = 6;
            f.SetState(FighterState.BackDash);
        }
        else
        {
            var state = direction switch { 6 => FighterState.WalkForward, 4 => FighterState.WalkBack, _ => FighterState.Idle };
            var speed = direction switch { 6 => 1f, 4 => -0.8f, _ => 0f };
            f.Velocity = new Vector2(speed * f.Facing * f.Character.WalkSpeed, 0);
            if (f.State != state)
            {
                f.SetState(state);
            }
        }
    }

    private void AirNeutral(Fighter f)
    {
        if (TryAttack(f))
        {
            return;
        }

        if (f.Character.AirDash && !f.AirActionUsed)
        {
            var forward = f.Input.DoubleTapped(f.Facing, 6);
            if (forward || f.Input.DoubleTapped(f.Facing, 4))
            {
                f.AirActionUsed = true;
                f.Velocity = new Vector2((forward ? 1 : -1) * f.Facing * 11, 4);
            }
        }
    }

    private bool TryAttack(Fighter f)
    {
        var pressed = f.Input.Pressed(3);
        foreach (var button in AttackPriority)
        {
            if ((pressed & button) != 0)
            {
                StartNormal(f, button);
                return true;
            }
        }

        return false;
    }

    private void StartNormal(Fighter f, Buttons button)
    {
        var airborne = f.Airborne;
        f.Move = Normals.Get(button, airborne, f.Crouching);
        f.Special = null;
        f.Super = f.Enhanced = false;
        f.HitsLanded = 0;
        f.Connected = false;
        if (!airborne)
        {
            f.Velocity = default;
        }

        f.SetState(FighterState.Attack);
        _events.Add(new Swing(f.Move.Strength));
    }

    private bool TryThrow(Fighter f, int direction)
    {
        var other = Opponent(f);
        if (direction is not (4 or 6)
            || (f.Input.Pressed(2) & Buttons.HeavyPunch) == 0
            || MathF.Abs(other.Position.X - f.Position.X) > 90
            || other.Airborne
            || other.Invincible
            || other.State is FighterState.Hitstun or FighterState.Blockstun)
        {
            return false;
        }

        // Holding back throws the opponent behind.
        var side = direction == 4 ? -f.Facing : f.Facing;
        f.Move = new Move { Name = "Throw", Animation = MoveAnimation.Throw, Startup = 2, Active = 2, Recovery = 24, Guard = GuardHeight.Unblockable };
        f.Special = null;
        f.Super = f.Enhanced = false;
        f.Velocity = default;
        f.Connected = true;
        f.SetState(FighterState.Attack);
        other.Position.X = Math.Clamp(f.Position.X + (side * 80), -HalfWidth, HalfWidth);
        ApplyDamage(f, other, (int)(120 * f.Character.Power), 10);
        other.Velocity = new Vector2(side * 6, 11);
        other.Position.Y = 1;
        other.Crouching = false;
        other.Move = null;
        other.SetState(FighterState.Juggled);
        _events.Add(new Hit(other.Position + new Vector2(0, 100), Strength.Heavy, side));
        return true;
    }

    private bool TrySpecial(Fighter f)
    {
        var pressed = f.Input.Pressed(4);
        if ((pressed & Buttons.Attacks) == 0)
        {
            return false;
        }

        var super = f.Character.Super;
        if ((pressed & super.Button) != 0 && f.SuperReady && f.Input.Performed(super.Motion, f.Facing))
        {
            StartSpecial(f, super, true, false);
            return true;
        }

        foreach (var special in f.Character.Specials)
        {
            if ((pressed & special.Button) != 0 && f.Input.Performed(special.Motion, f.Facing))
            {
                // Two buttons of the same kind spend meter for a stronger version.
                var enhanced = BitOperations.PopCount((uint)(f.Input.Held & special.Button)) >= 2 && f.Meter >= EnhancedCost;
                StartSpecial(f, special, false, enhanced);
                return true;
            }
        }

        return false;
    }

    private void StartSpecial(Fighter f, Special special, bool super, bool enhanced)
    {
        f.Special = special;
        f.Move = special.Move;
        f.Super = super;
        f.Enhanced = enhanced;
        f.HitsLanded = 0;
        f.Connected = false;
        f.Crouching = false;
        f.Velocity = default;
        f.Invulnerable = special.Move.Invulnerable;
        f.SetState(FighterState.Special);

        if (super)
        {
            if (f.Meter >= Fighter.MaxMeter)
            {
                f.Meter = 0;
            }
            else
            {
                f.DesperationUsed = true;
            }

            SuperFreeze = 45;
        }
        else if (enhanced)
        {
            f.Meter -= EnhancedCost;
        }

        _events.Add(new SpecialStarted(f, special.Move.Name, super, enhanced));
    }

    private void Attacking(Fighter f)
    {
        var move = f.Move!;

        // Chain light into medium into heavy, or cancel into a special, once a hit connects.
        if (f.Connected && !f.Airborne && move.Animation != MoveAnimation.Throw)
        {
            if (TrySpecial(f))
            {
                return;
            }

            var pressed = f.Input.Pressed(4);
            foreach (var button in AttackPriority)
            {
                if ((pressed & button) != 0 && Normals.Get(button, false, f.Input.Direction(f.Facing) <= 3).Strength > move.Strength)
                {
                    f.Crouching = f.Input.Direction(f.Facing) <= 3;
                    StartNormal(f, button);
                    return;
                }
            }
        }

        if (f.StateFrame >= move.Total)
        {
            f.Move = null;
            f.SetState(f.Airborne ? FighterState.Jump : f.Crouching ? FighterState.Crouch : FighterState.Idle);
        }
    }

    // A tired fighter's specials are slower to recover and weaker.
    private static float SpiritScale(Fighter f, Special special) => !f.Super && f.Spirit < special.SpiritCost ? 0.5f : 1f;

    private static float DamageScale(Fighter f) =>
        f.Character.Power * (f.Enhanced ? 1.35f : 1f) * (f.Special is { } s ? SpiritScale(f, s) : 1f);

    private void Performing(Fighter f)
    {
        var move = f.Move!;
        var special = f.Special!;
        var frame = f.StateFrame;
        var other = Opponent(f);
        var activeEnd = move.Startup + move.Active;

        if (frame == move.Startup)
        {
            var scale = SpiritScale(f, special);
            Release(f, special, other, scale);
            f.Spirit = Math.Max(0, f.Spirit - special.SpiritCost);
        }

        if (frame >= move.Startup)
        {
            switch (special.Action)
            {
                case Rush rush:
                    f.Velocity.X = frame < activeEnd ? f.Facing * rush.Speed : 0;
                    break;
                case Rising when frame >= activeEnd && !f.Airborne:
                    f.Velocity = default;
                    break;
                case Dive dive:
                    // Climb first, then plunge forward.
                    if (frame > move.Startup + 10 && f.Airborne)
                    {
                        f.Velocity = new Vector2(f.Facing * dive.SpeedX, -dive.SpeedY);
                    }

                    break;
            }
        }

        // Airborne specials end on landing; see Move().
        if (frame >= move.Total && !f.Airborne)
        {
            EndSpecial(f);
        }
    }

    private static void EndSpecial(Fighter f)
    {
        f.Move = null;
        f.Special = null;
        f.Super = f.Enhanced = false;
        f.Velocity = default;
        f.SetState(FighterState.Idle);
    }

    private void Release(Fighter f, Special special, Fighter other, float scale)
    {
        switch (special.Action)
        {
            case Projectile p:
                for (var i = 0; i < p.Count; i++)
                {
                    Shots.Add(new Shot
                    {
                        Owner = f,
                        Spec = p,
                        Position = f.Position + new Vector2(f.Facing * 70, p.Height * f.Character.Height),
                        Velocity = new Vector2(f.Facing * p.Speed * (f.Enhanced ? 1.4f : 1f), p.Lift),
                        Radius = p.Radius * scale * (f.Enhanced ? 1.3f : 1f),
                        Damage = (int)(p.Damage * DamageScale(f)),
                        HitsLeft = p.Hits + (f.Enhanced ? 1 : 0),
                        Delay = i * 7,
                        Super = f.Super,
                    });
                }

                break;

            case Rising r:
                f.Velocity = new Vector2(f.Facing * r.SpeedX, r.SpeedY * (scale < 1 ? 0.75f : 1f));
                f.Position.Y = 1;
                break;

            case Dive d:
                f.Velocity = new Vector2(f.Facing * d.SpeedX * 0.3f, d.SpeedY);
                f.Position.Y = Math.Max(f.Position.Y, 1);
                break;

            case Teleport t:
                _events.Add(new Vanished(f.Position));
                var target = t.BehindOpponent ? other.Position.X + (f.Facing * 120) : f.Position.X - (f.Facing * 320);
                f.Position.X = Math.Clamp(target, -HalfWidth, HalfWidth);
                if (other.Position.X != f.Position.X)
                {
                    f.Facing = MathF.Sign(other.Position.X - f.Position.X);
                }

                _events.Add(new Vanished(f.Position));
                break;

            case Pillar pillar:
                Eruptions.Add(new Eruption
                {
                    Owner = f,
                    Move = special.Move,
                    X = pillar.Tracks ? other.Position.X : f.Position.X + (f.Facing * pillar.Distance),
                    Width = pillar.Width * (f.Enhanced ? 1.4f : 1f),
                    Height = pillar.Height * scale,
                    Delay = pillar.Tracks ? 14 : 2,
                    Damage = (int)(special.Move.Damage * DamageScale(f)),
                });
                break;

            case Rush:
            case Grab:
            case Beam:
                // Resolved while the move is active.
                _events.Add(new Swing(Strength.Heavy));
                break;
        }
    }
}
