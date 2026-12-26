using Microsoft.Xna.Framework;
using RacingStreet.World;

namespace RacingStreet.Sim;

/// <summary>One run through one stage: player, traffic, enemies, bullets and scoring.</summary>
public sealed class Session
{
    private static readonly float[] LaneOffsets = { -0.62f, 0f, 0.62f };
    private static readonly float[] LaneSpeeds = { 0.33f, 0.42f, 0.52f };
    private static readonly Color[] CarColors =
    {
        new(210, 190, 40), new(40, 120, 200), new(220, 220, 225), new(60, 160, 90),
        new(150, 60, 170), new(230, 130, 40), new(40, 40, 46), new(190, 40, 60),
    };

    private readonly Random _rng;
    private float _fireCd, _spawnCd = 5f, _crashCd;

    public Track Track { get; }
    public bool Demo { get; }

    public float Position;
    public float PlayerX;
    public float Speed;
    public float Steer;
    public bool Braking;
    public float TimeLeft;
    public float Armor = 100f;
    public int Score;
    public float Countdown = 2.6f;
    public bool StageComplete, Failed;
    public string FailReason = "";
    public int NextCheckpoint;
    public string? Banner;
    public float BannerTimer;
    public float ShakeTimer;
    public float EndTimer;
    public int Kills;

    public readonly List<TrafficCar> Traffic = new();
    public readonly List<Enemy> Enemies = new();
    public readonly List<Bullet> Bullets = new();
    public readonly List<Particle> Particles = new();

    public Action<SfxId>? OnSfx;

    public float PlayerWorldZ => Position + Cfg.PlayerZ;
    public float SpeedPercent => Speed / Cfg.MaxSpeed;
    public bool Ended => StageComplete || Failed;
    public float Progress => Math.Clamp(PlayerWorldZ / (Track.FinishIndex * Cfg.SegLen), 0f, 1f);

    public Session(Track track, int score, float startTime, bool demo, int seed)
    {
        Track = track;
        Demo = demo;
        Score = score;
        TimeLeft = startTime;
        _rng = new Random(seed);
        if (demo) Countdown = 0f;
        for (int i = 0; i < 14; i++) SpawnTraffic(initial: true);
    }

    // ------------------------------------------------------------------ input for attract mode
    public InputState AutoDrive()
    {
        var seg = Track.SegmentAt(PlayerWorldZ);
        var ahead = Track.SegmentAt(PlayerWorldZ + 2500f);
        float steer = -PlayerX * 1.6f + SpeedPercent * (seg.Curve + ahead.Curve) * 0.5f * Cfg.Centrifugal;
        return new InputState
        {
            Steer = Math.Clamp(steer, -1f, 1f),
            Throttle = Speed < Cfg.MaxSpeed * (Math.Abs(ahead.Curve) > 3.5f ? 0.55f : 0.78f),
        };
    }

