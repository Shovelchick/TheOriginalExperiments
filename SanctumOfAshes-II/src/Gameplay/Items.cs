using Microsoft.Xna.Framework;

namespace SanctumOfAshesII.Gameplay;

public enum ItemRarity
{
    Common,
    Magic,
    Rare,
    Legendary
}

public enum EquipSlot
{
    Weapon,
    Armor,
    Amulet
}

public sealed record LootItem(
    string Name,
    EquipSlot Slot,
    ItemRarity Rarity,
    int BonusDamage,
    int BonusArmor,
    int BonusMaxHealth,
    float BonusCritChance,
    float BonusMoveSpeed,
    int ItemPower)
{
    public Color RarityColor => Rarity switch
    {
        ItemRarity.Common => new Color(220, 224, 232),
        ItemRarity.Magic => new Color(96, 168, 255),
        ItemRarity.Rare => new Color(255, 214, 72),
        ItemRarity.Legendary => new Color(255, 134, 38),
        _ => Color.White
    };

    public string ShortSummary()
    {
        var parts = new List<string>(4);
        if (BonusDamage > 0) parts.Add($"+{BonusDamage} DMG");
        if (BonusArmor > 0) parts.Add($"+{BonusArmor} ARM");
        if (BonusMaxHealth > 0) parts.Add($"+{BonusMaxHealth} HP");
        if (BonusCritChance > 0f) parts.Add($"+{(int)(BonusCritChance * 100f)}% CRIT");
        if (BonusMoveSpeed > 0f) parts.Add($"+{BonusMoveSpeed:0.0} SPD");
        return string.Join("  ", parts);
    }
}

public static class LootGenerator
{
    private static readonly string[] WeaponPrefixes = ["IRON", "ASHEN", "BLOODFORGED", "RUNIC", "DOOM", "OBSIDIAN", "SOULREND", "CATACLYSM"];
    private static readonly string[] WeaponNouns = ["GREATSWORD", "CLAYMORE", "CLEAVER", "EXECUTIONER", "BASTARD BLADE", "WARBLADE"];
    private static readonly string[] ArmorPrefixes = ["WARDEN", "GOTHIC", "CRYPT", "IRONCLAD", "ABYSSAL", "SOVEREIGN", "HELLFORGED"];
    private static readonly string[] ArmorNouns = ["CUIRASS", "PLATE", "AEGIS", "WARPLATE", "BULWARK"];
    private static readonly string[] AmuletPrefixes = ["CRIMSON", "ASTRAL", "CURSED", "ETERNAL", "ANCIENT", "SUNFIRE"];
    private static readonly string[] AmuletNouns = ["TALISMAN", "MEDALLION", "RELIC", "PENDANT", "SIGNET"];
    private static readonly string[] Suffixes = ["OF ASHES", "OF THE ABYSS", "OF FURY", "OF THE WARDEN", "OF RUIN", "OF ECLIPSE", "OF VALOR"];

    public static LootItem Generate(Random rng, int waveLevel, ItemRarity? forcedRarity = null)
    {
        ItemRarity rarity = forcedRarity ?? RollRarity(rng, waveLevel);
        EquipSlot slot = (EquipSlot)rng.Next(3);

        float rarityMult = rarity switch
        {
            ItemRarity.Common => 1.0f,
            ItemRarity.Magic => 1.45f,
            ItemRarity.Rare => 2.05f,
            ItemRarity.Legendary => 3.0f,
            _ => 1f
        };

        float levelScale = 1f + (waveLevel - 1) * 0.28f;
        int dmg = 0;
        int armor = 0;
        int hp = 0;
        float crit = 0f;
        float spd = 0f;

        switch (slot)
        {
            case EquipSlot.Weapon:
                dmg = (int)MathF.Round((8 + rng.Next(4, 9)) * rarityMult * levelScale);
                if (rarity >= ItemRarity.Magic) crit = (0.03f + (float)rng.NextDouble() * 0.04f) * (rarity == ItemRarity.Legendary ? 1.8f : 1f);
                if (rarity >= ItemRarity.Rare) hp = (int)(18 * rarityMult * levelScale);
                break;

            case EquipSlot.Armor:
                armor = (int)MathF.Round((6 + rng.Next(3, 8)) * rarityMult * levelScale);
                hp = (int)MathF.Round((28 + rng.Next(10, 22)) * rarityMult * levelScale);
                if (rarity >= ItemRarity.Rare) dmg = (int)(4 * rarityMult * levelScale);
                break;

            case EquipSlot.Amulet:
                crit = (0.04f + (float)rng.NextDouble() * 0.05f) * (rarityMult * 0.7f);
                spd = 0.35f + (float)rng.NextDouble() * 0.45f * rarityMult;
                dmg = (int)MathF.Round((4 + rng.Next(2, 6)) * rarityMult * levelScale);
                hp = (int)MathF.Round((14 + rng.Next(8, 16)) * rarityMult * levelScale);
                break;
        }

        string name = BuildName(rng, slot, rarity);
        int power = dmg * 4 + armor * 3 + hp / 2 + (int)(crit * 350f) + (int)(spd * 25f);
        return new LootItem(name, slot, rarity, dmg, armor, hp, crit, spd, power);
    }

    private static ItemRarity RollRarity(Random rng, int waveLevel)
    {
        double roll = rng.NextDouble();
        double legChance = Math.Min(0.18, 0.04 + waveLevel * 0.015);
        double rareChance = Math.Min(0.45, 0.18 + waveLevel * 0.03);
        double magicChance = 0.68;

        if (roll < legChance) return ItemRarity.Legendary;
        if (roll < legChance + rareChance) return ItemRarity.Rare;
        if (roll < legChance + rareChance + magicChance) return ItemRarity.Magic;
        return ItemRarity.Common;
    }

    private static string BuildName(Random rng, EquipSlot slot, ItemRarity rarity)
    {
        string prefix = slot switch
        {
            EquipSlot.Weapon => WeaponPrefixes[rng.Next(WeaponPrefixes.Length)],
            EquipSlot.Armor => ArmorPrefixes[rng.Next(ArmorPrefixes.Length)],
            _ => AmuletPrefixes[rng.Next(AmuletPrefixes.Length)]
        };

        string noun = slot switch
        {
            EquipSlot.Weapon => WeaponNouns[rng.Next(WeaponNouns.Length)],
            EquipSlot.Armor => ArmorNouns[rng.Next(ArmorNouns.Length)],
            _ => AmuletNouns[rng.Next(AmuletNouns.Length)]
        };

        if (rarity >= ItemRarity.Rare)
        {
            string suffix = Suffixes[rng.Next(Suffixes.Length)];
            return $"{prefix} {noun} {suffix}";
        }

        return $"{prefix} {noun}";
    }
}
