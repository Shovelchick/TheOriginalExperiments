using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshesII.Core;
using SanctumOfAshesII.Gameplay;
using SanctumOfAshesII.World;

namespace SanctumOfAshesII.Graphics;

/// <summary>Frame orchestration for the sequel: shadow and HDR passes, lights, effects and atmosphere.</summary>
public sealed partial class WorldRenderer
{
    private RenderPipeline _pipeline = null!;
    private VfxBatch _vfx = null!;
    private Cape _heroCape = null!;
    private readonly Dictionary<int, Cape> _enemyCapes = [];

    // Per-object material overrides applied by DrawLit.
    private float _rim;
    private float _flash;
    private Vector4 _dissolve;

    private Vector3 _bladeBase;
    private Vector3 _bladeTip;
    private readonly List<(Vector3 Base, Vector3 Tip, float Time)> _trail = [];

    private readonly List<(Vector3 Position, Color Color, float Radius, float Age, float Duration)> _flashes = [];
    private readonly List<(Vector3 From, Vector3 To, Color Color, float Age)> _bolts = [];
    private readonly List<(Vector3 Position, Color Color, float Radius, float Age, float Rotation)> _scorches = [];
    private readonly List<(Vector3 Position, Color Color, float Scale, float Age, FxKind Kind)> _bursts = [];

    private readonly Random _fxRng = new(17);
    private float _lastTime;
    private float _dt;
    private Atmosphere _atmosphere;
    private bool _atmosphereReady;
    private float _flashAmount;
    private Color _flashColor;
    private float _lightning;
    private float _lightningTimer = 4f;

    private MeshData _frostGround = null!;
    private MeshData _cinderGround = null!;
    private MeshData _fenGround = null!;
    private MeshData _throneGround = null!;
    private MeshData _runeDiscMesh = null!;
    private Texture2D _snowTex = null!;
    private Texture2D _ashTex = null!;
    private Texture2D _mudTex = null!;

    private void InitializeSequel()
    {
        _pipeline = new RenderPipeline(_device);
        _vfx = new VfxBatch(_device);
        _heroCape = new Cape(_device);
        _runeDiscMesh = CreateDisc(72);
        _frostGround = CreateRaggedPatch(61f, 54f, 11, 6f);
        _cinderGround = CreateRaggedPatch(61f, 54f, 23, 7f);
        _fenGround = CreateRaggedPatch(86f, 58f, 37, 7f);
        _throneGround = CreateRaggedPatch(30f, 30f, 41, 6f);
        _snowTex = CreateNoiseTexture(new Color(150, 168, 196), new Color(226, 236, 248), 3);
        _ashTex = CreateNoiseTexture(new Color(34, 28, 30), new Color(92, 72, 68), 7, new Color(255, 96, 30));
        _mudTex = CreateNoiseTexture(new Color(30, 40, 28), new Color(86, 96, 58), 13);
    }

    private void DisposeSequel()
    {
        _pipeline.Dispose();
        _vfx.Dispose();
        _heroCape.Dispose();
        foreach (var cape in _enemyCapes.Values) cape.Dispose();
        _frostGround.Dispose();
        _cinderGround.Dispose();
        _fenGround.Dispose();
        _throneGround.Dispose();
        _runeDiscMesh.Dispose();
        _snowTex.Dispose();
        _ashTex.Dispose();
        _mudTex.Dispose();
    }

    public void DrawWorld(IsometricCamera camera, ArenaMap map, CombatSystem combat, GameSettings settings, float totalTime)
    {
        _dt = Math.Clamp(totalTime - _lastTime, 0f, 0.05f);
        _lastTime = totalTime;
        SelectActiveTextures(settings.GraphicsStyle);
        Vector3 focus = camera.Target;

        ConsumeEvents(combat);
        AdvanceEffects();
        UpdateAtmosphere(map, focus);

        _pipeline.BeginFrame(focus, _atmosphere, settings.AntiAliasing ? 4 : 0);
        CollectLights(map, combat, focus, totalTime);

        if (settings.Shadows)
        {
            _pipeline.BeginShadowPass();
            DrawSolids(map, combat, focus, totalTime);
        }

        _pipeline.BeginScenePass(camera, totalTime, settings.Shadows, settings.AtmosphericFog, settings.Brightness);
        _device.SamplerStates[0] = SamplerState.AnisotropicWrap;

        _unlitEffect.View = camera.View;
        _unlitEffect.Projection = camera.Projection;
        _unlitEffect.FogEnabled = settings.AtmosphericFog;
        _unlitEffect.FogColor = _atmosphere.FogColor;

        DrawSolids(map, combat, focus, totalTime);

        _device.BlendState = BlendState.NonPremultiplied;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        _device.RasterizerState = RasterizerState.CullNone;
        DrawPools(map, focus, totalTime);

        _device.BlendState = BlendState.AlphaBlend;
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        DrawGroundedShadows(map, combat, focus);

        _device.BlendState = BlendState.NonPremultiplied;
        DrawTownGrass(map, focus, totalTime);

        _device.BlendState = BlendState.Additive;
        _unlitEffect.FogEnabled = false;
        float cameraYaw = MathF.Atan2(camera.Position.X - camera.Target.X, camera.Position.Z - camera.Target.Z);
        DrawBrazierFlamesAndPools(map, focus, cameraYaw, totalTime);
        DrawHeroAuraAndSelection(map, combat, focus, totalTime);
        DrawLootBeams(combat, focus, totalTime);

        _vfx.Begin(camera);
        DrawTelegraphs(combat, map, totalTime);
        DrawCombatEffects(combat, totalTime);
        DrawWeaponTrail(combat, totalTime);
        DrawEventEffects(totalTime);
        DrawParticles(combat, focus);
        DrawAmbience(map, focus, totalTime);
        _vfx.Flush(settings.Bloom ? 1.15f : 0.95f);

        float healthFraction = combat.Player.Health / combat.Player.Stats.MaxHealth;
        float low = healthFraction < 0.32f ? (0.32f - healthFraction) / 0.32f : 0f;
        _pipeline.Present(camera, new ScreenEffects
        {
            Brightness = 1f + _lightning * 0.55f,
            Aberration = combat.Player.HitFlashTimer * 0.02f + (combat.Player.WrathTimer > 0f ? 0.0012f : 0f) + _flashAmount * 0.002f,
            BloomStrength = settings.Bloom ? 0.55f : 0f,
            Flash = _flashColor,
            FlashAmount = _flashAmount * 0.09f,
            Danger = new Color(150, 8, 12),
            DangerAmount = low * (0.55f + 0.25f * MathF.Sin(totalTime * 6f)) + combat.Player.HitFlashTimer * 1.6f
        });

        // Restore defaults for the 2D HUD.
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullCounterClockwise;
    }

