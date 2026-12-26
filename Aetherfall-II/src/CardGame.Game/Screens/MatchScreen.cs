using Aetherfall.Client.Audio;
using Aetherfall.Client.Gfx;
using Aetherfall.Client.Ui;
using CardGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using GameEngine = CardGame.Core.Game;

namespace Aetherfall.Client.Screens;

/// <summary>A playable match against the heuristic AI: board, hand, shards, drag/click play, attacks, blocks, reactions, log.</summary>
public sealed partial class MatchScreen : Screen
{
    private sealed record TargetingState(Func<int, GameAction> Make, List<TargetRef> Legal, string Prompt);
    private sealed class Floater { public Vector2 Pos; public string Text = ""; public Color Color; public float Age; }

    private const int CardW = 118, CardH = 165, Step = 124, HandW = 140, HandH = 196;

    private readonly GameEngine _g;
    private readonly HeuristicAi _ai = new();
    private readonly DeckList _myDeck, _foeDeck;
    private readonly ulong _seed;
    private readonly bool _demo;
    private readonly Player _me, _foe;

    private float _aiTimer;
    private float _overTimer;
    private string _status = "";
    private float _statusAge;
    private TargetingState? _targeting;
    private readonly HashSet<int> _attackers = [];
    private readonly Dictionary<int, int> _blocks = [];     // blocker -> attacker
    private Card? _blockerPick;
    private Card? _dragCard;
    private bool _dragging;
    private Card? _hover;
    private readonly string? _showcase;
    private int _logScroll;
    private bool _paused;
    private readonly List<Floater> _floaters = [];
    private readonly int[] _lastLife = new int[2];
    private readonly Dictionary<int, Rectangle> _rects = [];
    private readonly List<int> _handOrder = [];

    private readonly Button _primary, _secondary, _keep, _mull, _resume, _concede, _menu, _rematch, _toDecks, _toMenu;

    public MatchScreen(App app, DeckList mine, DeckList theirs, ulong seed, bool demo = false, string? showcase = null) : base(app)
    {
        _myDeck = mine; _foeDeck = theirs; _seed = seed; _demo = demo;
        _g = new GameEngine(app.Db, mine.ToIds(), theirs.ToIds(), seed, "You", demo ? "Opponent B" : "Opponent");
        _me = _g.Players[0]; _foe = _g.Players[1];
        _lastLife[0] = _me.Life; _lastLife[1] = _foe.Life;
        _primary = new Button(new Rectangle(1284, 600, 296, 56), "");
        _secondary = new Button(new Rectangle(1284, 664, 296, 50), "");
        _keep = new Button(new Rectangle(560, 560, 230, 56), "Keep hand") { Accent = new Color(60, 160, 90) };
        _mull = new Button(new Rectangle(810, 560, 230, 56), "Mulligan (draw 4)") { Accent = new Color(200, 120, 60) };
        _resume = new Button(new Rectangle(660, 370, 280, 52), "Resume");
        _concede = new Button(new Rectangle(660, 436, 280, 52), "Concede") { Accent = new Color(150, 70, 70) };
        _menu = new Button(new Rectangle(1284, 840, 140, 40), "Menu");
        _rematch = new Button(new Rectangle(640, 520, 320, 52), "Rematch") { Accent = new Color(214, 120, 60) };
        _toDecks = new Button(new Rectangle(640, 584, 320, 52), "Change decks");
        _toMenu = new Button(new Rectangle(640, 648, 320, 52), "Main menu") { Accent = new Color(120, 70, 80) };
        _g.Logged += _ => _logScroll = 0;
        _showcase = showcase;
    }

    private bool HumanActs => !_demo && _g.Current == _me && !_g.IsOver;

    private void Say(string s) { _status = s; _statusAge = 0; }

    // ================================================================ layout

    private Rectangle HeroRect(Player p) => p == _foe ? new Rectangle(350, 8, 900, 70) : new Rectangle(350, 574, 900, 70);

    private IEnumerable<Card> BoardCards(Player p) => p.Creatures;

    private void Layout()
    {
        _rects.Clear();
        PlaceRow(_foe.Creatures, 150);
        PlaceRow(_me.Creatures, 326);
        PlacePerms(_foe, 82);
        PlacePerms(_me, 504);
        // Hand
        _handOrder.Clear();
        int n = _me.Hand.Count;
        if (n == 0) { ApplyMotion(); return; }
        float step = n * (HandW + 8) <= 1520 ? HandW + 8 : (1520f - HandW) / Math.Max(1, n - 1);
        float total = step * (n - 1) + HandW;
        float x0 = (App.VW - total) / 2f;
        for (int i = 0; i < n; i++)
        {
            var c = _me.Hand[i];
            if (_dragging && c == _dragCard) continue;
            var r = new Rectangle((int)(x0 + i * step), App.VH - HandH - 6, HandW, HandH);
            _rects[c.Id] = r;
            _handOrder.Add(c.Id);
        }
        // Lift the hovered hand card.
        if (_hover is not null && _hover.Zone == Zone.Hand && _hover.Controller == _me && _rects.TryGetValue(_hover.Id, out var hr) && !_dragging)
            _rects[_hover.Id] = new Rectangle(hr.X, hr.Y - 56, hr.Width, hr.Height);
        ApplyMotion();
    }

