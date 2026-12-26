using Aetherfall.Client.Gfx;
using Aetherfall.Client.Ui;
using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Aetherfall.Client.Screens;

public sealed class DeckSelectScreen : Screen
{
    private sealed record Entry(DeckList Deck, bool Premade);

    private List<Entry> _mine = [];
    private readonly List<DeckList> _opponents = [.. PremadeDecks.All];
    private int _selMine, _selOpp = -1;      // -1 = random opponent
    private int _scrollMine;
    private readonly Button _start, _edit, _back, _newDeck;
    private string _message = "";

    public DeckSelectScreen(App app) : base(app)
    {
        _start = new Button(new Rectangle(App.VW - 360, App.VH - 90, 300, 56), "Start Match") { Accent = new Color(214, 120, 60) };
        _edit = new Button(new Rectangle(App.VW - 700, App.VH - 90, 320, 56), "Edit in Deck Builder");
        _newDeck = new Button(new Rectangle(App.VW - 940, App.VH - 90, 220, 56), "New Deck");
        _back = new Button(new Rectangle(60, App.VH - 90, 200, 56), "Back") { Accent = new Color(120, 70, 80) };
        Reload();
    }

    private void Reload()
    {
        _mine = PremadeDecks.All.Select(d => new Entry(d, true)).Concat(DeckStore.LoadAll().Select(d => new Entry(d, false))).ToList();
        _selMine = Math.Clamp(_selMine, 0, _mine.Count - 1);
    }

    public override void OnEnter() => Reload();

    private const int RowH = 46, ListTop = 120, VisibleRows = 12;

    private Rectangle MineRow(int i) => new(60, ListTop + (i - _scrollMine) * RowH, 480, RowH - 4);
    private Rectangle OppRow(int i) => new(App.VW - 540, ListTop + i * RowH, 480, RowH - 4);

    public override void Update(float dt, InputState input)
    {
        Backdrop.Update(dt);
        if (input.Mouse.X < 560) _scrollMine = Math.Clamp(_scrollMine - Math.Sign(input.Wheel), 0, Math.Max(0, _mine.Count - VisibleRows));
        for (int i = 0; i < _mine.Count; i++)
        {
            var r = MineRow(i);
            if (i >= _scrollMine && i < _scrollMine + VisibleRows && input.LeftPressed && r.Contains(input.Mouse)) _selMine = i;
        }
        for (int i = -1; i < _opponents.Count; i++)
        {
            var r = OppRow(i + 1);
            if (input.LeftPressed && r.Contains(input.Mouse)) _selOpp = i;
        }
        var sel = _mine[_selMine];
        var errors = sel.Deck.Validate(App.Db);
        _start.Enabled = errors.Count == 0;
        if (_start.Update(input))
        {
            var opp = _selOpp >= 0 ? _opponents[_selOpp] : _opponents[App.Random.Next(_opponents.Count)];
            App.Go(new MatchScreen(App, sel.Deck, opp, (ulong)Environment.TickCount64 ^ 0xA5A5A5UL));
        }
        if (_edit.Update(input))
        {
            var copy = sel.Deck.Clone();
            if (sel.Premade) copy.Name = sel.Deck.Name + " (copy)";
            App.Go(new DeckBuilderScreen(App, copy));
        }
        if (_newDeck.Update(input)) App.Go(new DeckBuilderScreen(App, new DeckList { Name = "My Deck" }));
        if (_back.Update(input) || input.KeyPressed(Keys.Escape)) App.Go(new MainMenuScreen(App));
        _message = errors.Count > 0 ? errors[0] : "";
    }

