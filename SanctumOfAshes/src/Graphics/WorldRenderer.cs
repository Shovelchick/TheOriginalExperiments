using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshes.Core;
using SanctumOfAshes.Gameplay;
using SanctumOfAshes.World;

namespace SanctumOfAshes.Graphics;

/// <summary>
/// Full 3D renderer for the gothic cathedral arena, sculpted anatomical hero and enemies,
/// flickering brazier lighting, atmospheric fog, telegraphs, spells, and Diablo-style loot beams.
/// </summary>
public sealed class WorldRenderer : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _litEffect;
    private readonly BasicEffect _unlitEffect;

    // Reusable 3D procedural meshes (architecture & VFX)
    private readonly MeshData _floorMesh;
    private readonly MeshData _townFloorMesh;
    private readonly MeshData _townPlazaMesh;
    private readonly MeshData _grassTuftMesh;
    private readonly MeshData _boxMesh;
    private readonly MeshData _cylinderMesh;
    private readonly MeshData _coneMesh;
    private readonly MeshData _sphereMesh;
    private readonly MeshData _ringMesh;
    private readonly MeshData _slashMesh;
    private readonly MeshData _crystalMesh;
    private readonly MeshData _sanctuaryDiscMesh;
    private readonly MeshData _beamCylinderMesh;
    private readonly MeshData _quadDiscMesh;
    private readonly MeshData _townWallBayMesh;
    private readonly MeshData _outerWallBayMesh;
    private readonly MeshData _wallButtressMesh;
    private readonly MeshData _stoneRoadTileMesh;
    private readonly MeshData _dirtRoadTileMesh;
    private readonly MeshData _flameQuadMesh;

    // Sculpted character & equipment meshes
    private readonly MeshData _torsoMesh;
    private readonly MeshData _cuirassMesh;
    private readonly MeshData _limbMesh;
    private readonly MeshData _robeMesh;
    private readonly MeshData _pauldronMesh;
    private readonly MeshData _layeredPauldronMesh;
    private readonly MeshData _hornMesh;
    private readonly MeshData _greatswordBladeMesh;
    private readonly MeshData _kiteShieldMesh;
    private readonly MeshData _crownMesh;
    private readonly MeshData _knightHelmMesh;
    private readonly MeshData _skullMesh;
    private readonly MeshData _cultistHoodMesh;
    private readonly MeshData _demonHeadMesh;
    private readonly MeshData _humanHeadMesh;
    private readonly MeshData _beardMesh;
    private readonly MeshData _capeSegmentMesh;
    private readonly MeshData _sabatonMesh;
    private readonly MeshData _gauntletMesh;

    // Procedural textures (always available as default / fallback)
    private readonly Texture2D _whiteTex;
    private readonly Texture2D _procFloorTex;
    private readonly Texture2D _procWildernessTex;
    private readonly Texture2D _procRoadTex;
    private readonly Texture2D _procDirtRoadTex;
    private readonly Texture2D _procTimberTex;
    private readonly Texture2D _procHouseWallTex;
    private readonly Texture2D _procRoofTex;
    private readonly Texture2D _procWindowTex;
    private readonly Texture2D _procDoorTex;
    private readonly Texture2D _procFlameTex;
    private readonly Texture2D _procFlameAltTex;
    private readonly Texture2D _procGrassGroundTex;
    private readonly Texture2D _procGrassTuftTex;
    private readonly Texture2D _procWallTex;
    private readonly Texture2D _procRuneTex;
    private readonly Texture2D _procMetalTex;
    private readonly Texture2D _procClothTex;
    private readonly Texture2D _procLeatherTex;
    private readonly Texture2D _procSkinTex;
    private readonly Texture2D _procBoneTex;
    private readonly Texture2D _procMagmaSkinTex;
    private readonly Texture2D _radialGlowTex;

    // Optional Fancy image textures loaded from Assets/Fancy/
    private readonly Texture2D? _fancyFloorTex;
    private readonly Texture2D? _fancyWildernessTex;
    private readonly Texture2D? _fancyRoadTex;
    private readonly Texture2D? _fancyDirtRoadTex;
    private readonly Texture2D? _fancyTimberTex;
    private readonly Texture2D? _fancyHouseWallTex;
    private readonly Texture2D? _fancyRoofTex;
    private readonly Texture2D? _fancyWindowTex;
    private readonly Texture2D? _fancyDoorTex;
    private readonly Texture2D? _fancyFlameTex;
    private readonly Texture2D? _fancyFlameAltTex;
    private readonly Texture2D? _fancyGrassGroundTex;
    private readonly Texture2D? _fancyGrassTuftTex;
    private readonly Texture2D? _fancyWallTex;
    private readonly Texture2D? _fancyRuneTex;
    private readonly Texture2D? _fancyMetalTex;
    private readonly Texture2D? _fancyClothTex;
    private readonly Texture2D? _fancyLeatherTex;
    private readonly Texture2D? _fancySkinTex;
    private readonly Texture2D? _fancyBoneTex;
    private readonly Texture2D? _fancyMagmaSkinTex;

    // Active texture pointers switched live between Procedural and Fancy modes
    private Texture2D _floorTex;
    private Texture2D _wildernessTex;
    private Texture2D _roadTex;
    private Texture2D _dirtRoadTex;
    private Texture2D _timberTex;
    private Texture2D _houseWallTex;
    private Texture2D _roofTex;
    private Texture2D _windowTex;
    private Texture2D _doorTex;
    private Texture2D _flameTex;
    private Texture2D _flameAltTex;
    private Texture2D _grassGroundTex;
    private Texture2D _grassTuftTex;
    private Texture2D _wallTex;
    private Texture2D _runeTex;
    private Texture2D _metalTex;
    private Texture2D _clothTex;
    private Texture2D _leatherTex;
    private Texture2D _skinTex;
    private Texture2D _boneTex;
    private Texture2D _magmaSkinTex;

    private readonly record struct TownGrassTuft(Vector3 Position, float ScaleX, float ScaleY, float Yaw, float Phase, Color Tint);
    private List<TownGrassTuft>? _townGrassTufts;

    public WorldRenderer(GraphicsDevice device)
    {
        _device = device;

        _whiteTex = ProceduralTextureFactory.CreateWhitePixel(device);
        _procFloorTex = ProceduralTextureFactory.CreateDungeonFloor(device, 512);
        _procWildernessTex = ProceduralTextureFactory.CreateWildernessFloor(device, 512);
        _procRoadTex = ProceduralTextureFactory.CreateStoneRoad(device, 512);
        _procDirtRoadTex = ProceduralTextureFactory.CreateDirtRoad(device, 512);
        _procTimberTex = ProceduralTextureFactory.CreateTimberPlanks(device, 256);
        _procHouseWallTex = ProceduralTextureFactory.CreateHouseWall(device, 512);
        _procRoofTex = ProceduralTextureFactory.CreateSlateRoof(device, 512);
        _procWindowTex = ProceduralTextureFactory.CreateLeadedWindow(device, 256);
        _procDoorTex = ProceduralTextureFactory.CreateOakDoor(device, 256);
        _procFlameTex = ProceduralTextureFactory.CreateFlame(device, 256);
        _procFlameAltTex = ProceduralTextureFactory.CreateFlameAlt(device, 256);
        _procGrassGroundTex = ProceduralTextureFactory.CreateGrassGround(device, 512);
        _procGrassTuftTex = ProceduralTextureFactory.CreateGrassTuft(device, 256);
        _procWallTex = ProceduralTextureFactory.CreateStoneWall(device, 512);
        _procRuneTex = ProceduralTextureFactory.CreateSanctuaryRuneDisc(device, 512);
        _procMetalTex = ProceduralTextureFactory.CreateMetalArmor(device, 256);
        _procClothTex = ProceduralTextureFactory.CreateClothFabric(device, 256);
        _procLeatherTex = ProceduralTextureFactory.CreateLeather(device, 256);
        _procSkinTex = ProceduralTextureFactory.CreateSkin(device, 256);
        _procBoneTex = ProceduralTextureFactory.CreateAgedBone(device, 256);
        _procMagmaSkinTex = ProceduralTextureFactory.CreateDemonMagmaSkin(device, 256);
        _radialGlowTex = ProceduralTextureFactory.CreateRadialGlow(device, 128, 2.0f);

        _fancyFloorTex = FancyAssetLoader.TryLoadTexture(device, "floor.png");
        _fancyWildernessTex = FancyAssetLoader.TryLoadTexture(device, "wilderness.png");
        _fancyRoadTex = FancyAssetLoader.TryLoadTexture(device, "road.png");
        _fancyDirtRoadTex = FancyAssetLoader.TryLoadTexture(device, "dirt_road.png");
        _fancyTimberTex = FancyAssetLoader.TryLoadTexture(device, "timber.png");
        _fancyHouseWallTex = FancyAssetLoader.TryLoadTexture(device, "house_wall.png");
        _fancyRoofTex = FancyAssetLoader.TryLoadTexture(device, "roof.png");
        _fancyWindowTex = FancyAssetLoader.TryLoadTexture(device, "window.png");
        _fancyDoorTex = FancyAssetLoader.TryLoadTexture(device, "door.png");
        _fancyFlameTex = FancyAssetLoader.TryLoadTexture(device, "flame.png");
        _fancyFlameAltTex = FancyAssetLoader.TryLoadTexture(device, "flame_alt.png");
        _fancyGrassGroundTex = FancyAssetLoader.TryLoadTexture(device, "grass_ground.png");
        _fancyGrassTuftTex = FancyAssetLoader.TryLoadTexture(device, "grass_tuft.png");
        _fancyWallTex = FancyAssetLoader.TryLoadTexture(device, "wall.png");
        _fancyRuneTex = FancyAssetLoader.TryLoadTexture(device, "rune.png");
        _fancyMetalTex = FancyAssetLoader.TryLoadTexture(device, "metal.png");
        _fancyClothTex = FancyAssetLoader.TryLoadTexture(device, "cloth.png");
        _fancyLeatherTex = FancyAssetLoader.TryLoadTexture(device, "leather.png");
        _fancySkinTex = FancyAssetLoader.TryLoadTexture(device, "skin.png");
        _fancyBoneTex = FancyAssetLoader.TryLoadTexture(device, "bone.png");
        _fancyMagmaSkinTex = FancyAssetLoader.TryLoadTexture(device, "magma_skin.png");

        _floorTex = _procFloorTex;
        _wildernessTex = _procWildernessTex;
        _roadTex = _procRoadTex;
        _dirtRoadTex = _procDirtRoadTex;
        _timberTex = _procTimberTex;
        _houseWallTex = _procHouseWallTex;
        _roofTex = _procRoofTex;
        _windowTex = _procWindowTex;
        _doorTex = _procDoorTex;
        _flameTex = _procFlameTex;
        _flameAltTex = _procFlameAltTex;
        _grassGroundTex = _procGrassGroundTex;
        _grassTuftTex = _procGrassTuftTex;
        _wallTex = _procWallTex;
        _runeTex = _procRuneTex;
        _metalTex = _procMetalTex;
        _clothTex = _procClothTex;
        _leatherTex = _procLeatherTex;
        _skinTex = _procSkinTex;
        _boneTex = _procBoneTex;
        _magmaSkinTex = _procMagmaSkinTex;

        _floorMesh = ProceduralMeshFactory.CreateFloorQuad(device, GameConfig.WorldHalfSize * 2f + 16f, 44f);
        _townFloorMesh = ProceduralMeshFactory.CreateFloorQuad(device, 46f, 9f);
        _townPlazaMesh = ProceduralMeshFactory.CreateFloorQuad(device, 16.4f, 3.2f);
        _grassTuftMesh = ProceduralMeshFactory.CreateGrassTuft(device, 1.0f, 1.0f);
        _boxMesh = ProceduralMeshFactory.CreateBox(device, 1f, 1f, 1f);
        _cylinderMesh = ProceduralMeshFactory.CreateCylinder(device, 0.5f, 0.5f, 1f, 16, true);
        _coneMesh = ProceduralMeshFactory.CreateCylinder(device, 0.5f, 0.08f, 1f, 14, true);
        _sphereMesh = ProceduralMeshFactory.CreateSphere(device, 0.5f, 16, 12);
        _ringMesh = ProceduralMeshFactory.CreateFlatRing(device, 0.86f, 1.0f, 36);
        _slashMesh = ProceduralMeshFactory.CreateCrescentArc(device, 0.38f, 1.0f, MathHelper.ToRadians(145f), 20);
        _crystalMesh = ProceduralMeshFactory.CreateCrystalShard(device, 0.28f, 1.25f);
        _sanctuaryDiscMesh = ProceduralMeshFactory.CreateCylinder(device, GameConfig.SanctuaryRadius + 0.5f, GameConfig.SanctuaryRadius, GameConfig.SanctuaryHeight, 32, true);
        _beamCylinderMesh = ProceduralMeshFactory.CreateCylinder(device, 0.24f, 0.06f, 1f, 14, false);
        _quadDiscMesh = ProceduralMeshFactory.CreateFloorQuad(device, 2f, 1f);
        _townWallBayMesh = ProceduralMeshFactory.CreateReliefStoneWallBay(device, length: 4.65f, height: 4.0f, thickness: 1.6f, withBattlements: true);
        _outerWallBayMesh = ProceduralMeshFactory.CreateReliefStoneWallBay(device, length: 6.0f, height: 6.0f, thickness: 2.2f, withBattlements: false);
        _wallButtressMesh = ProceduralMeshFactory.CreateStoneButtress(device, width: 0.92f, height: 4.18f, depth: 2.26f);
        _stoneRoadTileMesh = ProceduralMeshFactory.CreateRoadSegmentTile(device, withStoneCurbs: true);
        _dirtRoadTileMesh = ProceduralMeshFactory.CreateRoadSegmentTile(device, withStoneCurbs: false);
        _flameQuadMesh = ProceduralMeshFactory.CreateVerticalQuad(device, 1f, 1f);

        _torsoMesh = ProceduralMeshFactory.CreateTaperedTorso(device, 18);
        _cuirassMesh = ProceduralMeshFactory.CreateCuirassTorso(device, 24, 18);
        _limbMesh = ProceduralMeshFactory.CreateLimbCapsule(device, 0.26f, 0.36f, 12);
        _robeMesh = ProceduralMeshFactory.CreatePleatedRobe(device, 0.58f, 0.30f, 24);
        _pauldronMesh = ProceduralMeshFactory.CreateSculptedPauldron(device, 14);
        _layeredPauldronMesh = ProceduralMeshFactory.CreateLayeredPauldron(device, 18, 14);
        _hornMesh = ProceduralMeshFactory.CreateCurvedHorn(device, 10, 10);
        _greatswordBladeMesh = ProceduralMeshFactory.CreateGreatswordBlade(device);
        _kiteShieldMesh = ProceduralMeshFactory.CreateKiteShield(device);
        _crownMesh = ProceduralMeshFactory.CreateSpikedCrown(device, 8);
        _knightHelmMesh = ProceduralMeshFactory.CreateKnightHelm(device);
        _skullMesh = ProceduralMeshFactory.CreateSculptedSkull(device);
        _cultistHoodMesh = ProceduralMeshFactory.CreateCultistHood(device);
        _demonHeadMesh = ProceduralMeshFactory.CreateDemonHead(device);
        _humanHeadMesh = ProceduralMeshFactory.CreateHumanHead(device, 24, 18);
        _beardMesh = ProceduralMeshFactory.CreateBeard(device, 16, 12);
        _capeSegmentMesh = ProceduralMeshFactory.CreateSculptedCapeSegment(device, 12, 6);
        _sabatonMesh = ProceduralMeshFactory.CreateSculptedSabaton(device, 16, 12);
        _gauntletMesh = ProceduralMeshFactory.CreateSculptedGauntlet(device, 14, 12);

        _litEffect = new BasicEffect(device)
        {
            LightingEnabled = true,
            TextureEnabled = true,
            PreferPerPixelLighting = true,
            FogEnabled = true,
            FogStart = 36f,
            FogEnd = 86f,
            FogColor = GameConfig.FogColor.ToVector3()
        };

        _unlitEffect = new BasicEffect(device)
        {
            LightingEnabled = false,
            TextureEnabled = true,
            FogEnabled = true,
            FogStart = 40f,
            FogEnd = 92f,
            FogColor = GameConfig.FogColor.ToVector3()
        };
    }

    private void SelectActiveTextures(GraphicsStyleOption style)
    {
        bool fancy = style == GraphicsStyleOption.Fancy;
        _floorTex = (fancy ? _fancyFloorTex : null) ?? _procFloorTex;
        _wildernessTex = (fancy ? _fancyWildernessTex : null) ?? _procWildernessTex;
        _roadTex = (fancy ? _fancyRoadTex : null) ?? _procRoadTex;
        _dirtRoadTex = (fancy ? _fancyDirtRoadTex : null) ?? _procDirtRoadTex;
        _timberTex = (fancy ? _fancyTimberTex : null) ?? _procTimberTex;
        _houseWallTex = (fancy ? _fancyHouseWallTex : null) ?? _procHouseWallTex;
        _roofTex = (fancy ? _fancyRoofTex : null) ?? _procRoofTex;
        _windowTex = (fancy ? _fancyWindowTex : null) ?? _procWindowTex;
        _doorTex = (fancy ? _fancyDoorTex : null) ?? _procDoorTex;
        _flameTex = (fancy ? _fancyFlameTex : null) ?? _procFlameTex;
        _flameAltTex = (fancy ? _fancyFlameAltTex : null) ?? _procFlameAltTex;
        _grassGroundTex = (fancy ? _fancyGrassGroundTex : null) ?? _procGrassGroundTex;
        _grassTuftTex = (fancy ? _fancyGrassTuftTex : null) ?? _procGrassTuftTex;
        _wallTex = (fancy ? _fancyWallTex : null) ?? _procWallTex;
        _runeTex = (fancy ? _fancyRuneTex : null) ?? _procRuneTex;
        _metalTex = (fancy ? _fancyMetalTex : null) ?? _procMetalTex;
        _clothTex = (fancy ? _fancyClothTex : null) ?? _procClothTex;
        _leatherTex = (fancy ? _fancyLeatherTex : null) ?? _procLeatherTex;
        _skinTex = (fancy ? _fancySkinTex : null) ?? _procSkinTex;
        _boneTex = (fancy ? _fancyBoneTex : null) ?? _procBoneTex;
        _magmaSkinTex = (fancy ? _fancyMagmaSkinTex : null) ?? _procMagmaSkinTex;
    }

    public void DrawWorld(IsometricCamera camera, ArenaMap map, CombatSystem combat, GameSettings settings, float totalTime)
    {
        SelectActiveTextures(settings.GraphicsStyle);
        ConfigureLighting(camera, settings, totalTime);
        Vector3 focus = camera.Target;

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullCounterClockwise;
        _device.SamplerStates[0] = SamplerState.AnisotropicWrap;

        // 1. Opaque 3D Overworld, Town Architecture, Roads, Forest & Ruins
        DrawArena(map, focus, totalTime);

        // 2. Opaque 3D Sculpted Characters, Town NPCs, Monsters, Loot Models, Meteors
        DrawHero(combat, totalTime);
        DrawTownNpcs(map, combat, focus, totalTime);
        foreach (var enemy in combat.Enemies)
        {
            if (!IsVisible(enemy.Position, focus, 66f)) continue;
            DrawEnemy(enemy, enemy == combat.HoveredEnemy, totalTime);
        }
        DrawLootModels(combat, focus, totalTime);
        DrawHealthGlobes(combat, focus, totalTime);
        DrawMeteors(combat, totalTime);

        // 3. Soft Grounded Shadows & Telegraphs (Alpha Blended, No Depth Write)
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearClamp;

        DrawGroundedShadows(map, combat, focus);
        DrawTelegraphsAndRipples(combat, map, totalTime);

        _device.BlendState = BlendState.NonPremultiplied;
        DrawTownGrass(map, focus, totalTime);

        // 4. Additive Emissive VFX (Brazier Flames, Light Pools, Slash Arcs, Frost Nova, Loot Beams, Particles)
        _device.BlendState = BlendState.Additive;
        float cameraYaw = MathF.Atan2(camera.Position.X - camera.Target.X, camera.Position.Z - camera.Target.Z);
        DrawBrazierFlamesAndPools(map, focus, cameraYaw, totalTime);
        DrawHeroAuraAndSelection(map, combat, focus, totalTime);
        DrawCombatEffects(combat, totalTime);
        DrawLootBeams(combat, focus, totalTime);
        DrawParticles(combat, focus);

        // Restore defaults for 2D SpriteBatch HUD
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullCounterClockwise;
    }

    private static bool IsVisible(Vector3 pos, Vector3 focus, float maxDist = 68f)
    {
        float dx = pos.X - focus.X;
        float dz = pos.Z - focus.Z;
        return dx * dx + dz * dz <= maxDist * maxDist;
    }

    private void ConfigureLighting(IsometricCamera camera, GameSettings settings, float totalTime)
    {
        float flicker = 0.95f + MathF.Sin(totalTime * 11.3f) * 0.03f + MathF.Sin(totalTime * 19.7f) * 0.02f;
        float brightness = settings.Brightness;

        _litEffect.View = camera.View;
        _litEffect.Projection = camera.Projection;
        _litEffect.FogEnabled = settings.AtmosphericFog;
        _litEffect.AmbientLightColor = GameConfig.AmbientLightColor.ToVector3() * brightness;

        // Key light: warm gothic torchlight with crisp metallic specular for forged armor
        const float specBoost = 1.38f;
        _litEffect.DirectionalLight0.Enabled = true;
        _litEffect.DirectionalLight0.Direction = Vector3.Normalize(new Vector3(-0.55f, -0.82f, -0.42f));
        _litEffect.DirectionalLight0.DiffuseColor = new Vector3(1.22f, 1.02f, 0.82f) * flicker * brightness;
        _litEffect.DirectionalLight0.SpecularColor = new Vector3(0.32f, 0.27f, 0.22f) * flicker * specBoost;

        // Rim light: cool moonlit edge fill from behind to carve character silhouettes
        _litEffect.DirectionalLight1.Enabled = true;
        _litEffect.DirectionalLight1.Direction = Vector3.Normalize(new Vector3(0.62f, -0.45f, 0.64f));
        _litEffect.DirectionalLight1.DiffuseColor = new Vector3(0.50f, 0.60f, 0.90f) * brightness;
        _litEffect.DirectionalLight1.SpecularColor = new Vector3(0.15f, 0.20f, 0.34f) * specBoost;

        // Warm ground bounce to lift shadowed undersides
        _litEffect.DirectionalLight2.Enabled = true;
        _litEffect.DirectionalLight2.Direction = Vector3.Normalize(new Vector3(0.1f, 0.95f, -0.25f));
        _litEffect.DirectionalLight2.DiffuseColor = new Vector3(0.32f, 0.26f, 0.26f) * brightness;
        _litEffect.DirectionalLight2.SpecularColor = Vector3.Zero;

        _unlitEffect.View = camera.View;
        _unlitEffect.Projection = camera.Projection;
        _unlitEffect.FogEnabled = settings.AtmosphericFog;
    }

    private void DrawArena(ArenaMap map, Vector3 focus, float totalTime)
    {
        // 1. Expansive wilderness ground
        DrawLit(_floorMesh, Matrix.Identity, _wildernessTex, new Color(230, 232, 226), specularPower: 12f);

        // 2. Ashehaven town ground (grassy yards around buildings + central cobblestone plaza) + glowing Waypoint pad at (0, 0)
        if (IsVisible(Vector3.Zero, focus, 94f))
        {
            DrawLit(_townFloorMesh, Matrix.CreateTranslation(0f, 0.018f, 0f), _grassGroundTex, new Color(236, 240, 230), specularPower: 10f);
            DrawLit(_townPlazaMesh, Matrix.CreateTranslation(0f, 0.022f, 0f), _floorTex, new Color(242, 238, 246), specularPower: 14f);

            float wpPulse = 0.85f + MathF.Sin(totalTime * 2.6f) * 0.15f;
            DrawLit(_cylinderMesh,
                Matrix.CreateScale(GameConfig.WaypointRadius * 2.05f, 0.14f, GameConfig.WaypointRadius * 2.05f) * Matrix.CreateTranslation(0f, 0.07f, 0f),
                _wallTex, new Color(204, 206, 220), specularPower: 16f);
            DrawLit(_quadDiscMesh,
                Matrix.CreateScale(GameConfig.WaypointRadius * 0.94f, 1f, GameConfig.WaypointRadius * 0.94f) * Matrix.CreateTranslation(0f, 0.155f, 0f),
                _runeTex, new Color(155, 228, 255),
                emissive: new Vector3(0.16f, 0.42f, 0.62f) * wpPulse,
                specularPower: 18f);
        }

        // 3. Interconnecting roads (tiled 1:1 bays with stone curbstones or woodland trails)
        foreach (var road in map.Roads)
        {
            float cullR = MathF.Max(road.Size.X, road.Size.Z) * 0.5f + 68f;
            if (!IsVisible(road.Center, focus, cullR)) continue;
            DrawRoadSegment(road, focus);
        }

        // 4. Northern Ruined Cathedral raised stone dais + crimson-gold boss rune disc
        Vector3 cathedral = map.CathedralCenter;
        if (IsVisible(cathedral, focus, 80f))
        {
            float daisY = GameConfig.SanctuaryHeight * 0.5f;
            DrawLit(_sanctuaryDiscMesh, Matrix.CreateTranslation(cathedral.X, daisY, cathedral.Z), _wallTex, new Color(224, 220, 234), specularPower: 16f);

            float runePulse = 0.85f + MathF.Sin(totalTime * 2.2f) * 0.15f;
            DrawLit(
                _quadDiscMesh,
                Matrix.CreateScale(GameConfig.SanctuaryRadius * 0.96f, 1f, GameConfig.SanctuaryRadius * 0.96f)
                * Matrix.CreateTranslation(cathedral.X, GameConfig.SanctuaryHeight + 0.02f, cathedral.Z),
                _runeTex,
                Color.White,
                emissive: new Vector3(0.42f, 0.22f, 0.09f) * runePulse,
                specularPower: 18f);
        }

        // 5. Fortified town walls & outer world perimeter walls (3D carved masonry relief bays + mortar core + buttresses)
        foreach (var wall in map.Walls)
        {
            float cullR = MathF.Max(wall.Size.X, wall.Size.Z) * 0.5f + 72f;
            if (!IsVisible(wall.Center, focus, cullR)) continue;
            DrawReliefWallSegment(wall, focus);
        }

        // 6. Ashehaven medieval town buildings
        foreach (var b in map.Buildings)
        {
            if (!IsVisible(b.Position, focus, 72f)) continue;
            DrawBuilding(b);
        }

        // 7. Wilderness pine forests & gnarled dead trees
        foreach (var tree in map.Trees)
        {
            if (!IsVisible(tree.Position, focus, 68f)) continue;
            DrawTree(tree);
        }

        // 8. Gatehouse pillars, forest shrine columns, and cathedral colonnade
        foreach (var p in map.Pillars)
        {
            if (!IsVisible(p.Position, focus, 68f)) continue;

            DrawLit(_boxMesh,
                Matrix.CreateScale(p.Radius * 2.15f, 0.7f, p.Radius * 2.15f) * Matrix.CreateTranslation(p.Position + Vector3.Up * 0.35f),
                _wallTex, new Color(206, 204, 218), specularPower: 14f);

            DrawLit(_cylinderMesh,
                Matrix.CreateScale(p.Radius * 1.65f, p.Height, p.Radius * 1.65f) * Matrix.CreateTranslation(p.Position + Vector3.Up * (p.Height * 0.5f)),
                _wallTex, new Color(228, 226, 238), specularPower: 16f);

            if (!p.Broken)
            {
                DrawLit(_boxMesh,
                    Matrix.CreateScale(p.Radius * 2.25f, 0.65f, p.Radius * 2.25f) * Matrix.CreateTranslation(p.Position + Vector3.Up * (p.Height + 0.25f)),
                    _wallTex, new Color(218, 216, 230), specularPower: 14f);
            }
            else
            {
                DrawLit(_boxMesh,
                    Matrix.CreateScale(0.95f, 0.62f, 0.85f)
                    * Matrix.CreateRotationY(0.6f)
                    * Matrix.CreateRotationZ(0.22f)
                    * Matrix.CreateTranslation(p.Position + new Vector3(p.Radius * 1.15f, 0.28f, p.Radius * 0.4f)),
                    _wallTex, new Color(196, 194, 208), specularPower: 14f);
            }
        }

        // 9. Flaming braziers
        foreach (var b in map.Braziers)
        {
            if (!IsVisible(b.Position, focus, 68f)) continue;

            DrawLit(_cylinderMesh,
                Matrix.CreateScale(0.95f, 1.05f, 0.95f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 0.52f),
                _metalTex, new Color(96, 94, 106), specularPower: 42f);

            DrawLit(_cylinderMesh,
                Matrix.CreateScale(1.38f, 0.42f, 1.38f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 1.18f),
                _metalTex, new Color(82, 78, 88), specularPower: 46f);

            // Dark charred coal mound + clustered glowing ember chunks inside the iron bowl
            float coalPulse = 0.86f + MathF.Sin(totalTime * 7.5f + b.Position.X * 1.3f) * 0.14f;
            DrawLit(_sphereMesh,
                Matrix.CreateScale(1.06f, 0.30f, 1.06f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 1.34f),
                _wallTex, new Color(34, 24, 22), emissive: new Vector3(0.32f, 0.08f, 0.02f) * coalPulse, specularPower: 10f);

            for (int c = 0; c < 5; c++)
            {
                float ang = c * 1.256f + b.Position.Z * 0.4f;
                float rad = c == 0 ? 0.05f : 0.28f;
                float cx = MathF.Cos(ang) * rad;
                float cz = MathF.Sin(ang) * rad;
                float emberHeat = 0.80f + MathF.Sin(totalTime * (9.5f + c * 1.7f) + b.Position.X + c) * 0.20f;
                Vector3 emberGlow = (c % 2 == 0 ? new Vector3(1.05f, 0.44f, 0.08f) : new Vector3(0.88f, 0.22f, 0.04f)) * emberHeat;
                DrawLit(_boxMesh,
                    Matrix.CreateScale(0.28f, 0.17f, 0.24f)
                    * Matrix.CreateRotationY(ang + 0.5f)
                    * Matrix.CreateRotationZ(0.28f * (c % 2 == 0 ? 1f : -1f))
                    * Matrix.CreateTranslation(b.Position + new Vector3(cx, 1.40f + (c == 0 ? 0.06f : 0f), cz)),
                    _wallTex, new Color(255, 138, 48), emissive: emberGlow, specularPower: 12f);
            }
        }

        // 10. Graveyard sarcophagi & stone props
        foreach (var prop in map.Props)
        {
            if (!IsVisible(prop.Position, focus, 68f)) continue;
            Matrix baseRot = Matrix.CreateRotationY(prop.Yaw);
            Vector3 p = prop.Position;
            DrawLit(_boxMesh,
                Matrix.CreateScale(2.1f * prop.Scale, 0.95f * prop.Scale, 1.15f * prop.Scale) * baseRot * Matrix.CreateTranslation(p + Vector3.Up * (0.48f * prop.Scale)),
                _wallTex, new Color(188, 190, 204), specularPower: 14f);
            DrawLit(_boxMesh,
                Matrix.CreateScale(2.25f * prop.Scale, 0.24f * prop.Scale, 1.28f * prop.Scale) * baseRot * Matrix.CreateTranslation(p + Vector3.Up * (1.02f * prop.Scale)),
                _wallTex, new Color(212, 214, 226), specularPower: 14f);
        }
    }

    private void DrawRoadSegment(RoadSegment road, Vector3 focus)
    {
        bool alongX = road.Size.X > road.Size.Z;
        float width = alongX ? road.Size.Z : road.Size.X;
        float length = alongX ? road.Size.X : road.Size.Z;
        Matrix rot = alongX ? Matrix.CreateRotationY(MathHelper.PiOver2) : Matrix.Identity;

        // Slight Y stagger between E-W and N-S roads prevents Z-fighting at town crossroads
        float baseY = alongX ? 0.004f : 0.0f;

        MeshData tileMesh = road.IsDirt ? _dirtRoadTileMesh : _stoneRoadTileMesh;
        Texture2D tex = road.IsDirt ? _dirtRoadTex : _roadTex;
        Color tint = road.IsDirt ? new Color(240, 236, 230) : new Color(244, 242, 240);

        // Tile road into ~1:1 square bays so cobblestone and dirt textures never stretch
        int bayCount = Math.Max(1, (int)MathF.Round(length / MathF.Max(1f, width)));
        float bayLen = length / bayCount;
        Matrix bayScale = Matrix.CreateScale(width, 1f, bayLen);

        for (int i = 0; i < bayCount; i++)
        {
            float offset = -length * 0.5f + (i + 0.5f) * bayLen;
            Vector3 bayPos = alongX
                ? new Vector3(road.Center.X + offset, baseY, road.Center.Z)
                : new Vector3(road.Center.X, baseY, road.Center.Z + offset);

            if (!IsVisible(bayPos, focus, 72f)) continue;
            DrawLit(tileMesh, bayScale * rot * Matrix.CreateTranslation(bayPos), tex, tint, specularPower: road.IsDirt ? 10f : 14f);
        }
    }

    private void DrawReliefWallSegment(WallSegment wall, Vector3 focus)
    {
        bool alongX = wall.Size.X >= wall.Size.Z;
        float totalLen = alongX ? wall.Size.X : wall.Size.Z;
        float wallThick = alongX ? wall.Size.Z : wall.Size.X;
        float wallH = wall.Size.Y;
        Matrix rot = alongX ? Matrix.Identity : Matrix.CreateRotationY(MathHelper.PiOver2);

        // 1. Solid recessed mortar core strictly bounded between plinth top and coping bottom (zero coplanar Z-fighting)
        float coreBottomY = MathF.Min(0.64f, wallH * 0.16f) - 0.02f;
        float coreTopY = wallH - 0.30f;
        float coreH = MathF.Max(0.4f, coreTopY - coreBottomY);
        float coreThick = MathF.Max(0.2f, wallThick - 0.22f);
        Vector3 coreSize = alongX
            ? new Vector3(wall.Size.X - 0.04f, coreH, coreThick)
            : new Vector3(coreThick, coreH, wall.Size.Z - 0.04f);
        Color mortarTint = wall.IsTownWall ? new Color(134, 132, 144) : new Color(122, 120, 134);
        DrawLit(_boxMesh, Matrix.CreateScale(coreSize) * Matrix.CreateTranslation(wall.Center.X, coreBottomY + coreH * 0.5f, wall.Center.Z), _wallTex, mortarTint, specularPower: 10f);

        // 2. Tile 3D relief masonry bays along the wall span with per-bay visibility culling
        MeshData bayMesh = wall.IsTownWall ? _townWallBayMesh : _outerWallBayMesh;
        float refLen = wall.IsTownWall ? 4.65f : 6.0f;
        float refH = wall.IsTownWall ? 4.0f : 6.0f;
        float refThick = wall.IsTownWall ? 1.6f : 2.2f;

        int bayCount = Math.Max(1, (int)MathF.Round(totalLen / refLen));
        float bayLen = totalLen / bayCount;
        Matrix bayScale = Matrix.CreateScale(bayLen / refLen, wallH / refH, wallThick / refThick);

        for (int i = 0; i < bayCount; i++)
        {
            float offset = -totalLen * 0.5f + (i + 0.5f) * bayLen;
            Vector3 bayPos = alongX
                ? new Vector3(wall.Center.X + offset, 0f, wall.Center.Z)
                : new Vector3(wall.Center.X, 0f, wall.Center.Z + offset);

            if (!IsVisible(bayPos, focus, 72f)) continue;

            Color stoneTint = wall.IsTownWall
                ? (i % 2 == 0 ? new Color(228, 224, 232) : new Color(216, 214, 224))
                : (i % 2 == 0 ? new Color(198, 196, 210) : new Color(188, 186, 202));
            DrawLit(bayMesh, bayScale * rot * Matrix.CreateTranslation(bayPos), _wallTex, stoneTint, specularPower: 14f);
        }

        // 3. Carved stone buttress piers at regular intervals along Ashehaven's town walls
        if (wall.IsTownWall && bayCount >= 2)
        {
            for (int i = 2; i < bayCount; i += 2)
            {
                float jointOffset = -totalLen * 0.5f + i * bayLen;
                Vector3 pierPos = alongX
                    ? new Vector3(wall.Center.X + jointOffset, 0f, wall.Center.Z)
                    : new Vector3(wall.Center.X, 0f, wall.Center.Z + jointOffset);

                if (!IsVisible(pierPos, focus, 72f)) continue;
                DrawLit(_wallButtressMesh, rot * Matrix.CreateTranslation(pierPos), _wallTex, new Color(210, 208, 220), specularPower: 14f);
            }
        }
    }

    private void DrawBuilding(BuildingProp b)
    {
        Matrix rot = Matrix.CreateRotationY(b.Yaw);
        Vector3 pos = b.Position;
        float w = b.Size.X;
        float h = b.Size.Y;
        float d = b.Size.Z;

        // Stone foundation base
        DrawLit(_boxMesh,
            Matrix.CreateScale(w + 0.42f, 0.78f, d + 0.42f) * rot * Matrix.CreateTranslation(pos + Vector3.Up * 0.39f),
            _wallTex, new Color(188, 186, 198), specularPower: 12f);

        // Main timber-framed Tudor plaster walls
        float wallH = h - 0.65f;
        Color wallColor = Color.Lerp(Color.White, b.WallTint, 0.22f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(w, wallH, d) * rot * Matrix.CreateTranslation(pos + Vector3.Up * (0.72f + wallH * 0.5f)),
            _houseWallTex, wallColor, specularPower: 12f);

        // Dark oak corner posts
        Color beamCol = new(188, 168, 152);
        float hx = w * 0.5f;
        float hz = d * 0.5f;
        Vector3[] corners = [new(-hx, 0, -hz), new(hx, 0, -hz), new(-hx, 0, hz), new(hx, 0, hz)];
        foreach (var c in corners)
        {
            DrawLit(_boxMesh,
                Matrix.CreateScale(0.32f, h, 0.32f) * Matrix.CreateTranslation(c + Vector3.Up * (h * 0.5f)) * rot * Matrix.CreateTranslation(pos),
                _timberTex, beamCol, specularPower: 12f);
        }

        // Pitched gable roof with dark slate shingles
        float roofBaseY = h + 0.05f;
        float slopeSpan = d * 0.64f;
        float slopePitch = 0.46f;
        Color roofColor = Color.Lerp(Color.White, b.RoofTint, 0.28f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(w + 0.9f, 0.28f, slopeSpan)
            * Matrix.CreateRotationX(slopePitch)
            * Matrix.CreateTranslation(0f, roofBaseY + d * 0.14f, d * 0.27f)
            * rot * Matrix.CreateTranslation(pos),
            _roofTex, roofColor, specularPower: 16f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(w + 0.9f, 0.28f, slopeSpan)
            * Matrix.CreateRotationX(-slopePitch)
            * Matrix.CreateTranslation(0f, roofBaseY + d * 0.14f, -d * 0.27f)
            * rot * Matrix.CreateTranslation(pos),
            _roofTex, roofColor, specularPower: 16f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(w + 1.05f, 0.34f, 0.38f)
            * Matrix.CreateTranslation(0f, roofBaseY + d * 0.28f, 0f)
            * rot * Matrix.CreateTranslation(pos),
            _timberTex, beamCol, specularPower: 14f);

        // Stone chimney
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.95f, 2.3f, 0.95f)
            * Matrix.CreateTranslation(w * 0.28f, roofBaseY + 0.9f, -d * 0.16f)
            * rot * Matrix.CreateTranslation(pos),
            _wallTex, new Color(218, 216, 224), specularPower: 12f);

        Matrix buildingRoot = rot * Matrix.CreateTranslation(pos);
        float winY = MathF.Min(h - 1.15f, 2.25f);
        float winOffsetX = MathF.Max(1.65f, w * 0.29f);

        // Non-working medieval oak doors on both +Z and -Z walls so every building (north & south) displays a door
        DrawBuildingDoor(buildingRoot, localPos: new Vector3(0f, 0f, hz), faceYaw: 0f, beamCol);
        DrawBuildingDoor(buildingRoot, localPos: new Vector3(0f, 0f, -hz), faceYaw: MathHelper.Pi, beamCol);

        // Framed leaded-glass windows on +Z and -Z facades flanking the doors
        DrawFramedWindow(buildingRoot, new Vector3(-winOffsetX, winY, hz), faceYaw: 0f, b.WindowGlow, beamCol);
        DrawFramedWindow(buildingRoot, new Vector3(winOffsetX, winY, hz), faceYaw: 0f, b.WindowGlow, beamCol);
        DrawFramedWindow(buildingRoot, new Vector3(-winOffsetX, winY, -hz), faceYaw: MathHelper.Pi, b.WindowGlow, beamCol);
        DrawFramedWindow(buildingRoot, new Vector3(winOffsetX, winY, -hz), faceYaw: MathHelper.Pi, b.WindowGlow, beamCol);

        // Framed windows on the +X and -X side gable walls (visible from the isometric camera)
        if (d >= 6.8f)
        {
            float sideZ = d * 0.24f;
            DrawFramedWindow(buildingRoot, new Vector3(hx, winY, -sideZ), faceYaw: MathHelper.PiOver2, b.WindowGlow, beamCol);
            DrawFramedWindow(buildingRoot, new Vector3(hx, winY, sideZ), faceYaw: MathHelper.PiOver2, b.WindowGlow, beamCol);
            DrawFramedWindow(buildingRoot, new Vector3(-hx, winY, -sideZ), faceYaw: -MathHelper.PiOver2, b.WindowGlow, beamCol);
            DrawFramedWindow(buildingRoot, new Vector3(-hx, winY, sideZ), faceYaw: -MathHelper.PiOver2, b.WindowGlow, beamCol);
        }
        else
        {
            DrawFramedWindow(buildingRoot, new Vector3(hx, winY, 0f), faceYaw: MathHelper.PiOver2, b.WindowGlow, beamCol);
            DrawFramedWindow(buildingRoot, new Vector3(-hx, winY, 0f), faceYaw: -MathHelper.PiOver2, b.WindowGlow, beamCol);
        }
    }

    private void DrawBuildingDoor(Matrix buildingRoot, Vector3 localPos, float faceYaw, Color beamCol)
    {
        Matrix frame = Matrix.CreateRotationY(faceYaw) * Matrix.CreateTranslation(localPos) * buildingRoot;
        const float doorW = 1.38f;
        const float doorH = 2.28f;
        const float doorBaseY = 0.22f;

        // Carved stone threshold step at base of doorway
        DrawLit(_boxMesh,
            Matrix.CreateScale(doorW + 0.56f, 0.24f, 0.52f) * Matrix.CreateTranslation(0f, 0.12f, 0.22f) * frame,
            _wallTex, new Color(196, 194, 206), specularPower: 12f);

        // Heavy oak jambs & lintel surround
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.18f, doorH + 0.16f, 0.24f) * Matrix.CreateTranslation(-(doorW * 0.5f + 0.08f), doorBaseY + doorH * 0.5f, 0.08f) * frame,
            _timberTex, beamCol, specularPower: 12f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.18f, doorH + 0.16f, 0.24f) * Matrix.CreateTranslation(doorW * 0.5f + 0.08f, doorBaseY + doorH * 0.5f, 0.08f) * frame,
            _timberTex, beamCol, specularPower: 12f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(doorW + 0.44f, 0.22f, 0.30f) * Matrix.CreateTranslation(0f, doorBaseY + doorH + 0.09f, 0.11f) * frame,
            _timberTex, beamCol, specularPower: 12f);

        // Main weathered oak & iron-strapped door panel (non-working)
        DrawLit(_boxMesh,
            Matrix.CreateScale(doorW, doorH, 0.12f) * Matrix.CreateTranslation(0f, doorBaseY + doorH * 0.5f, 0.05f) * frame,
            _doorTex, new Color(238, 232, 224), specularPower: 16f);

        // Forged iron ring handle boss
        DrawLit(_sphereMesh,
            Matrix.CreateScale(0.11f, 0.11f, 0.08f) * Matrix.CreateTranslation(doorW * 0.30f, doorBaseY + doorH * 0.44f, 0.14f) * frame,
            _metalTex, new Color(72, 70, 78), specularPower: 52f);
    }

    private void DrawFramedWindow(Matrix buildingRoot, Vector3 localPos, float faceYaw, Color windowGlow, Color beamCol)
    {
        Matrix frame = Matrix.CreateRotationY(faceYaw) * Matrix.CreateTranslation(localPos) * buildingRoot;
        const float winW = 1.06f;
        const float winH = 1.14f;

        // Projecting carved stone window sill
        DrawLit(_boxMesh,
            Matrix.CreateScale(winW + 0.34f, 0.14f, 0.34f) * Matrix.CreateTranslation(0f, -(winH * 0.5f + 0.06f), 0.13f) * frame,
            _wallTex, new Color(208, 206, 218), specularPower: 12f);

        // Dark oak lintel & side jambs
        DrawLit(_boxMesh,
            Matrix.CreateScale(winW + 0.30f, 0.16f, 0.26f) * Matrix.CreateTranslation(0f, winH * 0.5f + 0.07f, 0.09f) * frame,
            _timberTex, beamCol, specularPower: 12f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.13f, winH + 0.04f, 0.22f) * Matrix.CreateTranslation(-(winW * 0.5f + 0.06f), 0f, 0.07f) * frame,
            _timberTex, beamCol, specularPower: 12f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.13f, winH + 0.04f, 0.22f) * Matrix.CreateTranslation(winW * 0.5f + 0.06f, 0f, 0.07f) * frame,
            _timberTex, beamCol, specularPower: 12f);

        // Recessed leaded-glass casement pane with subtle hearth glow
        Color glassTint = Color.Lerp(Color.White, windowGlow, 0.28f);
        Vector3 glassEmissive = windowGlow.ToVector3() * 0.34f;
        DrawLit(_boxMesh,
            Matrix.CreateScale(winW, winH, 0.10f) * Matrix.CreateTranslation(0f, 0f, 0.04f) * frame,
            _windowTex, glassTint, emissive: glassEmissive, specularPower: 78f);

        // Open wooden shutters flanking the window for authentic medieval depth
        Color shutterCol = Color.Lerp(beamCol, new Color(118, 88, 66), 0.45f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.36f, winH - 0.04f, 0.07f)
            * Matrix.CreateRotationY(-0.34f)
            * Matrix.CreateTranslation(-(winW * 0.5f + 0.28f), 0f, 0.10f) * frame,
            _timberTex, shutterCol, specularPower: 12f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.36f, winH - 0.04f, 0.07f)
            * Matrix.CreateRotationY(0.34f)
            * Matrix.CreateTranslation(winW * 0.5f + 0.28f, 0f, 0.10f) * frame,
            _timberTex, shutterCol, specularPower: 12f);
    }

    private void DrawTree(TreeProp tree)
    {
        Matrix root = Matrix.CreateScale(tree.Scale) * Matrix.CreateRotationY(tree.Yaw) * Matrix.CreateTranslation(tree.Position);

        if (tree.Dead)
        {
            Color deadBark = new(104, 96, 92);
            DrawLit(_cylinderMesh, Matrix.CreateScale(0.46f, 3.6f, 0.46f) * Matrix.CreateRotationZ(0.08f) * Matrix.CreateTranslation(0f, 1.75f, 0f) * root, _timberTex, deadBark, specularPower: 12f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 1.9f, 0.24f) * Matrix.CreateRotationZ(-0.68f) * Matrix.CreateTranslation(0.65f, 2.85f, 0.1f) * root, _timberTex, deadBark, specularPower: 12f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.22f, 1.7f, 0.22f) * Matrix.CreateRotationZ(0.62f) * Matrix.CreateRotationY(0.9f) * Matrix.CreateTranslation(-0.55f, 2.55f, -0.15f) * root, _timberTex, deadBark, specularPower: 12f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.18f, 1.4f, 0.18f) * Matrix.CreateRotationX(0.58f) * Matrix.CreateTranslation(0.05f, 3.25f, 0.45f) * root, _timberTex, deadBark, specularPower: 12f);
            return;
        }

        // Living northern pine tree (trunk + 3 layered conifer bough tiers)
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.48f, 2.4f, 0.48f) * Matrix.CreateTranslation(0f, 1.2f, 0f) * root, _timberTex, new Color(112, 82, 58), specularPower: 12f);
        DrawLit(_coneMesh, Matrix.CreateScale(3.2f, 2.5f, 3.2f) * Matrix.CreateTranslation(0f, 2.7f, 0f) * root, _clothTex, new Color(56, 86, 62), specularPower: 12f);
        DrawLit(_coneMesh, Matrix.CreateScale(2.55f, 2.3f, 2.55f) * Matrix.CreateTranslation(0f, 4.1f, 0f) * root, _clothTex, new Color(64, 98, 70), specularPower: 12f);
        DrawLit(_coneMesh, Matrix.CreateScale(1.85f, 2.1f, 1.85f) * Matrix.CreateTranslation(0f, 5.4f, 0f) * root, _clothTex, new Color(72, 110, 78), specularPower: 12f);
    }

    private void DrawTownNpcs(ArenaMap map, CombatSystem combat, Vector3 focus, float totalTime)
    {
        foreach (var npc in map.Npcs)
        {
            if (!IsVisible(npc.Position, focus, 66f)) continue;

            bool hovered = combat.HoveredNpc == npc;
            float breathe = MathF.Sin(totalTime * 2.2f + npc.Position.X);
            Vector3 emissive = hovered ? npc.AccentColor.ToVector3() * 0.30f : Vector3.Zero;

            Color cloakColor = Color.Lerp(npc.CloakColor, new Color(72, 66, 62), 0.32f);
            Color accentColor = Color.Lerp(npc.AccentColor, new Color(148, 128, 92), 0.38f);
            Color skinColor = new(234, 218, 206);
            Color leatherColor = new(196, 178, 162);
            Color darkLeather = new(138, 122, 108);
            Color brass = new(172, 142, 84);

            Matrix propScale = Matrix.CreateScale(0.90f, 1.06f, 0.90f);
            Matrix root = propScale * Matrix.CreateRotationY(npc.FacingYaw) * Matrix.CreateTranslation(npc.Position);
            Matrix upper = Matrix.CreateTranslation(0f, 1.02f + breathe * 0.015f, 0f) * root;
            Matrix head = Matrix.CreateRotationY(MathF.Sin(totalTime * 0.9f + npc.Position.Z) * 0.14f) * Matrix.CreateTranslation(0f, 0.74f, 0.02f) * upper;

            if (npc.Kind == TownNpcKind.Blacksmith)
            {
                // Sturdy boots + heavy smithing trousers
                const float legW = 0.27f;
                const float bootS = 0.88f;
                DrawLit(_sabatonMesh, Matrix.CreateScale(bootS, bootS * 0.90f, bootS * 0.96f) * Matrix.CreateTranslation(-0.16f, 0.07f, 0.02f) * root, _leatherTex, darkLeather, emissive, 20f);
                DrawLit(_sabatonMesh, Matrix.CreateScale(bootS, bootS * 0.90f, bootS * 0.96f) * Matrix.CreateTranslation(0.16f, 0.07f, 0.02f) * root, _leatherTex, darkLeather, emissive, 20f);
                DrawLit(_limbMesh, Matrix.CreateScale(legW, 0.82f, legW) * Matrix.CreateTranslation(-0.16f, 0.50f, 0f) * root, _clothTex, new Color(54, 48, 46), emissive, 12f);
                DrawLit(_limbMesh, Matrix.CreateScale(legW, 0.82f, legW) * Matrix.CreateTranslation(0.16f, 0.50f, 0f) * root, _clothTex, new Color(54, 48, 46), emissive, 12f);

                // Broad smith torso + stitched leather forge apron + tool belt + sleek shoulder strap
                DrawLit(_torsoMesh, Matrix.CreateScale(0.86f, 0.78f, 0.80f) * Matrix.CreateTranslation(0f, 0.26f, 0f) * upper, _clothTex, cloakColor, emissive, 14f);
                DrawLit(_boxMesh, Matrix.CreateScale(0.46f, 0.94f, 0.06f) * Matrix.CreateTranslation(0f, -0.06f, 0.24f) * upper, _leatherTex, leatherColor, emissive, 20f);
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.60f, 0.13f, 0.50f) * Matrix.CreateTranslation(0f, -0.02f, 0f) * upper, _leatherTex, darkLeather, emissive, 22f);
                DrawLit(_boxMesh, Matrix.CreateScale(0.13f, 0.12f, 0.08f) * Matrix.CreateTranslation(0f, -0.02f, 0.25f) * upper, _metalTex, brass, emissive, 74f);
                DrawLit(_boxMesh, Matrix.CreateScale(0.13f, 0.18f, 0.11f) * Matrix.CreateTranslation(-0.29f, -0.08f, 0.05f) * upper, _leatherTex, leatherColor, emissive, 18f);
                DrawLit(_layeredPauldronMesh, Matrix.CreateScale(0.28f, 0.24f, 0.30f) * Matrix.CreateRotationZ(0.28f) * Matrix.CreateTranslation(-0.37f, 0.47f, 0f) * upper, _leatherTex, darkLeather, emissive, 22f);

                // Natural neck + unhelmeted sculpted human head + dark hair + full braided beard
                const float headS = 0.88f;
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.17f, 0.18f, 0.17f) * Matrix.CreateTranslation(0f, 0.60f, 0.01f) * upper, _skinTex, skinColor, emissive, 16f);
                DrawLit(_humanHeadMesh, Matrix.CreateScale(headS) * head, _skinTex, skinColor, emissive, 16f);
                DrawLit(_sphereMesh, Matrix.CreateScale(0.36f * headS, 0.24f * headS, 0.38f * headS) * Matrix.CreateTranslation(0f, 0.11f * headS, -0.03f * headS) * head, _clothTex, new Color(52, 44, 40), emissive, 12f);
                DrawLit(_beardMesh, Matrix.CreateScale(1.04f * headS, 0.96f * headS, 0.98f * headS) * Matrix.CreateTranslation(0f, -0.05f * headS, 0.08f * headS) * head, _clothTex, new Color(62, 52, 46), emissive, 12f);
                const float eyeS = 0.020f;
                DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(-0.058f * headS, 0.022f * headS, 0.182f * headS) * head, _whiteTex, new Color(28, 22, 20), specularPower: 36f);
                DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(0.058f * headS, 0.022f * headS, 0.182f * headS) * head, _whiteTex, new Color(28, 22, 20), specularPower: 36f);

                // Muscular bare forearms + leather smithing gloves + forge hammer + iron anvil
                const float armX = 0.38f;
                const float armW = 0.22f;
                const float foreW = 0.19f;
                const float gloveS = 0.82f;
                Matrix rightArm = Matrix.CreateRotationX(0.36f + breathe * 0.05f) * Matrix.CreateTranslation(armX, 0.38f, 0.08f) * upper;
                DrawLit(_limbMesh, Matrix.CreateScale(armW, 0.30f, armW) * Matrix.CreateTranslation(0f, -0.10f, 0f) * rightArm, _clothTex, cloakColor, emissive, 14f);
                DrawLit(_limbMesh, Matrix.CreateScale(foreW, 0.34f, foreW) * Matrix.CreateTranslation(0f, -0.34f, 0.04f) * rightArm, _skinTex, skinColor, emissive, 16f);
                DrawLit(_gauntletMesh, Matrix.CreateScale(gloveS) * Matrix.CreateTranslation(0f, -0.50f, 0.06f) * rightArm, _leatherTex, darkLeather, emissive, 20f);

                Matrix leftArm = Matrix.CreateRotationX(0.26f - breathe * 0.04f) * Matrix.CreateTranslation(-armX, 0.38f, 0.06f) * upper;
                DrawLit(_limbMesh, Matrix.CreateScale(armW, 0.30f, armW) * Matrix.CreateTranslation(0f, -0.10f, 0f) * leftArm, _clothTex, cloakColor, emissive, 14f);
                DrawLit(_limbMesh, Matrix.CreateScale(foreW, 0.34f, foreW) * Matrix.CreateTranslation(0f, -0.34f, 0.04f) * leftArm, _skinTex, skinColor, emissive, 16f);
                DrawLit(_gauntletMesh, Matrix.CreateScale(gloveS) * Matrix.CreateTranslation(0f, -0.50f, 0.06f) * leftArm, _leatherTex, darkLeather, emissive, 20f);

                DrawLit(_cylinderMesh, Matrix.CreateScale(0.06f, 0.92f, 0.06f) * Matrix.CreateTranslation(0f, -0.06f, 0.16f) * rightArm, _timberTex, new Color(102, 72, 50), emissive, 14f);
                DrawLit(_boxMesh, Matrix.CreateScale(0.28f, 0.17f, 0.17f) * Matrix.CreateTranslation(0f, 0.40f, 0.16f) * rightArm, _metalTex, new Color(118, 122, 132), new Vector3(0.22f, 0.08f, 0.02f), 68f);

                Vector3 anvilPos = npc.Position + new Vector3(-1.35f, 0f, 0.45f);
                DrawLit(_boxMesh, Matrix.CreateScale(0.95f, 0.62f, 0.55f) * Matrix.CreateTranslation(anvilPos + Vector3.Up * 0.31f), _metalTex, new Color(84, 86, 98), specularPower: 48f);
                DrawLit(_boxMesh, Matrix.CreateScale(1.28f, 0.28f, 0.64f) * Matrix.CreateTranslation(anvilPos + Vector3.Up * 0.74f), _metalTex, new Color(118, 122, 134), specularPower: 68f);
                DrawLit(_coneMesh, Matrix.CreateScale(0.26f, 0.44f, 0.26f) * Matrix.CreateRotationZ(-MathHelper.PiOver2) * Matrix.CreateTranslation(anvilPos + new Vector3(0.80f, 0.76f, 0f)), _metalTex, new Color(118, 122, 134), specularPower: 68f);
            }
            else
            {
                // Pleated robe + tunic + natural draped shawl + leather belt
                DrawLit(_robeMesh, Matrix.CreateScale(0.84f, 1.06f, 0.82f) * root, _clothTex, cloakColor, emissive, 14f);
                DrawLit(_torsoMesh, Matrix.CreateScale(0.74f, 0.72f, 0.68f) * Matrix.CreateTranslation(0f, 0.24f, 0f) * upper, _clothTex, cloakColor, emissive, 14f);
                DrawLit(_pauldronMesh, Matrix.CreateScale(0.56f, 0.24f, 0.54f) * Matrix.CreateTranslation(0f, 0.48f, 0f) * upper, _clothTex, accentColor, emissive, 18f);
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.54f, 0.12f, 0.48f) * Matrix.CreateTranslation(0f, -0.02f, 0f) * upper, _leatherTex, darkLeather, emissive, 20f);
                DrawLit(_boxMesh, Matrix.CreateScale(0.12f, 0.11f, 0.07f) * Matrix.CreateTranslation(0f, -0.02f, 0.24f) * upper, _metalTex, brass, emissive, 74f);

                // Embroidered front stole + curved back cloak drapery
                DrawLit(_boxMesh, Matrix.CreateScale(0.14f, 0.92f, 0.035f) * Matrix.CreateTranslation(0f, -0.14f, 0.23f) * upper, _clothTex, accentColor, emissive, 18f);
                float capeSway = MathF.Sin(totalTime * 1.8f + npc.Position.X) * 0.04f;
                Matrix npcCape = Matrix.CreateRotationX(-(0.14f + capeSway)) * Matrix.CreateTranslation(0f, 0.46f, -0.21f) * upper;
                DrawLit(_capeSegmentMesh, Matrix.CreateScale(0.58f, 1.05f, 1.0f) * npcCape, _clothTex, cloakColor, emissive, 12f);

                // Profession hip accessory (Healer crimson potion vial / Elder bound tome)
                if (npc.Kind == TownNpcKind.Healer)
                {
                    DrawLit(_sphereMesh, Matrix.CreateScale(0.11f, 0.15f, 0.11f) * Matrix.CreateTranslation(-0.27f, -0.10f, 0.07f) * upper, _whiteTex, new Color(210, 44, 64), new Vector3(0.42f, 0.08f, 0.12f), 84f);
                }
                else
                {
                    DrawLit(_boxMesh, Matrix.CreateScale(0.12f, 0.23f, 0.19f) * Matrix.CreateRotationZ(0.14f) * Matrix.CreateTranslation(-0.29f, -0.14f, 0.05f) * upper, _leatherTex, leatherColor, emissive, 18f);
                }

                // Natural neck + sculpted hood framing anatomical human face (+ silver beard for Elder Veyn)
                const float headS = 0.82f;
                const float hoodS = 0.92f;
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.15f, 0.16f, 0.15f) * Matrix.CreateTranslation(0f, 0.58f, 0.01f) * upper, _skinTex, skinColor, emissive, 16f);
                DrawLit(_cultistHoodMesh, Matrix.CreateScale(hoodS) * head, _clothTex, cloakColor, emissive, 14f);
                DrawLit(_humanHeadMesh, Matrix.CreateScale(headS) * Matrix.CreateTranslation(0f, -0.01f, 0.03f) * head, _skinTex, skinColor, emissive, 16f);
                const float eyeS = 0.019f;
                DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(-0.054f * headS, 0.015f * headS, 0.205f * headS + 0.02f) * head, _whiteTex, new Color(32, 28, 28), specularPower: 36f);
                DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(0.054f * headS, 0.015f * headS, 0.205f * headS + 0.02f) * head, _whiteTex, new Color(32, 28, 28), specularPower: 36f);

                if (npc.Kind == TownNpcKind.Elder)
                {
                    DrawLit(_beardMesh, Matrix.CreateScale(0.94f * headS, 1.32f * headS, 0.92f * headS) * Matrix.CreateTranslation(0f, -0.06f * headS, 0.10f * headS + 0.01f) * head, _clothTex, new Color(204, 208, 214), emissive, 14f);
                }

                // Sleeved arms + gloved hands + lantern/rune staff
                const float armX = 0.34f;
                const float armW = 0.18f;
                const float gloveS = 0.70f;
                Matrix rightArm = Matrix.CreateRotationX(0.32f + breathe * 0.04f) * Matrix.CreateTranslation(armX, 0.36f, 0.08f) * upper;
                DrawLit(_limbMesh, Matrix.CreateScale(armW, 0.50f, armW) * Matrix.CreateTranslation(0f, -0.18f, 0f) * rightArm, _clothTex, cloakColor, emissive, 14f);
                DrawLit(_gauntletMesh, Matrix.CreateScale(gloveS) * Matrix.CreateTranslation(0f, -0.42f, 0.04f) * rightArm, _leatherTex, leatherColor, emissive, 18f);

                Matrix leftArm = Matrix.CreateRotationX(0.24f - breathe * 0.03f) * Matrix.CreateTranslation(-armX, 0.36f, 0.06f) * upper;
                DrawLit(_limbMesh, Matrix.CreateScale(armW, 0.50f, armW) * Matrix.CreateTranslation(0f, -0.18f, 0f) * leftArm, _clothTex, cloakColor, emissive, 14f);
                DrawLit(_gauntletMesh, Matrix.CreateScale(gloveS) * Matrix.CreateTranslation(0f, -0.42f, 0.04f) * leftArm, _leatherTex, leatherColor, emissive, 18f);

                DrawLit(_cylinderMesh, Matrix.CreateScale(0.058f, 2.02f, 0.058f) * Matrix.CreateTranslation(0.04f, 0.22f, 0.16f) * rightArm, _timberTex, new Color(102, 78, 58), emissive, 18f);
                DrawLit(_crystalMesh, Matrix.CreateScale(0.24f) * Matrix.CreateRotationY(totalTime * 1.8f) * Matrix.CreateTranslation(0.04f, 1.24f, 0.16f) * rightArm, _whiteTex, npc.AccentColor, npc.AccentColor.ToVector3() * 0.58f, 88f);
            }
        }
    }

    private static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// 3-phase combat swing curve: smooth anticipation wind-up (0..-0.38),
    /// explosive snap-through strike (-0.38..+1.0), and smooth follow-through recovery (+1.0..0).
    /// </summary>
    private static float EvaluateSwingCurve(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (t < 0.24f)
        {
            return -0.38f * SmoothStep(t / 0.24f);
        }
        if (t < 0.56f)
        {
            float p = (t - 0.24f) / 0.32f;
            float ease = 1f - MathF.Pow(1f - p, 3f);
            return MathHelper.Lerp(-0.38f, 1.0f, ease);
        }
        return 1.0f - SmoothStep((t - 0.56f) / 0.44f);
    }

    /// <summary>
    /// Heavy overhead slam curve: prolonged high wind-up (0..-1.0),
    /// crashing downward impact (-1.0..+1.15), and weighted recovery (+1.15..0).
    /// </summary>
    private static float EvaluateSlamCurve(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (t < 0.48f)
        {
            return -1.0f * SmoothStep(t / 0.48f);
        }
        if (t < 0.68f)
        {
            float p = (t - 0.48f) / 0.20f;
            return MathHelper.Lerp(-1.0f, 1.15f, p * p);
        }
        return 1.15f * (1f - SmoothStep((t - 0.68f) / 0.32f));
    }

    private void DrawHero(CombatSystem combat, float totalTime)
    {
        var p = combat.Player;
        float yaw = p.IsWhirlwinding ? p.WhirlwindAngle : p.FacingYaw;
        float move = p.MoveBlend;
        float breathe = MathF.Sin(totalTime * 2.5f);
        float dashBlend = p.DashTimer > 0f ? MathF.Sin(Math.Clamp(p.DashTimer / GameConfig.DashDuration, 0f, 1f) * MathF.PI) : 0f;
        float recoil = p.HitRecoilTimer > 0f ? MathF.Sin(Math.Clamp(p.HitRecoilTimer / 0.20f, 0f, 1f) * MathF.PI) : 0f;

        // Smooth combat swing & spell cast curves
        float swingT = p.SwingTimer > 0f ? 1f - (p.SwingTimer / MathF.Max(0.01f, p.SwingDuration)) : 0f;
        float swingCurve = p.SwingTimer > 0f ? EvaluateSwingCurve(swingT) : 0f;
        float castT = p.CastAnimTimer > 0f ? 1f - (p.CastAnimTimer / MathF.Max(0.01f, p.CastAnimDuration)) : 0f;
        float castPulse = p.CastAnimTimer > 0f ? MathF.Sin(SmoothStep(castT) * MathF.PI) : 0f;

        // Fluid locomotion: weight-shifting bob, hip sway, run lean, dash crouch, and whirlwind crouch
        float stridePhase = MathF.Sin(p.WalkCycle);
        float liftPhase = MathF.Cos(p.WalkCycle);
        float stride = stridePhase * 0.56f * move;
        float walkBob = MathF.Abs(stridePhase) * 0.085f * move + breathe * 0.018f * (1f - move);
        float crouchOffset = -(dashBlend * 0.14f + (p.IsWhirlwinding ? 0.11f : 0f) + MathF.Max(0f, swingCurve) * (p.IsCleaveSwing ? 0.09f : 0.03f));
        float hipSwayX = stridePhase * 0.045f * move;
        float hipRoll = stridePhase * 0.048f * move;

        // Full-body upper torso commitment (counter-twist while running, dynamic twist into slashes, lean on dash/cleave, recoil on hit)
        float swingDir = p.SwingCombo == 0 ? 1f : -1f;
        float swingTwist = p.SwingTimer > 0f
            ? swingCurve * (p.IsCleaveSwing ? 0.62f : 0.44f) * swingDir
            : 0f;
        float torsoTwist = -stridePhase * 0.12f * move + swingTwist;
        float torsoPitch = 0.14f * move
            + dashBlend * 0.34f
            + (p.IsWhirlwinding ? 0.18f : 0f)
            + (p.IsCleaveSwing ? swingCurve * 0.24f : swingCurve * 0.10f)
            - castPulse * 0.16f
            - recoil * 0.24f;
        float torsoRoll = -hipRoll * 0.65f + (p.SwingTimer > 0f ? swingCurve * 0.08f * swingDir : 0f);

        Matrix propScale = Matrix.CreateScale(0.91f, 1.07f, 0.91f);
        Matrix root = propScale
            * Matrix.CreateRotationZ(hipRoll)
            * Matrix.CreateRotationY(yaw)
            * Matrix.CreateTranslation(p.Position + new Vector3(0f, walkBob + crouchOffset, 0f))
            * Matrix.CreateTranslation(Vector3.Transform(new Vector3(hipSwayX, 0f, 0f), Matrix.CreateRotationY(yaw)));
        Matrix upperBody = Matrix.CreateRotationZ(torsoRoll)
            * Matrix.CreateRotationX(torsoPitch)
            * Matrix.CreateRotationY(torsoTwist)
            * Matrix.CreateTranslation(0f, 0.92f + breathe * 0.014f, 0f)
            * root;

        bool hitFlash = p.HitFlashTimer > 0f;
        Color steel = hitFlash ? new Color(255, 130, 130) : new Color(188, 192, 200);
        Color darkSteel = hitFlash ? new Color(255, 100, 100) : new Color(112, 116, 126);
        Color leather = new(196, 178, 162);
        Color crimson = hitFlash ? Color.White : new Color(116, 28, 34);
        Color goldTrim = new(172, 140, 82);
        Color weaponGlow = combat.GetWeaponGlowColor();
        Vector3 hitEmissive = hitFlash ? new Vector3(0.55f, 0.1f, 0.1f) : Vector3.Zero;

        // Articulated Legs: Hip + Thigh + Knee Poleyn + Shin Greave + Sculpted Armored Sabaton
        void DrawArmoredLeg(float sideX, float phaseSign)
        {
            float hipAngle = stride * phaseSign + (dashBlend * 0.32f * phaseSign) + (p.IsWhirlwinding ? 0.16f * phaseSign : 0f);
            float forwardLift = MathF.Max(0f, liftPhase * phaseSign) * move;
            float kneeBend = (MathF.Max(0f, -hipAngle) * 0.62f) + forwardLift * 0.42f + dashBlend * 0.32f + (p.IsWhirlwinding ? 0.28f : 0.06f);
            float anklePitch = -(hipAngle + kneeBend) * 0.48f;

            const float thighW = 0.29f;
            const float shinW = 0.24f;
            Matrix hip = Matrix.CreateRotationX(hipAngle) * Matrix.CreateTranslation(sideX, 0.84f, 0f) * root;
            DrawLit(_limbMesh, Matrix.CreateScale(thighW, 0.44f, thighW) * Matrix.CreateTranslation(0f, -0.20f, 0f) * hip, _leatherTex, leather, hitEmissive, 22f);

            Matrix knee = Matrix.CreateRotationX(kneeBend) * Matrix.CreateTranslation(0f, -0.42f, 0.03f) * hip;
            DrawLit(_sphereMesh, Matrix.CreateScale(0.19f, 0.18f, 0.21f) * knee, _metalTex, steel, hitEmissive, 76f);
            DrawLit(_limbMesh, Matrix.CreateScale(shinW, 0.42f, shinW) * Matrix.CreateTranslation(0f, -0.21f, -0.02f) * knee, _metalTex, steel, hitEmissive, 68f);

            Matrix ankle = Matrix.CreateRotationX(anklePitch) * Matrix.CreateTranslation(0f, -0.40f, 0.05f) * knee;
            DrawLit(_sabatonMesh, Matrix.CreateScale(0.86f, 0.82f, 0.92f) * ankle, _metalTex, darkSteel, hitEmissive, 68f);
        }

        const float hipSpread = 0.16f;
        DrawArmoredLeg(-hipSpread, 1f);
        DrawArmoredLeg(hipSpread, -1f);

        // Battle Tasset Skirt + Fitted Side Tasset Plates + Leather Waist Belt, Buckle & Side Pouches
        DrawLit(_robeMesh, Matrix.CreateScale(0.58f, 0.46f, 0.54f) * Matrix.CreateRotationX(-torsoPitch * 0.35f) * Matrix.CreateTranslation(0f, 0.52f, 0f) * root, _clothTex, crimson, hitEmissive, 14f);
        const float tassetX = 0.24f;
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(0.24f, 0.36f, 0.26f) * Matrix.CreateRotationZ(0.18f) * Matrix.CreateTranslation(-tassetX, 0.78f, 0.04f) * root, _metalTex, darkSteel, hitEmissive, 70f);
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(0.24f, 0.36f, 0.26f) * Matrix.CreateRotationZ(-0.18f) * Matrix.CreateTranslation(tassetX, 0.78f, 0.04f) * root, _metalTex, darkSteel, hitEmissive, 70f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.56f, 0.13f, 0.44f) * Matrix.CreateTranslation(0f, 0.92f, 0f) * root, _leatherTex, leather, hitEmissive, 22f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.13f, 0.12f, 0.08f) * Matrix.CreateTranslation(0f, 0.92f, 0.21f) * root, _metalTex, goldTrim, Vector3.Zero, 82f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.10f, 0.14f, 0.09f) * Matrix.CreateTranslation(-0.26f, 0.87f, 0.10f) * root, _leatherTex, leather, hitEmissive, 20f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.10f, 0.14f, 0.09f) * Matrix.CreateTranslation(0.26f, 0.87f, 0.10f) * root, _leatherTex, leather, hitEmissive, 20f);

        // Sculpted Gothic Cuirass Breastplate + Diagonal Leather Baldric + Gorget Collar + Cape Clasps
        DrawLit(_cuirassMesh, Matrix.CreateScale(0.82f, 0.86f, 0.78f) * Matrix.CreateTranslation(0f, 0.34f, 0f) * upperBody, _metalTex, steel, hitEmissive, 82f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.085f, 0.74f, 0.46f) * Matrix.CreateRotationZ(0.56f) * Matrix.CreateTranslation(0.01f, 0.34f, 0.01f) * upperBody, _leatherTex, leather, hitEmissive, 20f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.34f, 0.17f, 0.34f) * Matrix.CreateTranslation(0f, 0.74f, 0f) * upperBody, _metalTex, darkSteel, hitEmissive, 68f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.075f) * Matrix.CreateTranslation(-0.20f, 0.67f, 0.15f) * upperBody, _metalTex, goldTrim, hitEmissive, 86f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.075f) * Matrix.CreateTranslation(0.20f, 0.67f, 0.15f) * upperBody, _metalTex, goldTrim, hitEmissive, 86f);

        // Form-Fitting Historical Gothic Pauldrons
        float shoulderLift = breathe * 0.015f + castPulse * 0.06f;
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(0.37f, 0.34f, 0.39f) * Matrix.CreateRotationZ(0.24f) * Matrix.CreateTranslation(-0.37f, 0.60f + shoulderLift, 0f) * upperBody, _metalTex, steel, hitEmissive, 84f);
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(0.37f, 0.34f, 0.39f) * Matrix.CreateRotationZ(-0.24f) * Matrix.CreateTranslation(0.37f, 0.60f + shoulderLift, 0f) * upperBody, _metalTex, steel, hitEmissive, 84f);

        // Sculpted Gothic Armet / Sallet Knight Helm (realistic head-to-body ratio & recessed visor slit)
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.19f, 0.18f, 0.19f) * Matrix.CreateTranslation(0f, 0.83f, 0.01f) * upperBody, _metalTex, darkSteel, hitEmissive, 54f);
        float headYaw = -torsoTwist * 0.55f + MathF.Sin(totalTime * 1.1f) * 0.04f * (1f - move);
        float headPitch = -torsoPitch * 0.45f - recoil * 0.20f + breathe * 0.025f;
        Matrix head = Matrix.CreateRotationX(headPitch) * Matrix.CreateRotationY(headYaw) * Matrix.CreateTranslation(0f, 0.98f, 0.02f) * upperBody;
        DrawLit(_knightHelmMesh, Matrix.CreateScale(0.88f) * head, _metalTex, steel, hitEmissive, 86f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.026f, 0.065f, 0.34f) * Matrix.CreateRotationX(-0.12f) * Matrix.CreateTranslation(0f, 0.21f, -0.02f) * head, _metalTex, goldTrim, hitEmissive, 88f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.20f, 0.030f, 0.038f) * Matrix.CreateTranslation(0f, 0.024f, 0.174f) * head, _whiteTex, new Color(12, 14, 20), specularPower: 12f);

        // 3-Segment Sculpted Curved Crimson Cape (rippled drapery folds + trim)
        float capePhase = p.WalkCycle * 1.05f + totalTime * 2.4f;
        float capeFlare = 0.16f + move * 0.30f + dashBlend * 0.62f + (p.IsWhirlwinding ? 0.55f : 0f);
        float waveAmp = 0.06f + move * 0.08f + dashBlend * 0.07f;
        float w1 = MathF.Sin(capePhase) * waveAmp;
        float w2 = MathF.Sin(capePhase - 1.15f) * (waveAmp * 1.35f);
        float w3 = MathF.Sin(capePhase - 2.30f) * (waveAmp * 1.65f);
        const float capeW = 0.86f;

        Matrix cape1 = Matrix.CreateRotationX(-(capeFlare + w1)) * Matrix.CreateTranslation(0f, 0.68f, -0.22f) * upperBody;
        DrawLit(_capeSegmentMesh, Matrix.CreateScale(0.66f * capeW, 0.44f, 1.0f) * cape1, _clothTex, crimson, hitEmissive, 12f);
        Matrix cape2 = Matrix.CreateRotationX(-(0.12f + dashBlend * 0.18f + w2)) * Matrix.CreateTranslation(0f, -0.43f, 0f) * cape1;
        DrawLit(_capeSegmentMesh, Matrix.CreateScale(0.76f * capeW, 0.46f, 1.0f) * cape2, _clothTex, crimson, hitEmissive, 12f);
        Matrix cape3 = Matrix.CreateRotationX(-(0.10f + dashBlend * 0.14f + w3)) * Matrix.CreateTranslation(0f, -0.45f, 0f) * cape2;
        DrawLit(_capeSegmentMesh, Matrix.CreateScale(0.86f * capeW, 0.36f, 1.0f) * cape3, _clothTex, crimson, hitEmissive, 12f);
        DrawLit(_capeSegmentMesh, Matrix.CreateScale(0.87f * capeW, 0.05f, 1.04f) * Matrix.CreateTranslation(0f, -0.32f, 0f) * cape3, _metalTex, goldTrim, hitEmissive, 76f);

        // Left Arm (Articulated Shoulder + Elbow Couter + Armored Gauntlet) + Sculpted Heater Kite Shield
        float leftArmPitch = 0.28f - stride * 0.34f + recoil * 0.45f + castPulse * 0.65f - swingCurve * 0.25f + dashBlend * 0.40f;
        float leftArmYaw = 0.16f + recoil * 0.35f + (p.IsWhirlwinding ? -0.45f : 0f);
        float leftElbowBend = 0.68f + recoil * 0.25f + move * 0.14f;
        const float armX = 0.38f;
        const float upperArmW = 0.22f;
        const float foreArmW = 0.19f;
        const float elbowS = 0.15f;
        const float gauntletS = 0.76f;

        Matrix leftShoulder = Matrix.CreateRotationX(leftArmPitch) * Matrix.CreateRotationY(leftArmYaw) * Matrix.CreateTranslation(-armX, 0.54f, 0.04f) * upperBody;
        DrawLit(_limbMesh, Matrix.CreateScale(upperArmW, 0.38f, upperArmW) * Matrix.CreateTranslation(0f, -0.18f, 0f) * leftShoulder, _metalTex, darkSteel, hitEmissive, 58f);
        Matrix leftForearm = Matrix.CreateRotationX(leftElbowBend) * Matrix.CreateTranslation(0f, -0.34f, 0f) * leftShoulder;
        DrawLit(_sphereMesh, Matrix.CreateScale(elbowS) * leftForearm, _metalTex, steel, hitEmissive, 76f);
        DrawLit(_limbMesh, Matrix.CreateScale(foreArmW, 0.34f, foreArmW) * Matrix.CreateTranslation(0f, -0.16f, 0f) * leftForearm, _metalTex, steel, hitEmissive, 72f);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gauntletS) * Matrix.CreateTranslation(0f, -0.31f, 0.03f) * leftForearm, _metalTex, darkSteel, hitEmissive, 76f);

        Matrix shieldWorld = Matrix.CreateScale(0.90f)
            * Matrix.CreateRotationY(MathHelper.Pi + 0.35f)
            * Matrix.CreateTranslation(-0.12f, -0.18f, 0.12f)
            * leftForearm;
        DrawLit(_kiteShieldMesh, shieldWorld, _metalTex, new Color(92, 96, 108), hitEmissive, 78f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.045f, 0.58f, 0.075f) * Matrix.CreateTranslation(0.075f, 0.02f, 0f) * shieldWorld, _metalTex, goldTrim, Vector3.Zero, 86f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.045f, 0.075f, 0.38f) * Matrix.CreateTranslation(0.075f, 0.14f, 0f) * shieldWorld, _metalTex, goldTrim, Vector3.Zero, 86f);

        // Right Arm (Articulated Shoulder + Elbow Couter + Armored Gauntlet + Wrist Snap) + Forged Greatsword
        float rightShoulderPitch;
        float rightShoulderYaw;
        float rightElbowBend;
        float wristSnap;

        if (p.IsWhirlwinding)
        {
            rightShoulderPitch = 1.48f;
            rightShoulderYaw = 0.24f;
            rightElbowBend = 0.18f;
            wristSnap = 0.42f;
        }
        else if (p.SwingTimer > 0f)
        {
            float cleaveScale = p.IsCleaveSwing ? 1.25f : 1.0f;
            rightShoulderPitch = 0.35f + swingCurve * 1.15f * cleaveScale;
            rightShoulderYaw = (-0.18f + swingCurve * 1.18f * cleaveScale) * swingDir;
            rightElbowBend = MathHelper.Lerp(0.55f, 0.12f, Math.Clamp(swingCurve + 0.35f, 0f, 1f));
            wristSnap = 0.28f + swingCurve * 0.55f;
        }
        else if (p.CastAnimTimer > 0f)
        {
            rightShoulderPitch = 0.36f + castPulse * 2.15f;
            rightShoulderYaw = -0.18f + castPulse * 0.25f;
            rightElbowBend = 0.38f - castPulse * 0.20f;
            wristSnap = 0.32f - castPulse * 0.25f;
        }
        else
        {
            rightShoulderPitch = 0.32f + stride * 0.34f - dashBlend * 0.65f + breathe * 0.04f;
            rightShoulderYaw = -0.18f - dashBlend * 0.15f;
            rightElbowBend = 0.42f + move * 0.16f - dashBlend * 0.22f;
            wristSnap = 0.34f + move * 0.12f;
        }

        Matrix rightShoulder = Matrix.CreateRotationX(rightShoulderPitch)
            * Matrix.CreateRotationY(rightShoulderYaw)
            * Matrix.CreateTranslation(armX, 0.54f, 0.06f)
            * upperBody;
        DrawLit(_limbMesh, Matrix.CreateScale(upperArmW, 0.38f, upperArmW) * Matrix.CreateTranslation(0f, -0.16f, 0f) * rightShoulder, _metalTex, darkSteel, hitEmissive, 58f);

        Matrix rightForearm = Matrix.CreateRotationX(rightElbowBend) * Matrix.CreateTranslation(0f, -0.34f, 0f) * rightShoulder;
        DrawLit(_sphereMesh, Matrix.CreateScale(elbowS) * rightForearm, _metalTex, steel, hitEmissive, 76f);
        DrawLit(_limbMesh, Matrix.CreateScale(foreArmW, 0.32f, foreArmW) * Matrix.CreateTranslation(0f, -0.14f, 0.02f) * rightForearm, _metalTex, steel, hitEmissive, 72f);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gauntletS) * Matrix.CreateTranslation(0f, -0.29f, 0.04f) * rightForearm, _metalTex, darkSteel, hitEmissive, 76f);

        Matrix weaponPivot = Matrix.CreateRotationX(wristSnap) * Matrix.CreateTranslation(0f, -0.28f, 0.04f) * rightForearm;
        DrawLit(_sphereMesh, Matrix.CreateScale(0.10f) * Matrix.CreateTranslation(0f, -0.26f, 0f) * weaponPivot, _metalTex, goldTrim, specularPower: 82f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.055f, 0.40f, 0.055f) * Matrix.CreateTranslation(0f, -0.06f, 0f) * weaponPivot, _leatherTex, leather, specularPower: 18f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.44f, 0.06f, 0.075f) * Matrix.CreateTranslation(0f, 0.15f, 0f) * weaponPivot, _metalTex, goldTrim, specularPower: 86f);
        Color bladeCol = Color.Lerp(new Color(204, 210, 220), weaponGlow, 0.38f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateScale(0.84f, 0.96f, 0.85f) * Matrix.CreateTranslation(0f, 0.17f, 0f) * weaponPivot, _metalTex, bladeCol, weaponGlow.ToVector3() * 0.14f, 96f);
    }

    private void DrawEnemy(EnemyEntity e, bool isHovered, float totalTime)
    {
        float deathProgress = e.IsDead ? 1f - Math.Clamp(e.DeathTimer / 0.56f, 0f, 1f) : 0f;
        float deathFall = deathProgress * deathProgress; // Accelerating gravity collapse
        float riseT = e.SpawnRiseTimer > 0f ? Math.Clamp(e.SpawnRiseTimer / 0.45f, 0f, 1f) : 0f;
        float riseOffset = -(riseT * riseT) * 1.45f; // Ease-out emerge from crypt floor

        float move = e.IsDead ? 0f : e.MoveBlend;
        float phase = e.Id * 1.73f;
        float breathe = !e.IsDead ? MathF.Sin(totalTime * 2.6f + phase) : 0f;
        float stridePhase = !e.IsDead ? MathF.Sin(e.WalkCycle) : 0f;
        float liftPhase = !e.IsDead ? MathF.Cos(e.WalkCycle) : 0f;
        float stride = stridePhase * 0.52f * move;
        float bob = !e.IsDead
            ? (MathF.Abs(stridePhase) * 0.075f * move + breathe * 0.018f * (1f - move)) * e.Scale
            : -deathFall * 0.24f * e.Scale;
        float recoil = !e.IsDead && e.HitRecoilTimer > 0f
            ? MathF.Sin(Math.Clamp(e.HitRecoilTimer / 0.24f, 0f, 1f) * MathF.PI)
            : 0f;

        // Crumpling fall with randomized side roll instead of stiff board tilt
        Matrix deathTransform = e.IsDead
            ? Matrix.CreateRotationZ(deathFall * 0.38f * e.DeathRollSign)
              * Matrix.CreateRotationX(deathFall * (MathHelper.PiOver2 * 0.94f))
            : Matrix.CreateRotationX(-riseT * 0.35f);

        Matrix root = Matrix.CreateScale(e.Scale)
            * deathTransform
            * Matrix.CreateRotationY(e.FacingYaw)
            * Matrix.CreateTranslation(e.Position + Vector3.Up * (bob + riseOffset));

        bool flash = e.HitFlashTimer > 0f;
        bool chilled = e.ChillTimer > 0f;

        Vector3 emissive = flash
            ? new Vector3(0.85f, 0.25f, 0.2f)
            : chilled
                ? new Vector3(0.08f, 0.34f, 0.58f)
                : isHovered
                    ? new Vector3(0.24f, 0.12f, 0.08f)
                    : Vector3.Zero;

        Color Tint(Color c)
        {
            if (flash) return Color.White;
            if (chilled) return Color.Lerp(c, new Color(110, 215, 255), 0.52f);
            return c;
        }

        float attackT = !e.IsDead && e.AttackAnimTimer > 0f
            ? 1f - (e.AttackAnimTimer / MathF.Max(0.01f, e.AttackAnimDuration))
            : 0f;
        bool attacking = !e.IsDead && e.AttackAnimTimer > 0f;

        switch (e.Kind)
        {
            case EnemyKind.SkeletonWarrior:
                DrawSkeletonWarrior(root, stride, liftPhase, move, breathe, recoil, attacking ? EvaluateSwingCurve(attackT) : 0f, deathFall, e.IsElite, Tint, emissive);
                break;

            case EnemyKind.CultistWarlock:
                DrawCultistWarlock(root, stridePhase, move, breathe, recoil, attacking ? EvaluateSwingCurve(attackT) : 0f, e.Id, totalTime, Tint, emissive);
                break;

            case EnemyKind.AbyssalBrute:
                DrawAbyssalBrute(root, stride, liftPhase, move, breathe, recoil, attacking ? EvaluateSlamCurve(attackT) : 0f, deathFall, Tint, emissive);
                break;

            case EnemyKind.CryptWardenBoss:
                DrawCryptWardenBoss(root, stride, liftPhase, move, breathe, recoil, attacking, attackT, e.IsSpecialAttack, totalTime, Tint, emissive);
                break;
        }
    }

    private void DrawSkeletonWarrior(Matrix root, float stride, float liftPhase, float move, float breathe, float recoil, float swingCurve, float deathFall, bool isElite, Func<Color, Color> tint, Vector3 emissive)
    {
        root = Matrix.CreateScale(0.90f, 1.06f, 0.90f) * root;

        Color bone = tint(isElite ? new Color(218, 198, 160) : new Color(204, 196, 180));
        Color darkBone = tint(new Color(132, 124, 112));
        Color rustMetal = tint(isElite ? new Color(172, 136, 76) : new Color(108, 102, 98));
        Color wornLeather = tint(new Color(86, 68, 56));
        Color rag = tint(new Color(66, 54, 48));

        // Articulated bony legs with knee bend, undead shuffle & rusted sabatons
        void DrawBoneLeg(float sideX, float phaseSign)
        {
            float hipAngle = stride * phaseSign + deathFall * 0.45f * phaseSign;
            float kneeBend = MathF.Max(0f, -hipAngle) * 0.55f + MathF.Max(0f, liftPhase * phaseSign) * 0.35f * move + deathFall * 0.65f + 0.08f;
            Matrix hip = Matrix.CreateRotationX(hipAngle) * Matrix.CreateTranslation(sideX, 0.80f, 0f) * root;
            DrawLit(_limbMesh, Matrix.CreateScale(0.16f, 0.42f, 0.16f) * Matrix.CreateTranslation(0f, -0.20f, 0f) * hip, _boneTex, bone, emissive, 20f);
            Matrix knee = Matrix.CreateRotationX(kneeBend) * Matrix.CreateTranslation(0f, -0.40f, 0f) * hip;
            DrawLit(_sphereMesh, Matrix.CreateScale(0.14f) * knee, _boneTex, darkBone, emissive, 18f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.13f, 0.40f, 0.13f) * Matrix.CreateTranslation(0f, -0.20f, 0f) * knee, _boneTex, bone, emissive, 20f);
            const float bootS = 0.72f;
            DrawLit(_sabatonMesh, Matrix.CreateScale(bootS, bootS * 0.90f, bootS * 1.04f) * Matrix.CreateTranslation(0f, -0.38f, 0.04f) * knee, _metalTex, rustMetal, emissive, 48f);
        }

        const float legX = 0.15f;
        DrawBoneLeg(-legX, 1f);
        DrawBoneLeg(legX, -1f);

        // Pelvis + leather waist belt & rusted buckle + tattered loincloth
        DrawLit(_sphereMesh, Matrix.CreateScale(0.40f, 0.20f, 0.28f) * Matrix.CreateTranslation(0f, 0.82f, 0f) * root, _boneTex, darkBone, emissive, 18f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.46f, 0.10f, 0.33f) * Matrix.CreateTranslation(0f, 0.86f, 0f) * root, _leatherTex, wornLeather, emissive, 18f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.11f, 0.10f, 0.07f) * Matrix.CreateTranslation(0f, 0.86f, 0.17f) * root, _metalTex, rustMetal, emissive, 54f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.28f, 0.42f, 0.05f) * Matrix.CreateRotationX(0.14f + move * 0.18f) * Matrix.CreateTranslation(0f, 0.64f, 0.15f) * root, _clothTex, rag, emissive, 8f);

        // Hunched undead upper torso with shuffle roll, slash twist, and hit recoil
        float upperPitch = 0.12f + move * 0.12f + swingCurve * 0.18f - recoil * 0.32f;
        float upperTwist = -stride * 0.22f + swingCurve * 0.48f;
        float upperRoll = stride * 0.10f;
        Matrix upper = Matrix.CreateRotationZ(upperRoll)
            * Matrix.CreateRotationX(upperPitch)
            * Matrix.CreateRotationY(upperTwist)
            * Matrix.CreateTranslation(0f, 0.88f + breathe * 0.015f, 0f)
            * root;

        DrawLit(_cylinderMesh, Matrix.CreateScale(0.12f, 0.66f, 0.12f) * Matrix.CreateTranslation(0f, 0.26f, -0.05f) * upper, _boneTex, darkBone, emissive, 22f);
        for (int r = 0; r < 3; r++)
        {
            float y = 0.16f + r * 0.14f;
            float w = 0.44f + r * 0.05f;
            DrawLit(_cylinderMesh, Matrix.CreateScale(w, 0.075f, 0.29f) * Matrix.CreateTranslation(0f, y, 0.02f) * upper, _boneTex, bone, emissive, 24f);
        }
        // Bony clavicles + sleek close-fitting rusted shoulder guard
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.06f, 0.56f, 0.06f) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateTranslation(0f, 0.52f, 0.06f) * upper, _boneTex, bone, emissive, 24f);
        const float pScale = 0.28f;
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(pScale, pScale * 0.86f, pScale) * Matrix.CreateRotationZ(0.28f) * Matrix.CreateTranslation(-0.30f, 0.53f, 0f) * upper, _metalTex, rustMetal, emissive, 54f);

        // Cervical spine + Sculpted Anatomical Skull (realistic proportions & subtle recessed eyes)
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.095f, 0.18f, 0.095f) * Matrix.CreateTranslation(0f, 0.62f, -0.02f) * upper, _boneTex, darkBone, emissive, 20f);
        Matrix skull = Matrix.CreateRotationX(-upperPitch * 0.45f - recoil * 0.22f + breathe * 0.04f)
            * Matrix.CreateRotationY(-upperTwist * 0.45f)
            * Matrix.CreateTranslation(0f, 0.79f, 0.04f)
            * upper;
        const float skullS = 0.88f;
        const float eyeS = 0.038f;
        DrawLit(_skullMesh, Matrix.CreateScale(skullS) * skull, _boneTex, bone, emissive, 30f);
        DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(-0.060f * skullS, 0.014f * skullS, 0.150f * skullS) * skull, _whiteTex, new Color(110, 245, 130), new Vector3(0.22f, 0.72f, 0.26f));
        DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(0.060f * skullS, 0.014f * skullS, 0.150f * skullS) * skull, _whiteTex, new Color(110, 245, 130), new Vector3(0.22f, 0.72f, 0.26f));

        // Left arm + Rusted Gauntlet + Iron-rimmed Buckler
        const float armX = 0.30f;
        const float gauntS = 0.62f;
        Matrix leftArm = Matrix.CreateRotationZ(-deathFall * 0.85f)
            * Matrix.CreateRotationX(0.38f + move * 0.22f - stride * 0.25f - swingCurve * 0.22f + recoil * 0.35f)
            * Matrix.CreateTranslation(-armX, 0.44f, 0.06f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.13f, 0.56f, 0.13f) * Matrix.CreateTranslation(0f, -0.24f, 0f) * leftArm, _boneTex, bone, emissive);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gauntS) * Matrix.CreateTranslation(0f, -0.46f, 0.03f) * leftArm, _metalTex, rustMetal, emissive, 52f);
        const float shieldS = 0.48f;
        DrawLit(_cylinderMesh, Matrix.CreateScale(shieldS, 0.08f, shieldS) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateTranslation(-0.11f, -0.26f, 0.15f) * leftArm, _metalTex, rustMetal, emissive, 52f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.14f, 0.14f, 0.10f) * Matrix.CreateTranslation(-0.16f, -0.26f, 0.15f) * leftArm, _metalTex, new Color(160, 152, 140), emissive, 68f);

        // Right arm + Rusted Gauntlet + Forged Notched Broadsword
        Matrix rightArm = Matrix.CreateRotationZ(deathFall * 0.85f)
            * Matrix.CreateRotationX(0.36f + stride * 0.32f + swingCurve * 1.42f)
            * Matrix.CreateRotationY(-0.12f + swingCurve * 0.65f)
            * Matrix.CreateTranslation(armX, 0.44f, 0.08f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.13f, 0.56f, 0.13f) * Matrix.CreateTranslation(0f, -0.24f, 0f) * rightArm, _boneTex, bone, emissive);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gauntS) * Matrix.CreateTranslation(0f, -0.46f, 0.04f) * rightArm, _metalTex, rustMetal, emissive, 52f);
        Matrix sword = Matrix.CreateScale(0.66f) * Matrix.CreateRotationX(0.30f + swingCurve * 0.48f) * Matrix.CreateTranslation(0f, -0.44f, 0.06f) * rightArm;
        DrawLit(_boxMesh, Matrix.CreateScale(0.38f, 0.07f, 0.07f) * Matrix.CreateTranslation(0f, 0.06f, 0f) * sword, _metalTex, rustMetal, emissive, 48f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateTranslation(0f, 0.08f, 0f) * sword, _metalTex, rustMetal, emissive, 62f);
    }

    private void DrawCultistWarlock(Matrix root, float stridePhase, float move, float breathe, float recoil, float castCurve, int id, float totalTime, Func<Color, Color> tint, Vector3 emissive)
    {
        root = Matrix.CreateScale(0.88f, 1.07f, 0.88f) * root;

        Color robe = tint(new Color(64, 32, 74));
        Color darkRobe = tint(new Color(36, 20, 44));
        Color darkLeather = tint(new Color(48, 34, 42));
        Color goldTrim = new(168, 138, 82);
        Color arcane = new(205, 88, 245);

        // Eerie gliding robe sway + subtle arcane hover when moving
        float robeSway = stridePhase * 0.065f * move + MathF.Sin(totalTime * 2.0f + id) * 0.02f;
        float glideLean = move * 0.12f - recoil * 0.28f + castCurve * 0.16f;
        Matrix body = Matrix.CreateRotationZ(robeSway) * Matrix.CreateRotationX(glideLean) * root;

        DrawLit(_robeMesh, Matrix.CreateScale(0.94f, 1.18f, 0.94f) * body, _clothTex, robe, emissive, 14f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.14f, 0.96f, 0.04f) * Matrix.CreateTranslation(0f, 0.62f, 0.29f) * body, _clothTex, goldTrim, emissive, 20f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.56f, 0.12f, 0.50f) * Matrix.CreateTranslation(0f, 1.06f, 0f) * body, _leatherTex, darkLeather, emissive, 20f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.12f, 0.12f, 0.08f) * Matrix.CreateTranslation(0f, 1.06f, 0.25f) * body, _metalTex, goldTrim, emissive, 74f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.12f, 0.16f, 0.12f) * Matrix.CreateTranslation(-0.29f, 0.94f, 0.07f) * body, _whiteTex, arcane, new Vector3(0.55f, 0.18f, 0.72f), 88f);

        Matrix upper = Matrix.CreateRotationY(castCurve * 0.34f - robeSway * 0.8f)
            * Matrix.CreateTranslation(0f, 1.28f + breathe * 0.02f, 0f)
            * body;
        DrawLit(_torsoMesh, Matrix.CreateScale(0.68f, 0.64f, 0.64f) * upper, _clothTex, robe, emissive, 14f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.58f, 0.28f, 0.54f) * Matrix.CreateTranslation(0f, 0.22f, 0f) * upper, _clothTex, darkRobe, emissive, 16f);

        // Curved flowing back ritual mantle
        float cloakFlare = 0.18f + move * 0.22f + MathF.Sin(totalTime * 2.8f + id) * 0.06f;
        Matrix backCloak = Matrix.CreateRotationX(-cloakFlare) * Matrix.CreateTranslation(0f, 0.22f, -0.21f) * upper;
        DrawLit(_capeSegmentMesh, Matrix.CreateScale(0.64f, 1.12f, 1.0f) * backCloak, _clothTex, darkRobe, emissive, 12f);

        // Sculpted Gothic Pointed Hood/Cowl with realistic head ratio & recessed eyes
        Matrix hood = Matrix.CreateRotationX(-glideLean * 0.5f - recoil * 0.25f + breathe * 0.04f)
            * Matrix.CreateRotationY(-castCurve * 0.20f)
            * Matrix.CreateTranslation(0f, 0.45f, 0.02f)
            * upper;
        const float hoodS = 0.92f;
        const float eyeS = 0.036f;
        DrawLit(_cultistHoodMesh, Matrix.CreateScale(hoodS) * hood, _clothTex, darkRobe, emissive, 14f);
        DrawLit(_skullMesh, Matrix.CreateScale(0.64f * hoodS) * Matrix.CreateTranslation(0f, -0.02f, 0.03f) * hood, _whiteTex, new Color(10, 7, 16), specularPower: 8f);
        DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(-0.052f * hoodS, 0.005f, 0.160f * hoodS) * hood, _whiteTex, arcane, new Vector3(0.65f, 0.22f, 0.82f));
        DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(0.052f * hoodS, 0.005f, 0.160f * hoodS) * hood, _whiteTex, arcane, new Vector3(0.65f, 0.22f, 0.82f));

        // Left gesturing arcane arm + dark gloved hand
        const float armX = 0.34f;
        const float armW = 0.19f;
        const float gloveS = 0.68f;
        Matrix leftArm = Matrix.CreateRotationX(0.45f + castCurve * 0.85f + breathe * 0.06f)
            * Matrix.CreateRotationZ(-0.12f - MathF.Max(0f, castCurve) * 0.22f)
            * Matrix.CreateTranslation(-armX, -0.04f, 0.12f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(armW, 0.56f, armW) * Matrix.CreateTranslation(0f, -0.18f, 0f) * leftArm, _clothTex, robe, emissive);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gloveS) * Matrix.CreateTranslation(0f, -0.44f, 0.03f) * leftArm, _leatherTex, darkLeather, emissive, 20f);

        // Staff arm + gloved hand
        Matrix staffArm = Matrix.CreateRotationX(0.22f + castCurve * 1.15f + breathe * 0.05f)
            * Matrix.CreateTranslation(armX + 0.02f, 0.00f, 0.14f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(armW, 0.56f, armW) * Matrix.CreateTranslation(0f, -0.18f, 0f) * staffArm, _clothTex, robe, emissive);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gloveS) * Matrix.CreateTranslation(0f, -0.44f, 0.03f) * staffArm, _leatherTex, darkLeather, emissive, 20f);

        // Gnarled Arcane Staff + Twin Horn Cradle + Faceted Crystal Orb
        Matrix staff = Matrix.CreateRotationX(castCurve * 0.35f) * Matrix.CreateTranslation(0.06f, -0.12f, 0.16f) * staffArm;
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.064f, 2.02f, 0.064f) * Matrix.CreateTranslation(0f, 0.22f, 0f) * staff, _metalTex, new Color(72, 58, 52), emissive, 34f);
        const float cradleS = 0.34f;
        DrawLit(_hornMesh, Matrix.CreateScale(cradleS) * Matrix.CreateTranslation(0f, 1.16f, 0f) * staff, _metalTex, goldTrim, emissive, 68f);
        DrawLit(_hornMesh, Matrix.CreateScale(-cradleS, cradleS, cradleS) * Matrix.CreateTranslation(0f, 1.16f, 0f) * staff, _metalTex, goldTrim, emissive, 68f);

        float orbBob = MathF.Sin(totalTime * 5f + id) * 0.07f + MathF.Abs(castCurve) * 0.12f;
        DrawLit(_crystalMesh,
            Matrix.CreateScale(0.28f + MathF.Max(0f, castCurve) * 0.10f) * Matrix.CreateRotationY(totalTime * (2.5f + MathF.Abs(castCurve) * 6f)) * Matrix.CreateTranslation(0f, 1.22f + orbBob, 0f) * staff,
            _whiteTex, arcane, new Vector3(0.68f, 0.22f, 0.85f), 90f);
    }

    private void DrawAbyssalBrute(Matrix root, float stride, float liftPhase, float move, float breathe, float recoil, float slamCurve, float deathFall, Func<Color, Color> tint, Vector3 emissive)
    {
        Color hide = tint(new Color(148, 136, 140));
        Color iron = tint(new Color(70, 68, 76));
        Color hornColor = tint(new Color(104, 86, 74));
        Vector3 magmaEmissive = emissive + new Vector3(0.14f, 0.04f, 0.01f);

        // Heavy stomping muscular legs with knee-bend, iron greaves & armored iron sabatons
        void DrawBruteLeg(float sideX, float phaseSign)
        {
            float hipAngle = stride * 0.78f * phaseSign + deathFall * 0.35f * phaseSign;
            float kneeBend = MathF.Max(0f, -hipAngle) * 0.48f + MathF.Max(0f, liftPhase * phaseSign) * 0.32f * move + 0.12f;
            Matrix hip = Matrix.CreateRotationX(hipAngle) * Matrix.CreateTranslation(sideX, 0.80f, 0f) * root;
            const float thighW = 0.42f;
            const float shinW = 0.36f;
            DrawLit(_limbMesh, Matrix.CreateScale(thighW, 0.48f, thighW) * Matrix.CreateTranslation(0f, -0.22f, 0f) * hip, _magmaSkinTex, hide, magmaEmissive, 22f);
            Matrix knee = Matrix.CreateRotationX(kneeBend) * Matrix.CreateTranslation(0f, -0.42f, 0.03f) * hip;
            DrawLit(_limbMesh, Matrix.CreateScale(shinW, 0.44f, shinW) * Matrix.CreateTranslation(0f, -0.18f, 0.02f) * knee, _metalTex, iron, emissive, 54f);
            const float bootS = 1.12f;
            DrawLit(_sabatonMesh, Matrix.CreateScale(bootS, bootS * 0.88f, bootS * 0.98f) * Matrix.CreateTranslation(0f, -0.36f, 0.06f) * knee, _metalTex, iron, emissive, 56f);
        }

        const float legX = 0.25f;
        DrawBruteLeg(-legX, 1f);
        DrawBruteLeg(legX, -1f);

        // Hunched hulking torso + fitted brutal iron shoulder guards + magma spine ridges
        float torsoPitch = 0.20f + move * 0.10f + slamCurve * 0.38f - recoil * 0.16f + breathe * 0.03f;
        float torsoRoll = stride * 0.16f;
        float torsoTwist = -stride * 0.18f + slamCurve * 0.26f;
        Matrix torso = Matrix.CreateRotationZ(torsoRoll)
            * Matrix.CreateRotationX(torsoPitch)
            * Matrix.CreateRotationY(torsoTwist)
            * Matrix.CreateTranslation(0f, 1.18f + breathe * 0.025f, 0.06f)
            * root;
        DrawLit(_torsoMesh, Matrix.CreateScale(1.24f, 1.12f, 1.12f) * torso, _magmaSkinTex, hide, magmaEmissive, 28f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.78f, 0.20f, 0.62f) * Matrix.CreateTranslation(0f, -0.36f, 0f) * torso, _metalTex, iron, emissive, 56f);
        const float pScale = 0.44f;
        const float pX = 0.56f;
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(pScale, pScale * 0.84f, pScale) * Matrix.CreateRotationZ(0.32f) * Matrix.CreateTranslation(-pX, 0.42f, 0.02f) * torso, _metalTex, iron, emissive, 62f);
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(pScale, pScale * 0.84f, pScale) * Matrix.CreateRotationZ(-0.32f) * Matrix.CreateTranslation(pX, 0.42f, 0.02f) * torso, _metalTex, iron, emissive, 62f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.30f, 0.36f, 0.30f) * Matrix.CreateRotationX(-0.65f) * Matrix.CreateTranslation(-0.18f, 0.36f, -0.28f) * torso, _metalTex, iron, magmaEmissive);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.30f, 0.36f, 0.30f) * Matrix.CreateRotationX(-0.65f) * Matrix.CreateTranslation(0.18f, 0.36f, -0.28f) * torso, _metalTex, iron, magmaEmissive);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.20f, 0.32f, 0.20f) * Matrix.CreateRotationX(-0.78f) * Matrix.CreateTranslation(0f, 0.14f, -0.34f) * torso, _whiteTex, new Color(245, 128, 42), new Vector3(0.62f, 0.22f, 0.05f));

        // Sculpted Feral Demon Head (roars back during slam wind-up, snaps forward on impact)
        Matrix head = Matrix.CreateRotationX(-torsoPitch * 0.45f - recoil * 0.18f + breathe * 0.04f)
            * Matrix.CreateRotationY(-torsoTwist * 0.45f)
            * Matrix.CreateTranslation(0f, 0.62f, 0.24f)
            * torso;
        const float headS = 0.94f;
        const float eyeS = 0.046f;
        DrawLit(_demonHeadMesh, Matrix.CreateScale(headS) * head, _magmaSkinTex, hide, magmaEmissive, 26f);
        DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(-0.085f * headS, 0.02f * headS, 0.208f * headS) * head, _whiteTex, new Color(255, 168, 48), new Vector3(0.82f, 0.36f, 0.08f));
        DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(0.085f * headS, 0.02f * headS, 0.208f * headS) * head, _whiteTex, new Color(255, 168, 48), new Vector3(0.82f, 0.36f, 0.08f));
        const float tuskS = 0.19f;
        const float hornS = 0.76f;
        DrawLit(_hornMesh, Matrix.CreateScale(tuskS) * Matrix.CreateRotationX(0.32f) * Matrix.CreateTranslation(0.085f * headS, -0.14f * headS, 0.24f * headS) * head, _boneTex, hornColor, emissive, 28f);
        DrawLit(_hornMesh, Matrix.CreateScale(-tuskS, tuskS, tuskS) * Matrix.CreateRotationX(0.32f) * Matrix.CreateTranslation(-0.085f * headS, -0.14f * headS, 0.24f * headS) * head, _boneTex, hornColor, emissive, 28f);
        DrawLit(_hornMesh, Matrix.CreateScale(hornS) * Matrix.CreateRotationZ(-0.22f) * Matrix.CreateTranslation(0.16f * headS, 0.13f * headS, 0.02f) * head, _boneTex, hornColor, emissive, 34f);
        DrawLit(_hornMesh, Matrix.CreateScale(-hornS, hornS, hornS) * Matrix.CreateRotationZ(0.22f) * Matrix.CreateTranslation(-0.16f * headS, 0.13f * headS, 0.02f) * head, _boneTex, hornColor, emissive, 34f);

        // Massive Articulated Arms + Iron Gauntlets + Heavy War-Maul
        const float armX = 0.58f;
        const float upperArmW = 0.36f;
        const float foreArmW = 0.31f;
        const float gauntS = 1.06f;
        Matrix leftArm = Matrix.CreateRotationZ(-deathFall * 0.7f)
            * Matrix.CreateRotationX(0.22f - stride * 0.42f - MathF.Min(0f, slamCurve) * 0.95f)
            * Matrix.CreateTranslation(-armX, 0.34f, 0.06f)
            * torso;
        DrawLit(_limbMesh, Matrix.CreateScale(upperArmW, 0.52f, upperArmW) * Matrix.CreateTranslation(0f, -0.22f, 0f) * leftArm, _magmaSkinTex, hide, magmaEmissive);
        Matrix leftForearm = Matrix.CreateRotationX(0.38f + move * 0.14f) * Matrix.CreateTranslation(0f, -0.44f, 0.02f) * leftArm;
        DrawLit(_limbMesh, Matrix.CreateScale(foreArmW, 0.48f, foreArmW) * Matrix.CreateTranslation(0f, -0.20f, 0.02f) * leftForearm, _metalTex, iron, emissive, 56f);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gauntS) * Matrix.CreateTranslation(0f, -0.42f, 0.05f) * leftForearm, _metalTex, iron, emissive, 62f);

        // Right arm: raises high overhead when slamCurve < 0, crashes down when slamCurve > 0
        float rightArmPitch = 0.26f + stride * 0.38f + (slamCurve < 0f ? slamCurve * -2.2f : slamCurve * 1.15f);
        Matrix rightArm = Matrix.CreateRotationZ(deathFall * 0.7f)
            * Matrix.CreateRotationX(rightArmPitch)
            * Matrix.CreateTranslation(armX, 0.34f, 0.08f)
            * torso;
        DrawLit(_limbMesh, Matrix.CreateScale(upperArmW, 0.52f, upperArmW) * Matrix.CreateTranslation(0f, -0.22f, 0f) * rightArm, _magmaSkinTex, hide, magmaEmissive);
        Matrix rightForearm = Matrix.CreateRotationX(0.32f + MathF.Max(0f, -slamCurve) * 0.35f) * Matrix.CreateTranslation(0f, -0.44f, 0.02f) * rightArm;
        DrawLit(_limbMesh, Matrix.CreateScale(foreArmW, 0.48f, foreArmW) * Matrix.CreateTranslation(0f, -0.20f, 0.02f) * rightForearm, _metalTex, iron, emissive, 56f);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gauntS) * Matrix.CreateTranslation(0f, -0.42f, 0.06f) * rightForearm, _metalTex, iron, emissive, 62f);

        Matrix maul = Matrix.CreateRotationX(0.42f + slamCurve * 0.45f) * Matrix.CreateTranslation(0f, -0.34f, 0.08f) * rightForearm;
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.11f, 1.72f, 0.11f) * Matrix.CreateTranslation(0f, 0.48f, 0f) * maul, _metalTex, iron, emissive, 52f);
        const float maulHead = 0.44f;
        DrawLit(_boxMesh, Matrix.CreateScale(maulHead, maulHead * 0.96f, maulHead) * Matrix.CreateTranslation(0f, 1.38f, 0f) * maul, _magmaSkinTex, hide, new Vector3(0.34f, 0.10f, 0.03f), 40f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.32f) * Matrix.CreateTranslation(0f, 1.58f, 0f) * maul, _metalTex, iron, new Vector3(0.32f, 0.10f, 0.03f));
    }

    private void DrawCryptWardenBoss(Matrix root, float stride, float liftPhase, float move, float breathe, float recoil, bool attacking, float attackT, bool isSpecial, float totalTime, Func<Color, Color> tint, Vector3 emissive)
    {
        root = Matrix.CreateScale(0.92f, 1.07f, 0.92f) * root;

        Color plate = tint(new Color(76, 74, 86));
        Color gold = tint(new Color(176, 142, 76));
        Color crimsonCloth = tint(new Color(98, 22, 28));
        Color skullBone = tint(new Color(214, 204, 188));
        Color bladeGlow = new(245, 78, 48);

        float swingCurve = attacking && !isSpecial ? EvaluateSwingCurve(attackT) : 0f;
        float ritualPulse = attacking && isSpecial ? MathF.Sin(SmoothStep(attackT) * MathF.PI) : 0f;

        // Pleated Royal Battle-Skirt + Gilded Waist Belt + Fitted Armored Tassets + Marching Greaves & Sabatons
        DrawLit(_robeMesh, Matrix.CreateScale(1.02f, 1.12f, 0.98f) * Matrix.CreateRotationZ(stride * 0.05f) * root, _clothTex, crimsonCloth, emissive, 14f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.72f, 0.15f, 0.58f) * Matrix.CreateTranslation(0f, 1.04f, 0f) * root, _metalTex, gold, emissive, 84f);
        const float tassetS = 0.36f;
        const float tassetX = 0.36f;
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(tassetS, tassetS * 1.15f, tassetS) * Matrix.CreateRotationZ(0.20f) * Matrix.CreateTranslation(-tassetX, 0.90f, 0.05f) * root, _metalTex, plate, emissive, 76f);
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(tassetS, tassetS * 1.15f, tassetS) * Matrix.CreateRotationZ(-0.20f) * Matrix.CreateTranslation(tassetX, 0.90f, 0.05f) * root, _metalTex, plate, emissive, 76f);

        const float legW = 0.27f;
        const float bootS = 1.02f;
        Matrix leftLeg = Matrix.CreateRotationX(stride * 0.62f + MathF.Max(0f, liftPhase) * 0.22f * move) * Matrix.CreateTranslation(-0.21f, 0.38f, 0.06f) * root;
        DrawLit(_limbMesh, Matrix.CreateScale(legW, 0.52f, legW) * leftLeg, _metalTex, plate, emissive, 70f);
        DrawLit(_sabatonMesh, Matrix.CreateScale(bootS) * Matrix.CreateTranslation(0f, -0.26f, 0.06f) * leftLeg, _metalTex, plate, emissive, 72f);

        Matrix rightLeg = Matrix.CreateRotationX(-stride * 0.62f + MathF.Max(0f, -liftPhase) * 0.22f * move) * Matrix.CreateTranslation(0.21f, 0.38f, 0.06f) * root;
        DrawLit(_limbMesh, Matrix.CreateScale(legW, 0.52f, legW) * rightLeg, _metalTex, plate, emissive, 70f);
        DrawLit(_sabatonMesh, Matrix.CreateScale(bootS) * Matrix.CreateTranslation(0f, -0.26f, 0.06f) * rightLeg, _metalTex, plate, emissive, 72f);

        // Towering Sculpted Dread-Plate Cuirass (regal, leaner grimdark proportions)
        float upperPitch = 0.08f * move + swingCurve * 0.22f - ritualPulse * 0.24f - recoil * 0.14f;
        float upperTwist = -stride * 0.14f + swingCurve * 0.54f;
        Matrix upper = Matrix.CreateRotationX(upperPitch)
            * Matrix.CreateRotationY(upperTwist)
            * Matrix.CreateTranslation(0f, 1.06f + breathe * 0.025f, 0f)
            * root;
        DrawLit(_cuirassMesh, Matrix.CreateScale(1.08f, 1.06f, 0.98f) * Matrix.CreateTranslation(0f, 0.38f, 0f) * upper, _metalTex, plate, emissive, 84f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.30f, 0.26f, 0.14f) * Matrix.CreateTranslation(0f, 0.36f, 0.34f) * upper, _whiteTex, bladeGlow, new Vector3(0.72f, 0.20f, 0.10f) * (1f + ritualPulse * 0.6f), 90f);

        // Fitted Fluted Gothic Pauldrons + Swept Shoulder Spikes
        float pLift = breathe * 0.02f + ritualPulse * 0.08f;
        const float pScale = 0.54f;
        const float pX = 0.52f;
        const float hornS = 0.48f;
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(pScale, pScale * 0.86f, pScale) * Matrix.CreateRotationZ(0.28f) * Matrix.CreateTranslation(-pX, 0.74f + pLift, 0f) * upper, _metalTex, plate, emissive, 86f);
        DrawLit(_layeredPauldronMesh, Matrix.CreateScale(pScale, pScale * 0.86f, pScale) * Matrix.CreateRotationZ(-0.28f) * Matrix.CreateTranslation(pX, 0.74f + pLift, 0f) * upper, _metalTex, plate, emissive, 86f);
        DrawLit(_hornMesh, Matrix.CreateScale(hornS) * Matrix.CreateRotationZ(-0.36f) * Matrix.CreateTranslation(pX + 0.06f, 0.82f + pLift, 0f) * upper, _metalTex, gold, emissive, 88f);
        DrawLit(_hornMesh, Matrix.CreateScale(-hornS, hornS, hornS) * Matrix.CreateRotationZ(0.36f) * Matrix.CreateTranslation(-(pX + 0.06f), 0.82f + pLift, 0f) * upper, _metalTex, gold, emissive, 88f);

        // Armored Gorget + Sculpted Dread Skull + Gilded Spiked Crown + Recessed Crimson Embers
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.30f, 0.20f, 0.30f) * Matrix.CreateTranslation(0f, 0.94f, 0.02f) * upper, _metalTex, plate, emissive, 74f);
        Matrix head = Matrix.CreateRotationX(-upperPitch * 0.45f - recoil * 0.18f - ritualPulse * 0.15f)
            * Matrix.CreateRotationY(-upperTwist * 0.50f)
            * Matrix.CreateTranslation(0f, 1.13f, 0.04f)
            * upper;
        const float skullS = 1.02f;
        const float eyeS = 0.052f;
        DrawLit(_skullMesh, Matrix.CreateScale(skullS, skullS * 1.03f, skullS) * head, _boneTex, skullBone, emissive, 34f);
        DrawLit(_crownMesh, Matrix.CreateScale(0.66f) * Matrix.CreateTranslation(0f, 0.15f, -0.01f) * head, _metalTex, gold, new Vector3(0.16f, 0.11f, 0.03f), 92f);
        DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(-0.070f * skullS, 0.018f * skullS, 0.168f * skullS) * head, _whiteTex, bladeGlow, new Vector3(0.85f, 0.20f, 0.12f));
        DrawLit(_sphereMesh, Matrix.CreateScale(eyeS) * Matrix.CreateTranslation(0.070f * skullS, 0.018f * skullS, 0.168f * skullS) * head, _whiteTex, bladeGlow, new Vector3(0.85f, 0.20f, 0.12f));

        // 2-Segment Sculpted Billowing Royal Mantle + Gilded Hem
        float mantlePhase = totalTime * 3.0f + move * 2.5f;
        float mWave1 = MathF.Sin(mantlePhase) * (0.08f + move * 0.06f + ritualPulse * 0.14f);
        float mWave2 = MathF.Sin(mantlePhase - 1.2f) * (0.12f + move * 0.08f + ritualPulse * 0.18f);
        const float capeW = 0.86f;
        Matrix cape1 = Matrix.CreateRotationX(-(0.24f + move * 0.18f + ritualPulse * 0.35f + mWave1)) * Matrix.CreateTranslation(0f, 0.74f, -0.29f) * upper;
        DrawLit(_capeSegmentMesh, Matrix.CreateScale(1.08f * capeW, 0.66f, 1.0f) * cape1, _clothTex, crimsonCloth, emissive, 14f);
        Matrix cape2 = Matrix.CreateRotationX(-(0.10f + mWave2)) * Matrix.CreateTranslation(0f, -0.65f, 0f) * cape1;
        DrawLit(_capeSegmentMesh, Matrix.CreateScale(1.20f * capeW, 0.64f, 1.0f) * cape2, _clothTex, crimsonCloth, emissive, 14f);
        DrawLit(_capeSegmentMesh, Matrix.CreateScale(1.21f * capeW, 0.07f, 1.04f) * Matrix.CreateTranslation(0f, -0.58f, 0f) * cape2, _metalTex, gold, emissive, 84f);

        // Left Armored Arm + Dread Gauntlet
        const float armX = 0.54f;
        const float armW = 0.27f;
        const float gauntS = 0.98f;
        Matrix leftArm = Matrix.CreateRotationX(0.28f - stride * 0.30f + ritualPulse * 1.45f - swingCurve * 0.35f)
            * Matrix.CreateRotationZ(-ritualPulse * 0.55f)
            * Matrix.CreateTranslation(-armX, 0.58f, 0.06f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(armW, 0.68f, armW) * Matrix.CreateTranslation(0f, -0.30f, 0f) * leftArm, _metalTex, plate, emissive, 76f);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gauntS) * Matrix.CreateTranslation(0f, -0.62f, 0.05f) * leftArm, _metalTex, plate, emissive, 80f);

        // Right Arm + Dread Gauntlet + Giant Runic Executioner Greatsword
        float rightPitch = 0.30f + stride * 0.28f + swingCurve * 1.38f + ritualPulse * 2.15f;
        float rightYaw = -0.14f + swingCurve * 0.78f;
        Matrix rightArm = Matrix.CreateRotationX(rightPitch)
            * Matrix.CreateRotationY(rightYaw)
            * Matrix.CreateRotationZ(ritualPulse * 0.35f)
            * Matrix.CreateTranslation(armX, 0.58f, 0.10f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(armW, 0.68f, armW) * Matrix.CreateTranslation(0f, -0.30f, 0f) * rightArm, _metalTex, plate, emissive, 76f);
        DrawLit(_gauntletMesh, Matrix.CreateScale(gauntS) * Matrix.CreateTranslation(0f, -0.62f, 0.06f) * rightArm, _metalTex, plate, emissive, 80f);

        Matrix sword = Matrix.CreateScale(1.22f) * Matrix.CreateRotationX(0.32f + swingCurve * 0.52f - ritualPulse * 0.35f) * Matrix.CreateTranslation(0f, -0.64f, 0.12f) * rightArm;
        DrawLit(_boxMesh, Matrix.CreateScale(0.54f, 0.075f, 0.09f) * Matrix.CreateTranslation(0f, 0.14f, 0f) * sword, _metalTex, gold, new Vector3(0.14f, 0.09f, 0.02f), 88f);
        Color bossBladeCol = Color.Lerp(new Color(148, 126, 122), bladeGlow, 0.52f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateScale(0.85f, 1.0f, 0.85f) * Matrix.CreateTranslation(0f, 0.16f, 0f) * sword, _metalTex, bossBladeCol, new Vector3(0.55f, 0.14f, 0.08f), 96f);
    }

    private void DrawLootModels(CombatSystem combat, Vector3 focus, float totalTime)
    {
        foreach (var drop in combat.LootDrops)
        {
            if (!IsVisible(drop.Position, focus, 66f)) continue;
            float hover = drop.Landed ? MathF.Sin(totalTime * 3.4f + drop.Position.X) * 0.12f + 0.36f : 0.26f;
            float spin = totalTime * 1.9f + drop.Position.Z;
            Color c = drop.Item.RarityColor;

            Matrix world = Matrix.CreateRotationY(spin) * Matrix.CreateTranslation(drop.Position + Vector3.Up * hover);

            switch (drop.Item.Slot)
            {
                case EquipSlot.Weapon:
                    DrawLit(_greatswordBladeMesh, Matrix.CreateScale(0.55f) * Matrix.CreateRotationZ(0.65f) * world, _metalTex, c, c.ToVector3() * 0.45f, 88f);
                    break;
                case EquipSlot.Armor:
                    DrawLit(_torsoMesh, Matrix.CreateScale(0.52f) * world, _metalTex, c, c.ToVector3() * 0.42f, 76f);
                    break;
                default:
                    DrawLit(_crystalMesh, Matrix.CreateScale(0.58f) * world, _whiteTex, c, c.ToVector3() * 0.60f, 92f);
                    break;
            }
        }
    }

    private void DrawHealthGlobes(CombatSystem combat, Vector3 focus, float totalTime)
    {
        foreach (var g in combat.HealthGlobes)
        {
            if (!IsVisible(g.Position, focus, 66f)) continue;
            float hover = g.Landed ? MathF.Sin(totalTime * 4.2f + g.Position.X) * 0.10f + 0.44f : 0.35f;
            Matrix world = Matrix.CreateScale(0.62f) * Matrix.CreateTranslation(g.Position + Vector3.Up * hover);
            DrawLit(_sphereMesh, world, _whiteTex, new Color(245, 36, 56), new Vector3(0.82f, 0.12f, 0.18f), 85f);
        }
    }

    private void DrawMeteors(CombatSystem combat, float totalTime)
    {
        foreach (var m in combat.Meteors)
        {
            Matrix world = Matrix.CreateScale(1.85f)
                * Matrix.CreateRotationX(totalTime * 4f)
                * Matrix.CreateRotationY(totalTime * 3.2f)
                * Matrix.CreateTranslation(m.CurrentPosition);

            DrawLit(_sphereMesh, world, _magmaSkinTex, new Color(255, 138, 52), new Vector3(1.0f, 0.45f, 0.12f), 20f);
        }
    }

    private void DrawGroundedShadows(ArenaMap map, CombatSystem combat, Vector3 focus)
    {
        DrawGroundDecal(combat.Player.Position, 1.05f, new Color(0, 0, 0, 165));

        foreach (var npc in map.Npcs)
        {
            if (!IsVisible(npc.Position, focus, 66f)) continue;
            DrawGroundDecal(npc.Position, 1.0f, new Color(0, 0, 0, 155));
        }

        foreach (var e in combat.Enemies)
        {
            if (!IsVisible(e.Position, focus, 66f)) continue;
            float alpha = e.IsDead ? 140f * Math.Clamp(e.DeathTimer / 0.45f, 0f, 1f) : 160f;
            DrawGroundDecal(e.Position, e.Radius * 1.65f, new Color(0, 0, 0, (int)alpha));
        }

        foreach (var drop in combat.LootDrops)
        {
            if (!IsVisible(drop.Position, focus, 66f)) continue;
            DrawGroundDecal(new Vector3(drop.Position.X, drop.GroundY, drop.Position.Z), 0.65f, new Color(0, 0, 0, 145));
        }
    }

    private void DrawTelegraphsAndRipples(CombatSystem combat, ArenaMap map, float totalTime)
    {
        foreach (var z in combat.Telegraphs)
        {
            float progress = Math.Clamp(z.Elapsed / z.Duration, 0f, 1f);
            float y = map.GetGroundHeight(z.Position.X, z.Position.Z) + 0.08f;

            DrawUnlit(_ringMesh, Matrix.CreateScale(z.Radius) * Matrix.CreateTranslation(z.Position.X, y, z.Position.Z), _whiteTex, z.Color, 0.85f);
            DrawUnlit(_quadDiscMesh,
                Matrix.CreateScale(z.Radius * progress, 1f, z.Radius * progress) * Matrix.CreateTranslation(z.Position.X, y - 0.02f, z.Position.Z),
                _radialGlowTex, z.Color, 0.36f + progress * 0.25f);
        }

        foreach (var ripple in combat.ClickRipples)
        {
            float t = ripple.Elapsed / ripple.Duration;
            float radius = MathHelper.Lerp(0.25f, 1.35f, t);
            DrawUnlit(_ringMesh, Matrix.CreateScale(radius) * Matrix.CreateTranslation(ripple.Position), _whiteTex, ripple.Color, (1f - t) * 0.85f);
        }
    }

    private void EnsureTownGrassTufts(ArenaMap map)
    {
        if (_townGrassTufts is not null) return;

        var tufts = new List<TownGrassTuft>(320);
        var rng = new Random(73421);

        bool IsValidSpot(float x, float z)
        {
            // Stay inside Ashehaven's fortified town walls
            if (MathF.Abs(x) > 21.4f || MathF.Abs(z) > 21.4f) return false;
            // Keep central cobblestone waypoint plaza clear
            if (MathF.Abs(x) <= 8.55f && MathF.Abs(z) <= 8.55f) return false;
            // Keep main stone crossroads clear
            if (MathF.Abs(x) <= 3.65f && z <= 1.0f) return false;
            if (MathF.Abs(z) <= 3.45f) return false;

            // Keep building foundations and door threshold steps clear
            foreach (var b in map.Buildings)
            {
                float dx = x - b.Position.X;
                float dz = z - b.Position.Z;
                float c = MathF.Cos(-b.Yaw);
                float s = MathF.Sin(-b.Yaw);
                float lx = dx * c - dz * s;
                float lz = dx * s + dz * c;
                float hx = b.Size.X * 0.5f;
                float hz = b.Size.Z * 0.5f;

                if (MathF.Abs(lx) < hx + 0.46f && MathF.Abs(lz) < hz + 0.46f) return false;
                if (MathF.Abs(lx) < 1.35f && MathF.Abs(lz) < hz + 1.25f) return false;
            }

            foreach (var br in map.Braziers)
            {
                float dx = x - br.Position.X;
                float dz = z - br.Position.Z;
                if (dx * dx + dz * dz < 1.75f * 1.75f) return false;
            }

            foreach (var p in map.Pillars)
            {
                float dx = x - p.Position.X;
                float dz = z - p.Position.Z;
                float minR = p.Radius + 0.85f;
                if (dx * dx + dz * dz < minR * minR) return false;
            }

            foreach (var npc in map.Npcs)
            {
                float dx = x - npc.Position.X;
                float dz = z - npc.Position.Z;
                if (dx * dx + dz * dz < 1.85f * 1.85f) return false;
                if (npc.Kind == TownNpcKind.Blacksmith)
                {
                    float adx = x - (npc.Position.X - 1.35f);
                    float adz = z - (npc.Position.Z + 0.45f);
                    if (adx * adx + adz * adz < 1.35f * 1.35f) return false;
                }
            }

            return true;
        }

        void TryAddTuft(float x, float z, bool nearFoundation)
        {
            if (!IsValidSpot(x, z)) return;
            float scaleX = nearFoundation ? 0.62f + (float)rng.NextDouble() * 0.36f : 0.56f + (float)rng.NextDouble() * 0.42f;
            float scaleY = nearFoundation ? 0.50f + (float)rng.NextDouble() * 0.34f : 0.42f + (float)rng.NextDouble() * 0.32f;
            float yaw = (float)rng.NextDouble() * MathHelper.TwoPi;
            float phase = (float)rng.NextDouble() * MathHelper.TwoPi;
            int r = 205 + rng.Next(36);
            int g = 220 + rng.Next(34);
            int bl = 192 + rng.Next(32);
            tufts.Add(new TownGrassTuft(new Vector3(x, 0.02f, z), scaleX, scaleY, yaw, phase, new Color(r, g, bl)));
        }

        // 1. Lush grass clusters hugging the foundations of all Ashehaven buildings
        foreach (var b in map.Buildings)
        {
            float hx = b.Size.X * 0.5f + 0.48f;
            float hz = b.Size.Z * 0.5f + 0.48f;
            float c = MathF.Cos(b.Yaw);
            float s = MathF.Sin(b.Yaw);

            for (int i = 0; i < 42; i++)
            {
                int side = i % 4;
                float lx, lz;
                float depth = 0.06f + (float)rng.NextDouble() * 1.25f;
                if (side == 0) { lx = ((float)rng.NextDouble() * 2f - 1f) * (hx + 0.9f); lz = hz + depth; }
                else if (side == 1) { lx = ((float)rng.NextDouble() * 2f - 1f) * (hx + 0.9f); lz = -(hz + depth); }
                else if (side == 2) { lx = hx + depth; lz = ((float)rng.NextDouble() * 2f - 1f) * (hz + 0.9f); }
                else { lx = -(hx + depth); lz = ((float)rng.NextDouble() * 2f - 1f) * (hz + 0.9f); }

                float wx = b.Position.X + lx * c - lz * s;
                float wz = b.Position.Z + lx * s + lz * c;
                TryAddTuft(wx, wz, nearFoundation: true);
            }
        }

        // 2. Scattered yard grass across the grassy town quadrants around buildings and inner walls
        int attempts = 0;
        while (tufts.Count < 310 && attempts < 1400)
        {
            attempts++;
            float x = ((float)rng.NextDouble() * 2f - 1f) * 21.2f;
            float z = ((float)rng.NextDouble() * 2f - 1f) * 21.2f;
            TryAddTuft(x, z, nearFoundation: false);
        }

        _townGrassTufts = tufts;
    }

    private void DrawTownGrass(ArenaMap map, Vector3 focus, float totalTime)
    {
        EnsureTownGrassTufts(map);
        if (_townGrassTufts is null || _townGrassTufts.Count == 0) return;

        foreach (var tuft in _townGrassTufts)
        {
            if (!IsVisible(tuft.Position, focus, 62f)) continue;

            // Gentle traveling breeze wave across Ashehaven's yards (roots stay anchored at Y = 0)
            float wave1 = MathF.Sin(totalTime * 1.65f + tuft.Position.X * 0.34f + tuft.Position.Z * 0.24f + tuft.Phase);
            float wave2 = MathF.Sin(totalTime * 2.85f + tuft.Position.X * 0.62f - tuft.Position.Z * 0.48f + tuft.Phase * 1.7f) * 0.35f;
            float gust = (wave1 + wave2) * 0.14f;

            Matrix windShear = Matrix.Identity;
            windShear.M21 = gust;
            windShear.M23 = gust * 0.55f;

            Matrix world = Matrix.CreateScale(tuft.ScaleX, tuft.ScaleY, tuft.ScaleX)
                * Matrix.CreateRotationY(tuft.Yaw)
                * windShear
                * Matrix.CreateTranslation(tuft.Position);

            DrawLit(_grassTuftMesh, world, _grassTuftTex, tuft.Tint, specularPower: 10f);
        }
    }

    private void DrawBrazierFlamesAndPools(ArenaMap map, Vector3 focus, float cameraYaw, float totalTime)
    {
        Matrix billboardRot = Matrix.CreateRotationY(cameraYaw);
        Vector3 camRight = new(MathF.Cos(cameraYaw), 0f, -MathF.Sin(cameraYaw));
        Vector3 camFwd = new(MathF.Sin(cameraYaw), 0f, MathF.Cos(cameraYaw));

        foreach (var b in map.Braziers)
        {
            if (!IsVisible(b.Position, focus, 68f)) continue;
            float seed = b.Position.X * 0.73f + b.Position.Z * 1.19f;
            float pulse = 0.90f + MathF.Sin(totalTime * 11.4f + seed) * 0.06f + MathF.Sin(totalTime * 19.3f + seed * 1.7f) * 0.04f;

            // Warm flickering firelight pool on the cobblestones
            DrawUnlit(_quadDiscMesh,
                Matrix.CreateScale(5.8f * pulse, 1f, 5.8f * pulse) * Matrix.CreateTranslation(b.Position.X, b.Position.Y + 0.06f, b.Position.Z),
                _radialGlowTex, new Color(255, 146, 56), 0.48f * pulse);

            Vector3 fireBase = b.Position + Vector3.Up * 1.32f;

            // Soft glowing heat halo enveloping the coal bed
            DrawUnlit(_flameQuadMesh,
                Matrix.CreateScale(1.85f * pulse, 1.45f * pulse, 1f)
                * billboardRot
                * Matrix.CreateTranslation(fireBase + Vector3.Up * -0.10f - camFwd * 0.06f),
                _radialGlowTex, new Color(255, 116, 26), 0.42f * pulse);

            // Layer 1: Wide turbulent outer orange-crimson flame lick
            float sway1 = MathF.Sin(totalTime * 6.8f + seed) * 0.09f;
            float stretch1 = 1.92f + MathF.Sin(totalTime * 10.5f + seed * 1.3f) * 0.24f;
            DrawUnlit(_flameQuadMesh,
                Matrix.CreateScale(1.48f * pulse, stretch1, 1f)
                * Matrix.CreateRotationZ(sway1)
                * billboardRot
                * Matrix.CreateTranslation(fireBase - camFwd * 0.04f + camRight * (sway1 * 0.45f)),
                _flameAltTex, new Color(255, 168, 92), 0.84f);

            // Layer 2: Primary tall flickering golden-orange flame
            float sway2 = MathF.Sin(totalTime * 8.9f + seed + 2.1f) * 0.11f;
            float stretch2 = 2.18f + MathF.Cos(totalTime * 13.7f + seed * 0.8f) * 0.28f;
            DrawUnlit(_flameQuadMesh,
                Matrix.CreateScale(1.24f * pulse, stretch2, 1f)
                * Matrix.CreateRotationZ(sway2)
                * billboardRot
                * Matrix.CreateTranslation(fireBase + camRight * (-sway2 * 0.35f)),
                _flameTex, new Color(255, 224, 166), 0.94f);

            // Layer 3: Bright inner white-gold flame core (horizontally mirrored for organic asymmetry)
            float sway3 = MathF.Sin(totalTime * 12.6f + seed + 4.2f) * 0.08f;
            float stretch3 = 1.38f + MathF.Sin(totalTime * 17.2f + seed) * 0.20f;
            DrawUnlit(_flameQuadMesh,
                Matrix.CreateScale(-0.82f * pulse, stretch3, 1f)
                * Matrix.CreateRotationZ(sway3)
                * billboardRot
                * Matrix.CreateTranslation(fireBase + Vector3.Up * 0.04f + camFwd * 0.05f),
                _flameAltTex, new Color(255, 248, 214), 0.88f);

            // 5 rising swirling glowing ember sparks drifting upward from the fire
            for (int e = 0; e < 5; e++)
            {
                float cycle = (totalTime * (0.58f + e * 0.09f) + seed * 0.37f + e * 0.21f) % 1f;
                float yOff = 1.48f + cycle * 2.15f;
                float swirlAngle = totalTime * (2.4f + e * 0.4f) + e * 1.9f + seed;
                float swirlR = 0.14f + cycle * 0.34f;
                Vector3 emberPos = b.Position + new Vector3(MathF.Cos(swirlAngle) * swirlR, yOff, MathF.Sin(swirlAngle) * swirlR);
                float fade = MathF.Sin(cycle * MathF.PI);
                float emberSize = (0.055f + (e % 2) * 0.022f) * (1.1f - cycle * 0.55f);
                DrawUnlit(_sphereMesh,
                    Matrix.CreateScale(emberSize) * Matrix.CreateTranslation(emberPos),
                    _whiteTex, e % 2 == 0 ? new Color(255, 212, 92) : new Color(255, 118, 32), fade * 0.92f);
            }
        }
    }

    private void DrawHeroAuraAndSelection(ArenaMap map, CombatSystem combat, Vector3 focus, float totalTime)
    {
        DrawUnlit(_ringMesh,
            Matrix.CreateScale(0.95f) * Matrix.CreateTranslation(combat.Player.Position + Vector3.Up * 0.07f),
            _whiteTex, new Color(110, 195, 255), 0.42f);

        // Town NPC friendly aura & hover selection ring
        foreach (var npc in map.Npcs)
        {
            if (!IsVisible(npc.Position, focus, 66f)) continue;
            bool hovered = combat.HoveredNpc == npc;
            float pulse = 1f + MathF.Sin(totalTime * 3.2f + npc.Position.X) * 0.06f;
            DrawUnlit(_ringMesh,
                Matrix.CreateScale((hovered ? 1.32f : 1.05f) * pulse) * Matrix.CreateTranslation(npc.Position + Vector3.Up * 0.08f),
                _whiteTex, npc.AccentColor, hovered ? 0.88f : 0.45f);
        }

        foreach (var e in combat.Enemies)
        {
            if (e.IsDead || !IsVisible(e.Position, focus, 66f)) continue;

            if (e.Kind == EnemyKind.CryptWardenBoss || e.IsElite)
            {
                Color aura = e.Kind == EnemyKind.CryptWardenBoss ? new Color(255, 68, 52) : new Color(255, 196, 64);
                float pulse = 1f + MathF.Sin(totalTime * 5f) * 0.08f;
                DrawUnlit(_ringMesh,
                    Matrix.CreateScale(e.Radius * 1.45f * pulse) * Matrix.CreateTranslation(e.Position + Vector3.Up * 0.07f),
                    _whiteTex, aura, 0.65f);
            }

            if (e == combat.HoveredEnemy)
            {
                DrawUnlit(_ringMesh,
                    Matrix.CreateScale(e.Radius * 1.32f) * Matrix.CreateTranslation(e.Position + Vector3.Up * 0.09f),
                    _whiteTex, new Color(255, 84, 72), 0.85f);
            }
        }
    }

    private void DrawCombatEffects(CombatSystem combat, float totalTime)
    {
        foreach (var slash in combat.SlashArcs)
        {
            float t = slash.Elapsed / slash.Duration;
            float scale = slash.Scale * MathHelper.Lerp(0.75f, 1.15f, t);
            Matrix world = Matrix.CreateScale(scale)
                * Matrix.CreateRotationY(slash.Yaw - MathHelper.PiOver2)
                * Matrix.CreateTranslation(slash.Position);
            DrawUnlit(_slashMesh, world, _whiteTex, slash.Color, (1f - t) * 0.88f);
        }

        foreach (var nova in combat.FrostRings)
        {
            float t = nova.Elapsed / nova.Duration;
            float r = MathHelper.Lerp(0.8f, nova.MaxRadius, 1f - MathF.Pow(1f - t, 2f));
            float alpha = (1f - t) * 0.9f;

            DrawUnlit(_ringMesh, Matrix.CreateScale(r) * Matrix.CreateTranslation(nova.Position), _whiteTex, new Color(115, 228, 255), alpha);
            DrawUnlit(_quadDiscMesh, Matrix.CreateScale(r * 0.92f, 1f, r * 0.92f) * Matrix.CreateTranslation(nova.Position), _radialGlowTex, new Color(85, 200, 255), alpha * 0.45f);

            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * MathHelper.TwoPi + t * 0.4f;
                Vector3 spikePos = nova.Position + new Vector3(MathF.Cos(a) * r * 0.85f, 0f, MathF.Sin(a) * r * 0.85f);
                DrawUnlit(_crystalMesh,
                    Matrix.CreateScale(0.95f * (1f - t * 0.5f)) * Matrix.CreateRotationY(a) * Matrix.CreateTranslation(spikePos),
                    _whiteTex, new Color(150, 240, 255), alpha * 0.85f);
            }
        }

        foreach (var proj in combat.Projectiles)
        {
            float pulse = 0.85f + MathF.Sin(totalTime * 18f) * 0.15f;
            DrawUnlit(_sphereMesh, Matrix.CreateScale(0.78f * pulse) * Matrix.CreateTranslation(proj.Position), _whiteTex, proj.Color, 0.92f);
            DrawUnlit(_sphereMesh, Matrix.CreateScale(0.42f) * Matrix.CreateTranslation(proj.Position), _whiteTex, Color.White, 0.95f);
        }
    }

    private void DrawLootBeams(CombatSystem combat, Vector3 focus, float totalTime)
    {
        foreach (var drop in combat.LootDrops)
        {
            if (!drop.Landed || !IsVisible(drop.Position, focus, 66f)) continue;

            Color c = drop.Item.RarityColor;
            float beamHeight = drop.Item.Rarity switch
            {
                ItemRarity.Legendary => 11.5f,
                ItemRarity.Rare => 7.2f,
                ItemRarity.Magic => 4.2f,
                _ => 2.2f
            };
            float beamWidth = drop.Item.Rarity == ItemRarity.Legendary ? 1.55f : 1.0f;
            float pulse = 0.85f + MathF.Sin(totalTime * 4.5f + drop.Position.X) * 0.15f;

            DrawUnlit(_quadDiscMesh,
                Matrix.CreateScale(1.15f * beamWidth, 1f, 1.15f * beamWidth) * Matrix.CreateTranslation(drop.Position.X, drop.GroundY + 0.06f, drop.Position.Z),
                _radialGlowTex, c, 0.55f * pulse);

            DrawUnlit(_beamCylinderMesh,
                Matrix.CreateScale(beamWidth, beamHeight, beamWidth) * Matrix.CreateTranslation(drop.Position.X, drop.GroundY + beamHeight * 0.5f, drop.Position.Z),
                _whiteTex, c, (drop.Item.Rarity == ItemRarity.Legendary ? 0.52f : 0.34f) * pulse);
        }
    }

    private void DrawParticles(CombatSystem combat, Vector3 focus)
    {
        foreach (var pt in combat.Particles)
        {
            if (!IsVisible(pt.Position, focus, 66f)) continue;
            float lifeFrac = 1f - Math.Clamp(pt.Age / pt.Lifetime, 0f, 1f);
            float scale = pt.Size * (0.4f + lifeFrac * 0.85f);
            DrawUnlit(_sphereMesh, Matrix.CreateScale(scale) * Matrix.CreateTranslation(pt.Position), _whiteTex, pt.Color, lifeFrac * 0.9f);
        }
    }

    private void DrawGroundDecal(Vector3 pos, float radius, Color color)
    {
        DrawUnlit(_quadDiscMesh,
            Matrix.CreateScale(radius, 1f, radius) * Matrix.CreateTranslation(pos.X, pos.Y + 0.04f, pos.Z),
            _radialGlowTex, color, color.A / 255f);
    }

    private void DrawLit(MeshData mesh, Matrix world, Texture2D texture, Color diffuse, Vector3? emissive = null, float specularPower = 24f, float? specularIntensity = null)
    {
        // Scale specular reflectance by surface roughness so cloth, bone, stone, and skin stay matte
        // while forged steel and gilded metal catch crisp highlights.
        float spec = specularIntensity ?? specularPower switch
        {
            <= 20f => 0.025f,
            <= 40f => 0.075f,
            <= 75f => 0.30f,
            _ => 0.48f
        };

        _litEffect.World = world;
        _litEffect.Texture = texture;
        _litEffect.DiffuseColor = diffuse.ToVector3();
        _litEffect.EmissiveColor = emissive ?? Vector3.Zero;
        _litEffect.SpecularColor = new Vector3(spec);
        _litEffect.SpecularPower = MathF.Max(specularPower, 24f);
        _litEffect.Alpha = 1f;
        mesh.Draw(_device, _litEffect);
    }

    private void DrawUnlit(MeshData mesh, Matrix world, Texture2D texture, Color color, float alpha)
    {
        _unlitEffect.World = world;
        _unlitEffect.Texture = texture;
        _unlitEffect.DiffuseColor = color.ToVector3();
        _unlitEffect.Alpha = Math.Clamp(alpha, 0f, 1f);
        mesh.Draw(_device, _unlitEffect);
    }

    public void Dispose()
    {
        _litEffect.Dispose();
        _unlitEffect.Dispose();

        _floorMesh.Dispose();
        _townFloorMesh.Dispose();
        _townPlazaMesh.Dispose();
        _grassTuftMesh.Dispose();
        _boxMesh.Dispose();
        _cylinderMesh.Dispose();
        _coneMesh.Dispose();
        _sphereMesh.Dispose();
        _ringMesh.Dispose();
        _slashMesh.Dispose();
        _crystalMesh.Dispose();
        _sanctuaryDiscMesh.Dispose();
        _beamCylinderMesh.Dispose();
        _quadDiscMesh.Dispose();
        _townWallBayMesh.Dispose();
        _outerWallBayMesh.Dispose();
        _wallButtressMesh.Dispose();
        _stoneRoadTileMesh.Dispose();
        _dirtRoadTileMesh.Dispose();
        _flameQuadMesh.Dispose();

        _torsoMesh.Dispose();
        _cuirassMesh.Dispose();
        _limbMesh.Dispose();
        _robeMesh.Dispose();
        _pauldronMesh.Dispose();
        _layeredPauldronMesh.Dispose();
        _hornMesh.Dispose();
        _greatswordBladeMesh.Dispose();
        _kiteShieldMesh.Dispose();
        _crownMesh.Dispose();
        _knightHelmMesh.Dispose();
        _skullMesh.Dispose();
        _cultistHoodMesh.Dispose();
        _demonHeadMesh.Dispose();
        _humanHeadMesh.Dispose();
        _beardMesh.Dispose();
        _capeSegmentMesh.Dispose();
        _sabatonMesh.Dispose();
        _gauntletMesh.Dispose();

        _whiteTex.Dispose();
        _procFloorTex.Dispose();
        _procWildernessTex.Dispose();
        _procRoadTex.Dispose();
        _procDirtRoadTex.Dispose();
        _procTimberTex.Dispose();
        _procHouseWallTex.Dispose();
        _procRoofTex.Dispose();
        _procWindowTex.Dispose();
        _procDoorTex.Dispose();
        _procFlameTex.Dispose();
        _procFlameAltTex.Dispose();
        _procGrassGroundTex.Dispose();
        _procGrassTuftTex.Dispose();
        _procWallTex.Dispose();
        _procRuneTex.Dispose();
        _procMetalTex.Dispose();
        _procClothTex.Dispose();
        _procLeatherTex.Dispose();
        _procSkinTex.Dispose();
        _procBoneTex.Dispose();
        _procMagmaSkinTex.Dispose();
        _radialGlowTex.Dispose();

        _fancyFloorTex?.Dispose();
        _fancyWildernessTex?.Dispose();
        _fancyRoadTex?.Dispose();
        _fancyDirtRoadTex?.Dispose();
        _fancyTimberTex?.Dispose();
        _fancyHouseWallTex?.Dispose();
        _fancyRoofTex?.Dispose();
        _fancyWindowTex?.Dispose();
        _fancyDoorTex?.Dispose();
        _fancyFlameTex?.Dispose();
        _fancyFlameAltTex?.Dispose();
        _fancyGrassGroundTex?.Dispose();
        _fancyGrassTuftTex?.Dispose();
        _fancyWallTex?.Dispose();
        _fancyRuneTex?.Dispose();
        _fancyMetalTex?.Dispose();
        _fancyClothTex?.Dispose();
        _fancyLeatherTex?.Dispose();
        _fancySkinTex?.Dispose();
        _fancyBoneTex?.Dispose();
        _fancyMagmaSkinTex?.Dispose();
    }
}