    private void PlaceRow(List<Card> cards, int y)
    {
        int n = cards.Count;
        if (n == 0) return;
        int total = n * Step - 6;
        int x0 = 800 - total / 2;
        for (int i = 0; i < n; i++)
        {
            var c = cards[i];
            int lift = c.IsAttacking ? (c.Controller == _me ? -16 : 16) : _attackers.Contains(c.Id) ? -12 : 0;
            _rects[c.Id] = new Rectangle(x0 + i * Step, y + lift, CardW, CardH);
        }
    }

    private void PlacePerms(Player p, int y)
    {
        var list = new List<Card>();
        if (p.Location is not null) list.Add(p.Location);
        list.AddRange(p.Relics);
        int tw = 150, gap = 6;
        int total = list.Count * (tw + gap) - gap;
        int x0 = 800 - total / 2;
        for (int i = 0; i < list.Count; i++) _rects[list[i].Id] = new Rectangle(x0 + i * (tw + gap), y, tw, 56);
    }

    private Card? CardAt(Point m)
    {
        // Hand first (drawn on top), then board.
        for (int i = _handOrder.Count - 1; i >= 0; i--)
            if (_rects.TryGetValue(_handOrder[i], out var r) && r.Contains(m)) return _g.FindCard(_handOrder[i]);
        foreach (var (id, r) in _rects)
            if (r.Contains(m) && _g.FindCard(id) is { } c && c.Zone != Zone.Hand) return c;
        return null;
    }

    // ================================================================ update

    public override void OnEnter()
    {
        if (_showcase is not null) Showcase(_showcase);
    }

    public override void Update(float dt, InputState input)
    {
        Backdrop.Update(dt);
        _statusAge += dt;
        UpdatePresentation(dt);
        for (int i = _floaters.Count - 1; i >= 0; i--) { _floaters[i].Age += dt; if (_floaters[i].Age > 1.4f) _floaters.RemoveAt(i); }

        if (_paused)
        {
            if (_resume.Update(input) || input.KeyPressed(Keys.Escape)) _paused = false;
            if (_concede.Update(input)) App.Go(new MainMenuScreen(App));
            return;
        }
        if (input.KeyPressed(Keys.Escape) && !_g.IsOver) { if (_targeting is not null) { _targeting = null; Say("Cancelled."); } else _paused = true; return; }

        Layout();
        _hover = CardAt(input.Mouse);
        TrackLife();
        TrackBoard();

        if (_g.IsOver) { UpdateGameOver(dt, input); return; }

        if (_g.Phase == Phase.Mulligan && _g.Current == _me && !_demo) { UpdateMulligan(input); return; }

        if (HumanActs)
        {
            _aiTimer = 0;
            switch (_g.Phase)
            {
                case Phase.Main: UpdateMain(input); break;
                case Phase.Reaction: UpdateReaction(input); break;
                case Phase.Block: UpdateBlock(input); break;
            }
        }
        else
        {
            _targeting = null; _attackers.Clear(); _blocks.Clear(); _blockerPick = null;
            _aiTimer += dt;
            float delay = _g.Phase == Phase.Mulligan ? 0.6f : _demo ? 0.12f : 0.55f;
            if (_aiTimer >= delay) { _aiTimer = 0; AiStep(); }
            if (_menu.Update(input)) _paused = true;
        }

        // Log scrolling.
        if (input.Mouse.X > 1270 && input.Mouse.Y < 565 && input.Wheel != 0) _logScroll = Math.Max(0, _logScroll + Math.Sign(input.Wheel));
    }

    private void AiStep()
    {
        var act = _ai.Decide(_g);
        var before = Snapshot();
        var r = _g.Apply(act);
        if (r.Ok) { PresentAction(act, before); return; }
        GameAction safe = _g.Phase switch
        {
            Phase.Mulligan => new MulliganAction(false),
            Phase.Reaction => new PassReactionAction(),
            Phase.Block => new DeclareBlocksAction([]),
            _ => new EndTurnAction(),
        };
        _g.Apply(safe);
    }

    private void TrackLife()
    {
        for (int i = 0; i < 2; i++)
        {
            int life = _g.Players[i].Life;
            if (life != _lastLife[i])
            {
                int delta = life - _lastLife[i];
                var hr = HeroRect(_g.Players[i]);
                var color = delta > 0 ? new Color(120, 255, 150) : new Color(255, 110, 100);
                _floaters.Add(new Floater { Pos = new Vector2(hr.X + 120, hr.Y + 10), Text = delta > 0 ? "+" + delta : delta.ToString(), Color = color });
                App.Burst(new Vector2(hr.X + 40, hr.Center.Y), color);
                if (delta < 0) App.Vfx.Quake(Math.Min(16, 3 - delta * 1.5f));
                App.Cue(delta < 0 ? Cue.Clash : Cue.Light);
                _lastLife[i] = life;
            }
        }
    }

