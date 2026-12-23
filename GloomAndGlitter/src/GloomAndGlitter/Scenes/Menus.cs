using GloomAndGlitter.Art;
using GloomAndGlitter.Audio;
using GloomAndGlitter.Core;
using GloomAndGlitter.Items;
using GloomAndGlitter.Save;
using GloomAndGlitter.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter.Scenes;

/// <summary>Inventory and equipment screen ("The Wardrobe").</summary>
public sealed class InventoryMenu : IOverlay
{
    private static readonly (ItemCategory cat, string label)[] Tabs =
    [
        (ItemCategory.Weapon, "Weapons"), (ItemCategory.Head, "Head"), (ItemCategory.Body, "Body"), (ItemCategory.Feet, "Feet"),
        (ItemCategory.Accessory, "Accessories"), (ItemCategory.Consumable, "Consumables"), (ItemCategory.Key, "Key Items"),
    ];

    private readonly GameplayScene _s;
    private int _tab, _sel;
    private float _time;
    private string _message = "";
    private float _messageTime;

    public InventoryMenu(GameplayScene s) => _s = s;

    private List<ItemDef> Items => _s.State.Inventory.ItemsIn(Tabs[_tab].cat).ToList();

    public bool Update(float dt)
    {
        _time += dt;
        if (_messageTime > 0) _messageTime -= dt;
        var i = _s.Game.Input;
        var items = Items;
        if (i.Pressed(GameAction.Inventory) || i.Pressed(GameAction.Pause) || i.Pressed(GameAction.Cancel))
        {
            _s.Game.Audio.Play(Sfx.MenuMove);
            return false;
        }
        if (i.Pressed(GameAction.Left)) { _tab = (_tab + Tabs.Length - 1) % Tabs.Length; _sel = 0; _s.Game.Audio.Play(Sfx.MenuMove); }
        if (i.Pressed(GameAction.Right)) { _tab = (_tab + 1) % Tabs.Length; _sel = 0; _s.Game.Audio.Play(Sfx.MenuMove); }
        if (items.Count > 0)
        {
            if (i.Pressed(GameAction.Up)) { _sel = (_sel + items.Count - 1) % items.Count; _s.Game.Audio.Play(Sfx.MenuMove); }
            if (i.Pressed(GameAction.Down)) { _sel = (_sel + 1) % items.Count; _s.Game.Audio.Play(Sfx.MenuMove); }
            _sel = Math.Clamp(_sel, 0, items.Count - 1);
            if (i.Pressed(GameAction.Confirm)) Activate(items[_sel]);
        }
        return true;
    }

    private void Activate(ItemDef d)
    {
        var inv = _s.State.Inventory;
        if (d.IsEquipment)
        {
            if (inv.IsEquipped(d.Id))
            {
                if (d.Category is ItemCategory.Weapon or ItemCategory.Body or ItemCategory.Feet) { Say("Lux refuses to go out without that."); return; }
                foreach (var slot in Inventory.SlotsFor(d.Category)) if (inv.Equipped[slot] == d.Id) inv.Unequip(slot);
                Say($"Took off the {d.Name}.");
            }
            else
            {
                inv.Equip(d.Id);
                Say($"\"{d.Quip}\"");
            }
            _s.Player.Hp = Math.Min(_s.Player.Hp, _s.Player.MaxHp(_s));
            _s.Player.Mana = Math.Min(_s.Player.Mana, _s.Player.MaxMana(_s));
            _s.Game.Assets.SetPlayerLook(PlayerLook.From(inv));
            _s.Game.Audio.Play(Sfx.Pose, 0.6f);
        }
        else if (d.Category == ItemCategory.Consumable)
        {
            _s.UseConsumable(d);
            Say($"\"{d.Quip}\"");
        }
        else Say(d.Description);
    }

    private void Say(string m) { _message = m; _messageTime = 3; }

