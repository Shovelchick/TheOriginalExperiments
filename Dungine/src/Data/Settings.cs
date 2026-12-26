// 261207_code
// 261207_documentation

using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ShovelchickGames.Startup;

namespace Dungine.Data;

// The shapes of the JSON files in AppData.

/// <summary>AppData/Game/Game.json</summary>
/// <param name="WindowTitle">The window's title.</param>
/// <param name="StartWindowWidth">The fixed window's width in pixels, for the intros and the title screen.</param>
/// <param name="StartWindowHeight">The fixed window's height in pixels.</param>
/// <param name="WindowWidth">The width in pixels the window takes when play begins.</param>
/// <param name="WindowHeight">The height in pixels the window takes when play begins.</param>
/// <param name="MinWindowWidth">The least width the window can be resized to.</param>
/// <param name="MinWindowHeight">The least height the window can be resized to.</param>
/// <param name="PreferencesFolder">The name of the folder, in the player's application-data folder, that holds their saved preferences.</param>
internal sealed record GameSettings(
    string WindowTitle, int StartWindowWidth, int StartWindowHeight,
    int WindowWidth, int WindowHeight, int MinWindowWidth, int MinWindowHeight, string PreferencesFolder)
{
    /// <summary>Checks that every window size is above zero, since the window's shape is worked out from them.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A size is zero or less.</exception>
    public GameSettings Validate(string file) =>
        StartWindowWidth > 0 && StartWindowHeight > 0 && WindowWidth > 0 && WindowHeight > 0
        && MinWindowWidth > 0 && MinWindowHeight > 0
            ? this
            : throw new InvalidDataException($"{file}: every window width and height must be above 0.");
}

/// <summary>AppData/Game/Input.json</summary>
/// <param name="Skip">The keys and buttons that skip the intro, which a click also does.</param>
/// <param name="Quit">What closes the game.</param>
/// <param name="FullScreen">What switches between the window and full screen, once play has begun.</param>
/// <param name="Confirm">What answers yes to a question the game asks.</param>
/// <param name="Cancel">What answers no to a question the game asks.</param>
internal sealed record InputSettings(
    InputBinding Skip, InputBinding Quit, InputBinding FullScreen, InputBinding Confirm, InputBinding Cancel);

/// <summary>AppData/Game/Dialog.json: the questions the game asks, such as whether to leave the game.</summary>
/// <param name="Font">The font settings file for the words.</param>
/// <param name="DesignWidth">The width of the area the sizes below are written for, which scales to the window.</param>
/// <param name="DesignHeight">The height of that area.</param>
/// <param name="DimColor">The colour the screen behind the question is darkened with.</param>
/// <param name="DimOpacityFraction">How strongly, 0 to 1.</param>
/// <param name="Panel">The box the question is in.</param>
/// <param name="Message">The question's words.</param>
/// <param name="Button">The two answer buttons.</param>
/// <param name="Dialogs">The questions, by the name Game/Flow.json gives a screen.</param>
internal sealed record DialogSettings(
    string Font, int DesignWidth, int DesignHeight, Color DimColor, float DimOpacityFraction,
    DialogPanel Panel, DialogMessage Message, DialogButton Button, Dictionary<string, DialogText> Dialogs)
{
    /// <summary>Checks that the design size is above zero.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The design size is zero or less.</exception>
    public DialogSettings Validate(string file) =>
        DesignWidth > 0 && DesignHeight > 0
            ? this
            : throw new InvalidDataException($"{file}: \"designWidth\" and \"designHeight\" must be above 0.");
}

/// <summary>The box a question is in, in design pixels.</summary>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Color">The fill.</param>
/// <param name="BorderColor">The outline's colour.</param>
/// <param name="BorderWidth">The outline's width.</param>
/// <param name="CornerRadius">The corner radius.</param>
internal sealed record DialogPanel(int Width, int Height, Color Color, Color BorderColor, int BorderWidth, int CornerRadius);

/// <summary>A question's words, in design pixels.</summary>
/// <param name="Size">The text size.</param>
/// <param name="Color">The colour.</param>
/// <param name="Top">The space between the box's top and the first line.</param>
/// <param name="MaxWidth">The width a line is wrapped to.</param>
/// <param name="MaxLines">The most lines.</param>
internal sealed record DialogMessage(int Size, Color Color, int Top, int MaxWidth, int MaxLines);

/// <summary>The yes and no buttons, in design pixels.</summary>
/// <param name="Width">The width of each.</param>
/// <param name="Height">The height of each.</param>
/// <param name="Gap">The space between them.</param>
/// <param name="BottomMargin">The space between them and the box's bottom.</param>
/// <param name="TextSize">The size of their words.</param>
/// <param name="CornerRadius">The corner radius.</param>
/// <param name="ConfirmColor">The yes button's fill.</param>
/// <param name="ConfirmHoverColor">Its fill under the pointer.</param>
/// <param name="ConfirmTextColor">Its words.</param>
/// <param name="CancelColor">The no button's fill.</param>
/// <param name="CancelHoverColor">Its fill under the pointer.</param>
/// <param name="CancelTextColor">Its words.</param>
internal sealed record DialogButton(
    int Width, int Height, int Gap, int BottomMargin, int TextSize, int CornerRadius,
    Color ConfirmColor, Color ConfirmHoverColor, Color ConfirmTextColor,
    Color CancelColor, Color CancelHoverColor, Color CancelTextColor);

/// <summary>What the game does when a question is answered yes.</summary>
internal enum DialogAction
{
    /// <summary>The game ends.</summary>
    ExitGame,
    /// <summary>The match is given up and the title screen comes back.</summary>
    ReturnToTitle
}

/// <summary>One question's words.</summary>
/// <param name="Message">The question.</param>
/// <param name="Confirm">The yes button's label.</param>
/// <param name="Cancel">The no button's label.</param>
/// <param name="OnConfirm">What the game does on yes.</param>
internal sealed record DialogText(string Message, string Confirm, string Cancel, DialogAction OnConfirm);

/// <summary>The keys and gamepad buttons for one action.</summary>
/// <param name="Keys">The keyboard keys.</param>
/// <param name="Buttons">The gamepad buttons.</param>
/// <param name="Chords">Optional groups of keys that act together: the action is held when every key of a group is down, such as Control, Command and F.</param>
internal sealed record InputBinding(Keys[] Keys, Buttons[] Buttons, Keys[][]? Chords = null)
{
    /// <summary>Checks whether the action is held.</summary>
    /// <param name="keyboard">The keyboard state.</param>
    /// <param name="gamePad">The gamepad state.</param>
    /// <returns><see langword="true"/> if any of its keys or buttons is down, or all the keys of one of its chords.</returns>
    public bool IsDown(KeyboardState keyboard, GamePadState gamePad) =>
        Array.Exists(Keys, keyboard.IsKeyDown) || Array.Exists(Buttons, gamePad.IsButtonDown)
        || (Chords?.Any(chord => chord.Length > 0 && Array.TrueForAll(chord, keyboard.IsKeyDown)) ?? false);
}

/// <summary>AppData/Game/SGIntro/SGIntro.json</summary>
/// <param name="HoldSeconds">How long the last frame is held.</param>
/// <param name="FadeSeconds">How long the fade takes.</param>
/// <param name="FadeColor">The colour faded to.</param>
/// <param name="Ident">The animation itself.</param>
/// <param name="Music">Optional WAV cue played during the studio intro.</param>
internal sealed record StudioIntroSettings(
    float HoldSeconds, float FadeSeconds, Color FadeColor, ShovelchickIntroSettings Ident, string? Music = null);

/// <summary>AppData/Game/StudioLogo/StudioLogo.json</summary>
/// <param name="Images">The images shown in order, each as large as fits and centred; each slides off to the left as the next slides in from the right.</param>
/// <param name="HoldSeconds">How long each image stays on screen.</param>
/// <param name="SlideSeconds">How long the slide from one image to the next takes.</param>
/// <param name="BackgroundColor">The colour that fills the rest of the screen behind every image; each image's top-left pixel when left out.</param>
internal sealed record StudioLogoSettings(string[] Images, float HoldSeconds, float SlideSeconds, Color? BackgroundColor = null);

/// <summary>AppData/Dungine/Dungine.json</summary>
/// <param name="Frames">A ZIP archive of JPEG frames, named in playback order.</param>
/// <param name="FramesPerSecond">The rate at which the frames were extracted.</param>
/// <param name="Sound">The WAV soundtrack.</param>
/// <param name="BarColor">The colour of the bars beside a picture that does not fill the window.</param>
/// <param name="SmoothFromFrame">The zero-based frame where smooth scaling begins, if configured.</param>
internal sealed record DungineSettings(
    string Frames, double FramesPerSecond, string Sound, Color BarColor, int? SmoothFromFrame = null);

/// <summary>AppData/Game/TitleScreen/TitleScreen.json</summary>
/// <param name="BackgroundColor">The screen's colour.</param>
/// <param name="Title">The title, one line centred on the screen.</param>
/// <param name="TitleFont">The font file of the title.</param>
/// <param name="TitleColor">The title's colour.</param>
/// <param name="TitleHeightFraction">The title's text size as a part of the window's height.</param>
/// <param name="MaxTitleWidthFraction">The most of the window's width the title may take; a wider one is shrunk.</param>
/// <param name="MenuButtons">The row of buttons under the title.</param>
/// <param name="AppearanceSound">Optional WAV file played when the title appears.</param>
internal sealed record TitleSettings(
    Color BackgroundColor,
    string Title,
    string TitleFont,
    Color TitleColor,
    float TitleHeightFraction,
    float MaxTitleWidthFraction,
    MenuButtonsSettings MenuButtons,
    string? AppearanceSound = null);

/// <summary>What pressing a title-screen menu button does.</summary>
internal enum TitleAction
{
    /// <summary>Nothing yet: the button is a placeholder.</summary>
    None,

    /// <summary>Starts a new game (the New Game button): leads to the screen after the title screen in <c>Game/Flow.json</c>.</summary>
    Play,

    /// <summary>Asks to leave the game, with the question Esc asks on this screen (<c>Game/Flow.json</c>).</summary>
    Quit,
}

/// <summary>One button of the title screen's menu.</summary>
/// <param name="Text">The words on the button.</param>
/// <param name="Action">What pressing it does; left out, it does nothing yet.</param>
internal sealed record MenuButton(string Text, TitleAction Action = TitleAction.None);

/// <summary>The row of buttons on the title screen: New Game and the others, all of one size and style.</summary>
/// <param name="Font">The font file of the words.</param>
/// <param name="DelaySeconds">How long the title shows before the buttons appear.</param>
/// <param name="HeightFraction">Each button's height as a part of the window's.</param>
/// <param name="MaxSpaceFraction">The most of the space under the title the buttons' height may take.</param>
/// <param name="GapFraction">The gap between buttons as a part of a button's height.</param>
/// <param name="MaxRowWidthFraction">The most of the window's width the whole row may take.</param>
/// <param name="Fill">The buttons' colour.</param>
/// <param name="TextColor">The words' colour.</param>
/// <param name="Buttons">The buttons, from the left.</param>
internal sealed record MenuButtonsSettings(
    string Font, float DelaySeconds, float HeightFraction, float MaxSpaceFraction, float GapFraction,
    float MaxRowWidthFraction, Color Fill, Color TextColor, MenuButton[] Buttons);

/// <summary>A screen that holds a line of words and a button, until the real screen is made: Game/Intro/Intro.json and Game/DungeonIntro/DungeonIntro.json.</summary>
/// <param name="Font">The font file of the words.</param>
/// <param name="Message">The words shown in the middle of the window.</param>
/// <param name="BackgroundColor">The window's colour.</param>
/// <param name="TextColor">The colour of the words and the button's text.</param>
/// <param name="MessageHeightFraction">The words' height as a part of the window's.</param>
/// <param name="ButtonText">The words on the button at the bottom centre.</param>
/// <param name="ButtonHeightFraction">The button text's height as a part of the window's.</param>
/// <param name="ButtonBottomFraction">The gap between the button and the window's bottom as a part of the window's height.</param>
internal sealed record PlaceholderSettings(
    string Font, string Message, Color BackgroundColor, Color TextColor, float MessageHeightFraction,
    string ButtonText, float ButtonHeightFraction, float ButtonBottomFraction);

