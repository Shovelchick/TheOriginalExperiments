using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using RacingStreet2.World;

namespace RacingStreet2.Render;

/// <summary>One moving object for this frame.</summary>
public record struct DrawItem(Mesh Mesh, Matrix World, Vector3? Tint = null, float? Emissive = null);

public record struct CameraState(Vector3 Position, Vector3 Target, Vector3 Up, float Fov, Vector3 Focus);

/// <summary>Everything the renderer needs to know about this frame besides the level.</summary>
public sealed class FrameInfo
{
    public CameraState Camera;
    public float Time;
    public float Speed;       // 0..1
    public float Damage;      // 0..1 flash
    public float Lightning;
    public float Fade = 1f;
    public readonly List<DrawItem> Items = [];
    public readonly List<WorldLight> Lights = [];
    public readonly SpriteBatch3D Sprites = new();

    public void Clear()
    {
        Items.Clear();
        Lights.Clear();
        Sprites.Clear();
    }
}

public enum Quality { High, Medium }

/// <summary>Deferred HDR renderer with cascaded shadows, SSAO, SSR, TAA, motion blur and bloom.</summary>
public sealed class Renderer : IDisposable
{
    private const int ShadowSize = 2048;
    private const int BloomLevels = 6;
    private static readonly float[] CascadeSplits = [22f, 70f, 240f];

    private readonly GraphicsDevice _device;
    private readonly Effect _geometry, _lighting, _sky, _post, _effects;
    private readonly Texture2D _dot, _puff;
    private readonly VertexPositionTexture[] _quad =
    [
        new(new Vector3(-1, 1, 0), new Vector2(0, 0)), new(new Vector3(1, 1, 0), new Vector2(1, 0)), new(new Vector3(-1, -1, 0), new Vector2(0, 1)),
        new(new Vector3(-1, -1, 0), new Vector2(0, 1)), new(new Vector3(1, 1, 0), new Vector2(1, 0)), new(new Vector3(1, -1, 0), new Vector2(1, 1)),
    ];
    private readonly Matrix[] _shadowMatrices = new Matrix[3];
    private readonly List<LightVertex> _lightVertices = [];
    private SpriteVertex[] _spriteBuffer = new SpriteVertex[4096];
    private readonly List<SpriteVertex> _water = [];
    private Level? _waterLevel;

    private RenderTarget2D[] _shadow = [];
    private readonly RenderTargetCube _env;
    private RenderTarget2D _albedo = null!, _normal = null!, _emissive = null!, _depth = null!;
    private RenderTarget2D _occlusion = null!, _lit = null!, _composed = null!, _blurred = null!, _glint = null!;
    private RenderTarget2D[] _history = [], _bloom = [];
    private int _historyIndex;
    private bool _historyValid;
    private Matrix _previousViewProj;
    private int _frame;
    private Atmosphere _atmosphere = Atmosphere.All[0];

    public int Width { get; private set; }
    public int Height { get; private set; }
    public Quality Quality = Quality.High;
    public int DrawCalls { get; private set; }

    public Renderer(GraphicsDevice device, ContentManager content)
    {
        _device = device;
        _geometry = content.Load<Effect>("Shaders/Geometry");
        _lighting = content.Load<Effect>("Shaders/Lighting");
        _sky = content.Load<Effect>("Shaders/Sky");
        _post = content.Load<Effect>("Shaders/Post");
        _effects = content.Load<Effect>("Shaders/Effects");
        _dot = Textures.Dot(device, false);
        _puff = Textures.Dot(device, true);
        _env = new RenderTargetCube(device, 128, true, SurfaceFormat.HalfVector4, DepthFormat.None);
        _shadow = new RenderTarget2D[3];
        for (int i = 0; i < 3; i++)
            _shadow[i] = new RenderTarget2D(device, ShadowSize, ShadowSize, false, SurfaceFormat.Single, DepthFormat.Depth24);
    }

