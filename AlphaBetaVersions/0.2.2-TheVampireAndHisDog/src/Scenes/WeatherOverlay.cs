// 261206_code
// 261206_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheVampireAndHisDog.Scenes;

/// <summary>The weather drawn over a scene.</summary>
internal enum WeatherKind
{
    /// <summary>No weather overlay.</summary>
    None,
    /// <summary>Drifting shafts of sunlight.</summary>
    Sunny,
    /// <summary>Gusts carrying leaves.</summary>
    Windy,
    /// <summary>Slanting rain.</summary>
    Rainy,
    /// <summary>Heavy rain with lightning and thunder.</summary>
    Thunderstorm,
    /// <summary>Slowly falling snowflakes.</summary>
    Snow,
    /// <summary>Dense snow carried by strong wind.</summary>
    Blizzard
}

/// <summary>Draws animated weather over any scene's artwork rectangle.</summary>
internal sealed class WeatherOverlay : IDisposable
{
    private const double StormPeriod = 9;
    private const double LightningAt = 1;
    private const double ThunderAt = 2.15;
    private static readonly float[] SunshaftWidths = [0.065f, 0.28f, 0.54f, 0.10f, 0.40f, 0.16f, 0.61f];

    private readonly GraphicsDevice _device;
    private readonly Texture2D _pixel;
    private readonly Texture2D _beam;
    private readonly RasterizerState _clip = new() { ScissorTestEnable = true };
    private readonly (float X, float Y, float Variation)[] _particles = new (float, float, float)[360];
    private double _seconds;

    /// <summary>Creates the shared weather textures and particle seeds.</summary>
    /// <param name="device">The device used to draw the weather.</param>
    public WeatherOverlay(GraphicsDevice device)
    {
        _device = device;
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        _beam = new Texture2D(device, 128, 32);
        var pixels = new Color[_beam.Width * _beam.Height];
        for (int y = 0; y < _beam.Height; y++)
        {
            for (int x = 0; x < _beam.Width; x++)
            {
                float along = x / (float)(_beam.Width - 1);
                float across = MathF.Abs(y * 2f / (_beam.Height - 1) - 1);
                float spread = 0.30f + along * 0.70f;
                float edge = MathHelper.Clamp(1 - across / spread, 0, 1);
                pixels[y * _beam.Width + x] = Color.White * (edge * edge * (1 - along));
            }
        }
        _beam.SetData(pixels);

        var random = new Random(471);
        for (int i = 0; i < _particles.Length; i++)
            _particles[i] = (random.NextSingle(), random.NextSingle(), random.NextSingle());
    }

    private double _stormSeconds;

    /// <summary>Advances the weather animation by game time.</summary>
    /// <param name="elapsed">Time since the last scene update.</param>
    /// <param name="weather">The active weather.</param>
    /// <returns>Whether a lightning strike's thunder is due.</returns>
    public bool Update(TimeSpan elapsed, WeatherKind weather)
    {
        _seconds += elapsed.TotalSeconds;
        if (weather != WeatherKind.Thunderstorm)
        {
            _stormSeconds = 0;
            return false;
        }

        double previous = _stormSeconds;
        _stormSeconds += elapsed.TotalSeconds;
        return Math.Floor((_stormSeconds - ThunderAt) / StormPeriod) >
            Math.Floor((previous - ThunderAt) / StormPeriod);
    }

    /// <summary>The current animation time, shared with scenery reacting to weather.</summary>
    public double Seconds => _seconds;

