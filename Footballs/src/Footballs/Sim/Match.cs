using Footballs.Config;
using Microsoft.Xna.Framework;

namespace Footballs.Sim;

internal enum RestartKind { Kickoff, ThrowIn, GoalKick, Corner, FreeKick, Penalty }

/// <summary>The whole simulation. It has no graphics or input dependencies, so it can run headless.</summary>
internal sealed partial class Match
{
    private readonly Random _random;
    private readonly HashSet<Player> _attempted = [];
    private readonly HashSet<Player> _offside = [];
    private readonly Queue<MatchEvent> _events = new();
    private float _phaseTime;
    private float _deadLength;
    private Action? _afterDead;
    private bool _converting;
    private bool _passThrown;
    private Side _openingSide;

    public Match(Side? humanSide, int seed)
    {
        HumanSide = humanSide;
        _random = new Random(seed);
        for (int i = 0; i < 11; i++)
        {
            Players.Add(new Player
            {
                Side = Side.American, Index = i, Number = Formations.AmericanNumbers[i],
                TopSpeed = i is >= 6 ? 5.6f : i is 2 or 3 or 4 or 1 ? 7.6f : 6.8f,
            });
        }

        for (int i = 0; i < 11; i++)
        {
            Players.Add(new Player
            {
                Side = Side.Soccer, Index = i, Number = Formations.Soccer[i].Number,
                Role = Formations.Soccer[i].Role, TopSpeed = i == 0 ? 6.2f : i >= 8 ? 7.5f : 7.0f,
            });
        }

        foreach (var p in Players)
        {
            p.Position = new Vector2(-p.Side.Attack() * (6f + p.Index), -30f + p.Index * 6f);
        }

        _openingSide = humanSide ?? Side.American;
        BeginOpening(_openingSide);
    }

    public List<Player> Players { get; } = [];
    public Ball Ball { get; } = new();
    public Side? HumanSide { get; }
    public Phase Phase { get; private set; }
    public Side Possession { get; private set; }
    public int AmericanScore { get; private set; }
    public int SoccerScore { get; private set; }
    public int Half { get; private set; } = 1;
    public float Clock { get; private set; } = GameRules.HalfSeconds;
    public float LineOfScrimmage { get; private set; } = -25f;
    public float ScrimmageZ { get; private set; }
    public float FirstDownX { get; private set; } = -15f;
    public int Down { get; private set; } = 1;
    public PlayCall Call { get; private set; }
    public RestartKind Restart { get; private set; }
    public Player? Controlled { get; private set; }
    public Player? Receiver { get; private set; }
    public float Aim { get; private set; }
    public float ShotCharge { get; private set; }
    public float PhaseTime => _phaseTime;
    public bool FootballSeries => Phase is Phase.PreSnap or Phase.FootballLive or Phase.KickAim;
    /// <summary>The American team has a series going, including the pause between its plays.</summary>
    public bool ShowsDowns => FootballSeries || (Phase == Phase.Dead && Possession == Side.American);

    public bool HumanHasBall => HumanSide == Possession;

    public IEnumerable<Player> Team(Side side) => Players.Where(p => p.Side == side);

    public bool TryDequeue(out MatchEvent e) => _events.TryDequeue(out e);

    private void Emit(MatchEvent e) => _events.Enqueue(e);

    private bool Chance(float probability) => _random.NextSingle() < probability;

    private float Spread(float amount) => (_random.NextSingle() * 2f - 1f) * amount;

    public void Update(float dt, Command input)
    {
        _phaseTime += dt;
        foreach (var p in Players)
        {
            p.Cooldown = MathF.Max(0f, p.Cooldown - dt);
            if (p.Action != PlayerAction.None)
            {
                p.ActionTime += dt;
                if (p.ActionTime >= p.ActionLength && p.Action != PlayerAction.Stance)
                {
                    p.Action = PlayerAction.None;
                }
            }
        }

        if (Phase is Phase.FootballLive or Phase.SoccerLive or Phase.KickAim or Phase.PreSnap or Phase.Restart)
        {
            UpdateControlled(input);
        }

        if (Phase is Phase.FootballLive or Phase.SoccerLive)
        {
            Clock = MathF.Max(0f, Clock - dt);
        }

        switch (Phase)
        {
            case Phase.PreSnap: UpdatePreSnap(dt, input); break;
            case Phase.FootballLive: UpdateFootball(dt, input); break;
            case Phase.KickAim: UpdateKickAim(dt, input); break;
            case Phase.SoccerLive: UpdateSoccer(dt, input); break;
            case Phase.Restart: UpdateRestart(dt, input); break;
            case Phase.Dead: UpdateDead(dt); break;
            case Phase.HalfTime:
                Settle(dt);
                if (_phaseTime > 1f && (input.Action || HumanSide is null))
                {
                    Half = 2;
                    Clock = GameRules.HalfSeconds;
                    BeginOpening(_openingSide.Other());
                }

                break;
            case Phase.FullTime:
                Settle(dt);
                break;
        }

        SeparatePlayers();
        UpdateBall(dt);
    }

