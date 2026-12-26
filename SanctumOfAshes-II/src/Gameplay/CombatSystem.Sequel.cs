using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshesII.Core;
using SanctumOfAshesII.Graphics;
using SanctumOfAshesII.World;

namespace SanctumOfAshesII.Gameplay;

/// <summary>A permanent upgrade offered when the hero levels up.</summary>
public sealed record Boon(string Name, string Description, Color Color, Action<HeroStats> Apply);

/// <summary>Sequel additions: new skills, boons, hazards, new monsters, bosses, shards and travel.</summary>
public sealed partial class CombatSystem
{
    private static readonly Boon[] AllBoons =
    [
        new("EMBER EDGE", "+15% DAMAGE", new Color(255, 130, 60), s => s.DamageMultiplier += 0.15f),
        new("OAKEN HEART", "+18% MAXIMUM HEALTH", new Color(235, 80, 90), s => s.HealthMultiplier += 0.18f),
        new("QUICKENED MIND", "SKILLS RECOVER 12% FASTER", new Color(120, 200, 255), s => s.CooldownMultiplier *= 0.88f),
        new("BLOOD TITHE", "HEAL 6 ON EVERY KILL", new Color(220, 60, 120), s => s.LifeOnKill += 6f),
        new("DEEP WELL", "+30 MANA AND +5 REGEN", new Color(90, 140, 255), s => { s.BonusMana += 30f; s.BonusManaRegen += 5f; }),
        new("KEEN SIGHT", "+8% CRITICAL CHANCE", new Color(255, 214, 80), s => s.BonusCrit += 0.08f),
        new("WINDSTRIDE", "+0.9 MOVEMENT SPEED", new Color(130, 240, 200), s => s.BonusSpeed += 0.9f),
        new("IRON HIDE", "+14 ARMOR", new Color(180, 190, 210), s => s.BonusArmor += 14f),
        new("FORKED STORM", "LIGHTNING STRIKES 3 MORE FOES", new Color(170, 150, 255), s => s.BonusChains += 3),
        new("WRATHFUL", "BUILD FURY 35% FASTER", new Color(255, 100, 40), s => s.FuryMultiplier += 0.35f),
        new("GRAVE ROBBER", "+40% GOLD FOUND", new Color(240, 196, 90), s => s.GoldMultiplier += 0.4f)
    ];

    private int _owedBoons;

    public List<HazardZone> Hazards { get; } = [];
    public List<FxEvent> Events { get; } = [];
    public List<Boon> PendingBoons { get; } = [];
    public HashSet<WorldRegion> Shards { get; } = [];
    public HashSet<WorldRegion> Waypoints { get; } = [];
    public float HitStop { get; private set; }
    public int Combo { get; private set; }
    public float ComboTimer { get; private set; }
    public bool Victory { get; private set; }
    public bool ThroneOpen => Shards.Count >= GameConfig.ShardsRequired;

    private void ResetSequelState()
    {
        Hazards.Clear();
        Events.Clear();
        PendingBoons.Clear();
        Shards.Clear();
        Waypoints.Clear();
        Waypoints.Add(WorldRegion.Ashehaven);
        _owedBoons = 0;
        Combo = 0;
        ComboTimer = 0f;
        HitStop = 0f;
        Victory = false;
        _map.ThroneSealed = true;

        var p = Player;
        p.LightningCooldown = p.AegisCooldown = p.AegisTimer = p.AegisPool = 0f;
        p.Fury = p.WrathTimer = p.ChillTimer = p.PoisonTimer = 0f;
        p.DashTimer = p.InvulnTimer = p.SwingTimer = 0f;
    }

    private void Fx(FxKind kind, Vector3 position, Color color, float scale, Vector3 target = default)
    {
        if (Events.Count < 128) Events.Add(new FxEvent(kind, position, color, scale, target));
    }

