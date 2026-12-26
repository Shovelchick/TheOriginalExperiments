// 261206_code
// 261204_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Scenes;

/// <summary>
/// Shows still images silently, one after another, before the next screen. Each image is held for a few seconds,
/// then slides off to the left while the next slides in from the right.
/// </summary>
internal sealed class StudioLogoScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _next;
    private readonly StudioLogoSettings _settings;
    private readonly Texture2D[] _images;
    private readonly Color[] _backgrounds;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private TimeSpan _time;

    /// <summary>Loads the images.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="next">Makes the screen that follows.</param>
    /// <exception cref="InvalidDataException">No images are listed.</exception>
    public StudioLogoScene(GraphicsDevice device, GameData data, Func<IScene> next)
    {
        _device = device;
        _next = next;
        _settings = data.Load<StudioLogoSettings>("Game/StudioLogo/StudioLogo.json");
        if (_settings.Images.Length == 0)
            throw new InvalidDataException(data.AssetPath("Game/StudioLogo/StudioLogo.json") + " needs at least one image.");

        _images = [.. _settings.Images.Select(file => data.LoadTexture(device, file))];
        // Every image sits on the first image's background, so the screens match.
        var corner = new Color[1];
        _images[0].GetData(0, new Rectangle(0, 0, 1, 1), corner, 0, 1);
        _backgrounds = [.. _images.Select(_ => _settings.BackgroundColor ?? corner[0])];
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    private double Hold => _settings.HoldSeconds;

    private double Slide => Math.Max(0.0001, _settings.SlideSeconds);

    /// <summary>The length of one image's turn: its hold, then the slide to the next one.</summary>
    private double Step => Hold + Slide;

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        if (input.SkipPressed || input.Clicked)
            return _next();

        _time += elapsed;
        double total = Step * (_images.Length - 1) + Hold;
        return _time.TotalSeconds >= total ? _next() : this;
    }

    /// <inheritdoc/>
    public void Pause()
    {
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Rectangle view = _device.Viewport.Bounds;
        int index = Math.Min(_images.Length - 1, (int)(_time.TotalSeconds / Step));
        double into = _time.TotalSeconds - index * Step;
        double slide = index < _images.Length - 1 ? Math.Clamp((into - Hold) / Slide, 0, 1) : 0;
        double eased = slide * slide * (3 - 2 * slide);
        int shift = (int)Math.Round(eased * view.Width);

        _device.Clear(_backgrounds[index]);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        DrawPanel(index, -shift, view);
        if (slide > 0)
            DrawPanel(index + 1, view.Width - shift, view);
        _sprites.End();
    }

    private void DrawPanel(int index, int left, Rectangle view)
    {
        Texture2D image = _images[index];
        _sprites.Draw(_pixel, new Rectangle(left, 0, view.Width, view.Height), _backgrounds[index]);
        float scale = Math.Min((float)view.Width / image.Width, (float)view.Height / image.Height);
        int width = (int)MathF.Round(image.Width * scale);
        int height = (int)MathF.Round(image.Height * scale);
        _sprites.Draw(image, new Rectangle(left + (view.Width - width) / 2, (view.Height - height) / 2, width, height), Color.White);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (Texture2D image in _images)
            image.Dispose();
        _sprites.Dispose();
        _pixel.Dispose();
    }
}
