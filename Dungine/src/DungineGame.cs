// 261207_code
// 261207_documentation

using Dungine.Data;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Dungine;

/// <summary>
/// The main game class: finds the AppData folder, owns the graphics device manager and the current scene,
/// and drives the game loop.
/// </summary>
public class DungineGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly GameData _data;
    private readonly GameSettings _settings;
    private readonly InputSettings _input;
    private IScene? _scene;
    private bool _skipWasDown;
    private bool _clickWasDown;
    private bool _rightWasDown;
    private int _scrollWheelBefore;
    private bool _quitWasDown;
    private bool _drawingLive;
    private bool _fullScreen;
    // macOS only: the system has been seen to be full screen since the game asked, so a later change is the player's.
    private bool _fullScreenSeen;
    // macOS only: the full screen is the system's own, not one the game asked for.
    private bool _nativeFullScreen;
    private long _nextReport;
    private SceneFlow? _flow;
    private ConfirmDialog? _dialog;
    private bool _resizeHooked;
    private bool _confirmWasDown;
    private bool _cancelWasDown;
    private Point _playWindowSize;
    private Point _largestWindow;
    // The window is a free one, as the town's is: resizable to any size from the board's smallest, in any shape.
    private bool _freeWindow;
    private bool _fullScreenWasDown;
    private Point _windowedSize;
    private Exception? _resizeError;
    // What the window was before a scene with a size of its own took it: its size, and whether it was full screen.
    private (Point Size, bool FullScreen)? _beforeOwnWindow;
    // Characters typed since the last update, which scenes with text boxes read.
    private readonly System.Text.StringBuilder _typed = new();

    /// <summary>Hands over the characters typed since the last call.</summary>
    /// <returns>The characters, or <see langword="null"/> if none were typed.</returns>
    private string? TakeTyped()
    {
        if (_typed.Length == 0)
            return null;

        string typed = _typed.ToString();
        _typed.Clear();
        return typed;
    }

    /// <summary>Reads the window and input settings.</summary>
    public DungineGame()
    {
        Window.TextInput += (_, typing) =>
        {
            if (typing.Character >= ' ' && typing.Character != '\u007f')
                _typed.Append(typing.Character);
        };
        // Found here rather than in the field, so that SDL is already running if an error box is needed.
        _data = new GameData(AppDataFolder.Locate());
        BoardDiagnostics.Say($"Debug mode {(_data.DebugMode ? "enabled" : "disabled")}; marker: {_data.AssetPath("debug.mode")}");
        BoardDiagnostics.Say($"Design mode {(_data.DesignMode ? "enabled" : "disabled")}; marker: {_data.AssetPath("design.mode")}");
        _settings = _data.Load<GameSettings>("Game/Game.json").Validate("Game/Game.json");
        _input = _data.Load<InputSettings>("Game/Input.json");
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = _settings.StartWindowWidth,
            PreferredBackBufferHeight = _settings.StartWindowHeight,
        };
        // The board is drawn in pieces: a card that is turned is first drawn onto a picture of its own, which
        // must not wipe what is already on the screen.
        _graphics.PreparingDeviceSettings += (_, e) =>
            e.GraphicsDeviceInformation.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
        IsMouseVisible = true;
        Window.Title = _settings.WindowTitle;
        Window.AllowUserResizing = false;
    }

    /// <summary>
    /// Gives the window to the player when play begins: its playing size, resizable down to a smallest size and up
    /// to the largest that fits the desktop, always in the board's shape, so the board fills it with no bars.
    /// Maximizing gives the largest such window, centred. The board is the last screen, so nothing goes back from
    /// there to the fixed window.
    /// </summary>
    private void OpenResizableWindow()
    {
        Window.AllowUserResizing = true;
        // The window never exceeds the desktop, and keeps its ratio, so its largest size is the biggest one of
        // that ratio that fits. A desktop smaller than the smallest size wins over it.
        double ratio = (double)_settings.WindowWidth / _settings.WindowHeight;
        (int desktopWidth, int desktopHeight) = WindowLimits.DesktopClientSize(Window.Handle);
        _largestWindow = WindowShape.LargestFit(desktopWidth, desktopHeight, ratio);
        int width = Math.Min(_settings.WindowWidth, _largestWindow.X);
        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = (int)Math.Round(width / ratio);
        _graphics.ApplyChanges();
        // After the resize, so the smallest size never applies to the narrower fixed window.
        int smallestWidth = Math.Min(_largestWindow.X, Math.Max(_settings.MinWindowWidth,
            (int)Math.Ceiling(_settings.MinWindowHeight * ratio)));
        WindowLimits.SetMinimumSize(Window.Handle, smallestWidth, (int)Math.Round(smallestWidth / ratio));
        LimitWindowSize();
        _playWindowSize = Window.ClientBounds.Size;
        _freeWindow = false;
        WindowLimits.AspectLocked = true;
        HookWindow();
    }

    /// <summary>Hooks the window's resizing once, however many times the player comes back to a screen that resizes.</summary>
    private void HookWindow()
    {
        if (_resizeHooked)
            return;

        _resizeHooked = true;
        Window.ClientSizeChanged += KeepPlayWindowAspect;
        WindowLimits.LockAspect(Window.Handle, _settings.WindowWidth, _settings.WindowHeight);
        WindowLimits.WatchResize(DrawWhileResizing);
    }

    /// <summary>
    /// Gives the window to a screen that wants a free one, such as the town: the board's smallest size or the
    /// desktop's if that is smaller, then any size and shape the player wants, up to and including the whole desktop
    /// and full screen.
    /// </summary>
    private void OpenFreeWindow()
    {
        Window.AllowUserResizing = true;
        _largestWindow = default;
        _freeWindow = true;
        WindowLimits.AspectLocked = false;
        WindowLimits.LiftMaximumSize(Window.Handle);
        (int desktopWidth, int desktopHeight) = WindowLimits.DesktopClientSize(Window.Handle);
        int smallestWidth = Math.Min(desktopWidth, _settings.MinWindowWidth);
        int smallestHeight = Math.Min(desktopHeight, _settings.MinWindowHeight);
        _graphics.PreferredBackBufferWidth = Math.Max(smallestWidth, Math.Min(_settings.WindowWidth, desktopWidth));
        _graphics.PreferredBackBufferHeight = Math.Max(smallestHeight, Math.Min(_settings.WindowHeight, desktopHeight));
        _graphics.ApplyChanges();
        WindowLimits.SetMinimumSize(Window.Handle, smallestWidth, smallestHeight);
        WindowLimits.Center(Window.Handle);
        HookWindow();
    }

    /// <summary>
    /// Gives the window to a screen with a size of its own, such as the map editor: that size, or as much of it as the
    /// desktop has room for, in the middle of the desktop. It stays that size: the window cannot be resized, maximized or
    /// made full screen. The system's own full screen on macOS, if the player is already in it, is left as it is.
    /// </summary>
    /// <param name="wanted">The screen's size.</param>
    private void OpenOwnWindow(Point wanted)
    {
        if (_nativeFullScreen)
            return;

        bool wasFullScreen = _fullScreen;
        if (_fullScreen)
            ToggleFullScreen();
        _beforeOwnWindow = (Window.ClientBounds.Size, wasFullScreen);

        Window.AllowUserResizing = false;
        _largestWindow = default;
        _freeWindow = false;
        WindowLimits.SetMinimumSize(Window.Handle, 1, 1);
        WindowLimits.LiftMaximumSize(Window.Handle);
        (int desktopWidth, int desktopHeight) = WindowLimits.DesktopClientSize(Window.Handle);
        Point size = WindowShape.Within(wanted, desktopWidth, desktopHeight);
        _graphics.PreferredBackBufferWidth = size.X;
        _graphics.PreferredBackBufferHeight = size.Y;
        _graphics.ApplyChanges();
        WindowLimits.CenterInUsableArea(Window.Handle, size.X, size.Y);
    }

    /// <summary>Gives the window back to the screen after one with a size of its own, as it was before that one.</summary>
    /// <param name="next">The screen that follows, which is resizable.</param>
    private void CloseOwnWindow(IScene next)
    {
        if (_beforeOwnWindow is not { } before)
            return;

        _beforeOwnWindow = null;
        if (next.FreeWindow)
            OpenFreeWindow();
        else
            OpenResizableWindow();

        if (_nativeFullScreen)
            return;

        _graphics.PreferredBackBufferWidth = before.Size.X;
        _graphics.PreferredBackBufferHeight = before.Size.Y;
        _graphics.ApplyChanges();
        _playWindowSize = before.Size;
        WindowLimits.CenterInUsableArea(Window.Handle, before.Size.X, before.Size.Y);
        if (before.FullScreen)
            ToggleFullScreen(before.Size);
    }

    /// <summary>Stops the window growing past the largest play window, except on macOS, where that would turn the green button into a zoom.</summary>
    private void LimitWindowSize()
    {
        if (!OperatingSystem.IsMacOS() && _largestWindow.X > 0)
            WindowLimits.SetMaximumSize(Window.Handle, _largestWindow.X, _largestWindow.Y);
    }

    /// <summary>
    /// Gives the window back its fixed size, as for the title screen, when play is given up: it cannot be resized,
    /// full screen is left, and it goes to the middle of the desktop.
    /// </summary>
    private void OpenFixedWindow()
    {
        if (_fullScreen)
            ToggleFullScreen();

        _beforeOwnWindow = null;
        Window.AllowUserResizing = false;
        _largestWindow = default;
        _freeWindow = false;
        WindowLimits.SetMinimumSize(Window.Handle, 1, 1);
        WindowLimits.LiftMaximumSize(Window.Handle);
        _graphics.PreferredBackBufferWidth = _settings.StartWindowWidth;
        _graphics.PreferredBackBufferHeight = _settings.StartWindowHeight;
        _graphics.ApplyChanges();
        WindowLimits.Center(Window.Handle);
    }

    /// <summary>Gives up the match: the board goes, and the title screen comes back, in its own window.</summary>
    private void ReturnToTitle()
    {
        OpenFixedWindow();
        IScene title = _flow!.ReturnToTitle();
        _scene?.Dispose();
        _scene = title;
    }

    /// <summary>
    /// Makes the drawing area the size of the window, if it is not. A window can change size in ways the game
    /// does not hear of in time, such as the maximize button, and a drawing area of the old size would put the board
    /// in one corner of it.
    /// </summary>
    private void KeepDrawingAreaOnWindow()
    {
        (int width, int height) = WindowLimits.GetSize(Window.Handle);
        PresentationParameters area = GraphicsDevice.PresentationParameters;
        if (width <= 0 || height <= 0 || (area.BackBufferWidth == width && area.BackBufferHeight == height))
            return;

        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = height;
        _graphics.ApplyChanges();
    }

    /// <summary>
    /// Answers the maximize button: the window is brought back to a normal one at the largest size of the
    /// board's shape that fits the desktop, in the middle of it, so there are no bars and the window can be moved
    /// without it changing size.
    /// </summary>
    private void FitMaximizedWindow()
    {
        WindowLimits.Restore(Window.Handle);
        WindowLimits.SetSize(Window.Handle, _largestWindow.X, _largestWindow.Y);
        WindowLimits.Center(Window.Handle);
        _playWindowSize = _largestWindow;
    }

    /// <summary>
    /// Redraws the game at the window's new size while the player is still dragging its edge. The system holds
    /// the game's own loop until the drag ends, so this runs from SDL's event watch instead. The board keeps its
    /// shape inside the window as it is drawn. An error is kept and thrown by the next <see cref="Update"/>.
    /// </summary>
    /// <param name="width">The window's new width in pixels.</param>
    /// <param name="height">The window's new height in pixels.</param>
    private void DrawWhileResizing(int width, int height)
    {
        if (_drawingLive || width <= 0 || height <= 0 || GraphicsDevice is null)
            return;

        _drawingLive = true;
        try
        {
            // The game's own size bookkeeping catches up when the drag ends; until then the drawing area is
            // simply the window's new size.
            GraphicsDevice.Viewport = new Microsoft.Xna.Framework.Graphics.Viewport(0, 0, width, height);
            Tick();
        }
        catch (Exception error)
        {
            // This runs inside SDL's native event loop, which an exception must not cross; Update throws it instead.
            _resizeError ??= error;
        }
        finally
        {
            _drawingLive = false;
        }
    }

    /// <summary>
    /// Switches between the play window and full screen, which fills the display without changing its
    /// resolution. The window comes back at the size it had.
    /// </summary>
    /// <param name="windowedSize">The size to come back to, if it is not the window's size now.</param>
    private void ToggleFullScreen(Point? windowedSize = null)
    {
        _fullScreen = !_fullScreen;
        _fullScreenSeen = false;
        _nativeFullScreen = false;
        if (_fullScreen)
        {
            _windowedSize = windowedSize ?? Window.ClientBounds.Size;
            WindowLimits.LiftMaximumSize(Window.Handle);
            DisplayMode display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            _graphics.HardwareModeSwitch = false;
            _graphics.PreferredBackBufferWidth = display.Width;
            _graphics.PreferredBackBufferHeight = display.Height;
            _graphics.IsFullScreen = true;
        }
        else
        {
            _graphics.IsFullScreen = false;
            _graphics.PreferredBackBufferWidth = _windowedSize.X;
            _graphics.PreferredBackBufferHeight = _windowedSize.Y;
        }

        _graphics.ApplyChanges();
        (int windowWidth, int windowHeight) = WindowLimits.GetSize(Window.Handle);
        BoardDiagnostics.Say($"full screen {(_fullScreen ? "on" : "off")}: display mode {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width}x{GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height}, "
            + $"window {windowWidth}x{windowHeight}, drawing area {GraphicsDevice.PresentationParameters.BackBufferWidth}x{GraphicsDevice.PresentationParameters.BackBufferHeight}");
        if (!_fullScreen)
        {
            LimitWindowSize();
            _playWindowSize = Window.ClientBounds.Size;
        }
    }

    /// <summary>
    /// On macOS the green button is the player's way to full screen: the system makes the window full screen in a
    /// space of its own, and the game accepts that. It does not ask for it or fight it; it only takes the window's size
    /// as the drawing area (see <see cref="KeepDrawingAreaOnWindow"/>), where the board grows to the screen's shape. If
    /// the system leaves full screen by itself, the game follows. (The window's largest size is not set on macOS, since
    /// a window with one is zoomed by the green button, not made full screen.)
    /// </summary>
    private void FollowMacFullScreen()
    {
        bool systemFullScreen = WindowLimits.IsFullScreen(Window.Handle);
        if (_fullScreen)
        {
            _fullScreenSeen |= systemFullScreen;
            if (_fullScreenSeen && !systemFullScreen)
            {
                BoardDiagnostics.Say("the system left full screen; following");
                if (_nativeFullScreen)
                {
                    _fullScreen = false;
                    _nativeFullScreen = false;
                    _playWindowSize = Window.ClientBounds.Size;
                }
                else
                {
                    ToggleFullScreen();
                }
            }
        }
        else if (systemFullScreen)
        {
            BoardDiagnostics.Say("the system is full screen (green button); accepting it");
            _fullScreen = true;
            _fullScreenSeen = true;
            _nativeFullScreen = true;
        }
    }

    /// <summary>Keeps the gameplay window at the board's width-to-height ratio while resizing.</summary>
    private void KeepPlayWindowAspect(object? sender, EventArgs args)
    {
        if (OperatingSystem.IsMacOS() && WindowLimits.IsFullScreen(Window.Handle))
            return;

        // Full screen takes the whole display; the board keeps its own ratio inside it. Before and after play the
        // window is fixed.
        if (_fullScreen || _largestWindow.X <= 0)
            return;

        Point size = Window.ClientBounds.Size;
        Point wanted = AspectSize(size);
        if (wanted != size)
            WindowLimits.SetSize(Window.Handle, wanted.X, wanted.Y);
    }

    /// <summary>
    /// The size nearest a window size that has the board's ratio, within the smallest and largest sizes; it follows
    /// whichever dimension the player changed more since the last size.
    /// </summary>
    /// <param name="size">The window's client size in pixels.</param>
    /// <returns>The size to give it, which is the same size if it needs no change.</returns>
    private Point AspectSize(Point size)
    {
        if (size == _playWindowSize || size.X <= 0 || size.Y <= 0)
            return size;

        double ratio = (double)_settings.WindowWidth / _settings.WindowHeight;
        int widthFromHeight = (int)Math.Round(size.Y * ratio);
        int heightFromWidth = (int)Math.Round(size.X / ratio);
        if (size.X == widthFromHeight || size.Y == heightFromWidth)
        {
            _playWindowSize = size;
            return size;
        }

        bool followWidth = Math.Abs(size.X - _playWindowSize.X) >= Math.Abs(size.Y - _playWindowSize.Y) * ratio;
        int minimumWidth = Math.Min(_largestWindow.X,
            Math.Max(_settings.MinWindowWidth, (int)Math.Ceiling(_settings.MinWindowHeight * ratio)));
        int width = Math.Clamp(followWidth ? size.X : widthFromHeight, minimumWidth, _largestWindow.X);
        _playWindowSize = new Point(width, (int)Math.Round(width / ratio));
        return _playWindowSize;
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        FlowSettings flow = _data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");
        _flow = new SceneFlow(GraphicsDevice, _data, flow);
        _dialog = new ConfirmDialog(GraphicsDevice, _data);
        _dialog.Require((IEnumerable<string>?)flow.Questions?.Values ?? [], "Game/Flow.json");
        WindowLimits.HoldCloseRequests();
        _scene = _flow.Start();
        if (_scene.ResizableWindow)
        {
            if (_scene.FreeWindow)
                OpenFreeWindow();
            else
                OpenResizableWindow();
        }
    }

    /// <inheritdoc/>
    protected override void UnloadContent()
    {
        _scene?.Dispose();
        _scene = null;
        _dialog?.Dispose();
        _data.Dispose();
        base.UnloadContent();
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        if (_resizeError is { } failed)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failed).Throw();

        GamePadState gamePad = GamePad.GetState(PlayerIndex.One);
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();
        bool clickDown = mouse.LeftButton == ButtonState.Pressed;
        bool rightDown = mouse.RightButton == ButtonState.Pressed;
        bool confirmDown = _input.Confirm.IsDown(keyboard, gamePad);
        bool cancelDown = _input.Cancel.IsDown(keyboard, gamePad);

        // A question open over the game gets the keys and the mouse, and the scene waits behind it.
        bool asking = _dialog is { IsOpen: true };
        if (_dialog is { IsOpen: true } question)
        {
            string name = question.Name!;
            DialogAnswer answer = question.Update(mouse.Position, IsActive && clickDown && !_clickWasDown,
                confirmDown && !_confirmWasDown, cancelDown && !_cancelWasDown);
            if (answer == DialogAnswer.Confirmed)
            {
                if (question.ActionOf(name) == DialogAction.ReturnToTitle)
                    ReturnToTitle();
                else
                    Exit();
            }
        }

        // The quit key first closes what a scene has open, such as an enlarged card. A press that finds nothing
        // open asks the scene's question, such as whether to give up the match, or if it has none ends the game; so
        // does the window's Close button, which therefore asks to forfeit on the board.
        bool quitDown = _input.Quit.IsDown(keyboard, gamePad);
        bool quitPressed = quitDown && !_quitWasDown && !asking;
        bool closesFirst = quitPressed && _scene is { ClosesOnQuit: true };
        bool closeAsked = WindowLimits.TakeCloseRequest() && !asking;
        if ((quitPressed && !closesFirst) || closeAsked)
        {
            // The Close button asks the same question as the quit key: on the board whether to forfeit, on the title screen whether to exit.
            string? asked = _scene is null ? null : _flow!.QuestionFor(_scene);
            if (asked is not null)
                _dialog!.Open(asked);
            else
                Exit();
        }

        _quitWasDown = quitDown;
        _confirmWasDown = confirmDown;
        _cancelWasDown = cancelDown;

        if (_largestWindow.X > 0 && Environment.TickCount64 >= _nextReport)
        {
            _nextReport = Environment.TickCount64 + 1000;
            (int w, int h) = WindowLimits.GetSize(Window.Handle);
            BoardDiagnostics.Say($"state: flags 0x{WindowLimits.Flags(Window.Handle):X}, window {w}x{h}, drawing area {GraphicsDevice.PresentationParameters.BackBufferWidth}x{GraphicsDevice.PresentationParameters.BackBufferHeight}, "
                + $"viewport {GraphicsDevice.Viewport.Width}x{GraphicsDevice.Viewport.Height}, own full screen {_fullScreen}");
        }

        if (OperatingSystem.IsMacOS() && (_largestWindow.X > 0 || _freeWindow))
            FollowMacFullScreen();
        if (!_fullScreen && _largestWindow.X > 0 && WindowLimits.IsMaximized(Window.Handle))
            FitMaximizedWindow();

        bool fullScreenDown = _input.FullScreen.IsDown(keyboard, gamePad);
        if (fullScreenDown && !_fullScreenWasDown && IsActive && _scene is { ResizableWindow: true, OwnWindowSize: null })
            ToggleFullScreen();
        _fullScreenWasDown = fullScreenDown;

        bool skipDown = _input.Skip.IsDown(keyboard, gamePad);

        // Scenes pause while the window is in the background, and while a question is open.
        if (_scene is { } scene && IsActive && _dialog is not { IsOpen: true } && !asking)
        {
            IScene next = scene.Update(gameTime.ElapsedGameTime,
                new SceneInput(skipDown && !_skipWasDown, mouse.Position, clickDown && !_clickWasDown, clickDown,
                    rightDown && !_rightWasDown, closesFirst, TakeTyped(), mouse.ScrollWheelValue - _scrollWheelBefore));
            if (next == scene && scene.TakeQuitRequest())
            {
                // The Quit button asks what the quit key would on this screen.
                if (_flow!.QuestionFor(scene) is { } quitQuestion)
                    _dialog!.Open(quitQuestion);
                else
                    Exit();
            }

            if (next != scene)
            {
                if (next.OwnWindowSize is { } ownSize)
                {
                    OpenOwnWindow(ownSize);
                }
                else if (scene.OwnWindowSize is not null && next.ResizableWindow)
                {
                    CloseOwnWindow(next);
                }
                else if (next.ResizableWindow && !scene.ResizableWindow)
                {
                    if (next.FreeWindow)
                        OpenFreeWindow();
                    else
                        OpenResizableWindow();
                }
                else if (scene.FreeWindow && !next.ResizableWindow)
                {
                    OpenFixedWindow();
                }
                else if (next.ResizableWindow && scene.ResizableWindow && next.FreeWindow != scene.FreeWindow)
                {
                    // Between a free-shaped window (the town) and a fixed-ratio one (the dungeon).
                    if (next.FreeWindow)
                        OpenFreeWindow();
                    else
                        OpenResizableWindow();
                }

                scene.Dispose();
                _scene = next;
            }
        }

        _skipWasDown = skipDown;
        // In full screen the drawing area is the display's, which ToggleFullScreen set; the system's own full screen on
        // macOS is the window's.
        if ((!_fullScreen || _nativeFullScreen) && (_largestWindow.X > 0 || _freeWindow || _scene?.OwnWindowSize is not null))
            KeepDrawingAreaOnWindow();
        _clickWasDown = clickDown;
        _rightWasDown = rightDown;
        _scrollWheelBefore = mouse.ScrollWheelValue;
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
        _dialog?.Draw();
        base.Draw(gameTime);
    }
}