    public void Draw(SpriteBatch sb)
    {
        var a = _s.Game.Assets;
        var f = a.Font;
        Ui.Rect(sb, a, new Rectangle(0, 0, GlitterGame.VirtualWidth, GlitterGame.VirtualHeight), new Color(4, 0, 8) * 0.75f);
        var panel = new Rectangle(10, 8, 460, 254);
        Ui.Panel(sb, a, panel, _time);
        f.DrawRainbow(sb, "THE WARDROBE", new Vector2(20, 14), _time, 1);
        f.DrawShadow(sb, "Left/Right: tab   Up/Down: select   Confirm: equip/use   Cancel: close", new Vector2(110, 14), Ui.Dim);

        // tabs
        int tx = 20;
        for (int t = 0; t < Tabs.Length; t++)
        {
            var label = Tabs[t].label;
            int w = (int)f.Measure(label).X + 8;
            var r = new Rectangle(tx, 28, w, 12);
            Ui.Rect(sb, a, r, t == _tab ? ColorUtil.Rainbow(_time * 0.2f) * 0.5f : new Color(40, 20, 40));
            f.DrawShadow(sb, label, new Vector2(tx + 4, 30), t == _tab ? Color.White : Ui.Dim);
            tx += w + 3;
        }

        // list
        var items = Items;
        var list = new Rectangle(20, 46, 200, 160);
        Ui.Rect(sb, a, list, new Color(20, 10, 26));
        int first = Math.Max(0, _sel - 8);
        for (int n = first; n < Math.Min(items.Count, first + 10); n++)
        {
            var d = items[n];
            int y = list.Y + 3 + (n - first) * 16;
            if (n == _sel) Ui.Rect(sb, a, new Rectangle(list.X + 1, y - 1, list.Width - 2, 16), new Color(90, 30, 80));
            sb.Draw(a.Icons[d.Id], new Vector2(list.X + 3, y - 1), Color.White);
            var name = d.Name + (_s.State.Inventory.Count(d.Id) > 1 ? $" x{_s.State.Inventory.Count(d.Id)}" : "");
            f.DrawShadow(sb, name, new Vector2(list.X + 22, y + 3), n == _sel ? Color.White : Ui.Bone);
            if (_s.State.Inventory.IsEquipped(d.Id)) f.Draw(sb, "★", new Vector2(list.Right - 10, y + 3), ColorUtil.Rainbow(_time));
        }
        if (items.Count == 0) f.DrawShadow(sb, "Nothing here yet, darling.", new Vector2(list.X + 8, list.Y + 8), Ui.Dim);

        // detail + stats
        var detail = new Rectangle(228, 46, 232, 160);
        Ui.Rect(sb, a, detail, new Color(20, 10, 26));
        var cur = _s.Player.TotalStats(_s);
        Stats? preview = null;
        if (items.Count > 0)
        {
            var d = items[Math.Clamp(_sel, 0, items.Count - 1)];
            f.DrawRainbow(sb, d.Name, new Vector2(detail.X + 6, detail.Y + 5), _time, 1, wave: false);
            int y = detail.Y + 18;
            foreach (var line in f.Wrap(d.Description, detail.Width - 12)) { f.DrawShadow(sb, line, new Vector2(detail.X + 6, y), Ui.Bone); y += 10; }
            foreach (var line in f.Wrap("\"" + d.Quip + "\"", detail.Width - 12)) { f.DrawShadow(sb, line, new Vector2(detail.X + 6, y), new Color(255, 170, 230)); y += 10; }
            if (d.Weapon is { } w)
            {
                f.DrawShadow(sb, $"Damage {w.Damage}   Speed {1 / w.Cooldown:0.0}/s   {w.Style}{(w.Pierce ? " (pierces)" : "")}", new Vector2(detail.X + 6, y + 2), new Color(255, 220, 140));
            }
            if (d.IsEquipment && !_s.State.Inventory.IsEquipped(d.Id))
                preview = cur - _s.State.Inventory.EquipmentStats() + _s.State.Inventory.PreviewStats(d.Id);
        }
        int sy = detail.Bottom - 46;
        void Stat(string label, int v, int? p, int col, int row)
        {
            var pos = new Vector2(detail.X + 6 + col * 76, sy + row * 11);
            f.DrawShadow(sb, $"{label} {v}", pos, Ui.Bone);
            if (p is { } pv && pv != v)
                f.DrawShadow(sb, pv > v ? $"> {pv}" : $"> {pv}", pos + new Vector2(f.Measure($"{label} {v} ").X, 0), pv > v ? Ui.Good : Ui.Bad);
        }
        Ui.Rect(sb, a, new Rectangle(detail.X + 4, sy - 4, detail.Width - 8, 1), Ui.Gold * 0.5f);
        Stat("ATK", cur.Attack, preview?.Attack, 0, 0);
        Stat("DEF", cur.Defense, preview?.Defense, 1, 0);
        Stat("HP", cur.MaxHp, preview?.MaxHp, 2, 0);
        Stat("SPK", cur.MaxMana, preview?.MaxMana, 0, 1);
        Stat("SPD", cur.Speed, preview?.Speed, 1, 1);
        Stat("CRIT", cur.Crit, preview?.Crit, 2, 1);
        f.DrawShadow(sb, $"Glitter {_s.State.Glitter}", new Vector2(detail.X + 6, sy + 24), new Color(255, 230, 140));

        // equipped strip with Lux modelling the look
        var strip = new Rectangle(20, 212, 440, 44);
        Ui.Rect(sb, a, strip, new Color(20, 10, 26));
        var idle = a.Player[PlayerAnim.Pose];
        sb.Draw(idle[(int)(_time * 2) % idle.Length], new Vector2(strip.X + 4, strip.Y + 6), null, Color.White, 0, Vector2.Zero, 1.2f, SpriteEffects.None, 0);
        int sx = strip.X + 50;
        foreach (var slot in Enum.GetValues<EquipSlot>())
        {
            var it = _s.State.Inventory.GetEquipped(slot);
            Ui.Frame(sb, a, new Rectangle(sx, strip.Y + 6, 20, 20), Ui.Gold * 0.7f);
            if (it != null) sb.Draw(a.Icons[it.Id], new Vector2(sx + 2, strip.Y + 8), Color.White);
            f.Draw(sb, slot.ToString().Replace("Accessory", "Acc ").Replace("Weapon", "Wpn"), new Vector2(sx - 2, strip.Y + 30), Ui.Dim);
            sx += 64;
        }
        if (_messageTime > 0)
        {
            var lines = f.Wrap(_message, 300);
            var r = new Rectangle(90, 112, 300, 10 + lines.Count * 10);
            Ui.Panel(sb, a, r, _time);
            for (int n = 0; n < lines.Count; n++) f.DrawShadow(sb, lines[n], new Vector2(r.X + 6, r.Y + 5 + n * 10), new Color(255, 200, 240));
        }
    }
}

