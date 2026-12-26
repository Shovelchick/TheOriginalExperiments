using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RacingStreet2.Core;
using RacingStreet2.Render;
using RacingStreet2.World;

namespace RacingStreet2.Cars;

public enum CarKind { Hero, Sedan, Hatch, Suv, Van, Taxi, Interceptor, Rig }

/// <summary>
/// A car lofted from side and plan profiles. Local space: +X right, +Y up, -Z forward.
/// </summary>
public sealed class CarModel
{
    public required CarKind Kind;
    public readonly List<Mesh> Body = [];
    public Mesh Paint = null!;
    public Mesh? Brake;
    public List<Mesh> Wheel = [];
    public Vector3[] Wheels = [];
    public float WheelRadius;
    public float Length;
    public float Width;
    public Vector3[] Headlights = [];
    public Vector3[] Taillights = [];
    public Vector3[] Exhausts = [];

    /// <summary>Appends this car's meshes for one frame.</summary>
    public void Draw(List<DrawItem> items, Matrix world, Vector3 paint, float steer, float spin, bool braking, Matrix? wheelBase = null)
    {
        foreach (var mesh in Body)
        {
            if (mesh == Paint) items.Add(new DrawItem(mesh, world, paint));
            else if (mesh == Brake) items.Add(new DrawItem(mesh, world, null, braking ? 7f : 1.4f));
            else items.Add(new DrawItem(mesh, world));
        }
        // Wheels stay planted on the road while the body rolls and pitches above them.
        var ground = wheelBase ?? world;
        for (int i = 0; i < Wheels.Length; i++)
        {
            bool front = Wheels[i].Z < 0;
            var matrix = Matrix.CreateRotationX(-spin)
                         * (Wheels[i].X < 0 ? Matrix.CreateRotationY(MathF.PI) : Matrix.Identity)
                         * (front ? Matrix.CreateRotationY(-steer * 0.4f) : Matrix.Identity)
                         * Matrix.CreateTranslation(Wheels[i]) * ground;
            foreach (var mesh in Wheel) items.Add(new DrawItem(mesh, matrix));
        }
    }

    // ------------------------------------------------------------------ construction
    private readonly record struct Spec(
        float Length, float Width, float Wheel, float WheelBase, float Clearance,
        (float t, float y)[] Belt, (float t, float y)[] Top, (float t, float w)[] Plan, float RoofWidth);

