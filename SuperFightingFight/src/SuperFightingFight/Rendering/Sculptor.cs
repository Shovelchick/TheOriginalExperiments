using Microsoft.Xna.Framework;

namespace SuperFightingFight.Rendering;

/// <summary>How a surface takes light.</summary>
public enum Surface
{
    Skin,
    Cloth,
    Leather,
    Hair,
    Fur,
    Metal,
    Gold,
    Glow,
    Eye,
}

/// <summary>Body region of a pixel, used to limit decals and to draw creases between regions.</summary>
public enum Region : byte
{
    Torso,
    Head,
    FrontArm,
    BackArm,
    FrontLeg,
    BackLeg,
    Extra,
}

/// <summary>
/// A small software renderer. Body parts are rasterised as rounded solids into depth, normal and colour
/// buffers, then lit in one pass, which gives drawn figures volume without any image assets.
/// Coordinates are pixels with Y down; larger depth is nearer the viewer.
/// </summary>
public sealed class Sculptor
{
    private float[] _depth = [];
    private Vector3[] _normal = [];
    private Color[] _albedo = [];
    private Surface[] _surface = [];
    private Region[] _region = [];
    private float[] _cover = [];
    private Vector3[] _smooth = [];
    private int _minX, _minY, _maxX, _maxY;

    public int Width { get; private set; }
    public int Height { get; private set; }

    public Color[] Pixels { get; private set; } = [];

    public void Begin(int width, int height)
    {
        Width = width;
        Height = height;
        var size = width * height;
        if (_depth.Length < size)
        {
            _depth = new float[size];
            _normal = new Vector3[size];
            _albedo = new Color[size];
            _surface = new Surface[size];
            _region = new Region[size];
            _cover = new float[size];
            _smooth = new Vector3[size];
        }

        if (Pixels.Length != size)
        {
            Pixels = new Color[size];
        }

        Array.Fill(_depth, float.MinValue, 0, size);
        Array.Clear(_cover, 0, size);
        Array.Clear(Pixels);
        (_minX, _minY, _maxX, _maxY) = (width, height, 0, 0);
    }

    private static float Grain(float a, float b)
    {
        var x = MathF.Sin((MathF.Floor(a) * 12.9898f) + (MathF.Floor(b) * 78.233f)) * 43758.5453f;
        return x - MathF.Floor(x);
    }

    // Fine texture, fixed to the part so that it does not swim as the part moves.
    private static Color Textured(Color color, Surface surface, float along, float across)
    {
        var factor = surface switch
        {
            Surface.Cloth => 0.95f + (Grain(along / 3, across / 3) * 0.1f),
            Surface.Fur => 0.72f + (Grain((along + (across * 0.5f)) / 7, across / 2) * 0.5f),
            Surface.Hair => 0.75f + (Grain(across / 1.6f, along / 40) * 0.5f),
            Surface.Leather => 0.92f + (Grain(along / 5, across / 5) * 0.16f),
            _ => 1f,
        };
        return factor == 1 ? color : new Color((int)(color.R * factor), (int)(color.G * factor), (int)(color.B * factor));
    }

    private void Plot(int x, int y, float depth, Vector3 normal, Color albedo, Surface surface, Region region, float coverage)
    {
        var i = (y * Width) + x;
        if (depth <= _depth[i])
        {
            return;
        }

        // Soft edges must not claim the depth buffer from what is behind them.
        if (coverage < 0.6f && _cover[i] > coverage)
        {
            return;
        }

        _depth[i] = depth;
        _normal[i] = normal;
        _albedo[i] = albedo;
        _surface[i] = surface;
        _region[i] = region;
        _cover[i] = MathF.Max(_cover[i], coverage);
        _minX = Math.Min(_minX, x);
        _minY = Math.Min(_minY, y);
        _maxX = Math.Max(_maxX, x);
        _maxY = Math.Max(_maxY, y);
    }

