// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ShovelchickGames.Startup;
using TheRogue.Rules;

namespace TheRogue.Data;

// The shapes of the JSON files in AppData.

/// <summary>AppData/Game/Game.json</summary>
/// <param name="WindowTitle">The window's title.</param>
/// <param name="StartWindowWidth">The fixed window's width in pixels, for the intros and the title screen.</param>
/// <param name="StartWindowHeight">The fixed window's height in pixels.</param>
/// <param name="WindowWidth">The width in pixels the window takes when play begins.</param>
/// <param name="WindowHeight">The height in pixels the window takes when play begins.</param>
/// <param name="MinWindowWidth">The least width the window can be resized to.</param>
/// <param name="MinWindowHeight">The least height the window can be resized to.</param>
internal sealed record GameSettings(
    string WindowTitle, int StartWindowWidth, int StartWindowHeight,
    int WindowWidth, int WindowHeight, int MinWindowWidth, int MinWindowHeight);

/// <summary>AppData/Game/Input.json</summary>
/// <param name="Skip">The keys and buttons that skip the intro, which a click also does.</param>
/// <param name="Quit">What closes the game.</param>
internal sealed record InputSettings(InputBinding Skip, InputBinding Quit);

/// <summary>The keys and gamepad buttons for one action.</summary>
/// <param name="Keys">The keyboard keys.</param>
/// <param name="Buttons">The gamepad buttons.</param>
internal sealed record InputBinding(Keys[] Keys, Buttons[] Buttons)
{
    /// <summary>Checks whether the action is held.</summary>
    /// <param name="keyboard">The keyboard state.</param>
    /// <param name="gamePad">The gamepad state.</param>
    /// <returns><see langword="true"/> if any of its keys or buttons is down.</returns>
    public bool IsDown(KeyboardState keyboard, GamePadState gamePad) =>
        Array.Exists(Keys, keyboard.IsKeyDown) || Array.Exists(Buttons, gamePad.IsButtonDown);
}

/// <summary>AppData/Game/SGIntro/SGIntro.json</summary>
/// <param name="HoldSeconds">How long the last frame is held.</param>
/// <param name="FadeSeconds">How long the fade takes.</param>
/// <param name="FadeColor">The colour faded to.</param>
/// <param name="Ident">The animation itself.</param>
internal sealed record StudioIntroSettings(
    float HoldSeconds, float FadeSeconds, Color FadeColor, ShovelchickIntroSettings Ident);

/// <summary>AppData/Dungine/Dungine.json</summary>
/// <param name="Frames">A ZIP archive of JPEG frames, named in playback order.</param>
/// <param name="FramesPerSecond">The rate at which the frames were extracted.</param>
/// <param name="Sound">The WAV soundtrack.</param>
/// <param name="BarColor">The colour of the bars beside a picture that does not fill the window.</param>
internal sealed record DungineSettings(string Frames, double FramesPerSecond, string Sound, Color BarColor);

/// <summary>AppData/Game/TitleScreen/TitleScreen.json</summary>
/// <param name="BackgroundColor">The screen's colour.</param>
/// <param name="TopWordImage">The image of the upper word.</param>
/// <param name="MainWordImage">The image of the main word.</param>
/// <param name="MainWordWidthFraction">The main word's width as a part of the window's.</param>
/// <param name="MaxHeightFraction">The most of the window's height the title may take.</param>
/// <param name="WordGapFraction">The gap between the words as a part of the upper word's height.</param>
/// <param name="PlayButton">The Play button.</param>
/// <param name="AppearanceSound">Optional WAV file played when the title appears.</param>
internal sealed record TitleSettings(
    Color BackgroundColor,
    string TopWordImage,
    string MainWordImage,
    float MainWordWidthFraction,
    float MaxHeightFraction,
    float WordGapFraction,
    PlayButtonSettings PlayButton,
    string? AppearanceSound = null);

/// <summary>The Play button on the title screen.</summary>
/// <param name="Image">The button's image.</param>
/// <param name="DelaySeconds">How long the title shows before the button appears.</param>
/// <param name="HeightFraction">The button's height as a part of the window's.</param>
/// <param name="MaxSpaceFraction">The most of the space under the title the button may take.</param>
internal sealed record PlayButtonSettings(
    string Image, float DelaySeconds, float HeightFraction, float MaxSpaceFraction);

