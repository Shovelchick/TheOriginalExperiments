using RacingStreet2.Cars;

namespace RacingStreet2.Sim;

public enum ActorKind { Traffic, Interceptor, Boss }

/// <summary>A car on the course, in route coordinates (metres along, metres right of centre).</summary>
public sealed class Actor
{
    public ActorKind Kind;
    public CarKind Car;
    public int Paint;
    public float Distance, Lateral, Speed, TargetLateral, Cooldown, Spin, LaneTimer;
    public int Hp, MaxHp;
    public bool Braking, Passed;
}

public sealed class Drone
{
    public float Distance, Lateral, Height, Cooldown, Phase;
    public int Hp = 3;
}

public enum PickupKind { Boost, Repair }

public sealed class Pickup
{
    public PickupKind Kind;
    public float Distance, Lateral;
}

public sealed class Mine
{
    public float Distance, Lateral;
}

public sealed class Shot
{
    public float Distance, Lateral, Height, Speed, Drift, Life = 1.4f;
    public bool Friendly;
}

public enum EventKind { Shot, EnemyShot, Explosion, Crash, Scrape, Checkpoint, Finish, Go, Count, Pickup, NearMiss, Boost, Fail, Hit }

public readonly record struct GameEvent(EventKind Kind, float Distance, float Lateral, float Height = 0.8f, float Strength = 1f);

/// <summary>Per-frame player intent from the keyboard, a gamepad or the autopilot.</summary>
public struct DriveInput
{
    public float Steer;
    public float Throttle, Brake;
    public bool Fire, Boost;
}