    private void SetPhase(Phase phase)
    {
        Phase = phase;
        _phaseTime = 0f;
    }

    private void BeginOpening(Side side)
    {
        _converting = false;
        if (side == Side.American)
        {
            StartSeries(-25f, 0f);
        }
        else
        {
            SetupRestart(RestartKind.Kickoff, Side.Soccer, Vector2.Zero);
        }
    }

    /// <summary>Whistle, hold for a moment while the message shows, then carry on.</summary>
    private void Stop(float seconds, string title, string detail, Action next, int blasts = 1)
    {
        SetPhase(Phase.Dead);
        _deadLength = seconds;
        _afterDead = next;
        Receiver = null;
        ShotCharge = 0f;
        Emit(new WhistleBlown(blasts));
        Emit(new Announcement(title, detail));
    }

    private void UpdateDead(float dt)
    {
        Settle(dt);
        if (_phaseTime < _deadLength)
        {
            return;
        }

        if (Clock <= 0f && !_converting)
        {
            EndPeriod();
            return;
        }

        var next = _afterDead;
        _afterDead = null;
        next?.Invoke();
    }

    private void EndPeriod()
    {
        SetPhase(Half == 1 ? Phase.HalfTime : Phase.FullTime);
        Ball.Holder = null;
        Emit(new WhistleBlown(Half == 1 ? 2 : 3));
    }

    /// <summary>Players ease to a stop; a ball carrier keeps the ball.</summary>
    private void Settle(float dt)
    {
        foreach (var p in Players)
        {
            Steer(p, Vector2.Zero, 0f, dt);
        }
    }

    // ---- American football series ----

    private void StartSeries(float x, float z)
    {
        LineOfScrimmage = MathHelper.Clamp(x, -48f, 49f);
        ScrimmageZ = MathHelper.Clamp(z, -FieldLayout.HashZ, FieldLayout.HashZ);
        FirstDownX = MathF.Min(LineOfScrimmage + GameRules.FirstDownYards, FieldLayout.GoalLineX);
        Down = 1;
        PrepareSnap();
    }

    private void PrepareSnap()
    {
        Possession = Side.American;
        SetPhase(Phase.PreSnap);
        _passThrown = false;
        _returning = false;
        _attempted.Clear();
        _offside.Clear();
        Ball.Holder = null;
        Ball.Target = null;
        Ball.Flight = BallFlight.None;
        Ball.Velocity = Vector3.Zero;
        Ball.Position = new Vector3(LineOfScrimmage, Ball.Radius, ScrimmageZ);
        LineUp(Formations.Offense.Select(f => (f.Role, f.Depth, f.Z)).ToArray());

        // Soccer defends the line with a 4-3-3 compressed in front of it; the keeper stays home.
        foreach (var p in Team(Side.Soccer))
        {
            var (role, _, z, _) = Formations.Soccer[p.Index];
            p.Role = role;
            float depth = p.Index switch { 0 => 99f, 2 => 11f, 3 => 22f, 1 or 4 => 8f, 5 => 7f, 6 or 7 => 5f, _ => 1.6f };
            float lateral = p.Index is >= 8 ? z * 0.3f : z;
            p.Home = p.Index == 0
                ? new Vector2(FieldLayout.NetX - 1f, 0f)
                : new Vector2(
                    MathF.Min(LineOfScrimmage + depth, FieldLayout.HalfLength - 2f),
                    MathHelper.Clamp(ScrimmageZ + lateral, -33f, 33f));
        }
    }

    private void LineUp((string Role, float Depth, float Z)[] formation)
    {
        foreach (var p in Team(Side.American))
        {
            var (role, depth, z) = formation[p.Index];
            p.Role = role;
            p.Home = new Vector2(
                MathF.Max(LineOfScrimmage - depth, -FieldLayout.HalfLength + 1f),
                MathHelper.Clamp(ScrimmageZ + z, -33f, 33f));
        }
    }