    /// <summary>Everything opaque; drawn once into the shadow map and once into the scene.</summary>
    private void DrawSolids(ArenaMap map, CombatSystem combat, Vector3 focus, float totalTime)
    {
        _rim = 0f;
        _flash = 0f;
        _dissolve = default;

        DrawArena(map, focus, totalTime);
        DrawRealmGround(focus);
        DrawScenery(map, focus, totalTime);
        DrawThroneWard(map, focus, totalTime);

        _rim = 0.55f;
        DrawHero(combat, totalTime);
        _rim = 0.3f;
        DrawTownNpcs(map, combat, focus, totalTime);
        foreach (var enemy in combat.Enemies)
        {
            if (!IsVisible(enemy.Position, focus, 46f)) continue;
            _rim = enemy.Kind == EnemyKind.Wraith ? 1.6f : enemy.IsElite ? 0.7f : 0.4f;
            _flash = enemy.HitFlashTimer > 0.09f ? 0.35f : 0f;
            _dissolve = default;
            if (enemy.IsDead)
            {
                float t = 1f - Math.Clamp(enemy.DeathTimer / MathF.Max(0.1f, enemy.DeathDuration), 0f, 1f);
                var edge = DeathGlow(enemy.Kind);
                _dissolve = new Vector4(Math.Clamp((t - 0.2f) / 0.8f, 0.001f, 1f), edge.X, edge.Y, edge.Z);
            }
            DrawEnemy(enemy, enemy == combat.HoveredEnemy, totalTime);
        }
        _rim = 0f;
        _flash = 0f;
        _dissolve = default;

        DrawLootModels(combat, focus, totalTime);
        DrawHealthGlobes(combat, focus, totalTime);
        DrawMeteors(combat, totalTime);
    }

    private static Vector3 DeathGlow(EnemyKind kind) => kind switch
    {
        EnemyKind.FrostRevenant or EnemyKind.RimeboundBoss => new Vector3(0.3f, 0.8f, 1f),
        EnemyKind.BogSpitter or EnemyKind.DrownedMother => new Vector3(0.4f, 1f, 0.2f),
        EnemyKind.Wraith or EnemyKind.CultistWarlock => new Vector3(0.7f, 0.3f, 1f),
        _ => new Vector3(1f, 0.45f, 0.1f)
    };

    // ------------------------------------------------------------------ atmosphere and lights

    private static Atmosphere AtmosphereFor(WorldRegion region)
    {
        static Atmosphere Make(Vector3 sun, Vector3 direction, Vector3 sky, Vector3 ground, Vector3 rim, Vector3 fog, float fogStart, float fogEnd, float mist, Vector3 tint, float saturation, float contrast) => new()
        {
            SunColor = sun,
            SunDirection = Vector3.Normalize(direction),
            SkyAmbient = sky,
            GroundAmbient = ground,
            RimColor = rim,
            FogColor = fog,
            FogStart = fogStart,
            FogEnd = fogEnd,
            Mist = mist,
            Tint = tint,
            Saturation = saturation,
            Contrast = contrast
        };

        return region switch
        {
            WorldRegion.Ashehaven => Make(new(1.05f, 0.86f, 0.62f), new(-0.55f, -0.75f, -0.35f), new(0.42f, 0.46f, 0.64f), new(0.26f, 0.21f, 0.20f), new(0.35f, 0.45f, 0.75f), new(0.10f, 0.10f, 0.17f), 34f, 84f, 0.05f, new(1.02f, 1f, 0.98f), 1.08f, 1.05f),
            WorldRegion.WhisperingWoods => Make(new(0.55f, 0.82f, 0.62f), new(-0.4f, -0.8f, -0.45f), new(0.30f, 0.46f, 0.48f), new(0.16f, 0.20f, 0.14f), new(0.30f, 0.65f, 0.50f), new(0.06f, 0.13f, 0.11f), 28f, 70f, 0.32f, new(0.95f, 1.03f, 0.98f), 1.05f, 1.06f),
            WorldRegion.SunkenGraveyard => Make(new(0.56f, 0.66f, 0.95f), new(0.45f, -0.72f, -0.4f), new(0.32f, 0.36f, 0.56f), new(0.16f, 0.16f, 0.22f), new(0.45f, 0.55f, 0.95f), new(0.09f, 0.10f, 0.18f), 27f, 68f, 0.48f, new(0.96f, 0.98f, 1.05f), 0.86f, 1.07f),
            WorldRegion.RuinedCathedral => Make(new(0.85f, 0.50f, 0.52f), new(-0.3f, -0.72f, -0.6f), new(0.34f, 0.30f, 0.48f), new(0.22f, 0.13f, 0.14f), new(0.75f, 0.35f, 0.40f), new(0.12f, 0.06f, 0.11f), 32f, 80f, 0.2f, new(1.04f, 0.97f, 1f), 1.02f, 1.1f),
            WorldRegion.FrostfellReach => Make(new(0.55f, 0.66f, 0.92f), new(-0.6f, -0.62f, -0.3f), new(0.32f, 0.42f, 0.62f), new(0.24f, 0.28f, 0.40f), new(0.55f, 0.85f, 1.1f), new(0.22f, 0.29f, 0.42f), 30f, 72f, 0.3f, new(0.95f, 1f, 1.07f), 0.92f, 1.06f),
            WorldRegion.CinderWastes => Make(new(1.10f, 0.56f, 0.30f), new(0.35f, -0.66f, -0.55f), new(0.36f, 0.24f, 0.28f), new(0.40f, 0.16f, 0.08f), new(1.0f, 0.42f, 0.16f), new(0.17f, 0.06f, 0.05f), 30f, 74f, 0.22f, new(1.07f, 0.97f, 0.92f), 1.14f, 1.1f),
            WorldRegion.DrownedFen => Make(new(0.56f, 0.70f, 0.60f), new(-0.2f, -0.85f, 0.3f), new(0.30f, 0.40f, 0.42f), new(0.14f, 0.18f, 0.12f), new(0.45f, 0.85f, 0.45f), new(0.08f, 0.12f, 0.10f), 24f, 62f, 0.55f, new(0.96f, 1.03f, 0.95f), 0.95f, 1.05f),
            WorldRegion.CinderThrone => Make(new(1.0f, 0.42f, 0.30f), new(-0.25f, -0.7f, -0.6f), new(0.30f, 0.20f, 0.36f), new(0.42f, 0.12f, 0.08f), new(1.0f, 0.3f, 0.2f), new(0.13f, 0.03f, 0.07f), 32f, 80f, 0.25f, new(1.08f, 0.94f, 0.96f), 1.18f, 1.14f),
            _ => Make(new(0.92f, 0.70f, 0.55f), new(-0.55f, -0.7f, -0.42f), new(0.36f, 0.38f, 0.52f), new(0.22f, 0.17f, 0.16f), new(0.45f, 0.45f, 0.70f), new(0.12f, 0.10f, 0.14f), 30f, 76f, 0.28f, new(1f, 0.99f, 0.98f), 0.95f, 1.07f)
        };
    }

    private void UpdateAtmosphere(ArenaMap map, Vector3 focus)
    {
        var target = AtmosphereFor(map.GetRegionAt(focus));
        if (!_atmosphereReady || _dt <= 0f)
        {
            _atmosphere = target;
            _atmosphereReady = true;
            return;
        }
        _atmosphere = Atmosphere.Lerp(_atmosphere, target, 1f - MathF.Exp(-1.8f * _dt));
    }

