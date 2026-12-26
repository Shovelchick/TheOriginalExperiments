using System.Numerics;

namespace SuperFightingFight.Core;

public enum FighterState
{
    Idle, WalkForward, WalkBack, Crouch, PreJump, Jump, Dash, BackDash,
    Attack, Special, Hitstun, Blockstun, Juggled, Knockdown, GetUp, Dizzy, Thrown, ChargeSpirit, Taunt, Victory, Defeat,
}

/// <summary>Mutable combat state of one side of a match. Y is height above the floor.</summary>
public sealed class Fighter
{
    public const float MaxSpirit = 100;
    public const float MaxMeter = 100;
    public const int MaxStun = 100;

    internal Fighter(Character character, int side)
    {
        Character = character;
        Side = side;
    }

    public Character Character { get; }
    public int Side { get; }
    public InputBuffer Input { get; } = new();

    public Vector2 Position;
    public Vector2 Velocity;
    public int Facing { get; internal set; } = 1;
    public FighterState State { get; internal set; }

    /// <summary>Frames spent in the current state.</summary>
    public int StateFrame { get; internal set; }

    public int Health { get; internal set; }

    /// <summary>Recently lost health, drained slowly for the health bar.</summary>
    public float TrailingHealth { get; internal set; }

    /// <summary>Spirit fuels special moves; drained by use and by taunts.</summary>
    public float Spirit { get; internal set; }

    /// <summary>Super meter, built by fighting.</summary>
    public float Meter { get; internal set; }

    public float Stun { get; internal set; }
    public int RoundsWon { get; internal set; }
    public bool Crouching { get; internal set; }
    public bool Airborne => Position.Y > 0 || State is FighterState.Jump or FighterState.Juggled;

    public Move? Move { get; internal set; }
    public Special? Special { get; internal set; }

    /// <summary>True for a meter-spending enhanced special.</summary>
    public bool Enhanced { get; internal set; }

    public bool Super { get; internal set; }
    public bool DesperationUsed { get; internal set; }
    public bool Desperate => Health > 0 && Health <= Character.Health / 4;
    public bool SuperReady => Meter >= MaxMeter || (Desperate && !DesperationUsed);

    internal int HitsLanded;
    internal int LastHitFrame;
    internal bool Connected;
    internal int StunTimer;
    internal int Invulnerable;
    internal bool AirActionUsed;

    public int ComboHits { get; internal set; }
    public int ComboDamage { get; internal set; }

    /// <summary>Hits in the latest combo this fighter dealt, and how long to keep showing it.</summary>
    public int ComboCount { get; internal set; }

    public int ComboDisplay { get; internal set; }

    public bool Invincible => Invulnerable > 0 || State is FighterState.Knockdown or FighterState.GetUp or FighterState.Thrown or FighterState.Defeat;

    public bool CanAct => State is FighterState.Idle or FighterState.WalkForward or FighterState.WalkBack or FighterState.Crouch;

    internal void SetState(FighterState state)
    {
        State = state;
        StateFrame = 0;
    }

    /// <summary>World-space box that can be hit: centre X, bottom Y, width, height.</summary>
    public HitBox HurtBox
    {
        get
        {
            var width = 68 * Character.Bulk;
            var height = 190 * Character.Height;
            if (State is FighterState.Knockdown)
            {
                height = 40;
            }
            else if (Crouching)
            {
                height *= 0.64f;
            }
            else if (Airborne)
            {
                height *= 0.8f;
            }

            return new HitBox(Position.X - (width / 2), Position.Y, width, height);
        }
    }

    internal HitBox ToWorld(HitBox box)
    {
        var width = box.Width * Character.Height;
        var x = Facing > 0 ? Position.X + box.X : Position.X - box.X - width;
        return new HitBox(x, Position.Y + (box.Y * Character.Height), width, box.Height * Character.Height);
    }

    internal void ResetForRound(float x, int facing)
    {
        Position = new Vector2(x, 0);
        Velocity = default;
        Facing = facing;
        SetState(FighterState.Idle);
        Health = Character.Health;
        TrailingHealth = Health;
        Spirit = MaxSpirit;
        Stun = 0;
        Move = null;
        Special = null;
        Super = Enhanced = Crouching = Connected = AirActionUsed = DesperationUsed = false;
        StunTimer = Invulnerable = ComboHits = ComboDamage = ComboDisplay = HitsLanded = 0;
        Input.Clear();
    }
}

/// <summary>A live projectile.</summary>
public sealed class Shot
{
    public required Fighter Owner { get; init; }
    public required Projectile Spec { get; init; }
    public Vector2 Position;
    public Vector2 Velocity;
    public float Radius;
    public int Damage;
    public int HitsLeft;
    public int Cooldown;
    public int Age;
    public int Delay;
    public bool Super;
}

/// <summary>A ground eruption with a warning period.</summary>
public sealed class Eruption
{
    public required Fighter Owner { get; init; }
    public required Move Move { get; init; }
    public float X;
    public float Width;
    public float Height;
    public int Age;
    public int Delay;
    public bool Spent;
    public int Damage;
}