/// <summary>Madame Hemlock's crypt boutique.</summary>
public sealed class ShopMenu : IOverlay
{
    private readonly GameplayScene _s;
    private readonly string[] _stock;
    private int _sel;
    private float _time;
    private string _line = "\"Buy something or leave. The bats are watching.\"";

    public ShopMenu(GameplayScene s, string shopId)
    {
        _s = s;
        _stock = WorldData.Shops[shopId];
    }

    public bool Update(float dt)
    {
        _time += dt;
        var i = _s.Game.Input;
        if (i.Pressed(GameAction.Cancel) || i.Pressed(GameAction.Pause)) return false;
        if (i.Pressed(GameAction.Up)) { _sel = (_sel + _stock.Length - 1) % _stock.Length; _s.Game.Audio.Play(Sfx.MenuMove); }
        if (i.Pressed(GameAction.Down)) { _sel = (_sel + 1) % _stock.Length; _s.Game.Audio.Play(Sfx.MenuMove); }
        if (i.Pressed(GameAction.Confirm))
        {
            var d = ItemDatabase.Get(_stock[_sel]);
            bool unique = d.IsEquipment && _s.State.Inventory.Has(d.Id) && d.Category != ItemCategory.Accessory;
            if (unique) _line = "\"You already own that, peacock.\"";
            else if (_s.State.Glitter < d.Price) { _line = "\"Glitter. You need more of it. Shocking, I know.\""; _s.Game.Audio.Play(Sfx.Hurt, 0.4f); }
            else
            {
                _s.State.Glitter -= d.Price;
                _s.State.Inventory.Add(d.Id);
                _s.Game.Audio.Play(Sfx.Coin);
                _s.Game.Audio.Play(Sfx.ItemGet, 0.6f);
                _line = d.Category == ItemCategory.Consumable ? "\"Try not to spill it on my coffins.\"" : $"\"The {d.Name}. ...It suits you. Don't tell anyone I said that.\"";
            }
        }
        return true;
    }

