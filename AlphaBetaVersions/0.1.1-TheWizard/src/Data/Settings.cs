// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ShovelchickGames.Startup;
using TheWizard.Rules;

namespace TheWizard.Data;

// The shapes of the JSON files in AppData.

/// <summary>AppData/Game.json</summary>
/// <param name="WindowTitle">The window's title.</param>
/// <param name="WindowWidth">The window's width in pixels.</param>
/// <param name="WindowHeight">The window's height in pixels.</param>
/// <param name="MinWindowWidth">The least width the window can be resized to.</param>
/// <param name="MinWindowHeight">The least height the window can be resized to.</param>
internal sealed record GameSettings(
    string WindowTitle, int WindowWidth, int WindowHeight, int MinWindowWidth, int MinWindowHeight);

/// <summary>AppData/Input.json</summary>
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

/// <summary>AppData/SGIntro/SGIntro.json</summary>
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
internal sealed record DungineSettings(string Frames, double FramesPerSecond, string Sound);

/// <summary>AppData/TitleScreen/TitleScreen.json</summary>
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

/// <summary>AppData/Match.json</summary>
/// <param name="Player">The player's side.</param>
/// <param name="Opponents">The computer's sides, fought one after another.</param>
internal sealed record MatchSettings(SideSettings Player, SideSettings[] Opponents);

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
internal sealed record CharacterData(
    string Name,
    string Description,
    string? Title = null,
    string? Biography = null,
    OpponentBehavior? Behavior = null,
    DeckEntry[]? Deck = null);

/// <summary>AppData/Fonts/UiFont.json, written by tools/make-ui-font.ps1.</summary>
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
    int DesignWidth,
    int DesignHeight,
    BoardColors Colors,
    BoardLayout Layout,
    BoardTiming Timing,
    BoardText Text,
    BoardStyle Style);

/// <summary>Text sizes, borders and spacing on the board, in design pixels.</summary>
/// <param name="MessageTextSize">The line above the opponent's slots.</param>
/// <param name="DividerThickness">The line between the two halves.</param>
/// <param name="Panel">The name, life and pile lines beside each portrait.</param>
/// <param name="Borders">Border thicknesses.</param>
/// <param name="Corners">How rounded cards and slots are.</param>
/// <param name="Card">The face of a card.</param>
/// <param name="Button">The words on a button.</param>
/// <param name="Result">The end of game overlay.</param>
/// <param name="Glow">The size and strength of a glow.</param>
/// <param name="Sleep">The animation over a sleeping creature.</param>
internal sealed record BoardStyle(
    int MessageTextSize,
    int DividerThickness,
    PanelStyle Panel,
    BorderStyle Borders,
    CornerStyle Corners,
    CardStyle Card,
    ButtonStyle Button,
    ResultStyle Result,
    GlowStyle Glow,
    SleepStyle Sleep);

/// <summary>A soft light around a card or slot.</summary>
/// <param name="Size">How far it spreads, in design pixels.</param>
/// <param name="OpacityFraction">How strong it is next to the edge.</param>
internal sealed record GlowStyle(int Size, float OpacityFraction);

/// <summary>The looping animation drawn over a sleeping creature.</summary>
/// <param name="CycleSeconds">How long one loop takes.</param>
/// <param name="PopFraction">The part of a loop a piece takes to pop into view.</param>
/// <param name="FadeInSeconds">How long the icon takes to appear when a creature is cast.</param>
/// <param name="FadeOutSeconds">How long it takes to disappear when the turn ends.</param>
/// <param name="Scale">Shrinks or enlarges the whole icon, positions included.</param>
/// <param name="OpacityFraction">How solid the icon is when fully faded in.</param>
/// <param name="Pieces">The images, drawn in order.</param>
internal sealed record SleepStyle(float CycleSeconds, float PopFraction, float FadeInSeconds, float FadeOutSeconds,
    float Scale, float OpacityFraction, SleepPiece[] Pieces);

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
/// <param name="CardBack">The back of an opponent's card.</param>
internal sealed record CornerStyle(int Card, int Slot, int CardBack);