    private void CollectLights(ArenaMap map, CombatSystem combat, Vector3 focus, float totalTime)
    {
        _pipeline.ClearLights();
        var p = combat.Player;
        _pipeline.AddLight(p.Position + new Vector3(0f, 2.6f, 0.6f), new Color(255, 214, 170), 8.5f, 0.55f);
        if (p.WrathTimer > 0f) _pipeline.AddLight(p.Position + Vector3.Up * 2f, new Color(255, 110, 30), 16f, 2.4f);
        if (p.AegisTimer > 0f) _pipeline.AddLight(p.Position + Vector3.Up * 1.5f, new Color(255, 200, 100), 8f, 1.3f);

        foreach (var b in map.Braziers)
        {
            float seed = b.Position.X * 0.73f + b.Position.Z * 1.19f;
            float flicker = 1f + MathF.Sin(totalTime * 11f + seed) * 0.09f + MathF.Sin(totalTime * 23f + seed * 2f) * 0.05f;
            _pipeline.AddLight(b.Position + Vector3.Up * 2.3f, new Color(255, 138, 54), 10.5f * flicker, 1.55f * flicker);
        }

        foreach (var pool in map.Pools)
        {
            if (pool.Kind == LiquidKind.Ice) continue;
            var color = pool.Kind == LiquidKind.Lava ? new Color(255, 84, 16) : new Color(80, 200, 60);
            _pipeline.AddLight(pool.Center + Vector3.Up * 1.4f, color, pool.Radius * 2.2f, pool.Kind == LiquidKind.Lava ? 1.3f : 0.5f);
        }

        foreach (var s in map.Scenery)
        {
            if (s.Kind == SceneryKind.IceCrystal) _pipeline.AddLight(s.Position + Vector3.Up * 1.6f, new Color(90, 190, 255), 5f * s.Scale, 0.6f);
            else if (s.Kind == SceneryKind.Mushroom && s.Scale > 1.15f) _pipeline.AddLight(s.Position + Vector3.Up * 2f, MushroomColor(s), 5.5f * s.Scale, 0.8f);
        }

        foreach (var proj in combat.Projectiles)
        {
            if (!proj.IsArrow) _pipeline.AddLight(proj.Position, proj.Color, 5.5f, 1.2f);
        }
        foreach (var m in combat.Meteors) _pipeline.AddLight(m.CurrentPosition, new Color(255, 130, 40), 13f, 2.2f);
        foreach (var drop in combat.LootDrops)
        {
            if (drop.Item.Rarity >= ItemRarity.Rare) _pipeline.AddLight(drop.Position + Vector3.Up, drop.Item.RarityColor, 5f, 0.9f);
        }
        foreach (var e in combat.Enemies)
        {
            if (!e.IsDead && e.Kind.IsBoss()) _pipeline.AddLight(e.Position + Vector3.Up * 3f * e.Scale * 0.6f, new Color(DeathGlow(e.Kind)), 11f, 1.1f);
        }
        foreach (var f in _flashes)
        {
            float fade = 1f - f.Age / f.Duration;
            _pipeline.AddLight(f.Position, f.Color, f.Radius, 1.4f * fade * fade);
        }
    }

    // ------------------------------------------------------------------ events

    private void ConsumeEvents(CombatSystem combat)
    {
        foreach (var fx in combat.Events)
        {
            switch (fx.Kind)
            {
                case FxKind.Shockwave:
                    _pipeline.AddShockwave(fx.Position, fx.Scale * 0.55f);
                    _bursts.Add((fx.Position, fx.Color, fx.Scale * 130f, 0f, FxKind.Shockwave));
                    break;
                case FxKind.Scorch:
                    if (_scorches.Count >= 48) _scorches.RemoveAt(0);
                    _scorches.Add((fx.Position, fx.Color, fx.Scale, 0f, (float)_fxRng.NextDouble() * MathHelper.TwoPi));
                    break;
                case FxKind.Flash:
                    _flashes.Add((fx.Position, fx.Color, fx.Scale, 0f, 0.42f));
                    if (fx.Scale > 15f)
                    {
                        _flashAmount = MathF.Max(_flashAmount, MathF.Min(1f, fx.Scale / 28f));
                        _flashColor = fx.Color;
                    }
                    break;
                case FxKind.Bolt:
                    _bolts.Add((fx.Position, fx.Target, fx.Color, 0f));
                    break;
                default:
                    _bursts.Add((fx.Position, fx.Color, fx.Scale, 0f, fx.Kind));
                    break;
            }
        }
        combat.Events.Clear();
    }