    private bool Do(GameAction a)
    {
        var before = Snapshot();
        var r = _g.Apply(a);
        if (!r.Ok) { Say(r.Error); return false; }
        PresentAction(a, before);
        _targeting = null;
        _attackers.RemoveWhere(id => _g.FindCard(id) is not { Zone: Zone.Battlefield });
        return true;
    }

    private void UpdateMulligan(InputState input)
    {
        _mull.Enabled = !_me.MulliganUsed;
        if (_keep.Update(input) || input.KeyPressed(Keys.Enter)) Do(new MulliganAction(false));
        else if (_mull.Update(input)) Do(new MulliganAction(true));
    }

    // ---------------------------------------------------------------- main phase

    private void UpdateMain(InputState input)
    {
        // Buttons.
        var atk = _g.PossibleAttackers();
        _attackers.RemoveWhere(id => !atk.Any(a => a.Id == id));
        _primary.Label = _attackers.Count > 0 ? $"Attack with {_attackers.Count}" : atk.Count > 0 ? "Attack with all" : "No attackers";
        _primary.Enabled = atk.Count > 0 && _targeting is null;
        _primary.Accent = new Color(200, 70, 60);
        _secondary.Label = "End Turn";
        _secondary.Accent = new Color(60, 140, 90);
        _secondary.Enabled = _targeting is null;
        if (_primary.Update(input) || input.KeyPressed(Keys.Enter))
        {
            if (atk.Count > 0 && _primary.Enabled)
            {
                var ids = _attackers.Count > 0 ? _attackers.ToList() : atk.Select(a => a.Id).ToList();
                _attackers.Clear();
                Do(new DeclareAttackersAction(ids));
                return;
            }
        }
        if (_secondary.Update(input) || (input.KeyPressed(Keys.Space) && _targeting is null))
        {
            _attackers.Clear();
            Do(new EndTurnAction());
            return;
        }
        if (_menu.Update(input)) { _paused = true; return; }

        // Targeting mode.
        if (_targeting is not null)
        {
            if (input.RightPressed) { _targeting = null; Say("Cancelled."); return; }
            if (input.LeftPressed)
            {
                var t = TargetAt(input.Mouse, _targeting.Legal);
                if (t is { } tr) Do(_targeting.Make(tr.Id));
                else { _targeting = null; Say("Cancelled."); }
            }
            return;
        }

        // Drag from hand.
        if (_dragCard is not null)
        {
            if (!_dragging && (input.Mouse - input.DragOrigin).ToVector2().Length() > 12) _dragging = true;
            if (input.LeftReleased)
            {
                var card = _dragCard; bool wasDrag = _dragging;
                _dragCard = null; _dragging = false;
                if (!wasDrag) TryPlay(card);
                else if (HeroRect(_me).Contains(input.Mouse)) TryAttach(card);
                else if (input.Mouse.Y < 650 && input.Mouse.Y > 100 && input.Mouse.X > 330 && input.Mouse.X < 1270) TryPlay(card);
                else Say("Dropped. Drag onto the board to play, onto your hero bar to attach as a shard.");
            }
            return;
        }

        if (input.LeftPressed)
        {
            var c = CardAt(input.Mouse);
            if (c is null) return;
            if (c.Zone == Zone.Hand && c.Controller == _me) { _dragCard = c; return; }
            if (c.Zone == Zone.Battlefield && c.Controller == _me) { ToggleAttacker(c); return; }
            if (c.Controller == _me && c.Zone is Zone.Relics or Zone.Location) { TryActivate(c); return; }
        }
        if (input.RightPressed)
        {
            var c = CardAt(input.Mouse);
            if (c is null) return;
            if (c.Zone == Zone.Hand && c.Controller == _me) TryAttach(c);
            else if (c.Controller == _me && c.Zone is Zone.Battlefield or Zone.Relics or Zone.Location) TryActivate(c);
        }
    }

    private void ToggleAttacker(Card c)
    {
        if (c.Def.Abilities.Any(a => a.Kind == AbilityKind.Activated) && !_g.CanAttack(c))
        {
            TryActivate(c);
            return;
        }
        if (!_g.CanAttack(c))
        {
            Say(c.Exhausted ? $"{c.Name} is exhausted." : c.EnteredTurn == _g.TurnNumber ? $"{c.Name} is summoning sick (no Swift)." : $"{c.Name} cannot attack.");
            return;
        }
        if (!_attackers.Remove(c.Id)) _attackers.Add(c.Id);
    }

    private void TryAttach(Card c)
    {
        if (_me.AttachedThisTurn) { Say("You already attached a shard this turn."); return; }
        if (_me.Shards.Count >= Player.MaxShards) { Say("You already have the maximum number of shards."); return; }
        Do(new AttachShardAction(c.Id));
    }

    private void TryPlay(Card c)
    {
        var why = _g.WhyNotPlayable(_me, c);
        if (why is not null) { Say($"Can't play {c.Name}: {why}."); return; }
        var spec = c.Def.PlayTarget;
        if (spec != TargetSpec.None)
        {
            var legal = _g.LegalTargets(spec, _me, c);
            if (legal.Count > 0)
            {
                _targeting = new TargetingState(id => new PlayCardAction(c.Id, id), legal, $"Choose a target for {c.Name} (right-click cancels)");
                return;
            }
        }
        Do(new PlayCardAction(c.Id));
    }

