// 261207_code
// 261207_documentation

using Dungine.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>
/// The game title, one line of text in the middle of the screen, with a sound as it appears. The row of buttons
/// (New Game, Load Game, Settings and Quit) follows under it after a pause, or at once on a click.
/// </summary>
internal sealed class TitleScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _next;
    private readonly UiFont _menuFont;
    private readonly TitleSettings _settings;
    private readonly SpriteBatch _sprites;
    private readonly UiFont _titleFont;
    private readonly SoundEffect? _appearanceSound;
    private readonly Texture2D _pixelTexture;
    private bool _hasDrawnTitle;
    private bool _quitRequested;
    private TimeSpan _time;

    /// <summary>Loads the title screen.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="next">Makes the screen that the New Game button (action <c>Play</c>) leads to.</param>
    public TitleScene(GraphicsDevice device, GameData data, Func<IScene> next)
    {
        _device = device;
        _next = next;
        _settings = data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json");
        _sprites = new SpriteBatch(device);
        _pixelTexture = new Texture2D(device, 1, 1);
        _pixelTexture.SetData([Color.White]);
        _titleFont = new UiFont(device, data, _settings.TitleFont);
        if (_settings.AppearanceSound is { } sound)
            _appearanceSound = data.LoadSound(sound);
        _menuFont = new UiFont(device, data, _settings.MenuButtons.Font);
    }

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _time += elapsed;
        if (input.Clicked)
        {
            // An early click only brings up the button; it takes another to press it.
            if (!ButtonShown)
                _time = TimeSpan.FromSeconds(_settings.MenuButtons.DelaySeconds);
            else
            {
                MenuButton[] buttons = _settings.MenuButtons.Buttons;
                Rectangle[] areas = ArrangeButtons();
                for (int index = 0; index < buttons.Length; index++)
                {
                    if (!areas[index].Contains(input.Pointer))
                        continue;

                    return buttons[index].Action switch
                    {
                        TitleAction.Play => _next(),
                        TitleAction.Quit => RequestQuit(),
                        _ => this,
                    };
                }
            }
        }

        return this;
    }

    /// <inheritdoc/>
    public bool TakeQuitRequest()
    {
        bool requested = _quitRequested;
        _quitRequested = false;
        return requested;
    }

    /// <summary>Notes that the Quit button was pressed.</summary>
    /// <returns>This scene, which stays until the game answers the request.</returns>
    private TitleScene RequestQuit()
    {
        _quitRequested = true;
        return this;
    }

    /// <summary>True once the buttons have appeared.</summary>
    private bool ButtonShown => _time >= TimeSpan.FromSeconds(_settings.MenuButtons.DelaySeconds);

    /// <summary>The title's text size in the current window, before any shrinking to fit its width.</summary>
    private float TitleSize => _device.Viewport.Height * _settings.TitleHeightFraction;

    /// <summary>Works out where the buttons go in the current window: in the space under the title.</summary>
    /// <returns>The area of each button.</returns>
    private Rectangle[] ArrangeButtons()
    {
        Viewport view = _device.Viewport;
        return TitleButtonRow.Layout(_settings.MenuButtons, view.Width, view.Height, (view.Height + TitleSize) / 2,
            _menuFont.Width);
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Viewport view = _device.Viewport;
        Rectangle[] buttons = ArrangeButtons();

        _device.Clear(_settings.BackgroundColor);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        _titleFont.SetTransform(Matrix.Identity);
        _titleFont.DrawMiddle(_sprites, _settings.Title, new Vector2(view.Width / 2f, view.Height / 2f), TitleSize,
            _settings.TitleColor, view.Width * _settings.MaxTitleWidthFraction);

        if (ButtonShown)
        {
            MenuButtonsSettings menu = _settings.MenuButtons;
            _menuFont.SetTransform(Matrix.Identity);
            for (int index = 0; index < buttons.Length; index++)
            {
                _sprites.Draw(_pixelTexture, buttons[index], menu.Fill);
                _menuFont.DrawMiddle(_sprites, menu.Buttons[index].Text, buttons[index].Center.ToVector2(),
                    buttons[index].Height * TitleButtonRow.TextHeightFraction, menu.TextColor, buttons[index].Width * 0.9f);
            }
        }

        _sprites.End();

        if (!_hasDrawnTitle)
        {
            _hasDrawnTitle = true;
            _appearanceSound?.Play();
        }
    }

    // The sound belongs to GameData.
    /// <inheritdoc/>
    public void Dispose()
    {
        _sprites.Dispose();
        _pixelTexture.Dispose();
        _menuFont.Dispose();
        _titleFont.Dispose();
    }
}