    public void Draw(SpriteBatch sb)
    {
        var a = _s.Game.Assets;
        var f = a.Font;
        Ui.Rect(sb, a, new Rectangle(0, 0, GlitterGame.VirtualWidth, GlitterGame.VirtualHeight), new Color(4, 0, 8) * 0.7f);
        var panel = new Rectangle(40, 20, 400, 230);
        Ui.Panel(sb, a, panel, _time);
        var portrait = new Rectangle(panel.X + 8, panel.Y + 8, 64, 64);
        if (a.Fancy is { } fancy) fancy.DrawPortrait(sb, "hemlock", portrait);
        else sb.Draw(a.Portraits["hemlock"], portrait, Color.White);
        f.DrawShadow(sb, "MADAME HEMLOCK'S CRYPT BOUTIQUE", new Vector2(panel.X + 80, panel.Y + 10), new Color(160, 255, 140));
        int y = panel.Y + 24;
        foreach (var l in f.Wrap(_line, 300)) { f.DrawShadow(sb, l, new Vector2(panel.X + 80, y), Ui.Bone); y += 10; }
        f.DrawShadow(sb, $"Your glitter: {_s.State.Glitter}", new Vector2(panel.X + 80, panel.Y + 60), new Color(255, 230, 140));

        for (int n = 0; n < _stock.Length; n++)
        {
            var d = ItemDatabase.Get(_stock[n]);
            int ry = panel.Y + 80 + n * 17;
            if (n == _sel) Ui.Rect(sb, a, new Rectangle(panel.X + 8, ry - 1, 220, 17), new Color(60, 30, 60));
            sb.Draw(a.Icons[d.Id], new Vector2(panel.X + 10, ry), Color.White);
            f.DrawShadow(sb, d.Name, new Vector2(panel.X + 30, ry + 4), n == _sel ? Color.White : Ui.Bone);
            f.DrawShadow(sb, d.Price.ToString(), new Vector2(panel.X + 196, ry + 4), _s.State.Glitter >= d.Price ? new Color(255, 230, 140) : Ui.Bad);
        }
        var sel = ItemDatabase.Get(_stock[_sel]);
        int dy = panel.Y + 82;
        foreach (var l in f.Wrap(sel.Description, 150)) { f.DrawShadow(sb, l, new Vector2(panel.X + 240, dy), Ui.Bone); dy += 10; }
        f.DrawShadow(sb, $"Owned: {_s.State.Inventory.Count(sel.Id)}", new Vector2(panel.X + 240, dy + 6), Ui.Dim);
        f.DrawShadow(sb, "Confirm: buy   Cancel: leave", new Vector2(panel.X + 240, panel.Bottom - 16), Ui.Dim);
    }
}