    public override void Draw(Gx d)
    {
        if (d.IsFancy) d.Fancy.Backdrop();
        else Backdrop.Paint(d, 0.85f);
        d.TextC("CHOOSE YOUR DECKS", new Rectangle(0, 24, App.VW, 40), Gx.Gold, 4, shadow: true);
        d.Text("YOUR DECK", new Vector2(60, 88), Gx.Ink, 2);
        d.Text("OPPONENT", new Vector2(App.VW - 540, 88), Gx.Ink, 2);

        for (int i = _scrollMine; i < Math.Min(_mine.Count, _scrollMine + VisibleRows); i++)
        {
            var e = _mine[i]; var r = MineRow(i);
            DeckRow(d, r, e.Deck, i == _selMine, e.Premade ? "premade" : "saved");
        }
        if (_mine.Count > VisibleRows) d.Text($"{_scrollMine + 1}-{Math.Min(_mine.Count, _scrollMine + VisibleRows)} of {_mine.Count} (mouse wheel)", new Vector2(60, ListTop + VisibleRows * RowH + 4), Gx.Dim, 1);

        // Opponent list: "Random" then premade
        DeckRow(d, OppRow(0), new DeckList { Name = "Random premade deck", Blurb = "" }, _selOpp == -1, "");
        for (int i = 0; i < _opponents.Count; i++) DeckRow(d, OppRow(i + 1), _opponents[i], _selOpp == i, "premade");

        // Detail panel
        var sel = _mine[_selMine].Deck;
        var panel = new Rectangle(580, 100, 440, 640);
        if (d.IsFancy) d.Fancy.Panel(panel, FancyVisual.Brass);
        else d.Panel(panel, Gx.PanelFill, new Color(120, 100, 200), 6);
        d.TextC(sel.Name, new Rectangle(panel.X, panel.Y + 8, panel.Width, 30), Gx.Ink, 3, shadow: true);
        if (sel.Faction is not null && Enum.TryParse<Faction>(sel.Faction, out var f))
            CardArt.Glyph(d, f, new Vector2(panel.Center.X, panel.Y + 80), 70, Gx.FactionColor(f));
        d.Font.DrawWrapped(d.Sb, sel.Blurb, new Rectangle(panel.X + 16, panel.Y + 124, panel.Width - 32, 60), Gx.Dim, 2);
        d.Text($"{sel.Count}/{DeckList.Size} cards", new Vector2(panel.X + 16, panel.Y + 196), sel.Count == DeckList.Size ? new Color(140, 230, 150) : new Color(255, 140, 120), 2);
        DeckStats.Draw(d, App.Db, sel, new Rectangle(panel.X + 16, panel.Y + 226, panel.Width - 32, 180));
        // Top cards (by rarity/cost)
        var top = sel.Cards.Select(kv => (def: App.Db.TryGet(kv.Key, out var cd) ? cd : null, n: kv.Value)).Where(x => x.def is not null)
            .OrderByDescending(x => (int)x.def!.Rarity).ThenByDescending(x => x.def!.Cost).Take(9).ToList();
        int y = panel.Y + 420;
        d.Text("Key cards", new Vector2(panel.X + 16, y), Gx.Ink, 2); y += 22;
        foreach (var (def, n) in top)
        {
            d.Disc(new Vector2(panel.X + 24, y + 6), 4, Gx.RarityColor(def!.Rarity));
            d.Text($"{n}x {def.Name}", new Vector2(panel.X + 36, y), Gx.Ink, 1);
            y += 17;
        }
        if (_message.Length > 0) d.TextC(_message, new Rectangle(280, App.VH - 150, 1000, 24), new Color(255, 150, 130), 2);
        _start.Draw(d, 3); _edit.Draw(d); _newDeck.Draw(d); _back.Draw(d);
    }

    private void DeckRow(Gx d, Rectangle r, DeckList deck, bool selected, string tag)
    {
        Faction? f = deck.Faction is not null && Enum.TryParse<Faction>(deck.Faction, out var ff) ? ff : null;
        var col = f is { } fv ? Gx.FactionColor(fv) : new Color(150, 150, 190);
        if (d.IsFancy) d.Fancy.Chip(r, col, selected);
        else d.Panel(r, selected ? col * 0.45f : new Color(20, 20, 34, 220), selected ? Color.White : col * 0.7f, 4);
        if (f is { } fx) CardArt.Glyph(d, fx, new Vector2(r.X + 24, r.Center.Y), 28, col);
        d.Text(d.Font.Truncate(deck.Name, r.Width - 150, 2), new Vector2(r.X + 50, r.Center.Y - 7), Gx.Ink, 2);
        if (tag.Length > 0) d.Text(tag, new Vector2(r.Right - 76, r.Center.Y - 4), Gx.Dim, 1);
    }
}
