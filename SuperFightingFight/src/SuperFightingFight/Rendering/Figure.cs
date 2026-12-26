using Microsoft.Xna.Framework;
using SuperFightingFight.Core;

namespace SuperFightingFight.Rendering;

/// <summary>
/// The anatomy and costume of one fighter at one instant. Positions are pose units (facing right, Y up);
/// depth puts the near limbs in front of the body and the far ones behind it.
/// </summary>
internal sealed class Figure
{
    private const float Upper = 34;
    private const float Fore = 33;
    private const float Thigh = 47;
    private const float Shin = 46;

    private readonly Sculptor _s;
    private readonly Character _c;
    private readonly Look _look;
    private readonly Vector2 _origin;
    private readonly float _scale;
    private readonly int _facing;
    private readonly Pose _pose;
    private readonly float _flutter;
    private readonly float _bulk;

    private readonly Color _skin, _top, _bottom, _hair, _accent, _energy;
    private static readonly Color Dark = new(34, 24, 30);

    // Torso frame: up the spine and across it.
    private readonly Vector2 _hip, _up, _across;

    public Figure(Sculptor sculptor, Character character, Vector2 origin, float scale, int facing, Pose pose, int time, bool mirrorColors)
    {
        _s = sculptor;
        _c = character;
        _look = Look.For(character);
        _origin = origin;
        _scale = scale;
        _facing = facing;
        _pose = pose;
        _flutter = MathF.Sin(time * 0.15f) * 5;
        _bulk = character.Bulk;

        var p = character.Palette;

        // Mirror matches recolour the costume but leave skin and hair alone.
        Color Cloth(Rgb rgb) => mirrorColors ? new Color(rgb.B, rgb.R, rgb.G) : rgb.ToColor();
        _skin = p.Skin.ToColor();
        _top = Cloth(p.Top);
        _bottom = Cloth(p.Bottom);
        _accent = Cloth(p.Accent);
        _hair = p.Hair.ToColor();
        _energy = p.Energy.ToColor();

        var (sin, cos) = MathF.SinCos(MathHelper.ToRadians(pose.Lean));
        _up = new Vector2(sin, cos);
        _across = new Vector2(cos, -sin);
        _hip = pose.Hip;
    }

    public static Vector2 HeadCentre(Pose pose)
    {
        var (sin, cos) = MathF.SinCos(MathHelper.ToRadians(pose.Lean));
        return pose.Hip + (new Vector2(sin, cos) * 77);
    }

    // Pose units to sprite pixels, including the whole-body spin and facing.
    private Vector2 At(Vector2 local)
    {
        if (_pose.Spin != 0)
        {
            var (sin, cos) = MathF.SinCos(MathHelper.ToRadians(_pose.Spin));
            var d = local - _pose.Hip;
            local = _pose.Hip + new Vector2((d.X * cos) - (d.Y * sin), (d.X * sin) + (d.Y * cos));
        }

        return new Vector2(_origin.X + (local.X * _facing * _scale), _origin.Y - (local.Y * _scale));
    }

    private Vector2 Torso(float across, float up) => _hip + (_across * across) + (_up * up);

    private void Limb(Vector2 a, Vector2 b, float ra, float middle, float rb, float depth, Color color, Surface surface, Region region, float peak = 0.45f) =>
        _s.Limb(At(a), At(b), ra * _scale, middle * _scale, rb * _scale, depth * _scale, color, surface, region, peak);

    private void Blob(Vector2 centre, float rx, float ry, float depth, Color color, Surface surface, Region region, float tilt = 0)
    {
        // Turn a tilt given in pose space into the sprite's mirrored, spun space.
        var (sin, cos) = MathF.SinCos(tilt);
        var axis = At(centre + new Vector2(cos, sin)) - At(centre);
        _s.Blob(At(centre), rx * _scale, ry * _scale, MathF.Atan2(axis.Y, axis.X), depth * _scale, color, surface, region);
    }

    private Vector2[] Map(ReadOnlySpan<Vector2> points)
    {
        var mapped = new Vector2[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            mapped[i] = At(points[i]);
        }

        return mapped;
    }

    private void Sheet(float depth, Color color, Surface surface, Region region, params ReadOnlySpan<Vector2> points) =>
        _s.Sheet(Map(points), depth * _scale, color, surface, region);

    private void Paint(Color color, Surface surface, Region region, params ReadOnlySpan<Vector2> points) =>
        _s.Paint(Map(points), color, surface, region);

    // Two-bone inverse kinematics; bend chooses the side the middle joint folds to.
    private static (Vector2 Joint, Vector2 End) Solve(Vector2 root, Vector2 target, float upper, float lower, float bend)
    {
        var delta = target - root;
        var distance = MathHelper.Clamp(delta.Length(), MathF.Abs(upper - lower) + 0.1f, upper + lower - 0.1f);
        var angle = MathF.Atan2(delta.Y, delta.X);
        var inner = MathF.Acos(MathHelper.Clamp(((upper * upper) + (distance * distance) - (lower * lower)) / (2 * upper * distance), -1, 1));
        var (sin, cos) = MathF.SinCos(angle + (inner * bend));
        var joint = root + (new Vector2(cos, sin) * upper);
        var (es, ec) = MathF.SinCos(angle);
        return (joint, root + (new Vector2(ec, es) * distance));
    }

