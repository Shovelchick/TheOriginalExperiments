using Aetherfall.Client.Gfx;
using Aetherfall.Client.Ui;
using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Aetherfall.Client.Screens;

public sealed class DeckBuilderScreen : Screen
{
    private const int Cols = 7, Rows = 4, CW = 118, CH = 165, Gap = 6, GridX = 346, GridY = 100;

    private DeckList _deck;
    private Faction? _factionFilter;
    private CardType? _typeFilter;
    private int _page;
    private List<CardDef> _filtered = [];
    private CardDef? _hover;
    private bool _editingName;
    private int _set;                // 0 = both sets
    internal bool EditingName => _editingName;
    private static readonly string[] SetNames = ["All sets", "Original", "Sequel"];
    private string _status = "Left-click a card to add it, right-click to remove it.";
    private bool _loadOpen;
    private List<DeckList> _loadList = [];
    private readonly List<(Rectangle r, Faction? f)> _factionTabs = [];
    private readonly List<(Rectangle r, CardType? t)> _typeTabs = [];
    private readonly Button _save, _load, _new, _clear, _back, _prev, _next, _fill;

    public DeckBuilderScreen(App app, DeckList deck, int set = 0) : base(app)
    {
        _deck = deck;
        _set = set;
        _save = new Button(new Rectangle(12, 700, 150, 40), "Save");
        _load = new Button(new Rectangle(172, 700, 150, 40), "Load");
        _new = new Button(new Rectangle(12, 748, 150, 40), "New");
        _clear = new Button(new Rectangle(172, 748, 150, 40), "Clear");
        _fill = new Button(new Rectangle(12, 796, 310, 40), "Auto-fill to 40");
        _back = new Button(new Rectangle(12, 848, 310, 40), "Back") { Accent = new Color(120, 70, 80) };
        _prev = new Button(new Rectangle(GridX, 800, 120, 36), "< Prev");
        _next = new Button(new Rectangle(GridX + 7 * (CW + Gap) - Gap - 120, 800, 120, 36), "Next >");
        for (int i = 0; i < 8; i++)
            _factionTabs.Add((new Rectangle(GridX + i * 108, 12, 104, 32), i == 0 ? null : i == 7 ? Faction.Unbound : (Faction)i));
        CardType?[] types = [null, CardType.Creature, CardType.Champion, CardType.Spell, CardType.Reaction, CardType.Relic, CardType.Location];
        for (int i = 0; i < 7; i++) _typeTabs.Add((new Rectangle(GridX + i * 108, 52, 104, 30), types[i]));
        Refilter();
    }

    private void Refilter()
    {
        _filtered = App.Db.Cards
            .Where(c => (_set == 0 || c.Set == _set) && (_factionFilter is null || c.Faction == _factionFilter) && (_typeFilter is null || c.Type == _typeFilter))
            .OrderBy(c => c.Faction).ThenBy(c => c.Cost).ThenBy(c => c.Name).ToList();
        _page = Math.Clamp(_page, 0, Math.Max(0, PageCount - 1));
    }

    private int PageCount => Math.Max(1, (_filtered.Count + Cols * Rows - 1) / (Cols * Rows));
    private static Rectangle SetTab => new(GridX + 7 * 108, 52, 104, 30);
    private Rectangle CardRect(int slot) => new(GridX + slot % Cols * (CW + Gap), GridY + slot / Cols * (CH + Gap), CW, CH);
    private static Rectangle NameBox(bool fancy) => new(12, fancy ? 46 : 12, 322, 34);
    private static Rectangle DeckRow(int index, bool fancy) =>
        fancy ? new Rectangle(12, 89 + index * 19, 322, 18) : new Rectangle(12, 56 + index * 21, 322, 20);

    private List<(string id, int n)> DeckRows() =>
        _deck.Cards.Where(kv => App.Db.TryGet(kv.Key, out _))
            .Select(kv => (id: kv.Key, n: kv.Value))
            .OrderBy(x => App.Db.Get(x.id).Cost).ThenBy(x => App.Db.Get(x.id).Name).ToList();