/// <summary>The castle map: rooms Lux has visited, coloured by setting.</summary>
public sealed class MapMenu : IOverlay
{
    private readonly GameplayScene _s;
    private float _time;

    public MapMenu(GameplayScene s) => _s = s;

    public bool Update(float dt)
    {
        _time += dt;
        var i = _s.Game.Input;
        return !(i.Pressed(GameAction.Map) || i.Pressed(GameAction.Cancel) || i.Pressed(GameAction.Pause) || i.Pressed(GameAction.Confirm));
    }

    public void Draw(SpriteBatch sb)
    {
        var a = _s.Game.Assets;
        var f = a.Font;
        Ui.Rect(sb, a, new Rectangle(0, 0, GlitterGame.VirtualWidth, GlitterGame.VirtualHeight), new Color(4, 0, 8) * 0.8f);
        Ui.Panel(sb, a, new Rectangle(14, 10, 452, 250), _time);
        f.DrawRainbow(sb, "MAP OF THE VALLEY OF ETERNAL NIGHT", new Vector2(24, 16), _time);
        const int cw = 62, ch = 40, ox = 30, oy = 46;
        Rectangle Cell(LevelDef l) => new(ox + l.MapX * (cw + 6), oy + l.MapY * (ch + 14), cw, ch);

        foreach (var l in WorldData.Levels)
        {
            if (!_s.State.Flag($"visit:{l.Id}")) continue;
            var r = Cell(l);
            if (l.East is { } e && _s.State.Flag($"visit:{e}")) Ui.Rect(sb, a, new Rectangle(r.Right, r.Center.Y, Cell(WorldData.Level(e)).X - r.Right, 2), Ui.Dim);
            if (l.West is { } w && _s.State.Flag($"visit:{w}")) Ui.Rect(sb, a, new Rectangle(Cell(WorldData.Level(w)).Right, r.Center.Y, r.X - Cell(WorldData.Level(w)).Right, 2), Ui.Dim);
            foreach (var d in l.Doors?.Values ?? Enumerable.Empty<DoorLink>())
                if (_s.State.Flag($"visit:{d.Level}"))
                {
                    var o = Cell(WorldData.Level(d.Level));
                    int x = r.Center.X - 6;
                    Ui.Rect(sb, a, new Rectangle(x, Math.Min(r.Bottom, o.Bottom), 2, Math.Abs(o.Y - r.Y) - ch), new Color(255, 160, 220));
                }
        }
        foreach (var l in WorldData.Levels)
        {
            var r = Cell(l);
            bool visited = _s.State.Flag($"visit:{l.Id}");
            var area = WorldData.Area(l.Area);
            if (!visited) { Ui.Frame(sb, a, r, new Color(50, 40, 60)); f.Draw(sb, "?", new Vector2(r.Center.X - 2, r.Center.Y - 4), new Color(60, 50, 70)); continue; }
            Ui.Rect(sb, a, r, ColorUtil.Mul(area.Stone, 0.8f));
            Ui.Frame(sb, a, r, l.Id == _s.Level.Def.Id ? ColorUtil.Rainbow(_time) : Ui.Gold * 0.6f);
            var name = f.Wrap(l.Name, cw - 6);
            for (int n = 0; n < Math.Min(2, name.Count); n++) f.DrawShadow(sb, name[n], new Vector2(r.X + 3, r.Y + 3 + n * 10), Ui.Bone);
            int chests = l.Chests?.Length ?? 0;
            int opened = Enumerable.Range(0, chests).Count(i => _s.State.Flag($"chest:{l.Id}:{i}"));
            if (chests > 0) f.Draw(sb, $"{opened}/{chests}", new Vector2(r.X + 3, r.Bottom - 10), opened == chests ? Ui.Good : new Color(255, 220, 140));
            if (l.Boss is { } b) f.Draw(sb, _s.State.Flag($"boss:{b}") ? "★" : "!", new Vector2(r.Right - 9, r.Bottom - 10), _s.State.Flag($"boss:{b}") ? ColorUtil.Rainbow(_time) : Ui.Blood);
            if (l.Id == _s.Level.Def.Id)
                sb.Draw(a.Heart, new Vector2(r.Right - 10, r.Y + 3), ColorUtil.Rainbow(_time * 2));
        }
        int idx = 0;
        foreach (var area in WorldData.Areas)
        {
            int lx = 30 + (idx % 2) * 200, ly = 206 + (idx / 2) * 12;
            Ui.Rect(sb, a, new Rectangle(lx, ly + 2, 6, 6), area.Stone);
            f.DrawShadow(sb, area.Name, new Vector2(lx + 9, ly), Ui.Bone);
            idx++;
        }
        int bosses = BossDefsCount();
        f.DrawShadow(sb, $"Bosses defeated: {bosses}/8    Time {TimeSpan.FromSeconds(_s.State.PlayTime):h\\:mm\\:ss}    ♥ = you    ! = boss    ★ = slain", new Vector2(30, 238), Ui.Dim);
    }

