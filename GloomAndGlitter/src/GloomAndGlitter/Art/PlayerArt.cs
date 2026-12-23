using GloomAndGlitter.Core;
using GloomAndGlitter.Items;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter.Art;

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

/// <summary>
/// Procedurally poses and paints Lux Valentine: platform boots, sequins, a towering
/// magenta pompadour and a lot of attitude. All frames face right; the game mirrors them.
/// </summary>
public static class PlayerArt
{
    public const int Size = 32;

    private static readonly Color Skin = ColorUtil.Hex(0xC68642);
    private static readonly Color SkinShade = ColorUtil.Hex(0x9A6232);
    private static readonly Color Legs = ColorUtil.Hex(0x7A2BD9);
    private static readonly Color HairA = ColorUtil.Hex(0xFF3FD0);
    private static readonly Color HairB = ColorUtil.Hex(0x9B30FF);
    private static readonly Color HairTip = ColorUtil.Hex(0x6FFFE9);
    private static readonly Color Ink = ColorUtil.Hex(0x1A0A1E);

    private struct Pose
    {
        public float Bob, Lean, LegF, LegB, LiftF, LiftB, ArmF, ArmB, Hair, Cape;
        public bool EyesClosed, MouthOpen, Wink;
    }

    public static Dictionary<PlayerAnim, Canvas[]> Build(PlayerLook look)
    {
        var d = new Dictionary<PlayerAnim, Canvas[]>();
        d[PlayerAnim.Idle] = Enumerable.Range(0, 8).Select(i =>
        {
            float t = i / 8f * MathHelper.TwoPi;
            return Draw(look, new Pose
            {
                Bob = MathF.Round(MathF.Sin(t * 2) * 0.5f),
                Lean = MathF.Sin(t) * 1.2f,
                LegF = 2, LegB = -2,
                ArmF = 0.25f + MathF.Sin(t) * 0.12f,
                ArmB = -0.9f, // hand on hip
                Hair = MathF.Sin(t) * 1.2f,
                Cape = 1 + MathF.Sin(t),
            });
        }).ToArray();
        d[PlayerAnim.Run] = Enumerable.Range(0, 6).Select(i =>
        {
            float t = i / 6f * MathHelper.TwoPi;
            float s = MathF.Sin(t);
            return Draw(look, new Pose
            {
                Bob = -MathF.Round(MathF.Abs(MathF.Cos(t))),
                Lean = 1.5f,
                LegF = s * 5, LegB = -s * 5,
                LiftF = MathF.Max(0, MathF.Cos(t)) * 3, LiftB = MathF.Max(0, -MathF.Cos(t)) * 3,
                ArmF = -s * 1.0f, ArmB = s * 1.0f,
                Hair = 2.5f, Cape = 4,
            });
        }).ToArray();
        var jump = new Pose { Bob = -1, LegF = 3, LiftF = 4, LegB = -2, LiftB = 1, ArmF = 2.6f, ArmB = -1.2f, Hair = -1, Cape = 2 };
        d[PlayerAnim.Jump] = [Draw(look, jump)];
        d[PlayerAnim.Fall] = [Draw(look, new Pose { LegF = 3, LegB = -3, LiftF = 2, ArmF = 1.9f, ArmB = -1.9f, Hair = -3, Cape = -2 })];
        var twirlBase = Draw(look, new Pose { Bob = -1, LegF = 1, LegB = -1, LiftF = 2, ArmF = 2.9f, ArmB = 2.9f, Hair = 1, Cape = 3 });
        d[PlayerAnim.Twirl] = [twirlBase, twirlBase.ScaleX(0.55f), twirlBase.ScaleX(-1f), twirlBase.ScaleX(-0.55f)];
        d[PlayerAnim.Dash] =
        [
            Draw(look, new Pose { Lean = 4, LegF = 5, LegB = -7, LiftB = 2, ArmF = 1.3f, ArmB = -2.0f, Hair = 6, Cape = 8 }),
            Draw(look, new Pose { Lean = 4, LegF = 6, LegB = -6, LiftB = 3, ArmF = 1.5f, ArmB = -2.2f, Hair = 7, Cape = 9 }),
        ];
        d[PlayerAnim.Attack] =
        [
            Draw(look, new Pose { Lean = -1, LegF = 3, LegB = -3, ArmF = 2.7f, ArmB = -0.9f, Hair = 1, Cape = 1 }),
            Draw(look, new Pose { Lean = 2, LegF = 5, LegB = -4, ArmF = 1.65f, ArmB = -1.2f, Hair = 2, Cape = 3 }),
            Draw(look, new Pose { Lean = 2, LegF = 5, LegB = -4, ArmF = 1.15f, ArmB = -1.2f, Hair = 3, Cape = 3 }),
        ];
        d[PlayerAnim.Hurt] = [Draw(look, new Pose { Lean = -3, LegF = 2, LegB = -3, ArmF = 2.4f, ArmB = 2.6f, Hair = -3, EyesClosed = true, MouthOpen = true, Cape = -1 })];
        d[PlayerAnim.Pose] =
        [
            Draw(look, new Pose { Lean = 1, LegF = 3, LegB = -1, ArmF = 2.9f, ArmB = -0.9f, Hair = 2 }),           // hand framing the face
            Draw(look, new Pose { Lean = -1, LegF = 4, LegB = -4, ArmF = 2.6f, ArmB = -2.6f, Hair = -2, MouthOpen = true }), // V for vogue
            Draw(look, new Pose { Lean = 2, LegF = 3, LiftF = 3, LegB = -2, ArmF = 1.6f, ArmB = -0.9f, Hair = 3, Wink = true }), // hip pop + wink
            Draw(look, new Pose { Lean = 0, LegF = 2, LegB = -2, ArmF = 3.0f, ArmB = 3.0f, Hair = 0, EyesClosed = true }), // arms up, eyes closed, serving
        ];
        return d;
    }

