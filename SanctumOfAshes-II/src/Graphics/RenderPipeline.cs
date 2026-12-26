using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshesII.Graphics.Shaders;

namespace SanctumOfAshesII.Graphics;

/// <summary>Lighting, fog and color grade for one part of the world; blended as the camera travels.</summary>
public struct Atmosphere
{
    public Vector3 SunColor;
    public Vector3 SunDirection;
    public Vector3 SkyAmbient;
    public Vector3 GroundAmbient;
    public Vector3 RimColor;
    public Vector3 FogColor;
    public float FogStart;
    public float FogEnd;
    public float Mist;
    public Vector3 Tint;
    public float Saturation;
    public float Contrast;

    public static Atmosphere Lerp(in Atmosphere a, in Atmosphere b, float t) => new()
    {
        SunColor = Vector3.Lerp(a.SunColor, b.SunColor, t),
        SunDirection = Vector3.Normalize(Vector3.Lerp(a.SunDirection, b.SunDirection, t)),
        SkyAmbient = Vector3.Lerp(a.SkyAmbient, b.SkyAmbient, t),
        GroundAmbient = Vector3.Lerp(a.GroundAmbient, b.GroundAmbient, t),
        RimColor = Vector3.Lerp(a.RimColor, b.RimColor, t),
        FogColor = Vector3.Lerp(a.FogColor, b.FogColor, t),
        FogStart = MathHelper.Lerp(a.FogStart, b.FogStart, t),
        FogEnd = MathHelper.Lerp(a.FogEnd, b.FogEnd, t),
        Mist = MathHelper.Lerp(a.Mist, b.Mist, t),
        Tint = Vector3.Lerp(a.Tint, b.Tint, t),
        Saturation = MathHelper.Lerp(a.Saturation, b.Saturation, t),
        Contrast = MathHelper.Lerp(a.Contrast, b.Contrast, t)
    };
}

/// <summary>Screen-wide effects requested by gameplay for the current frame.</summary>
public struct ScreenEffects
{
    public float Brightness;
    public float Aberration;
    public float BloomStrength;
    public Color Flash;
    public float FlashAmount;
    public Color Danger;
    public float DangerAmount;
}

/// <summary>
/// Owns the offscreen targets and shaders: sun shadow map, HDR scene, bloom chain and the final grade.
/// </summary>
public sealed class RenderPipeline : IDisposable
{
    private const int ShadowMapSize = 2048;
    private const float ShadowExtent = 34f;
    private const int BloomLevels = 5;

    private readonly GraphicsDevice _device;
    private readonly Effect _lit;
    private readonly Effect _shadowDepth;
    private readonly Effect _liquid;
    private readonly Effect _down;
    private readonly Effect _up;
    private readonly Effect _composite;
    private readonly RenderTarget2D _shadowMap;
    private readonly Texture2D _noShadow;
    private readonly VertexPositionTexture[] _screenQuad =
    [
        new(new Vector3(-1f, 1f, 0f), new Vector2(0f, 0f)),
        new(new Vector3(1f, 1f, 0f), new Vector2(1f, 0f)),
        new(new Vector3(-1f, -1f, 0f), new Vector2(0f, 1f)),
        new(new Vector3(1f, -1f, 0f), new Vector2(1f, 1f))
    ];

    private RenderTarget2D? _scene;
    private readonly RenderTarget2D?[] _bloom = new RenderTarget2D?[BloomLevels];
    private int _samples;

    private readonly List<(Vector3 Position, Vector3 Color, float Radius, float Score)> _lights = new(128);
    private readonly Vector4[] _lightPositions = new Vector4[GameShaders.MaxLights];
    private readonly Vector4[] _lightColors = new Vector4[GameShaders.MaxLights];
    private readonly (Vector3 Position, float Age, float Duration, float Strength)[] _shockwaves = new (Vector3, float, float, float)[GameShaders.MaxShockwaves];
    private int _nextShockwave;
    private Matrix _lightViewProjection;
    private Vector3 _focus;
    private Atmosphere _atmosphere;