    private void TryActivate(Card perm)
    {
        for (int i = 0; i < perm.Def.Abilities.Count; i++)
        {
            if (perm.Def.Abilities[i].Kind != AbilityKind.Activated) continue;
            var why = _g.WhyNotActivatable(_me, perm, i);
            if (why is not null) { Say($"{perm.Name}: {why}."); continue; }
            int idx = i;
            var spec = perm.Def.Abilities[i].ChosenTarget;
            if (spec != TargetSpec.None)
            {
                var legal = _g.LegalTargets(spec, _me, perm);
                if (legal.Count == 0) { Say("No legal target."); return; }
                _targeting = new TargetingState(id => new ActivateAction(perm.Id, idx, id), legal, $"Choose a target for {perm.Name}");
                return;
            }
            Do(new ActivateAction(perm.Id, idx));
            return;
        }
    }

    private TargetRef? TargetAt(Point m, List<TargetRef> legal)
    {
        foreach (var t in legal)
        {
            if (t.Card is { } c && _rects.TryGetValue(c.Id, out var r) && r.Contains(m)) return t;
            if (t.Hero is { } h && HeroRect(h).Contains(m)) return t;
        }
        return null;
    }

    // ---------------------------------------------------------------- reactions

    private void UpdateReaction(InputState input)
    {
        _primary.Label = "Pass (no reaction)"; _primary.Enabled = _targeting is null; _primary.Accent = new Color(100, 100, 150);
        _secondary.Label = ""; _secondary.Enabled = false;
        if (_primary.Update(input) || (input.KeyPressed(Keys.Space) && _targeting is null)) { Do(new PassReactionAction()); return; }
        if (_targeting is not null)
        {
            if (input.RightPressed) { _targeting = null; return; }
            if (input.LeftPressed)
            {
                var t = TargetAt(input.Mouse, _targeting.Legal);
                if (t is { } tr) Do(_targeting.Make(tr.Id)); else _targeting = null;
            }
            return;
        }
        if (input.LeftPressed)
        {
            var c = CardAt(input.Mouse);
            if (c is not null && c.Zone == Zone.Hand && c.Controller == _me && c.Def.Type == CardType.Reaction)
            {
                var why = _g.WhyNotPlayable(_me, c);
                if (why is not null) { Say($"Can't cast {c.Name}: {why}."); return; }
                var spec = c.Def.PlayTarget;
                if (spec != TargetSpec.None)
                {
                    var legal = _g.LegalTargets(spec, _me, c);
                    if (legal.Count > 0) { _targeting = new TargetingState(id => new CastReactionAction(c.Id, id), legal, $"Choose a target for {c.Name}"); return; }
                }
                Do(new CastReactionAction(c.Id));
            }
        }
    }

    // ---------------------------------------------------------------- blocking

    private void UpdateBlock(InputState input)
    {
        _primary.Label = _blocks.Count > 0 ? $"Confirm {_blocks.Count} block(s)" : "No blocks";
        _primary.Enabled = true; _primary.Accent = new Color(60, 140, 200);
        _secondary.Label = "Clear blocks"; _secondary.Enabled = _blocks.Count > 0; _secondary.Accent = new Color(100, 100, 150);
        if (_primary.Update(input) || input.KeyPressed(Keys.Enter) || input.KeyPressed(Keys.Space))
        {
            var list = _blocks.Select(kv => new BlockAssignment(kv.Key, kv.Value)).ToList();
            _blocks.Clear(); _blockerPick = null;
            Do(new DeclareBlocksAction(list));
            return;
        }
        if (_secondary.Update(input)) { _blocks.Clear(); _blockerPick = null; }
        if (input.RightPressed) { _blockerPick = null; return; }
        if (!input.LeftPressed) return;
        var c = CardAt(input.Mouse);
        if (c is null) { _blockerPick = null; return; }
        if (c.Controller == _me && c.Zone == Zone.Battlefield)
        {
            if (_blocks.Remove(c.Id)) { _blockerPick = null; return; }
            if (c.Exhausted) { Say($"{c.Name} is exhausted and cannot block."); return; }
            _blockerPick = c;
            Say($"Now click the attacker {c.Name} should block.");
        }
        else if (c.Controller == _foe && _g.Attackers.Contains(c))
        {
            if (_blockerPick is null) { Say("Click one of your untapped creatures first."); return; }
            if (!_g.CanBlock(_blockerPick, c)) { Say($"{_blockerPick.Name} can't block {c.Name} (Soar / Shade)."); return; }
            _blocks[_blockerPick.Id] = c.Id;
            _blockerPick = null;
        }
    }

    // ---------------------------------------------------------------- game over

    private void UpdateGameOver(float dt, InputState input)
    {
        _overTimer += dt;
        if (!_endCued)
        {
            _endCued = true;
            App.Cue(!_g.IsDraw && (_demo || _g.WinnerIndex == _me.Index) ? Cue.Victory : Cue.Defeat);
        }
        if (_overTimer < 0.9f) return;
        if (_rematch.Update(input)) App.Go(new MatchScreen(App, _myDeck, _foeDeck, _seed * 6364136223846793005UL + 1442695040888963407UL, _demo));
        if (_toDecks.Update(input)) App.Go(new DeckSelectScreen(App));
        if (_toMenu.Update(input) || input.KeyPressed(Keys.Escape)) App.Go(new MainMenuScreen(App));
    }