/// <summary>The screens of the game.</summary>
internal enum SceneId
{
    /// <summary>The studio intro.</summary>
    StudioIntro,
    /// <summary>The engine splash.</summary>
    DungineIntro,
    /// <summary>The title screen.</summary>
    Title,
    /// <summary>The card battles.</summary>
    Board
}

/// <summary>AppData/Game/Flow.json</summary>
/// <param name="Scenes">The screens in the order they show.</param>
internal sealed record FlowSettings(SceneId[] Scenes)
{
    /// <summary>Checks that the screens end on the board, which nothing leads on from.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The board is not the last screen, or appears twice.</exception>
    public FlowSettings Validate(string file) =>
        Scenes.Length > 0 && Array.IndexOf(Scenes, SceneId.Board) == Scenes.Length - 1
            ? this
            : throw new InvalidDataException($"{file}: \"scenes\" must end with Board, and list it only there.");
}

/// <summary>AppData/Match.json</summary>
/// <param name="Player">The player's side.</param>
/// <param name="Opponents">The computer's sides, in the order they are fought.</param>
/// <param name="Campaign">What follows each battle.</param>
internal sealed record MatchSettings(SideSettings Player, SideSettings[] Opponents, CampaignRules Campaign);

/// <summary>Who plays a side, and with which cards. The values are paths inside AppData.</summary>
/// <param name="Character">The character or mob data file.</param>
/// <param name="Portrait">The portrait image.</param>
/// <param name="Deck">The deck file. Left out when the character or mob file holds the deck.</param>
internal sealed record SideSettings(string Character, string Portrait, string? Deck = null);

/// <summary>A data file in an Actor or Mob folder, for the characters the game reads.</summary>
/// <param name="Name">The name shown on the board.</param>
/// <param name="Description">A short description.</param>
/// <param name="Title">An epithet, if there is one.</param>
/// <param name="Biography">The longer story, if there is one.</param>
/// <param name="Behavior">How it plays as the computer opponent. Required for the opponent.</param>
/// <param name="Deck">Its deck, unless Match.json names a deck file for it. An actor not in a match keeps one too.</param>
/// <param name="Cards">The cards this mob owns. They join the library with the cards of the sets.</param>
internal sealed record CharacterData(
    string Name,
    string Description,
    string? Title = null,
    string? Biography = null,
    OpponentBehavior? Behavior = null,
    DeckEntry[]? Deck = null,
    CardDefinition[]? Cards = null);

/// <summary>AppData/Game/Fonts/UiFont.json, written by tools/make-ui-font.ps1.</summary>
/// <param name="Atlases">One font image for each size.</param>
internal sealed record FontFile(FontAtlas[] Atlases);

/// <summary>One size of the font.</summary>
/// <param name="Image">The image holding the characters.</param>
/// <param name="Size">The text size in pixels.</param>
/// <param name="LineHeight">The height of a line.</param>
/// <param name="Padding">The empty margin beside each character.</param>
/// <param name="Glyphs">Where each character is.</param>
internal sealed record FontAtlas(string Image, int Size, int LineHeight, int Padding, FontGlyph[] Glyphs);

/// <summary>One character in a font image.</summary>
/// <param name="Code">The character code.</param>
/// <param name="X">The left of its area.</param>
/// <param name="Y">The top of its area.</param>
/// <param name="Width">The width of its area, including padding.</param>
/// <param name="Advance">How far the next character starts to the right.</param>
internal sealed record FontGlyph(int Code, int X, int Y, int Width, float Advance);

/// <summary>AppData/GameBoard/GameBoard.json. Positions are in pixels of the design size.</summary>
/// <param name="Font">The font file.</param>
/// <param name="CardFont">The font file for words on cards.</param>
/// <param name="CardFrames">The file naming the coloured card frames and where words go on them.</param>
/// <param name="DesignWidth">The width the layout is made for.</param>
/// <param name="DesignHeight">The height the layout is made for.</param>
/// <param name="Colors">The board's colours.</param>
/// <param name="Layout">Where things go.</param>
/// <param name="Timing">How fast the computer plays.</param>
/// <param name="Text">The words shown.</param>
/// <param name="Style">Text sizes, borders and spacing.</param>
internal sealed record BoardSettings(
    string Font,
    string CardFont,
    string CardFrames,
    int DesignWidth,
    int DesignHeight,
    BoardColors Colors,
    BoardLayout Layout,
    BoardTiming Timing,
    BoardText Text,
    BoardStyle Style);

