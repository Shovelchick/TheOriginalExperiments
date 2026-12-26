using Aetherfall.Client.Audio;
using Aetherfall.Client.Gfx;
using CardGame.Core;
using Microsoft.Xna.Framework;

namespace Aetherfall.Client.Screens;

/// <summary>Everything that only affects how a match looks and sounds: card motion, effects and reveals.</summary>
public sealed partial class MatchScreen
{
    private sealed class Ghost { public Card Card = null!; public Rectangle Rect; public float Age; }

    private readonly Dictionary<int, Vector4> _shown = [];
    private readonly Dictionary<int, (Card card, int damage)> _seen = [];
    private readonly Dictionary<int, float> _jolt = [];
    private readonly List<Ghost> _ghosts = [];
    private Card? _reveal;
    private float _revealAge = 9, _turnAge = 9;
    private int _lastTurn, _lastHand = -1;
    private bool _endCued;

    private Dictionary<int, Rectangle> Snapshot() => new(_rects);

    /// <summary>Replaces each card's layout slot with where it currently is on its way there.</summary>
    private void ApplyMotion()
    {
        foreach (var id in _rects.Keys.ToList())
            if (_shown.TryGetValue(id, out var v)) _rects[id] = new Rectangle((int)MathF.Round(v.X), (int)MathF.Round(v.Y), (int)MathF.Round(v.Z), (int)MathF.Round(v.W));
    }

    private void UpdatePresentation(float dt)
    {
        _revealAge += dt; _turnAge += dt;
        for (int i = _ghosts.Count - 1; i >= 0; i--) if ((_ghosts[i].Age += dt) > 0.6f) _ghosts.RemoveAt(i);
        foreach (var id in _jolt.Keys.ToList()) if ((_jolt[id] -= dt) <= 0) _jolt.Remove(id);

        // Work out the layout targets (without motion applied) and ease every card towards its slot.
        var previous = new Dictionary<int, Vector4>(_shown);
        _shown.Clear();
        Layout();
        float k = 1 - MathF.Pow(0.00002f, dt);
        foreach (var (id, r) in _rects)
        {
            var target = new Vector4(r.X, r.Y, r.Width, r.Height);
            if (!previous.TryGetValue(id, out var from))
            {
                // Newcomers fly in: from your deck into the hand, or out of their controller's hero bar.
                var card = _g.FindCard(id)!;
                var hero = HeroRect(card.Controller);
                from = card.Zone == Zone.Hand ? new Vector4(1300, 760, 60, 84) : new Vector4(hero.Center.X - 40, hero.Y, 80, 70);
            }
            _shown[id] = Vector4.Lerp(from, target, k);
        }

        if (_g.TurnNumber != _lastTurn) { _lastTurn = _g.TurnNumber; _turnAge = 0; }
        if (_lastHand >= 0 && _me.Hand.Count > _lastHand) App.Cue(Cue.Draw);
        _lastHand = _me.Hand.Count;
    }

    /// <summary>Notices damage and departures, so they get a reaction no matter what caused them.</summary>
    private void TrackBoard()
    {
        var present = new HashSet<int>();
        foreach (var p in _g.Players)
            foreach (var c in p.Permanents)
            {
                present.Add(c.Id);
                if (_seen.TryGetValue(c.Id, out var old) && c.Damage > old.damage && _rects.TryGetValue(c.Id, out var r))
                {
                    _jolt[c.Id] = 0.35f;
                    App.Vfx.Slash(r.Center.ToVector2());
                    _floaters.Add(new Floater { Pos = new Vector2(r.Center.X - 12, r.Y + 40), Text = "-" + (c.Damage - old.damage), Color = new Color(255, 120, 100) });
                    App.Cue(Cue.Clash);
                }
                _seen[c.Id] = (c, c.Damage);
            }
        foreach (var (id, old) in _seen.ToList())
        {
            if (present.Contains(id)) continue;
            _seen.Remove(id);
            if (!_shown.TryGetValue(id, out var v) && !_lastRects.ContainsKey(id)) continue;
            var r = _lastRects.TryGetValue(id, out var last) ? last : new Rectangle((int)v.X, (int)v.Y, (int)v.Z, (int)v.W);
            App.Vfx.Death(r.Center.ToVector2(), Gx.FactionColor(old.card.Def.Faction));
            if (r.Height > 100) _ghosts.Add(new Ghost { Card = old.card, Rect = r });
        }
        _lastRects.Clear();
        foreach (var (id, r) in _rects) if (present.Contains(id)) _lastRects[id] = r;
    }