    // ================================================================ draw

    public override void Draw(Gx d)
    {
        Layout();
        if (d.IsFancy)
        {
            d.Fancy.Backdrop(arena: true);
            DrawFactionAuras(d);
            var lane = new Rectangle(349, 142, 902, 355);
            d.Border(lane, 1, FancyVisual.Brass * 0.35f);
            var center = new Vector2(800, 320);
            var color = _g.Active == _me ? FancyVisual.Teal : new Color(238, 132, 100);
            d.GlowAt(center, 175, color * (0.27f + MathF.Sin(d.Time * 2) * 0.08f));
            d.Line(new Vector2(350, 320), new Vector2(1250, 320), 1, color * 0.62f);
            d.Dia(center, 16, MathHelper.PiOver4, color);
        }
        else
        {
            Backdrop.Paint(d, 0.55f);
            DrawRitualBoard(d);
        }
        var g = _g;
        DrawHero(d, _foe);
        DrawHero(d, _me);

        // Board & permanent rows.
        DrawPerms(d, _foe); DrawPerms(d, _me);
        DrawBoard(d, _foe.Creatures); DrawBoard(d, _me.Creatures);
        DrawBlockLines(d);
        DrawGhosts(d);

        // Divider line / turn banner.
        string banner = g.IsOver ? "Game over" : g.Phase switch
        {
            Phase.Mulligan => "Mulligan",
            Phase.Reaction => g.Current == _me ? "Enemy attacks! Cast a Reaction or pass." : "Enemy may react...",
            Phase.Block => g.Current == _me ? "Choose blockers: click your creature, then the attacker." : "Enemy chooses blockers...",
            _ => g.Active == _me ? $"Your turn {g.TurnNumber} - main phase" : $"Enemy turn {g.TurnNumber}",
        };
        if (!d.IsFancy)
            d.TextC(banner, new Rectangle(350, 296, 900, 22), g.Active == _me ? Gx.Gold : new Color(255, 140, 120), 2, shadow: true);
        if (_targeting is not null) d.TextC(_targeting.Prompt, new Rectangle(350, 646, 900, 22), Gx.Gold, 2, shadow: true);
        else if (_status.Length > 0 && _statusAge < 4.5f) d.TextC(_status, new Rectangle(350, 646, 900, 22), new Color(255, 200, 150), 2, shadow: true);

        DrawHand(d);
        DrawSidePanels(d, banner);
        App.Vfx.Draw(d);
        DrawReveal(d);
        App.Vfx.DrawOverlay(d);
        DrawTurnSweep(d);
        // Floating life changes.
        foreach (var f in _floaters)
        {
            var p = f.Pos + new Vector2(0, -f.Age * 28);
            d.Font.DrawShadow(d.Sb, f.Text, p, f.Color * Math.Clamp(1.6f - f.Age, 0, 1), 4);
        }
        // Dragged card.
        if (_dragging && _dragCard is not null)
        {
            var m = App.Input.Mouse;
            CardRenderer.Compact(d, _dragCard.Def, new Rectangle(m.X - HandW / 2, m.Y - 50, HandW, HandH), CardFlags.Selected, _dragCard, g);
            if (_dragCard.Def.IsInstant || true) d.TextC("Drop on the board to play / on your hero bar to attach as shard", new Rectangle(350, 666, 900, 20), Gx.Dim, 1);
        }
        if (g.Phase == Phase.Mulligan && g.Current == _me && !_demo) DrawMulligan(d);
        if (g.IsOver && _overTimer > 0.9f) DrawGameOver(d);
        if (_paused) DrawPause(d);
    }

