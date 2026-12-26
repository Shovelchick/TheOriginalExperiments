// 261206_code
// 261205_documentation

using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Audio;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>
/// The game board: the top half of the field is The Opponent and the bottom half is The Player (an even split, set in AppData). The rules live in
/// <see cref="Match"/>; this scene shows it with its animations, takes the player's drags and clicks, paces the
/// computer and moves on from one battle to the next.
/// </summary>
internal sealed partial class GameBoardScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly BoardSettings _settings;
    private readonly UiFont _font;
    private readonly UiFont _cardFont;
    private readonly UiFont _shardFont;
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
    private readonly PhaseIconAtlas? _phaseIcons;
    private readonly PlayerPreferences _preferences;
    private bool[] AutoAdvancePhase => _preferences.AutoAdvancePhase;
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
        _preferences = PlayerPreferences.Load(
            PlayerPreferences.PathIn(data.Load<GameSettings>("Game/Game.json").PreferencesFolder), Math.Max(0, _settings.Text.Phases.Length - 1));
        if (_settings.Style.Phases.IconAtlas is { } iconAtlas)
            _phaseIcons = PhaseIconAtlas.Load(device, data, iconAtlas, _settings.Text.Phases.Length);

        _font = new UiFont(device, data, _settings.Font);
        _cardFont = new UiFont(device, data, _settings.CardFont);
        _shardFont = new UiFont(device, data, _settings.ShardFont);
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

        _voices = data.Load<VoiceSettings>(VoicesFile).Validate(VoicesFile);
        _voicePlayer = new BabbleVoicePlayer(_voices,
            data.Load<PronunciationSettings>(PronunciationsFile).Build(PronunciationsFile));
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

        CheckVoices();
        ForgetSpeech();
        _behavior = _data.LoadBehavior(opponent);
        // Read once for both decks. Files are read again for every match, so edits to them show in the next one.
        CardSet library = _data.LoadSets();
        _match = new Match(rules, _data.LoadDeck(_setup.Player, rules, library), _data.LoadDeck(opponent, rules, library),
            _random, stepPlayerPhases: true);
        // Each side starts with the circles of its portrait's colours lit.
        foreach (Side side in Match.BothSides)
            _match[side].LitShardColors.UnionWith(_sides[side].Character.Colors ?? []);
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

    /// <summary>True while the player may put a card from their hand into their Shardwell.</summary>
    private bool PlayersShardMove => _match.Current == Side.Player && _match.Phase == TurnPhase.Shard;

    /// <summary>True when a point is over the player's portrait and its rings, where a card is dropped to go into the Shardwell.</summary>
    /// <param name="point">The point in design pixels.</param>
    private bool OverPlayerPortrait(Point point) => OverPortrait(Side.Player, point);

    /// <summary>True when a point is over a side's portrait and its rings.</summary>
    /// <param name="side">The side.</param>
    /// <param name="point">The point in design pixels.</param>
    private bool OverPortrait(Side side, Point point)
    {
        (_, float outer) = RingRadii(side);
        return Vector2.Distance(point.ToVector2(), new Vector2(ColumnX(), PortraitCentreY(side))) <= outer;
    }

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

        // A click on a portrait whose character has a voice makes it speak, and does nothing else.
        if (_zoom is null && _dragged is null && input.Clicked && SpeakIfPortraitClicked())
            input = input with { Clicked = false };

        FollowSpeech((float)elapsed.TotalSeconds);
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
                else if (CanAdvancePhase && CurrentPhaseIndex() is int phase && AutoAdvancePhase[phase] && !HasMoves)
                {
                    _wait += elapsed;
                    if (_wait >= TimeSpan.FromSeconds(.24))
                        AdvancePlayerPhase();
                }
            }
        }

        return this;
    }

    /// <remarks>The textures other than the pixel belong to <see cref="GameData"/>, which disposes of them.</remarks>
    /// <inheritdoc/>
    public void Dispose()
    {
        if (_handPictures is not null)
        {
            foreach (RenderTarget2D picture in _handPictures)
                picture.Dispose();
        }

        _voicePlayer.Dispose();
        _font.Dispose();
        _cardFont.Dispose();
        _shardFont.Dispose();
        _sprites.Dispose();
        _pixel.Dispose();
        _rounded.Dispose();
        _arrowImage.Dispose();
    }
}
