using Microsoft.Xna.Framework;

namespace BrinewickLamp2.Engine;

internal sealed class FancyArt
{
    internal const int Scale = 4;

    private readonly Canvas[] _surfaces;
    private readonly Canvas _title;
    private readonly Canvas[] _coast;
    private readonly Canvas[] _actors;
    private readonly Canvas[] _props;
    private readonly Canvas[] _harborProps;
    private readonly Dictionary<string, Canvas> _roomPhotos;
    private Canvas? _roomFrame;
    private Room? _cachedRoom;
    private int _roomBackgroundVersion;

    private static readonly Dictionary<Color, int> SurfaceByColor = new()
    {
        [P.Sea] = 3, [P.SeaDeep] = 3, [P.Teal] = 3,
        [P.Stone] = 4, [P.StoneDark] = 4, [P.StoneLight] = 4, [P.Cobble] = 5,
        [P.Wood] = 6, [P.WoodDark] = 6, [P.WoodLight] = 6,
        [P.Sand] = 7, [P.SandDark] = 7, [P.SandLight] = 7,
        [P.Grass] = 8, [P.GrassDark] = 8, [P.GrassLight] = 8, [P.Moss] = 8,
        [P.Rust] = 9, [P.Brass] = 10, [P.BrassDark] = 10, [P.Bell] = 10,
        [P.Chart] = 11, [P.Roof] = 13, [P.RoofDark] = 13, [P.Glass] = 14, [P.White] = 15,
        [new Color(0x9a, 0xa8, 0x8c)] = 15, [new Color(0xb8, 0xa7, 0x8a)] = 15,
        [new Color(0x2a, 0x6a, 0x5a)] = 6, [P.Shade(P.WoodLight, 0.65f)] = 6
    };

    private static readonly Dictionary<string, int> ActorCells = new(StringComparer.Ordinal)
    {
        ["bram"] = 4, ["maud"] = 5, ["tamsin"] = 6, ["ferryman"] = 7,
        ["pip"] = 8, ["crake"] = 9, ["marrow"] = 10, ["dibble"] = 11,
        ["jory"] = 12, ["dunstan"] = 13, ["pilchard"] = 14, ["clement"] = 15
    };

    private static readonly string[] PropIds =
    [
        "striker", "spyglass", "rhubarb", "lantern", "lantern_full", "lantern_lit",
        "bucket", "bucket_full", "hook", "roomkey", "fish", "rope", "cork", "oars",
        "chowder", "cure", "sleepy", "mirror", "blotter", "clapper", "prism", "card", "oil", "wick"
    ];

