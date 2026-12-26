using Microsoft.Xna.Framework;

namespace RacingStreet.World;

/// <summary>Turns an OSM-derived polyline into a pseudo-3D track.</summary>
public static class TrackBuilder
{
    private const int SmoothRadius = 7;
    private const float CurveGain = 42f;
    private const float MaxCurve = 5.5f;

    private static readonly Color[] BuildingColors =
    {
        new(150, 70, 55), new(170, 95, 70), new(120, 100, 90), new(190, 170, 140),
        new(95, 105, 120), new(140, 130, 110), new(110, 60, 50), new(176, 150, 120),
    };

    public static Track Build(StageData d)
    {
        var pts = d.Points;
        if (pts.Length < 2) throw new InvalidDataException($"Stage '{d.Name}' has fewer than two points.");

        double lat0 = pts[0][0], lon0 = pts[0][1];
        double mLat = 110574.0, mLon = 111320.0 * Math.Cos(lat0 * Math.PI / 180.0);

        var xy = new Vector2[pts.Length];
        var cum = new float[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            xy[i] = new Vector2((float)((pts[i][1] - lon0) * mLon), (float)((pts[i][0] - lat0) * mLat));
            if (i > 0) cum[i] = cum[i - 1] + Vector2.Distance(xy[i], xy[i - 1]);
        }

        float total = cum[^1];
        int samples = (int)(total / Cfg.MetersPerSegment);
        if (samples < 60) throw new InvalidDataException($"Stage '{d.Name}' is too short ({total:F0} m).");

        // Resample at a fixed spacing so one segment == MetersPerSegment of real road.
        var route = new Vector2[samples];
        var street = new int[samples];
        var cls = new int[samples];
        var bridge = new bool[samples];
        int j = 0;
        for (int s = 0; s < samples; s++)
        {
            float dist = s * Cfg.MetersPerSegment;
            while (j < pts.Length - 2 && cum[j + 1] < dist) j++;
            float span = cum[j + 1] - cum[j];
            float t = span > 0.001f ? Math.Clamp((dist - cum[j]) / span, 0f, 1f) : 0f;
            route[s] = Vector2.Lerp(xy[j], xy[j + 1], t);
            var p = pts[j + (t > 0.5f ? 1 : 0)];
            street[s] = p.Length > 2 ? (int)p[2] : 0;
            cls[s] = p.Length > 3 ? (int)p[3] : 2;
            bridge[s] = p.Length > 4 && p[4] > 0.5;
        }

        // Heading change per segment, smoothed, becomes road curvature.
        var heading = new float[samples];
        for (int s = 0; s < samples - 1; s++)
        {
            var v = route[s + 1] - route[s];
            heading[s] = MathF.Atan2(v.X, v.Y);
        }
        heading[samples - 1] = heading[samples - 2];

        var delta = new float[samples];
        for (int s = 1; s < samples; s++) delta[s] = Wrap(heading[s] - heading[s - 1]);

        var prefix = new float[samples + 1];
        for (int s = 0; s < samples; s++) prefix[s + 1] = prefix[s] + delta[s];

        int count = samples + Cfg.PadSegments;
        var segs = new Segment[count];
        var rng = new Random(Hash(d.Name));
        float hill = (float)d.Hilliness;
        for (int i = 0; i < count; i++)
        {
            float curve = 0f;
            if (i < samples)
            {
                int a = Math.Max(0, i - SmoothRadius), b = Math.Min(samples, i + SmoothRadius + 1);
                float avg = (prefix[b] - prefix[a]) / (b - a);
                curve = Math.Clamp(avg * CurveGain, -MaxCurve, MaxCurve);
            }
            float ease = Math.Clamp(i / 40f, 0f, 1f) * Math.Clamp((samples + 20 - i) / 40f, 0f, 1f);
            float y = hill * ease * (MathF.Sin(i * 0.017f) * 1500f + MathF.Sin(i * 0.043f + 1.3f) * 900f + MathF.Sin(i * 0.008f + 0.6f) * 2500f);
            int si = Math.Min(i, samples - 1);
            segs[i] = new Segment
            {
                Index = i,
                Y = y,
                Curve = curve,
                Street = street[si],
                Class = cls[si],
                Bridge = i < samples && bridge[si],
            };
        }

        var palette = Palette.Get(d.Theme);
        var track = new Track
        {
            Name = d.Name,
            Description = d.Description,
            Palette = palette,
            Synthetic = d.Synthetic,
            Segments = segs,
            Streets = d.Streets.ToArray(),
            FinishIndex = samples,
            LengthMeters = total,
            Route = route,
            Seed = Hash(d.Name),
        };

        // Checkpoints: evenly spaced, always one at the finish line.
        var cps = new List<int>();
        for (int c = Cfg.CheckpointSpacing; c < samples - Cfg.CheckpointSpacing / 2; c += Cfg.CheckpointSpacing) cps.Add(c);
        cps.Add(samples);
        track.Checkpoints = cps.ToArray();
        track.CheckpointBonus = Cfg.CheckpointSpacing / 24f;
        track.StartTime = track.CheckpointBonus * 1.4f;

        PlaceProps(track, rng, palette, samples);
        return track;
    }