    // ------------------------------------------------------------------ update
    public void Update(float dt, InputState inp)
    {
        if (BannerTimer > 0) BannerTimer -= dt;
        if (ShakeTimer > 0) ShakeTimer -= dt;
        if (_crashCd > 0) _crashCd -= dt;

        if (Ended)
        {
            EndTimer += dt;
            Speed = Math.Max(0f, Speed + Cfg.Braking * 0.35f * dt);
            Position += Speed * dt;
            UpdateTraffic(dt);
            UpdateParticles(dt);
            return;
        }

        if (Countdown > 0f)
        {
            float before = Countdown;
            Countdown -= dt;
            if (before > 0.8f && Countdown <= 0.8f) OnSfx?.Invoke(SfxId.Go);
            inp = default;
        }
        else if (!Demo)
        {
            TimeLeft -= dt;
        }
        else
        {
            TimeLeft = 99f;
        }

        var seg = Track.SegmentAt(PlayerWorldZ);
        float pct = SpeedPercent;
        float dx = dt * 2f * pct;

        Position += Speed * dt;
        PlayerX += inp.Steer * dx;
        PlayerX -= dx * pct * seg.Curve * Cfg.Centrifugal;
        Steer = inp.Steer;
        Braking = inp.Brake;

        if (inp.Throttle) Speed += Cfg.Accel * dt;
        else if (inp.Brake) Speed += Cfg.Braking * dt;
        else Speed += Cfg.Decel * dt;

        if ((PlayerX < -1f || PlayerX > 1f) && Speed > Cfg.OffRoadLimit)
            Speed += Cfg.OffRoadDecel * dt;

        if (seg.Bridge && Math.Abs(PlayerX) > 0.97f)
        {
            PlayerX = Math.Sign(PlayerX) * 0.97f;
            Speed *= 1f - 1.5f * dt;
        }

        CheckRoadsideCollision(seg);

        PlayerX = Math.Clamp(PlayerX, -2.2f, 2.2f);
        Speed = Math.Clamp(Speed, 0f, Cfg.MaxSpeed);

        if (!Demo) Score += (int)(Speed * dt / Cfg.SegLen * 10f);

        // Shooting.
        _fireCd -= dt;
        if (inp.Fire && _fireCd <= 0f && !Demo)
        {
            _fireCd = 0.16f;
            Bullets.Add(new Bullet { Z = PlayerWorldZ + 250f, X = PlayerX, VZ = Speed + 22000f, Friendly = true });
            OnSfx?.Invoke(SfxId.Shoot);
        }

        UpdateTraffic(dt);
        if (!Demo) UpdateEnemies(dt);
        UpdateBullets(dt);
        UpdateParticles(dt);
        if (Demo) return;

        // Checkpoints and finish.
        int idx = (int)(PlayerWorldZ / Cfg.SegLen);
        if (NextCheckpoint < Track.Checkpoints.Length && idx >= Track.Checkpoints[NextCheckpoint])
        {
            if (Track.Checkpoints[NextCheckpoint] >= Track.FinishIndex)
            {
                StageComplete = true;
                int bonus = (int)(TimeLeft * 100f);
                Score += 5000 + bonus;
                Banner = "STAGE COMPLETE";
                BannerTimer = 99f;
                OnSfx?.Invoke(SfxId.Finish);
            }
            else
            {
                TimeLeft += Track.CheckpointBonus;
                Banner = $"CHECKPOINT  +{(int)Track.CheckpointBonus} SEC";
                BannerTimer = 2.2f;
                Score += 1000;
                OnSfx?.Invoke(SfxId.Checkpoint);
            }
            NextCheckpoint++;
        }

        if (!Ended && TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            Fail("TIME UP");
        }
    }

    private void CheckRoadsideCollision(Segment seg)
    {
        if (Math.Abs(PlayerX) <= 1f || seg.Props == null || _crashCd > 0f) return;
        foreach (var p in seg.Props)
        {
            if (!p.IsSolid) continue;
            if (Overlap(PlayerX, Cfg.CarW, p.Offset, p.Width / Cfg.RoadWidth, 1f))
            {
                Crash(10f);
                Speed = Cfg.MaxSpeed / 6f;
                Position = seg.Index * Cfg.SegLen - Cfg.PlayerZ;
                PlayerX = Math.Sign(PlayerX) * 0.92f;
                return;
            }
        }
    }

    private void Crash(float damage)
    {
        if (Demo) return;
        _crashCd = 0.8f;
        ShakeTimer = 0.5f;
        Armor -= damage;
        OnSfx?.Invoke(SfxId.Crash);
        if (Armor <= 0f)
        {
            Armor = 0f;
            Fail("ARMOR DESTROYED");
        }
    }

    private void Fail(string reason)
    {
        if (Failed) return;
        Failed = true;
        FailReason = reason;
        Banner = reason;
        BannerTimer = 99f;
        if (reason != "TIME UP")
        {
            Explode(PlayerWorldZ, PlayerX, 200f, 70, new Color(255, 170, 40));
            OnSfx?.Invoke(SfxId.Explosion);
        }
    }

