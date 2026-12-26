// 261205_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheLight.Data;
using TheLight.Rules;

namespace TheLight.Scenes;

/// <summary>
/// The Collection: every card of a set, a page at a time. The player picks the set, turns the pages, clicks a card to
/// see it enlarged, and goes back to the title.
/// </summary>
internal sealed class CollectionScene : IScene
{
    // Cards are laid out in the frame's own proportions.
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _back;
    private readonly CollectionSettings _settings;
    private readonly BoardSettings _board;
    private readonly List<SetFile> _sets;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private readonly RoundedShapes _rounded;
    private readonly UiFont _font;
    private readonly UiFont _cardFont;
    private readonly CardRenderer _cards;
    private int _set;
    private int _page;
    private CardDefinition? _zoomed;
    private Point _pointer;

    /// <summary>Loads the collection.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="back">Makes the screen that Back leads to.</param>
    /// <exception cref="InvalidDataException">There is no set to show.</exception>
    public CollectionScene(GraphicsDevice device, GameData data, Func<IScene> back)
    {
        _device = device;
        _back = back;
        _settings = data.Load<CollectionSettings>("Game/Collection/Collection.json");
        _board = data.Load<BoardSettings>("GameBoard/GameBoard.json").Validate("GameBoard/GameBoard.json");
        // The library checks every card; each set is then shown alphabetically by card name.
        _ = data.LoadSets();
        _sets = [.. data.LoadSetFiles().Where(set => set.Cards.Length > 0)
            .Select(set => set with { Cards = [.. set.Cards.OrderBy(card => card.Name, StringComparer.OrdinalIgnoreCase)] })];
        if (_sets.Count == 0)
            throw new InvalidDataException("There is no set with cards to show in the Collection.");

        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        _rounded = new RoundedShapes(device);
        _font = new UiFont(device, data, _settings.Font);
        _cardFont = new UiFont(device, data, _board.CardFont);
        _cards = new CardRenderer(device, data, _board, data.Load<CardFrameSettings>(_board.CardFrames), _sprites, _pixel,
            _rounded, _cardFont, data.LoadSetIcons(), data.LoadCardArt(), data.LoadRarities());
    }

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public bool FreeWindow => true;

    /// <summary>The quit key closes an enlarged card first, then leaves the Collection.</summary>
    public bool ClosesOnQuit => true;

    private SetFile Set => _sets[_set];

    private int PerPage => Math.Max(1, _settings.Columns * Math.Max(1, _settings.Rows));

    private int Pages => Math.Max(1, (Set.Cards.Length + PerPage - 1) / PerPage);

