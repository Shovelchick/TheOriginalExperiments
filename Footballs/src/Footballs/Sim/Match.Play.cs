using Footballs.Config;
using Microsoft.Xna.Framework;

namespace Footballs.Sim;

internal sealed partial class Match
{
    private float _decisionTime;
    private float _switchTime;
    private float _idleTime;
    private bool _returning;

    // ---- selecting who the person controls ----

    private void UpdateControlled(Command input)
    {
        _idleTime = input.Move == Vector2.Zero ? _idleTime + 1f / 60f : 0f;
        _switchTime += 1f / 60f;
        if (HumanSide is not { } human)
        {
            Controlled = null;
            return;
        }

        if (Phase == Phase.PreSnap)
        {
            Controlled = human == Side.American ? Players[0] : NearestTo(human, Ball.Ground);
            return;
        }

        if (Phase == Phase.KickAim)
        {
            Controlled = human == Side.American ? Players[1] : Players[11];
            return;
        }

        if (Ball.Holder?.Side == human)
        {
            Controlled = Ball.Holder;
            return;
        }

        if (Ball.Target?.Side == human)
        {
            Controlled = Ball.Target;
            return;
        }

        var ordered = Team(human).Where(p => !p.IsKeeper).OrderBy(p => Vector2.DistanceSquared(p.Position, Ball.Ground)).ToList();
        if (input.Switch && !(human == Side.American && Possession == Side.American))
        {
            Controlled = ordered[0] == Controlled ? ordered[1] : ordered[0];
            _switchTime = -2f;
        }
        else if (Controlled is null || Controlled.Side != human || (_switchTime > 1f && _idleTime > 0.3f))
        {
            Controlled = ordered[0];
            _switchTime = 0f;
        }
    }

    private Player NearestTo(Side side, Vector2 point, bool includeKeeper = false) =>
        Team(side).Where(p => includeKeeper || !p.IsKeeper).MinBy(p => Vector2.DistanceSquared(p.Position, point))!;

    // ---- movement ----

    private static void Steer(Player p, Vector2 direction, float speed, float dt)
    {
        if (p.Incapacitated)
        {
            // Lunges keep sliding and bleed off speed.
            p.Velocity *= MathF.Max(0f, 1f - 3.5f * dt);
        }
        else
        {
            var wanted = direction * speed;
            var change = wanted - p.Velocity;
            float limit = 34f * dt;
            if (change.Length() > limit)
            {
                change = Vector2.Normalize(change) * limit;
            }

            p.Velocity += change;
        }

        p.Position += p.Velocity * dt;
        p.Position.X = MathHelper.Clamp(p.Position.X, -FieldLayout.HalfLength - 3f, FieldLayout.HalfLength + 3f);
        p.Position.Y = MathHelper.Clamp(p.Position.Y, -FieldLayout.HalfWidth - 3f, FieldLayout.HalfWidth + 3f);
        float moving = p.Velocity.Length();
        p.Stride += moving * dt;
        if (moving > 0.6f && !p.Incapacitated)
        {
            Turn(p, MathF.Atan2(p.Velocity.Y, p.Velocity.X), 12f * dt);
        }
    }

    private static void Turn(Player p, float heading, float amount) =>
        p.Facing += MathHelper.WrapAngle(heading - p.Facing) * MathF.Min(1f, amount);

    private void Seek(Player p, Vector2 target, float dt, float effort = 1f)
    {
        var gap = target - p.Position;
        float distance = gap.Length();
        if (distance < 0.3f)
        {
            Steer(p, Vector2.Zero, 0f, dt);
            if (!p.Incapacitated)
            {
                var look = Ball.Ground - p.Position;
                Turn(p, MathF.Atan2(look.Y, look.X), 6f * dt);
            }

            return;
        }

        Steer(p, gap / distance, p.TopSpeed * effort * MathF.Min(1f, distance / 1.5f), dt);
    }

    /// <summary>CPU players run a touch slower than a sprinting person.</summary>
    private float Effort(Player p) => HumanSide is null || p.Side == HumanSide ? 0.95f : 0.9f;

    private void Drive(Player p, Command input, float dt)
    {
        var direction = input.Move;
        if (direction != Vector2.Zero)
        {
            direction.Normalize();
        }

        Steer(p, direction, direction == Vector2.Zero ? 0f : p.TopSpeed * (input.Sprint ? 1.18f : 0.95f), dt);
    }

    // A carrier the person leaves alone holds up briefly, then plays on by itself.
    private bool IsDriven(Player p, Command input) =>
        p == Controlled && (input.Move != Vector2.Zero || (Ball.Holder == p && _idleTime < 0.6f));

