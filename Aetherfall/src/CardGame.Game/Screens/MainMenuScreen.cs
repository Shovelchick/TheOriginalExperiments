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
        var title = "AETHERFALL";
        int dot = 9;
        int w = d.Font.Measure(title, dot);
        var pos = new Vector2((App.VW - w) / 2f, 150 + MathF.Sin(_t * 1.4f) * 5);
        d.Font.Draw(d.Sb, title, pos + new Vector2(5, 7), new Color(0, 0, 0, 160), dot);
        d.Font.Draw(d.Sb, title, pos, new Color(246, 220, 150), dot);
        d.TextC("A TRADING CARD GAME OF THE FALLEN MOON", new Rectangle(0, 262, App.VW, 24), new Color(190, 180, 230), 2);
        // Faction glyph row.
        for (int i = 0; i < 5; i++)
        {
            var f = (Faction)(i + 1);
            var c = new Vector2(App.VW / 2f + (i - 2) * 110, 350);
            d.GlowAt(c, 52, Gx.FactionColor(f) * 0.5f);
            CardArt.Glyph(d, f, c, 64, Gx.FactionColor(f));
        }
        d.TextC($"{App.Db.Cards.Count} cards - 5 factions - 12 keywords", new Rectangle(0, 392, App.VW, 20), Gx.Dim, 2);
        _play.Draw(d, 3); _build.Draw(d, 3); _how.Draw(d, 3); _quit.Draw(d, 3);
        d.TextC("Aetherfall is an original game. All names, art and rules are made for this project.", new Rectangle(0, App.VH - 24, App.VW, 16), new Color(120, 120, 150), 1);
        d.TextC($"v{GameInfo.Version}", new Rectangle(App.VW - 140, App.VH - 24, 130, 16), new Color(120, 120, 150), 1);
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
        d.Fancy.Backdrop(menu: true);
        var seal = new Vector2(115, 160);
        d.GlowAt(seal, 52, FancyVisual.Teal * 0.65f);
        d.RingAt(seal, 21, FancyVisual.Brass * 0.62f);
        d.Dia(seal, 42, d.Fancy.Time * 0.22f, FancyVisual.Teal * 0.65f);
        d.Dia(seal, 13, MathHelper.PiOver4, FancyVisual.Brass);
        d.Line(new Vector2(146, 160), new Vector2(512, 160), 1, FancyVisual.Brass * 0.56f);
        d.Font.DrawShadow(d.Sb, "AETHERFALL", new Vector2(90, 200), new Color(252, 224, 169), 8, Color.Black * 0.38f);
        d.Text("A trading card game of the fallen moon", new Vector2(94, 288), Gx.Ink, 2);

        for (int i = 0; i < 5; i++)
        {
            var faction = (Faction)(i + 1);
            var color = Gx.FactionColor(faction);
            var center = new Vector2(114 + i * 63, 351);
            d.GlowAt(center, 24, color * 0.54f);
            CardArt.Glyph(d, faction, center, 24, color);
        }

        d.Fancy.DrawButton(_play.Rect, _play.Label, FancyVisual.Brass, _play.Enabled, _play.Hover, 3);
        _build.Draw(d, 2);
        _how.Draw(d, 2);
        _quit.Draw(d, 2);
        d.Text($"v{GameInfo.Version}", new Vector2(94, 841), Gx.Dim, 1);
    }
}