    private RenderTarget2D Target(int w, int h, SurfaceFormat format, DepthFormat depth = DepthFormat.None) =>
        new(_device, Math.Max(1, w), Math.Max(1, h), false, format, depth, 0, RenderTargetUsage.PreserveContents);

    public void Resize(int width, int height)
    {
        width = Math.Max(64, width);
        height = Math.Max(64, height);
        if (width == Width && height == Height) return;
        DisposeTargets();
        Width = width;
        Height = height;
        _albedo = Target(width, height, SurfaceFormat.Color, DepthFormat.Depth24);
        _normal = Target(width, height, SurfaceFormat.HalfVector4);
        _emissive = Target(width, height, SurfaceFormat.HalfVector4);
        _depth = Target(width, height, SurfaceFormat.Single);
        _occlusion = Target(width / 2, height / 2, SurfaceFormat.Color);
        _lit = Target(width, height, SurfaceFormat.HalfVector4);
        _composed = Target(width, height, SurfaceFormat.HalfVector4);
        _blurred = Target(width, height, SurfaceFormat.HalfVector4);
        _glint = Target(width / 4, height / 4, SurfaceFormat.HalfVector4);
        _history = [Target(width, height, SurfaceFormat.HalfVector4), Target(width, height, SurfaceFormat.HalfVector4)];
        _bloom = new RenderTarget2D[BloomLevels];
        for (int i = 0; i < BloomLevels; i++) _bloom[i] = Target(width >> (i + 1), height >> (i + 1), SurfaceFormat.HalfVector4);
        _historyValid = false;
    }

    /// <summary>Call after a camera cut or level change so old frames are not blended in.</summary>
    public void ResetHistory() => _historyValid = false;

    private void Quad(Effect effect, string technique)
    {
        effect.CurrentTechnique = effect.Techniques[technique];
        effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawUserPrimitives(PrimitiveType.TriangleList, _quad, 0, 2);
    }

    private static void Set(Effect e, string name, float v) => e.Parameters[name]?.SetValue(v);
    private static void Set(Effect e, string name, Vector2 v) => e.Parameters[name]?.SetValue(v);
    private static void Set(Effect e, string name, Vector3 v) => e.Parameters[name]?.SetValue(v);
    private static void Set(Effect e, string name, Vector4 v) => e.Parameters[name]?.SetValue(v);
    private static void Set(Effect e, string name, Matrix v) => e.Parameters[name]?.SetValue(v);
    private static void Set(Effect e, string name, Texture? v) => e.Parameters[name]?.SetValue(v);

    private void SetSky(Effect e, float time)
    {
        var a = _atmosphere;
        Set(e, "SunDirection", a.SunDirection);
        Set(e, "SunColor", a.SunColor);
        Set(e, "SkyZenith", a.Zenith);
        Set(e, "SkyHorizon", a.Horizon);
        Set(e, "GroundBounce", a.Ground);
        Set(e, "CloudCover", a.Clouds);
        Set(e, "Night", a.Night);
        Set(e, "Time", time);
    }

    /// <summary>Renders the sky into the reflection cube for a new atmosphere.</summary>
    public void SetAtmosphere(Atmosphere atmosphere)
    {
        _atmosphere = atmosphere;
        _historyValid = false;
        SetSky(_sky, 0);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        (Vector3 f, Vector3 r, Vector3 u)[] faces =
        [
            (Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitY), (-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY),
            (Vector3.UnitY, Vector3.UnitX, -Vector3.UnitZ), (-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ),
            (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY), (-Vector3.UnitZ, -Vector3.UnitX, Vector3.UnitY),
        ];
        for (int i = 0; i < 6; i++)
        {
            _device.SetRenderTarget(_env, (CubeMapFace)i);
            Set(_sky, "FaceForward", faces[i].f);
            Set(_sky, "FaceRight", faces[i].r);
            Set(_sky, "FaceUp", faces[i].u);
            Quad(_sky, "Face");
        }
        _device.SetRenderTarget(null);
    }