    /// <summary>
    /// A rounded limb from <paramref name="a"/> to <paramref name="b"/> whose radius runs from
    /// <paramref name="ra"/> through <paramref name="middle"/> (at <paramref name="peak"/>) to <paramref name="rb"/>.
    /// </summary>
    public void Limb(Vector2 a, Vector2 b, float ra, float middle, float rb, float depth, Color color, Surface surface, Region region, float peak = 0.5f, float flatten = 1)
    {
        var axis = b - a;
        var length = axis.Length();
        var reach = MathF.Max(ra, MathF.Max(middle, rb)) + 1;
        var direction = length > 0.01f ? axis / length : Vector2.UnitY;
        var side = new Vector2(-direction.Y, direction.X);

        var x0 = Math.Max(0, (int)(MathF.Min(a.X, b.X) - reach));
        var x1 = Math.Min(Width - 1, (int)(MathF.Max(a.X, b.X) + reach + 1));
        var y0 = Math.Max(0, (int)(MathF.Min(a.Y, b.Y) - reach));
        var y1 = Math.Min(Height - 1, (int)(MathF.Max(a.Y, b.Y) + reach + 1));

        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) - a;
                var along = Vector2.Dot(p, direction);
                var t = length > 0.01f ? Math.Clamp(along / length, 0, 1) : 0;

                // Ease between the three radii to give a muscle its belly.
                float radius;
                if (t < peak)
                {
                    var u = t / peak;
                    radius = ra + ((middle - ra) * u * (2 - u));
                }
                else
                {
                    var u = (t - peak) / (1 - peak);
                    radius = middle + ((rb - middle) * u * u);
                }

                var offset = p - (axis * t);
                var distanceSquared = offset.LengthSquared();
                if (distanceSquared >= (radius + 0.5f) * (radius + 0.5f))
                {
                    continue;
                }

