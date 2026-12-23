using Microsoft.Xna.Framework;
using BrinewickLamp.Fancy;
using BrinewickLamp.Story;

namespace BrinewickLamp.Engine;

/// <summary>Composes a complete 320x200 frame (room, actors, text, interface, cursor) into a <see cref="Canvas"/>.</summary>
public static class Renderer
{
    /// <summary>Draws the current world state into <paramref name="f"/>.</summary>
    public static void Compose(World w, Canvas f)
    {
        f.Clear(P.Ink);
        switch (w.Mode)
        {
            case Mode.Title: DrawTitle(w, f); break;
            case Mode.Ended: DrawEnd(w, f); break;
            default: DrawPlaying(w, f); break;
        }
        DrawQuitDialog(w, f);
        DrawToast(w, f);
        DrawCursor(w, f);
    }

    private static void DrawQuitDialog(World w, Canvas f)
    {
        if (!w.ConfirmQuit) return;
        f.Rect(90, 70, 140, 44, P.Navy); f.Frame(90, 70, 140, 44, P.Lamp);
        PixelFont.DrawCentered(f, "Quit the game?", 160, 82, P.White);
        PixelFont.DrawCentered(f, "Y = quit     N = keep playing", 160, 98, P.Haze);
    }

    private static void DrawToast(World w, Canvas f)
    {
        if (w.Toast is { } t && w.ToastTime > 0) PixelFont.Draw(f, t, 4, 3, P.Lamp, P.Ink);
    }

    private static void DrawPlaying(World w, Canvas f)
    {
        if (w.Room is null) return;
        DrawScene(w, f);
        DrawHud(w, f, null);
    }

    private static void DrawScene(World w, Canvas f)
    {
        var room = w.Room;
        float t = w.Time;

        Array.Copy(room.Background.Px, f.Px, World.W * World.PlayH);
        room.Animate(f, t);

        foreach (var a in DrawOrder(w))
            f.BlitScaled(a.Frame, (int)MathF.Round(a.X), (int)MathF.Round(a.Y), room.ScaleAt(a.Y) * a.SpriteScale, a.FaceLeft);

        room.AnimateFront(f, t);
        if (room.Fog > 0) DrawFog(f, room.Fog, t);
        f.Brightness(w.Brightness, 0, World.PlayH);
    }

    private static IEnumerable<Actor> DrawOrder(World w)
    {
        var drawables = new List<Actor> { w.Wren };
        foreach (var a in w.Room.Actors) if (a.Visible) drawables.Add(a);
        return drawables.OrderBy(a => a.Y);
    }

    /// <summary>Score line, text boxes and the verb/inventory bar. Item icons are collected in <paramref name="icons"/> instead of drawn when it is given.</summary>
    private static void DrawHud(World w, Canvas f, List<(string Item, int X, int Y)>? icons)
    {
        if (w.Brightness > 0.5f)
        {
            PixelFont.Draw(f, $"Score: {w.Score} of {World.MaxScore}", 316 - PixelFont.Width($"Score: {w.Score} of {World.MaxScore}"), 3, P.White, P.Ink);
            DrawText(w, f);
        }
        DrawUi(w, f, icons);
    }

    private static void DrawFog(Canvas f, float density, float t)
    {
        for (int y = 0; y < World.PlayH; y++)
        {
            float d = density * (0.55f + 0.45f * MathF.Sin(y * 0.09f + t * 0.35f)) * (0.6f + 0.4f * (1 - y / (float)World.PlayH));
            int level = (int)(d * 16);
            if (level <= 0) continue;
            int shift = (int)(t * 4) + y / 6;
            for (int x = 0; x < World.W; x++)
            {
                if (Canvas.BayerAt(x + shift, y) >= level) continue;
                var p = f.Px[y * World.W + x];
                f.Px[y * World.W + x] = Color.Lerp(p, P.Fog, 0.55f);
            }
        }
    }