    private int BossDefsCount() => Entities.BossDefs.All.Keys.Count(k => _s.State.Flag($"boss:{k}"));
}

/// <summary>Settings shared by the title screen and the pause menu.</summary>
public sealed class SettingsMenu : IOverlay
{
    private readonly GlitterGame _g;
    private int _sel;
    private float _time;
    private static readonly string[] Rows = ["Music volume", "Sound volume", "Fullscreen", "Window size", "Screen shake", "Moody lighting", "Back"];

    public SettingsMenu(GlitterGame g) => _g = g;

    public bool Update(float dt)
    {
        _time += dt;
        var i = _g.Input;
        var s = _g.Settings;
        if (i.Pressed(GameAction.Cancel) || i.Pressed(GameAction.Pause)) { SaveSystem.SaveSettings(s); return false; }
        if (i.Pressed(GameAction.Up)) { _sel = (_sel + Rows.Length - 1) % Rows.Length; _g.Audio.Play(Sfx.MenuMove); }
        if (i.Pressed(GameAction.Down)) { _sel = (_sel + 1) % Rows.Length; _g.Audio.Play(Sfx.MenuMove); }
        int dir = (i.Pressed(GameAction.Right) ? 1 : 0) - (i.Pressed(GameAction.Left) ? 1 : 0);
        bool confirm = i.Pressed(GameAction.Confirm);
        if (dir == 0 && !confirm) return true;
        if (dir == 0) dir = 1;
        switch (_sel)
        {
            case 0: s.MusicVolume = Math.Clamp(MathF.Round((s.MusicVolume + dir * 0.1f) * 10) / 10, 0, 1); break;
            case 1: s.SfxVolume = Math.Clamp(MathF.Round((s.SfxVolume + dir * 0.1f) * 10) / 10, 0, 1); break;
            case 2: s.Fullscreen = !s.Fullscreen; break;
            case 3: _g.SetWindowScale(s.WindowScale + dir); break;
            case 4: s.ScreenShake = !s.ScreenShake; break;
            case 5: s.Lighting = !s.Lighting; break;
            case 6: if (confirm) { SaveSystem.SaveSettings(s); return false; } break;
        }
        _g.ApplySettings();
        _g.Audio.Play(Sfx.MenuSelect);
        return true;
    }