/// <summary>How a dragged card floats.</summary>
/// <param name="LiftSeconds">How long it takes to rise into the air.</param>
/// <param name="Scale">Its size in the air as a part of its size in hand.</param>
/// <param name="BobPixels">How far it bobs up and down.</param>
/// <param name="PeriodSeconds">How long one bob takes.</param>
/// <param name="TiltDegrees">How far it rocks to either side.</param>
/// <param name="ShadowOffsetY">How far below it the shadow falls.</param>
/// <param name="ShadowSpread">How soft the shadow's edge is.</param>
/// <param name="ShadowOpacityFraction">How dark the shadow is.</param>
internal sealed record FloatStyle(
    float LiftSeconds, float Scale, float BobPixels, float PeriodSeconds, float TiltDegrees,
    int ShadowOffsetY, int ShadowSpread, float ShadowOpacityFraction);

/// <summary>Text sizes, borders and spacing on the board, in design pixels.</summary>
/// <param name="DividerThickness">The line between the two halves.</param>
/// <param name="Panel">The name, life and pile lines beside each portrait.</param>
/// <param name="Borders">Border thicknesses.</param>
/// <param name="Corners">How rounded cards and slots are.</param>
/// <param name="Card">The face of a card.</param>
/// <param name="Button">The words on a button.</param>
/// <param name="Result">The end of game overlay.</param>
/// <param name="Glow">The size and strength of a glow.</param>
/// <param name="Sleep">The animation over a sleeping creature.</param>
/// <param name="Float">How a dragged card floats.</param>
/// <param name="EndTurn">The round End Turn button and its light.</param>
/// <param name="Stack">The instants waiting to resolve.</param>
internal sealed record BoardStyle(
    int DividerThickness,
    PanelStyle Panel,
    BorderStyle Borders,
    CornerStyle Corners,
    CardStyle Card,
    ButtonStyle Button,
    ResultStyle Result,
    GlowStyle Glow,
    SleepStyle Sleep,
    FloatStyle Float,
    EndTurnStyle EndTurn,
    StackStyle Stack);

/// <summary>A soft light around a card or slot.</summary>
/// <param name="Size">How far it spreads, in design pixels.</param>
/// <param name="OpacityFraction">How strong it is next to the edge.</param>
/// <param name="LineWidth">The width of each ring of the glow.</param>
internal sealed record GlowStyle(int Size, float OpacityFraction, int LineWidth);

/// <summary>The looping animation drawn over a sleeping creature.</summary>
/// <param name="CycleSeconds">How long one loop takes.</param>
/// <param name="PopFraction">The part of a loop a piece takes to pop into view.</param>
/// <param name="FadeInSeconds">How long the icon takes to appear when a creature is cast.</param>
/// <param name="FadeOutSeconds">How long it takes to disappear when the turn ends.</param>
/// <param name="Scale">Shrinks or enlarges the whole icon, positions included.</param>
/// <param name="OpacityFraction">How solid the icon is when fully faded in.</param>
/// <param name="Pieces">The images, drawn in order.</param>
/// <param name="PopOvershootFraction">How far past its size an appearing piece grows.</param>
internal sealed record SleepStyle(float CycleSeconds, float PopFraction, float FadeInSeconds, float FadeOutSeconds,
    float Scale, float OpacityFraction, float PopOvershootFraction, SleepPiece[] Pieces);

/// <summary>One image of the sleep animation. Positions and sizes are in design pixels.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="X">How far right of the card's middle its middle sits.</param>
/// <param name="Y">How far below the card's middle its middle sits.</param>
/// <param name="Width">The width it is drawn at; the height keeps the image's shape.</param>
/// <param name="TiltDegrees">The clockwise turn.</param>
/// <param name="Bob">How far it floats up and down.</param>
/// <param name="PhaseFraction">Where in a loop its floating starts.</param>
/// <param name="AppearFraction">When in each loop it pops up. Left out for a piece that always shows.</param>
internal sealed record SleepPiece(
    string Image, float X, float Y, float Width, float TiltDegrees, float Bob, float PhaseFraction,
    float? AppearFraction = null);
/// <summary>Corner radii, in design pixels.</summary>
/// <param name="Card">A card's face.</param>
/// <param name="Slot">An empty slot.</param>
internal sealed record CornerStyle(int Card, int Slot);