/// <summary>AppData/DungeonCrawler/UI/DungeonCrawlerUI.json: the dungeon crawler's screen. Positions and sizes are in design pixels.</summary>
/// <param name="Floor">The floor file the party starts on.</param>
/// <param name="BlankFloor">The floor made if floor 1's file is the one to start on and is not there.</param>
/// <param name="Question">The question in Game/Dialog.json that Esc and the window's Close button ask here.</param>
/// <param name="DesignWidth">The width of the area the positions are written for, which scales to the window.</param>
/// <param name="DesignHeight">The height of that area.</param>
/// <param name="Font">The font settings file for the words.</param>
/// <param name="BackgroundColor">The screen behind the panels.</param>
/// <param name="PanelColor">The fill of the panels.</param>
/// <param name="PanelBorderColor">The panels' outline.</param>
/// <param name="TextColor">The words.</param>
/// <param name="DimTextColor">Older messages and headings.</param>
/// <param name="View">The first-person view.</param>
/// <param name="Log">The message log.</param>
/// <param name="Party">The party's portraits.</param>
/// <param name="Compass">The box that says which way the party faces.</param>
/// <param name="DebugMap">The top-down map of the level, drawn only in debug mode.</param>
/// <param name="Text">The words on the screen.</param>
/// <param name="Keys">The keys and gamepad buttons that move the party.</param>
internal sealed record DungeonSettings(
    string Floor, BlankFloorSettings BlankFloor, string Question, int DesignWidth, int DesignHeight, string Font, Color BackgroundColor,
    Color PanelColor, Color PanelBorderColor, Color TextColor, Color DimTextColor, DungeonViewSettings View,
    DungeonLogSettings Log, DungeonPartySettings Party, DungeonCompassSettings Compass, DungeonDebugMapSettings DebugMap,
    DungeonText Text, DungeonKeys Keys)
{
    /// <summary>Checks the sizes and counts that the screen cannot work without.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A size, depth, distance or count is out of range.</exception>
    public DungeonSettings Validate(string file)
    {
        if (DesignWidth <= 0 || DesignHeight <= 0)
            throw new InvalidDataException($"{file}: \"designWidth\" and \"designHeight\" must be above 0.");
        if (View.Width <= 0 || View.Height <= 0 || View.Depth is < 1 or > 8)
            throw new InvalidDataException($"{file}: the view needs a size above 0 and a \"depth\" from 1 to 8.");
        if (View.NearDistance is <= 0 or > 1 || View.SideShadeFraction is < 0 or > 1)
            throw new InvalidDataException($"{file}: \"nearDistance\" must be above 0 and at most 1, and \"sideShadeFraction\" from 0 to 1.");
        if (string.IsNullOrWhiteSpace(View.StoneTexture))
            throw new InvalidDataException($"{file}: \"stoneTexture\" must name the wall image.");
        if (View.EditorCorner < 1)
            throw new InvalidDataException($"{file}: \"editorCorner\" must be above 0.");
        if (string.IsNullOrWhiteSpace(BlankFloor.Name) || BlankFloor.Width < 1 || BlankFloor.Height < 1)
            throw new InvalidDataException($"{file}: \"blankFloor\" needs a \"name\" and a \"width\" and \"height\" above 0.");
        if (Log.Lines < 1 || Party.Members.Length == 0)
            throw new InvalidDataException($"{file}: the log needs at least one line and the party at least one member.");
        return this;
    }
}

/// <summary>AppData/DungeonCrawler/Dungeon.json: the limits of a dungeon, which the crawler and the map editor share.</summary>
/// <param name="MaxFloorSize">The most cells a floor can be across or down; the editor's square grid is this size.</param>
internal sealed record DungeonLimits(int MaxFloorSize)
{
    /// <summary>The file inside AppData.</summary>
    public const string File = "DungeonCrawler/Dungeon.json";

    /// <summary>Reads and checks the limits.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <returns>The limits.</returns>
    /// <exception cref="InvalidDataException">The file is wrong.</exception>
    public static DungeonLimits Load(GameData data)
    {
        DungeonLimits limits = data.Load<DungeonLimits>(File);
        return limits.MaxFloorSize >= 1 ? limits : throw new InvalidDataException($"{File}: \"maxFloorSize\" must be at least 1.");
    }
}

/// <summary>The blank floor made when there is no floor 1.</summary>
/// <param name="Name">The floor's name.</param>
/// <param name="Width">The number of cells across.</param>
/// <param name="Height">The number of cells down.</param>
internal sealed record BlankFloorSettings(string Name, int Width, int Height);

/// <summary>The first-person view of the dungeon.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Depth">How many cells ahead are drawn.</param>
/// <param name="NearDistance">How far from the party a cell fills the view's height, as a part of a cell: smaller shows more of the walls beside the party.</param>
/// <param name="CeilingColor">The ceiling, near the party.</param>
/// <param name="FloorColor">The floor, near the party.</param>
/// <param name="WallColor">The tint of wall faces that look at the party.</param>
/// <param name="DoorColor">The wood of the doors, of every kind.</param>
/// <param name="DoorIronColor">The hinges, studs and ring of a door.</param>
/// <param name="DoorFrameColor">The dressed stone round a doorway.</param>
/// <param name="SignColor">The wood of a message's sign, on a wall or on a signpost.</param>
/// <param name="SignBorderColor">The edge of the sign.</param>
/// <param name="SignWritingColor">The writing on the sign.</param>
/// <param name="PostColor">The post of a signpost.</param>
/// <param name="SideShadeFraction">How bright the sides of walls are, as a part of <paramref name="WallColor"/>.</param>
/// <param name="FogColor">The colour everything fades to with distance.</param>
/// <param name="StoneTexture">The wall texture path inside AppData.</param>
/// <param name="EditorCorner">The side, in design pixels, of the square in the view's upper-left corner that opens the map editor in Design Mode.</param>
internal sealed record DungeonViewSettings(
    int X, int Y, int Width, int Height, int Depth, float NearDistance, Color CeilingColor, Color FloorColor,
    Color WallColor, Color DoorColor, Color DoorIronColor, Color DoorFrameColor, float SideShadeFraction, Color FogColor, string StoneTexture, Color SignColor,
    Color SignBorderColor, Color SignWritingColor, Color PostColor, int EditorCorner)
{
    /// <summary>The view's area.</summary>
    public Rectangle Bounds => new(X, Y, Width, Height);
}

/// <summary>The message log under the view.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="TextSize">The size of the words.</param>
/// <param name="Lines">How many messages show, the newest at the bottom.</param>
internal sealed record DungeonLogSettings(int X, int Y, int Width, int Height, int TextSize, int Lines)
{
    /// <summary>The log's area.</summary>
    public Rectangle Bounds => new(X, Y, Width, Height);
}

/// <summary>The party's portraits, one box each from the top down.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge of the first box.</param>
/// <param name="Width">The width of a box.</param>
/// <param name="MemberHeight">The height of a box.</param>
/// <param name="Gap">The space between boxes.</param>
/// <param name="NameSize">The size of the names.</param>
/// <param name="Members">The party, in order.</param>
internal sealed record DungeonPartySettings(
    int X, int Y, int Width, int MemberHeight, int Gap, int NameSize, DungeonPartyMember[] Members);

/// <summary>One member of the party.</summary>
/// <param name="Character">The character's data file, which gives the name.</param>
/// <param name="Portrait">The portrait image.</param>
internal sealed record DungeonPartyMember(string Character, string Portrait);

/// <summary>The box that says which way the party faces.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="TextSize">The size of the words.</param>
internal sealed record DungeonCompassSettings(int X, int Y, int Width, int Height, int TextSize)
{
    /// <summary>The box's area.</summary>
    public Rectangle Bounds => new(X, Y, Width, Height);
}

/// <summary>
/// The top-down map of the current level, drawn in debug mode where the movement buttons used to be. Each cell of the
/// map is a square, as large as will fit inside the area, and the map sits in the middle of it.
/// </summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Padding">The space between the area's edge and the map.</param>
/// <param name="FloorColor">An open cell.</param>
/// <param name="WallColor">A wall cell, and the walls between cells.</param>
/// <param name="DoorColor">A door between cells.</param>
/// <param name="OneWayColor">A one-way door between cells.</param>
/// <param name="PartyColor">The cell the party stands in.</param>
/// <param name="FacingColor">The mark on the side of the party's cell that it faces.</param>
internal sealed record DungeonDebugMapSettings(
    int X, int Y, int Width, int Height, int Padding, Color FloorColor, Color WallColor, Color DoorColor, Color OneWayColor,
    Color PartyColor, Color FacingColor)
{
    /// <summary>The area's bounds.</summary>
    public Rectangle Bounds => new(X, Y, Width, Height);
}

/// <summary>The words on the dungeon screen.</summary>
/// <param name="North">The name of north.</param>
/// <param name="East">The name of east.</param>
/// <param name="South">The name of south.</param>
/// <param name="West">The name of west.</param>
/// <param name="Facing">The word before the direction.</param>
/// <param name="Bump">The message when a step runs into a wall.</param>
/// <param name="Ascend">The message on climbing to the floor above; <c>{0}</c> is its name.</param>
/// <param name="SealedDown">The message when a down stair leads to a floor that is not there.</param>
internal sealed record DungeonText(
    string North, string East, string South, string West, string Facing, string Bump, string Ascend, string SealedDown)
{
    /// <summary>The name of a direction.</summary>
    /// <param name="facing">The direction.</param>
    /// <returns>Its name.</returns>
    public string NameOf(Rules.Facing facing) => facing switch
    {
        Rules.Facing.North => North,
        Rules.Facing.East => East,
        Rules.Facing.South => South,
        _ => West,
    };
}

/// <summary>The keys and gamepad buttons for each move in the dungeon.</summary>
/// <param name="Forward">Step forward.</param>
/// <param name="Back">Step back.</param>
/// <param name="StrafeLeft">Step left.</param>
/// <param name="StrafeRight">Step right.</param>
/// <param name="TurnLeft">Turn left.</param>
/// <param name="TurnRight">Turn right.</param>
internal sealed record DungeonKeys(
    InputBinding Forward, InputBinding Back, InputBinding StrafeLeft, InputBinding StrafeRight, InputBinding TurnLeft,
    InputBinding TurnRight)
{
    /// <summary>Each move with its binding.</summary>
    public (DungeonMove Move, InputBinding Binding)[] All =>
    [
        (DungeonMove.Forward, Forward), (DungeonMove.Back, Back), (DungeonMove.StrafeLeft, StrafeLeft),
        (DungeonMove.StrafeRight, StrafeRight), (DungeonMove.TurnLeft, TurnLeft), (DungeonMove.TurnRight, TurnRight),
    ];
}