    public bool IsShadowPass { get; private set; }
    public int Width => _scene?.Width ?? 1;
    public int Height => _scene?.Height ?? 1;

    public RenderPipeline(GraphicsDevice device)
    {
        _device = device;
        _lit = GameShaders.CreateLit(device);
        _shadowDepth = GameShaders.CreateShadowDepth(device);
        _liquid = GameShaders.CreateLiquid(device);
        _down = GameShaders.CreateDownsample(device);
        _up = GameShaders.CreateUpsample(device);
        _composite = GameShaders.CreateComposite(device);
        _shadowMap = new RenderTarget2D(device, ShadowMapSize, ShadowMapSize, false, SurfaceFormat.Single, DepthFormat.Depth24);
        _noShadow = new Texture2D(device, 1, 1, false, SurfaceFormat.Single);
        _noShadow.SetData([1f]);
    }

    public void ClearLights() => _lights.Clear();

    /// <summary>Queues a point light; only the most relevant <see cref="GameShaders.MaxLights"/> are shaded.</summary>
    public void AddLight(Vector3 position, Color color, float radius, float intensity = 1f)
    {
        if (radius <= 0f || intensity <= 0f) return;
        float dx = position.X - _focus.X;
        float dz = position.Z - _focus.Z;
        float distance = MathF.Sqrt(dx * dx + dz * dz);
        if (distance - radius > 34f) return;
        _lights.Add((position, color.ToVector3() * intensity, radius, distance - radius * 0.5f - intensity * 2f));
    }

    public void AddShockwave(Vector3 position, float strength = 0.03f, float duration = 0.55f)
    {
        _shockwaves[_nextShockwave] = (position, 0f, duration, strength);
        _nextShockwave = (_nextShockwave + 1) % _shockwaves.Length;
    }

    public void Update(float dt)
    {
        for (int i = 0; i < _shockwaves.Length; i++)
        {
            _shockwaves[i].Age += dt;
        }
    }

    public void BeginFrame(Vector3 focus, in Atmosphere atmosphere, int samples)
    {
        _focus = focus;
        _atmosphere = atmosphere;
        EnsureTargets(samples);
    }

    public void BeginShadowPass()
    {
        Vector3 direction = Vector3.Normalize(_atmosphere.SunDirection);
        // Snap the light frustum to whole texels so shadow edges do not crawl while the camera moves.
        float texel = ShadowExtent * 2f / ShadowMapSize;
        var center = new Vector3(MathF.Floor(_focus.X / texel) * texel, 0f, MathF.Floor(_focus.Z / texel) * texel);
        Matrix view = Matrix.CreateLookAt(center - direction * 60f, center, Vector3.Up);
        _lightViewProjection = view * Matrix.CreateOrthographic(ShadowExtent * 2f, ShadowExtent * 2f, 1f, 130f);

        IsShadowPass = true;
        _device.SetRenderTarget(_shadowMap);
        _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _shadowDepth.Parameters["LightViewProjection"].SetValue(_lightViewProjection);
    }

    public void BeginScenePass(IsometricCamera camera, float time, bool shadows, bool fog, float brightness)
    {
        IsShadowPass = false;
        _device.SetRenderTarget(_scene);
        var clear = new Color(_atmosphere.FogColor);
        _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, clear, 1f, 0);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullCounterClockwise;

        _lights.Sort(static (a, b) => a.Score.CompareTo(b.Score));
        for (int i = 0; i < GameShaders.MaxLights; i++)
        {
            if (i < _lights.Count)
            {
                var light = _lights[i];
                _lightPositions[i] = new Vector4(light.Position, light.Radius);
                _lightColors[i] = new Vector4(light.Color * brightness, 1f);
            }
            else
            {
                _lightPositions[i] = Vector4.Zero;
                _lightColors[i] = Vector4.Zero;
            }
        }