/// <summary>A spell's animation, such as AppData/Effects/Fireball/Fireball.json. Sizes are design pixels.</summary>
/// <param name="FlightSeconds">How long the projectile takes to reach its target.</param>
/// <param name="ArcHeight">How far its path bows upward.</param>
/// <param name="StartSpeedFraction">The speed on leaving, as a part of the average; it rises steadily from there.</param>
/// <param name="Projectile">What flies.</param>
/// <param name="Trail">What it leaves behind.</param>
/// <param name="ExplosionSeconds">How long the burst at the target lasts.</param>
/// <param name="Bursts">The images that swell and fade at the target, drawn in order.</param>
/// <param name="Sparks">The pieces thrown outward.</param>
/// <param name="ElectricArc">Optional electrical discharge drawn between the hand and target.</param>
/// <param name="ImpactSound">Optional WAV file played when the spell hits.</param>
internal sealed record SpellEffect(
    float FlightSeconds, float ArcHeight, float StartSpeedFraction, ProjectileStyle? Projectile, TrailStyle? Trail,
    float ExplosionSeconds, BurstStyle[] Bursts, SparkStyle? Sparks, ElectricArcStyle? ElectricArc = null,
    string? ImpactSound = null)
{
    /// <summary>Checks the values the animation could not run with.</summary>
    /// <param name="file">The effect's path, named in the error.</param>
    /// <returns>This effect.</returns>
    /// <exception cref="InvalidDataException">A length or gap in the electric arc is out of range.</exception>
    public SpellEffect Validate(string file) =>
        ElectricArc is not { } arc
        || (arc.SegmentLength > 0 && arc.ImpactBranches >= 0
            && arc.MinBranchGap >= 1 && arc.MaxBranchGap >= arc.MinBranchGap)
            ? this
            : throw new InvalidDataException(
                $"{file}: \"electricArc\" needs a segmentLength above 0, impactBranches of at least 0, "
                + "a minBranchGap of at least 1 and a maxBranchGap no smaller than it.");
}

/// <summary>A flickering discharge with a bright core and a colored halo.</summary>
/// <param name="LengthFraction">How much of the hand-to-target path the charge occupies.</param>
/// <param name="Width">Width of the luminous core in design pixels.</param>
/// <param name="ImpactRadius">How far the discharge reaches around the target.</param>
/// <param name="CoreColor">Color at the center of the discharge.</param>
/// <param name="GlowColor">Color around the core.</param>
/// <param name="FlickersPerSecond">How often the discharge takes a new shape.</param>
/// <param name="ImpactShrinkFraction">How much smaller the reach at the target is as it begins.</param>
/// <param name="ImpactBranches">How many branches spread from the target.</param>
/// <param name="ImpactAngleJitter">How unevenly they are spaced, as a part of the space between two.</param>
/// <param name="ImpactMinReachFraction">The shortest such branch, as a part of the reach.</param>
/// <param name="SegmentLength">About how long each straight piece is.</param>
/// <param name="SegmentJitterFraction">How far the joints wander along the line, as a part of a piece.</param>
/// <param name="MainSpreadWidths">How far the main strike strays sideways, in core widths.</param>
/// <param name="BranchSpreadWidths">The same for lighter strikes and branches.</param>
/// <param name="MaxSpreadFraction">The most any strike strays, as a part of its length.</param>
/// <param name="MinBranchGap">The fewest pieces from one branch to the next.</param>
/// <param name="MaxBranchGap">The most pieces from one branch to the next.</param>
/// <param name="BranchMinForwardFraction">The least a branch leans forward, as a part of its spread.</param>
/// <param name="BranchWidthFraction">A branch's width as a part of its parent's.</param>
/// <param name="BranchOpacityFraction">A branch's strength as a part of its parent's.</param>
/// <param name="OuterGlowWidths">The outer halo's width, in core widths.</param>
/// <param name="OuterGlowOpacityFraction">The outer halo's strength.</param>
/// <param name="InnerGlowWidths">The inner halo's width, in core widths.</param>
/// <param name="InnerGlowOpacityFraction">The inner halo's strength.</param>
/// <param name="BranchDepth">How many levels of branches the main strike can grow.</param>
internal sealed record ElectricArcStyle(
    float LengthFraction, float Width, float ImpactRadius, Color CoreColor, Color GlowColor,
    float FlickersPerSecond, float ImpactShrinkFraction, int ImpactBranches, float ImpactAngleJitter,
    float ImpactMinReachFraction, float SegmentLength, float SegmentJitterFraction, float MainSpreadWidths,
    float BranchSpreadWidths, float MaxSpreadFraction, int MinBranchGap, int MaxBranchGap,
    float BranchMinForwardFraction, float BranchWidthFraction, float BranchOpacityFraction,
    float OuterGlowWidths, float OuterGlowOpacityFraction, float InnerGlowWidths, float InnerGlowOpacityFraction,
    int BranchDepth = 1);

