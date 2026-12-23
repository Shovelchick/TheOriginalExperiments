using GloomAndGlitter.Core;
using GloomAndGlitter.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter.Art;

internal sealed class FancyArt : IDisposable
{
    private const int TilePixels = 64;
    private readonly List<Texture2D> _textures = new();
    private readonly Texture2D[] _backgrounds, _actors, _enemyMotion, _lux, _bosses, _props;
    private readonly Texture2D[] _fog;
    private readonly Texture2D _title, _titleFade;
    private readonly Dictionary<string, Texture2D> _tiles = new();
    private readonly Canvas[] _materials;
    private readonly GraphicsDevice _device;
    private PlayerLook _look = PlayerLook.Default;

    private static readonly string[] BossIds =
        ["vesper", "morrowgrave", "warden", "marrow", "blackfang", "selenne", "hollowmere", "vauclair", "vauclair_enraged"];

    internal enum Prop { Torch, Mirror, OpenChest, Chest, Door, Hemlock, Coin, Heart, Glint }

    internal FancyArt(GraphicsDevice device)
    {
        _device = device;
        try
        {
            _materials = LoadSheet("materials", 4, 4, trim: false);
            _backgrounds = Upload(LoadSheet("backgrounds", 2, 2, trim: false));
            _actors = Upload(LoadSheet("characters", 4, 4, trim: true));
            _enemyMotion = Upload(LoadSheet("enemy-motion", 4, 4, trim: true).Skip(4).Take(10).ToArray());
            // The two art rows are offset. Keep the lower row's raised hands and
            // the dash pose's trailing heel inside their own source rectangles.
            Rectangle[] luxFrames =
            [
                new(0, 0, 384, 451), new(393, 0, 307, 451), new(730, 0, 425, 451), new(1160, 0, 376, 451),
                new(75, 454, 219, 570), new(375, 454, 315, 570), new(698, 454, 427, 570), new(1134, 454, 402, 570),
            ];
            _lux = Upload(LoadSheet("lux", 4, 2, trim: true, luxFrames));
            _bosses = Upload(LoadSheet("bosses", 3, 3, trim: true));
            _props = Upload(LoadSheet("props", 3, 3, trim: true));
            using (var title = File.OpenRead(ContentPath("title"))) _title = Texture2D.FromStream(_device, title);
            var fade = new Canvas(1, 48);
            for (int y = 0; y < fade.Height; y++)
            {
                float coverage = MathHelper.SmoothStep(0, 1, y / (float)(fade.Height - 1));
                fade.Set(0, y, new Color(14, 14, 27, (int)(coverage * 255)));
            }
            _titleFade = Upload(fade);
            _fog = [MakeFog(_materials[8]), MakeFog(_materials[9])];
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal void SetPlayerLook(PlayerLook look) => _look = look;

    private static int AreaIndex(string id) => id switch
    {
        "catacombs" => 1, "cemetery" => 2, "spire" => 3, _ => 0
    };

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
                TileArt.Id.Cracked => 4,
                TileArt.Id.VeilA or TileArt.Id.VeilB => 15,
                _ => AreaIndex(area.Id)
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

    internal void DrawBackdrop(SpriteBatch batch, string area, Vector2 camera, float time)
    {
        var scene = _backgrounds[AreaIndex(area)];
        var offset = new Vector2(-14 - (1 + MathF.Sin(camera.X / 480f + time * 0.08f)) * 9, -8 - (1 + MathF.Sin(camera.Y / 260f)) * 8);
        Draw(batch, scene, offset, new Vector2(528, 308), Color.White, 0, Vector2.Zero);
    }

    private static readonly Point[] TitleGlints =
    [
        new(1460, 369), new(1540, 340), new(1365, 738), new(1712, 603),
        new(1810, 552), new(2072, 648), new(2200, 622), new(2355, 527),
        new(2504, 625), new(2640, 632), new(2730, 571), new(2842, 765),
    ];

    internal void DrawTitleArtwork(SpriteBatch batch, float time)
    {
        const float width = GlitterGame.VirtualWidth;
        float scale = width / _title.Width;
        float height = _title.Height * scale;
        Draw(batch, _title, Vector2.Zero, new Vector2(width, height), Color.White, 0, Vector2.Zero);
        Draw(batch, _titleFade, new Vector2(0, height - 20), new Vector2(width, 20), Color.White, 0, Vector2.Zero);
        for (int i = 0; i < TitleGlints.Length; i++)
        {
            float cycle = Wrap(time / (2.05f + i % 5 * 0.24f) + i * 0.381966f, 1);
            float pulse = MathF.Sin(MathF.PI * Math.Clamp(cycle / 0.29f, 0, 1));
            float strength = pulse * pulse * pulse;
            if (strength <= 0.006f) continue;
            var color = Color.Lerp(new Color(255, 235, 252), ColorUtil.Rainbow(i * 0.127f), 0.22f);
            DrawProp(batch, Prop.Glint, TitleGlints[i].ToVector2() * scale, 4 + strength * (8 + i % 3),
                color * (0.86f * strength), spin: (i % 3 - 1) * 0.18f, anchor: 0.5f);
        }
    }

    internal void DrawPortrait(SpriteBatch batch, string id, Rectangle destination)
    {
        bool lux = id.StartsWith("lux", StringComparison.Ordinal);
        bool hemlock = id == "hemlock";
        bool vesper = id == "vesper";
        var texture = lux ? _lux[4] : hemlock ? _props[(int)Prop.Hemlock] : vesper ? _actors[7]
            : _bosses[Array.IndexOf(BossIds, id)];
        int height = (int)(texture.Height * (lux ? 0.44f : 0.54f));
        int width = Math.Min(texture.Width, height);
        int x = (int)((texture.Width - width) * (lux || hemlock || vesper ? 0.68f : 0.23f));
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
                Draw(batch, _fog[layer], new Vector2(x, y), new Vector2(645, 135), color * (layer == 0 ? 0.48f : 0.58f), 0, Vector2.Zero);
            }
        }

        float travel = area.Rain ? 148 : 14;
        int count = area.Rain ? 68 : 31;
        for (int i = 0; i < count; i++)
        {
            float x = Wrap(i * 83.127f - camera.X * 0.67f + time * (area.Rain ? -40 : 7 + i % 4), 498);
            float y = Wrap(i * 39.72f - camera.Y * 0.7f + time * (area.Rain ? travel + i % 6 * 11 : -travel), 288);
            if (area.Rain)
                batch.Draw(assets.Pixel, new Vector2(x, y), null, new Color(191, 210, 233) * 0.27f, 0.30f,
                    Vector2.Zero, new Vector2(0.45f, 7 + i % 5), SpriteEffects.None, 0);
            else
            {
                float pulse = 0.10f + 0.15f * (1 + MathF.Sin(time * (2 + i % 3) + i));
                var tint = area.Embers ? new Color(255, 143, 78) : new Color(197, 205, 224);
                DrawProp(batch, Prop.Glint, new Vector2(x, y), 1.8f + i % 3, tint * pulse, anchor: 0.5f);
            }
        }
        if (!lighting) return;
        var glow = color * (0.10f + 0.03f * MathF.Sin(time * 0.55f));
        Draw(batch, assets.Light, new Vector2(312 + MathF.Sin(time * 0.42f) * 22, -20), new Vector2(118, 370), glow,
            0.31f, new Vector2(0.5f, 0.05f));
    }