    public void Draw(Level level, FrameInfo frame, RenderTarget2D? output)
    {
        DrawCalls = 0;
        _frame++;
        var cam = frame.Camera;
        var view = Matrix.CreateLookAt(cam.Position, cam.Target, cam.Up);
        float aspect = (float)Width / Height;
        var projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(cam.Fov), aspect, 0.3f, 2600f);
        var steady = view * projection;

        // Sub-pixel jitter from a Halton sequence feeds the temporal anti-aliasing.
        var jittered = projection;
        jittered.M31 += (Halton(_frame % 8 + 1, 2) - 0.5f) * 2f / Width;
        jittered.M32 += (Halton(_frame % 8 + 1, 3) - 0.5f) * 2f / Height;
        var viewProj = view * jittered;

        var forward = Vector3.Normalize(cam.Target - cam.Position);
        var right = Vector3.Normalize(Vector3.Cross(forward, cam.Up));
        var up = Vector3.Cross(right, forward);
        float ty = MathF.Tan(MathHelper.ToRadians(cam.Fov) / 2), tx = ty * aspect;
        var rayTL = forward - right * tx + up * ty;
        var rayDX = right * (2 * tx);
        var rayDY = -up * (2 * ty);

        Shadows(level, frame, view, aspect);
        Geometry(level, frame, viewProj, forward);
        if (Quality == Quality.High) Occlusion(frame, viewProj, forward, rayTL, rayDX, rayDY);
        else
        {
            _device.SetRenderTarget(_occlusion);
            _device.Clear(Color.White);
        }
        Light(level, frame, viewProj, steady, forward, rayTL, rayDX, rayDY);
        Reflect();
        Transparent(level, frame, viewProj, forward, right, up);
        Post(frame, steady, rayTL, rayDX, rayDY, output);
        _previousViewProj = steady;
    }

    private static float Halton(int index, int radix)
    {
        float result = 0, f = 1;
        while (index > 0)
        {
            f /= radix;
            result += f * (index % radix);
            index /= radix;
        }
        return result;
    }

    // ------------------------------------------------------------------ geometry passes
    private void Submit(Mesh mesh)
    {
        _device.SetVertexBuffer(mesh.Vertices);
        _device.Indices = mesh.Indices;
        _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, mesh.Triangles);
        DrawCalls++;
    }

    private void Shadows(Level level, FrameInfo frame, Matrix view, float aspect)
    {
        var sun = _atmosphere.SunDirection;
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        var cam = frame.Camera;
        float near = 0.3f;
        for (int c = 0; c < 3; c++)
        {
            // A bounding sphere of the view slice keeps the shadow texel size stable.
            float far = CascadeSplits[c];
            var slice = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(cam.Fov), aspect, near, far);
            var corners = new BoundingFrustum(view * slice).GetCorners();
            var centre = Vector3.Zero;
            foreach (var p in corners) centre += p;
            centre /= corners.Length;
            float radius = 0;
            foreach (var p in corners) radius = MathF.Max(radius, Vector3.Distance(p, centre));
            radius = MathF.Ceiling(radius);

            var lightView = Matrix.CreateLookAt(Vector3.Zero, -sun, Vector3.Up);
            var local = Vector3.Transform(centre, lightView);
            float texel = radius * 2 / ShadowSize;
            local.X = MathF.Floor(local.X / texel) * texel;
            local.Y = MathF.Floor(local.Y / texel) * texel;
            var ortho = Matrix.CreateOrthographicOffCenter(local.X - radius, local.X + radius, local.Y - radius, local.Y + radius,
                -local.Z - radius - 260, -local.Z + radius + 40);
            _shadowMatrices[c] = lightView * ortho;

            _device.SetRenderTarget(_shadow[c]);
            _device.Clear(Color.White);
            Set(_geometry, "LightViewProj", _shadowMatrices[c]);
            Set(_geometry, "Time", frame.Time);
            var frustum = new BoundingFrustum(_shadowMatrices[c]);
            _geometry.CurrentTechnique = _geometry.Techniques["Shadow"];
            Set(_geometry, "World", Matrix.Identity);

            foreach (var mesh in level.Meshes)
            {
                if (!mesh.Material.CastsShadow || !frustum.Intersects(mesh.Bounds)) continue;
                Set(_geometry, "WindStrength", mesh.Material.Wind);
                Set(_geometry, "AlphaCut", mesh.Material.AlphaCut);
                Set(_geometry, "AlbedoMap", mesh.Material.Maps?.Albedo);
                _geometry.CurrentTechnique.Passes[0].Apply();
                Submit(mesh);
            }
            Set(_geometry, "WindStrength", 0);
            Set(_geometry, "AlphaCut", 0);
            foreach (var item in frame.Items)
            {
                if (!item.Mesh.Material.CastsShadow) continue;
                Set(_geometry, "World", item.World);
                _geometry.CurrentTechnique.Passes[0].Apply();
                Submit(item.Mesh);
            }
            near = far;
        }
    }

    private void Apply(Material m, Vector3? tint, float? emissive)
    {
        var technique = _geometry.Techniques[m.Technique];
        _geometry.CurrentTechnique = technique;
        Set(_geometry, "AlbedoMap", m.Maps?.Albedo);
        Set(_geometry, "NormalMap", m.Maps?.Normal);
        Set(_geometry, "Tint", new Vector4(tint ?? m.Tint, 1));
        Set(_geometry, "Roughness", m.Roughness);
        Set(_geometry, "Metallic", m.Metallic);
        Set(_geometry, "Emissive", emissive ?? m.Emissive);
        Set(_geometry, "Wetness", m.Wettable || m.Technique == "Road" ? _atmosphere.Wetness : 0);
        Set(_geometry, "WindStrength", m.Wind);
        technique.Passes[0].Apply();
    }

    private void Geometry(Level level, FrameInfo frame, Matrix viewProj, Vector3 forward)
    {
        _device.SetRenderTargets(_albedo, _normal, _emissive, _depth);
        _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        SetSky(_geometry, frame.Time);
        Set(_geometry, "ViewProj", viewProj);
        Set(_geometry, "CameraPos", frame.Camera.Position);
        Set(_geometry, "CameraForward", forward);
        Set(_geometry, "World", Matrix.Identity);

        var frustum = new BoundingFrustum(viewProj);
        float reach = _atmosphere.Fog > 0.003f ? 800 : 1700;
        foreach (var mesh in level.Meshes)
        {
            if (!frustum.Intersects(mesh.Bounds)) continue;
            if (Vector3.DistanceSquared(frame.Camera.Position, Vector3.Clamp(frame.Camera.Position, mesh.Bounds.Min, mesh.Bounds.Max)) > reach * reach) continue;
            Apply(mesh.Material, null, null);
            Submit(mesh);
        }
        foreach (var item in frame.Items)
        {
            Set(_geometry, "World", item.World);
            Apply(item.Mesh.Material, item.Tint, item.Emissive);
            Submit(item.Mesh);
        }
    }

    // ------------------------------------------------------------------ lighting
    private void Occlusion(FrameInfo frame, Matrix viewProj, Vector3 forward, Vector3 rayTL, Vector3 rayDX, Vector3 rayDY)
    {
        _device.SetRenderTarget(_occlusion);
        _device.DepthStencilState = DepthStencilState.None;
        Set(_lighting, "GDepth", _depth);
        Set(_lighting, "GNormal", _normal);
        Set(_lighting, "ViewProj", viewProj);
        Set(_lighting, "CameraPos", frame.Camera.Position);
        Set(_lighting, "CameraForward", forward);
        Set(_lighting, "RayTL", rayTL);
        Set(_lighting, "RayDX", rayDX);
        Set(_lighting, "RayDY", rayDY);
        Set(_lighting, "FarDepth", 50000f);
        Set(_lighting, "Time", frame.Time);
        Quad(_lighting, "Occlude");
    }

    private void Light(Level level, FrameInfo frame, Matrix viewProj, Matrix steady, Vector3 forward, Vector3 rayTL, Vector3 rayDX, Vector3 rayDY)
    {
        _device.SetRenderTarget(_lit);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        var e = _lighting;
        SetSky(e, frame.Time);
        Set(e, "CameraPos", frame.Camera.Position);
        Set(e, "CameraForward", forward);
        Set(e, "RayTL", rayTL);
        Set(e, "RayDX", rayDX);
        Set(e, "RayDY", rayDY);
        Set(e, "ViewProj", viewProj);
        Set(e, "ShadowMatrix0", _shadowMatrices[0]);
        Set(e, "ShadowMatrix1", _shadowMatrices[1]);
        Set(e, "ShadowMatrix2", _shadowMatrices[2]);
        Set(e, "CascadeSplits", new Vector3(CascadeSplits[0], CascadeSplits[1], CascadeSplits[2]));
        Set(e, "ShadowTexel", 1f / ShadowSize);
        Set(e, "FogDensity", _atmosphere.Fog);
        Set(e, "FogHeight", _atmosphere.FogHeight);
        Set(e, "FarDepth", 50000f);
        Set(e, "EnvMips", _env.LevelCount - 2f);
        Set(e, "Lightning", frame.Lightning);
        Set(e, "GAlbedo", _albedo);
        Set(e, "GNormal", _normal);
        Set(e, "GEmissive", _emissive);
        Set(e, "GDepth", _depth);
        Set(e, "Shadow0", _shadow[0]);
        Set(e, "Shadow1", _shadow[1]);
        Set(e, "Shadow2", _shadow[2]);
        Set(e, "Occlusion", _occlusion);
        Set(e, "EnvMap", _env);
        Quad(e, "Sun");

        // Street lamps, headlights and fires, all in one draw.
        _lightVertices.Clear();
        var frustum = new BoundingFrustum(steady);
        float lamps = _atmosphere.Lamps;
        if (lamps > 0)
            foreach (var light in level.Lights) AddLight(light with { Color = light.Color * lamps }, frustum, steady, frame.Camera.Position);
        foreach (var light in frame.Lights) AddLight(light, frustum, steady, frame.Camera.Position);
        if (_lightVertices.Count > 0)
        {
            _device.BlendState = BlendState.Additive;
            e.CurrentTechnique = e.Techniques["Lights"];
            e.CurrentTechnique.Passes[0].Apply();
            var array = _lightVertices.ToArray();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, array, 0, array.Length / 3, LightVertex.Declaration);
        }
    }

    private void AddLight(in WorldLight light, BoundingFrustum frustum, Matrix viewProj, Vector3 camera)
    {
        if (Vector3.DistanceSquared(light.Position, camera) > 260 * 260) return;
        var sphere = new BoundingSphere(light.Position, light.Radius);
        if (!frustum.Intersects(sphere)) return;
        var min = new Vector2(1);
        var max = new Vector2(-1);
        for (int i = 0; i < 8; i++)
        {
            var corner = light.Position + new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1) * light.Radius;
            var clip = Vector4.Transform(new Vector4(corner, 1), viewProj);
            if (clip.W < 0.5f)
            {
                min = new Vector2(-1);
                max = new Vector2(1);
                break;
            }
            var p = new Vector2(clip.X, clip.Y) / clip.W;
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        min = Vector2.Max(min, new Vector2(-1));
        max = Vector2.Min(max, new Vector2(1));
        if (min.X >= max.X || min.Y >= max.Y) return;
        var posRadius = new Vector4(light.Position, light.Radius);
        var color = new Vector4(light.Color, 1);
        var cone = new Vector4(light.Direction, light.Cone);
        LightVertex V(float x, float y) => new() { Corner = new Vector3(x, y, 0), PosRadius = posRadius, Color = color, DirCone = cone };
        _lightVertices.Add(V(min.X, max.Y)); _lightVertices.Add(V(max.X, max.Y)); _lightVertices.Add(V(min.X, min.Y));
        _lightVertices.Add(V(min.X, min.Y)); _lightVertices.Add(V(max.X, max.Y)); _lightVertices.Add(V(max.X, min.Y));
    }

    private void Reflect()
    {
        _device.SetRenderTarget(_composed);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        Set(_lighting, "SceneColor", _lit);
        Quad(_lighting, "Reflect");
    }

    private void Sprites(List<SpriteVertex> list, Texture2D texture, string technique)
    {
        if (list.Count == 0) return;
        if (_spriteBuffer.Length < list.Count) _spriteBuffer = new SpriteVertex[list.Count * 2];
        list.CopyTo(_spriteBuffer);
        Set(_effects, "Sprite", texture);
        _effects.CurrentTechnique = _effects.Techniques[technique];
        _effects.CurrentTechnique.Passes[0].Apply();
        _device.DrawUserPrimitives(PrimitiveType.TriangleList, _spriteBuffer, 0, list.Count / 3, SpriteVertex.Declaration);
    }

    private void Transparent(Level level, FrameInfo frame, Matrix viewProj, Vector3 forward, Vector3 right, Vector3 up)
    {
        SetSky(_effects, frame.Time);
        Set(_effects, "ViewProj", viewProj);
        Set(_effects, "CameraPos", frame.Camera.Position);
        Set(_effects, "CameraForward", forward);
        Set(_effects, "TargetSize", new Vector2(Width, Height));
        Set(_effects, "FogDensity", _atmosphere.Fog);
        Set(_effects, "GDepth", _depth);
        Set(_effects, "EnvMap", _env);
        Set(_effects, "SceneColor", _lit);
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;

        if (!ReferenceEquals(_waterLevel, level))
        {
            _water.Clear();
            foreach (var p in level.Water) _water.Add(new SpriteVertex { Position = p });
            _waterLevel = level;
        }
        _device.BlendState = BlendState.Opaque;
        if (_water.Count > 0)
        {
            // The pixel shader rejects water hidden behind scenery, which needs blending to be on.
            _device.BlendState = BlendState.AlphaBlend;
            Sprites(_water, _dot, "Water");
        }

        // Lamp halos, sized down when far away so they do not blob together.
        var cam = frame.Camera.Position;
        float glowScale = 0.25f + _atmosphere.Lamps * 0.75f;
        foreach (var glow in level.Glows)
        {
            float d2 = Vector3.DistanceSquared(glow.Position, cam);
            if (d2 > 1200 * 1200) continue;
            float on = glow.BlinkRate <= 0 ? glowScale : (MathF.Sin(frame.Time * glow.BlinkRate * MathHelper.TwoPi) > 0.3f ? 1f : 0.05f);
            if (on < 0.02f) continue;
            var toCamera = Vector3.Normalize(cam - glow.Position);
            var size = glow.Size * MathF.Max(1, MathF.Sqrt(d2) / 250);
            SpriteBatch3D.Quad(frame.Sprites.Soft, glow.Position + toCamera * 0.4f, right * size / 2, up * size / 2,
                new Vector4(glow.Color * on, 0), 1f, 0.3f);
        }

        _device.BlendState = BlendState.AlphaBlend;
        Sprites(frame.Sprites.Puffs, _puff, "Sprites");
        Sprites(frame.Sprites.Soft, _dot, "Sprites");
    }

    // ------------------------------------------------------------------ post processing
    private void Post(FrameInfo frame, Matrix steady, Vector3 rayTL, Vector3 rayDX, Vector3 rayDY, RenderTarget2D? output)
    {
        var e = _post;
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        Set(e, "Time", frame.Time);
        Set(e, "CameraPos", frame.Camera.Position);
        Set(e, "RayTL", rayTL);
        Set(e, "RayDX", rayDX);
        Set(e, "RayDY", rayDY);
        Set(e, "PrevViewProj", _historyValid ? _previousViewProj : steady);
        Set(e, "FocusPos", frame.Camera.Focus);
        Set(e, "GDepth", _depth);
        var texel = new Vector2(1f / Width, 1f / Height);

        var history = _history[_historyIndex];
        var resolved = _history[1 - _historyIndex];
        _device.SetRenderTarget(resolved);
        Set(e, "Source", _composed);
        Set(e, "History", history);
        Set(e, "TexelSize", texel);
        Set(e, "HistoryWeight", _historyValid ? 0.82f : 0f);
        Quad(e, "Temporal");
        _historyIndex = 1 - _historyIndex;
        _historyValid = true;

        _device.SetRenderTarget(_blurred);
        Set(e, "Source", resolved);
        Set(e, "BlurAmount", Quality == Quality.High ? 0.55f : 0f);
        Quad(e, "MotionBlur");

        // Bloom: threshold, progressive downsample, then accumulate back up.
        _device.SetRenderTarget(_bloom[0]);
        Set(e, "Source", _blurred);
        Set(e, "TexelSize", texel * 0.5f);
        Set(e, "Threshold", 1.0f);
        Quad(e, "Bright");

        _device.SetRenderTarget(_glint);
        Set(e, "Source", _bloom[0]);
        Set(e, "TexelSize", new Vector2(1f / _glint.Width, 1f / _glint.Height));
        Quad(e, "Glint");

        for (int i = 1; i < BloomLevels; i++)
        {
            _device.SetRenderTarget(_bloom[i]);
            Set(e, "Source", _bloom[i - 1]);
            Set(e, "TexelSize", new Vector2(1f / _bloom[i - 1].Width, 1f / _bloom[i - 1].Height));
            Quad(e, "Down");
        }
        _device.BlendState = BlendState.Additive;
        for (int i = BloomLevels - 1; i > 0; i--)
        {
            _device.SetRenderTarget(_bloom[i - 1]);
            Set(e, "Source", _bloom[i]);
            Set(e, "TexelSize", new Vector2(1f / _bloom[i].Width, 1f / _bloom[i].Height));
            Quad(e, "Up");
        }
        _device.SetRenderTarget(_bloom[0]);
        Set(e, "Source", _glint);
        Set(e, "TexelSize", new Vector2(1f / _glint.Width, 1f / _glint.Height));
        Quad(e, "Up");

        _device.BlendState = BlendState.Opaque;
        _device.SetRenderTarget(output);
        Set(e, "Source", _blurred);
        Set(e, "Bloom", _bloom[0]);
        Set(e, "BloomStrength", 0.11f + _atmosphere.Night * 0.05f);
        Set(e, "Exposure", _atmosphere.Exposure);
        Set(e, "Grade", _atmosphere.Grade);
        Set(e, "Saturation", _atmosphere.Saturation);
        Set(e, "Speed", frame.Speed);
        Set(e, "Damage", frame.Damage);
        Set(e, "Fade", frame.Fade);
        Set(e, "RainOnLens", _atmosphere.Rain ? 1f : 0f);
        Quad(e, "Composite");
    }

    private struct LightVertex
    {
        public Vector3 Corner;
        public Vector4 PosRadius, Color, DirCone;

        public static readonly VertexDeclaration Declaration = new(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(28, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
            new VertexElement(44, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2));
    }

    private void DisposeTargets()
    {
        if (Width == 0) return;
        foreach (var t in new[] { _albedo, _normal, _emissive, _depth, _occlusion, _lit, _composed, _blurred, _glint }) t.Dispose();
        foreach (var t in _history) t.Dispose();
        foreach (var t in _bloom) t.Dispose();
    }

    public void Dispose()
    {
        DisposeTargets();
        foreach (var t in _shadow) t.Dispose();
        _env.Dispose();
        _dot.Dispose();
        _puff.Dispose();
    }
}