    /// <summary>Everyone trots to their spot. Returns true once they are there.</summary>
    private bool MoveToHomes(float dt)
    {
        bool ready = true;
        foreach (var p in Players)
        {
            var gap = p.Home - p.Position;
            float distance = gap.Length();
            if (distance > 0.25f && _phaseTime > 3f)
            {
                p.Position = p.Home;
                p.Velocity = Vector2.Zero;
            }
            else if (distance > 0.25f)
            {
                ready = false;
                Steer(p, gap / distance, MathHelper.Clamp(distance * 3f, 2f, 16f), dt);
            }
            else
            {
                p.Velocity = Vector2.Zero;
                p.Facing = p.Side == Possession ? (p.Side.Attack() > 0 ? 0f : MathHelper.Pi)
                    : (p.Side.Attack() > 0 ? 0f : MathHelper.Pi);
            }
        }

        return ready;
    }

    private void UpdatePreSnap(float dt, Command input)
    {
        bool ready = MoveToHomes(dt);
        if (!ready)
        {
            return;
        }

        foreach (var p in Players)
        {
            bool lineman = p.Side == Side.American && p.Index >= 5;
            if (lineman && p.Action != PlayerAction.Stance)
            {
                p.Act(PlayerAction.Stance, float.MaxValue);
            }
        }

        if (HumanSide == Side.American)
        {
            var call = input.Call ?? (input.Action ? PlayCall.Pass : null);
            if (call is { } chosen)
            {
                Snap(chosen);
            }
        }
        else if (_phaseTime > 2.2f)
        {
            Snap(ChoosePlay());
        }
    }

    private PlayCall ChoosePlay()
    {
        float toGo = FirstDownX - LineOfScrimmage;
        if (Down == GameRules.DownsPerSeries)
        {
            if (LineOfScrimmage > 18f && toGo > 2f)
            {
                return PlayCall.FieldGoal;
            }

            if (LineOfScrimmage < 0f || toGo > 5f)
            {
                return PlayCall.Punt;
            }
        }

        return Chance(toGo < 4f ? 0.7f : 0.35f) ? PlayCall.Run : PlayCall.Pass;
    }

    private void Snap(PlayCall call)
    {
        Call = call;
        foreach (var p in Players.Where(p => p.Action == PlayerAction.Stance))
        {
            p.Action = PlayerAction.None;
        }

        Emit(new BallStruck(0.3f));
        if (call == PlayCall.FieldGoal)
        {
            BeginKick();
            return;
        }

        if (call == PlayCall.Punt)
        {
            LineUp(Formations.Punting);
        }

        var quarterback = Players[0];
        if (call == PlayCall.Punt)
        {
            quarterback.Position = quarterback.Home;
        }

        SetPhase(Phase.FootballLive);
        Give(quarterback);
        Receiver = Players[2];
        Controlled = HumanSide == Side.American ? quarterback : Controlled;
    }

    private void BeginKick()
    {
        LineUp(Formations.Kicking);
        foreach (var p in Team(Side.American))
        {
            p.Position = p.Home;
            p.Velocity = Vector2.Zero;
            p.Facing = 0f;
        }

        SetPhase(Phase.KickAim);
        Ball.Holder = null;
        Ball.Flight = BallFlight.None;
        Ball.Position = new Vector3(LineOfScrimmage - 7f, Ball.Radius, ScrimmageZ);
        Ball.Velocity = Vector3.Zero;
        Aim = 0f;
        Controlled = HumanSide == Side.American ? Players[1] : Controlled;
    }

    private void UpdateKickAim(float dt, Command input)
    {
        var kicker = Players[1];
        Aim = MathF.Sin(_phaseTime * 3.2f);

        // The rush closes in while the kicker lines it up.
        foreach (var p in Team(Side.Soccer).Where(p => p.Index >= 5))
        {
            var gap = Ball.Ground - p.Position;
            Steer(p, Vector2.Normalize(gap + new Vector2(0.01f, 0f)), 1.2f, dt);
        }

        KeeperAi(dt);
        foreach (var p in Team(Side.American))
        {
            Steer(p, Vector2.Zero, 0f, dt);
        }

        bool human = HumanSide == Side.American;
        bool kick = human ? (input.Action || input.Shoot) && _phaseTime > 0.25f : _phaseTime > 1.6f;
        if (!kick && _phaseTime < 4f)
        {
            return;
        }

        float aim = human ? Aim * 7f : Spread(4.2f);
        float distance = FieldLayout.NetX - Ball.Position.X;
        var target = new Vector3(FieldLayout.NetX + 0.5f, 0.5f + _random.NextSingle() * 2f, aim);
        float time = MathHelper.Clamp(distance / 27f, 0.55f, 2.2f);
        target.Y += MathF.Max(0f, distance - 45f) * 0.12f;
        kicker.Act(PlayerAction.Kick, 0.7f);
        kicker.Facing = MathF.Atan2(target.Z - Ball.Position.Z, target.X - Ball.Position.X);
        Launch(kicker, Velocity(Ball.Position, target, time), BallFlight.PlaceKick);
        Emit(new BallStruck(1f));
        SetPhase(Phase.FootballLive);
    }

