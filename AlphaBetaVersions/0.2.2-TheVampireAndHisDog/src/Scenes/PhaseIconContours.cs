using Microsoft.Xna.Framework;

namespace TheVampireAndHisDog.Scenes;

/// <summary>Traces the ink edges that enclose loops in a phase icon.</summary>
internal static class PhaseIconContours
{
    /// <summary>Returns the inside edge of each closed ink loop, in pixels relative to the icon.</summary>
    public static Point[][] TraceLoops(Color[] pixels, int stride, Rectangle source)
    {
        Point[] directions = [new(1, 0), new(0, 1), new(-1, 0), new(0, -1)];
        var edges = new HashSet<(Point Start, int Direction)>();
        bool Ink(int x, int y) => x >= 0 && x < source.Width && y >= 0 && y < source.Height
            && pixels[(source.Y + y) * stride + source.X + x].A >= 128;

        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                if (!Ink(x, y))
                    continue;
                if (!Ink(x, y - 1)) edges.Add((new Point(x, y), 0));
                if (!Ink(x + 1, y)) edges.Add((new Point(x + 1, y), 1));
                if (!Ink(x, y + 1)) edges.Add((new Point(x + 1, y + 1), 2));
                if (!Ink(x - 1, y)) edges.Add((new Point(x, y + 1), 3));
            }
        }

        var loops = new List<Point[]>();
        // At diagonal contacts, follow the transparent region on the left of the edge.
        int[] turns = [3, 0, 1];
        while (edges.Count > 0)
        {
            var edge = edges.First();
            Point start = edge.Start;
            var path = new List<Point>();
            int signedArea = 0;
            while (edges.Remove(edge))
            {
                path.Add(edge.Start);
                Point next = edge.Start + directions[edge.Direction];
                signedArea += edge.Start.X * next.Y - next.X * edge.Start.Y;
                if (next == start)
                {
                    // Outer silhouettes wind the other way, even around an open stroke.
                    if (signedArea < 0)
                        loops.Add(path.ToArray());
                    break;
                }

                foreach (int turn in turns)
                {
                    var candidate = (next, (edge.Direction + turn) % directions.Length);
                    if (!edges.Contains(candidate))
                        continue;
                    edge = candidate;
                    break;
                }
            }
        }

        return loops.ToArray();
    }
}