    private static void DrawText(World w, Canvas f)
    {
        if (w.Box is not { } b) return;
        int lineW = b.Lines.Max(PixelFont.Width);
        int th = b.Lines.Count * PixelFont.LineHeight;
        switch (b.Kind)
        {
            case BoxKind.Speech when b.Who is { } a:
            {
                int top = (int)(a.Y - a.Frame.H * w.Room.ScaleAt(a.Y) * a.SpriteScale) - 5 - th;
                int x = Math.Clamp((int)a.X - lineW / 2, 3, World.W - 3 - lineW);
                int y = Math.Max(14, top);
                for (int i = 0; i < b.Lines.Count; i++)
                    PixelFont.Draw(f, b.Lines[i], x + (lineW - PixelFont.Width(b.Lines[i])) / 2, y + i * PixelFont.LineHeight, b.Color, P.Ink);
                break;
            }
            case BoxKind.Voice:
                for (int i = 0; i < b.Lines.Count; i++)
                    PixelFont.DrawCentered(f, b.Lines[i], World.W / 2, 14 + i * PixelFont.LineHeight, b.Color, P.Ink);
                break;
            default:
            {
                int bw = lineW + 14, bh = th + 8;
                int x = (World.W - bw) / 2, y = 12;
                f.Rect(x + 2, y + 2, bw, bh, P.Navy);
                f.Rect(x, y, bw, bh, P.White);
                f.Frame(x, y, bw, bh, P.Ink);
                f.Frame(x + 2, y + 2, bw - 4, bh - 4, P.Haze);
                for (int i = 0; i < b.Lines.Count; i++)
                    PixelFont.Draw(f, b.Lines[i], x + 7, y + 5 + i * PixelFont.LineHeight, P.Ink);
                break;
            }
        }
    }

    private static void DrawUi(World w, Canvas f, List<(string Item, int X, int Y)>? icons)
    {
        f.Rect(0, World.PlayH, World.W, World.H - World.PlayH, P.UiBg);
        f.Rect(0, World.PlayH, World.W, 1, P.UiEdge);
        f.Rect(0, World.PlayH + 1, World.W, 1, P.Navy);

        if (w.Choice is { } ch)
        {
            int hover = w.ChoiceRowAt(w.MouseX, w.MouseY);
            for (int i = 0; i < ch.Options.Length; i++)
            {
                bool h = i == hover;
                PixelFont.Draw(f, (h ? "> " : "  ") + ch.Options[i], 6, 147 + i * 10, h ? P.Lamp : P.UiText);
            }
            return;
        }

        string sentence = w.Sentence();
        PixelFont.DrawCentered(f, sentence, World.W / 2, 148, w.Busy ? P.Haze : P.Lamp);

        string[] names = ["Look", "Take", "Use", "Open", "Talk", "Give"];
        var hv = World.VerbAt(w.MouseX, w.MouseY);
        for (int i = 0; i < 6; i++)
        {
            int bx = 6 + i % 3 * 48, by = 159 + i / 3 * 17;
            bool sel = w.SelVerb == (Verb)i;
            f.Rect(bx, by, 44, 15, sel ? P.Slate : (hv == (Verb)i && !w.Busy ? P.Indigo : P.Navy));
            f.Frame(bx, by, 44, 15, sel ? P.Lamp : P.UiEdge);
            PixelFont.DrawCentered(f, names[i], bx + 22, by + 4, sel ? P.Lamp : (w.Busy ? P.Haze : P.UiText));
        }

        f.Frame(152, 156, 164, 42, P.UiEdge);
        for (int s = 0; s < 16; s++)
        {
            int sx = 154 + s % 8 * 20, sy = 158 + s / 8 * 20;
            bool has = s < w.Inventory.Count;
            bool sel = has && w.Inventory[s] == w.SelItem;
            f.Rect(sx, sy, 19, 19, sel ? P.Slate : P.Navy);
            f.Frame(sx, sy, 19, 19, sel ? P.Lamp : P.Indigo);
            if (has) { if (icons is null) f.Blit(Items.Get(w.Inventory[s]).Icon, sx + 1, sy + 1); else icons.Add((w.Inventory[s], sx + 1, sy + 1)); }
        }
    }

    private static void DrawCursor(World w, Canvas f, List<(string Item, int X, int Y)>? icons = null)
    {
        int x = w.MouseX, y = w.MouseY;
        if (x < 0 || y < 0 || x >= World.W || y >= World.H) return;
        bool hot = w.Mode == Mode.Playing && !w.Busy && (w.HotspotAt(x, y) is not null || (y >= World.PlayH && World.SlotAt(x, y) is >= 0 and var s && s < w.Inventory.Count) || World.VerbAt(x, y) is not null);
        var fill = hot ? P.Lamp : P.White;
        if (w.SelItem is { } it && y < World.PlayH + 40) { if (icons is null) f.Blit(Items.Get(it).Icon, x + 4, y + 4); else icons.Add((it, x + 4, y + 4)); }
        f.Poly(P.Ink, (x - 1, y - 1), (x + 9, y + 6), (x + 5, y + 7), (x + 7, y + 12), (x + 4, y + 13), (x + 2, y + 8), (x - 1, y + 11));
        f.Poly(fill, (x, y), (x + 7, y + 6), (x + 3, y + 6), (x + 5, y + 10), (x + 4, y + 10), (x + 2, y + 6), (x, y + 8));
    }

