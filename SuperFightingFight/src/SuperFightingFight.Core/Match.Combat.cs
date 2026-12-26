using System.Numerics;

namespace SuperFightingFight.Core;

public sealed partial class Match
{
    private void Move(Fighter f)
    {
        var wasAirborne = f.Position.Y > 0;
        var hovering = f.State == FighterState.Special && f.Special?.Action is Dive && f.StateFrame > f.Move!.Startup + 10;
        f.Position += f.Velocity;

        if (f.Position.Y > 0)
        {
            if (!hovering)
            {
                f.Velocity.Y -= Gravity;
            }
        }
        else if (wasAirborne)
        {
            f.Position.Y = 0;
            Land(f);
        }
        else
        {
            f.Position.Y = 0;
            f.Velocity.Y = 0;
            if (f.State is FighterState.Hitstun or FighterState.Blockstun or FighterState.Knockdown or FighterState.Attack)
            {
                f.Velocity.X *= 0.82f;
            }
        }

        f.Position.X = Math.Clamp(f.Position.X, -HalfWidth, HalfWidth);
    }

    private void Land(Fighter f)
    {
        f.Velocity = default;
        f.AirActionUsed = false;
        switch (f.State)
        {
            case FighterState.Juggled:
                f.SetState(f.Health <= 0 ? FighterState.Defeat : FighterState.Knockdown);
                _events.Add(new Landed(f.Position, true));
                break;
            case FighterState.Special:
                EndSpecial(f);
                _events.Add(new Landed(f.Position, false));
                break;
            default:
                f.Move = null;
                f.SetState(FighterState.Idle);
                _events.Add(new Landed(f.Position, false));
                break;
        }
    }

    // Pushes overlapping bodies apart and keeps both on screen.
    private void Separate()
    {
        var a = Fighters[0];
        var b = Fighters[1];
        var minimum = 36 * (a.Character.Bulk + b.Character.Bulk);
        var delta = b.Position.X - a.Position.X;
        var passing = a.State == FighterState.Special || b.State == FighterState.Special
            || MathF.Abs(a.Position.Y - b.Position.Y) > 110;

        if (!passing && MathF.Abs(delta) < minimum)
        {
            var sign = delta >= 0 ? 1 : -1;
            var push = (minimum - MathF.Abs(delta)) / 2;
            a.Position.X = Math.Clamp(a.Position.X - (sign * push), -HalfWidth, HalfWidth);
            b.Position.X = Math.Clamp(b.Position.X + (sign * push), -HalfWidth, HalfWidth);

            // Against a wall the free fighter takes the whole push.
            delta = b.Position.X - a.Position.X;
            if (MathF.Abs(delta) < minimum)
            {
                if (MathF.Abs(a.Position.X) >= HalfWidth)
                {
                    b.Position.X = a.Position.X - (MathF.Sign(a.Position.X) * minimum);
                }
                else
                {
                    a.Position.X = b.Position.X - (MathF.Sign(b.Position.X) * minimum);
                }
            }
        }

        delta = b.Position.X - a.Position.X;
        if (MathF.Abs(delta) > MaxSeparation)
        {
            var excess = (MathF.Abs(delta) - MaxSeparation) / 2 * MathF.Sign(delta);
            a.Position.X += excess;
            b.Position.X -= excess;
        }
    }