    public void Build()
    {
        var shoulderWidth = _look.Slender ? 12f : 15f * MathF.Min(_bulk, 1.3f);
        var shoulderF = Torso(shoulderWidth * 0.75f, 52);
        var shoulderB = Torso(-shoulderWidth, 55);
        var armF = Solve(shoulderF, _pose.HandFront, Upper, Fore, -1);
        var armB = Solve(shoulderB, _pose.HandBack, Upper, Fore, -1);
        var hipF = Torso(7, -2);
        var hipB = Torso(-7, -2);
        var legF = Solve(hipF, _pose.FootFront + new Vector2(0, 7), Thigh, Shin, 1);
        var legB = Solve(hipB, _pose.FootBack + new Vector2(0, 7), Thigh, Shin, 1);

        Behind();
        Leg(hipB, legB, -16, Region.BackLeg);
        Arm(shoulderB, armB, -22, Region.BackArm);
        Trunk();
        Leg(hipF, legF, 1, Region.FrontLeg);
        Skirts(legF, legB);
        Head();
        Arm(shoulderF, armF, 24, Region.FrontArm);
    }

    // Capes, wings and tails.
    private void Behind()
    {
        if (_c.Id == "nyx")
        {
            var root = Torso(-10, 46);
            for (var side = 0; side < 2; side++)
            {
                var k = side == 0 ? 0.75f : 1f;
                var depth = -34 + (side * 4);
                var elbow = root + (new Vector2(-34, 34 + _flutter) * k);
                var tip = root + (new Vector2(-92, 52 + (_flutter * 2)) * k);
                var f1 = root + (new Vector2(-76, 2 + _flutter) * k);
                var f2 = root + (new Vector2(-58, -40) * k);
                var f3 = root + (new Vector2(-24, -34) * k);
                Sheet(depth - 2, _top.Shade(0.55f + (side * 0.2f)), Surface.Leather, Region.Extra, root, elbow, tip, root + (new Vector2(-72, 24) * k), f1, root + (new Vector2(-50, -6) * k), f2, root + (new Vector2(-30, -10) * k), f3);
                Limb(root, elbow, 4, 4, 3, depth, _top.Shade(0.5f), Surface.Leather, Region.Extra);
                Limb(elbow, tip, 3, 2.5f, 1, depth, _top.Shade(0.5f), Surface.Leather, Region.Extra);
                Limb(elbow, f1, 2, 1.5f, 0.8f, depth, _top.Shade(0.5f), Surface.Leather, Region.Extra);
                Limb(elbow, f2, 2, 1.5f, 0.8f, depth, _top.Shade(0.5f), Surface.Leather, Region.Extra);
            }
        }

        if (_c.Id == "khepri")
        {
            Sheet(-30, _hair.Shade(0.8f), Surface.Cloth, Region.Extra, Torso(-14, 58), Torso(8, 58), Torso(-20, -10), _hip + new Vector2(-34 - _flutter, -74), _hip + new Vector2(-64 - _flutter, -62));
        }

        if (_c.Id == "fenris")
        {
            var a = Torso(-10, 2);
            var b = a + new Vector2(-30, -8 + (_flutter * 0.5f));
            var c = b + new Vector2(-24, 20 + _flutter);
            Limb(a, b, 6, 11, 10, -26, _skin.Shade(0.9f), Surface.Fur, Region.Extra, 0.7f);
            Limb(b, c, 10, 8, 1.5f, -26, _hair.Shade(0.9f), Surface.Fur, Region.Extra, 0.3f);
        }
    }

    private void Trunk()
    {
        var chest = _look.Slender ? 1f : _bulk;
        var bare = _look.BareChest;
        var body = bare ? _skin : _top;
        var surface = _c.Id == "fenris" ? Surface.Fur : bare ? Surface.Skin : _look.TopSurface;
        var waist = _look.Slender ? 8.5f : 11.5f * _bulk;
        var ribs = _look.Slender ? 11.5f : 16.5f * chest;

        // Pelvis, waist, ribcage, then the slope up to the neck.
        Blob(Torso(0, 1), _look.Slender ? 13 : 13 * _bulk, 11, 0, _bottom, _look.BottomSurface, Region.Torso, -MathHelper.ToRadians(_pose.Lean));
        Limb(Torso(0, 5), Torso(1, 42), waist + 1, waist, ribs - 1, 0, body, surface, Region.Torso, 0.3f);
        Blob(Torso(1, 43), ribs, _look.Slender ? 15 : 18, 2, body, surface, Region.Torso, -MathHelper.ToRadians(_pose.Lean));
        Limb(Torso(-ribs * 0.8f, 52), Torso(ribs * 0.6f, 52), 6, 8 * chest, 6, 1, body, surface, Region.Torso);

        if (_look.Slender)
        {
            Blob(Torso(7, 42), 7.5f, 7, 6, body, surface, Region.Torso);
        }

        if (bare && _c.Id != "fenris")
        {
            // Chest and stomach muscles.
            Blob(Torso(8, 45), 10 * chest, 8, 9, _skin, Surface.Skin, Region.Torso, -MathHelper.ToRadians(_pose.Lean) - 0.2f);
            Blob(Torso(-7, 46), 8 * chest, 7.5f, 7, _skin, Surface.Skin, Region.Torso);
            for (var row = 0; row < 3; row++)
            {
                Blob(Torso(3, 30 - (row * 8)), 5 * chest, 4, 11 + (row * 0.3f), _skin, Surface.Skin, Region.Torso);
                Blob(Torso(11, 30 - (row * 8)), 4 * chest, 3.8f, 10, _skin, Surface.Skin, Region.Torso);
            }
        }

        if (_c.Id == "fenris")
        {
            Blob(Torso(7, 46), 14, 11, 9, _hair, Surface.Fur, Region.Torso);
            Blob(Torso(-8, 58), 15, 10, 3, _skin, Surface.Fur, Region.Torso);
        }

        // Neck.
        var neck = _look.Slender ? 5.4f : 8.4f * MathF.Min(_bulk, 1.35f);
        Limb(Torso(0, 55), Torso(2, 69), neck * 1.15f, neck * 0.92f, neck, 4, _c.Id == "volt" ? Dark : _skin, _c.Id == "volt" ? Surface.Leather : _c.Id == "fenris" ? Surface.Fur : Surface.Skin, Region.Torso);

        Costume(ribs, waist);
    }