    private static Vector2 Limb(Vector2 from, float angle, float len) =>
        from + new Vector2(MathF.Sin(angle) * len, MathF.Cos(angle) * len);

    private static Canvas Draw(PlayerLook L, Pose p)
    {
        var c = new Canvas(Size, Size);
        float hipX = 15 + p.Lean * 0.35f, hipY = 21 + p.Bob;
        var shoulder = new Vector2(hipX + p.Lean * 0.3f, hipY - 8);
        var head = new Vector2(hipX + 1 + p.Lean * 0.55f, hipY - 13);
        bool gown = L.Body == "gown";

        // Cape / scarf tail behind everything.
        if (L.Neck == "cape")
        {
            var tip1 = new Vector2(shoulder.X - 7 - p.Cape, 29);
            var tip2 = new Vector2(shoulder.X - 1 - p.Cape * 0.4f, 30);
            c.FillTriangle(shoulder + new Vector2(-1, 0), tip1, tip2, L.NeckColor);
            // stripes
            for (int i = 0; i < 6; i++)
            {
                float t = (i + 0.5f) / 6f;
                var a = Vector2.Lerp(shoulder, tip1, t);
                var b = Vector2.Lerp(shoulder, tip2, t);
                var col = L.NeckColor == ColorUtil.Hex(0xE40303) ? ColorUtil.Pride[i] : ColorUtil.Lerp(L.NeckColor, L.NeckAccent, t);
                c.Line((int)a.X, (int)a.Y, (int)b.X, (int)b.Y, col, 2);
            }
        }
        else if (L.Neck == "scarf")
        {
            for (int i = 0; i < 6; i++)
                c.FillRect((int)(shoulder.X - 3 - i * 1.4f - p.Cape * 0.5f), (int)shoulder.Y - 1 + i, 3, 2, ColorUtil.Pride[i]);
        }

        // Back limbs (slightly darker).
        DrawLeg(c, L, new Vector2(hipX - 1, hipY), p.LegB, p.LiftB, 0.75f, gown);
        DrawArm(c, L, shoulder + new Vector2(-2, 0), p.ArmB, 0.75f);

        // Torso.
        DrawTorso(c, L, hipX, hipY, gown);

        // Front limbs.
        DrawLeg(c, L, new Vector2(hipX + 1, hipY), p.LegF, p.LiftF, 1f, gown);

        // Neck accessory in front.
        if (L.Neck == "boa")
        {
            for (int i = 0; i < 7; i++)
            {
                var pos = shoulder + new Vector2(-3 + i * 1.2f - (i > 4 ? p.Cape * 0.3f : 0), -1 + MathF.Abs(i - 3) * 0.6f + (i > 4 ? (i - 4) * 2 : 0));
                c.FillCircle(pos.X, pos.Y, 1.6f, i % 2 == 0 ? L.NeckColor : L.NeckAccent);
            }
        }

        DrawHead(c, L, head, p);
        DrawArm(c, L, shoulder + new Vector2(1, 0), p.ArmF, 1f);

        c.Outline(Ink);
        return c;
    }

