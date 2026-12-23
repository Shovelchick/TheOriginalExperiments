using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Items;

public enum ItemCategory { Weapon, Head, Body, Feet, Accessory, Consumable, Key }

public enum EquipSlot { Weapon, Head, Body, Feet, Accessory1, Accessory2 }

/// <summary>How a weapon attacks.</summary>
public enum WeaponStyle
{
    /// <summary>Wide arc in front.</summary>
    Slash,
    /// <summary>Long, narrow stab.</summary>
    Thrust,
    /// <summary>Very long, thin lash.</summary>
    Whip,
    /// <summary>Hits all around the player.</summary>
    Spin,
    /// <summary>Fires projectiles.</summary>
    Shot,
}

/// <summary>Additive character statistics.</summary>
public readonly record struct Stats(int Attack = 0, int Defense = 0, int MaxHp = 0, int MaxMana = 0, int Speed = 0, int Crit = 0)
{
    public static Stats operator +(Stats a, Stats b) =>
        new(a.Attack + b.Attack, a.Defense + b.Defense, a.MaxHp + b.MaxHp, a.MaxMana + b.MaxMana, a.Speed + b.Speed, a.Crit + b.Crit);

    public static Stats operator -(Stats a, Stats b) =>
        new(a.Attack - b.Attack, a.Defense - b.Defense, a.MaxHp - b.MaxHp, a.MaxMana - b.MaxMana, a.Speed - b.Speed, a.Crit - b.Crit);
}

public sealed record WeaponDef(
    int Damage,
    float Cooldown,
    int Reach,
    int Height,
    WeaponStyle Style,
    float ProjectileSpeed = 0,
    bool Pierce = false,
    int Shots = 1,
    float Spread = 0);

/// <summary>Static definition of an item. Instances in the inventory are just ids and counts.</summary>
public sealed record ItemDef(
    string Id,
    string Name,
    ItemCategory Category,
    string Description,
    string Quip,
    Stats Stats,
    Color Color,
    Color Accent,
    int Price,
    WeaponDef? Weapon = null,
    string Visual = "",
    int HealHp = 0,
    int HealMana = 0,
    float BuffSeconds = 0)
{
    public bool IsEquipment => Category is ItemCategory.Weapon or ItemCategory.Head or ItemCategory.Body
        or ItemCategory.Feet or ItemCategory.Accessory;
}