    private void SeparatePlayers()
    {
        for (int i = 0; i < Players.Count; i++)
        {
            for (int j = i + 1; j < Players.Count; j++)
            {
                var a = Players[i];
                var b = Players[j];
                var gap = b.Position - a.Position;
                float distance = gap.Length();
                if (distance >= 0.85f || distance < 0.0001f || a.Incapacitated || b.Incapacitated)
                {
                    continue;
                }

                var push = gap / distance * (0.85f - distance) * 0.5f;
                a.Position -= push;
                b.Position += push;
            }
        }
    }

    private void Tackle(Player tackler, Vector2 toward)
    {
        var direction = toward - tackler.Position;
        direction = direction == Vector2.Zero ? Vector2.UnitX : Vector2.Normalize(direction);
        tackler.Facing = MathF.Atan2(direction.Y, direction.X);
        tackler.Act(tackler.Side == Side.Soccer ? PlayerAction.Slide : PlayerAction.Dive, 0.8f);
        tackler.Velocity = direction * 9.5f;
        tackler.Cooldown = 1.6f;
    }

    // ---- American football, live ----

    private void UpdateFootball(float dt, Command input)
    {
        if (Ball.Flight == BallFlight.PlaceKick)
        {
            KeeperAi(dt);
            foreach (var p in Players.Where(p => !p.IsKeeper))
            {
                Steer(p, Vector2.Zero, 0f, dt);
            }

            if (_phaseTime > 4f)
            {
                ResolveKick(false, "Short");
            }

            return;
        }

        var carrier = Ball.Holder;
        var quarterback = Players[0];

        if (Call == PlayCall.Punt && carrier == quarterback && _phaseTime > 0.9f)
        {
            Punt(quarterback);
            return;
        }

        if (Call == PlayCall.Run && carrier == quarterback && _phaseTime > 0.55f && !_returning)
        {
            quarterback.Act(PlayerAction.Throw, 0.35f);
            Give(Players[1]);
            carrier = Players[1];
        }

        bool passing = Call == PlayCall.Pass && carrier == quarterback && !_passThrown && !_returning;
        foreach (var p in Team(Side.American))
        {
            if (IsDriven(p, input))
            {
                Drive(p, input, dt);
            }
            else
            {
                OffenseAi(p, carrier, dt);
            }
        }

        foreach (var p in Team(Side.Soccer))
        {
            if (p.IsKeeper && carrier != p)
            {
                KeeperAi(dt);
            }
            else if (IsDriven(p, input))
            {
                Drive(p, input, dt);
            }
            else
            {
                CoverAi(p, carrier, dt);
            }
        }

        if (passing && quarterback.Position.X <= LineOfScrimmage + 0.3f)
        {
            if (HumanSide == Side.American)
            {
                if (input.Switch)
                {
                    int[] order = [2, 3, 4, 5, 1];
                    Receiver = Players[order[(Array.IndexOf(order, Receiver?.Index ?? 2) + 1) % order.Length]];
                }

                if (input.Action && _phaseTime > 0.3f)
                {
                    Throw(quarterback, Receiver ?? Players[2]);
                }
            }
            else if (_phaseTime > 1.3f)
            {
                var open = new[] { Players[2], Players[3], Players[4], Players[5], Players[1] }
                    .MaxBy(r => Openness(r, Side.Soccer) + MathF.Min(r.Position.X - LineOfScrimmage, 14f) * 0.25f + Spread(1.5f))!;
                if (Openness(open, Side.Soccer) > 3f || _phaseTime > 3f)
                {
                    Receiver = open;
                    Throw(quarterback, open);
                }
            }
        }
        else if (HumanSide == Side.American && carrier == Controlled && carrier is not null && input.Action && _phaseTime > 0.5f
                 && !passing && carrier.Cooldown <= 0f)
        {
            Tackle(carrier, carrier.Position + new Vector2(MathF.Cos(carrier.Facing), MathF.Sin(carrier.Facing)));
        }

        if (HumanSide == Side.Soccer && input.Action && Controlled is { Incapacitated: false, Cooldown: <= 0f } tackler)
        {
            Tackle(tackler, carrier?.Position ?? Ball.Ground);
        }

        if (carrier is { Side: Side.American })
        {
            ResolveCarrier(carrier);
        }

        if (Phase == Phase.FootballLive && _phaseTime > 25f)
        {
            EndDown(Ball.Position.X, Ball.Position.Z, "WHISTLE");
        }
    }