    public override void Update(float dt, InputState input)
    {
        Backdrop.Update(dt);
        if (_loadOpen) { UpdateLoad(input); return; }
        _hover = null;

        // Typing into the deck name.
        if (_editingName)
        {
            foreach (var ch in input.Typed)
            {
                if (ch == '\b') { if (_deck.Name.Length > 0) _deck.Name = _deck.Name[..^1]; }
                else if (ch is '\r' or '\n') _editingName = false;
                else if (ch >= ' ' && ch <= '~' && _deck.Name.Length < 28) _deck.Name += ch;
            }
            if (input.KeyPressed(Keys.Enter) || input.KeyPressed(Keys.Escape)) _editingName = false;
        }
        else if (input.KeyPressed(Keys.Escape)) { App.Go(new DeckSelectScreen(App)); return; }

        bool fancy = App.Painter.IsFancy;
        var nameBox = NameBox(fancy);
        if (input.LeftPressed) _editingName = nameBox.Contains(input.Mouse);

        foreach (var (r, f) in _factionTabs) if (input.LeftPressed && r.Contains(input.Mouse)) { _factionFilter = f; _page = 0; Refilter(); }
        foreach (var (r, t) in _typeTabs) if (input.LeftPressed && r.Contains(input.Mouse)) { _typeFilter = t; _page = 0; Refilter(); }

        if (input.LeftPressed && SetTab.Contains(input.Mouse)) { _set = (_set + 1) % 3; _page = 0; Refilter(); }

        // Grid
        int start = _page * Cols * Rows;
        for (int s = 0; s < Cols * Rows && start + s < _filtered.Count; s++)
        {
            var def = _filtered[start + s];
            if (!CardRect(s).Contains(input.Mouse)) continue;
            _hover = def;
            if (input.LeftPressed)
            {
                if (_deck.CountOf(def.Id) >= DeckList.MaxCopies) _status = $"Max {DeckList.MaxCopies} copies of {def.Name}.";
                else if (_deck.Count >= DeckList.Size) _status = "Deck is full (40 cards).";
                else { _deck.Add(def.Id); _status = $"Added {def.Name}."; App.Cue(Audio.Cue.Card); }
            }
            if (input.RightPressed && _deck.Remove(def.Id)) { _status = $"Removed {def.Name}."; App.Cue(Audio.Cue.Navigate); }
        }
        if (input.Mouse.X > GridX - 8 && input.Mouse.X < GridX + 7 * (CW + Gap) && input.Mouse.Y < 790 && input.Wheel != 0)
        { _page = Math.Clamp(_page - Math.Sign(input.Wheel), 0, PageCount - 1); }

        // Deck list rows
        var rows = DeckRows();
        for (int i = 0; i < rows.Count && i < 30; i++)
        {
            var rr = DeckRow(i, fancy);
            if (!rr.Contains(input.Mouse)) continue;
            _hover = App.Db.Get(rows[i].id);
            if (input.LeftPressed) { _deck.Remove(rows[i].id); _status = $"Removed {_hover.Name}."; App.Cue(Audio.Cue.Navigate); }
            else if (input.RightPressed && _deck.Count < DeckList.Size && _deck.CountOf(rows[i].id) < DeckList.MaxCopies)
            {
                _deck.Add(rows[i].id);
                App.Cue(Audio.Cue.Card);
            }
        }

        _prev.Enabled = _page > 0; _next.Enabled = _page < PageCount - 1;
        if (_prev.Update(input)) _page--;
        if (_next.Update(input)) _page++;
        if (_save.Update(input)) Save();
        if (_load.Update(input)) { _loadList = [.. PremadeDecks.All, .. DeckStore.LoadAll()]; _loadOpen = true; }
        if (_new.Update(input)) { _deck = new DeckList { Name = "My Deck" }; _status = "New empty deck."; }
        if (_clear.Update(input)) { _deck.Cards.Clear(); _status = "Deck cleared."; }
        if (_fill.Update(input)) AutoFill();
        if (_back.Update(input)) App.Go(new DeckSelectScreen(App));
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_deck.Name)) { _status = "Give the deck a name first."; return; }
        try
        {
            DeckStore.Save(_deck);
            var errs = _deck.Validate(App.Db);
            _status = errs.Count == 0 ? $"Saved '{_deck.Name}' - ready to play." : $"Saved '{_deck.Name}' (not yet playable: {errs[0]})";
        }
        catch (Exception ex) { _status = "Save failed: " + ex.Message; }
    }

    private void AutoFill()
    {
        // Fill with the most-represented faction's cards (cheap first), then neutral cards.
        var counts = _deck.Cards.Select(kv => (def: App.Db.Get(kv.Key), n: kv.Value)).GroupBy(x => x.def.Faction)
            .Where(g => g.Key != Faction.Unbound).OrderByDescending(g => g.Sum(x => x.n)).FirstOrDefault();
        var main = counts?.Key ?? _factionFilter ?? Faction.Cinderborn;
        var pool = App.Db.Cards.Where(c => c.Faction == main || c.Faction == Faction.Unbound)
            .OrderBy(c => c.Faction == main ? 0 : 1).ThenBy(c => Math.Abs(c.Cost - 3)).ThenBy(c => (int)c.Rarity).ThenBy(c => c.Id).ToList();
        int guard = 0;
        while (_deck.Count < DeckList.Size && guard++ < 5000)
            foreach (var c in pool) { if (_deck.Count >= DeckList.Size) break; if (_deck.CountOf(c.Id) < 2) _deck.Add(c.Id); }
        guard = 0;
        while (_deck.Count < DeckList.Size && guard++ < 5000)
            foreach (var c in pool) { if (_deck.Count >= DeckList.Size) break; _deck.Add(c.Id); }
        _status = $"Filled with {main.Title()} and Unbound cards.";
    }

    private void UpdateLoad(InputState input)
    {
        if (input.KeyPressed(Keys.Escape)) _loadOpen = false;
        for (int i = 0; i < _loadList.Count && i < 16; i++)
        {
            var r = new Rectangle(520, 140 + i * 40, 560, 36);
            if (!r.Contains(input.Mouse)) continue;
            if (input.LeftPressed) { _deck = _loadList[i].Clone(); _loadOpen = false; _status = $"Loaded '{_deck.Name}'."; }
            if (input.RightPressed && !PremadeDecks.All.Contains(_loadList[i])) { DeckStore.Delete(_loadList[i]); _loadList.RemoveAt(i); _status = "Deleted saved deck."; break; }
        }
        if (input.LeftPressed && !new Rectangle(500, 100, 600, 700).Contains(input.Mouse)) _loadOpen = false;
    }

    public override void Draw(Gx d)
    {
        var deckPanel = new Rectangle(6, 6, 334, d.IsFancy ? 894 - 6 : 680);
        var nameBox = NameBox(d.IsFancy);
        if (d.IsFancy)
        {
            d.Fancy.Backdrop();
            d.Fancy.Panel(deckPanel);
            d.Fancy.Panel(new Rectangle(340, 6, 884, 86));
            d.Fancy.Panel(new Rectangle(340, 94, 884, 754), fill: new Color(10, 18, 25));
            d.Fancy.Panel(nameBox, _editingName ? FancyVisual.Teal : FancyVisual.Edge, new Color(10, 17, 23));
            d.Text("Deck Builder", new Vector2(18, 17), FancyVisual.Brass, 3);
        }
        else
        {
            Backdrop.Paint(d, 0.55f);
            d.Panel(deckPanel, Gx.PanelFill, new Color(100, 90, 170), 5);
            d.Panel(nameBox, _editingName ? new Color(50, 44, 84) : new Color(24, 22, 40), _editingName ? Color.White : new Color(120, 110, 180), 3);
        }
        d.Text(d.Font.Truncate(_deck.Name + (_editingName && (int)(DateTime.Now.Millisecond / 500) % 2 == 0 ? "_" : ""), 300, 2), new Vector2(nameBox.X + 8, nameBox.Y + 10), Gx.Ink, 2);
        var rows = DeckRows();
        for (int i = 0; i < rows.Count && i < 30; i++)
        {
            var (id, n) = rows[i]; var def = App.Db.Get(id);
            var rr = DeckRow(i, d.IsFancy);
            bool hov = rr.Contains(App.Input.Mouse);
            var rowColor = d.IsFancy ? new Color(23, 35, 44) : Gx.FactionDark(def.Faction) * 0.9f;
            d.Rect(rr, hov ? Gx.FactionColor(def.Faction) * 0.5f : rowColor);
            d.Rect(new Rectangle(rr.X, rr.Y, 3, rr.Height), Gx.FactionColor(def.Faction));
            d.TextC(def.Cost.ToString(), new Rectangle(rr.X + 6, rr.Y, 18, rr.Height), Gx.Gold, 2);
            d.Text(d.Font.Truncate(def.Name, 230, 1), new Vector2(rr.X + 30, rr.Y + 6), Gx.Ink, 1);
            d.Disc(new Vector2(rr.Right - 44, rr.Center.Y), 3, Gx.RarityColor(def.Rarity));
            if (d.IsFancy) d.TextC("x" + n, new Rectangle(rr.Right - 34, rr.Y, 34, rr.Height), Gx.Ink, 2);
            else d.Text("x" + n, new Vector2(rr.Right - 30, rr.Y + 4), Gx.Ink, 2);
        }
        var errs = _deck.Validate(App.Db);
        bool ok = errs.Count == 0;
        d.TextC($"{_deck.Count}/{DeckList.Size} cards  {(ok ? "VALID" : "incomplete")}", new Rectangle(6, 672, 334, 20), ok ? new Color(140, 230, 150) : new Color(255, 170, 120), 2);
        _save.Draw(d); _load.Draw(d); _new.Draw(d); _clear.Draw(d); _fill.Draw(d); _back.Draw(d);

        // Filters
        string[] fn = ["All", "Cinderborn", "Tidecallers", "Thornwild", "Gravesong", "Sunforged", "Riftborn", "Unbound"];
        for (int i = 0; i < 8; i++)
        {
            var (r, f) = _factionTabs[i];
            bool sel = f == _factionFilter;
            var col = f is { } ff ? Gx.FactionColor(ff) : new Color(150, 140, 200);
            if (d.IsFancy) d.Fancy.Chip(r, f is null ? FancyVisual.Brass : col, sel);
            else d.Panel(r, sel ? col * 0.65f : col * 0.2f, sel ? Color.White : col * 0.8f, 3);
            d.TextC(fn[i], r, Gx.Ink, 1);
        }
        string[] tn = ["Any type", "Creature", "Champion", "Spell", "Reaction", "Relic", "Location"];
        for (int i = 0; i < 7; i++)
        {
            var (r, t) = _typeTabs[i];
            bool sel = t == _typeFilter;
            if (d.IsFancy) d.Fancy.Chip(r, FancyVisual.Teal, sel);
            else d.Panel(r, sel ? new Color(120, 100, 200) * 0.7f : new Color(30, 30, 50), sel ? Color.White : new Color(90, 80, 140), 3);
            d.TextC(tn[i], r, Gx.Ink, 1);
        }

        if (d.IsFancy) d.Fancy.Chip(SetTab, FancyVisual.Brass, _set != 0);
        else d.Panel(SetTab, new Color(70, 56, 30), Gx.Gold, 3);
        d.TextC(SetNames[_set], SetTab, Gx.Ink, 1);

        // Grid
        int start = _page * Cols * Rows;
        for (int s = 0; s < Cols * Rows && start + s < _filtered.Count; s++)
        {
            var def = _filtered[start + s]; var r = CardRect(s);
            int have = _deck.CountOf(def.Id);
            var flags = have >= DeckList.MaxCopies ? CardFlags.Dim : CardFlags.None;
            if (r.Contains(App.Input.Mouse)) flags |= CardFlags.Selected;
            CardRenderer.Compact(d, def, r, flags);
            if (have > 0)
            {
                d.Disc(new Vector2(r.Center.X, r.Y + 35), 11, new Color(0, 0, 0, 200));
                d.TextC("x" + have, new Rectangle(r.Center.X - 12, r.Y + 24, 24, 22), Gx.Gold, 2);
            }
        }
        _prev.Draw(d); _next.Draw(d);
        d.TextC($"Page {_page + 1}/{PageCount}  -  {_filtered.Count} cards  -  mouse wheel flips pages", new Rectangle(GridX + 130, 806, 560, 24), Gx.Dim, 1);

        // Right panel: zoom + stats
        var inspector = new Rectangle(1228, 6, 366, 888);
        if (d.IsFancy) d.Fancy.Panel(inspector);
        else d.Panel(inspector, Gx.PanelFill, new Color(100, 90, 170), 5);
        if (_hover is not null) CardRenderer.Full(d, _hover, new Rectangle(1260, 20, 300, 420));
        else d.TextC("Hover a card\nto inspect it", new Rectangle(1260, 20, 300, 420), Gx.Dim, 2);
        if (_hover is not null)
        {
            var kws = RulesText.Flags(_hover.Keywords).Select(RulesText.KeywordHelp).ToList();
            if (_hover.Overload > 0) kws.Add($"Overload {_hover.Overload}: that many shards stay spent next turn.");
            d.Font.DrawWrapped(d.Sb, string.Join("\n", kws), new Rectangle(1240, 452, 340, 110), Gx.Dim, 1);
        }
        DeckStats.Draw(d, App.Db, _deck, new Rectangle(1244, 640, 334, 150));
        d.TextC("Mana curve", new Rectangle(1244, 618, 334, 16), Gx.Ink, 1);
        d.Font.DrawWrapped(d.Sb, _status, new Rectangle(1244, 800, 334, d.IsFancy ? 42 : 80), new Color(200, 200, 240), 1);

        if (_loadOpen) DrawLoad(d);
    }

    private void DrawLoad(Gx d)
    {
        d.Rect(new Rectangle(0, 0, App.VW, App.VH), new Color(0, 0, 0, 170));
        var dialog = new Rectangle(500, 100, 600, 700);
        if (d.IsFancy) d.Fancy.Panel(dialog, FancyVisual.Brass);
        else d.Panel(dialog, new Color(22, 22, 38), new Color(150, 130, 230), 6);
        d.TextC("LOAD DECK", new Rectangle(500, 108, 600, 28), Gx.Gold, 3, shadow: true);
        for (int i = 0; i < _loadList.Count && i < 16; i++)
        {
            var r = new Rectangle(520, 140 + i * 40, 560, 36);
            bool hov = r.Contains(App.Input.Mouse);
            bool premade = PremadeDecks.All.Contains(_loadList[i]);
            if (d.IsFancy) d.Fancy.Chip(r, FancyVisual.Teal, hov);
            else d.Panel(r, hov ? new Color(80, 70, 140) : new Color(34, 32, 56), new Color(100, 90, 170), 3);
            d.Text(d.Font.Truncate(_loadList[i].Name, 400, 2), new Vector2(r.X + 12, r.Y + 11), Gx.Ink, 2);
            d.Text(premade ? "premade" : "saved (right-click deletes)", new Vector2(r.Right - 200, r.Y + 14), Gx.Dim, 1);
        }
        d.TextC("Esc or click outside to cancel", new Rectangle(500, 770, 600, 20), Gx.Dim, 1);
    }
}
