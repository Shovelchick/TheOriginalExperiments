using GloomAndGlitter.Audio;
using GloomAndGlitter.Dialog;
using GloomAndGlitter.Entities;
using GloomAndGlitter.Items;
using GloomAndGlitter.Save;
using GloomAndGlitter.World;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Tests;

public class SystemsTests
{
    [Fact]
    public void NewGameStartsDressedForSuccess()
    {
        var s = GameState.NewGame();
        Assert.Equal("crop", s.Inventory.Equipped[EquipSlot.Weapon]);
        Assert.Equal("jacket", s.Inventory.Equipped[EquipSlot.Body]);
        Assert.Equal(2, s.Inventory.Count("rose"));
    }

    [Fact]
    public void LuxHasOneAirJumpAndRecoversItWhenLanding()
    {
        const float dt = 1f / 60f;
        var player = new Player();
        var motor = player.Motor;
        var map = new PracticeFloor();
        player.Spawn(new Vector2(64, Level.Tile * 10));
        motor.Step(default, dt, map);
        var press = new MotorInput { JumpPressed = true, JumpHeld = true };
        motor.Step(press, dt, map);
        Assert.True(motor.Jumped);
        motor.Step(new MotorInput { JumpHeld = true }, dt, map);
        Assert.False(motor.DoubleJumped);
        motor.Step(default, dt, map);
        motor.Step(press, dt, map);
        Assert.True(motor.DoubleJumped);
        motor.Step(default, dt, map);
        motor.Step(press, dt, map);
        Assert.False(motor.DoubleJumped);

        for (int step = 0; step < 150 && !motor.OnGround; step++)
            motor.Step(default, dt, map);
        Assert.True(motor.OnGround);
        motor.Step(press, dt, map);
        motor.Step(default, dt, map);
        motor.Step(press, dt, map);
        Assert.True(motor.DoubleJumped);
    }

    private sealed class PracticeFloor : ICollisionMap
    {
        public int Width => 20;
        public int Height => 12;
        public TileType GetTile(int tx, int ty) => ty >= 10 ? TileType.Solid : TileType.Empty;
    }

    [Fact]
    public void EquippingAccessoriesFillsBothSlots()
    {
        var inv = new Inventory();
        inv.Add("boa");
        inv.Add("scarf");
        inv.Add("fan");
        Assert.True(inv.Equip("boa"));
        Assert.True(inv.Equip("scarf"));
        Assert.Equal("boa", inv.Equipped[EquipSlot.Accessory1]);
        Assert.Equal("scarf", inv.Equipped[EquipSlot.Accessory2]);
        Assert.False(inv.Equip("boa")); // only one boa owned
        Assert.True(inv.Equip("fan"));  // replaces slot 1
        Assert.Equal("fan", inv.Equipped[EquipSlot.Accessory1]);
        Assert.Equal(new Stats(MaxHp: 3, Defense: 3), inv.EquipmentStats());
    }

    [Fact]
    public void PreviewShowsTheSwap()
    {
        var inv = new Inventory();
        inv.Add("jacket"); inv.Equip("jacket");
        inv.Add("corset");
        var preview = inv.PreviewStats("corset");
        Assert.Equal(2, preview.Defense);
        Assert.Equal(2, preview.MaxHp);
    }

    [Fact]
    public void RemovingLastCopyUnequips()
    {
        var inv = new Inventory();
        inv.Add("tiara"); inv.Equip("tiara");
        inv.Remove("tiara");
        Assert.Null(inv.Equipped[EquipSlot.Head]);
    }