    private void ResolveCarrier(Player carrier)
    {
        if (carrier.Position.X >= FieldLayout.GoalLineX)
        {
            _returning = false;
            Touchdown();
            return;
        }

        if (MathF.Abs(carrier.Position.Y) > FieldLayout.HalfWidth || carrier.Position.X < -FieldLayout.HalfLength)
        {
            FinishRun(carrier, "OUT OF BOUNDS");
            return;
        }

        // A carrier who dives goes down when the dive ends.
        if (carrier.Action == PlayerAction.Dive && carrier.ActionTime > 0.45f)
        {
            FinishRun(carrier, "DOWN");
            return;
        }

        foreach (var d in Team(Side.Soccer))
        {
            bool lunging = d.Action is PlayerAction.Slide or PlayerAction.KeeperDive;
            float reach = lunging ? 1.4f : 1.0f;
            if (Vector2.Distance(d.Position, carrier.Position) > reach || (!lunging && (d.Incapacitated || d.Cooldown > 0f)))
            {
                continue;
            }

            d.Cooldown = 1.3f;
            float roll = _random.NextSingle();
            Emit(new Collision(0.8f));
            if (roll < (lunging ? 0.15f : 0.05f))
            {
                carrier.Act(PlayerAction.Stumble, 0.9f);
                _returning = false;
                Pop(carrier.Side);
                Possession = Side.Soccer;
                SetPhase(Phase.SoccerLive);
                Emit(new Announcement("STRIPPED!", "Soccer ball"));
                return;
            }

            if (roll < (lunging ? 0.88f : 0.7f))
            {
                carrier.Act(PlayerAction.Down, 1.4f);
                FinishRun(carrier, carrier == Players[0] && Call == PlayCall.Pass && !_passThrown ? "SACK" : "TACKLED");
                return;
            }

            d.Act(PlayerAction.Stumble, 0.9f);
            return;
        }
    }

    private void FinishRun(Player carrier, string reason)
    {
        if (_returning)
        {
            _returning = false;
            var spot = carrier.Position;
            Stop(1.8f, reason, "American ball, first down", () => StartSeries(spot.X, spot.Y));
            return;
        }

        EndDown(carrier.Position.X, carrier.Position.Y, reason);
    }

    private void OffenseAi(Player p, Player? carrier, float dt)
    {
        float effort = Effort(p);
        if (carrier == p)
        {
            if (p.Index == 0 && Call == PlayCall.Pass && !_passThrown && !_returning && _phaseTime < 3.6f)
            {
                Seek(p, new Vector2(LineOfScrimmage - 7f, ScrimmageZ), dt, effort * 0.75f);
            }
            else if (p.Index == 0 && (Call != PlayCall.Pass) && !_returning)
            {
                Seek(p, p.Home, dt, effort * 0.6f);
            }
            else
            {
                RunWithBall(p, dt, effort);
            }

            return;
        }

        if (Ball.Target == p)
        {
            Seek(p, Ball.Landing(), dt, effort);
            return;
        }

        if (Ball.Holder is null && Ball.Flight == BallFlight.Loose)
        {
            Seek(p, Ball.Ground, dt, effort);
            return;
        }

        bool blocker = p.Index >= 6 || (p.Index == 5 && Call == PlayCall.Run) || _returning || carrier is { Index: not 0 };
        if (blocker)
        {
            var focus = carrier?.Position ?? new Vector2(LineOfScrimmage - 6f, ScrimmageZ);
            var threat = Team(Side.Soccer).Where(d => !d.IsKeeper && !d.Incapacitated)
                .MinBy(d => Vector2.DistanceSquared(d.Position, p.Position) + Vector2.DistanceSquared(d.Position, focus) * 0.4f);
            if (threat is not null)
            {
                Seek(p, Vector2.Lerp(threat.Position, focus, 0.18f), dt, effort * 0.85f);
                if (Vector2.Distance(p.Position, threat.Position) < 1.15f)
                {
                    threat.Velocity *= 0.82f;
                }
            }

            return;
        }

        // Pass routes: a release upfield, then a break.
        float time = _phaseTime;
        var route = p.Index switch
        {
            2 => new Vector2(time < 1.6f ? 12f : 26f, time < 1.6f ? -26f : -18f),
            3 => new Vector2(time < 1.4f ? 9f : 8f, time < 1.4f ? 27f : 16f),
            4 => new Vector2(time < 1.2f ? 7f : 20f, time < 1.2f ? 17f : 5f),
            5 => new Vector2(time < 1f ? 5f : 7f, time < 1f ? -9f : -1f),
            1 => new Vector2(time < 1.2f ? -3f : 4f, 11f),
            _ => new Vector2(-6f, 0f),
        };
        var goal = new Vector2(
            MathF.Min(LineOfScrimmage + route.X, FieldLayout.HalfLength - 3f),
            MathHelper.Clamp(ScrimmageZ + route.Y, -33f, 33f));
        Seek(p, goal, dt, effort);
    }