    public void Draw(SpriteBatch sb)
    {
        var a = _g.Assets;
        var f = a.Font;
        var s = _g.Settings;
        Ui.Rect(sb, a, new Rectangle(0, 0, GlitterGame.VirtualWidth, GlitterGame.VirtualHeight), new Color(4, 0, 8) * 0.7f);
        var r = new Rectangle(120, 50, 240, 170);
        Ui.Panel(sb, a, r, _time);
        f.DrawRainbow(sb, "SETTINGS", new Vector2(r.X + 10, r.Y + 8), _time);
        string[] values =
        [
            $"{(int)(s.MusicVolume * 100)}%", $"{(int)(s.SfxVolume * 100)}%", s.Fullscreen ? "On" : "Off", $"{s.WindowScale}x",
            s.ScreenShake ? "On" : "Off", s.Lighting ? "On" : "Off", "",
        ];
        for (int n = 0; n < Rows.Length; n++)
        {
            int y = r.Y + 30 + n * 18;
            if (n == _sel) Ui.Rect(sb, a, new Rectangle(r.X + 6, y - 3, r.Width - 12, 15), new Color(80, 30, 70));
            f.DrawShadow(sb, Rows[n], new Vector2(r.X + 14, y), n == _sel ? Color.White : Ui.Bone);
            f.DrawShadow(sb, values[n], new Vector2(r.Right - 60, y), new Color(255, 200, 240));
        }
        f.DrawShadow(sb, "Left/Right to change", new Vector2(r.X + 14, r.Bottom - 14), Ui.Dim);
    }
}

/// <summary>Pause menu.</summary>
public sealed class PauseMenu : IOverlay
{
    private readonly GameplayScene _s;
    private int _sel;
    private float _time;
    private IOverlay? _child;
    private static readonly string[] Rows = ["Resume", "Wardrobe", "Map", "Settings", "Quit to title"];

    public PauseMenu(GameplayScene s) => _s = s;

    public bool Update(float dt)
    {
        _time += dt;
        if (_child != null)
        {
            if (!_child.Update(dt)) { _child = null; _s.Game.Input.Consume(); }
            return true;
        }
        var i = _s.Game.Input;
        if (i.Pressed(GameAction.Pause) || i.Pressed(GameAction.Cancel)) return false;
        if (i.Pressed(GameAction.Up)) { _sel = (_sel + Rows.Length - 1) % Rows.Length; _s.Game.Audio.Play(Sfx.MenuMove); }
        if (i.Pressed(GameAction.Down)) { _sel = (_sel + 1) % Rows.Length; _s.Game.Audio.Play(Sfx.MenuMove); }
        if (i.Pressed(GameAction.Confirm))
        {
            _s.Game.Audio.Play(Sfx.MenuSelect);
            switch (_sel)
            {
                case 0: return false;
                case 1: _child = new InventoryMenu(_s); break;
                case 2: _child = new MapMenu(_s); break;
                case 3: _child = new SettingsMenu(_s.Game); break;
                case 4:
                    _s.Cam.ShakeEnabled = _s.Game.Settings.ScreenShake;
                    _s.Game.ChangeScene(new TitleScene(_s.Game));
                    return false;
            }
            _s.Game.Input.Consume();
        }
        _s.Cam.ShakeEnabled = _s.Game.Settings.ScreenShake;
        return true;
    }

    public void Draw(SpriteBatch sb)
    {
        if (_child != null) { _child.Draw(sb); return; }
        var a = _s.Game.Assets;
        var f = a.Font;
        Ui.Rect(sb, a, new Rectangle(0, 0, GlitterGame.VirtualWidth, GlitterGame.VirtualHeight), new Color(4, 0, 8) * 0.6f);
        var r = new Rectangle(170, 70, 140, 120);
        Ui.Panel(sb, a, r, _time);
        f.DrawRainbow(sb, "PAUSED", new Vector2(r.X + 10, r.Y + 8), _time);
        for (int n = 0; n < Rows.Length; n++)
        {
            int y = r.Y + 28 + n * 17;
            if (n == _sel) Ui.Rect(sb, a, new Rectangle(r.X + 6, y - 3, r.Width - 12, 15), new Color(80, 30, 70));
            f.DrawShadow(sb, Rows[n], new Vector2(r.X + 14, y), n == _sel ? Color.White : Ui.Bone);
        }
        f.DrawShadow(sb, "Unsaved progress since your last mirror is lost on quit.", new Vector2(110, 196), Ui.Dim);
    }
}