    private static Spec SpecFor(CarKind kind) => kind switch
    {
        CarKind.Hero => new(4.5f, 2.02f, 0.355f, 2.65f, 0.16f,
            [(0, 0.46f), (0.06f, 0.6f), (0.3f, 0.8f), (0.62f, 0.9f), (0.88f, 0.94f), (1, 0.86f)],
            [(0, 0.46f), (0.3f, 0.8f), (0.36f, 0.87f), (0.51f, 1.23f), (0.63f, 1.24f), (0.84f, 0.93f), (1, 0.86f)],
            [(0, 0.78f), (0.1f, 0.96f), (0.5f, 0.93f), (0.8f, 1.0f), (1, 0.92f)], 0.66f),
        CarKind.Hatch => new(4.0f, 1.82f, 0.33f, 2.55f, 0.2f,
            [(0, 0.55f), (0.1f, 0.78f), (0.3f, 0.95f), (1, 1.0f)],
            [(0, 0.55f), (0.27f, 0.93f), (0.44f, 1.5f), (0.9f, 1.47f), (0.99f, 1.05f), (1, 1.0f)],
            [(0, 0.82f), (0.12f, 0.98f), (0.9f, 1f), (1, 0.9f)], 0.76f),
        CarKind.Suv => new(4.7f, 1.98f, 0.39f, 2.85f, 0.28f,
            [(0, 0.75f), (0.08f, 0.98f), (0.3f, 1.12f), (1, 1.14f)],
            [(0, 0.75f), (0.28f, 1.1f), (0.4f, 1.8f), (0.93f, 1.78f), (0.99f, 1.3f), (1, 1.14f)],
            [(0, 0.86f), (0.1f, 1f), (0.92f, 1f), (1, 0.93f)], 0.8f),
        CarKind.Van => new(5.0f, 2.02f, 0.37f, 3.2f, 0.26f,
            [(0, 0.75f), (0.1f, 1.02f), (0.2f, 1.15f), (1, 1.18f)],
            [(0, 0.75f), (0.12f, 1.1f), (0.27f, 2.12f), (0.98f, 2.12f), (1, 1.18f)],
            [(0, 0.85f), (0.08f, 1f), (1, 0.98f)], 0.9f),
        CarKind.Interceptor => new(4.9f, 2.0f, 0.38f, 2.95f, 0.18f,
            [(0, 0.66f), (0.05f, 0.82f), (0.34f, 0.94f), (1, 0.96f)],
            [(0, 0.66f), (0.36f, 0.95f), (0.52f, 1.36f), (0.68f, 1.34f), (0.86f, 1.0f), (1, 0.96f)],
            [(0, 0.88f), (0.1f, 1f), (0.9f, 1f), (1, 0.94f)], 0.7f),
        _ => new(4.75f, 1.86f, 0.34f, 2.8f, 0.2f,
            [(0, 0.55f), (0.07f, 0.74f), (0.3f, 0.94f), (0.75f, 1.0f), (1, 0.92f)],
            [(0, 0.55f), (0.29f, 0.93f), (0.44f, 1.42f), (0.66f, 1.43f), (0.82f, 1.02f), (1, 0.92f)],
            [(0, 0.8f), (0.12f, 0.98f), (0.85f, 1f), (1, 0.88f)], 0.73f),
    };

    private static float Curve((float t, float v)[] points, float t)
    {
        for (int i = 1; i < points.Length; i++)
            if (t <= points[i].t)
                return MathHelper.Lerp(points[i - 1].v, points[i].v, (t - points[i - 1].t) / MathF.Max(1e-4f, points[i].t - points[i - 1].t));
        return points[^1].v;
    }

    public static CarModel Create(GraphicsDevice device, Kit kit, CarKind kind) =>
        kind == CarKind.Rig ? CreateRig(device, kit) : CreateLofted(device, kit, kind);

    private sealed record Parts(Material Paint, Material Trim, Material Glass, Material Chrome, Material Head, Material Brake);

    private static Parts Materials(Kit kit)
    {
        Material Solid(float rough, float metal, Vector3 tint, float emissive = 0) =>
            new() { Technique = "Solid", Maps = kit.Flat, Roughness = rough, Metallic = metal, Tint = tint, Emissive = emissive };
        return new Parts(
            Solid(0.24f, 0.62f, Vector3.One),
            Solid(0.65f, 0f, new Vector3(0.045f)),
            Solid(0.035f, 0.82f, new Vector3(0.11f, 0.14f, 0.17f)),
            Solid(0.16f, 1f, new Vector3(0.8f)),
            Solid(0.1f, 0f, new Vector3(1f, 0.96f, 0.86f), 3.5f),
            Solid(0.2f, 0f, new Vector3(1f, 0.04f, 0.02f), 1.4f));
    }