    private readonly Dictionary<int, Rectangle> _lastRects = [];

    private Rectangle Jolt(Card c, Rectangle r)
    {
        if (_jolt.TryGetValue(c.Id, out var j)) r.Offset((int)(MathF.Sin(j * 90) * j * 26), 0);
        if (c.IsAttacking) r.Offset(0, (int)((c.Controller == _me ? -1 : 1) * MathF.Abs(MathF.Sin(App.Painter.Time * 6)) * 9));
        else if (App.Painter.IsFancy && !c.Exhausted) r.Offset(0, (int)MathF.Round(MathF.Sin(App.Painter.Time * 1.7f + c.Id) * 2));
        return r;
    }

    private Vector2 Center(int id, Dictionary<int, Rectangle> before)
    {
        if (id == _me.TargetId) return HeroRect(_me).Center.ToVector2();
        if (id == _foe.TargetId) return HeroRect(_foe).Center.ToVector2();
        if (before.TryGetValue(id, out var r)) return r.Center.ToVector2();
        return _rects.TryGetValue(id, out var now) ? now.Center.ToVector2() : new Vector2(800, 320);
    }

    private void PresentAction(GameAction action, Dictionary<int, Rectangle> before)
    {
        switch (action)
        {
            case AttachShardAction shard when _g.FindCard(shard.CardId) is { } card:
            {
                var owner = card.Controller;
                var hero = HeroRect(owner);
                var socket = new Vector2(hero.X + 450 + Math.Max(0, owner.Shards.Count - 1) * 40, hero.Y + 42);
                var from = before.TryGetValue(card.Id, out var r) ? r.Center.ToVector2() : new Vector2(hero.Right - 60, hero.Center.Y);
                var color = Gx.FactionColor(card.Def.Faction);
                App.Vfx.ShardFlight(from, socket, color);
                App.Cue(Cue.Shard);
                Layout();
                foreach (var perm in owner.Permanents.Where(c => c.Def.Abilities.Any(a => a.Trigger == Trigger.Resonate)))
                    if (_rects.TryGetValue(perm.Id, out var pr)) App.Vfx.Resonance(socket, pr.Center.ToVector2(), color);
                break;
            }
            case PlayCardAction play: Present(play.CardId, play.Target, before); break;
            case CastReactionAction reaction: Present(reaction.CardId, reaction.Target, before); break;
            case ActivateAction activate when _g.FindCard(activate.CardId) is { } source:
                if (activate.Target != GameAction.NoTarget) App.Vfx.ShardFlight(Center(source.Id, before), Center(activate.Target, before), Gx.FactionColor(source.Def.Faction));
                else App.Burst(Center(source.Id, before), Gx.FactionColor(source.Def.Faction));
                App.Cue(Vfx.CueFor(source.Def.Faction));
                break;
            case DeclareAttackersAction { AttackerIds.Count: > 0 } attack:
                foreach (var id in attack.AttackerIds) App.Burst(Center(id, before), new Color(255, 120, 90));
                App.Cue(Cue.Clash);
                break;
        }
    }

