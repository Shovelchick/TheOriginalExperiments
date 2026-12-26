// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Drawing each side's portrait, name and counters, and the colour circles beside the player's.</summary>
internal sealed partial class GameBoardScene
{
    /// <summary>The sides, in the order the opponent's, which is at the top of the board, comes first.</summary>
    private static readonly Side[] SidesTopFirst = [Side.Opponent, Side.Player];

    /// <summary>Draws one side's portrait and the name under it, with its life, shards and pile counts in circles on the ring.</summary>
    /// <param name="side">The side to draw.</param>
    private void DrawSidePanel(Side side)
    {
        BoardColors colors = _settings.Colors;
        PlayerState state = _match[side];
        (CharacterData character, Texture2D portrait) = _sides[side];
        (float ringRadius, float outerRadius) = RingRadii(side);
        // The shards band's and the life band's inner edge sits on the picture's edge, where the coloured ring starts.
        float pictureRadius = ringRadius - Style.PortraitRing.Width / 2f;
        int size = PortraitSize(side);
        // The portraits sit in the window's corners, the same space from each edge to the farthest of the
        // rings and badges: the left side, and the top for the opponent or the bottom for the player.
        var frame = new Rectangle((int)MathF.Round(ColumnX() - size / 2f), (int)MathF.Round(PortraitCentreY(side) - size / 2f),
            size, size);
        Vector2 centre = frame.Center.ToVector2();

        DrawPortrait(side, character, portrait, frame);
        DrawLifeBand(side, state, centre, pictureRadius);
        float shardWidth = DrawShardsBand(state, centre, pictureRadius);
        if (side == Side.Player)
            DrawShardColorCircles(centre, pictureRadius, state, shardWidth);

        DrawPileCounters(state, centre, ringRadius, pictureRadius);

        bool hit = _attack is ({ Blocker: null } or { ExcessDamage: > 0 }) && _attack.Attacker != side;
        if (hit)
            Outline(frame, colors.Hit, Style.Borders.Hit);

        DrawName(side, character, centre, pictureRadius, outerRadius);
    }

    /// <summary>Draws a portrait with the coloured rings round its round picture.</summary>
    /// <param name="side">The side the portrait is on.</param>
    /// <param name="character">The character shown, whose colours fill the ring.</param>
    /// <param name="portrait">The portrait image.</param>
    /// <param name="frame">The square the portrait is fitted into.</param>
    private void DrawPortrait(Side side, CharacterData character, Texture2D portrait, Rectangle frame)
    {
        PortraitRing ring = Style.PortraitRing;
        float scale = (float)frame.Width / Math.Max(portrait.Width, portrait.Height);
        int art = (int)MathF.Round(ArtWidth(portrait) * scale);
        var picture = new Point((int)(portrait.Width * scale), (int)(portrait.Height * scale));
        _sprites.Draw(portrait, new Rectangle(frame.Center - new Point(picture.X / 2, picture.Y / 2), picture),
            Color.White);
        Color[] ringColors = [.. (character.Colors ?? []).Select(name => RingColor(name, "portraitRing.colors"))];
        // The rings hug the round picture, which does not always reach the image's edges.
        var around = new Rectangle(frame.Center.X - art / 2, frame.Center.Y - art / 2, art, art);
        bool active = _match.Current == side && _match.Phase != TurnPhase.Over;
        float glowTurn = _clock / Math.Max(ring.GlowRotationSeconds, 0.001f);
        _rounded.ColorRing(_sprites, around, ring.Width, ring.OuterWidth, ring.OuterColor, ringColors,
            ring.BlendFraction, active ? ring.GlowWidth : 0, active ? ring.GlowOpacityFraction : 0, glowTurn);
    }

