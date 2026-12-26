// 261203_code
// 261203_documentation

using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using QueenOfTheDarkness.Data;
using QueenOfTheDarkness.Rules;

namespace QueenOfTheDarkness.Scenes;

/// <summary>
/// The game board: the top half of the field is The Opponent and the bottom half is The Player (an even split, set in AppData). The rules live in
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
    private readonly UiFont _manaFont;
    private readonly CardFrameSettings _frames;
    private readonly Texture2D _arrowImage;
    private readonly CardRenderer _cards;
    private readonly string[] _rarities;

    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private readonly Texture2D? _surround;
    private readonly Texture2D? _cardBack;
    private readonly RoundedShapes _rounded;
    private readonly Random _random;
    private readonly Dictionary<Texture2D, int> _artWidths = [];
    private readonly Campaign _campaign;
    private readonly Dictionary<Side, (CharacterData Character, Texture2D Portrait)> _sides = [];
    private MatchSettings _setup;
    private OpponentBehavior _behavior;
    private Match _match;
    private int? _dragged;
    // For each card in the player's hand, how far it has risen from half shown (0) to whole (1).
    private readonly List<float> _raise = [];

    /// <summary>The tip the pointer is resting on, how long it has rested there, and where the pointer is.</summary>
    private TipText? _tip;
    private Point _pointerWindow;
    private float _tipSeconds;

    /// <summary>Cards drawn from the deck that are still flying from the portrait to the hand, and how long each has flown.</summary>
    private readonly List<(CardDefinition Card, float Age)> _flights = [];

    /// <summary>The ids of the cards in the player's hand at the last update, to see which cards were drawn since.</summary>
    private readonly List<string> _knownHand = [];
    private int? _hovered;
    private int _sortStep;
    private string _sortLabel = "";
    private string _sortKey = "";

    // What the hand's sort needs shown of each card, by card id and sort key; the cards in hand it was last worked out
    // for, and the spread it gave, which only change with the hand or the sort.
    private readonly Dictionary<(string Id, string Key), float> _visible = [];
    private CardDefinition[] _spreadHand = [];
    private string _spreadKey = "";
    private float _spread;
    private int _spreadHandWidth;
    // Positions that are the same all match, in design pixels; worked out when first asked and kept until the next match.
    private float? _columnX;
    private int _designHeight;
    private int _reportedHeight;
    private int? _slotsLeft;
    private int? _opponentSlotsTop;
    private int? _playerSlotsTop;
    private int? _splitY;
    private readonly float?[] _portraitCentreY = new float?[2];
    private (string Words, TurnPhase? Phase)[]? _phaseNames;
    private (float Left, float Total)? _phaseStrip;
    // The spell effects read from their files during this match, by file.
    private readonly Dictionary<string, SpellEffect> _effects = [];
    private bool _sortDescending = true;
    // How long the card now being dragged has been in the air.
    private float _afloat;
    private Point _grab;
    private Point _pointer;
    private AttackResult? _attack;
    private SpellResult? _spell;
    private SpellAnimation? _animation;
    // The target as it was before the spell, shown until the animation reaches it.
    private (Side Side, int Slot, CardDefinition Card, int Defense)? _struck;
    // The card enlarged by a right click, with its defense, until it is clicked.
    private (CardDefinition Card, int Defense)? _zoom;
    private RenderTarget2D[]? _handPictures;
    private readonly Texture2D? _phaseIcons;
    private readonly Rectangle[] _phaseIconSources = [];
    private readonly Point[][][] _phaseIconLoops = [];
    private readonly PlayerPreferences _preferences;
    private bool[] _autoPhase => _preferences.AutoAdvancePhase;
    private readonly LifeChangeTracker _lifeChanges;
    private readonly SleepIcons _sleep;
    private TimeSpan _wait;
    private bool _endingTurn;
    // How long the stack has waited, and where on screen each interrupt on it came from.
    private TimeSpan _stackWait;
    private readonly List<Point> _stackFrom = [];
    // Seconds since the board opened, for timed board effects.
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
        _settings = data.Load<BoardSettings>("GameBoard/GameBoard.json").Validate("GameBoard/GameBoard.json");
        _preferences = PlayerPreferences.Load(null, Math.Max(0, _settings.Text.Phases.Length - 1));
        if (_settings.Style.Phases.IconAtlas is { } iconAtlas)
        {
            _phaseIcons = data.LoadTexture(device, iconAtlas);
            if (_phaseIcons.Width != _phaseIcons.Height * _settings.Text.Phases.Length)
                throw new InvalidDataException($"{iconAtlas} must contain one square tile per turn phase.");
            int tileSize = _phaseIcons.Height;
            var pixels = new Color[_phaseIcons.Width * tileSize];
            _phaseIcons.GetData(pixels);
            _phaseIconSources = new Rectangle[_settings.Text.Phases.Length];
            _phaseIconLoops = new Point[_phaseIconSources.Length][][];
            for (int i = 0; i < _phaseIconSources.Length; i++)
            {
                int start = i * tileSize;
                int left = start + tileSize, top = tileSize, right = start - 1, bottom = -1;
                for (int y = 0; y < tileSize; y++)
                {
                    for (int x = start; x < start + tileSize; x++)
                    {
                        if (pixels[y * _phaseIcons.Width + x].A == 0)
                            continue;
                        left = Math.Min(left, x);
                        top = Math.Min(top, y);
                        right = Math.Max(right, x);
                        bottom = Math.Max(bottom, y);
                    }
                }
                if (bottom < 0)
                    throw new InvalidDataException($"{iconAtlas} phase icon {i + 1} is empty.");
                var source = new Rectangle(left, top, right - left + 1, bottom - top + 1);
                _phaseIconSources[i] = source;
                _phaseIconLoops[i] = PhaseIconContours.TraceLoops(pixels, _phaseIcons.Width, source);
            }
        }
        _font = new UiFont(device, data, _settings.Font);
        _cardFont = new UiFont(device, data, _settings.CardFont);
        _manaFont = new UiFont(device, data, _settings.ManaFont);
        _frames = data.Load<CardFrameSettings>(_settings.CardFrames);
        RaritySettings raritySettings = data.LoadRarities();
        _rarities = [.. raritySettings.Rarities.Select(style => style.Name)];
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        if (_settings.SurroundImage is { } surround)
            _surround = data.LoadTexture(device, surround);
        if (_settings.CardBackImage is { } cardBack)
            _cardBack = data.LoadMippedTexture(device, cardBack);
        _rounded = new RoundedShapes(device);
        _arrowImage = MakeArrow(device);
        _lifeChanges = new LifeChangeTracker(_settings.Style.LifeChange);
        _sleep = new SleepIcons(device, data, _sprites, _settings.Style.Sleep);
        _cards = new CardRenderer(device, data, _settings, _frames, _sprites, _pixel, _rounded, _cardFont,
            data.LoadSetIcons(), data.LoadCardArt(), raritySettings);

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
        // Read once for both decks. Files are read again for every match, so edits to them show in the next one.
        CardSet library = _data.LoadSets();
        _match = new Match(rules, _data.LoadDeck(_setup.Player, rules, library), _data.LoadDeck(opponent, rules, library),
            _random, stepPlayerPhases: true);
        _effects.Clear();
        _sleep.Fades.Clear();
        ForgetLayout();
        _stackFrom.Clear();
        _stackWait = TimeSpan.Zero;
        _raise.Clear();
        _flights.Clear();
        _knownHand.Clear();
        _knownHand.AddRange(_match[Side.Player].Hand.Select(card => card.Id));
        _lifeChanges.Reset(side => _match[side].Life);
        _hovered = null;
        ApplySort(0);
        _animation = null;
        _struck = null;
        _zoom = null;
        _dragged = null;
        _attack = null;
        _spell = null;
        _wait = TimeSpan.Zero;
        _endingTurn = false;
    }

    /// <summary>
    /// Forgets the positions kept for the last match. They depend on the two portraits, the settings and the rules, none
    /// of which change during a match.
    /// </summary>
    private void ForgetLayout()
    {
        _designHeight = _settings.DesignHeight;
        _columnX = null;
        _slotsLeft = null;
        _opponentSlotsTop = null;
        _playerSlotsTop = null;
        _splitY = null;
        Array.Clear(_portraitCentreY);
        _phaseNames = null;
        _phaseStrip = null;
        _spreadHand = [];
        _visible.Clear();
    }

    /// <summary>Where things go on the board.</summary>
    private BoardLayout Layout => _settings.Layout;

    /// <summary>Text sizes, borders and spacing on the board.</summary>
    private BoardStyle Style => _settings.Style;

    /// <summary>True while the player is choosing cards to discard in the End phase.</summary>
    private bool PlayerDiscarding => _match.Current == Side.Player && _match.MustDiscard > 0;

    /// <summary>True while the player may cast cards or end the turn.</summary>
    private bool PlayersMove => _match.Current == Side.Player && _match.Casting;

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public bool ClosesOnQuit => _zoom is not null;

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        // The board's height follows the window's shape; asked first, so positions kept are never worked out for a stale one.
        _ = DesignHeight;
        _pointer = ToDesign(input.Pointer);
        _pointerWindow = input.Pointer;
        // A right click enlarges the card under the pointer, or puts the enlarged card away when over none; a
        // left click anywhere, or the quit key, puts it away and does nothing else.
        if (input.RightClicked)
            _zoom = CardUnder(_pointer);
        else if (_zoom is not null && (input.Clicked || input.QuitPressed))
        {
            _zoom = null;
            input = input with { Clicked = false };
        }

        if (_zoom is null && _dragged is null && input.Clicked && _match.Phase != TurnPhase.Over
            && TogglePhaseSeparator(_pointer))
        {
            input = input with { Clicked = false };
        }

        _sleep.Fades.Advance(_match, (float)elapsed.TotalSeconds);
        FollowDraws((float)elapsed.TotalSeconds);
        FollowTip((float)elapsed.TotalSeconds);
        RaiseHand((float)elapsed.TotalSeconds);
        _afloat = _dragged is null ? 0 : _afloat + (float)elapsed.TotalSeconds;
        _clock += (float)elapsed.TotalSeconds;
        _lifeChanges.Note(side => _match[side].Life, _clock);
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
            // Interrupts may be cast on either side's turn, so the hand answers the pointer all the time.
            TurnPhase previousPhase = _match.Phase;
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
            else if (_animation is null && _dragged is null && _match.Phase == previousPhase)
            {
                if (_match.Current == Side.Opponent || (_match.Phase == TurnPhase.Battle && !_match.CanAdvancePlayerPhase))
                    Pace(elapsed);
                else if (_endingTurn && _match.CanAdvancePlayerPhase)
                    AdvancePlayerPhase();
                else if (CanAdvancePhase && CurrentPhaseIndex() is int phase && _autoPhase[phase] && !HasMoves)
                {
                    _wait += elapsed;
                    if (_wait >= TimeSpan.FromSeconds(.24))
                        AdvancePlayerPhase();
                }
            }
        }

        return this;
    }

    /// <summary>Finds the card in the player's hand or on the board under a point.</summary>
    /// <param name="point">The point in design pixels.</param>
    /// <returns>The card and its current defense, or nothing.</returns>
    private (CardDefinition Card, int Defense)? CardUnder(Point point)
    {
        if (HandCardAt(point) is { } i)
        {
            CardDefinition card = _match[Side.Player].Hand[i];
            return (card, card.Defense);
        }

        foreach (Side side in new[] { Side.Player, Side.Opponent })
        {
            for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
            {
                if (SlotBounds(side, slot).Contains(point) && _match[side].CardAt(slot) is { } onBoard)
                    return (onBoard, _match[side].DefenseAt(slot));
            }
        }

        return null;
    }

    /// <summary>Where the enlarged card is: its exact size in screen pixels, in the middle of the window.</summary>
    /// <returns>The area in window pixels.</returns>
    private Rectangle ZoomBounds()
    {
        Viewport view = _device.Viewport;
        return new Rectangle((view.Width - Layout.ZoomWidth) / 2, (view.Height - Layout.ZoomHeight) / 2,
            Layout.ZoomWidth, Layout.ZoomHeight);
    }

    private bool TogglePhaseSeparator(Point pointer)
    {
        (float left, _) = PhaseStrip();
        for (int i = 0; i < _autoPhase.Length; i++)
        {
            left += PhaseWidth(i);
            if (PhaseSeparatorBox(left).Contains(pointer))
            {
                _autoPhase[i] = !_autoPhase[i];
                _preferences.Save();
                _wait = TimeSpan.Zero;
                return true;
            }
            left += PhaseSpacing();
        }

        return false;
    }

    /// <summary>Handles phase, turn, and hand controls.</summary>
    private void Press()
    {
        PlayerState player = _match[Side.Player];

        if (NextPhaseBox().Contains(_pointer))
        {
            if (CanAdvancePhase)
                AdvancePlayerPhase();
            return;
        }

        if (OverEndTurn(_pointer))
        {
            if (CanEndTurn)
            {
                _endingTurn = true;
                if (_match.CanAdvancePlayerPhase)
                    AdvancePlayerPhase();
            }
            return;
        }

        // During cleanup a click on a card in hand discards it.
        if (PlayerDiscarding)
        {
            if (HandCardAt(_pointer) is { } discarded)
            {
                _match.Discard(discarded);
                _wait = TimeSpan.Zero;
            }

            return;
        }

        if (SortBox().Contains(_pointer))
        {
            SortHand();
            return;
        }

        if (DirectionBox().Contains(_pointer))
        {
            _sortDescending = !_sortDescending;
            ApplySort(_sortStep - 1);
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
            _grab = ((_pointer - held.Location).ToVector2() * HandCardWidth / held.Width).ToPoint();
        }
    }

    /// <summary>Checks whether a card in the player's hand can be picked up now.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <returns>True for an interrupt that can be cast, or any card the player can cast on their own turn.</returns>
    private bool CanDrag(int index) => _animation is null
        && (_match[Side.Player].Hand[index].Type == CardType.Interrupt
            ? _match.CanCastInterrupt(Side.Player, index)
            : PlayersMove && !_endingTurn && _match.Stack.Count == 0 && _match.CanCast(index));

    /// <summary>Casts the dragged card if it was let go over a valid slot; otherwise it returns to the hand.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    private void Drop(int hand)
    {
        _dragged = null;
        if (TargetSlot(hand) is not { } slot)
            return;

        if (_match[Side.Player].Hand[hand].Type == CardType.Interrupt)
            CastInterrupt(hand, slot);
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

    /// <summary>Casts one of the player's interrupts. It waits on the stack until the stack resolves.</summary>
    /// <param name="hand">The card's position in the hand.</param>
    /// <param name="slot">The slot of the creature it is cast on.</param>
    private void CastInterrupt(int hand, int slot)
    {
        int count = _match[Side.Player].Hand.Count;
        Point from = RaisedBounds(hand, count).Center;
        if (!_match.CastInterrupt(Side.Player, hand, slot))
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
    /// Lets the stack wait, then resolves its newest interrupt. Every new interrupt starts the wait again, so the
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
        // Only the player's interrupts are tracked; if the two lists differ, the newest one is not known to be tracked.
        bool tracked = _stackFrom.Count == _match.Stack.Count;
        Point from = tracked ? _stackFrom[^1] : new Point(Layout.OpponentCastX, Layout.OpponentCastY);
        if (tracked)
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

        if (!_effects.TryGetValue(file, out SpellEffect? effect))
            _effects[file] = effect = _data.Load<SpellEffect>(file).Validate(file);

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
    private bool CanCastAt(int hand, int slot) => _match[Side.Player].Hand[hand].Type == CardType.Interrupt
        ? _match.CanCastInterruptAt(Side.Player, hand, slot)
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

    /// <summary>How a card in hand is turned and lowered at rest, so the hand makes a fan.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="count">The number of cards in the hand.</param>
    /// <returns>The turn in radians, clockwise, and the drop in design pixels.</returns>
    private (float Angle, float Drop) Fan(int index, int count) => BoardGeometry.Fan(Layout, index, count);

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
        if (_match.AdvanceOpponentOpeningPhase())
            return;

        if (_match.Phase == TurnPhase.End)
        {
            _attack = null;
            _match.Discard(SimpleOpponent.ChooseDiscard(_match, _behavior));
        }
        else if (_match.Phase == TurnPhase.Battle)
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

    /// <summary>Tells the fonts and shapes how the sprite batch places things, so they draw at screen size.</summary>
    /// <param name="transform">The matrix the sprite batch is begun with.</param>
    private void SetTextTransform(Matrix transform)
    {
        _font.SetTransform(transform);
        _cardFont.SetTransform(transform);
        _manaFont.SetTransform(transform);
        _rounded.SetTransform(transform);
    }

    /// <inheritdoc/>
    public void Draw()
    {
        _ = DesignHeight;
        if (_reportedHeight != _designHeight)
        {
            _reportedHeight = _designHeight;
            BoardDiagnostics.Say($"layout at board height {_designHeight}: split {SplitY()}; opponent slots {OpponentSlotsTop()} to "
                + $"{OpponentSlotsTop() + Layout.SlotHeight}; player slots {PlayerSlotsTop()} to {PlayerSlotsTop() + Layout.SlotHeight}; "
                + $"hand cards resting from {Visible().Bottom - (int)MathF.Round(HandCardHeight * Layout.HandShownFraction)} "
                + $"({HandCardWidth}x{HandCardHeight}); board bottom {Visible().Bottom}; portrait centres "
                + $"{PortraitCentreY(Side.Opponent):0.#} and {PortraitCentreY(Side.Player):0.#}");
        }

        BoardColors colors = _settings.Colors;
        Viewport view = _device.Viewport;
        float scale = Fit().Scale;
        // Text picks its font image by the size it will really be on screen.
        SetTextTransform(BoardTransform());

        _device.Clear(colors.Background);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: BoardTransform());

        // The halves fill the board.
        Rectangle all = Visible();
        int middle = SplitY();
        Fill(new Rectangle(all.Left, all.Top, all.Width, middle - all.Top), colors.OpponentHalf);
        Fill(new Rectangle(all.Left, middle, all.Width, all.Bottom - middle), colors.PlayerHalf);

        DrawSidePanel(Side.Opponent);
        DrawSidePanel(Side.Player);
        DrawSlots(Side.Opponent);
        DrawSlots(Side.Player);
        DrawHand();
        _sleep.Draw((side, slot) => SlotBounds(side, slot).Center.ToVector2());

        DrawPhases();
        DrawNextPhase();
        DrawEndTurn();
        DrawSortButtons();
        DrawStack();
        DrawDragged();
        _animation?.Draw(_sprites, _pixel);
        if (_match.Winner is { } winner)
            DrawResult(winner);

        _sprites.End();

        // The raised card in hand and the enlarged card are drawn at exact screen sizes, so on a pass of their
        // own with a transform that does not scale.
        SetTextTransform(Matrix.Identity);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: Matrix.Identity);
        DrawBars(view);
        DrawHovered();
        DrawZoomed();
        DrawTip();
        _sprites.End();
    }

    /// <summary>Covers whatever lies outside the board, at its own ratio, with the surround (a colour or a picture from data), in window pixels.</summary>
    /// <param name="view">The window's drawing area.</param>
    private void DrawBars(Viewport view)
    {
        (float scale, Vector2 offset) = Fit();
        int left = (int)MathF.Round(offset.X);
        int top = (int)MathF.Round(offset.Y);
        int right = left + (int)MathF.Round(_settings.DesignWidth * scale);
        int bottom = top + (int)MathF.Round(DesignHeight * scale);
        Rectangle[] surround =
        [
            new(0, 0, left, view.Height), new(right, 0, view.Width - right, view.Height),
            new(left, 0, right - left, top), new(left, bottom, right - left, view.Height - bottom),
        ];
        foreach (Rectangle area in surround)
        {
            if (area.Width <= 0 || area.Height <= 0)
                continue;

            if (_surround is null)
            {
                _sprites.Draw(_pixel, area, _settings.Colors.Bars);
                continue;
            }

            // The picture covers the whole window, cut at its edges; each part is the piece of it that lies under that area.
            float cover = Math.Max((float)view.Width / _surround.Width, (float)view.Height / _surround.Height);
            float shiftX = (view.Width - _surround.Width * cover) / 2;
            float shiftY = (view.Height - _surround.Height * cover) / 2;
            var source = new Rectangle((int)MathF.Floor((area.X - shiftX) / cover), (int)MathF.Floor((area.Y - shiftY) / cover),
                Math.Max(1, (int)MathF.Ceiling(area.Width / cover)), Math.Max(1, (int)MathF.Ceiling(area.Height / cover)));
            source.Width = Math.Min(source.Width, _surround.Width - source.X);
            source.Height = Math.Min(source.Height, _surround.Height - source.Y);
            _sprites.Draw(_surround, area, source, Color.White);
        }
    }

    /// <summary>The portrait's design size, reduced for the opponent.</summary>
    /// <param name="side">The side the portrait is on.</param>
    private int PortraitSize(Side side) => side == Side.Opponent
        ? (int)MathF.Round(Layout.PortraitSize * Layout.OpponentPortraitFraction)
        : Layout.PortraitSize;

    /// <summary>The radii of a portrait's coloured ring's middle line and of its outer edge.</summary>
    /// <param name="side">The side the portrait is on.</param>
    /// <returns>The two radii in design pixels.</returns>
    private (float Ring, float Outer) RingRadii(Side side)
    {
        PortraitRing ring = Style.PortraitRing;
        Texture2D portrait = _sides[side].Portrait;
        float scale = (float)PortraitSize(side) / Math.Max(portrait.Width, portrait.Height);
        float art = (int)MathF.Round(ArtWidth(portrait) * scale);
        return (art / 2f + ring.Width / 2f, art / 2f + ring.Width + ring.OuterWidth);
    }

    /// <summary>How thick each of the left counters' boxes is: as thick as the mana and life bands, or thicker if the widest number needs it.</summary>
    /// <param name="words">The numbers as shown.</param>
    private float PileThickness(string[] words)
    {
        PileBadges piles = Style.PileBadges;
        ManaBadge mana = Style.ManaBadge;
        int border = Style.LifeBadge.BorderWidth;
        float like = _manaFont.CapHeightFraction * mana.TextSize + 2 * mana.VerticalPadding;
        return MathF.Max(like, words.Max(word => _manaFont.Width(word, piles.TextSize)) + 2 * (border + 2));
    }

    /// <summary>
    /// The middle of the portraits' column: far enough from the window's left edge that the farthest ring or
    /// badge is a corner margin away. Both portraits share it so they line up.
    /// </summary>
    /// <returns>The x position in design pixels.</returns>
    private float ColumnX() => _columnX ??= ComputeColumnX();

    private float ComputeColumnX()
    {
        float reach = 0;
        PileBadges piles = Style.PileBadges;
        float pile = piles.Combined ? 0 : Style.LifeBadge.Radius * piles.SizeFraction;
        foreach (Side side in _sides.Keys)
        {
            (float ring, float outer) = RingRadii(side);
            // The band's outer edge, from the picture's edge, or the circles' far side.
            // The band's width is reserved for two-digit numbers so the column does not shift as they change.
            float counters = piles.Combined ? ring - Style.PortraitRing.Width / 2f + PileThickness([new string('0', Style.PileBadges.ReservedDigits)]) : ring + pile;
            reach = Math.Max(reach, Math.Max(outer, counters));
        }

        return Visible().Left + Style.Panel.CornerMargin + reach;
    }

    /// <summary>Where the opponent's side ends and the player's begins, in design pixels.</summary>
    private int SplitY() => _splitY ??= ComputeSplitY();

    /// <summary>
    /// The dividing line: halfway between the foot of the opponent's life counter and the top of the player's mana
    /// counter, so neither side crowds it.
    /// </summary>
    private int ComputeSplitY()
    {
        float opponentFoot = PortraitCentreY(Side.Opponent) + BandReach(Side.Opponent, Style.LifeBadge.TextSize, Style.LifeBadge.VerticalPadding);
        float playerHead = PortraitCentreY(Side.Player) - BandReach(Side.Player, Style.ManaBadge.TextSize, Style.ManaBadge.VerticalPadding);
        return (int)MathF.Round((opponentFoot + playerHead) / 2f);
    }

    /// <summary>How far a portrait's ring, or a band of numbers on its picture's edge, reaches from the portrait's centre.</summary>
    /// <param name="side">The side the portrait is on.</param>
    /// <param name="textSize">The band's text size.</param>
    /// <param name="verticalPadding">The band's padding above and below its numbers.</param>
    private float BandReach(Side side, float textSize, float verticalPadding)
    {
        (float ringRadius, float outerRadius) = RingRadii(side);
        float pictureRadius = ringRadius - Style.PortraitRing.Width / 2f;
        return Math.Max(outerRadius, pictureRadius + _manaFont.CapHeightFraction * textSize + 2 * verticalPadding);
    }

    /// <summary>The End Turn button, just after the strip of phases, on the line between the two sides.</summary>
    /// <returns>Where the button is, in design pixels.</returns>
    private Rectangle EndTurnBox()
    {
        EndTurnButtonBox box = Layout.EndTurnButton;
        (float left, float total) = PhaseStrip();
        return new Rectangle((int)MathF.Round(left + total + 2 * Style.Phases.Gap), SplitY() - box.Height / 2,
            box.Width, box.Height);
    }

    private Rectangle NextPhaseBox()
    {
        (float left, _) = PhaseStrip();
        int width = Layout.EndTurnButton.Width + 14;
        int height = Layout.EndTurnButton.Height;
        return new Rectangle((int)MathF.Round(left - 2 * Style.Phases.Gap) - width, SplitY() - height / 2,
            width, height);
    }

    /// <summary>
    /// Finds how wide the round picture in a portrait image is, by the opaque pixels along its middle row.
    /// </summary>
    /// <param name="portrait">The portrait image.</param>
    /// <returns>The width in image pixels; the image's own width if it has no transparent edge.</returns>
    private int ArtWidth(Texture2D portrait)
    {
        if (_artWidths.TryGetValue(portrait, out int known))
            return known;

        var row = new Color[portrait.Width];
        portrait.GetData(0, new Rectangle(0, portrait.Height / 2, portrait.Width, 1), row, 0, row.Length);
        int first = Array.FindIndex(row, color => color.A > 32);
        int last = Array.FindLastIndex(row, color => color.A > 32);
        return _artWidths[portrait] = first < 0 ? portrait.Width : last - first + 1;
    }

    /// <summary>
    /// How far from the circle's centre, straight out from it, a curved band's middle line is, averaged over
    /// the width of a number set on it: the band's visible part runs from its inner edge on the circle to the
    /// inside of its border, and its thickness grows slightly towards its ends, as drawn by
    /// <see cref="RoundedShapes.ArcBand"/>.
    /// </summary>
    /// <param name="radius">The circle's radius, where the band's inner edge is.</param>
    /// <param name="thickness">The band's thickness.</param>
    /// <param name="border">The border's thickness, which is not part of the visible band.</param>
    /// <param name="span">The width along the band the number covers; it is averaged over this.</param>
    /// <param name="at">Where along the band the number's middle is, from the band's middle.</param>
    private static float MidlineAcross(float radius, float thickness, float border, float span, float at = 0)
    {
        float Middle(float along)
        {
            float depth = MathF.Sqrt(MathF.Max(radius * radius - along * along, 1));
            return depth + (thickness - border) / 2f * radius / depth;
        }

        // Simpson's rule over the number's width.
        return (Middle(at - span / 2) + 4 * Middle(at) + Middle(at + span / 2)) / 6f;
    }

    /// <summary>
    /// Where a portrait's centre is, down the window. Mirrored: the top of The Opponent's name is a corner margin
    /// (and the name inset) from the window's top, as the foot of The Player's is from the window's bottom, and
    /// each name is the same gap from its portrait's nearest edge.
    /// </summary>
    /// <param name="side">The side the portrait is on.</param>
    /// <returns>The y position in design pixels.</returns>
    private float PortraitCentreY(Side side) => _portraitCentreY[(int)side] ??= ComputePortraitCentreY(side);

    private float ComputePortraitCentreY(Side side)
    {
        PanelStyle panel = Style.Panel;
        ManaBadge manaBox = Style.ManaBadge;
        LifeBadge badge = Style.LifeBadge;
        PortraitRing ring = Style.PortraitRing;
        (float ringRadius, float outerRadius) = RingRadii(side);
        float pictureRadius = ringRadius - ring.Width / 2f;
        float manaThickness = _manaFont.CapHeightFraction * manaBox.TextSize + 2 * manaBox.VerticalPadding;
        float lifeThickness = _manaFont.CapHeightFraction * badge.TextSize + 2 * badge.VerticalPadding;
        float nameRoom = panel.GapBelowPortrait + _font.CapHeightFraction * panel.NameTextSize;
        Rectangle view = Visible();
        // The player's portrait lines up with its row of slots, as the opponent's does.
        if (side == Side.Player)
            return PlayerSlotsTop() + Layout.SlotHeight / 2f;

        return side == Side.Opponent
            ? view.Top + panel.TopMargin + panel.NameInset + Math.Max(outerRadius, pictureRadius + manaThickness) + nameRoom
            : view.Bottom - panel.CornerMargin - panel.NameInset - Math.Max(outerRadius, pictureRadius + lifeThickness) - nameRoom;
    }

    /// <summary>Draws one side's portrait and the name under it, with its life, mana and pile counts in circles on the ring.</summary>
    /// <param name="side">The side to draw.</param>
    private void DrawSidePanel(Side side)
    {
        BoardColors colors = _settings.Colors;
        BoardText text = _settings.Text;
        PlayerState state = _match[side];
        (CharacterData character, Texture2D portrait) = _sides[side];

        PanelStyle panel = Style.Panel;
        // A name counts as the height of its capital letters, so the spaces above and below it match.
        float capHeight = _font.CapHeightFraction * panel.NameTextSize;
        bool top = side == Side.Opponent;
        PortraitRing ring = Style.PortraitRing;
        LifeBadge badge = Style.LifeBadge;
        int size = PortraitSize(side);
        float scale = (float)size / Math.Max(portrait.Width, portrait.Height);
        int art = (int)MathF.Round(ArtWidth(portrait) * scale);
        (float ringRadius, float outerRadius) = RingRadii(side);
        // The portraits sit in the window's corners, the same space from each edge to the farthest of the
        // rings and badges: the left side, and the top for the opponent or the bottom for the player.
        Rectangle view = Visible();
        float centreX = ColumnX();
        // The mana band reaches above the ring at the top and the life badge below it. The opponent's name sits
        // above the band and the player's below the life badge, so each name is on the side nearer the window's edge.
        ManaBadge manaBox = Style.ManaBadge;
        // The mana band's inner edge sits on the picture's edge, where the coloured ring starts.
        float pictureRadius = ringRadius - ring.Width / 2f;
        // The mana and life bands are as thick as their numbers are tall, plus padding on each side.
        float manaThickness = _manaFont.CapHeightFraction * manaBox.TextSize + 2 * manaBox.VerticalPadding;
        float lifeThickness = _manaFont.CapHeightFraction * badge.TextSize + 2 * badge.VerticalPadding;
        float above = Math.Max(outerRadius, pictureRadius + manaThickness);
        float below = Math.Max(outerRadius, pictureRadius + lifeThickness);
        float centreY = PortraitCentreY(side);
        var frame = new Rectangle((int)MathF.Round(centreX - size / 2f), (int)MathF.Round(centreY - size / 2f), size, size);

        var picture = new Point((int)(portrait.Width * scale), (int)(portrait.Height * scale));
        _sprites.Draw(portrait, new Rectangle(frame.Center - new Point(picture.X / 2, picture.Y / 2), picture),
            Color.White);
        Color[] ringColors = [.. (character.Colors ?? []).Select(name => ring.Colors.TryGetValue(name, out Color color)
            ? color
            : throw new InvalidDataException($"GameBoard/GameBoard.json portraitRing.colors has no color for \"{name}\"."))];
        // The rings hug the round picture, which does not always reach the image's edges.
        var around = new Rectangle(frame.Center.X - art / 2, frame.Center.Y - art / 2, art, art);
        bool active = _match.Current == side && _match.Phase != TurnPhase.Over;
        float glowTurn = _clock / Math.Max(ring.GlowRotationSeconds, 0.001f);
        _rounded.ColorRing(_sprites, around, ring.Width, ring.OuterWidth, ring.OuterColor, ringColors,
            ring.BlendFraction, active ? ring.GlowWidth : 0, active ? ring.GlowOpacityFraction : 0, glowTurn);
        // The life band mirrors the mana band at the bottom of the ring: its inner edge on the picture's edge,
        // curving with it, as long as its number plus padding.
        string life = Template.Fill(text.Life, ("value", Math.Max(0, state.Life)));
        float lifeWidth = _manaFont.Width(life, badge.TextSize) + 2 * badge.Padding;
        LifeChangeStyle change = Style.LifeChange;
        (int Change, bool Flashing, float Opacity)? shown = _lifeChanges.Now(side, _clock);
        Color lifeFill = shown is { Flashing: true } flash
            ? (flash.Change < 0 ? change.LossColor : change.GainColor)
            : badge.Fill;
        _rounded.ArcBand(_sprites, frame.Center.ToVector2(), pictureRadius, lifeThickness, lifeWidth,
            badge.CornerRadius, badge.BorderWidth, lifeFill, badge.Border, BandSide.Bottom);
        float lifeMidline = MidlineAcross(pictureRadius, lifeThickness, badge.BorderWidth, _manaFont.Width(life, badge.TextSize));
        _manaFont.DrawInked(_sprites, life, frame.Center.ToVector2() + new Vector2(0, lifeMidline),
            badge.TextSize, badge.TextColor);
        // The amount gained or lost, outside the band at its right.
        if (shown is { } now)
        {
            string amount = Template.Fill(now.Change < 0 ? text.LifeLoss : text.LifeGain, ("amount", Math.Abs(now.Change)));
            float amountWidth = _manaFont.Width(amount, change.TextSize);
            _manaFont.DrawMiddle(_sprites, amount,
                frame.Center.ToVector2() + new Vector2(lifeWidth / 2 + change.Gap + amountWidth / 2, lifeMidline),
                change.TextSize, (now.Change < 0 ? change.LossColor : change.GainColor) * now.Opacity);
        }
        // The mana band is the life badge's twin at the top of the ring, curving with it, as long as its text
        // plus a little padding at each end.
        string mana = _match.Rules.CastingSpendsMana
            ? Template.Fill(text.Mana, ("value", state.Mana), ("well", state.ManaWell))
            : Template.Fill(text.ManaWell, ("value", state.ManaWell));
        float manaWidth = _manaFont.Width(mana, manaBox.TextSize) + 2 * manaBox.Padding;
        _rounded.ArcBand(_sprites, frame.Center.ToVector2(), pictureRadius, manaThickness, manaWidth,
            manaBox.CornerRadius, badge.BorderWidth, badge.Fill, badge.Border);
        _manaFont.DrawInked(_sprites, mana, frame.Center.ToVector2()
            - new Vector2(0, MidlineAcross(pictureRadius, manaThickness, badge.BorderWidth, _manaFont.Width(mana, manaBox.TextSize))),
            manaBox.TextSize, badge.TextColor);

        PileBadges piles = Style.PileBadges;
        // Destroyed cards are a future mechanic, so none are counted yet.
        (string Words, int Row)[] counts =
        [
            (Template.Fill(text.Deck, ("value", state.Deck.Count)), -1),
            (Template.Fill(text.Discard, ("value", state.Discard.Count)), 0),
            (Template.Fill(text.Destroyed, ("value", 0)), 1),
        ];
        if (piles.Combined)
        {
            // Three boxes at the left of the ring, one for each number, each like the mana and life bands: its
            // inner edge on the picture's edge, curving with it, hugging its number, with the number straight and
            // centred on the band's middle line. The discards are at the left of the ring, the deck above them
            // and the destroyed cards below, a box gap apart.
            float pileThickness = PileThickness([.. counts.Select(count => count.Words)]);
            float digit = _manaFont.CapHeightFraction * piles.TextSize;
            float boxLength = digit + 2 * piles.VerticalPadding;
            float pitch = boxLength + piles.BoxGap;
            foreach ((string words, int row) in counts)
            {
                float down = row * pitch;
                _rounded.ArcBand(_sprites, frame.Center.ToVector2(), pictureRadius, pileThickness, boxLength,
                    piles.CornerRadius, badge.BorderWidth, badge.Fill, badge.Border, BandSide.Left, down);
                float across = MidlineAcross(pictureRadius, pileThickness, badge.BorderWidth, 0, down);
                _manaFont.DrawMiddle(_sprites, words, frame.Center.ToVector2() + new Vector2(-across, down),
                    piles.TextSize, badge.TextColor, pileThickness - 2 * badge.BorderWidth);
            }
        }
        else
        {
            // The pile badges sit on the ring's middle line: the discards at the set angle, the deck a step
            // towards the life badge and the destroyed cards a step the other way.
            float pileRadius = badge.Radius * piles.SizeFraction;
            // The straight distance between neighbouring centres is two radii and the space between.
            float step = 2 * MathF.Asin(Math.Min(1, (2 * pileRadius + piles.Gap) / (2 * ringRadius)));
            float middle = MathHelper.ToRadians(piles.MiddleDegrees);
            foreach ((string words, int offset) in counts)
            {
                float angle = middle + offset * step;
                var at = new Vector2(frame.Center.X - MathF.Sin(angle) * ringRadius,
                    frame.Center.Y + MathF.Cos(angle) * ringRadius);
                var area = new Rectangle((int)MathF.Round(at.X - pileRadius), (int)MathF.Round(at.Y - pileRadius),
                    (int)MathF.Round(2 * pileRadius), (int)MathF.Round(2 * pileRadius));
                _rounded.Fill(_sprites, area, area.Width / 2, badge.Fill);
                _rounded.Outline(_sprites, area, area.Width / 2, badge.BorderWidth, badge.Border);
                _font.DrawMiddle(_sprites, words, area.Center.ToVector2(), badge.TextSize * piles.SizeFraction,
                    badge.TextColor, area.Width * 0.8f);
            }
        }

        bool hit = _attack is { Blocker: null } or { ExcessDamage: > 0 } && _attack.Attacker != side;
        if (hit)
            Outline(frame, colors.Hit, Style.Borders.Hit);

        // The Opponent's name sits above the portrait, over the mana band; The Player's under the life band.
        float nameY = top
            ? frame.Center.Y - above - panel.GapBelowPortrait - capHeight / 2f
            : frame.Center.Y + below + panel.GapBelowPortrait + capHeight / 2f;
        _font.DrawMiddle(_sprites, character.Name, new Vector2(centreX, nameY), panel.NameTextSize, colors.Text,
            Layout.SidePanelWidth);

        // The player's title, if it has one, goes under the name in a smaller size.
        if (!top && !string.IsNullOrWhiteSpace(character.Title))
        {
            float titleSize = panel.NameTextSize * panel.TitleScale;
            float titleY = nameY + capHeight / 2f + panel.TitleGap + _manaFont.CapHeightFraction * titleSize / 2f;
            // In the regular-weight font, so the title is not bold like the name.
            _manaFont.DrawMiddle(_sprites, character.Title, new Vector2(centreX, titleY), titleSize, colors.Text,
                Layout.SidePanelWidth);
        }
    }

    /// <summary>The game's turn state a listed phase is lit during, if it has one.</summary>
    /// <param name="name">The phase as listed in the board's data.</param>
    private static TurnPhase? StateOf(TurnPhaseName name)
    {
        if (name.During is null)
            return null;

        return Enum.TryParse(name.During, out TurnPhase phase)
            ? phase
            : throw new InvalidDataException(
                $"GameBoard/GameBoard.json text.phases \"{name.Label}\" is during \"{name.During}\", which is not a turn state.");
    }

    /// <summary>
    /// Draws the turn's phases across the board divider.
    /// </summary>
    private void DrawPhases()
    {
        TurnPhaseStyle style = Style.Phases;
        BoardColors colors = _settings.Colors;
        (float left, _) = PhaseStrip();
        float separatorScale = (float)PhaseSeparatorWidth / _arrowImage.Height;
        var separatorOrigin = new Vector2(_arrowImage.Width / 2f, _arrowImage.Height / 2f);
        (string Words, TurnPhase? Phase)[] phases = PhaseNames();
        int middleY = SplitY();
        int iconHeight = PhaseIconHeight();
        for (int i = 0; i < phases.Length; i++)
        {
            (string words, TurnPhase? phase) = phases[i];
            float width = PhaseWidth(i);
            float centerX = left + width / 2;
            if (_phaseIcons is { } icons && iconHeight > 0)
            {
                Rectangle source = _phaseIconSources[i];
                var destination = new Rectangle((int)left, middleY - iconHeight / 2, (int)width, iconHeight);
                bool active = phase == _match.Phase;
                Color ink = active ? Color.Lerp(colors.Glow, colors.ButtonText, .22f) : Color.White;
                _sprites.Draw(icons, destination, source, ink);
                if (active)
                {
                    foreach (Point[] loop in _phaseIconLoops[i])
                        DrawPhaseLight(destination, source, loop);
                }
            }
            else if (_phaseIcons is null)
            {
                bool active = phase is not null && _match.Phase == phase;
                Color color = active ? colors.Glow : colors.Text * style.InactiveOpacityFraction;
                _font.DrawMiddle(_sprites, words, new Vector2(centerX, middleY), style.TextSize, color);
            }
            left += width;
            if (i < phases.Length - 1)
            {
                var separatorCenter = new Vector2(left + PhaseSpacing() / 2f, middleY);
                _sprites.Draw(_arrowImage, separatorCenter,
                    null, _autoPhase[i] ? Color.White : Color.Gray, MathHelper.PiOver2, separatorOrigin,
                    separatorScale, SpriteEffects.None, 0);
                left += PhaseSpacing();
            }
        }

        // The player asked to discard, above their hand.
        if (PlayerDiscarding && _match.MustDiscard > 0)
        {
            int slots = _match.Rules.BoardSlots;
            float middle = SlotsLeft() + (slots * Layout.SlotWidth + (slots - 1) * Layout.SlotGap) / 2f;
            float handTop = Visible().Bottom - (int)MathF.Round(HandCardHeight * Layout.HandShownFraction);
            _font.DrawMiddle(_sprites, Template.Fill(_settings.Text.DiscardPrompt, ("count", _match.MustDiscard)),
                new Vector2(middle, handTop - style.PromptTextSize), style.PromptTextSize, colors.Glow);
        }
    }

    /// <summary>Animates a short gold trail along a closed loop in the active phase icon.</summary>
    private void DrawPhaseLight(Rectangle bounds, Rectangle source, Point[] contour)
    {
        if (contour.Length == 0)
            return;

        const float thickness = 2;
        const float speed = 38;
        var scale = new Vector2((float)bounds.Width / source.Width, (float)bounds.Height / source.Height);
        float step = 1 / Math.Max(scale.X, scale.Y);
        float head = _clock * speed * step;
        int length = Math.Min(12, Math.Max(1, (int)(contour.Length / (2 * step))));
        for (int trail = length - 1; trail >= 0; trail--)
        {
            float distance = head - trail * step;
            distance -= MathF.Floor(distance / contour.Length) * contour.Length;
            int index = (int)distance;
            Vector2 point = Vector2.Lerp(contour[index % contour.Length].ToVector2(),
                contour[(index + 1) % contour.Length].ToVector2(), distance - index);
            Color gold = _settings.Colors.Glow * (1 - trail / (float)length);
            _sprites.Draw(_pixel, bounds.Location.ToVector2() + point * scale, null, gold, 0,
                new Vector2(.5f), thickness, SpriteEffects.None, 0);
        }
    }

    /// <summary>The phases to show, each with the game's turn state it is lit during, if it has one.</summary>
    private (string Words, TurnPhase? Phase)[] PhaseNames() => _phaseNames ??= [.. _settings.Text.Phases.Select(
        name => (name.Label, StateOf(name)))];

    private const int PhaseSlotClearance = 10;

    private int PhaseIconHeight()
    {
        int halfHeight = Math.Max(0, PlayerSlotsTop() - SplitY() - PhaseSlotClearance);
        return 2 * (int)MathF.Round(halfHeight * .75f * .90f);
    }

    private float PhaseWidth(int index)
    {
        if (_phaseIcons is null)
            return _font.Width(PhaseNames()[index].Words, Style.Phases.TextSize);

        Rectangle source = _phaseIconSources[index];
        return Math.Max(1, MathF.Round(PhaseIconHeight() * (float)source.Width / source.Height));
    }

    private const int PhaseSeparatorWidth = 9;
    // A 15-pixel distance between the two edge pixels leaves 14 empty columns.
    private const int PhaseSeparatorEdgeDistance = 15;

    private int PhaseSpacing() => 2 * (PhaseSeparatorEdgeDistance - 1) + PhaseSeparatorWidth;

    private Rectangle PhaseSeparatorBox(float left)
    {
        const int height = 24;
        return new Rectangle((int)MathF.Round(left), SplitY() - height / 2, PhaseSpacing(), height);
    }

    /// <summary>Where the strip of phases starts, centred across the slots, and how long it is.</summary>
    /// <returns>The left edge and the length in design pixels.</returns>
    private (float Left, float Total) PhaseStrip() => _phaseStrip ??= ComputePhaseStrip();

    private (float Left, float Total) ComputePhaseStrip()
    {
        (string Words, TurnPhase? Phase)[] phases = PhaseNames();
        float separator = PhaseSpacing();
        float total = Enumerable.Range(0, phases.Length).Sum(PhaseWidth) + separator * (phases.Length - 1);
        int slots = _match.Rules.BoardSlots;
        float middle = SlotsLeft() + (slots * Layout.SlotWidth + (slots - 1) * Layout.SlotGap) / 2f;
        return (MathF.Round(middle - total / 2), total);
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
                _cards.Draw(bounds, _struck!.Value.Card, _struck.Value.Defense, colors.Card.Face);
            }
            else if (_match[side].CardAt(slot) is { } card)
            {
                bool turn = _match.Current == side && _match.Casting;
                bool asleep = _match.IsAsleep(side, slot);
                _cards.Draw(bounds, card, _match[side].DefenseAt(slot),
                    _match[side].Tired[slot] ? colors.Card.Spent : colors.Card.Face, ready: turn && !asleep);
            }
            else if (_attack is { AttackerDestroyed: true } && _attack.Attacker == side && _attack.Slot == slot)
            {
                // An attacker destroyed by its blocker stays in view while the attack is shown.
                _cards.Draw(bounds, _attack.Card, 0, colors.Card.Dimmed);
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Hit, colors.Hit);
            }
            else if (_attack is { BlockerDestroyed: true } && _attack.Attacker != side && _attack.Slot == slot)
            {
                // The card just destroyed stays in view while the attack is shown.
                _cards.Draw(bounds, _attack.Blocker!, 0, colors.Card.Dimmed);
                _rounded.Outline(_sprites, bounds, Style.Corners.Card, Style.Borders.Hit, colors.Hit);
            }
            else
            {
                _rounded.DashedOutline(_sprites, bounds, Style.Corners.Slot, Style.SlotOutline.Width,
                    Style.SlotOutline.Dash, Style.SlotOutline.Gap, colors.Slot);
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
        HashSet<int> flying = FlyingIndexes();
        for (int i = 0; i < count; i++)
        {
            if (i == _dragged || i == _hovered || flying.Contains(i))
                continue;

            Rectangle bounds = HandBounds(i, count);
            // A card straightens as it rises.
            float up = i < _raise.Count ? MathHelper.SmoothStep(0, 1, _raise[i]) : 0;
            float angle = Fan(i, count).Angle * (1 - up);
            if (MathF.Abs(angle) < 1e-4f)
            {
                DrawHandCard(i, bounds);
                continue;
            }

            DrawTurnedHandCard(i, bounds, angle);
        }

        DrawFlights(count);
    }

    /// <summary>Follows how long the pointer has rested on something with a tip.</summary>
    /// <param name="seconds">Time since the previous update.</param>
    private void FollowTip(float seconds)
    {
        TipText? now = _zoom is null && _dragged is null && _match.Phase != TurnPhase.Over ? TipAt(_pointer) : null;
        if (now != _tip)
        {
            _tip = now;
            _tipSeconds = 0;
        }
        else
        {
            _tipSeconds += seconds;
        }
    }

    /// <summary>The words of the tip for what is under a point: a counter beside a portrait or a phase's icon.</summary>
    /// <param name="point">The point in design pixels.</param>
    private TipText? TipAt(Point point)
    {
        CounterTips tips = _settings.Text.Tooltips;
        foreach (Side side in new[] { Side.Opponent, Side.Player })
        {
            foreach ((Rectangle area, TipText words) in CounterAreas(side, tips))
            {
                if (area.Contains(point))
                    return words;
            }
        }

        // The portrait inside its outer ring: the character's name and description.
        foreach (Side side in new[] { Side.Opponent, Side.Player })
        {
            var middle = new Vector2(ColumnX(), PortraitCentreY(side));
            if (Vector2.Distance(middle, point.ToVector2()) <= RingRadii(side).Outer
                && _sides[side].Character is { Description: { Length: > 0 } description } who)
            {
                return new TipText(who.Name, description);
            }
        }

        (float left, _) = PhaseStrip();
        int iconHeight = PhaseIconHeight();
        for (int i = 0; i < _settings.Text.Phases.Length; i++)
        {
            float width = PhaseWidth(i);
            var icon = new Rectangle((int)left, SplitY() - iconHeight / 2, (int)width, iconHeight);
            if (icon.Contains(point))
                return _settings.Text.Phases[i].Tooltip;

            left += width + (i < _settings.Text.Phases.Length - 1 ? PhaseSpacing() : 0);
        }

        return null;
    }

    /// <summary>
    /// Where a side's counters are, as the boxes that hold each curved band, with the tip for each: the mana band
    /// above the portrait, the life band below it, and the deck, discard and removed boxes at its left.
    /// </summary>
    /// <param name="side">The side.</param>
    /// <param name="tips">What each counter's tip says.</param>
    private List<(Rectangle Area, TipText Words)> CounterAreas(Side side, CounterTips tips)
    {
        BoardText text = _settings.Text;
        PlayerState state = _match[side];
        LifeBadge badge = Style.LifeBadge;
        ManaBadge manaBox = Style.ManaBadge;
        PortraitRing ring = Style.PortraitRing;
        float pictureRadius = RingRadii(side).Ring - ring.Width / 2f;
        float cx = ColumnX(), cy = PortraitCentreY(side);
        float manaThickness = _manaFont.CapHeightFraction * manaBox.TextSize + 2 * manaBox.VerticalPadding;
        float lifeThickness = _manaFont.CapHeightFraction * badge.TextSize + 2 * badge.VerticalPadding;
        // The ends of a band curve towards the middle: its box ends at the inner edge of its ends.
        float Inner(float halfLength) => MathF.Sqrt(MathF.Max(0, pictureRadius * pictureRadius - halfLength * halfLength));
        var areas = new List<(Rectangle, TipText)>();

        string mana = _match.Rules.CastingSpendsMana
            ? Template.Fill(text.Mana, ("value", state.Mana), ("well", state.ManaWell))
            : Template.Fill(text.ManaWell, ("value", state.ManaWell));
        float manaHalf = (_manaFont.Width(mana, manaBox.TextSize) + 2 * manaBox.Padding) / 2;
        areas.Add((Box(cx - manaHalf, cy - pictureRadius - manaThickness, cx + manaHalf, cy - Inner(manaHalf)),
            _match.Rules.CastingSpendsMana ? tips.Mana : tips.ManaWell));

        string life = Template.Fill(text.Life, ("value", Math.Max(0, state.Life)));
        float lifeHalf = (_manaFont.Width(life, badge.TextSize) + 2 * badge.Padding) / 2;
        areas.Add((Box(cx - lifeHalf, cy + Inner(lifeHalf), cx + lifeHalf, cy + pictureRadius + lifeThickness), tips.Life));

        PileBadges piles = Style.PileBadges;
        if (piles.Combined)
        {
            string[] words =
            [
                Template.Fill(text.Deck, ("value", state.Deck.Count)),
                Template.Fill(text.Discard, ("value", state.Discard.Count)),
                Template.Fill(text.Destroyed, ("value", 0)),
            ];
            float thickness = PileThickness(words);
            float length = _manaFont.CapHeightFraction * piles.TextSize + 2 * piles.VerticalPadding;
            float pitch = length + piles.BoxGap;
            TipText[] meanings = [tips.Deck, tips.Discard, tips.Destroyed];
            for (int row = -1; row <= 1; row++)
            {
                float down = row * pitch;
                float reach = MathF.Abs(down) + length / 2;
                areas.Add((Box(cx - pictureRadius - thickness, cy + down - length / 2, cx - Inner(reach), cy + down + length / 2),
                    meanings[row + 1]));
            }
        }

        return areas;
    }

    private static Rectangle Box(float left, float top, float right, float bottom) => new((int)MathF.Floor(left), (int)MathF.Floor(top),
        (int)MathF.Ceiling(right - left), (int)MathF.Ceiling(bottom - top));

    /// <summary>
    /// Draws the tip for what the pointer has rested on, in a box beside the pointer that stays inside the window. It is
    /// drawn in window pixels, not design pixels, with its size and every position on whole pixels, so the words are
    /// sharp at any window size.
    /// </summary>
    private void DrawTip()
    {
        TooltipStyle style = Style.Tooltip;
        if (_tip is null || _tipSeconds < style.DelaySeconds)
            return;

        float scale = Fit().Scale;
        float size = style.TextSize * scale;
        int padding = (int)MathF.Round(style.Padding * scale);
        float maxWidth = style.MaxWidth * scale;
        // The topic in bold, then the description on the next lines, wrapped no wider than the most allowed.
        var lines = new List<string>();
        string line = "";
        // The description starts with a capital, whatever the data says.
        string description = _tip.Text.Length > 0 ? char.ToUpperInvariant(_tip.Text[0]) + _tip.Text[1..] : _tip.Text;
        foreach (string word in description.Split(' '))
        {
            string tried = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && _manaFont.Width(tried, size) > maxWidth)
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = tried;
            }
        }

        lines.Add(line);
        int lineHeight = (int)MathF.Round(_manaFont.LineHeightFraction * size);
        int titleHeight = (int)MathF.Round(_font.LineHeightFraction * size);
        int width = (int)MathF.Ceiling(Math.Max(_font.Width(_tip.Title, size), lines.Max(row => _manaFont.Width(row, size)))) + 2 * padding;
        int height = titleHeight + lines.Count * lineHeight + 2 * padding;
        Viewport view = _device.Viewport;
        int gap = (int)MathF.Round(style.PointerGap * scale);
        int x = Math.Clamp(_pointerWindow.X + gap, 0, Math.Max(0, view.Width - width));
        int y = Math.Clamp(_pointerWindow.Y + gap, 0, Math.Max(0, view.Height - height));
        var box = new Rectangle(x, y, width, height);
        int radius = (int)MathF.Round(style.CornerRadius * scale);
        _rounded.Fill(_sprites, box, radius, style.Fill);
        _rounded.Outline(_sprites, box, radius, 1, style.Border);
        _font.DrawLeft(_sprites, _tip.Title, new Vector2(x + padding, y + padding), size, style.TextColor);
        for (int i = 0; i < lines.Count; i++)
            _manaFont.DrawLeft(_sprites, lines[i], new Vector2(x + padding, y + padding + titleHeight + i * lineHeight), size, style.TextColor);
    }

    /// <summary>
    /// Notices cards that joined the player's hand since the last update (cards drawn) and starts each flying from the
    /// portrait, and moves the cards already flying on.
    /// </summary>
    /// <param name="seconds">Time since the previous update.</param>
    private void FollowDraws(float seconds)
    {
        IReadOnlyList<CardDefinition> hand = _match[Side.Player].Hand;
        var counts = new Dictionary<string, int>();
        foreach (string id in _knownHand)
            counts[id] = counts.GetValueOrDefault(id) + 1;

        DrawFlightStyle style = Style.DrawFlight;
        int arrivals = _flights.Count;
        foreach (CardDefinition card in hand)
        {
            if (counts.GetValueOrDefault(card.Id) > 0)
            {
                counts[card.Id]--;
                continue;
            }

            // Cards drawn together start one after another.
            _flights.Add((card, -arrivals++ * style.StaggerSeconds));
        }

        _knownHand.Clear();
        _knownHand.AddRange(hand.Select(card => card.Id));
        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            (CardDefinition card, float age) = _flights[i];
            age += seconds;
            if (age >= style.Seconds || !hand.Any(held => held.Id == card.Id))
                _flights.RemoveAt(i);
            else
                _flights[i] = (card, age);
        }
    }

    /// <summary>Where in the hand each flying card will land: the last card of its kind not already taken by another flight.</summary>
    private HashSet<int> FlyingIndexes() => [.. FlightTargets().Select(flight => flight.Index)];

    private List<(int Index, float Age)> FlightTargets()
    {
        IReadOnlyList<CardDefinition> hand = _match[Side.Player].Hand;
        var taken = new HashSet<int>();
        var targets = new List<(int, float)>();
        foreach ((CardDefinition card, float age) in _flights)
        {
            for (int i = hand.Count - 1; i >= 0; i--)
            {
                if (hand[i].Id != card.Id || taken.Contains(i))
                    continue;

                taken.Add(i);
                targets.Add((i, age));
                break;
            }
        }

        return targets;
    }

    /// <summary>Draws the cards flying from the player's portrait to their places in the hand.</summary>
    /// <param name="count">The number of cards in the hand.</param>
    private void DrawFlights(int count)
    {
        DrawFlightStyle style = Style.DrawFlight;
        var from = new Vector2(ColumnX(), PortraitCentreY(Side.Player));
        foreach ((int index, float age) in FlightTargets())
        {
            if (age < 0)
                continue;

            float t = MathHelper.SmoothStep(0, 1, Math.Clamp(age / style.Seconds, 0, 1));
            Rectangle rest = HandBounds(index, count);
            Vector2 middle = Vector2.Lerp(from, rest.Center.ToVector2(), t);
            float grown = MathHelper.Lerp(style.StartScale, 1, t);
            var size = new Point((int)MathF.Round(rest.Width * grown), (int)MathF.Round(rest.Height * grown));
            var bounds = new Rectangle((int)MathF.Round(middle.X - size.X / 2f), (int)MathF.Round(middle.Y - size.Y / 2f),
                size.X, size.Y);
            // A flip about the card's upright axis, from its back to its face, slowing as it lands: the width shows as
            // the cosine of the flip, and a negative one is the back. A swing about its middle dies away, and it
            // foreshortens in height as if it also pitched.
            float flip = MathF.PI + MathF.PI * style.HalfTurns * (1 - (1 - t) * (1 - t));
            float swing = MathHelper.ToRadians(style.TumbleDegrees) * MathF.Sin(2 * MathF.PI * t) * (1 - t);
            float angle = Fan(index, count).Angle * t + swing;
            float across = MathF.Cos(flip);
            float down = 1 - style.TiltFraction * MathF.Sin(MathF.PI * t);
            DrawTurnedHandCard(index, bounds, angle, Math.Max(MathF.Abs(across), 0.02f), down, across < 0);
        }
    }

    /// <summary>Draws the shared back of a face-down card.</summary>
    /// <param name="bounds">Where the card is, in design pixels.</param>
    private void DrawCardBack(Rectangle bounds)
    {
        if (_cardBack is { } cardBack)
        {
            _sprites.Draw(cardBack, bounds, Color.White);
            return;
        }

        DrawFlightStyle style = Style.DrawFlight;
        int radius = Style.Corners.Card;
        _rounded.Fill(_sprites, bounds, radius, style.BackColor);
        _rounded.Outline(_sprites, bounds, radius, 1, style.BackEdge);
        int inset = Math.Max(2, bounds.Width / 16);
        var inner = new Rectangle(bounds.X + inset, bounds.Y + inset, bounds.Width - 2 * inset, bounds.Height - 2 * inset);
        _rounded.Outline(_sprites, inner, Math.Max(1, radius - inset / 2), 1, style.BackPattern);
    }

    /// <summary>
    /// Draws a card of the hand turned by an angle, with smooth edges: it is drawn turned at four times its size
    /// on screen onto a picture of its own, that is halved twice (each pixel of the result averages sixteen), and the
    /// result is put on the screen on whole pixels.
    /// </summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="bounds">Where the card is, before it is turned, in design pixels.</param>
    /// <param name="angle">The turn in radians, clockwise, about the card's centre.</param>
    /// <param name="across">How much of its width shows, from 0 to 1: a card flipping about its upright axis.</param>
    /// <param name="down">How much of its height shows, from 0 to 1.</param>
    /// <param name="back">True to draw the card's back instead of its face.</param>
    private void DrawTurnedHandCard(int index, Rectangle bounds, float angle, float across = 1, float down = 1, bool back = false)
    {
        const int Oversample = 4;
        (float scale, Vector2 offset) = Fit();
        // Room for the card at any angle: a square as wide as its diagonal.
        int side = (int)MathF.Ceiling(MathF.Sqrt(bounds.Width * bounds.Width + bounds.Height * bounds.Height) * scale) + 4;
        side += side % 2;
        if (_handPictures is null || _handPictures[2].Width != side)
        {
            if (_handPictures is not null)
            {
                foreach (RenderTarget2D old in _handPictures)
                    old.Dispose();
            }

            _handPictures =
            [
                new RenderTarget2D(_device, side * Oversample, side * Oversample),
                new RenderTarget2D(_device, side * Oversample / 2, side * Oversample / 2),
                new RenderTarget2D(_device, side, side),
            ];
        }

        // Where the card's centre is on the screen, and the picture's top left corner, on whole pixels.
        Vector2 centre = bounds.Center.ToVector2() * scale + offset;
        var corner = new Point((int)MathF.Round(centre.X - side / 2f), (int)MathF.Round(centre.Y - side / 2f));
        Vector2 within = (centre - corner.ToVector2()) * Oversample;
        float pixels = scale * Oversample;

        _sprites.End();
        _device.SetRenderTarget(_handPictures[0]);
        _device.Clear(Color.Transparent);
        Matrix turned = Matrix.CreateTranslation(-bounds.Center.X, -bounds.Center.Y, 0) * Matrix.CreateScale(across, down, 1)
            * Matrix.CreateRotationZ(angle)
            * Matrix.CreateScale(pixels, pixels, 1) * Matrix.CreateTranslation(within.X, within.Y, 0);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: turned);
        SetTextTransform(turned);
        if (back)
            DrawCardBack(bounds);
        else
            DrawHandCard(index, bounds);
        _sprites.End();

        // Halve twice, so every pixel of the small picture is the average of a block of the big one.
        for (int step = 1; step <= 2; step++)
        {
            _device.SetRenderTarget(_handPictures[step]);
            _device.Clear(Color.Transparent);
            _sprites.Begin(samplerState: SamplerState.LinearClamp);
            _sprites.Draw(_handPictures[step - 1], Vector2.Zero, null, Color.White, 0, Vector2.Zero, 0.5f,
                SpriteEffects.None, 0);
            _sprites.End();
        }

        _device.SetRenderTarget(null);
        SetTextTransform(BoardTransform());
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        _sprites.Draw(_handPictures[2], corner.ToVector2(), Color.White);
        _sprites.End();
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: BoardTransform());
    }

    /// <summary>Draws the card under the pointer last, so it lies over everything else on the board.</summary>
    private void DrawHovered()
    {
        int count = _match[Side.Player].Hand.Count;
        if (_hovered is not { } over || over >= count || over == _dragged)
            return;

        // The card grows to its exact size in screen pixels, from its bottom edge, and stays in the window.
        (float scale, Vector2 offset) = Fit();
        Rectangle design = HandBounds(over, count);
        float up = over < _raise.Count ? MathHelper.SmoothStep(0, 1, _raise[over]) : 0;
        Viewport view = _device.Viewport;
        int width = (int)MathF.Round(MathHelper.Lerp(HandCardWidth * scale, Layout.HandHoverWidth, up));
        int height = (int)MathF.Round(MathHelper.Lerp(HandCardHeight * scale, Layout.HandHoverHeight, up));
        float centre = design.Center.X * scale + offset.X;
        int x = (int)Math.Clamp(MathF.Round(centre - width / 2f), 0, Math.Max(0, view.Width - width));
        int bottom = (int)MathF.Round(design.Bottom * scale + offset.Y);
        DrawHandCard(over, new Rectangle(x, bottom - height, width, height), large: true);
    }

    /// <summary>Draws the card a right click enlarged, at its exact size in the middle of the window.</summary>
    private void DrawZoomed()
    {
        if (_zoom is not { } zoom)
            return;

        // Everything behind the card is darkened.
        Viewport view = _device.Viewport;
        _sprites.Draw(_pixel, new Rectangle(0, 0, view.Width, view.Height),
            _settings.Colors.Shadow * Layout.ZoomDimFraction);
        Rectangle bounds = ZoomBounds();
        Glow(bounds, Style.Corners.Card, _settings.Colors.ZoomGlow);
        // A card from the hand that cannot be cast has a black cost circle here too.
        int inHand = _match[Side.Player].Hand.ToList().IndexOf(zoom.Card);
        CardLook look = inHand >= 0 && !CanDrag(inHand) ? CardLook.Large | CardLook.CostBlocked : CardLook.Large;
        _cards.Draw(bounds, zoom.Card, zoom.Defense, _settings.Colors.Card.Face, look: look);
    }

    /// <summary>Draws one card of the player's hand.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="bounds">Where to draw it.</param>
    /// <param name="large">True for a card drawn with larger rules text, as a hovered one is.</param>
    private void DrawHandCard(int index, Rectangle bounds, bool large = false)
    {
        CardDefinition card = _match[Side.Player].Hand[index];
        bool playable = CanDrag(index);
        bool dragged = _dragged == index;
        CardColors colors = _settings.Colors.Card;
        if (playable && (dragged || _hovered == index || (index < _raise.Count && _raise[index] > 0)))
        {
            Color glow = card.Color is { } named && _frames.GlowColors.TryGetValue(named, out Color framed)
                ? framed
                : card.IsSpell ? colors.SpellAccent : colors.CreatureAccent;
            Glow(bounds, Style.Corners.Card, glow);
        }

        // A card in hand is never dimmed, whether or not it can be cast; only its glow says so.
        Color tint = Color.White;
        // The simpler card is for a card at rest; one raised or dragged shows everything.
        bool compact = Layout.CompactHand && !dragged && _hovered != index && !(index < _raise.Count && _raise[index] > 0);
        CardLook look = (compact ? CardLook.Compact : CardLook.Normal) | (playable ? CardLook.Normal : CardLook.CostBlocked)
            | (large ? CardLook.Large : CardLook.Normal);
        _cards.Draw(bounds, card, card.Defense, colors.Face, selected: dragged && playable, tint: tint, look: look);
    }

    /// <summary>
    /// Draws the dragged card as if it floats: lifted a little larger, bobbing and rocking, over its shadow.
    /// </summary>
    private void DrawDragged()
    {
        if (_dragged is not { } hand)
            return;

        FloatStyle style = Style.Float;
        var bounds = new Rectangle(_pointer - _grab, new Point(HandCardWidth, HandCardHeight));
        float lift = MathHelper.SmoothStep(0, 1, _afloat / Math.Max(style.LiftSeconds, 0.001f));
        float cycle = _afloat / Math.Max(style.PeriodSeconds, 0.001f) * MathHelper.TwoPi;
        float bob = MathF.Sin(cycle) * style.BobPixels * lift;
        // The slower rock drifts out of step with the bob.
        float tilt = MathHelper.ToRadians(MathF.Sin(cycle * 0.75f) * style.TiltDegrees * lift);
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
        // Text is made at the size the lifted card really is on screen.
        SetTextTransform(floating * BoardTransform());
        DrawHandCard(hand, bounds);
        _sprites.End();
        SetTextTransform(BoardTransform());
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: BoardTransform());
    }

    /// <summary>Draws a soft light spreading out from a rounded rectangle.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="radius">Its corner radius.</param>
    /// <param name="color">The glow colour, or the board's default glow.</param>
    private void Glow(Rectangle area, int radius, Color? color = null)
    {
        GlowStyle glow = Style.Glow;
        Color light = color ?? _settings.Colors.Glow;
        for (int i = 1; i <= glow.Size; i++)
        {
            Rectangle ring = area;
            ring.Inflate(i, i);
            float strength = glow.OpacityFraction * (1 - (i - 1f) / glow.Size);
            _rounded.Outline(_sprites, ring, radius + i, glow.LineWidth, light * strength);
        }
    }

    /// <summary>Draws the interrupts waiting on the stack, the newest on top, in the middle of the board.</summary>
    private void DrawStack()
    {
        IReadOnlyList<StackItem> stack = _match.Stack;
        if (stack.Count == 0)
            return;

        StackStyle style = Style.Stack;
        int middle = _settings.DesignWidth / 2;
        int left = middle - (style.CardWidth + style.Step * (stack.Count - 1)) / 2;
        int top = SplitY() - style.CardHeight / 2;
        for (int i = 0; i < stack.Count; i++)
        {
            var bounds = new Rectangle(left + i * style.Step, top, style.CardWidth, style.CardHeight);
            Glow(bounds, Style.Corners.Card);
            _cards.Draw(bounds, stack[i].Card, 0, _settings.Colors.Card.Face);
        }
    }

    /// <summary>True while the player may end the turn.</summary>
    private bool CanEndTurn => !_endingTurn && _match.Current == Side.Player && _match.Phase != TurnPhase.Over
        && _match.Stack.Count == 0 && _animation is null && _dragged is null;

    private bool CanAdvancePhase => !_endingTurn && CurrentPhaseIndex() is not null && _match.CanAdvancePlayerPhase
        && _animation is null && _dragged is null;

    private int? CurrentPhaseIndex()
    {
        var phases = PhaseNames();
        for (int i = 0; i < _autoPhase.Length; i++)
            if (phases[i].Phase == _match.Phase)
                return i;
        return null;
    }

    private void AdvancePlayerPhase()
    {
        _attack = null;
        _spell = null;
        _wait = TimeSpan.Zero;
        _match.AdvancePlayerPhase();
        if (_match.Current != Side.Player)
            _endingTurn = false;
    }

    /// <summary>True while the player may still cast a card.</summary>
    private bool HasMoves => PlayersMove
        && Enumerable.Range(0, _match[Side.Player].Hand.Count).Any(_match.CanCast);

    /// <summary>The arrow that flips the sort direction: just right of the sort name's button.</summary>
    /// <returns>Where the button is, in design pixels.</returns>
    private Rectangle DirectionBox()
    {
        HandSortButtonBox box = Layout.HandSortButton;
        Rectangle name = SortBox();
        return new Rectangle(name.Right + box.Gap, name.Top, box.Height, box.Height);
    }

    /// <summary>
    /// The button that shows the current sort, with its name left-justified, and sorts again. It starts where the
    /// widest name would, so it stays put as the name changes, and it ends just after the name it shows, which is
    /// where the arrow follows.
    /// </summary>
    /// <returns>Where the button is, in design pixels.</returns>
    private Rectangle SortBox()
    {
        HandSortButtonBox box = Layout.HandSortButton;
        float widest = box.Order.Max(name => _font.Width(_settings.Text.SortLabels[name], box.TextSize));
        // Where the arrow would end, just left of where the hand starts, with the widest name before it.
        int right = SlotBounds(Side.Player, 0).Left - box.OffsetX;
        int left = right - box.Height - box.Gap - ((int)MathF.Ceiling(widest) + 2 * box.Padding);
        int width = (int)MathF.Ceiling(_font.Width(_sortLabel, box.TextSize)) + 2 * box.Padding;
        return new Rectangle(left, Visible().Bottom - box.BottomMargin - box.Height, width, box.Height);
    }

    /// <summary>Sorts the hand by the next key; each click moves on, and after the last it starts again.</summary>
    private void SortHand() => ApplySort(_sortStep);

    /// <summary>
    /// Sorts the hand by one key first, the rest of the keys, in the file's order, settling ties, upwards or
    /// downwards as the triangle shows.
    /// </summary>
    /// <param name="step">Which key to sort by first.</param>
    private void ApplySort(int step)
    {
        string[] keys = Layout.HandSortButton.Order;
        int first = (step % keys.Length + keys.Length) % keys.Length;
        _sortKey = keys[first];
        _sortLabel = _settings.Text.SortLabels[keys[first]];
        _sortStep = (first + 1) % keys.Length;
        // Cards the key does not tell apart are put in order by name, then by the remaining keys.
        _match[Side.Player].SortHand(HandSort.Order(HandSort.Priority(keys, first), _sortDescending, _rarities));
        _hovered = null;
        _raise.Clear();
    }

    /// <summary>
    /// Makes the picture of the sort arrow, pointing up, large and with smooth edges, with smaller copies of itself
    /// so that it stays smooth when it is drawn small.
    /// </summary>
    /// <param name="device">The graphics device to make it on.</param>
    /// <returns>The picture, white, to be tinted when drawn.</returns>
    private static Texture2D MakeArrow(GraphicsDevice device)
    {
        const int width = 128, height = 102, samples = 8;
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // The share of the pixel inside the triangle, from a grid of points in it.
                int inside = 0;
                for (int sy = 0; sy < samples; sy++)
                {
                    for (int sx = 0; sx < samples; sx++)
                    {
                        float px = x + (sx + 0.5f) / samples;
                        float py = y + (sy + 0.5f) / samples;
                        // The triangle is as wide as the picture at its bottom and a point at its top.
                        if (MathF.Abs(px - width / 2f) <= width / 2f * py / height)
                            inside++;
                    }
                }

                float alpha = inside / (float)(samples * samples);
                pixels[y * width + x] = new Color(alpha, alpha, alpha, alpha);
            }
        }

        return GameData.CreateMipped(device, width, height, pixels);
    }

    /// <summary>Checks whether a point is inside the End Turn button.</summary>
    /// <param name="point">The point, in design pixels.</param>
    /// <returns>True if the point is inside the rectangle.</returns>
    private bool OverEndTurn(Point point) => EndTurnBox().Contains(point);

    private void DrawNextPhase()
    {
        Rectangle box = NextPhaseBox();
        EndTurnStyle style = Style.EndTurn;
        Color ink = CanAdvancePhase ? Color.White : new Color(96, 96, 96);
        _rounded.Outline(_sprites, box, style.CornerRadius, style.BorderWidth, ink);
        Text("NEXT PHASE", box.Center.ToVector2(), style.TextSize, ink, box.Width - 10);
    }

    /// <summary>Draws the sort direction arrow and the name of the sort.</summary>
    private void DrawSortButtons()
    {
        BoardColors colors = _settings.Colors;
        HandSortButtonBox box = Layout.HandSortButton;
        Rectangle space = DirectionBox();

        // An arrow pointing up for ascending, down for descending, with smooth edges.
        int across = box.TriangleSize;
        int tall = (int)MathF.Round(across * 0.8f);
        Vector2 middle = space.Center.ToVector2();
        var arrow = new Rectangle((int)MathF.Round(middle.X - across / 2f), (int)MathF.Round(middle.Y - tall / 2f), across, tall);
        _sprites.Draw(_arrowImage, arrow, null, colors.Text, 0, Vector2.Zero,
            _sortDescending ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);

        // The name starts at the button's left edge, next to the arrow.
        Rectangle name = SortBox();
        Text(_sortLabel, new Vector2(name.Left + box.Padding + _font.Width(_sortLabel, box.TextSize) / 2f, name.Center.Y),
            box.TextSize, colors.Text);
    }

    /// <summary>Draws End Turn with a light that travels around the border when the turn can end.</summary>
    private void DrawEndTurn()
    {
        BoardColors colors = _settings.Colors;
        EndTurnStyle style = Style.EndTurn;
        Rectangle box = EndTurnBox();
        bool canEnd = CanEndTurn;
        Color ink = canEnd
            ? (HasMoves ? new Color(192, 192, 192) : Color.White)
            : new Color(96, 96, 96);

        int radius = Math.Clamp(Math.Max(style.CornerRadius, style.BorderWidth), 0, Math.Min(box.Width, box.Height) / 2);
        if (canEnd)
            _rounded.Fill(_sprites, box, radius, colors.ButtonText);
        _rounded.Outline(_sprites, box, radius, style.BorderWidth, ink);
        Text(_settings.Text.EndTurn, box.Center.ToVector2(), style.TextSize,
            ink, box.Width - 2 * (style.BorderWidth + 4));

        if (!canEnd)
            return;

        const int segments = 18;
        const float secondsPerLap = 2.2f;
        float head = _clock / secondsPerLap;
        for (int i = 0; i < segments; i++)
        {
            float lap = head - i / 60f;
            Vector2 point = EndTurnBorderPoint(box, radius, style.BorderWidth, lap - MathF.Floor(lap));
            float fade = 1 - i / (float)segments;
            _sprites.Draw(_pixel, point, null, colors.Glow * fade, 0, new Vector2(.5f), style.OrbitThickness,
                SpriteEffects.None, 0);
        }
    }

    /// <summary>Finds a point along the centre of the rounded button's border, by fraction of the perimeter.</summary>
    private static Vector2 EndTurnBorderPoint(Rectangle box, int radius, int borderWidth, float lap)
    {
        float inset = borderWidth / 2f;
        float arcRadius = radius - inset;
        float across = box.Width - 2 * radius;
        float down = box.Height - 2 * radius;
        float arc = arcRadius * MathHelper.PiOver2;
        float half = across + down + 2 * arc;
        bool secondHalf = lap >= .5f;
        float distance = (2 * lap - (secondHalf ? 1 : 0)) * half;

        Vector2 point;
        if (distance < across)
            point = new Vector2(radius + distance, inset);
        else if ((distance -= across) < arc)
        {
            float angle = distance / arcRadius - MathHelper.PiOver2;
            point = new Vector2(box.Width - radius, radius) + arcRadius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }
        else if ((distance -= arc) < down)
            point = new Vector2(box.Width - inset, radius + distance);
        else
        {
            float angle = (distance - down) / arcRadius;
            point = new Vector2(box.Width - radius, box.Height - radius)
                + arcRadius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }

        return box.Location.ToVector2() + (secondHalf ? box.Size.ToVector2() - point : point);
    }

    /// <summary>Draws the end of game overlay and its button.</summary>
    /// <param name="winner">The side that won.</param>
    private void DrawResult(Side winner)
    {
        BoardColors colors = _settings.Colors;
        BoardText text = _settings.Text;
        var centre = new Vector2(_settings.DesignWidth / 2, DesignHeight / 2);

        ResultStyle result = Style.Result;
        Fill(Visible(),
            colors.Overlay * result.OverlayOpacityFraction);
        Text(winner == Side.Player ? text.Victory : text.Defeat, centre - new Vector2(0, result.TitleRise),
            result.TitleTextSize, colors.OverlayText);
        string loser = _sides[Match.Other(winner)].Character.Name;
        Text(Template.Fill(_match.LostByEmptyDeck ? text.OutOfCards : text.OutOfLife, ("loser", loser)),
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
        // The opponent's row is centred on its portrait. The player's row is the same distance under the line
        // dividing the two sides as the opponent's is above it.
        return new Rectangle(
            SlotsLeft() + slot * (Layout.SlotWidth + Layout.SlotGap),
            side == Side.Player ? PlayerSlotsTop() : OpponentSlotsTop(),
            Layout.SlotWidth, Layout.SlotHeight);
    }

    /// <summary>How wide the row of slots is.</summary>
    private int SlotsRowWidth() => BoardGeometry.SlotsRowWidth(Layout, _match.Rules.BoardSlots);

    /// <summary>The width of a card in hand: that of <c>handFullCount</c> cards and the gaps between them filling the row of slots.</summary>
    private int HandCardWidth => BoardGeometry.HandCardWidth(Layout, SlotsRowWidth());

    /// <summary>The height of a card in hand, in the proportions of a slot.</summary>
    private int HandCardHeight => BoardGeometry.HandCardHeight(Layout, HandCardWidth);

    /// <summary>The top of the opponent's slots: as far above the dividing line as the player's are below it.</summary>
    private int OpponentSlotsTop() => _opponentSlotsTop ??= 2 * SplitY() - PlayerSlotsTop() - Layout.SlotHeight;

    /// <summary>The top of the player's slots: as low as leaves the hand its clearance.</summary>
    private int PlayerSlotsTop() => _playerSlotsTop ??= BoardGeometry.PlayerSlotsTop(
        Layout.SlotHeight, Visible().Bottom - (int)MathF.Round(HandCardHeight * Layout.HandShownFraction), Layout.HandClearance);

    /// <summary>
    /// The left edge of the rows of slots: they are centred across the space between the portraits' column and
    /// the window's right side.
    /// </summary>
    /// <returns>The x position in design pixels.</returns>
    private int SlotsLeft() => _slotsLeft ??= ComputeSlotsLeft();

    private int ComputeSlotsLeft()
    {
        float portraitsRight = ColumnX() + _sides.Keys.Max(side => RingRadii(side).Outer);
        int slots = _match.Rules.BoardSlots;
        float row = slots * Layout.SlotWidth + (slots - 1) * Layout.SlotGap;
        return (int)MathF.Round(portraitsRight + (Visible().Right - portraitsRight - row) / 2f);
    }

    /// <summary>
    /// A card in the player's hand now: part of it showing at the window's lower edge, or on its way up.
    /// </summary>
    private Rectangle HandBounds(int index, int count)
    {
        Rectangle raised = RaisedBounds(index, count);
        // At rest a card of the fan sits lower the further it is from the middle; a raised card is level.
        int resting = Visible().Bottom - (int)MathF.Round(HandCardHeight * Layout.HandShownFraction)
            + (int)MathF.Round(Fan(index, count).Drop);
        float up = index < _raise.Count ? MathHelper.SmoothStep(0, 1, _raise[index]) : 0;
        raised.Y = (int)MathF.Round(MathHelper.Lerp(resting, raised.Y, up));

        // A card that rises also grows, from its bottom edge, and stays inside the window.
        float scale = Fit().Scale;
        if (up > 0)
        {
            Rectangle view = Visible();
            int width = (int)MathF.Round(MathHelper.Lerp(raised.Width, Layout.HandHoverWidth / scale, up));
            int height = (int)MathF.Round(MathHelper.Lerp(raised.Height, Layout.HandHoverHeight / scale, up));
            int x = Math.Clamp(raised.Center.X - width / 2, view.Left, Math.Max(view.Left, view.Right - width));
            raised = new Rectangle(x, raised.Bottom - height, width, height);
        }

        return raised;
    }

    /// <summary>Where a card in the player's hand is once fully raised.</summary>
    private Rectangle RaisedBounds(int index, int count) => RowBounds(index, count,
        Visible().Bottom - Layout.HandRaisedMargin - HandCardHeight,
        HandCardWidth, HandCardHeight);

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
        // Cards may overlap as far as what the hand is sorted by stays visible, and the row never grows past the slots.
        float step = BoardGeometry.HandStep(Layout, width, HandVisibleWidth(width), count, SlotsRowWidth());
        // The hand is centred under the slots, wherever they are.
        float middle = SlotsLeft() + SlotsRowWidth() / 2f;
        return new Rectangle(BoardGeometry.RowLeft(middle, width, step, index, count), y, width, height);
    }

    /// <summary>
    /// How much of the left of each card in hand must show for what the hand is sorted by to be seen on every card:
    /// the furthest right that any card's name, cost, type or stats reach, from its left edge, plus the padding.
    /// </summary>
    /// <param name="width">The width of a card in hand, in design pixels.</param>
    /// <returns>The distance, in design pixels, between one card's left edge and the next's.</returns>
    private float HandVisibleWidth(int width)
    {
        IReadOnlyList<CardDefinition> hand = _match[Side.Player].Hand;
        // Asked many times a frame, so the answer is kept for as long as the hand and the sort stay the same.
        if (_spreadKey == _sortKey && _spreadHand.Length == hand.Count && _spreadHandWidth == width && SameCards(hand))
            return _spread;

        _spreadHand = [.. hand];
        _spreadKey = _sortKey;
        _spreadHandWidth = width;
        return _spread = WorkOutHandVisibleWidth(hand, width);
    }

    /// <summary>Tells whether the hand holds the very cards the spread was last worked out for, in the same order.</summary>
    private bool SameCards(IReadOnlyList<CardDefinition> hand)
    {
        for (int i = 0; i < _spreadHand.Length; i++)
        {
            if (!ReferenceEquals(_spreadHand[i], hand[i]))
                return false;
        }

        return true;
    }

    private float WorkOutHandVisibleWidth(IReadOnlyList<CardDefinition> hand, int width)
    {
        // A sort that tells no card from another shows nothing, so the hand keeps its full fan.
        if (hand.All(card => HandSort.Compare(_sortKey, card, hand[0], _rarities) == 0))
            return width;

        float most = 0;
        foreach (CardDefinition card in hand)
        {
            if (!_visible.TryGetValue((card.Id, _sortKey), out float reach))
                _visible[(card.Id, _sortKey)] = reach = VisibleReach(card, width);

            most = Math.Max(most, reach);
        }

        return Math.Min(width, most + Layout.HandVisiblePadding);
    }

    /// <summary>How far right of a card's left edge the part the hand is sorted by reaches.</summary>
    /// <param name="card">The card.</param>
    /// <param name="width">The card's width in design pixels.</param>
    /// <returns>The distance in design pixels.</returns>
    private float VisibleReach(CardDefinition card, int width)
    {
        CardFrameSettings frame = _frames;
        float scale = width / frame.Width;
        float units = _sortKey switch
        {
            "Name" => frame.Name.X + Math.Min(_cardFont.Width(card.Name, frame.Name.Size),
                frame.Name.MaxWidth > 0 ? frame.Name.MaxWidth : float.MaxValue),
            "Cost" => frame.Cost.X + frame.Cost.Size,
            "Type" => frame.Type.X + Math.Min(_cardFont.Width(_cards.Text.KindText(card), frame.Type.Size),
                frame.Type.MaxWidth > 0 ? frame.Type.MaxWidth : float.MaxValue),
            "Attack" or "Defense" => frame.Stats.X + _cardFont.Width(
                Template.Fill(_settings.Text.Stats, ("attack", card.Attack)) + card.Defense, frame.Stats.Size) / 2,
            // The card's colour and rarity show along its whole edge, or nowhere, so only the margin is needed.
            _ => frame.Name.X
        };
        return units * scale;
    }

    /// <summary>
    /// Works out how the design-sized board sits in the window: as large as fits without stretching, centred.
    /// </summary>
    /// <returns>Window pixels per design pixel, and where the board's top left corner goes.</returns>
    private (float Scale, Vector2 Offset) Fit()
    {
        Viewport view = _device.Viewport;
        return BoardGeometry.Fit(view.Width, view.Height, _settings.DesignWidth, DesignHeight);
    }

    /// <summary>
    /// How tall the board is in the window now, in design pixels: taller than the design height in a window taller than
    /// 16:9, up to the greatest height in data. When it changes, the positions kept for the match are worked out again.
    /// </summary>
    private int DesignHeight
    {
        get
        {
            Viewport view = _device.Viewport;
            int height = BoardGeometry.DesignHeightFor(view.Width, view.Height, _settings.DesignWidth,
                _settings.DesignHeight, _settings.MaxDesignHeight);
            if (height != _designHeight)
            {
                ForgetLayout();
                _designHeight = height;
                BoardDiagnostics.Say($"board height {height} (least {_settings.DesignHeight}, greatest {_settings.MaxDesignHeight}) for a drawing area of {view.Width}x{view.Height}");
            }

            return _designHeight;
        }
    }

    /// <summary>The area in design pixels that is drawn on: the board, with the surround round it in a window of another shape.</summary>
    /// <returns>The board's area.</returns>
    private Rectangle Visible()
    {
        // The surround is drawn over, so the board is all there is to draw on.
        return new Rectangle(0, 0, _settings.DesignWidth, DesignHeight);
    }

    /// <summary>Converts a window position to design pixels.</summary>
    /// <param name="window">A position in the window.</param>
    /// <returns>The same position on the design-sized board.</returns>
    private Point ToDesign(Point window)
    {
        (float scale, Vector2 offset) = Fit();
        return BoardGeometry.ToDesign(window, scale, offset);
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

    // The textures other than the pixel belong to GameData.
    /// <inheritdoc/>
    public void Dispose()
    {
        if (_handPictures is not null)
        {
            foreach (RenderTarget2D picture in _handPictures)
                picture.Dispose();
        }

        _font.Dispose();
        _cardFont.Dispose();
        _manaFont.Dispose();
        _sprites.Dispose();
        _pixel.Dispose();
        _rounded.Dispose();
        _arrowImage.Dispose();
    }
}