    private void UpdateSequel(float dt, IsometricCamera camera)
    {
        var p = Player;
        p.ChillTimer = MathF.Max(0f, p.ChillTimer - dt);

        if (p.AegisTimer > 0f)
        {
            p.AegisTimer -= dt;
            if (p.AegisTimer <= 0f) p.AegisPool = 0f;
        }

        if (p.PoisonTimer > 0f)
        {
            p.PoisonTimer -= dt;
            p.PoisonTickTimer -= dt;
            if (p.PoisonTickTimer <= 0f)
            {
                p.PoisonTickTimer = 0.5f;
                if (!_map.IsInSafeTown(p.Position))
                {
                    float damage = p.PoisonDamagePerSecond * 0.5f;
                    p.Health = MathF.Max(0f, p.Health - damage);
                    AddFloatingText(p.Position + Vector3.Up * 2.1f, $"-{(int)damage}", new Color(140, 235, 90), 1.6f);
                }
            }
        }

        if (p.WrathTimer > 0f) UpdateWrath(dt, camera);

        if (ComboTimer > 0f)
        {
            ComboTimer -= dt;
            if (ComboTimer <= 0f) Combo = 0;
        }

        for (int i = Hazards.Count - 1; i >= 0; i--)
        {
            var h = Hazards[i];
            h.Remaining -= dt;
            h.TickTimer -= dt;
            if (h.TickTimer <= 0f && DistanceXZ(h.Position, p.Position) <= h.Radius)
            {
                h.TickTimer = 0.5f;
                p.PoisonTimer = 1.6f;
                p.PoisonDamagePerSecond = h.DamagePerSecond;
            }
            if (h.Remaining <= 0f) Hazards.RemoveAt(i);
        }

        if (_map.GetWaypoint(CurrentRegion) is Vector3 waypoint
            && !Waypoints.Contains(CurrentRegion)
            && DistanceXZ(p.Position, waypoint) <= 9f)
        {
            Waypoints.Add(CurrentRegion);
            _audio.Play("levelup", 0.5f, 0.2f);
            Fx(FxKind.Shockwave, waypoint + Vector3.Up * 0.3f, new Color(110, 228, 255), 0.03f);
            AddFloatingText(p.Position + Vector3.Up * 2.6f, "WAYPOINT ATTUNED", new Color(120, 235, 255), 2.2f);
        }

        if (_owedBoons > 0 && PendingBoons.Count == 0) OfferBoons();
    }

