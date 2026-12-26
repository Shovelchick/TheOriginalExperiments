using Footballs.Config;
using Microsoft.Xna.Framework;

namespace Footballs.Sim;

internal static class BallExtensions
{
    /// <summary>Where a ball in the air will next be near the ground.</summary>
    public static Vector2 Landing(this Ball ball)
    {
        float height = MathF.Max(0f, ball.Position.Y - 1f);
        float vy = ball.Velocity.Y;
        float time = (vy + MathF.Sqrt(vy * vy + 2f * Match.Gravity * height)) / Match.Gravity;
        if (ball.Position.Y < 1f && MathF.Abs(vy) < 3f)
        {
            time = 0.35f;
        }

        return ball.Ground + new Vector2(ball.Velocity.X, ball.Velocity.Z) * time;
    }
}

internal sealed partial class Match
{
    public const float Gravity = 10.7f;
    private const float RollDrag = 5f;

    private static Vector3 Velocity(Vector3 from, Vector3 to, float time)
    {
        var v = (to - from) / time;
        v.Y += 0.5f * Gravity * time;
        return v;
    }

    private void Give(Player p)
    {
        Ball.Holder = p;
        Ball.Target = null;
        Ball.Flight = BallFlight.None;
        Ball.LastTouch = p.Side;
        Ball.Kicker = p;
        _attempted.Clear();
    }

    private void Launch(Player from, Vector3 velocity, BallFlight flight)
    {
        Ball.Holder = null;
        Ball.Target = null;
        Ball.Kicker = from;
        Ball.LastTouch = from.Side;
        Ball.Velocity = velocity;
        Ball.Flight = flight;
        Ball.FlightTime = 0f;
        _attempted.Clear();
    }

    private void Pop(Side lastTouch)
    {
        var from = Ball.Holder!;
        Ball.Holder = null;
        Ball.Target = null;
        Ball.Kicker = from;
        Ball.LastTouch = lastTouch;
        Ball.Velocity = new Vector3(Spread(6f), 4f, Spread(6f));
        Ball.Flight = BallFlight.Loose;
        Ball.FlightTime = 0f;
        _attempted.Clear();
    }

    private void UpdateBall(float dt)
    {
        if (Ball.Holder is { } holder)
        {
            var forward = new Vector2(MathF.Cos(holder.Facing), MathF.Sin(holder.Facing));
            bool hands = holder.Side == Side.American || holder.IsKeeper;
            float touch = hands ? 0.42f : 0.7f + MathF.Abs(MathF.Sin(holder.Stride * 1.4f)) * 0.55f;
            var side = hands && !holder.IsKeeper ? new Vector2(-forward.Y, forward.X) * 0.34f : Vector2.Zero;
            var spot = holder.Position + forward * touch + side;
            float height = hands ? (holder.Action is PlayerAction.Down or PlayerAction.Dive ? 0.35f : 1.35f) : Ball.Radius;
            var next = new Vector3(spot.X, height, spot.Y);
            Ball.Velocity = (next - Ball.Position) / MathF.Max(dt, 0.001f);
            Ball.Position = next;
            return;
        }

        if (Phase is Phase.PreSnap or Phase.KickAim or Phase.Restart or Phase.HalfTime or Phase.FullTime)
        {
            return;
        }

        var previous = Ball.Position;
        Ball.FlightTime += dt;
        Ball.Velocity.Y -= Gravity * dt;
        Ball.Position += Ball.Velocity * dt;
        if (Ball.Position.Y < Ball.Radius)
        {
            Ball.Position.Y = Ball.Radius;
            if (Phase == Phase.FootballLive && Ball.Flight == BallFlight.Pass)
            {
                Incomplete();
            }
            else if (Ball.Flight == BallFlight.Punt)
            {
                Ball.Flight = BallFlight.Loose;
            }

            if (Ball.Velocity.Y < -2.5f)
            {
                Ball.Velocity.Y *= -0.55f;
                Ball.Velocity.X *= 0.8f;
                Ball.Velocity.Z *= 0.8f;
            }
            else
            {
                Ball.Velocity.Y = 0f;
                var flat = new Vector2(Ball.Velocity.X, Ball.Velocity.Z);
                float speed = flat.Length();
                float slowed = MathF.Max(0f, speed - RollDrag * dt);
                flat = speed > 0f ? flat / speed * slowed : Vector2.Zero;
                Ball.Velocity.X = flat.X;
                Ball.Velocity.Z = flat.Y;
            }
        }

        CheckFrames(previous);
        if (Phase == Phase.FootballLive || Phase == Phase.SoccerLive)
        {
            CheckReception();
        }
    }

