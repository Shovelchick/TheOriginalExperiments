using Microsoft.Xna.Framework;

namespace SurviveThis;

/// <summary>The simulation: player, enemies, pickups, weapons, spawning. Pure logic plus <see cref="World.Draw"/> partial.</summary>
public sealed partial class World
{
    public const float DawnTime = 600f;
    public const int ViewW = 1280, ViewH = 720;

    public readonly Player P = new();
    public readonly List<Enemy> Enemies = [];
    public readonly List<Projectile> Projectiles = [];
    public readonly List<Gem> Gems = [];
    public readonly List<Particle> Particles = [];
    public readonly List<FloatText> Texts = [];

    public float Time;
    public int Kills, PendingLevelUps;
    public bool PlayerDead, Won;
    public Enemy? ActiveBoss;
    public float Shake;
    public Vector2 Cam;
    public string? Banner;
    public float BannerTime;

    // Fancy-mode extras (only simulated while Settings.Fancy is on).
    public readonly List<Shockwave> Shocks = [];
    public readonly List<Particle> Ambient = [];
    public readonly Queue<(string Key, string Text, int Priority)> Announcements = new();
    public float Flash, HitStop;
    public Color FlashColor = Color.White;
    private bool _lowHealthCalled;
    private float _lowHealthCd;

    private float _spawnAcc, _nextBoss = 180f, _nextSwarm = 70f, _regenAcc;

    // Spatial hash used for enemy separation.
    private const int GridBuckets = 4096;
    private const float CellSize = 40f;
    private readonly int[] _heads = new int[GridBuckets];
    private int[] _next = new int[1024];

    public float Minute => Time / 60f;

    public void Update(float dt, Vector2 move)
    {
        if (Settings.Fancy && HitStop > 0f)
        {
            // Brief freeze-frame on big impacts: only effects keep moving, slowly.
            HitStop -= dt;
            UpdateFx(dt * 0.15f);
            UpdateCamera(dt);
            return;
        }

        Time += dt;
        if (_lowHealthCd > 0f) _lowHealthCd -= dt;
        UpdatePlayer(dt, move);
        if (!Won) UpdateSpawner(dt);
        RebuildGrid();
        foreach (var w in P.Weapons) w.Update(this, dt);
        UpdateEnemies(dt);
        UpdateProjectiles(dt);
        UpdateGems(dt);
        UpdateFx(dt);
        Cleanup();

        if (!Won && !PlayerDead && Time >= DawnTime) TriggerDawn();

        UpdateCamera(dt);
    }

    private void UpdateCamera(float dt)
    {
        Shake *= MathF.Exp(-9f * dt);
        Vector2 shakeOff = Shake > 0.3f ? Rand.OnCircle(Shake) : Vector2.Zero;
        Cam = P.Pos - new Vector2(ViewW / 2f, ViewH / 2f) + shakeOff;
        if (BannerTime > 0f) BannerTime -= dt;
        if (Flash > 0f) Flash = MathF.Max(0f, Flash - dt * 2.2f);
    }

    /// <summary>Queues a voice line and (in Fancy mode) an on-screen banner.</summary>
    public void Announce(string key, string text, int priority)
    {
        if (!Settings.Fancy) return;
        Announcements.Enqueue((key, text, priority));
        Banner = text;
        BannerTime = 2.2f;
    }

    /// <summary>Expanding ring effect (Fancy mode only).</summary>
    public void Shock(Vector2 pos, float maxRadius, Color color, float life = 0.5f)
    {
        if (!Settings.Fancy || Shocks.Count > 24) return;
        Shocks.Add(new Shockwave { Pos = pos, MaxRadius = maxRadius, Color = color, Life = life });
    }

    /// <summary>Fast additive sparks and smoke puffs (Fancy mode only).</summary>
    public void Sparks(Vector2 pos, Color color, int count, float speed, Vector2? bias = null)
    {
        if (!Settings.Fancy || Particles.Count > 1100) return;
        for (int i = 0; i < count; i++)
        {
            float life = Rand.Range(0.18f, 0.45f);
            Vector2 v = Rand.OnCircle(Rand.Range(speed * 0.3f, speed)) + (bias ?? Vector2.Zero);
            Particles.Add(new Particle { Pos = pos, Vel = v, Life = life, MaxLife = life, Size = Rand.Range(1.5f, 3f), Color = color, Kind = ParticleKind.Spark, Drag = 2.2f });
        }
    }

