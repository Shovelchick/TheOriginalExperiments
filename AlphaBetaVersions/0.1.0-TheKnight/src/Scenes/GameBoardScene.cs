// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheKnight.Data;
using TheKnight.Rules;

namespace TheKnight.Scenes;

/// <summary>
/// The game board: the opponent on the top half and the player on the bottom. The rules live in
/// <see cref="Match"/>; this scene shows it, takes the player's clicks and paces the computer.
/// </summary>
internal sealed class GameBoardScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly BoardSettings _settings;
    private readonly UiFont _font;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private readonly Random _random;
    private readonly OpponentBehavior _behavior;
    private readonly Dictionary<Side, (CharacterData Character, Texture2D Portrait)> _sides = [];
    private Match _match;
    private int? _selected;
    private string? _notice;
    private AttackResult? _attack;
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
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);

        MatchSettings setup = data.Load<MatchSettings>("Match.json");
        foreach ((Side side, SideSettings who) in new[] { (Side.Player, setup.Player), (Side.Opponent, setup.Opponent) })
        {
            _sides[side] = (data.Load<CharacterData>(who.Character), data.LoadTexture(device, who.Portrait));
        }

        _behavior = data.LoadBehavior(setup.Opponent);
        _match = NewMatch();
    }

    /// <summary>The game being shown.</summary>
    internal Match Match => _match;

    /// <summary>Reads the rules and decks and starts a game with them.</summary>
    /// <returns>The new game.</returns>
    private Match NewMatch()
    {
        GameRules rules = _data.Load<GameRules>("Rules.json");
        MatchSettings setup = _data.Load<MatchSettings>("Match.json");
        return new Match(rules, _data.LoadDeck(setup.Player, rules),
            _data.LoadDeck(setup.Opponent, rules), _random);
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
        Point pointer = ToDesign(input.Pointer);
        if (_match.Phase == TurnPhase.Over)
        {
            if (input.Clicked && Layout.PlayAgainButton.Bounds.Contains(pointer))
            {
                _match = NewMatch();
                _selected = null;
                _notice = null;
                _attack = null;
                _wait = TimeSpan.Zero;
            }
        }
        else if (PlayersMove)
        {
            if (input.Clicked)
                Click(pointer);
        }
        else
        {
            Pace(elapsed);
        }

        return this;
    }

    /// <summary>Handles the player's click on the End Turn button, a card in hand or an empty slot.</summary>
    /// <param name="pointer">The click position in design pixels.</param>
    private void Click(Point pointer)
    {
        _attack = null;
        _notice = null;
        PlayerState player = _match[Side.Player];

        if (Layout.EndTurnButton.Bounds.Contains(pointer))
        {
            _selected = null;
            _wait = TimeSpan.Zero;
            _match.BeginBattle();
            return;
        }

        // Later cards overlap earlier ones, so look from the right.
        for (int i = player.Hand.Count - 1; i >= 0; i--)
        {
            if (!HandBounds(i, player.Hand.Count).Contains(pointer))
                continue;

            CardDefinition card = player.Hand[i];
            if (_match.CanCast(i))
            {
                _selected = _selected == i ? null : i;
            }
            else
            {
                _selected = null;
                _notice = card.Cost > player.Mana
                    ? Fill(_settings.Text.TooExpensive, ("card", card.Name), ("cost", card.Cost))
                    : _settings.Text.BoardFull;
            }

            return;
        }

        if (_selected is { } hand)
        {
            for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
            {
                if (SlotBounds(Side.Player, slot).Contains(pointer) && _match.Cast(hand, slot))
                    _selected = null;
            }
        }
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
        if (_match.Phase == TurnPhase.Battle)
        {
            _attack = _match.StepBattle();
        }
        else
        {
            _attack = null;
            if (SimpleOpponent.ChooseCast(_match, _behavior) is var (hand, slot))
                _match.Cast(hand, slot);
            else
                _match.BeginBattle();
        }
    }

    /// <inheritdoc/>
    public void Draw()
    {
        BoardColors colors = _settings.Colors;
        Viewport view = _device.Viewport;
        var transform = Matrix.CreateScale(
            (float)view.Width / _settings.DesignWidth, (float)view.Height / _settings.DesignHeight, 1);

        _device.Clear(colors.Background);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);

        int middle = _settings.DesignHeight / 2;
        Fill(new Rectangle(0, 0, _settings.DesignWidth, middle), colors.OpponentHalf);
        Fill(new Rectangle(0, middle, _settings.DesignWidth, middle), colors.PlayerHalf);
        int divider = Style.DividerThickness;
        Fill(new Rectangle(0, middle - divider / 2, _settings.DesignWidth, divider), colors.Divider);

        DrawSidePanel(Side.Opponent);
        DrawSidePanel(Side.Player);
        DrawSlots(Side.Opponent);
        DrawSlots(Side.Player);
        DrawOpponentHand();
        DrawHand();

        Text(Message(), new Vector2(_settings.DesignWidth / 2, Layout.MessageY), Style.MessageTextSize, colors.Text);
        if (PlayersMove)
            DrawButton(Layout.EndTurnButton.Bounds, _settings.Text.EndTurn);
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

        if (_match.Current == Side.Opponent)
            return Fill(text.OpponentTurn, ("opponent", _sides[Side.Opponent].Character.Name));
        if (_notice is not null)
            return _notice;
        return _selected is { } hand && PlayersMove
            ? Fill(text.ChooseSlot, ("card", _match[Side.Player].Hand[hand].Name))
            : text.YourTurn;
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
        for (int slot = 0; slot < _match.Rules.BoardSlots; slot++)
        {
            Rectangle bounds = SlotBounds(side, slot);
            if (_match[side].CardAt(slot) is { } card)
            {
                DrawCard(bounds, card, colors.Card);
            }
            else if (_attack is { BlockerDestroyed: true } && _attack.Attacker != side && _attack.Slot == slot)
            {
                // The card just destroyed stays in view while the attack is shown.
                DrawCard(bounds, _attack.Blocker!, colors.CardDimmed);
                Outline(bounds, colors.Hit, Style.Borders.Hit);
            }
            else
            {
                bool target = side == Side.Player && _selected is not null && PlayersMove;
                Outline(bounds, target ? colors.Selected : colors.Slot,
                    target ? Style.Borders.Target : Style.Borders.Slot);
            }

            if (_attack is { } attack && attack.Attacker == side && attack.Slot == slot)
                Outline(bounds, colors.Attacking, Style.Borders.Attacking);
        }
    }

    /// <summary>Draws the player's hand, dimming the cards that cannot be cast.</summary>
    private void DrawHand()
    {
        BoardColors colors = _settings.Colors;
        IReadOnlyList<CardDefinition> hand = _match[Side.Player].Hand;
        for (int i = 0; i < hand.Count; i++)
        {
            Rectangle bounds = HandBounds(i, hand.Count);
            bool dimmed = PlayersMove && !_match.CanCast(i);
            DrawCard(bounds, hand[i], dimmed ? colors.CardDimmed : colors.Card);
            if (_selected == i)
                Outline(bounds, colors.Selected, Style.Borders.Selected);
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
            Fill(bounds, _settings.Colors.CardBack);
            Outline(bounds, _settings.Colors.Card, Style.Borders.CardBack);
        }
    }

    /// <summary>Draws a card's face with its cost, name, attack and defense.</summary>
    /// <param name="bounds">Where to draw the card.</param>
    /// <param name="card">The card to draw.</param>
    /// <param name="face">The background colour.</param>
    private void DrawCard(Rectangle bounds, CardDefinition card, Color face)
    {
        BoardColors colors = _settings.Colors;
        Fill(bounds, face);
        Outline(bounds, colors.Divider, Style.Borders.Card);

        CardStyle style = Style.Card;
        int badge = (int)(bounds.Width * style.BadgeWidthFraction);
        int margin = style.BadgeMargin;
        Badge(new Rectangle(bounds.Left + margin, bounds.Top + margin, badge, badge), card.Cost, colors.Cost);
        Text(card.Name, bounds.Center.ToVector2(), style.NameTextSize, colors.CardText,
            bounds.Width - 2 * style.NameMargin);
        Badge(new Rectangle(bounds.Left + margin, bounds.Bottom - badge - margin, badge, badge),
            card.Attack, colors.Attack);
        Badge(new Rectangle(bounds.Right - badge - margin, bounds.Bottom - badge - margin, badge, badge),
            card.Defense, colors.Defense);

        void Badge(Rectangle area, int value, Color color)
        {
            Fill(area, color);
            Text($"{value}", area.Center.ToVector2(), area.Height * style.BadgeTextFraction, colors.BadgeText);
        }
    }

    /// <summary>Draws the end of game overlay and the Play Again button.</summary>
    /// <param name="winner">The side that won.</param>
    private void DrawResult(Side winner)
    {
        BoardColors colors = _settings.Colors;
        BoardText text = _settings.Text;
        var centre = new Vector2(_settings.DesignWidth / 2, _settings.DesignHeight / 2);

        ResultStyle result = Style.Result;
        Fill(new Rectangle(0, 0, _settings.DesignWidth, _settings.DesignHeight),
            colors.Overlay * result.OverlayOpacityFraction);
        Text(winner == Side.Player ? text.Victory : text.Defeat, centre - new Vector2(0, result.TitleRise),
            result.TitleTextSize, colors.OverlayText);
        string loser = _sides[Match.Other(winner)].Character.Name;
        Text(Fill(_match.LostByEmptyDeck ? text.OutOfCards : text.OutOfLife, ("loser", loser)),
            centre, result.ReasonTextSize, colors.OverlayText);
        DrawButton(Layout.PlayAgainButton.Bounds, text.PlayAgain);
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

    /// <summary>Converts a window position to design pixels.</summary>
    /// <param name="window">A position in the window.</param>
    /// <returns>The same position on the design-sized board.</returns>
    private Point ToDesign(Point window) => new(
        window.X * _settings.DesignWidth / _device.Viewport.Width,
        window.Y * _settings.DesignHeight / _device.Viewport.Height);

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
    }
}
