// 261130_code
// 261130_documentation

using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheWizard.Data;
using TheWizard.Rules;

namespace TheWizard.Scenes;

/// <summary>
/// The game board: the opponent on the top half and the player on the bottom. The rules live in
/// <see cref="Match"/>; this scene shows it with its animations, takes the player's drags and clicks, paces the
/// computer and moves on from one battle to the next.
/// </summary>
internal sealed class GameBoardScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly BoardSettings _settings;
    private readonly UiFont _font;
    private readonly UiFont _cardFont;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private readonly RoundedShapes _rounded;
    private readonly Random _random;
    private readonly Campaign _campaign;
    private readonly Dictionary<Side, (CharacterData Character, Texture2D Portrait)> _sides = [];
    private MatchSettings _setup;
    private OpponentBehavior _behavior;
    private Match _match;
    private int? _dragged;
    private Point _grab;
    private Point _pointer;
    // For each slot, how far its sleep icon has faded in, and how long it has been showing.
    private readonly Dictionary<(Side Side, int Slot), (float Level, float Age)> _sleepers = [];
    private string? _notice;
    private AttackResult? _attack;
    private SpellResult? _spell;
    private SpellAnimation? _animation;
    // The target as it was before the spell, shown until the animation reaches it.
    private (Side Side, int Slot, CardDefinition Card, int Defense)? _struck;
    private TimeSpan _wait;

    /// <summary>Loads the board and starts a new game.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="random">The source of randomness; the shared one if <see langword="null"/>.</param>
    public GameBoardScene(GraphicsDevice device, GameData data, Random? random = null)
    {
        _device = device;
        _data = data;
        _random = random ?? Random.Shared;
        _settings = data.Load<BoardSettings>("GameBoard/GameBoard.json");
        _font = new UiFont(device, data, _settings.Font);
        _cardFont = new UiFont(device, data, _settings.CardFont);
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        _rounded = new RoundedShapes(device);

        _setup = data.Load<MatchSettings>("Match.json");
        _campaign = new Campaign(_setup.Opponents.Length);
        StartMatch();
    }

    /// <summary>The game being shown.</summary>
    internal Match Match => _match;

    /// <summary>Reads the files and starts a game against the campaign's current opponent.</summary>
    [MemberNotNull(nameof(_match), nameof(_setup), nameof(_behavior))]
    private void StartMatch()
    {
        GameRules rules = _data.Load<GameRules>("Rules/Rules.json");
        _setup = _data.Load<MatchSettings>("Match.json");
        SideSettings opponent = _setup.Opponents[_campaign.Opponent];
        foreach ((Side side, SideSettings who) in new[] { (Side.Player, _setup.Player), (Side.Opponent, opponent) })
        {
            _sides[side] = (_data.Load<CharacterData>(who.Character), _data.LoadTexture(_device, who.Portrait));
        }

        _behavior = _data.LoadBehavior(opponent);
        _match = new Match(rules, _data.LoadDeck(_setup.Player, rules), _data.LoadDeck(opponent, rules), _random);
        _sleepers.Clear();
        _animation = null;
        _struck = null;
        _dragged = null;
        _notice = null;
        _attack = null;
        _spell = null;
        _wait = TimeSpan.Zero;
    }

    /// <summary>Where things go on the board.</summary>
    private BoardLayout Layout => _settings.Layout;

    /// <summary>Text sizes, borders and spacing on the board.</summary>
    private BoardStyle Style => _settings.Style;

    /// <summary>True while the player may cast cards or end the turn.</summary>
    private bool PlayersMove => _match is { Current: Side.Player, Phase: TurnPhase.Play };

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _pointer = ToDesign(input.Pointer);
        FadeSleepers((float)elapsed.TotalSeconds);
        // Play waits while a spell is on its way, so the board does not move under it.
        if (_animation is { } animation)
        {
            animation.Advance(elapsed);
            if (animation.Finished)
            {
                _animation = null;
                _wait = TimeSpan.Zero;
            }
        }
        else if (_match.Phase == TurnPhase.Over)
        {
            if (input.Clicked && Layout.PlayAgainButton.Bounds.Contains(_pointer))
            {
                _campaign.Finish(_match.Winner!.Value);
                StartMatch();
            }
        }
        else if (PlayersMove)
        {
            if (_dragged is { } hand)
            {
                if (!input.Held)
                    Drop(hand);
            }
            else if (input.Clicked)
            {
                Press();
            }
        }
        else
        {
            Pace(elapsed);
        }

        return this;
    }

    /// <summary>Handles the button going down on the End Turn button or a card in hand.</summary>
    private void Press()
    {
        _attack = null;
        _spell = null;
        _notice = null;
        PlayerState player = _match[Side.Player];

        if (Layout.EndTurnButton.Bounds.Contains(_pointer))
        {
            _wait = TimeSpan.Zero;
            _match.BeginBattle();
            return;
        }

        if (HandCardAt(_pointer) is not { } i)
            return;

        CardDefinition card = player.Hand[i];
        if (_match.CanCast(i))
        {
            _dragged = i;
            _grab = _pointer - HandBounds(i, player.Hand.Count).Location;
        }
        else
        {
            _notice = card.Cost > player.Mana
                ? Fill(_settings.Text.TooExpensive, ("card", card.Name), ("cost", card.Cost))
                : card.Type == CardType.Spell
                    ? Fill(card.Damage > 0 ? _settings.Text.NoTarget : _settings.Text.NoAlly, ("card", card.Name))
                : _settings.Text.BoardFull;
        }
    }

    /// <summary>Casts the dragged card if it was let go over a valid slot; otherwise it returns to the hand.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    private void Drop(int hand)
    {
        _dragged = null;
        if (TargetSlot(hand) is { } slot)
            Cast(hand, slot);
    }

    /// <summary>Casts a card for whoever's turn it is, and starts its animation if it has one.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <param name="slot">The slot it is played on.</param>
    /// <returns><see langword="false"/> if the rules do not allow it.</returns>
    private bool Cast(int hand, int slot)
    {
        if (!_match.CanCastAt(hand, slot))
            return false;

        // What is on screen now, before the cast changes it.
        Side caster = _match.Current;
        int count = _match[caster].Hand.Count;
        CardDefinition card = _match[caster].Hand[hand];
        Side target = _match.TargetSide(hand);
        CardDefinition? targetCard = _match[target].CardAt(slot);
        int defense = _match[target].DefenseAt(slot);

        _match.Cast(hand, slot);
        _spell = _match.LastSpell;
        if (card.Effect is { } file && targetCard is not null)
        {
            Rectangle from = caster == Side.Player
                ? HandBounds(hand, count)
                : RowBounds(hand, count, Layout.OpponentHandY, Layout.OpponentCardWidth, Layout.OpponentCardHeight);
            SpellEffect effect = _data.Load<SpellEffect>(file);
            _animation = new SpellAnimation(effect, from.Center.ToVector2(), SlotBounds(target, slot).Center.ToVector2(),
                image => _data.LoadTexture(_device, image),
                effect.ImpactSound is { } sound ? _data.LoadSound(sound) : null);
            _struck = (target, slot, targetCard, defense);
        }

        return true;
    }

    /// <summary>Finds the slot under the pointer that can take a card.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <returns>The slot, or <see langword="null"/> if the pointer is not over a valid one.</returns>
    private int? TargetSlot(int hand)
    {
        Side row = _match.TargetSide(hand);
        for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
        {
            if (SlotBounds(row, slot).Contains(_pointer))
                return _match.CanCastAt(hand, slot) ? slot : null;
        }

        return null;
    }

    /// <summary>Finds the card in the player's hand at a point.</summary>
    /// <param name="point">The point in design pixels.</param>
    /// <returns>The card's position in the hand, or <see langword="null"/> if there is none there.</returns>
    private int? HandCardAt(Point point)
    {
        int count = _match[Side.Player].Hand.Count;
        // Later cards overlap earlier ones, so look from the right.
        for (int i = count - 1; i >= 0; i--)
        {
            if (HandBounds(i, count).Contains(point))
                return i;
        }

        return null;
    }
    /// <summary>Runs the battle and the computer's turn one visible step at a time.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    private void Pace(TimeSpan elapsed)
    {
        BoardTiming timing = _settings.Timing;
        _wait += elapsed;
        float needed = _match.Phase == TurnPhase.Battle ? timing.AttackSeconds : timing.OpponentActionSeconds;
        if (_wait < TimeSpan.FromSeconds(needed))
            return;

        _wait = TimeSpan.Zero;
        _spell = null;
        if (_match.Phase == TurnPhase.Battle)
        {
            _attack = _match.StepBattle();
        }
        else
        {
            _attack = null;
            if (SimpleOpponent.ChooseCast(_match, _behavior) is not var (hand, slot) || !Cast(hand, slot))
                _match.BeginBattle();
        }
    }

    /// <inheritdoc/>
    public void Draw()
    {
        BoardColors colors = _settings.Colors;
        Viewport view = _device.Viewport;
        (float scale, Vector2 offset) = Fit();
        var transform = Matrix.CreateScale(scale, scale, 1) * Matrix.CreateTranslation(offset.X, offset.Y, 0);
        // Text picks its font image by the size it will really be on screen.
        _font.PixelScale = scale;
        _cardFont.PixelScale = scale;
        _rounded.PixelScale = scale;

        _device.Clear(colors.Background);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);

        // The halves reach the window's edges, past the board when the window is a different shape.
        Rectangle all = Visible();
        int middle = _settings.DesignHeight / 2;
        Fill(new Rectangle(all.Left, all.Top, all.Width, middle - all.Top), colors.OpponentHalf);
        Fill(new Rectangle(all.Left, middle, all.Width, all.Bottom - middle), colors.PlayerHalf);
        int divider = Style.DividerThickness;
        Fill(new Rectangle(all.Left, middle - divider / 2, all.Width, divider), colors.Divider);

        DrawSidePanel(Side.Opponent);
        DrawSidePanel(Side.Player);
        DrawSlots(Side.Opponent);
        DrawSlots(Side.Player);
        DrawOpponentHand();
        DrawHand();
        DrawSleepers();

        Text(Message(), new Vector2(_settings.DesignWidth / 2, Layout.MessageY), Style.MessageTextSize, colors.Text);
        if (PlayersMove && _animation is null)
            DrawButton(Layout.EndTurnButton.Bounds, _settings.Text.EndTurn);
        DrawDragged();
        _animation?.Draw(_sprites, _pixel);
        if (_match.Winner is { } winner)
            DrawResult(winner);

        _sprites.End();
    }

    /// <summary>Chooses the line shown above the opponent's slots.</summary>
    /// <returns>The latest attack, whose turn it is, or what the player can do.</returns>
    private string Message()
    {
        BoardText text = _settings.Text;
        if (_attack is { } attack)
        {
            string template = attack.Blocker is null ? text.DirectHit
                : attack.BlockerDestroyed ? text.Destroys
                : text.Blocks;
            return Fill(template, ("card", attack.Card.Name), ("damage", attack.Card.Attack),
                ("blocker", attack.Blocker?.Name ?? ""));
        }

        // The result is told once the spell has landed.
        if (_spell is { } spell && _animation is not { Impacted: false })
        {
            string template = spell.Spell.Damage == 0 ? text.SpellShields
                : spell.Destroyed ? text.SpellDestroys
                : text.SpellHits;
            return Fill(template, ("card", spell.Spell.Name), ("damage", spell.Spell.Damage),
                ("bonus", spell.Spell.DefenseBonus), ("target", spell.Target.Name));
        }

        if (_match.Current == Side.Opponent)
            return Fill(text.OpponentTurn, ("opponent", _sides[Side.Opponent].Character.Name));
        if (_notice is not null)
            return _notice;
        if (_dragged is { } hand && PlayersMove)
        {
            CardDefinition chosen = _match[Side.Player].Hand[hand];
            string prompt = chosen.Type != CardType.Spell ? text.ChooseSlot
                : chosen.Damage > 0 ? text.ChooseTarget
                : text.ChooseAlly;
            return Fill(prompt, ("card", chosen.Name));
        }

        return text.YourTurn;
    }

    /// <summary>Draws one side's portrait, name, life, mana and pile sizes.</summary>
    /// <param name="side">The side to draw.</param>
    private void DrawSidePanel(Side side)
    {
        BoardColors colors = _settings.Colors;
        BoardText text = _settings.Text;
        PlayerState state = _match[side];
        (CharacterData character, Texture2D portrait) = _sides[side];

        PanelStyle panel = Style.Panel;
        int line = panel.LineHeight;
        int size = Layout.PortraitSize;
        bool top = side == Side.Opponent;
        int portraitY = top ? panel.EdgeMargin : _settings.DesignHeight - size - panel.EdgeMargin;
        var frame = new Rectangle(Layout.SidePanelX + (Layout.SidePanelWidth - size) / 2, portraitY, size, size);

        float scale = Math.Min((float)size / portrait.Width, (float)size / portrait.Height);
        var picture = new Point((int)(portrait.Width * scale), (int)(portrait.Height * scale));
        _sprites.Draw(portrait, new Rectangle(frame.Center - new Point(picture.X / 2, picture.Y / 2), picture),
            Color.White);
        bool hit = _attack is { Blocker: null } && _attack.Attacker != side;
        if (hit)
            Outline(frame, colors.Hit, Style.Borders.Hit);

        string mana = _match.Rules.CastingSpendsMana
            ? Fill(text.Mana, ("value", state.Mana), ("well", state.ManaWell))
            : Fill(text.ManaWell, ("value", state.ManaWell));
        (string Text, int Size)[] lines =
        [
            (character.Name, panel.NameTextSize),
            (Fill(text.Life, ("value", Math.Max(0, state.Life))), panel.LifeTextSize),
            (mana, panel.ManaTextSize),
            (Fill(text.Deck, ("value", state.Deck.Count)), panel.PileTextSize),
            (Fill(text.Discard, ("value", state.Discard.Count)), panel.PileTextSize),
        ];

        // The opponent's lines sit under the portrait; the player's sit above it.
        int y = top
            ? frame.Bottom + panel.GapBelowPortrait
            : frame.Top - panel.GapAbovePortrait - lines.Length * line + line / 2;
        foreach ((string words, int textSize) in lines)
        {
            Text(words, new Vector2(Layout.SidePanelX + Layout.SidePanelWidth / 2, y), textSize,
                colors.Text, Layout.SidePanelWidth);
            y += line;
        }
    }

    /// <summary>Draws one side's row of slots and the cards in them.</summary>
    /// <param name="side">The side to draw.</param>
    private void DrawSlots(Side side)
    {
        BoardColors colors = _settings.Colors;
        (Side Row, int? Slot)? target = _dragged is { } hand ? (_match.TargetSide(hand), TargetSlot(hand)) : null;
        for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
        {
            Rectangle bounds = SlotBounds(side, slot);
            if (target is { } aim && aim.Row == side && aim.Slot == slot)
                Glow(bounds, Style.Corners.Slot);
            bool incoming = _animation is { Impacted: false } && _struck is { } aimed
                && aimed.Side == side && aimed.Slot == slot;
            if (incoming)
            {
                DrawCard(bounds, _struck!.Value.Card, _struck.Value.Defense, colors.Card.Face);
            }
            else if (_match[side].CardAt(slot) is { } card)
            {
                bool turn = _match.Current == side && _match.Phase == TurnPhase.Play;
                bool asleep = _match.IsAsleep(side, slot);
                DrawCard(bounds, card, _match[side].DefenseAt(slot),
                    asleep ? colors.Card.Spent : colors.Card.Face, ready: turn && !asleep);
            }
            else if (_attack is { BlockerDestroyed: true } && _attack.Attacker != side && _attack.Slot == slot)
            {
                // The card just destroyed stays in view while the attack is shown.
                DrawCard(bounds, _attack.Blocker!, 0, colors.Card.Dimmed);
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Hit, colors.Hit);
            }
            else
            {
                _rounded.Outline(_sprites, bounds, Style.Corners.Slot, Style.Borders.Slot, colors.Slot);
            }

            if (!incoming && _spell is { Spell.Damage: > 0 } cast && cast.TargetSide == side && cast.Slot == slot)
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Hit, colors.Hit);
            if (_attack is { } attack && attack.Attacker == side && attack.Slot == slot)
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Attacking, colors.Attacking);
        }
    }

    /// <summary>
    /// Draws the player's hand, dimming the cards that cannot be cast. The card under the pointer glows
    /// and is drawn last, so that its neighbours do not cover it.
    /// </summary>
    private void DrawHand()
    {
        int count = _match[Side.Player].Hand.Count;
        int? hovered = _dragged is null && _match.Phase != TurnPhase.Over ? HandCardAt(_pointer) : null;
        for (int i = 0; i < count; i++)
        {
            if (i != _dragged && i != hovered)
                DrawHandCard(i, HandBounds(i, count));
        }

        if (hovered is { } over)
        {
            Glow(HandBounds(over, count), Style.Corners.Card);
            DrawHandCard(over, HandBounds(over, count));
        }
    }

    /// <summary>Draws one card of the player's hand.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="bounds">Where to draw it.</param>
    private void DrawHandCard(int index, Rectangle bounds)
    {
        CardDefinition card = _match[Side.Player].Hand[index];
        bool dimmed = PlayersMove && !_match.CanCast(index);
        CardColors colors = _settings.Colors.Card;
        DrawCard(bounds, card, card.Defense, dimmed ? colors.Dimmed : colors.Face,
            selected: _dragged == index);
    }

    /// <summary>Draws the card being dragged, glowing, where the pointer holds it.</summary>
    private void DrawDragged()
    {
        if (_dragged is not { } hand)
            return;

        var bounds = new Rectangle(_pointer - _grab, new Point(Layout.HandCardWidth, Layout.HandCardHeight));
        Glow(bounds, Style.Corners.Card);
        DrawHandCard(hand, bounds);
    }

    /// <summary>
    /// Fades each sleep icon in while its creature is asleep, and out once the turn has ended.
    /// </summary>
    /// <param name="seconds">Time since the previous update.</param>
    private void FadeSleepers(float seconds)
    {
        SleepStyle sleep = Style.Sleep;
        foreach (Side side in new[] { Side.Opponent, Side.Player })
        {
            for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
            {
                (float level, float age) = _sleepers.GetValueOrDefault((side, slot));
                bool asleep = _match.IsAsleep(side, slot);
                level = Math.Clamp(
                    level + (asleep ? seconds / sleep.FadeInSeconds : -seconds / sleep.FadeOutSeconds), 0, 1);

                // The icon goes at once with a creature that has left the board.
                if (level > 0 && _match[side].CardAt(slot) is not null)
                    _sleepers[(side, slot)] = (level, age + seconds);
                else
                    _sleepers.Remove((side, slot));
            }
        }
    }

    /// <summary>Draws the sleep animation in the middle of each creature that has one showing.</summary>
    private void DrawSleepers()
    {
        foreach (((Side side, int slot), (float level, float age)) in _sleepers)
            DrawSleep(SlotBounds(side, slot).Center.ToVector2(), age, level);
    }

    /// <summary>Draws one frame of the sleep animation.</summary>
    /// <param name="middle">The middle of the sleeping card.</param>
    /// <param name="age">How long the icon has been showing, in seconds.</param>
    /// <param name="level">How far it has faded in, from 0 to 1.</param>
    private void DrawSleep(Vector2 middle, float age, float level)
    {
        SleepStyle sleep = Style.Sleep;
        float loop = age / sleep.CycleSeconds % 1;
        float opacity = sleep.OpacityFraction * level;
        foreach (SleepPiece piece in sleep.Pieces)
        {
            float size = 1;
            if (piece.AppearFraction is { } appear)
            {
                if (loop < appear)
                    continue;

                // Grows past its size and settles back.
                float grown = Math.Min(1, (loop - appear) / sleep.PopFraction);
                size = grown + 0.35f * MathF.Sin(grown * MathF.PI);
            }

            Texture2D image = _data.LoadTexture(_device, piece.Image);
            float lift = piece.Bob * MathF.Sin((loop + piece.PhaseFraction) * MathHelper.TwoPi);
            _sprites.Draw(image, middle + new Vector2(piece.X, piece.Y + lift) * sleep.Scale, null, Color.White * opacity,
                MathHelper.ToRadians(piece.TiltDegrees), new Vector2(image.Width / 2f, image.Height / 2f),
                piece.Width / image.Width * size * sleep.Scale, SpriteEffects.None, 0);
        }
    }

    /// <summary>Draws a soft light spreading out from a rounded rectangle.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="radius">Its corner radius.</param>
    private void Glow(Rectangle area, int radius)
    {
        GlowStyle glow = Style.Glow;
        for (int i = 1; i <= glow.Size; i++)
        {
            Rectangle ring = area;
            ring.Inflate(i, i);
            float strength = glow.OpacityFraction * (1 - (i - 1f) / glow.Size);
            _rounded.Outline(_sprites, ring, radius + i, 1, _settings.Colors.Glow * strength);
        }
    }

    /// <summary>Draws the backs of the opponent's cards.</summary>
    private void DrawOpponentHand()
    {
        int count = _match[Side.Opponent].Hand.Count;
        for (int i = 0; i < count; i++)
        {
            Rectangle bounds = RowBounds(i, count, Layout.OpponentHandY,
                Layout.OpponentCardWidth, Layout.OpponentCardHeight);
            _rounded.Fill(_sprites, bounds, Style.Corners.CardBack, _settings.Colors.Card.Back);
            _rounded.Outline(
                _sprites, bounds, Style.Corners.CardBack, Style.Borders.CardBack, _settings.Colors.Card.Edge);
        }
    }

    /// <summary>
    /// Draws a card's face: an accent bar, type and cost, name, what a spell does, and a creature's numbers.
    /// </summary>
    /// <param name="bounds">Where to draw the card.</param>
    /// <param name="card">The card to draw.</param>
    /// <param name="defense">The defense left after any damage.</param>
    /// <param name="face">The background colour.</param>
    /// <param name="ready">True for a creature that can attack this turn.</param>
    /// <param name="selected">True for the card being dragged.</param>
    private void DrawCard(Rectangle bounds, CardDefinition card, int defense, Color face,
        bool ready = false, bool selected = false)
    {
        CardColors colors = _settings.Colors.Card;
        CardStyle style = Style.Card;
        BoardText text = _settings.Text;
        bool spell = card.Type == CardType.Spell;
        Color accent = spell ? colors.SpellAccent : colors.CreatureAccent;
        Color main = face == colors.Dimmed ? colors.Muted : colors.Text;

        _rounded.Fill(_sprites, bounds, Style.Corners.Card, face);
        _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Card,
            selected ? colors.Selected : ready ? colors.Ready : colors.Edge);

        int inset = (int)MathF.Round(bounds.Width * style.InsetFraction);
        int width = bounds.Width - 2 * inset;
        int left = bounds.X + inset;
        Fill(new Rectangle(left, bounds.Y + style.AccentTop, width, style.AccentThickness),
            selected ? colors.Selected : accent);

        int y = bounds.Y + style.TypeTop;
        Line(Fill(spell ? text.SpellType : text.CreatureType, ("cost", card.Cost)), y, style.DetailTextSize, accent);
        y += style.DetailLineHeight + 2;
        foreach (string row in _cardFont.Wrap(card.Name, style.NameTextSize, width, style.NameLines))
        {
            Line(row, y, style.NameTextSize, main);
            y += style.NameLineHeight;
        }

        int bottom = bounds.Bottom - style.BottomMargin - style.NameLineHeight;
        if (spell)
        {
            string summary = card.Damage > 0
                ? Fill(text.DamageSummary, ("damage", card.Damage))
                : Fill(text.BonusSummary, ("bonus", card.DefenseBonus));
            // Under the room for a two line name, so that descriptions line up from card to card.
            y = bounds.Y + style.TypeTop + style.DetailLineHeight + 4 + style.NameLines * style.NameLineHeight;
            foreach (string row in _cardFont.Wrap(summary, style.DetailTextSize, width, style.DescriptionLines))
            {
                Line(row, y, style.DetailTextSize, colors.Muted);
                y += style.DetailLineHeight;
            }
        }
        else
        {
            string attack = Fill(text.Stats, ("attack", card.Attack));
            Line(attack, bottom, style.NameTextSize, main);
            float after = _cardFont.Width(attack, style.NameTextSize);
            _cardFont.DrawLeft(_sprites, $"{defense}", new Vector2(left + after, bottom), style.NameTextSize,
                defense < card.Defense ? colors.Damaged : defense > card.Defense ? colors.Boosted : main);
        }

        if (ready && !spell)
        {
            float label = _cardFont.Width(text.Ready, style.DetailTextSize - 1);
            // Sits on the bottom line, at the right.
            _cardFont.DrawLeft(_sprites, text.Ready,
                new Vector2(bounds.Right - inset - label, bottom + 3), style.DetailTextSize - 1, colors.Ready);
        }

        void Line(string words, int top, int size, Color color) =>
            _cardFont.DrawLeft(_sprites, words, new Vector2(left, top), size, color, width);
    }

    /// <summary>Draws the end of game overlay and its button.</summary>
    /// <param name="winner">The side that won.</param>
    private void DrawResult(Side winner)
    {
        BoardColors colors = _settings.Colors;
        BoardText text = _settings.Text;
        var centre = new Vector2(_settings.DesignWidth / 2, _settings.DesignHeight / 2);

        ResultStyle result = Style.Result;
        Fill(Visible(),
            colors.Overlay * result.OverlayOpacityFraction);
        Text(winner == Side.Player ? text.Victory : text.Defeat, centre - new Vector2(0, result.TitleRise),
            result.TitleTextSize, colors.OverlayText);
        string loser = _sides[Match.Other(winner)].Character.Name;
        Text(Fill(_match.LostByEmptyDeck ? text.OutOfCards : text.OutOfLife, ("loser", loser)),
            centre, result.ReasonTextSize, colors.OverlayText);
        DrawButton(Layout.PlayAgainButton.Bounds,
            _campaign.HasNextBattle(winner) ? text.NextBattle : text.PlayAgain);
    }

    /// <summary>Draws a button.</summary>
    /// <param name="bounds">Where to draw it.</param>
    /// <param name="label">The words on it.</param>
    private void DrawButton(Rectangle bounds, string label)
    {
        Fill(bounds, _settings.Colors.Button);
        Outline(bounds, _settings.Colors.ButtonText, Style.Borders.Button);
        Text(label, bounds.Center.ToVector2(), Style.Button.TextSize, _settings.Colors.ButtonText,
            bounds.Width - 2 * Style.Button.TextMargin);
    }

    /// <summary>Locates a board slot.</summary>
    /// <param name="side">The side the slot belongs to.</param>
    /// <param name="slot">The slot, counted from zero.</param>
    /// <returns>The slot's area in design pixels.</returns>
    private Rectangle SlotBounds(Side side, int slot)
    {
        int count = _match.Rules.BoardSlots;
        int row = count * Layout.SlotWidth + (count - 1) * Layout.SlotGap;
        return new Rectangle(
            (_settings.DesignWidth - row) / 2 + slot * (Layout.SlotWidth + Layout.SlotGap),
            side == Side.Player ? Layout.PlayerSlotsY : Layout.OpponentSlotsY,
            Layout.SlotWidth, Layout.SlotHeight);
    }

    /// <summary>Locates a card in the player's hand.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="count">The number of cards in the hand.</param>
    /// <returns>The card's area in design pixels.</returns>
    private Rectangle HandBounds(int index, int count) =>
        RowBounds(index, count, Layout.HandY, Layout.HandCardWidth, Layout.HandCardHeight);

    // A centred row of cards that overlap once they no longer fit side by side.
    /// <summary>Locates one card in a centred row.</summary>
    /// <param name="index">The card's position in the row.</param>
    /// <param name="count">The number of cards in the row.</param>
    /// <param name="y">The top of the row.</param>
    /// <param name="width">The width of a card.</param>
    /// <param name="height">The height of a card.</param>
    /// <returns>The card's area in design pixels.</returns>
    private Rectangle RowBounds(int index, int count, int y, int width, int height)
    {
        float step = width + Layout.HandGap;
        if (count > 1)
            step = Math.Min(step, (Layout.HandMaxWidth - width) / (float)(count - 1));
        float left = (_settings.DesignWidth - (width + step * (count - 1))) / 2;
        return new Rectangle((int)(left + index * step), y, width, height);
    }

    /// <summary>
    /// Works out how the design-sized board sits in the window: as large as fits without stretching, centred.
    /// </summary>
    /// <returns>Window pixels per design pixel, and where the board's top left corner goes.</returns>
    private (float Scale, Vector2 Offset) Fit()
    {
        Viewport view = _device.Viewport;
        float scale = Math.Min(
            (float)view.Width / _settings.DesignWidth, (float)view.Height / _settings.DesignHeight);
        return (scale, new Vector2(
            (view.Width - _settings.DesignWidth * scale) / 2, (view.Height - _settings.DesignHeight * scale) / 2));
    }

    /// <summary>The whole window in design pixels, including any margin around the board.</summary>
    /// <returns>An area at least as large as the board.</returns>
    private Rectangle Visible()
    {
        (float scale, Vector2 offset) = Fit();
        int x = (int)MathF.Ceiling(offset.X / scale);
        int y = (int)MathF.Ceiling(offset.Y / scale);
        return new Rectangle(-x, -y, _settings.DesignWidth + 2 * x, _settings.DesignHeight + 2 * y);
    }

    /// <summary>Converts a window position to design pixels.</summary>
    /// <param name="window">A position in the window.</param>
    /// <returns>The same position on the design-sized board.</returns>
    private Point ToDesign(Point window)
    {
        (float scale, Vector2 offset) = Fit();
        return ((window.ToVector2() - offset) / scale).ToPoint();
    }

    /// <summary>Draws one line of text centred on a point.</summary>
    /// <param name="words">The text.</param>
    /// <param name="centre">The point to centre on.</param>
    /// <param name="size">The text size in design pixels.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="maxWidth">The width the text is shrunk to fit.</param>
    private void Text(string words, Vector2 centre, float size, Color color, float maxWidth = float.MaxValue) =>
        _font.DrawCentred(_sprites, words, centre, size, color, maxWidth);

    /// <summary>Draws a filled rectangle.</summary>
    /// <param name="area">The area to fill.</param>
    /// <param name="color">The fill colour.</param>
    private void Fill(Rectangle area, Color color) => _sprites.Draw(_pixel, area, color);

    /// <summary>Draws the border of a rectangle, inside its edges.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="color">The border colour.</param>
    /// <param name="width">The border thickness.</param>
    private void Outline(Rectangle area, Color color, int width)
    {
        Fill(new Rectangle(area.X, area.Y, area.Width, width), color);
        Fill(new Rectangle(area.X, area.Bottom - width, area.Width, width), color);
        Fill(new Rectangle(area.X, area.Y, width, area.Height), color);
        Fill(new Rectangle(area.Right - width, area.Y, width, area.Height), color);
    }

    /// <summary>Replaces the {names} in a line of text with values.</summary>
    /// <param name="template">The line to fill in.</param>
    /// <param name="values">The names without braces, each with its value.</param>
    /// <returns>The filled line.</returns>
    private static string Fill(string template, params (string Name, object Value)[] values)
    {
        foreach ((string name, object value) in values)
            template = template.Replace($"{{{name}}}", $"{value}");
        return template;
    }

    // The textures other than the pixel belong to GameData.
    /// <inheritdoc/>
    public void Dispose()
    {
        _sprites.Dispose();
        _pixel.Dispose();
        _rounded.Dispose();
    }
}