    public void Smoke(Vector2 pos, int count, Color tint)
    {
        if (!Settings.Fancy || Particles.Count > 1100) return;
        for (int i = 0; i < count; i++)
        {
            float life = Rand.Range(0.5f, 0.9f);
            Particles.Add(new Particle { Pos = pos + Rand.OnCircle(6f), Vel = Rand.OnCircle(Rand.Range(10f, 45f)) + new Vector2(0, -18f), Life = life, MaxLife = life, Size = Rand.Range(10f, 22f), Color = tint, Kind = ParticleKind.Smoke, Drag = 1.6f });
        }
    }

    // ---------------------------------------------------------------- player

    private void UpdatePlayer(float dt, Vector2 move)
    {
        P.Moving = move.LengthSquared() > 0.01f;
        if (P.Moving)
        {
            P.Face = Vec.Dir(move);
            P.Pos += move * P.Speed * dt;
            P.Anim += dt * 9f;
        }

        if (P.Invuln > 0f) P.Invuln -= dt;
        if (_lowHealthCalled && P.Hp / P.MaxHp > 0.5f) _lowHealthCalled = false;
        if (P.Regen > 0f && P.Hp < P.MaxHp)
        {
            _regenAcc += P.Regen * dt;
            if (_regenAcc >= 1f) { _regenAcc -= 1f; P.Hp = Math.Min(P.MaxHp, P.Hp + 1f); }
        }
    }

    /// <returns>true if damage was actually applied (not blocked by invulnerability).</returns>
    public string LastHitBy = "";
    public bool HurtPlayer(float amount, string source = "")
    {
        if (P.Invuln > 0f || PlayerDead || Won) return false;
        P.Hp -= amount;
        P.Invuln = 0.55f;
        LastHitBy = source;
        Shake = Math.Max(Shake, 9f);
        Burst(P.Pos, new Color(255, 80, 80), 10, 160f);
        Texts.Add(new FloatText { Pos = P.Pos + new Vector2(0, -28), Text = ((int)MathF.Ceiling(amount)).ToString(), Color = new Color(255, 90, 90), Life = 0.9f, MaxLife = 0.9f, Scale = 3 });
        Sfx.Hurt();
        if (Settings.Fancy)
        {
            HitStop = Math.Max(HitStop, 0.05f);
            Sparks(P.Pos, new Color(255, 90, 80), 14, 260f);
            Shock(P.Pos, 70f, new Color(255, 70, 60), 0.3f);
            Flash = Math.Max(Flash, 0.25f); FlashColor = new Color(255, 40, 40);
        }
        if (P.Hp / P.MaxHp < 0.3f && !_lowHealthCalled && _lowHealthCd <= 0f && P.Hp > 0f)
        {
            _lowHealthCalled = true;
            _lowHealthCd = 20f;
            Announce("lowhealth", "LOW HEALTH!", 3);
        }
        if (P.Hp <= 0f) { P.Hp = 0f; PlayerDead = true; Announce("dead", "YOU HAVE FALLEN", 4); }
        return true;
    }

    // --------------------------------------------------------------- queries

    public Enemy? Nearest(Vector2 from, float maxDist, List<Enemy>? exclude)
    {
        Enemy? best = null;
        float bestD = maxDist * maxDist;
        foreach (var e in Enemies)
        {
            if (e.Dead) continue;
            float d = Vector2.DistanceSquared(e.Pos, from);
            if (d >= bestD) continue;
            if (exclude != null && exclude.Contains(e)) continue;
            bestD = d;
            best = e;
        }
        return best;
    }

    public void Damage(Enemy e, float amount, Vector2 dir, float knock)
    {
        if (e.Dead) return;
        e.Hp -= amount;
        e.Flash = 0.09f;
        if (Settings.Fancy) Sparks(e.Pos, new Color(255, 190, 110), amount >= 30f ? 7 : 3, 220f, dir * 80f);
        float resist = e.IsBoss ? 0.05f : e.Radius > 20f ? 0.35f : 1f;
        e.Knock += dir * knock * resist;
        if (Texts.Count < 70)
            Texts.Add(new FloatText { Pos = e.Pos + new Vector2(Rand.Range(-8, 8), -e.Radius - 4), Text = ((int)MathF.Ceiling(amount)).ToString(), Color = amount >= 30 ? new Color(255, 220, 100) : Color.White, Life = 0.6f, MaxLife = 0.6f, Scale = amount >= 30 ? 3 : 2 });
        Sfx.Hit();
        if (e.Hp <= 0f) Kill(e);
    }