    internal FancyArt()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "Art", "Fancy");
        _surfaces = Slice(Canvas.LoadPng(Path.Combine(root, "materials.png")), 4, trim: false);
        _actors = Slice(Canvas.LoadPng(Path.Combine(root, "characters.png")), 4, trim: true);
        _props = Slice(Canvas.LoadPng(Path.Combine(root, "props.png")), 5, trim: true);
        var harborProps = Canvas.LoadPng(Path.Combine(root, "harbor-props.png"));
        _harborProps = Slice(harborProps, 2, trim: true, rowSplit: harborProps.H * 43 / 100);
        var coast = Canvas.LoadPng(Path.Combine(root, "coast.png"));
        _coast = new Canvas[4];
        for (int i = 0; i < _coast.Length; i++)
            _coast[i] = Extract(coast, new Rectangle(0, i * coast.H / 4 + 3, coast.W, coast.H / 4 - 6));
        _roomPhotos = new Dictionary<string, Canvas>(StringComparer.Ordinal)
        {
            ["lamp"] = LoadRoomPhoto(root, "lamp-room.png"),
            ["harbor"] = LoadRoomPhoto(root, "harbor.png"),
            ["tavern"] = LoadRoomPhoto(root, "tavern.png", alignCounter: true)
        };
        var title = Canvas.LoadPng(Path.Combine(root, "lighthouse.png"));
        _title = new Canvas(World.W, World.H, Scale);
        DrawImage(_title, title, 0, 0, _title.PixelWidth, _title.PixelHeight);
    }

    private static Canvas LoadRoomPhoto(string root, string file, bool alignCounter = false)
    {
        var source = Canvas.LoadPng(Path.Combine(root, file));
        var photo = new Canvas(World.W, World.PlayH, Scale);
        if (alignCounter)
        {
            // Match the photographic counter's edge to the actors standing behind it.
            int counter = (int)(source.H * 0.44f), floor = (int)(source.H * 0.68f);
            DrawImage(photo, Extract(source, new Rectangle(0, 0, source.W, counter)),
                0, 0, photo.PixelWidth, 84 * Scale);
            DrawImage(photo, Extract(source, new Rectangle(0, counter, source.W, floor - counter)),
                0, 84 * Scale, photo.PixelWidth, 20 * Scale);
            DrawImage(photo, Extract(source, new Rectangle(0, floor, source.W, source.H - floor)),
                0, 104 * Scale, photo.PixelWidth, (World.PlayH - 104) * Scale);
        }
        else DrawImage(photo, source, 0, 0, photo.PixelWidth, photo.PixelHeight);
        return photo;
    }

    internal void DrawBackground(Canvas frame, Room room, int phase)
    {
        if (_roomFrame is null || _cachedRoom != room || _roomBackgroundVersion != room.BackgroundVersion)
        {
            if (_roomPhotos.TryGetValue(room.Id, out var photo))
            {
                _roomFrame = new Canvas(World.W, World.PlayH, Scale);
                Array.Copy(photo.Px, _roomFrame.Px, photo.Px.Length);
                if (phase == 2)
                {
                    _roomFrame.Brightness(room.Id == "tavern" ? 0.78f : 0.53f);
                    _roomFrame.Tint(P.Storm, room.Id == "tavern" ? 0.05f : 0.22f);
                }
            }
            else _roomFrame = room.PaintFancy(this);
            _cachedRoom = room;
            _roomBackgroundVersion = room.BackgroundVersion;
        }
        Array.Copy(_roomFrame.Px, frame.Px, _roomFrame.Px.Length);
    }

    internal bool Fill(Canvas frame, int left, int top, int right, int bottom, Color shade)
    {
        if (!SurfaceByColor.TryGetValue(shade, out int material)) return false;
        Tile(frame, material, left, top, right, bottom, shade);
        return true;
    }

    internal bool FillGradientRow(Canvas frame, int x, int y, int width, Color[] stops, Color shade)
    {
        if (!SurfaceByColor.TryGetValue(stops[0], out int material)) return false;
        int scale = frame.Scale;
        Tile(frame, material, x * scale, y * scale, (x + width) * scale, (y + 1) * scale, shade);
        return true;
    }

    internal void Sky(Canvas frame, int y, int height, int phase) =>
        DrawImage(frame, _coast[phase], 0, y * Scale, frame.PixelWidth, height * Scale);

    internal void Sea(Canvas frame, int y, int height, int phase)
    {
        DrawImage(frame, _coast[3], 0, y * Scale, frame.PixelWidth, height * Scale);
        if (phase == 2) frame.Dither(0, y, World.W, height, default, P.Storm, 5);
    }

    internal void Wall(Canvas frame, int y, int height, Color shade) =>
        Tile(frame, 5, 0, y * Scale, frame.PixelWidth, (y + height) * Scale, shade);

    internal void Planks(Canvas frame, int y, int height, float shade) =>
        Tile(frame, 6, 0, y * Scale, frame.PixelWidth, (y + height) * Scale, P.Shade(P.WoodLight, shade));

    private void Tile(Canvas frame, int material, int left, int top, int right, int bottom, Color shade)
    {
        var texture = _surfaces[material];
        left = Math.Max(0, left);
        top = Math.Max(0, top);
        right = Math.Min(frame.PixelWidth, right);
        bottom = Math.Min(frame.PixelHeight, bottom);
        for (int y = top; y < bottom; y++)
        {
            int ty = Mirror(y, texture.H) * texture.W;
            int dst = y * frame.PixelWidth;
            for (int x = left; x < right; x++)
            {
                var sample = texture.Px[ty + Mirror(x, texture.W)];
                frame.Px[dst + x] = new Color(
                    (shade.R * 2 + sample.R * 3) / 5,
                    (shade.G * 2 + sample.G * 3) / 5,
                    (shade.B * 2 + sample.B * 3) / 5);
            }
        }
    }

    private static int Mirror(int coordinate, int length)
    {
        int offset = coordinate % (2 * length);
        return offset < length ? offset : 2 * length - 1 - offset;
    }

    internal static void Glow(Canvas frame, int cx, int cy, int rx, int ry, Color color, float strength)
    {
        cx *= Scale;
        cy *= Scale;
        rx *= Scale;
        ry *= Scale;
        for (int y = Math.Max(0, cy - ry); y < Math.Min(frame.PixelHeight, cy + ry); y++)
        {
            float dy = (y - cy) / (float)ry;
            for (int x = Math.Max(0, cx - rx); x < Math.Min(frame.PixelWidth, cx + rx); x++)
            {
                float dx = (x - cx) / (float)rx;
                float falloff = 1 - dx * dx - dy * dy;
                if (falloff <= 0) continue;
                int i = y * frame.PixelWidth + x;
                frame.Px[i] = Color.Lerp(frame.Px[i], color, strength * falloff * falloff);
            }
        }
    }

    internal void DrawLampProps(Canvas frame, World world, float time)
    {
        if (!world.Flag("got_spyglass")) DrawProp(frame, _props[1], 241, 72, 34, 16, flip: true);
        if (world.Phase != 2) return;
        float pulse = (1 + MathF.Sin(time * 5)) * 0.5f;
        Glow(frame, 160, 59, 51, 48, P.Amber, 0.58f + pulse * 0.12f);
        Glow(frame, 160, 61, 12, 22, P.White, 0.68f);
        float sweep = MathF.Cos(time * 0.9f);
        Glow(frame, 160 + (int)(sweep * 112), 50, 100, 14 + (int)(MathF.Abs(sweep) * 7), P.Lamp, 0.24f);
    }

    internal void DrawFalseLamp(Canvas frame, float flicker)
    {
        DrawProp(frame, _harborProps[3], 214, 63, 16, 29);
        Glow(frame, 222, 75, 42, 32, P.Amber, 0.25f + flicker * 0.30f);
    }

    internal void DrawHarborProps(Canvas frame, World world, float time)
    {
        for (int i = 0; i < 5; i++)
        {
            int y = 102 + i * 8, width = 28 - i * 2;
            frame.Poly(P.Stone, (0, y), (width, y), (width - 2, y + 6), (0, y + 6));
            frame.Rect(0, y + 5, width - 2, 3, new Color(62, 62, 59));
        }
        int bob = (int)MathF.Round(MathF.Sin(time * 1.7f) * Scale);
        DrawImage(frame, _harborProps[0], 57 * Scale, 77 * Scale + bob, 37 * Scale, 11 * Scale);
        DrawProp(frame, _harborProps[1], 109, 57, 28, 20);
        if (world.Flag("dinghy_oars"))
            DrawImage(frame, _props[13], 63 * Scale, 79 * Scale + bob, 22 * Scale, 7 * Scale);
        if (!world.Has("rope") && !world.Flag("rope_taken")) DrawProp(frame, _props[11], 83, 104, 16, 10);
        if (!world.Has("hook") && !world.Flag("hook_taken")) DrawProp(frame, _props[8], 138, 84, 8, 34);
        if (!world.Flag("kite_free"))
            DrawProp(frame, _harborProps[2], 202 + (int)(MathF.Sin(time * 3) * 2), 44, 12, 23);
        DrawProp(frame, _props[7], 108, 111, 16, 15);
        DrawProp(frame, _props[10], 109, 111, 9, 5);
        DrawProp(frame, _props[10], 115, 112, 8, 4, flip: true);
        var net = new Color(112, 99, 80);
        for (int i = 0; i < 6; i++)
        {
            frame.FineLine(135 + i * 3, 110, 139 + i * 3, 121, net);
            frame.FineLine(135 + i * 3, 121, 139 + i * 3, 110, net);
        }
    }

    internal void DrawTitle(Canvas frame, float time)
    {
        Array.Copy(_title.Px, frame.Px, _title.Px.Length);
        float sweep = MathF.Cos(time * 0.7f);
        int lensX = 238 * Scale, lensY = 42 * Scale;
        int reach = (int)(MathF.Abs(sweep) * 225 * Scale);
        for (int distance = 1; distance < reach; distance++)
        {
            int x = lensX + (sweep < 0 ? -distance : distance);
            if ((uint)x >= (uint)frame.PixelWidth) break;
            float width = 3 * Scale + distance * 0.12f;
            for (int y = lensY - (int)width; y <= lensY + (int)width; y++)
            {
                float edge = 1 - MathF.Abs(y - lensY) / width;
                float intensity = 0.32f * edge * (1 - distance / (float)reach);
                int i = y * frame.PixelWidth + x;
                frame.Px[i] = Color.Lerp(frame.Px[i], P.Lamp, intensity);
            }
        }
    }

    internal void DrawActor(Canvas frame, Room room, Actor actor, float scale)
    {
        int pose = actor.FrameIndex;
        Canvas source;
        if (actor.Id == "wren") source = _actors[pose == 4 ? 0 : pose];
        else if (actor.Id == "biscuit") source = _props[^1];
        else if (ActorCells.TryGetValue(actor.Id, out int cell)) source = _actors[cell];
        else
        {
            frame.BlitScaled(actor.Frame, (int)MathF.Round(actor.X), (int)MathF.Round(actor.Y), scale, actor.FaceLeft);
            return;
        }

        int height = (int)MathF.Round((actor.Frame.H - 2) * scale * Scale);
        int width = Math.Max(1, height * source.W / source.H);
        int footX = (int)MathF.Round(actor.X * Scale), footY = (int)MathF.Round((actor.Y + 0.5f) * Scale);
        if (pose == 1) height += Scale / 2;
        if (pose == 2) height -= Scale / 2;
        if (pose == 3 && actor.Id != "wren") height += Scale / 2;
        bool behindCounter = room.Id == "tavern" && actor.Id is "maud" or "pilchard";
        int bottom = behindCounter ? 84 : World.PlayH;
        if (!behindCounter)
            Glow(frame, (int)actor.X, (int)actor.Y, Math.Max(3, width / (2 * Scale)), 2, P.Ink, 0.55f);
        DrawImage(frame, source, footX - width / 2, footY - height, width, height, actor.FaceLeft, bottom * Scale);
    }

    internal bool DrawItem(Canvas frame, string id, int x, int y)
    {
        if (id == "card")
        {
            DrawProp(frame, _surfaces[11], x + 1, y + 3, 14, 10);
            frame.Rect(x + 3, y + 7, 3, 1, P.ChartInk);
            frame.Rect(x + 7, y + 7, 1, 1, P.ChartInk);
            frame.Rect(x + 9, y + 7, 3, 1, P.ChartInk);
            return true;
        }
        int index = Array.IndexOf(PropIds, id);
        if (index < 0) return false;
        var source = _props[index];
        int size = 15 * Scale;
        int longest = Math.Max(source.W, source.H);
        int width = Math.Max(1, size * source.W / longest), height = Math.Max(1, size * source.H / longest);
        DrawImage(frame, source, x * Scale + (size - width) / 2, y * Scale + (size - height) / 2, width, height);
        return true;
    }

    private static void DrawImage(Canvas frame, Canvas source, int x, int y, int width, int height,
        bool flip = false, int clipBottom = int.MaxValue)
    {
        int right = Math.Min(x + width, frame.PixelWidth);
        int bottom = Math.Min(y + height, Math.Min(frame.PixelHeight, clipBottom));
        for (int py = Math.Max(0, y); py < bottom; py++)
        {
            int row = py * frame.PixelWidth;
            int sampleRow = (py - y) * source.PixelHeight / height * source.PixelWidth;
            for (int px = Math.Max(0, x); px < right; px++)
            {
                int sx = (px - x) * source.PixelWidth / width;
                var sample = source.Px[sampleRow + (flip ? source.PixelWidth - sx - 1 : sx)];
                if (sample.A == 255) frame.Px[row + px] = sample;
                else if (sample.A > 0)
                    frame.Px[row + px] = Color.Lerp(frame.Px[row + px], new Color(sample.R, sample.G, sample.B), sample.A / 255f);
            }
        }
    }

    private static void DrawProp(Canvas frame, Canvas source, int x, int y, int width, int height, bool flip = false) =>
        DrawImage(frame, source, x * Scale, y * Scale, width * Scale, height * Scale, flip);

    private static Canvas[] Slice(Canvas sheet, int columns, bool trim, int? rowSplit = null)
    {
        var cells = new Canvas[columns * columns];
        for (int i = 0; i < cells.Length; i++)
        {
            int x = i % columns * sheet.W / columns, y = i / columns * sheet.H / columns;
            int right = (i % columns + 1) * sheet.W / columns, bottom = (i / columns + 1) * sheet.H / columns;
            if (rowSplit is { } split)
            {
                y = i < columns ? 0 : split;
                bottom = i < columns ? split : sheet.H;
            }
            var region = new Rectangle(x, y, right - x, bottom - y);
            if (trim)
            {
                // Keep the transparent gutter out of each sprite's display bounds.
                int minX = right, minY = bottom, maxX = x, maxY = y;
                for (int py = y; py < bottom; py++)
                    for (int px = x; px < right; px++)
                    {
                        if (sheet.Get(px, py).A < 32) continue;
                        minX = Math.Min(minX, px);
                        minY = Math.Min(minY, py);
                        maxX = Math.Max(maxX, px);
                        maxY = Math.Max(maxY, py);
                    }
                if (minX > maxX) throw new InvalidDataException($"Fancy sprite atlas cell {i + 1} is empty.");
                region = new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
            }
            cells[i] = Extract(sheet, region);
        }
        return cells;
    }

    private static Canvas Extract(Canvas source, Rectangle region)
    {
        var crop = new Canvas(region.Width, region.Height);
        for (int row = 0; row < region.Height; row++)
            Array.Copy(source.Px, (region.Y + row) * source.W + region.X, crop.Px, row * region.Width, region.Width);
        return crop;
    }
}
