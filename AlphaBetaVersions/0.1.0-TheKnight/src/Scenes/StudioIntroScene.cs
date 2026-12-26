// 261130_code
// 261130_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ShovelchickGames.Startup;
using TheKnight.Data;

namespace TheKnight.Scenes;

/// <summary>Plays the studio intro, holds its last frame, fades out, then moves to the title.</summary>
internal sealed class StudioIntroScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly StudioIntroSettings _settings;
    private readonly ShovelchickIntro _intro;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private TimeSpan _time;

    /// <summary>Loads the intro.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    public StudioIntroScene(GraphicsDevice device, GameData data)
    {
        _device = device;
        _data = data;
        _settings = data.Load<StudioIntroSettings>("SGIntro/SGIntro.json");
        _intro = new ShovelchickIntro(device,
            data.LoadTexture(device, _settings.Ident.WordmarkImage), _settings.Ident);
        _sprites = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>When the fade begins.</summary>
    private TimeSpan FadeStart => _intro.AnimationDuration + TimeSpan.FromSeconds(_settings.HoldSeconds);

    /// <summary>How long the fade takes.</summary>
    private TimeSpan FadeDuration => TimeSpan.FromSeconds(_settings.FadeSeconds);

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _time += elapsed;
        _intro.Advance(elapsed);

        // The last update at full fade is drawn before the title replaces it.
        return input.SkipPressed || _time > FadeStart + FadeDuration
            ? new TitleScene(_device, _data)
            : this;
    }

    /// <inheritdoc/>
    public void Draw()
    {
        _intro.Draw();

        if (_time > FadeStart)
        {
            float fade = MathHelper.Clamp((float)((_time - FadeStart) / FadeDuration), 0, 1);
            _sprites.Begin();
            _sprites.Draw(_pixel, _device.Viewport.Bounds, _settings.FadeColor * fade);
            _sprites.End();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _intro.Dispose();
        _sprites.Dispose();
        _pixel.Dispose();
    }
}