    private void RunWithBall(Player p, float dt, float effort)
    {
        var heading = new Vector2(1f, 0f);
        foreach (var d in Team(Side.Soccer))
        {
            var away = p.Position - d.Position;
            float distance = away.Length();
            if (distance is > 0.01f and < 8f && d.Position.X > p.Position.X - 2f && !d.Incapacitated)
            {
                heading += away / distance * (1.6f / distance) * 2f;
            }
        }

        if (MathF.Abs(p.Position.Y) > 28f)
        {
            heading.Y -= MathF.Sign(p.Position.Y) * 1.5f;
        }

        heading.X = MathF.Max(heading.X, 0.3f);
        // Carrying the ball costs a step, so pursuit can run the carrier down.
        Steer(p, Vector2.Normalize(heading), p.TopSpeed * effort * 0.93f, dt);
    }

    private void CoverAi(Player p, Player? carrier, float dt)
    {
        float effort = Effort(p);
        if (Ball.Holder is null)
        {
            var spot = Ball.Flight == BallFlight.Loose ? Ball.Ground : Ball.Landing();
            if (Vector2.Distance(p.Position, spot) < 14f)
            {
                Seek(p, spot, dt, effort);
                return;
            }
        }

        bool passLook = Call == PlayCall.Pass && !_passThrown && carrier == Players[0]
            && carrier.Position.X <= LineOfScrimmage;
        if (passLook && p.Index <= 5)
        {
            var mark = Players[p.Index switch { 1 => 3, 2 => 4, 3 => 5, 4 => 2, _ => 1 }];
            Seek(p, mark.Position + new Vector2(1.6f, 0f), dt, effort * 0.93f);
            return;
        }

        // Pursue where the carrier is heading, not where they are.
        var target = carrier is null ? Ball.Ground
            : carrier.Position + carrier.Velocity * MathHelper.Clamp(Vector2.Distance(carrier.Position, p.Position) / 9f, 0.1f, 1.2f);
        if (passLook && p.Index is 6 or 7 && _phaseTime < 2f)
        {
            target = new Vector2(LineOfScrimmage + 6f, p.Home.Y);
        }

        Seek(p, target, dt, effort * (passLook ? 0.82f : 0.96f));
    }

    private float Openness(Player receiver, Side defenders) =>
        Team(defenders).Min(d => Vector2.Distance(d.Position, receiver.Position));

    private void Throw(Player thrower, Player receiver)
    {
        _passThrown = true;
        var from = new Vector3(thrower.Position.X, 2.1f, thrower.Position.Y);
        float time = MathHelper.Clamp(Vector2.Distance(thrower.Position, receiver.Position) / 21f, 0.45f, 2.1f);
        var spot = receiver.Position + receiver.Velocity * time * 0.8f;
        spot += new Vector2(Spread(0.8f), Spread(0.8f));
        thrower.Facing = MathF.Atan2(spot.Y - thrower.Position.Y, spot.X - thrower.Position.X);
        thrower.Act(PlayerAction.Throw, 0.55f);
        Ball.Position = from;
        Launch(thrower, Velocity(from, new Vector3(spot.X, 1.5f, spot.Y), time), BallFlight.Pass);
        Ball.Target = receiver;
        Emit(new BallStruck(0.45f));
    }

    private void Punt(Player punter)
    {
        var spot = new Vector3(
            MathF.Min(punter.Position.X + 48f + Spread(7f), FieldLayout.HalfLength - 8f),
            Ball.Radius,
            Spread(20f));
        punter.Act(PlayerAction.Kick, 0.7f);
        punter.Facing = MathF.Atan2(spot.Z - punter.Position.Y, spot.X - punter.Position.X);
        Ball.Position = new Vector3(punter.Position.X + 0.6f, 0.8f, punter.Position.Y);
        Launch(punter, Velocity(Ball.Position, spot, 2.6f), BallFlight.Punt);
        Emit(new BallStruck(1f));
        Emit(new Announcement("PUNT", "Soccer ball once it comes down"));
        Possession = Side.Soccer;
        SetPhase(Phase.SoccerLive);
    }
}
