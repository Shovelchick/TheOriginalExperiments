// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Drawing the player's hand: cards at rest, raised, dragged, flying in from the deck and turned.</summary>
internal sealed partial class GameBoardScene
{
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

    /// <summary>Finds where each flying card will land in the hand, with how long it has flown.</summary>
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
}