    /// <summary>Goals, posts, netting and the boundary lines.</summary>
    private void CheckFrames(Vector3 previous)
    {
        var p = Ball.Position;
        float end = MathF.Sign(p.X) * FieldLayout.HalfLength;

        // Once in the net or behind the posts, the netting holds the ball.
        if (Phase == Phase.Dead)
        {
            if (MathF.Abs(previous.X) > FieldLayout.HalfLength && MathF.Abs(previous.Z) <= FieldLayout.GoalHalfWidth
                && previous.X > 0f && MathF.Abs(p.X) > FieldLayout.HalfLength + FieldLayout.NetDepth - 0.3f)
            {
                Ball.Velocity = new Vector3(-Ball.Velocity.X * 0.1f, 0f, Ball.Velocity.Z * 0.2f);
                Ball.Position.X = previous.X;
            }

            return;
        }

        if (MathF.Abs(p.X) <= FieldLayout.HalfLength && MathF.Abs(p.Z) <= FieldLayout.HalfWidth)
        {
            return;
        }

        if (MathF.Abs(p.X) > FieldLayout.HalfLength && MathF.Abs(previous.X) <= FieldLayout.HalfLength)
        {
            float t = (end - previous.X) / (p.X - previous.X);
            var cross = Vector3.Lerp(previous, p, t);
            float bar = end > 0 ? FieldLayout.NetHeight : FieldLayout.CrossbarHeight;
            float wide = MathF.Abs(MathF.Abs(cross.Z) - FieldLayout.GoalHalfWidth);
            bool post = wide < 0.22f && cross.Y < bar + 0.2f;
            bool woodwork = post || (MathF.Abs(cross.Y - bar) < 0.2f && MathF.Abs(cross.Z) < FieldLayout.GoalHalfWidth);
            bool between = MathF.Abs(cross.Z) < FieldLayout.GoalHalfWidth && cross.Y < bar;
            if (woodwork)
            {
                Ball.Position = previous;
                Ball.Velocity = new Vector3(-Ball.Velocity.X * 0.45f, Ball.Velocity.Y * 0.4f, Ball.Velocity.Z * 0.6f + Spread(3f));
                Ball.Flight = BallFlight.Loose;
                Emit(new Collision(0.7f));
                return;
            }

            if (Ball.Flight == BallFlight.PlaceKick)
            {
                ResolveKick(end > 0 && between, MathF.Abs(cross.Z) >= FieldLayout.GoalHalfWidth ? "Wide" : "Over the bar");
                return;
            }

            if (between && end < 0 && Ball.LastTouch == Side.Soccer && Phase == Phase.SoccerLive)
            {
                SoccerGoal();
                return;
            }

            if (between && end > 0 && Ball.LastTouch == Side.Soccer && Phase == Phase.SoccerLive)
            {
                AddScore(Side.American, "OWN GOAL", GameRules.OwnGoalPoints);
                Stop(2.5f, "OWN GOAL", $"American +{GameRules.OwnGoalPoints}",
                    () => SetupRestart(RestartKind.Kickoff, Side.Soccer, Vector2.Zero), 2);
                return;
            }
        }

        if (Ball.Flight == BallFlight.PlaceKick)
        {
            ResolveKick(false, "Wide");
            return;
        }

        BallOut(p);
    }

