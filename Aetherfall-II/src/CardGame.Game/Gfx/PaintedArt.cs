using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aetherfall.Client.Gfx;

/// <summary>
/// Fancy illustrations for the sequel set, painted by code into three layers (sky, subject, mist) so they can move
/// independently. Shapes are signed distance fields, which gives soft edges and a rim light without any image files.
/// </summary>
internal sealed class PaintedArt : IDisposable
{
    public const int W = 256, H = 192;
    public sealed record Layers(Texture2D Back, Texture2D Subject, Texture2D Front, Vector2[] Eyes);

    private readonly GraphicsDevice _device;
    private readonly Dictionary<string, Layers> _cache = [];
    private int _budget;

    public PaintedArt(GraphicsDevice device) => _device = device;

    public void NewFrame() => _budget = 3;

    /// <summary>Returns the card's layers, painting them if this frame still has time to.</summary>
    public Layers? Get(CardDef def, uint hash)
    {
        if (_cache.TryGetValue(def.Id, out var layers)) return layers;
        if (_budget-- <= 0) return null;
        var painter = new Painter(def, hash);
        return _cache[def.Id] = new Layers(Upload(painter.Back()), Upload(painter.Subject()), Upload(painter.Front()), painter.Eyes.ToArray());
    }

    private Texture2D Upload(Color[] pixels)
    {
        var texture = new Texture2D(_device, W, H);
        texture.SetData(pixels);
        return texture;
    }

    public void Dispose()
    {
        foreach (var l in _cache.Values) { l.Back.Dispose(); l.Subject.Dispose(); l.Front.Dispose(); }
        _cache.Clear();
    }

    // ================================================================ painting

    private sealed class Painter
    {
        private readonly CardDef _def;
        private readonly Random _rng;
        private readonly float _seed;
        private readonly Vector3 _main, _deep, _lit;
        private readonly List<Shape> _body = [], _accent = [], _glow = [];
        public readonly List<Vector2> Eyes = [];

        // Coordinates: x in [-1.333, 1.333], y in [-1, 1], y down.
        private readonly record struct Shape(int Kind, Vector2 A, Vector2 B, Vector2 C, float Ra, float Rb);

        public Painter(CardDef def, uint hash)
        {
            _def = def;
            _rng = new Random(unchecked((int)hash));
            _seed = hash % 977;
            (_deep, _main, _lit) = def.Faction switch
            {
                Faction.Cinderborn => (V(28, 8, 14), V(190, 62, 30), V(255, 190, 90)),
                Faction.Tidecallers => (V(5, 14, 34), V(28, 100, 150), V(150, 235, 245)),
                Faction.Thornwild => (V(6, 20, 14), V(48, 112, 62), V(200, 245, 130)),
                Faction.Gravesong => (V(14, 8, 24), V(88, 52, 128), V(200, 170, 255)),
                Faction.Sunforged => (V(46, 28, 26), V(206, 150, 66), V(255, 240, 185)),
                Faction.Riftborn => (V(10, 4, 22), V(128, 34, 130), V(90, 245, 225)),
                _ => (V(14, 18, 26), V(96, 110, 128), V(220, 225, 235)),
            };
            Compose();
        }

        private static Vector3 V(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);
        private float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        private void Ball(List<Shape> to, float x, float y, float r) => to.Add(new(0, new(x, y), default, default, r, r));
        private void Limb(List<Shape> to, float x0, float y0, float x1, float y1, float r0, float r1) => to.Add(new(1, new(x0, y0), new(x1, y1), default, r0, r1));
        private void Tri(List<Shape> to, float x0, float y0, float x1, float y1, float x2, float y2) => to.Add(new(2, new(x0, y0), new(x1, y1), new(x2, y2), 0, 0));
        private void Eye(float x, float y, float r = 0.035f) { Ball(_glow, x, y, r); Eyes.Add(new Vector2(x, y)); }
        private void EyePair(float y, float gap, float r = 0.03f) { Eye(-gap, y, r); Eye(gap, y, r); }

        private void Curve(List<Shape> to, Vector2 a, Vector2 b, Vector2 c, float r0, float r1, int steps = 10)
        {
            var prev = a;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1 - t;
                var p = a * (u * u) + b * (2 * u * t) + c * (t * t);
                Limb(to, prev.X, prev.Y, p.X, p.Y, MathHelper.Lerp(r0, r1, (i - 1f) / steps), MathHelper.Lerp(r0, r1, t));
                prev = p;
            }
        }

