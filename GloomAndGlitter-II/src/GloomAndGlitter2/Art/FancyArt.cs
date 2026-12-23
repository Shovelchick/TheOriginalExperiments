using GloomAndGlitter2.Core;
using GloomAndGlitter2.Entities;
using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Art;

/// <summary>
/// The painted art: sprite sheets cut into frames, regraded into new monsters, villains and
/// places, and posed with procedural motion.
/// </summary>
internal sealed class FancyArt : IDisposable
{
    private const int TilePixels = 64;
    private readonly List<Texture2D> _textures = new();
    private readonly Texture2D[] _lux, _props, _fog;
    private readonly Texture2D[] _enemyRest, _enemyMove;
    private readonly Texture2D _attack, _hemlock;
    private readonly Dictionary<string, Texture2D> _backdrops = new();
    private readonly Dictionary<string, Texture2D> _tiles = new();
    private readonly Dictionary<string, Texture2D> _bosses = new();
    private readonly Canvas[] _materials;
    private readonly GraphicsDevice _device;

    private static readonly string[] BossSheet =
        ["vesper", "morrowgrave", "warden", "marrow", "blackfang", "selenne", "hollowmere", "vauclair", "vauclair_enraged"];

    internal enum Prop { Torch, Mirror, OpenChest, Chest, Door, Hemlock, Coin, Heart, Glint }