    private void DrawHero(Gx d, Player p)
    {
        var r = HeroRect(p);
        bool mine = p == _me;
        bool targetable = _targeting is not null && _targeting.Legal.Any(t => t.Hero == p);
        var col = mine ? new Color(70, 110, 190) : new Color(190, 80, 70);
        if (d.IsFancy)
        {
            col = mine ? FancyVisual.Teal : new Color(218, 119, 98);
            d.Fancy.Panel(r, targetable ? Gx.Gold : col, new Color(16, 24, 34));
        }
        else d.Panel(r, new Color(20, 20, 36, 235), targetable ? Gx.Gold : col, 5);
        if (targetable) d.Border(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 2, Gx.Gold);
        bool turn = _g.Active == p && !_g.IsOver;
        if (turn) d.Rect(new Rectangle(r.X + 6, r.Bottom - 4, r.Width - 12, 2), Gx.Gold);
        // Life heart
        var lifeCenter = new Vector2(r.X + 40, r.Center.Y);
        if (d.IsFancy)
        {
            d.GlowAt(lifeCenter, 34, col * 0.59f);
            d.RingAt(lifeCenter, 26, col);
            d.Disc(lifeCenter, 20, new Color(23, 35, 45));
        }
        else
        {
            d.Disc(lifeCenter, 28, new Color(150, 30, 50));
            d.Disc(lifeCenter, 24, new Color(210, 60, 80));
        }
        d.TextC(p.Life.ToString(), new Rectangle(r.X + 12, r.Y + 10, 56, 50), Color.White, 3, shadow: true);
        d.Text(p.Name + (turn ? "  (active)" : ""), new Vector2(r.X + 80, r.Y + 10), Gx.Ink, 2);
        string info = $"Hand {p.Hand.Count}   Deck {p.Deck.Count}   Grave {p.Graveyard.Count}";
        d.Text(info, new Vector2(r.X + 80, r.Y + 32), Gx.Dim, 1);
        if (p.OverloadNext > 0) d.Text($"Overload {p.OverloadNext}", new Vector2(r.X + 80, r.Y + 46), new Color(255, 160, 100), 1);
        // Shards
        int n = p.Shards.Count;
        if (n > 0 && d.IsFancy)
            for (int i = 1; i < n; i++)
                d.Line(new Vector2(r.X + 450 + (i - 1) * 40, r.Y + 42), new Vector2(r.X + 450 + i * 40, r.Y + 42), 2, FancyVisual.Teal * (0.25f + 0.2f * MathF.Sin(d.Time * 3 - i)));
        d.Text($"Shards {p.ReadyShards}/{n + p.TempShards}", new Vector2(r.X + 440, r.Y + 6), Gx.Ink, 1);
        for (int i = 0; i < n; i++)
        {
            var s = p.Shards[i];
            var c = new Vector2(r.X + 450 + i * 40, r.Y + 42);
            var fc = Gx.FactionColor(s.Def.Faction);
            if (s.ShardSpent) { d.RingAt(c, 14, fc * 0.6f); d.Disc(c, 9, fc * 0.18f); }
            else { d.GlowAt(c, 24, fc * 0.5f); d.Dia(c, 26, 0, fc); d.Dia(c, 14, 0, Color.Lerp(fc, Color.White, 0.5f)); }
        }
        for (int i = 0; i < p.TempShards; i++)
            d.Dia(new Vector2(r.X + 450 + (n + i) * 40, r.Y + 42), 22, 0, Color.White);
        if (mine && !_me.AttachedThisTurn && _g.Active == _me && _g.Phase == Phase.Main && _me.Shards.Count < Player.MaxShards)
            d.Text("Attach a shard: right-click a hand card or drag it here", new Vector2(r.X + 440, r.Bottom - 16), new Color(150, 220, 160), 1);
        // Enemy hand backs
        if (!mine)
            for (int i = 0; i < p.Hand.Count; i++)
                CardRenderer.Back(d, new Rectangle(r.Right - 30 - (p.Hand.Count - i) * 20, r.Y + 8, 22, 40));
    }

    private void DrawPerms(Gx d, Player p)
    {
        var list = new List<Card>();
        if (p.Location is not null) list.Add(p.Location);
        list.AddRange(p.Relics);
        foreach (var c in list)
        {
            if (!_rects.TryGetValue(c.Id, out var r)) continue;
            var fc = Gx.FactionColor(c.Def.Faction);
            bool tgt = _targeting?.Legal.Any(t => t.Card == c) == true;
            if (d.IsFancy) d.Fancy.Panel(r, tgt ? Gx.Gold : fc, Color.Lerp(FancyVisual.Surface, fc, 0.17f));
            else d.Panel(r, Gx.FactionDark(c.Def.Faction), tgt ? Gx.Gold : fc, 4);
            if (tgt) d.GlowAt(new Vector2(r.Center.X, r.Center.Y), 90, Gx.Gold * 0.45f);
            CardArt.Glyph(d, c.Def.Faction, new Vector2(r.X + 24, r.Center.Y), 30, fc);
            d.Text(d.Font.Truncate(c.Name, 100, 1), new Vector2(r.X + 46, r.Y + 8), Gx.Ink, 1);
            d.Text(c.Def.Type.ToString(), new Vector2(r.X + 46, r.Y + 22), Gx.Dim, 1);
            bool act = c.Def.Abilities.Any(a => a.Kind == AbilityKind.Activated);
            if (act) d.Text(c.Exhausted ? "used" : "click: use", new Vector2(r.X + 46, r.Y + 38), c.Exhausted ? Gx.Dim : Gx.Gold, 1);
            if (c.Exhausted) d.Rect(r, new Color(0, 0, 0, 110));
        }
    }

