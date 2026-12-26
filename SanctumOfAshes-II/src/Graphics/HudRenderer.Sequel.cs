using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshesII.Core;
using SanctumOfAshesII.Gameplay;
using SanctumOfAshesII.World;

namespace SanctumOfAshesII.Graphics;

/// <summary>Sequel overlays: quest tracker, statuses, combo, boon choice and the world map.</summary>
public sealed partial class HudRenderer
{
    private readonly List<Rectangle> _boonCards = [];
    private readonly List<(Rectangle Rect, WorldRegion Region)> _mapNodes = [];

    public int HitTestBoon(Vector2 mouse) => _boonCards.FindIndex(r => r.Contains((int)mouse.X, (int)mouse.Y));

    public WorldRegion? HitTestMap(Vector2 mouse)
    {
        foreach (var (rect, region) in _mapNodes)
        {
            if (rect.Contains((int)mouse.X, (int)mouse.Y)) return region;
        }
        return null;
    }

    private static string ShortZone(WorldRegion region) => region switch
    {
        WorldRegion.Ashehaven => "TOWN",
        WorldRegion.AshenMoors => "MOORS",
        WorldRegion.WhisperingWoods => "WOODS",
        WorldRegion.SunkenGraveyard => "CRYPT",
        WorldRegion.RuinedCathedral => "SPIRE",
        WorldRegion.FrostfellReach => "FROST",
        WorldRegion.CinderWastes => "WASTES",
        WorldRegion.DrownedFen => "FEN",
        WorldRegion.CinderThrone => "THRONE",
        _ => "WILDS"
    };

    private void DrawQuestTracker(CombatSystem combat)
    {
        var rect = new Rectangle(20, 90, 330, 58);
        DrawGlassCard(rect, GlassFill, BorderSubtle, corner: 10, shadowAlpha: 100);

        string objective = combat.Victory
            ? "THE REALMS ARE FREE"
            : combat.ThroneOpen
                ? "SLAY THE TYRANT AT THE CINDER THRONE"
                : "CLAIM THE THREE CROWN SHARDS";
        _font.Draw(_spriteBatch, objective, new Vector2(rect.X + 14, rect.Y + 9), GoldAccent, 1.45f);

        (WorldRegion Region, string Name, Color Color)[] shards =
        [
            (WorldRegion.FrostfellReach, "FROST", new Color(120, 215, 255)),
            (WorldRegion.CinderWastes, "PYRE", new Color(255, 130, 50)),
            (WorldRegion.DrownedFen, "FEN", new Color(140, 230, 90))
        ];
        for (int i = 0; i < shards.Length; i++)
        {
            var (region, name, color) = shards[i];
            bool claimed = combat.Shards.Contains(region);
            int x = rect.X + 14 + i * 104;
            DrawDot(new Vector2(x + 6, rect.Y + 40), 12, claimed ? color : new Color(52, 58, 74));
            _font.Draw(_spriteBatch, name, new Vector2(x + 18, rect.Y + 34), claimed ? color : TextMuted, 1.4f, shadow: false);
        }
    }

    private void DrawStatusChips(Viewport vp, CombatSystem combat)
    {
        var p = combat.Player;
        var chips = new List<(string Text, Color Color)>();
        if (p.AegisTimer > 0f) chips.Add(($"WARDED {(int)p.AegisPool}", new Color(255, 214, 130)));
        if (p.WrathTimer > 0f) chips.Add(($"WRATH {p.WrathTimer:0.0}", new Color(255, 130, 50)));
        if (p.ChillTimer > 0f) chips.Add(("CHILLED", new Color(130, 215, 255)));
        if (p.PoisonTimer > 0f) chips.Add(("POISONED", new Color(150, 235, 90)));
        if (chips.Count == 0) return;

        const int width = 132, gap = 8;
        int x = (vp.Width - (chips.Count * width + (chips.Count - 1) * gap)) / 2;
        foreach (var (text, color) in chips)
        {
            var rect = new Rectangle(x, vp.Height - 180, width, 28);
            DrawNineSlice(_roundedTex, rect, GlassFillDeep, 8);
            DrawNineSlice(_roundedBorderTex, rect, WithAlpha(color, 190), 8);
            _font.DrawCentered(_spriteBatch, text, new Vector2(rect.Center.X, rect.Center.Y), color, 1.45f);
            x += width + gap;
        }
    }

    private void DrawCombo(Viewport vp, CombatSystem combat)
    {
        if (combat.Combo < 3) return;
        float fade = Math.Clamp(combat.ComboTimer, 0f, 1f);
        var center = new Vector2(vp.Width - 110, vp.Height * 0.42f);
        float pop = 1f + MathF.Max(0f, combat.ComboTimer - 3f) * 1.6f;
        _font.DrawCentered(_spriteBatch, $"X{combat.Combo}", center, WithAlpha(new Color(255, 160, 70), (int)(255 * fade)), 4.2f * pop);
        _font.DrawCentered(_spriteBatch, "COMBO", center + new Vector2(0, 34), WithAlpha(TextPrimary, (int)(220 * fade)), 1.6f);
    }

    private void DrawBoonChoice(Viewport vp, CombatSystem combat, Point mousePoint)
    {
        _boonCards.Clear();
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(6, 8, 14, 165));

        int centerY = vp.Height / 2;
        _font.DrawCentered(_spriteBatch, "CHOOSE A BOON", new Vector2(vp.Width * 0.5f, centerY - 150), GoldAccent, 3.4f);
        _font.DrawCentered(_spriteBatch, $"LEVEL {combat.Player.Stats.Level}  •  CLICK OR PRESS 1, 2, 3", new Vector2(vp.Width * 0.5f, centerY - 112), TextMuted, 1.6f);