    /// <summary>Where each control and card goes in the current window.</summary>
    private (Rectangle Back, Rectangle PreviousSet, Rectangle NextSet, Rectangle PreviousPage, Rectangle NextPage,
        Rectangle[] Cards, int HeaderMiddle, int FooterMiddle, int TextSize) Arrange()
    {
        Viewport view = _device.Viewport;
        // Sizes follow the smaller of the window's height and its width as a 16:9 window's height, so a very wide or very
        // tall window does not stretch the bars.
        float unit = Math.Min(view.Height, view.Width * 9f / 16f);
        int margin = (int)(unit * 0.025f);
        int bar = (int)(unit * 0.075f);
        int textSize = (int)(bar * 0.5f);
        int buttonWidth = (int)(view.Width * 0.15f);
        Rectangle Button(int x, int y) => new(x, y, buttonWidth, bar);

        int headerY = margin;
        int footerY = view.Height - margin - bar;
        Rectangle back = Button(margin, headerY);
        Rectangle previousSet = Button(view.Width / 2 - buttonWidth - (int)(view.Width * 0.14f), headerY);
        Rectangle nextSet = Button(view.Width / 2 + (int)(view.Width * 0.14f), headerY);
        Rectangle previousPage = Button(view.Width / 2 - buttonWidth - (int)(view.Width * 0.14f), footerY);
        Rectangle nextPage = Button(view.Width / 2 + (int)(view.Width * 0.14f), footerY);

        // The cards fill the space between the bars, as large as fits.
        int top = headerY + bar + margin;
        int bottom = footerY - margin;
        int gap = (int)(unit * 0.02f);
        int columns = Math.Max(1, _settings.Columns), rows = Math.Max(1, _settings.Rows);
        float height = Math.Min((bottom - top - gap * (rows - 1)) / (float)rows,
            (view.Width - 2 * margin - gap * (columns - 1)) / (float)columns / _settings.CardAspect);
        int cardHeight = (int)height, cardWidth = (int)(height * _settings.CardAspect);
        int left = (view.Width - (cardWidth * columns + gap * (columns - 1))) / 2;
        int gridTop = top + (bottom - top - (cardHeight * rows + gap * (rows - 1))) / 2;
        Rectangle[] cards = new Rectangle[columns * rows];
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i] = new Rectangle(left + i % columns * (cardWidth + gap), gridTop + i / columns * (cardHeight + gap),
                cardWidth, cardHeight);
        }

        return (back, previousSet, nextSet, previousPage, nextPage, cards, headerY + bar / 2, footerY + bar / 2, textSize);
    }

    private Rectangle ZoomBounds()
    {
        Viewport view = _device.Viewport;
        int height = (int)(view.Height * _settings.ZoomHeightFraction);
        int width = (int)(height * _settings.CardAspect);
        return new Rectangle((view.Width - width) / 2, (view.Height - height) / 2, width, height);
    }

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _pointer = input.Pointer;
        if (input.QuitPressed)
        {
            if (_zoomed is not null)
            {
                _zoomed = null;
                return this;
            }

            return _back();
        }

        if (!input.Clicked)
            return this;

        if (_zoomed is not null)
        {
            _zoomed = null;
            return this;
        }

        var layout = Arrange();
        if (layout.Back.Contains(input.Pointer))
            return _back();

        if (layout.PreviousSet.Contains(input.Pointer))
            ChangeSet(-1);
        else if (layout.NextSet.Contains(input.Pointer))
            ChangeSet(1);
        else if (layout.PreviousPage.Contains(input.Pointer))
            _page = Math.Max(0, _page - 1);
        else if (layout.NextPage.Contains(input.Pointer))
            _page = Math.Min(Pages - 1, _page + 1);
        else
        {
            for (int i = 0; i < layout.Cards.Length; i++)
            {
                int index = _page * PerPage + i;
                if (index < Set.Cards.Length && layout.Cards[i].Contains(input.Pointer))
                    _zoomed = Set.Cards[index];
            }
        }

        return this;
    }

    // The sets go round: after the last comes the first.
    private void ChangeSet(int step)
    {
        _set = (_set + step + _sets.Count) % _sets.Count;
        _page = 0;
    }

    /// <inheritdoc/>
    public void Draw()
    {
        var layout = Arrange();
        Viewport view = _device.Viewport;
        _font.SetTransform(Matrix.Identity);
        _cardFont.SetTransform(Matrix.Identity);
        _rounded.SetTransform(Matrix.Identity);
        _device.Clear(_settings.BackgroundColor);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);

        DrawButton(layout.Back, _settings.Text.Back, layout.TextSize);
        DrawButton(layout.PreviousSet, _settings.Text.PreviousSet, layout.TextSize);
        DrawButton(layout.NextSet, _settings.Text.NextSet, layout.TextSize);
        DrawButton(layout.PreviousPage, _settings.Text.PreviousPage, layout.TextSize, enabled: _page > 0);
        DrawButton(layout.NextPage, _settings.Text.NextPage, layout.TextSize, enabled: _page < Pages - 1);
        _font.DrawMiddle(_sprites, Set.Name, new Vector2(view.Width / 2f, layout.HeaderMiddle), layout.TextSize * 1.4f,
            _settings.TextColor, layout.PreviousSet.Width * 1.2f);
        _font.DrawMiddle(_sprites, $"Page {_page + 1} of {Pages} - {Set.Cards.Length} cards",
            new Vector2(view.Width / 2f, layout.FooterMiddle), layout.TextSize, _settings.TextColor, layout.PreviousSet.Width * 1.2f);

        for (int i = 0; i < layout.Cards.Length; i++)
        {
            int index = _page * PerPage + i;
            if (index >= Set.Cards.Length)
                break;

            CardDefinition card = Set.Cards[index];
            _cards.Draw(layout.Cards[i], card, card.Defense, _board.Colors.Card.Face);
            if (_zoomed is null && layout.Cards[i].Contains(_pointer))
                Outline(layout.Cards[i], 3, _settings.ButtonColor);
        }

        if (_zoomed is not null)
        {
            _sprites.Draw(_pixel, view.Bounds, _board.Colors.Overlay);
            _cards.Draw(ZoomBounds(), _zoomed, _zoomed.Defense, _board.Colors.Card.Face, look: CardLook.Large);
        }

        _sprites.End();
    }

    private void DrawButton(Rectangle area, string text, int size, bool enabled = true)
    {
        Color fill = enabled ? _settings.ButtonColor : Color.Lerp(_settings.ButtonColor, _settings.BackgroundColor, 0.75f);
        _sprites.Draw(_pixel, area, fill);
        _font.DrawMiddle(_sprites, text, area.Center.ToVector2(), size, _settings.ButtonTextColor, area.Width * 0.9f);
    }

    private void Outline(Rectangle area, int width, Color color)
    {
        _sprites.Draw(_pixel, new Rectangle(area.X - width, area.Y - width, area.Width + 2 * width, width), color);
        _sprites.Draw(_pixel, new Rectangle(area.X - width, area.Bottom, area.Width + 2 * width, width), color);
        _sprites.Draw(_pixel, new Rectangle(area.X - width, area.Y, width, area.Height), color);
        _sprites.Draw(_pixel, new Rectangle(area.Right, area.Y, width, area.Height), color);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _sprites.Dispose();
        _pixel.Dispose();
        _rounded.Dispose();
        _font.Dispose();
        _cardFont.Dispose();
    }
}