        var p = _lit.Parameters;
        p["ViewProjection"].SetValue(camera.View * camera.Projection);
        p["LightViewProjection"].SetValue(shadows ? _lightViewProjection : Matrix.Identity);
        p["CameraPosition"].SetValue(camera.Position);
        p["SunDirection"].SetValue(Vector3.Normalize(_atmosphere.SunDirection));
        p["SunColor"].SetValue(_atmosphere.SunColor * brightness);
        p["SkyAmbient"].SetValue(_atmosphere.SkyAmbient * brightness);
        p["GroundAmbient"].SetValue(_atmosphere.GroundAmbient * brightness);
        p["RimColor"].SetValue(_atmosphere.RimColor);
        p["FogColor"].SetValue(_atmosphere.FogColor);
        p["FogParams"].SetValue(fog
            ? new Vector4(_atmosphere.FogStart, _atmosphere.FogEnd, _atmosphere.Mist, time * 0.5f)
            : new Vector4(900f, 1000f, 0f, 0f));
        p["ShadowParams"].SetValue(new Vector4(1f / ShadowMapSize, 0.0016f, shadows ? 0.92f : 0f, 0f));
        p["LightPosition"].SetValue(_lightPositions);
        p["LightColor"].SetValue(_lightColors);

        var liquid = _liquid.Parameters;
        liquid["ViewProjection"].SetValue(camera.View * camera.Projection);
        liquid["CameraPosition"].SetValue(camera.Position);
        liquid["FogColor"].SetValue(_atmosphere.FogColor);
        liquid["FogParams"].SetValue(new Vector4(_atmosphere.FogStart, _atmosphere.FogEnd, 0f, 0f));
    }

    public void DrawMesh(
        MeshData mesh,
        Matrix world,
        Texture2D texture,
        Color diffuse,
        Vector3 emissive,
        float specularPower,
        float specular,
        float rim = 0f,
        float flash = 0f,
        Vector4 dissolve = default,
        Vector4? uvTransform = null)
    {
        if (IsShadowPass)
        {
            _shadowDepth.Parameters["World"].SetValue(world);
            Draw(mesh, _shadowDepth);
            return;
        }

        var p = _lit.Parameters;
        p["World"].SetValue(world);
        p["NormalMatrix"].SetValue(Matrix.Transpose(Matrix.Invert(world)));
        p["Diffuse"].SetValue(diffuse.ToVector4());
        p["Emissive"].SetValue(emissive);
        p["UvTransform"].SetValue(uvTransform ?? new Vector4(1f, 1f, 0f, 0f));
        p["Material"].SetValue(new Vector4(specularPower, specular, rim, flash));
        p["Dissolve"].SetValue(dissolve);

        _device.Textures[0] = texture;
        _device.Textures[1] = _shadowMap;
        _device.SamplerStates[0] = SamplerState.AnisotropicWrap;
        _device.SamplerStates[1] = SamplerState.PointClamp;
        _lit.Parameters["ps_s0"].SetValue(texture);
        _lit.Parameters["ps_s1"].SetValue(_shadowMap);
        Draw(mesh, _lit);
    }

    /// <summary>Animated water, lava or poison pool; drawn after opaque geometry.</summary>
    public void DrawLiquid(MeshData mesh, Matrix world, Color deep, Color crest, float time, float noiseScale, float glow, float alpha)
    {
        if (IsShadowPass) return;
        var p = _liquid.Parameters;
        p["World"].SetValue(world);
        p["DeepColor"].SetValue(deep.ToVector3());
        p["CrestColor"].SetValue(crest.ToVector3());
        p["Params"].SetValue(new Vector4(time, noiseScale, glow, alpha));
        Draw(mesh, _liquid);
    }

    private void Draw(MeshData mesh, Effect effect)
    {
        _device.SetVertexBuffer(mesh.VertexBuffer);
        _device.Indices = mesh.IndexBuffer;
        effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, mesh.PrimitiveCount);
    }

    /// <summary>Resolves the HDR scene through bloom and the grade onto the back buffer.</summary>
    public void Present(IsometricCamera camera, in ScreenEffects effects)
    {
        var scene = _scene!;
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;

        Texture2D source = scene;
        for (int i = 0; i < BloomLevels; i++)
        {
            var target = _bloom[i]!;
            _device.SetRenderTarget(target);
            _down.Parameters["Texel"].SetValue(new Vector3(1f / source.Width, 1f / source.Height, i == 0 ? 0.86f : 0f));
            Blit(_down, source);
            source = target;
        }

        for (int i = BloomLevels - 1; i > 0; i--)
        {
            var from = _bloom[i]!;
            _device.SetRenderTarget(_bloom[i - 1]);
            _device.BlendState = BlendState.Additive;
            _up.Parameters["Texel"].SetValue(new Vector3(1f / from.Width, 1f / from.Height, 0.85f));
            Blit(_up, from);
        }

        _device.SetRenderTarget(null);
        _device.BlendState = BlendState.Opaque;

        var waves = new Vector4[GameShaders.MaxShockwaves];
        var viewport = new Viewport(0, 0, scene.Width, scene.Height);
        for (int i = 0; i < _shockwaves.Length; i++)
        {
            var w = _shockwaves[i];
            if (w.Duration <= 0f || w.Age >= w.Duration) continue;
            if (!camera.TryWorldToScreen(w.Position, viewport, out var screen)) continue;
            float t = w.Age / w.Duration;
            waves[i] = new Vector4(screen.X / scene.Width, screen.Y / scene.Height, 0.02f + t * 0.55f, w.Strength * (1f - t));
        }

        var p = _composite.Parameters;
        p["Shockwave"].SetValue(waves);
        p["Grade"].SetValue(new Vector4(_atmosphere.Saturation, _atmosphere.Contrast, effects.Brightness, scene.Width / (float)scene.Height));
        p["Effects"].SetValue(new Vector3(effects.Aberration, effects.BloomStrength, 0.55f));
        p["Tint"].SetValue(_atmosphere.Tint);
        p["Danger"].SetValue(new Vector4(effects.Danger.ToVector3(), effects.DangerAmount));
        p["Flash"].SetValue(new Vector4(effects.Flash.ToVector3(), effects.FlashAmount));

        _device.Textures[1] = _bloom[0];
        _device.SamplerStates[1] = SamplerState.LinearClamp;
        p["ps_s1"].SetValue(_bloom[0]);
        Blit(_composite, scene);
        _device.Textures[1] = null;
    }

    private void Blit(Effect effect, Texture2D source)
    {
        effect.Parameters["ps_s0"].SetValue(source);
        effect.CurrentTechnique.Passes[0].Apply();
        _device.Textures[0] = source;
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        _device.DrawUserPrimitives(PrimitiveType.TriangleStrip, _screenQuad, 0, 2);
    }

    private void EnsureTargets(int samples)
    {
        int width = Math.Max(64, _device.PresentationParameters.BackBufferWidth);
        int height = Math.Max(64, _device.PresentationParameters.BackBufferHeight);
        if (_scene is not null && _scene.Width == width && _scene.Height == height && _samples == samples) return;

        DisposeTargets();
        _samples = samples;
        _scene = new RenderTarget2D(_device, width, height, false, SurfaceFormat.HalfVector4, DepthFormat.Depth24Stencil8, samples, RenderTargetUsage.DiscardContents);
        for (int i = 0; i < BloomLevels; i++)
        {
            _bloom[i] = new RenderTarget2D(_device, Math.Max(1, width >> (i + 1)), Math.Max(1, height >> (i + 1)), false,
                SurfaceFormat.HalfVector4, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
    }

    private void DisposeTargets()
    {
        _scene?.Dispose();
        foreach (var target in _bloom) target?.Dispose();
    }

    public void Dispose()
    {
        DisposeTargets();
        _shadowMap.Dispose();
        _noShadow.Dispose();
        _lit.Dispose();
        _shadowDepth.Dispose();
        _liquid.Dispose();
        _down.Dispose();
        _up.Dispose();
        _composite.Dispose();
    }
}
