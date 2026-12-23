using GloomAndGlitter.Art;
using GloomAndGlitter.Core;
using GloomAndGlitter.Items;
using GloomAndGlitter.World;

namespace GloomAndGlitter.Tests;

public class ArtTests
{
    [Fact]
    public void EverySpriteHasPixels()
    {
        foreach (var kind in Enum.GetValues<EnemyKind>())
            Assert.All(EnemyArt.Build(kind), f => Assert.True(f.OpaqueCount() > 30, kind.ToString()));
        foreach (var boss in new[] { "vesper", "morrowgrave", "warden", "marrow", "blackfang", "selenne", "hollowmere", "vauclair" })
            Assert.All(BossArt.Build(boss), f => Assert.True(f.OpaqueCount() > 200, boss));
        foreach (var item in ItemDatabase.All)
            Assert.True(ItemIcons.Build(item).OpaqueCount() > 10, item.Id);
        foreach (var anim in PlayerArt.Build(PlayerLook.Default))
            Assert.All(anim.Value, f => Assert.True(f.OpaqueCount() > 80, anim.Key.ToString()));
    }

    [Fact]
    public void FontGlyphsAreWellFormed()
    {
        var font = PixelFont.MetricsOnly();
        Assert.True(font.Measure("Slay, queen!").X > 30);
        Assert.True(font.Wrap("one two three four five six seven", 80).Count > 1);
    }

    /// <summary>Writes contact sheets to $GG_ART_OUT for eyeballing. Skipped when unset.</summary>
    [Fact]
    public void ExportContactSheets()
    {
        var dir = Environment.GetEnvironmentVariable("GG_ART_OUT");
        if (string.IsNullOrEmpty(dir)) return;
        Directory.CreateDirectory(dir);
        var looks = new[]
        {
            PlayerLook.Default,
            new PlayerLook(ColorUtil.Hex(0x1A0A2E), ColorUtil.Hex(0xFF2E9A), "gown", ColorUtil.Hex(0xD0021B), Microsoft.Xna.Framework.Color.White, "heels", "crown", ColorUtil.Hex(0xFFD700), ColorUtil.Hex(0xFF1F6B), "cape", ColorUtil.Hex(0xE40303), ColorUtil.Hex(0x732982)),
            new PlayerLook(ColorUtil.Hex(0x7DF9FF), ColorUtil.Hex(0xFF71CE), "bodysuit", ColorUtil.Hex(0x7DF9FF), ColorUtil.Hex(0xFF77E1), "skates", "wig", ColorUtil.Hex(0xFF3B3B), ColorUtil.Hex(0x3BFF8A), "boa", ColorUtil.Hex(0xFF77E1), ColorUtil.Hex(0xFFD1F7)),
        };
        var sheet = new Canvas(32 * 12, 32 * looks.Length * 2);
        sheet.Clear(new Microsoft.Xna.Framework.Color(30, 24, 36));
        for (int l = 0; l < looks.Length; l++)
        {
            int i = 0;
            foreach (var anim in PlayerArt.Build(looks[l]))
                foreach (var f in anim.Value) { sheet.Stamp(f, (i % 12) * 32, (l * 2 + i / 12) * 32); i++; }
        }
        PngWriter.Save(sheet, Path.Combine(dir, "player.png"), 3);

        var en = new Canvas(32 * 4, 32 * 10);
        en.Clear(new Microsoft.Xna.Framework.Color(30, 24, 36));
        foreach (var kind in Enum.GetValues<EnemyKind>())
        {
            var frames = EnemyArt.Build(kind);
            for (int f = 0; f < 4; f++) en.Stamp(frames[f], f * 32, (int)kind * 32);
        }
        PngWriter.Save(en, Path.Combine(dir, "enemies.png"), 3);

        var ids = new[] { "vesper", "morrowgrave", "warden", "marrow", "blackfang", "selenne", "hollowmere", "vauclair" };
        var bs = new Canvas(64 * 4, 64 * 3);
        bs.Clear(new Microsoft.Xna.Framework.Color(30, 24, 36));
        for (int i = 0; i < ids.Length; i++) bs.Stamp(BossArt.Build(ids[i])[0], (i % 4) * 64, (i / 4) * 64);
        for (int i = 0; i < 4; i++) bs.Stamp(i < 3 ? PortraitArt.Lux((PortraitArt.LuxFace)i, ColorUtil.Hex(0xFF2E9A)) : PortraitArt.Villain("vauclair"), i * 64, 128);
        PngWriter.Save(bs, Path.Combine(dir, "bosses.png"), 2);

        var icons = new Canvas(16 * 10, 16 * 5);
        icons.Clear(new Microsoft.Xna.Framework.Color(30, 24, 36));
        int n = 0;
        foreach (var item in ItemDatabase.All) { icons.Stamp(ItemIcons.Build(item), (n % 10) * 16, (n / 10) * 16); n++; }
        PngWriter.Save(icons, Path.Combine(dir, "icons.png"), 4);

        foreach (var area in WorldData.Areas)
        {
            var bg = BackgroundArt.Far(area);
            bg.Stamp(BackgroundArt.Mid(area), 0, 0);
            var tiles = TileArt.Build(area);
            bg.Stamp(tiles, 0, 0);
            PngWriter.Save(bg, Path.Combine(dir, $"area_{area.Id}.png"), 2);
        }
    }
}