    private void Costume(float ribs, float waist)
    {
        var w = ribs + 4;
        void Belt(Color color, Surface surface, float up = 9, float thick = 7) =>
            Paint(color, surface, Region.Torso, Torso(-w - 6, up), Torso(w + 6, up - 1), Torso(w + 6, up - thick - 1), Torso(-w - 6, up - thick));

        switch (_c.Id)
        {
            case "kaito":
                // Open collar and lapels of a training jacket, and a knotted sash.
                Paint(_skin, Surface.Skin, Region.Torso, Torso(-1, 62), Torso(12, 61), Torso(8, 30));
                Paint(_top.Shade(0.72f), Surface.Cloth, Region.Torso, Torso(-4, 62), Torso(-1, 62), Torso(8, 30), Torso(12, 61), Torso(15, 60), Torso(10, 26), Torso(2, 12), Torso(0, 14), Torso(7, 29));
                Belt(Dark, Surface.Cloth);
                Limb(Torso(10, 5), Torso(14 + (_flutter * 0.4f), -20), 3, 3.4f, 2.4f, 22, Dark, Surface.Cloth, Region.Extra);
                Limb(Torso(9, 5), Torso(4 + _flutter, -16), 3, 3.4f, 2.4f, 21, Dark, Surface.Cloth, Region.Extra);
                break;
            case "marisol":
                Paint(_skin, Surface.Skin, Region.Torso, Torso(-w, 31), Torso(w, 31), Torso(w, 9), Torso(-w, 9));
                Paint(_skin, Surface.Skin, Region.Torso, Torso(-3, 64), Torso(10, 63), Torso(5, 50));
                Belt(_accent, Surface.Cloth, 11, 6);
                Limb(Torso(-9, 7), Torso(-16 - _flutter, -30), 3.5f, 3.8f, 1.5f, 12, _accent, Surface.Cloth, Region.Extra);
                break;
            case "bruno":
                // Wrestling singlet straps over a bare chest.
                Paint(_top, Surface.Cloth, Region.Torso, Torso(-w, 25), Torso(w, 25), Torso(w, -12), Torso(-w, -12));
                Paint(_top, Surface.Cloth, Region.Torso, Torso(-12, 66), Torso(-5, 66), Torso(8, 24), Torso(-1, 24));
                Paint(_top, Surface.Cloth, Region.Torso, Torso(10, 66), Torso(16, 62), Torso(20, 24), Torso(12, 24));
                Belt(_accent, Surface.Gold, 13, 7);
                Blob(Torso(9, 9), 6, 7, 20, _accent, Surface.Gold, Region.Extra);
                break;
            case "meilin":
                Paint(_accent, Surface.Cloth, Region.Torso, Torso(-4, 66), Torso(10, 66), Torso(9, 61), Torso(-3, 61));
                Paint(_accent, Surface.Cloth, Region.Torso, Torso(3, 61), Torso(6, 61), Torso(-9, 34), Torso(-12, 34));
                for (var i = 0; i < 3; i++)
                {
                    Paint(_accent, Surface.Gold, Region.Torso, Torso(2 - (i * 5), 56 - (i * 8)), Torso(8 - (i * 5), 56 - (i * 8)), Torso(8 - (i * 5), 54 - (i * 8)), Torso(2 - (i * 5), 54 - (i * 8)));
                }

                Belt(_accent, Surface.Cloth, 13, 5);
                break;
            case "dmitri":
                // Vest, straps and dog tags.
                Paint(_skin, Surface.Skin, Region.Torso, Torso(-4, 66), Torso(13, 64), Torso(7, 49));
                Paint(_top.Shade(0.62f), Surface.Leather, Region.Torso, Torso(-13, 62), Torso(-8, 62), Torso(10, 14), Torso(4, 14));
                Belt(Dark, Surface.Leather);
                Paint(_hair, Surface.Gold, Region.Torso, Torso(2, 12), Torso(9, 12), Torso(9, 2), Torso(2, 2));
                Limb(Torso(1, 61), Torso(8, 47), 0.8f, 0.8f, 0.8f, 26, new Color(190, 196, 204), Surface.Metal, Region.Extra);
                Blob(Torso(8.5f, 45), 2.4f, 3.4f, 28, new Color(200, 206, 214), Surface.Metal, Region.Extra);
                break;
            case "nyx":
                Paint(_skin, Surface.Skin, Region.Torso, Torso(-2, 66), Torso(10, 65), Torso(6, 46));
                Paint(Dark, Surface.Leather, Region.Torso, Torso(-w, 30), Torso(w, 30), Torso(w, -12), Torso(-w, -12));
                for (var i = 0; i < 4; i++)
                {
                    Paint(_accent, Surface.Cloth, Region.Torso, Torso(0, 28 - (i * 5)), Torso(10, 25 - (i * 5)), Torso(10, 23.5f - (i * 5)), Torso(0, 26.5f - (i * 5)));
                }

                Blob(Torso(4, 60), 2.8f, 2.8f, 22, _accent, Surface.Gold, Region.Extra);
                Sheet(-8, _accent.Shade(0.8f), Surface.Cloth, Region.Extra, Torso(-12, 60), Torso(-4, 66), Torso(-13, 80), Torso(-18, 66));
                break;
            case "fenris":
                Belt(_accent.Shade(0.5f), Surface.Leather);
                Paint(_bottom.Shade(0.6f), Surface.Leather, Region.Torso, Torso(-14, 64), Torso(-7, 64), Torso(12, 10), Torso(5, 10));
                break;
            case "khepri":
                Bandage(Region.Torso, Torso(0, 30), _up, 34, w);
                Blob(Torso(2, 57), 17, 7, 16, _accent, Surface.Gold, Region.Torso, -MathHelper.ToRadians(_pose.Lean));
                Paint(_hair, Surface.Metal, Region.Torso, Torso(-w, 55), Torso(w, 55), Torso(w, 52), Torso(-w, 52));
                Belt(_accent, Surface.Gold);
                Sheet(20, _hair, Surface.Cloth, Region.Extra, Torso(2, 4), Torso(14, 4), _hip + new Vector2(17 + (_flutter * 0.4f), -36), _hip + new Vector2(4 + (_flutter * 0.4f), -38));
                break;
            case "volt":
                Paint(Dark, Surface.Leather, Region.Torso, Torso(-w, 27), Torso(w, 27), Torso(w, 13), Torso(-w, 13));
                for (var i = 0; i < 3; i++)
                {
                    Limb(Torso(-waist, 25 - (i * 5)), Torso(waist, 24 - (i * 5)), 1.6f, 1.6f, 1.6f, waist + 3, _bottom, Surface.Metal, Region.Torso);
                }

                Paint(_accent, Surface.Metal, Region.Torso, Torso(-w, 40), Torso(w, 40), Torso(w, 36), Torso(-w, 36));
                Blob(Torso(9, 46), 5.5f, 5.5f, 24, _energy, Surface.Glow, Region.Extra);
                break;
            default:
                // Kimono collar and a broad sash with its bow.
                Paint(_bottom, Surface.Cloth, Region.Torso, Torso(-7, 66), Torso(-2, 66), Torso(8, 36), Torso(12, 66), Torso(17, 64), Torso(10, 28), Torso(4, 28));
                Belt(_accent, Surface.Cloth, 29, 16);
                Belt(_hair, Surface.Cloth, 22, 3);
                Sheet(-6, _accent, Surface.Cloth, Region.Extra, Torso(-8, 27), Torso(-23, 34), Torso(-18, 20), Torso(-24, 6), Torso(-8, 17));
                break;
        }
    }