    private void DrawBoard(Gx d, List<Card> cards)
    {
        foreach (var c in cards)
        {
            if (!_rects.TryGetValue(c.Id, out var r)) continue;
            var flags = CardFlags.None;
            if (_attackers.Contains(c.Id)) flags |= CardFlags.Selected;
            if (c.IsAttacking) flags |= CardFlags.Attacking;
            if (_blocks.ContainsKey(c.Id)) flags |= CardFlags.Blocker;
            if (_blockerPick == c) flags |= CardFlags.Selected;
            if (_targeting?.Legal.Any(t => t.Card == c) == true) flags |= CardFlags.Target;
            if (HumanActs && _g.Phase == Phase.Main && c.Controller == _me && _g.CanAttack(c) && !_attackers.Contains(c.Id)) flags |= CardFlags.Playable;
            if (HumanActs && _g.Phase == Phase.Block && c.Controller == _foe && _g.Attackers.Contains(c)) flags |= CardFlags.Target;
            if (c.Exhausted && !c.IsAttacking) flags |= CardFlags.Dim;
            if (_hover == c) flags |= CardFlags.Hover;
            CardRenderer.Compact(d, c.Def, Jolt(c, r), flags, c, _g);
            if (c.Zone == Zone.Battlefield && _g.HasKw(c, Keyword.Barrier) && !c.BarrierUsed)
            {
                var jr = Jolt(c, r);
                d.Border(new Rectangle(jr.X - 3, jr.Y - 3, jr.Width + 6, jr.Height + 6), 2, new Color(150, 230, 255) * (0.45f + 0.3f * MathF.Sin(d.Time * 4)));
            }
            if (c.Controller == _me && c.Zone == Zone.Battlefield && c.Def.Abilities.Any(a => a.Kind == AbilityKind.Activated))
                d.Text("R-click: ability", new Vector2(r.X + 6, r.Bottom + 2), Gx.Gold, 1);
        }
    }

    private void DrawBlockLines(Gx d)
    {
        foreach (var (b, a) in _blocks)
            if (_rects.TryGetValue(b, out var rb) && _rects.TryGetValue(a, out var ra))
                d.Line(new Vector2(rb.Center.X, rb.Y), new Vector2(ra.Center.X, ra.Bottom), 3, new Color(90, 200, 255, 220));
        if (_g.Phase == Phase.Block || _g.Attackers.Count > 0)
            foreach (var (aid, blockers) in _g.Blocks)
                foreach (var b in blockers)
                    if (_rects.TryGetValue(b.Id, out var rb) && _rects.TryGetValue(aid, out var ra))
                        d.Line(new Vector2(rb.Center.X, rb.Center.Y), new Vector2(ra.Center.X, ra.Center.Y), 3, new Color(255, 220, 90, 200));
    }

    private void DrawHand(Gx d)
    {
        foreach (var id in _handOrder)
        {
            var c = _g.FindCard(id)!;
            if (!_rects.TryGetValue(id, out var r)) continue;
            var flags = CardFlags.None;
            bool playable = HumanActs && (_g.Phase == Phase.Main && _g.WhyNotPlayable(_me, c) is null
                                          || _g.Phase == Phase.Reaction && c.Def.Type == CardType.Reaction && _g.WhyNotPlayable(_me, c) is null);
            if (playable) flags |= CardFlags.Playable;
            else if (HumanActs) flags |= CardFlags.Dim;
            if (_hover == c) flags |= CardFlags.Hover;
            CardRenderer.Compact(d, c.Def, r, flags, c, _g);
        }
    }

    private void DrawSidePanels(Gx d, string banner)
    {
        // Left: zoom
        var inspect = new Rectangle(8, 8, 330, 880);
        if (d.IsFancy) d.Fancy.Panel(inspect, fill: new Color(14, 23, 33) * 0.96f);
        else d.Panel(inspect, new Color(14, 14, 26, 200), new Color(60, 56, 100), 5);
        var hover = _hover;
        if (hover is not null && !(hover.Controller == _foe && hover.Zone == Zone.Hand))
        {
            CardRenderer.Full(d, hover.Def, new Rectangle(23, 24, 300, 420), hover, _g);
            var lines = RulesText.Flags(_g.KeywordsOf(hover)).Select(RulesText.KeywordHelp).ToList();
            if (hover.Def.Overload > 0) lines.Add($"Overload {hover.Def.Overload}: that many shards stay spent next turn.");
            if (hover.Zone == Zone.Battlefield && _g.CostOf(hover.Controller, hover) != hover.Def.Cost) lines.Add($"Current cost {_g.CostOf(hover.Controller, hover)}.");
            d.Font.DrawWrapped(d.Sb, string.Join("\n", lines), new Rectangle(20, 456, 306, 200), Gx.Dim, 1);
        }
        else
        {
            if (d.IsFancy)
            {
                var center = new Vector2(inspect.Center.X, 193);
                d.GlowAt(center, 110, FancyVisual.Teal * 0.24f);
                d.RingAt(center, 38, FancyVisual.Edge);
                d.Dia(center, 32, MathHelper.PiOver4, FancyVisual.Teal * 0.50f);
            }
            d.TextC("Hover a card to inspect it.", new Rectangle(20, d.IsFancy ? 233 : 200, 306, 60), Gx.Dim, 2);
        }
        d.Text("Hotkeys", new Vector2(20, 700), Gx.Ink, 1);
        d.Font.DrawWrapped(d.Sb, "Space: end turn / pass\nEnter: attack / confirm\nEsc: pause or cancel\nR-click hand: attach shard", new Rectangle(20, 716, 306, 80), Gx.Dim, 1);

        // Right: log
        var logR = new Rectangle(1262, 8, 330, 560);
        if (d.IsFancy) d.Fancy.Panel(logR, fill: new Color(14, 23, 33) * 0.96f);
        else d.Panel(logR, new Color(14, 14, 26, 220), new Color(60, 56, 100), 5);
        d.Text("TURN LOG", new Vector2(logR.X + 12, logR.Y + 8), Gx.Gold, 2);
        var wrapped = new List<(string text, Color col)>();
        foreach (var e in _g.Log)
        {
            var col = e.Player == _me.Index && e.Player >= 0 ? new Color(150, 190, 255) : e.Player >= 0 ? new Color(255, 170, 140) : Gx.Dim;
            foreach (var l in d.Font.Wrap(e.Text, logR.Width - 24, 1)) wrapped.Add((l, col));
        }
        int rows = (logR.Height - 40) / 11;
        int endIdx = Math.Max(0, wrapped.Count - _logScroll);
        int startIdx = Math.Max(0, endIdx - rows);
        for (int i = startIdx; i < endIdx; i++) d.Text(wrapped[i].text, new Vector2(logR.X + 12, logR.Y + 30 + (i - startIdx) * 11), wrapped[i].col, 1);

        // Phase info and buttons
        string who = _g.IsOver ? "Game over" : _g.Current == _me ? "Your move" : "Waiting for enemy...";
        d.TextC(who, new Rectangle(1262, 574, 330, 20), _g.Current == _me ? Gx.Gold : Gx.Dim, 2);
        if (HumanActs && _g.Phase is Phase.Main or Phase.Reaction or Phase.Block)
        {
            _primary.Draw(d); if (_secondary.Label.Length > 0) _secondary.Draw(d);
        }
        _menu.Draw(d);
        d.Text($"Turn {_g.TurnNumber}   Seed {_seed % 100000}", new Vector2(1284, 724), Gx.Dim, 1);
        if (d.IsFancy)
        {
            d.Fancy.Panel(new Rectangle(1284, 746, 296, 76));
            var accent = _g.Active == _me ? FancyVisual.Teal : new Color(240, 152, 122);
            d.Font.DrawWrapped(d.Sb, banner, new Rectangle(1296, 758, 272, 55), accent, 2);
        }
    }

