// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Where things are on the board: portraits, the dividing line, slots, and how the board fits the window.</summary>
internal sealed partial class GameBoardScene
{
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

    /// <summary>How thick each of the left counters' boxes is: as thick as the shards and life bands, or thicker if the widest number needs it.</summary>
    /// <param name="words">The numbers as shown.</param>
    private float PileThickness(string[] words)
    {
        PileBadges piles = Style.PileBadges;
        int border = Style.LifeBadge.BorderWidth;
        return MathF.Max(ShardBandThickness(), words.Max(word => _shardFont.Width(word, piles.TextSize)) + 2 * (border + 2));
    }

    /// <summary>How thick a curved band is: as thick as its numbers are tall, plus padding on each side.</summary>
    /// <param name="textSize">The band's text size.</param>
    /// <param name="verticalPadding">The band's padding above and below its numbers.</param>
    /// <returns>The thickness in design pixels.</returns>
    private float BandThickness(float textSize, float verticalPadding) =>
        _shardFont.CapHeightFraction * textSize + 2 * verticalPadding;

    /// <summary>How thick the shards band at the top of a portrait is.</summary>
    /// <returns>The thickness in design pixels.</returns>
    private float ShardBandThickness() => BandThickness(Style.ShardBadge.TextSize, Style.ShardBadge.VerticalPadding);

    /// <summary>How thick the life band at the bottom of a portrait is.</summary>
    /// <returns>The thickness in design pixels.</returns>
    private float LifeBandThickness() => BandThickness(Style.LifeBadge.TextSize, Style.LifeBadge.VerticalPadding);

    /// <summary>
    /// The middle of the portraits' column: far enough from the window's left edge that the farthest ring or
    /// badge is a corner margin away. Both portraits share it so they line up.
    /// </summary>
    /// <returns>The x position in design pixels.</returns>
    private float ColumnX() => _columnX ??= ComputeColumnX();

    /// <summary>Works out <see cref="ColumnX"/>, which is then kept until the layout changes.</summary>
    private float ComputeColumnX()
    {
        float reach = 0;
        PileBadges piles = Style.PileBadges;
        float pile = piles.Combined ? 0 : Style.LifeBadge.Radius * piles.SizeFraction;
        // The band's width is reserved for numbers of this many digits so the column does not shift as they change.
        float reservedBand = PileThickness([new string('0', piles.ReservedDigits)]);
        foreach (Side side in _sides.Keys)
        {
            (float ring, float outer) = RingRadii(side);
            // The counters' outer edge: the band's, from the picture's edge, or the circles' far side.
            float counters = piles.Combined ? ring - Style.PortraitRing.Width / 2f + reservedBand : ring + pile;
            reach = Math.Max(reach, Math.Max(outer, counters));
        }

        return Visible().Left + Style.Panel.CornerMargin + reach;
    }

    /// <summary>Where the opponent's side ends and the player's begins, in design pixels.</summary>
    private int SplitY() => _splitY ??= ComputeSplitY();

    /// <summary>
    /// The dividing line: halfway between the foot of the opponent's life counter and the top of the player's shards
    /// counter, so neither side crowds it.
    /// </summary>
    private int ComputeSplitY()
    {
        float opponentFoot = PortraitCentreY(Side.Opponent) + BandReach(Side.Opponent, LifeBandThickness());
        float playerHead = PortraitCentreY(Side.Player) - BandReach(Side.Player, ShardBandThickness());
        return (int)MathF.Round((opponentFoot + playerHead) / 2f);
    }

    /// <summary>How far a portrait's ring, or a band of numbers on its picture's edge, reaches from the portrait's centre.</summary>
    /// <param name="side">The side the portrait is on.</param>
    /// <param name="bandThickness">The thickness of the band on the picture's edge.</param>
    private float BandReach(Side side, float bandThickness)
    {
        (float ringRadius, float outerRadius) = RingRadii(side);
        float pictureRadius = ringRadius - Style.PortraitRing.Width / 2f;
        return Math.Max(outerRadius, pictureRadius + bandThickness);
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

    /// <summary>Works out <see cref="PortraitCentreY"/>, which is then kept until the layout changes.</summary>
    /// <param name="side">The side the portrait is on.</param>
    private float ComputePortraitCentreY(Side side)
    {
        // The player's portrait lines up with its row of slots.
        if (side == Side.Player)
            return PlayerSlotsTop() + Layout.SlotHeight / 2f;

        PanelStyle panel = Style.Panel;
        float nameRoom = panel.GapBelowPortrait + _font.CapHeightFraction * panel.NameTextSize;
        return Visible().Top + panel.TopMargin + panel.NameInset + BandReach(side, ShardBandThickness()) + nameRoom;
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

    /// <summary>Works out <see cref="SlotsLeft"/>, which is then kept until the layout changes.</summary>
    private int ComputeSlotsLeft()
    {
        float portraitsRight = ColumnX() + _sides.Keys.Max(side => RingRadii(side).Outer);
        return (int)MathF.Round(portraitsRight + (Visible().Right - portraitsRight - SlotsRowWidth()) / 2f);
    }

    /// <summary>The middle of the rows of slots, which the hand and the strip of phases are centred on.</summary>
    /// <returns>The x position in design pixels.</returns>
    private float SlotsMiddle() => SlotsLeft() + SlotsRowWidth() / 2f;

    /// <summary>From design pixels to the window.</summary>
    private Matrix BoardTransform()
    {
        (float scale, Vector2 offset) = Fit();
        return Matrix.CreateScale(scale, scale, 1) * Matrix.CreateTranslation(offset.X, offset.Y, 0);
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
}