    /// <summary>
    /// Draws the life band at the bottom of the ring: its inner edge on the picture's edge, curving with it, as long
    /// as its number plus padding, with the amount just gained or lost beside it.
    /// </summary>
    /// <param name="side">The side the band is on.</param>
    /// <param name="state">The side's state.</param>
    /// <param name="centre">The portrait's centre.</param>
    /// <param name="pictureRadius">The radius of the round picture.</param>
    private void DrawLifeBand(Side side, PlayerState state, Vector2 centre, float pictureRadius)
    {
        LifeBadge badge = Style.LifeBadge;
        LifeChangeStyle change = Style.LifeChange;
        string life = LifeText(state);
        float lifeWidth = _shardFont.Width(life, badge.TextSize) + 2 * badge.Padding;
        float thickness = LifeBandThickness();
        (int Change, bool Flashing, float Opacity)? shown = _lifeChanges.Now(side, _clock);
        Color lifeFill = shown is { Flashing: true } flash
            ? (flash.Change < 0 ? change.LossColor : change.GainColor)
            : badge.Fill;
        _rounded.ArcBand(_sprites, centre, pictureRadius, thickness, lifeWidth,
            badge.CornerRadius, badge.BorderWidth, lifeFill, badge.Border, BandSide.Bottom);
        float lifeMidline = MidlineAcross(pictureRadius, thickness, badge.BorderWidth, _shardFont.Width(life, badge.TextSize));
        _shardFont.DrawInked(_sprites, life, centre + new Vector2(0, lifeMidline), badge.TextSize, badge.TextColor);
        // The amount gained or lost, outside the band at its right.
        if (shown is { } now)
        {
            BoardText text = _settings.Text;
            string amount = Template.Fill(now.Change < 0 ? text.LifeLoss : text.LifeGain, ("amount", Math.Abs(now.Change)));
            float amountWidth = _shardFont.Width(amount, change.TextSize);
            _shardFont.DrawMiddle(_sprites, amount,
                centre + new Vector2(lifeWidth / 2 + change.Gap + amountWidth / 2, lifeMidline),
                change.TextSize, (now.Change < 0 ? change.LossColor : change.GainColor) * now.Opacity);
        }
    }

    /// <summary>
    /// Draws the shards band, the life band's twin at the top of the ring, curving with it, as long as its text plus a
    /// little padding at each end.
    /// </summary>
    /// <param name="state">The side's state.</param>
    /// <param name="centre">The portrait's centre.</param>
    /// <param name="pictureRadius">The radius of the round picture.</param>
    /// <returns>The band's length, straight across.</returns>
    private float DrawShardsBand(PlayerState state, Vector2 centre, float pictureRadius)
    {
        LifeBadge badge = Style.LifeBadge;
        ShardBadge shardBox = Style.ShardBadge;
        string shards = ShardsText(state);
        float shardWidth = _shardFont.Width(shards, shardBox.TextSize) + 2 * shardBox.Padding;
        float thickness = ShardBandThickness();
        _rounded.ArcBand(_sprites, centre, pictureRadius, thickness, shardWidth,
            shardBox.CornerRadius, badge.BorderWidth, badge.Fill, badge.Border);
        float midline = MidlineAcross(pictureRadius, thickness, badge.BorderWidth, _shardFont.Width(shards, shardBox.TextSize));
        _shardFont.DrawInked(_sprites, shards, centre - new Vector2(0, midline), shardBox.TextSize, badge.TextColor);
        return shardWidth;
    }

