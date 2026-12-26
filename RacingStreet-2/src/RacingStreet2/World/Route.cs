using Microsoft.Xna.Framework;
using RacingStreet2.Core;

namespace RacingStreet2.World;

public record struct RouteSample(Vector3 Position, Vector3 Forward, Vector3 Right, float Curvature, float HalfWidth, int Street, bool Highway, bool Bridge);

/// <summary>A drivable course: the street polyline, smoothed and sampled every two metres.</summary>
public sealed class Route
{
    public const float Step = 2f;
    public const float StreetHalfWidth = 6.6f;
    public const float HighwayHalfWidth = 9.2f;
    private const float Bucket = 24f;

    private readonly Dictionary<(int, int), List<int>> _index = new();

    public string Name { get; }
    public string Description { get; }
    public int Theme { get; }
    public RouteSample[] Samples { get; }
    public string[] Streets { get; }
    public float Length => (Samples.Length - 1) * Step;

    public Route(StageData stage, IReadOnlyList<string> streets, Terrain terrain)
    {
        Name = stage.Name;
        Description = stage.Description;
        Theme = stage.Theme;
        Streets = streets.ToArray();
        if (stage.Points.Length < 2) throw new InvalidDataException($"Stage '{stage.Name}' has no route.");

        var raw = stage.Points;
        var pts = new List<(Vector2 p, int street, int cls, bool bridge)>();
        float carry = 0;
        for (int i = 1; i < raw.Length; i++)
        {
            var a = new Vector2(raw[i - 1][0], raw[i - 1][1]);
            var b = new Vector2(raw[i][0], raw[i][1]);
            float len = Vector2.Distance(a, b);
            for (float d = carry; d < len; d += Step)
                pts.Add((Vector2.Lerp(a, b, d / len), (int)raw[i][2], (int)raw[i][3], raw[i][4] > 0.5f));
            carry = len <= 0 ? carry : (carry - len) % Step is var m && m < 0 ? m + Step : 0;
        }

        // Round off street corners so they can be driven at speed.
        var xy = pts.Select(q => q.p).ToArray();
        for (int pass = 0; pass < 4; pass++)
        {
            var copy = (Vector2[])xy.Clone();
            for (int i = 1; i < xy.Length - 1; i++)
            {
                int r = Math.Min(6, Math.Min(i, xy.Length - 1 - i));
                var sum = Vector2.Zero;
                for (int k = -r; k <= r; k++) sum += copy[i + k];
                xy[i] = sum / (2 * r + 1);
            }
        }

        // Smoothing bunches samples up in corners, so space them evenly again.
        var even = new List<(Vector2 p, int src)> { (xy[0], 0) };
        float left = Step;
        for (int i = 1; i < xy.Length; i++)
        {
            var a = xy[i - 1];
            var b = xy[i];
            float len = Vector2.Distance(a, b);
            float at = left;
            while (at <= len)
            {
                even.Add((Vector2.Lerp(a, b, at / len), i));
                at += Step;
            }
            left = at - len;
        }

        int n = even.Count;
        Samples = new RouteSample[n];
        var heading = new float[n];
        for (int i = 0; i < n; i++)
        {
            var d = even[Math.Min(i + 1, n - 1)].p - even[Math.Max(i - 1, 0)].p;
            heading[i] = MathF.Atan2(d.X, -d.Y);
        }
        for (int i = 0; i < n; i++)
        {
            var (p, src) = even[i];
            var q = pts[src];
            float turn = MathHelper.WrapAngle(heading[Math.Min(i + 4, n - 1)] - heading[Math.Max(i - 4, 0)]);
            float y = Terrain.Height(p.X, p.Y);
            var next = even[Math.Min(i + 2, n - 1)].p;
            var prev = even[Math.Max(i - 2, 0)].p;
            var forward = Vector3.Normalize(Maths.Flat(next, Terrain.Height(next.X, next.Y)) - Maths.Flat(prev, Terrain.Height(prev.X, prev.Y)));
            var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.Up));
            bool highway = q.cls == 4;
            Samples[i] = new RouteSample(new Vector3(p.X, y, p.Y), forward, right, turn / (8 * Step),
                highway ? HighwayHalfWidth : StreetHalfWidth, q.street, highway, q.bridge || terrain.IsWater(p));
        }

        // Ease width changes between streets and highways.
        var widths = Samples.Select(s => s.HalfWidth).ToArray();
        for (int i = 0; i < n; i++)
        {
            float sum = 0;
            int count = 0;
            for (int k = Math.Max(0, i - 20); k <= Math.Min(n - 1, i + 20); k++) { sum += widths[k]; count++; }
            Samples[i].HalfWidth = sum / count;
        }

        for (int i = 0; i < n; i++)
        {
            var key = Cell(Samples[i].Position.X, Samples[i].Position.Z);
            if (!_index.TryGetValue(key, out var list)) _index[key] = list = [];
            list.Add(i);
        }
    }

    private static (int, int) Cell(float x, float z) => ((int)MathF.Floor(x / Bucket), (int)MathF.Floor(z / Bucket));

    /// <summary>Distance from a ground point to the edge of the course's asphalt; negative inside it.</summary>
    public float Clearance(Vector2 p)
    {
        var (cx, cz) = Cell(p.X, p.Y);
        float best = 100f;
        for (int x = cx - 1; x <= cx + 1; x++)
            for (int z = cz - 1; z <= cz + 1; z++)
                if (_index.TryGetValue((x, z), out var list))
                    foreach (int i in list)
                    {
                        var s = Samples[i];
                        float d = Vector2.Distance(p, new Vector2(s.Position.X, s.Position.Z)) - s.HalfWidth;
                        if (d < best) best = d;
                    }
        return best;
    }

    /// <summary>Position, frame and width at a distance along the course.</summary>
    public RouteSample At(float distance)
    {
        float f = Math.Clamp(distance / Step, 0f, Samples.Length - 1.001f);
        int i = (int)f;
        float t = f - i;
        var a = Samples[i];
        var b = Samples[i + 1];
        a.Position = Vector3.Lerp(a.Position, b.Position, t);
        a.Forward = Vector3.Normalize(Vector3.Lerp(a.Forward, b.Forward, t));
        a.Right = Vector3.Normalize(Vector3.Lerp(a.Right, b.Right, t));
        a.Curvature = MathHelper.Lerp(a.Curvature, b.Curvature, t);
        a.HalfWidth = MathHelper.Lerp(a.HalfWidth, b.HalfWidth, t);
        return a;
    }

    public string StreetName(int index) => index >= 0 && index < Streets.Length ? Streets[index] : "";
}
