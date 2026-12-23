using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Core;

/// <summary>
/// Full-screen finishing: bloom, a camera punch, colour fringing on heavy hits and screen flashes.
/// Built only from blend states, so it needs no shader compiler.
/// </summary>
public sealed class PostFx : IDisposable
{
    private const int Levels = 4;

    // destination - source: used to remove everything dimmer than the threshold
    private static readonly BlendState Subtract = new()
    {
        ColorSourceBlend = Blend.One,
        ColorDestinationBlend = Blend.One,
        ColorBlendFunction = BlendFunction.ReverseSubtract,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.One,
    };

    private readonly GraphicsDevice _gd;
    private readonly RenderTarget2D?[] _chain = new RenderTarget2D?[Levels];
    private Point _size;
    private float _aberration, _punch, _flash;
    private Color _flashColor = Color.White;

    public PostFx(GraphicsDevice gd) => _gd = gd;

    public bool Bloom { get; set; } = true;

    /// <summary>Kicks the camera. <paramref name="amount"/> runs from 0 to 1.</summary>
    public void Impact(float amount)
    {
        _punch = MathF.Max(_punch, amount);
        _aberration = MathF.Max(_aberration, amount);
    }

    public void Flash(Color color, float strength)
    {
        _flashColor = color;
        _flash = MathF.Max(_flash, strength);
    }

    public void Reset() => _punch = _aberration = _flash = 0;

    public void Update(float dt)
    {
        _punch *= MathF.Exp(-dt * 9);
        _aberration *= MathF.Exp(-dt * 6);
        _flash = MathF.Max(0, _flash - dt * 2.2f);
    }

    /// <summary>Extracts and blurs the bright parts of the frame. Call before presenting.</summary>
    public void Prepare(SpriteBatch sb, Texture2D frame, Texture2D pixel)
    {
        if (!Bloom) return;
        Ensure(frame.Width, frame.Height);
        Texture2D source = frame;
        for (int i = 0; i < Levels; i++)
        {
            var target = _chain[i]!;
            _gd.SetRenderTarget(target);
            _gd.Clear(Color.Black);
            sb.Begin(samplerState: SamplerState.LinearClamp);
            sb.Draw(source, target.Bounds, Color.White);
            sb.End();
            if (i == 0)
            {
                sb.Begin(blendState: Subtract);
                sb.Draw(pixel, target.Bounds, new Color(148, 148, 148));
                sb.End();
            }
            source = target;
        }
    }

    public void Present(SpriteBatch sb, Texture2D frame, Texture2D pixel, Rectangle destination)
    {
        int grow = (int)(destination.Width * 0.018f * _punch);
        var rect = destination;
        rect.Inflate(grow, grow * 9 / 16);
        // The punch must never spill into the letterbox.
        var previous = _gd.ScissorRectangle;
        _gd.ScissorRectangle = Rectangle.Intersect(destination, _gd.Viewport.Bounds);
        using var scissor = new RasterizerState { ScissorTestEnable = true, CullMode = CullMode.None };

        int fringe = (int)(destination.Width * 0.006f * _aberration);
        if (fringe == 0)
        {
            sb.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: scissor);
            sb.Draw(frame, rect, Color.White);
            sb.End();
        }
        else
        {
            sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, rasterizerState: scissor);
            sb.Draw(frame, new Rectangle(rect.X - fringe, rect.Y, rect.Width, rect.Height), new Color(255, 0, 0));
            sb.Draw(frame, rect, new Color(0, 255, 0));
            sb.Draw(frame, new Rectangle(rect.X + fringe, rect.Y, rect.Width, rect.Height), new Color(0, 0, 255));
            sb.End();
        }

        sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, rasterizerState: scissor);
        if (Bloom)
            for (int i = 0; i < Levels; i++)
                if (_chain[i] is { } level) sb.Draw(level, rect, Color.White * (i == 0 ? 0.42f : 0.34f));
        if (_flash > 0) sb.Draw(pixel, destination, _flashColor * MathF.Min(1, _flash));
        sb.End();
        _gd.ScissorRectangle = previous;
    }

    private void Ensure(int width, int height)
    {
        if (_size == new Point(width, height) && _chain[0] != null) return;
        _size = new Point(width, height);
        for (int i = 0; i < Levels; i++)
        {
            _chain[i]?.Dispose();
            _chain[i] = new RenderTarget2D(_gd, Math.Max(1, width >> (i + 1)), Math.Max(1, height >> (i + 1)));
        }
    }

    public void Dispose()
    {
        foreach (var t in _chain) t?.Dispose();
    }
}