    // Strips of linen across a part.
    private void Bandage(Region region, Vector2 centre, Vector2 along, float reach, float width)
    {
        var side = new Vector2(along.Y, -along.X);
        for (var d = -reach; d < reach; d += 6.5f)
        {
            var at = centre + (along * d);
            var tilt = along * (MathF.Sin(d * 1.7f) * 4);
            Paint(_top.Shade(0.6f), Surface.Cloth, region,
                at - (side * width) - tilt, at + (side * width) + tilt, at + (side * width) + tilt + (along * 1.5f), at - (side * width) - tilt + (along * 1.5f));
        }
    }

    private void Arm(Vector2 shoulder, (Vector2 Joint, Vector2 End) arm, float depth, Region region)
    {
        var k = _look.Slender ? 0.74f : _bulk;
        var (elbow, hand) = arm;
        var fur = _c.Id == "fenris";
        var robot = _c.Id == "volt";
        var skin = robot ? _bottom.Shade(1.5f) : _skin;
        var surface = fur ? Surface.Fur : robot ? Surface.Metal : Surface.Skin;
        var sleeves = _look.Sleeves;

        var covered = sleeves is Sleeves.Long or Sleeves.Bell;
        var upperColor = covered ? _top : skin;
        var upperSurface = covered ? _look.TopSurface : surface;

        // Shoulder, upper arm and forearm, each with its own swell.
        Blob(Vector2.Lerp(shoulder, elbow, 0.12f), 7.8f * k, 7.2f * k, depth - 1, upperColor, upperSurface, region, MathF.Atan2(elbow.Y - shoulder.Y, elbow.X - shoulder.X));
        Limb(shoulder, elbow, 6.4f * k, 7.8f * k, 4.6f * k, depth, upperColor, upperSurface, region, 0.55f);
        var lowerColor = sleeves == Sleeves.Long ? _top : skin;
        var lowerSurface = sleeves == Sleeves.Long ? _look.TopSurface : surface;
        Limb(elbow, hand, 4.8f * k, 6.6f * k, 3.1f * k, depth + 1, lowerColor, lowerSurface, region, 0.28f);

        if (sleeves == Sleeves.Short)
        {
            Limb(shoulder, Vector2.Lerp(shoulder, elbow, 0.62f), 9.4f * k, 9 * k, 7.6f * k, depth + 1, _top, Surface.Cloth, region);
        }

        if (sleeves == Sleeves.Bell)
        {
            var wrist = Vector2.Lerp(elbow, hand, 0.8f);
            Limb(shoulder, elbow, 8 * k, 9 * k, 8 * k, depth + 1, _top, Surface.Cloth, region);
            Sheet(depth + 7, _top, Surface.Cloth, region, elbow + new Vector2(-4, 6), wrist + new Vector2(0, 5), wrist + new Vector2(-4, -26 - _flutter), elbow + new Vector2(-14, -18));
            Paint(_bottom, Surface.Cloth, region, wrist + new Vector2(-4, -18), wrist + new Vector2(2, -18), wrist + new Vector2(-4, -34), wrist + new Vector2(-10, -34));
        }

        if (_c.Id == "khepri")
        {
            var along = Vector2.Normalize(hand - shoulder);
            Bandage(region, Vector2.Lerp(shoulder, hand, 0.5f), along, 36, 14);
            Limb(Vector2.Lerp(elbow, hand, 0.6f), Vector2.Lerp(elbow, hand, 0.85f), 5.6f * k, 5.6f * k, 5 * k, depth + 3, _accent, Surface.Gold, region);
        }

        if (robot)
        {
            Blob(elbow, 5.6f * k, 5.6f * k, depth + 4, Dark, Surface.Leather, region);
            Limb(Vector2.Lerp(elbow, hand, 0.25f), Vector2.Lerp(elbow, hand, 0.8f), 7 * k, 7.6f * k, 5 * k, depth + 2, _top, Surface.Metal, region, 0.35f);
        }

        if (_look.Wraps)
        {
            var from = Vector2.Lerp(elbow, hand, 0.55f);
            Limb(from, hand, 4.8f * k, 4.4f * k, 3.7f * k, depth + 2, _c.Id == "kaito" ? new Color(216, 206, 190) : _accent, Surface.Cloth, region);
        }

        Hand(elbow, hand, k, depth + 3, region);
    }