        private void Compose()
        {
            if (_def.Type is CardType.Spell or CardType.Reaction) { Spell(); return; }
            if (_def.Type == CardType.Relic) { Relic(); return; }
            if (_def.Type == CardType.Location) { Place(); return; }
            switch (_def.Subtype)
            {
                case "Drake" or "Wyrm" or "Bird" or "Gryphon" or "Seraph" or "Phoenix": Winged(); break;
                case "Serpent" or "Leviathan" or "Fish": Serpent(); break;
                case "Hound" or "Beast" or "Riftling": Beast(); break;
                case "Insect" or "Spider": Crawler(); break;
                case "Plant" or "Treant": Tree(); break;
                case "Eye" or "Horror" or "Spirit" or "Queen": Horror(); break;
                case "Golem" or "Giant" or "Titan" or "Construct": Giant(); break;
                default: Humanoid(); break;
            }
        }

        private void Winged()
        {
            bool feathers = _def.Subtype is "Bird" or "Gryphon" or "Seraph" or "Phoenix";
            float lift = R(-0.15f, 0.15f);
            for (int s = -1; s <= 1; s += 2)
            {
                var shoulder = new Vector2(s * 0.14f, -0.05f);
                var elbow = new Vector2(s * 0.62f, -0.55f + lift);
                var tip = new Vector2(s * R(1.02f, 1.18f), -0.36f + lift);
                Curve(_body, shoulder, new(s * 0.3f, -0.55f), elbow, 0.08f, 0.045f);
                Curve(_body, elbow, new(s * 0.95f, -0.68f + lift), tip, 0.045f, 0.012f);
                for (int i = 0; i < 5; i++)
                {
                    float k = i / 4f;
                    var end = new Vector2(MathHelper.Lerp(tip.X, s * 0.3f, k), MathHelper.Lerp(tip.Y + 0.32f, 0.3f, k));
                    if (feathers) Limb(_body, MathHelper.Lerp(elbow.X, shoulder.X, k), MathHelper.Lerp(elbow.Y, shoulder.Y, k), end.X, end.Y, 0.075f, 0.01f);
                    else
                    {
                        var root = i == 0 ? tip : elbow;
                        Tri(_body, root.X, root.Y, end.X, end.Y, MathHelper.Lerp(elbow.X, shoulder.X, k), MathHelper.Lerp(elbow.Y, shoulder.Y, k) + 0.02f);
                        Limb(_accent, elbow.X, elbow.Y, end.X, end.Y, 0.014f, 0.003f);
                    }
                }
            }
            Limb(_body, 0, -0.12f, 0.02f, 0.28f, 0.2f, 0.13f);
            Curve(_body, new(0.02f, 0.28f), new(0.05f, 0.75f), new(-0.55f, 0.62f), 0.12f, 0.012f, 14);
            Curve(_body, new(0, -0.14f), new(0.14f, -0.42f), new(0.02f, -0.54f), 0.11f, 0.085f);
            Ball(_body, 0.02f, -0.56f, 0.13f);
            Limb(_body, 0.02f, -0.54f, 0.02f, -0.38f, 0.08f, 0.035f);
            if (_def.Subtype is "Seraph") { Ball(_glow, 0.02f, -0.75f, 0.03f); for (int i = 0; i < 12; i++) Ball(_accent, 0.02f + MathF.Cos(i * 0.524f) * 0.21f, -0.66f + MathF.Sin(i * 0.524f) * 0.06f, 0.018f); }
            else { Tri(_accent, -0.07f, -0.64f, -0.27f, -0.86f, -0.02f, -0.68f); Tri(_accent, 0.11f, -0.64f, 0.31f, -0.86f, 0.06f, -0.68f); }
            EyePair(-0.57f, 0.05f, 0.022f);
            for (int i = -1; i <= 1; i += 2) Limb(_body, i * 0.1f, 0.2f, i * 0.2f, 0.46f, 0.07f, 0.02f);
        }

        private void Serpent()
        {
            float dir = _rng.Next(2) == 0 ? 1 : -1;
            var neck = new Vector2(dir * -0.1f, -0.38f);
            Curve(_body, new(dir * 1.3f, 0.7f), new(dir * 0.6f, -0.1f), new(dir * 0.3f, 0.5f), 0.05f, 0.14f, 14);
            Curve(_body, new(dir * 0.3f, 0.5f), new(dir * -0.1f, 1.0f), new(dir * -0.45f, 0.3f), 0.14f, 0.17f, 14);
            Curve(_body, new(dir * -0.45f, 0.3f), new(dir * -0.65f, -0.2f), neck, 0.17f, 0.15f, 14);
            Ball(_body, neck.X, neck.Y, 0.2f);
            Limb(_body, neck.X, neck.Y, neck.X + dir * 0.34f, neck.Y + 0.08f, 0.14f, 0.06f);
            Limb(_body, neck.X, neck.Y + 0.12f, neck.X + dir * 0.28f, neck.Y + 0.24f, 0.07f, 0.03f);
            for (int i = 0; i < 6; i++)
            {
                float x = neck.X - dir * (0.05f + i * 0.09f), y = neck.Y - 0.16f + i * i * 0.014f;
                Tri(_accent, x, y + 0.08f, x - dir * 0.18f, y - 0.14f, x - dir * 0.1f, y + 0.1f);
            }
            Eye(neck.X + dir * 0.09f, neck.Y - 0.03f, 0.038f);
            for (int i = 0; i < 4; i++) Tri(_glow, neck.X + dir * (0.1f + i * 0.055f), neck.Y + 0.13f, neck.X + dir * (0.13f + i * 0.055f), neck.Y + 0.19f, neck.X + dir * (0.15f + i * 0.055f), neck.Y + 0.14f);
        }

