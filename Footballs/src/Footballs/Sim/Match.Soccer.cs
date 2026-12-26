using Footballs.Config;
using Microsoft.Xna.Framework;

namespace Footballs.Sim;

internal sealed partial class Match
{
    private Player? _taker;

    private void UpdateSoccer(float dt, Command input)
    {
        if (Clock <= 0f)
        {
            EndPeriod();
            return;
        }

        _decisionTime += dt;
        var holder = Ball.Holder;
        var chaser = Ball.Target ?? NearestTo(Side.Soccer, Ball.Ground);
        float offsideLine = OffsideLine();

        foreach (var p in Team(Side.Soccer))
        {
            if (p.IsKeeper && holder != p && chaser != p)
            {
                KeeperAi(dt);
            }
            else if (IsDriven(p, input))
            {
                Drive(p, input, dt);
            }
            else if (holder == p)
            {
                Dribble(p, dt);
            }
            else if (holder?.Side != Side.Soccer && p == chaser)
            {
                Seek(p, Ball.Flight == BallFlight.None ? Ball.Ground : Ball.Landing(), dt, Effort(p));
            }
            else
            {
                var spot = Formations.OpenPlaySpot(Side.Soccer, p.Index, Ball.Ground, attacking: true);
                if (p.Index >= 8)
                {
                    // Forwards make runs but hold the line so they stay onside.
                    spot.X = MathF.Max(spot.X - 6f, MathF.Min(offsideLine + 0.8f, Ball.Position.X));
                }

                Seek(p, spot, dt, Effort(p) * 0.85f);
            }
        }

        var pressers = Team(Side.American)
            .OrderBy(p => Vector2.DistanceSquared(p.Position, Ball.Ground)).Take(2).ToList();
        foreach (var p in Team(Side.American))
        {
            if (IsDriven(p, input))
            {
                Drive(p, input, dt);
            }
            else if (p.Index == 0 && Ball.Position.X < FieldLayout.UprightsX + 30f && Ball.Flight != BallFlight.Punt)
            {
                // The free safety drops onto the line between the posts, the closest thing to a keeper here.
                var post = new Vector2(FieldLayout.UprightsX + 1f, MathHelper.Clamp(Ball.Position.Z * 0.35f, -3.2f, 3.2f));
                Seek(p, post, dt, Effort(p));
            }
            else if (pressers.Contains(p) && (Ball.Flight != BallFlight.Punt))
            {
                var aim = holder is null ? Ball.Ground : holder.Position + holder.Velocity * 0.3f;
                Seek(p, aim, dt, Effort(p) * (p == pressers[0] ? 0.97f : 0.8f));
            }
            else
            {
                Seek(p, Formations.OpenPlaySpot(Side.American, p.Index, Ball.Ground, attacking: false), dt, Effort(p) * 0.85f);
            }
        }

        foreach (var p in Team(Side.American))
        {
            p.Role = Formations.Defense[p.Index].Role;
        }

        if (holder is { Side: Side.Soccer })
        {
            if (HumanSide == Side.Soccer && holder == Controlled)
            {
                HumanOnBall(holder, dt, input);
            }
            else if (_decisionTime > 0.3f)
            {
                _decisionTime = 0f;
                CpuOnBall(holder);
            }
        }

        if (HumanSide == Side.American && input.Action && Controlled is { Incapacitated: false, Cooldown: <= 0f } mine)
        {
            Tackle(mine, holder?.Position ?? Ball.Ground);
        }

        if (Phase == Phase.SoccerLive && Ball.Holder is { Side: Side.Soccer } carrier)
        {
            ResolveChallenge(carrier);
        }
    }