    private void Hand(Vector2 elbow, Vector2 wrist, float k, float depth, Region region)
    {
        var forward = Vector2.Normalize(wrist - elbow);
        var side = new Vector2(-forward.Y, forward.X);
        var size = _look.Slender ? 0.85f : 0.65f + (MathF.Min(_bulk, 1.4f) * 0.35f);
        var color = _look.Gloves ? (_c.Id == "volt" ? _accent : Dark) : _skin;
        var surface = _look.Gloves ? (_c.Id == "volt" ? Surface.Metal : Surface.Leather) : _c.Id == "fenris" ? Surface.Fur : Surface.Skin;
        var palm = wrist + (forward * 4.5f * size);

        Blob(palm, 5.4f * size, 4.8f * size, depth, color, surface, region, MathF.Atan2(forward.Y, forward.X));

        // Curled fingers across the knuckles and the thumb wrapped beneath.
        for (var i = 0; i < 4; i++)
        {
            var offset = (i - 1.5f) * 2.3f * size;
            var knuckle = palm + (forward * 3.6f * size) + (side * offset);
            var tip = knuckle - (forward * 3.2f * size) - (side * 0.5f);
            Limb(knuckle, tip, 1.45f * size, 1.4f * size, 1.1f * size, depth + 4.5f - (i * 0.2f), color.Shade(1 - (i * 0.03f)), surface, region);
            if (_c.Id == "fenris")
            {
                Limb(knuckle, knuckle + (forward * 6 * size) - (side * 1.5f), 1.3f, 0.9f, 0.2f, depth + 6, new Color(236, 230, 214), Surface.Leather, region);
            }
        }

        Limb(palm - (forward * 1.5f), palm + (forward * 2.5f * size) - (side * 4.2f * size), 2.3f * size, 2 * size, 1.4f * size, depth + 5, color, surface, region);
    }

    private void Leg(Vector2 hip, (Vector2 Joint, Vector2 End) leg, float depth, Region region)
    {
        var k = _look.Slender ? 0.82f : _bulk;
        var (knee, ankle) = leg;
        var robot = _c.Id == "volt";
        var surface = _look.BottomSurface;
        var baggy = _look.Legwear is Legwear.Loose ? 1.25f : 1f;

        Limb(hip, knee, 10.5f * k, 10.8f * k * baggy, 6 * k * baggy, depth, _bottom, surface, region, 0.3f);
        if (_look.Legwear == Legwear.Loose)
        {
            Limb(knee, Vector2.Lerp(knee, ankle, 0.82f), 7.4f * k, 9 * k, 4.6f * k, depth + 0.5f, _bottom, surface, region, 0.55f);
            Limb(Vector2.Lerp(knee, ankle, 0.8f), ankle, 3.6f * k, 4 * k, 3 * k, depth, _skin, Surface.Skin, region);
        }
        else
        {
            Limb(knee, ankle, 6.6f * k, 8 * k, 3.6f * k, depth + 0.5f, _bottom, surface, region, 0.28f);
        }

        if (_c.Id == "bruno")
        {
            Limb(Vector2.Lerp(hip, knee, 0.86f), Vector2.Lerp(knee, ankle, 0.12f), 8 * k, 8.4f * k, 8 * k, depth + 2, Dark, Surface.Leather, region);
        }

        if (_c.Id == "dmitri")
        {
            Blob(Vector2.Lerp(hip, knee, 0.55f) + new Vector2(-2, 0), 5.5f, 8, depth + 5, _bottom.Shade(0.85f), Surface.Cloth, region, MathF.Atan2(knee.Y - hip.Y, knee.X - hip.X) + MathHelper.PiOver2);
        }

        if (_c.Id == "khepri")
        {
            Bandage(region, Vector2.Lerp(hip, ankle, 0.5f), Vector2.Normalize(ankle - hip), 50, 18);
        }

        if (robot)
        {
            Blob(knee, 7.4f * k, 7.4f * k, depth + 5, Dark, Surface.Leather, region);
            Blob(knee + new Vector2(2, 0), 4, 4, depth + 9, _accent, Surface.Metal, region);
        }

        Foot(knee, ankle, k, depth + 1, region);
    }

    private void Foot(Vector2 knee, Vector2 ankle, float k, float depth, Region region)
    {
        // The foot stays level on the ground and follows the shin when it is raised.
        var down = Vector2.Normalize(ankle - knee);
        var lift = MathHelper.Clamp((ankle.Y - 10) / 40, 0, 1);
        var forward = Vector2.Normalize(Vector2.Lerp(Vector2.UnitX, new Vector2(-down.Y, down.X) + (down * 0.5f), lift));
        var heel = ankle + new Vector2(-3, -3.5f);
        var toe = ankle + (forward * 12.5f * MathF.Min(k, 1.2f)) + new Vector2(0, -4);

        switch (_look.Footwear)
        {
            case Footwear.Boots:
                var color = _c.Id switch { "volt" => _accent, "bruno" => _accent.Shade(0.8f), _ => Dark };
                var surface = _c.Id is "volt" ? Surface.Metal : Surface.Leather;
                Limb(Vector2.Lerp(knee, ankle, 0.62f), ankle, 7 * k, 6.4f * k, 5 * k, depth + 2, color, surface, region);
                Limb(heel, toe, 5.8f * k, 5.6f * k, 4.4f * k, depth + 2, color, surface, region);
                Limb(heel + new Vector2(0, -3.6f * k), toe + new Vector2(1, -3 * k), 2, 2, 2, depth + 9, color.Shade(0.5f), Surface.Leather, region);
                break;
            case Footwear.Slippers:
                var shoe = _c.Id == "khepri" ? _accent : Dark;
                Limb(heel, toe, 4.6f * k, 4.6f * k, 2.8f * k, depth + 2, shoe, _c.Id == "khepri" ? Surface.Gold : Surface.Leather, region);
                break;
            case Footwear.Claws:
                Limb(heel, toe, 5.6f * k, 5 * k, 3.6f * k, depth, _skin, Surface.Fur, region);
                for (var i = 0; i < 3; i++)
                {
                    var root = toe + new Vector2(-i * 2.5f, -i * 0.6f);
                    Limb(root, root + (forward * 6) + new Vector2(0, -3), 1.4f, 1, 0.2f, depth + 7 - i, new Color(236, 230, 214), Surface.Leather, region);
                }

                break;
            default:
                Limb(heel, toe, 4.2f * k, 4.4f * k, 2.4f * k, depth, _skin, Surface.Skin, region);
                Blob(toe + new Vector2(0.5f, -0.4f), 2.6f * k, 2.2f * k, depth + 5, _skin, Surface.Skin, region);
                break;
        }
    }