    // ---- title and ending cards ----------------------------------------------------

    /// <summary>Paints the static title/ending backdrop (sky, sea and lighthouse with its lamp lit) for the Fancy image generator.</summary>
    public static void PaintBackdrop(Canvas f) => DrawSky(f, 0, lit: true, beam: false);

    private static void DrawSky(Canvas f, float t, bool lit, bool beam = true)
    {
        f.VGrad(0, 0, World.W, 120, P.Ink, P.Navy, P.Indigo, P.Slate);
        f.Speckle(0, 0, World.W, 80, P.White, 60, 7);
        f.VGrad(0, 120, World.W, 80, P.SeaDeep, P.Navy);
        for (int i = 0; i < 40; i++)
        {
            int y = 122 + i * 2;
            int x = (int)((i * 53 + t * (8 + i % 5)) % 360) - 20;
            f.Rect(x, y, 12 + i % 9, 1, P.Sea);
        }
        // lighthouse
        f.Poly(P.StoneDark, (200, 200), (212, 100), (244, 100), (258, 200));
        f.Poly(P.Navy, (208, 150), (214, 150), (214, 120), (208, 120));
        for (int i = 0; i < 4; i++) f.Rect(212 + i % 2, 100 + i * 22, 33 - i * 3, 11, i % 2 == 0 ? P.Red : P.White);
        f.Rect(210, 94, 36, 6, P.StoneDark);
        f.Rect(214, 74, 28, 20, lit ? P.Lamp : P.Navy);
        f.Poly(P.StoneDark, (210, 74), (246, 74), (228, 62));
        if (lit && beam) DrawBeam(f, t);
    }

    private static void DrawBeam(Canvas f, float t)
    {
        {
            float cos = MathF.Cos(t * 0.7f);
            int dir = cos >= 0 ? 1 : -1;
            int len = (int)(MathF.Abs(cos) * 230) + 8;
            for (int k = 6; k < len; k++)
            {
                int hw = 2 + k / 7;
                f.Dither(228 + dir * k, 84 - hw, 1, hw * 2, default, P.Lamp, Math.Max(2, 8 - k / 40));
            }
        }
    }

    private static void DrawTitle(World w, Canvas f)
    {
        DrawSky(f, w.Time, lit: true);
        DrawTitleText(w, f);
    }

    private static void DrawTitleText(World w, Canvas f)
    {
        PixelFont.DrawCentered(f, "THE LAMP OF", 100, 14, P.Lamp, P.Ink, 2);
        PixelFont.DrawCentered(f, "BRINEWICK", 100, 34, P.White, P.Ink, 3);
        PixelFont.DrawCentered(f, "A point-and-click adventure", 100, 66, P.Haze, P.Ink);
        if ((int)(w.Time * 1.6f) % 2 == 0) PixelFont.DrawCentered(f, "Click to begin", 160, 160, P.White, P.Ink);
        PixelFont.DrawCentered(f, "Left-click: do the obvious. Right-click: look.", 160, 178, P.Haze, P.Ink);
        PixelFont.DrawCentered(f, "F1: help   F2: hint   F10: fancy   F11: fullscreen", 160, 188, P.Haze, P.Ink);
    }

    private static void DrawEnd(World w, Canvas f)
    {
        DrawSky(f, w.Time, lit: true);
        DrawEndText(w, f);
    }

    private static void DrawEndText(World w, Canvas f)
    {
        PixelFont.DrawCentered(f, "THE END", 160, 20, P.Lamp, P.Ink, 4);
        PixelFont.DrawCentered(f, $"Final score: {w.Score} of {World.MaxScore}", 160, 66, P.White, P.Ink, 1);
        PixelFont.DrawCentered(f, w.Score >= World.MaxScore ? "A perfect keeper's record." : "Every light has more stories. Try for 100.", 160, 80, P.Haze, P.Ink);
        string[] epilogue =
        [
            "By dawn the fog had lifted and the Mary Alder",
            "docked safely, her hold full of new lanterns",
            "for every window in Brinewick. Keeper Pell kept",
            "the light, Wren kept the apprenticeship, Bram kept",
            "his pipe, and Maud kept her cat.",
        ];
        for (int i = 0; i < epilogue.Length; i++) PixelFont.DrawCentered(f, epilogue[i], 160, 104 + i * 11, P.White, P.Ink);
        PixelFont.DrawCentered(f, "Thanks for playing. Click to exit.", 160, 184, P.Haze, P.Ink);
    }