/// <summary>AppData/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json: the Dungeon Crawler Map Editor shown in Design Mode. Sizes are fractions of the window.</summary>
/// <param name="WindowWidth">The width the window takes while the editor is open, if the desktop has room.</param>
/// <param name="WindowHeight">The height the window takes while the editor is open, if the desktop has room.</param>
/// <param name="FloorsFolder">The folder inside AppData whose floor files the floor list shows, and Save, the + and - buttons write to.</param>
/// <param name="MobsFolder">The folder inside AppData with a folder for each mob, which a combat square picks from.</param>
/// <param name="Question">The question in Game/Dialog.json that Esc and the window's Close button ask here.</param>
/// <param name="Font">The font settings file for the words.</param>
/// <param name="Text">The words on the screen.</param>
/// <param name="ButtonWidthFraction">The Save button's width as a part of the space to the left of the grid.</param>
/// <param name="ButtonHeightFraction">A button's height as a part of the window's height.</param>
/// <param name="ButtonTextFraction">The size of a button's words as a part of its height.</param>
/// <param name="LabelTextFraction">The size of the message above the Save button as a part of the window's height.</param>
/// <param name="InfoTextFraction">The size of the cell information as a part of the window's height.</param>
/// <param name="FloorRowFraction">The height of one line of the floor list as a part of the window's height.</param>
/// <param name="FloorScrollBarFraction">The width of the floor list's scroll bar as a part of the window's height.</param>
/// <param name="LegendRowFraction">The height of one line of the legend as a part of the window's height.</param>
/// <param name="PromptWidthFraction">The width of a question box as a part of the window's width.</param>
/// <param name="InfoLines">How many lines the cell information may take; the options for the selected cell start below them.</param>
/// <param name="PanelTextFraction">The size of the words in the options for a cell as a part of a line's height; the lines share the height left under the information.</param>
/// <param name="BackgroundColor">The screen behind the grid.</param>
/// <param name="GridColor">An empty cell of the grid (off-white).</param>
/// <param name="GridLineColor">The lines between the grid's cells.</param>
/// <param name="Art">How cells and edges are drawn.</param>
/// <param name="HoverColor">The outline of the cell under the pointer, and a button or chooser line under it.</param>
/// <param name="SelectedColor">The outline of the selected cell, whose options show on the right.</param>
/// <param name="CheckColor">The fill of a ticked box.</param>
/// <param name="TextBoxColor">A text box.</param>
/// <param name="FocusColor">The text box being typed in.</param>
/// <param name="ButtonColor">A button's fill.</param>
/// <param name="ButtonBorderColor">A button's and a question box's outline.</param>
/// <param name="PanelColor">A question box's fill.</param>
/// <param name="TextColor">The words.</param>
/// <param name="DimTextColor">The floor's name and the cell information.</param>
internal sealed record MapEditorSettings(
    int WindowWidth, int WindowHeight, string FloorsFolder, string MobsFolder, string Question, string Font, MapEditorText Text,
    float ButtonWidthFraction, float ButtonHeightFraction, float ButtonTextFraction, float LabelTextFraction,
    float InfoTextFraction, float FloorRowFraction, float FloorScrollBarFraction, float LegendRowFraction, float PromptWidthFraction, int InfoLines, float PanelTextFraction,
    Color BackgroundColor, Color GridColor, Color GridLineColor, MapEditorArtSettings Art,
    Color HoverColor, Color SelectedColor, Color CheckColor, Color TextBoxColor, Color FocusColor, Color ButtonColor,
    Color ButtonBorderColor, Color PanelColor, Color TextColor, Color DimTextColor)
{
    /// <summary>Checks the numbers the screen cannot work without.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A count or fraction is out of range.</exception>
    public MapEditorSettings Validate(string file)
    {
        if (WindowWidth < 640 || WindowHeight < 480)
            throw new InvalidDataException($"{file}: \"windowWidth\" and \"windowHeight\" must be at least 640 and 480.");
        if (ButtonWidthFraction is <= 0 or > 1 || ButtonHeightFraction is <= 0 or > 0.5f
            || ButtonTextFraction is <= 0 or > 1 || LabelTextFraction is <= 0 or > 0.2f || InfoTextFraction is <= 0 or > 0.2f
            || FloorRowFraction is <= 0 or > 0.2f || FloorScrollBarFraction is <= 0 or > 0.05f || LegendRowFraction is <= 0 or > 0.2f || PromptWidthFraction is <= 0 or > 1
            || PanelTextFraction is <= 0 or > 1)
            throw new InvalidDataException($"{file}: a size fraction is out of range.");
        if (Art.ReferenceHeight < 1 || Art.LineWidth < 1 || Art.DoorWhiteFraction is < 0 or > 0.5f
            || Art.ChipFraction is <= 0 or > 0.5f || Art.SymbolTextFraction is <= 0 or > 1)
            throw new InvalidDataException($"{file}: \"art\" has a size or fraction out of range.");
        if (InfoLines < 1)
            throw new InvalidDataException($"{file}: \"infoLines\" must be at least 1.");
        if (string.IsNullOrWhiteSpace(FloorsFolder) || string.IsNullOrWhiteSpace(MobsFolder))
            throw new InvalidDataException($"{file}: \"floorsFolder\" and \"mobsFolder\" must name folders.");
        return this;
    }
}

/// <summary>How the Dungeon Crawler Map Editor draws the cells and edges of a floor. Lengths are in pixels of a grid <paramref name="ReferenceHeight"/> high.</summary>
/// <param name="ReferenceHeight">The grid height the lengths are for; a taller grid draws them larger.</param>
/// <param name="LineWidth">The thickness of grid lines, walls and doors.</param>
/// <param name="WallColor">A wall.</param>
/// <param name="DoorWhiteFraction">The part of a door's line at each end that is wall coloured; the rest, in the middle, is the door's colour.</param>
/// <param name="DoorColor">A visible door.</param>
/// <param name="HiddenDoorColor">A hidden door.</param>
/// <param name="TwoWayLength">The length of the line across a two-way door.</param>
/// <param name="OneWayLength">The length of the line across a one-way door.</param>
/// <param name="ArrowheadLength">The length of an arrowhead on a door.</param>
/// <param name="ArrowheadHalfWidth">Half the width of an arrowhead on a door.</param>
/// <param name="StairsColor">The tile of stairs.</param>
/// <param name="StairsArrowColor">The arrow on stairs.</param>
/// <param name="TorchFlameColor">The flame of a torch drawn on the wall side of a cell.</param>
/// <param name="TorchStickColor">The stick of that torch.</param>
/// <param name="PitColor">The tile of a pit or chute.</param>
/// <param name="PitSymbolColor">The marks on a pit or chute.</param>
/// <param name="PitSymbol">The words drawn on a pit.</param>
/// <param name="ChuteSymbol">The words drawn on a chute.</param>
/// <param name="InaccessibleColor">The tile of an inaccessible cell.</param>
/// <param name="DarknessColor">The tile of darkness.</param>
/// <param name="RotatorColor">The tile of a rotator.</param>
/// <param name="RotatorSymbolColor">The arrow on a rotator.</param>
/// <param name="NoteColor">The tile of a comment, and the chip of a message or comment.</param>
/// <param name="LetterColor">The letter on a comment.</param>
/// <param name="LinkWidth">The thickness of the line from a selected teleporter to the other end of its link.</param>
/// <param name="SignColor">The wood of a message's sign.</param>
/// <param name="SignBorderColor">The edge of the sign.</param>
/// <param name="SignBoltColor">The bolts of a sign on a wall.</param>
/// <param name="SignWritingColor">The writing on the sign.</param>
/// <param name="PostColor">The post of a signpost.</param>
/// <param name="CommentLetter">The letter drawn on a comment.</param>
/// <param name="KeyColor">The tile of a key.</param>
/// <param name="KeyIconColor">The key on it.</param>
/// <param name="CombatColor">The tile of a combat.</param>
/// <param name="SkullColor">The skull on it.</param>
/// <param name="TeleporterColor">The tile of a teleporter.</param>
/// <param name="TeleporterLineColor">The double arrow on it.</param>
/// <param name="SealColor">The tile of a magic seal.</param>
/// <param name="SealSpiralColor">The spiral on it.</param>
/// <param name="EventColor">The tile of a special event.</param>
/// <param name="EventSymbolColor">The mark on it.</param>
/// <param name="EventSymbol">The words drawn on a special event.</param>
/// <param name="SymbolTextFraction">The size of drawn words as a part of the cell.</param>
/// <param name="ChipFraction">The size of the chips, which show what else is noted on a cell, as a part of the cell.</param>
internal sealed record MapEditorArtSettings(
    int ReferenceHeight, int LineWidth, Color WallColor, float DoorWhiteFraction, Color DoorColor, Color HiddenDoorColor,
    float TwoWayLength, float OneWayLength, float ArrowheadLength, float ArrowheadHalfWidth, Color StairsColor,
    Color StairsArrowColor, Color PitColor, Color PitSymbolColor,
    string PitSymbol, string ChuteSymbol, Color InaccessibleColor, Color DarknessColor, Color RotatorColor, Color RotatorSymbolColor,
    Color NoteColor, Color LetterColor, string CommentLetter, Color KeyColor, Color KeyIconColor,
    Color CombatColor, Color SkullColor, Color TeleporterColor, Color TeleporterLineColor, Color SealColor,
    Color SealSpiralColor, Color EventColor, Color EventSymbolColor, string EventSymbol, float SymbolTextFraction,
    float ChipFraction, float LinkWidth, Color SignColor, Color SignBorderColor, Color SignBoltColor,
    Color SignWritingColor, Color PostColor, Color TorchFlameColor, Color TorchStickColor);

/// <summary>The words on the Dungeon Crawler Map Editor.</summary>
/// <param name="Save">The Save button.</param>
/// <param name="NoFloorFiles">What the floor list says when the floors folder holds no files.</param>
/// <param name="Saved">Before the file's name once it is saved.</param>
/// <param name="ToSource">After the file's name when it was saved in the source tree.</param>
/// <param name="ToGameOnly">After the file's name when it was saved only in the running game's files.</param>
/// <param name="NoSource">Shown on opening when there is no source tree to save to.</param>
/// <param name="NothingToSave">When Save is clicked and no floor is loaded.</param>
/// <param name="SaveFailed">Before the reason when saving fails.</param>
/// <param name="Refused">When an option cannot be set on the selected cell, such as a door beside solid rock.</param>
/// <param name="Level">A floor in the list; <c>{0}</c> stands for its number.</param>
/// <param name="Close">The button that leaves the editor for the game.</param>
/// <param name="Insert">The button left of a floor's name, which inserts a blank floor below it.</param>
/// <param name="Remove">The button right of a floor's name, which removes it.</param>
/// <param name="Info">The words of the cell information.</param>
/// <param name="Panel">The words of the options for the selected cell.</param>
/// <param name="Legend">The words of the legend under the floor list.</param>
/// <param name="Prompt">The words of the questions asked before something is lost.</param>
internal sealed record MapEditorText(
    string Save, string Close, string NoFloorFiles, string Saved, string ToSource, string ToGameOnly, string NoSource,
    string NothingToSave, string SaveFailed, string Refused, string Level, string Insert, string Remove, MapEditorInfoText Info,
    MapEditorPanelText Panel, MapEditorLegendText Legend, MapEditorPromptText Prompt);

/// <summary>The words of the legend of the colours and icons on the map.</summary>
/// <param name="Title">The heading.</param>
/// <param name="Wall">A wall.</param>
/// <param name="Door">A visible two-way door.</param>
/// <param name="HiddenDoor">A hidden two-way door.</param>
/// <param name="OneWay">A visible one-way door.</param>
/// <param name="HiddenOneWay">A hidden one-way door.</param>
/// <param name="StairsUp">Stairs up.</param>
/// <param name="StairsDown">Stairs down.</param>
/// <param name="LightSource">A light source: a torch on a wall.</param>
/// <param name="Darkness">Darkness.</param>
/// <param name="MagicSeal">A magic seal.</param>
/// <param name="Inaccessible">An inaccessible cell.</param>
/// <param name="Pit">A pit.</param>
/// <param name="Chute">A chute.</param>
/// <param name="RotatorClockwise">A rotator that turns clockwise.</param>
/// <param name="RotatorCounterClockwise">A rotator that turns counter-clockwise.</param>
/// <param name="Message">A message on a cell with a wall: a sign bolted to the wall.</param>
/// <param name="MessagePost">A message on a cell with no wall: a signpost.</param>
/// <param name="Comment">A comment.</param>
/// <param name="Key">A key.</param>
/// <param name="Combat">A combat.</param>
/// <param name="Teleporter">A teleporter.</param>
/// <param name="SpecialEvent">A special event.</param>
internal sealed record MapEditorLegendText(
    string Title, string Wall, string Door, string HiddenDoor, string OneWay, string HiddenOneWay, string StairsUp,
    string StairsDown, string LightSource, string Darkness, string MagicSeal, string Inaccessible, string Pit, string Chute,
    string RotatorClockwise, string RotatorCounterClockwise, string Message, string MessagePost, string Comment, string Key, string Combat,
    string Teleporter, string SpecialEvent);