    private void Skirts((Vector2 Joint, Vector2 End) front, (Vector2 Joint, Vector2 End) back)
    {
        var sway = new Vector2(_flutter * 0.6f, 0);
        switch (_c.Id)
        {
            case "shira":
                var hemF = new Vector2(MathF.Max(front.End.X, _hip.X) + 8, MathF.Max(front.End.Y + 2, _hip.Y - 82));
                var hemB = new Vector2(MathF.Min(back.End.X, _hip.X) - 12, MathF.Max(back.End.Y + 2, _hip.Y - 82));
                Sheet(22, _top, Surface.Cloth, Region.Extra, Torso(-12, 12), Torso(12, 12), front.Joint + new Vector2(9, 0), hemF, hemB + sway, back.Joint + new Vector2(-12, 0));
                Paint(_bottom, Surface.Cloth, Region.Extra, hemB + sway + new Vector2(-6, 9), hemF + new Vector2(6, 9), hemF + new Vector2(6, -4), hemB + sway + new Vector2(-6, -4));
                break;
            case "meilin":
                Sheet(23, _top, Surface.Cloth, Region.Extra, Torso(2, 8), Torso(12, 8), front.Joint + new Vector2(10, -8), front.Joint + new Vector2(-4, -12));
                Sheet(-2, _top.Shade(0.8f), Surface.Cloth, Region.Extra, Torso(-12, 8), Torso(-2, 8), back.Joint + new Vector2(2, -12) + sway, back.Joint + new Vector2(-14, -8) + sway);
                break;
            case "nyx":
                Sheet(-10, _top, Surface.Cloth, Region.Extra, Torso(-13, 10), Torso(2, 10), back.Joint + new Vector2(-2, -20), back.End + new Vector2(-20, 14) + sway, back.Joint + new Vector2(-28, 4));
                break;
        }
    }

    private void Head()
    {
        var head = HeadCentre(_pose);
        var tilt = -MathHelper.ToRadians(_pose.Lean) * 0.35f;
        var (sin, cos) = MathF.SinCos(tilt);
        var right = new Vector2(cos, sin);
        var up = new Vector2(-sin, cos);
        var size = _look.Slender ? 1.08f : 1.06f + (MathF.Min(_bulk, 1.5f) * 0.09f);
        Vector2 H(float x, float y) => head + (((right * x) + (up * y)) * size);
        void Mass(float x, float y, float rx, float ry, float depth, Color color, Surface surface, float turn = 0) =>
            Blob(H(x, y), rx * size, ry * size, depth, color, surface, Region.Head, tilt + turn);
        void Stroke(float x0, float y0, float x1, float y1, float r0, float r1, float depth, Color color, Surface surface = Surface.Skin) =>
            Limb(H(x0, y0), H(x1, y1), r0 * size, (r0 + r1) / 2 * size, r1 * size, depth, color, surface, Region.Head);

        switch (_c.Id)
        {
            case "fenris":
                WolfHead(Mass, Stroke);
                return;
            case "volt":
                RobotHead(Mass, Stroke, H);
                return;
        }

        var wraps = _c.Id == "khepri";

        // Skull, cheek and jaw in three-quarter view, then nose, ear, brow, eyes and mouth.
        Mass(-0.8f, 2.4f, 11.2f, 11.8f, 6, _skin, Surface.Skin);
        Stroke(1, 0, 4.6f, -8.2f, 8.6f, _look.Slender ? 3 : 4.6f, 7, _skin);
        Stroke(-4, -3, 1, -8, 6, 3.6f, 6, _skin);
        Stroke(8.4f, 2, 11, -1.8f, 1.3f, _look.Slender ? 1.5f : 2.1f, 16, _skin);
        Mass(-4.6f, 0, 2.4f, 3.4f, 17, _skin.Shade(0.93f), Surface.Skin);
        Mass(-4.3f, 0, 1, 1.8f, 19.5f, _skin.Shade(0.65f), Surface.Skin);

        var brow = _c.Id is "shira" or "meilin" or "nyx" or "marisol" ? 0.75f : 1.5f;
        var iris = _c.Id switch { "nyx" => new Color(214, 30, 50), "shira" => new Color(70, 140, 230), "meilin" or "kaito" or "marisol" => new Color(70, 44, 30), "dmitri" => new Color(60, 110, 160), _ => new Color(70, 80, 60) };
        foreach (var (x, width) in (ReadOnlySpan<(float, float)>)[(3.4f, 2.4f), (8.8f, 1.6f)])
        {
            Mass(x, 1.6f, width, 1.35f, 19, wraps ? Dark : new Color(232, 228, 224), Surface.Eye);
            Mass(x + 0.6f, 1.55f, 1.05f, 1.2f, 21, wraps ? _energy : iris, wraps ? Surface.Glow : Surface.Eye);
            if (!wraps)
            {
                Stroke(x - width, 2.6f, x + width, 2.8f, 0.55f, 0.45f, 22.5f, Dark, Surface.Hair);
                Stroke(x - width - 0.3f, 4.6f, x + width, 4.2f, brow, brow * 0.7f, 21, _hair.Shade(_c.Id is "nyx" ? 0.6f : 1), Surface.Hair);
            }
        }

        var lips = _look.Slender ? Color.Lerp(_skin, new Color(184, 40, 66), _c.Id == "shira" ? 0.6f : 0.7f) : _skin.Shade(0.68f);
        Stroke(5.2f, -5.1f, 9.2f, -4.8f, _look.Slender ? 1.1f : 0.75f, 0.55f, 18.5f, lips);
        if (_c.Id == "nyx")
        {
            Stroke(7.6f, -5.4f, 7.8f, -7.4f, 0.6f, 0.2f, 20, Color.White, Surface.Eye);
        }

        if (_c.Id == "bruno")
        {
            Stroke(3, -6.6f, 4, -13, 7.6f, 4.4f, 13, _hair, Surface.Hair);
            Stroke(-4, -3, 2, -10, 4.4f, 5.6f, 12, _hair, Surface.Hair);
            Stroke(5, -3.8f, 12, -5.6f, 2.2f, 1, 21, _hair, Surface.Hair);
            Stroke(5, -3.8f, 0, -6, 2.2f, 1, 21, _hair, Surface.Hair);
        }

        if (wraps)
        {
            for (var y = -10f; y < 12; y += 4.2f)
            {
                if (y is < -1 or > 4)
                {
                    Paint(_top.Shade(0.62f), Surface.Cloth, Region.Head, H(-16, y), H(16, y + 2), H(16, y + 3.1f), H(-16, y + 1.1f));
                }
            }

            Headdress(Mass, Stroke, H);
            return;
        }

        Hair(Mass, Stroke, H);
    }

