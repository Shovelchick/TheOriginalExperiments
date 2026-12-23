using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Core;

/// <summary>Smooth-follow camera clamped to the level, with trauma-based screen shake.</summary>
public sealed class Camera
{
    private readonly Random _rng = new();
    private float _trauma;

    public Vector2 Position;
    public bool ShakeEnabled = true;
    public Vector2 ShakeOffset { get; private set; }

    public void Shake(float amount) => _trauma = MathF.Min(1, _trauma + amount);

    public void Snap(Vector2 target, int levelW, int levelH)
    {
        Position = Clamp(target - new Vector2(GlitterGame.VirtualWidth / 2f, GlitterGame.VirtualHeight / 2f), levelW, levelH);
    }

    public void Follow(Vector2 target, float lookAhead, int levelW, int levelH, float dt)
    {
        var desired = Clamp(target + new Vector2(lookAhead, -10) - new Vector2(GlitterGame.VirtualWidth / 2f, GlitterGame.VirtualHeight / 2f), levelW, levelH);
        Position = Vector2.Lerp(Position, desired, 1 - MathF.Exp(-dt * 7));
        _trauma = MathF.Max(0, _trauma - dt * 1.6f);
        float s = ShakeEnabled ? _trauma * _trauma * 7 : 0;
        ShakeOffset = new Vector2((float)(_rng.NextDouble() * 2 - 1) * s, (float)(_rng.NextDouble() * 2 - 1) * s);
    }

    private static Vector2 Clamp(Vector2 p, int w, int h)
    {
        float maxX = MathF.Max(0, w - GlitterGame.VirtualWidth), maxY = MathF.Max(0, h - GlitterGame.VirtualHeight);
        return new Vector2(Math.Clamp(p.X, 0, maxX), Math.Clamp(p.Y, 0, maxY));
    }

    internal Matrix SmoothView() => Matrix.CreateTranslation(-Position.X + ShakeOffset.X, -Position.Y + ShakeOffset.Y, 0);

    /// <summary>Integer-snapped view transform for crisp pixels.</summary>
    public Matrix View(float parallax = 1f) =>
        Matrix.CreateTranslation(MathF.Round(-Position.X * parallax + ShakeOffset.X), MathF.Round(-Position.Y * parallax + ShakeOffset.Y), 0);
}