    private void BallOut(Vector3 p)
    {
        if (Phase == Phase.FootballLive)
        {
            Incomplete();
            return;
        }

        if (Phase != Phase.SoccerLive)
        {
            return;
        }

        var spot = new Vector2(p.X, p.Z);
        bool overEnd = MathF.Abs(p.X) > FieldLayout.HalfLength;
        float zSign = p.Z >= 0f ? 1f : -1f;
        if (Ball.LastTouch == Side.American)
        {
            var kind = overEnd ? (p.X < 0f ? RestartKind.Corner : RestartKind.GoalKick) : RestartKind.ThrowIn;
            var mark = kind switch
            {
                RestartKind.Corner => new Vector2(FieldLayout.UprightsX + 0.5f, zSign * (FieldLayout.HalfWidth - 0.5f)),
                RestartKind.GoalKick => new Vector2(FieldLayout.NetX - 6f, zSign * 4f),
                _ => spot,
            };
            string title = kind switch { RestartKind.Corner => "CORNER KICK", RestartKind.GoalKick => "GOAL KICK", _ => "THROW-IN" };
            Stop(1.2f, title, "Soccer ball", () => SetupRestart(kind, Side.Soccer, mark));
        }
        else
        {
            // The American team restarts with a fresh set of downs where the ball left.
            float x = overEnd ? (p.X < 0f ? -30f : 40f) : p.X;
            Stop(1.5f, "OUT OF BOUNDS", "American ball, first down", () => StartSeries(x, p.Z));
        }
    }

    private void CheckReception()
    {
        if (Ball.Holder is not null || Ball.Flight == BallFlight.PlaceKick && Ball.FlightTime < 0.25f)
        {
            return;
        }

        // A ball that has slowed right down is there for anyone, including players who already fumbled at it.
        if (Ball.Velocity.LengthSquared() < 16f)
        {
            _attempted.Clear();
        }

        foreach (var p in Players)
        {
            bool keeperDiving = p.Action == PlayerAction.KeeperDive;
            bool sliding = p.Action is PlayerAction.Slide or PlayerAction.Dive;
            if ((p.Incapacitated && !keeperDiving && !sliding) || (p == Ball.Kicker && Ball.FlightTime < 0.5f)
                || (p.Cooldown > 0f && !sliding && Ball.Flight == BallFlight.Loose)
                || (Ball.Flight == BallFlight.Punt && p.Side == Side.American)
                || _attempted.Contains(p))
            {
                continue;
            }

            float reach = p.IsKeeper ? (keeperDiving ? 1.9f : 1.3f) : 1.05f;
            float height = p.IsKeeper ? 3.1f : p.Side == Side.American ? 2.8f : 2.2f;
            if (Vector2.Distance(p.Position, Ball.Ground) > reach || Ball.Position.Y > height)
            {
                continue;
            }

            _attempted.Add(p);
            if (Receive(p, keeperDiving))
            {
                return;
            }
        }
    }