        private void Beast()
        {
            float hump = R(-0.08f, 0.1f);
            Limb(_body, -0.4f, 0.12f - hump, 0.34f, 0.22f, 0.32f, 0.24f);
            for (int i = 0; i < 4; i++)
            {
                float x = new[] { -0.55f, -0.24f, 0.22f, 0.48f }[i];
                var knee = new Vector2(x + R(-0.1f, 0.1f), 0.5f);
                Limb(_body, x, 0.2f, knee.X, knee.Y, 0.13f, 0.08f);
                Limb(_body, knee.X, knee.Y, knee.X + R(-0.08f, 0.02f), 0.8f, 0.08f, 0.055f);
            }
            Curve(_body, new(0.4f, 0.14f), new(0.95f, -0.1f), new(1.0f, 0.35f), 0.11f, 0.02f);
            Ball(_body, -0.56f, -0.2f, 0.23f);
            Limb(_body, -0.56f, -0.16f, -0.88f, -0.02f, 0.15f, 0.08f);
            Tri(_body, -0.56f, -0.36f, -0.42f, -0.7f, -0.36f, -0.28f);
            Tri(_body, -0.72f, -0.36f, -0.78f, -0.68f, -0.56f, -0.38f);
            for (int i = 0; i < 7; i++) { float x = -0.38f + i * 0.12f; Tri(_accent, x - 0.06f, -0.12f - hump * (1 - i / 7f), x + R(0, 0.1f), -0.4f - R(0, 0.16f) + i * 0.02f, x + 0.08f, -0.08f); }
            Eye(-0.66f, -0.21f, 0.035f);
            Limb(_glow, -0.88f, 0.05f, -0.68f, 0.06f, 0.008f, 0.008f);
        }

        private void Crawler()
        {
            for (int i = 0; i < 4; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    var root = new Vector2(s * 0.12f, -0.05f + i * 0.08f);
                    var knee = new Vector2(s * R(0.55f, 0.8f), -0.55f + i * 0.28f);
                    var foot = new Vector2(s * R(0.85f, 1.15f), -0.05f + i * 0.27f);
                    Limb(_body, root.X, root.Y, knee.X, knee.Y, 0.055f, 0.035f);
                    Limb(_body, knee.X, knee.Y, foot.X, foot.Y, 0.035f, 0.008f);
                }
            Ball(_body, 0, 0.28f, 0.34f);
            Ball(_body, 0, -0.1f, 0.2f);
            for (int s = -1; s <= 1; s += 2) Curve(_accent, new(s * 0.08f, -0.24f), new(s * 0.28f, -0.5f), new(s * 0.04f, -0.56f), 0.045f, 0.008f);
            EyePair(-0.15f, 0.07f); EyePair(-0.04f, 0.11f, 0.018f);
            Tri(_accent, -0.1f, 0.12f, 0.1f, 0.12f, 0, 0.42f);
        }

        private void Tree()
        {
            Limb(_body, 0, 0.85f, R(-0.08f, 0.08f), -0.1f, 0.26f, 0.15f);
            for (int s = -1; s <= 1; s += 2)
            {
                Curve(_body, new(s * 0.1f, 0.6f), new(s * 0.3f, 0.8f), new(s * R(0.6f, 0.9f), 0.9f), 0.12f, 0.03f);
                var hand = new Vector2(s * R(0.7f, 1.0f), R(-0.3f, 0.25f));
                Curve(_body, new(s * 0.08f, 0.1f), new(s * 0.55f, -0.3f), hand, 0.12f, 0.035f);
                for (int i = 0; i < 3; i++) Limb(_body, hand.X, hand.Y, hand.X + s * R(0.02f, 0.2f), hand.Y + R(-0.2f, 0.2f), 0.028f, 0.006f);
            }
            for (int i = 0; i < 11; i++)
            {
                float a = MathHelper.Pi + i / 10f * MathHelper.Pi;
                var end = new Vector2(MathF.Cos(a) * R(0.45f, 0.75f), -0.22f + MathF.Sin(a) * R(0.4f, 0.65f));
                Curve(_body, new(0, -0.1f), new(end.X * 0.3f, end.Y), end, 0.07f, 0.012f);
                for (int j = 0; j < 3; j++) Ball(_accent, end.X + R(-0.13f, 0.13f), end.Y + R(-0.11f, 0.11f), R(0.04f, 0.095f));
            }
            EyePair(0.14f, 0.075f);
        }