    private void Present(int cardId, int targetId, Dictionary<int, Rectangle> before)
    {
        if (_g.FindCard(cardId) is not { } card) return;
        var def = card.Def;
        var caster = card.Controller;
        var other = _g.OpponentOf(caster);
        Layout();
        bool mine = caster == _me;
        var slot = new Vector2(800, mine ? 408 : 232);
        var origin = def.IsInstant ? new Vector2(800, 320) : _rects.TryGetValue(card.Id, out var now) ? now.Center.ToVector2() : slot;
        // Spells have no place on the board, and an opponent's card is new to you: show it large for a moment.
        if (def.IsInstant || (!mine && def.Type == CardType.Champion)) { _reveal = card; _revealAge = 0; }

        if (!Vfx.HasSignature(def))
        {
            App.Burst(origin, Gx.FactionColor(def.Faction));
            App.Cue(Cue.Card);
            return;
        }
        var enemies = before.Keys.Where(id => _g.FindCard(id) is { } c && c.Def.IsCreatureLike && c.Zone != Zone.Hand && other.Index == c.Owner.Index)
            .Select(id => before[id].Center.ToVector2()).ToList();
        var allies = caster.Creatures.Where(c => c.Id != card.Id && _rects.ContainsKey(c.Id)).Select(c => _rects[c.Id].Center.ToVector2()).ToList();
        var row = new Rectangle(360, mine ? 150 : 326, 880, CardH);
        Vector2? target = targetId == GameAction.NoTarget ? null : Center(targetId, before);
        App.Cue(App.Vfx.Signature(def, origin, target, enemies, allies, row));
    }

    /// <summary>Screenshot helper: puts one card's effect on a populated board without playing it.</summary>
    private void Showcase(string cardId)
    {
        var def = App.Db.Get(cardId);
        _g.Apply(new MulliganAction(false));
        _g.Apply(new MulliganAction(false));
        for (int guard = 0; guard < 120 && !_g.IsOver && (_g.TurnNumber < 11 || _g.Phase != Phase.Main); guard++) _g.Apply(_ai.Decide(_g));
        Layout();
        var card = new Card(100_000, def, _me);
        var row = new Rectangle(360, 150, 880, CardH);
        var allies = _me.Creatures.Where(c => _rects.ContainsKey(c.Id)).Select(c => _rects[c.Id].Center.ToVector2()).ToList();
        var enemies = _foe.Creatures.Where(c => _rects.ContainsKey(c.Id)).Select(c => _rects[c.Id].Center.ToVector2()).ToList();
        _reveal = card; _revealAge = 0;
        App.Vfx.Signature(def, new Vector2(800, def.IsInstant ? 320 : 408), null, enemies, allies, row);
    }

    private void DrawReveal(Gx d)
    {
        if (_reveal is null || _revealAge >= 1.5f) return;
        float appear = MathF.Min(1, _revealAge / 0.18f);
        if (_revealAge > 1.25f) appear = (1.5f - _revealAge) / 0.25f;
        int w = (int)(236 * (0.7f + 0.3f * appear)), h = (int)(330 * (0.7f + 0.3f * appear));
        // Off to the side of the lane so the effect stays visible.
        var r = new Rectangle(1140 - w / 2, 322 - h / 2, w, h);
        if (appear > 0.8f) CardRenderer.Full(d, _reveal.Def, r);
        else CardRenderer.Back(d, r);
    }

    private void DrawGhosts(Gx d)
    {
        foreach (var g in _ghosts)
        {
            float k = g.Age / 0.6f;
            // The card breaks into tumbling pieces.
            var faction = Gx.FactionColor(g.Card.Def.Faction);
            const int cols = 5, rows = 7;
            var tile = new Vector2(g.Rect.Width / (float)cols, g.Rect.Height / (float)rows);
            for (int i = 0; i < cols * rows; i++)
            {
                var home = new Vector2(g.Rect.X + (i % cols + 0.5f) * tile.X, g.Rect.Y + (i / cols + 0.5f) * tile.Y);
                var push = (home - g.Rect.Center.ToVector2()) * (0.9f + i * 7 % 5 * 0.2f);
                var at = home + push * k + new Vector2(0, 130 * k * k);
                float size = MathF.Min(tile.X, tile.Y) * (1.25f - k);
                d.Dia(at, size, (i % 2 == 0 ? 1 : -1) * k * (2 + i % 3), Color.Lerp(faction, Color.White, 0.7f * (1 - k)) * ((1 - k) * 0.85f));
            }
        }
    }