    [Fact]
    public void SaveRoundTrips()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gg-save-" + Guid.NewGuid());
        Environment.SetEnvironmentVariable("GG_SAVE_DIR", dir);
        try
        {
            var s = GameState.NewGame();
            s.Glitter = 123;
            s.Inventory.Add("heart", 2);
            s.Inventory.Add("tiara"); s.Inventory.Equip("tiara");
            s.Flags.Add("boss:vesper");
            s.SaveLevel = "cath2";
            SaveSystem.Save(s);
            var l = SaveSystem.Load()!;
            Assert.Equal(123, l.Glitter);
            Assert.Equal(6, l.HeartBonus);
            Assert.Equal("tiara", l.Inventory.Equipped[EquipSlot.Head]);
            Assert.True(l.Flag("boss:vesper"));
            Assert.Equal("cath2", l.SaveLevel);
        }
        finally
        {
            Environment.SetEnvironmentVariable("GG_SAVE_DIR", null);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void EveryBossHasDialogRewardsAndALevel()
    {
        foreach (var (id, def) in BossDefs.All)
        {
            Assert.True(DialogScripts.Bosses.ContainsKey(id), id);
            Assert.NotEmpty(DialogScripts.Bosses[id].Intro);
            Assert.NotEmpty(DialogScripts.Bosses[id].Defeat);
            Assert.All(def.Rewards, r => Assert.True(ItemDatabase.TryGet(r, out _), r));
            Assert.Single(WorldData.Levels, l => l.Boss == id);
        }
        Assert.Equal(4, BossDefs.All.Values.Count(b => b.IsMiniBoss));
        Assert.Equal(4, BossDefs.All.Values.Count(b => !b.IsMiniBoss));
    }

    [Fact]
    public void EachSettingHasSeveralLevelsAndABossAndMiniBoss()
    {
        foreach (var area in WorldData.Areas)
        {
            var levels = WorldData.Levels.Where(l => l.Area == area.Id).ToList();
            Assert.True(levels.Count >= 3, area.Id);
            var bosses = levels.Where(l => l.Boss != null).Select(l => BossDefs.All[l.Boss!]).ToList();
            Assert.Contains(bosses, b => b.IsMiniBoss);
            Assert.Contains(bosses, b => !b.IsMiniBoss);
        }
    }

    [Fact]
    public void BossRewardsKeepTheirProgressionOrder()
    {
        string Giver(string item) => BossDefs.All.Values.Single(b => b.Rewards.Contains(item)).Id;
        Assert.Equal("morrowgrave", Giver("sashay"));
        Assert.Equal("marrow", Giver("strut"));
        Assert.Equal("selenne", Giver("bomb"));
    }

    [Fact]
    public void ShopsSellRealItems()
    {
        foreach (var stock in WorldData.Shops.Values)
            Assert.All(stock, id => Assert.True(ItemDatabase.Get(id).Price > 0, id));
    }

    [Fact]
    public void ThereAreManyWeaponsAndArmour()
    {
        Assert.True(ItemDatabase.All.Count(i => i.Category == ItemCategory.Weapon) >= 10);
        Assert.True(ItemDatabase.All.Count(i => i.Category is ItemCategory.Head or ItemCategory.Body or ItemCategory.Feet or ItemCategory.Accessory) >= 20);
        Assert.Equal(ItemDatabase.All.Count, ItemDatabase.All.Select(i => i.Id).Distinct().Count());
    }

    [Fact]
    public void SoundEffectsAreAudible()
    {
        foreach (var s in Enum.GetValues<Sfx>())
        {
            var buf = SfxBank.Render(s);
            Assert.True(buf.Length > 100, s.ToString());
            Assert.True(buf.Max(MathF.Abs) > 0.01f, s.ToString());
            Assert.DoesNotContain(buf, float.IsNaN);
        }
    }

    [Theory]
    [InlineData("cathedral")]
    [InlineData("boss")]
    public void MusicLoopsAreAudibleAndFinite(string track)
    {
        var buf = MusicComposer.Compose(track);
        Assert.True(buf.Length > Synth.Rate * 10);
        double rms = Math.Sqrt(buf.Average(v => (double)v * v));
        Assert.True(rms > 0.01, $"rms {rms}");
        Assert.DoesNotContain(buf, v => float.IsNaN(v) || float.IsInfinity(v));
    }
}