                var distance = MathF.Sqrt(distanceSquared);
                var n = offset / MathF.Max(radius, 0.01f);
                var nz = MathF.Sqrt(MathF.Max(0.02f, 1 - n.LengthSquared()));
                Plot(x, y, depth + (nz * radius * flatten), new Vector3(n.X, n.Y, nz), Textured(color, surface, along, Vector2.Dot(p, side)), surface, region, MathF.Min(1, radius + 0.5f - distance));
            }
        }
    }

    /// <summary>A rounded mass; <paramref name="angle"/> turns it in radians.</summary>
    public void Blob(Vector2 centre, float rx, float ry, float angle, float depth, Color color, Surface surface, Region region, float bulge = 1)
    {
        var reach = MathF.Max(rx, ry) + 1;
        var (sin, cos) = MathF.SinCos(angle);
        var x0 = Math.Max(0, (int)(centre.X - reach));
        var x1 = Math.Min(Width - 1, (int)(centre.X + reach + 1));
        var y0 = Math.Max(0, (int)(centre.Y - reach));
        var y1 = Math.Min(Height - 1, (int)(centre.Y + reach + 1));
        var small = MathF.Min(rx, ry);

        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                var dx = x + 0.5f - centre.X;
                var dy = y + 0.5f - centre.Y;
                var u = ((dx * cos) + (dy * sin)) / rx;
                var v = ((dy * cos) - (dx * sin)) / ry;
                var d = (u * u) + (v * v);
                var edge = (1 - MathF.Sqrt(d)) * small;
                if (edge <= -0.5f)
                {
                    continue;
                }

                var nz = MathF.Sqrt(MathF.Max(0.02f, 1 - d));
                var normal = new Vector3((u * cos) - (v * sin), (u * sin) + (v * cos), nz);
                Plot(x, y, depth + (nz * small * bulge), normal, Textured(color, surface, v * ry, u * rx), surface, region, MathF.Min(1, edge + 0.5f));
            }
        }
    }

    /// <summary>A sheet such as cloth or a wing, gently rippled so it catches light unevenly.</summary>
    public void Sheet(ReadOnlySpan<Vector2> points, float depth, Color color, Surface surface, Region region, float folds = 0.5f)
    {
        if (!Bounds(points, out var x0, out var y0, out var x1, out var y1))
        {
            return;
        }

        var left = float.MaxValue;
        var right = float.MinValue;
        foreach (var p in points)
        {
            left = MathF.Min(left, p.X);
            right = MathF.Max(right, p.X);
        }

        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                if (!Inside(points, x + 0.5f, y + 0.5f))
                {
                    continue;
                }

                var u = (x - left) / MathF.Max(1, right - left);
                var nx = (MathF.Sin(u * MathF.PI * 5) * folds) + ((u - 0.5f) * 0.9f);
                var normal = Vector3.Normalize(new Vector3(nx, -0.15f, 0.85f));
                Plot(x, y, depth, normal, Textured(color, surface, y, x), surface, region, 1);
            }
        }
    }

    /// <summary>Repaints pixels already drawn in a region, keeping their shape: seams, sashes, markings.</summary>
    public void Paint(ReadOnlySpan<Vector2> points, Color color, Surface surface, Region region)
    {
        if (!Bounds(points, out var x0, out var y0, out var x1, out var y1))
        {
            return;
        }

        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                var i = (y * Width) + x;
                if (_cover[i] > 0 && _region[i] == region && Inside(points, x + 0.5f, y + 0.5f))
                {
                    _albedo[i] = Textured(color, surface, y, x);
                    _surface[i] = surface;
                }
            }
        }
    }

    private bool Bounds(ReadOnlySpan<Vector2> points, out int x0, out int y0, out int x1, out int y1)
    {
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        foreach (var p in points)
        {
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }

        x0 = Math.Max(0, (int)min.X);
        y0 = Math.Max(0, (int)min.Y);
        x1 = Math.Min(Width - 1, (int)max.X);
        y1 = Math.Min(Height - 1, (int)max.Y);
        return x0 <= x1 && y0 <= y1;
    }

    private static bool Inside(ReadOnlySpan<Vector2> points, float x, float y)
    {
        var inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            var a = points[i];
            var b = points[j];
            if (a.Y > y != b.Y > y && x < ((b.X - a.X) * (y - a.Y) / (b.Y - a.Y)) + a.X)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>Lights everything drawn since <see cref="Begin"/> into <see cref="Pixels"/>.</summary>
    public void Light(Color rim, Color? wash = null)
    {
        if (_maxY < _minY)
        {
            return;
        }

        // Melt neighbouring solids into one another so joints read as one body.
        var step = Math.Max(1, Width / 260);
        Blur(_normal, _smooth, step, 0);
        Blur(_smooth, _normal, 0, step);

        var key = Vector3.Normalize(new Vector3(-0.45f, -0.65f, 0.6f));
        var half = Vector3.Normalize(key + Vector3.UnitZ);
        var rimColor = rim.ToVector3();
        Parallel.For(_minY, _maxY + 1, y =>
        {
            for (var x = _minX; x <= _maxX; x++)
            {
                var i = (y * Width) + x;
                var cover = _cover[i];
                if (cover <= 0)
                {
                    continue;
                }

                var albedo = _albedo[i].ToVector3();
                var surface = _surface[i];
                var n = Vector3.Normalize(_normal[i]);
                Vector3 lit;
                if (surface == Surface.Glow)
                {
                    lit = albedo * 1.15f;
                }
                else
                {
                    var diffuse = MathF.Max(0, Vector3.Dot(n, key));

                    // Partly banded, for a painted rather than plastic look.
                    var banded = Smooth(0.12f, 0.3f, diffuse) * 0.5f + Smooth(0.55f, 0.75f, diffuse) * 0.5f;
                    diffuse = (diffuse * 0.55f) + (banded * 0.45f);
                    var sky = 0.5f - (n.Y * 0.5f);
                    var shadow = surface == Surface.Skin ? new Vector3(0.52f, 0.36f, 0.40f) : new Vector3(0.38f, 0.37f, 0.52f);
                    var light = (shadow * (0.75f + (sky * 0.45f))) + (new Vector3(1.0f, 0.95f, 0.86f) * diffuse * 0.82f);
                    lit = albedo * light;

                    var (strength, power) = surface switch
                    {
                        Surface.Metal => (0.75f, 24f),
                        Surface.Gold => (0.8f, 18f),
                        Surface.Leather => (0.3f, 16f),
                        Surface.Hair => (0.24f, 10f),
                        Surface.Skin => (0.13f, 14f),
                        Surface.Eye => (0.6f, 30f),
                        _ => (0.04f, 6f),
                    };
                    var glint = MathF.Pow(MathF.Max(0, Vector3.Dot(n, half)), power) * strength;
                    lit += surface == Surface.Gold ? new Vector3(glint, glint * 0.85f, glint * 0.4f) : new Vector3(glint);

                    var edge = 1 - n.Z;
                    lit += rimColor * (edge * edge * edge * MathF.Max(0, (n.X * 0.8f) - (n.Y * 0.4f) + 0.2f) * 0.9f);
                }

                var shade = Occlusion(x, y, i);
                lit *= shade;
                if (wash is { } w)
                {
                    lit = Vector3.Lerp(lit, w.ToVector3(), 0.65f);
                }

                // Premultiplied alpha.
                Pixels[i] = new Color(
                    Math.Clamp(lit.X, 0, 1) * cover,
                    Math.Clamp(lit.Y, 0, 1) * cover,
                    Math.Clamp(lit.Z, 0, 1) * cover,
                    cover);
            }
        });
    }

    // The torso and legs are one mass; other regions keep their creases.
    private static int Body(Region region) => region is Region.FrontLeg or Region.BackLeg ? (int)Region.Torso : (int)region;

    private void Blur(Vector3[] from, Vector3[] to, int dx, int dy) => Parallel.For(_minY, _maxY + 1, y =>
    {
        for (var x = _minX; x <= _maxX; x++)
        {
            var i = (y * Width) + x;
            var sum = from[i];
            if (_cover[i] > 0)
            {
                for (var k = -3; k <= 3; k++)
                {
                    var nx = x + (k * dx);
                    var ny = y + (k * dy);
                    if (k == 0 || nx < 0 || ny < 0 || nx >= Width || ny >= Height)
                    {
                        continue;
                    }

                    var other = (ny * Width) + nx;
                    if (_cover[other] > 0 && Body(_region[other]) == Body(_region[i]) && MathF.Abs(_depth[other] - _depth[i]) < 9)
                    {
                        sum += from[other] * (1 - (MathF.Abs(k) * 0.2f));
                    }
                }
            }

            to[i] = sum;
        }
    });

    private static float Smooth(float a, float b, float v)
    {
        var t = Math.Clamp((v - a) / (b - a), 0, 1);
        return t * t * (3 - (2 * t));
    }

    // Darkens silhouettes, creases and whatever lies just behind a nearer part.
    private float Occlusion(int x, int y, int i)
    {
        var shade = 1f;
        var depth = _depth[i];
        ReadOnlySpan<(int X, int Y)> near = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        foreach (var (dx, dy) in near)
        {
            var nx = x + dx;
            var ny = y + dy;
            if (nx < 0 || ny < 0 || nx >= Width || ny >= Height || _cover[(ny * Width) + nx] <= 0)
            {
                shade = MathF.Min(shade, 0.45f);
                continue;
            }

            var other = (ny * Width) + nx;
            if (_depth[other] - depth > 5 && _region[other] != _region[i])
            {
                shade = MathF.Min(shade, 0.4f);
            }
        }

        ReadOnlySpan<(int X, int Y)> far = [(4, 1), (-4, 1), (1, -5), (-2, -4)];
        foreach (var (dx, dy) in far)
        {
            var nx = x + dx;
            var ny = y + dy;
            if (nx >= 0 && ny >= 0 && nx < Width && ny < Height)
            {
                var other = (ny * Width) + nx;
                if (_cover[other] > 0 && _region[other] != _region[i] && _depth[other] - depth > 6)
                {
                    shade -= 0.07f;
                }
            }
        }

        return MathF.Max(0.35f, shade);
    }
}
