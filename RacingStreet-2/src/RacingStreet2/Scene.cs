using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RacingStreet2.Core;
using RacingStreet2.Audio;
using RacingStreet2.Cars;
using RacingStreet2.Render;
using RacingStreet2.Sim;
using RacingStreet2.World;

namespace RacingStreet2;

/// <summary>Turns the simulation into things to see: cars, cameras, weather, fire and sparks.</summary>
public sealed class Scene : IDisposable
{
    private static readonly Vector3[] Paints =
    [
        new(0.55f, 0.56f, 0.58f), new(0.05f, 0.14f, 0.38f), new(0.78f, 0.78f, 0.76f), new(0.03f, 0.03f, 0.035f),
        new(0.36f, 0.03f, 0.04f), new(0.08f, 0.22f, 0.15f), new(0.045f, 0.05f, 0.065f), new(0.72f, 0.45f, 0.05f), new(0.22f, 0.25f, 0.28f),
    ];
    private static readonly Vector3 HeroPaint = new(0.62f, 0.015f, 0.03f);

    private readonly Dictionary<CarKind, CarModel> _cars = new();
    private readonly List<Mesh> _drone, _rotor, _mine, _boostPickup, _repairPickup;
    private readonly Random _rng = new(11);
    private readonly Synth _synth;

    public readonly ParticleSystem Particles = new();
    private readonly List<(Vector3 position, float life, float power)> _flashes = [];
    private float _emit, _fireworkTimer, _lightningTimer = 6, _lightning, _thunderIn = -1;
    private float _roll, _pitch, _previousSpeed, _cameraYaw;

    public int CameraMode;

    public Scene(GraphicsDevice device, Kit kit, Synth synth)
    {
        _synth = synth;
        foreach (var kind in Enum.GetValues<CarKind>()) _cars[kind] = CarModel.Create(device, kit, kind);

        List<Mesh> Build(Action<MeshBuilder> shape)
        {
            var mesh = new MeshBuilder(0);
            shape(mesh);
            return mesh.Build(device);
        }
        Material Solid(Vector3 tint, float rough, float metal, float emissive = 0) =>
            new() { Technique = "Solid", Maps = kit.Flat, Tint = tint, Roughness = rough, Metallic = metal, Emissive = emissive };
        var dark = Solid(new(0.06f), 0.35f, 0.7f);
        var eye = Solid(new(1f, 0.1f, 0.05f), 0.3f, 0, 6);
        var cyan = Solid(new(0.2f, 0.85f, 1f), 0.2f, 0.3f, 3);
        var green = Solid(new(0.25f, 1f, 0.45f), 0.2f, 0.3f, 2.5f);

        _drone = Build(m =>
        {
            m.Dome(dark, Vector3.Zero, 0.55f, 0.28f, 16, Color.White, 5);
            m.Cylinder(dark, Vector3.Zero, -Vector3.UnitY * 0.22f, 0.55f, 0.3f, 16, Color.White);
            m.Box(eye, new Vector3(0, -0.08f, 0.52f), new Vector3(0.3f, 0.1f, 0.08f), 0, Color.White);
            for (int i = 0; i < 4; i++)
            {
                var arm = Vector3.Transform(Vector3.UnitX * 1.05f, Matrix.CreateRotationY(MathHelper.PiOver4 + i * MathHelper.PiOver2));
                m.Cylinder(dark, Vector3.Zero, arm, 0.07f, 0.05f, 6, Color.White);
                m.Cylinder(dark, arm - Vector3.UnitY * 0.1f, arm + Vector3.UnitY * 0.14f, 0.11f, 0.11f, 8, Color.White);
            }
        });
        _rotor = Build(m => m.Box(dark, new Vector3(0, 0, 0), new Vector3(0.95f, 0.012f, 0.07f), 0, Color.White));
        _mine = Build(m =>
        {
            m.Dome(dark, Vector3.Zero, 0.55f, 0.32f, 14, Color.White, 4);
            m.Dome(eye, new Vector3(0, 0.3f, 0), 0.12f, 0.12f, 8, Color.White, 3);
            for (int i = 0; i < 8; i++)
            {
                var d = new Vector3(MathF.Cos(i * MathHelper.PiOver4), 0.25f, MathF.Sin(i * MathHelper.PiOver4));
                m.Cylinder(dark, d * 0.4f, d * 0.75f, 0.07f, 0.01f, 5, Color.White);
            }
        });
        _boostPickup = Build(m =>
        {
            m.Cylinder(cyan, new Vector3(0, -0.45f, 0), new Vector3(0, 0.45f, 0), 0.3f, 0.3f, 16, Color.White);
            m.Cylinder(dark, new Vector3(0, -0.55f, 0), new Vector3(0, -0.45f, 0), 0.34f, 0.34f, 16, Color.White);
            m.Cylinder(dark, new Vector3(0, 0.45f, 0), new Vector3(0, 0.6f, 0), 0.34f, 0.14f, 16, Color.White);
        });
        _repairPickup = Build(m =>
        {
            m.Box(green, Vector3.Zero, new Vector3(1f, 0.3f, 0.3f), 0, Color.White);
            m.Box(green, Vector3.Zero, new Vector3(0.3f, 1f, 0.28f), 0, Color.White);
        });
    }