    private void ResolveChallenge(Player carrier)
    {
        bool inNet = carrier.Position.X <= FieldLayout.UprightsX && MathF.Abs(carrier.Position.Y) < FieldLayout.GoalHalfWidth;
        if (inNet)
        {
            SoccerGoal();
            return;
        }

        if (!carrier.IsKeeper && (MathF.Abs(carrier.Position.Y) > FieldLayout.HalfWidth || MathF.Abs(carrier.Position.X) > FieldLayout.HalfLength))
        {
            Ball.Holder = null;
            BallOut(Ball.Position);
            return;
        }

        if (carrier.IsKeeper || carrier.Cooldown > 0f)
        {
            return;
        }

        foreach (var d in Team(Side.American))
        {
            float distance = Vector2.Distance(d.Position, carrier.Position);
            if (d.Action != PlayerAction.Dive)
            {
                // CPU tacklers commit once they are close.
                if (distance < 2f && d.Cooldown <= 0f && !d.Incapacitated && d != Controlled && Chance(0.08f))
                {
                    Tackle(d, carrier.Position + carrier.Velocity * 0.15f);
                }

                continue;
            }

            if (distance > 1.15f || d.ActionTime > 0.45f)
            {
                continue;
            }

            Emit(new Collision(1f));
            var facing = new Vector2(MathF.Cos(carrier.Facing), MathF.Sin(carrier.Facing));
            bool fromBehind = Vector2.Dot(d.Position - carrier.Position, facing) < -0.4f;
            if (Chance(fromBehind ? 0.3f : 0.05f))
            {
                carrier.Act(PlayerAction.Down, 1.2f);
                Foul(carrier.Position);
            }
            else if (Chance(0.7f))
            {
                carrier.Act(PlayerAction.Down, 1.2f);
                var spot = carrier.Position;
                Give(d);
                Stop(1.8f, "TACKLED!", "American ball, first down", () => StartSeries(spot.X, spot.Y));
            }
            else
            {
                d.ActionLength = 1.4f;
                carrier.Cooldown = 0.6f;
            }

            return;
        }
    }

    private void Foul(Vector2 spot)
    {
        Ball.Holder = null;
        bool penalty = spot.X < FieldLayout.UprightsX + FieldLayout.PenaltyDepth
            && MathF.Abs(spot.Y) < FieldLayout.PenaltyHalfWidth;
        if (penalty)
        {
            var mark = new Vector2(FieldLayout.UprightsX + FieldLayout.PenaltySpotDistance, 0f);
            Stop(2.4f, "PENALTY KICK", "Foul in the box", () => SetupRestart(RestartKind.Penalty, Side.Soccer, mark), 2);
        }
        else
        {
            Stop(1.8f, "FOUL", "Soccer free kick", () => SetupRestart(RestartKind.FreeKick, Side.Soccer, spot));
        }
    }

    private void Dribble(Player p, float dt)
    {
        if (p.IsKeeper)
        {
            Steer(p, Vector2.Zero, 0f, dt);
            Turn(p, MathHelper.Pi, 6f * dt);
            return;
        }

        var heading = Vector2.Normalize(new Vector2(FieldLayout.UprightsX, p.Position.Y * 0.4f) - p.Position);
        foreach (var d in Team(Side.American))
        {
            var away = p.Position - d.Position;
            float distance = away.Length();
            if (distance is > 0.01f and < 6f && d.Position.X < p.Position.X + 1f && !d.Incapacitated)
            {
                heading += away / distance * (3f / distance);
            }
        }

        if (MathF.Abs(p.Position.Y) > 30f)
        {
            heading.Y -= MathF.Sign(p.Position.Y) * 1.5f;
        }

        Steer(p, Vector2.Normalize(heading), p.TopSpeed * Effort(p) * 0.88f, dt);
    }

    private void CpuOnBall(Player holder)
    {
        float goalDistance = holder.Position.X - FieldLayout.UprightsX;
        float pressure = Openness(holder, Side.American);
        if (holder.IsKeeper)
        {
            PassTo(holder, BestPass(holder, null));
            return;
        }

        if (goalDistance < 22f && MathF.Abs(holder.Position.Y) < 20f && Chance(goalDistance < 16f ? 0.8f : 0.3f))
        {
            Shoot(holder, Spread(6.2f), 0.55f + _random.NextSingle() * 0.35f);
            return;
        }

        if ((pressure < 4f && Chance(0.6f)) || Chance(0.12f))
        {
            PassTo(holder, BestPass(holder, null));
        }
    }

    private void HumanOnBall(Player holder, float dt, Command input)
    {
        if (input.Shoot)
        {
            ShotCharge = MathF.Min(1f, ShotCharge + dt * 1.4f);
        }

        if (input.ShootReleased && ShotCharge > 0f)
        {
            // W and S pick the corner; a longer hold hits harder and higher.
            Shoot(holder, input.Move.Y * 3.5f + Spread(0.7f), ShotCharge);
            ShotCharge = 0f;
        }
        else if (input.Action)
        {
            var wanted = input.Move != Vector2.Zero ? Vector2.Normalize(input.Move)
                : new Vector2(MathF.Cos(holder.Facing), MathF.Sin(holder.Facing));
            PassTo(holder, BestPass(holder, wanted));
        }
    }

