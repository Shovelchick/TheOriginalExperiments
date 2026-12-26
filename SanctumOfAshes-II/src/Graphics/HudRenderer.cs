using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshesII.Core;
using SanctumOfAshesII.Gameplay;
using SanctumOfAshesII.World;

namespace SanctumOfAshesII.Graphics;

public enum HudMenuAction
{
    None,
    StartGame,
    OpenSettings,
    CloseSettings,
    ResumeGame,
    RestartRun,
    ExitGame,
    SettingsChanged,
    DisplaySettingsChanged
}

/// <summary>
/// Modern dark-glass ARPG HUD renderer: frosted obsidian panels with 9-slice rounded
/// corners and drop shadows, animated glass health/mana orbs, procedural skill icons
/// with keycap badges and hover tooltips, circular radar minimap, sleek target/boss bar,
/// modern loot nameplates, interactive hero/gear drawer, settings screen, and framed modal overlays.
/// </summary>
public sealed partial class HudRenderer : IDisposable
{
    private const int NineSliceTexSize = 64;
    private const int NineSliceCorner = 16;
    private const int ShadowTexSize = 64;
    private const int ShadowCorner = 24;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly Texture2D _circleTex;
    private readonly Texture2D _ringTex;
    private readonly Texture2D _glowTex;
    private readonly Texture2D _roundedTex;
    private readonly Texture2D _roundedBorderTex;
    private readonly Texture2D _shadowTex;
    private readonly Texture2D _glassSheenTex;
    private readonly Texture2D _barSheenTex;
    private readonly Texture2D _orbGlassTex;
    private readonly Texture2D _radarFrameTex;
    private readonly Dictionary<ProceduralTextureFactory.SkillIconKind, Texture2D> _skillIcons;
    private readonly Dictionary<ProceduralTextureFactory.SkillIconKind, Texture2D> _fancySkillIcons = [];
    private readonly BitmapFont _font;

    private readonly List<(Rectangle Rect, int BackpackIndex)> _backpackHitboxes = [];
    private readonly List<(Rectangle Rect, Action Apply, bool RequiresDisplayApply)> _settingsControls = [];

    private Rectangle _titleStartButton;
    private Rectangle _titleSettingsButton;
    private Rectangle _pauseResumeButton;
    private Rectangle _pauseSettingsButton;
    private Rectangle _pauseRestartButton;
    private Rectangle _pauseExitButton;
    private Rectangle _settingsTabGraphicsRect;
    private Rectangle _settingsTabGameplayRect;
    private Rectangle _settingsResetButton;
    private Rectangle _settingsCloseButton;

    // Modern dark-glass palette
    private static readonly Color GlassFill = new(12, 14, 21, 218);
    private static readonly Color GlassFillDeep = new(9, 11, 17, 236);
    private static readonly Color GlassCardFill = new(20, 23, 34, 218);
    private static readonly Color GlassCardHover = new(32, 37, 54, 236);
    private static readonly Color BorderSubtle = new(82, 92, 116, 138);
    private static readonly Color BorderAccent = new(214, 168, 92, 185);
    private static readonly Color TextPrimary = new(242, 244, 250);
    private static readonly Color TextMuted = new(148, 156, 176);
    private static readonly Color GoldAccent = new(242, 198, 108);
    private static readonly Color EmberAccent = new(240, 126, 58);