/// <summary>A spell's animation, such as AppData/Effects/Fireball/Fireball.json. Sizes are design pixels.</summary>
/// <param name="FlightSeconds">How long the projectile takes to reach its target.</param>
/// <param name="ArcHeight">How far its path bows upward.</param>
/// <param name="Projectile">What flies.</param>
/// <param name="Trail">What it leaves behind.</param>
/// <param name="ExplosionSeconds">How long the burst at the target lasts.</param>
/// <param name="Bursts">The images that swell and fade at the target, drawn in order.</param>
/// <param name="Sparks">The pieces thrown outward.</param>
/// <param name="ElectricArc">Optional electrical discharge drawn between the hand and target.</param>
/// <param name="ImpactSound">Optional WAV file played when the spell hits.</param>
internal sealed record SpellEffect(
    float FlightSeconds, float ArcHeight, ProjectileStyle? Projectile, TrailStyle? Trail,
    float ExplosionSeconds, BurstStyle[] Bursts, SparkStyle? Sparks, ElectricArcStyle? ElectricArc = null,
    string? ImpactSound = null);

/// <summary>A flickering discharge with a bright core and a colored halo.</summary>
/// <param name="LengthFraction">How much of the hand-to-target path the charge occupies.</param>
/// <param name="Width">Width of the luminous core in design pixels.</param>
/// <param name="ImpactRadius">How far the discharge reaches around the target.</param>
/// <param name="CoreColor">Color at the center of the discharge.</param>
/// <param name="GlowColor">Color around the core.</param>
/// <param name="BranchDepth">How many levels of branches the main strike can grow.</param>
internal sealed record ElectricArcStyle(
    float LengthFraction, float Width, float ImpactRadius, Color CoreColor, Color GlowColor, int BranchDepth = 1);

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
internal sealed record TrailStyle(string Image, int Count, float SpacingSeconds, float Size);

/// <summary>One swelling image of an explosion.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="StartSize">Its width as it appears.</param>
/// <param name="EndSize">Its width as it vanishes.</param>
/// <param name="DelaySeconds">How long after the impact it appears.</param>
/// <param name="TurnDegrees">How far it turns while it shows.</param>
/// <param name="DurationSeconds">How long it shows, or zero to use the rest of the explosion.</param>
internal sealed record BurstStyle(
    string Image, float StartSize, float EndSize, float DelaySeconds, float TurnDegrees, float DurationSeconds = 0);

/// <summary>The sparks thrown out by an explosion.</summary>
/// <param name="Image">The image's path inside AppData.</param>
/// <param name="Count">The number of sparks.</param>
/// <param name="Distance">About how far they travel.</param>
/// <param name="Size">Their width as they start.</param>
internal sealed record SparkStyle(string Image, int Count, float Distance, float Size);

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
/// <param name="CardBack">The back of an opponent's card.</param>
/// <param name="Attacking">The attacking card.</param>
/// <param name="Hit">What took the hit.</param>
/// <param name="Button">A button.</param>
internal sealed record BorderStyle(
    int Slot, int Card, int CardBack, int Attacking, int Hit, int Button);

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
internal sealed record CardStyle(
    float InsetFraction, int AccentTop, int AccentThickness, int TypeTop, int DetailTextSize,
    int DetailLineHeight, int NameTextSize, int NameLineHeight, int NameLines, int DescriptionLines,
    int BottomMargin);
/// <summary>The words on a button.</summary>
/// <param name="TextSize">The text size.</param>
/// <param name="TextMargin">The space kept clear on each side.</param>
internal sealed record ButtonStyle(int TextSize, int TextMargin);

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
    Color OverlayText);

/// <summary>The colours of cards.</summary>
/// <param name="Face">A card's face.</param>
/// <param name="Spent">The face of a creature that cannot attack yet.</param>
/// <param name="Dimmed">The face of a card that cannot be cast, or was just destroyed.</param>
/// <param name="Edge">A card's edge.</param>
/// <param name="Back">The back of an opponent's card.</param>
/// <param name="Text">The name and numbers.</param>
/// <param name="Muted">The description, and the words of a dimmed card.</param>
/// <param name="CreatureAccent">A creature's bar and type line.</param>
/// <param name="SpellAccent">A spell's bar and type line.</param>
/// <param name="Ready">The edge and label of a creature that can attack.</param>
/// <param name="Selected">The edge and bar of the card being dragged.</param>
/// <param name="Damaged">The defense of a damaged creature.</param>
/// <param name="Boosted">The defense of a creature with more than printed.</param>
internal sealed record CardColors(
    Color Face, Color Spent, Color Dimmed, Color Edge, Color Back, Color Text, Color Muted,
    Color CreatureAccent, Color SpellAccent, Color Ready, Color Selected, Color Damaged, Color Boosted);

