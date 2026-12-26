using Microsoft.Xna.Framework;
using RacingStreet2.Core;
using RacingStreet2.Render;

namespace RacingStreet2.World;

/// <summary>Window-grid styles understood by the facade shader.</summary>
public enum Style { Brick = 0, Limestone = 1, Glass = 2, Clapboard = 3, Concrete = 4, Granite = 5 }

/// <summary>Building pieces shared by ordinary buildings and landmarks.</summary>
public sealed class Architecture(MeshBuilder mesh, Kit kit)
{
    private static readonly float[] Bays = [2.6f, 3.0f, 1.6f, 2.2f, 3.4f, 2.4f];

    private Material FacadeFor(Style style) => style switch
    {
        Style.Brick => kit.FacadeBrick,
        Style.Limestone or Style.Granite => kit.FacadeStone,
        _ => kit.FacadeSmooth,
    };

    /// <summary>Returns the polygon wound so that the walls face outwards.</summary>
    public static Vector2[] Oriented(Vector2[] poly)
    {
        if (Maths.SignedArea(poly) > 0) Array.Reverse(poly);
        return poly;
    }

    public static Vector2[] Rectangle(Vector2 centre, float width, float depth, float yaw)
    {
        var x = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)) * width / 2;
        var z = new Vector2(-MathF.Sin(yaw), MathF.Cos(yaw)) * depth / 2;
        return Oriented([centre - x - z, centre + x - z, centre + x + z, centre - x + z]);
    }

    public static Vector2[] Circle(Vector2 centre, float radius, int sides) =>
        Oriented(Enumerable.Range(0, sides)
            .Select(i => centre + radius * new Vector2(MathF.Cos(MathHelper.TwoPi * i / sides), MathF.Sin(MathHelper.TwoPi * i / sides)))
            .ToArray());

    /// <summary>Walls with windows from <paramref name="y0"/> to <paramref name="y1"/>.</summary>
    public void Walls(Vector2[] poly, float y0, float y1, Style style, Color color, float seed, float groundBase)
    {
        var material = FacadeFor(style);
        var data = new Vector2((int)style, seed);
        float bay = Bays[(int)style];
        for (int i = 0; i < poly.Length; i++)
        {
            var a = poly[i];
            var b = poly[(i + 1) % poly.Length];
            float length = Vector2.Distance(a, b);
            if (length < 0.2f) continue;
            var dir = (b - a) / length;
            // Outward normal for this winding, matching the shader's cross(up, normal) tangent.
            var normal = new Vector3(-dir.Y, 0, dir.X);
            var tangent = Vector3.Cross(Vector3.Up, normal);
            bool forward = tangent.X * dir.X + tangent.Z * dir.Y > 0;
            if (!forward) (a, b) = (b, a);
            // Stretch to a whole number of bays so no window is cut at a corner.
            float u = length < bay * 0.8f ? 0.02f * bay : MathF.Max(1, MathF.Round(length / bay)) * bay;
            Vertex V(Vector2 p, float y, float uu, byte ao) => new()
            {
                Position = Maths.Flat(p, y), Normal = normal, Uv = new Vector2(uu, y - groundBase), Data = data,
                Color = new Color(color.R, color.G, color.B, ao),
            };
            mesh.Quad(material, V(a, y0, 0, 255), V(b, y0, u, 255), V(b, y1, u, 255), V(a, y1, 0, 255));
        }
    }

    /// <summary>A flat lid over a polygon.</summary>
    public void Cap(Material material, Vector2[] poly, float y, Color color)
    {
        var tris = Maths.Triangulate(poly);
        for (int i = 0; i + 2 < tris.Count; i += 3)
        {
            Vertex V(int k)
            {
                var p = poly[tris[k]];
                return new Vertex { Position = Maths.Flat(p, y), Normal = Vector3.Up, Uv = p * 0.3f, Color = color };
            }
            mesh.Triangle(material, V(i), V(i + 1), V(i + 2));
        }
    }

    /// <summary>A projecting band around the top of the walls: cornice or parapet.</summary>
    public void Band(Material material, Vector2[] poly, float y0, float y1, float project, Color color)
    {
        for (int i = 0; i < poly.Length; i++)
        {
            var a = poly[i];
            var b = poly[(i + 1) % poly.Length];
            if (Vector2.DistanceSquared(a, b) < 0.04f) continue;
            var dir = Vector2.Normalize(b - a);
            var n = new Vector2(-dir.Y, dir.X) * project;
            var oa = a + n - dir * project;
            var ob = b + n + dir * project;
            var normal = Vector3.Normalize(new Vector3(n.X, 0, n.Y));
            mesh.Face(material, Maths.Flat(oa, y0), Maths.Flat(ob, y0), Maths.Flat(ob, y1), Maths.Flat(oa, y1), color, normal);
            mesh.Face(material, Maths.Flat(a, y1), Maths.Flat(oa, y1), Maths.Flat(ob, y1), Maths.Flat(b, y1), color, Vector3.Up);
            mesh.Face(material, Maths.Flat(a, y0), Maths.Flat(oa, y0), Maths.Flat(ob, y0), Maths.Flat(b, y0), color, Vector3.Down);
        }
    }

    /// <summary>A complete flat-roofed block.</summary>
    public void Block(Vector2[] poly, float ground, float y0, float y1, Style style, Color color, float seed, bool cornice = true)
    {
        Walls(poly, y0, y1, style, color, seed, ground);
        Cap(kit.RoofFlat, poly, y1, Color.White);
        if (!cornice) return;
        var trim = style switch
        {
            Style.Glass => new Color(60, 66, 74),
            Style.Brick => new Color(196, 184, 164),
            _ => new Color(color.R, color.G, color.B),
        };
        Band(style == Style.Glass ? kit.Metal : kit.Marble, poly, y1 - 0.55f, y1 + 0.55f, style == Style.Glass ? 0.12f : 0.42f, trim);
    }

    /// <summary>A rectangular block given by centre and size.</summary>
    public void Tower(Vector2 centre, float width, float depth, float yaw, float ground, float y0, float y1, Style style, Color color, float seed = 0.3f) =>
        Block(Rectangle(centre, width, depth, yaw), ground, y0, y1, style, color, seed);

    /// <summary>A gabled roof over a rectangle, ridge along its width.</summary>
    public void Gable(Vector2 centre, float width, float depth, float yaw, float y, float rise, Color roof, Style style, Color wall)
    {
        var x = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)) * width / 2;
        var z = new Vector2(-MathF.Sin(yaw), MathF.Cos(yaw)) * depth / 2;
        var eave = z * 1.08f;
        var r0 = Maths.Flat(centre - x, y + rise);
        var r1 = Maths.Flat(centre + x, y + rise);
        foreach (float side in stackalloc[] { 1f, -1f })
        {
            var a = Maths.Flat(centre - x + eave * side, y - 0.1f);
            var b = Maths.Flat(centre + x + eave * side, y - 0.1f);
            var n = Vector3.Normalize(Vector3.Cross(b - a, r0 - a));
            if (n.Y < 0) n = -n;
            mesh.Face(kit.RoofShingle, a, b, r1, r0, roof, n);
        }
        var material = style == Style.Brick ? kit.Masonry : kit.Timber;
        foreach (float end in stackalloc[] { 1f, -1f })
        {
            var n = Vector3.Normalize(new Vector3(x.X, 0, x.Y)) * end;
            Vertex V(Vector3 p) => new() { Position = p, Normal = n, Uv = new Vector2(Vector3.Dot(p, Vector3.Cross(Vector3.Up, n)), p.Y) * 0.4f, Color = wall };
            mesh.Triangle(material, V(Maths.Flat(centre + x * end - z, y)), V(Maths.Flat(centre + x * end + z, y)), V(Maths.Flat(centre + x * end, y + rise)));
        }
    }

    /// <summary>A four-sided roof tapering to a smaller rectangle (hip, mansard or spire).</summary>
    public void Hip(Material material, Vector2 centre, float width, float depth, float yaw, float y, float rise, float topScale, Color color)
    {
        var lo = Rectangle(centre, width, depth, yaw);
        var hi = Rectangle(centre, width * topScale, depth * topScale, yaw);
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            var a = Maths.Flat(lo[i], y);
            var b = Maths.Flat(lo[j], y);
            var c = Maths.Flat(hi[j], y + rise);
            var d = Maths.Flat(hi[i], y + rise);
            var n = Vector3.Normalize(Vector3.Cross(b - a, d - a));
            var outward = (a + b) / 2 - Maths.Flat(centre, y);
            if (Vector3.Dot(n, outward) < 0) n = -n;
            mesh.Face(material, a, b, c, d, color, n);
        }
        if (topScale > 0.01f) Cap(material, hi, y + rise, color);
    }

    /// <summary>A row of round columns carrying a pediment, facing +z before rotation.</summary>
    public void Portico(Vector2 centre, float width, float depth, float yaw, float ground, float columnHeight, int columns, Color color)
    {
        var x = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
        var z = new Vector2(-MathF.Sin(yaw), MathF.Cos(yaw));
        for (int i = 0; i < columns; i++)
        {
            var p = centre + x * ((i / (columns - 1f) - 0.5f) * (width - 1.4f)) + z * (depth / 2 - 0.7f);
            mesh.Box(kit.Marble, Maths.Flat(p, ground + 0.4f), new Vector3(1.5f, 0.8f, 1.5f), yaw, color);
            mesh.Cylinder(kit.Marble, Maths.Flat(p, ground + 0.8f), Maths.Flat(p, ground + columnHeight), 0.56f, 0.46f, 12, color);
            mesh.Box(kit.Marble, Maths.Flat(p, ground + columnHeight + 0.2f), new Vector3(1.4f, 0.4f, 1.4f), yaw, color);
        }
        float top = ground + columnHeight + 0.4f;
        mesh.Box(kit.Marble, Maths.Flat(centre, top + 0.8f), new Vector3(width, 1.6f, depth), yaw, color);
        Gable(centre, depth, width, yaw + MathHelper.PiOver2, top + 1.6f, width * 0.17f, new Color(150, 150, 145), Style.Limestone, color);
        for (int step = 0; step < 4; step++)
            mesh.Box(kit.Marble, Maths.Flat(centre + z * (depth / 2 + 0.4f * step), ground + 0.45f - step * 0.15f), new Vector3(width + 1f, 0.18f, 0.6f), yaw, color);
    }

    /// <summary>Raised lettering built from a 5x7 font, centred on a point and facing a direction.</summary>
    public void Lettering(Material material, string text, Vector3 centre, Vector3 facing, float height, Color color)
    {
        float px = height / PixelFont.GlyphH;
        var right = Vector3.Normalize(Vector3.Cross(Vector3.Up, facing));
        float width = (text.Length * PixelFont.Advance - 1) * px;
        var origin = centre - right * width / 2 + Vector3.Up * height / 2 + facing * 0.08f;
        for (int c = 0; c < text.Length; c++)
        {
            var glyph = PixelFont.Get(text[c]);
            if (glyph == null) continue;
            for (int row = 0; row < PixelFont.GlyphH; row++)
                for (int col = 0; col < PixelFont.GlyphW; col++)
                {
                    if (glyph[row][col] != '#') continue;
                    var p = origin + right * ((c * PixelFont.Advance + col) * px) - Vector3.Up * (row * px);
                    mesh.Face(material, p - Vector3.Up * px, p + right * px - Vector3.Up * px, p + right * px, p, color, facing);
                }
        }
    }
}
