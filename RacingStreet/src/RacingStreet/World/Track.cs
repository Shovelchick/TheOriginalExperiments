using Microsoft.Xna.Framework;

namespace RacingStreet.World;

public enum PropKind { Building, Tree, LampPost, StreetSign, Rail, Gantry, Barrier }

/// <summary>A roadside object attached to a segment. Offset is in road units (road edge = +-1).</summary>
public sealed class Prop
{
    public PropKind Kind;
    public float Offset;
    /// <summary>World units.</summary>
    public float Width, Height;
    public Color Color;
    public int Seed;
    public string? Text;

    public bool IsSolid => Kind is PropKind.Building or PropKind.Tree or PropKind.LampPost or PropKind.StreetSign or PropKind.Barrier;
}

public sealed class Segment
{
    public int Index;
    /// <summary>World height at the start of the segment.</summary>
    public float Y;
    public float Curve;
    public int Street;
    public int Class;
    public bool Bridge;
    public List<Prop>? Props;

    public void Add(Prop p) => (Props ??= new List<Prop>(4)).Add(p);
}

/// <summary>A fully built stage: road segments, scenery, checkpoints and map geometry.</summary>
public sealed class Track
{
    public string Name = "";
    public string Description = "";
    public Palette Palette = Palette.All[0];
    public bool Synthetic;
    public Segment[] Segments = Array.Empty<Segment>();
    public string[] Streets = Array.Empty<string>();
    public int[] Checkpoints = Array.Empty<int>();
    /// <summary>Segment index of the finish line.</summary>
    public int FinishIndex;
    public float LengthMeters;
    /// <summary>Route position (local meters) per driven segment, for the minimap.</summary>
    public Vector2[] Route = Array.Empty<Vector2>();
    public float StartTime;
    public float CheckpointBonus;
    public int Seed;

    public int Count => Segments.Length;

    public Segment SegmentAt(float z)
    {
        int i = (int)(z / Cfg.SegLen);
        return Segments[Math.Clamp(i, 0, Segments.Length - 1)];
    }

    public float HeightAt(float z)
    {
        int i = Math.Clamp((int)(z / Cfg.SegLen), 0, Segments.Length - 2);
        float t = z / Cfg.SegLen - i;
        return MathHelper.Lerp(Segments[i].Y, Segments[i + 1].Y, Math.Clamp(t, 0f, 1f));
    }

    public string StreetName(int streetIndex) =>
        streetIndex >= 0 && streetIndex < Streets.Length ? Streets[streetIndex] : "";
}
