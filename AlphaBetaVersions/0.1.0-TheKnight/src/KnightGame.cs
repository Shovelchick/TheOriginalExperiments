// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TheKnight.Data;
using TheKnight.Scenes;

namespace TheKnight;

/// <summary>
/// The main game class: owns the graphics device manager and the current scene, and drives the game loop.
/// </summary>
public class KnightGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly GameData _data = new(Path.Combine(AppContext.BaseDirectory, "AppData"));
    private readonly InputSettings _input;
    private IScene? _scene;
    private bool _skipWasDown;
    private bool _clickWasDown;

    /// <summary>Reads the window and input settings.</summary>
    public KnightGame()
    {
        GameSettings settings = _data.Load<GameSettings>("Game.json");
        _input = _data.Load<InputSettings>("Input.json");
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = settings.WindowWidth,
            PreferredBackBufferHeight = settings.WindowHeight,
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = settings.WindowTitle;
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        _scene = new StudioIntroScene(GraphicsDevice, _data);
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
                new SceneInput(skipDown && !_skipWasDown, mouse.Position, clickDown && !_clickWasDown));
            if (next != scene)
            {
                scene.Dispose();
                _scene = next;
            }
        }

        _skipWasDown = skipDown;
        _clickWasDown = clickDown;
        base.Update(gameTime);
    }

    /// <inheritdoc/>
    protected override void Draw(GameTime gameTime)
    {
        _scene?.Draw();
        base.Draw(gameTime);
    }
}