/// <summary>The flying part of a spell.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="StartSize">Its width as it leaves.</param>
/// <param name="EndSize">Its width as it arrives.</param>
/// <param name="TurnDegreesPerSecond">How fast it spins.</param>
/// <param name="AlignToFlight">Whether the sprite's right edge leads along the flight path.</param>
internal sealed record ProjectileStyle(
    string Image, float StartSize, float EndSize, float TurnDegreesPerSecond, bool AlignToFlight = false);

/// <summary>The trail behind a projectile.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="Count">The number of pieces.</param>
/// <param name="SpacingSeconds">How far apart in time they follow.</param>
/// <param name="Size">The width of the newest piece.</param>
/// <param name="SwayPixels">How far a piece drifts to either side.</param>
/// <param name="SwayStepRadians">How far the drift's swing advances from one piece to the next.</param>
/// <param name="RisePixels">How far a piece rises while it shows.</param>
/// <param name="StartSizeFraction">A piece's first width as a part of the size it grows to.</param>
/// <param name="TurnStepDegrees">How much further round each piece is turned than the one before.</param>
internal sealed record TrailStyle(
    string Image, int Count, float SpacingSeconds, float Size,
    float SwayPixels, float SwayStepRadians, float RisePixels, float StartSizeFraction, float TurnStepDegrees);

/// <summary>One swelling image of an explosion.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="StartSize">Its width as it appears.</param>
/// <param name="EndSize">Its width as it vanishes.</param>
/// <param name="DelaySeconds">How long after the impact it appears.</param>
/// <param name="TurnDegrees">How far it turns while it shows.</param>
/// <param name="GrowthPower">How sharply it swells at first: 1 is steady, higher is quicker.</param>
/// <param name="DurationSeconds">How long it shows, or zero to use the rest of the explosion.</param>
internal sealed record BurstStyle(
    string Image, float StartSize, float EndSize, float DelaySeconds, float TurnDegrees, float GrowthPower,
    float DurationSeconds = 0);

/// <summary>The sparks thrown out by an explosion.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="Count">The number of sparks.</param>
/// <param name="Distance">About how far they travel.</param>
/// <param name="Size">Their width as they start.</param>
/// <param name="MinReachFraction">The shortest flight, as a part of the distance.</param>
/// <param name="FallPixels">How far they drop by the end.</param>
/// <param name="FadeStagger">How much sooner each of six groups of sparks fades than the one before.</param>
/// <param name="MinSizeFraction">The smallest spark's width as a part of the size.</param>
/// <param name="SizeStepFraction">How much wider each of five sizes is than the one before.</param>
/// <param name="ShrinkFraction">How much of its width a spark loses by the end.</param>
internal sealed record SparkStyle(
    string Image, int Count, float Distance, float Size, float MinReachFraction, float FallPixels,
    float FadeStagger, float MinSizeFraction, float SizeStepFraction, float ShrinkFraction);

/// <summary>The lines beside each portrait.</summary>
/// <param name="NameTextSize">The name.</param>
/// <param name="LifeTextSize">The life total.</param>
/// <param name="ManaTextSize">The Mana Well.</param>
/// <param name="PileTextSize">The deck and discard counts.</param>
/// <param name="LineHeight">The distance from one line to the next.</param>
/// <param name="EdgeMargin">The space between a portrait and the top or bottom of the board.</param>
/// <param name="GapBelowPortrait">From the opponent's portrait to the centre of the first line.</param>
/// <param name="GapAbovePortrait">From the player's last line to the portrait.</param>
internal sealed record PanelStyle(
    int NameTextSize,
    int LifeTextSize,
    int ManaTextSize,
    int PileTextSize,
    int LineHeight,
    int EdgeMargin,
    int GapBelowPortrait,
    int GapAbovePortrait);

