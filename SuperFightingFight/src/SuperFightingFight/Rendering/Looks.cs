using Microsoft.Xna.Framework;
using SuperFightingFight.Core;

namespace SuperFightingFight.Rendering;

public enum Sleeves
{
    None,
    Short,
    Long,
    Bell,
}

public enum Legwear
{
    Trousers,
    Loose,
    Tights,
    Trunks,
    Robe,
}

public enum Footwear
{
    Bare,
    Boots,
    Slippers,
    Claws,
}

public enum Hairstyle
{
    None,
    Spiky,
    Ponytail,
    Buns,
    Long,
    FlatTop,
    Bald,
}

/// <summary>Build and costume of one fighter.</summary>
public sealed record Look(
    bool Slender,
    Sleeves Sleeves,
    Legwear Legwear,
    Footwear Footwear,
    Hairstyle Hair,
    Surface TopSurface = Surface.Cloth,
    Surface BottomSurface = Surface.Cloth,
    bool Gloves = false,
    bool Wraps = false,
    bool BareChest = false)
{
    public static Look For(Character character)
    {
        ArgumentNullException.ThrowIfNull(character);
        return character.Id switch
        {
            "kaito" => new(false, Sleeves.Short, Legwear.Loose, Footwear.Bare, Hairstyle.Spiky, Wraps: true),
            "marisol" => new(true, Sleeves.None, Legwear.Loose, Footwear.Bare, Hairstyle.Ponytail, Wraps: true),
            "bruno" => new(false, Sleeves.None, Legwear.Tights, Footwear.Boots, Hairstyle.Bald, BareChest: true, Wraps: true),
            "meilin" => new(true, Sleeves.Short, Legwear.Trousers, Footwear.Slippers, Hairstyle.Buns),
            "dmitri" => new(false, Sleeves.None, Legwear.Trousers, Footwear.Boots, Hairstyle.FlatTop, Gloves: true),
            "nyx" => new(true, Sleeves.Long, Legwear.Tights, Footwear.Boots, Hairstyle.Long, BottomSurface: Surface.Leather),
            "fenris" => new(false, Sleeves.None, Legwear.Trousers, Footwear.Claws, Hairstyle.None, BareChest: true),
            "khepri" => new(false, Sleeves.Long, Legwear.Trousers, Footwear.Slippers, Hairstyle.None),
            "volt" => new(false, Sleeves.Long, Legwear.Tights, Footwear.Boots, Hairstyle.None, Surface.Metal, Surface.Metal, Gloves: true),
            _ => new(true, Sleeves.Bell, Legwear.Robe, Footwear.Slippers, Hairstyle.Long),
        };
    }
}