    private delegate void MassPainter(float x, float y, float rx, float ry, float depth, Color color, Surface surface, float turn = 0);

    private delegate void StrokePainter(float x0, float y0, float x1, float y1, float r0, float r1, float depth, Color color, Surface surface = Surface.Skin);

    private void Hair(MassPainter mass, StrokePainter stroke, Func<float, float, Vector2> h)
    {
        var hair = _hair;
        var sway = _flutter;

        // A lock hanging or standing from the skull.
        void Lock(float x0, float y0, float x1, float y1, float r0, float depth) =>
            stroke(x0, y0, x1, y1, r0, 0.3f, depth, hair, Surface.Hair);

        void Cap(float depth)
        {
            mass(-3.6f, 7.6f, 11.4f, 8.4f, depth, hair, Surface.Hair, 0.2f);
            mass(-8, 3, 6, 9, depth - 2, hair, Surface.Hair);
        }

        switch (_look.Hair)
        {
            case Hairstyle.Spiky:
                Cap(15);
                Lock(-8, 8, -19 - (sway * 0.3f), 13, 5, 13);
                Lock(-7, 11, -13, 21, 5, 16);
                Lock(-2, 12, -3, 23, 5, 17);
                Lock(2, 12, 8, 20, 4.6f, 18);
                Lock(5, 11, 13, 13, 4, 19);
                Lock(2, 11, 9, 7, 3.4f, 20);
                Lock(-8, 4, -17, 0, 4.4f, 9);

                // Headband with trailing ends.
                stroke(-12, 6.6f, 11.4f, 7.4f, 2.1f, 2.1f, 22, _accent, Surface.Cloth);
                stroke(-12, 6.6f, -27, 3 + sway, 2.4f, 1.4f, 10, _accent, Surface.Cloth);
                stroke(-12, 6.6f, -24, -7 + (sway * 0.6f), 2.2f, 1.2f, 9, _accent, Surface.Cloth);
                break;
            case Hairstyle.Ponytail:
                Cap(15);
                stroke(2, 12, -7, 8, 4.4f, 5, 17, hair, Surface.Hair);
                Lock(5, 11, 11.4f, 4, 2.4f, 18);
                stroke(-11, 9, -23 - (sway * 0.4f), 4, 5.4f, 6.6f, 3, hair, Surface.Hair);
                stroke(-23 - (sway * 0.4f), 4, -31 - sway, -12, 6.6f, 4.4f, 2, hair, Surface.Hair);
                stroke(-31 - sway, -12, -32 - (sway * 1.3f), -30, 4.4f, 0.6f, 1, hair, Surface.Hair);

                stroke(-10, 10, -12, 6, 2.6f, 2.6f, 20, _accent, Surface.Cloth);
                break;
            case Hairstyle.Buns:
                Cap(15);
                mass(-6, 14.5f, 5.4f, 5.4f, 14, hair, Surface.Hair);
                mass(5, 14, 4.6f, 4.6f, 12, hair.Shade(0.85f), Surface.Hair);
                stroke(1, 12, 11, 6, 3, 1, 18, hair, Surface.Hair);
                Lock(-2, 9, -1.5f, -13 + sway, 2, 20);
                stroke(-9, 16, -3, 13, 1, 1, 22, _accent, Surface.Gold);
                stroke(-7, 11, -26 - sway, -18, 4, 1, 1, hair, Surface.Hair);
                break;
            case Hairstyle.Long:
                Cap(15);
                stroke(-6, 8, -15 - (sway * 0.5f), -14, 8, 9, 1, hair.Shade(0.88f), Surface.Hair);
                stroke(-15 - (sway * 0.5f), -14, -23 - sway, -46, 9, 1.2f, -6, hair.Shade(0.88f), Surface.Hair);
                stroke(-8, 4, -13 - sway, -34, 5, 0.8f, -2, hair, Surface.Hair);
                stroke(-1, 10, -3.4f, -17, 3.2f, 0.7f, 20, hair, Surface.Hair);
                stroke(2, 12.6f, 11, 8, 3.6f, 1.4f, 19, hair, Surface.Hair);
                if (_c.Id == "shira")
                {
                    mass(-4, 13.4f, 10, 3, 22, _accent, Surface.Gold, 0.15f);
                    mass(2, 15.6f, 2.6f, 4.4f, 23, new Color(214, 244, 255), Surface.Metal);
                    mass(-6, 16, 2, 3.6f, 22, new Color(214, 244, 255), Surface.Metal, 0.5f);
                }

                break;
            case Hairstyle.FlatTop:
                mass(-4, 6.6f, 10.6f, 7.4f, 13, hair.Shade(0.8f), Surface.Hair, 0.2f);
                for (var i = 0; i < 11; i++)
                {
                    var x = -11 + (i * 2);
                    stroke(x, 9, x + 1.4f, 18 - (i * 0.15f), 1.9f, 1.3f, 16 + (i % 3), hair.Shade(0.9f + (i % 2 * 0.2f)), Surface.Hair);
                }

                stroke(-4.6f, 3, -3.4f, -5, 1.6f, 1, 18, hair.Shade(0.8f), Surface.Hair);
                break;
            default:
                stroke(-8, 1, -2, -6, 3, 3, 15, hair, Surface.Hair);
                break;
        }
    }