        private void Horror()
        {
            int arms = 7 + _rng.Next(4);
            for (int i = 0; i < arms; i++)
            {
                float a = -0.4f + (MathHelper.Pi + 0.8f) * i / (arms - 1);
                var end = new Vector2(MathF.Cos(a) * R(0.65f, 1.15f), 0.05f + MathF.Sin(a) * R(0.45f, 0.85f));
                var bend = new Vector2(end.X * R(0.3f, 0.9f), end.Y * R(-0.3f, 0.5f));
                Curve(_body, new(end.X * 0.15f, 0), bend, end, 0.11f, 0.008f, 14);
            }
            float rad = _def.Subtype == "Queen" ? 0.24f : 0.36f;
            Ball(_body, 0, -0.12f, rad);
            if (_def.Subtype == "Queen")
            {
                Limb(_body, 0, -0.05f, 0, 0.55f, 0.16f, 0.3f);
                for (int i = -2; i <= 2; i++) Tri(_accent, i * 0.11f - 0.05f, -0.3f, i * 0.2f, -0.82f + MathF.Abs(i) * 0.1f, i * 0.11f + 0.05f, -0.3f);
                EyePair(-0.15f, 0.08f); Eye(0, -0.27f, 0.028f);
            }
            else
            {
                Eye(0, -0.14f, 0.13f);
                for (int i = 0; i < 6; i++) Eye(R(-0.3f, 0.3f), -0.12f + R(0.12f, 0.24f) * (i % 2 == 0 ? 1 : -1), R(0.018f, 0.035f));
            }
        }

        private void Giant()
        {
            Limb(_body, 0, -0.2f, 0, 0.3f, 0.4f, 0.24f);
            Ball(_body, 0, -0.62f, 0.17f);
            for (int s = -1; s <= 1; s += 2)
            {
                Ball(_body, s * 0.46f, -0.3f, 0.23f);
                var fist = new Vector2(s * R(0.7f, 0.95f), R(0.25f, 0.55f));
                Limb(_body, s * 0.5f, -0.25f, fist.X, fist.Y, 0.13f, 0.17f);
                Ball(_body, fist.X, fist.Y, 0.2f);
                Limb(_body, s * 0.18f, 0.35f, s * 0.3f, 0.92f, 0.17f, 0.2f);
                Tri(_accent, s * 0.3f, -0.46f, s * R(0.5f, 0.75f), -0.85f, s * 0.6f, -0.44f);
            }
            for (int i = 0; i < 6; i++)
            {
                var a = new Vector2(R(-0.25f, 0.25f), R(-0.3f, 0.2f));
                Limb(_glow, 0, -0.1f, a.X, a.Y, 0.009f, 0.004f);
            }
            Ball(_glow, 0, -0.1f, 0.085f);
            EyePair(-0.63f, 0.065f);
        }

        private void Humanoid()
        {
            string sub = _def.Subtype;
            float side = _rng.Next(2) == 0 ? 1 : -1;
            // Cloak and body.
            Tri(_body, 0, -0.45f, -R(0.5f, 0.7f), 0.95f, R(0.5f, 0.7f), 0.95f);
            Limb(_body, 0, -0.34f, 0, 0.5f, 0.21f, 0.28f);
            Ball(_body, 0, -0.56f, 0.17f);
            for (int s = -1; s <= 1; s += 2) Ball(_accent, s * 0.25f, -0.3f, 0.105f);
            Limb(_body, side * 0.22f, -0.28f, side * 0.56f, 0.02f, 0.085f, 0.06f);
            Limb(_body, -side * 0.22f, -0.28f, -side * 0.44f, 0.16f, 0.085f, 0.06f);
            bool caster = sub is "Mage" or "Shaman" or "Seer" or "Necromancer" or "Cleric" or "Acolyte" or "Scholar" or "Cultist" or "Herald" or "Tideweaver" or "Pyromancer" or "Lich" or "Dryad" or "Druid" or "Grovemother";
            if (caster)
            {
                Limb(_accent, side * 0.66f, -0.66f, side * 0.5f, 0.85f, 0.024f, 0.024f);
                Ball(_glow, side * 0.67f, -0.73f, 0.09f);
                for (int i = 0; i < 6; i++) Ball(_glow, side * 0.67f + MathF.Cos(i * 1.047f) * 0.19f, -0.73f + MathF.Sin(i * 1.047f) * 0.19f, 0.014f);
                Tri(_body, -0.2f, -0.5f, 0, -0.9f, 0.2f, -0.5f);
            }
            else if (sub is "Hunter" or "Scout")
            {
                Curve(_accent, new(side * 0.5f, -0.6f), new(side * 0.95f, 0), new(side * 0.5f, 0.6f), 0.025f, 0.025f);
                Limb(_glow, side * 0.5f, -0.58f, side * 0.5f, 0.58f, 0.004f, 0.004f);
            }
            else
            {
                Limb(_accent, side * 0.56f, 0.02f, side * R(0.75f, 0.95f), -0.82f, 0.045f, 0.012f);
                Limb(_accent, side * 0.45f, -0.08f, side * 0.72f, 0.02f, 0.025f, 0.025f);
                if (sub is "Knight" or "Paragon" or "Sentinel" or "Captain" or "Squire" or "Dwarf" or "Zealot" or "Rebel")
                {
                    Ball(_accent, -side * 0.5f, 0.12f, 0.24f);
                    Tri(_accent, -side * 0.72f, 0.18f, -side * 0.5f, 0.55f, -side * 0.28f, 0.18f);
                    Ball(_glow, -side * 0.5f, 0.12f, 0.055f);
                }
            }
            if (sub is "Paragon" or "Warlord" or "Lich" or "Grovemother")
                for (int i = -2; i <= 2; i++) Tri(_accent, i * 0.07f - 0.035f, -0.68f, i * 0.13f, -0.95f + MathF.Abs(i) * 0.05f, i * 0.07f + 0.035f, -0.68f);
            EyePair(-0.57f, 0.058f, 0.022f);
        }