/// <summary>The words of the questions the editor asks. <c>{0}</c> stands for a floor's name.</summary>
/// <param name="Unsaved">Asked when the floor on the grid has changes that are not saved.</param>
/// <param name="Save">The answer that saves them first.</param>
/// <param name="Discard">The answer that throws them away.</param>
/// <param name="Cancel">The answer that does nothing.</param>
/// <param name="Insert">Asked before a blank floor is inserted below a floor.</param>
/// <param name="Remove">Asked before a floor is removed.</param>
/// <param name="Yes">The answer that goes ahead.</param>
/// <param name="No">The answer that does nothing.</param>
/// <param name="Failed">Before the reason when a floor cannot be inserted or removed.</param>
internal sealed record MapEditorPromptText(
    string Unsaved, string Save, string Discard, string Cancel, string Insert, string Remove, string Yes, string No,
    string Failed);

/// <summary>The words of the options for the selected cell: each heading, tick box and side.</summary>
/// <param name="VisibleDoor">The visible two-way door.</param>
/// <param name="HiddenDoor">The hidden two-way door.</param>
/// <param name="VisibleOneWay">The visible one-way door.</param>
/// <param name="HiddenOneWay">The hidden one-way door.</param>
/// <param name="Stairs">The stairs.</param>
/// <param name="Up">Stairs up.</param>
/// <param name="Down">Stairs down.</param>
/// <param name="LightSource">The light source.</param>
/// <param name="Darkness">Darkness.</param>
/// <param name="MagicSeal">The magic seal.</param>
/// <param name="Inaccessible">An inaccessible cell.</param>
/// <param name="Pit">The pit.</param>
/// <param name="Chute">The chute.</param>
/// <param name="Rotator">The rotator.</param>
/// <param name="Clockwise">A rotator that turns clockwise.</param>
/// <param name="CounterClockwise">A rotator that turns counter-clockwise.</param>
/// <param name="Message">The message.</param>
/// <param name="Comment">The comment.</param>
/// <param name="Key">The key.</param>
/// <param name="Combat">The combat.</param>
/// <param name="Random">The word for the choice of a random mob, the first in a combat's list.</param>
/// <param name="SpecialEvent">The special event.</param>
/// <param name="Teleporter">The teleporter.</param>
/// <param name="Start">A teleporter's start.</param>
/// <param name="End">A teleporter's end.</param>
/// <param name="North">The letter for north.</param>
/// <param name="East">The letter for east.</param>
/// <param name="South">The letter for south.</param>
/// <param name="West">The letter for west.</param>
internal sealed record MapEditorPanelText(
    string VisibleDoor, string HiddenDoor, string VisibleOneWay, string HiddenOneWay, string Stairs, string Up,
    string Down, string LightSource, string Darkness, string MagicSeal, string Inaccessible, string Pit, string Chute,
    string Rotator, string Clockwise, string CounterClockwise, string Message, string Comment, string Key,
    string Combat, string Random, string SpecialEvent, string Teleporter, string Start, string End, string North, string East,
    string South, string West)
{
    /// <summary>The letter for a side.</summary>
    /// <param name="side">The side.</param>
    /// <returns>Its word.</returns>
    public string SideOf(Rules.Facing side) => side switch
    {
        Rules.Facing.North => North,
        Rules.Facing.East => East,
        Rules.Facing.South => South,
        _ => West,
    };
}

/// <summary>The words of the cell information shown while the pointer is over a grid cell.</summary>
/// <param name="Cell">Before the cell's place on the floor, counted from the floor's top left.</param>
/// <param name="Grid">Before the cell's place on the grid, counted from the grid's top left.</param>
/// <param name="Type">Before the kind of cell.</param>
/// <param name="North">Before the edge on the cell's north side.</param>
/// <param name="East">Before the edge on the cell's east side.</param>
/// <param name="South">Before the edge on the cell's south side.</param>
/// <param name="West">Before the edge on the cell's west side.</param>
/// <param name="Teleporter">Before a teleporter's part and number.</param>
/// <param name="Hidden">Before the kind of a door that is hidden.</param>
/// <param name="Notes">Before the list of things noted on the cell.</param>
/// <param name="None">When there is nothing to say, such as no teleporter.</param>
/// <param name="Start">Before the way the party faces, in the cell where it starts.</param>
/// <param name="Outside">For a grid cell that the floor does not cover.</param>
internal sealed record MapEditorInfoText(
    string Cell, string Grid, string Type, string North, string East, string South, string West, string Teleporter,
    string Hidden, string Notes, string None, string Start, string Outside);

/// <summary>AppData/Game/Town/Town.json</summary>
/// <param name="Art">The town image's path inside AppData.</param>
/// <param name="Scenes">The town states in order, starting at dawn.</param>
/// <param name="DebugChimney">The clickable chimney area in pixels of the source image.</param>
/// <param name="DebugWeatherChimney">The weather control area in source-image pixels, if configured.</param>
/// <param name="WindTrees">Soft-edged treetop regions in source-image pixels.</param>
/// <param name="WindSound">The optional wind ambience WAV path.</param>
/// <param name="RainSound">The optional rain ambience WAV path.</param>
/// <param name="ThunderSound">The optional thunder WAV path.</param>
/// <param name="Signs">Freestanding signs positioned in source artwork pixels.</param>
/// <param name="LitArt">The matching artwork with its lights on.</param>
/// <param name="LightAreas">Regions of the lit artwork that can be switched on individually.</param>
/// <param name="Lanterns">Door lanterns and their associated light regions.</param>
/// <param name="Chimneys">Chimney flue openings in artwork pixels.</param>
/// <param name="Bell">The bell silhouette bounds in artwork pixels.</param>
/// <param name="BellSound">The optional bell chime WAV path.</param>
/// <param name="Hearth">An outdoor hearth controlled by its chimney.</param>
/// <param name="WellMist">The well opening and the ground below it in artwork pixels.</param>
/// <param name="Well">The clickable area of the well in artwork pixels; clicking it enters the dungeon.</param>
/// <param name="Seasons">The alternate seasonal backdrops, in cycling order after Summer.</param>
/// <param name="DebugSeasonChimney">The chimney hotspot for cycling seasons in Debug Mode.</param>
/// <param name="WinterRoofLights">Roofline paths for the winter bulbs, in artwork pixels.</param>
/// <param name="WinterSnowPatches">Snow patch bounds on the winter cobblestones.</param>
/// <param name="WinterBulbScale">Size multiplier for winter roof bulbs.</param>
/// <param name="WinterBulbFlickerSeconds">Base interval between individual bulb flickers.</param>
/// <param name="DebugChimneyPulseSeconds">Duration of one debug highlight pulse.</param>
internal sealed record TownSettings(string Art, TownLighting[] Scenes, ButtonBox DebugChimney,
    ButtonBox? DebugWeatherChimney = null, ButtonBox[]? WindTrees = null, string? WindSound = null, string? RainSound = null,
    string? ThunderSound = null, TownSign[]? Signs = null, string? LitArt = null, ButtonBox[]? LightAreas = null,
    TownLantern[]? Lanterns = null, TownChimney[]? Chimneys = null, ButtonBox? Bell = null, string? BellSound = null,
    TownHearth? Hearth = null, TownWellMist? WellMist = null, TownSeasonArt[]? Seasons = null, ButtonBox? DebugSeasonChimney = null, TownRoofPoint[][]? WinterRoofLights = null,
    float WinterBulbScale = 1.25f, double WinterBulbFlickerSeconds = 20, double DebugChimneyPulseSeconds = 3.6,
    ButtonBox[]? WinterSnowPatches = null, ButtonBox? Well = null)
{
    /// <summary>Checks that the town has a starting state and a usable chimney area.</summary>
    /// <param name="file">The settings file's path.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The state list or the chimney area is invalid.</exception>
    public TownSettings Validate(string file)
    {
        if (Scenes.Length < 2 || Scenes.Any(scene => scene is null || string.IsNullOrWhiteSpace(scene.Name)))
            throw new InvalidDataException($"{file}: scenes must contain dawn followed by at least one named state to cycle through.");

        if (DebugChimney is { X: < 0 } or { Y: < 0 } or { Width: <= 0 } or { Height: <= 0 })
            throw new InvalidDataException($"{file}: debugChimney must have a positive size and a nonnegative position.");

        if (DebugWeatherChimney is { X: < 0 } or { Y: < 0 } or { Width: <= 0 } or { Height: <= 0 })
            throw new InvalidDataException($"{file}: debugWeatherChimney must have a positive size and a nonnegative position.");

        if (Hearth is { } hearth && (LightAreas is null || hearth.LightArea < 0 ||
            hearth.LightArea >= LightAreas.Length || Chimneys is null || hearth.Chimney < 0 ||
            hearth.Chimney >= Chimneys.Length))
        {
            throw new InvalidDataException($"{file}: hearth must reference an existing light area and chimney.");
        }

        return this;
    }
}

/// <summary>A point along a roofline that carries winter lights.</summary>
/// <param name="X">The horizontal artwork coordinate.</param>
/// <param name="Y">The vertical artwork coordinate.</param>
internal sealed record TownRoofPoint(int X, int Y);

/// <summary>An alternate season and its unlit artwork.</summary>
/// <param name="Season">The season shown in town.</param>
/// <param name="Art">The backdrop path in AppData.</param>
internal sealed record TownSeasonArt(TownSeason Season, string Art);

/// <summary>The town’s available seasons.</summary>
internal enum TownSeason
{
    /// <summary>The original town backdrop.</summary>
    Summer,
    /// <summary>Bright spring flowers.</summary>
    Spring,
    /// <summary>Autumn foliage.</summary>
    Fall,
    /// <summary>Snow-covered roofs and trees.</summary>
    Winter
}

/// <summary>A building with a hover area and an optional door emblem.</summary>
/// <param name="X">The horizontal artwork coordinate of the emblem center.</param>
/// <param name="Y">The vertical artwork coordinate of the emblem center.</param>
/// <param name="Name">The establishment name.</param>
/// <param name="Building">The establishment type.</param>
/// <param name="Slope">The projected rise or fall per pixel across the emblem.</param>
/// <param name="Scale">The emblem size relative to the standard outline.</param>
/// <param name="Lean">Horizontal shift per pixel down the projected door panel.</param>
/// <param name="Emblem">The outline to paint.</param>
/// <param name="HoverArea">The building bounds in artwork pixels.</param>
internal sealed record TownSign(int X, int Y, string Name, string Building, float Slope = 0.15f,
    float Scale = 1, float Lean = 0, TownSignEmblem Emblem = TownSignEmblem.None, ButtonBox? HoverArea = null);

/// <summary>White outline emblems painted on town doors.</summary>
internal enum TownSignEmblem
{
    /// <summary>Leaves the door unmarked.</summary>
    None,
    /// <summary>A lidded beer stein.</summary>
    Stein,
    /// <summary>A bed with a pillow.</summary>
    Bed,
    /// <summary>A ringed Celtic cross.</summary>
    CelticCross,
    /// <summary>Two crossed swords.</summary>
    CrossedSwords,
    /// <summary>A pointed armor shield.</summary>
    Shield,
    /// <summary>A stoppered potion bottle.</summary>
    Potion
}

/// <summary>Links an outdoor hearth to its chimney.</summary>
/// <param name="LightArea">The zero-based index of the fireplace light area.</param>
/// <param name="Chimney">The zero-based index of the associated chimney.</param>
internal sealed record TownHearth(int LightArea, int Chimney);

/// <summary>A door lantern tied to a zero-based index in the town's light areas.</summary>
/// <param name="X">The lantern glass center horizontally.</param>
/// <param name="Y">The lantern glass center vertically.</param>
/// <param name="LightArea">The associated light area index.</param>
/// <param name="LinkedLightArea">The primary light area if this lantern shares a switch.</param>
/// <param name="ChangesStyle">Whether to draw the time-of-day lantern rather than a fixture baked into the artwork.</param>
internal sealed record TownLantern(int X, int Y, int LightArea, int? LinkedLightArea = null, bool ChangesStyle = false);

/// <summary>A chimney's smoke outlet in artwork pixels.</summary>
/// <param name="X">The horizontal position of the flue.</param>
/// <param name="Y">The vertical position of the flue.</param>
internal sealed record TownChimney(int X, int Y);

