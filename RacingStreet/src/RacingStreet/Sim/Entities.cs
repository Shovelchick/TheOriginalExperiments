using Microsoft.Xna.Framework;

namespace RacingStreet.Sim;

public enum SfxId { Shoot, Explosion, Crash, Hit, Checkpoint, Finish, Go }

public enum EnemyKind { Interceptor, Mine, Turret }

/// <summary>Civilian traffic travelling the same direction as the player.</summary>
public sealed class TrafficCar
{
    public float Z, Offset, Speed;
    public Color Body;
}

/// <summary>A hostile: shootable, and some of them shoot back.</summary>
public sealed class Enemy
{
    public EnemyKind Kind;
    public float Z, Offset, Speed, FireTimer, Wobble;
    public int Hp;
    public int BurstLeft;
}

public sealed class Bullet
{
    public float Z, X, VZ, VX;
    public bool Friendly;
    public bool Alive = true;
}

public sealed class Particle
{
    public float Z, X, Y, VZ, VX, VY, Life, MaxLife, Size;
    public Color Color;
}

/// <summary>Per-frame player intent, from keyboard or gamepad.</summary>
public struct InputState
{
    public float Steer;
    public bool Throttle, Brake, Fire;
    // Edge-triggered menu actions.
    public bool Confirm, Pause, Left, Right, Mute, Fullscreen;
}
