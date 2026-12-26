// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TheRogue.Data;
using TheRogue.Scenes;

namespace TheRogue;

/// <summary>
/// The main game class: finds the AppData folder, owns the graphics device manager and the current scene,
/// and drives the game loop.
/// </summary>
public class RogueGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly GameData _data;
    private readonly GameSettings _settings;
    private readonly InputSettings _input;
    private IScene? _scene;
    private bool _skipWasDown;
    private bool _clickWasDown;

    /// <summary>Reads the window and input settings.</summary>
    public RogueGame()
    {
        // Found here rather than in the field, so that SDL is already running if an error box is needed.
        _data = new GameData(AppDataFolder.Locate());
        _settings = _data.Load<GameSettings>("Game/Game.json");
        _input = _data.Load<InputSettings>("Game/Input.json");
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = _settings.StartWindowWidth,
            PreferredBackBufferHeight = _settings.StartWindowHeight,
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = _settings.WindowTitle;
        Window.AllowUserResizing = false;
    }

    /// <summary>
    /// Gives the window to the player when play begins: its playing size, resizable, down to a smallest size.
    /// The board is the last screen, so nothing goes back from there to the fixed window.
    /// </summary>
    private void OpenResizableWindow()
    {
        Window.AllowUserResizing = true;
        _graphics.PreferredBackBufferWidth = _settings.WindowWidth;
        _graphics.PreferredBackBufferHeight = _settings.WindowHeight;
        _graphics.ApplyChanges();
        // After the resize, so the smallest size never applies to the narrower fixed window.
        WindowLimits.SetMinimumSize(Window.Handle, _settings.MinWindowWidth, _settings.MinWindowHeight);
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        FlowSettings flow = _data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");
        _scene = new SceneFlow(GraphicsDevice, _data, flow).Start();
        if (_scene.ResizableWindow)
            OpenResizableWindow();
    }

    /// <inheritdoc/>
    protected override void UnloadContent()
    {
        _scene?.Dispose();
        _scene = null;
        _data.Dispose();
        base.UnloadContent();
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        GamePadState gamePad = GamePad.GetState(PlayerIndex.One);
        KeyboardState keyboard = Keyboard.GetState();
        if (_input.Quit.IsDown(keyboard, gamePad))
        {
            Exit();
        }

        bool skipDown = _input.Skip.IsDown(keyboard, gamePad);

        MouseState mouse = Mouse.GetState();
        bool clickDown = mouse.LeftButton == ButtonState.Pressed;

        // Scenes pause while the window is in the background.
        if (_scene is { } scene && IsActive)
        {
            IScene next = scene.Update(gameTime.ElapsedGameTime,
                new SceneInput(skipDown && !_skipWasDown, mouse.Position, clickDown && !_clickWasDown, clickDown));
            if (next != scene)
            {
                if (next.ResizableWindow && !scene.ResizableWindow)
                    OpenResizableWindow();

                scene.Dispose();
                _scene = next;
            }
        }

        _skipWasDown = skipDown;
        _clickWasDown = clickDown;
        base.Update(gameTime);
    }

    /// <inheritdoc/>
    protected override void OnDeactivated(object sender, EventArgs args)
    {
        _scene?.Pause();
        base.OnDeactivated(sender, args);
    }

    /// <inheritdoc/>
    protected override void Draw(GameTime gameTime)
    {
        _scene?.Draw();
        base.Draw(gameTime);
    }
}