        const int width = 320, height = 180, gap = 20;
        int x = (vp.Width - (width * 3 + gap * 2)) / 2;
        for (int i = 0; i < combat.PendingBoons.Count; i++)
        {
            var boon = combat.PendingBoons[i];
            var card = new Rectangle(x + i * (width + gap), centerY - 80, width, height);
            bool hovered = card.Contains(mousePoint);
            if (hovered) card.Y -= 8;
            _spriteBatch.Draw(_glowTex, new Rectangle(card.X - 30, card.Y - 30, card.Width + 60, card.Height + 60), WithAlpha(boon.Color, hovered ? 90 : 40));
            DrawGlassCard(card, hovered ? GlassCardHover : GlassFillDeep, WithAlpha(boon.Color, hovered ? 255 : 170), corner: 14, shadowAlpha: 170);
            DrawDot(new Vector2(card.Center.X, card.Y + 42), 36, boon.Color);
            _font.DrawCentered(_spriteBatch, boon.Name, new Vector2(card.Center.X, card.Y + 92), boon.Color, 2.1f);
            _font.DrawCentered(_spriteBatch, boon.Description, new Vector2(card.Center.X, card.Y + 128), TextPrimary, 1.4f, shadow: false);
            _font.DrawCentered(_spriteBatch, $"{i + 1}", new Vector2(card.Center.X, card.Y + 158), TextMuted, 1.6f);
            _boonCards.Add(card);
        }
    }

    private void DrawWorldMap(Viewport vp, CombatSystem combat, ArenaMap map, Point mousePoint, float totalTime)
    {
        _mapNodes.Clear();
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(5, 7, 12, 200));

        int size = Math.Min(vp.Height - 150, vp.Width - 80);
        var panel = new Rectangle((vp.Width - size) / 2, (vp.Height - size) / 2 + 24, size, size);
        _font.DrawCentered(_spriteBatch, "THE SHATTERED REALMS", new Vector2(vp.Width * 0.5f, panel.Y - 40), GoldAccent, 2.8f);
        DrawGlassCard(panel, GlassFillDeep, BorderAccent, corner: 16, shadowAlpha: 200);

        float scale = size / (GameConfig.WorldHalfSize * 2f);
        Vector2 ToMap(Vector3 world) => new(panel.Center.X + world.X * scale, panel.Center.Y + world.Z * scale);

        void Territory(Vector3 center, float halfX, float halfZ, Color color)
        {
            var c = ToMap(center);
            var area = new Rectangle((int)(c.X - halfX * scale), (int)(c.Y - halfZ * scale), (int)(halfX * 2 * scale), (int)(halfZ * 2 * scale));
            DrawNineSlice(_roundedTex, area, WithAlpha(color, 52), 16);
            DrawNineSlice(_roundedBorderTex, area, WithAlpha(color, 130), 16);
        }

        Territory(GameConfig.FrostfellCenter, 52f, 50f, new Color(120, 200, 255));
        Territory(GameConfig.CinderWastesCenter, 52f, 50f, new Color(255, 120, 50));
        Territory(GameConfig.DrownedFenCenter, 74f, 50f, new Color(120, 210, 90));
        Territory(GameConfig.ThroneCenter, 24f, 24f, new Color(230, 70, 90));
        Territory(Vector3.Zero, 52f, 52f, new Color(190, 170, 140));

        void Node(WorldRegion region, Vector3 position)
        {
            var at = ToMap(position);
            bool known = combat.Waypoints.Contains(region);
            var hit = new Rectangle((int)at.X - 60, (int)at.Y - 22, 120, 46);
            bool hovered = known && hit.Contains(mousePoint);
            if (hovered) _spriteBatch.Draw(_glowTex, new Rectangle((int)at.X - 30, (int)at.Y - 42, 60, 60), new Color(120, 225, 255, 180));
            DrawDot(at - new Vector2(0, 8), hovered ? 18 : 13, known ? new Color(120, 225, 255) : new Color(70, 78, 96));
            _font.DrawCentered(_spriteBatch, ArenaMap.GetRegionDisplayName(region), at + new Vector2(0, region == WorldRegion.Ashehaven ? 26 : 10), known ? TextPrimary : TextMuted, 1.4f);
            if (known) _mapNodes.Add((hit, region));
        }

        foreach (WorldRegion region in Enum.GetValues<WorldRegion>())
        {
            if (map.GetWaypoint(region) is Vector3 position) Node(region, position);
        }

        var throne = ToMap(GameConfig.ThroneCenter);
        _font.DrawCentered(_spriteBatch, combat.ThroneOpen ? "CINDER THRONE" : "THRONE  (SEALED)", throne, combat.ThroneOpen ? new Color(255, 120, 100) : TextMuted, 1.4f);

        float pulse = 1f + MathF.Sin(totalTime * 5f) * 0.25f;
        var you = ToMap(combat.Player.Position);
        DrawDot(you, (int)(14 * pulse), GoldAccent);
        DrawDot(you, 6, Color.White);

        _font.DrawCentered(_spriteBatch, "CLICK AN ATTUNED WAYSTONE TO TRAVEL  •  M OR ESC TO CLOSE", new Vector2(vp.Width * 0.5f, panel.Bottom + 20), TextMuted, 1.5f);
    }
}