    private void Kill(Enemy e)
    {
        e.Dead = true;
        Kills++;
        Burst(e.Pos, e.Def.Body, e.IsBoss ? 50 : 9, e.IsBoss ? 320f : 150f);
        Sfx.Kill();
        if (Settings.Fancy)
        {
            Sparks(e.Pos, Color.Lerp(e.Def.Body, Color.White, 0.5f), e.IsBoss ? 40 : 10, e.IsBoss ? 420f : 260f);
            Smoke(e.Pos, e.IsBoss ? 10 : 2, new Color(20, 14, 26));
            Shock(e.Pos, e.IsBoss ? 260f : e.Radius * 2.4f, Color.Lerp(e.Def.Accent, e.Def.Body, 0.4f), e.IsBoss ? 0.8f : 0.3f);
        }
        if (Array.IndexOf(Voice.KillMilestones, Kills) >= 0) Announce($"kills{Kills}", $"{Kills} KILLS!", 1);
        float xp = e.Def.Xp * (1f + Minute * 0.04f);
        DropGem(e.Pos, GemKind.Xp, xp);
        if (e.IsBoss)
        {
            DropGem(e.Pos + new Vector2(30, 0), GemKind.Cache, 0f);
            DropGem(e.Pos + new Vector2(-30, 0), GemKind.Heart, 0.5f);
            Shake = 20f;
            Banner = "THE HOLLOW KING FALLS";
            HitStop = Settings.Fancy ? 0.14f : 0f;
            Flash = Settings.Fancy ? 0.5f : 0f; FlashColor = new Color(255, 220, 140);
            Announce("bossdown", "BOSS DEFEATED!", 3);
            BannerTime = 3f;
            ActiveBoss = null;
        }
        else if (Rand.Chance(0.012f))
            DropGem(e.Pos, GemKind.Heart, 0.2f);
    }

    private void DropGem(Vector2 pos, GemKind kind, float value)
    {
        if (kind == GemKind.Xp && Gems.Count > 320)
        {
            // Merge into an existing gem so the screen does not drown in pickups.
            var g = Gems[Rand.Int(0, Gems.Count)];
            if (g.Kind == GemKind.Xp && !g.Dead) { g.Value += value; return; }
        }
        Gems.Add(new Gem { Pos = pos + Rand.OnCircle(Rand.Range(0, 10)), Kind = kind, Value = value });
    }

    public void Burst(Vector2 pos, Color color, int count, float speed)
    {
        if (Particles.Count > 900) return;
        for (int i = 0; i < count; i++)
        {
            float life = Rand.Range(0.25f, 0.6f);
            Particles.Add(new Particle { Pos = pos, Vel = Rand.OnCircle(Rand.Range(speed * 0.2f, speed)), Life = life, MaxLife = life, Size = Rand.Range(2f, 5f), Color = color });
        }
    }

    public void AddXp(float amount)
    {
        P.Xp += amount * P.XpGain;
        while (P.Xp >= P.XpNext)
        {
            P.Xp -= P.XpNext;
            P.Level++;
            P.XpNext = Player.XpFor(P.Level);
            Shock(P.Pos, 300f, new Color(255, 215, 110), 0.7f);
            Sparks(P.Pos, new Color(255, 225, 130), 24, 320f);
            if (Settings.Fancy) { Flash = Math.Max(Flash, 0.35f); FlashColor = new Color(255, 225, 150); }
            PendingLevelUps++;
        }
    }

    // --------------------------------------------------------------- enemies