    private Player BestPass(Player from, Vector2? wanted)
    {
        float line = OffsideLine();
        return Team(Side.Soccer).Where(p => p != from).MaxBy(p =>
        {
            var gap = p.Position - from.Position;
            float distance = gap.Length();
            var direction = gap / MathF.Max(distance, 0.01f);
            float score = -MathF.Abs(distance - 15f) * 0.15f + MathF.Min(Openness(p, Side.American), 9f) * 0.5f;
            score += wanted is { } w ? Vector2.Dot(direction, w) * 12f : -gap.X * 0.22f + Spread(2f);
            if (wanted is null && p.Position.X < line && p.Position.X < from.Position.X && p.Position.X < 0f)
            {
                score -= 20f;
            }

            return p.IsKeeper ? score - 6f : score;
        })!;
    }

    /// <summary>X of the second-last defender from the uprights end.</summary>
    private float OffsideLine() => Team(Side.American).Select(p => p.Position.X).Order().ElementAt(1);

    private void MarkOffside(Player passer)
    {
        _offside.Clear();
        float line = OffsideLine();
        foreach (var p in Team(Side.Soccer))
        {
            if (p != passer && p.Position.X < line - 0.3f && p.Position.X < Ball.Position.X && p.Position.X < 0f)
            {
                _offside.Add(p);
            }
        }
    }

    private void PassTo(Player from, Player to)
    {
        var lead = to.Position + to.Velocity * 0.6f;
        var gap = lead - from.Position;
        float distance = gap.Length();
        from.Facing = MathF.Atan2(gap.Y, gap.X);
        from.Act(PlayerAction.Kick, 0.45f);
        Vector3 velocity;
        if (distance > 28f || from.IsKeeper)
        {
            float time = MathHelper.Clamp(distance / 20f, 0.8f, 2.2f);
            velocity = Velocity(Ball.Position, new Vector3(lead.X, 0.6f, lead.Y), time);
        }
        else
        {
            var flat = gap / MathF.Max(distance, 0.01f) * (MathF.Sqrt(2f * RollDrag * distance) + 7f);
            velocity = new Vector3(flat.X, 0.8f, flat.Y);
        }

        if (Restart is not (RestartKind.ThrowIn or RestartKind.Corner or RestartKind.GoalKick) || Phase != Phase.Restart)
        {
            MarkOffside(from);
        }

        Launch(from, velocity, BallFlight.Pass);
        Ball.Target = to;
        Emit(new BallStruck(0.5f));
    }

    private void Shoot(Player from, float aimZ, float power)
    {
        var target = new Vector3(FieldLayout.UprightsX - 0.5f, 0.3f + power * power * 2.6f, aimZ);
        float distance = Vector2.Distance(from.Position, new Vector2(target.X, target.Z));
        float time = MathF.Max(0.3f, distance / MathHelper.Lerp(20f, 34f, power));
        from.Facing = MathF.Atan2(target.Z - from.Position.Y, target.X - from.Position.X);
        from.Act(PlayerAction.Kick, 0.6f);
        _offside.Clear();
        Launch(from, Velocity(Ball.Position, target, time), BallFlight.Shot);
        Emit(new BallStruck(0.6f + power * 0.4f));
    }

    private void KeeperAi(float dt)
    {
        var keeper = Players[11];
        if (keeper.Incapacitated)
        {
            Steer(keeper, Vector2.Zero, 0f, dt);
            return;
        }

        float line = FieldLayout.NetX - 1.2f;
        bool incoming = Ball.Holder is null && Ball.Velocity.X > 8f && Ball.Position.X > 20f;
        if (incoming)
        {
            float arrive = (line - Ball.Position.X) / Ball.Velocity.X;
            float z = Ball.Position.Z + Ball.Velocity.Z * arrive;
            float gap = z - keeper.Position.Y;
            if (arrive is > 0f and < 0.38f && MathF.Abs(gap) is > 0.7f and < 4.5f)
            {
                keeper.DiveSide = MathF.Sign(gap);
                keeper.Facing = MathHelper.Pi;
                keeper.Act(PlayerAction.KeeperDive, 1.1f);
                keeper.Velocity = new Vector2(0f, MathF.Sign(gap) * MathF.Min(9f, MathF.Abs(gap) / MathF.Max(arrive, 0.15f)));
                return;
            }

            Seek(keeper, new Vector2(line, MathHelper.Clamp(z, -3.5f, 3.5f)), dt, 0.6f);
        }
        else
        {
            Seek(keeper, new Vector2(line - 0.5f, MathHelper.Clamp(Ball.Position.Z * 0.18f, -3f, 3f)), dt, 0.7f);
        }

        if (keeper.Velocity.Length() < 2f)
        {
            Turn(keeper, MathHelper.Pi, 8f * dt);
        }
    }