        private void Spell()
        {
            // Each faction's magic has its own gesture.
            switch (_def.Faction)
            {
                case Faction.Cinderborn:
                    for (int i = 0; i < 7; i++)
                    {
                        var head = i == 0 ? new Vector2(-0.1f, 0.15f) : new Vector2(R(-1.1f, 1.1f), R(-0.6f, 0.6f));
                        float len = i == 0 ? 1.2f : R(0.3f, 0.7f);
                        Limb(_glow, head.X, head.Y, head.X + len * 0.75f, head.Y - len * 0.65f, i == 0 ? 0.17f : 0.045f, 0.004f);
                        Ball(_accent, head.X, head.Y, i == 0 ? 0.27f : 0.07f);
                    }
                    break;
                case Faction.Tidecallers:
                    for (int i = 0; i < 4; i++)
                        Curve(i % 2 == 0 ? _accent : _glow, new(-1.35f, 0.3f + i * 0.17f), new(R(-0.2f, 0.4f), -1.1f + i * 0.3f), new(0.25f + i * 0.12f, 0.05f + i * 0.14f), 0.09f - i * 0.015f, 0.02f, 16);
                    for (int i = 0; i < 16; i++) Ball(_glow, R(-0.6f, 1.1f), R(-0.7f, 0.4f), R(0.012f, 0.04f));
                    break;
                case Faction.Thornwild:
                    for (int i = 0; i < 6; i++)
                    {
                        var end = new Vector2(R(-1.1f, 1.1f), R(-0.8f, 0.2f));
                        Curve(_body, new(R(-0.3f, 0.3f), 1.1f), new(-end.X * 0.6f, R(-0.1f, 0.6f)), end, 0.1f, 0.012f, 16);
                        for (int j = 0; j < 3; j++) Ball(_accent, end.X + R(-0.12f, 0.12f), end.Y + R(-0.1f, 0.1f), R(0.035f, 0.075f));
                    }
                    Ball(_glow, 0, -0.1f, 0.14f);
                    break;
                case Faction.Sunforged:
                    Ball(_glow, 0, -0.2f, 0.28f);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * MathF.Tau / 14, len = i % 2 == 0 ? 1.1f : 0.7f;
                        Limb(_accent, MathF.Cos(a) * 0.4f, -0.2f + MathF.Sin(a) * 0.4f, MathF.Cos(a) * len, -0.2f + MathF.Sin(a) * len, 0.045f, 0.003f);
                    }
                    break;
                case Faction.Gravesong:
                    for (int i = 0; i < 5; i++)
                    {
                        var p = new Vector2(i == 0 ? 0 : R(-1.0f, 1.0f), i == 0 ? -0.2f : R(-0.65f, 0.35f));
                        float r = i == 0 ? 0.3f : R(0.09f, 0.15f);
                        Ball(_body, p.X, p.Y, r);
                        Limb(_body, p.X, p.Y + r * 0.4f, p.X, p.Y + r * 1.15f, r * 0.55f, r * 0.45f);
                        Curve(_accent, p + new Vector2(0, r), p + new Vector2(R(-0.4f, 0.4f), r * 2.4f), p + new Vector2(R(-0.5f, 0.5f), r * 3.6f), r * 0.4f, 0.004f);
                        Eye(p.X - r * 0.36f, p.Y, r * 0.2f); Eye(p.X + r * 0.36f, p.Y, r * 0.2f);
                    }
                    break;
                default:
                    // A tear in the sky.
                    var prev = new Vector2(R(-0.3f, 0.3f), -1.1f);
                    for (int i = 1; i <= 8; i++)
                    {
                        var next = new Vector2(R(-0.3f, 0.3f), -1.1f + i * 0.275f);
                        float w = 0.11f * MathF.Sin(i / 8.5f * MathHelper.Pi);
                        Limb(_glow, prev.X, prev.Y, next.X, next.Y, w, w * 0.8f);
                        if (i is > 1 and < 8) Curve(_accent, next, next + new Vector2(R(-0.5f, 0.5f), R(-0.2f, 0.2f)), next + new Vector2(R(-1f, 1f), R(-0.3f, 0.3f)), 0.02f, 0.002f);
                        prev = next;
                    }
                    break;
            }
        }

        private void Relic()
        {
            float y = -0.05f;
            Tri(_body, -0.55f, 0.85f, 0, 0.3f, 0.55f, 0.85f);
            Limb(_body, -0.34f, 0.85f, 0.34f, 0.85f, 0.08f, 0.08f);
            for (int i = 0; i < 28; i++) Ball(_accent, MathF.Cos(i * MathF.Tau / 28) * 0.55f, y - 0.1f + MathF.Sin(i * MathF.Tau / 28) * 0.55f, i % 7 == 0 ? 0.055f : 0.02f);
            int kind = _rng.Next(3);
            if (kind == 0) { Tri(_glow, -0.24f, y, 0, y - 0.55f, 0.24f, y); Tri(_glow, -0.24f, y, 0, y + 0.3f, 0.24f, y); }
            else if (kind == 1) { Ball(_glow, 0, y - 0.1f, 0.24f); Curve(_body, new(-0.45f, y - 0.3f), new(-0.4f, y + 0.3f), new(0, y + 0.34f), 0.05f, 0.08f); Curve(_body, new(0.45f, y - 0.3f), new(0.4f, y + 0.3f), new(0, y + 0.34f), 0.05f, 0.08f); }
            else
            {
                Limb(_body, -0.24f, y - 0.4f, 0.24f, y - 0.4f, 0.07f, 0.07f); Limb(_body, -0.24f, y + 0.22f, 0.24f, y + 0.22f, 0.07f, 0.07f);
                Limb(_glow, 0, y - 0.28f, 0, y + 0.1f, 0.13f, 0.13f);
                for (int s = -1; s <= 1; s += 2) Limb(_body, s * 0.22f, y - 0.4f, s * 0.22f, y + 0.22f, 0.025f, 0.025f);
            }
        }

        private void Place()
        {
            Tri(_body, -1.4f, 1.1f, -0.2f, 0.35f, 1.0f, 1.1f);
            Tri(_body, -0.4f, 1.1f, 0.7f, 0.45f, 1.5f, 1.1f);
            int towers = 4 + _rng.Next(3);
            for (int i = 0; i < towers; i++)
            {
                float x = -0.7f + i * 1.4f / (towers - 1) + R(-0.05f, 0.05f);
                float top = R(-0.35f, 0.15f) - (i == towers / 2 ? 0.35f : 0);
                float w = R(0.07f, 0.12f);
                Limb(_body, x, 0.7f, x, top, w * 1.15f, w);
                Tri(_accent, x - w * 1.35f, top - 0.02f, x, top - R(0.22f, 0.4f), x + w * 1.35f, top - 0.02f);
                for (float wy = top + 0.16f; wy < 0.45f; wy += 0.2f) Limb(_glow, x, wy, x, wy + 0.045f, 0.018f, 0.018f);
            }
            Ball(_glow, 0, -0.82f, 0.075f);
        }

        // ------------------------------------------------------------ rasterizing

        private static float Distance(in Shape s, Vector2 p)
        {
            if (s.Kind == 0) return Vector2.Distance(p, s.A) - s.Ra;
            if (s.Kind == 1)
            {
                var ab = s.B - s.A;
                float len = ab.LengthSquared();
                float t = len > 0 ? Math.Clamp(Vector2.Dot(p - s.A, ab) / len, 0, 1) : 0;
                return Vector2.Distance(p, s.A + ab * t) - MathHelper.Lerp(s.Ra, s.Rb, t);
            }
            float Edge(Vector2 a, Vector2 b, out float side)
            {
                var e = b - a; var w = p - a;
                side = e.X * w.Y - e.Y * w.X;
                float t = Math.Clamp(Vector2.Dot(w, e) / Math.Max(1e-6f, e.LengthSquared()), 0, 1);
                return Vector2.Distance(p, a + e * t);
            }
            float d0 = Edge(s.A, s.B, out var c0), d1 = Edge(s.B, s.C, out var c1), d2 = Edge(s.C, s.A, out var c2);
            float m = MathF.Min(d0, MathF.Min(d1, d2));
            bool inside = (c0 >= 0 && c1 >= 0 && c2 >= 0) || (c0 <= 0 && c1 <= 0 && c2 <= 0);
            return inside ? -m : m;
        }

        private static float[] Field(List<Shape> shapes)
        {
            var field = new float[W * H];
            Array.Fill(field, 10f);
            const float reach = 0.3f;
            foreach (var s in shapes)
            {
                // Only visit pixels near the shape.
                var min = s.A; var max = s.A;
                if (s.Kind > 0) { min = Vector2.Min(min, s.B); max = Vector2.Max(max, s.B); }
                if (s.Kind == 2) { min = Vector2.Min(min, s.C); max = Vector2.Max(max, s.C); }
                float pad = MathF.Max(s.Ra, s.Rb) + reach;
                int x0 = Math.Max(0, (int)((min.X - pad + 1.3333f) * H / 2)), x1 = Math.Min(W - 1, (int)((max.X + pad + 1.3333f) * H / 2) + 1);
                int y0 = Math.Max(0, (int)((min.Y - pad + 1) * H / 2)), y1 = Math.Min(H - 1, (int)((max.Y + pad + 1) * H / 2) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Distance(s, Point(x, y));
                        ref float cell = ref field[y * W + x];
                        // Smooth union so joints blend like flesh or stone.
                        float h = Math.Clamp(0.5f + 0.5f * (cell - d) / 0.06f, 0, 1);
                        cell = MathHelper.Lerp(cell, d, h) - 0.06f * h * (1 - h);
                    }
            }
            return field;
        }

        private static Vector2 Point(int x, int y) => new((x + 0.5f) * 2f / H - 1.3333f, (y + 0.5f) * 2f / H - 1);

        private float Noise(float x, float y)
        {
            static float Hash(int x, int y) { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xFFFF) / 65535f; }
            int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            return MathHelper.Lerp(MathHelper.Lerp(Hash(xi, yi), Hash(xi + 1, yi), fx), MathHelper.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), fx), fy);
        }

        private float Fbm(float x, float y)
        {
            float sum = 0, amp = 0.5f;
            for (int i = 0; i < 5; i++) { sum += amp * Noise(x + _seed, y - _seed); x *= 2.03f; y *= 2.03f; amp *= 0.5f; }
            return sum;
        }

        private static Color ToColor(Vector3 c, float alpha = 1)
        {
            c = Vector3.Clamp(c, Vector3.Zero, Vector3.One) * alpha;
            return new Color(c.X, c.Y, c.Z, alpha);
        }

        public Color[] Back()
        {
            var px = new Color[W * H];
            var moon = new Vector2(R(-0.8f, 0.8f), R(-0.65f, -0.2f));
            float moonR = R(0.2f, 0.38f);
            var light = new Vector2(R(-0.3f, 0.3f), R(-0.25f, 0.15f));
            float r1 = R(0, 9), r2 = R(0, 9);
            var shards = Enumerable.Range(0, 7).Select(_ => (p: moon + new Vector2(R(-0.8f, 0.8f), R(-0.4f, 0.5f)), s: R(0.015f, 0.06f), a: R(0, 6))).ToArray();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = Point(x, y);
                    var col = Vector3.Lerp(_deep, _main * 0.62f, Math.Clamp((p.Y + 1) * 0.55f, 0, 1));
                    // Domain-warped clouds, lit from behind the subject.
                    float wx = Fbm(p.X * 1.4f, p.Y * 1.4f), wy = Fbm(p.X * 1.4f + 5.2f, p.Y * 1.4f + 1.3f);
                    float cloud = Fbm(p.X * 1.6f + wx * 2.2f, p.Y * 2.4f + wy * 2.2f);
                    float glow = MathF.Exp(-Vector2.DistanceSquared(p, light) * 1.5f);
                    col = Vector3.Lerp(col, _main, Math.Clamp((cloud - 0.35f) * 2.0f, 0, 1) * 0.85f);
                    col += _lit * (glow * (0.32f + cloud * 0.4f) + MathF.Pow(cloud, 5) * 1.4f);
                    // Stars and the broken moon.
                    if (p.Y < 0.1f && Noise(x * 0.9f, y * 0.9f) > 0.93f) col += new Vector3(0.45f) * (0.6f - cloud);
                    float md = Vector2.Distance(p, moon) - moonR;
                    if (md < 0.012f)
                    {
                        float n = Fbm(p.X * 7, p.Y * 7);
                        var surface = Vector3.Lerp(_deep + new Vector3(0.28f), new Vector3(0.93f, 0.9f, 0.86f), n);
                        var local = (p - moon) / moonR;
                        surface *= 0.55f + 0.55f * Math.Clamp(0.5f - local.X * 0.5f - local.Y * 0.3f, 0, 1);
                        if (MathF.Abs(Fbm(p.X * 3.1f + 3, p.Y * 3.1f) - 0.5f) < 0.022f) surface = _lit * 1.2f;
                        col = Vector3.Lerp(col, surface, Math.Clamp(-md / 0.012f + 0.5f, 0, 1) * (1 - Math.Clamp(cloud - 0.45f, 0, 0.5f)));
                    }
                    col += _lit * MathF.Exp(-Math.Max(0, md) * 9) * 0.16f;
                    foreach (var s in shards)
                    {
                        var q = p - s.p;
                        float ca = MathF.Cos(s.a), sa = MathF.Sin(s.a);
                        float dia = MathF.Abs(q.X * ca - q.Y * sa) * 2.2f + MathF.Abs(q.X * sa + q.Y * ca);
                        if (dia < s.s * 1.8f) col = Vector3.Lerp(_deep, _lit, q.X < 0 ? 0.65f : 0.2f);
                    }
                    // Three receding ridges with haze between them.
                    for (int layer = 0; layer < 3; layer++)
                    {
                        float ridge = 0.28f + layer * 0.22f + (Fbm(p.X * (1.3f + layer) + r1 * layer, r2 + layer * 3) - 0.5f) * (0.9f - layer * 0.2f);
                        if (p.Y > ridge)
                        {
                            var rock = Vector3.Lerp(_main * 0.45f, _deep * 0.55f, layer / 2f);
                            rock *= 0.75f + 0.5f * Fbm(p.X * 8, p.Y * 8);
                            rock += _lit * MathF.Exp(-(p.Y - ridge) * 30) * (0.28f - layer * 0.07f);
                            col = rock;
                        }
                    }
                    col *= 1 - 0.28f * Math.Clamp(p.LengthSquared() * 0.45f - 0.2f, 0, 1);
                    px[y * W + x] = ToColor(col);
                }
            return px;
        }

        public Color[] Subject()
        {
            var body = Field(_body);
            var accent = Field(_accent);
            var glow = Field(_glow);
            var px = new Color[W * H];
            bool magic = _def.Type is CardType.Spell or CardType.Reaction;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    var p = Point(x, y);
                    Vector3 col = default;
                    float alpha = 0;
                    // Aura of light around everything that glows.
                    float halo = MathF.Exp(-Math.Max(0, glow[i]) * 16) * 0.75f;
                    float outline = MathF.Exp(-Math.Max(0, MathF.Min(body[i], accent[i])) * 22) * 0.3f;
                    if (halo + outline > 0.01f) { col = _lit; alpha = Math.Clamp(halo + outline, 0, 0.85f); }

                    void Layer(float[] f, Vector3 baseColor, float rimPower)
                    {
                        float d = f[i];
                        float cover = Math.Clamp(0.5f - d * H / 2f, 0, 1);
                        if (cover <= 0) return;
                        // The field gradient serves as a surface normal for rim and key light.
                        var n = new Vector2(f[y * W + Math.Min(W - 1, x + 1)] - f[y * W + Math.Max(0, x - 1)],
                                            f[Math.Min(H - 1, y + 1) * W + x] - f[Math.Max(0, y - 1) * W + x]);
                        if (n.LengthSquared() > 1e-9f) n.Normalize();
                        float depth = Math.Clamp(-d / 0.1f, 0, 1);
                        float key = Math.Clamp(-(n.X * 0.6f + n.Y * 0.8f), 0, 1) * (1 - depth * 0.7f);
                        float rim = MathF.Pow(1 - depth, 3) * rimPower;
                        float grain = Fbm(p.X * 9, p.Y * 9);
                        var c = baseColor * (0.6f + 0.75f * grain) + _main * key * 0.55f + _lit * (rim * (0.35f + 0.65f * key));
                        c *= 1 - 0.35f * Math.Clamp(p.Y * 0.8f, 0, 1);
                        col = Vector3.Lerp(col, c, cover);
                        alpha = MathHelper.Lerp(alpha, 1, cover);
                    }

                    Layer(body, magic ? _main * 0.8f : Vector3.Lerp(_deep, _main, 0.22f), 0.9f);
                    Layer(accent, Vector3.Lerp(_main, _lit, magic ? 0.45f : 0.12f), 1.0f);
                    float g = Math.Clamp(0.5f - glow[i] * H / 2f, 0, 1);
                    if (g > 0)
                    {
                        col = Vector3.Lerp(col, Vector3.Lerp(_lit, Vector3.One, Math.Clamp(-glow[i] * 22, 0, 1)), g);
                        alpha = MathHelper.Lerp(alpha, 1, g);
                    }
                    px[i] = ToColor(col, alpha);
                }
            return px;
        }

        public Color[] Front()
        {
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = Point(x, y);
                    // Tiles horizontally so the mist can scroll forever.
                    float a = x / (float)W * MathF.Tau;
                    float n = Fbm(MathF.Cos(a) * 1.6f + p.Y * 2, MathF.Sin(a) * 1.6f + p.Y * 3.5f);
                    float mist = Math.Clamp((p.Y - 0.35f) * 1.4f, 0, 1) * Math.Clamp((n - 0.3f) * 2.4f, 0, 1) * 0.7f;
                    px[y * W + x] = ToColor(Vector3.Lerp(_main, _lit, n * 0.6f), mist);
                }
            return px;
        }
    }
}