    // ---- Fancy mode ------------------------------------------------------------------------

    private static readonly Canvas Layer = new(World.W, World.H);
    private static readonly Canvas Overlay = new(World.W, World.H);

    /// <summary>
    /// Composes the Fancy version of the frame into <paramref name="hi"/>, which must be <c>World.W * 4</c> by <c>World.H * 4</c>.
    /// Rooms, characters and items come from the pre-rendered textured images; animated effects, text and the interface are
    /// still drawn by the pixel renderer and laid on top. Anything missing from the image set falls back to the pixel art.
    /// </summary>
    public static void ComposeFancy(World w, Canvas hi)
    {
        const int K = Stylizer.K;
        hi.Clear(P.Ink);
        Overlay.Clear(default);
        var icons = new List<(string Item, int X, int Y)>();

        switch (w.Mode)
        {
            case Mode.Title:
            case Mode.Ended:
                Backdrop(hi, w);
                Layer.Clear(default);
                Canvas.NoDither = true;
                DrawBeam(Layer, w.Time);
                Canvas.NoDither = false;
                FancyCompositor.OverlaySmooth(hi, Layer);
                if (w.Mode == Mode.Title) DrawTitleText(w, Overlay); else DrawEndText(w, Overlay);
                break;
            default:
                if (w.Room is { } room)
                {
                    DrawFancyScene(w, room, hi);
                    DrawHud(w, Overlay, icons);
                }
                break;
        }

        DrawQuitDialog(w, Overlay);
        DrawToast(w, Overlay);
        FancyCompositor.OverlayCrisp(hi, Overlay);
        foreach (var (item, x, y) in icons)
        {
            if (FancyAssets.Item(item) is { } img) FancyCompositor.Icon(hi, img, x * K, y * K);
            else FancyCompositor.OverlayCrisp(hi, IconLayer(item, x, y));
        }

        Overlay.Clear(default);
        DrawCursor(w, Overlay, icons = []);
        foreach (var (item, x, y) in icons)
            if (FancyAssets.Item(item) is { } img) FancyCompositor.Icon(hi, img, x * K, y * K);
            else FancyCompositor.OverlayCrisp(hi, IconLayer(item, x, y));
        FancyCompositor.OverlayCrisp(hi, Overlay);
    }

    private static Canvas IconLayer(string item, int x, int y)
    {
        Layer.Clear(default);
        Layer.Blit(Items.Get(item).Icon, x, y);
        return Layer;
    }

    private static void Backdrop(Canvas hi, World w)
    {
        if (FancyAssets.Title() is { } img) Array.Copy(img.Px, hi.Px, Math.Min(img.Px.Length, hi.Px.Length));
        else
        {
            var lo = new Canvas(World.W, World.H);
            DrawSky(lo, w.Time, lit: true, beam: false);
            FancyCompositor.Enlarge(lo, hi);
        }
    }

    private static void DrawFancyScene(World w, Room room, Canvas hi)
    {
        const int K = Stylizer.K;
        float t = w.Time;
        int rows = World.PlayH * K;

        if (FancyAssets.Room(room.Id) is { } bg) Array.Copy(bg.Px, hi.Px, Math.Min(bg.Px.Length, rows * hi.W));
        else FancyCompositor.Enlarge(room.Background, hi);

        Layer.Clear(default);
        Canvas.NoDither = true;
        room.Animate(Layer, t);
        Canvas.NoDither = false;
        FancyCompositor.OverlaySmooth(hi, Layer);

        if (room.Fog > 0) FancyCompositor.Fog(hi, room.Fog, t, rows);

        foreach (var a in DrawOrder(w))
        {
            float scale = room.ScaleAt(a.Y) * a.SpriteScale;
            if (FancyAssets.Sprite(a.Id, a.FrameIndex) is { } spr)
                FancyCompositor.Sprite(hi, spr, a.X * K, a.Y * K, scale, a.FaceLeft);
            else
            {
                Layer.Clear(default);
                Layer.BlitScaled(a.Frame, (int)MathF.Round(a.X), (int)MathF.Round(a.Y), scale, a.FaceLeft);
                FancyCompositor.OverlayCrisp(hi, Layer);
            }
        }

        Layer.Clear(default);
        Canvas.NoDither = true;
        room.AnimateFront(Layer, t);
        Canvas.NoDither = false;
        FancyCompositor.OverlaySmooth(hi, Layer);

        if (w.Brightness < 0.999f) hi.Brightness(w.Brightness, 0, rows);
    }
}