    private void SoccerGoal()
    {
        AddScore(Side.Soccer, "GOAL", GameRules.SoccerGoalPoints);
        if (Ball.Kicker is { } scorer)
        {
            scorer.Act(PlayerAction.Celebrate, 3f);
        }

        Ball.Holder = null;
        Ball.Flight = BallFlight.Loose;
        Stop(3f, "GOAL!", $"Soccer +{GameRules.SoccerGoalPoints}", () => StartSeries(-25f, 0f), 2);
    }

    // ---- set pieces ----

    private void SetupRestart(RestartKind kind, Side side, Vector2 spot)
    {
        Restart = kind;
        Possession = Side.Soccer;
        SetPhase(Phase.Restart);
        _converting = false;
        _offside.Clear();
        spot.X = MathHelper.Clamp(spot.X, -FieldLayout.HalfLength + 0.3f, FieldLayout.HalfLength - 0.3f);
        spot.Y = MathHelper.Clamp(spot.Y, -FieldLayout.HalfWidth + 0.3f, FieldLayout.HalfWidth - 0.3f);
        Ball.Holder = null;
        Ball.Target = null;
        Ball.Flight = BallFlight.None;
        Ball.Velocity = Vector3.Zero;
        Ball.Position = new Vector3(spot.X, Ball.Radius, spot.Y);

        _taker = kind switch
        {
            RestartKind.Kickoff or RestartKind.Penalty => Players[11 + 9],
            RestartKind.GoalKick => Players[11],
            _ => NearestTo(Side.Soccer, spot),
        };

        foreach (var p in Players)
        {
            p.Role = p.Side == Side.American ? Formations.Defense[p.Index].Role : Formations.Soccer[p.Index].Role;
            var home = Formations.OpenPlaySpot(p.Side, p.Index, spot, p.Side == side);
            if (kind == RestartKind.Kickoff)
            {
                // Both teams start in their own half.
                float attack = p.Side.Attack();
                home.X = attack * MathF.Min(home.X * attack, -1.5f);
            }

            var away = home - spot;
            if (p.Side != side && away.Length() < FieldLayout.CenterCircleRadius)
            {
                away = away == Vector2.Zero ? new Vector2(-p.Side.Attack(), 0f) : Vector2.Normalize(away);
                home = spot + away * FieldLayout.CenterCircleRadius;
            }

            if (kind == RestartKind.Penalty && !p.IsKeeper)
            {
                home.X = MathF.Max(home.X, FieldLayout.UprightsX + FieldLayout.PenaltyDepth + 2f + p.Index % 3);
                if (p.Side == Side.American && p.Index == 0)
                {
                    home = new Vector2(FieldLayout.UprightsX + 0.6f, 0f);
                }
            }

            p.Home = home;
        }

        var behind = kind == RestartKind.ThrowIn ? new Vector2(0f, MathF.Sign(spot.Y) * 0.7f) : new Vector2(0.9f, 0f);
        _taker.Home = spot + behind;
        _attempted.Clear();
    }

    private void UpdateRestart(float dt, Command input)
    {
        bool ready = MoveToHomes(dt);
        var taker = _taker!;
        if (!ready)
        {
            return;
        }

        var look = Ball.Ground - taker.Position;
        Turn(taker, MathF.Atan2(look.Y, look.X), 8f * dt);
        bool human = HumanSide == Side.Soccer;
        if (human)
        {
            Controlled = taker;
        }

        bool shootable = Restart is RestartKind.Penalty or RestartKind.FreeKick;
        if (human && shootable && input.Shoot)
        {
            ShotCharge = MathF.Min(1f, ShotCharge + dt * 1.4f);
        }

        bool shoot = human && shootable && input.ShootReleased && ShotCharge > 0f;
        bool pass = human ? input.Action && Restart != RestartKind.Penalty : false;
        if (!human && _phaseTime > 1.6f)
        {
            shoot = Restart == RestartKind.Penalty
                || (Restart == RestartKind.FreeKick && Ball.Position.X < FieldLayout.UprightsX + 25f);
            pass = !shoot;
        }

        if (!shoot && !pass)
        {
            return;
        }

        Give(taker);
        Ball.Position = new Vector3(Ball.Position.X, Ball.Radius, Ball.Position.Z);
        if (shoot)
        {
            Shoot(taker, human ? input.Move.Y * 3.5f + Spread(0.6f) : Spread(3.8f), human ? ShotCharge : 0.7f);
            ShotCharge = 0f;
        }
        else
        {
            var wanted = human && input.Move != Vector2.Zero ? Vector2.Normalize(input.Move) : (Vector2?)null;
            PassTo(taker, BestPass(taker, wanted));
        }

        taker.Cooldown = 1f;
        _decisionTime = 0f;
        SetPhase(Phase.SoccerLive);
    }
}