    private static CarModel CreateLofted(GraphicsDevice device, Kit kit, CarKind kind)
    {
        var spec = SpecFor(kind);
        var m = Materials(kit);
        var mesh = new MeshBuilder(0);
        float half = spec.Width / 2;
        float axle = spec.WheelBase / 2;

        const int stations = 72, ring = 9;
        var points = new Vector3[stations + 1, ring * 2 - 1];
        var tops = new float[stations + 1];
        var belts = new float[stations + 1];
        for (int i = 0; i <= stations; i++)
        {
            float t = (float)i / stations;
            float z = (t - 0.5f) * spec.Length;
            float belt = Curve(spec.Belt, t);
            float top = MathF.Max(belt, Curve(spec.Top, t));
            float w = half * Curve(spec.Plan, t);
            float bottom = spec.Clearance;
            // Cut the wheel arches out of the lower body.
            foreach (float wz in stackalloc[] { -axle, axle })
            {
                float dz = MathF.Abs(z - wz), r = spec.Wheel + 0.085f;
                if (dz < r) bottom = MathF.Max(bottom, spec.Wheel + MathF.Sqrt(r * r - dz * dz));
            }
            bottom = MathF.Min(bottom, belt - 0.07f);
            float cabin = Math.Clamp((top - belt) / 0.3f, 0, 1);
            float roof = MathHelper.Lerp(w * 0.62f, half * spec.RoofWidth, cabin);
            float mid = MathHelper.Lerp(bottom, belt, 0.55f);
            Span<Vector2> side =
            [
                new(0, spec.Clearance), new(w * 0.8f, spec.Clearance), new(w * 0.96f, bottom), new(w, mid), new(w * 0.975f, belt - 0.07f),
                new(w * 0.88f, belt), new(roof, MathHelper.Lerp(belt + 0.015f, top - 0.09f, cabin)),
                new(roof * 0.8f, MathHelper.Lerp(belt + 0.04f, top - 0.005f, cabin)), new(0, MathHelper.Lerp(belt + 0.05f, top + 0.025f, cabin)),
            ];
            side[2].Y = MathF.Max(side[2].Y, bottom);
            for (int k = 0; k < ring; k++) points[i, k] = new Vector3(side[k].X, side[k].Y, z);
            for (int k = ring; k < ring * 2 - 1; k++)
            {
                var p = points[i, ring * 2 - 2 - k];
                points[i, k] = new Vector3(-p.X, p.Y, p.Z);
            }
            tops[i] = top;
            belts[i] = belt;
        }

        int around = ring * 2 - 1;
        Vector3 Normal(int i, int k)
        {
            var du = points[Math.Min(i + 1, stations), k] - points[Math.Max(i - 1, 0), k];
            var dv = points[i, Math.Min(k + 1, around - 1)] - points[i, Math.Max(k - 1, 0)];
            var n = Vector3.Cross(du, dv);
            if (n.LengthSquared() < 1e-10f) return Vector3.Up;
            n.Normalize();
            var outward = points[i, k] - new Vector3(0, 0.7f, points[i, k].Z);
            return Vector3.Dot(n, outward) < 0 ? -n : n;
        }
        var normals = new Vector3[stations + 1, around];
        for (int i = 0; i <= stations; i++)
            for (int k = 0; k < around; k++) normals[i, k] = Normal(i, k);

        Vertex V(int i, int k) => new() { Position = points[i, k], Normal = normals[i, k], Uv = new Vector2(points[i, k].Z, points[i, k].Y + points[i, k].X), Color = Color.White };

        for (int i = 0; i < stations; i++)
        {
            float t = (i + 0.5f) / stations;
            float cabin = (tops[i] + tops[i + 1] - belts[i] - belts[i + 1]) / 2;
            float slope = MathF.Abs(tops[i + 1] - tops[i]) / (spec.Length / stations);
            bool pillar = MathF.Abs(t - 0.6f) < 0.018f || (kind == CarKind.Van && t > 0.5f);
            for (int k = 0; k < around - 1; k++)
            {
                int strip = k < ring - 1 ? k : around - 2 - k;
                var material = strip switch
                {
                    0 or 1 => m.Trim,
                    5 when cabin > 0.14f && !pillar => m.Glass,
                    6 or 7 when cabin > 0.14f && slope > 0.22f => m.Glass,
                    _ => m.Paint,
                };
                mesh.Quad(material, V(i, k), V(i + 1, k), V(i + 1, k + 1), V(i, k + 1));
            }
        }

        // Close the nose and tail.
        foreach (int i in new[] { 0, stations })
        {
            var n = i == 0 ? Vector3.Forward : Vector3.Backward;
            var centre = Vector3.Zero;
            for (int k = 0; k < around; k++) centre += points[i, k];
            centre /= around;
            for (int k = 0; k < around; k++)
            {
                Vertex C(Vector3 p) => new() { Position = p, Normal = n, Color = Color.White };
                mesh.Triangle(m.Paint, C(centre), C(points[i, k]), C(points[i, (k + 1) % around]));
            }
        }

        float nose = -spec.Length / 2, tail = spec.Length / 2;
        float noseY = Curve(spec.Belt, 0.02f) - 0.06f, tailY = Curve(spec.Belt, 0.98f) - 0.14f;
        float noseW = half * Curve(spec.Plan, 0.03f), tailW = half * Curve(spec.Plan, 0.98f);

        // Lamps, grille, plates, mirrors, diffuser and exhausts.
        var heads = new List<Vector3>();
        var tails = new List<Vector3>();
        foreach (float side in stackalloc[] { -1f, 1f })
        {
            var head = new Vector3(side * noseW * 0.68f, noseY, nose - 0.01f);
            mesh.Box(m.Head, head, new Vector3(0.34f, 0.085f, 0.06f), 0, Color.White);
            heads.Add(head);
            var rear = new Vector3(side * tailW * 0.66f, tailY, tail + 0.01f);
            mesh.Box(m.Brake, rear, new Vector3(0.46f, kind == CarKind.Hero ? 0.075f : 0.15f, 0.05f), 0, Color.White);
            tails.Add(rear);
            float mirrorZ = (Curve(spec.Belt, 0.34f) > 0 ? -spec.Length * 0.17f : 0);
            var mirror = new Vector3(side * (half + 0.1f), Curve(spec.Belt, 0.33f) + 0.08f, mirrorZ);
            mesh.Box(m.Paint, mirror, new Vector3(0.22f, 0.13f, 0.14f), 0, Color.White);
            mesh.Box(m.Trim, mirror - new Vector3(side * 0.12f, 0.07f, 0), new Vector3(0.16f, 0.04f, 0.06f), 0, Color.White);
            mesh.Box(m.Trim, new Vector3(side * half * 0.985f, spec.Clearance + 0.05f, 0), new Vector3(0.07f, 0.12f, spec.WheelBase - spec.Wheel * 2.3f), 0, Color.White);
            mesh.Box(m.Chrome, new Vector3(side * half * 0.985f, Curve(spec.Belt, 0.52f) - 0.14f, 0.15f), new Vector3(0.035f, 0.035f, 0.16f), 0, Color.White);
        }
        mesh.Box(m.Trim, new Vector3(0, noseY - 0.17f, nose - 0.005f), new Vector3(noseW * 1.1f, 0.17f, 0.05f), 0, Color.White);
        mesh.Box(m.Trim, new Vector3(0, spec.Clearance + 0.1f, tail - 0.03f), new Vector3(tailW * 1.6f, 0.2f, 0.14f), 0, Color.White);
        mesh.Box(m.Chrome, new Vector3(0, tailY - 0.17f, tail + 0.015f), new Vector3(0.52f, 0.14f, 0.02f), 0, Color.White);
        var exhausts = new List<Vector3>();
        foreach (float x in kind == CarKind.Hero ? new[] { -0.55f, -0.34f, 0.34f, 0.55f } : new[] { 0.5f })
        {
            var at = new Vector3(x, spec.Clearance + 0.12f, tail + 0.03f);
            mesh.Cylinder(m.Chrome, at - Vector3.UnitZ * 0.1f, at + Vector3.UnitZ * 0.04f, 0.075f, 0.075f, 12, Color.White);
            mesh.Cylinder(m.Trim, at + Vector3.UnitZ * 0.041f, at + Vector3.UnitZ * 0.045f, 0.06f, 0.001f, 12, Color.White);
            exhausts.Add(at);
        }

        if (kind == CarKind.Hero)
        {
            // Rear wing on two struts.
            mesh.Box(m.Paint, new Vector3(0, 1.17f, tail - 0.22f), new Vector3(spec.Width * 0.9f, 0.04f, 0.3f), 0, Color.White);
            foreach (float side in stackalloc[] { -1f, 1f })
            {
                mesh.Box(m.Trim, new Vector3(side * 0.55f, 1.04f, tail - 0.25f), new Vector3(0.05f, 0.24f, 0.12f), 0, Color.White);
                mesh.Box(m.Trim, new Vector3(side * spec.Width * 0.45f, 1.15f, tail - 0.22f), new Vector3(0.035f, 0.17f, 0.36f), 0, Color.White);
            }
        }
        if (kind == CarKind.Taxi)
        {
            var sign = new Material { Technique = "Solid", Maps = kit.Flat, Tint = new Vector3(1f, 0.85f, 0.4f), Emissive = 1.6f };
            mesh.Box(sign, new Vector3(0, 1.53f, 0.2f), new Vector3(0.55f, 0.18f, 0.26f), 0, Color.White);
        }
        if (kind == CarKind.Interceptor)
        {
            var red = new Material { Technique = "Solid", Maps = kit.Flat, Tint = new Vector3(1f, 0.05f, 0.03f), Emissive = 6f };
            var blue = new Material { Technique = "Solid", Maps = kit.Flat, Tint = new Vector3(0.1f, 0.2f, 1f), Emissive = 6f };
            mesh.Box(m.Trim, new Vector3(0, 1.39f, 0.1f), new Vector3(1.2f, 0.05f, 0.3f), 0, Color.White);
            mesh.Box(red, new Vector3(-0.38f, 1.45f, 0.1f), new Vector3(0.36f, 0.08f, 0.22f), 0, Color.White);
            mesh.Box(blue, new Vector3(0.38f, 1.45f, 0.1f), new Vector3(0.36f, 0.08f, 0.22f), 0, Color.White);
        }

        var car = new CarModel
        {
            Kind = kind, Length = spec.Length, Width = spec.Width, WheelRadius = spec.Wheel,
            Wheels =
            [
                new(-half + 0.16f, spec.Wheel, -axle), new(half - 0.16f, spec.Wheel, -axle),
                new(-half + 0.16f, spec.Wheel, axle), new(half - 0.16f, spec.Wheel, axle),
            ],
            Headlights = [.. heads], Taillights = [.. tails], Exhausts = [.. exhausts],
        };
        foreach (var built in mesh.Build(device))
        {
            car.Body.Add(built);
            if (built.Material == m.Paint) car.Paint = built;
            if (built.Material == m.Brake) car.Brake = built;
        }
        car.Wheel = BuildWheel(device, m, spec.Wheel, 0.28f);
        return car;
    }