    private void EndDown(float spot, float z, string reason)
    {
        if (spot <= -FieldLayout.GoalLineX && Ball.Holder?.Side == Side.American)
        {
            AddScore(Side.Soccer, "SAFETY", GameRules.SafetyPoints);
            Stop(2.5f, "SAFETY", $"Soccer +{GameRules.SafetyPoints}",
                () => SetupRestart(RestartKind.Kickoff, Side.Soccer, Vector2.Zero), 2);
            return;
        }

        spot = MathHelper.Clamp(spot, -49f, 49f);
        if (spot >= FirstDownX)
        {
            Stop(1.8f, "FIRST DOWN", reason, () => StartSeries(spot, z));
        }
        else if (Down >= GameRules.DownsPerSeries)
        {
            Stop(2.2f, "TURNOVER ON DOWNS", "Soccer ball",
                () => SetupRestart(RestartKind.FreeKick, Side.Soccer, new Vector2(spot, z)), 2);
        }
        else
        {
            Down++;
            float gained = spot - LineOfScrimmage;
            Stop(1.6f, reason, $"{(gained >= 0 ? "Gain" : "Loss")} of {MathF.Abs(MathF.Round(gained))}", () =>
            {
                LineOfScrimmage = spot;
                ScrimmageZ = MathHelper.Clamp(z, -FieldLayout.HashZ, FieldLayout.HashZ);
                PrepareSnap();
            });
        }
    }

    private void Incomplete()
    {
        Ball.Flight = BallFlight.Loose;
        if (Down >= GameRules.DownsPerSeries)
        {
            float spot = LineOfScrimmage, z = ScrimmageZ;
            Stop(2.2f, "TURNOVER ON DOWNS", "Soccer ball",
                () => SetupRestart(RestartKind.FreeKick, Side.Soccer, new Vector2(spot, z)), 2);
            return;
        }

        Down++;
        Stop(1.6f, "INCOMPLETE", "Back to the line", PrepareSnap);
    }

    private void Touchdown()
    {
        AddScore(Side.American, "TOUCHDOWN", GameRules.TouchdownPoints);
        if (Ball.Holder is { } scorer)
        {
            scorer.Act(PlayerAction.Celebrate, 3f);
        }

        Stop(3f, "TOUCHDOWN!", $"American +{GameRules.TouchdownPoints}", () =>
        {
            _converting = true;
            LineOfScrimmage = 42f;
            FirstDownX = FieldLayout.GoalLineX;
            ScrimmageZ = 0f;
            Down = 1;
            PrepareSnap();
            Call = PlayCall.FieldGoal;
            BeginKick();
        }, 2);
    }

    /// <summary>A field goal or conversion kick has finished, one way or the other.</summary>
    private void ResolveKick(bool good, string missReason)
    {
        bool conversion = _converting;
        _converting = false;
        Ball.Flight = BallFlight.Loose;
        if (good)
        {
            int points = conversion ? GameRules.ConversionPoints : GameRules.FieldGoalPoints;
            string label = conversion ? "EXTRA POINT" : "FIELD GOAL";
            AddScore(Side.American, label, points);
            Stop(2.8f, label + "!", $"American +{points}",
                () => SetupRestart(RestartKind.Kickoff, Side.Soccer, Vector2.Zero), 2);
        }
        else if (conversion)
        {
            Stop(2.2f, "NO GOOD", missReason, () => SetupRestart(RestartKind.Kickoff, Side.Soccer, Vector2.Zero));
        }
        else
        {
            Stop(2.2f, "NO GOOD", missReason,
                () => SetupRestart(RestartKind.GoalKick, Side.Soccer, new Vector2(FieldLayout.NetX - 6f, 0f)));
        }
    }

    private void AddScore(Side side, string label, int points)
    {
        if (side == Side.American)
        {
            AmericanScore += points;
        }
        else
        {
            SoccerScore += points;
        }

        Emit(new Scored(side, label, points));
    }
}
