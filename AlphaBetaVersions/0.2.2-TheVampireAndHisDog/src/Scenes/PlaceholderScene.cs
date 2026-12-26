// 261206_code
// 261206_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>
/// A screen with one line of words in the middle and a button at the bottom centre, standing in for a screen that is
/// not made yet, such as the game's intro. Clicking the button goes on to the next screen.
/// </summary>
internal sealed class PlaceholderScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _next;
    private readonly PlaceholderSettings _settings;
    private readonly SpriteBatch _sprites;
    private readonly UiFont _font;

    /// <summary>Loads the placeholder screen.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="file">The settings file's path inside AppData.</param>
    /// <param name="next">Makes the screen that the button leads to.</param>
    public PlaceholderScene(GraphicsDevice device, GameData data, string file, Func<IScene> next)
    {
        _device = device;
        _next = next;
        _settings = data.Load<PlaceholderSettings>(file);
        _sprites = new SpriteBatch(device);
        _font = new UiFont(device, data, _settings.Font);
    }

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input) =>
        input.Clicked && ButtonArea().Contains(input.Pointer) ? _next() : this;

    /// <summary>Works out where the button goes in the current window.</summary>
    /// <returns>The button's area, at the bottom centre, as wide as its words need.</returns>
    private Rectangle ButtonArea()
    {
        Viewport view = _device.Viewport;
        float size = view.Height * _settings.ButtonHeightFraction;
        int width = (int)MathF.Ceiling(Math.Min(_font.Width(_settings.ButtonText, size) + size, view.Width));
        int height = (int)MathF.Ceiling(size * 1.6f);
        int bottom = view.Height - (int)(view.Height * _settings.ButtonBottomFraction);
        return new Rectangle((view.Width - width) / 2, bottom - height, width, height);
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Viewport view = _device.Viewport;
        Rectangle button = ButtonArea();
        _device.Clear(_settings.BackgroundColor);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        _font.SetTransform(Matrix.Identity);
        _font.DrawMiddle(_sprites, _settings.Message, new Vector2(view.Width / 2f, view.Height / 2f),
            view.Height * _settings.MessageHeightFraction, _settings.TextColor, view.Width * 0.95f);
        _font.DrawMiddle(_sprites, _settings.ButtonText, button.Center.ToVector2(),
            view.Height * _settings.ButtonHeightFraction, _settings.TextColor, button.Width);
        _sprites.End();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _sprites.Dispose();
        _font.Dispose();
    }
}