    public void Reset()
    {
        Particles.Clear();
        _flashes.Clear();
        _roll = _pitch = _previousSpeed = 0;
        _cameraYaw = 0;
    }

    private float Range(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
    private Vector3 Scatter(float r) => new(Range(-r, r), Range(-r, r), Range(-r, r));

    private static Vector3 Place(Route route, float distance, float lateral, float height)
    {
        var f = route.At(distance);
        return f.Position + f.Right * lateral + Vector3.Up * (height + 0.06f);
    }

    /// <summary>World matrix for a car in route coordinates with a visual yaw relative to the road.</summary>
    private static Matrix CarWorld(Route route, float distance, float lateral, float yaw)
    {
        var f = route.At(distance);
        var forward = Vector3.Transform(f.Forward, Matrix.CreateRotationY(-yaw));
        var up = Vector3.Normalize(Vector3.Cross(Vector3.Cross(forward, Vector3.Up), forward));
        return Matrix.CreateWorld(f.Position + f.Right * lateral + Vector3.Up * 0.06f, forward, up);
    }

    private static Vector3 Local(Matrix world, Vector3 p) => Vector3.Transform(p, world);

    // ------------------------------------------------------------------ effects from the simulation
    private void Sparks(Vector3 at, Vector3 carry, int count, float power)
    {
        for (int i = 0; i < count; i++)
            Particles.Add(new Particle
            {
                Position = at + Scatter(0.2f), Velocity = carry + Scatter(7 * power) + Vector3.Up * Range(0, 5),
                Color = new Vector3(1f, Range(0.45f, 0.75f), 0.18f), Intensity = 9, Life = Range(0.2f, 0.7f), Size = 0.022f,
                Gravity = 14, Drag = 0.8f, Stretch = 0.045f,
            });
    }

    private void Smoke(Vector3 at, Vector3 velocity, float size, float opacity, float life, float shade)
    {
        Particles.Add(new Particle
        {
            Position = at, Velocity = velocity, Color = new Vector3(shade), Intensity = 1, Opacity = opacity,
            Life = life, Size = size, Growth = size * 1.8f, Drag = 1.2f, Gravity = -0.5f, Puff = true,
        });
    }

    private void Explode(Vector3 at, float power)
    {
        for (int i = 0; i < (int)(34 * power); i++)
            Particles.Add(new Particle
            {
                Position = at + Scatter(0.8f * power), Velocity = Scatter(7 * power) + Vector3.Up * Range(1, 6),
                Color = new Vector3(1f, Range(0.25f, 0.55f), 0.06f), Intensity = Range(3, 9), Life = Range(0.25f, 0.8f),
                Size = Range(0.5f, 1.4f) * power, Growth = 1.6f, Drag = 3f, Puff = true,
            });
        for (int i = 0; i < (int)(20 * power); i++)
            Smoke(at + Scatter(1.2f), Scatter(3) + Vector3.Up * Range(1, 4), Range(0.6f, 1.3f) * power, 0.55f, Range(1.4f, 3f), Range(0.03f, 0.09f));
        Sparks(at, Vector3.Zero, (int)(60 * power), 2.2f);
        _flashes.Add((at + Vector3.Up, 0.55f, power));
    }

    private void Firework(Vector3 at)
    {
        var color = new Vector3[] { new(1f, 0.25f, 0.55f), new(0.3f, 0.7f, 1f), new(1f, 0.75f, 0.2f), new(0.45f, 1f, 0.45f), new(0.85f, 0.45f, 1f) }[_rng.Next(5)];
        for (int i = 0; i < 150; i++)
        {
            var d = Vector3.Normalize(Scatter(1));
            Particles.Add(new Particle
            {
                Position = at, Velocity = d * Range(17, 23), Color = color, Intensity = 11, Life = Range(1.1f, 2.1f),
                Size = 0.22f, Gravity = 7, Drag = 1.4f, Stretch = 0.1f,
            });
        }
        _flashes.Add((at, 0.8f, 2.5f));
        _synth.Play(Cue.Firework, 0.4f, Range(-0.6f, 0.6f), Range(0.85f, 1.15f));
    }

    public void Consume(Session s)
    {
        foreach (var e in s.Events)
        {
            var at = Place(s.Route, e.Distance, e.Lateral, e.Height);
            float pan = Math.Clamp((e.Lateral - s.Lateral) / 8f, -1, 1);
            float near = Math.Clamp(1 - MathF.Abs(e.Distance - s.Distance) / 140f, 0.1f, 1);
            float loud = s.Demo ? 0 : near;
            switch (e.Kind)
            {
                case EventKind.Shot: _synth.Play(Cue.Shot, 0.3f * loud, pan, Range(0.92f, 1.08f)); _flashes.Add((at, 0.05f, 0.25f)); break;
                case EventKind.EnemyShot: _synth.Play(Cue.EnemyShot, 0.5f * loud, pan); break;
                case EventKind.Hit: Sparks(at, Vector3.Zero, 14, 1); _synth.Play(Cue.Hit, 0.5f * loud, pan); break;
                case EventKind.Explosion: Explode(at, e.Strength); _synth.Play(Cue.Explosion, 0.9f * loud, pan, e.Strength > 1.5f ? 0.7f : 1f); break;
                case EventKind.Crash: Sparks(at, s.Route.At(e.Distance).Forward * s.Speed * 0.6f, 50, 1.4f); _synth.Play(Cue.Crash, 0.4f + 0.5f * e.Strength, pan); break;
                case EventKind.Scrape: Sparks(at, s.Route.At(e.Distance).Forward * s.Speed * 0.75f, 9, 0.6f); _synth.Play(Cue.Scrape, 0.5f * loud, pan, Range(0.8f, 1.2f)); break;
                case EventKind.Checkpoint: _synth.Play(Cue.Checkpoint, 0.7f); break;
                case EventKind.Finish: _synth.Play(Cue.Finish, 0.8f); break;
                case EventKind.Count: _synth.Play(Cue.Count, 0.7f); break;
                case EventKind.Go: _synth.Play(Cue.Go, 0.8f); break;
                case EventKind.Pickup: _synth.Play(Cue.Pickup, 0.6f, pan); Sparks(at, s.Route.At(e.Distance).Forward * s.Speed, 16, 0.5f); break;
                case EventKind.NearMiss: _synth.Play(Cue.NearMiss, 0.9f, pan, 1 + MathF.Min(e.Strength, 6) * 0.04f); break;
                case EventKind.Boost: _synth.Play(Cue.Boost, 0.6f); break;
                case EventKind.Fail: _synth.Play(Cue.Fail, 0.7f); break;
            }
        }
    }

    /// <summary>Advances everything that moves without affecting the game: smoke, spray, flames, weather.</summary>
    public void Update(float dt, Level level, Session s, Atmosphere air, Vector3 camera)
    {
        Particles.Update(dt);
        for (int i = _flashes.Count - 1; i >= 0; i--)
        {
            var f = _flashes[i];
            if ((f.life -= dt) <= 0) _flashes.RemoveAt(i);
            else _flashes[i] = f;
        }

        var route = s.Route;
        var here = route.At(s.Distance);
        var world = CarWorld(route, s.Distance, s.Lateral, s.Steer * 0.1f + s.Drift * 0.32f);
        var hero = _cars[CarKind.Hero];
        var velocity = here.Forward * s.Speed;
        var rear = new[] { Local(world, new Vector3(-0.85f, 0.15f, 1.35f)), Local(world, new Vector3(0.85f, 0.15f, 1.35f)) };

        // Body roll in corners and pitch under power and braking.
        float accel = (s.Speed - _previousSpeed) / MathF.Max(dt, 1e-3f);
        _previousSpeed = s.Speed;
        float cornering = s.Steer * MathF.Min(1, s.Speed / 30) + here.Curvature * s.Speed * s.Speed * 0.006f;
        _roll = MathHelper.Lerp(_roll, Math.Clamp(cornering * 0.045f, -0.07f, 0.07f), MathF.Min(1, dt * 7));
        _pitch = MathHelper.Lerp(_pitch, Math.Clamp(accel * 0.0014f, -0.045f, 0.035f), MathF.Min(1, dt * 8));

        _emit += dt * 60;
        int ticks = (int)_emit;
        _emit -= ticks;
        for (int tick = 0; tick < ticks; tick++)
        {
            foreach (var wheel in rear)
            {
                if ((s.Drifting || (s.Braking && s.Speed > 45)) && s.Speed > 14)
                    Smoke(wheel + Scatter(0.15f), velocity * 0.55f + Scatter(1.2f) + Vector3.Up, 0.32f, 0.26f, Range(0.5f, 1.1f), 0.55f + air.Night * -0.35f);
                if (air.Wetness > 0.6f && s.Speed > 12 && _rng.NextDouble() < 0.8)
                    Smoke(wheel + Scatter(0.2f), velocity * 0.7f + Scatter(1.5f) + Vector3.Up * 0.8f, 0.25f, 0.09f, Range(0.25f, 0.5f), 0.3f + 0.25f * (1 - air.Night));
            }
            if (s.Boosting)
                foreach (var pipe in hero.Exhausts)
                    Particles.Add(new Particle
                    {
                        Position = Local(world, pipe + new Vector3(0, 0, 0.15f)), Velocity = velocity * 0.96f - here.Forward * Range(1, 6),
                        Color = _rng.NextDouble() < 0.5 ? new Vector3(0.25f, 0.55f, 1f) : new Vector3(1f, 0.45f, 0.1f),
                        Intensity = 6, Life = Range(0.06f, 0.14f), Size = 0.13f, Growth = 0.8f,
                    });
            foreach (var a in s.Actors)
                if (a.Hp < a.MaxHp * 0.5f && _rng.NextDouble() < 0.3)
                    Smoke(Place(route, a.Distance - 1, a.Lateral, 1.1f), route.At(a.Distance).Forward * a.Speed * 0.5f + Vector3.Up * 2, 0.45f, 0.35f, 1.2f, 0.06f);
            if (s.Armor < 35 && _rng.NextDouble() < 0.35 && !s.Demo)
                Smoke(Local(world, new Vector3(0, 0.9f, -1.3f)), velocity * 0.6f + Vector3.Up * 2, 0.35f, 0.4f, 1f, 0.07f);
            if (s.Failed && s.FailReason == "WRECKED" && _rng.NextDouble() < 0.5)
                Smoke(Local(world, new Vector3(0, 0.9f, -0.5f)), Vector3.Up * 2.5f + Scatter(1), 0.6f, 0.6f, 2f, 0.04f);

            // WaterFire flames and rising embers.
            foreach (var b in level.Braziers)
            {
                if (Vector3.DistanceSquared(b, camera) > 350 * 350) continue;
                if (_rng.NextDouble() < 0.45)
                    Particles.Add(new Particle
                    {
                        Position = b + Scatter(0.45f), Velocity = new Vector3(Range(-0.3f, 0.3f), Range(1.6f, 3.2f), Range(-0.3f, 0.3f)),
                        Color = new Vector3(1f, Range(0.3f, 0.55f), 0.07f), Intensity = 6, Life = Range(0.35f, 0.75f), Size = 0.55f, Growth = -0.4f, Puff = true,
                    });
                if (_rng.NextDouble() < 0.05)
                    Particles.Add(new Particle
                    {
                        Position = b, Velocity = new Vector3(Range(-1.2f, 1.2f), Range(2.5f, 5f), Range(-1.2f, 1.2f)),
                        Color = new Vector3(1f, 0.55f, 0.12f), Intensity = 10, Life = Range(1, 2.6f), Size = 0.04f, Gravity = -0.3f, Drag = 0.4f, Stretch = 0.06f,
                    });
            }
            if (_rng.NextDouble() < 0.25 && level.Steam.Count > 0)
                foreach (var vent in level.Steam)
                {
                    float d2 = Vector3.DistanceSquared(vent, camera);
                    bool stack = vent.Y > 60;
                    if (d2 > (stack ? 900 * 900 : 120 * 120) || (!stack && air.Night < 0.5f) || _rng.NextDouble() > 0.3) continue;
                    Smoke(vent + Scatter(0.3f), new Vector3(1.2f, Range(0.8f, 1.8f), 0.3f), stack ? 3.5f : 0.4f, stack ? 0.3f : 0.1f, stack ? 7f : 2.2f, air.Night > 0.5f ? 0.12f : 0.7f);
                }
        }

        // Fireworks over the finish and over the river on the finale.
        _fireworkTimer -= dt;
        bool celebrate = s.Complete || (air.Name == "WATERFIRE DUSK" && (int)(s.Elapsed / 12) % 2 == 0);
        if (celebrate && _fireworkTimer <= 0)
        {
            _fireworkTimer = s.Complete ? Range(0.2f, 0.55f) : Range(1.1f, 2.4f);
            var ahead = route.At(MathF.Min(s.Distance + 170, route.Length));
            Firework(ahead.Position + ahead.Right * Range(-70, 70) + Vector3.Up * Range(38, 75));
        }

        _lightning = MathF.Max(0, _lightning - dt * 3.2f);
        if (air.Rain)
        {
            if ((_lightningTimer -= dt) <= 0)
            {
                _lightningTimer = Range(8, 20);
                _lightning = Range(0.6f, 1.2f);
                _thunderIn = Range(0.4f, 1.6f);
            }
            if (_thunderIn > 0 && (_thunderIn -= dt) <= 0) _synth.Play(Cue.Thunder, 0.6f, Range(-0.5f, 0.5f), Range(0.8f, 1.1f));
        }
        _cameraYaw = MathHelper.Lerp(_cameraYaw, s.Drift * 0.14f, MathF.Min(1, dt * 4));
    }

    // ------------------------------------------------------------------ camera
    public CameraState Camera(Session s, bool title, float time)
    {
        var route = s.Route;
        var car = Place(route, s.Distance, s.Lateral, 0);
        float fast = s.Speed / Session.BoostSpeed;
        float fov = 58 + fast * 14 + (s.Boosting ? 8 : 0);
        var shake = Scatter(1) * (s.Shake * 0.16f + (s.Boosting ? 0.015f : 0) + fast * fast * 0.008f);
        var focus = car + Vector3.Up * 0.7f;

        if (title)
        {
            // A slow orbit around the demo driver.
            var f = route.At(s.Distance);
            float a = time * 0.16f + 2.4f;
            var side = f.Right * MathF.Cos(a) * 5.4f + f.Forward * MathF.Sin(a) * 6.8f;
            return new CameraState(car + side + Vector3.Up * (1.5f + 0.5f * MathF.Sin(time * 0.11f)), car + Vector3.Up * 1.25f, Vector3.Up, 52, focus);
        }
        if (s.Failed && s.FailReason == "WRECKED")
        {
            var f = route.At(s.Distance);
            float a = s.EndTimer * 0.5f - 1.4f;
            return new CameraState(car + f.Right * MathF.Cos(a) * 9 + f.Forward * MathF.Sin(a) * 9 + Vector3.Up * 3.4f, focus, Vector3.Up, 55, focus);
        }

        switch (CameraMode)
        {
            case 1:
            {
                var at = route.At(s.Distance + 0.2f);
                var ahead = route.At(s.Distance + 24);
                return new CameraState(at.Position + at.Right * s.Lateral + Vector3.Up * 1.22f + shake * 0.4f,
                    ahead.Position + ahead.Right * s.Lateral + Vector3.Up * 1.05f, Vector3.Up, fov + 8, focus);
            }
            default:
            {
                bool far = CameraMode == 2;
                float back = (far ? 13f : 6.6f) + fast * 0.6f + (s.Boosting ? 0.9f : 0);
                // At the very start there is no road behind the car, so extend it straight back.
                var behind = route.At(MathF.Max(0, s.Distance - back));
                float short_ = MathF.Max(0, back - s.Distance);
                var position = behind.Position + behind.Right * s.Lateral * 0.9f - behind.Forward * short_ + Vector3.Up * (far ? 5.2f : 2.35f);
                var toCar = car - position;
                toCar = Vector3.Transform(toCar, Matrix.CreateRotationY(-_cameraYaw));
                position = car - toCar;
                var ahead = route.At(s.Distance + 9);
                var target = ahead.Position + ahead.Right * s.Lateral * 0.9f + Vector3.Up * (far ? 0.8f : 1.15f);
                target = Maths.KeepInView(position, car, target, 0.3f);
                return new CameraState(position + shake, target + shake * 0.5f, Vector3.Up, fov, focus);
            }
        }
    }

    // ------------------------------------------------------------------ frame assembly
    public void Compose(FrameInfo frame, Session s, Atmosphere air, float time)
    {
        var route = s.Route;
        var items = frame.Items;
        float lamps = air.Lamps;
        var hero = _cars[CarKind.Hero];

        var heroBase = CarWorld(route, s.Distance, s.Lateral, s.Steer * 0.1f + s.Drift * 0.32f);
        var body = Matrix.CreateTranslation(0, -0.45f, 0) * Matrix.CreateRotationZ(_roll) * Matrix.CreateRotationX(_pitch)
                   * Matrix.CreateTranslation(0, 0.45f, 0) * heroBase;
        hero.Draw(items, body, HeroPaint, s.Steer, s.WheelSpin, s.Braking, heroBase);
        CarLights(frame, hero, body, lamps, true, s.Braking);

        foreach (var a in s.Actors)
        {
            if (MathF.Abs(a.Distance - s.Distance) > 520) continue;
            float yaw = Math.Clamp((a.TargetLateral - a.Lateral) * 0.04f, -0.12f, 0.12f);
            var model = _cars[a.Car];
            var world = CarWorld(route, a.Distance, a.Lateral, yaw);
            var paint = a.Car == CarKind.Taxi ? Paints[7] : Paints[a.Paint % Paints.Length];
            model.Draw(items, world, paint, yaw * 3, a.Spin, a.Braking);
            bool near = a.Distance - s.Distance is > -30 and < 110;
            CarLights(frame, model, world, lamps, near, a.Braking);
            if (a.Kind == ActorKind.Interceptor)
            {
                bool red = time % 0.5f < 0.25f;
                var color = red ? new Vector3(1f, 0.04f, 0.02f) : new Vector3(0.05f, 0.15f, 1f);
                var bar = Local(world, new Vector3(red ? -0.38f : 0.38f, 1.55f, 0.1f));
                frame.Lights.Add(new WorldLight(bar, 14, color * 18, Vector3.Down, -1));
                Halo(frame, bar, 1.6f, color * 2.5f);
            }
        }

        foreach (var d in s.Drones)
        {
            var at = Place(route, d.Distance, d.Lateral, d.Height);
            var f = route.At(d.Distance);
            var world = Matrix.CreateWorld(at, f.Forward, Vector3.Up);
            foreach (var mesh in _drone) items.Add(new DrawItem(mesh, world));
            for (int i = 0; i < 4; i++)
            {
                var hub = Vector3.Transform(Vector3.UnitX * 1.05f, Matrix.CreateRotationY(MathHelper.PiOver4 + i * MathHelper.PiOver2)) + Vector3.UnitY * 0.18f;
                var spin = Matrix.CreateRotationY(time * 41 + i) * Matrix.CreateTranslation(hub) * world;
                foreach (var mesh in _rotor) items.Add(new DrawItem(mesh, spin));
            }
            frame.Lights.Add(new WorldLight(at - Vector3.Up * 0.4f, 11, new Vector3(1f, 0.1f, 0.05f) * 10, Vector3.Down, -1));
            Halo(frame, at - Vector3.Up * 0.1f, 1.1f, new Vector3(1.6f, 0.1f, 0.05f));
        }

        foreach (var m in s.Mines)
        {
            var at = Place(route, m.Distance, m.Lateral, 0.02f);
            foreach (var mesh in _mine) items.Add(new DrawItem(mesh, Matrix.CreateTranslation(at)));
            if (time % 0.6f < 0.3f) Halo(frame, at + Vector3.Up * 0.45f, 1.3f, new Vector3(3f, 0.15f, 0.05f));
        }

        foreach (var p in s.Pickups)
        {
            var at = Place(route, p.Distance, p.Lateral, 1f + MathF.Sin(time * 3 + p.Distance) * 0.15f);
            var world = Matrix.CreateRotationZ(0.35f) * Matrix.CreateRotationY(time * 2.4f) * Matrix.CreateTranslation(at);
            foreach (var mesh in p.Kind == PickupKind.Boost ? _boostPickup : _repairPickup) items.Add(new DrawItem(mesh, world));
            var color = p.Kind == PickupKind.Boost ? new Vector3(0.2f, 0.8f, 1f) : new Vector3(0.25f, 1f, 0.4f);
            frame.Lights.Add(new WorldLight(at, 9, color * 9, Vector3.Down, -1));
            Halo(frame, at, 2.2f, color * 0.6f);
        }

        foreach (var shot in s.Shots)
        {
            var at = Place(route, shot.Distance, shot.Lateral, shot.Height);
            var f = route.At(shot.Distance);
            var color = shot.Friendly ? new Vector3(1f, 0.75f, 0.25f) : new Vector3(1f, 0.12f, 0.35f);
            var side = Vector3.Normalize(Vector3.Cross(f.Forward, frame.Camera.Position - at));
            SpriteBatch3D.Quad(frame.Sprites.Soft, at, side * (shot.Friendly ? 0.11f : 0.24f), f.Forward * (shot.Friendly ? 1.8f : 0.55f), new Vector4(color, 0), 10, 0.3f);
            frame.Lights.Add(new WorldLight(at, 8, color * 7, Vector3.Down, -1));
        }

        // Checkpoint arches of light.
        foreach (float c in s.Checkpoints)
        {
            if (c < s.Distance - 5 || c > s.Distance + 600) continue;
            var f = route.At(c);
            var color = c >= s.Finish - 1 ? new Vector3(1f, 0.25f, 0.6f) : new Vector3(0.2f, 0.85f, 1f);
            for (int i = 0; i <= 44; i++)
            {
                float t = i / 44f * MathF.PI;
                var p = f.Position + f.Right * MathF.Cos(t) * (f.HalfWidth + 0.8f) + Vector3.Up * MathF.Sin(t) * 7.2f;
                float pulse = 0.7f + 0.3f * MathF.Sin(time * 8 - i * 0.5f);
                Halo(frame, p, 0.75f, color * pulse * 3.4f);
            }
            frame.Lights.Add(new WorldLight(f.Position + Vector3.Up * 5, 22, color * 24, Vector3.Down, -1));
        }

        foreach (var (position, life, power) in _flashes)
            frame.Lights.Add(new WorldLight(position, 14 + power * 20, new Vector3(1f, 0.55f, 0.2f) * 90 * power * life, Vector3.Down, -1));

        var cam = frame.Camera;
        var forward = Vector3.Normalize(cam.Target - cam.Position);
        var right = Vector3.Normalize(Vector3.Cross(forward, cam.Up));
        var up = Vector3.Cross(right, forward);
        Particles.Collect(frame.Sprites, cam.Position, right, up);
        if (air.Rain) Rain(frame, s, time);
        frame.Lightning = _lightning;
        frame.Speed = s.Speed / Session.BoostSpeed;
        frame.Damage = s.Flash;
        frame.Time = time;
    }

    private static void Halo(FrameInfo frame, Vector3 at, float size, Vector3 color)
    {
        var forward = Vector3.Normalize(at - frame.Camera.Position);
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.Up));
        var up = Vector3.Cross(right, forward);
        SpriteBatch3D.Quad(frame.Sprites.Soft, at, right * size / 2, up * size / 2, new Vector4(color, 0), 1, 0.2f);
    }

    private static void CarLights(FrameInfo frame, CarModel car, Matrix world, float lamps, bool cast, bool braking)
    {
        if (lamps < 0.2f)
        {
            if (braking)
                foreach (var tail in car.Taillights) Halo(frame, Local(world, tail + Vector3.Backward * 0.06f), 0.5f, new Vector3(1.6f, 0.04f, 0.02f));
            return;
        }
        var forward = Vector3.Normalize(world.Forward - Vector3.Up * 0.14f);
        if (cast)
        {
            foreach (var head in car.Headlights)
                frame.Lights.Add(new WorldLight(Local(world, head + Vector3.Forward * 0.25f), 46, new Vector3(1f, 0.93f, 0.8f) * 70 * lamps, forward, 0.86f));
            frame.Lights.Add(new WorldLight(Local(world, new Vector3(0, 0.7f, car.Length / 2 + 0.35f)), 6, new Vector3(1f, 0.03f, 0.02f) * (braking ? 9 : 3) * lamps, Vector3.Down, -1));
        }
        foreach (var head in car.Headlights) Halo(frame, Local(world, head + Vector3.Forward * 0.1f), 0.6f, new Vector3(1.4f, 1.25f, 1f) * lamps);
        foreach (var tail in car.Taillights) Halo(frame, Local(world, tail + Vector3.Backward * 0.06f), braking ? 0.9f : 0.5f, new Vector3(1.5f, 0.04f, 0.02f) * lamps);
    }

    /// <summary>Rain streaks in a box that travels with the camera.</summary>
    private void Rain(FrameInfo frame, Session s, float time)
    {
        const float box = 36, height = 18;
        var cam = frame.Camera.Position;
        var carry = s.Route.At(s.Distance).Forward * s.Speed * 0.3f;
        var fall = new Vector3(1.5f, -17, 0.5f) - carry;
        var along = fall * 0.028f;
        for (int i = 0; i < 2600; i++)
        {
            var seed = new Vector3(Core.Maths.Hash(i, 1, 3), Core.Maths.Hash(i, 2, 3), Core.Maths.Hash(i, 3, 3)) * new Vector3(box, height, box);
            var p = seed + new Vector3(1.5f, -17, 0.5f) * time;
            p.X = cam.X + Wrap(p.X - cam.X, box);
            p.Y = cam.Y + Wrap(p.Y - cam.Y, height);
            p.Z = cam.Z + Wrap(p.Z - cam.Z, box);
            var side = Vector3.Normalize(Vector3.Cross(along, cam - p)) * 0.008f;
            float light = 0.11f + _lightning * 0.3f;
            SpriteBatch3D.Quad(frame.Sprites.Soft, p, side, along * 0.5f, new Vector4(new Vector3(0.55f, 0.65f, 0.85f) * light, 0), 1.6f, 0.2f);
        }

        static float Wrap(float v, float size) => v - MathF.Floor(v / size + 0.5f) * size;
    }

    public void Dispose()
    {
        foreach (var car in _cars.Values)
        {
            foreach (var m in car.Body) m.Dispose();
            foreach (var m in car.Wheel) m.Dispose();
        }
        foreach (var list in new[] { _drone, _rotor, _mine, _boostPickup, _repairPickup })
            foreach (var m in list) m.Dispose();
    }
}
