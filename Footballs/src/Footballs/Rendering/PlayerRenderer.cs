using Footballs.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Footballs.Rendering;

/// <summary>Jointed 3D footballers built from a handful of shared meshes.</summary>
internal sealed class PlayerRenderer : IDisposable
{
    private const float Scale = 1.2f;

    private readonly Mesh _torso, _hips, _neck, _head, _hair, _thigh, _shorts, _shin, _foot, _upperArm, _sleeve,
        _foreArm, _hand, _pads, _helmet, _stripe, _mask, _bar;
    private readonly Mesh _numberFront, _numberBack;
    private readonly Dictionary<Player, Pose> _poses = [];
    private readonly Dictionary<(int, bool), Texture2D> _numbers = [];
    private readonly GraphicsDevice _device;

    private static readonly Color[] Skins =
        [new(236, 188, 150), new(198, 134, 94), new(128, 80, 52), new(96, 62, 44), new(248, 208, 176)];

    private static readonly Color[] Hairs = [new(28, 20, 16), new(92, 56, 28), new(190, 150, 84), new(12, 12, 12)];

    public PlayerRenderer(GraphicsDevice device)
    {
        _device = device;
        _torso = Mesh.Limb(device, 0.5f, 0.24f, 0.16f, 0.62f, 1.05f);
        _hips = Mesh.Ellipsoid(device, new(0.13f, 0.14f, 0.2f));
        _neck = Mesh.Limb(device, 0.14f, 0.07f, 0.075f);
        _head = Mesh.Ellipsoid(device, new(0.125f, 0.155f, 0.12f));
        _hair = Mesh.Ellipsoid(device, new(0.138f, 0.168f, 0.134f), new(-0.01f, 0.008f, 0f), 10, 0f, 0.4f);
        _thigh = Mesh.Limb(device, 0.48f, 0.115f, 0.078f);
        _shorts = Mesh.Limb(device, 0.27f, 0.132f, 0.108f);
        _shin = Mesh.Limb(device, 0.46f, 0.082f, 0.05f);
        _foot = Mesh.Ellipsoid(device, new(0.16f, 0.065f, 0.078f), new(0.07f, 0f, 0f), 8);
        _upperArm = Mesh.Limb(device, 0.33f, 0.078f, 0.056f);
        _sleeve = Mesh.Limb(device, 0.18f, 0.092f, 0.072f);
        _foreArm = Mesh.Limb(device, 0.3f, 0.056f, 0.038f);
        _hand = Mesh.Ellipsoid(device, new(0.05f, 0.075f, 0.038f), default, 7);
        _pads = Mesh.Ellipsoid(device, new(0.2f, 0.15f, 0.42f));
        _helmet = Mesh.Ellipsoid(device, new(0.185f, 0.18f, 0.172f), new(-0.012f, 0.02f, 0f), 14, 0f, 0.78f);
        _stripe = Mesh.Ellipsoid(device, new(0.19f, 0.186f, 0.035f), new(-0.012f, 0.02f, 0f), 14, 0f, 0.6f);
        _mask = Mesh.Limb(device, 0.24f, 0.013f, 0.013f);
        _bar = Mesh.Limb(device, 0.1f, 0.013f, 0.013f);
        // Corners run from the reader's left, so the digits are not mirrored.
        _numberFront = Mesh.Quad(device, new(0.168f, 0.4f, 0.16f), new(0.168f, 0.4f, -0.16f),
            new(0.155f, 0.08f, 0.16f), new(0.155f, 0.08f, -0.16f), Vector2.One);
        _numberBack = Mesh.Quad(device, new(-0.168f, 0.42f, -0.18f), new(-0.168f, 0.42f, 0.18f),
            new(-0.155f, 0.06f, -0.18f), new(-0.155f, 0.06f, 0.18f), Vector2.One);
    }

    private readonly record struct Kit(Color Shirt, Color Shorts, Color Socks, Color Boots, Color Skin, Color Hair, Color Gloves);

    private static Kit KitFor(Player p)
    {
        var skin = Skins[(p.Index * 3 + (p.Side == Side.Soccer ? 1 : 0)) % Skins.Length];
        var hair = Hairs[(p.Index * 5 + 2) % Hairs.Length];
        if (p.Side == Side.American)
        {
            return new Kit(new(168, 24, 36), new(214, 216, 222), new(168, 24, 36), new(24, 24, 28), skin, hair, skin);
        }

        return p.IsKeeper
            ? new Kit(new(236, 208, 30), new(24, 24, 28), new(236, 208, 30), new(20, 20, 20), skin, hair, new(240, 120, 20))
            : new Kit(new(28, 86, 204), new(244, 246, 250), new(28, 86, 204), new(250, 120, 30), skin, hair, skin);
    }

    /// <summary>Ease every player's pose toward the animation target so actions blend.</summary>
    public void Animate(Match match, float dt, float time)
    {
        foreach (var p in match.Players)
        {
            bool carrying = match.Ball.Holder == p && p.Side == Side.American;
            var target = Pose.For(p, carrying, time);
            bool snappy = p.Action is PlayerAction.Kick or PlayerAction.Throw or PlayerAction.KeeperDive;
            _poses[p] = _poses.TryGetValue(p, out var current)
                ? Pose.Lerp(current, target, MathF.Min(1f, dt * (snappy ? 28f : 15f)))
                : target;
        }
    }