    /// <summary>Draws the deck, discard and destroyed counts, as boxes or as circles on the ring.</summary>
    /// <param name="state">The side's state.</param>
    /// <param name="centre">The portrait's centre.</param>
    /// <param name="ringRadius">The radius of the coloured ring's middle line.</param>
    /// <param name="pictureRadius">The radius of the round picture.</param>
    private void DrawPileCounters(PlayerState state, Vector2 centre, float ringRadius, float pictureRadius)
    {
        LifeBadge badge = Style.LifeBadge;
        PileBadges piles = Style.PileBadges;
        string[] counts = PileTexts(state);
        if (piles.Combined)
        {
            // Three boxes at the left of the ring, one for each number, each like the shards and life bands: its
            // inner edge on the picture's edge, curving with it, hugging its number, with the number straight and
            // centred on the band's middle line. The discards are at the left of the ring, the deck above them
            // and the destroyed cards below, a box gap apart.
            float pileThickness = PileThickness(counts);
            float boxLength = PileBoxLength();
            float pitch = PileBoxPitch();
            for (int index = 0; index < counts.Length; index++)
            {
                float down = PileRow(index) * pitch;
                _rounded.ArcBand(_sprites, centre, pictureRadius, pileThickness, boxLength,
                    piles.CornerRadius, badge.BorderWidth, badge.Fill, badge.Border, BandSide.Left, down);
                float across = MidlineAcross(pictureRadius, pileThickness, badge.BorderWidth, 0, down);
                _shardFont.DrawMiddle(_sprites, counts[index], centre + new Vector2(-across, down),
                    piles.TextSize, badge.TextColor, pileThickness - 2 * badge.BorderWidth);
            }

            return;
        }

        // The pile badges sit on the ring's middle line: the discards at the set angle, the deck a step
        // towards the life badge and the destroyed cards a step the other way.
        float pileRadius = badge.Radius * piles.SizeFraction;
        // The straight distance between neighbouring centres is two radii and the space between.
        float step = 2 * MathF.Asin(Math.Min(1, (2 * pileRadius + piles.Gap) / (2 * ringRadius)));
        float middle = MathHelper.ToRadians(piles.MiddleDegrees);
        for (int index = 0; index < counts.Length; index++)
        {
            float angle = middle + PileRow(index) * step;
            var at = new Vector2(centre.X - MathF.Sin(angle) * ringRadius, centre.Y + MathF.Cos(angle) * ringRadius);
            var area = new Rectangle((int)MathF.Round(at.X - pileRadius), (int)MathF.Round(at.Y - pileRadius),
                (int)MathF.Round(2 * pileRadius), (int)MathF.Round(2 * pileRadius));
            _rounded.Fill(_sprites, area, area.Width / 2, badge.Fill);
            _rounded.Outline(_sprites, area, area.Width / 2, badge.BorderWidth, badge.Border);
            _font.DrawMiddle(_sprites, counts[index], area.Center.ToVector2(), badge.TextSize * piles.SizeFraction,
                badge.TextColor, area.Width * 0.8f);
        }
    }

    /// <summary>Draws a side's name, and the player's title under it.</summary>
    /// <param name="side">The side the name is for.</param>
    /// <param name="character">The character, with the name and title.</param>
    /// <param name="centre">The portrait's centre.</param>
    /// <param name="pictureRadius">The radius of the round picture.</param>
    /// <param name="outerRadius">The radius of the outer ring's outer edge.</param>
    private void DrawName(Side side, CharacterData character, Vector2 centre, float pictureRadius, float outerRadius)
    {
        BoardColors colors = _settings.Colors;
        PanelStyle panel = Style.Panel;
        // A name counts as the height of its capital letters, so the spaces above and below it match.
        float capHeight = _font.CapHeightFraction * panel.NameTextSize;
        bool top = side == Side.Opponent;
        // The shards band reaches above the ring at the top and the life band below it. The opponent's name sits
        // above the band and the player's below the life band, so each name is on the side nearer the window's edge.
        float above = Math.Max(outerRadius, pictureRadius + ShardBandThickness());
        float below = Math.Max(outerRadius, pictureRadius + LifeBandThickness());
        float nameY = top
            ? centre.Y - above - panel.GapBelowPortrait - capHeight / 2f
            : centre.Y + below + panel.GapBelowPortrait + capHeight / 2f;
        _font.DrawMiddle(_sprites, character.Name, new Vector2(centre.X, nameY), panel.NameTextSize, colors.Text,
            Layout.SidePanelWidth);

        // The player's title, if it has one, goes under the name in a smaller size.
        if (!top && !string.IsNullOrWhiteSpace(character.Title))
        {
            float titleSize = panel.NameTextSize * panel.TitleScale;
            float titleY = nameY + capHeight / 2f + panel.TitleGap + _shardFont.CapHeightFraction * titleSize / 2f;
            // In the regular-weight font, so the title is not bold like the name.
            _shardFont.DrawMiddle(_sprites, character.Title, new Vector2(centre.X, titleY), titleSize, colors.Text,
                Layout.SidePanelWidth);
        }
    }

    /// <summary>The words in a side's life band.</summary>
    /// <param name="state">The side's state.</param>
    private string LifeText(PlayerState state) =>
        Template.Fill(_settings.Text.Life, ("value", Math.Max(0, state.Life)));

    /// <summary>The words in a side's shards band: shards left and the Shardwell, or the Shardwell alone.</summary>
    /// <param name="state">The side's state.</param>
    private string ShardsText(PlayerState state) => _match.Rules.CastingSpendsShards
        ? Template.Fill(_settings.Text.Shards, ("value", state.Shards), ("well", state.ShardWell))
        : Template.Fill(_settings.Text.ShardWell, ("value", state.ShardWell));

