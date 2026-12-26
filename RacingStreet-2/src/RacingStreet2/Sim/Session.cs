using Microsoft.Xna.Framework;
using RacingStreet2.Cars;
using RacingStreet2.World;

namespace RacingStreet2.Sim;

/// <summary>One run through one stage. Pure simulation: no graphics, audio or input devices.</summary>
public sealed class Session
{
    public const float TopSpeed = 74f;
    public const float BoostSpeed = 94f;
    public const float CheckpointSpacing = 700f;
    public const int PaintCount = 9;

    private static readonly CarKind[] TrafficKinds = [CarKind.Sedan, CarKind.Sedan, CarKind.Hatch, CarKind.Suv, CarKind.Suv, CarKind.Van, CarKind.Taxi];

    private readonly Random _rng;
    private float _fireCooldown, _enemyTimer = 7f, _pickupTimer = 4f, _crashCooldown, _scrapeCooldown;
    private int _nextCheckpoint;
    private bool _bossSpawned;

    public Route Route { get; }
    public bool Demo { get; }
    public float[] Checkpoints { get; }
    public float Finish { get; }

    public float Distance = 12f;
    public float Lateral;
    public float Speed;
    public float Steer;
    public float Drift;
    public float Boost = 0.5f;
    public bool Boosting, Braking, Drifting;
    public float Armor = 100f;
    public int Score;
    public int Combo;
    public float ComboTimer;
    public float TimeLeft;
    public float Countdown = 3.2f;
    public float Elapsed;
    public float WheelSpin;
    public float Flash;
    public float Shake;
    public string Banner = "";
    public float BannerTimer;
    public bool Complete, Failed;
    public string FailReason = "";
    public float EndTimer;
    public int Kills;

    public readonly List<Actor> Actors = [];
    public readonly List<Drone> Drones = [];
    public readonly List<Pickup> Pickups = [];
    public readonly List<Mine> Mines = [];
    public readonly List<Shot> Shots = [];
    public readonly List<GameEvent> Events = [];

    public bool Ended => Complete || Failed;
    public float Progress => Math.Clamp(Distance / Finish, 0, 1);
    public Actor? Boss => Actors.FirstOrDefault(a => a.Kind == ActorKind.Boss);

    public Session(Route route, bool demo = false, int seed = 1, int score = 0)
    {
        Route = route;
        Demo = demo;
        Score = score;
        _rng = new Random(seed);
        Finish = route.Length - 60f;
        var marks = new List<float>();
        for (float d = CheckpointSpacing; d < Finish - CheckpointSpacing * 0.5f; d += CheckpointSpacing) marks.Add(d);
        marks.Add(Finish);
        Checkpoints = [.. marks];
        TimeLeft = marks[0] / 34f + 14f;
        if (demo) Countdown = 0;
        for (int i = 0; i < 12; i++) SpawnTraffic(60 + i * 34 + _rng.Next(20));
    }