    private static void DrawLeg(Canvas c, PlayerLook L, Vector2 hip, float footX, float lift, float shade, bool gown)
    {
        var foot = new Vector2(hip.X + footX, 28 - lift);
        var knee = new Vector2((hip.X + foot.X) / 2 + 1, (hip.Y + foot.Y) / 2 - lift * 0.3f);
        var legCol = ColorUtil.Mul(Legs, shade);
        if (!gown)
        {
            c.Line((int)hip.X, (int)hip.Y, (int)knee.X, (int)knee.Y, legCol, 3);
            c.Line((int)knee.X, (int)knee.Y, (int)foot.X, (int)foot.Y, legCol, 3);
            // sequin sparkle on the leggings
            c.Set((int)knee.X, (int)knee.Y - 1, ColorUtil.Mul(L.JacketAccent, shade));
        }
        var boot = ColorUtil.Mul(L.Boots, shade);
        var sole = ColorUtil.Mul(L.BootsAccent, shade);
        int fx = (int)foot.X - 1, fy = (int)foot.Y - 2;
        switch (L.Feet)
        {
            case "heels":
                c.FillRect(fx, fy, 4, 3, boot);
                c.FillRect(fx + 3, fy + 2, 2, 1, sole);
                c.FillRect(fx, fy + 3, 1, 2, sole); // the heel itself
                break;
            case "skates":
                c.FillRect(fx, fy, 5, 3, boot);
                c.FillRect(fx, fy + 3, 5, 1, sole);
                c.Set(fx, fy + 4, Ink); c.Set(fx + 4, fy + 4, Ink);
                break;
            default:
                c.FillRect(fx, fy - 2, 4, 5, boot);
                c.FillRect(fx, fy + 3, 5, 2, sole); // the platform
                break;
        }
    }

    private static void DrawArm(Canvas c, PlayerLook L, Vector2 shoulder, float angle, float shade)
    {
        var elbow = Limb(shoulder, angle * 0.85f, 4);
        var hand = Limb(elbow, angle, 4);
        var sleeve = ColorUtil.Mul(L.Body is "harness" ? Skin : L.Jacket, shade);
        c.Line((int)shoulder.X, (int)shoulder.Y, (int)elbow.X, (int)elbow.Y, sleeve, 2);
        c.Line((int)elbow.X, (int)elbow.Y, (int)hand.X, (int)hand.Y, ColorUtil.Mul(Skin, shade), 2);
        c.Set((int)hand.X, (int)hand.Y, ColorUtil.Mul(ColorUtil.Hex(0xFF2E88), shade)); // painted nails, obviously
    }

    private static void DrawTorso(Canvas c, PlayerLook L, float hipX, float hipY, bool gown)
    {
        int x = (int)hipX - 4, y = (int)hipY - 9;
        switch (L.Body)
        {
            case "harness":
                c.FillRect(x, y, 8, 10, Skin);
                c.Line(x, y, x + 7, y + 9, L.Jacket, 2);
                c.Line(x + 7, y, x, y + 9, L.JacketAccent, 2);
                c.FillCircle(x + 3.5f, y + 4.5f, 1.5f, ColorUtil.Hex(0xD4AF37));
                break;
            case "corset":
                c.FillRect(x, y, 8, 10, L.Jacket);
                for (int i = 1; i < 9; i += 2) { c.Set(x + 3, y + i, L.JacketAccent); c.Set(x + 4, y + i + 1, L.JacketAccent); }
                c.FillRect(x, y, 8, 2, ColorUtil.Mul(L.Jacket, 1.3f));
                break;
            case "bodysuit":
                for (int j = 0; j < 10; j++)
                    for (int i = 0; i < 8; i++)
                        c.Set(x + i, y + j, ColorUtil.Hsv(0.5f + (i + j) * 0.05f, 0.5f, 1f));
                break;
            case "catsuit":
                c.FillRect(x, y, 8, 10, L.Jacket);
                c.FillRect(x - 1, y, 10, 3, L.JacketAccent); // shoulder pads
                c.Line(x + 5, y + 3, x + 3, y + 6, L.JacketAccent);
                c.Line(x + 3, y + 6, x + 5, y + 6, L.JacketAccent);
                c.Line(x + 5, y + 6, x + 3, y + 9, L.JacketAccent);
                break;
            case "gown":
                c.FillRect(x, y, 8, 10, L.Jacket);
                c.FillTriangle(new Vector2(x - 1, y + 8), new Vector2(x + 9, y + 8), new Vector2(x + 13, 29), L.Jacket);
                c.FillTriangle(new Vector2(x - 1, y + 8), new Vector2(x - 5, 29), new Vector2(x + 13, 29), L.Jacket);
                for (int i = 0; i < 6; i++) c.FillRect(x - 5 + i * 3, 28, 3, 2, ColorUtil.Pride[i]); // rainbow hem
                c.Line(x, y, x + 7, y, L.JacketAccent);
                break;
            default: // sequin jacket
                c.FillRect(x, y, 8, 10, L.Jacket);
                c.FillTriangle(new Vector2(x + 2, y), new Vector2(x + 6, y), new Vector2(x + 4, y + 5), ColorUtil.Mul(L.Jacket, 0.55f));
                for (int i = 0; i < 6; i++) c.Set(x + 1 + i, y + 2 + i, ColorUtil.Pride[i]); // rainbow sash
                c.Set(x + 1, y + 7, L.JacketAccent);
                c.Set(x + 6, y + 3, L.JacketAccent);
                c.Set(x + 5, y + 8, Color.White);
                break;
        }
        if (!gown) c.FillRect(x, y + 9, 8, 2, ColorUtil.Hex(0x2A1A3A)); // belt
        c.Set(x + 4, y + 9, ColorUtil.Hex(0xFFD700)); // buckle
    }