/// <summary>The origin and ground level for mist flowing from the town well.</summary>
/// <param name="X">The horizontal coordinate of the well opening.</param>
/// <param name="Y">The vertical coordinate of the well opening.</param>
/// <param name="GroundY">The vertical coordinate of the cobblestones at its base.</param>
internal sealed record TownWellMist(int X, int Y, int GroundY);

/// <summary>The appearance of the town at a particular time of day.</summary>
/// <param name="Name">The name shown in debug mode.</param>
/// <param name="Tint">The color multiplied into the town artwork.</param>
/// <param name="Ambience">The optional time-of-day ambience WAV path.</param>
/// <param name="Lights">Which building lights to turn on.</param>
/// <param name="BoostLights">Whether to preserve a brighter warm glow after applying the town tint.</param>
/// <param name="Smoke">The proportion of chimneys with smoke.</param>
/// <param name="Chimes">Whether the 30-second, three-strike chime is enabled. Hourly strikes are always enabled.</param>
/// <param name="LanternStyle">The design of Maude’s door lantern at this time of day.</param>
/// <param name="MistGlow">The well mist’s extra light, from zero to one.</param>
/// <param name="Squirrels">Legacy setting accepted for older town files.</param>
internal sealed record TownLighting(string Name, Color Tint, string? Ambience = null,
    TownLightMode Lights = TownLightMode.Off, bool BoostLights = false,
    TownSmokeMode Smoke = TownSmokeMode.None, bool Chimes = false,
    TownLanternStyle LanternStyle = TownLanternStyle.IronBox, float MistGlow = 0, bool Squirrels = false);

/// <summary>The available shapes and finishes for Maude’s lantern.</summary>
internal enum TownLanternStyle
{
    /// <summary>A square iron lantern.</summary>
    IronBox,
    /// <summary>A squat tapered copper lantern.</summary>
    Copper,
    /// <summary>A round bronze lantern.</summary>
    BronzeGlobe,
    /// <summary>A tall faceted brass lantern.</summary>
    Brass,
    /// <summary>A pointed black iron lantern.</summary>
    Gothic
}

/// <summary>How many chimney plumes to show.</summary>
internal enum TownSmokeMode
{
    /// <summary>No chimneys emit smoke.</summary>
    None,
    /// <summary>A small random subset emits smoke.</summary>
    Few,
    /// <summary>Half of the chimneys, randomly selected, emit smoke.</summary>
    Half,
    /// <summary>Every chimney emits smoke.</summary>
    All
}

/// <summary>The building lights shown for a time of day.</summary>
internal enum TownLightMode
{
    /// <summary>Every light is off.</summary>
    Off,
    /// <summary>A randomly selected subset of the lights is on.</summary>
    Some,
    /// <summary>Every light is on.</summary>
    All
}

/// <summary>The screens of the game.</summary>
internal enum SceneId
{
    /// <summary>The studio logo, a still image held for a few seconds with no sound.</summary>
    StudioLogo,
    /// <summary>The animated studio intro.</summary>
    StudioIntro,
    /// <summary>The engine splash.</summary>
    DungineIntro,
    /// <summary>The title screen.</summary>
    Title,
    /// <summary>The card battles.</summary>
    Board,
    /// <summary>The starting town.</summary>
    Town,
    /// <summary>The game's intro, a placeholder for now.</summary>
    Intro,
    /// <summary>The dungeon's intro, a placeholder for now. The town's well leads to it; it is not in the flow.</summary>
    DungeonIntro
}