    private void AdvanceEffects()
    {
        for (int i = _flashes.Count - 1; i >= 0; i--)
        {
            var f = _flashes[i];
            f.Age += _dt;
            if (f.Age >= f.Duration) _flashes.RemoveAt(i);
            else _flashes[i] = f;
        }
        for (int i = _bolts.Count - 1; i >= 0; i--)
        {
            var b = _bolts[i];
            b.Age += _dt;
            if (b.Age >= 0.28f) _bolts.RemoveAt(i);
            else _bolts[i] = b;
        }
        for (int i = _scorches.Count - 1; i >= 0; i--)
        {
            var s = _scorches[i];
            s.Age += _dt;
            if (s.Age >= 14f) _scorches.RemoveAt(i);
            else _scorches[i] = s;
        }
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            var b = _bursts[i];
            b.Age += _dt;
            if (b.Age >= (b.Kind == FxKind.Shockwave ? 0.55f : 0.9f)) _bursts.RemoveAt(i);
            else _bursts[i] = b;
        }
        _pipeline.Update(_dt);
        _flashAmount = MathF.Max(0f, _flashAmount - _dt * 2.6f);
        _lightning = MathF.Max(0f, _lightning - _dt * 3.5f);
    }

    private float Rand(float min, float max) => min + (float)_fxRng.NextDouble() * (max - min);

    private void DrawBolt(Vector3 from, Vector3 to, Color color, float width)
    {
        const int segments = 9;
        Vector3 previous = from;
        for (int i = 1; i <= segments; i++)
        {
            Vector3 next = Vector3.Lerp(from, to, i / (float)segments);
            if (i < segments) next += new Vector3(Rand(-0.45f, 0.45f), Rand(-0.35f, 0.35f), Rand(-0.45f, 0.45f));
            _vfx.Segment(VfxSprite.Bolt, previous, next, width * 3f, color * 0.55f, color * 0.55f);
            _vfx.Segment(VfxSprite.Bolt, previous, next, width, Color.White, Color.White);
            if (i == 4) _vfx.Segment(VfxSprite.Bolt, previous, previous + new Vector3(Rand(-1.6f, 1.6f), Rand(-1f, 0.4f), Rand(-1.6f, 1.6f)), width * 1.4f, color, color * 0f);
            previous = next;
        }
    }

    private void DrawEventEffects(float totalTime)
    {
        foreach (var s in _scorches)
        {
            float fade = Math.Clamp((14f - s.Age) / 4f, 0f, 1f);
            Vector3 ground = s.Position + Vector3.Up * 0.05f;
            _vfx.Ground(VfxSprite.Smoke, ground, s.Radius, new Color(8, 6, 8) * 1f, s.Rotation, additive: false);
            float heat = MathF.Max(0f, 1f - s.Age / 3f);
            if (heat > 0f) _vfx.Ground(VfxSprite.Smoke, ground + Vector3.Up * 0.01f, s.Radius * 0.75f, new Color(s.Color.R, s.Color.G, s.Color.B, (byte)(130 * heat * fade)), s.Rotation + 1f);
        }

        foreach (var b in _bolts)
        {
            float fade = 1f - b.Age / 0.28f;
            DrawBolt(b.From, b.To, new Color(b.Color.R, b.Color.G, b.Color.B, (byte)(255 * fade)), 0.26f * (0.4f + fade));
        }

        foreach (var b in _bursts)
        {
            if (b.Kind == FxKind.Shockwave)
            {
                float t = b.Age / 0.55f;
                var color = new Color(b.Color.R, b.Color.G, b.Color.B, (byte)(190 * (1f - t)));
                _vfx.Ground(VfxSprite.Ring, b.Position with { Y = MathF.Max(0.1f, b.Position.Y - 0.8f) }, 0.6f + b.Scale * MathF.Sqrt(t), color);
                continue;
            }

            float life = b.Age / 0.9f;
            byte alpha = (byte)(230 * (1f - life));
            var glow = new Color(b.Color.R, b.Color.G, b.Color.B, alpha);
            _vfx.Billboard(VfxSprite.Glow, b.Position, b.Scale * (1.2f + life * 2.4f), new Color(b.Color.R, b.Color.G, b.Color.B, (byte)(alpha / 2)));
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + b.Position.X;
                var offset = new Vector3(MathF.Cos(a) * (0.3f + life), life * (1.2f + i % 3 * 0.8f), MathF.Sin(a) * (0.3f + life)) * b.Scale;
                if (b.Kind == FxKind.Death)
                {
                    _vfx.Billboard(VfxSprite.Smoke, b.Position + offset * 0.7f, b.Scale * (0.8f + life), new Color((byte)20, (byte)16, (byte)22, (byte)(alpha * 0.6f)), a + life, additive: false);
                }
                _vfx.Billboard(VfxSprite.Spark, b.Position + offset, 0.35f * b.Scale, glow, a);
            }
            if (b.Kind == FxKind.Death)
            {
                // Departing soul.
                Vector3 soul = b.Position + new Vector3(MathF.Sin(b.Age * 9f) * 0.25f, b.Age * 3.2f, 0f);
                _vfx.Billboard(VfxSprite.Glow, soul, 0.7f * b.Scale, glow);
                _vfx.Segment(VfxSprite.Streak, soul, soul - Vector3.Up * 1.1f, 0.22f * b.Scale, glow, glow * 0f);
            }
        }
    }

    // ------------------------------------------------------------------ combat effects

    private void DrawMeteor(Vector3 position, float totalTime, float scale)
    {
        Matrix world = Matrix.CreateScale(1.85f * scale)
            * Matrix.CreateRotationX(totalTime * 4f)
            * Matrix.CreateRotationY(totalTime * 3.2f)
            * Matrix.CreateTranslation(position);
        DrawLit(_sphereMesh, world, _magmaSkinTex, new Color(255, 138, 52), new Vector3(1.8f, 0.75f, 0.2f), 20f);
    }

    private void DrawMeteors(CombatSystem combat, float totalTime)
    {
        foreach (var m in combat.Meteors) DrawMeteor(m.CurrentPosition, totalTime, 1f);
        foreach (var z in combat.Telegraphs)
        {
            if (!z.Meteor) continue;
            float t = Math.Clamp(z.Elapsed / z.Duration, 0f, 1f);
            DrawMeteor(Vector3.Lerp(z.Position + new Vector3(3f, 24f, -4f), z.Position, t * t * t), totalTime, 0.8f);
        }
    }

    private void DrawTelegraphs(CombatSystem combat, ArenaMap map, float totalTime)
    {
        foreach (var z in combat.Telegraphs)
        {
            float progress = Math.Clamp(z.Elapsed / z.Duration, 0f, 1f);
            var position = new Vector3(z.Position.X, map.GetGroundHeight(z.Position.X, z.Position.Z) + 0.09f, z.Position.Z);
            var color = new Color(z.Color.R, z.Color.G, z.Color.B, (byte)155);
            _vfx.Ground(VfxSprite.Rune, position, z.Radius, color, totalTime * (z.FromPlayer ? 1.8f : -1.4f));
            _vfx.Ground(VfxSprite.Ring, position, z.Radius * 1.04f, color);
            _vfx.Ground(VfxSprite.Glow, position, z.Radius * (0.25f + progress * 1.1f), new Color(z.Color.R, z.Color.G, z.Color.B, (byte)(35 + 75 * progress)));
        }

        foreach (var h in combat.Hazards)
        {
            float fade = MathF.Min(1f, MathF.Min(h.Remaining, (h.Duration - h.Remaining) * 4f + 0.3f));
            var position = h.Position + Vector3.Up * 0.08f;
            _vfx.Ground(VfxSprite.Smoke, position, h.Radius * 1.25f, new Color((byte)40, (byte)110, (byte)20, (byte)(190 * fade)), totalTime * 0.6f, additive: false);
            _vfx.Ground(VfxSprite.Ring, position, h.Radius, new Color(h.Color.R, h.Color.G, h.Color.B, (byte)(150 * fade)));
            for (int i = 0; i < 6; i++)
            {
                float cycle = (totalTime * (0.6f + i * 0.07f) + i * 0.37f) % 1f;
                float a = i * 2.4f + h.Position.X;
                var bubble = position + new Vector3(MathF.Cos(a) * h.Radius * 0.7f, cycle * 1.3f, MathF.Sin(a) * h.Radius * 0.7f);
                _vfx.Billboard(VfxSprite.Glow, bubble, 0.35f * (1f - cycle), new Color(h.Color.R, h.Color.G, h.Color.B, (byte)(220 * fade)));
            }
        }

        foreach (var ripple in combat.ClickRipples)
        {
            float t = ripple.Elapsed / ripple.Duration;
            _vfx.Ground(VfxSprite.Ring, ripple.Position, MathHelper.Lerp(0.25f, 1.35f, t), new Color(ripple.Color.R, ripple.Color.G, ripple.Color.B, (byte)(220 * (1f - t))));
        }
    }

    private void DrawCombatEffects(CombatSystem combat, float totalTime)
    {
        foreach (var slash in combat.SlashArcs)
        {
            float t = slash.Elapsed / slash.Duration;
            const int steps = 14;
            float sweep = MathHelper.ToRadians(160f);
            float head = slash.Yaw - sweep * 0.5f + sweep * MathF.Min(1f, t * 1.6f);
            for (int i = 0; i < steps; i++)
            {
                float a0 = head - sweep * 0.8f * i / steps;
                float a1 = head - sweep * 0.8f * (i + 1) / steps;
                float f0 = (1f - i / (float)steps) * (1f - t);
                float f1 = (1f - (i + 1) / (float)steps) * (1f - t);
                Vector3 d0 = new(MathF.Sin(a0), 0f, MathF.Cos(a0));
                Vector3 d1 = new(MathF.Sin(a1), 0f, MathF.Cos(a1));
                var c0 = new Color(slash.Color.R, slash.Color.G, slash.Color.B, (byte)(240 * f0));
                var c1 = new Color(slash.Color.R, slash.Color.G, slash.Color.B, (byte)(240 * f1));
                _vfx.Quad(VfxSprite.Streak,
                    slash.Position + d0 * slash.Scale * 0.5f, slash.Position + d0 * slash.Scale * 1.1f,
                    slash.Position + d1 * slash.Scale * 0.5f, slash.Position + d1 * slash.Scale * 1.1f, c0, c1);
            }
        }

        foreach (var nova in combat.FrostRings)
        {
            float t = nova.Elapsed / nova.Duration;
            float r = MathHelper.Lerp(0.8f, nova.MaxRadius, 1f - MathF.Pow(1f - t, 2f));
            var color = new Color((byte)115, (byte)220, (byte)255, (byte)(235 * (1f - t)));
            _vfx.Ground(VfxSprite.Ring, nova.Position, r, color);
            _vfx.Ground(VfxSprite.Rune, nova.Position + Vector3.Up * 0.02f, r * 0.8f, color, t * 2f);
            for (int i = 0; i < 22; i++)
            {
                float a = i / 22f * MathHelper.TwoPi + t * 0.5f;
                Vector3 root = nova.Position + new Vector3(MathF.Cos(a) * r * 0.9f, 0f, MathF.Sin(a) * r * 0.9f);
                Vector3 tip = root + new Vector3(MathF.Cos(a) * 0.5f, 1.4f * (1f - t) * (i % 2 == 0 ? 1f : 0.6f), MathF.Sin(a) * 0.5f);
                _vfx.Segment(VfxSprite.Streak, root, tip, 0.34f, color, color * 0.3f);
                _vfx.Billboard(VfxSprite.Flake, tip, 0.22f, color, a);
            }
        }

        foreach (var proj in combat.Projectiles)
        {
            Vector3 heading = Vector3.Normalize(proj.Velocity);
            if (proj.IsArrow)
            {
                _vfx.Segment(VfxSprite.Streak, proj.Position + heading * 0.5f, proj.Position - heading * 1.1f, 0.2f, proj.Color, proj.Color * 0.2f);
                continue;
            }
            float pulse = 0.85f + MathF.Sin(totalTime * 18f + proj.Position.X) * 0.15f;
            _vfx.Billboard(VfxSprite.Glow, proj.Position, 1.9f * pulse, proj.Color);
            _vfx.Billboard(VfxSprite.Spark, proj.Position, 0.95f, Color.White, totalTime * 6f);
            _vfx.Segment(VfxSprite.Streak, proj.Position, proj.Position - heading * 2.1f, 0.6f, proj.Color, proj.Color * 0f);
        }

        foreach (var m in combat.Meteors)
        {
            Vector3 back = Vector3.Normalize(new Vector3(-5f, 22f, -4f));
            _vfx.Billboard(VfxSprite.Glow, m.CurrentPosition, 6f, new Color((byte)255, (byte)120, (byte)30, (byte)220));
            _vfx.Segment(VfxSprite.Streak, m.CurrentPosition, m.CurrentPosition + back * 9f, 2.2f, new Color(255, 150, 50), Color.Transparent);
        }

        var p = combat.Player;
        if (p.AegisTimer > 0f)
        {
            float fade = MathF.Min(1f, p.AegisTimer);
            var gold = new Color((byte)255, (byte)200, (byte)100, (byte)(130 * fade));
            _vfx.Billboard(VfxSprite.Ring, p.Position + Vector3.Up * 1.1f, 3.1f, gold);
            _vfx.Ground(VfxSprite.Rune, p.Position + Vector3.Up * 0.1f, 1.7f, gold, totalTime * 2f);
            for (int i = 0; i < 5; i++)
            {
                float a = totalTime * 3.4f + i * MathHelper.TwoPi / 5f;
                var orb = p.Position + new Vector3(MathF.Cos(a) * 1.3f, 1.1f + MathF.Sin(a * 2f) * 0.35f, MathF.Sin(a) * 1.3f);
                _vfx.Billboard(VfxSprite.Glow, orb, 0.6f, new Color(255, 215, 130));
            }
        }

        if (p.WrathTimer > 0f)
        {
            for (int i = 0; i < 16; i++)
            {
                float cycle = (totalTime * 1.6f + i / 16f) % 1f;
                float a = i * 2.39f + totalTime * 2f;
                var flame = p.Position + new Vector3(MathF.Cos(a) * (0.6f + cycle), cycle * 4f, MathF.Sin(a) * (0.6f + cycle));
                _vfx.Billboard(VfxSprite.Glow, flame, 1.1f * (1f - cycle), new Color(255, 120, 30));
            }
            _vfx.Ground(VfxSprite.Rune, p.Position + Vector3.Up * 0.12f, 4.5f, new Color((byte)255, (byte)100, (byte)30, (byte)190), totalTime * 3f);
        }

        if (p.DashTimer > 0f)
        {
            Vector3 chest = p.Position + Vector3.Up * 1.1f;
            _vfx.Segment(VfxSprite.Streak, chest, chest - p.DashDirection * 4.5f, 1.5f, new Color(130, 190, 255), Color.Transparent);
        }
    }

    private void DrawWeaponTrail(CombatSystem combat, float totalTime)
    {
        var p = combat.Player;
        if (p.SwingTimer > 0f || p.IsWhirlwinding)
        {
            _trail.Add((_bladeBase, _bladeTip, totalTime));
        }
        _trail.RemoveAll(sample => totalTime - sample.Time > 0.17f);
        if (_trail.Count < 2) return;

        Color glow = p.WrathTimer > 0f ? new Color(255, 130, 40) : p.IsCleaveSwing ? new Color(255, 140, 60) : combat.GetWeaponGlowColor();
        for (int i = 1; i < _trail.Count; i++)
        {
            var a = _trail[i - 1];
            var b = _trail[i];
            if (Vector3.DistanceSquared(a.Tip, b.Tip) > 16f) continue;
            float fa = 1f - (totalTime - a.Time) / 0.17f;
            float fb = 1f - (totalTime - b.Time) / 0.17f;
            _vfx.Quad(VfxSprite.Streak, a.Base, a.Tip, b.Base, b.Tip,
                new Color(glow.R, glow.G, glow.B, (byte)(230 * Math.Clamp(fa, 0f, 1f))),
                new Color(glow.R, glow.G, glow.B, (byte)(230 * Math.Clamp(fb, 0f, 1f))));
        }
    }

    private void DrawParticles(CombatSystem combat, Vector3 focus)
    {
        foreach (var pt in combat.Particles)
        {
            if (!IsVisible(pt.Position, focus, 50f)) continue;
            float life = 1f - Math.Clamp(pt.Age / pt.Lifetime, 0f, 1f);
            float scale = pt.Size * (0.5f + life * 0.9f);
            var color = new Color(pt.Color.R, pt.Color.G, pt.Color.B, (byte)(245 * MathF.Min(1f, life * 1.6f)));
            if (pt.Additive)
            {
                if (pt.Velocity.LengthSquared() > 14f)
                {
                    _vfx.Segment(VfxSprite.Streak, pt.Position, pt.Position - pt.Velocity * 0.07f, scale * 0.9f, color, color * 0.1f);
                }
                _vfx.Billboard(VfxSprite.Glow, pt.Position, scale * 2.6f, color);
            }
            else
            {
                _vfx.Billboard(VfxSprite.Flake, pt.Position, scale * 1.4f, color, 0f, additive: false);
            }
        }
    }

    // ------------------------------------------------------------------ weather and ambience

    private void DrawAmbience(ArenaMap map, Vector3 focus, float totalTime)
    {
        WorldRegion region = map.GetRegionAt(focus);

        static float Wrap(float v, float span) => v - MathF.Floor(v / span) * span;

        // Flakes live in a box that wraps around the camera, so no simulation state is needed.
        void Field(int count, float height, Vector3 velocity, float sway, Action<Vector3, int> draw)
        {
            const float span = 36f;
            for (int i = 0; i < count; i++)
            {
                float hx = i * 0.618034f % 1f, hy = i * 0.754877f % 1f, hz = i * 0.569840f % 1f;
                float x = hx * span + velocity.X * totalTime + MathF.Sin(totalTime * 0.9f + i) * sway;
                float y = hy * height + velocity.Y * totalTime;
                float z = hz * span + velocity.Z * totalTime + MathF.Cos(totalTime * 0.7f + i * 1.7f) * sway;
                var position = new Vector3(
                    focus.X - span * 0.5f + Wrap(x - focus.X, span),
                    Wrap(y, height),
                    focus.Z - span * 0.5f + Wrap(z - focus.Z, span));
                draw(position, i);
            }
        }

        switch (region)
        {
            case WorldRegion.FrostfellReach:
                Field(520, 11f, new Vector3(1.6f, -2.2f, 0.7f), 0.7f, (p, i) =>
                    _vfx.Billboard(VfxSprite.Flake, p, 0.07f + i % 5 * 0.028f, new Color(232, 242, 255), 0f, additive: false));
                break;

            case WorldRegion.CinderWastes:
            case WorldRegion.CinderThrone:
                Field(230, 9f, new Vector3(0.6f, 1.5f, 0.2f), 0.9f, (p, i) =>
                    _vfx.Billboard(VfxSprite.Glow, p, 0.1f + i % 4 * 0.05f, i % 3 == 0 ? new Color(255, 205, 80) : new Color(255, 95, 30)));
                Field(160, 10f, new Vector3(-0.8f, -0.7f, 0.3f), 0.5f, (p, i) =>
                    _vfx.Billboard(VfxSprite.Flake, p, 0.09f, new Color((byte)60, (byte)52, (byte)52, (byte)220), 0f, additive: false));
                break;

            case WorldRegion.DrownedFen:
                Field(560, 14f, new Vector3(-1.4f, -17f, 0f), 0f, (p, i) =>
                    _vfx.Segment(VfxSprite.Streak, p, p + new Vector3(0.07f, 0.8f, 0f), 0.035f, new Color((byte)150, (byte)180, (byte)200, (byte)140), Color.Transparent, additive: false));
                _lightningTimer -= _dt;
                if (_lightningTimer <= 0f)
                {
                    _lightningTimer = Rand(5f, 13f);
                    _lightning = 1f;
                }
                break;

            case WorldRegion.WhisperingWoods:
            case WorldRegion.Ashehaven:
                Field(region == WorldRegion.Ashehaven ? 40 : 90, 4.5f, new Vector3(0.2f, 0.12f, -0.15f), 1.6f, (p, i) =>
                {
                    float blink = MathF.Max(0f, MathF.Sin(totalTime * 2.2f + i * 2.7f));
                    var color = region == WorldRegion.Ashehaven ? new Color(255, 190, 90) : new Color(170, 255, 120);
                    _vfx.Billboard(VfxSprite.Glow, p + Vector3.Up * 0.3f, 0.22f, new Color(color.R, color.G, color.B, (byte)(230 * blink)));
                });
                break;

            default:
                Field(190, 8f, new Vector3(0.9f, -0.6f, 0.4f), 0.8f, (p, i) =>
                    _vfx.Billboard(VfxSprite.Flake, p, 0.07f + i % 3 * 0.02f, new Color((byte)150, (byte)140, (byte)138, (byte)170), 0f, additive: false));
                break;
        }

        // Low drifting mist banks.
        if (region is WorldRegion.SunkenGraveyard or WorldRegion.DrownedFen or WorldRegion.WhisperingWoods or WorldRegion.FrostfellReach)
        {
            var mist = region switch
            {
                WorldRegion.DrownedFen => new Color((byte)110, (byte)140, (byte)100, (byte)34),
                WorldRegion.FrostfellReach => new Color((byte)170, (byte)195, (byte)230, (byte)28),
                WorldRegion.WhisperingWoods => new Color((byte)90, (byte)130, (byte)110, (byte)26),
                _ => new Color((byte)120, (byte)130, (byte)180, (byte)36)
            };
            Field(46, 1f, new Vector3(0.5f, 0f, 0.2f), 1.2f, (p, i) =>
                _vfx.Billboard(VfxSprite.Smoke, p with { Y = 0.5f + i % 4 * 0.22f }, 5f + i % 5, mist, i * 1.3f + totalTime * 0.05f, additive: false));
        }

        foreach (var pool in map.Pools)
        {
            if (pool.Kind != LiquidKind.Lava || !IsVisible(pool.Center, focus, 34f)) continue;
            for (int i = 0; i < 5; i++)
            {
                float cycle = (totalTime * (0.3f + i * 0.05f) + i * 0.31f + pool.Center.X) % 1f;
                if (cycle < 0f) cycle += 1f;
                float a = i * 2.4f + pool.Center.Z;
                var p = pool.Center + new Vector3(MathF.Cos(a) * pool.Radius * 0.6f, cycle * 2.4f, MathF.Sin(a) * pool.Radius * 0.6f);
                _vfx.Billboard(VfxSprite.Glow, p, 0.3f * (1f - cycle), new Color(255, 150, 40));
            }
        }
    }

    // ------------------------------------------------------------------ realms

    private MeshData CreateRaggedPatch(float halfX, float halfZ, int seed, float tile)
    {
        const int points = 96;
        var rng = new Random(seed);
        var vertices = new VertexPositionNormalTexture[points + 1];
        var indices = new int[points * 3];
        vertices[0] = new VertexPositionNormalTexture(Vector3.Zero, Vector3.Up, Vector2.Zero);
        float wobble = 0f;
        for (int i = 0; i < points; i++)
        {
            float a = i / (float)points * MathHelper.TwoPi;
            wobble = wobble * 0.6f + ((float)rng.NextDouble() - 0.5f) * 0.09f;
            // A rounded rectangle with a torn edge.
            float cx = MathF.Cos(a), cz = MathF.Sin(a);
            float reach = MathF.Pow(MathF.Pow(MathF.Abs(cx), 6f) + MathF.Pow(MathF.Abs(cz), 6f), -1f / 6f);
            var position = new Vector3(cx * halfX * reach * (1f + wobble), 0f, cz * halfZ * reach * (1f + wobble));
            vertices[i + 1] = new VertexPositionNormalTexture(position, Vector3.Up, new Vector2(position.X / tile, position.Z / tile));
            indices[i * 3] = 0;
            indices[i * 3 + 1] = i + 1;
            indices[i * 3 + 2] = (i + 1) % points + 1;
        }
        return new MeshData(_device, vertices, indices);
    }

    private Texture2D CreateNoiseTexture(Color dark, Color light, int seed, Color? vein = null)
    {
        const int size = 256;
        var data = new Color[size * size];

        float Noise(float x, float y, int period)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float H(int a, int b)
            {
                int n = ((a % period + period) % period) * 374761393 + ((b % period + period) % period) * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
            return MathHelper.Lerp(MathHelper.Lerp(H(ix, iy), H(ix + 1, iy), fx), MathHelper.Lerp(H(ix, iy + 1), H(ix + 1, iy + 1), fx), fy);
        }

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float n = Noise(u * 5, v * 5, 5) * 0.55f + Noise(u * 17, v * 17, 17) * 0.3f + Noise(u * 64, v * 64, 64) * 0.15f;
                Color color = Color.Lerp(dark, light, Math.Clamp((n - 0.25f) * 1.9f, 0f, 1f));
                if (vein is Color glow)
                {
                    float crack = CellEdge(u * 8f, v * 8f, 8, seed);
                    float patch = Math.Clamp((Noise(u * 4, v * 4, 4) - 0.42f) * 3f, 0f, 1f);
                    if (crack < 0.07f) color = Color.Lerp(color, glow, (1f - crack / 0.07f) * patch * 0.85f);
                }
                data[y * size + x] = color;
            }
        }
        var texture = new Texture2D(_device, size, size, false, SurfaceFormat.Color);
        texture.SetData(data);
        return texture;
    }

    // Distance to the boundary between tiling Voronoi cells: the shape of cooled, cracked crust.
    private static float CellEdge(float x, float y, int period, int seed)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float first = 9f, second = 9f;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = ix + dx, cy = iy + dy;
                var rng = new Random(((cx + period) % period) * 97 + ((cy + period) % period) * 331 + seed);
                float px = cx + 0.15f + rng.NextSingle() * 0.7f - x;
                float py = cy + 0.15f + rng.NextSingle() * 0.7f - y;
                float d = MathF.Sqrt(px * px + py * py);
                if (d < first) (first, second) = (d, first);
                else if (d < second) second = d;
            }
        }
        return second - first;
    }

    private MeshData CreateDisc(int points)
    {
        var vertices = new VertexPositionNormalTexture[points + 1];
        var indices = new int[points * 3];
        vertices[0] = new VertexPositionNormalTexture(Vector3.Zero, Vector3.Up, new Vector2(0.5f));
        for (int i = 0; i < points; i++)
        {
            float a = i / (float)points * MathHelper.TwoPi;
            var position = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a));
            vertices[i + 1] = new VertexPositionNormalTexture(position, Vector3.Up, new Vector2(0.5f + position.X * 0.485f, 0.5f + position.Z * 0.485f));
            indices[i * 3] = 0;
            indices[i * 3 + 1] = i + 1;
            indices[i * 3 + 2] = (i + 1) % points + 1;
        }
        return new MeshData(_device, vertices, indices);
    }

    private void DrawRealmGround(Vector3 focus)
    {
        if (_pipeline.IsShadowPass) return;
        void Patch(MeshData mesh, Vector3 center, Texture2D texture, Color tint, float spec, float y)
        {
            if (!IsVisible(center, focus, 150f)) return;
            DrawLit(mesh, Matrix.CreateTranslation(center.X, y, center.Z), texture, tint, specularPower: spec);
        }

        Patch(_frostGround, new Vector3(-111f, 0f, -114f), _snowTex, new Color(162, 176, 204), 36f, 0.008f);
        Patch(_cinderGround, new Vector3(111f, 0f, -114f), _ashTex, Color.White, 20f, 0.008f);
        Patch(_fenGround, new Vector3(0f, 0f, 112f), _mudTex, new Color(220, 228, 210), 40f, 0.008f);
        Patch(_throneGround, GameConfig.ThroneCenter, _ashTex, new Color(255, 214, 205), 40f, 0.012f);
    }

    private void DrawPools(ArenaMap map, Vector3 focus, float totalTime)
    {
        foreach (var pool in map.Pools)
        {
            if (!IsVisible(pool.Center, focus, 50f)) continue;
            (Color deep, Color crest, float noise, float glow) = pool.Kind switch
            {
                LiquidKind.Lava => (new Color(120, 16, 4), new Color(255, 148, 30), 0.34f, 1.2f),
                LiquidKind.Swamp => (new Color(8, 26, 14), new Color(62, 128, 48), 0.42f, 0.35f),
                _ => (new Color(76, 120, 162), new Color(196, 232, 250), 0.5f, 0.22f)
            };
            float time = pool.Kind == LiquidKind.Ice ? 0f : totalTime;
            _pipeline.DrawLiquid(_quadDiscMesh,
                Matrix.CreateScale(pool.Radius * 1.12f, 1f, pool.Radius * 1.12f) * Matrix.CreateTranslation(pool.Center.X, 0.035f, pool.Center.Z),
                deep, crest, time, noise, glow, 1f);
        }
    }

    private static Color MushroomColor(SceneryProp s) => ((int)(s.Yaw * 10f) % 3) switch
    {
        0 => new Color(80, 230, 200),
        1 => new Color(180, 110, 255),
        _ => new Color(150, 230, 80)
    };

    private void DrawScenery(ArenaMap map, Vector3 focus, float totalTime)
    {
        foreach (var s in map.Scenery)
        {
            if (!IsVisible(s.Position, focus, 46f)) continue;
            Matrix root = Matrix.CreateScale(s.Scale) * Matrix.CreateRotationY(s.Yaw) * Matrix.CreateTranslation(s.Position);
            switch (s.Kind)
            {
                case SceneryKind.IceCrystal:
                    for (int i = 0; i < 4; i++)
                    {
                        float lean = i == 0 ? 0f : 0.55f;
                        DrawLit(_crystalMesh,
                            Matrix.CreateScale(i == 0 ? 2.2f : 1.3f) * Matrix.CreateTranslation(0f, i == 0 ? 1.2f : 0.7f, 0f)
                            * Matrix.CreateRotationZ(lean) * Matrix.CreateRotationY(i * 2.1f) * root,
                            _whiteTex, new Color(130, 200, 255), new Vector3(0.08f, 0.3f, 0.55f), 120f);
                    }
                    break;

                case SceneryKind.SnowPine:
                    DrawLit(_cylinderMesh, Matrix.CreateScale(0.45f, 2.4f, 0.45f) * Matrix.CreateTranslation(0f, 1.2f, 0f) * root, _timberTex, new Color(96, 74, 60), specularPower: 12f);
                    for (int tier = 0; tier < 3; tier++)
                    {
                        float w = 3.0f - tier * 0.65f;
                        float y = 2.5f + tier * 1.3f;
                        DrawLit(_coneMesh, Matrix.CreateScale(w, 2.2f, w) * Matrix.CreateTranslation(0f, y, 0f) * root, _clothTex, new Color(62, 94, 96), specularPower: 12f);
                        DrawLit(_coneMesh, Matrix.CreateScale(w * 0.66f, 1.35f, w * 0.66f) * Matrix.CreateTranslation(0f, y + 0.55f, 0f) * root, _snowTex, new Color(236, 244, 255), specularPower: 36f);
                    }
                    break;

                case SceneryKind.BasaltSpire:
                    for (int i = 0; i < 3; i++)
                    {
                        float height = 4.6f - i * 1.3f;
                        var offset = new Vector3(i == 0 ? 0f : MathF.Cos(i * 2.4f) * 0.75f, height * 0.5f, i == 0 ? 0f : MathF.Sin(i * 2.4f) * 0.75f);
                        DrawLit(_coneMesh, Matrix.CreateScale(1.5f, height, 1.5f) * Matrix.CreateTranslation(offset) * root, _ashTex, new Color(150, 128, 128), specularPower: 24f);
                    }
                    break;

                case SceneryKind.Obsidian:
                    DrawLit(_crystalMesh, Matrix.CreateScale(2.4f, 1.9f, 2.4f) * Matrix.CreateRotationZ(0.22f) * Matrix.CreateTranslation(0f, 0.9f, 0f) * root, _whiteTex, new Color(36, 24, 40), new Vector3(0.05f, 0.01f, 0.02f), 140f);
                    DrawLit(_crystalMesh, Matrix.CreateScale(1.3f) * Matrix.CreateRotationZ(-0.6f) * Matrix.CreateTranslation(0.6f, 0.5f, 0.2f) * root, _whiteTex, new Color(48, 30, 44), new Vector3(0.12f, 0.03f, 0.02f), 140f);
                    break;

                case SceneryKind.Mushroom:
                {
                    Color cap = MushroomColor(s);
                    float bob = 1f + MathF.Sin(totalTime * 1.6f + s.Yaw) * 0.03f;
                    DrawLit(_cylinderMesh, Matrix.CreateScale(0.34f, 1.9f, 0.34f) * Matrix.CreateTranslation(0f, 0.95f, 0f) * root, _boneTex, new Color(196, 190, 170), specularPower: 16f);
                    DrawLit(_sphereMesh, Matrix.CreateScale(1.8f * bob, 0.7f, 1.8f * bob) * Matrix.CreateTranslation(0f, 1.95f, 0f) * root, _magmaSkinTex, cap, cap.ToVector3() * 0.6f, 36f);
                    DrawLit(_sphereMesh, Matrix.CreateScale(0.7f, 0.34f, 0.7f) * Matrix.CreateTranslation(0.62f, 0.75f, 0.2f) * root, _magmaSkinTex, cap, cap.ToVector3() * 0.5f, 36f);
                    break;
                }

                case SceneryKind.Reeds:
                    for (int i = 0; i < 6; i++)
                    {
                        float sway = MathF.Sin(totalTime * 1.9f + s.Position.X + i) * 0.09f;
                        DrawLit(_coneMesh,
                            Matrix.CreateScale(0.11f, 1.3f + i % 3 * 0.35f, 0.11f) * Matrix.CreateTranslation(0f, 0.7f, 0f)
                            * Matrix.CreateRotationZ(sway + (i - 2.5f) * 0.09f) * Matrix.CreateTranslation(MathF.Cos(i * 2.2f) * 0.35f, 0f, MathF.Sin(i * 2.2f) * 0.35f) * root,
                            _clothTex, new Color(132, 142, 76), specularPower: 12f);
                    }
                    break;

                case SceneryKind.Rock:
                    DrawLit(_sphereMesh, Matrix.CreateScale(2.0f, 1.25f, 1.6f) * Matrix.CreateTranslation(0f, 0.35f, 0f) * root, _wallTex, new Color(150, 146, 158), specularPower: 14f);
                    DrawLit(_sphereMesh, Matrix.CreateScale(1.0f, 0.8f, 1.1f) * Matrix.CreateTranslation(0.8f, 0.25f, 0.5f) * root, _wallTex, new Color(128, 126, 138), specularPower: 14f);
                    break;

                case SceneryKind.BoneArch:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int rib = 0; rib < 3; rib++)
                        {
                            DrawLit(_hornMesh,
                                Matrix.CreateScale(2.6f - rib * 0.45f) * Matrix.CreateRotationY(side > 0 ? MathHelper.Pi : 0f)
                                * Matrix.CreateTranslation(side * 1.5f, 0.3f, rib * 1.1f) * root,
                                _boneTex, new Color(214, 204, 180), specularPower: 20f);
                        }
                    }
                    break;
            }
        }
    }

    private void DrawThroneWard(ArenaMap map, Vector3 focus, float totalTime)
    {
        if (!map.ThroneSealed || !IsVisible(GameConfig.ThroneCenter, focus, 70f)) return;
        // Obsidian fangs stand guard until every shard is claimed.
        for (int i = 0; i < 44; i++)
        {
            float a = i / 44f * MathHelper.TwoPi;
            var position = GameConfig.ThroneCenter + new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)) * (GameConfig.ThroneRadius + 1f);
            if (!IsVisible(position, focus, 46f)) continue;
            float rise = 1f + MathF.Sin(totalTime * 1.5f + i) * 0.08f;
            DrawLit(_crystalMesh,
                Matrix.CreateScale(2.3f, 2.6f * rise, 2.3f) * Matrix.CreateRotationY(a * 3f) * Matrix.CreateTranslation(position + Vector3.Up * 1.2f),
                _whiteTex, new Color(58, 18, 30), new Vector3(0.5f, 0.06f, 0.1f) * rise, 120f);
        }
    }

    private void DrawCape(Cape cape, Matrix upperBody, Matrix root, Vector3 anchor, float width, float length, Color color, Vector3 emissive)
    {
        if (!_pipeline.IsShadowPass) cape.Simulate(_dt, upperBody, root, anchor, width, length, _lastTime);
        _device.RasterizerState = RasterizerState.CullNone;
        DrawLit(cape.Mesh, Matrix.Identity, _clothTex, color, emissive, 12f);
        _device.RasterizerState = _pipeline.IsShadowPass ? RasterizerState.CullNone : RasterizerState.CullCounterClockwise;
    }
}
