// 261130_code
// 261130_documentation

using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheRogue.Data;
using TheRogue.Rules;

namespace TheRogue.Scenes;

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
    private readonly CardFrameSettings _frames;

    // How far down a line of text its baseline falls, as a part of the text size.
    private const float BaselineFraction = 0.8f;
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
    // For each card in the player's hand, how far it has risen from half shown (0) to whole (1).
    private readonly List<float> _raise = [];
    private int? _hovered;
    // How long the card now being dragged has been in the air.
    private float _afloat;
    private Point _grab;
    private Point _pointer;
    // For each slot, how far its sleep icon has faded in, and how long it has been showing.
    private readonly Dictionary<(Side Side, int Slot), (float Level, float Age)> _sleepers = [];
    private AttackResult? _attack;
    private SpellResult? _spell;
    private SpellAnimation? _animation;
    // The target as it was before the spell, shown until the animation reaches it.
    private (Side Side, int Slot, CardDefinition Card, int Defense)? _struck;
    private TimeSpan _wait;
    // How long the stack has waited, and where on screen each instant on it came from.
    private TimeSpan _stackWait;
    private readonly List<Point> _stackFrom = [];
    // Seconds since the board opened, for the light round the End Turn button.
    private float _clock;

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
        _frames = data.Load<CardFrameSettings>(_settings.CardFrames);
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        _rounded = new RoundedShapes(device);

        _setup = data.Load<MatchSettings>("Match.json");
        _campaign = new Campaign(_setup.Opponents.Length, _setup.Campaign.Validate("Match.json"));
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
        _raise.Clear();
        _hovered = null;
        _animation = null;
        _struck = null;
        _dragged = null;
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
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _pointer = ToDesign(input.Pointer);
        FadeSleepers((float)elapsed.TotalSeconds);
        RaiseHand((float)elapsed.TotalSeconds);
        _afloat = _dragged is null ? 0 : _afloat + (float)elapsed.TotalSeconds;
        _clock += (float)elapsed.TotalSeconds;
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
        else
        {
            // Instants may be cast on either side's turn, so the hand answers the pointer all the time.
            if (_dragged is { } hand)
            {
                if (!input.Held)
                    Drop(hand);
            }
            else if (input.Clicked)
            {
                Press();
            }

            if (_match.Stack.Count > 0)
                AdvanceStack(elapsed);
            else if (!PlayersMove && _dragged is null)
                Pace(elapsed);
        }

        return this;
    }

    /// <summary>Handles the button going down on the End Turn button or a card in hand.</summary>
    private void Press()
    {
        PlayerState player = _match[Side.Player];

        if (CanEndTurn && OverEndTurn(_pointer))
        {
            _attack = null;
            _spell = null;
            _wait = TimeSpan.Zero;
            _match.BeginBattle();
            return;
        }

        if (HandCardAt(_pointer) is not { } i)
            return;

        if (CanDrag(i))
        {
            _attack = null;
            _spell = null;
            _dragged = i;
            _afloat = 0;
            // A raised card is larger than the dragged one, so the grip is kept in proportion.
            Rectangle held = HandBounds(i, player.Hand.Count);
            _grab = ((_pointer - held.Location).ToVector2() * Layout.HandCardWidth / held.Width).ToPoint();
        }
    }

    /// <summary>Checks whether a card in the player's hand can be picked up now.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <returns>True for an instant that can be cast, or any card the player can cast on their own turn.</returns>
    private bool CanDrag(int index) => _match[Side.Player].Hand[index].Type == CardType.Instant
        ? _match.CanCastInstant(Side.Player, index)
        : PlayersMove && _animation is null && _match.Stack.Count == 0 && _match.CanCast(index);

    /// <summary>Casts the dragged card if it was let go over a valid slot; otherwise it returns to the hand.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    private void Drop(int hand)
    {
        _dragged = null;
        if (TargetSlot(hand) is not { } slot)
            return;

        if (_match[Side.Player].Hand[hand].Type == CardType.Instant)
            CastInstant(hand, slot);
        else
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
        CardDefinition? targetCard = card.NeedsTarget || !card.IsSpell ? _match[target].CardAt(slot) : null;
        int defense = _match[target].DefenseAt(slot);

        _match.Cast(hand, slot);
        // The cards after the one that left keep their own heights.
        if (caster == Side.Player && hand < _raise.Count)
        {
            _raise.RemoveAt(hand);
            _hovered = null;
        }

        _spell = _match.LastSpell;
        // The opponent's hand is not shown, so their spells leave from one place.
        Point from = caster == Side.Player
            ? RaisedBounds(hand, count).Center
            : new Point(Layout.OpponentCastX, Layout.OpponentCastY);
        StartEffect(card, from, target, slot, targetCard, defense);
        return true;
    }

    /// <summary>Casts one of the player's instants. It waits on the stack until the stack resolves.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <param name="slot">The slot of the creature it is cast on.</param>
    private void CastInstant(int hand, int slot)
    {
        int count = _match[Side.Player].Hand.Count;
        Point from = RaisedBounds(hand, count).Center;
        if (!_match.CastInstant(Side.Player, hand, slot))
            return;

        _stackFrom.Add(from);
        _stackWait = TimeSpan.Zero;
        if (hand < _raise.Count)
        {
            _raise.RemoveAt(hand);
            _hovered = null;
        }
    }

    /// <summary>
    /// Lets the stack wait, then resolves its newest instant. Every new instant starts the wait again, so the
    /// other side may answer.
    /// </summary>
    /// <param name="elapsed">Time since the previous update.</param>
    private void AdvanceStack(TimeSpan elapsed)
    {
        // Nothing resolves while a card is being dragged, or under an attack that is still being shown.
        if (_dragged is not null)
        {
            _stackWait = TimeSpan.Zero;
            return;
        }

        _stackWait += elapsed;
        if (_stackWait < TimeSpan.FromSeconds(_settings.Timing.StackSeconds))
            return;

        _stackWait = TimeSpan.Zero;
        StackItem item = _match.Stack[^1];
        Point from = _stackFrom.Count > 0 ? _stackFrom[^1] : new Point(Layout.OpponentCastX, Layout.OpponentCastY);
        if (_stackFrom.Count > 0)
            _stackFrom.RemoveAt(_stackFrom.Count - 1);
        int defense = item.Target is not null ? _match[item.TargetSide].DefenseAt(item.Slot) : 0;
        _attack = null;
        _spell = _match.ResolveStack();
        if (_spell is { Fizzled: false })
            StartEffect(item.Card, from, item.TargetSide, item.Slot, item.Target, defense);
    }

    /// <summary>Starts a spell's animation, if its card has one and there is a creature to hit.</summary>
    /// <param name="card">The spell.</param>
    /// <param name="from">Where it leaves from, in design pixels.</param>
    /// <param name="target">The side of the creature it hits.</param>
    /// <param name="slot">The creature's slot.</param>
    /// <param name="targetCard">The creature, or <see langword="null"/> for a spell with no target.</param>
    /// <param name="defense">The creature's defense before the spell.</param>
    private void StartEffect(CardDefinition card, Point from, Side target, int slot, CardDefinition? targetCard,
        int defense)
    {
        if (card.Effect is not { } file || targetCard is null)
            return;

        SpellEffect effect = _data.Load<SpellEffect>(file).Validate(file);
        _animation = new SpellAnimation(effect, from.ToVector2(), SlotBounds(target, slot).Center.ToVector2(),
            image => _data.LoadTexture(_device, image),
            effect.ImpactSound is { } sound ? _data.LoadSound(sound) : null);
        _struck = (target, slot, targetCard, defense);
    }

    /// <summary>The side whose slots the player's card in hand is cast on.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    private Side TargetRow(int hand) =>
        _match.TargetSideOf(Side.Player, _match[Side.Player].Hand[hand]);

    /// <summary>Checks whether the player's card in hand can be cast at a slot.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <param name="slot">The slot.</param>
    private bool CanCastAt(int hand, int slot) => _match[Side.Player].Hand[hand].Type == CardType.Instant
        ? _match.CanCastInstantAt(Side.Player, hand, slot)
        : PlayersMove && _match.CanCastAt(hand, slot);

    /// <summary>Finds the slot under the pointer that can take a card.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <returns>
    /// The slot, or <see langword="null"/> if the pointer is not over a valid one. A spell with no target goes
    /// anywhere on the player's row of slots, which counts as slot zero.
    /// </returns>
    private int? TargetSlot(int hand)
    {
        CardDefinition card = _match[Side.Player].Hand[hand];
        if (card.IsSpell && !card.NeedsTarget)
        {
            Rectangle first = SlotBounds(Side.Player, 0);
            Rectangle last = SlotBounds(Side.Player, _match.Rules.BoardSlots - 1);
            return Rectangle.Union(first, last).Contains(_pointer) && CanCastAt(hand, 0) ? 0 : null;
        }

        Side row = TargetRow(hand);
        for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
        {
            if (SlotBounds(row, slot).Contains(_pointer))
                return CanCastAt(hand, slot) ? slot : null;
        }

        return null;
    }

    /// <summary>Finds the card in the player's hand under a point.</summary>
    /// <param name="point">The point, in design pixels.</param>
    /// <returns>The card's position in the hand, or null.</returns>
    private int? HandCardAt(Point point)
    {
        int count = _match[Side.Player].Hand.Count;
        // The card already raised lies on top of its neighbours, so it keeps the pointer while it is over it.
        if (_hovered is { } raised && raised < count && Reach(raised).Contains(point))
            return raised;

        // Later cards overlap earlier ones, so look from the right.
        for (int i = count - 1; i >= 0; i--)
        {
            if (Reach(i).Contains(point))
                return i;
        }

        return null;

        // From a card's top down to the window's edge, so a rising card does not slip out from under the pointer.
        Rectangle Reach(int index)
        {
            Rectangle card = HandBounds(index, count);
            return new Rectangle(card.X, card.Y, card.Width, Math.Max(card.Height, Visible().Bottom - card.Y));
        }
    }

    /// <summary>Raises the card under the pointer and lowers the rest.</summary>
    /// <param name="seconds">The time since the previous update.</param>
    private void RaiseHand(float seconds)
    {
        int count = _match[Side.Player].Hand.Count;
        while (_raise.Count < count)
            _raise.Add(0);
        if (_raise.Count > count)
            _raise.RemoveRange(count, _raise.Count - count);

        _hovered = _dragged is null && _match.Phase != TurnPhase.Over ? HandCardAt(_pointer) : null;
        float step = seconds / Math.Max(_settings.Timing.HandRaiseSeconds, 0.001f);
        for (int i = 0; i < count; i++)
            _raise[i] = Math.Clamp(_raise[i] + (i == _hovered ? step : -step), 0, 1);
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
        float scale = Fit().Scale;
        // Text picks its font image by the size it will really be on screen.
        _font.PixelScale = scale;
        _cardFont.PixelScale = scale;
        _rounded.PixelScale = scale;

        _device.Clear(colors.Background);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: BoardTransform());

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
        DrawHand();
        DrawSleepers();

        DrawEndTurn();
        DrawStack();
        DrawHovered();
        DrawDragged();
        _animation?.Draw(_sprites, _pixel);
        if (_match.Winner is { } winner)
            DrawResult(winner);

        _sprites.End();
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
        bool hit = _attack is { Blocker: null } or { ExcessDamage: > 0 } && _attack.Attacker != side;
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
        (Side Row, int? Slot)? target = _dragged is { } hand && _match[Side.Player].Hand[hand] is { NeedsTarget: true } or { IsSpell: false }
            ? (TargetRow(hand), TargetSlot(hand)) : null;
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

    /// <summary>Draws the player's hand, the card under the pointer over the others.</summary>
    private void DrawHand()
    {
        int count = _match[Side.Player].Hand.Count;
        for (int i = 0; i < count; i++)
        {
            if (i != _dragged && i != _hovered)
                DrawHandCard(i, HandBounds(i, count));
        }

    }

    /// <summary>Draws the card under the pointer last, so it lies over everything else on the board.</summary>
    private void DrawHovered()
    {
        int count = _match[Side.Player].Hand.Count;
        if (_hovered is not { } over || over >= count)
            return;

        Glow(HandBounds(over, count), Style.Corners.Card);
        DrawHandCard(over, HandBounds(over, count));
    }

    /// <summary>Draws one card of the player's hand.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="bounds">Where to draw it.</param>
    private void DrawHandCard(int index, Rectangle bounds)
    {
        CardDefinition card = _match[Side.Player].Hand[index];
        bool dimmed = card.Type == CardType.Instant
            ? !_match.CanCastInstant(Side.Player, index)
            : !PlayersMove ? false : !_match.CanCast(index);
        CardColors colors = _settings.Colors.Card;
        DrawCard(bounds, card, card.Defense, dimmed ? colors.Dimmed : colors.Face,
            selected: _dragged == index);
    }

    /// <summary>
    /// Draws the dragged card as if it floats: lifted a little larger, bobbing and rocking, over its shadow.
    /// </summary>
    private void DrawDragged()
    {
        if (_dragged is not { } hand)
            return;

        FloatStyle style = Style.Float;
        var bounds = new Rectangle(_pointer - _grab, new Point(Layout.HandCardWidth, Layout.HandCardHeight));
        float lift = MathHelper.SmoothStep(0, 1, _afloat / Math.Max(style.LiftSeconds, 0.001f));
        float cycle = _afloat / Math.Max(style.PeriodSeconds, 0.001f) * MathHelper.TwoPi;
        float bob = MathF.Sin(cycle) * style.BobPixels * lift;
        // Rocking at half the bob's pace keeps the two from moving in step.
        float tilt = MathHelper.ToRadians(MathF.Sin(cycle / 2) * style.TiltDegrees * lift);
        float size = MathHelper.Lerp(1, style.Scale, lift);

        // The shadow stays level and spreads and fades a little as the card rises.
        float height = lift * (1 - bob / Math.Max(style.ShadowOffsetY, 1) / 2);
        var shadow = new Rectangle(bounds.X, bounds.Y + (int)MathF.Round(style.ShadowOffsetY * height),
            bounds.Width, bounds.Height);
        for (int i = style.ShadowSpread; i >= 0; i--)
        {
            Rectangle layer = shadow;
            layer.Inflate(i - style.ShadowSpread / 2, i - style.ShadowSpread / 2);
            _rounded.Fill(_sprites, layer, Style.Corners.Card + i,
                _settings.Colors.Shadow * (style.ShadowOpacityFraction * lift / (style.ShadowSpread + 1)));
        }

        // The card is drawn through its own transform, so that all of it turns and grows together.
        Vector2 centre = bounds.Center.ToVector2();
        Matrix floating = Matrix.CreateTranslation(-centre.X, -centre.Y, 0)
            * Matrix.CreateScale(size, size, 1)
            * Matrix.CreateRotationZ(tilt)
            * Matrix.CreateTranslation(centre.X, centre.Y - bob, 0);
        _sprites.End();
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: floating * BoardTransform());
        Glow(bounds, Style.Corners.Card);
        DrawHandCard(hand, bounds);
        _sprites.End();
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: BoardTransform());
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
                size = grown + sleep.PopOvershootFraction * MathF.Sin(grown * MathF.PI);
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
            _rounded.Outline(_sprites, ring, radius + i, glow.LineWidth, _settings.Colors.Glow * strength);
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
        if (card.Color is not null)
        {
            DrawFramedCard(bounds, card, defense, face, ready, selected);
            return;
        }

        CardColors colors = _settings.Colors.Card;
        CardStyle style = Style.Card;
        BoardText text = _settings.Text;
        bool spell = card.IsSpell;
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
        y += style.DetailLineHeight + style.TypeGap;
        foreach (string row in _cardFont.Wrap(card.Name, style.NameTextSize, width, style.NameLines))
        {
            Line(row, y, style.NameTextSize, main);
            y += style.NameLineHeight;
        }

        int bottom = bounds.Bottom - style.BottomMargin - style.NameLineHeight;
        if (spell)
        {
            string summary = SpellSummary(card);
            // Under the room for a two line name, so that descriptions line up from card to card.
            y = bounds.Y + style.TypeTop + style.DetailLineHeight + style.DescriptionGap
                + style.NameLines * style.NameLineHeight;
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
            int readySize = style.DetailTextSize - style.ReadySizeReduction;
            float label = _cardFont.Width(text.Ready, readySize);
            // Sits on the bottom line, at the right.
            _cardFont.DrawLeft(_sprites, text.Ready,
                new Vector2(bounds.Right - inset - label, bottom + style.ReadyDrop), readySize, colors.Ready);
        }

        void Line(string words, int top, int size, Color color) =>
            _cardFont.DrawLeft(_sprites, words, new Vector2(left, top), size, color, width);
    }

    /// <summary>
    /// Draws a coloured card: its frame image, then its name, cost, type, rules text and numbers where the
    /// frame file says.
    /// </summary>
    /// <param name="bounds">Where to draw the card.</param>
    /// <param name="card">The card to draw; its colour picks the frame.</param>
    /// <param name="defense">The defense left after any damage.</param>
    /// <param name="face">The plain card colour that marks a sleeping or uncastable card.</param>
    /// <param name="ready">True for a creature that can attack this turn.</param>
    /// <param name="selected">True for the card being dragged.</param>
    /// <exception cref="InvalidDataException">The card's colour has no frame.</exception>
    private void DrawFramedCard(Rectangle bounds, CardDefinition card, int defense, Color face,
        bool ready, bool selected)
    {
        CardFrameSettings frame = _frames;
        CardColors colors = _settings.Colors.Card;
        if (!frame.Frames.TryGetValue(card.Color!, out string? image))
        {
            throw new InvalidDataException(
                $"Card \"{card.Id}\" has the color \"{card.Color}\", but {_settings.CardFrames} has no frame for it.");
        }

        Color tint = face == colors.Dimmed ? frame.DimmedTint : face == colors.Spent ? frame.SpentTint : Color.White;
        _sprites.Draw(_data.LoadMippedTexture(_device, image), bounds, tint);
        if (selected || ready)
            _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Card, selected ? colors.Selected : colors.Ready);

        float scale = bounds.Width / frame.Width;
        Color ink = Multiply(frame.TextColor, tint);
        bool spell = card.IsSpell;

        // Frame positions are baselines, as in an SVG; the font draws from the top of the line.
        Vector2 Top(float x, float baseline, float size) =>
            new(bounds.X + x * scale, bounds.Y + (baseline - size * BaselineFraction) * scale);

        FrameLine name = frame.Name;
        _cardFont.DrawLeft(_sprites, card.Name, Top(name.X, name.Y, name.Size), name.Size * scale, ink,
            name.MaxWidth * scale);

        FrameLine cost = frame.Cost;
        _cardFont.DrawCentred(_sprites, $"{card.Cost}",
            Top(cost.X, cost.Y, cost.Size) + new Vector2(0, cost.Size * scale * 0.5f), cost.Size * scale, ink);

        FrameLine type = frame.Type;
        BoardText words = _settings.Text;
        string kind = card.Type == CardType.Instant ? words.FrameInstant
            : spell ? words.FrameSorcery
            : card.Subtype is { } subtype ? $"{words.FrameCreature} - {subtype.ToUpperInvariant()}"
            : words.FrameCreature;
        _cardFont.DrawLeft(_sprites, kind, Top(type.X, type.Y, type.Size), type.Size * scale, ink, type.MaxWidth * scale);

        if (spell)
        {
            BoardText text = _settings.Text;
            string summary = SpellSummary(card);
            FrameRules rules = frame.Rules;
            int row = 0;
            foreach (string line in WrapRules(summary, rules))
            {
                _cardFont.DrawLeft(_sprites, line,
                    Top(rules.X, rules.Y + row * rules.LineHeight, rules.Size), rules.Size * scale, ink);
                row++;
            }
        }
        else
        {
            FrameLine stats = frame.Stats;
            string attack = Fill(_settings.Text.Stats, ("attack", card.Attack));
            float size = stats.Size * scale;
            float total = _cardFont.Width(attack, size) + _cardFont.Width($"{defense}", size);
            Vector2 start = Top(stats.X, stats.Y, stats.Size) - new Vector2(total / 2, 0);
            _cardFont.DrawLeft(_sprites, attack, start, size, ink);
            Color number = defense < card.Defense ? frame.DamagedColor
                : defense > card.Defense ? frame.BoostedColor : frame.TextColor;
            _cardFont.DrawLeft(_sprites, $"{defense}", start + new Vector2(_cardFont.Width(attack, size), 0), size,
                Multiply(number, tint));
        }
    }

    /// <summary>
    /// Breaks rules text into lines, keeping the lines that reach the frame's lower right notch short of it.
    /// </summary>
    /// <param name="text">The rules text.</param>
    /// <param name="rules">Where the text goes.</param>
    /// <returns>The lines, in frame units.</returns>
    private List<string> WrapRules(string text, FrameRules rules)
    {
        List<string> lines = [];
        string current = "";
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string tryLine = current.Length == 0 ? word : $"{current} {word}";
            float baseline = rules.Y + lines.Count * rules.LineHeight;
            // A line whose lower edge dips into the notch must end before it.
            float room = baseline + rules.LineHeight * 0.3f > rules.CutoutTop
                ? rules.CutoutX - rules.CutoutGap - rules.X
                : rules.MaxWidth;
            if (current.Length > 0 && _cardFont.Width(tryLine, rules.Size) > room)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = tryLine;
            }
        }

        if (current.Length > 0)
            lines.Add(current);
        return lines;
    }

    /// <summary>Multiplies one colour by another, as a sprite tint does.</summary>
    private static Color Multiply(Color color, Color tint) => new(
        color.R * tint.R / 255, color.G * tint.G / 255, color.B * tint.B / 255, color.A * tint.A / 255);

    /// <summary>Says what a spell does, in the words of the board.</summary>
    /// <param name="card">The spell.</param>
    /// <returns>One line of rules text.</returns>
    private string SpellSummary(CardDefinition card)
    {
        BoardText text = _settings.Text;
        return card.Damage > 0 ? Fill(text.DamageSummary, ("damage", card.Damage))
            : card.DefenseBonus > 0 ? Fill(text.BonusSummary, ("bonus", card.DefenseBonus))
            : card.Heal > 0 ? Fill(text.HealSummary, ("heal", card.Heal))
            : card.Draw > 0 ? Fill(text.DrawSummary, ("draw", card.Draw))
            : Fill(text.ManaSummary, ("mana", card.Mana));
    }

    /// <summary>Draws the instants waiting on the stack, the newest on top, in the middle of the board.</summary>
    private void DrawStack()
    {
        IReadOnlyList<StackItem> stack = _match.Stack;
        if (stack.Count == 0)
            return;

        StackStyle style = Style.Stack;
        int middle = _settings.DesignWidth / 2;
        int left = middle - (style.CardWidth + style.Step * (stack.Count - 1)) / 2;
        int top = _settings.DesignHeight / 2 - style.CardHeight / 2;
        for (int i = 0; i < stack.Count; i++)
        {
            var bounds = new Rectangle(left + i * style.Step, top, style.CardWidth, style.CardHeight);
            Glow(bounds, Style.Corners.Card);
            DrawCard(bounds, stack[i].Card, 0, _settings.Colors.Card.Face);
        }
    }

    /// <summary>True while the player may end the turn.</summary>
    private bool CanEndTurn => PlayersMove && _animation is null && _match.Stack.Count == 0;

    /// <summary>True while the player may still cast a card.</summary>
    private bool HasMoves => PlayersMove
        && Enumerable.Range(0, _match[Side.Player].Hand.Count).Any(_match.CanCast);

    /// <summary>Checks whether a point is on the round End Turn button.</summary>
    /// <param name="point">The point, in design pixels.</param>
    /// <returns>True if the point is inside the circle.</returns>
    private bool OverEndTurn(Point point)
    {
        Rectangle box = Layout.EndTurnButton.Bounds;
        return Vector2.Distance(point.ToVector2(), box.Center.ToVector2()) <= box.Width / 2f;
    }

    /// <summary>
    /// Draws the round End Turn button. It is dimmed unless the player has nothing left to cast, and a light
    /// goes round it whenever the turn can be ended.
    /// </summary>
    private void DrawEndTurn()
    {
        BoardColors colors = _settings.Colors;
        EndTurnStyle style = Style.EndTurn;
        Rectangle box = Layout.EndTurnButton.Bounds;
        bool canEnd = CanEndTurn;
        float strength = canEnd && !HasMoves ? 1 : style.DimmedOpacityFraction;

        _rounded.Fill(_sprites, box, box.Width / 2, colors.Button * strength);
        _rounded.Outline(_sprites, box, box.Width / 2, style.BorderWidth, colors.ButtonText * strength);
        string[] lines = _settings.Text.EndTurn.Split('\n');
        float top = box.Center.Y - (lines.Length - 1) * style.LineHeight / 2f;
        for (int i = 0; i < lines.Length; i++)
        {
            Text(lines[i], new Vector2(box.Center.X, top + i * style.LineHeight), style.TextSize,
                colors.ButtonText * strength, box.Width - 2 * style.BorderWidth);
        }

        if (!canEnd)
            return;

        // On the circle itself: the middle of its line, plus any gap the file asks for.
        float radius = box.Width / 2f - style.BorderWidth / 2f + style.LightGap;
        float head = _clock / Math.Max(style.LightSeconds, 0.001f) * MathHelper.TwoPi;
        for (int i = 0; i < style.LightSegments; i++)
        {
            float angle = head - MathHelper.ToRadians(i * style.LightStepDegrees);
            Vector2 at = box.Center.ToVector2() + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            float fade = 1 - i / (float)style.LightSegments;
            _sprites.Draw(_pixel, at, null, colors.Glow * fade, 0, new Vector2(0.5f), style.LightSize * (0.4f + 0.6f * fade),
                SpriteEffects.None, 0);
        }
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
        return new Rectangle(
            Layout.SlotsLeft + slot * (Layout.SlotWidth + Layout.SlotGap),
            side == Side.Player ? Layout.PlayerSlotsY : Layout.OpponentSlotsY,
            Layout.SlotWidth, Layout.SlotHeight);
    }

    /// <summary>
    /// A card in the player's hand now: part of it showing at the window's lower edge, or on its way up.
    /// </summary>
    private Rectangle HandBounds(int index, int count)
    {
        Rectangle raised = RaisedBounds(index, count);
        int resting = Visible().Bottom - (int)MathF.Round(Layout.HandCardHeight * Layout.HandShownFraction);
        float up = index < _raise.Count ? MathHelper.SmoothStep(0, 1, _raise[index]) : 0;
        raised.Y = (int)MathF.Round(MathHelper.Lerp(resting, raised.Y, up));

        // A card that rises also grows, from its bottom edge, and stays inside the window.
        float grow = MathHelper.Lerp(1, Layout.HandHoverScale, up);
        if (grow > 1)
        {
            Rectangle view = Visible();
            int width = (int)MathF.Round(raised.Width * grow);
            int height = (int)MathF.Round(raised.Height * grow);
            int x = Math.Clamp(raised.Center.X - width / 2, view.Left, Math.Max(view.Left, view.Right - width));
            raised = new Rectangle(x, raised.Bottom - height, width, height);
        }

        return raised;
    }

    /// <summary>Where a card in the player's hand is once fully raised.</summary>
    private Rectangle RaisedBounds(int index, int count) => RowBounds(index, count,
        Visible().Bottom - Layout.HandRaisedMargin - Layout.HandCardHeight,
        Layout.HandCardWidth, Layout.HandCardHeight);

    /// <summary>From design pixels to the window.</summary>
    private Matrix BoardTransform()
    {
        (float scale, Vector2 offset) = Fit();
        return Matrix.CreateScale(scale, scale, 1) * Matrix.CreateTranslation(offset.X, offset.Y, 0);
    }

    // A row of cards, centred under the slots, that overlap once they no longer fit side by side.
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
        // The hand is centred under the slots, wherever they are.
        int slots = _match.Rules.BoardSlots;
        float middle = Layout.SlotsLeft + (slots * Layout.SlotWidth + (slots - 1) * Layout.SlotGap) / 2f;
        float left = middle - (width + step * (count - 1)) / 2;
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
        _font.Dispose();
        _cardFont.Dispose();
        _sprites.Dispose();
        _pixel.Dispose();
        _rounded.Dispose();
    }
}