/// <summary>Sizes and positions on the board, in design pixels.</summary>
/// <param name="SlotWidth">The width of a slot.</param>
/// <param name="SlotHeight">The height of a slot.</param>
/// <param name="SlotGap">The space between slots.</param>
/// <param name="OpponentSlotsY">The top of the opponent's slots.</param>
/// <param name="PlayerSlotsY">The top of the player's slots.</param>
/// <param name="HandY">The top of the player's hand.</param>
/// <param name="HandCardWidth">The width of a card in hand.</param>
/// <param name="HandCardHeight">The height of a card in hand.</param>
/// <param name="HandGap">The space between cards in a hand.</param>
/// <param name="HandMaxWidth">The width past which cards in a hand overlap.</param>
/// <param name="OpponentHandY">The top of the opponent's hand.</param>
/// <param name="OpponentCardWidth">The width of an opponent's card back.</param>
/// <param name="OpponentCardHeight">The height of an opponent's card back.</param>
/// <param name="MessageY">The centre of the message line.</param>
/// <param name="SidePanelX">The left of the portraits' column.</param>
/// <param name="SidePanelWidth">The width of that column.</param>
/// <param name="PortraitSize">The width and height of a portrait.</param>
/// <param name="EndTurnButton">The End Turn button.</param>
/// <param name="PlayAgainButton">The Play Again button.</param>
internal sealed record BoardLayout(
    int SlotWidth,
    int SlotHeight,
    int SlotGap,
    int OpponentSlotsY,
    int PlayerSlotsY,
    int HandY,
    int HandCardWidth,
    int HandCardHeight,
    int HandGap,
    int HandMaxWidth,
    int OpponentHandY,
    int OpponentCardWidth,
    int OpponentCardHeight,
    int MessageY,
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
internal sealed record BoardTiming(float OpponentActionSeconds, float AttackSeconds);

/// <summary>Words shown on the board. Names in {braces} are filled in by the game.</summary>
/// <param name="Life">A side's life.</param>
/// <param name="ManaWell">A side's Mana Well.</param>
/// <param name="Mana">Mana left and the well, when casting spends mana.</param>
/// <param name="Deck">Cards left in a deck.</param>
/// <param name="Discard">Cards in a discard pile.</param>
/// <param name="EndTurn">The End Turn button.</param>
/// <param name="PlayAgain">The Play Again button.</param>
/// <param name="NextBattle">The button after a win with another opponent waiting.</param>
/// <param name="YourTurn">The prompt on the player's turn.</param>
/// <param name="ChooseSlot">The prompt while dragging a creature.</param>
/// <param name="TooExpensive">Why a costly card cannot be cast.</param>
/// <param name="BoardFull">Why no card can be cast on a full board.</param>
/// <param name="OpponentTurn">Shown during the computer's turn.</param>
/// <param name="DirectHit">An attack on a side's life.</param>
/// <param name="Destroys">An attack that destroys its blocker.</param>
/// <param name="Blocks">An attack its blocker survives.</param>
/// <param name="ChooseTarget">The prompt while dragging a spell.</param>
/// <param name="NoTarget">Why a spell cannot be cast with no enemy creature.</param>
/// <param name="SpellHits">A spell its target survives.</param>
/// <param name="SpellDestroys">A spell that destroys its target.</param>
/// <param name="ChooseAlly">The prompt while dragging a defensive spell.</param>
/// <param name="NoAlly">Why a defensive spell cannot be cast with no creature of one's own.</param>
/// <param name="SpellShields">A defensive spell, once cast.</param>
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
    string YourTurn,
    string ChooseSlot,
    string TooExpensive,
    string BoardFull,
    string OpponentTurn,
    string DirectHit,
    string Destroys,
    string Blocks,
    string ChooseTarget,
    string NoTarget,
    string SpellHits,
    string SpellDestroys,
    string ChooseAlly,
    string NoAlly,
    string SpellShields,
    string CreatureType,
    string SpellType,
    string Stats,
    string DamageSummary,
    string BonusSummary,
    string Ready,
    string Victory,
    string Defeat,
    string OutOfLife,
    string OutOfCards);