/// <summary>Border thicknesses.</summary>
/// <param name="Slot">An empty slot.</param>
/// <param name="Card">A card.</param>
/// <param name="Attacking">The attacking card.</param>
/// <param name="Hit">What took the hit.</param>
/// <param name="Button">A button.</param>
internal sealed record BorderStyle(
    int Slot, int Card, int Attacking, int Hit, int Button);

/// <summary>
/// The face of a card, from the top: an accent bar, the type and cost, the name, what a spell does, and
/// along the bottom a creature's attack and defense. Sizes are design pixels.
/// </summary>
/// <param name="InsetFraction">The side margin as a part of the card's width.</param>
/// <param name="AccentTop">How far down the accent bar is.</param>
/// <param name="AccentThickness">The bar's height.</param>
/// <param name="TypeTop">How far down the type line starts.</param>
/// <param name="DetailTextSize">The type line, description and state label.</param>
/// <param name="DetailLineHeight">The distance between those lines.</param>
/// <param name="NameTextSize">The name, and the attack and defense.</param>
/// <param name="NameLineHeight">The distance between name lines.</param>
/// <param name="NameLines">The most lines a name wraps to.</param>
/// <param name="DescriptionLines">The most lines of description.</param>
/// <param name="BottomMargin">The space under the bottom line.</param>
/// <param name="TypeGap">Extra space between the type line and the name.</param>
/// <param name="DescriptionGap">Extra space between the room for the name and a spell's description.</param>
/// <param name="ReadySizeReduction">How much smaller the ready label is than the detail text.</param>
/// <param name="ReadyDrop">How far below the bottom line the ready label sits.</param>
internal sealed record CardStyle(
    float InsetFraction, int AccentTop, int AccentThickness, int TypeTop, int DetailTextSize,
    int DetailLineHeight, int NameTextSize, int NameLineHeight, int NameLines, int DescriptionLines,
    int BottomMargin, int TypeGap, int DescriptionGap, int ReadySizeReduction, int ReadyDrop);
/// <summary>The words on a button.</summary>
/// <param name="TextSize">The text size.</param>
/// <param name="TextMargin">The space kept clear on each side.</param>
internal sealed record ButtonStyle(int TextSize, int TextMargin);

/// <summary>How the stack of instants is shown, in the middle of the board.</summary>
/// <param name="CardWidth">The width of a card on the stack.</param>
/// <param name="CardHeight">The height of a card on the stack.</param>
/// <param name="Step">How far each card is from the one under it.</param>
internal sealed record StackStyle(int CardWidth, int CardHeight, int Step);

/// <summary>The round End Turn button.</summary>
/// <param name="TextSize">The size of the two lines of words.</param>
/// <param name="LineHeight">The distance between the two lines.</param>
/// <param name="BorderWidth">The thickness of the circle's line.</param>
/// <param name="DimmedOpacityFraction">How strongly the button shows when it is dimmed.</param>
/// <param name="LightSeconds">How long the light takes to go once round.</param>
/// <param name="LightSegments">How many pieces make up the light and its tail.</param>
/// <param name="LightStepDegrees">The angle between pieces.</param>
/// <param name="LightSize">The size of a piece.</param>
/// <param name="LightGap">The space between the circle and the light.</param>
internal sealed record EndTurnStyle(
    int TextSize, int LineHeight, int BorderWidth, float DimmedOpacityFraction, float LightSeconds,
    int LightSegments, float LightStepDegrees, int LightSize, int LightGap);

/// <summary>The end of game overlay.</summary>
/// <param name="OverlayOpacityFraction">How strongly the board is shaded.</param>
/// <param name="TitleTextSize">The Victory or Defeat heading.</param>
/// <param name="TitleRise">How far the heading sits above the middle.</param>
/// <param name="ReasonTextSize">The line saying why.</param>
internal sealed record ResultStyle(
    float OverlayOpacityFraction, int TitleTextSize, int TitleRise, int ReasonTextSize);