    private static void DrawHead(Canvas c, PlayerLook L, Vector2 h, Pose p)
    {
        bool wig = L.Hat == "wig";
        // Hair behind the head.
        var hairBack = h + new Vector2(-3 - p.Hair * 0.4f, 1);
        c.FillEllipse(hairBack.X, hairBack.Y, 3, 4, HairB);
        // Neck and face.
        c.FillRect((int)h.X - 1, (int)h.Y + 3, 3, 3, SkinShade);
        c.FillEllipse(h.X, h.Y, 4.2f, 4.6f, Skin);
        // The pompadour: big, gradient, unapologetic.
        float ph = wig ? 6.5f : 5.2f;
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            var col = wig ? ColorUtil.Pride[i] : ColorUtil.Lerp(HairA, HairB, t);
            c.FillEllipse(h.X + 1.5f - t * 4 - p.Hair * t * 0.5f, h.Y - 4 - ph * 0.35f + t * 2.2f, ph - t * 1.5f, 2.6f, col);
        }
        if (!wig)
        {
            c.Set((int)(h.X + 5), (int)(h.Y - 6), HairTip);
            c.Set((int)(h.X + 4), (int)(h.Y - 7), HairTip);
            c.Line((int)h.X - 1, (int)(h.Y - 7), (int)h.X + 3, (int)(h.Y - 7), ColorUtil.Mul(HairA, 1.3f));
        }
        // Face details (facing right).
        int ex = (int)h.X + 2, ey = (int)h.Y - 1;
        if (p.EyesClosed)
        {
            c.Line(ex - 1, ey, ex + 1, ey, Ink);
        }
        else
        {
            c.Set(ex, ey, Ink);
            c.Set(ex + 1, ey, Ink);
            c.Set(ex - 1, ey - 1, ColorUtil.Hex(0x00E5FF)); // eyeshadow
            c.Set(ex, ey - 1, ColorUtil.Hex(0xFF3FD0));
            c.Set(ex + 2, ey - 1, Ink); // lashes
            if (p.Wink) { c.Set(ex, ey, Skin); c.Line(ex - 1, ey, ex + 1, ey, Ink); }
        }
        c.Set(ex + 1, ey + 2, ColorUtil.Hex(0xFF7AA8)); // blush
        if (p.MouthOpen) c.FillRect(ex + 1, ey + 3, 2, 2, ColorUtil.Hex(0x7A0030));
        else { c.Set(ex + 1, ey + 3, ColorUtil.Hex(0xFF1F6B)); c.Set(ex + 2, ey + 3, ColorUtil.Hex(0xFF1F6B)); }
        c.Set((int)h.X - 1, (int)h.Y + 2, ColorUtil.Hex(0xFFD700)); // hoop earring
        c.Set((int)h.X - 1, (int)h.Y + 3, ColorUtil.Hex(0xFFD700));

        switch (L.Hat)
        {
            case "beret":
                c.FillEllipse(h.X - 1, h.Y - 6, 5, 2, L.HatColor);
                c.Set((int)h.X - 1, (int)h.Y - 9, L.HatAccent);
                break;
            case "tiara":
                for (int i = -2; i <= 2; i++) c.Line((int)h.X + i * 2, (int)h.Y - 7, (int)h.X + i * 2, (int)h.Y - 8 - (2 - Math.Abs(i)), L.HatColor);
                c.Set((int)h.X, (int)h.Y - 8, L.HatAccent);
                break;
            case "fascinator":
                c.FillCircle(h.X + 2, h.Y - 6, 2, L.HatColor);
                c.Line((int)h.X + 2, (int)h.Y - 7, (int)h.X - 4, (int)h.Y - 13, L.HatAccent, 2);
                break;
            case "crown":
                c.FillRect((int)h.X - 3, (int)h.Y - 9, 7, 3, L.HatColor);
                for (int i = 0; i < 4; i++) c.Set((int)h.X - 3 + i * 2, (int)h.Y - 10, L.HatColor);
                c.Set((int)h.X, (int)h.Y - 8, L.HatAccent);
                break;
        }
    }
}