    /// <summary>A wheel on the X axis with its outer face towards +X.</summary>
    private static List<Mesh> BuildWheel(GraphicsDevice device, Parts m, float radius, float width)
    {
        var mesh = new MeshBuilder(0);
        var x = Vector3.UnitX * width / 2;
        mesh.Cylinder(m.Trim, -x * 0.75f, x * 0.75f, radius, radius, 28, Color.White);
        mesh.Cylinder(m.Trim, x * 0.75f, x, radius, radius * 0.9f, 28, Color.White);
        mesh.Cylinder(m.Trim, -x, -x * 0.75f, radius * 0.9f, radius, 28, Color.White);
        mesh.Cylinder(m.Trim, x, x * 1.001f, radius * 0.9f, radius * 0.66f, 28, Color.White);
        mesh.Cylinder(m.Chrome, x * 0.8f, x * 1.04f, radius * 0.64f, radius * 0.67f, 28, Color.White);
        mesh.Cylinder(m.Trim, x * 1.041f, x * 1.042f, radius * 0.56f, 0.001f, 28, Color.White);
        for (int i = 0; i < 5; i++)
        {
            float a = MathHelper.TwoPi * i / 5;
            var dir = new Vector3(0, MathF.Cos(a), MathF.Sin(a));
            mesh.Cylinder(m.Chrome, x * 1.05f, x * 1.02f + dir * radius * 0.62f, radius * 0.09f, radius * 0.055f, 6, Color.White);
        }
        mesh.Cylinder(m.Chrome, x, x * 1.12f, radius * 0.14f, radius * 0.1f, 10, Color.White);
        return mesh.Build(device);
    }

