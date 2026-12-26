using Aetherfall.Client.Gfx;
using Aetherfall.Client.Ui;
using CardGame.Core;
using Microsoft.Xna.Framework;

namespace Aetherfall.Client.Screens;

public sealed class MainMenuScreen : Screen
{
    private readonly Button _play, _build, _how, _quit;
    private float _t;

    public MainMenuScreen(App app) : base(app)
    {
        int x = App.VW / 2 - 170, y = 430;
        _play = new Button(new Rectangle(x, y, 340, 56), "Play vs AI") { Accent = new Color(214, 120, 60) };
        _build = new Button(new Rectangle(x, y + 70, 340, 56), "Deck Builder");
        _how = new Button(new Rectangle(x, y + 140, 340, 56), "How to Play");
        _quit = new Button(new Rectangle(x, y + 210, 340, 56), "Quit") { Accent = new Color(120, 70, 80) };
    }

    public override void Update(float dt, InputState input)
    {
        _t += dt; Backdrop.Update(dt);
        Layout(App.Painter.IsFancy);
        if (_play.Update(input)) App.Go(new DeckSelectScreen(App));
        if (_build.Update(input)) App.Go(new DeckBuilderScreen(App, new DeckList { Name = "My Deck" }));
        if (_how.Update(input)) App.Go(new HowToPlayScreen(App));
        if (_quit.Update(input) || input.KeyPressed(Microsoft.Xna.Framework.Input.Keys.Escape)) App.QuitRequested = true;
    }

    public override void Draw(Gx d)
    {
        Layout(d.IsFancy);
        if (d.IsFancy)
        {
            DrawFancy(d);
            return;
        }

        Backdrop.Paint(d);
        var title = "AETHERFALL II";
        int dot = 9;
        int w = d.Font.Measure(title, dot);
        var pos = new Vector2((App.VW - w) / 2f, 128 + MathF.Sin(_t * 1.4f) * 5);
        // Chromatic echo, like a signal from the other side of the rift.
        float split = 3 + MathF.Sin(_t * 2.2f) * 2;
        d.Font.Draw(d.Sb, title, pos + new Vector2(-split, 0), new Color(60, 220, 220) * 0.55f, dot);
        d.Font.Draw(d.Sb, title, pos + new Vector2(split, 0), new Color(230, 60, 200) * 0.55f, dot);
        d.Font.Draw(d.Sb, title, pos, new Color(246, 220, 150), dot);
        d.TextC(GameInfo.Subtitle.ToUpperInvariant(), new Rectangle(0, 232, App.VW, 40), new Color(200, 190, 245), 4, shadow: true);
        for (int i = 0; i < 6; i++)
        {
            var f = (Faction)(i + 1);
            var c = new Vector2(App.VW / 2f + (i - 2.5f) * 108, 332);
            var col = Gx.FactionColor(f);
            d.GlowAt(c, 52, col * 0.5f);
            for (int k = 0; k < 6; k++)
            {
                float a = k * MathF.PI / 3 + _t * (i % 2 == 0 ? 0.6f : -0.6f);
                float b = a + MathF.PI / 3;
                d.Line(c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 42, c + new Vector2(MathF.Cos(b), MathF.Sin(b)) * 42, 1, col * 0.7f);
            }
            CardArt.Glyph(d, f, c, 46 + MathF.Sin(_t * 2 + i) * 4, col);
        }
        d.TextC($"{App.Db.Cards.Count} cards - 6 factions - 13 keywords", new Rectangle(0, 392, App.VW, 20), Gx.Dim, 2);
        _play.Draw(d, 3); _build.Draw(d, 3); _how.Draw(d, 3); _quit.Draw(d, 3);
        d.TextC("An original game. All names, art, music and rules are made for this project.", new Rectangle(0, App.VH - 24, App.VW, 16), new Color(120, 120, 150), 1);
        d.TextC($"v{GameInfo.Version}", new Rectangle(20, App.VH - 24, 130, 16), new Color(120, 120, 150), 1);
    }

    private void Layout(bool fancy)
    {
        int x = fancy ? 92 : App.VW / 2 - 170;
        int y = fancy ? 416 : 430;
        int width = fancy ? 420 : 340;
        int step = fancy ? 65 : 70;
        _play.Rect = new Rectangle(x, y, width, 56);
        _build.Rect = new Rectangle(x, y + step, width, 56);
        _how.Rect = new Rectangle(x, y + 2 * step, width, 56);
        _quit.Rect = new Rectangle(x, y + 3 * step, width, 56);
    }

    private void DrawFancy(Gx d)
    {
        float t = d.Time;
        d.Fancy.Title.Draw(App.Input.Mouse.ToVector2());
        var seal = new Vector2(115, 108);
        d.GlowAt(seal, 52, FancyVisual.Teal * 0.65f);
        d.RingAt(seal, 21, FancyVisual.Brass * 0.62f);
        d.Dia(seal, 42, t * 0.22f, FancyVisual.Teal * 0.65f);
        d.Dia(seal, 13, MathHelper.PiOver4, FancyVisual.Brass);
        d.Line(new Vector2(146, 108), new Vector2(512, 108), 1, FancyVisual.Brass * 0.56f);

        // The series name, with a slow shimmer behind it, then the sequel numeral.
        float sweep = (t * 0.22f) % 1.6f;
        d.GlowAt(new Vector2(90 + sweep * 460, 182), 90, new Color(255, 215, 150) * 0.22f);
        d.Font.DrawShadow(d.Sb, "AETHERFALL", new Vector2(90, 148), new Color(252, 224, 169), 8, Color.Black * 0.5f);
        int end = 90 + d.Font.Measure("AETHERFALL", 8);
        var numeral = new Vector2(end + 26, 148);
        d.GlowAt(numeral + new Vector2(30, 40), 90, new Color(235, 90, 215) * (0.3f + 0.14f * MathF.Sin(t * 1.8f)));
        d.Font.DrawShadow(d.Sb, "II", numeral, new Color(255, 190, 240), 8, Color.Black * 0.5f);

        d.Line(new Vector2(92, 252), new Vector2(140, 252), 2, FancyVisual.Teal);
        d.Font.DrawShadow(d.Sb, GameInfo.Subtitle.ToUpperInvariant(), new Vector2(156, 236), new Color(180, 245, 240), 4, Color.Black * 0.6f);
        int sub = 156 + d.Font.Measure(GameInfo.Subtitle.ToUpperInvariant(), 4);
        d.Line(new Vector2(sub + 16, 252), new Vector2(sub + 64, 252), 2, FancyVisual.Teal);
        d.Text("The fallen moon is waking", new Vector2(94, 290), Gx.Ink, 2);

        for (int i = 0; i < 6; i++)
        {
            var faction = (Faction)(i + 1);
            var color = Gx.FactionColor(faction);
            var center = new Vector2(114 + i * 63, 354);
            float pulse = 0.5f + 0.5f * MathF.Sin(t * 1.6f - i * 0.8f);
            d.GlowAt(center, 24 + pulse * 10, color * (0.4f + pulse * 0.3f));
            CardArt.Glyph(d, faction, center, 24, color);
        }

        d.Fancy.DrawButton(_play.Rect, _play.Label, FancyVisual.Brass, _play.Enabled, _play.Hover, 3);
        _build.Draw(d, 2);
        _how.Draw(d, 2);
        _quit.Draw(d, 2);
        d.Text($"v{GameInfo.Version}   -   {App.Db.Cards.Count} cards   -   M mutes", new Vector2(94, 841), Gx.Dim, 1);
    }
}