    // ------------------------------------------------------------------ traffic
    private void SpawnTraffic(bool initial)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            int lane = _rng.Next(LaneOffsets.Length);
            float z = initial
                ? PlayerWorldZ + 6000f + (float)_rng.NextDouble() * 40000f
                : PlayerWorldZ + 30000f + (float)_rng.NextDouble() * 16000f;
            bool clear = true;
            foreach (var c in Traffic)
                if (Math.Abs(c.Offset - LaneOffsets[lane]) < 0.1f && Math.Abs(c.Z - z) < 2200f) { clear = false; break; }
            if (!clear) continue;
            Traffic.Add(new TrafficCar
            {
                Z = z,
                Offset = LaneOffsets[lane],
                Speed = Cfg.MaxSpeed * LaneSpeeds[lane],
                Body = CarColors[_rng.Next(CarColors.Length)],
            });
            return;
        }
    }

    private void UpdateTraffic(float dt)
    {
        float pz = PlayerWorldZ;
        for (int i = Traffic.Count - 1; i >= 0; i--)
        {
            var c = Traffic[i];
            c.Z += c.Speed * dt;
            float dz = c.Z - pz;
            if (dz < -4000f || dz > (Cfg.DrawDistance + 20) * Cfg.SegLen)
            {
                Traffic.RemoveAt(i);
                SpawnTraffic(initial: false);
                continue;
            }
            if (Ended || Demo) continue;
            if (Math.Abs(dz) < 380f && Speed > c.Speed && Overlap(PlayerX, Cfg.CarW, c.Offset, Cfg.CarW, 0.85f) && _crashCd <= 0f)
            {
                Crash(8f);
                Speed = c.Speed * 0.5f;
                Position = c.Z - 380f - Cfg.PlayerZ;
            }
        }
        while (Traffic.Count < 14) SpawnTraffic(initial: false);
    }

    // ------------------------------------------------------------------ enemies
    private void UpdateEnemies(float dt)
    {
        float pz = PlayerWorldZ;
        if (Countdown <= 0f)
        {
            _spawnCd -= dt;
            if (_spawnCd <= 0f && Enemies.Count < 7)
            {
                SpawnEnemy();
                _spawnCd = (2.2f + (float)_rng.NextDouble() * 2.8f) * (1.2f - 0.4f * Progress);
            }
        }

        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            var e = Enemies[i];
            e.Z += e.Speed * dt;
            float dz = e.Z - pz;
            if (dz < -2500f) { Enemies.RemoveAt(i); continue; }

            switch (e.Kind)
            {
                case EnemyKind.Interceptor:
                    e.Wobble += dt;
                    if (dz > 2500f && dz < 30000f)
                    {
                        float want = Math.Clamp(PlayerX, -0.8f, 0.8f) + MathF.Sin(e.Wobble * 1.7f) * 0.25f;
                        e.Offset += Math.Clamp(want - e.Offset, -1f, 1f) * 0.45f * dt;
                    }
                    e.FireTimer -= dt;
                    if (e.FireTimer <= 0f && dz > 2500f && dz < 22000f)
                    {
                        FireAtPlayer(e);
                        e.FireTimer = 1.5f + (float)_rng.NextDouble() * 1.2f;
                    }
                    if (Math.Abs(dz) < 380f && Speed > e.Speed && Overlap(PlayerX, Cfg.CarW, e.Offset, Cfg.CarW, 0.85f) && _crashCd <= 0f)
                    {
                        Crash(12f);
                        Speed = e.Speed * 0.5f;
                        Position = e.Z - 380f - Cfg.PlayerZ;
                    }
                    break;

                case EnemyKind.Turret:
                    e.FireTimer -= dt;
                    if (e.FireTimer <= 0f)
                    {
                        if (e.BurstLeft > 0 && dz > 2000f)
                        {
                            FireAtPlayer(e);
                            e.BurstLeft--;
                            e.FireTimer = e.BurstLeft > 0 ? 0.22f : 2.5f;
                        }
                        else if (dz > 3000f && dz < 22000f)
                        {
                            e.BurstLeft = 3;
                        }
                        else
                        {
                            e.BurstLeft = 0;
                            e.FireTimer = 0.3f;
                        }
                    }
                    break;

                case EnemyKind.Mine:
                    if (Math.Abs(dz) < 300f && Overlap(PlayerX, Cfg.CarW, e.Offset, 0.2f, 1f))
                    {
                        Crash(14f);
                        Speed *= 0.6f;
                        Explode(e.Z, e.Offset, 60f, 24, new Color(255, 120, 30));
                        Enemies.RemoveAt(i);
                    }
                    break;
            }
        }
    }

    private void SpawnEnemy()
    {
        double r = _rng.NextDouble();
        float z = PlayerWorldZ + 36000f + (float)_rng.NextDouble() * 8000f;
        if (r < 0.5)
        {
            Enemies.Add(new Enemy
            {
                Kind = EnemyKind.Interceptor,
                Z = z,
                Offset = (float)(_rng.NextDouble() * 1.6 - 0.8),
                Speed = Cfg.MaxSpeed * 0.5f,
                Hp = 2,
                FireTimer = 1.5f,
            });
        }
        else if (r < 0.8)
        {
            int n = 1 + _rng.Next(3);
            for (int i = 0; i < n; i++)
                Enemies.Add(new Enemy
                {
                    Kind = EnemyKind.Mine,
                    Z = z + i * 900f,
                    Offset = (float)(_rng.NextDouble() * 1.7 - 0.85),
                    Hp = 1,
                });
        }
        else
        {
            Enemies.Add(new Enemy
            {
                Kind = EnemyKind.Turret,
                Z = z,
                Offset = (_rng.Next(2) == 0 ? -1f : 1f) * 1.35f,
                Hp = 2,
                FireTimer = 1f,
            });
        }
    }

    private void FireAtPlayer(Enemy e)
    {
        const float vz = -9000f;
        float dz = e.Z - PlayerWorldZ;
        float t = dz / (Math.Abs(vz) + Speed);
        if (t < 0.05f) return;
        Bullets.Add(new Bullet { Z = e.Z, X = e.Offset, VZ = vz, VX = (PlayerX - e.Offset) / t, Friendly = false });
    }

    // ------------------------------------------------------------------ bullets and effects
    private void UpdateBullets(float dt)
    {
        float pz = PlayerWorldZ;
        for (int i = Bullets.Count - 1; i >= 0; i--)
        {
            var b = Bullets[i];
            float oldZ = b.Z;
            b.Z += b.VZ * dt;
            b.X += b.VX * dt;

            if (b.Friendly)
            {
                foreach (var e in Enemies)
                {
                    if (e.Hp <= 0) continue;
                    if (e.Z >= oldZ - 150f && e.Z <= b.Z + 150f && Math.Abs(b.X - e.Offset) < 0.24f)
                    {
                        b.Alive = false;
                        e.Hp--;
                        if (e.Hp <= 0) KillEnemy(e);
                        else Explode(e.Z, e.Offset, 120f, 6, new Color(255, 230, 120));
                        OnSfx?.Invoke(SfxId.Hit);
                        break;
                    }
                }
                if (b.Z - pz > 40000f) b.Alive = false;
            }
            else
            {
                if (!Ended && !Demo && oldZ >= pz - 120f && b.Z <= pz + 120f && Math.Abs(b.X - PlayerX) < 0.2f)
                {
                    b.Alive = false;
                    Crash(9f);
                }
                if (b.Z < pz - 800f) b.Alive = false;
            }

            if (!b.Alive) Bullets.RemoveAt(i);
        }
        Enemies.RemoveAll(e => e.Hp <= 0);
    }

    private void KillEnemy(Enemy e)
    {
        Kills++;
        Score += e.Kind switch { EnemyKind.Interceptor => 300, EnemyKind.Turret => 200, _ => 100 };
        Explode(e.Z, e.Offset, 150f, 36, new Color(255, 150, 40));
        OnSfx?.Invoke(SfxId.Explosion);
    }

    public void Explode(float z, float x, float y, int n, Color color)
    {
        for (int i = 0; i < n; i++)
        {
            float life = 0.5f + (float)_rng.NextDouble() * 0.8f;
            Particles.Add(new Particle
            {
                Z = z, X = x, Y = y,
                VZ = ((float)_rng.NextDouble() - 0.5f) * 7000f,
                VX = ((float)_rng.NextDouble() - 0.5f) * 2.4f,
                VY = 1500f + (float)_rng.NextDouble() * 4500f,
                Life = life, MaxLife = life,
                Size = 60f + (float)_rng.NextDouble() * 140f,
                Color = _rng.Next(3) == 0 ? new Color(255, 240, 160) : color,
            });
        }
    }

    private void UpdateParticles(float dt)
    {
        for (int i = Particles.Count - 1; i >= 0; i--)
        {
            var p = Particles[i];
            p.Life -= dt;
            if (p.Life <= 0f) { Particles.RemoveAt(i); continue; }
            p.Z += p.VZ * dt;
            p.X += p.VX * dt;
            p.VY -= 9000f * dt;
            p.Y = Math.Max(0f, p.Y + p.VY * dt);
        }
    }

    public static bool Overlap(float x1, float w1, float x2, float w2, float percent)
    {
        float half = percent * 0.5f;
        float min1 = x1 - w1 * half, max1 = x1 + w1 * half;
        float min2 = x2 - w2 * half, max2 = x2 + w2 * half;
        return !(max1 < min2 || min1 > max2);
    }
}
