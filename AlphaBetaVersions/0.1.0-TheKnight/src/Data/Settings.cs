// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ShovelchickGames.Startup;
using TheKnight.Rules;

namespace TheKnight.Data;

// The shapes of the JSON files in AppData.

/// <summary>AppData/Game.json</summary>
/// <param name="WindowTitle">The window's title.</param>
/// <param name="WindowWidth">The window's width in pixels.</param>
/// <param name="WindowHeight">The window's height in pixels.</param>
internal sealed record GameSettings(string WindowTitle, int WindowWidth, int WindowHeight);

/// <summary>AppData/Input.json</summary>
/// <param name="Skip">What skips the intro.</param>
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

/// <summary>AppData/TitleScreen/TitleScreen.json</summary>
/// <param name="BackgroundColor">The screen's colour.</param>
/// <param name="TopWordImage">The image of the upper word.</param>
/// <param name="MainWordImage">The image of the main word.</param>
/// <param name="MainWordWidthFraction">The main word's width as a part of the window's.</param>
/// <param name="MaxHeightFraction">The most of the window's height the title may take.</param>
/// <param name="WordGapFraction">The gap between the words as a part of the upper word's height.</param>
/// <param name="PlayButton">The Play button.</param>
internal sealed record TitleSettings(
    Color BackgroundColor,
    string TopWordImage,
    string MainWordImage,
    float MainWordWidthFraction,
    float MaxHeightFraction,
    float WordGapFraction,
    PlayButtonSettings PlayButton);

/// <summary>The Play button on the title screen.</summary>
/// <param name="Image">The button's image.</param>
/// <param name="DelaySeconds">How long the title shows before the button appears.</param>
/// <param name="HeightFraction">The button's height as a part of the window's.</param>
/// <param name="MaxSpaceFraction">The most of the space under the title the button may take.</param>
internal sealed record PlayButtonSettings(
    string Image, float DelaySeconds, float HeightFraction, float MaxSpaceFraction);

/// <summary>AppData/Match.json</summary>
/// <param name="Player">The player's side.</param>
/// <param name="Opponent">The computer's side.</param>
internal sealed record MatchSettings(SideSettings Player, SideSettings Opponent);

/// <summary>Who plays a side, and with which cards. The values are paths inside AppData.</summary>
/// <param name="Character">The character or mob data file.</param>
/// <param name="Portrait">The portrait image.</param>
/// <param name="Cards">The card list file.</param>
/// <param name="Deck">The deck file.</param>
internal sealed record SideSettings(string Character, string Portrait, string Cards, string Deck);

/// <summary>A data file in an Actor or Mob folder.</summary>
/// <param name="Name">The name shown on the board.</param>
/// <param name="Description">A short description.</param>
/// <param name="Title">An epithet, if there is one.</param>
/// <param name="Biography">The longer story, if there is one.</param>
/// <param name="Behavior">How it plays as the computer opponent. Required for the opponent.</param>
internal sealed record CharacterData(
    string Name,
    string Description,
    string? Title = null,
    string? Biography = null,
    OpponentBehavior? Behavior = null);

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
/// <param name="DesignWidth">The width the layout is made for.</param>
/// <param name="DesignHeight">The height the layout is made for.</param>
/// <param name="Colors">The board's colours.</param>
/// <param name="Layout">Where things go.</param>
/// <param name="Timing">How fast the computer plays.</param>
/// <param name="Text">The words shown.</param>
/// <param name="Style">Text sizes, borders and spacing.</param>
internal sealed record BoardSettings(
    string Font,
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
/// <param name="Card">The face of a card.</param>
/// <param name="Button">The words on a button.</param>
/// <param name="Result">The end of game overlay.</param>
internal sealed record BoardStyle(
    int MessageTextSize,
    int DividerThickness,
    PanelStyle Panel,
    BorderStyle Borders,
    CardStyle Card,
    ButtonStyle Button,
    ResultStyle Result);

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
/// <param name="Target">An empty slot the chosen card can go in.</param>
/// <param name="Card">A card.</param>
/// <param name="CardBack">The back of an opponent's card.</param>
/// <param name="Selected">The chosen card.</param>
/// <param name="Attacking">The attacking card.</param>
/// <param name="Hit">What took the hit.</param>
/// <param name="Button">A button.</param>
internal sealed record BorderStyle(
    int Slot, int Target, int Card, int CardBack, int Selected, int Attacking, int Hit, int Button);

/// <summary>The face of a card.</summary>
/// <param name="NameTextSize">The card's name.</param>
/// <param name="NameMargin">The space kept clear on each side of the name.</param>
/// <param name="BadgeWidthFraction">A number badge's size as a part of the card's width.</param>
/// <param name="BadgeMargin">The space between a badge and the card's edges.</param>
/// <param name="BadgeTextFraction">A badge's number size as a part of the badge.</param>
internal sealed record CardStyle(
    int NameTextSize, int NameMargin, float BadgeWidthFraction, int BadgeMargin, float BadgeTextFraction);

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
/// <param name="Divider">The middle line and card borders.</param>
/// <param name="Slot">The border of an empty slot.</param>
/// <param name="Card">A card's face.</param>
/// <param name="CardText">A card's name.</param>
/// <param name="CardDimmed">A card that cannot be cast or was just destroyed.</param>
/// <param name="CardBack">The back of an opponent's card.</param>
/// <param name="Selected">The chosen card and the slots it can go in.</param>
/// <param name="Attacking">The border of the attacking card.</param>
/// <param name="Hit">The border of what took the hit.</param>
/// <param name="Cost">The casting cost badge.</param>
/// <param name="Attack">The attack badge.</param>
/// <param name="Defense">The defense badge.</param>
/// <param name="BadgeText">The numbers on the badges.</param>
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
    Color Card,
    Color CardText,
    Color CardDimmed,
    Color CardBack,
    Color Selected,
    Color Attacking,
    Color Hit,
    Color Cost,
    Color Attack,
    Color Defense,
    Color BadgeText,
    Color Text,
    Color Button,
    Color ButtonText,
    Color Overlay,
    Color OverlayText);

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
/// <param name="YourTurn">The prompt on the player's turn.</param>
/// <param name="ChooseSlot">The prompt after choosing a card.</param>
/// <param name="TooExpensive">Why a costly card cannot be cast.</param>
/// <param name="BoardFull">Why no card can be cast on a full board.</param>
/// <param name="OpponentTurn">Shown during the computer's turn.</param>
/// <param name="DirectHit">An attack on a side's life.</param>
/// <param name="Destroys">An attack that destroys its blocker.</param>
/// <param name="Blocks">An attack its blocker survives.</param>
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
    string YourTurn,
    string ChooseSlot,
    string TooExpensive,
    string BoardFull,
    string OpponentTurn,
    string DirectHit,
    string Destroys,
    string Blocks,
    string Victory,
    string Defeat,
    string OutOfLife,
    string OutOfCards);