    internal void DrawLux(SpriteBatch batch, PlayerAnim animation, Vector2 feet, int facing, float time, float height, Color color)
    {
        float gait = time * MathHelper.TwoPi * 2.5f;
        int step = (int)(time * 10) % 4;
        var frame = animation switch
        {
            PlayerAnim.Run => _lux[step],
            PlayerAnim.Jump or PlayerAnim.Fall => _lux[5],
            PlayerAnim.Dash => _lux[6],
            PlayerAnim.Pose or PlayerAnim.Twirl => _lux[7],
            PlayerAnim.Attack => _actors[3],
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
        DrawSprite(batch, frame, feet, height, color, lean * facing, facing, 1, 1);

        if (color.A == 0 || _look == PlayerLook.Default) return;
        // Keep equipped colors visible as reflected sequin light without painting over Lux's face.
        if (_look.Jacket != PlayerLook.Default.Jacket)
            DrawProp(batch, Prop.Glint, feet - new Vector2(0, height * 0.61f), height * 0.47f, _look.Jacket * 0.32f, anchor: 0.5f);
        if (_look.Hat.Length != 0)
            DrawProp(batch, Prop.Glint, feet - new Vector2(-3 * facing, height * 0.90f), height * 0.17f, _look.HatColor * 0.72f, anchor: 0.5f);
        if (_look.Neck.Length != 0)
            DrawProp(batch, Prop.Glint, feet - new Vector2(-3 * facing, height * 0.73f), height * 0.16f, _look.NeckColor * 0.65f, anchor: 0.5f);
        if (_look.Feet != "boots")
            DrawProp(batch, Prop.Glint, feet - new Vector2(0, height * 0.09f), height * 0.19f, _look.Boots * 0.58f, anchor: 0.5f);
    }

    internal void DrawEnemy(SpriteBatch batch, EnemyKind kind, Vector2 anchor, int facing, float time,
        float height, bool centered, bool active, float speed, Color color)
    {
        bool flapping = kind is EnemyKind.Bat or EnemyKind.Crow or EnemyKind.Gargoyle or EnemyKind.Imp;
        float cycle = time * (flapping ? 13 : 7 + MathF.Min(4, speed / 30));
        float wave = active ? MathF.Sin(cycle) : 0;
        float tilt = (flapping ? 0.10f : 0.045f) * wave + Math.Clamp(speed / 1200, 0, 0.10f);
        float stretch = flapping ? 0.84f + 0.16f * wave : 1 + wave * 0.038f;
        if (centered) anchor.Y += wave * 1.1f;
        else anchor.Y -= MathF.Abs(wave) * Math.Clamp(speed / 52, 0, 1.4f);
        bool moving = active && (centered || flapping || speed > 5);
        float blend = moving ? MathHelper.SmoothStep(0, 1, Math.Clamp((wave + 0.21f) / 0.42f, 0, 1)) : 0;
        float pivot = centered ? 0.5f : 1;
        float width = flapping ? 1 + wave * 0.18f : 1;
        if (blend < 1)
            DrawSprite(batch, _actors[4 + (int)kind], anchor, height * stretch, color * (1 - blend), tilt * facing, facing, pivot, width);
        if (blend > 0)
            DrawSprite(batch, _enemyMotion[(int)kind], anchor, height * stretch, color * blend, tilt * facing, facing, pivot, width);
    }

    internal void DrawBoss(SpriteBatch batch, string key, Vector2 feet, float height, int facing, float time, bool attacking, Color color)
    {
        bool vesper = key == "vesper";
        var texture = vesper ? _actors[7] : _bosses[Array.IndexOf(BossIds, key)];
        float phase = time * (attacking ? 9 : 4);
        float sway = MathF.Sin(phase);
        DrawSprite(batch, texture, feet, height + sway * (attacking ? 2.4f : 1.05f), color,
            sway * (attacking ? 0.11f : 0.025f) * facing, vesper ? facing : -facing, 1, 1 - sway * 0.025f);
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