/// <summary>The board's colours.</summary>
/// <param name="Background">Behind everything.</param>
/// <param name="OpponentHalf">The top half.</param>
/// <param name="PlayerHalf">The bottom half.</param>
/// <param name="Divider">The middle line.</param>
/// <param name="Slot">The border of an empty slot.</param>
/// <param name="Card">The colours of cards.</param>
/// <param name="Attacking">The border of the attacking card.</param>
/// <param name="Hit">The border of what took the hit.</param>
/// <param name="Glow">The glow around a hovered or dragged card and a slot ready to take it.</param>
/// <param name="Text">Words on the board.</param>
/// <param name="Button">A button's face.</param>
/// <param name="ButtonText">A button's words and border.</param>
/// <param name="Overlay">The shade over a finished game.</param>
/// <param name="OverlayText">Words on the shade.</param>
/// <param name="Shadow">Under a card being dragged.</param>
internal sealed record BoardColors(
    Color Background,
    Color OpponentHalf,
    Color PlayerHalf,
    Color Divider,
    Color Slot,
    CardColors Card,
    Color Attacking,
    Color Hit,
    Color Glow,
    Color Text,
    Color Button,
    Color ButtonText,
    Color Overlay,
    Color OverlayText,
    Color Shadow);

/// <summary>The colours of cards.</summary>
/// <param name="Face">A card's face.</param>
/// <param name="Spent">The face of a creature that cannot attack yet.</param>
/// <param name="Dimmed">The face of a card that cannot be cast, or was just destroyed.</param>
/// <param name="Edge">A card's edge.</param>
/// <param name="Text">The name and numbers.</param>
/// <param name="Muted">The description, and the words of a dimmed card.</param>
/// <param name="CreatureAccent">A creature's bar and type line.</param>
/// <param name="SpellAccent">A spell's bar and type line.</param>
/// <param name="Ready">The edge and label of a creature that can attack.</param>
/// <param name="Selected">The edge and bar of the card being dragged.</param>
/// <param name="Damaged">The defense of a damaged creature.</param>
/// <param name="Boosted">The defense of a creature with more than printed.</param>
internal sealed record CardColors(
    Color Face, Color Spent, Color Dimmed, Color Edge, Color Text, Color Muted,
    Color CreatureAccent, Color SpellAccent, Color Ready, Color Selected, Color Damaged, Color Boosted);

/// <summary>Sizes and positions on the board, in design pixels.</summary>
/// <param name="SlotWidth">The width of a slot.</param>
/// <param name="SlotHeight">The height of a slot.</param>
/// <param name="SlotGap">The space between slots.</param>
/// <param name="SlotsLeft">The left edge of the first slot in each row.</param>
/// <param name="OpponentSlotsY">The top of the opponent's slots.</param>
/// <param name="PlayerSlotsY">The top of the player's slots.</param>
/// <param name="HandShownFraction">How much of a card in hand shows at the window's lower edge.</param>
/// <param name="HandRaisedMargin">The space under a card raised to be read.</param>
/// <param name="HandHoverScale">How many times larger a card in hand grows while it is raised.</param>
/// <param name="HandCardWidth">The width of a card in hand.</param>
/// <param name="HandCardHeight">The height of a card in hand.</param>
/// <param name="HandGap">The space between cards in a hand.</param>
/// <param name="HandMaxWidth">The width past which cards in a hand overlap.</param>
/// <param name="OpponentCastX">Where the opponent's spells leave from, across.</param>
/// <param name="OpponentCastY">Where the opponent's spells leave from, down.</param>
/// <param name="SidePanelX">The left of the portraits' column.</param>
/// <param name="SidePanelWidth">The width of that column.</param>
/// <param name="PortraitSize">The width and height of a portrait.</param>
/// <param name="EndTurnButton">The End Turn button, which only needs room for its label.</param>
/// <param name="PlayAgainButton">The Play Again button.</param>
internal sealed record BoardLayout(
    int SlotWidth,
    int SlotHeight,
    int SlotGap,
    int SlotsLeft,
    int OpponentSlotsY,
    int PlayerSlotsY,
    float HandShownFraction,
    int HandRaisedMargin,
    float HandHoverScale,
    int HandCardWidth,
    int HandCardHeight,
    int HandGap,
    int HandMaxWidth,
    int OpponentCastX,
    int OpponentCastY,
    int SidePanelX,
    int SidePanelWidth,
    int PortraitSize,
    ButtonBox EndTurnButton,
    ButtonBox PlayAgainButton);

/// <summary>The area of a button.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal sealed record ButtonBox(int X, int Y, int Width, int Height)
{
    /// <summary>The area as a rectangle.</summary>
    public Rectangle Bounds => new(X, Y, Width, Height);
}