    private void DrawTurnSweep(Gx d)
    {
        if (_turnAge >= 1.1f || App.Vfx.BannerActive || _g.IsOver || _g.Phase == Phase.Mulligan) return;
        float a = MathF.Min(1, MathF.Min(_turnAge / 0.18f, (1.1f - _turnAge) / 0.3f));
        bool mine = _g.Active == _me;
        var color = mine ? (d.IsFancy ? FancyVisual.Teal : Gx.Gold) : new Color(238, 132, 100);
        float x = 800 + (_turnAge - 0.55f) * 120;
        var band = new Rectangle(350, 298, 900, 44);
        d.Rect(band, new Color(4, 8, 14) * (0.75f * a));
        d.Rect(new Rectangle(band.X, band.Y, band.Width, 2), color * a);
        d.Rect(new Rectangle(band.X, band.Bottom - 2, band.Width, 2), color * a);
        d.TextC(mine ? "YOUR TURN" : "ENEMY TURN", new Rectangle((int)x - 450, band.Y, 900, 44), color * a, 3);
    }

    /// <summary>Coloured light on each side of the arena, matched to the shards that player has attached.</summary>
    private void DrawFactionAuras(Gx d)
    {
        foreach (var p in _g.Players)
        {
            var factions = p.Shards.GroupBy(s => s.Def.Faction).OrderByDescending(x => x.Count()).Select(x => x.Key).Take(2).ToList();
            for (int i = 0; i < factions.Count; i++)
            {
                var at = new Vector2(i == 0 ? 420 : 1180, p == _me ? 500 : 140);
                float pulse = 0.14f + 0.05f * MathF.Sin(d.Time * 1.3f + i * 2);
                d.GlowAt(at, 90 + p.Shards.Count * 16, Gx.FactionColor(factions[i]) * pulse);
            }
        }
    }

    /// <summary>Procedural mode's playmat: a hex lattice and a turning summoning circle.</summary>
    private void DrawRitualBoard(Gx d)
    {
        var active = _g.Active == _me ? new Color(110, 170, 255) : new Color(255, 130, 110);
        var lane = new Rectangle(350, 144, 900, 352);
        d.Rect(lane, new Color(8, 8, 22) * 0.72f);
        d.Border(lane, 1, active * 0.55f);
        const float radius = 34;
        for (int row = 0; row < 6; row++)
            for (int col = 0; col < 14; col++)
            {
                var c = new Vector2(402 + col * radius * 1.82f + (row % 2) * radius * 0.91f, 180 + row * radius * 1.56f);
                if (c.X > lane.Right - radius || c.Y > lane.Bottom - radius) continue;
                float wave = MathF.Max(0, MathF.Sin(Vector2.Distance(c, new Vector2(800, 320)) * 0.022f - d.Time * 2.2f));
                for (int k = 0; k < 6; k++)
                {
                    float a = k * MathF.PI / 3 + MathF.PI / 6, b = a + MathF.PI / 3;
                    d.Line(c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius, c + new Vector2(MathF.Cos(b), MathF.Sin(b)) * radius, 1, active * (0.07f + 0.2f * wave * wave));
                }
            }
        var center = new Vector2(800, 320);
        for (int ring = 0; ring < 2; ring++)
        {
            int sides = ring == 0 ? 6 : 3;
            float r = ring == 0 ? 150 : 108, spin = d.Time * (ring == 0 ? 0.12f : -0.2f);
            for (int i = 0; i < sides; i++)
            {
                float a = spin + i * MathF.Tau / sides, b = a + MathF.Tau / sides;
                d.Line(center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, center + new Vector2(MathF.Cos(b), MathF.Sin(b)) * r, 2, Gx.Gold * 0.28f);
                d.Dia(center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, 12, a, Gx.Gold * 0.55f);
            }
        }
        d.Line(new Vector2(354, 320), new Vector2(1246, 320), 1, active * 0.6f);
    }
}