/// <summary>AppData/Game/Flow.json</summary>
/// <param name="Scenes">The screens in the order they show.</param>
/// <param name="Questions">
/// For a screen, the question in Game/Dialog.json that Esc asks there (or the window's Close button, if answering yes
/// ends the game); a screen with none ends the game at once. Optional.
/// </param>
internal sealed record FlowSettings(SceneId[] Scenes, Dictionary<SceneId, string>? Questions = null)
{
    /// <summary>Checks that the flow ends at a screen that does not advance.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A Town or Board screen appears before the end, the flow lacks a final screen, or a question names an unlisted screen.</exception>
    public FlowSettings Validate(string file)
    {
        if (Scenes.Length == 0 || Scenes[^1] is not (SceneId.Town or SceneId.Board)
            || Array.FindIndex(Scenes, scene => scene is SceneId.Town or SceneId.Board) != Scenes.Length - 1)
            throw new InvalidDataException($"{file}: Town or Board must appear as the final screen only.");

        foreach (SceneId scene in (IEnumerable<SceneId>?)Questions?.Keys ?? [])
        {
            if (!Scenes.Contains(scene))
                throw new InvalidDataException($"{file}: \"questions\" names {scene}, which is not in \"scenes\".");
        }

        return this;
    }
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

/// <summary>A data file in an Everwoven or Mob folder, for the characters the game reads.</summary>
/// <param name="Name">The name shown on the board.</param>
/// <param name="Description">A short description.</param>
/// <param name="Title">An epithet, if there is one.</param>
/// <param name="Biography">The longer story, if there is one.</param>
/// <param name="Behavior">How it plays as the computer opponent. Required for the opponent.</param>
/// <param name="Deck">Its deck, unless Match.json names a deck file for it. An Everwoven not in a match keeps one too.</param>
/// <param name="Cards">The cards this mob owns. They join the library with the cards of the sets.</param>
/// <param name="Colors">The colours of the character or mob itself, each naming a frame in Card/Frames.json. They are separate from the colours of its cards.</param>
/// <param name="Voice">The name of its voice in Game/Voices.json. A click on its portrait on the board babbles one of its <paramref name="Lines"/> in that voice; with no voice it says nothing.</param>
/// <param name="Lines">The things it says when clicked, one is chosen at random. Required when it has a voice.</param>
internal sealed record CharacterData(
    string Name,
    string Description,
    string? Title = null,
    string? Biography = null,
    OpponentBehavior? Behavior = null,
    DeckEntry[]? Deck = null,
    CardDefinition[]? Cards = null,
    string[]? Colors = null,
    string? Voice = null,
    string[]? Lines = null)
{
    /// <summary>Checks that the colours, if there are any, each name a card frame.</summary>
    /// <param name="file">The file naming the character, used in the error message.</param>
    /// <param name="frames">The colour names that have a frame.</param>
    /// <returns>This character.</returns>
    /// <exception cref="InvalidDataException">The list is empty, repeats a colour, or names one with no frame.</exception>
    public CharacterData Validate(string file, IEnumerable<string> frames)
    {
        if (Voice is not null && Lines is not { Length: > 0 })
            throw new InvalidDataException($"{file} names the voice \"{Voice}\" but has no \"lines\" for it to say.");
        if (Colors is null)
            return this;

        if (Colors.Length == 0)
            throw new InvalidDataException($"{file} has an empty \"colors\" list; leave it out or name a color.");
        string[] known = [.. frames];
        foreach (string color in Colors)
        {
            if (!known.Contains(color))
                throw new InvalidDataException($"{file} has the color \"{color}\", which has no frame in Card/Frames.json.");
        }

        if (Colors.Distinct().Count() != Colors.Length)
            throw new InvalidDataException($"{file} lists a color more than once in \"colors\".");
        return this;
    }
}

/// <summary>AppData/Game/Fonts/UiFont.json and CardFont.json: which font to draw text with.</summary>
/// <param name="File">The TrueType font file, with its path inside AppData. Its licence sits beside it.</param>
/// <param name="BaselineFraction">How far down a line the letters' baseline is, as a part of the text size; the font's own if left out.</param>
/// <param name="LineHeightFraction">The height of a line as a part of the text size; the font's own if left out.</param>
internal sealed record FontFile(string File, float? BaselineFraction = null, float? LineHeightFraction = null);

/// <summary>AppData/GameBoard/GameBoard.json. Positions are in pixels of the design size.</summary>
/// <param name="Font">The font file.</param>
/// <param name="CardFont">The font file for words on cards.</param>
/// <param name="ShardFont">The font file for the Shards numbers, a regular weight.</param>
/// <param name="CardFrames">The file naming the coloured card frames and where words go on them.</param>
/// <param name="DesignWidth">The width the layout is made for.</param>
/// <param name="DesignHeight">The height the layout is made for: the board's least height, which is its 16:9 shape.</param>
/// <param name="MaxDesignHeight">The greatest height the board grows to, in a window taller than 16:9 such as a full screen on a 16:10 display; past it the rest is the surround.</param>
/// <param name="Colors">The board's colours.</param>
/// <param name="Layout">Where things go.</param>
/// <param name="Timing">How fast the computer plays.</param>
/// <param name="Text">The words shown.</param>
/// <param name="Style">Text sizes, borders and spacing.</param>
/// <param name="SurroundImage">Optional picture, in AppData, drawn over the whole window behind the board, cut at its edges to fill it; the surround's colour is used without one.</param>
/// <param name="CardBackImage">Optional shared card-back image, with its path inside AppData.</param>
internal sealed record BoardSettings(
    string Font,
    string CardFont,
    string ShardFont,
    string CardFrames,
    int DesignWidth,
    int DesignHeight,
    int MaxDesignHeight,
    BoardColors Colors,
    BoardLayout Layout,
    BoardTiming Timing,
    BoardText Text,
    BoardStyle Style,
    string? SurroundImage = null,
    string? CardBackImage = null)
{
    /// <summary>Checks the values the board divides by, and the sort order.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A design size, sleep timing or sort order is out of range.</exception>
    public BoardSettings Validate(string file)
    {
        SleepStyle sleep = Style.Sleep;
        if (DesignWidth <= 0 || DesignHeight <= 0)
            throw new InvalidDataException($"{file}: \"designWidth\" and \"designHeight\" must be above 0.");
        if (MaxDesignHeight < DesignHeight)
            throw new InvalidDataException($"{file}: \"maxDesignHeight\" must be at least \"designHeight\".");
        if (sleep.CycleSeconds <= 0 || sleep.FadeInSeconds <= 0 || sleep.FadeOutSeconds <= 0 || sleep.PopFraction <= 0)
        {
            throw new InvalidDataException(
                $"{file}: style.sleep needs a cycleSeconds, fadeInSeconds, fadeOutSeconds and popFraction above 0.");
        }

        if (Layout.HandFullCount <= 0)
            throw new InvalidDataException($"{file}: layout.handFullCount must be above 0.");

        Layout.HandSortButton.Validate(file);
        string? unlabelled = Layout.HandSortButton.Order.FirstOrDefault(key => !Text.SortLabels.ContainsKey(key));
        if (unlabelled is not null)
            throw new InvalidDataException($"{file}: text.sortLabels has no label for the sort key \"{unlabelled}\".");
        if (Style.PileBadges.ReservedDigits < 1)
            throw new InvalidDataException($"{file}: style.pileBadges.reservedDigits must be at least 1.");

        return this;
    }
}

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
/// <param name="Panel">The name, life and pile lines beside each portrait.</param>
/// <param name="Borders">Border thicknesses.</param>
/// <param name="SlotOutline">The dashed outline of an empty slot.</param>
/// <param name="PortraitRing">The rings round the portraits.</param>
/// <param name="LifeBadge">The circle at the bottom of a portrait that shows its life.</param>
/// <param name="ShardBadge">The curved band at the top of a portrait that shows its Shards.</param>
/// <param name="ShardColorCircles">The row of circles, one for each colour, in an arc along the left of the player's portrait.</param>
/// <param name="PileBadges">The smaller circles beside it for the deck, discards and destroyed cards.</param>
/// <param name="Corners">How rounded cards and slots are.</param>
/// <param name="Card">The face of a card.</param>
/// <param name="Button">The words on a button.</param>
/// <param name="Result">The end of game overlay.</param>
/// <param name="Glow">The size and strength of a glow.</param>
/// <param name="Sleep">The animation over a sleeping creature.</param>
/// <param name="Float">How a dragged card floats.</param>
/// <param name="EndTurn">The End Turn button.</param>
/// <param name="Stack">The interrupts waiting to resolve.</param>
/// <param name="Phases">The turn phases shown between the two sides.</param>
/// <param name="LifeChange">What shows when a side's life changes: the amount beside the life band and the band's flashes.</param>
/// <param name="DrawFlight">How a card drawn from the deck flies from the player's portrait to the hand.</param>
/// <param name="Tooltip">The look of the tip that appears when the pointer rests on something.</param>
internal sealed record BoardStyle(
    PanelStyle Panel,
    BorderStyle Borders,
    SlotOutline SlotOutline,
    PortraitRing PortraitRing,
    LifeBadge LifeBadge,
    ShardBadge ShardBadge,
    ShardColorCircles ShardColorCircles,
    PileBadges PileBadges,
    CornerStyle Corners,
    CardStyle Card,
    ButtonStyle Button,
    ResultStyle Result,
    GlowStyle Glow,
    SleepStyle Sleep,
    FloatStyle Float,
    EndTurnStyle EndTurn,
    StackStyle Stack,
    TurnPhaseStyle Phases,
    LifeChangeStyle LifeChange,
    DrawFlightStyle DrawFlight,
    TooltipStyle Tooltip);

/// <summary>How a card drawn from the deck flies from the player's portrait to its place in the hand.</summary>
/// <param name="Seconds">How long one card takes.</param>
/// <param name="StartScale">The card's size when it leaves the portrait, as a fraction of its size in the hand.</param>
/// <param name="StaggerSeconds">The wait between the starts of cards drawn together.</param>
/// <param name="HalfTurns">How many half turns the card flips about its upright axis on the way: it leaves face down and lands face up, so an odd number.</param>
/// <param name="TumbleDegrees">The most the card swings about its middle, in degrees, early in the flight; the swing dies away before it lands.</param>
/// <param name="TiltFraction">How much the card's height is foreshortened in mid-flight, as if it also pitched, from 0 to 1.</param>
/// <param name="BackColor">The fill of the card's back, shown while it is face down.</param>
/// <param name="BackEdge">The colour of the back's outline.</param>
/// <param name="BackPattern">The colour of the inner border of the back.</param>
internal sealed record DrawFlightStyle(float Seconds, float StartScale, float StaggerSeconds, int HalfTurns, float TumbleDegrees,
    float TiltFraction, Color BackColor, Color BackEdge, Color BackPattern);

/// <summary>
/// What shows when a side's life changes: "-3" or "+3" at the right of its life band, fading in, staying and
/// fading out, and the band's background flashing once for each point.
/// </summary>
/// <param name="FadeInSeconds">How long the amount takes to fade in.</param>
/// <param name="HoldSeconds">How long it then stays in full.</param>
/// <param name="FadeOutSeconds">How long it takes to fade out.</param>
/// <param name="TextSize">The size of the amount.</param>
/// <param name="Gap">The space between the band and the amount, in design pixels.</param>
/// <param name="LossColor">The colour of the amount and of the band's flashes when life is lost.</param>
/// <param name="GainColor">The colour of the amount and of the band's flashes when life is gained.</param>
/// <param name="FlashSeconds">How long one flash, lit and dark, takes.</param>
/// <param name="MinFlashSeconds">
/// The shortest a flash is made, so a big change stays readable: flashes speed up so that all of them fit in
/// <c>maxFlashSeconds</c>, but no further than this, and a change too big for that shows as many as fit.
/// </param>
/// <param name="MaxFlashSeconds">The most time all the flashes of one change may take.</param>
internal sealed record LifeChangeStyle(float FadeInSeconds, float HoldSeconds, float FadeOutSeconds, int TextSize, int Gap,
    Color LossColor, Color GainColor, float FlashSeconds, float MinFlashSeconds, float MaxFlashSeconds);

/// <summary>One of the turn's phases as it is shown.</summary>
/// <param name="Label">The words shown.</param>
/// <param name="During">The game's own turn state (<c>Play</c> or <c>Battle</c>) in which this phase is lit, or none if the game does nothing for this phase yet.</param>
/// <param name="Tooltip">What the tip says when the pointer rests on the phase's icon; none shows no tip.</param>
internal sealed record TurnPhaseName(string Label, string? During, TipText? Tooltip = null);

/// <summary>The words of a tip: the topic, shown in bold, and the description on the line below.</summary>
/// <param name="Title">The topic, such as Shards.</param>
/// <param name="Text">The description.</param>
internal sealed record TipText(string Title, string Text);

/// <summary>What the tip says when the pointer rests on each counter beside a portrait; the same for both sides.</summary>
/// <param name="Shards">The shards counter, when shards is spent to cast cards.</param>
/// <param name="ShardWell">The shards counter, when it shows the Shardwell alone.</param>
/// <param name="Life">The life counter.</param>
/// <param name="Deck">The deck counter.</param>
/// <param name="Discard">The discard counter.</param>
/// <param name="Destroyed">The removed (destroyed) counter.</param>
internal sealed record CounterTips(TipText Shards, TipText ShardWell, TipText Life, TipText Deck, TipText Discard, TipText Destroyed);

/// <summary>How the tip shown while the pointer rests on a counter or a phase looks.</summary>
/// <param name="TextSize">The size of the words.</param>
/// <param name="Padding">The space between the words and the box's edge.</param>
/// <param name="CornerRadius">The box's corner radius.</param>
/// <param name="MaxWidth">The most width a line has before it wraps, in design pixels.</param>
/// <param name="DelaySeconds">How long the pointer rests before the tip shows.</param>
/// <param name="PointerGap">The space between the pointer and the box.</param>
/// <param name="Fill">The box's fill.</param>
/// <param name="Border">The box's outline.</param>
/// <param name="TextColor">The words' colour.</param>
internal sealed record TooltipStyle(int TextSize, int Padding, int CornerRadius, int MaxWidth, float DelaySeconds, int PointerGap,
    Color Fill, Color Border, Color TextColor);

/// <summary>The names of the turn phases, in the middle of the board between the two sides.</summary>
/// <param name="TextSize">The size of the names.</param>
/// <param name="Gap">The space between a name and the separator beside it, in design pixels.</param>
/// <param name="InactiveOpacityFraction">How strong the names of the phases that are not current are.</param>
/// <param name="PromptTextSize">The size of the words asking the player to discard, above their hand.</param>
/// <param name="IconAtlas">Optional horizontal strip of square icons in phase order.</param>
/// <param name="IconFillFraction">How much of the room between the dividing line and the slots below it the icons fill.</param>
/// <param name="SlotClearance">The space kept between the icons and the row of slots below them, in design pixels.</param>
/// <param name="SeparatorWidth">The width of the triangle between two phases, in design pixels.</param>
/// <param name="SeparatorEdgeDistance">The distance between the edge pixels either side of a triangle; the pixels between are empty.</param>
/// <param name="SeparatorClickHeight">The height of the area that toggles a phase's automatic advance, in design pixels.</param>
/// <param name="LightThickness">The size of each point of the gold trail round the current phase's icon, in design pixels.</param>
/// <param name="LightSpeed">How fast the trail runs along the icon's edge, in pixels of the icon per second.</param>
/// <param name="LightTrailLength">The most points in the trail.</param>
internal sealed record TurnPhaseStyle(int TextSize, int Gap, float InactiveOpacityFraction, int PromptTextSize,
    string? IconAtlas = null, float IconFillFraction = .675f, int SlotClearance = 10, int SeparatorWidth = 9,
    int SeparatorEdgeDistance = 15, int SeparatorClickHeight = 24, float LightThickness = 2, float LightSpeed = 38,
    int LightTrailLength = 12);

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
    /// <exception cref="InvalidDataException">A time is zero or less, or a length or gap in the electric arc is out of range.</exception>
    public SpellEffect Validate(string file) =>
        FlightSeconds <= 0 || ExplosionSeconds <= 0
            ? throw new InvalidDataException($"{file}: \"flightSeconds\" and \"explosionSeconds\" must be above 0.")
            : ElectricArc is not { } arc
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

/// <summary>The name under each portrait.</summary>
/// <param name="NameTextSize">The name.</param>
/// <param name="LineHeight">The distance from one line to the next.</param>
/// <param name="CornerMargin">The space between the window's edges and the nearest ring or badge of a portrait, which sits in a corner.</param>
/// <param name="TopMargin">The space between the window's top edge and the opponent's name, which sits above its portrait, in place of the corner margin.</param>
/// <param name="GapBelowPortrait">From the bottom of the life badge to the centre of the name under it.</param>
/// <param name="NameInset">The extra space, in design pixels, between the window's top or bottom and each side's name, on top of the corner margin; the portrait moves with its name.</param>
/// <param name="TitleScale">The size of the player's title, shown under the name, as a fraction of the name's size.</param>
/// <param name="TitleGap">The space, in design pixels, between the bottom of the name and the top of the title.</param>
internal sealed record PanelStyle(
    int NameTextSize,
    int LineHeight,
    int CornerMargin,
    int TopMargin,
    int GapBelowPortrait,
    int NameInset,
    float TitleScale,
    int TitleGap);

/// <summary>Border thicknesses.</summary>
/// <param name="Card">A card.</param>
/// <param name="Attacking">The attacking card.</param>
/// <param name="Hit">What took the hit.</param>
/// <param name="Button">A button.</param>
internal sealed record BorderStyle(
    int Card, int Attacking, int Hit, int Button);

/// <summary>
/// The band at the top of a portrait that shows its Shards: it curves with the coloured ring, centred on the
/// ring's middle line, with rounded ends. It looks like the life badge. Sizes are design pixels.
/// </summary>
/// <param name="Padding">The space between the text and each end of the band, in design pixels.</param>
/// <param name="VerticalPadding">The space between the number and each edge of the band across the ring; the band is as thick as the number's height plus twice this.</param>
/// <param name="CornerRadius">The radius of the band's corners, in design pixels.</param>
/// <param name="TextSize">The Shards's size.</param>
internal sealed record ShardBadge(int Padding, int VerticalPadding, int CornerRadius, int TextSize);

/// <summary>
/// A circle for each colour, drawn in an arc up the left of the player's portrait, centred across the thickness of the counters' boxes (moved out by <c>gap</c>), from the shards
/// band down to the top of the deck box, the first colour nearest the shards band. The circles are spread evenly, the first and last
/// the <c>buffer</c> from the band and the box, and are as wide as fits with <c>spacing</c> between them, less <c>shrink</c>. Each is
/// filled with that colour's entry in <c>portraitRing.colors</c>.
/// </summary>
/// <param name="Buffer">The space left between the first and last circle and the deck box and shards band, in design pixels.</param>
/// <param name="Shrink">How many design pixels narrower each circle is than the largest that fits with the buffer and spacing.</param>
/// <param name="Gap">How far the circles are moved outward from the middle of the counters' boxes' thickness, in design pixels (0: centred on them).</param>
/// <param name="Spacing">The space between neighbouring circles that the largest fitting size allows for, in design pixels; the circles are then spread evenly, so the real space is what is left over.</param>
/// <param name="UnlitBrightness">How bright the fill of a circle that is not lit is, as a part of 1: 0 leaves it with no fill, only its border; 0.25 fills it with a much darker shade of its colour, fully opaque. A lit circle has its colour as it is.</param>
/// <param name="BorderWidth">The thickness of each circle's outline in design pixels (0 for none).</param>
/// <param name="BorderColor">The outline's colour.</param>
/// <param name="Colors">The colour names, in order from the top, each of which has an entry in <c>portraitRing.colors</c>.</param>
internal sealed record ShardColorCircles(
    float Buffer, int Shrink, float Gap, float Spacing, float UnlitBrightness, int BorderWidth, Color BorderColor, string[] Colors);

/// <summary>
/// The deck, discard and destroyed counts, shown either as one curved band on the left of the ring (Combined,
/// with the deck, discards and destroyed cards in rows from the top) or as three smaller
/// circles on the ring: the discards in the middle, the deck on the side nearer the life badge and the destroyed
/// cards on the other. The circles look like the life badge, scaled down.
/// </summary>
/// <param name="Combined">Whether to show the one band; false shows the three circles.</param>
/// <param name="VerticalPadding">The space between the first and last number and the band's ends, along the ring.</param>
/// <param name="CornerRadius">The radius of the band's corners.</param>
/// <param name="TextSize">The size of the numbers in the band.</param>
/// <param name="SizeFraction">Their size as a part of the life badge's.</param>
/// <param name="MiddleDegrees">Where the discard circle's centre is on the ring, in degrees clockwise from the bottom (90 is the left side).</param>
/// <param name="Gap">The space in design pixels between neighbouring numbers in the band, or circles, edge to edge.</param>
/// <param name="BoxGap">The space in design pixels, along the ring, between neighbouring boxes when each number has its own.</param>
/// <param name="ReservedDigits">How many digits wide the counters are made, so the column does not shift as numbers change.</param>
internal sealed record PileBadges(
    bool Combined, int VerticalPadding, int CornerRadius, int TextSize,
    float SizeFraction, float MiddleDegrees, int Gap, int BoxGap, int ReservedDigits);

/// <summary>
/// The circle at the bottom of a portrait that shows its life, centred on the coloured ring's middle line.
/// Sizes are design pixels.
/// </summary>
/// <param name="Radius">Half the band's thickness across the ring; the pile badges are sized from it.</param>
/// <param name="Padding">The space between the number and each end of the band.</param>
/// <param name="VerticalPadding">The space between the number and each edge of the band across the ring.</param>
/// <param name="CornerRadius">The radius of the band's corners.</param>
/// <param name="Fill">The circle's colour.</param>
/// <param name="Border">The border's colour.</param>
/// <param name="BorderWidth">The border's thickness.</param>
/// <param name="TextSize">The life total's size.</param>
/// <param name="TextColor">The life total's colour.</param>
internal sealed record LifeBadge(int Radius, int Padding, int VerticalPadding, int CornerRadius, Color Fill, Color Border, int BorderWidth, int TextSize, Color TextColor);

/// <summary>
/// The rings round a portrait: a coloured ring of the colours of whoever is in it, then a thin ring outside it.
/// </summary>
/// <param name="Width">The coloured ring's thickness in design pixels.</param>
/// <param name="OuterWidth">The outer ring's thickness in design pixels.</param>
/// <param name="OuterColor">The outer ring's colour.</param>
/// <param name="BlendFraction">How much of an arc is smeared into its neighbour where two colours meet, as a part of 1.</param>
/// <param name="Colors">The ring's colour for each colour name that has a frame in Card/Frames.json.</param>
/// <param name="GlowWidth">How far the active ring glows on either side in design pixels.</param>
/// <param name="GlowOpacityFraction">The active glow's opacity at the edge.</param>
/// <param name="GlowRotationSeconds">How long the glow takes to circle the portrait.</param>
internal sealed record PortraitRing(
    int Width, int OuterWidth, Color OuterColor, float BlendFraction, Dictionary<string, Color> Colors,
    int GlowWidth = 12, float GlowOpacityFraction = 1f, float GlowRotationSeconds = 1.6f);

/// <summary>
/// The outline of an empty slot: a dashed line a set number of screen pixels thick, so that it stays thin
/// and sharp however large the window is. Unlike other sizes, these are screen pixels, not design pixels.
/// </summary>
/// <param name="Width">The line's thickness in screen pixels.</param>
/// <param name="Dash">The length of each dash in screen pixels.</param>
/// <param name="Gap">The space between dashes in screen pixels.</param>
internal sealed record SlotOutline(int Width, float Dash, float Gap);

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

/// <summary>How the stack of interrupts is shown, in the middle of the board.</summary>
/// <param name="CardWidth">The width of a card on the stack.</param>
/// <param name="CardHeight">The height of a card on the stack.</param>
/// <param name="Step">How far each card is from the one under it.</param>
internal sealed record StackStyle(int CardWidth, int CardHeight, int Step);

/// <summary>The End Turn button.</summary>
/// <param name="TextSize">The label's text size.</param>
/// <param name="BorderWidth">The border thickness in design pixels.</param>
/// <param name="CornerRadius">The corner radius in design pixels.</param>
/// <param name="OrbitThickness">The thickness, in design pixels, of the light that circles the button when the turn can be ended.</param>
/// <param name="OrbitSegments">How many points make up the light's fading tail.</param>
/// <param name="OrbitSecondsPerLap">How long the light takes to go once round the button.</param>
internal sealed record EndTurnStyle(int TextSize, int BorderWidth, int CornerRadius = 4,
    float OrbitThickness = 1, int OrbitSegments = 18, float OrbitSecondsPerLap = 2.2f);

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
/// <param name="Bars">The surround: what shows round the board where the window is of another shape and no surround image is set.</param>
/// <param name="ZoomGlow">The glow round an enlarged card.</param>
/// <param name="DisabledInk">The border and words of a button that cannot be used now.</param>
/// <param name="MovesLeftInk">The border and words of End Turn while the player could still cast a card.</param>
/// <param name="PhaseTriangleOff">A triangle between two phases whose automatic advance is off.</param>
internal sealed record BoardColors(
    Color Background,
    Color OpponentHalf,
    Color PlayerHalf,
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
    Color Shadow,
    Color Bars,
    Color ZoomGlow,
    Color DisabledInk,
    Color MovesLeftInk,
    Color PhaseTriangleOff);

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
/// <param name="HandShownFraction">How much of a card in hand shows at the window's lower edge.</param>
/// <param name="HandClearance">The least space between the bottom of the player's slots and the top of the hand at rest; the player's row moves up to leave it.</param>
/// <param name="HandRaisedMargin">The space under a card raised to be read.</param>
/// <param name="HandHoverWidth">The width in screen pixels, whatever the window size, a card in hand grows to while it is raised.</param>
/// <param name="HandHoverHeight">The height in screen pixels a raised card in hand grows to.</param>
/// <param name="ZoomWidth">The width in screen pixels of the enlarged card shown on a right click.</param>
/// <param name="ZoomHeight">The height in screen pixels of the enlarged card.</param>
/// <param name="ZoomDimFraction">How much the window behind the enlarged card is darkened, 0 to 1.</param>
/// <param name="HandFanDegrees">How far, in degrees, each card in hand is turned more than its neighbour towards the middle, so the hand fans out; 0 lays the cards flat.</param>
/// <param name="HandFanDrop">How far a card sits lower, in design pixels, for each step of its distance from the middle of the hand, squared, so the fan curves; the cards at the ends are lowest.</param>
/// <param name="HandFullCount">The number of cards in hand that together, with the gap between them, are as wide as the row of slots; each card is that size, in a slot's proportions, however many are in hand, and a hand with fewer is centred under the slots.</param>
/// <param name="CompactHand">True to show cards in hand, until raised, as the simpler card of <c>compact</c> in the frames file: name, cost, rules and numbers only.</param>
/// <param name="HandGap">The space between cards in a hand when nothing needs to be shown; the most that cards are spread.</param>
/// <param name="HandMinSpreadFraction">The least a hand is spread, as a fraction of its full spread, however little of each card the sort needs shown, so it always reads as a fan; 1 turns sort-based overlap off.</param>
/// <param name="HandVisiblePadding">The extra space kept beyond whatever the hand is sorted by, so it is plainly visible when cards overlap, in design pixels.</param>
/// <param name="OpponentCastX">Where the opponent's spells leave from, across.</param>
/// <param name="OpponentCastY">Where the opponent's spells leave from, down.</param>
/// <param name="SidePanelWidth">The width of that column.</param>
/// <param name="PortraitSize">The width and height of a portrait.</param>
/// <param name="OpponentPortraitFraction">The opponent's portrait as a fraction of <paramref name="PortraitSize"/>.</param>
/// <param name="EndTurnButton">The End Turn button beside the phase strip.</param>
/// <param name="HandSortButton">The small round button that sorts the player's hand.</param>
/// <param name="PlayAgainButton">The Play Again button.</param>
internal sealed record BoardLayout(
    int SlotWidth,
    int SlotHeight,
    int SlotGap,
    float HandShownFraction,
    int HandClearance,
    int HandRaisedMargin,
    int HandHoverWidth,
    int HandHoverHeight,
    int ZoomWidth,
    int ZoomHeight,
    float ZoomDimFraction,
    float HandFanDegrees,
    float HandFanDrop,
    int HandFullCount,
    bool CompactHand,
    int HandGap,
    float HandMinSpreadFraction,
    int HandVisiblePadding,
    int OpponentCastX,
    int OpponentCastY,
    int SidePanelWidth,
    int PortraitSize,
    float OpponentPortraitFraction,
    EndTurnButtonBox EndTurnButton,
    HandSortButtonBox HandSortButton,
    ButtonBox PlayAgainButton);

/// <summary>The two controls that sort the player's hand, at the bottom of the screen, ending left of where the hand starts: the current sort's name, left-justified, which sorts again, and, right of it, an arrow that picks the direction.</summary>
/// <param name="Height">The height of both controls, and the width of the arrow's space, in design pixels.</param>
/// <param name="OffsetX">The space between the arrow and the left edge of the first player slot, which is the hand's left edge.</param>
/// <param name="BottomMargin">The space between the controls and the bottom of the screen, in design pixels.</param>
/// <param name="Gap">The space between the sort name's button and the arrow, in design pixels.</param>
/// <param name="TextSize">The size of the sort button's text.</param>
/// <param name="Padding">The space either side of the sort name, which a click must hit.</param>
/// <param name="TriangleSize">The width of the arrow, in design pixels.</param>
/// <param name="Order">
/// The sort keys, in order: <c>Name</c>, <c>Color</c>, <c>Cost</c>, <c>Type</c>, <c>Attack</c>, <c>Defense</c> and
/// <c>Rarity</c>. Each click of the sort button sorts by the next key first, with Name and then the rest, in this order, settling ties;
/// the control then shows that key's name, in capitals.
/// </param>
internal sealed record HandSortButtonBox(int Height, int OffsetX, int BottomMargin, int Gap, int TextSize, int Padding,
    int TriangleSize, string[] Order)
{
    /// <summary>Checks that the order names at least one key, and only keys the hand can be sorted by.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">The order is empty or names an unknown key.</exception>
    public HandSortButtonBox Validate(string file)
    {
        if (Order.Length == 0)
            throw new InvalidDataException($"{file}: layout.handSortButton.order must name at least one key.");

        string? unknown = Order.FirstOrDefault(key => !HandSort.Keys.Contains(key));
        return unknown is null
            ? this
            : throw new InvalidDataException(
                $"{file}: layout.handSortButton.order has \"{unknown}\"; the keys are {string.Join(", ", HandSort.Keys)}.");
    }
}

/// <summary>The size of the End Turn button beside the phase strip.</summary>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal sealed record EndTurnButtonBox(int Width, int Height);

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
/// <param name="StackSeconds">How long the stack waits after the latest interrupt before the newest one resolves.</param>
internal sealed record BoardTiming(
    float OpponentActionSeconds, float AttackSeconds, float HandRaiseSeconds, float StackSeconds);

/// <summary>Words shown on the board. Names in {braces} are filled in by the game.</summary>
/// <param name="Life">A side's life.</param>
/// <param name="ShardWell">A side's Shardwell.</param>
/// <param name="Shards">Shards left and the well, when casting spends shards.</param>
/// <param name="Deck">Cards left in a deck.</param>
/// <param name="Discard">Cards in a discard pile.</param>
/// <param name="Destroyed">Cards destroyed.</param>
/// <param name="EndTurn">The End Turn button label.</param>
/// <param name="NextPhase">The Next Phase button label.</param>
/// <param name="Phases">The turn's phases in order, as shown between the two sides.</param>
/// <param name="DiscardPrompt">What asks the player to discard down to the hand size.</param>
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
/// <param name="LifeLoss">The amount shown beside a life band when life is lost; <c>{amount}</c> is how much.</param>
/// <param name="LifeGain">The same when life is gained.</param>
/// <param name="Ellipsis">What ends a line of words cut short.</param>
/// <param name="FrameSubtype">A creature's type line when it has a subtype: <c>{type}</c> and <c>{subtype}</c>.</param>
/// <param name="SubtypeUppercase">True to show the subtype in capitals.</param>
/// <param name="SortLabels">What the sort button shows for each sort key.</param>
/// <param name="Tooltips">What the tip for each counter beside a portrait says.</param>
/// <param name="HealSummary">What a healing spell card says it does; <c>{heal}</c> is how much.</param>
/// <param name="DrawSummary">What a spell card that draws cards says it does; <c>{draw}</c> is how many.</param>
/// <param name="ShardSummary">What a spell card that adds shards says it does; <c>{shards}</c> is how many.</param>
/// <param name="FrameCreature">The type label on a creature card's frame.</param>
/// <param name="FrameRitual">The type label on a ritual card's frame.</param>
/// <param name="FrameInterrupt">The type label on an interrupt card's frame.</param>
/// <param name="FrameCharm">The type label on a charm card's frame.</param>
/// <param name="FrameRelic">The type label on a relic card's frame.</param>
internal sealed record BoardText(
    string Life,
    string ShardWell,
    string Shards,
    string Deck,
    string Discard,
    string Destroyed,
    CounterTips Tooltips,
    string EndTurn,
    string NextPhase,
    string LifeLoss,
    string LifeGain,
    string Ellipsis,
    TurnPhaseName[] Phases,
    string DiscardPrompt,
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
    string ShardSummary,
    string FrameCreature,
    string FrameRitual,
    string FrameInterrupt,
    string FrameCharm,
    string FrameRelic,
    string FrameSubtype,
    bool SubtypeUppercase,
    Dictionary<string, string> SortLabels);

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

/// <summary>AppData/Card/Rarities.json</summary>
/// <param name="OutlineWidth">The width of a set icon's outline, as a fraction of the icon's width.</param>
/// <param name="GlowRadius">How far a glow reaches from a set icon's edge, as a fraction of the icon's width.</param>
/// <param name="Rarities">
/// The official rarities, from the most common to the rarest. A card's <c>rarity</c> must name one of them, and a
/// rarity ranks above those before it in this list.
/// </param>
internal sealed record RaritySettings(float OutlineWidth, float GlowRadius, RarityStyle[] Rarities)
{
    /// <summary>Checks that there are rarities, each named once, with sensible numbers.</summary>
    /// <param name="file">The file, used in the error message.</param>
    /// <returns>This list.</returns>
    /// <exception cref="InvalidDataException">The list is empty, or a name is repeated or empty, or a number is out of range.</exception>
    public RaritySettings Validate(string file) =>
        Rarities.Length > 0 && Rarities.All(rarity => !string.IsNullOrWhiteSpace(rarity.Name) && rarity.Gradient is >= 0 and <= 1)
            && Rarities.Select(rarity => rarity.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Rarities.Length
            && OutlineWidth >= 0 && GlowRadius >= 0
            ? this
            : throw new InvalidDataException(
                $"{file} must list at least one rarity, each named once, with a gradient from 0 to 1, and no negative outlineWidth or glowRadius.");
}

/// <summary>One rarity, and how a set icon looks on a card of that rarity.</summary>
/// <param name="Name">The rarity's name, which a card's <c>rarity</c> uses.</param>
/// <param name="Color">The colour the set icon is filled with.</param>
/// <param name="Outline">The colour of a thin line just inside the icon's edge; none if the icon has no outline.</param>
/// <param name="Gradient">How much the fill lightens at the top and darkens at the bottom, 0 for a flat colour to 1.</param>
/// <param name="Glow">The colour of a glow around the icon; none if it has no glow.</param>
internal sealed record RarityStyle(string Name, Color Color, Color? Outline = null, float Gradient = 0, Color? Glow = null);

/// <summary>AppData/Card/Library.json: where the cards of the game are kept.</summary>
/// <param name="SetFolder">The folder of the sets, each in a folder of its own with its art: <c>Set/&lt;Name&gt;/&lt;Name&gt;.json</c>.</param>
/// <param name="OwnerFolders">
/// The folders of those that own their own cards, each in a folder of its own: <c>Actor/Mob/&lt;Name&gt;/&lt;Name&gt;.json</c>,
/// with a "cards" list.
/// </param>
/// <param name="ArtExtension">The file type of a card's art, with its dot, such as <c>.png</c>.</param>
internal sealed record LibrarySettings(string SetFolder, string[] OwnerFolders, string ArtExtension)
{
    /// <summary>Checks that the folders are named and the extension starts with a dot.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A folder is not named, or the extension has no dot.</exception>
    public LibrarySettings Validate(string file) =>
        !string.IsNullOrWhiteSpace(SetFolder) && OwnerFolders.All(folder => !string.IsNullOrWhiteSpace(folder))
        && ArtExtension.Length > 1 && ArtExtension[0] == '.'
            ? this
            : throw new InvalidDataException(
                $"{file}: \"setFolder\" and each of \"ownerFolders\" must be named, and \"artExtension\" must start with a dot.");
}

/// <summary>The coloured card frames and where words go on them. Positions are in frame units.</summary>
/// <param name="Width">The frame image's width in frame units.</param>
/// <param name="Height">The frame image's height in frame units.</param>
/// <param name="TextColor">The colour of words on a frame.</param>
/// <param name="DamagedColor">A creature's defense after damage.</param>
/// <param name="BoostedColor">A creature's defense after a bonus.</param>
/// <param name="SpentTint">Multiplies a sleeping card's colours.</param>
/// <param name="DimmedTint">Multiplies the colours of a card that cannot be cast.</param>
/// <param name="BlockedCostColor">The background of the cost circle of a card in hand that cannot be played; a card that can be is the card's own colour.</param>
/// <param name="Frames">The frame image file for each colour name.</param>
/// <param name="Name">The card's name.</param>
/// <param name="Cost">The cost, centred in its circle.</param>
/// <param name="Type">The type line.</param>
/// <param name="Rules">The rules text.</param>
/// <param name="Stats">The attack and defense, centred.</param>
/// <param name="ArtWindow">Where a card's art goes: the frame's picture window. The art fills it, cut at the sides or the top and bottom to fit.</param>
/// <param name="Notch">The notch for a creature's numbers, which a spell's card fills in.</param>
/// <param name="CostDisc">The disc and digit of a cost on a full card.</param>
/// <param name="GlowColors">The colour of the glow round a card in hand that can be played, for each colour name that has a frame.</param>
/// <param name="CostColors">The fill of the cost circle of a card that can be cast, for each colour name that has a frame. It is dark enough for the digits to read; a card that cannot be cast has <paramref name="BlockedCostColor"/>.</param>
/// <param name="SetIcon">Where the card's set icon goes, at the right of the type bar.</param>
/// <param name="LargeRules">How much bigger the rules text is on a hovered or enlarged card.</param>
/// <param name="Compact">Where the name, rules and numbers go on the simpler card of the hand view.</param>
internal sealed record CardFrameSettings(
    float Width,
    float Height,
    Color TextColor,
    Color DamagedColor,
    Color BoostedColor,
    Color SpentTint,
    Color DimmedTint,
    Color BlockedCostColor,
    Dictionary<string, string> Frames,
    Dictionary<string, Color> GlowColors,
    Dictionary<string, Color> CostColors,
    FrameLine Name,
    FrameLine Cost,
    FrameLine Type,
    FrameRules Rules,
    FrameLine Stats,
    FrameIcon SetIcon,
    FrameLargeRules LargeRules,
    FrameWindow ArtWindow,
    FrameNotch Notch,
    FrameCostDisc CostDisc,
    FrameCompact Compact);

/// <summary>The cost circle of a full card, whose size and place follow from the cost's own size in frame units.</summary>
/// <param name="RadiusFraction">The radius of the dark disc shown when the card cannot be played, as a part of the cost's size.</param>
/// <param name="RiseFraction">How far above the cost's baseline the disc's middle is, as a part of the cost's size.</param>
/// <param name="TextDropFraction">Not used now: the digit is centred on the disc by its ink.</param>
/// <param name="Buffer">The least space, in frame units, between the cost's digits and the circle's outline, in every view.</param>
internal sealed record FrameCostDisc(float RadiusFraction, float RiseFraction, float TextDropFraction, float Buffer = 2);

/// <summary>
/// The notch in a frame's rules box that holds a creature's attack and defense, which a spell has no use for and has
/// filled in. All in frame units.
/// </summary>
/// <param name="SampleX">Across, where the rules box's colour is read from the frame.</param>
/// <param name="SampleY">Down, where the rules box's colour is read from the frame.</param>
/// <param name="Left">The notch's left edge.</param>
/// <param name="Right">The notch's right edge.</param>
/// <param name="Top">The notch's top edge.</param>
/// <param name="Bottom">The notch's bottom edge.</param>
/// <param name="CornerRadius">The radius of the filled-in corners.</param>
internal sealed record FrameNotch(float SampleX, float SampleY, float Left, float Right, float Top, float Bottom,
    float CornerRadius);

/// <summary>The picture window of a full card's frame, where a card's art goes, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal sealed record FrameWindow(float X, float Y, float Width, float Height);

/// <summary>How the rules text grows on a hovered or enlarged card, whose frame is drawn much larger than on the board.</summary>
/// <param name="Scale">What the text size and the distance between lines are multiplied by.</param>
/// <param name="LastBaseline">
/// The lowest baseline the text may reach, in frame units. If the text would go below it, it is drawn smaller, down to
/// its usual size, until it fits.
/// </param>
internal sealed record FrameLargeRules(float Scale, float LastBaseline);

/// <summary>Where a set's icon goes on a full card's frame, in frame units.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Size">The width and height.</param>
internal sealed record FrameIcon(float X, float Y, float Size);

/// <summary>
/// The card of the hand view: the frame without its picture window, so shorter than the full card. The frame image is
/// cut at <c>cuts</c> (frame units down the image) into four bands: the top is kept, a thin band below the name is
/// stretched to make room for the name's lines, the line under the name is kept, the picture window is left out, and the
/// type bar, the rules box with its notch, and the bottom are kept. The rules text and the numbers sit where they do on
/// a full card, moved up with their bands.
/// </summary>
/// <param name="Cuts">Ten heights down the frame image, making nine bands: kept, stretched for the name, kept (the line
/// under the name), left out (the picture window), kept, stretched for the type, kept, stretched for the rules, kept (with
/// the notch).</param>
/// <param name="TypeExtra">How much taller the stretched type band is made, in frame units.</param>
/// <param name="RulesExtra">How much taller the stretched rules band is made, in frame units.</param>
/// <param name="Name">The first line of the name; its <c>Y</c> is a baseline in the new card.</param>
/// <param name="NameLineHeight">The distance between the name's baselines.</param>
/// <param name="NameLines">The lines the name has room for; the card always has room for all of them.</param>
/// <param name="CostSize">The size of the cost's digit, which is centred in its circle.</param>
/// <param name="CostRadius">The radius of the cost's circle, in frame units, which is drawn over the frame's own.</param>
/// <param name="CostMargin">The space, in design pixels, between the circle and the card's top and right edges.</param>
/// <param name="NameFirstLineCharacters">The most characters, spaces included, on the name's first line; the rest of the name follows on the second.</param>
/// <param name="Type">The type line: <c>X</c>, the size and the width it is cut short at with "..."; it is centred up and down between the frame's lines above and below it, so <c>Y</c> is not used.</param>
/// <param name="TypeBarTop">The height, on the full frame, of the lower edge of the line above the type.</param>
/// <param name="TypeBarBottom">The height, on the full frame, of the upper edge of the line below the type.</param>
/// <param name="Rules">The rules text: <c>Y</c> is its first baseline on the new card, which has its own size and spacing.</param>
/// <param name="RulesLines">The most lines of rules text; more are cut short with "...".</param>
/// <param name="Stats">The attack and defense, centred on <c>X</c>, on a baseline <c>Y</c> on the new card, with their own size.</param>
/// <param name="CostCoverOffset">How far left of the frame's own cost circle, in frame units, the header's plain colour is read from, to cover that circle.</param>
internal sealed record FrameCompact(
    float[] Cuts, float TypeExtra, float RulesExtra, FrameLine Name, float NameLineHeight, int NameLines, int NameFirstLineCharacters, float CostSize, float CostRadius, float CostMargin, FrameLine Type,
    float TypeBarTop, float TypeBarBottom, FrameRules Rules, int RulesLines, FrameLine Stats, float CostCoverOffset);