    private static bool Overlaps(HitBox a, HitBox b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    private static Vector2 Contact(HitBox a, HitBox b) => new(
        (Math.Max(a.X, b.X) + Math.Min(a.X + a.Width, b.X + b.Width)) / 2,
        (Math.Max(a.Y, b.Y) + Math.Min(a.Y + a.Height, b.Y + b.Height)) / 2);

    /// <summary>World-space box of the fighter's live attack, or null when nothing is active.</summary>
    public HitBox? ActiveHitBox(Fighter f)
    {
        if (f.State is not (FighterState.Attack or FighterState.Special) || f.Move is not { } move)
        {
            return null;
        }

        var frame = f.StateFrame;
        if (frame < move.Startup || frame >= move.Startup + move.Active)
        {
            return null;
        }

        if (f.Special?.Action is { } action)
        {
            switch (action)
            {
                case Beam beam:
                    var start = f.Position.X + (f.Facing * 60);
                    return new HitBox(f.Facing > 0 ? start : start - 900, f.Position.Y + beam.Height - (beam.Thickness / 2), 900, beam.Thickness);
                case Grab grab:
                    return f.ToWorld(new HitBox(0, 40, grab.Range, 110));
                case Rush or Rising or Dive:
                    break;
                default:
                    return null;
            }
        }

        return move.Damage > 0 ? f.ToWorld(move.Box) : null;
    }

    private void ResolveStrikes()
    {
        // Collect everything about both hits before applying either, so that simultaneous hits trade.
        var pending = new List<(Fighter Attacker, Move Move, int Damage, Vector2 Point, bool Knockdown, bool Final)>(2);
        foreach (var attacker in Fighters)
        {
            var defender = Opponent(attacker);
            if (ActiveHitBox(attacker) is not { } box || defender.Invincible || !Overlaps(box, defender.HurtBox))
            {
                continue;
            }

            var move = attacker.Move!;
            var interval = Math.Max(1, move.Active / move.Hits);
            var due = 1 + ((attacker.StateFrame - move.Startup) / interval);
            if (attacker.HitsLanded >= Math.Min(due, move.Hits))
            {
                continue;
            }

            if (attacker.Special?.Action is Grab && (defender.Airborne || defender.State is FighterState.Hitstun or FighterState.Blockstun))
            {
                continue;
            }

            var point = attacker.Special?.Action is Beam or Grab
                ? defender.Position + new Vector2(0, 110)
                : Contact(box, defender.HurtBox);
            var final = attacker.HitsLanded + 1 >= move.Hits;
            var damage = (int)(move.Damage * DamageScale(attacker));
            pending.Add((attacker, move, damage, point, move.Knockdown || (move.Hits > 1 && final), final));
        }

        var supers = (Fighters[0].Super, Fighters[1].Super);
        foreach (var hit in pending)
        {
            var attacker = hit.Attacker;
            attacker.HitsLanded++;
            attacker.Super = attacker.Side == 0 ? supers.Item1 : supers.Item2;
            Strike(attacker, Opponent(attacker), hit.Move, hit.Damage, hit.Point, hit.Knockdown, attacker.Facing, hit.Final);
        }

        foreach (var fighter in Fighters)
        {
            fighter.Super &= fighter.State == FighterState.Special;
        }
    }

    private static bool CanBlock(Fighter defender, GuardHeight guard, int travel)
    {
        if (guard == GuardHeight.Unblockable)
        {
            return false;
        }

        // Air guard, in the style of supernatural fighters.
        var free = defender.CanAct || defender.State is FighterState.Blockstun or FighterState.Jump or FighterState.PreJump or FighterState.BackDash;
        if (!free)
        {
            return false;
        }

        // Guarding means holding away from the attack, which is the way it travels.
        var back = travel > 0 ? Buttons.Right : Buttons.Left;
        if (!defender.Input.IsHeld(back))
        {
            return false;
        }

        if (defender.Airborne)
        {
            return true;
        }

        var crouching = defender.Input.IsHeld(Buttons.Down);
        return guard switch
        {
            GuardHeight.Low => crouching,
            GuardHeight.Overhead => !crouching,
            _ => true,
        };
    }

    private void Strike(Fighter attacker, Fighter defender, Move move, int damage, Vector2 point, bool knockdown, int direction, bool final)
    {
        attacker.Connected = true;
        var freeze = move.Strength switch { Strength.Light => 6, Strength.Medium => 9, _ => 12 };
        var corner = MathF.Abs(defender.Position.X) >= HalfWidth - 5;

        if (CanBlock(defender, move.Guard, direction))
        {
            var chip = attacker.Special is not null ? damage / 8 : 0;
            defender.Health = Math.Max(defender.Health - chip, attacker.Super ? 0 : 1);
            defender.LastHitFrame = Frame;
            defender.Crouching = !defender.Airborne && defender.Input.IsHeld(Buttons.Down);
            defender.StunTimer = 8 + (4 * (int)move.Strength);
            defender.Velocity.X = direction * (4 + (2 * (int)move.Strength));
            defender.Move = null;
            if (!defender.Airborne)
            {
                defender.SetState(FighterState.Blockstun);
            }

            if (corner && !attacker.Airborne)
            {
                attacker.Velocity.X = -direction * 6;
            }

            attacker.Meter = Math.Min(Fighter.MaxMeter, attacker.Meter + (attacker.Super ? 0 : 3));
            defender.Meter = Math.Min(Fighter.MaxMeter, defender.Meter + 2);
            HitStop = freeze / 2;
            _events.Add(new Blocked(point));
            return;
        }

        var wasDizzy = defender.State == FighterState.Dizzy;
        ApplyDamage(attacker, defender, damage, move.Strength switch { Strength.Light => 8, Strength.Medium => 14, _ => 22 });
        _events.Add(new Hit(point, move.Strength, direction));
        HitStop = freeze;

        defender.Move = null;
        defender.Special = null;
        defender.Super = defender.Enhanced = false;
        if (wasDizzy)
        {
            defender.Stun = 0;
        }

        if (knockdown || defender.Airborne || defender.Health <= 0)
        {
            defender.Crouching = false;
            var lift = move.Launch > 0 && final ? move.Launch : 9;
            defender.Velocity = new Vector2(direction * 5, lift);
            defender.Position.Y = Math.Max(defender.Position.Y, 1);
            defender.SetState(FighterState.Juggled);
        }
        else
        {
            defender.StunTimer = 12 + (6 * (int)move.Strength);
            defender.Velocity = new Vector2(direction * (3.5f + (2.5f * (int)move.Strength)), 0);
            if (defender.Stun >= Fighter.MaxStun)
            {
                defender.Crouching = false;
                defender.SetState(FighterState.Dizzy);
            }
            else
            {
                defender.SetState(FighterState.Hitstun);
            }
        }

        if (corner && !attacker.Airborne && attacker.Special is null)
        {
            attacker.Velocity.X = -direction * 6;
        }
    }

    private void ApplyDamage(Fighter attacker, Fighter defender, int damage, float stun)
    {
        // Each extra hit in a combo does less.
        var scale = Math.Max(0.35f, 1f - (0.1f * defender.ComboHits));
        var dealt = Math.Max(1, (int)(damage * scale));
        defender.Health = Math.Max(0, defender.Health - dealt);
        defender.LastHitFrame = Frame;
        defender.Stun += stun;
        defender.ComboHits++;
        defender.ComboDamage += dealt;
        if (defender.ComboHits > 1)
        {
            attacker.ComboDisplay = 90;
            attacker.ComboCount = defender.ComboHits;
        }

        if (!attacker.Super)
        {
            attacker.Meter = Math.Min(Fighter.MaxMeter, attacker.Meter + (dealt * 0.11f));
        }

        defender.Meter = Math.Min(Fighter.MaxMeter, defender.Meter + (dealt * 0.07f));
    }

    private void UpdateShots()
    {
        foreach (var shot in Shots)
        {
            if (shot.Delay > 0)
            {
                // Volleys leave from wherever the caster now stands.
                shot.Delay--;
                shot.Position.X = shot.Owner.Position.X + (shot.Owner.Facing * 70);
                continue;
            }

            shot.Age++;
            shot.Position += shot.Velocity;
            shot.Velocity.Y -= shot.Spec.Gravity;
            if (shot.Cooldown > 0)
            {
                shot.Cooldown--;
                continue;
            }

            var target = Opponent(shot.Owner);
            var box = new HitBox(shot.Position.X - shot.Radius, shot.Position.Y - shot.Radius, shot.Radius * 2, shot.Radius * 2);
            if (target.Invincible || !Overlaps(box, target.HurtBox))
            {
                continue;
            }

            var move = new Move
            {
                Name = "Projectile", Animation = MoveAnimation.CastBolt, Startup = 0, Active = 1, Recovery = 0,
                Strength = shot.Super ? Strength.Heavy : Strength.Medium,
            };
            var direction = shot.Velocity.X >= 0 ? 1 : -1;
            var wasSuper = shot.Owner.Super;
            shot.Owner.Super = shot.Super;
            Strike(shot.Owner, target, move, shot.Damage, shot.Position, false, direction, true);
            shot.Owner.Super = wasSuper;
            shot.HitsLeft--;
            shot.Cooldown = 8;
        }

        // Opposing projectiles wear each other down.
        for (var i = 0; i < Shots.Count; i++)
        {
            for (var j = i + 1; j < Shots.Count; j++)
            {
                var a = Shots[i];
                var b = Shots[j];
                if (a.Owner != b.Owner && a.Delay == 0 && b.Delay == 0 && a.HitsLeft > 0 && b.HitsLeft > 0
                    && Vector2.Distance(a.Position, b.Position) < a.Radius + b.Radius)
                {
                    a.HitsLeft--;
                    b.HitsLeft--;
                    _events.Add(new Blocked((a.Position + b.Position) / 2));
                }
            }
        }

        Shots.RemoveAll(s => s.HitsLeft <= 0 || MathF.Abs(s.Position.X) > HalfWidth + 300 || s.Position.Y < -40 || s.Age > 300);
    }

    private void UpdateEruptions()
    {
        foreach (var eruption in Eruptions)
        {
            if (eruption.Delay > 0)
            {
                eruption.Delay--;
                continue;
            }

            eruption.Age++;
            var target = Opponent(eruption.Owner);
            var box = new HitBox(eruption.X - (eruption.Width / 2), 0, eruption.Width, eruption.Height);
            if (!eruption.Spent && eruption.Age <= eruption.Move.Active && !target.Invincible && Overlaps(box, target.HurtBox))
            {
                eruption.Spent = true;
                var direction = target.Position.X >= eruption.Owner.Position.X ? 1 : -1;
                Strike(eruption.Owner, target, eruption.Move, eruption.Damage, Contact(box, target.HurtBox), true, direction, true);
            }
        }

        Eruptions.RemoveAll(e => e.Age > 30);
    }
}