    /// <summary>Draws weather clipped to the scene area. The sprite batch must be closed on entry.</summary>
    /// <param name="sprites">The scene's sprite batch.</param>
    /// <param name="area">Scene bounds relative to the graphics viewport.</param>
    /// <param name="weather">The effect to draw.</param>
    /// <param name="winter">Whether to omit windblown leaves.</param>
    public void Draw(SpriteBatch sprites, Rectangle area, WeatherKind weather, bool winter = false)
    {
        if (weather == WeatherKind.None || area.Width <= 0 || area.Height <= 0)
            return;

        Rectangle previousScissor = _device.ScissorRectangle;
        RasterizerState previousRasterizer = _device.RasterizerState;
        Viewport view = _device.Viewport;
        var scissor = new Rectangle(area.X + view.X, area.Y + view.Y, area.Width, area.Height);
        _device.ScissorRectangle = Rectangle.Intersect(view.Bounds, scissor);
        sprites.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: _clip);
        switch (weather)
        {
            case WeatherKind.Sunny:
                DrawSun(sprites, area);
                break;
            case WeatherKind.Windy:
                DrawWind(sprites, area, winter);
                break;
            case WeatherKind.Snow:
            case WeatherKind.Blizzard:
                DrawSnow(sprites, area, weather == WeatherKind.Blizzard);
                break;
            case WeatherKind.Rainy:
                DrawRain(sprites, area, storm: false);
                break;
            case WeatherKind.Thunderstorm:
                DrawRain(sprites, area, storm: true);
                float flashAge = (float)(_stormSeconds % StormPeriod - LightningAt);
                if (flashAge is >= 0 and < 0.38f)
                {
                    float light = MathF.Sin(flashAge / 0.38f * MathF.PI);
                    sprites.Draw(_pixel, area, new Color(196, 218, 255) * (light * 0.42f));
                }
                break;
        }
        sprites.End();
        _device.RasterizerState = previousRasterizer;
        _device.ScissorRectangle = previousScissor;
    }

    /// <summary>Draws bright, feathered rays with a subtle shimmer.</summary>
    /// <param name="sprites">The active batch.</param>
    /// <param name="area">The scene bounds.</param>
    private void DrawSun(SpriteBatch sprites, Rectangle area)
    {
        for (int i = 0; i < 7; i++)
        {
            float travel = Wrap(i / 7.0 + _seconds * (0.0055 + i * 0.00045));
            float edgeFade = MathHelper.SmoothStep(0, 1, Math.Min(travel, 1 - travel) / 0.14f);
            float strength = MathHelper.Clamp(0.66f + (float)Math.Sin(_seconds * (0.29 + i * 0.054) + i) * 0.78f, 0, 1);
            // Vary each shaft independently so the shimmer stops short of a synchronized flash.
            float shimmer = 0.95f + (float)Math.Sin(_seconds * (2.1 + i * 0.12) + i * 1.7) * 0.035f
                + (float)Math.Sin(_seconds * 3.7 + i * 2.3) * 0.015f;
            float width = SunshaftWidths[i];
            DrawBeam(sprites, Position(area, 0.24f + travel * 1.10f, -0.08f),
                area.Height * (1.11f + i * 0.045f), area.Height * width,
                2.10f + i * 0.016f, new Color(255, 239, 188) * (0.67f * edgeFade * strength * shimmer));
        }
    }

    /// <summary>Draws gust streaks and tumbling leaves.</summary>
    /// <param name="sprites">The active batch.</param>
    /// <param name="area">The scene bounds.</param>
    /// <param name="winter">Whether to omit windblown leaves.</param>
    private void DrawWind(SpriteBatch sprites, Rectangle area, bool winter)
    {
        for (int i = 0; i < (winter ? 14 : 106); i++)
        {
            var (x, y, variation) = _particles[i];
            float phase = (float)(_seconds * (2 + variation) + i);
            float across = Wrap(x + _seconds * (0.12 + variation * 0.20));
            float height = i < 14 ? y : 0.47f + y * 0.48f;
            var point = Position(area, across * 1.2f - 0.1f,
                height + MathF.Sin(phase) * (i < 14 ? 0.035f : 0.012f));
            if (i < 14)
            {
                DrawBeam(sprites, point, area.Height * (0.14f + variation * 0.32f), area.Height * 0.018f,
                    -0.12f, Color.White * 0.30f);
            }
            else
            {
                float length = area.Height * (0.004f + variation * 0.006f);
                var leaf = Color.Lerp(new Color(118, 141, 64), new Color(213, 160, 79), variation);
                sprites.Draw(_pixel, point, null, leaf * 0.86f, phase, new Vector2(0.5f),
                    new Vector2(length, Math.Max(0.7f, length * MathF.Abs(MathF.Cos(phase)) * 0.55f)), SpriteEffects.None, 0);
            }
        }
    }

    /// <summary>Draws a cool rain veil and slanting drops.</summary>
    /// <param name="sprites">The active batch.</param>
    /// <param name="area">The scene bounds.</param>
    /// <param name="storm">Whether to draw the denser, faster storm rain.</param>
    private void DrawRain(SpriteBatch sprites, Rectangle area, bool storm)
    {
        sprites.Draw(_pixel, area, new Color(42, 61, 87) * (storm ? 0.47f : 0.26f));
        int count = storm ? _particles.Length : 220;
        for (int i = 0; i < count; i++)
        {
            var (x, y, variation) = _particles[i];
            double fall = _seconds * (0.85 + variation * 0.85) * (storm ? 1.55 : 1);
            var point = Position(area, Wrap(x - fall * 0.18) * 1.1f - 0.05f,
                Wrap(y + fall) * 1.1f - 0.05f);
            sprites.Draw(_pixel, point, null, new Color(191, 215, 235) * (0.23f + variation * 0.32f),
                1.90f, Vector2.Zero, new Vector2(area.Height * (0.014f + variation * 0.021f),
                    Math.Max(0.7f, area.Height * 0.0017f)), SpriteEffects.None, 0);
        }
    }

    /// <summary>Draws flurries or wind-driven snow and a blizzard veil.</summary>
    /// <param name="sprites">The active batch.</param>
    /// <param name="area">The scene bounds.</param>
    /// <param name="blizzard">Whether to use heavier, faster snowfall.</param>
    private void DrawSnow(SpriteBatch sprites, Rectangle area, bool blizzard)
    {
        if (blizzard)
            sprites.Draw(_pixel, area, new Color(188, 208, 225) * 0.19f);

        double gust = Math.Sin(_seconds * 0.76) * (blizzard ? 0.14 : 0.065) +
            Math.Sin(_seconds * 0.29) * (blizzard ? 0.12 : 0.045);
        int count = blizzard ? _particles.Length : 145;
        for (int i = 0; i < count; i++)
        {
            var (x, y, variation) = _particles[i];
            double drift = _seconds * (blizzard ? 0.42 + variation * 0.52 : 0.018 + variation * 0.025);
            double fall = _seconds * (blizzard ? 0.27 + variation * 0.31 : 0.066 + variation * 0.11);
            float flutter = (float)Math.Sin(_seconds * (1.2 + variation) + i) * 0.016f;
            Vector2 point = Position(area, Wrap(x + drift + gust * (0.6 + variation) + flutter), Wrap(y + fall));
            float size = Math.Max(1, area.Height * (0.0014f + variation * 0.0036f));
            sprites.Draw(_pixel, point, null, Color.White * (0.40f + variation * 0.47f), blizzard ? 0.25f + (float)gust : 0.78f,
                new Vector2(0.5f), new Vector2(size * (blizzard ? 3.1f : 1), size), SpriteEffects.None, 0);
        }
    }

    /// <summary>Draws a tapered streak from its bright end.</summary>
    /// <param name="sprites">The active batch.</param>
    /// <param name="point">The streak's starting point.</param>
    /// <param name="length">The streak's length in pixels.</param>
    /// <param name="width">The streak's width in pixels.</param>
    /// <param name="angle">The rotation in radians.</param>
    /// <param name="color">The streak's color and opacity.</param>
    private void DrawBeam(SpriteBatch sprites, Vector2 point, float length, float width, float angle, Color color) =>
        sprites.Draw(_beam, point, null, color, angle, new Vector2(0, _beam.Height / 2f),
            new Vector2(length / _beam.Width, width / _beam.Height), SpriteEffects.None, 0);

    /// <summary>Places a point by fractions of the scene area.</summary>
    /// <param name="area">The scene bounds.</param>
    /// <param name="x">The fraction across the scene.</param>
    /// <param name="y">The fraction down the scene.</param>
    /// <returns>The position in drawing pixels.</returns>
    private static Vector2 Position(Rectangle area, float x, float y) =>
        new(area.X + area.Width * x, area.Y + area.Height * y);

    /// <summary>Wraps a particle coordinate into the unit interval.</summary>
    /// <param name="value">The unbounded coordinate.</param>
    /// <returns>A fraction from zero up to one.</returns>
    private static float Wrap(double value) => (float)(value - Math.Floor(value));

    /// <inheritdoc/>
    public void Dispose()
    {
        _clip.Dispose();
        _beam.Dispose();
        _pixel.Dispose();
    }
}
