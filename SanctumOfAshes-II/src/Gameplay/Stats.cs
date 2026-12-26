using SanctumOfAshesII.Core;

namespace SanctumOfAshesII.Gameplay;

public sealed class HeroStats
{
    public int Level { get; set; } = 1;
    public int Experience { get; set; }
    public int ExperienceToNext => 100 + (Level - 1) * 75;
    public int Gold { get; set; }
    public int Kills { get; set; }

    // Boons chosen at level-up
    public float DamageMultiplier { get; set; } = 1f;
    public float HealthMultiplier { get; set; } = 1f;
    public float CooldownMultiplier { get; set; } = 1f;
    public float LifeOnKill { get; set; }
    public float BonusMana { get; set; }
    public float BonusManaRegen { get; set; }
    public float BonusCrit { get; set; }
    public float BonusSpeed { get; set; }
    public float BonusArmor { get; set; }
    public int BonusChains { get; set; }
    public float FuryMultiplier { get; set; } = 1f;
    public float GoldMultiplier { get; set; } = 1f;

    public void ResetBoons()
    {
        DamageMultiplier = HealthMultiplier = CooldownMultiplier = FuryMultiplier = GoldMultiplier = 1f;
        LifeOnKill = BonusMana = BonusManaRegen = BonusCrit = BonusSpeed = BonusArmor = 0f;
        BonusChains = 0;
    }

    public LootItem? Weapon { get; set; }
    public LootItem? Armor { get; set; }
    public LootItem? Amulet { get; set; }

    public float MaxHealth => HealthMultiplier * (190f + (Level - 1) * 28f
        + (Weapon?.BonusMaxHealth ?? 0)
        + (Armor?.BonusMaxHealth ?? 0)
        + (Amulet?.BonusMaxHealth ?? 0));

    public float MaxMana => 100f + (Level - 1) * 10f + BonusMana;
    public float ManaRegenPerSecond => 15f + (Level - 1) * 1.2f + BonusManaRegen;

    public float BaseDamage => DamageMultiplier * (24f + (Level - 1) * 5.5f
        + (Weapon?.BonusDamage ?? 0)
        + (Armor?.BonusDamage ?? 0)
        + (Amulet?.BonusDamage ?? 0));

    public float ArmorRating => BonusArmor + 8f + (Level - 1) * 2.5f
        + (Weapon?.BonusArmor ?? 0)
        + (Armor?.BonusArmor ?? 0)
        + (Amulet?.BonusArmor ?? 0);

    public float CritChance => Math.Clamp(0.14f + BonusCrit + (Level - 1) * 0.01f
        + (Weapon?.BonusCritChance ?? 0f)
        + (Armor?.BonusCritChance ?? 0f)
        + (Amulet?.BonusCritChance ?? 0f), 0.05f, 0.75f);

    public float CritMultiplier => 1.85f;

    public float MoveSpeed => Math.Clamp(GameConfig.BaseMoveSpeed + BonusSpeed
        + (Weapon?.BonusMoveSpeed ?? 0f)
        + (Armor?.BonusMoveSpeed ?? 0f)
        + (Amulet?.BonusMoveSpeed ?? 0f), GameConfig.BaseMoveSpeed, 13.5f);

    public float DamageReduction => ArmorRating / (ArmorRating + 65f);

    public LootItem? GetEquipped(EquipSlot slot) => slot switch
    {
        EquipSlot.Weapon => Weapon,
        EquipSlot.Armor => Armor,
        EquipSlot.Amulet => Amulet,
        _ => null
    };

    public LootItem? Equip(LootItem item)
    {
        LootItem? previous = GetEquipped(item.Slot);
        switch (item.Slot)
        {
            case EquipSlot.Weapon: Weapon = item; break;
            case EquipSlot.Armor: Armor = item; break;
            case EquipSlot.Amulet: Amulet = item; break;
        }
        return previous;
    }
}