    /// <summary>A player got to a free ball. Returns true if that settles it.</summary>
    private bool Receive(Player p, bool diving)
    {
        float speed = Ball.Velocity.Length();
        if (Phase == Phase.SoccerLive && speed < 4f && (p.Side == Side.American && Ball.Flight != BallFlight.Punt))
        {
            var spot = p.Position;
            Give(p);
            Stop(1.8f, "RECOVERED!", "American ball, first down", () => StartSeries(spot.X, spot.Y));
            return true;
        }

        if (p.IsKeeper && Ball.Flight is BallFlight.PlaceKick or BallFlight.Shot or BallFlight.Pass or BallFlight.Loose)
        {
            bool kick = Ball.Flight == BallFlight.PlaceKick;
            if (kick && !Chance(diving ? 0.3f : 0.45f))
            {
                return false;
            }

            p.Act(diving ? PlayerAction.KeeperDive : PlayerAction.Catch, diving ? p.ActionLength - p.ActionTime : 0.6f);
            Emit(new Collision(0.6f));
            if (kick)
            {
                ResolveKick(false, "Saved by the keeper");
                return true;
            }

            if (Phase == Phase.FootballLive)
            {
                Possession = Side.Soccer;
                SetPhase(Phase.SoccerLive);
            }

            Give(p);
            _decisionTime = -0.8f;
            Emit(new Announcement("SAVE!", "Keeper's ball"));
            return true;
        }

        if (Ball.Flight is BallFlight.PlaceKick or BallFlight.Shot)
        {
            bool lastMan = p.Side == Side.American && p.Index == 0 && Ball.Flight == BallFlight.Shot;
            if (!Chance(Ball.Flight == BallFlight.PlaceKick ? 0.12f : lastMan ? 0.65f : 0.3f))
            {
                return false;
            }

            Deflect(p);
            if (Phase == Phase.FootballLive)
            {
                ResolveKick(false, "Blocked");
            }

            return true;
        }

        if (Phase == Phase.FootballLive)
        {
            return ReceiveInFootball(p);
        }

        // Open soccer play.
        if (p.Side == Side.Soccer)
        {
            if (_offside.Contains(p))
            {
                var spot = p.Position;
                Ball.Flight = BallFlight.Loose;
                Stop(1.8f, "OFFSIDE", "American ball, first down", () => StartSeries(spot.X, spot.Y));
                return true;
            }

            _offside.Clear();
            p.Act(PlayerAction.Catch, 0.2f);
            Give(p);
            _decisionTime = 0f;
            return true;
        }

        // An American player gets hands on it: usually it slips by, sometimes it is caught and returned.
        if (Chance(speed > 24f ? 0.05f : 0.2f))
        {
            _offside.Clear();
            p.Act(PlayerAction.Catch, 0.4f);
            Give(p);
            Possession = Side.American;
            LineOfScrimmage = MathHelper.Clamp(p.Position.X, -49f, 49f);
            ScrimmageZ = p.Position.Y;
            FirstDownX = MathF.Min(LineOfScrimmage + GameRules.FirstDownYards, FieldLayout.GoalLineX);
            Down = 1;
            Call = PlayCall.Run;
            _passThrown = true;
            _returning = true;
            SetPhase(Phase.FootballLive);
            Emit(new Announcement("TAKEAWAY!", "Run it back"));
            return true;
        }

        if (!Chance(0.2f))
        {
            return false;
        }

        Deflect(p);
        return true;
    }

    private bool ReceiveInFootball(Player p)
    {
        if (p.Side == Side.American)
        {
            bool covered = Team(Side.Soccer).Any(d => Vector2.Distance(d.Position, p.Position) < 1.6f);
            float odds = p == Ball.Target ? (covered ? 0.66f : 0.92f) : p.Index <= 5 ? 0.45f : 0f;
            if (Ball.Flight == BallFlight.Loose)
            {
                odds = 0.8f;
            }

            if (Chance(odds))
            {
                p.Act(PlayerAction.Catch, 0.45f);
                Give(p);
                return true;
            }

            return false;
        }

        if (Chance(0.14f))
        {
            p.Act(PlayerAction.Catch, 0.3f);
            Give(p);
            Possession = Side.Soccer;
            SetPhase(Phase.SoccerLive);
            _decisionTime = 0f;
            Emit(new Announcement("INTERCEPTED!", "Soccer ball"));
            return true;
        }

        if (Chance(0.18f))
        {
            Deflect(p);
            return true;
        }

        return false;
    }

    private void Deflect(Player p)
    {
        Ball.Velocity = new Vector3(-Ball.Velocity.X * 0.2f + Spread(3f), 3f, -Ball.Velocity.Z * 0.2f + Spread(3f));
        Ball.LastTouch = p.Side;
        Ball.Kicker = p;
        Ball.Target = null;
        p.Cooldown = 0.5f;
        if (Phase != Phase.FootballLive)
        {
            Ball.Flight = BallFlight.Loose;
        }

        Emit(new Collision(0.4f));
    }
}