    /// <summary>The words in the deck, discard and destroyed counters, in that order.</summary>
    /// <param name="state">The side's state.</param>
    private string[] PileTexts(PlayerState state)
    {
        BoardText text = _settings.Text;
        // Destroyed cards are a future mechanic, so none are counted yet.
        return
        [
            Template.Fill(text.Deck, ("value", state.Deck.Count)),
            Template.Fill(text.Discard, ("value", state.Discard.Count)),
            Template.Fill(text.Destroyed, ("value", 0)),
        ];
    }

    /// <summary>Which row a pile counter is on, counted from the discards, which are on row 0: the deck is above, the destroyed below.</summary>
    /// <param name="index">The counter's position in <see cref="PileTexts"/>.</param>
    private static int PileRow(int index) => index - 1;

    /// <summary>The length along the ring of each box in the column of pile counters.</summary>
    private float PileBoxLength() =>
        _shardFont.CapHeightFraction * Style.PileBadges.TextSize + 2 * Style.PileBadges.VerticalPadding;

    /// <summary>The distance between the middles of neighbouring pile counter boxes.</summary>
    private float PileBoxPitch() => PileBoxLength() + Style.PileBadges.BoxGap;

    /// <summary>Finds the colour that names a ring colour, as the board's data lists them.</summary>
    /// <param name="name">The colour's name.</param>
    /// <param name="setting">The setting that uses the name, for the error message.</param>
    /// <returns>The colour.</returns>
    /// <exception cref="InvalidDataException">The data has no colour of that name.</exception>
    private Color RingColor(string name, string setting) =>
        Style.PortraitRing.Colors.TryGetValue(name, out Color color)
            ? color
            : throw new InvalidDataException($"GameBoard/GameBoard.json portraitRing.colors has no color for \"{name}\" ({setting}).");

    /// <summary>
    /// Draws a circle for each colour in an arc up the left of the player's portrait, in line with the counters' boxes,
    /// centred between the deck counter and the shards counter.
    /// </summary>
    /// <param name="centre">The portrait's centre.</param>
    /// <param name="pictureRadius">The radius of the round picture, where the counters' boxes start.</param>
    /// <param name="state">The player's state, whose counters set how thick the deck box is.</param>
    /// <param name="shardWidth">The length of the shards band at the top, straight across.</param>
    private void DrawShardColorCircles(Vector2 centre, float pictureRadius, PlayerState state, float shardWidth)
    {
        // The deck box is the highest of the three boxes at the left of the portrait.
        float deckReach = PileBoxPitch() + PileBoxLength() / 2;
        ShardColorCircles circles = Style.ShardColorCircles;
        int count = circles.Colors.Length;
        // The circles sit in line with the counters: their centres halfway across the deck box's thickness, moved out by gap.
        float centreRadius = pictureRadius + PileThickness(PileTexts(state)) / 2 + circles.Gap;
        ColorCircleRow row = BoardGeometry.ColorCircles(centreRadius, circles.Buffer, circles.Shrink,
            circles.Spacing, count, deckReach, shardWidth / 2);
        HashSet<string> lit = _match[Side.Player].LitShardColors;
        for (int i = 0; i < count; i++)
        {
            string name = circles.Colors[i];
            Color colour = RingColor(name, "shardColorCircles");
            Vector2 middle = row.CentreOf(centre, i, count);
            var area = new Rectangle((int)MathF.Round(middle.X - row.Diameter / 2f),
                (int)MathF.Round(middle.Y - row.Diameter / 2f), row.Diameter, row.Diameter);
            // A circle that is not lit has no fill (unlitBrightness 0) or a much darker shade of its colour; lighting one
            // is a matter of adding its colour to LitShardColors. The border is the same either way.
            float brightness = lit.Contains(name) ? 1 : circles.UnlitBrightness;
            if (brightness > 0)
                _rounded.Fill(_sprites, area, row.Diameter / 2,
                    new Color(colour.R / 255f * brightness, colour.G / 255f * brightness, colour.B / 255f * brightness, 1f));
            if (circles.BorderWidth > 0)
                _rounded.Outline(_sprites, area, row.Diameter / 2, circles.BorderWidth, circles.BorderColor);
        }
    }
}