    private void Headdress(MassPainter mass, StrokePainter stroke, Func<float, float, Vector2> h)
    {
        mass(-3, 9, 13.4f, 8.6f, 17, _accent, Surface.Gold, 0.15f);
        Sheet(14, _accent, Surface.Gold, Region.Head, h(-6, 12), h(-19, -16), h(-12, -20), h(-2, -2));
        Sheet(19, _accent.Shade(0.95f), Surface.Gold, Region.Head, h(-3, 8), h(-6, -18), h(1, -18), h(2, 4));
        for (var y = -16f; y < 14; y += 5)
        {
            Paint(_hair, Surface.Cloth, Region.Head, h(-22, y), h(14, y + 2), h(14, y + 4), h(-22, y + 2));
        }

        stroke(-12, 8, 11, 8.6f, 1.8f, 1.8f, 27, _accent, Surface.Gold);
        stroke(9, 9, 12, 16, 2, 1, 27, _hair, Surface.Metal);
        stroke(4, -9, 6, -18, 2.4f, 1.4f, 20, _accent, Surface.Gold);
    }

    private void WolfHead(MassPainter mass, StrokePainter stroke)
    {
        var fur = _skin;
        mass(-1, 2, 12.6f, 11.6f, 7, fur, Surface.Fur);
        stroke(4, 1, 19, -3.4f, 7, 3.4f, 12, fur, Surface.Fur);
        stroke(4, -5, 16, -8.6f, 4.6f, 2.2f, 10, _hair, Surface.Fur);
        mass(20, -2.6f, 3.2f, 2.8f, 18, Dark, Surface.Leather);
        stroke(8, -6, 17, -6.4f, 0.9f, 0.7f, 19, new Color(90, 24, 30));
        stroke(14, -6, 14.4f, -9.4f, 1.1f, 0.2f, 21, Color.White, Surface.Eye);
        stroke(10, -6.2f, 10.2f, -8.8f, 0.9f, 0.2f, 21, Color.White, Surface.Eye);
        stroke(-6, 8, -12, 24, 4.6f, 0.4f, 6, fur.Shade(0.8f), Surface.Fur);
        stroke(0, 10, 0, 27, 5.2f, 0.4f, 14, fur, Surface.Fur);
        stroke(0.6f, 12, 0.4f, 22, 2.2f, 0.2f, 20, new Color(150, 96, 100));
        mass(7, 3.4f, 2.6f, 1.5f, 24, _accent, Surface.Glow);
        mass(7.8f, 3.4f, 0.6f, 1.4f, 26, Dark, Surface.Eye);
        stroke(3.4f, 6.6f, 11, 4.4f, 1.8f, 1, 24, fur.Shade(0.6f), Surface.Fur);
        for (var i = 0; i < 5; i++)
        {
            stroke(-3 - i, -3 + (i * 2.6f), -15 - (i % 2 * 4), -10 + (i * 4), 4.2f, 0.3f, 4 + i, i % 2 == 0 ? _hair : fur, Surface.Fur);
        }
    }

    private void RobotHead(MassPainter mass, StrokePainter stroke, Func<float, float, Vector2> h)
    {
        mass(-0.6f, 2.4f, 11.6f, 12, 7, _top, Surface.Metal);
        stroke(1, -3, 5, -8.6f, 7, 3.6f, 9, _skin, Surface.Metal);
        mass(-5, 0, 4, 4.6f, 18, _bottom, Surface.Metal);
        mass(-5, 0, 1.8f, 2, 22, _accent, Surface.Metal);
        stroke(0, 2, 11, 1.8f, 3.6f, 3, 17, Dark, Surface.Leather);
        stroke(2, 2.1f, 11, 1.9f, 1.4f, 1.2f, 21, _energy, Surface.Glow);
        stroke(-9, 10, 8, 11, 1.2f, 1.2f, 19, _accent, Surface.Metal);
        stroke(4, -5.6f, 9, -5.2f, 0.5f, 0.5f, 20, Dark);
        stroke(-6, 10, -13, 22, 1.1f, 0.6f, 8, _bottom, Surface.Metal);
        Blob(h(-13.4f, 23), 2.4f, 2.4f, 12, _accent, Surface.Glow, Region.Head);
    }
}
