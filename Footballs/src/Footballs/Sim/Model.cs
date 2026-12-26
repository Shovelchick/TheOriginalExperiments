using Microsoft.Xna.Framework;

namespace Footballs.Sim;

internal enum Side { American, Soccer }

internal enum PlayerAction { None, Kick, Throw, Catch, Dive, Slide, Down, Celebrate, Stance, KeeperDive, Stumble }

internal enum Phase { PreSnap, FootballLive, SoccerLive, Restart, KickAim, Dead, HalfTime, FullTime }

internal enum PlayCall { Pass, Run, FieldGoal, Punt }

internal enum BallFlight { None, Pass, Shot, PlaceKick, Punt, Loose }

internal static class SideExtensions
{
    public static Side Other(this Side side) => side == Side.American ? Side.Soccer : Side.American;

    /// <summary>+1 or -1: the X direction this side attacks.</summary>
    public static float Attack(this Side side) => side == Side.American ? 1f : -1f;
}

internal sealed class Player
{
    public required Side Side { get; init; }
    public required int Index { get; init; }
    public required int Number { get; init; }
    public string Role { get; set; } = "";
    public Vector2 Position;
    public Vector2 Velocity;
    public float Facing;
    public float Stride;
    public PlayerAction Action;
    public float ActionTime;
    public float ActionLength;
    public float Cooldown;
    public float DiveSide;
    public float TopSpeed = 7f;
    public Vector2 Home;

    public bool Incapacitated => Action is PlayerAction.Down or PlayerAction.Dive or PlayerAction.Slide
        or PlayerAction.Stumble or PlayerAction.KeeperDive;

    public bool IsKeeper => Side == Side.Soccer && Index == 0;

    public void Act(PlayerAction action, float length)
    {
        Action = action;
        ActionTime = 0f;
        ActionLength = length;
    }
}

internal sealed class Ball
{
    public const float Radius = 0.2f;
    public Vector3 Position = new(0f, Radius, 0f);
    public Vector3 Velocity;
    public Player? Holder;
    public Player? Target;
    public Player? Kicker;
    public BallFlight Flight;
    public Side LastTouch;
    public float FlightTime;

    public Vector2 Ground => new(Position.X, Position.Z);
}

/// <summary>Held by the AI or the person for one frame.</summary>
internal record struct Command(
    Vector2 Move, bool Sprint, bool Action, bool Shoot, bool ShootReleased, bool Switch, PlayCall? Call);

// Things the presentation layer reacts to.
internal sealed record Scored(Side Side, string Label, int Points);
internal sealed record Announcement(string Title, string Detail);
internal sealed record BallStruck(float Power);
internal sealed record Collision(float Force);
internal sealed record WhistleBlown(int Blasts);

internal union MatchEvent(Scored, Announcement, BallStruck, Collision, WhistleBlown);
