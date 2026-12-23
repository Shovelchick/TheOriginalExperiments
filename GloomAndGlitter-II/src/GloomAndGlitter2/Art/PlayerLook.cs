using GloomAndGlitter2.Core;
using GloomAndGlitter2.Items;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Art;

public enum PlayerAnim { Idle, Run, Jump, Fall, Twirl, Dash, Attack, Hurt, Pose }

/// <summary>Colours and accessories derived from Lux's current equipment.</summary>
public sealed record PlayerLook(
    Color Jacket, Color JacketAccent, string Body,
    Color Boots, Color BootsAccent, string Feet,
    string Hat, Color HatColor, Color HatAccent,
    string Neck, Color NeckColor, Color NeckAccent)
{
    public static PlayerLook From(Inventory inv)
    {
        var body = inv.GetEquipped(EquipSlot.Body);
        var feet = inv.GetEquipped(EquipSlot.Feet);
        var head = inv.GetEquipped(EquipSlot.Head);
        // Show the first accessory that has a visible form.
        var neck = new[] { inv.GetEquipped(EquipSlot.Accessory1), inv.GetEquipped(EquipSlot.Accessory2) }
            .FirstOrDefault(a => a != null && a.Visual != "");
        return new PlayerLook(
            body?.Color ?? ColorUtil.Hex(0xFF2E9A), body?.Accent ?? ColorUtil.Hex(0xFFE14D), body?.Visual ?? "jacket",
            feet?.Color ?? ColorUtil.Hex(0xFFFFFF), feet?.Accent ?? ColorUtil.Hex(0xFF2E9A), feet?.Visual ?? "boots",
            head?.Visual ?? "", head?.Color ?? Color.White, head?.Accent ?? Color.White,
            neck?.Visual ?? "", neck?.Color ?? Color.White, neck?.Accent ?? Color.White);
    }

    public static PlayerLook Default => new(
        ColorUtil.Hex(0xFF2E9A), ColorUtil.Hex(0xFFE14D), "jacket",
        Color.White, ColorUtil.Hex(0xFF2E9A), "boots", "", Color.White, Color.White, "", Color.White, Color.White);
}

