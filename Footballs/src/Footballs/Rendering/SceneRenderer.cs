using Footballs.Config;
using Footballs.Sim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Footballs.Rendering;

/// <summary>The stadium, frames, ball, markers and players in 3D.</summary>
internal sealed class SceneRenderer : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private readonly BasicEffect _lines;
    private readonly PlayerRenderer _players;
    private readonly Texture2D _field, _crowd, _ballSkin;
    private readonly Mesh _ground, _apron, _farStand, _leftStand, _rightStand, _farWall, _leftWall, _rightWall,
        _ball, _tube, _ring, _stripe, _pylon;
    private Quaternion _spin = Quaternion.Identity;
    private Vector3 _lastBall;
    private Vector3 _focus;
    private float _ripple;

    private static readonly DepthStencilState ShadowStencil = new()
    {
        DepthBufferWriteEnable = false,
        StencilEnable = true,
        StencilFunction = CompareFunction.Equal,
        ReferenceStencil = 0,
        StencilPass = StencilOperation.IncrementSaturation,
    };

    public SceneRenderer(GraphicsDevice device)
    {
        _device = device;
        _effect = new BasicEffect(device) { PreferPerPixelLighting = true };
        _lines = new BasicEffect(device) { VertexColorEnabled = true };
        _players = new PlayerRenderer(device);
        _field = Textures.Field(device);
        _crowd = Textures.Crowd(device);
        _ballSkin = Textures.SoccerBall(device);

        const float gx = Textures.GroundHalfLength, gz = Textures.GroundHalfWidth;
        _ground = Mesh.Quad(device, new(-gx, 0, -gz), new(gx, 0, -gz), new(-gx, 0, gz), new(gx, 0, gz), Vector2.One);
        _apron = Mesh.Quad(device, new(-200, -0.05f, -160), new(200, -0.05f, -160), new(-200, -0.05f, 160),
            new(200, -0.05f, 160), Vector2.One);

        const float wall = 2f, rise = 24f, depth = 36f;
        _farWall = Mesh.Quad(device, new(-gx, wall, -gz), new(gx, wall, -gz), new(-gx, 0, -gz), new(gx, 0, -gz), Vector2.One);
        _leftWall = Mesh.Quad(device, new(-gx, wall, gz), new(-gx, wall, -gz), new(-gx, 0, gz), new(-gx, 0, -gz), Vector2.One);
        _rightWall = Mesh.Quad(device, new(gx, wall, -gz), new(gx, wall, gz), new(gx, 0, -gz), new(gx, 0, gz), Vector2.One);
        _farStand = Mesh.Quad(device, new(-gx - depth, rise, -gz - depth), new(gx + depth, rise, -gz - depth),
            new(-gx, wall, -gz), new(gx, wall, -gz), new(5f, 2.6f));
        _leftStand = Mesh.Quad(device, new(-gx - depth, rise, gz), new(-gx - depth, rise, -gz - depth),
            new(-gx, wall, gz), new(-gx, wall, -gz), new(3f, 2.6f));
        _rightStand = Mesh.Quad(device, new(gx + depth, rise, -gz - depth), new(gx + depth, rise, gz),
            new(gx, wall, -gz), new(gx, wall, gz), new(3f, 2.6f));

        _ball = Mesh.Ellipsoid(device, new Vector3(Ball.Radius * 1.25f), default, 16);
        _tube = Mesh.Limb(device, 1f, 0.11f, 0.11f);
        _ring = Mesh.Ellipsoid(device, new(0.85f, 0.015f, 0.85f), default, 20);
        _stripe = Mesh.Quad(device, new(-0.14f, 0.03f, -FieldLayout.HalfWidth), new(0.14f, 0.03f, -FieldLayout.HalfWidth),
            new(-0.14f, 0.03f, FieldLayout.HalfWidth), new(0.14f, 0.03f, FieldLayout.HalfWidth), Vector2.One);
        _pylon = Mesh.Limb(device, 0.55f, 0.09f, 0.12f);
    }

    public Matrix View { get; private set; }
    public Matrix Projection { get; private set; }
    public bool Overview { get; set; }

    public void Update(Match match, float dt, float time)
    {
        _players.Animate(match, dt, time);

        // Roll the ball in the direction it travels.
        var travel = match.Ball.Position - _lastBall;
        _lastBall = match.Ball.Position;
        var flat = new Vector3(travel.X, 0f, travel.Z);
        if (flat.LengthSquared() > 0.000001f && flat.LengthSquared() < 9f)
        {
            var axis = Vector3.Normalize(Vector3.Cross(Vector3.Up, flat));
            _spin = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(axis, flat.Length() / (Ball.Radius * 1.25f) * 0.5f) * _spin);
        }

        _ripple = MathF.Max(0f, _ripple - dt);
        if (match.Ball.Position.X > FieldLayout.NetX + 0.5f && MathF.Abs(match.Ball.Position.Z) < 4f
            && match.Ball.Velocity.LengthSquared() > 25f)
        {
            _ripple = 1.2f;
        }

        var wanted = new Vector3(
            MathHelper.Clamp(match.Ball.Position.X, -47f, 47f), 0f,
            MathHelper.Clamp(match.Ball.Position.Z * 0.65f, -20f, 20f));
        if (match.FootballSeries && match.Ball.Flight == BallFlight.None)
        {
            // Look a little downfield so routes are visible.
            wanted.X = MathHelper.Clamp(wanted.X + 7f, -47f, 47f);
        }

        _focus = _focus == Vector3.Zero ? wanted : Vector3.Lerp(_focus, wanted, MathF.Min(1f, dt * 3f));
        var eye = Overview ? new Vector3(0f, 100f, 82f) : _focus + new Vector3(0f, 18f, 34f);
        var look = Overview ? new Vector3(0f, 0f, 4f) : _focus;
        View = Matrix.CreateLookAt(eye, look, Vector3.Up);
        Projection = Matrix.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(38f), _device.Viewport.AspectRatio, 1f, 600f);
    }

    private void Lit(Color colour, float shine = 0.08f)
    {
        _effect.TextureEnabled = false;
        _effect.LightingEnabled = true;
        _effect.DiffuseColor = colour.ToVector3();
        _effect.SpecularColor = new Vector3(shine);
        _effect.SpecularPower = 24f;
        _effect.AmbientLightColor = new Vector3(0.42f, 0.44f, 0.5f);
        _effect.DirectionalLight0.Enabled = true;
        _effect.DirectionalLight0.Direction = Vector3.Normalize(new(-0.4f, -0.85f, -0.35f));
        _effect.DirectionalLight0.DiffuseColor = new Vector3(0.75f, 0.72f, 0.66f);
        _effect.DirectionalLight1.Enabled = true;
        _effect.DirectionalLight1.Direction = Vector3.Normalize(new(0.7f, -0.4f, 0.5f));
        _effect.DirectionalLight1.DiffuseColor = new Vector3(0.18f, 0.2f, 0.26f);
        _effect.DirectionalLight2.Enabled = false;
    }

    private void Flat(Color colour, float alpha = 1f, Texture2D? texture = null)
    {
        _effect.LightingEnabled = false;
        _effect.TextureEnabled = texture is not null;
        _effect.Texture = texture;
        _effect.DiffuseColor = colour.ToVector3();
        _effect.Alpha = alpha;
    }

    private void Put(Mesh mesh, Matrix world)
    {
        _effect.World = world;
        mesh.Draw(_effect);
    }

    private void Tube(Vector3 from, Vector3 to, float thickness = 1f)
    {
        var direction = to - from;
        float length = direction.Length();
        direction /= length;
        var axis = Vector3.Cross(Vector3.Down, direction);
        var turn = axis.LengthSquared() < 0.0001f
            ? direction.Y > 0 ? Matrix.CreateRotationX(MathHelper.Pi) : Matrix.Identity
            : Matrix.CreateFromAxisAngle(Vector3.Normalize(axis), MathF.Acos(MathHelper.Clamp(Vector3.Dot(Vector3.Down, direction), -1f, 1f)));
        Put(_tube, Matrix.CreateScale(thickness, length, thickness) * turn * Matrix.CreateTranslation(from));
    }

    public void Draw(Match match, float time)
    {
        _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, new Color(92, 140, 196), 1f, 0);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        _effect.View = View;
        _effect.Projection = Projection;
        _effect.Alpha = 1f;

        _device.SamplerStates[0] = SamplerState.AnisotropicClamp;
        Flat(new Color(44, 72, 34));
        Put(_apron, Matrix.Identity);
        Flat(Color.White, 1f, _field);
        Put(_ground, Matrix.Identity);

        _device.SamplerStates[0] = SamplerState.AnisotropicWrap;
        Flat(Color.White, 1f, _crowd);
        Put(_farStand, Matrix.Identity);
        Put(_leftStand, Matrix.Identity);
        Put(_rightStand, Matrix.Identity);
        Flat(new Color(24, 40, 82));
        Put(_farWall, Matrix.Identity);
        Put(_leftWall, Matrix.Identity);
        Put(_rightWall, Matrix.Identity);

        DrawMarkers(match, time);
        DrawShadows(match);
        DrawFrames();

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        foreach (var p in match.Players)
        {
            _players.Visit(p, (mesh, world, colour) =>
            {
                Lit(colour);
                Put(mesh, world);
            });
        }

        _device.SamplerStates[0] = SamplerState.AnisotropicClamp;
        Lit(Color.White, 0.35f);
        _effect.TextureEnabled = true;
        _effect.Texture = _ballSkin;
        Put(_ball, Matrix.CreateFromQuaternion(_spin) * Matrix.CreateTranslation(match.Ball.Position + new Vector3(0f, 0.05f, 0f)));

        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        Flat(Color.White);
        _effect.TextureEnabled = true;
        foreach (var p in match.Players)
        {
            _players.DrawNumbers(p, _effect);
        }

        DrawNet(time);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
    }

    private void DrawMarkers(Match match, float time)
    {
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        if (match.ShowsDowns)
        {
            Flat(new Color(40, 90, 255), 0.75f);
            Put(_stripe, Matrix.CreateTranslation(match.LineOfScrimmage, 0f, 0f));
            Flat(new Color(255, 214, 0), 0.8f);
            Put(_stripe, Matrix.CreateTranslation(match.FirstDownX, 0.005f, 0f));
        }

        void Ring(Player p, Color colour, float size)
        {
            Flat(colour, 0.6f);
            Put(_ring, Matrix.CreateScale(size, 1f, size) * Matrix.CreateTranslation(p.Position.X, 0.04f, p.Position.Y));
        }

        if (match.Controlled is { } mine)
        {
            Ring(mine, new Color(255, 236, 60), 1f);
        }

        if (match.HumanSide == Side.American && match.Phase == Phase.FootballLive && match.Call == PlayCall.Pass
            && match.Ball.Holder?.Index == 0 && match.Receiver is { } receiver)
        {
            Ring(receiver, new Color(90, 255, 250), 1.15f + MathF.Sin(time * 8f) * 0.15f);
        }

        _effect.Alpha = 1f;
    }

    private void DrawShadows(Match match)
    {
        var shadow = Matrix.CreateShadow(Vector3.Normalize(new(0.4f, 0.85f, 0.35f)), new Plane(Vector3.Up, -0.035f));
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = ShadowStencil;
        Flat(Color.Black, 0.34f);
        foreach (var p in match.Players)
        {
            _players.Visit(p, (mesh, world, _) => Put(mesh, world * shadow));
        }

        Put(_ball, Matrix.CreateTranslation(match.Ball.Position) * shadow);
        _effect.Alpha = 1f;
    }

    private void DrawFrames()
    {
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        const float w = FieldLayout.GoalHalfWidth;

        // Soccer goal: posts, crossbar and the back stays.
        Lit(new Color(245, 245, 245), 0.4f);
        float front = FieldLayout.NetX, back = front + FieldLayout.NetDepth, top = FieldLayout.NetHeight;
        foreach (float z in new[] { -w, w })
        {
            Tube(new(front, 0, z), new(front, top, z), 1.2f);
            Tube(new(front, top, z), new(back, top * 0.75f, z), 0.6f);
            Tube(new(back, top * 0.75f, z), new(back, 0, z), 0.6f);
        }

        Tube(new(front, top, -w), new(front, top, w), 1.2f);
        Tube(new(back, top * 0.75f, -w), new(back, top * 0.75f, w), 0.6f);

        // Uprights: goose-neck post, crossbar and two tall uprights, with the lower frame down to the turf.
        Lit(new Color(255, 208, 24), 0.5f);
        float x = FieldLayout.UprightsX, bar = FieldLayout.CrossbarHeight;
        Tube(new(x - 1.6f, 0, 0), new(x - 1.6f, bar - 0.6f, 0), 2.2f);
        Tube(new(x - 1.6f, bar - 0.6f, 0), new(x, bar, 0), 2.2f);
        Tube(new(x, bar, -w), new(x, bar, w), 1.4f);
        foreach (float z in new[] { -w, w })
        {
            Tube(new(x, bar, z), new(x, FieldLayout.UprightTop, z), 1.1f);
            Tube(new(x, 0, z), new(x, bar, z), 0.8f);
        }

        // Goal line pylons and corner flags.
        foreach (float px in new[] { -FieldLayout.GoalLineX, FieldLayout.GoalLineX })
        {
            foreach (float pz in new[] { -FieldLayout.HalfWidth, FieldLayout.HalfWidth })
            {
                Lit(new Color(255, 110, 20));
                Put(_pylon, Matrix.CreateTranslation(px, 0.55f, pz));
                Lit(new Color(240, 240, 240));
                Tube(new(MathF.Sign(px) * FieldLayout.HalfLength, 0, pz), new(MathF.Sign(px) * FieldLayout.HalfLength, 1.5f, pz), 0.4f);
                Lit(new Color(230, 40, 40));
                Tube(new(MathF.Sign(px) * FieldLayout.HalfLength, 1.35f, pz), new(MathF.Sign(px) * FieldLayout.HalfLength + 0.45f, 1.3f, pz), 1f);
            }
        }
    }

    private void DrawNet(float time)
    {
        var colour = new Color(235, 238, 245) * 0.55f;
        var vertices = new List<VertexPositionColor>();
        float front = FieldLayout.NetX, back = front + FieldLayout.NetDepth, top = FieldLayout.NetHeight;
        const float w = FieldLayout.GoalHalfWidth;
        const int across = 26, up = 10, deep = 8;

        // A surface is a grid of strands between four corners; the back panel bulges when the ball hits it.
        void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int columns, int rows, bool ripples)
        {
            Vector3 At(int i, int j)
            {
                float u = (float)i / columns, v = (float)j / rows;
                var point = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(c, d, u), v);
                if (ripples)
                {
                    float bulge = MathF.Sin(u * MathF.PI) * MathF.Sin(v * MathF.PI);
                    point.X += bulge * (0.12f + _ripple * MathF.Sin(time * 22f) * 0.45f);
                }

                return point;
            }

            for (int i = 0; i <= columns; i++)
            {
                for (int j = 0; j <= rows; j++)
                {
                    if (i < columns)
                    {
                        vertices.Add(new(At(i, j), colour));
                        vertices.Add(new(At(i + 1, j), colour));
                    }

                    if (j < rows)
                    {
                        vertices.Add(new(At(i, j), colour));
                        vertices.Add(new(At(i, j + 1), colour));
                    }
                }
            }
        }

        float lip = top * 0.75f;
        Panel(new(back, lip, -w), new(back, lip, w), new(back, 0, -w), new(back, 0, w), across, up, true);
        Panel(new(front, top, -w), new(front, top, w), new(back, lip, -w), new(back, lip, w), across, deep, false);
        foreach (float z in new[] { -w, w })
        {
            Panel(new(front, top, z), new(back, lip, z), new(front, 0, z), new(back, 0, z), deep, up, false);
        }

        _lines.View = View;
        _lines.Projection = Projection;
        foreach (var pass in _lines.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.LineList, vertices.ToArray(), 0, vertices.Count / 2);
        }
    }

    public Vector2? Project(Vector3 world)
    {
        var screen = _device.Viewport.Project(world, Projection, View, Matrix.Identity);
        return screen.Z is > 0f and < 1f ? new Vector2(screen.X, screen.Y) : null;
    }

    public void Dispose()
    {
        _players.Dispose();
        _effect.Dispose();
        _lines.Dispose();
        _field.Dispose();
        _crowd.Dispose();
        _ballSkin.Dispose();
        foreach (var mesh in new[]
                 {
                     _ground, _apron, _farStand, _leftStand, _rightStand, _farWall, _leftWall, _rightWall, _ball, _tube,
                     _ring, _stripe, _pylon,
                 })
        {
            mesh.Dispose();
        }
    }
}