    private void RebuildGrid()
    {
        Array.Fill(_heads, -1);
        if (_next.Length < Enemies.Count) Array.Resize(ref _next, Enemies.Count * 2);
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e.Dead) continue;
            int b = Bucket((int)MathF.Floor(e.Pos.X / CellSize), (int)MathF.Floor(e.Pos.Y / CellSize));
            _next[i] = _heads[b];
            _heads[b] = i;
        }
    }

    private static int Bucket(int cx, int cy) => (int)(((uint)cx * 73856093u) ^ ((uint)cy * 19349663u)) & (GridBuckets - 1);

    private void UpdateEnemies(float dt)
    {
        float pushRate = Math.Min(1f, dt * 18f);
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e.Dead) continue;

            e.Anim += dt;
            e.Flash -= dt;
            e.WispCd -= dt;
            if (e.Slow > 0f) e.Slow -= dt;

            Vector2 to = P.Pos - e.Pos;
            float dist = to.Length();
            Vector2 dir = dist > 0.001f ? to / dist : Vector2.Zero;
            Vector2 vel = Vector2.Zero;
            float speed = e.Def.Speed * (e.Slow > 0f ? e.SlowFactor : 1f);

            switch (e.Def.Behaviour)
            {
                case Behaviour.Chase:
                    vel = dir * speed;
                    break;
                case Behaviour.Ranged:
                    if (dist > 230f) vel = dir * speed;
                    else if (dist < 150f) vel = -dir * speed * 0.8f;
                    else vel = new Vector2(-dir.Y, dir.X) * speed * 0.6f;
                    e.ShotCd -= dt;
                    if (e.ShotCd <= 0f && dist < 560f)
                    {
                        e.ShotCd = Rand.Range(3.0f, 4.2f);
                        FireHostile(e.Pos, dir * 150f, e.Def.Damage * e.DamageMul, 7f, new Color(150, 255, 90));
                    }
                    break;
                case Behaviour.Boss:
                    vel = dir * speed;
                    UpdateBoss(e, dt, dir);
                    break;
            }

            // Soft separation from neighbours.
            int cx = (int)MathF.Floor(e.Pos.X / CellSize), cy = (int)MathF.Floor(e.Pos.Y / CellSize);
            Vector2 push = Vector2.Zero;
            for (int ox = -1; ox <= 1; ox++)
            for (int oy = -1; oy <= 1; oy++)
            {
                for (int j = _heads[Bucket(cx + ox, cy + oy)]; j >= 0; j = _next[j])
                {
                    if (j == i) continue;
                    var o = Enemies[j];
                    if (o.Dead) continue;
                    Vector2 d = e.Pos - o.Pos;
                    float min = (e.Radius + o.Radius) * 0.9f;
                    float l2 = d.LengthSquared();
                    if (l2 >= min * min) continue;
                    float l = MathF.Sqrt(l2);
                    push += l > 0.01f ? d / l * (min - l) : Rand.OnCircle(1f);
                }
            }
            e.Pos += push * pushRate * 0.5f;

            e.Pos += (vel + e.Knock) * dt;
            e.Knock *= MathF.Exp(-8f * dt);

            if (dist < e.Radius + P.Radius) HurtPlayer(e.Def.Damage * e.DamageMul, e.Def.Name);

            // Stragglers rejoin the fight instead of wandering off forever.
            if (dist > 1300f && !e.IsBoss) e.Pos = P.Pos + Rand.OnCircle(Rand.Range(780f, 860f));
        }
    }

    private void UpdateBoss(Enemy e, float dt, Vector2 dir)
    {
        e.AbilityCd -= dt;
        e.ShotCd -= dt;
        if (e.ShotCd <= 0f)
        {
            e.ShotCd = 4f;
            int n = 10;
            float off = Rand.Range(0f, 6.28f);
            for (int k = 0; k < n; k++)
                FireHostile(e.Pos, Vec.FromAngle(off + k * MathHelper.TwoPi / n) * 170f, e.Def.Damage * 0.45f * e.DamageMul, 9f, new Color(255, 90, 140));
            Sfx.Boss();
        }
        if (e.AbilityCd <= 0f)
        {
            e.AbilityCd = 8f;
            for (int k = 0; k < 8; k++) SpawnEnemy(EnemyDefs.Crawler, e.Pos + Rand.OnCircle(60f));
            Burst(e.Pos, new Color(255, 200, 70), 25, 260f);
        }
    }

    private void FireHostile(Vector2 pos, Vector2 vel, float damage, float radius, Color color) =>
        Projectiles.Add(new Projectile { Pos = pos, Vel = vel, Damage = damage, Radius = radius, Hostile = true, Life = 4.5f, Color = color });

    private void UpdateProjectiles(float dt)
    {
        for (int i = 0; i < Projectiles.Count; i++)
        {
            var p = Projectiles[i];
            if (p.Dead) continue;
            if (Settings.Fancy) { p.Trail.Add(p.Pos); if (p.Trail.Count > 9) p.Trail.RemoveAt(0); }
            p.Pos += p.Vel * dt;
            p.Life -= dt;
            if (p.Life <= 0f) { p.Dead = true; continue; }

            if (p.Hostile)
            {
                float r = p.Radius + P.Radius;
                if (Vector2.DistanceSquared(p.Pos, P.Pos) < r * r && HurtPlayer(p.Damage, "shot")) p.Dead = true;
                continue;
            }

            foreach (var e in Enemies)
            {
                if (e.Dead) continue;
                float r = p.Radius + e.Radius;
                if (Vector2.DistanceSquared(p.Pos, e.Pos) >= r * r) continue;
                if (p.Hit!.Contains(e)) continue;
                p.Hit.Add(e);
                Damage(e, p.Damage, Vec.Dir(p.Vel), p.Knock);
                if (p.Pierce-- <= 0) { p.Dead = true; break; }
            }
        }
    }

    private void UpdateGems(float dt)
    {
        float pickup = P.PickupRadius;
        foreach (var g in Gems)
        {
            if (g.Dead) continue;
            g.Bob += dt * 4f;
            Vector2 to = P.Pos - g.Pos;
            float d = to.Length();
            if (!g.Attracted && d < pickup) g.Attracted = true;
            if (g.Attracted)
            {
                g.Speed += 2200f * dt;
                g.Pos += Vec.Dir(to) * Math.Min(g.Speed * dt, d);
            }
            if (d < P.Radius + 6f)
            {
                g.Dead = true;
                switch (g.Kind)
                {
                    case GemKind.Xp: AddXp(g.Value); Sfx.Gem(); break;
                    case GemKind.Heart:
                        P.Hp = Math.Min(P.MaxHp, P.Hp + P.MaxHp * g.Value);
                        Burst(P.Pos, new Color(255, 120, 140), 12, 120f);
                        Sfx.Gem();
                        break;
                    case GemKind.Cache:
                        PendingLevelUps++;
                        Burst(P.Pos, new Color(255, 220, 90), 30, 260f);
                        Banner = "TREASURE CACHE";
                        BannerTime = 2f;
                        break;
                }
            }
        }
    }

    private void UpdateFx(float dt)
    {
        foreach (var p in Particles)
        {
            p.Life -= dt;
            p.Pos += p.Vel * dt;
            p.Vel *= MathF.Exp(-p.Drag * dt);
        }
        foreach (var t in Texts)
        {
            t.Life -= dt;
            t.Pos.Y -= 38f * dt;
        }
        if (!Settings.Fancy) return;

        for (int i = Shocks.Count - 1; i >= 0; i--)
        {
            Shocks[i].Age += dt;
            if (Shocks[i].Age >= Shocks[i].Life) Shocks.RemoveAt(i);
        }

        // Ambient embers and dust drifting through the lantern light.
        for (int i = Ambient.Count - 1; i >= 0; i--)
        {
            var a = Ambient[i];
            a.Life -= dt;
            a.Pos += a.Vel * dt;
            a.Vel.X += MathF.Sin(a.Pos.Y * 0.03f + a.MaxLife) * 14f * dt;
            if (a.Life <= 0f || Vector2.DistanceSquared(a.Pos, P.Pos) > 900f * 900f) Ambient.RemoveAt(i);
        }
        while (Ambient.Count < 70)
        {
            float life = Rand.Range(2.5f, 6f);
            bool ember = Rand.Chance(0.55f);
            Ambient.Add(new Particle
            {
                Pos = P.Pos + new Vector2(Rand.Range(-700f, 700f), Rand.Range(-420f, 420f)),
                Vel = new Vector2(Rand.Range(-8f, 8f), ember ? Rand.Range(-34f, -12f) : Rand.Range(-4f, 4f)),
                Life = life, MaxLife = life, Size = ember ? Rand.Range(1.5f, 3f) : Rand.Range(1f, 2f),
                Color = ember ? new Color(255, 150, 60) : new Color(120, 140, 170),
                Kind = ember ? ParticleKind.Spark : ParticleKind.Glow,
            });
        }
    }

    private void Cleanup()
    {
        Enemies.RemoveAll(e => e.Dead);
        Projectiles.RemoveAll(p => p.Dead);
        Gems.RemoveAll(g => g.Dead);
        Particles.RemoveAll(p => p.Life <= 0f);
        Texts.RemoveAll(t => t.Life <= 0f);
        if (ActiveBoss is { Dead: true }) ActiveBoss = null;
    }

    private void TriggerDawn()
    {
        Won = true;
        Banner = "DAWN HAS COME";
        Announce("dawn", "DAWN HAS COME", 4);
        Shock(P.Pos, 900f, new Color(255, 230, 160), 1.6f);
        if (Settings.Fancy) { Flash = 0.8f; FlashColor = new Color(255, 235, 180); }
        BannerTime = 4f;
        foreach (var e in Enemies)
        {
            if (e.Dead) continue;
            e.Dead = true;
            Burst(e.Pos, new Color(255, 230, 160), 5, 200f);
        }
        Projectiles.Clear();
        Shake = 10f;
    }

    // -------------------------------------------------------------- spawning

    private void UpdateSpawner(float dt)
    {
        float minute = Minute;
        float rate = 1.2f + minute * 0.9f + MathF.Pow(minute, 1.5f) * 0.1f;
        int cap = Math.Min(520, 140 + (int)(minute * 38f));

        _spawnAcc += rate * dt;
        while (_spawnAcc >= 1f)
        {
            _spawnAcc -= 1f;
            if (Enemies.Count < cap) SpawnWave();
        }
        if (Enemies.Count >= cap) _spawnAcc = Math.Min(_spawnAcc, 1f);

        if (Time >= _nextSwarm)
        {
            _nextSwarm += 75f;
            SpawnRing(EnemyDefs.Moth, 22 + (int)(minute * 2), 620f);
            Banner = "A SWARM APPROACHES";
            Announce("swarm", "SWARM INCOMING!", 2);
            BannerTime = 2.5f;
        }

        if (Time >= _nextBoss)
        {
            _nextBoss += 180f;
            SpawnBoss();
        }
    }

    private void SpawnWave()
    {
        float m = Minute;
        float wCrawler = 10f;
        float wMoth = m >= 1f ? 3.5f : 0f;
        float wSpitter = m >= 2f && Enemies.Count(x => ReferenceEquals(x.Def, EnemyDefs.Spitter)) < 8 ? 3f : 0f;
        float wWraith = m >= 3.5f ? 3.5f : 0f;
        float wBrute = m >= 5f ? 1.6f + (m - 5f) * 0.25f : 0f;
        float total = wCrawler + wMoth + wSpitter + wWraith + wBrute;
        float roll = Rand.Range(0f, total);

        Vector2 pos = P.Pos + Rand.OnCircle(Rand.Range(760f, 840f));
        if ((roll -= wCrawler) < 0f) SpawnEnemy(EnemyDefs.Crawler, pos);
        else if ((roll -= wMoth) < 0f) { for (int i = 0; i < 3; i++) SpawnEnemy(EnemyDefs.Moth, pos + Rand.OnCircle(26f)); }
        else if ((roll -= wSpitter) < 0f) SpawnEnemy(EnemyDefs.Spitter, pos);
        else if ((roll -= wWraith) < 0f) SpawnEnemy(EnemyDefs.Wraith, pos);
        else SpawnEnemy(EnemyDefs.Brute, pos);
    }

    private void SpawnRing(EnemyDef def, int count, float radius)
    {
        for (int i = 0; i < count; i++)
            SpawnEnemy(def, P.Pos + Vec.FromAngle(i * MathHelper.TwoPi / count) * radius);
    }

    private Enemy SpawnEnemy(EnemyDef def, Vector2 pos)
    {
        float m = Minute;
        float hpMul = 1f + m * 0.26f + m * m * 0.016f;
        var e = new Enemy
        {
            Def = def, Pos = pos, Hp = def.Hp * hpMul, MaxHp = def.Hp * hpMul,
            DamageMul = 1f + m * 0.06f, ShotCd = Rand.Range(1f, 2.5f), AbilityCd = 4f,
        };
        Enemies.Add(e);
        return e;
    }

    private void SpawnBoss()
    {
        float m = Minute;
        var e = SpawnEnemy(EnemyDefs.Boss, P.Pos + Rand.OnCircle(700f));
        e.MaxHp = e.Hp = EnemyDefs.Boss.Hp * (1f + m * 0.45f);
        ActiveBoss = e;
        Banner = "THE HOLLOW KING RISES";
        Announce("boss", "BOSS INCOMING!", 3);
        BannerTime = 3f;
        Shake = 14f;
        Sfx.Boss();
    }
}