    private static void PlaceProps(Track track, Random rng, Palette pal, int samples)
    {
        var segs = track.Segments;
        int prevStreet = -1;
        for (int i = 0; i < segs.Length; i++)
        {
            var seg = segs[i];
            bool live = i < samples;

            if (live && seg.Street != prevStreet)
            {
                string name = track.StreetName(seg.Street);
                if (i > 8 && name.Length > 0)
                {
                    seg.Add(new Prop { Kind = PropKind.StreetSign, Offset = 1.32f, Width = 1500f, Height = 1100f, Text = name.ToUpperInvariant(), Color = new Color(22, 110, 70) });
                }
                prevStreet = seg.Street;
            }

            if (i == samples)
                seg.Add(new Prop { Kind = PropKind.Gantry, Offset = 0f, Width = 2 * Cfg.RoadWidth * 1.2f, Height = 2400f, Text = "FINISH", Color = new Color(240, 240, 240) });
            else if (live && Array.IndexOf(track.Checkpoints, i) >= 0)
                seg.Add(new Prop { Kind = PropKind.Gantry, Offset = 0f, Width = 2 * Cfg.RoadWidth * 1.2f, Height = 2400f, Text = "CHECKPOINT", Color = new Color(250, 200, 40) });

            if (!live)
            {
                if (i % 7 == 0) AddTree(seg, rng, rng.Next(2) == 0 ? -1 : 1);
                continue;
            }

            if (seg.Bridge)
            {
                if (i % 2 == 0)
                {
                    seg.Add(new Prop { Kind = PropKind.Rail, Offset = -1.06f, Width = 160f, Height = 380f, Color = new Color(150, 150, 160) });
                    seg.Add(new Prop { Kind = PropKind.Rail, Offset = 1.06f, Width = 160f, Height = 380f, Color = new Color(150, 150, 160) });
                }
                continue;
            }

            if (seg.Class >= 4)
            {
                // Interstate: sound walls and sparse trees.
                if (i % 4 == 0)
                {
                    seg.Add(new Prop { Kind = PropKind.Barrier, Offset = -1.18f, Width = 500f, Height = 900f, Color = new Color(140, 140, 146) });
                    seg.Add(new Prop { Kind = PropKind.Barrier, Offset = 1.18f, Width = 500f, Height = 900f, Color = new Color(140, 140, 146) });
                }
                if (i % 11 == 0) AddTree(seg, rng, rng.Next(2) == 0 ? -1 : 1);
                continue;
            }

            if (i % 6 == 0)
            {
                AddBuilding(seg, rng, -1, track.Seed);
                AddBuilding(seg, rng, 1, track.Seed);
            }
            else if (i % 6 == 3 && rng.NextDouble() < 0.6)
            {
                AddTree(seg, rng, rng.Next(2) == 0 ? -1 : 1);
            }
            if (i % 12 == 5)
            {
                seg.Add(new Prop { Kind = PropKind.LampPost, Offset = -1.14f, Width = 120f, Height = 1900f, Color = new Color(70, 72, 78) });
                seg.Add(new Prop { Kind = PropKind.LampPost, Offset = 1.14f, Width = 120f, Height = 1900f, Color = new Color(70, 72, 78) });
            }
        }
    }

    private static void AddBuilding(Segment seg, Random rng, int side, int seed)
    {
        if (rng.NextDouble() < 0.12) return; // occasional gap (parking lot, park)
        float w = 900f + (float)rng.NextDouble() * 1100f;
        float gap = 0.14f + (float)rng.NextDouble() * 0.5f;
        float center = 1.15f + gap + w / Cfg.RoadWidth * 0.5f;
        seg.Add(new Prop
        {
            Kind = PropKind.Building,
            Offset = side * center,
            Width = w,
            Height = 2600f + (float)rng.NextDouble() * 6200f,
            Color = BuildingColors[rng.Next(BuildingColors.Length)],
            Seed = rng.Next() ^ seed,
        });
    }

    private static void AddTree(Segment seg, Random rng, int side)
    {
        seg.Add(new Prop
        {
            Kind = PropKind.Tree,
            Offset = side * (1.22f + (float)rng.NextDouble() * 0.25f),
            Width = 520f + (float)rng.NextDouble() * 240f,
            Height = 1500f + (float)rng.NextDouble() * 700f,
            Color = new Color(40 + rng.Next(30), 100 + rng.Next(50), 50 + rng.Next(25)),
            Seed = rng.Next(),
        });
    }

    private static float Wrap(float a)
    {
        while (a > MathF.PI) a -= MathF.Tau;
        while (a < -MathF.PI) a += MathF.Tau;
        return a;
    }

    public static int Hash(string s)
    {
        unchecked
        {
            int h = 17;
            foreach (char c in s) h = h * 31 + c;
            return h;
        }
    }
}