    private void DrawMulligan(Gx d)
    {
        DrawDialog(d, new Rectangle(250, 160, 1100, 480), 150);
        d.TextC("OPENING HAND", new Rectangle(250, 172, 1100, 34), Gx.Gold, 4, shadow: true);
        d.TextC($"{_g.Players[_g.FirstPlayer].Name} {(_g.FirstPlayer == 0 ? "go" : "goes")} first. You may mulligan once (reshuffle and draw 4).", new Rectangle(250, 214, 1100, 20), Gx.Dim, 2);
        int n = _me.Hand.Count;
        int x0 = 800 - (n * (HandW + 10) - 10) / 2;
        for (int i = 0; i < n; i++)
        {
            var c = _me.Hand[i];
            var r = new Rectangle(x0 + i * (HandW + 10), 270, HandW, HandH);
            CardRenderer.Compact(d, c.Def, r, _hover == c ? CardFlags.Hover : CardFlags.None, c, _g);
            if (r.Contains(App.Input.Mouse)) _hover = c;
        }
        _keep.Draw(d, 3); _mull.Draw(d, 2);
    }

    private void DrawGameOver(Gx d)
    {
        var r = new Rectangle(500, 150, 600, 570);
        DrawDialog(d, r, 170);
        bool win = _g.WinnerIndex == _me.Index && !_g.IsDraw;
        string title = _g.IsDraw ? "DRAW" : _demo ? $"{_g.Players[_g.WinnerIndex].Name} WINS" : win ? "VICTORY" : "DEFEAT";
        var col = _g.IsDraw ? Gx.Ink : win ? new Color(255, 215, 100) : new Color(230, 90, 80);
        d.TextC(title, new Rectangle(r.X, r.Y + 30, r.Width, 70), col, 8, shadow: true);
        d.TextC(_g.EndReason, new Rectangle(r.X, r.Y + 120, r.Width, 22), Gx.Dim, 2);
        d.TextC($"Turns: {_g.TurnNumber}     Your life: {_me.Life}     Enemy life: {_foe.Life}", new Rectangle(r.X, r.Y + 160, r.Width, 22), Gx.Ink, 2);
        d.TextC($"Your deck: {_myDeck.Name}\nOpponent: {_foeDeck.Name}", new Rectangle(r.X, r.Y + 200, r.Width, 50), Gx.Dim, 2);
        _rematch.Draw(d, 3); _toDecks.Draw(d, 2); _toMenu.Draw(d, 2);
    }

    private void DrawPause(Gx d)
    {
        DrawDialog(d, new Rectangle(620, 280, 360, 260), 170);
        d.TextC("PAUSED", new Rectangle(620, 296, 360, 40), Gx.Gold, 4, shadow: true);
        _resume.Draw(d, 3); _concede.Draw(d, 3);
    }

    private static void DrawDialog(Gx d, Rectangle panel, int dim)
    {
        d.Rect(new Rectangle(0, 0, App.VW, App.VH), new Color(0, 0, 0, dim));
        if (d.IsFancy) d.Fancy.Panel(panel, FancyVisual.Brass);
        else d.Panel(panel, new Color(22, 22, 38), new Color(150, 130, 230), 6);
    }
}