    internal FancyArt(GraphicsDevice device)
    {
        _device = device;
        try
        {
            _materials = LoadSheet("materials", 4, 4, trim: false);
            var paintings = LoadSheet("backgrounds", 2, 2, trim: false);
            foreach (var area in WorldData.Areas)
            {
                var light = ColorUtil.Lerp(area.Grade, Color.White, 0.25f);
                var shadow = ColorUtil.Mul(area.Stone, 0.16f);
                _backdrops[area.Id] = Upload(Regrade(paintings[area.Backdrop], shadow, light, area.Id == "citadel" ? 0.92f : 0.62f));
            }

            var actors = LoadSheet("characters", 4, 4, trim: true);
            var motion = LoadSheet("enemy-motion", 4, 4, trim: true).Skip(4).Take(10).ToArray();
            _attack = Upload(actors[3].Clone());
            var rest = new List<Canvas>();
            var move = new List<Canvas>();
            for (int i = 0; i < 10; i++)
            {
                rest.Add(actors[4 + i]);
                move.Add(motion[i]);
            }
            // The newcomers are regrades of the old guard.
            (EnemyKind from, Color shadow, Color light)[] newcomers =
            [
                (EnemyKind.Skeleton, new Color(92, 74, 56), new Color(255, 238, 206)), // Mannequin
                (EnemyKind.Bat, new Color(64, 50, 34), new Color(240, 214, 160)),      // Moth
                (EnemyKind.Imp, new Color(20, 26, 60), new Color(226, 244, 255)),      // Paparazzo
            ];
            foreach (var (from, shadow, light) in newcomers)
            {
                rest.Add(Regrade(actors[4 + (int)from], shadow, light, 0.9f));
                move.Add(Regrade(motion[(int)from], shadow, light, 0.9f));
            }

            Rectangle[] luxFrames =
            [
                new(0, 0, 384, 451), new(393, 0, 307, 451), new(730, 0, 425, 451), new(1160, 0, 376, 451),
                new(75, 454, 219, 570), new(375, 454, 315, 570), new(698, 454, 427, 570), new(1134, 454, 402, 570),
            ];
            var lux = LoadSheet("lux", 4, 2, trim: true, luxFrames);
            var villains = LoadSheet("bosses", 3, 3, trim: true);
            foreach (var def in BossDefs.All.Values)
            {
                var source = def.Sprite switch
                {
                    "vesper" => actors[7],
                    "lux" => lux[4],
                    _ => villains[Array.IndexOf(BossSheet, def.Sprite)],
                };
                _bosses[def.Id] = Upload(Regrade(source, def.Shadow, def.Light, 0.82f));
                if (def.Id == "beigelux") _bosses["beigelux_attack"] = Upload(Regrade(lux[6], def.Shadow, def.Light, 0.82f));
                // The Baroness sheds her veil for wings once she is angry.
                if (def.Id == "baroness") _bosses["baroness_enraged"] = Upload(Regrade(villains[8], def.Shadow, def.Light, 0.78f));
            }

            _enemyRest = Upload(rest.ToArray());
            _enemyMove = Upload(move.ToArray());
            _lux = Upload(lux);
            var props = LoadSheet("props", 3, 3, trim: true);
            _hemlock = Upload(props[(int)Prop.Hemlock].Clone());
            _props = Upload(props);
            _fog = [MakeFog(_materials[8]), MakeFog(_materials[9])];
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Remaps a sprite's brightness onto a shadow-to-light ramp, keeping some original colour.</summary>
    private static Canvas Regrade(Canvas source, Color shadow, Color light, float amount)
    {
        var result = new Canvas(source.Width, source.Height);
        for (int i = 0; i < source.Pixels.Length; i++)
        {
            var p = source.Pixels[i];
            float lum = (p.R * 0.3f + p.G * 0.59f + p.B * 0.11f) / 255f;
            var mapped = Color.Lerp(shadow, light, MathF.Min(1, lum * 1.3f));
            var c = Color.Lerp(p, mapped, amount);
            result.Pixels[i] = new Color(c.R, c.G, c.B, p.A);
        }
        return result;
    }

    internal Texture2D Tiles(AreaDef area)
    {
        if (_tiles.TryGetValue(area.Id, out var result)) return result;
        var canvas = new Canvas(TilePixels * (int)TileArt.Id.Count, TilePixels);
        for (int tile = 0; tile < (int)TileArt.Id.Count; tile++)
        {
            var id = (TileArt.Id)tile;
            int material = id switch
            {
                TileArt.Id.Platform => 6,
                TileArt.Id.Spikes or TileArt.Id.Barrier => 5,
                TileArt.Id.Cracked or TileArt.Id.Brittle => 4,
                TileArt.Id.VeilA or TileArt.Id.VeilB => 15,
                _ => area.Backdrop
            };
            var surface = _materials[material];
            for (int y = 0; y < TilePixels; y++)
                for (int x = 0; x < TilePixels; x++)
                {
                    float u = (x + 0.5f) / TilePixels, v = (y + 0.5f) / TilePixels;
                    var sample = surface.Get(surface.Width / 12 + (int)(u * surface.Width * 0.83f), surface.Height / 12 + (int)(v * surface.Height * 0.83f));
                    float value = 0.83f + 0.25f * (1 - v);
                    var color = ColorUtil.Lerp(sample, area.Stone, 0.16f);

                    switch (id)
                    {
                        case TileArt.Id.BrickB:
                        case TileArt.Id.BrickTopB:
                            color = ColorUtil.Lerp(surface.Get(surface.Width - 1 - (int)(u * surface.Width), (int)(v * surface.Height)), area.Stone, 0.15f);
                            break;
                        case TileArt.Id.Platform:
                            if (v > 0.32f && (v > 0.75f || MathF.Abs(u - 0.5f) > (0.75f - v) * 0.65f)) continue;
                            if (v > 0.25f) color = ColorUtil.Lerp(color, new Color(64, 72, 79), 0.62f);
                            break;
                        case TileArt.Id.Spikes:
                            float blade = (u * 4 % 1) - 0.5f;
                            if (v < 0.36f || MathF.Abs(blade) > (v - 0.36f) * 0.78f) continue;
                            color = ColorUtil.Lerp(color, blade > 0 ? new Color(92, 75, 85) : new Color(198, 202, 215), blade > 0 ? 0.42f : 0.72f);
                            break;
                        case TileArt.Id.Barrier:
                            if (v > 0.16f && v < 0.77f && u * 4 % 1 > 0.29f) continue;
                            if (v >= 0.77f && MathF.Abs(u * 4 % 1 - 0.14f) > (1 - v) * 0.85f) continue;
                            color = ColorUtil.Lerp(color, new Color(111, 106, 121), 0.32f);
                            break;
                        case TileArt.Id.VeilA:
                        case TileArt.Id.VeilB:
                            color = ColorUtil.Lerp(color, new Color(142, 83, 181), 0.68f);
                            color.A = (byte)(70 + 100 * MathF.Pow(MathF.Sin(u * MathF.PI), 2));
                            break;
                        case TileArt.Id.Deep:
                            value *= 0.5f;
                            break;
                        case TileArt.Id.Brittle:
                            // a lit disco floor, already splitting
                            color = ColorUtil.Lerp(color, ColorUtil.Rainbow(((int)(u * 2) + (int)(v * 2) * 2) / 4f + 0.05f), 0.5f);
                            if (u % 0.5f < 0.035f || v % 0.5f < 0.035f) color = new Color(30, 20, 40);
                            if (MathF.Abs(u - v * 0.7f - 0.15f) < 0.028f) color = Color.White;
                            break;
                        case TileArt.Id.Cracked:
                            float fault = 0.45f + 0.09f * MathF.Sin(v * 15) - v * 0.11f;
                            if (MathF.Abs(u - fault) < 0.031f || MathF.Abs(v - (u - 0.22f) * 0.48f - 0.24f) < 0.02f && u < fault)
                                color = new Color(26, 12, 24);
                            break;
                    }
                    if (id is TileArt.Id.BrickTop or TileArt.Id.BrickTopB)
                    {
                        if (v < 0.14f) color = ColorUtil.Lerp(color, new Color(132, 131, 114), 0.42f);
                        else if (v < 0.21f) value *= 0.68f;
                    }
                    canvas.Set(tile * TilePixels + x, y, ColorUtil.Mul(color, value));
                }
        }
        result = Upload(canvas);
        _tiles.Add(area.Id, result);
        return result;
    }

    internal static Rectangle TileSource(TileArt.Id id) => new((int)id * TilePixels, 0, TilePixels, TilePixels);

    /// <summary>The painted far wall, drifting slowly against the camera.</summary>
    internal void DrawBackdrop(SpriteBatch batch, string area, Vector2 camera, float time)
    {
        var offset = new Vector2(-14 - (1 + MathF.Sin(camera.X / 480f + time * 0.08f)) * 9, -8 - (1 + MathF.Sin(camera.Y / 260f)) * 8);
        Draw(batch, _backdrops[area], offset, new Vector2(528, 308), Color.White, 0, Vector2.Zero);
    }

    internal void DrawPortrait(SpriteBatch batch, string id, Rectangle destination)
    {
        bool lux = id.StartsWith("lux", StringComparison.Ordinal);
        bool hemlock = id == "hemlock";
        var texture = lux ? _lux[4] : hemlock ? _hemlock : _bosses[id];
        bool vesperLike = !lux && !hemlock && BossDefs.All[id].Sprite == "vesper";
        bool figure = lux || hemlock || vesperLike || id == "beigelux";
        int height = (int)(texture.Height * (lux || id == "beigelux" ? 0.44f : 0.54f));
        int width = Math.Min(texture.Width, height);
        int x = (int)((texture.Width - width) * (figure ? 0.68f : 0.23f));
        var source = new Rectangle(x, 0, width, height);
        int drawWidth = destination.Width * width / height;
        var rect = new Rectangle(destination.Center.X - drawWidth / 2, destination.Y, drawWidth, destination.Height);
        batch.Draw(texture, rect, source, Color.White, 0, Vector2.Zero, SpriteEffects.None, 0);
    }

    internal void DrawAtmosphere(SpriteBatch batch, Assets assets, AreaDef area, Vector2 camera, float time, bool lighting)
    {
        var color = ColorUtil.Lerp(area.Fog, new Color(171, 177, 211), 0.55f);
        for (int layer = 0; layer < _fog.Length; layer++)
        {
            float phase = (time * (8 + layer * 6) - camera.X * (0.13f + layer * 0.14f)) % 620;
            if (phase < 0) phase += 620;
            for (int repeat = -1; repeat <= 0; repeat++)
            {
                float x = phase + repeat * 620;
                float y = 142 + layer * 43 + MathF.Sin(time * 0.31f + layer) * 12 - camera.Y * 0.06f;
                Draw(batch, _fog[layer], new Vector2(x, y), new Vector2(645, 135), color * (layer == 0 ? 0.40f : 0.50f), 0, Vector2.Zero);
            }
        }

        float travel = area.Rain ? 148 : 14;
        int count = area.Rain ? 68 : 31;
        for (int i = 0; i < count; i++)
        {
            float x = Wrap(i * 83.127f - camera.X * 0.67f + time * (area.Rain ? -40 : 7 + i % 4), 498);
            float y = Wrap(i * 39.72f - camera.Y * 0.7f + time * (area.Rain ? travel + i % 6 * 11 : -travel), 288);
            if (area.Rain)
                batch.Draw(assets.Pixel, new Vector2(x, y), null, ColorUtil.Rainbow(i * 0.071f) * 0.3f, 0.30f,
                    Vector2.Zero, new Vector2(0.45f, 7 + i % 5), SpriteEffects.None, 0);
            else
            {
                float pulse = 0.10f + 0.15f * (1 + MathF.Sin(time * (2 + i % 3) + i));
                var tint = area.Embers ? new Color(255, 214, 160) : new Color(197, 225, 244);
                DrawProp(batch, Prop.Glint, new Vector2(x, y), 1.8f + i % 3, tint * pulse, anchor: 0.5f);
            }
        }
        if (!lighting) return;
        var glow = color * (0.10f + 0.03f * MathF.Sin(time * 0.55f));
        Draw(batch, assets.Light, new Vector2(312 + MathF.Sin(time * 0.42f) * 22, -20), new Vector2(118, 370), glow,
            0.31f, new Vector2(0.5f, 0.05f));
    }

    /// <summary>
    /// Draws Lux with her feet at <paramref name="feet"/>. <paramref name="squash"/> is positive
    /// for a landing squash and negative for a take-off stretch.
    /// </summary>
    internal void DrawLux(SpriteBatch batch, PlayerAnim animation, Vector2 feet, int facing, float time, float height, Color color,
        float squash = 0)
    {
        float gait = time * MathHelper.TwoPi * 2.5f;
        int step = (int)(time * 10) % 4;
        var frame = animation switch
        {
            PlayerAnim.Run => _lux[step],
            PlayerAnim.Jump or PlayerAnim.Fall => _lux[5],
            PlayerAnim.Dash => _lux[6],
            PlayerAnim.Pose or PlayerAnim.Twirl => _lux[7],
            PlayerAnim.Attack => _attack,
            _ => _lux[4],
        };
        if (animation is PlayerAnim.Jump or PlayerAnim.Fall or PlayerAnim.Dash) height *= 0.83f;
        float lean = animation switch
        {
            PlayerAnim.Run => 0.042f + MathF.Sin(gait) * 0.04f,
            PlayerAnim.Jump => -0.10f,
            PlayerAnim.Fall => 0.09f,
            PlayerAnim.Hurt => -0.18f,
            PlayerAnim.Dash => 0.11f,
            PlayerAnim.Attack => MathF.Sin(Math.Clamp(time * 4, 0, 1) * MathF.PI) * 0.16f,
            _ => MathF.Sin(time * 2.7f) * 0.024f,
        };
        if (animation == PlayerAnim.Run) feet.Y -= MathF.Abs(MathF.Sin(gait)) * 1.05f;
        if (animation is PlayerAnim.Idle or PlayerAnim.Pose) height += MathF.Sin(time * 2.7f) * 0.42f;
        float width = 1 + squash * 0.7f;
        // A twirl reads as a spin by narrowing through the turn.
        if (animation == PlayerAnim.Twirl) width *= MathF.Cos(time * 22);
        height *= 1 - squash;
        DrawSprite(batch, frame, feet, height, color, lean * facing, width < 0 ? -facing : facing, 1, MathF.Abs(width));
    }

    internal void DrawEnemy(SpriteBatch batch, EnemyKind kind, Vector2 anchor, int facing, float time,
        float height, bool centered, bool active, float speed, Color color, float widthScale = 1)
    {
        bool flapping = kind is EnemyKind.Bat or EnemyKind.Crow or EnemyKind.Gargoyle or EnemyKind.Imp or EnemyKind.Moth or EnemyKind.Paparazzo;
        float cycle = time * (flapping ? 13 : 7 + MathF.Min(4, speed / 30));
        float wave = active ? MathF.Sin(cycle) : 0;
        float tilt = (flapping ? 0.10f : 0.045f) * wave + Math.Clamp(speed / 1200, 0, 0.10f);
        float stretch = flapping ? 0.84f + 0.16f * wave : 1 + wave * 0.038f;
        if (centered) anchor.Y += wave * 1.1f;
        else anchor.Y -= MathF.Abs(wave) * Math.Clamp(speed / 52, 0, 1.4f);
        bool moving = active && (centered || flapping || speed > 5);
        float blend = moving ? MathHelper.SmoothStep(0, 1, Math.Clamp((wave + 0.21f) / 0.42f, 0, 1)) : 0;
        float pivot = centered ? 0.5f : 1;
        float width = (flapping ? 1 + wave * 0.18f : 1) * widthScale;
        if (blend < 1)
            DrawSprite(batch, _enemyRest[(int)kind], anchor, height * stretch, color * (1 - blend), tilt * facing, facing, pivot, width);
        if (blend > 0)
            DrawSprite(batch, _enemyMove[(int)kind], anchor, height * stretch, color * blend, tilt * facing, facing, pivot, width);
    }

    internal void DrawBoss(SpriteBatch batch, BossDef def, Vector2 feet, float height, int facing, float time,
        bool attacking, bool enraged, Color color)
    {
        bool facesRight = def.Sprite is "vesper" or "lux";
        var key = def.Id == "beigelux" && attacking ? "beigelux_attack"
            : def.Id == "baroness" && enraged ? "baroness_enraged" : def.Id;
        var texture = _bosses[key];
        float phase = time * (attacking ? 9 : 4);
        float sway = MathF.Sin(phase);
        DrawSprite(batch, texture, feet, height + sway * (attacking ? 2.4f : 1.05f), color,
            sway * (attacking ? 0.11f : 0.025f) * facing, facesRight ? facing : -facing, 1, 1 - sway * 0.025f);
    }

    internal void DrawProp(SpriteBatch batch, Prop prop, Vector2 position, float height, Color tint,
        float spin = 0, float anchor = 1, float widthScale = 1) =>
        DrawSprite(batch, _props[(int)prop], position, height, tint, spin, 1, anchor, widthScale);

    internal static void Disc(SpriteBatch batch, Texture2D texture, Vector2 position, Vector2 size, Color tint, float angle = 0) =>
        Draw(batch, texture, position, size, tint, angle, new Vector2(0.5f));

    private static void DrawSprite(SpriteBatch batch, Texture2D texture, Vector2 position, float height, Color tint,
        float angle, int facing, float anchor, float widthScale)
    {
        float scale = height / texture.Height;
        batch.Draw(texture, position, null, tint, angle, new Vector2(texture.Width * 0.5f, texture.Height * anchor),
            new Vector2(scale * widthScale, scale), facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    private static void Draw(SpriteBatch batch, Texture2D texture, Vector2 position, Vector2 size, Color tint, float angle, Vector2 origin)
    {
        var dimensions = new Vector2(texture.Width, texture.Height);
        batch.Draw(texture, position, null, tint, angle, origin * dimensions, size / dimensions, SpriteEffects.None, 0);
    }

    private static float Wrap(float value, float length) => (value % length + length) % length;

    private Texture2D MakeFog(Canvas source)
    {
        var fog = new Canvas(source.Width, source.Height);
        for (int y = 0; y < fog.Height; y++)
            for (int x = 0; x < fog.Width; x++)
            {
                float edge = MathF.Sin(MathF.PI * x / (fog.Width - 1)) * MathF.Sin(MathF.PI * y / (fog.Height - 1));
                int opacity = (int)(source.Get(x, y).R * edge);
                fog.Set(x, y, new Color(255, 255, 255, opacity));
            }
        return Upload(fog);
    }

    private static string ContentPath(string name) => Path.Combine(AppContext.BaseDirectory, "Content", "Fancy", name + ".png");

    private Canvas[] LoadSheet(string name, int columns, int rows, bool trim, Rectangle[]? regions = null)
    {
        using var stream = File.OpenRead(ContentPath(name));
        using var atlas = Texture2D.FromStream(_device, stream);
        var pixels = new Color[atlas.Width * atlas.Height];
        atlas.GetData(pixels);
        var cells = new Canvas[columns * rows];
        for (int i = 0; i < cells.Length; i++)
        {
            int x0 = i % columns * atlas.Width / columns, y0 = i / columns * atlas.Height / rows;
            int x1 = (i % columns + 1) * atlas.Width / columns, y1 = (i / columns + 1) * atlas.Height / rows;
            if (regions is not null)
            {
                var region = regions[i];
                x0 = region.Left;
                y0 = region.Top;
                x1 = Math.Min(atlas.Width, region.Right);
                y1 = Math.Min(atlas.Height, region.Bottom);
            }
            if (trim)
            {
                int left = x1, top = y1, right = x0, bottom = y0;
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        if (pixels[y * atlas.Width + x].A < 50) continue;
                        left = Math.Min(left, x);
                        top = Math.Min(top, y);
                        right = Math.Max(right, x + 1);
                        bottom = Math.Max(bottom, y + 1);
                    }
                if (left >= right || top >= bottom)
                    throw new InvalidDataException($"Fancy texture {name} is missing sprite {i + 1}.");
                (x0, y0, x1, y1) = (left, top, right, bottom);
            }
            else
            {
                x0 += 2;
                y0 += 2;
                x1 -= 2;
                y1 -= 2;
            }
            var cell = new Canvas(x1 - x0, y1 - y0);
            for (int y = 0; y < cell.Height; y++)
                Array.Copy(pixels, (y0 + y) * atlas.Width + x0, cell.Pixels, y * cell.Width, cell.Width);
            cells[i] = cell;
        }
        return cells;
    }

    private Texture2D[] Upload(Canvas[] canvases) => canvases.Select(Upload).ToArray();

    private Texture2D Upload(Canvas canvas)
    {
        for (int i = 0; i < canvas.Pixels.Length; i++)
        {
            var c = canvas.Pixels[i];
            if (c.A != 255) canvas.Pixels[i] = Color.FromNonPremultiplied(c.R, c.G, c.B, c.A);
        }
        var texture = canvas.ToTexture(_device);
        _textures.Add(texture);
        return texture;
    }

    public void Dispose()
    {
        foreach (var texture in _textures) texture.Dispose();
        _textures.Clear();
    }
}