    private float Range(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    private float[] Lanes(float distance)
    {
        float half = Route.At(distance).HalfWidth;
        return half > 8 ? [-5.5f, -1.85f, 1.85f, 5.5f] : [-3.7f, 0f, 3.7f];
    }

    private void SpawnTraffic(float distance)
    {
        if (distance > Route.Length - 20) return;
        var lanes = Lanes(distance);
        float lane = lanes[_rng.Next(lanes.Length)];
        if (Actors.Any(a => MathF.Abs(a.Distance - distance) < 16 && MathF.Abs(a.Lateral - lane) < 2)) return;
        Actors.Add(new Actor
        {
            Kind = ActorKind.Traffic, Car = TrafficKinds[_rng.Next(TrafficKinds.Length)], Paint = _rng.Next(PaintCount),
            Distance = distance, Lateral = lane, TargetLateral = lane, Speed = Route.At(distance).Highway ? Range(28, 36) : Range(14, 24),
            Hp = 3, MaxHp = 3, LaneTimer = Range(3, 12),
        });
    }

    private void Emit(EventKind kind, float distance, float lateral, float height = 0.8f, float strength = 1f) =>
        Events.Add(new GameEvent(kind, distance, lateral, height, strength));

    private void Show(string text, float seconds = 2.2f)
    {
        Banner = text;
        BannerTimer = seconds;
    }

    /// <summary>Steering and pedals for the title-screen demo and for automated captures.</summary>
    public DriveInput AutoDrive()
    {
        float best = 0, bestCost = float.MaxValue;
        foreach (float lane in Lanes(Distance))
        {
            float cost = MathF.Abs(lane - Lateral) * 0.3f + MathF.Abs(lane) * 0.05f;
            foreach (var a in Actors)
                if (a.Distance > Distance - 3 && a.Distance < Distance + 45 && MathF.Abs(a.Lateral - lane) < 2.4f)
                    cost += 40 / MathF.Max(6, a.Distance - Distance);
            foreach (var m in Mines)
                if (m.Distance > Distance && m.Distance < Distance + 40 && MathF.Abs(m.Lateral - lane) < 2) cost += 3;
            if (cost < bestCost) { bestCost = cost; best = lane; }
        }
        float bend = MathF.Abs(Route.At(Distance + 30).Curvature);
        float target = bend > 0.02f ? 30f : 52f;
        float push = Route.At(Distance).Curvature * Speed * MathF.Min(Speed, 40) * 0.09f;
        return new DriveInput
        {
            Steer = Math.Clamp((best - Lateral) * 0.45f + push / 13f, -1, 1),
            Throttle = Speed < target ? 1 : 0,
            Brake = Speed > target + 8 ? 0.6f : 0,
            Fire = !Demo,
        };
    }

    public void Update(float dt, DriveInput input)
    {
        Events.Clear();
        BannerTimer -= dt;
        Flash = MathF.Max(0, Flash - dt * 1.6f);
        Shake = MathF.Max(0, Shake - dt * 1.8f);
        _crashCooldown -= dt;
        _scrapeCooldown -= dt;

        if (Countdown > 0)
        {
            int before = (int)MathF.Ceiling(Countdown);
            Countdown -= dt;
            int after = (int)MathF.Ceiling(Countdown);
            if (after != before) Emit(after <= 0 ? EventKind.Go : EventKind.Count, Distance, Lateral);
            UpdateActors(dt);
            return;
        }

        if (Ended)
        {
            EndTimer += dt;
            input = new DriveInput { Brake = 0.35f };
        }
        else
        {
            Elapsed += dt;
            if (!Demo) TimeLeft -= dt;
        }

        Drive(dt, input);
        UpdateActors(dt);
        UpdateShots(dt);
        if (!Demo && !Ended)
        {
            Spawning(dt);
            UpdateHazards(dt);
            Progression();
        }
        else if (Demo && Distance > Finish - 80)
        {
            Distance = 12;
            Actors.Clear();
            for (int i = 0; i < 12; i++) SpawnTraffic(60 + i * 34);
        }
    }

    private void Drive(float dt, DriveInput input)
    {
        var here = Route.At(Distance);
        float limit = TopSpeed;
        bool wasBoosting = Boosting;
        Boosting = input.Boost && Boost > 0.02f && !Ended && Speed > 10;
        if (Boosting)
        {
            limit = BoostSpeed;
            Boost = MathF.Max(0, Boost - dt * 0.3f);
            if (!wasBoosting) Emit(EventKind.Boost, Distance, Lateral);
        }

        Braking = input.Brake > 0.1f;
        float drive = Boosting ? 34f : input.Throttle * 22f * (1 - 0.65f * MathF.Pow(Speed / BoostSpeed, 2));
        float resist = 2.2f + Speed * 0.045f + input.Brake * 42f;
        Speed += (drive - (drive > 0 && input.Brake < 0.1f ? 0.6f : resist)) * dt;
        if (Speed > limit) Speed = MathF.Max(limit, Speed - 18 * dt);
        Speed = MathF.Max(0, Speed);

        // Tapping the brake while turning hard breaks the tail loose; holding the slide earns boost.
        if (!Drifting && input.Brake > 0.1f && MathF.Abs(input.Steer) > 0.5f && Speed > 24) Drifting = true;
        if (Drifting && (Speed < 16 || MathF.Abs(input.Steer) < 0.2f)) Drifting = false;
        Drift = MathHelper.Lerp(Drift, Drifting ? input.Steer : 0, MathF.Min(1, dt * 6));
        if (Drifting && !Ended)
        {
            Boost = MathF.Min(1, Boost + dt * 0.22f);
            Score += (int)(Speed * dt * 4);
        }

        Steer = MathHelper.Lerp(Steer, input.Steer, MathF.Min(1, dt * 11));
        float grip = MathF.Min(1, Speed / 24f);
        Lateral += Steer * grip * (Drifting ? 15.5f : 12.5f) * dt;
        Lateral -= here.Curvature * Speed * MathF.Min(Speed, 40) * 0.09f * dt;

        float edge = here.HalfWidth - 1.05f;
        if (MathF.Abs(Lateral) > edge)
        {
            // Kerbs can be mounted on city streets; barriers and bridge rails cannot.
            float wall = here.Highway || here.Bridge ? edge + 0.45f : edge + 1.9f;
            if (MathF.Abs(Lateral) > wall)
            {
                float side = MathF.Sign(Lateral);
                Lateral = side * wall;
                Speed *= 1 - MathF.Min(0.6f, dt * 1.4f);
                if (_scrapeCooldown <= 0 && Speed > 8)
                {
                    _scrapeCooldown = 0.07f;
                    Emit(EventKind.Scrape, Distance, side * (wall + 1f), 0.5f, Speed / TopSpeed);
                    Damage(Speed > 30 ? 0.7f : 0.2f, false);
                }
            }
            else if (Speed > 34) Speed -= 20 * dt;
        }

        Distance = MathF.Min(Distance + Speed * dt, Route.Length - 4);
        WheelSpin += Speed * dt / 0.355f;
        if (ComboTimer > 0 && (ComboTimer -= dt) <= 0) Combo = 0;
        if (!Demo && !Ended) Score += (int)(Speed * dt * 2);

        _fireCooldown -= dt;
        if (input.Fire && _fireCooldown <= 0 && !Demo && !Ended)
        {
            _fireCooldown = 0.11f;
            float side = Shots.Count % 2 == 0 ? -0.6f : 0.6f;
            // A little aim assist towards whatever is ahead.
            float drift = 0;
            var target = Actors.Where(a => a.Kind != ActorKind.Traffic && a.Distance > Distance + 6 && a.Distance < Distance + 120 && MathF.Abs(a.Lateral - Lateral) < 4)
                .MinBy(a => a.Distance);
            if (target != null) drift = (target.Lateral - Lateral - side) / ((target.Distance - Distance) / 190f);
            Shots.Add(new Shot { Distance = Distance + 2.5f, Lateral = Lateral + side, Height = 0.75f, Speed = Speed + 190, Drift = drift, Friendly = true });
            Emit(EventKind.Shot, Distance + 2.5f, Lateral + side, 0.75f);
        }
    }

    private void UpdateActors(float dt)
    {
        for (int i = Actors.Count - 1; i >= 0; i--)
        {
            var a = Actors[i];
            float gap = a.Distance - Distance;
            a.Braking = false;
            if (a.Kind == ActorKind.Traffic)
            {
                a.LaneTimer -= dt;
                if (a.LaneTimer <= 0)
                {
                    a.LaneTimer = Range(5, 14);
                    var lanes = Lanes(a.Distance);
                    float want = lanes[_rng.Next(lanes.Length)];
                    if (MathF.Abs(gap) > 30 && !Actors.Any(o => o != a && MathF.Abs(o.Distance - a.Distance) < 14 && MathF.Abs(o.Lateral - want) < 2))
                        a.TargetLateral = want;
                }
                var leader = Actors.FirstOrDefault(o => o != a && o.Distance > a.Distance && o.Distance < a.Distance + 11 && MathF.Abs(o.Lateral - a.Lateral) < 2);
                if (leader != null && leader.Speed < a.Speed) { a.Speed = MathF.Max(leader.Speed - 1, a.Speed - 20 * dt); a.Braking = true; }
            }
            else
            {
                a.Cooldown -= dt;
                if (a.Kind == ActorKind.Interceptor)
                {
                    // Hunt the player: hang just ahead, weave, and shoot back over the tail.
                    float wanted = Speed + Math.Clamp((26 - gap) * 0.55f, -16, 16);
                    a.Speed = MathHelper.Lerp(a.Speed, Math.Clamp(wanted, 12, BoostSpeed - 8), MathF.Min(1, dt * 1.6f));
                    a.TargetLateral = Lateral + MathF.Sin(Elapsed * 1.3f + a.Paint) * 2.2f;
                }
                else
                {
                    float wanted = Speed + Math.Clamp((38 - gap) * 0.6f, -20, 20);
                    a.Speed = MathHelper.Lerp(a.Speed, Math.Clamp(wanted, 22, 66), MathF.Min(1, dt * 1.4f));
                    a.TargetLateral = MathF.Sin(Elapsed * 0.7f) * 3.4f;
                }
                if (a.Cooldown <= 0 && gap > 10 && gap < 90 && !Ended && Countdown <= 0)
                {
                    a.Cooldown = a.Kind == ActorKind.Boss ? 1.1f : Range(1.5f, 2.6f);
                    Shots.Add(new Shot { Distance = a.Distance - 3, Lateral = a.Lateral, Height = 1f, Speed = a.Speed - 45, Drift = (Lateral - a.Lateral) / (gap / 45f) });
                    Emit(EventKind.EnemyShot, a.Distance, a.Lateral, 1f);
                    if (a.Kind == ActorKind.Boss && _rng.NextDouble() < 0.45) Mines.Add(new Mine { Distance = a.Distance - 8, Lateral = a.Lateral + Range(-2, 2) });
                }
            }

            var frame = Route.At(a.Distance);
            float edge = frame.HalfWidth - 1.2f;
            a.TargetLateral = Math.Clamp(a.TargetLateral, -edge, edge);
            a.Lateral += Math.Clamp(a.TargetLateral - a.Lateral, -4.5f * dt, 4.5f * dt);
            a.Distance += a.Speed * dt;
            a.Spin += a.Speed * dt / 0.35f;
            gap = a.Distance - Distance;

            if (gap < -45 || a.Distance > Route.Length - 8)
            {
                if (a.Kind == ActorKind.Boss && gap < -45) { a.Distance = Distance + 60; continue; }
                Actors.RemoveAt(i);
                if (a.Kind == ActorKind.Traffic) SpawnTraffic(Distance + Range(190, 420));
                continue;
            }

            float length = a.Kind == ActorKind.Boss ? 9f : 4.4f;
            float width = a.Kind == ActorKind.Boss ? 2.7f : 2.0f;
            if (MathF.Abs(gap) < length && MathF.Abs(a.Lateral - Lateral) < width && !Ended)
            {
                if (_crashCooldown <= 0)
                {
                    _crashCooldown = 0.8f;
                    float closing = MathF.Abs(Speed - a.Speed);
                    Emit(EventKind.Crash, (Distance + a.Distance) / 2, (Lateral + a.Lateral) / 2, 0.8f, Math.Clamp(closing / 40, 0.2f, 1));
                    if (!Demo) Damage(5 + closing * 0.22f, true);
                    Combo = 0;
                    if (gap > 0) Speed = MathF.Min(Speed, a.Speed * 0.7f);
                    else a.Speed = Speed * 0.7f;
                }
                // Shove the two cars apart.
                float push = Lateral >= a.Lateral ? 1 : -1;
                Lateral += push * 6 * dt;
                a.Lateral -= push * 3 * dt;
                if (gap > 0) Distance = MathF.Min(Distance, a.Distance - length);
            }
            else if (!a.Passed && gap < 0 && !Demo && !Ended)
            {
                a.Passed = true;
                if (MathF.Abs(a.Lateral - Lateral) < width + 1.4f && Speed - a.Speed > 16)
                {
                    Combo++;
                    ComboTimer = 4;
                    Score += 250 * Combo;
                    Boost = MathF.Min(1, Boost + 0.09f);
                    Emit(EventKind.NearMiss, a.Distance, a.Lateral, 1f, Combo);
                }
            }
        }
    }

    private void UpdateShots(float dt)
    {
        for (int i = Shots.Count - 1; i >= 0; i--)
        {
            var s = Shots[i];
            s.Life -= dt;
            s.Distance += s.Speed * dt;
            s.Lateral += s.Drift * dt;
            bool gone = s.Life <= 0;
            if (s.Friendly && !gone)
            {
                var hit = Actors.FirstOrDefault(a => MathF.Abs(a.Distance - s.Distance) < (a.Kind == ActorKind.Boss ? 7 : 3.2f)
                                                     && MathF.Abs(a.Lateral - s.Lateral) < (a.Kind == ActorKind.Boss ? 1.8f : 1.2f));
                if (hit != null)
                {
                    gone = true;
                    Emit(EventKind.Hit, s.Distance, s.Lateral, s.Height);
                    if (--hit.Hp <= 0) Destroy(hit);
                }
                var drone = Drones.FirstOrDefault(d => MathF.Abs(d.Distance - s.Distance) < 4 && MathF.Abs(d.Lateral - s.Lateral) < 1.8f);
                if (!gone && drone != null)
                {
                    gone = true;
                    Emit(EventKind.Hit, s.Distance, s.Lateral, drone.Height);
                    if (--drone.Hp <= 0)
                    {
                        Drones.Remove(drone);
                        Kills++;
                        Score += 1200;
                        Emit(EventKind.Explosion, drone.Distance, drone.Lateral, drone.Height, 0.7f);
                    }
                }
                var mine = Mines.FirstOrDefault(m => MathF.Abs(m.Distance - s.Distance) < 3 && MathF.Abs(m.Lateral - s.Lateral) < 1.2f);
                if (!gone && mine != null)
                {
                    gone = true;
                    Mines.Remove(mine);
                    Score += 300;
                    Emit(EventKind.Explosion, mine.Distance, mine.Lateral, 0.4f, 0.6f);
                }
            }
            else if (!gone && MathF.Abs(s.Distance - Distance) < 2.2f && MathF.Abs(s.Lateral - Lateral) < 1.15f)
            {
                gone = true;
                Emit(EventKind.Hit, s.Distance, s.Lateral, s.Height);
                if (!Demo && !Ended) Damage(5, true);
            }
            if (gone) Shots.RemoveAt(i);
        }
    }

    private void Destroy(Actor a)
    {
        Actors.Remove(a);
        Emit(EventKind.Explosion, a.Distance, a.Lateral, 1f, a.Kind == ActorKind.Boss ? 2.5f : 1f);
        Kills++;
        if (a.Kind == ActorKind.Traffic)
        {
            // Civilians are not targets.
            Score = Math.Max(0, Score - 500);
            Combo = 0;
            SpawnTraffic(Distance + Range(190, 420));
        }
        else
        {
            Score += a.Kind == ActorKind.Boss ? 25000 : 2000;
            Boost = MathF.Min(1, Boost + 0.2f);
            if (a.Kind == ActorKind.Boss) Show("THE BREAKER IS DOWN!", 3);
        }
    }

    private void Spawning(float dt)
    {
        if (Actors.Count(a => a.Kind == ActorKind.Traffic) < 12) SpawnTraffic(Distance + Range(150, 450));

        // The finale ends with a fight against an armoured rig.
        if (Route.Theme == 4 && !_bossSpawned && Distance > Finish * 0.5f)
        {
            _bossSpawned = true;
            Actors.Add(new Actor { Kind = ActorKind.Boss, Car = CarKind.Rig, Paint = 6, Distance = Distance + 90, Speed = Speed, Hp = 60, MaxHp = 60 });
            Show("THE BREAKER", 3);
        }

        _enemyTimer -= dt;
        if (_enemyTimer <= 0)
        {
            _enemyTimer = Range(7, 12) - Route.Theme;
            int hunters = Actors.Count(a => a.Kind == ActorKind.Interceptor);
            if (Route.Theme >= 1 && _rng.NextDouble() < 0.35 && Drones.Count < 2)
                Drones.Add(new Drone { Distance = Distance + 110, Height = 4.5f, Phase = Range(0, 6), Cooldown = 2 });
            else if (hunters < 2)
                Actors.Add(new Actor
                {
                    Kind = ActorKind.Interceptor, Car = CarKind.Interceptor, Paint = 6, Distance = Distance - 30, Lateral = Lateral > 0 ? -3.5f : 3.5f,
                    Speed = Speed + 14, Hp = 6, MaxHp = 6, Cooldown = 2,
                });
        }

        _pickupTimer -= dt;
        if (_pickupTimer <= 0)
        {
            _pickupTimer = Range(5, 9);
            var lanes = Lanes(Distance + 160);
            var kind = Armor < 65 && _rng.NextDouble() < 0.5 ? PickupKind.Repair : PickupKind.Boost;
            Pickups.Add(new Pickup { Kind = kind, Distance = Distance + 160, Lateral = lanes[_rng.Next(lanes.Length)] });
        }
    }

    private void UpdateHazards(float dt)
    {
        for (int i = Drones.Count - 1; i >= 0; i--)
        {
            var d = Drones[i];
            d.Phase += dt;
            d.Distance += (Speed + Math.Clamp((32 - (d.Distance - Distance)) * 0.8f, -30, 30)) * dt;
            d.Lateral = MathHelper.Lerp(d.Lateral, Lateral + MathF.Sin(d.Phase * 1.8f) * 4, MathF.Min(1, dt * 1.2f));
            d.Height = 3.6f + MathF.Sin(d.Phase * 3) * 0.5f;
            if ((d.Cooldown -= dt) <= 0 && d.Distance - Distance is > 8 and < 80)
            {
                d.Cooldown = 2.4f;
                var shot = new Shot { Distance = d.Distance, Lateral = d.Lateral, Height = 1f, Speed = Speed - 40, Drift = (Lateral - d.Lateral) / ((d.Distance - Distance) / 40f) };
                Shots.Add(shot);
                Emit(EventKind.EnemyShot, d.Distance, d.Lateral, d.Height);
            }
            if (d.Phase > 30 || d.Distance > Route.Length - 10) Drones.RemoveAt(i);
        }
        for (int i = Mines.Count - 1; i >= 0; i--)
        {
            var m = Mines[i];
            if (MathF.Abs(m.Distance - Distance) < 2.2f && MathF.Abs(m.Lateral - Lateral) < 1.4f)
            {
                Emit(EventKind.Explosion, m.Distance, m.Lateral, 0.4f, 0.8f);
                Damage(14, true);
                Speed *= 0.65f;
                Mines.RemoveAt(i);
            }
            else if (m.Distance < Distance - 30) Mines.RemoveAt(i);
        }
        for (int i = Pickups.Count - 1; i >= 0; i--)
        {
            var p = Pickups[i];
            if (MathF.Abs(p.Distance - Distance) < 3 && MathF.Abs(p.Lateral - Lateral) < 1.9f)
            {
                if (p.Kind == PickupKind.Boost) Boost = MathF.Min(1, Boost + 0.35f);
                else Armor = MathF.Min(100, Armor + 25);
                Score += 500;
                Emit(EventKind.Pickup, p.Distance, p.Lateral);
                Pickups.RemoveAt(i);
            }
            else if (p.Distance < Distance - 30) Pickups.RemoveAt(i);
        }
    }

    private void Damage(float amount, bool jolt)
    {
        if (Demo || Ended) return;
        Armor = MathF.Max(0, Armor - amount);
        if (jolt)
        {
            Flash = MathF.Min(1, Flash + amount / 18f);
            Shake = MathF.Min(1, Shake + amount / 14f);
        }
        if (Armor <= 0) Fail("WRECKED");
    }

    private void Fail(string reason)
    {
        if (Ended) return;
        Failed = true;
        FailReason = reason;
        Show(reason, 99);
        Emit(EventKind.Fail, Distance, Lateral);
        if (reason == "WRECKED") Emit(EventKind.Explosion, Distance, Lateral, 1f, 1.8f);
    }

    private void Progression()
    {
        if (_nextCheckpoint < Checkpoints.Length && Distance >= Checkpoints[_nextCheckpoint])
        {
            if (_nextCheckpoint == Checkpoints.Length - 1)
            {
                Complete = true;
                Score += 10000 + (int)(TimeLeft * 250) + (int)(Armor * 50);
                Show("STAGE COMPLETE", 99);
                Emit(EventKind.Finish, Distance, Lateral);
            }
            else
            {
                float bonus = MathF.Round((Checkpoints[_nextCheckpoint + 1] - Checkpoints[_nextCheckpoint]) / 34f + 3);
                TimeLeft += bonus;
                Score += 2000;
                Show($"CHECKPOINT  +{bonus:0}");
                Emit(EventKind.Checkpoint, Distance, Lateral);
            }
            _nextCheckpoint++;
        }
        if (!Ended && TimeLeft <= 0)
        {
            TimeLeft = 0;
            Fail("TIME UP");
        }
    }
}