    private void OfferBoons()
    {
        var pool = AllBoons.ToList();
        for (int i = 0; i < 3; i++)
        {
            int pick = _rng.Next(pool.Count);
            PendingBoons.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    public void ChooseBoon(int index)
    {
        if (index < 0 || index >= PendingBoons.Count) return;
        var boon = PendingBoons[index];
        boon.Apply(Player.Stats);
        PendingBoons.Clear();
        _owedBoons--;
        Player.Health = Player.Stats.MaxHealth;
        Player.Mana = Player.Stats.MaxMana;
        _audio.Play("legendary", 0.5f, 0.2f);
        AddFloatingText(Player.Position + Vector3.Up * 2.6f, boon.Name, boon.Color, 2.4f);
        if (_owedBoons > 0) OfferBoons();
    }

    /// <summary>Fast travel to an attuned waypoint.</summary>
    public bool TryTravel(WorldRegion region, IsometricCamera camera)
    {
        if (!Waypoints.Contains(region) || _map.GetWaypoint(region) is not Vector3 waypoint) return false;
        var p = Player;
        SpawnBurst(p.Position + Vector3.Up * 0.9f, new Color(110, 225, 255), 28, 7.5f, 0.55f, additive: true);
        p.Position = new Vector3(waypoint.X, _map.GetGroundHeight(waypoint.X, waypoint.Z), waypoint.Z);
        p.MoveDestination = null;
        p.AttackTarget = null;
        p.LootTarget = null;
        _npcTarget = null;
        p.IsWhirlwinding = false;
        p.PoisonTimer = 0f;
        ActiveBoss = null;
        CurrentRegion = region;
        Hazards.Clear();
        Projectiles.Clear();
        Telegraphs.Clear();
        camera.SnapTo(p.Position);
        _audio.Play("cast", 0.65f, 0.25f);
        Fx(FxKind.Blink, p.Position, new Color(110, 232, 255), 2.4f);
        SpawnBurst(p.Position + Vector3.Up * 0.9f, new Color(110, 225, 255), 32, 8.2f, 0.65f, additive: true);
        return true;
    }

    /// <summary>Return to Ashehaven after death, keeping progress at the cost of some gold.</summary>
    public void Respawn(IsometricCamera camera)
    {
        var p = Player;
        p.Stats.Gold -= p.Stats.Gold / 5;
        p.Health = p.Stats.MaxHealth;
        p.Mana = p.Stats.MaxMana;
        p.PotionCharges = GameConfig.MaxPotionCharges;
        p.AegisTimer = p.AegisPool = p.WrathTimer = p.ChillTimer = p.PoisonTimer = p.DashTimer = 0f;
        p.Fury *= 0.5f;
        ActiveBoss = null;
        HitStop = 0f;
        foreach (var enemy in Enemies)
        {
            enemy.IsAggroed = false;
            if (enemy.IsDead) continue;
            enemy.Position = enemy.HomePosition;
            enemy.Health = enemy.MaxHealth;
            enemy.Phase = 1;
            enemy.LungeTimer = 0f;
            enemy.SpiralShots = 0;
        }
        TryTravel(WorldRegion.Ashehaven, camera);
        WaveBannerText = "YOU RISE AGAIN IN ASHEHAVEN";
        WaveBannerTimer = 3f;
    }

    private void UpdateSequelSkills(InputState input, IsometricCamera camera)
    {
        var p = Player;
        int level = p.Stats.Level;

        if (input.IsKeyPressed(Keys.D5) || input.IsKeyPressed(Keys.V))
        {
            if (level < GameConfig.LightningUnlockLevel) Locked(GameConfig.LightningUnlockLevel);
            else if (p.LightningCooldown <= 0f) CastChainLightning(input, camera);
        }

        if (input.IsKeyPressed(Keys.D6) || input.IsKeyPressed(Keys.X))
        {
            if (level < GameConfig.AegisUnlockLevel) Locked(GameConfig.AegisUnlockLevel);
            else if (p.AegisCooldown <= 0f) CastAegis();
        }

        if (input.IsKeyPressed(Keys.D7) || input.IsKeyPressed(Keys.G))
        {
            if (level < GameConfig.WrathUnlockLevel) Locked(GameConfig.WrathUnlockLevel);
            else if (p.Fury >= GameConfig.FuryMax && p.WrathTimer <= 0f) CastWrath(camera);
        }
    }

    private void Locked(int level) =>
        AddFloatingText(Player.Position + Vector3.Up * 2.1f, $"UNLOCKS AT LEVEL {level}", new Color(160, 165, 185), 1.5f);

    private void CastChainLightning(InputState input, IsometricCamera camera)
    {
        var p = Player;
        if (p.Mana < GameConfig.LightningManaCost)
        {
            AddFloatingText(p.Position + Vector3.Up * 2.1f, "NO MANA", new Color(90, 165, 255), 1.6f);
            return;
        }

        Vector3 aim = GetAimDirection(input, camera);
        p.FacingYaw = MathF.Atan2(aim.X, aim.Z);
        Vector3 seek = input.HasMouseWorldPoint ? input.MouseWorldPoint : p.Position + aim * 7f;
        var struck = new HashSet<EnemyEntity>();
        Vector3 from = p.Position + Vector3.Up * 1.6f;
        float damage = p.Stats.BaseDamage * 1.9f;
        float reach = 16f;

        for (int link = 0; link < GameConfig.LightningChains + p.Stats.BonusChains; link++)
        {
            EnemyEntity? next = null;
            float best = float.MaxValue;
            Vector3 origin = link == 0 ? p.Position : from;
            foreach (var e in Enemies)
            {
                if (e.IsDead || struck.Contains(e) || DistanceXZ(origin, e.Position) > reach) continue;
                float score = DistanceXZ(link == 0 ? seek : from, e.Position);
                if (score < best)
                {
                    best = score;
                    next = e;
                }
            }
            if (next is null) break;

            struck.Add(next);
            Vector3 to = next.Position + Vector3.Up * (1.2f * next.Scale);
            Fx(FxKind.Bolt, from, new Color(150, 180, 255), 1f, to);
            Fx(FxKind.Flash, to, new Color(140, 170, 255), 9f);
            SpawnBurst(to, new Color(180, 205, 255), 10, 6f, 0.3f, additive: true);
            DealDamageToEnemy(next, damage, camera, knockback: 2f, customColor: new Color(185, 200, 255));
            damage *= 0.9f;
            from = to;
            reach = 9.5f;
        }

        if (struck.Count == 0) Fx(FxKind.Bolt, from, new Color(150, 180, 255), 1f, p.Position + aim * 9f + Vector3.Up * 0.6f);

        p.Mana -= GameConfig.LightningManaCost;
        p.LightningCooldown = GameConfig.LightningCooldown * p.Stats.CooldownMultiplier;
        p.CastAnimDuration = 0.3f;
        p.CastAnimTimer = p.CastAnimDuration;
        camera.AddShake(0.3f, 0.2f);
        _audio.Play("lightning", 0.7f);
    }

    private void CastAegis()
    {
        var p = Player;
        if (p.Mana < GameConfig.AegisManaCost)
        {
            AddFloatingText(p.Position + Vector3.Up * 2.1f, "NO MANA", new Color(90, 165, 255), 1.6f);
            return;
        }
        p.Mana -= GameConfig.AegisManaCost;
        p.AegisCooldown = GameConfig.AegisCooldown * p.Stats.CooldownMultiplier;
        p.AegisTimer = GameConfig.AegisDuration;
        p.AegisPool = p.Stats.MaxHealth * 0.45f;
        p.PoisonTimer = p.ChillTimer = 0f;
        _audio.Play("aegis", 0.65f);
        Fx(FxKind.Shockwave, p.Position + Vector3.Up, new Color(255, 205, 110), 0.02f);
        Fx(FxKind.Flash, p.Position + Vector3.Up * 2f, new Color(255, 200, 100), 11f);
    }

    private float AbsorbWithAegis(float damage)
    {
        var p = Player;
        if (p.AegisTimer <= 0f || p.AegisPool <= 0f) return damage;
        float absorbed = MathF.Min(p.AegisPool, damage);
        p.AegisPool -= absorbed;
        AddFloatingText(p.Position + Vector3.Up * 2.0f, $"WARDED {(int)absorbed}", new Color(255, 214, 130), 1.4f);
        if (p.AegisPool <= 0f)
        {
            p.AegisTimer = 0f;
            _audio.Play("frost", 0.4f, -0.3f);
        }
        return damage - absorbed;
    }

    private void AddFury(float amount)
    {
        var p = Player;
        if (p.WrathTimer > 0f || p.Stats.Level < GameConfig.WrathUnlockLevel) return;
        bool wasFull = p.Fury >= GameConfig.FuryMax;
        p.Fury = MathF.Min(GameConfig.FuryMax, p.Fury + amount * p.Stats.FuryMultiplier);
        if (!wasFull && p.Fury >= GameConfig.FuryMax)
        {
            _audio.Play("levelup", 0.35f, -0.3f);
            AddFloatingText(p.Position + Vector3.Up * 2.8f, "CINDER WRATH READY  [G]", new Color(255, 140, 60), 2.0f);
        }
    }

    private void CastWrath(IsometricCamera camera)
    {
        var p = Player;
        p.Fury = 0f;
        p.WrathTimer = GameConfig.WrathDuration;
        p.WrathTickTimer = 0f;
        p.InvulnTimer = MathF.Max(p.InvulnTimer, 1f);
        p.CastAnimDuration = 0.7f;
        p.CastAnimTimer = p.CastAnimDuration;
        _audio.Play("roar", 0.9f);
        camera.AddShake(0.8f, 0.6f);
        Fx(FxKind.Shockwave, p.Position + Vector3.Up, new Color(255, 130, 50), 0.06f);
        Fx(FxKind.Flash, p.Position + Vector3.Up * 3f, new Color(255, 130, 40), 24f);
    }

    private void UpdateWrath(float dt, IsometricCamera camera)
    {
        var p = Player;
        p.WrathTimer -= dt;
        p.WrathTickTimer -= dt;
        if (p.WrathTickTimer > 0f) return;
        p.WrathTickTimer = 0.17f;

        // Meteors rain on random foes near the hero, or scatter when none remain.
        var near = Enemies.Where(e => !e.IsDead && DistanceXZ(e.Position, p.Position) < 15f).ToList();
        Vector3 target = near.Count > 0 && _rng.NextDouble() < 0.75
            ? near[_rng.Next(near.Count)].Position
            : p.Position + new Vector3((float)_rng.NextDouble() * 18f - 9f, 0f, (float)_rng.NextDouble() * 18f - 9f);
        target.Y = _map.GetGroundHeight(target.X, target.Z);
        Meteors.Add(new MeteorStrike
        {
            TargetPosition = target,
            CurrentPosition = target + new Vector3(-5f, 22f, -4f),
            Duration = 0.5f,
            Radius = 3.4f,
            Damage = p.Stats.BaseDamage * 2.1f
        });
    }

    private void OnEnemySlain(EnemyEntity enemy)
    {
        Combo++;
        ComboTimer = 3.2f;
        AddFury(7f);
        if (Player.Stats.LifeOnKill > 0f)
        {
            Player.Health = MathF.Min(Player.Stats.MaxHealth, Player.Health + Player.Stats.LifeOnKill);
        }
        Fx(FxKind.Death, enemy.Position + Vector3.Up * enemy.Scale, DeathColor(enemy.Kind), enemy.Scale);
        _audio.Play(enemy.Kind.IsBoss() ? "roar" : "death", enemy.Kind.IsBoss() ? 1f : 0.4f, (float)(_rng.NextDouble() * 0.3 - 0.15), enemy.Position);

        if (Combo is 5 or 10 or 20 or 35)
        {
            string label = Combo switch { 5 => "RAMPAGE", 10 => "SLAUGHTER", 20 => "MASSACRE", _ => "CATACLYSM" };
            AddFloatingText(Player.Position + Vector3.Up * 3.2f, $"{label}  X{Combo}", new Color(255, 150, 70), 2.8f);
            Player.Stats.Gold += Combo * 4;
        }
    }

    private static Color DeathColor(EnemyKind kind) => kind switch
    {
        EnemyKind.FrostRevenant or EnemyKind.RimeboundBoss => new Color(120, 220, 255),
        EnemyKind.EmberHound or EnemyKind.PyreColossus or EnemyKind.CinderTyrant => new Color(255, 135, 40),
        EnemyKind.BogSpitter or EnemyKind.DrownedMother => new Color(130, 230, 80),
        EnemyKind.Wraith or EnemyKind.CultistWarlock => new Color(185, 100, 255),
        _ => new Color(255, 90, 60)
    };

    private void OnBossSlain(EnemyEntity enemy, IsometricCamera camera)
    {
        camera.AddShake(1.1f, 0.9f);
        HitStop = 0.22f;
        ActiveBoss = null;
        Fx(FxKind.Shockwave, enemy.Position + Vector3.Up, DeathColor(enemy.Kind), 0.07f);
        Fx(FxKind.Flash, enemy.Position + Vector3.Up * 3f, DeathColor(enemy.Kind), 28f);
        Fx(FxKind.Scorch, enemy.Position, DeathColor(enemy.Kind), 5f);
        DropLootItem(enemy.Position, ItemRarity.Legendary, enemy.ThreatLevel + 1);
        DropLootItem(enemy.Position, ItemRarity.Rare, enemy.ThreatLevel);
        SpawnHealthGlobe(enemy.Position);
        SpawnHealthGlobe(enemy.Position);

        WorldRegion region = _map.GetRegionAt(enemy.HomePosition);
        switch (enemy.Kind)
        {
            case EnemyKind.CryptWardenBoss:
                BossDefeated = true;
                WaveBannerText = "MALAKOR FALLS AGAIN  •  THE STAIR NORTH LIES OPEN";
                break;

            case EnemyKind.CinderTyrant:
                Victory = true;
                WaveBannerText = "THE CINDER CROWN IS BROKEN";
                break;

            default:
                Shards.Add(region);
                _map.ThroneSealed = !ThroneOpen;
                _audio.Play("legendary", 0.9f, -0.2f);
                WaveBannerText = ThroneOpen
                    ? "THE CROWN IS WHOLE  •  THE CINDER THRONE OPENS"
                    : $"CROWN SHARD CLAIMED  •  {Shards.Count} OF {GameConfig.ShardsRequired}";
                break;
        }
        WaveBannerTimer = 5f;
    }

    private void OnTelegraphDetonated(TelegraphZone zone)
    {
        Fx(FxKind.Shockwave, zone.Position + Vector3.Up * 0.3f, zone.Color, 0.018f);
        Fx(FxKind.Flash, zone.Position + Vector3.Up * 1.5f, zone.Color, zone.Radius * 3.2f);
        if (zone.PoolDuration > 0f)
        {
            Hazards.Add(new HazardZone
            {
                Position = zone.Position,
                Radius = zone.Radius,
                Remaining = zone.PoolDuration,
                Duration = zone.PoolDuration,
                DamagePerSecond = zone.PoolDamagePerSecond,
                Color = zone.Color
            });
        }
        else if (!zone.Chills)
        {
            Fx(FxKind.Scorch, zone.Position, zone.Color, zone.Radius * 0.85f);
        }

        if (zone.Chills && Player.InvulnTimer <= 0f && DistanceXZ(zone.Position, Player.Position) <= zone.Radius + GameConfig.PlayerRadius * 0.5f)
        {
            Player.ChillTimer = 2.8f;
        }
    }

    private EnemyEntity SpawnSequelEnemy(EnemyKind kind, Vector3 pos, int threatLevel, bool isElite)
    {
        float scaleMult = 1f + (threatLevel - 1) * 0.22f;
        float eliteMult = isElite && !kind.IsBoss() ? 1.62f : 1f;

        (string name, string eliteName, float radius, float scale, float health, float speed, float damage, float range, float cooldown) = kind switch
        {
            EnemyKind.BoneArcher => ("BONE ARCHER", "DEADEYE OF THE MOORS", 0.6f, 0.98f, 44f, 4.2f, 9f, 13f, 1.9f),
            EnemyKind.EmberHound => ("EMBER HOUND", "PACK ALPHA", 0.7f, 1.0f, 62f, 6.6f, 13f, 1.8f, 1.2f),
            EnemyKind.FrostRevenant => ("FROST REVENANT", "RIME CHAMPION", 0.72f, 1.14f, 98f, 3.9f, 15f, 1.9f, 1.5f),
            EnemyKind.BogSpitter => ("BOG SPITTER", "FEN HORROR", 0.85f, 1.05f, 84f, 2.8f, 12f, 11f, 3.1f),
            EnemyKind.Wraith => ("HOLLOW WRAITH", "WRAITH LORD", 0.62f, 1.06f, 66f, 4.4f, 14f, 9.5f, 2.0f),
            EnemyKind.RimeboundBoss => ("VHAL, THE RIMEBOUND", "", 1.45f, 1.95f, 900f, 3.8f, 22f, 3.1f, 1.7f),
            EnemyKind.PyreColossus => ("SKARN, PYRE COLOSSUS", "", 1.85f, 2.55f, 1150f, 3.2f, 26f, 3.6f, 2.2f),
            EnemyKind.DrownedMother => ("ULVEN, MOTHER OF THE DROWNED", "", 1.55f, 2.15f, 980f, 2.9f, 21f, 14f, 2.0f),
            _ => ("THE CINDER TYRANT", "", 2.0f, 2.75f, 2100f, 4.1f, 28f, 3.9f, 1.55f)
        };

        var enemy = new EnemyEntity
        {
            Id = _nextEnemyId++,
            Kind = kind,
            DisplayName = isElite && !kind.IsBoss() ? eliteName : name,
            IsElite = isElite,
            Position = pos,
            HomePosition = pos,
            ThreatLevel = threatLevel,
            Radius = radius * (isElite && !kind.IsBoss() ? 1.2f : 1f),
            Scale = scale * (isElite && !kind.IsBoss() ? 1.22f : 1f),
            MaxHealth = health * (kind.IsBoss() ? 1f + (threatLevel - 1) * 0.16f : scaleMult * eliteMult),
            MoveSpeed = speed,
            Damage = damage * (kind.IsBoss() ? 1f + (threatLevel - 1) * 0.12f : scaleMult),
            AttackRange = range,
            AttackCooldown = cooldown,
            SpecialTimer = 3f,
            SummonTimer = 9f,
            BlinkTimer = 2.5f,
            SpawnRiseTimer = 0f,
            FacingYaw = (float)(_rng.NextDouble() * MathHelper.TwoPi)
        };
        enemy.Health = enemy.MaxHealth;
        Enemies.Add(enemy);
        return enemy;
    }

    /// <summary>Movement overrides (lunges, blinks, boss patterns). Returns true when it has consumed the frame.</summary>
    private bool UpdateSpecialBehaviour(EnemyEntity e, float dt, float dist, Vector3 dir, IsometricCamera camera)
    {
        switch (e.Kind)
        {
            case EnemyKind.EmberHound:
                if (e.LungeTimer > 0f)
                {
                    e.LungeTimer -= dt;
                    e.Position = _map.ResolveWorldCollision(e.Position + e.LungeDirection * 17f * dt, e.Radius);
                    e.WalkCycle += dt * 18f;
                    if (!e.LungeHit && DistanceXZ(e.Position, Player.Position) < e.Radius + GameConfig.PlayerRadius + 0.3f)
                    {
                        e.LungeHit = true;
                        DamagePlayer(e.Damage * 1.3f, camera);
                    }
                    return true;
                }
                if (e.SpecialTimer <= 0f && dist is > 4f and < 9.5f)
                {
                    e.SpecialTimer = 3.6f;
                    e.LungeTimer = 0.4f;
                    e.LungeDirection = dir;
                    e.LungeHit = false;
                    _audio.Play("dash", 0.45f, -0.5f, e.Position);
                }
                return false;

            case EnemyKind.Wraith:
                e.BlinkTimer -= dt;
                if (e.BlinkTimer <= 0f && dist < 14f)
                {
                    e.BlinkTimer = 4.2f;
                    float a = (float)_rng.NextDouble() * MathHelper.TwoPi;
                    Vector3 spot = _map.ResolveWorldCollision(Player.Position + new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)) * 6.5f, e.Radius);
                    if (!_map.IsInSafeTown(spot))
                    {
                        Fx(FxKind.Blink, e.Position, new Color(170, 110, 255), 1.3f);
                        e.Position = spot;
                        Fx(FxKind.Blink, e.Position, new Color(170, 110, 255), 1.3f);
                        _audio.Play("cast", 0.25f, 0.5f, spot);
                    }
                }
                return false;

            case EnemyKind.RimeboundBoss:
            case EnemyKind.PyreColossus:
            case EnemyKind.DrownedMother:
            case EnemyKind.CinderTyrant:
                UpdateBoss(e, dt, dir, camera);
                return false;

            default:
                return false;
        }
    }