    public HudRenderer(GraphicsDevice device)
    {
        _device = device;
        _spriteBatch = new SpriteBatch(device);
        _pixel = ProceduralTextureFactory.CreateWhitePixel(device);
        _circleTex = ProceduralTextureFactory.CreateCircleDisc(device, 128, ringOnly: false);
        _ringTex = ProceduralTextureFactory.CreateCircleDisc(device, 128, ringOnly: true);
        _glowTex = ProceduralTextureFactory.CreateRadialGlow(device, 128, 2.0f);
        _roundedTex = ProceduralTextureFactory.CreateRoundedRect(device, NineSliceTexSize, 13f);
        _roundedBorderTex = ProceduralTextureFactory.CreateRoundedBorder(device, NineSliceTexSize, 13f, 1.6f);
        _shadowTex = ProceduralTextureFactory.CreateDropShadow(device, ShadowTexSize, 12f, 12f);
        _glassSheenTex = ProceduralTextureFactory.CreateVerticalGradient(
            device,
            64,
            new Color(255, 255, 255, 16),
            new Color(0, 0, 0, 18));
        _barSheenTex = ProceduralTextureFactory.CreateVerticalGradient(
            device,
            32,
            new Color(255, 255, 255, 64),
            new Color(0, 0, 0, 38));
        _orbGlassTex = ProceduralTextureFactory.CreateGlassOrbOverlay(device, 128);
        _radarFrameTex = ProceduralTextureFactory.CreateRadarFrame(device, 192);

        _skillIcons = new Dictionary<ProceduralTextureFactory.SkillIconKind, Texture2D>
        {
            [ProceduralTextureFactory.SkillIconKind.Cleave] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Cleave),
            [ProceduralTextureFactory.SkillIconKind.Whirlwind] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Whirlwind),
            [ProceduralTextureFactory.SkillIconKind.Meteor] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Meteor),
            [ProceduralTextureFactory.SkillIconKind.FrostNova] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.FrostNova),
            [ProceduralTextureFactory.SkillIconKind.Dash] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Dash),
            [ProceduralTextureFactory.SkillIconKind.Lightning] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Lightning),
            [ProceduralTextureFactory.SkillIconKind.Aegis] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Aegis),
            [ProceduralTextureFactory.SkillIconKind.Wrath] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Wrath),
            [ProceduralTextureFactory.SkillIconKind.Potion] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Potion),
        };

        TryRegisterFancyIcon(device, ProceduralTextureFactory.SkillIconKind.Cleave, "icon_cleave.png");
        TryRegisterFancyIcon(device, ProceduralTextureFactory.SkillIconKind.Whirlwind, "icon_whirlwind.png");
        TryRegisterFancyIcon(device, ProceduralTextureFactory.SkillIconKind.Meteor, "icon_meteor.png");
        TryRegisterFancyIcon(device, ProceduralTextureFactory.SkillIconKind.FrostNova, "icon_frost_nova.png");
        TryRegisterFancyIcon(device, ProceduralTextureFactory.SkillIconKind.Dash, "icon_dash.png");
        TryRegisterFancyIcon(device, ProceduralTextureFactory.SkillIconKind.Potion, "icon_potion.png");

        _font = new BitmapFont(device);
    }

    private void TryRegisterFancyIcon(GraphicsDevice device, ProceduralTextureFactory.SkillIconKind kind, string fileName)
    {
        var tex = FancyAssetLoader.TryLoadTexture(device, fileName);
        if (tex is not null)
        {
            _fancySkillIcons[kind] = tex;
        }
    }

    public bool TryHandleInventoryClick(Vector2 mousePos, CombatSystem combat)
    {
        foreach (var (rect, index) in _backpackHitboxes)
        {
            if (rect.Contains((int)mousePos.X, (int)mousePos.Y))
            {
                combat.EquipFromBackpack(index);
                return true;
            }
        }
        return false;
    }

    public HudMenuAction TryHandleTitleClick(Vector2 mousePos)
    {
        var pt = new Point((int)mousePos.X, (int)mousePos.Y);
        if (_titleSettingsButton.Contains(pt)) return HudMenuAction.OpenSettings;
        if (_titleStartButton.Contains(pt)) return HudMenuAction.StartGame;
        return HudMenuAction.None;
    }

    public HudMenuAction TryHandlePauseClick(Vector2 mousePos)
    {
        var pt = new Point((int)mousePos.X, (int)mousePos.Y);
        if (_pauseResumeButton.Contains(pt)) return HudMenuAction.ResumeGame;
        if (_pauseSettingsButton.Contains(pt)) return HudMenuAction.OpenSettings;
        if (_pauseRestartButton.Contains(pt)) return HudMenuAction.RestartRun;
        if (_pauseExitButton.Contains(pt)) return HudMenuAction.ExitGame;
        return HudMenuAction.None;
    }

    public HudMenuAction TryHandleSettingsClick(Vector2 mousePos, GameSettings settings, ref SettingsTab activeTab)
    {
        var pt = new Point((int)mousePos.X, (int)mousePos.Y);
        if (_settingsTabGraphicsRect.Contains(pt))
        {
            activeTab = SettingsTab.Graphics;
            return HudMenuAction.None;
        }
        if (_settingsTabGameplayRect.Contains(pt))
        {
            activeTab = SettingsTab.Gameplay;
            return HudMenuAction.None;
        }
        if (_settingsCloseButton.Contains(pt))
        {
            return HudMenuAction.CloseSettings;
        }
        if (_settingsResetButton.Contains(pt))
        {
            settings.ResetToDefaults();
            return HudMenuAction.DisplaySettingsChanged;
        }

        foreach (var (rect, apply, requiresDisplay) in _settingsControls)
        {
            if (rect.Contains(pt))
            {
                apply();
                settings.ClampValues();
                return requiresDisplay ? HudMenuAction.DisplaySettingsChanged : HudMenuAction.SettingsChanged;
            }
        }

        return HudMenuAction.None;
    }

    public void Draw(
        GameScreenState screenState,
        CombatSystem combat,
        ArenaMap map,
        IsometricCamera camera,
        GameSettings settings,
        bool inventoryOpen,
        bool settingsOpen,
        SettingsTab activeSettingsTab,
        float currentFps,
        float totalTime)
    {
        var vp = _device.Viewport;
        var mouse = Mouse.GetState();
        var mousePoint = new Point(mouse.X, mouse.Y);
        var suppressedMouse = new Point(-9999, -9999);

        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp);

        if (screenState == GameScreenState.Title)
        {
            DrawTitleOverlay(vp, totalTime, settingsOpen ? suppressedMouse : mousePoint);
            if (settingsOpen)
            {
                DrawSettingsOverlay(vp, settings, activeSettingsTab, mousePoint);
            }
            if (settings.ShowFps)
            {
                DrawFpsBadge(vp, currentFps);
            }
            _spriteBatch.End();
            return;
        }

        // World-projected overlays (NPC nameplates, floating damage numbers, loot nameplates, enemy health bars)
        DrawWorldOverlays(vp, combat, map, camera, settings);

        // Modern ARPG HUD
        DrawRunStatsPill(combat);
        DrawTopTargetBar(vp, combat);
        if (settings.ShowMinimap)
        {
            DrawMinimap(vp, combat, map, totalTime);
        }
        DrawBottomActionBar(vp, combat, settings.GraphicsStyle == GraphicsStyleOption.Fancy, totalTime, settingsOpen ? suppressedMouse : mousePoint);
        DrawBanners(vp, combat);
        DrawQuestTracker(combat);
        DrawStatusChips(vp, combat);
        DrawCombo(vp, combat);

        if (settings.ShowFps)
        {
            DrawFpsBadge(vp, currentFps);
        }

        if (inventoryOpen)
        {
            DrawInventoryOverlay(vp, combat, settingsOpen ? suppressedMouse : mousePoint);
        }

        if (settingsOpen)
        {
            DrawSettingsOverlay(vp, settings, activeSettingsTab, mousePoint);
        }
        else if (screenState == GameScreenState.Paused)
        {
            DrawPausedOverlay(vp, combat, mousePoint);
        }
        else if (screenState == GameScreenState.Dead)
        {
            DrawModalBanner(
                vp,
                "YOU HAVE FALLEN",
                "ENTER OR SPACE  RISE IN ASHEHAVEN  (20% GOLD LOST)",
                new Color(238, 76, 76),
                combat);
        }
        else if (screenState == GameScreenState.Victory)
        {
            DrawModalBanner(vp, "THE CINDER CROWN IS BROKEN", "ENTER  KEEP WANDERING THE REALMS", GoldAccent, combat);
        }
        else if (screenState == GameScreenState.Map)
        {
            DrawWorldMap(vp, combat, map, mousePoint, totalTime);
        }
        else if (combat.PendingBoons.Count > 0)
        {
            DrawBoonChoice(vp, combat, mousePoint);
        }

        _spriteBatch.End();
    }

    private void DrawWorldOverlays(Viewport vp, CombatSystem combat, ArenaMap map, IsometricCamera camera, GameSettings settings)
    {
        // Town NPC glass nameplates (name + service role)
        foreach (var npc in map.Npcs)
        {
            bool hovered = combat.HoveredNpc == npc;
            float dx = npc.Position.X - combat.Player.Position.X;
            float dz = npc.Position.Z - combat.Player.Position.Z;
            if (!hovered && dx * dx + dz * dz > 28f * 28f) continue;
            if (!camera.TryWorldToScreen(npc.Position + Vector3.Up * 2.55f, vp, out var screenPos)) continue;

            Vector2 nameSize = _font.Measure(npc.Name, 1.65f);
            Vector2 roleSize = _font.Measure(npc.Role, 1.38f);
            int boxW = (int)MathF.Max(nameSize.X, roleSize.X) + 28;
            int boxH = 44;
            int lift = hovered ? 4 : 0;
            var box = new Rectangle((int)(screenPos.X - boxW * 0.5f), (int)(screenPos.Y - boxH * 0.5f) - lift, boxW, boxH);

            DrawGlassCard(
                box,
                hovered ? new Color(24, 30, 44, 240) : new Color(11, 14, 22, 214),
                hovered ? npc.AccentColor : WithAlpha(npc.AccentColor, 155),
                corner: 8,
                shadowAlpha: hovered ? 145 : 95);

            DrawNineSlice(_roundedTex, new Rectangle(box.X + 4, box.Y + 6, 3, box.Height - 12), npc.AccentColor, 2);
            _font.Draw(_spriteBatch, npc.Name, new Vector2(box.X + 14, box.Y + 6), hovered ? Color.White : npc.AccentColor, 1.65f);
            _font.Draw(_spriteBatch, npc.Role, new Vector2(box.X + 14, box.Y + 25), TextMuted, 1.38f, shadow: false);
        }

        // Sleek rounded health bars above enemies (respects EnemyHealthBars setting)
        if (settings.EnemyHealthBars != EnemyHealthBarMode.Off)
        {
            foreach (var e in combat.Enemies)
            {
                if (e.IsDead) continue;
                if (settings.EnemyHealthBars == EnemyHealthBarMode.Damaged && e.Health >= e.MaxHealth) continue;
                if (!camera.TryWorldToScreen(e.Position + Vector3.Up * (2.45f * e.Scale), vp, out var screenPos)) continue;

                int w = e.Kind.IsBoss() ? 98 : e.IsElite ? 64 : 50;
                int h = e.Kind.IsBoss() ? 8 : 6;
                var bg = new Rectangle((int)screenPos.X - w / 2, (int)screenPos.Y, w, h);

                DrawNineSlice(_roundedTex, bg, new Color(8, 10, 15, 220), 3);

                float pct = Math.Clamp(e.Health / e.MaxHealth, 0f, 1f);
                int fillW = Math.Max(2, (int)((w - 2) * pct));
                var fillRect = new Rectangle(bg.X + 1, bg.Y + 1, fillW, h - 2);
                Color fill = e.Kind.IsBoss()
                    ? new Color(242, 96, 46)
                    : e.IsElite
                        ? new Color(242, 182, 54)
                        : new Color(224, 58, 66);

                DrawNineSlice(_roundedTex, fillRect, fill, 2);
                _spriteBatch.Draw(_barSheenTex, fillRect, new Color(255, 255, 255, 110));
            }
        }

        // Modern glass loot nameplates with left rarity accent stripe
        foreach (var drop in combat.LootDrops)
        {
            if (!drop.Landed) continue;
            bool show = settings.AlwaysShowLoot
                || combat.ShowLootLabels
                || drop == combat.HoveredLoot
                || drop.Item.Rarity >= ItemRarity.Rare;
            if (!show) continue;

            if (!camera.TryWorldToScreen(drop.Position + Vector3.Up * 1.18f, vp, out var screenPos)) continue;

            bool hovered = drop == combat.HoveredLoot;
            float fontScale = hovered ? 1.75f : 1.6f;
            string label = drop.Item.Name;
            Vector2 size = _font.Measure(label, fontScale);

            int padLeft = 15;
            int padRight = 12;
            int padY = 6;
            int lift = hovered ? 3 : 0;

            var box = new Rectangle(
                (int)(screenPos.X - (size.X + padLeft + padRight) * 0.5f),
                (int)(screenPos.Y - size.Y * 0.5f - padY) - lift,
                (int)size.X + padLeft + padRight,
                (int)size.Y + padY * 2);

            DrawGlassCard(
                box,
                hovered ? new Color(28, 30, 44, 240) : new Color(12, 14, 22, 212),
                hovered ? drop.Item.RarityColor : WithAlpha(drop.Item.RarityColor, 165),
                corner: 7,
                shadowAlpha: hovered ? 150 : 95);

            // Rarity accent bar on the left edge
            var stripe = new Rectangle(box.X + 4, box.Y + 4, 3, box.Height - 8);
            DrawNineSlice(_roundedTex, stripe, drop.Item.RarityColor, 2);

            _font.Draw(
                _spriteBatch,
                label,
                new Vector2(box.X + padLeft, MathF.Round(box.Center.Y - size.Y * 0.5f)),
                hovered ? Color.White : drop.Item.RarityColor,
                fontScale);
        }

        // Crisp anti-aliased floating damage & status numbers
        if (settings.ShowDamageNumbers)
        {
            foreach (var ft in combat.FloatingTexts)
            {
                if (!camera.TryWorldToScreen(ft.WorldPosition, vp, out var screenPos)) continue;
                float t = Math.Clamp(ft.Age / ft.Lifetime, 0f, 1f);
                float alpha = 1f - t * t;
                float pop = t < 0.14f ? MathHelper.Lerp(1.22f, 1f, t / 0.14f) : 1f;
                var col = new Color(ft.Color.R, ft.Color.G, ft.Color.B, (int)(alpha * 255f));
                _font.DrawCentered(_spriteBatch, ft.Text, screenPos, col, ft.Scale * pop);
            }
        }
    }

    private void DrawRunStatsPill(CombatSystem combat)
    {
        var stats = combat.Player.Stats;
        var rect = new Rectangle(20, 20, 410, 62);
        Color accent = combat.IsPlayerInTown ? new Color(110, 238, 198) : GoldAccent;
        DrawGlassCard(rect, GlassFill, combat.IsPlayerInTown ? WithAlpha(accent, 145) : BorderSubtle, corner: 12, shadowAlpha: 125);

        // Subtle top highlight accent
        DrawRect(new Rectangle(rect.X + 14, rect.Y + 1, rect.Width - 28, 1), WithAlpha(accent, 80));

        // Left zone readout
        int zoneW = 206;
        string zoneLabel = combat.IsPlayerInTown ? "SAFE ZONE" : "REGION";
        string zoneName = ArenaMap.GetRegionDisplayName(combat.CurrentRegion);
        _font.Draw(_spriteBatch, zoneLabel, new Vector2(rect.X + 16, rect.Y + 10), combat.IsPlayerInTown ? accent : TextMuted, 1.38f, shadow: false);
        _font.Draw(_spriteBatch, zoneName, new Vector2(rect.X + 16, rect.Y + 30), combat.IsPlayerInTown ? Color.White : GoldAccent, 1.8f);

        // Right 3 numeric columns
        int statX = rect.X + zoneW;
        int colW = (rect.Width - zoneW) / 3;
        DrawStatColumn(statX + colW * 0, rect.Y, colW, rect.Height, "LVL", $"{stats.Level}", TextPrimary, showDivider: true);
        DrawStatColumn(statX + colW * 1, rect.Y, colW, rect.Height, "SLAIN", $"{stats.Kills}", new Color(238, 118, 118), showDivider: true);
        DrawStatColumn(statX + colW * 2, rect.Y, colW, rect.Height, "GOLD", $"{stats.Gold}", new Color(246, 206, 98), showDivider: true);
    }

    private void DrawStatColumn(int x, int y, int w, int h, string label, string value, Color valueColor, bool showDivider)
    {
        if (showDivider)
        {
            DrawRect(new Rectangle(x, y + 12, 1, h - 24), new Color(255, 255, 255, 24));
        }

        float cx = x + w * 0.5f;
        _font.DrawCentered(_spriteBatch, label, new Vector2(cx, y + 16), TextMuted, 1.4f, shadow: false);
        _font.DrawCentered(_spriteBatch, value, new Vector2(cx, y + 40), valueColor, 2.15f);
    }

    private void DrawTopTargetBar(Viewport vp, CombatSystem combat)
    {
        EnemyEntity? featured = combat.HoveredEnemy is { IsDead: false } ? combat.HoveredEnemy : combat.ActiveBoss;
        if (featured is not null && featured != combat.HoveredEnemy && Vector3.DistanceSquared(featured.Position, combat.Player.Position) > 45f * 45f)
        {
            return;
        }
        if (featured is null || featured.IsDead)
        {
            return;
        }

        bool isBoss = featured.Kind.IsBoss();
        int w = Math.Clamp(vp.Width - 888, 340, 520);
        int h = 62;
        var rect = new Rectangle((vp.Width - w) / 2, 20, w, h);

        Color accent = isBoss
            ? new Color(248, 112, 52)
            : featured.IsElite
                ? new Color(246, 198, 72)
                : new Color(216, 72, 78);

        // Soft ambient glow behind boss bar
        if (isBoss)
        {
            _spriteBatch.Draw(_glowTex, new Rectangle(rect.X - 30, rect.Y - 18, rect.Width + 60, rect.Height + 36), WithAlpha(accent, 42));
        }

        DrawGlassCard(rect, GlassFillDeep, WithAlpha(accent, 190), corner: 12, shadowAlpha: 145);

        // Top accent bar gleam
        DrawRect(new Rectangle(rect.X + 16, rect.Y + 1, rect.Width - 32, 2), WithAlpha(accent, 150));

        // Optional Boss / Elite tag pill on left
        int titleX = rect.X + 14;
        if (isBoss || featured.IsElite)
        {
            string tag = isBoss ? "BOSS" : "ELITE";
            Vector2 tagSize = _font.Measure(tag, 1.4f);
            var tagRect = new Rectangle(titleX, rect.Y + 9, (int)tagSize.X + 14, 20);
            DrawNineSlice(_roundedTex, tagRect, WithAlpha(accent, 52), 5);
            DrawNineSlice(_roundedBorderTex, tagRect, WithAlpha(accent, 185), 5);
            _font.DrawCentered(_spriteBatch, tag, new Vector2(tagRect.Center.X, tagRect.Center.Y), accent, 1.4f, shadow: false);
            titleX = tagRect.Right + 10;
        }

        _font.Draw(_spriteBatch, featured.DisplayName, new Vector2(titleX, rect.Y + 11), TextPrimary, 1.75f);

        // Numeric HP on top-right
        string hpText = $"{MathF.Ceiling(featured.Health)} / {MathF.Ceiling(featured.MaxHealth)}";
        Vector2 hpSize = _font.Measure(hpText, 1.5f);
        _font.Draw(_spriteBatch, hpText, new Vector2(rect.Right - 14 - hpSize.X, rect.Y + 13), TextMuted, 1.5f);

        // Rounded glossy health bar
        var track = new Rectangle(rect.X + 14, rect.Y + 39, rect.Width - 28, 12);
        DrawNineSlice(_roundedTex, track, new Color(28, 16, 22, 235), 5);

        float pct = Math.Clamp(featured.Health / featured.MaxHealth, 0f, 1f);
        int fillW = (int)((track.Width - 2) * pct);
        if (fillW > 2)
        {
            var fillRect = new Rectangle(track.X + 1, track.Y + 1, fillW, track.Height - 2);
            Color fillCol = isBoss ? new Color(236, 76, 46) : new Color(216, 46, 56);
            DrawNineSlice(_roundedTex, fillRect, fillCol, 4);
            _spriteBatch.Draw(_barSheenTex, fillRect, new Color(255, 255, 255, 130));
        }

        DrawNineSlice(_roundedBorderTex, track, new Color(255, 255, 255, 32), 5);
    }

    private void DrawMinimap(Viewport vp, CombatSystem combat, ArenaMap map, float totalTime)
    {
        int size = 176;
        var rect = new Rectangle(vp.Width - size - 20, 20, size, size);
        Vector2 center = new(rect.Center.X, rect.Center.Y);
        float maxBlipRadius = size * 0.43f;
        const float radarWorldRadius = 64f;
        float scale = maxBlipRadius / radarWorldRadius;
        Vector3 playerPos = combat.Player.Position;

        // Soft circular drop shadow beneath radar
        _spriteBatch.Draw(_glowTex, new Rectangle(rect.X - 10, rect.Y - 6, size + 20, size + 22), new Color(0, 0, 0, 145));

        // Sleek circular radar frame
        _spriteBatch.Draw(_radarFrameTex, rect, Color.White);

        bool TryToRadar(Vector3 pos, out Vector2 pt)
        {
            var offset = new Vector2((pos.X - playerPos.X) * scale, (pos.Z - playerPos.Z) * scale);
            if (offset.LengthSquared() > maxBlipRadius * maxBlipRadius)
            {
                pt = default;
                return false;
            }
            pt = center + offset;
            return true;
        }

        Vector2 ToRadarClamped(Vector3 pos)
        {
            var offset = new Vector2((pos.X - playerPos.X) * scale, (pos.Z - playerPos.Z) * scale);
            float len = offset.Length();
            if (len > maxBlipRadius)
            {
                offset *= maxBlipRadius / len;
            }
            return center + offset;
        }

        // Ashehaven town marker (waypoint ring if nearby, or emerald beacon on radar rim)
        Vector2 townPt = ToRadarClamped(Vector3.Zero);
        if (TryToRadar(Vector3.Zero, out var townCenter))
        {
            int townR = (int)(GameConfig.TownRadius * scale);
            _spriteBatch.Draw(
                _ringTex,
                new Rectangle((int)townCenter.X - townR, (int)townCenter.Y - townR, townR * 2, townR * 2),
                new Color(102, 232, 192, 72));
            DrawDot(townCenter, 6, new Color(110, 228, 255, 195));
        }
        else
        {
            DrawDot(townPt, 6, new Color(102, 232, 192, 185));
        }

        foreach (var region in combat.Waypoints)
        {
            if (region != WorldRegion.Ashehaven && map.GetWaypoint(region) is Vector3 stone && TryToRadar(stone, out var stonePt))
            {
                DrawDot(stonePt, 8, new Color(120, 225, 255, 220));
                DrawDot(stonePt, 3, Color.White);
            }
        }

        // Northern Ruined Cathedral dais marker
        if (TryToRadar(map.CathedralCenter, out var cathPt))
        {
            int cathR = (int)(GameConfig.SanctuaryRadius * scale);
            _spriteBatch.Draw(
                _ringTex,
                new Rectangle((int)cathPt.X - cathR, (int)cathPt.Y - cathR, cathR * 2, cathR * 2),
                new Color(238, 112, 62, 110));
        }

        // Town buildings (subtle warm-slate blocks)
        foreach (var b in map.Buildings)
        {
            if (!TryToRadar(b.Position, out var bPt)) continue;
            int bw = Math.Max(4, (int)(b.Size.X * scale));
            int bd = Math.Max(4, (int)(b.Size.Z * scale));
            DrawRect(new Rectangle((int)(bPt.X - bw * 0.5f), (int)(bPt.Y - bd * 0.5f), bw, bd), new Color(146, 134, 122, 155));
        }

        // Pillars (subtle slate dots within radar range)
        foreach (var p in map.Pillars)
        {
            if (!TryToRadar(p.Position, out var pt)) continue;
            DrawDot(pt, 4, new Color(118, 128, 152, 155));
        }

        // Town NPC blips
        foreach (var npc in map.Npcs)
        {
            if (!TryToRadar(npc.Position, out var pt)) continue;
            DrawDot(pt, 6, npc.AccentColor);
        }

        // Loot blips with subtle glow
        foreach (var d in combat.LootDrops)
        {
            if (!TryToRadar(d.Position, out var pt)) continue;
            bool leg = d.Item.Rarity == ItemRarity.Legendary;
            if (leg)
            {
                _spriteBatch.Draw(_glowTex, new Rectangle((int)pt.X - 9, (int)pt.Y - 9, 18, 18), WithAlpha(d.Item.RarityColor, 145));
            }
            DrawDot(pt, leg ? 6 : 4, d.Item.RarityColor);
        }

        // Enemy blips (boss always tracked on radar rim if alive)
        foreach (var e in combat.Enemies)
        {
            if (e.IsDead) continue;
            if (e.Kind.IsBoss())
            {
                Vector2 bossPt = ToRadarClamped(e.Position);
                float pulse = 0.7f + MathF.Sin(totalTime * 5f) * 0.3f;
                _spriteBatch.Draw(_glowTex, new Rectangle((int)bossPt.X - 11, (int)bossPt.Y - 11, 22, 22), new Color(255, 112, 42, (int)(175 * pulse)));
                DrawDot(bossPt, 9, new Color(255, 124, 48));
                continue;
            }

            if (!TryToRadar(e.Position, out var pt)) continue;
            if (e.IsElite)
            {
                DrawDot(pt, 7, new Color(252, 202, 72));
            }
            else
            {
                DrawDot(pt, 5, new Color(238, 66, 68));
            }
        }

        // Player centered at radar origin + directional facing pip
        Vector2 facing = new(MathF.Sin(combat.Player.FacingYaw), MathF.Cos(combat.Player.FacingYaw));
        _spriteBatch.Draw(_glowTex, new Rectangle((int)center.X - 10, (int)center.Y - 10, 20, 20), new Color(96, 220, 255, 130));
        DrawDot(center + facing * 6f, 4, new Color(190, 245, 255, 220));
        DrawDot(center, 7, new Color(110, 232, 255));
        DrawDot(center, 3, Color.White);

        // Subtle north indicator
        _font.DrawCentered(_spriteBatch, "N", new Vector2(center.X, rect.Y + 14), new Color(196, 208, 232, 210), 1.45f, shadow: false);
    }

    private void DrawBottomActionBar(Viewport vp, CombatSystem combat, bool useFancyIcons, float totalTime, Point mousePoint)
    {
        var p = combat.Player;
        int dockW = 706;
        int dockH = 104;
        int dockX = (vp.Width - dockW) / 2;
        int dockY = vp.Height - dockH - 32;

        // Floating dark-glass action dock
        var dockRect = new Rectangle(dockX, dockY, dockW, dockH);
        DrawGlassCard(dockRect, GlassFillDeep, BorderSubtle, corner: 14, shadowAlpha: 165);
        DrawRect(new Rectangle(dockRect.X + 20, dockRect.Y + 1, dockRect.Width - 40, 1), new Color(255, 255, 255, 42));

        // Flanking Crimson Health Orb (left) & Sapphire Mana Orb (right)
        int orbSize = 118;
        int orbY = vp.Height - orbSize - 24;
        DrawResourceOrb(
            new Rectangle(dockX - orbSize + 10, orbY, orbSize, orbSize),
            p.Health / p.Stats.MaxHealth,
            new Color(216, 36, 54),
            new Color(255, 96, 96),
            $"{(int)MathF.Ceiling(p.Health)}",
            "HP",
            totalTime);

        DrawResourceOrb(
            new Rectangle(dockX + dockW - 10, orbY, orbSize, orbSize),
            p.Mana / p.Stats.MaxMana,
            new Color(34, 114, 238),
            new Color(98, 192, 255),
            $"{(int)MathF.Ceiling(p.Mana)}",
            "MP",
            totalTime + 1.7f);

        // Modern Skill Tiles with procedural or fancy icons, keycap badges, and hover tooltips
        int slotSize = 64;
        int gap = 10;
        int totalSlotsW = 9 * slotSize + 8 * gap;
        int startX = dockX + (dockW - totalSlotsW) / 2;
        int slotY = dockY + 13;

        string? hoveredTitle = null;
        string? hoveredMeta = null;
        Rectangle hoveredRect = Rectangle.Empty;

        void DrawSlot(
            int idx,
            ProceduralTextureFactory.SkillIconKind icon,
            string hotkey,
            string title,
            string meta,
            float cooldown,
            float maxCooldown,
            Color accent,
            bool available,
            bool active = false,
            string? badge = null)
        {
            var r = new Rectangle(startX + idx * (slotSize + gap), slotY, slotSize, slotSize);
            bool hovered = r.Contains(mousePoint);
            DrawSkillSlot(r, icon, useFancyIcons, hotkey, cooldown, maxCooldown, accent, available, active, hovered, badge, totalTime);
            if (hovered)
            {
                hoveredTitle = title;
                hoveredMeta = meta;
                hoveredRect = r;
            }
        }

        DrawSlot(0, ProceduralTextureFactory.SkillIconKind.Cleave, "RMB", "ASHEN CLEAVE", $"{(int)GameConfig.CleaveManaCost} MP  •  ARC SLASH", p.CleaveCooldown, GameConfig.CleaveCooldown, new Color(244, 128, 56), p.Mana >= GameConfig.CleaveManaCost);
        DrawSlot(1, ProceduralTextureFactory.SkillIconKind.Whirlwind, "Q", "WHIRLWIND", "CHANNEL  •  SPINNING AOE", 0f, 1f, new Color(162, 206, 252), p.Mana > 4f, active: p.IsWhirlwinding);
        DrawSlot(2, ProceduralTextureFactory.SkillIconKind.Meteor, "E", "METEOR STRIKE", $"{(int)GameConfig.MeteorManaCost} MP  •  HEAVY BURST", p.MeteorCooldown, GameConfig.MeteorCooldown, new Color(255, 94, 48), p.Mana >= GameConfig.MeteorManaCost);
        DrawSlot(3, ProceduralTextureFactory.SkillIconKind.FrostNova, "C", "FROST NOVA", $"{(int)GameConfig.FrostNovaManaCost} MP  •  CHILL RING", p.FrostNovaCooldown, GameConfig.FrostNovaCooldown, new Color(92, 218, 255), p.Mana >= GameConfig.FrostNovaManaCost);
        int level = p.Stats.Level;
        bool lightningKnown = level >= GameConfig.LightningUnlockLevel;
        bool aegisKnown = level >= GameConfig.AegisUnlockLevel;
        bool wrathKnown = level >= GameConfig.WrathUnlockLevel;
        DrawSlot(4, ProceduralTextureFactory.SkillIconKind.Lightning, "V", "CHAIN LIGHTNING", lightningKnown ? $"{(int)GameConfig.LightningManaCost} MP  •  LEAPS BETWEEN FOES" : $"UNLOCKS AT LEVEL {GameConfig.LightningUnlockLevel}", p.LightningCooldown, GameConfig.LightningCooldown, new Color(160, 170, 255), lightningKnown && p.Mana >= GameConfig.LightningManaCost, badge: lightningKnown ? null : $"LV{GameConfig.LightningUnlockLevel}");
        DrawSlot(5, ProceduralTextureFactory.SkillIconKind.Aegis, "X", "ASHEN AEGIS", aegisKnown ? $"{(int)GameConfig.AegisManaCost} MP  •  ABSORBS DAMAGE" : $"UNLOCKS AT LEVEL {GameConfig.AegisUnlockLevel}", p.AegisCooldown, GameConfig.AegisCooldown, new Color(255, 204, 110), aegisKnown && p.Mana >= GameConfig.AegisManaCost, active: p.AegisTimer > 0f, badge: aegisKnown ? null : $"LV{GameConfig.AegisUnlockLevel}");
        DrawSlot(6, ProceduralTextureFactory.SkillIconKind.Wrath, "G", "CINDER WRATH", wrathKnown ? "FULL FURY  •  RAIN OF METEORS" : $"UNLOCKS AT LEVEL {GameConfig.WrathUnlockLevel}", 0f, 1f, new Color(255, 120, 40), wrathKnown && p.Fury >= GameConfig.FuryMax, active: p.WrathTimer > 0f, badge: wrathKnown ? $"{(int)(p.Fury * 100f / GameConfig.FuryMax)}%" : $"LV{GameConfig.WrathUnlockLevel}");

        DrawSlot(7, ProceduralTextureFactory.SkillIconKind.Dash, "SPC", "SHADOW DASH", $"{p.DashCharges}/{GameConfig.MaxDashCharges} CHARGES  •  EVADE", p.DashCharges == 0 ? GameConfig.DashCooldown - p.DashRechargeTimer : 0f, GameConfig.DashCooldown, new Color(172, 192, 245), p.DashCharges > 0, badge: $"{p.DashCharges}");
        DrawSlot(8, ProceduralTextureFactory.SkillIconKind.Potion, "R", "CRIMSON FLASK", $"{p.PotionCharges}/{GameConfig.MaxPotionCharges} LEFT  •  HEAL", p.PotionCooldownTimer, GameConfig.PotionCooldown, new Color(238, 62, 86), p.PotionCharges > 0, badge: $"×{p.PotionCharges}");

        // Sleek segmented XP bar along bottom of dock
        var xpTrack = new Rectangle(dockX + 20, dockY + dockH - 16, dockW - 40, 7);
        DrawNineSlice(_roundedTex, xpTrack, new Color(20, 22, 32, 240), 3);

        float xpPct = Math.Clamp(p.Stats.Experience / (float)p.Stats.ExperienceToNext, 0f, 1f);
        int xpFillW = (int)((xpTrack.Width - 2) * xpPct);
        if (xpFillW > 2)
        {
            var xpFill = new Rectangle(xpTrack.X + 1, xpTrack.Y + 1, xpFillW, xpTrack.Height - 2);
            DrawNineSlice(_roundedTex, xpFill, new Color(238, 186, 68), 3);
            _spriteBatch.Draw(_barSheenTex, xpFill, new Color(255, 255, 255, 120));
        }

        // 10 crisp subtle segment ticks across XP track
        for (int seg = 1; seg < 10; seg++)
        {
            int sx = xpTrack.X + (xpTrack.Width * seg) / 10;
            DrawRect(new Rectangle(sx, xpTrack.Y + 1, 1, xpTrack.Height - 2), new Color(8, 10, 16, 150));
        }

        // Minimalist controls strip centered underneath the dock
        _font.DrawCentered(
            _spriteBatch,
            "LMB MOVE/ATTACK   •   WASD MOVE   •   T TOWN PORTAL   •   M WORLD MAP   •   TAB GEAR   •   ALT LOOT   •   SCROLL ZOOM",
            new Vector2(vp.Width * 0.5f, vp.Height - 15),
            new Color(172, 180, 202, 210),
            1.45f,
            shadow: false);

        // Floating tooltip above hovered skill tile
        if (hoveredTitle is not null && hoveredMeta is not null)
        {
            Vector2 tSize = _font.Measure(hoveredTitle, 1.75f);
            Vector2 mSize = _font.Measure(hoveredMeta, 1.45f);
            int tipW = (int)MathF.Max(tSize.X, mSize.X) + 30;
            int tipH = 52;
            var tipRect = new Rectangle(
                Math.Clamp(hoveredRect.Center.X - tipW / 2, 12, vp.Width - tipW - 12),
                hoveredRect.Y - tipH - 12,
                tipW,
                tipH);

            DrawGlassCard(tipRect, GlassFillDeep, BorderAccent, corner: 9, shadowAlpha: 155);
            _font.DrawCentered(_spriteBatch, hoveredTitle, new Vector2(tipRect.Center.X, tipRect.Y + 16), TextPrimary, 1.75f);
            _font.DrawCentered(_spriteBatch, hoveredMeta, new Vector2(tipRect.Center.X, tipRect.Y + 36), TextMuted, 1.45f, shadow: false);
        }
    }

    private void DrawResourceOrb(
        Rectangle bounds,
        float fillFraction,
        Color deepLiquid,
        Color brightLiquid,
        string valueText,
        string subLabel,
        float animTime)
    {
        fillFraction = Math.Clamp(fillFraction, 0f, 1f);

        // Ambient colored halo behind orb
        _spriteBatch.Draw(
            _glowTex,
            new Rectangle(bounds.X - 18, bounds.Y - 18, bounds.Width + 36, bounds.Height + 36),
            WithAlpha(deepLiquid, (int)(52 + 48 * fillFraction)));

        // Dark glass sphere interior
        _spriteBatch.Draw(_circleTex, bounds, new Color(11, 13, 20, 245));

        // Multi-tone animated liquid fill
        int fillHeight = (int)(bounds.Height * fillFraction);
        if (fillHeight > 2)
        {
            int srcY = (int)((1f - fillFraction) * _circleTex.Height);
            var src = new Rectangle(0, srcY, _circleTex.Width, Math.Max(1, _circleTex.Height - srcY));
            var dst = new Rectangle(bounds.X, bounds.Y + (bounds.Height - fillHeight), bounds.Width, fillHeight);
            _spriteBatch.Draw(_circleTex, dst, src, deepLiquid);

            // Soft shimmering upper liquid glow band
            int waveShift = (int)(MathF.Sin(animTime * 2.6f) * 3f);
            int glowH = Math.Min(fillHeight, 26);
            int glowSrcH = Math.Max(1, (int)(_circleTex.Height * (glowH / (float)bounds.Height)));
            var topSrc = new Rectangle(0, srcY, _circleTex.Width, Math.Min(_circleTex.Height - srcY, glowSrcH));
            var topDst = new Rectangle(bounds.X, dst.Y + Math.Max(0, waveShift / 2), bounds.Width, glowH);
            _spriteBatch.Draw(_circleTex, topDst, topSrc, WithAlpha(brightLiquid, 135));
        }

        // Curved glass dome specular highlight + inner rim vignette
        _spriteBatch.Draw(_orbGlassTex, bounds, Color.White);

        // Sleek brushed metallic rim
        _spriteBatch.Draw(_ringTex, bounds, new Color(138, 148, 174, 215));
        _spriteBatch.Draw(
            _ringTex,
            new Rectangle(bounds.X + 2, bounds.Y + 2, bounds.Width - 4, bounds.Height - 4),
            WithAlpha(brightLiquid, 85));

        // Clean centered numeric value + micro-label
        _font.DrawCentered(_spriteBatch, valueText, new Vector2(bounds.Center.X, bounds.Center.Y - 6), Color.White, 2.45f);
        _font.DrawCentered(_spriteBatch, subLabel, new Vector2(bounds.Center.X, bounds.Center.Y + 20), new Color(216, 224, 242, 215), 1.45f, shadow: false);
    }

    private void DrawSkillSlot(
        Rectangle rect,
        ProceduralTextureFactory.SkillIconKind iconKind,
        bool useFancyIcons,
        string hotkey,
        float cooldown,
        float maxCooldown,
        Color accent,
        bool available,
        bool active,
        bool hovered,
        string? badge,
        float totalTime)
    {
        bool onCooldown = cooldown > 0.05f && maxCooldown > 0.01f;

        Color fill = active
            ? new Color(46, 42, 68, 240)
            : hovered
                ? GlassCardHover
                : GlassCardFill;

        Color border = active
            ? Color.White
            : hovered
                ? accent
                : available && !onCooldown
                    ? WithAlpha(accent, 145)
                    : new Color(62, 68, 84, 140);

        // Subtle pulse glow when active (e.g., Whirlwind channeling) or hovered
        if (active || (hovered && available))
        {
            float pulse = active ? 0.72f + MathF.Sin(totalTime * 8f) * 0.28f : 0.55f;
            _spriteBatch.Draw(
                _glowTex,
                new Rectangle(rect.X - 10, rect.Y - 10, rect.Width + 20, rect.Height + 20),
                WithAlpha(accent, (int)(115 * pulse)));
        }

        DrawNineSlice(_roundedTex, rect, fill, 10);
        _spriteBatch.Draw(_glassSheenTex, new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height / 2), Color.White);

        // Subtle radial color tint behind the icon
        if (available && !onCooldown)
        {
            _spriteBatch.Draw(
                _glowTex,
                new Rectangle(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8),
                WithAlpha(accent, active ? 115 : 58));
        }

        // Centered procedural or full-color fancy skill icon
        Texture2D? fancyIconTex = null;
        bool hasFancy = useFancyIcons && _fancySkillIcons.TryGetValue(iconKind, out fancyIconTex);
        int iconPad = hasFancy ? 9 : 13;
        var iconRect = new Rectangle(rect.X + iconPad, rect.Y + iconPad + 2, rect.Width - iconPad * 2, rect.Height - iconPad * 2);
        if (hasFancy && fancyIconTex is not null)
        {
            Color fancyTint = !available || onCooldown
                ? new Color(120, 124, 138, 170)
                : Color.White;
            _spriteBatch.Draw(fancyIconTex, iconRect, fancyTint);
        }
        else
        {
            Color iconColor = !available || onCooldown
                ? new Color(112, 118, 134, 150)
                : active
                    ? Color.White
                    : Color.Lerp(accent, Color.White, 0.35f);
            _spriteBatch.Draw(_skillIcons[iconKind], iconRect, iconColor);
        }

        // Cooldown curtain + bold countdown readout
        if (onCooldown)
        {
            float pct = Math.Clamp(cooldown / maxCooldown, 0f, 1f);
            int curH = Math.Max(4, (int)((rect.Height - 2) * pct));
            var curtain = new Rectangle(rect.X + 1, rect.Bottom - 1 - curH, rect.Width - 2, curH);
            DrawNineSlice(_roundedTex, curtain, new Color(7, 9, 15, 195), 6);
            _font.DrawCentered(_spriteBatch, $"{cooldown:0.0}", new Vector2(rect.Center.X, rect.Center.Y + 3), GoldAccent, 1.9f);
        }

        DrawNineSlice(_roundedBorderTex, rect, border, 10);

        // Modern keycap pill badge in top-left corner
        Vector2 hkSize = _font.Measure(hotkey, 1.38f);
        var keyPill = new Rectangle(rect.X + 3, rect.Y + 3, (int)hkSize.X + 10, 18);
        DrawNineSlice(_roundedTex, keyPill, new Color(8, 10, 16, 225), 4);
        DrawNineSlice(_roundedBorderTex, keyPill, new Color(130, 142, 172, 125), 4);
        _font.DrawCentered(_spriteBatch, hotkey, new Vector2(keyPill.Center.X, keyPill.Center.Y), new Color(226, 232, 246), 1.38f, shadow: false);

        // Optional charge/count pill in bottom-right corner
        if (badge is not null)
        {
            Vector2 bSize = _font.Measure(badge, 1.4f);
            var badgeRect = new Rectangle(rect.Right - (int)bSize.X - 13, rect.Bottom - 21, (int)bSize.X + 10, 18);
            DrawNineSlice(_roundedTex, badgeRect, new Color(10, 12, 18, 230), 4);
            _font.DrawCentered(_spriteBatch, badge, new Vector2(badgeRect.Center.X, badgeRect.Center.Y), available ? TextPrimary : TextMuted, 1.4f, shadow: false);
        }
    }

    private void DrawBanners(Viewport vp, CombatSystem combat)
    {
        if (combat.WaveBannerTimer > 0f)
        {
            float alpha = Math.Clamp(combat.WaveBannerTimer, 0f, 1f);
            string text = combat.WaveBannerText;
            Vector2 size = _font.Measure(text, 2.6f);
            var pill = new Rectangle((int)(vp.Width * 0.5f - size.X * 0.5f - 28), 88, (int)size.X + 56, 48);

            DrawGlassCard(
                pill,
                WithAlpha(GlassFillDeep, (int)(220 * alpha)),
                WithAlpha(GoldAccent, (int)(175 * alpha)),
                corner: 12,
                shadowAlpha: (int)(130 * alpha));

            _font.DrawCentered(_spriteBatch, text, new Vector2(pill.Center.X, pill.Center.Y), WithAlpha(GoldAccent, (int)(255 * alpha)), 2.6f);
        }

        if (combat.LevelUpBannerTimer > 0f)
        {
            float alpha = Math.Clamp(combat.LevelUpBannerTimer, 0f, 1f);
            string text = $"LEVEL UP  •  LEVEL {combat.Player.Stats.Level}";
            Vector2 size = _font.Measure(text, 2.0f);
            var pill = new Rectangle((int)(vp.Width * 0.5f - size.X * 0.5f - 24), 146, (int)size.X + 48, 38);

            DrawGlassCard(
                pill,
                WithAlpha(new Color(28, 24, 14), (int)(225 * alpha)),
                WithAlpha(new Color(255, 224, 112), (int)(210 * alpha)),
                corner: 10,
                shadowAlpha: (int)(120 * alpha));

            _font.DrawCentered(_spriteBatch, text, new Vector2(pill.Center.X, pill.Center.Y), WithAlpha(new Color(255, 234, 138), (int)(255 * alpha)), 2.0f);
        }
    }

    private void DrawInventoryOverlay(Viewport vp, CombatSystem combat, Point mousePoint)
    {
        _backpackHitboxes.Clear();

        int w = 468;
        int h = Math.Min(600, vp.Height - 220);
        var panel = new Rectangle(vp.Width - w - 20, 210, w, h);

        DrawGlassCard(panel, GlassFillDeep, BorderAccent, corner: 14, shadowAlpha: 170);
        DrawRect(new Rectangle(panel.X + 18, panel.Y + 1, panel.Width - 36, 2), WithAlpha(GoldAccent, 130));

        int y = panel.Y + 16;
        _font.Draw(_spriteBatch, "HERO & GEAR", new Vector2(panel.X + 18, y), GoldAccent, 2.1f);

        // TAB close badge on top-right
        var tabBadge = new Rectangle(panel.Right - 66, y - 2, 48, 24);
        DrawNineSlice(_roundedTex, tabBadge, GlassCardFill, 6);
        DrawNineSlice(_roundedBorderTex, tabBadge, BorderSubtle, 6);
        _font.DrawCentered(_spriteBatch, "TAB", new Vector2(tabBadge.Center.X, tabBadge.Center.Y), TextMuted, 1.4f, shadow: false);
        y += 34;

        // 4 Stat Pill Cards in a neat row
        var s = combat.Player.Stats;
        int statGap = 8;
        int statW = (w - 36 - statGap * 3) / 4;
        DrawMiniStatCard(new Rectangle(panel.X + 18 + (statW + statGap) * 0, y, statW, 50), "DMG", $"{(int)s.BaseDamage}", EmberAccent);
        DrawMiniStatCard(new Rectangle(panel.X + 18 + (statW + statGap) * 1, y, statW, 50), "ARMOR", $"{(int)s.ArmorRating}", new Color(138, 192, 248));
        DrawMiniStatCard(new Rectangle(panel.X + 18 + (statW + statGap) * 2, y, statW, 50), "CRIT", $"{(int)(s.CritChance * 100f)}%", GoldAccent);
        DrawMiniStatCard(new Rectangle(panel.X + 18 + (statW + statGap) * 3, y, statW, 50), "SPD", $"{s.MoveSpeed:0.0}", new Color(124, 228, 184));
        y += 64;

        _font.Draw(_spriteBatch, "EQUIPPED", new Vector2(panel.X + 18, y), TextMuted, 1.5f, shadow: false);
        y += 22;

        DrawGearRow(new Rectangle(panel.X + 16, y, w - 32, 48), "WEAPON", s.Weapon, hovered: false, equipHint: false); y += 54;
        DrawGearRow(new Rectangle(panel.X + 16, y, w - 32, 48), "ARMOR", s.Armor, hovered: false, equipHint: false); y += 54;
        DrawGearRow(new Rectangle(panel.X + 16, y, w - 32, 48), "AMULET", s.Amulet, hovered: false, equipHint: false); y += 60;

        _font.Draw(_spriteBatch, $"BACKPACK ({combat.Player.Backpack.Count})", new Vector2(panel.X + 18, y), TextMuted, 1.5f, shadow: false);
        string equipHintText = "CLICK TO EQUIP";
        Vector2 hintSize = _font.Measure(equipHintText, 1.38f);
        _font.Draw(_spriteBatch, equipHintText, new Vector2(panel.Right - 18 - hintSize.X, y + 1), new Color(140, 150, 174), 1.38f, shadow: false);
        y += 24;

        if (combat.Player.Backpack.Count == 0)
        {
            var emptyBox = new Rectangle(panel.X + 16, y, w - 32, 50);
            DrawNineSlice(_roundedTex, emptyBox, new Color(16, 18, 28, 165), 8);
            DrawNineSlice(_roundedBorderTex, emptyBox, new Color(64, 72, 92, 90), 8);
            _font.DrawCentered(_spriteBatch, "SLAY MONSTERS TO FIND LOOT", new Vector2(emptyBox.Center.X, emptyBox.Center.Y), TextMuted, 1.5f, shadow: false);
            return;
        }

        for (int i = 0; i < combat.Player.Backpack.Count && y + 46 < panel.Bottom - 10; i++)
        {
            var item = combat.Player.Backpack[i];
            var row = new Rectangle(panel.X + 16, y, w - 32, 46);
            _backpackHitboxes.Add((row, i));
            bool hovered = row.Contains(mousePoint);
            DrawGearRow(row, item.Slot.ToString().ToUpperInvariant(), item, hovered, equipHint: hovered);
            y += 51;
        }
    }

    private void DrawMiniStatCard(Rectangle rect, string label, string value, Color accent)
    {
        DrawNineSlice(_roundedTex, rect, GlassCardFill, 8);
        DrawNineSlice(_roundedBorderTex, rect, BorderSubtle, 8);
        _font.DrawCentered(_spriteBatch, label, new Vector2(rect.Center.X, rect.Y + 14), TextMuted, 1.38f, shadow: false);
        _font.DrawCentered(_spriteBatch, value, new Vector2(rect.Center.X, rect.Y + 34), accent, 1.95f);
    }

    private void DrawGearRow(Rectangle rect, string slotLabel, LootItem? item, bool hovered, bool equipHint)
    {
        Color rarityCol = item?.RarityColor ?? new Color(78, 84, 102);
        Color fill = hovered ? GlassCardHover : GlassCardFill;
        Color border = hovered ? rarityCol : WithAlpha(rarityCol, item is null ? 75 : 135);

        DrawNineSlice(_roundedTex, rect, fill, 9);
        DrawNineSlice(_roundedBorderTex, rect, border, 9);

        // Left rarity accent stripe
        DrawNineSlice(_roundedTex, new Rectangle(rect.X + 4, rect.Y + 6, 3, rect.Height - 12), rarityCol, 2);

        if (item is null)
        {
            _font.Draw(_spriteBatch, $"{slotLabel}  •  EMPTY", new Vector2(rect.X + 15, rect.Center.Y - 6), new Color(124, 132, 154), 1.5f, shadow: false);
            return;
        }

        _font.Draw(_spriteBatch, item.Name, new Vector2(rect.X + 15, rect.Y + 8), item.RarityColor, 1.65f);
        _font.Draw(_spriteBatch, item.ShortSummary(), new Vector2(rect.X + 15, rect.Y + 27), TextMuted, 1.4f, shadow: false);

        // Slot pill or EQUIP pill on the right
        string rightTag = equipHint ? "EQUIP" : slotLabel;
        Vector2 tagSize = _font.Measure(rightTag, 1.35f);
        var pill = new Rectangle(rect.Right - (int)tagSize.X - 20, rect.Center.Y - 11, (int)tagSize.X + 14, 22);
        DrawNineSlice(_roundedTex, pill, equipHint ? WithAlpha(GoldAccent, 55) : new Color(10, 12, 18, 195), 5);
        DrawNineSlice(_roundedBorderTex, pill, equipHint ? GoldAccent : new Color(92, 102, 126, 95), 5);
        _font.DrawCentered(_spriteBatch, rightTag, new Vector2(pill.Center.X, pill.Center.Y), equipHint ? GoldAccent : TextMuted, 1.35f, shadow: false);
    }

    private void DrawFpsBadge(Viewport vp, float currentFps)
    {
        int fpsInt = Math.Max(0, (int)MathF.Round(currentFps));
        Color fpsColor = fpsInt >= 55
            ? new Color(116, 236, 178)
            : fpsInt >= 30
                ? GoldAccent
                : new Color(242, 92, 92);

        var pill = new Rectangle(20, vp.Height - 54, 126, 34);
        DrawGlassCard(pill, GlassFill, BorderSubtle, corner: 9, shadowAlpha: 110);
        _font.Draw(_spriteBatch, "FPS", new Vector2(pill.X + 14, pill.Y + 10), TextMuted, 1.45f, shadow: false);
        string val = $"{fpsInt}";
        Vector2 valSize = _font.Measure(val, 1.85f);
        _font.Draw(_spriteBatch, val, new Vector2(pill.Right - 14 - valSize.X, pill.Y + 8), fpsColor, 1.85f);
    }

    private void DrawTitleOverlay(Viewport vp, float totalTime, Point mousePoint)
    {
        // Soft atmospheric dark scrim
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(7, 9, 15, 148));

        // Ambient warm ember glow behind title card
        _spriteBatch.Draw(
            _glowTex,
            new Rectangle(vp.Width / 2 - 360, (int)(vp.Height * 0.20f) - 90, 720, 400),
            new Color(235, 134, 52, 46));

        int cardW = Math.Min(740, vp.Width - 48);
        int cardH = 408;
        var card = new Rectangle((vp.Width - cardW) / 2, (vp.Height - cardH) / 2 - 16, cardW, cardH);

        DrawGlassCard(card, new Color(11, 13, 21, 224), BorderAccent, corner: 16, shadowAlpha: 185);
        DrawRect(new Rectangle(card.X + 28, card.Y + 1, card.Width - 56, 2), WithAlpha(GoldAccent, 165));

        // Small version pill at top of title card
        var verPill = new Rectangle(card.Center.X - 148, card.Y + 24, 296, 28);
        DrawNineSlice(_roundedTex, verPill, new Color(242, 198, 108, 28), 8);
        DrawNineSlice(_roundedBorderTex, verPill, new Color(242, 198, 108, 115), 8);
        _font.DrawCentered(_spriteBatch, "THE SEQUEL  •  V0.0.1", new Vector2(verPill.Center.X, verPill.Center.Y), GoldAccent, 1.45f, shadow: false);

        // Hero title
        _font.DrawCentered(_spriteBatch, GameConfig.Title.ToUpperInvariant(), new Vector2(card.Center.X, card.Y + 90), Color.White, 4.4f);
        _font.DrawCentered(_spriteBatch, GameConfig.Subtitle, new Vector2(card.Center.X, card.Y + 132), EmberAccent, 2.8f);
        _font.DrawCentered(_spriteBatch, "FOUR REALMS  •  THREE CROWN SHARDS  •  ONE TYRANT", new Vector2(card.Center.X, card.Y + 166), TextMuted, 1.65f);

        // Modern animated CTA pill button
        _titleStartButton = new Rectangle(card.Center.X - 180, card.Y + 196, 360, 54);
        bool startHovered = _titleStartButton.Contains(mousePoint);
        float pulse = 0.84f + MathF.Sin(totalTime * 3.2f) * 0.16f;

        _spriteBatch.Draw(
            _glowTex,
            new Rectangle(_titleStartButton.X - 24, _titleStartButton.Y - 18, _titleStartButton.Width + 48, _titleStartButton.Height + 36),
            WithAlpha(EmberAccent, (int)((startHovered ? 115 : 75) * pulse)));

        DrawNineSlice(_roundedTex, _titleStartButton, startHovered ? new Color(235, 128, 54, 245) : new Color(212, 104, 42, 232), 12);
        _spriteBatch.Draw(_barSheenTex, new Rectangle(_titleStartButton.X + 2, _titleStartButton.Y + 2, _titleStartButton.Width - 4, _titleStartButton.Height / 2), new Color(255, 255, 255, 120));
        DrawNineSlice(_roundedBorderTex, _titleStartButton, new Color(255, 222, 160, startHovered ? 245 : 185), 12);
        _font.DrawCentered(_spriteBatch, "ENTER ASHEHAVEN", new Vector2(_titleStartButton.Center.X, _titleStartButton.Center.Y), Color.White, 2.05f);

        // Secondary Settings button
        _titleSettingsButton = new Rectangle(card.Center.X - 140, _titleStartButton.Bottom + 14, 280, 44);
        bool settingsHovered = _titleSettingsButton.Contains(mousePoint);
        DrawNineSlice(_roundedTex, _titleSettingsButton, settingsHovered ? GlassCardHover : GlassCardFill, 10);
        DrawNineSlice(_roundedBorderTex, _titleSettingsButton, settingsHovered ? GoldAccent : BorderSubtle, 10);
        _font.DrawCentered(_spriteBatch, "SETTINGS", new Vector2(_titleSettingsButton.Center.X, _titleSettingsButton.Center.Y), settingsHovered ? GoldAccent : TextPrimary, 1.85f);

        _font.DrawCentered(_spriteBatch, "ENTER TO PLAY  •  O FOR SETTINGS", new Vector2(card.Center.X, card.Bottom - 26), TextMuted, 1.45f, shadow: false);

        // Clean bottom controls pill
        var ctrlPill = new Rectangle((vp.Width - 1100) / 2, card.Bottom + 16, Math.Min(1100, vp.Width - 36), 42);
        ctrlPill.X = (vp.Width - ctrlPill.Width) / 2;
        DrawGlassCard(ctrlPill, new Color(12, 14, 22, 195), BorderSubtle, corner: 10, shadowAlpha: 110);
        _font.DrawCentered(
            _spriteBatch,
            "WASD MOVE  •  RMB CLEAVE  •  Q SPIN  •  E METEOR  •  C FROST  •  V BOLT  •  X AEGIS  •  G WRATH  •  SPC DASH",
            new Vector2(ctrlPill.Center.X, ctrlPill.Center.Y),
            new Color(196, 204, 224),
            1.45f,
            shadow: false);
    }

    private void DrawPausedOverlay(Viewport vp, CombatSystem combat, Point mousePoint)
    {
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(6, 8, 14, 178));

        int w = 600;
        int h = 344;
        var box = new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2, w, h);

        _spriteBatch.Draw(_glowTex, new Rectangle(box.X - 40, box.Y - 30, box.Width + 80, box.Height + 60), WithAlpha(GoldAccent, 42));
        DrawGlassCard(box, GlassFillDeep, WithAlpha(GoldAccent, 195), corner: 16, shadowAlpha: 190);
        DrawRect(new Rectangle(box.X + 24, box.Y + 1, box.Width - 48, 2), WithAlpha(GoldAccent, 185));

        _font.DrawCentered(_spriteBatch, "GAME PAUSED", new Vector2(box.Center.X, box.Y + 46), GoldAccent, 3.1f);

        // Run summary pill row
        var stats = combat.Player.Stats;
        int pillW = 126;
        int pillGap = 12;
        int rowW = pillW * 4 + pillGap * 3;
        int startX = box.Center.X - rowW / 2;
        int rowY = box.Y + 86;

        string shortZone = ShortZone(combat.CurrentRegion);
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 0, rowY, pillW, 50), "ZONE", shortZone, GoldAccent);
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 1, rowY, pillW, 50), "LEVEL", $"{stats.Level}", TextPrimary);
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 2, rowY, pillW, 50), "SLAIN", $"{stats.Kills}", new Color(238, 118, 118));
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 3, rowY, pillW, 50), "GOLD", $"{stats.Gold}", new Color(246, 206, 98));

        // 2x2 Action Button Grid: RESUME | SETTINGS, RESTART RUN | EXIT GAME
        int btnGap = 12;
        int btnW = (rowW - btnGap) / 2;
        int btnH = 46;
        int btnRow1Y = box.Y + 158;
        int btnRow2Y = btnRow1Y + btnH + btnGap;

        _pauseResumeButton = new Rectangle(startX, btnRow1Y, btnW, btnH);
        _pauseSettingsButton = new Rectangle(startX + btnW + btnGap, btnRow1Y, btnW, btnH);
        _pauseRestartButton = new Rectangle(startX, btnRow2Y, btnW, btnH);
        _pauseExitButton = new Rectangle(startX + btnW + btnGap, btnRow2Y, btnW, btnH);

        DrawActionButton(_pauseResumeButton, "RESUME", _pauseResumeButton.Contains(mousePoint), primary: true, GoldAccent);
        DrawActionButton(_pauseSettingsButton, "SETTINGS", _pauseSettingsButton.Contains(mousePoint), primary: false, GoldAccent);
        DrawActionButton(_pauseRestartButton, "RESTART RUN", _pauseRestartButton.Contains(mousePoint), primary: false, new Color(240, 168, 86));
        DrawActionButton(_pauseExitButton, "EXIT GAME", _pauseExitButton.Contains(mousePoint), primary: false, new Color(238, 86, 86));

        _font.DrawCentered(
            _spriteBatch,
            "ESC RESUME   •   O SETTINGS   •   R RESTART RUN",
            new Vector2(box.Center.X, box.Bottom - 30),
            TextMuted,
            1.45f,
            shadow: false);
    }

    private void DrawSettingsOverlay(Viewport vp, GameSettings settings, SettingsTab activeTab, Point mousePoint)
    {
        _settingsControls.Clear();

        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(5, 7, 13, 192));

        int w = Math.Min(780, vp.Width - 40);
        int h = Math.Min(696, vp.Height - 28);
        var panel = new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2, w, h);

        _spriteBatch.Draw(_glowTex, new Rectangle(panel.X - 42, panel.Y - 30, panel.Width + 84, panel.Height + 60), WithAlpha(GoldAccent, 36));
        DrawGlassCard(panel, GlassFillDeep, BorderAccent, corner: 16, shadowAlpha: 200);
        DrawRect(new Rectangle(panel.X + 28, panel.Y + 1, panel.Width - 56, 2), WithAlpha(GoldAccent, 175));

        // Header
        int padX = 28;
        int y = panel.Y + 20;
        _font.Draw(_spriteBatch, "SETTINGS", new Vector2(panel.X + padX, y), GoldAccent, 2.65f);

        var escBadge = new Rectangle(panel.Right - padX - 118, y + 1, 118, 28);
        DrawNineSlice(_roundedTex, escBadge, GlassCardFill, 7);
        DrawNineSlice(_roundedBorderTex, escBadge, BorderSubtle, 7);
        _font.DrawCentered(_spriteBatch, "ESC CLOSE", new Vector2(escBadge.Center.X, escBadge.Center.Y), TextMuted, 1.38f, shadow: false);
        y += 40;

        // Section Tabs: 1. Graphics / Display | 2. Game Options
        int tabGap = 12;
        int tabW = (w - padX * 2 - tabGap) / 2;
        int tabH = 42;
        _settingsTabGraphicsRect = new Rectangle(panel.X + padX, y, tabW, tabH);
        _settingsTabGameplayRect = new Rectangle(panel.X + padX + tabW + tabGap, y, tabW, tabH);

        DrawSettingsTabButton(_settingsTabGraphicsRect, "GRAPHICS / DISPLAY", activeTab == SettingsTab.Graphics, _settingsTabGraphicsRect.Contains(mousePoint));
        DrawSettingsTabButton(_settingsTabGameplayRect, "GAME OPTIONS", activeTab == SettingsTab.Gameplay, _settingsTabGameplayRect.Contains(mousePoint));
        y += tabH + 14;

        // Interactive Option Rows (up to 8 rows per section)
        int rowX = panel.X + padX;
        int rowW = w - padX * 2;
        int rowH = 44;
        int rowGap = 4;

        if (activeTab == SettingsTab.Graphics)
        {
            DrawStepperRow(
                new Rectangle(rowX, y, rowW, rowH),
                "GRAPHICS STYLE",
                "SWITCH BETWEEN PROCEDURAL & IMAGE TEXTURES",
                settings.GraphicsStyleLabel,
                () => settings.GraphicsStyle = settings.GraphicsStyle == GraphicsStyleOption.Procedural ? GraphicsStyleOption.Fancy : GraphicsStyleOption.Procedural,
                () => settings.GraphicsStyle = settings.GraphicsStyle == GraphicsStyleOption.Procedural ? GraphicsStyleOption.Fancy : GraphicsStyleOption.Procedural,
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawStepperRow(
                new Rectangle(rowX, y, rowW, rowH),
                "DISPLAY MODE",
                "WINDOWED, BORDERLESS, OR FULLSCREEN",
                settings.DisplayModeLabel,
                () => settings.DisplayMode = (DisplayModeOption)(((int)settings.DisplayMode + 2) % 3),
                () => settings.DisplayMode = (DisplayModeOption)(((int)settings.DisplayMode + 1) % 3),
                requiresDisplayApply: true,
                mousePoint);
            y += rowH + rowGap;

            DrawStepperRow(
                new Rectangle(rowX, y, rowW, rowH),
                "RESOLUTION",
                "WINDOW & FULLSCREEN BACKBUFFER SIZE",
                settings.ResolutionLabel,
                () => settings.ResolutionIndex = (settings.ResolutionIndex + GameSettings.ResolutionPresets.Length - 1) % GameSettings.ResolutionPresets.Length,
                () => settings.ResolutionIndex = (settings.ResolutionIndex + 1) % GameSettings.ResolutionPresets.Length,
                requiresDisplayApply: true,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "VSYNC",
                "SYNC FRAME RATE TO MONITOR REFRESH",
                settings.VSync,
                () => settings.VSync = !settings.VSync,
                requiresDisplayApply: true,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "ANTI-ALIASING",
                "MULTISAMPLE EDGE SMOOTHING (MSAA)",
                settings.AntiAliasing,
                () => settings.AntiAliasing = !settings.AntiAliasing,
                requiresDisplayApply: true,
                mousePoint);
            y += rowH + rowGap;

            DrawStepperRow(
                new Rectangle(rowX, y, rowW, rowH),
                "BRIGHTNESS",
                "WORLD AMBIENT & DIRECTIONAL LIGHTING",
                $"{(int)MathF.Round(settings.Brightness * 100f)}%",
                () => settings.Brightness = MathF.Max(0.7f, settings.Brightness - 0.1f),
                () => settings.Brightness = MathF.Min(1.4f, settings.Brightness + 0.1f),
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "ATMOSPHERIC FOG",
                "DISTANCE HAZE ACROSS THE OUTER WILDS",
                settings.AtmosphericFog,
                () => settings.AtmosphericFog = !settings.AtmosphericFog,
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "DYNAMIC SHADOWS",
                "REAL-TIME SHADOW MAPPING FROM SUN & MOON",
                settings.Shadows,
                () => settings.Shadows = !settings.Shadows,
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "BLOOM",
                "SOFT GLOW AROUND FIRE & MAGIC",
                settings.Bloom,
                () => settings.Bloom = !settings.Bloom,
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "FPS COUNTER",
                "SHOW LIVE FRAME RATE IN BOTTOM-LEFT",
                settings.ShowFps,
                () => settings.ShowFps = !settings.ShowFps,
                requiresDisplayApply: false,
                mousePoint);
        }
        else
        {
            DrawStepperRow(
                new Rectangle(rowX, y, rowW, rowH),
                "MASTER VOLUME",
                "PROCEDURAL COMBAT & UI SOUND LEVEL",
                $"{(int)MathF.Round(settings.MasterVolume * 100f)}%",
                () => settings.MasterVolume = MathF.Max(0f, settings.MasterVolume - 0.1f),
                () => settings.MasterVolume = MathF.Min(1f, settings.MasterVolume + 0.1f),
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawStepperRow(
                new Rectangle(rowX, y, rowW, rowH),
                "MUSIC VOLUME",
                "REGION THEMES & BATTLE DRUMS",
                $"{(int)MathF.Round(settings.MusicVolume * 100f)}%",
                () => settings.MusicVolume = MathF.Max(0f, settings.MusicVolume - 0.1f),
                () => settings.MusicVolume = MathF.Min(1f, settings.MusicVolume + 0.1f),
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "SCREEN SHAKE",
                "CAMERA IMPACT SHAKE ON HEAVY HITS",
                settings.ScreenShake,
                () => settings.ScreenShake = !settings.ScreenShake,
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawStepperRow(
                new Rectangle(rowX, y, rowW, rowH),
                "CAMERA ZOOM SPEED",
                "MOUSE WHEEL ZOOM SENSITIVITY",
                settings.ZoomSpeedLabel,
                () => settings.CameraZoomSpeedIndex = (settings.CameraZoomSpeedIndex + GameSettings.ZoomSpeedPresets.Length - 1) % GameSettings.ZoomSpeedPresets.Length,
                () => settings.CameraZoomSpeedIndex = (settings.CameraZoomSpeedIndex + 1) % GameSettings.ZoomSpeedPresets.Length,
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "FLOATING NUMBERS",
                "SHOW DAMAGE, CRIT, & HEAL NUMBERS",
                settings.ShowDamageNumbers,
                () => settings.ShowDamageNumbers = !settings.ShowDamageNumbers,
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawStepperRow(
                new Rectangle(rowX, y, rowW, rowH),
                "ENEMY HEALTH BARS",
                "DAMAGED, ALWAYS VISIBLE, OR OFF",
                settings.EnemyHealthBarLabel,
                () => settings.EnemyHealthBars = (EnemyHealthBarMode)(((int)settings.EnemyHealthBars + 2) % 3),
                () => settings.EnemyHealthBars = (EnemyHealthBarMode)(((int)settings.EnemyHealthBars + 1) % 3),
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "ALWAYS SHOW LOOT",
                "KEEP ALL GROUND LOOT LABELS VISIBLE",
                settings.AlwaysShowLoot,
                () => settings.AlwaysShowLoot = !settings.AlwaysShowLoot,
                requiresDisplayApply: false,
                mousePoint);
            y += rowH + rowGap;

            DrawToggleRow(
                new Rectangle(rowX, y, rowW, rowH),
                "SHOW MINIMAP",
                "DISPLAY CIRCULAR RADAR IN TOP-RIGHT",
                settings.ShowMinimap,
                () => settings.ShowMinimap = !settings.ShowMinimap,
                requiresDisplayApply: false,
                mousePoint);
        }

        // Footer actions: RESET DEFAULTS | SAVED AUTOMATICALLY | DONE
        int footerY = panel.Bottom - 62;
        DrawRect(new Rectangle(panel.X + padX, footerY - 12, w - padX * 2, 1), new Color(255, 255, 255, 24));

        _settingsResetButton = new Rectangle(panel.X + padX, footerY, 206, 42);
        _settingsCloseButton = new Rectangle(panel.Right - padX - 156, footerY, 156, 42);

        DrawActionButton(_settingsResetButton, "RESET DEFAULTS", _settingsResetButton.Contains(mousePoint), primary: false, new Color(238, 128, 96));
        _font.DrawCentered(_spriteBatch, "CHANGES SAVE AUTOMATICALLY", new Vector2(panel.Center.X + 24, footerY + 21), TextMuted, 1.38f, shadow: false);
        DrawActionButton(_settingsCloseButton, "DONE", _settingsCloseButton.Contains(mousePoint), primary: true, GoldAccent);
    }

    private void DrawSettingsTabButton(Rectangle rect, string label, bool active, bool hovered)
    {
        Color fill = active
            ? new Color(46, 38, 28, 240)
            : hovered
                ? GlassCardHover
                : GlassCardFill;
        Color border = active ? GoldAccent : hovered ? WithAlpha(GoldAccent, 150) : BorderSubtle;

        DrawNineSlice(_roundedTex, rect, fill, 10);
        if (active)
        {
            DrawRect(new Rectangle(rect.X + 18, rect.Bottom - 3, rect.Width - 36, 2), GoldAccent);
        }
        DrawNineSlice(_roundedBorderTex, rect, border, 10);
        _font.DrawCentered(_spriteBatch, label, new Vector2(rect.Center.X, rect.Center.Y), active ? GoldAccent : hovered ? Color.White : TextMuted, 1.72f);
    }

    private void DrawToggleRow(
        Rectangle row,
        string label,
        string description,
        bool value,
        Action toggleAction,
        bool requiresDisplayApply,
        Point mousePoint)
    {
        bool rowHovered = row.Contains(mousePoint);
        DrawNineSlice(_roundedTex, row, rowHovered ? new Color(24, 28, 42, 224) : GlassCardFill, 10);
        DrawNineSlice(_roundedBorderTex, row, rowHovered ? WithAlpha(GoldAccent, 125) : new Color(72, 80, 104, 115), 10);

        _font.Draw(_spriteBatch, label, new Vector2(row.X + 16, row.Y + 8), TextPrimary, 1.62f);
        _font.Draw(_spriteBatch, description, new Vector2(row.X + 16, row.Y + 28), TextMuted, 1.35f, shadow: false);

        var pill = new Rectangle(row.Right - 134, row.Y + 8, 118, row.Height - 16);
        bool pillHovered = pill.Contains(mousePoint);
        Color activeFill = new Color(36, 118, 86, pillHovered ? 245 : 225);
        Color inactiveFill = new Color(32, 36, 48, pillHovered ? 240 : 215);
        Color activeBorder = new Color(110, 238, 178, pillHovered ? 245 : 195);
        Color inactiveBorder = pillHovered ? BorderAccent : BorderSubtle;

        DrawNineSlice(_roundedTex, pill, value ? activeFill : inactiveFill, 9);
        DrawNineSlice(_roundedBorderTex, pill, value ? activeBorder : inactiveBorder, 9);
        _font.DrawCentered(
            _spriteBatch,
            value ? "ON" : "OFF",
            new Vector2(pill.Center.X, pill.Center.Y),
            value ? Color.White : TextMuted,
            1.65f);

        _settingsControls.Add((row, toggleAction, requiresDisplayApply));
    }

    private void DrawStepperRow(
        Rectangle row,
        string label,
        string description,
        string valueText,
        Action decrementAction,
        Action incrementAction,
        bool requiresDisplayApply,
        Point mousePoint)
    {
        bool rowHovered = row.Contains(mousePoint);
        DrawNineSlice(_roundedTex, row, rowHovered ? new Color(24, 28, 42, 224) : GlassCardFill, 10);
        DrawNineSlice(_roundedBorderTex, row, rowHovered ? WithAlpha(GoldAccent, 125) : new Color(72, 80, 104, 115), 10);

        _font.Draw(_spriteBatch, label, new Vector2(row.X + 16, row.Y + 8), TextPrimary, 1.62f);
        _font.Draw(_spriteBatch, description, new Vector2(row.X + 16, row.Y + 28), TextMuted, 1.35f, shadow: false);

        int ctrlH = row.Height - 16;
        int ctrlY = row.Y + 8;
        int btnW = 38;
        int valW = 148;
        int gap = 6;
        int totalCtrlW = btnW * 2 + valW + gap * 2;
        int ctrlX = row.Right - 16 - totalCtrlW;

        var decRect = new Rectangle(ctrlX, ctrlY, btnW, ctrlH);
        var valRect = new Rectangle(decRect.Right + gap, ctrlY, valW, ctrlH);
        var incRect = new Rectangle(valRect.Right + gap, ctrlY, btnW, ctrlH);

        bool decHovered = decRect.Contains(mousePoint);
        bool incHovered = incRect.Contains(mousePoint);

        DrawNineSlice(_roundedTex, decRect, decHovered ? GlassCardHover : new Color(14, 17, 26, 230), 8);
        DrawNineSlice(_roundedBorderTex, decRect, decHovered ? GoldAccent : BorderSubtle, 8);
        _font.DrawCentered(_spriteBatch, "-", new Vector2(decRect.Center.X, decRect.Center.Y), decHovered ? GoldAccent : TextPrimary, 2.0f);

        DrawNineSlice(_roundedTex, valRect, new Color(12, 15, 24, 230), 8);
        DrawNineSlice(_roundedBorderTex, valRect, new Color(96, 106, 134, 120), 8);
        _font.DrawCentered(_spriteBatch, valueText, new Vector2(valRect.Center.X, valRect.Center.Y), GoldAccent, 1.55f);

        DrawNineSlice(_roundedTex, incRect, incHovered ? GlassCardHover : new Color(14, 17, 26, 230), 8);
        DrawNineSlice(_roundedBorderTex, incRect, incHovered ? GoldAccent : BorderSubtle, 8);
        _font.DrawCentered(_spriteBatch, "+", new Vector2(incRect.Center.X, incRect.Center.Y), incHovered ? GoldAccent : TextPrimary, 2.0f);

        _settingsControls.Add((decRect, decrementAction, requiresDisplayApply));
        _settingsControls.Add((incRect, incrementAction, requiresDisplayApply));
    }

    private void DrawActionButton(Rectangle rect, string label, bool hovered, bool primary, Color accent)
    {
        if (primary)
        {
            DrawNineSlice(_roundedTex, rect, hovered ? new Color(235, 128, 54, 245) : new Color(206, 102, 42, 232), 10);
            _spriteBatch.Draw(_barSheenTex, new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height / 2), new Color(255, 255, 255, 110));
            DrawNineSlice(_roundedBorderTex, rect, new Color(255, 224, 165, hovered ? 245 : 185), 10);
            _font.DrawCentered(_spriteBatch, label, new Vector2(rect.Center.X, rect.Center.Y), Color.White, 1.75f);
            return;
        }

        DrawNineSlice(_roundedTex, rect, hovered ? GlassCardHover : GlassCardFill, 10);
        DrawNineSlice(_roundedBorderTex, rect, hovered ? accent : BorderSubtle, 10);
        _font.DrawCentered(_spriteBatch, label, new Vector2(rect.Center.X, rect.Center.Y), hovered ? accent : TextPrimary, 1.65f);
    }

    private void DrawModalBanner(Viewport vp, string title, string subtitle, Color accent, CombatSystem combat)
    {
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(6, 8, 14, 175));

        int w = 580;
        int h = 236;
        var box = new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2, w, h);

        _spriteBatch.Draw(_glowTex, new Rectangle(box.X - 40, box.Y - 30, box.Width + 80, box.Height + 60), WithAlpha(accent, 42));
        DrawGlassCard(box, GlassFillDeep, WithAlpha(accent, 195), corner: 16, shadowAlpha: 190);
        DrawRect(new Rectangle(box.X + 24, box.Y + 1, box.Width - 48, 2), WithAlpha(accent, 185));

        _font.DrawCentered(_spriteBatch, title, new Vector2(box.Center.X, box.Y + 48), accent, 3.2f);

        // Run summary pill row
        var stats = combat.Player.Stats;
        int pillW = 120;
        int pillGap = 12;
        int rowW = pillW * 4 + pillGap * 3;
        int startX = box.Center.X - rowW / 2;
        int rowY = box.Y + 90;

        string shortZone = ShortZone(combat.CurrentRegion);
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 0, rowY, pillW, 50), "ZONE", shortZone, GoldAccent);
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 1, rowY, pillW, 50), "LEVEL", $"{stats.Level}", TextPrimary);
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 2, rowY, pillW, 50), "SLAIN", $"{stats.Kills}", new Color(238, 118, 118));
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 3, rowY, pillW, 50), "GOLD", $"{stats.Gold}", new Color(246, 206, 98));

        // Action prompt pill
        var promptPill = new Rectangle(box.Center.X - 240, box.Bottom - 58, 480, 40);
        DrawNineSlice(_roundedTex, promptPill, GlassCardFill, 9);
        DrawNineSlice(_roundedBorderTex, promptPill, BorderSubtle, 9);
        _font.DrawCentered(_spriteBatch, subtitle, new Vector2(promptPill.Center.X, promptPill.Center.Y), TextPrimary, 1.58f, shadow: false);
    }

    private void DrawGlassCard(Rectangle rect, Color fill, Color border, int corner = 12, int shadowAlpha = 140)
    {
        if (shadowAlpha > 0)
        {
            var shadowRect = new Rectangle(rect.X - 10, rect.Y - 6, rect.Width + 20, rect.Height + 18);
            DrawNineSlice(_shadowTex, shadowRect, new Color(255, 255, 255, shadowAlpha), ShadowCorner, ShadowTexSize);
        }

        DrawNineSlice(_roundedTex, rect, fill, corner);

        // Subtle glass sheen across upper half
        var sheenRect = new Rectangle(rect.X + 2, rect.Y + 2, Math.Max(1, rect.Width - 4), Math.Max(1, rect.Height - 4));
        _spriteBatch.Draw(_glassSheenTex, sheenRect, Color.White);

        DrawNineSlice(_roundedBorderTex, rect, border, corner);
    }

    private void DrawNineSlice(Texture2D tex, Rectangle dst, Color color, int corner, int texSize = NineSliceTexSize)
    {
        if (dst.Width <= 0 || dst.Height <= 0 || color.A == 0)
        {
            return;
        }

        int c = Math.Min(corner, Math.Min(dst.Width / 2, dst.Height / 2));
        int srcC = Math.Min(texSize == ShadowTexSize ? ShadowCorner : NineSliceCorner, texSize / 2);

        if (c <= 1)
        {
            _spriteBatch.Draw(tex, dst, color);
            return;
        }

        int srcMid = texSize - srcC * 2;
        int dstMidW = dst.Width - c * 2;
        int dstMidH = dst.Height - c * 2;

        // Corners
        _spriteBatch.Draw(tex, new Rectangle(dst.X, dst.Y, c, c), new Rectangle(0, 0, srcC, srcC), color);
        _spriteBatch.Draw(tex, new Rectangle(dst.Right - c, dst.Y, c, c), new Rectangle(texSize - srcC, 0, srcC, srcC), color);
        _spriteBatch.Draw(tex, new Rectangle(dst.X, dst.Bottom - c, c, c), new Rectangle(0, texSize - srcC, srcC, srcC), color);
        _spriteBatch.Draw(tex, new Rectangle(dst.Right - c, dst.Bottom - c, c, c), new Rectangle(texSize - srcC, texSize - srcC, srcC, srcC), color);

        // Top & bottom edges
        if (dstMidW > 0)
        {
            _spriteBatch.Draw(tex, new Rectangle(dst.X + c, dst.Y, dstMidW, c), new Rectangle(srcC, 0, srcMid, srcC), color);
            _spriteBatch.Draw(tex, new Rectangle(dst.X + c, dst.Bottom - c, dstMidW, c), new Rectangle(srcC, texSize - srcC, srcMid, srcC), color);
        }

        // Left & right edges
        if (dstMidH > 0)
        {
            _spriteBatch.Draw(tex, new Rectangle(dst.X, dst.Y + c, c, dstMidH), new Rectangle(0, srcC, srcC, srcMid), color);
            _spriteBatch.Draw(tex, new Rectangle(dst.Right - c, dst.Y + c, c, dstMidH), new Rectangle(texSize - srcC, srcC, srcC, srcMid), color);
        }

        // Center
        if (dstMidW > 0 && dstMidH > 0)
        {
            _spriteBatch.Draw(tex, new Rectangle(dst.X + c, dst.Y + c, dstMidW, dstMidH), new Rectangle(srcC, srcC, srcMid, srcMid), color);
        }
    }

    private void DrawDot(Vector2 center, int diameter, Color color)
    {
        int r = diameter / 2;
        _spriteBatch.Draw(_circleTex, new Rectangle((int)MathF.Round(center.X - r), (int)MathF.Round(center.Y - r), diameter, diameter), color);
    }

    private static Color WithAlpha(Color color, int alpha)
        => new(color.R, color.G, color.B, Math.Clamp(alpha, 0, 255));

    private void DrawRect(Rectangle rect, Color color) => _spriteBatch.Draw(_pixel, rect, color);

    public void Dispose()
    {
        _spriteBatch.Dispose();
        _pixel.Dispose();
        _circleTex.Dispose();
        _ringTex.Dispose();
        _glowTex.Dispose();
        _roundedTex.Dispose();
        _roundedBorderTex.Dispose();
        _shadowTex.Dispose();
        _glassSheenTex.Dispose();
        _barSheenTex.Dispose();
        _orbGlassTex.Dispose();
        _radarFrameTex.Dispose();
        foreach (var icon in _skillIcons.Values)
        {
            icon.Dispose();
        }
        foreach (var icon in _fancySkillIcons.Values)
        {
            icon.Dispose();
        }
        _font.Dispose();
    }
}