    /// <summary>Walks a player's skeleton, handing every body part and its transform to <paramref name="part"/>.</summary>
    public void Visit(Player p, Action<Mesh, Matrix, Color> part)
    {
        if (!_poses.TryGetValue(p, out var pose))
        {
            return;
        }

        var kit = KitFor(p);
        bool armoured = p.Side == Side.American;
        float build = armoured && p.Index >= 5 ? 1.12f : 1f;

        var root = Matrix.CreateRotationY(-p.Facing) * Matrix.CreateTranslation(p.Position.X, 0f, p.Position.Y);
        var pelvis = Matrix.CreateScale(Scale * build, Scale, Scale * build)
            * Matrix.CreateRotationZ(-pose.BodyPitch) * Matrix.CreateRotationX(pose.BodyRoll)
            * Matrix.CreateTranslation(0f, pose.Height * Scale, 0f) * root;

        part(_hips, pelvis, kit.Shorts);

        var spine = Matrix.CreateRotationY(pose.Twist) * Matrix.CreateRotationZ(-pose.Lean) * pelvis;
        part(_torso, Matrix.CreateTranslation(0f, 0.56f, 0f) * spine, kit.Shirt);
        if (armoured)
        {
            part(_pads, Matrix.CreateTranslation(0f, 0.53f, 0f) * spine, kit.Shirt);
        }

        var neck = Matrix.CreateTranslation(0f, 0.72f, 0f) * spine;
        part(_neck, neck, kit.Skin);
        var head = Matrix.CreateRotationZ(-pose.Head) * Matrix.CreateTranslation(0f, 0.84f, 0f) * spine;
        part(_head, head, kit.Skin);
        if (armoured)
        {
            part(_helmet, head, new Color(150, 14, 28));
            part(_stripe, head, Color.White);
            var steel = new Color(190, 194, 200);
            foreach (float y in new[] { -0.035f, -0.095f })
            {
                part(_mask, Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateTranslation(0.165f, y, -0.12f) * head, steel);
            }

            part(_bar, Matrix.CreateTranslation(0.17f, -0.01f, 0f) * head, steel);
        }
        else
        {
            part(_hair, head, kit.Hair);
        }

        foreach (float side in new[] { -1f, 1f })
        {
            bool left = side < 0f;
            var hip = Matrix.CreateRotationZ(left ? pose.HipL : pose.HipR)
                * Matrix.CreateTranslation(0f, -0.02f, side * 0.115f) * pelvis;
            part(_thigh, hip, armoured ? kit.Shorts : kit.Skin);
            if (!armoured)
            {
                part(_shorts, hip, kit.Shorts);
            }

            var knee = Matrix.CreateRotationZ(-(left ? pose.KneeL : pose.KneeR)) * Matrix.CreateTranslation(0f, -0.48f, 0f) * hip;
            part(_shin, knee, kit.Socks);
            part(_foot, Matrix.CreateTranslation(0f, -0.47f, 0f) * knee, kit.Boots);

            var shoulder = Matrix.CreateRotationZ(left ? pose.ShoulderL : pose.ShoulderR)
                * Matrix.CreateRotationX(-side * (left ? pose.ArmOutL : pose.ArmOutR))
                * Matrix.CreateTranslation(0f, 0.52f, side * (armoured ? 0.34f : 0.29f)) * spine;
            part(_upperArm, shoulder, kit.Skin);
            part(_sleeve, shoulder, kit.Shirt);
            var elbow = Matrix.CreateRotationZ(left ? pose.ElbowL : pose.ElbowR) * Matrix.CreateTranslation(0f, -0.33f, 0f) * shoulder;
            part(_foreArm, elbow, p.IsKeeper ? kit.Shirt : kit.Skin);
            part(_hand, Matrix.CreateTranslation(0f, -0.34f, 0f) * elbow, kit.Gloves);
        }
    }

    public void DrawNumbers(Player p, BasicEffect effect)
    {
        if (!_poses.TryGetValue(p, out var pose))
        {
            return;
        }

        var ink = p.IsKeeper ? new Color(20, 20, 24) : Color.White;
        var key = (p.Number, p.IsKeeper);
        if (!_numbers.TryGetValue(key, out var texture))
        {
            _numbers[key] = texture = Textures.Number(_device, p.Number, ink);
        }

        float build = p.Side == Side.American && p.Index >= 5 ? 1.12f : 1f;
        effect.Texture = texture;
        effect.World = Matrix.CreateRotationY(pose.Twist) * Matrix.CreateRotationZ(-pose.Lean)
            * Matrix.CreateScale(Scale * build, Scale, Scale * build)
            * Matrix.CreateRotationZ(-pose.BodyPitch) * Matrix.CreateRotationX(pose.BodyRoll)
            * Matrix.CreateTranslation(0f, pose.Height * Scale, 0f)
            * Matrix.CreateRotationY(-p.Facing) * Matrix.CreateTranslation(p.Position.X, 0f, p.Position.Y);
        _numberFront.Draw(effect);
        _numberBack.Draw(effect);
    }

    public void Dispose()
    {
        foreach (var mesh in new[]
                 {
                     _torso, _hips, _neck, _head, _hair, _thigh, _shorts, _shin, _foot, _upperArm, _sleeve, _foreArm,
                     _hand, _pads, _helmet, _stripe, _mask, _bar, _numberFront, _numberBack,
                 })
        {
            mesh.Dispose();
        }

        foreach (var texture in _numbers.Values)
        {
            texture.Dispose();
        }
    }
}