    private void UpdateBoss(EnemyEntity e, float dt, Vector3 dir, IsometricCamera camera)
    {
        float fraction = e.Health / e.MaxHealth;
        int phase = fraction > 0.66f ? 1 : fraction > 0.33f ? 2 : 3;
        if (phase > e.Phase)
        {
            e.Phase = phase;
            e.SummonTimer = 0f;
            e.SpecialTimer = 0.6f;
            _audio.Play("roar", 0.8f, phase == 3 ? 0.15f : -0.1f, e.Position);
            camera.AddShake(0.6f, 0.5f);
            Fx(FxKind.Shockwave, e.Position + Vector3.Up * 1.5f, DeathColor(e.Kind), 0.05f);
            AddFloatingText(e.Position + Vector3.Up * (2.6f * e.Scale), phase == 3 ? "ENRAGED!" : "AWAKENED!", new Color(255, 120, 80), 2.8f);
        }

        // Summon adds from phase two onward.
        e.SummonTimer -= dt;
        if (e.Phase >= 2 && e.SummonTimer <= 0f)
        {
            e.SummonTimer = 14f;
            EnemyKind minion = e.Kind switch
            {
                EnemyKind.RimeboundBoss => EnemyKind.FrostRevenant,
                EnemyKind.PyreColossus => EnemyKind.EmberHound,
                EnemyKind.DrownedMother => EnemyKind.BogSpitter,
                _ => e.Phase == 2 ? EnemyKind.EmberHound : EnemyKind.Wraith
            };
            if (Enemies.Count(x => !x.IsDead && x.IsAggroed && !x.Kind.IsBoss() && DistanceXZ(x.Position, e.Position) < 22f) < 5)
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = i * MathHelper.TwoPi / 3f + e.FacingYaw;
                    var add = SpawnEnemyAt(minion, e.Position + new Vector3(MathF.Sin(a), 0f, MathF.Cos(a)) * 6f, Math.Max(1, e.ThreatLevel - 2), false);
                    add.IsAggroed = true;
                    add.SpawnRiseTimer = 0.45f;
                    add.HomePosition = e.HomePosition;
                    Fx(FxKind.Blink, add.Position, DeathColor(e.Kind), 1.4f);
                }
            }
        }

        // Rotating spiral barrage in progress.
        if (e.SpiralShots > 0)
        {
            e.SpiralTimer -= dt;
            if (e.SpiralTimer <= 0f)
            {
                e.SpiralTimer = 0.075f;
                e.SpiralShots--;
                int arms = e.Kind == EnemyKind.CinderTyrant ? 3 : 2;
                for (int i = 0; i < arms; i++)
                {
                    float a = e.SpiralShots * 0.31f + i * MathHelper.TwoPi / arms;
                    FireBolt(e, new Vector3(MathF.Sin(a), 0f, MathF.Cos(a)), 9.5f, e.Damage * 0.6f, DeathColor(e.Kind), e.Kind == EnemyKind.RimeboundBoss);
                }
            }
        }

        if (e.SpecialTimer > 0f || e.SpawnRiseTimer > 0f) return;

        e.SpecialTimer = 5.6f - e.Phase * 0.7f;
        e.IsSpecialAttack = true;
        e.AttackAnimDuration = 0.85f;
        e.AttackAnimTimer = e.AttackAnimDuration;
        _audio.Play("cast", 0.6f, -0.45f, e.Position);

        int choice = _rng.Next(3);
        switch (e.Kind)
        {
            case EnemyKind.RimeboundBoss:
                if (choice == 0) Ring(e, 14 + e.Phase * 2, 10f, new Color(130, 220, 255), chills: true);
                else if (choice == 1) Line(e, dir, 6, 2.3f, new Color(120, 215, 255), chills: true);
                else Barrage(Player.Position, 4 + e.Phase * 2, 7f, 2.6f, e.Damage, new Color(150, 230, 255), chills: true);
                break;

            case EnemyKind.PyreColossus:
                if (choice == 0) Telegraph(e.Position, 7.5f, 1.3f, e.Damage * 1.7f, new Color(255, 90, 30));
                else if (choice == 1) Barrage(Player.Position, 5 + e.Phase * 2, 8f, 2.8f, e.Damage, new Color(255, 120, 30), meteor: true);
                else Line(e, dir, 7, 2.5f, new Color(255, 100, 30));
                break;

            case EnemyKind.DrownedMother:
                if (choice == 0) Barrage(Player.Position, 3 + e.Phase, 6.5f, 2.9f, e.Damage * 0.7f, new Color(120, 220, 70), pool: 6f);
                else if (choice == 1) e.SpiralShots = 22 + e.Phase * 6;
                else Ring(e, 16, 8f, new Color(150, 240, 90), chills: false);
                break;

            default:
                if (choice == 0) Barrage(Player.Position, 6 + e.Phase * 3, 10f, 3f, e.Damage, new Color(255, 100, 30), meteor: true);
                else if (choice == 1) e.SpiralShots = 20 + e.Phase * 10;
                else
                {
                    Telegraph(e.Position, 8.5f, 1.25f, e.Damage * 1.6f, new Color(255, 60, 40));
                    for (int i = 0; i < 3 + e.Phase; i++)
                    {
                        float a = e.FacingYaw + i * MathHelper.TwoPi / (3 + e.Phase);
                        Line(e, new Vector3(MathF.Sin(a), 0f, MathF.Cos(a)), 5, 1.9f, new Color(190, 80, 255));
                    }
                }
                break;
        }
    }

    private void FireBolt(EnemyEntity e, Vector3 dir, float speed, float damage, Color color, bool chills = false, bool arrow = false)
    {
        Projectiles.Add(new ProjectileEntity
        {
            Position = e.Position + Vector3.Up * MathF.Min(1.9f, 1.25f * e.Scale) + dir * (e.Radius + 0.2f),
            Velocity = dir * speed,
            Damage = damage,
            Lifetime = 3.4f,
            Radius = arrow ? 0.3f : 0.45f,
            Color = color,
            Chills = chills,
            IsArrow = arrow
        });
    }

    private void Ring(EnemyEntity e, int count, float speed, Color color, bool chills)
    {
        for (int k = 0; k < count; k++)
        {
            float a = k / (float)count * MathHelper.TwoPi + e.FacingYaw;
            FireBolt(e, new Vector3(MathF.Sin(a), 0f, MathF.Cos(a)), speed, e.Damage * 0.7f, color, chills);
        }
    }

    private void Telegraph(Vector3 position, float radius, float duration, float damage, Color color, bool chills = false, float pool = 0f, bool meteor = false)
    {
        position.Y = _map.GetGroundHeight(position.X, position.Z);
        Telegraphs.Add(new TelegraphZone
        {
            Position = position,
            Radius = radius,
            Duration = duration,
            Damage = damage,
            Color = color,
            Chills = chills,
            PoolDuration = pool,
            PoolDamagePerSecond = pool > 0f ? damage * 0.8f : 0f,
            Meteor = meteor
        });
    }

    private void Line(EnemyEntity e, Vector3 dir, int count, float radius, Color color, bool chills = false)
    {
        for (int i = 1; i <= count; i++)
        {
            Telegraph(e.Position + dir * (i * radius * 1.45f), radius, 0.65f + i * 0.13f, e.Damage * 1.2f, color, chills);
        }
    }

    private void Barrage(Vector3 around, int count, float spread, float radius, float damage, Color color, bool chills = false, float pool = 0f, bool meteor = false)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (float)_rng.NextDouble() * MathHelper.TwoPi;
            float r = i == 0 ? 0f : MathF.Sqrt((float)_rng.NextDouble()) * spread;
            Telegraph(around + new Vector3(MathF.Cos(a) * r, 0f, MathF.Sin(a) * r), radius, 1.05f + i * 0.09f, damage, color, chills, pool, meteor);
        }
    }

    private void SequelAttack(EnemyEntity e, float dist, Vector3 dir, float chillMult, IsometricCamera camera)
    {
        void Swing(float duration)
        {
            e.AttackTimer = e.AttackCooldown / chillMult;
            e.IsSpecialAttack = false;
            e.AttackAnimDuration = duration;
            e.AttackAnimTimer = duration;
        }

        switch (e.Kind)
        {
            case EnemyKind.BoneArcher when dist <= e.AttackRange + 1f:
                Swing(0.4f);
                FireBolt(e, dir, 19f, e.Damage, new Color(235, 215, 170), arrow: true);
                _audio.Play("slash", 0.2f, 0.5f, e.Position);
                break;

            case EnemyKind.Wraith when dist <= e.AttackRange + 1.5f:
                Swing(0.45f);
                for (int i = -1; i <= 1; i++)
                {
                    FireBolt(e, Vector3.Transform(dir, Matrix.CreateRotationY(i * 0.22f)), 11f, e.Damage * 0.7f, new Color(175, 100, 255));
                }
                _audio.Play("cast", 0.22f, 0.1f, e.Position);
                break;

            case EnemyKind.BogSpitter when dist <= e.AttackRange + 2f:
                Swing(0.7f);
                Telegraph(Player.Position, 2.5f, 1.0f, e.Damage, new Color(125, 225, 70), pool: 4.5f);
                _audio.Play("cast", 0.3f, -0.6f, e.Position);
                break;

            case EnemyKind.EmberHound or EnemyKind.FrostRevenant when dist <= e.AttackRange + GameConfig.PlayerRadius + 0.4f:
                Swing(0.36f);
                DamagePlayer(e.Damage, camera);
                if (e.Kind == EnemyKind.FrostRevenant && Player.InvulnTimer <= 0f) Player.ChillTimer = 1.8f;
                break;

            case EnemyKind.RimeboundBoss or EnemyKind.PyreColossus or EnemyKind.CinderTyrant when dist <= e.AttackRange + GameConfig.PlayerRadius + 0.6f:
                Swing(0.5f);
                DamagePlayer(e.Damage, camera);
                break;

            case EnemyKind.DrownedMother when dist <= e.AttackRange + 2f:
                Swing(0.5f);
                for (int i = -2; i <= 2; i++)
                {
                    FireBolt(e, Vector3.Transform(dir, Matrix.CreateRotationY(i * 0.16f)), 10f, e.Damage * 0.6f, new Color(140, 235, 80));
                }
                break;
        }
    }
}