    /// <summary>The finale's armoured rig: a tractor hauling a plated trailer.</summary>
    private static CarModel CreateRig(GraphicsDevice device, Kit kit)
    {
        var m = Materials(kit);
        var mesh = new MeshBuilder(0);
        mesh.Box(m.Paint, new Vector3(0, 2.0f, 2.2f), new Vector3(2.9f, 2.6f, 8.6f), 0, Color.White);
        for (float z = -1.6f; z < 6.4f; z += 1.6f)
            mesh.Box(m.Trim, new Vector3(0, 2.0f, z), new Vector3(3.0f, 2.7f, 0.16f), 0, Color.White);
        mesh.Box(m.Paint, new Vector3(0, 1.9f, -3.8f), new Vector3(2.8f, 2.4f, 2.6f), 0, Color.White);
        mesh.Box(m.Glass, new Vector3(0, 2.55f, -5.12f), new Vector3(2.4f, 0.8f, 0.06f), 0, Color.White);
        mesh.Box(m.Chrome, new Vector3(0, 1.3f, -5.16f), new Vector3(1.6f, 1.0f, 0.1f), 0, Color.White);
        mesh.Box(m.Trim, new Vector3(0, 0.7f, 0), new Vector3(2.2f, 0.4f, 12f), 0, Color.White);
        foreach (float side in stackalloc[] { -1f, 1f })
        {
            mesh.Box(m.Head, new Vector3(side * 1.05f, 1.1f, -5.2f), new Vector3(0.4f, 0.22f, 0.08f), 0, Color.White);
            mesh.Box(m.Brake, new Vector3(side * 1.1f, 1.0f, 6.55f), new Vector3(0.5f, 0.24f, 0.08f), 0, Color.White);
            mesh.Cylinder(m.Chrome, new Vector3(side * 1.3f, 1.2f, -2.4f), new Vector3(side * 1.3f, 4.3f, -2.4f), 0.14f, 0.14f, 10, Color.White);
        }
        var car = new CarModel
        {
            Kind = CarKind.Rig, Length = 12f, Width = 3f, WheelRadius = 0.55f,
            Wheels = [new(-1.25f, 0.55f, -4.2f), new(1.25f, 0.55f, -4.2f), new(-1.25f, 0.55f, 3.6f), new(1.25f, 0.55f, 3.6f), new(-1.25f, 0.55f, 5.1f), new(1.25f, 0.55f, 5.1f)],
            Headlights = [new(-1.05f, 1.1f, -5.2f), new(1.05f, 1.1f, -5.2f)],
            Taillights = [new(-1.1f, 1f, 6.55f), new(1.1f, 1f, 6.55f)],
            Exhausts = [new(-1.3f, 4.4f, -2.4f), new(1.3f, 4.4f, -2.4f)],
        };
        foreach (var built in mesh.Build(device))
        {
            car.Body.Add(built);
            if (built.Material == m.Paint) car.Paint = built;
            if (built.Material == m.Brake) car.Brake = built;
        }
        car.Wheel = BuildWheel(device, m, 0.55f, 0.5f);
        return car;
    }
}
