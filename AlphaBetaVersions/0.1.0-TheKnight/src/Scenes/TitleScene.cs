// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheKnight.Data;

namespace TheKnight.Scenes;

/// <summary>The game title, one word centred above another, followed after a pause by the Play button.</summary>
internal sealed class TitleScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly TitleSettings _settings;
    private readonly SpriteBatch _sprites;
    // Both words are trimmed to their letters and drawn at their relative sizes
    // (see TitleScreen/TitleScreenArt.json), so one scale applies to both.
    private readonly Texture2D _topWord;
    private readonly Texture2D _mainWord;
    private readonly Texture2D _playButton;
    private TimeSpan _time;

    /// <summary>Loads the title screen.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    public TitleScene(GraphicsDevice device, GameData data)
    {
        _device = device;
        _data = data;
        _settings = data.Load<TitleSettings>("TitleScreen/TitleScreen.json");
        _sprites = new SpriteBatch(device);
        _topWord = data.LoadTexture(device, _settings.TopWordImage);
        _mainWord = data.LoadTexture(device, _settings.MainWordImage);
        _playButton = data.LoadTexture(device, _settings.PlayButton.Image);
    }

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _time += elapsed;
        return input.Clicked && ButtonShown && Arrange().Button.Contains(input.Pointer)
            ? new GameBoardScene(_device, _data)
            : this;
    }

    /// <summary>True once the Play button has appeared.</summary>
    private bool ButtonShown => _time >= TimeSpan.FromSeconds(_settings.PlayButton.DelaySeconds);

    // Where the title and the button go in the current window.
    /// <summary>Works out where the title and the button go in the current window.</summary>
    /// <returns>The title's scale, top and word gap, and the button's area.</returns>
    private (float Scale, float Top, float Gap, Rectangle Button) Arrange()
    {
        Viewport view = _device.Viewport;
        float gap = _topWord.Height * _settings.WordGapFraction;
        float blockHeight = _topWord.Height + gap + _mainWord.Height;
        // The height limit only takes effect in a window much wider than 16:9.
        float scale = Math.Min(view.Width * _settings.MainWordWidthFraction / _mainWord.Width,
            view.Height * _settings.MaxHeightFraction / blockHeight);
        float top = (view.Height - blockHeight * scale) / 2;

        PlayButtonSettings button = _settings.PlayButton;
        float titleBottom = top + blockHeight * scale;
        float space = view.Height - titleBottom;
        float height = Math.Min(view.Height * button.HeightFraction, space * button.MaxSpaceFraction);
        float width = height * _playButton.Width / _playButton.Height;
        var bounds = new Rectangle((int)((view.Width - width) / 2), (int)(titleBottom + (space - height) / 2),
            (int)width, (int)height);
        return (scale, top, gap, bounds);
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Viewport view = _device.Viewport;
        (float scale, float top, float gap, Rectangle button) = Arrange();

        _device.Clear(_settings.BackgroundColor);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        DrawCentred(_topWord, top, scale);
        DrawCentred(_mainWord, top + (_topWord.Height + gap) * scale, scale);

        if (ButtonShown)
            DrawCentred(_playButton, button.Y, (float)button.Height / _playButton.Height);

        _sprites.End();

        void DrawCentred(Texture2D image, float y, float imageScale) => _sprites.Draw(image,
            new Vector2((view.Width - image.Width * imageScale) / 2, y), null, Color.White, 0,
            Vector2.Zero, imageScale, SpriteEffects.None, 0);
    }

    // The textures belong to GameData.
    /// <inheritdoc/>
    public void Dispose() => _sprites.Dispose();
}