/// <summary>The pauses that make the game easy to follow.</summary>
/// <param name="OpponentActionSeconds">Before each of the computer's actions.</param>
/// <param name="AttackSeconds">Before each attack.</param>
/// <param name="HandRaiseSeconds">How long a card in hand takes to rise or go back.</param>
/// <param name="StackSeconds">How long the stack waits after the latest instant before the newest one resolves.</param>
internal sealed record BoardTiming(
    float OpponentActionSeconds, float AttackSeconds, float HandRaiseSeconds, float StackSeconds);

/// <summary>Words shown on the board. Names in {braces} are filled in by the game.</summary>
/// <param name="Life">A side's life.</param>
/// <param name="ManaWell">A side's Mana Well.</param>
/// <param name="Mana">Mana left and the well, when casting spends mana.</param>
/// <param name="Deck">Cards left in a deck.</param>
/// <param name="Discard">Cards in a discard pile.</param>
/// <param name="EndTurn">The End Turn button, its two lines split by a line break.</param>
/// <param name="PlayAgain">The Play Again button.</param>
/// <param name="NextBattle">The button after a win with another opponent waiting.</param>
/// <param name="CreatureType">A creature card's type line.</param>
/// <param name="SpellType">A spell card's type line.</param>
/// <param name="Stats">A creature's attack, written before its defense.</param>
/// <param name="DamageSummary">What a damaging spell card says it does.</param>
/// <param name="BonusSummary">What a defensive spell card says it does.</param>
/// <param name="Ready">The label on a creature that can attack.</param>
/// <param name="Victory">The heading when the player wins.</param>
/// <param name="Defeat">The heading when the player loses.</param>
/// <param name="OutOfLife">Why a side lost its life.</param>
/// <param name="OutOfCards">Why a side lost by running out of cards.</param>
internal sealed record BoardText(
    string Life,
    string ManaWell,
    string Mana,
    string Deck,
    string Discard,
    string EndTurn,
    string PlayAgain,
    string NextBattle,
    string CreatureType,
    string SpellType,
    string Stats,
    string DamageSummary,
    string BonusSummary,
    string Ready,
    string Victory,
    string Defeat,
    string OutOfLife,
    string OutOfCards,
    string HealSummary,
    string DrawSummary,
    string ManaSummary,
    string FrameCreature,
    string FrameSorcery,
    string FrameInstant);

/// <summary>A line of words on a card frame, in frame units.</summary>
/// <param name="X">The left edge, or the middle for a number that is centred.</param>
/// <param name="Y">The baseline.</param>
/// <param name="Size">The text size.</param>
/// <param name="MaxWidth">The width the words shrink to fit; zero for no limit.</param>
internal sealed record FrameLine(float X, float Y, float Size, float MaxWidth = 0);

/// <summary>Where a card's rules text goes on a frame, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The first baseline.</param>
/// <param name="Size">The text size.</param>
/// <param name="LineHeight">The distance between baselines.</param>
/// <param name="MaxWidth">The width of a full line.</param>
/// <param name="CutoutX">The left edge of the notch in the frame's lower right corner.</param>
/// <param name="CutoutTop">The top of that notch.</param>
/// <param name="CutoutGap">The space kept clear beside the notch.</param>
internal sealed record FrameRules(
    float X, float Y, float Size, float LineHeight, float MaxWidth, float CutoutX, float CutoutTop, float CutoutGap);

/// <summary>The coloured card frames and where words go on them. Positions are in frame units.</summary>
/// <param name="Width">The frame image's width in frame units.</param>
/// <param name="Height">The frame image's height in frame units.</param>
/// <param name="TextColor">The colour of words on a frame.</param>
/// <param name="DamagedColor">A creature's defense after damage.</param>
/// <param name="BoostedColor">A creature's defense after a bonus.</param>
/// <param name="SpentTint">Multiplies a sleeping card's colours.</param>
/// <param name="DimmedTint">Multiplies the colours of a card that cannot be cast.</param>
/// <param name="Frames">The frame image file for each colour name.</param>
/// <param name="Name">The card's name.</param>
/// <param name="Cost">The cost, centred in its circle.</param>
/// <param name="Type">The type line.</param>
/// <param name="Rules">The rules text.</param>
/// <param name="Stats">The attack and defense, centred.</param>
internal sealed record CardFrameSettings(
    float Width,
    float Height,
    Color TextColor,
    Color DamagedColor,
    Color BoostedColor,
    Color SpentTint,
    Color DimmedTint,
    Dictionary<string, string> Frames,
    FrameLine Name,
    FrameLine Cost,
    FrameLine Type,
    FrameRules Rules,
    FrameLine Stats);
