using GloomAndGlitter2.Entities;
using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Tests;

/// <summary>
/// Explores a level by simulating the real <see cref="PlayerMotor"/> with scripted inputs
/// from every reachable standing cell. This is an under-approximation of what a human can do,
/// so anything it reaches is genuinely reachable.
/// </summary>
internal static class Reachability
{
    public sealed record Result(HashSet<Point> Ground, HashSet<Point> Touched, bool ExitWest, bool ExitEast);

    public static Point CellOf(Vector2 feet) => new((int)MathF.Floor(feet.X / Level.Tile), (int)MathF.Floor((feet.Y - 1) / Level.Tile));

    public static Result Explore(Level level, Vector2 startFeet, bool doubleJump, bool dash, bool bomb, bool deathDrop = false)
    {
        level.TreatCrackedAsOpen = bomb;
        level.TreatBrittleAsOpen = deathDrop;
        level.BarrierActive = false;
        var ground = new HashSet<Point>();
        var touched = new HashSet<Point>();
        bool west = false, east = false;
        var queue = new Queue<Vector2>();
        var start = CellOf(startFeet);
        ground.Add(start);
        queue.Enqueue(startFeet);

        int[] holds = [0, 8, 40];
        int[] djFrames = doubleJump ? [-1, 10, 20, 30] : [-1];
        int[] dashFrames = dash ? [-1, 0, 10, 20] : [-1];
        const float dt = 1f / 60f;

        while (queue.Count > 0)
        {
            var feet = queue.Dequeue();
            var startCell = CellOf(feet);
            foreach (int dir in new[] { -1, 0, 1 })
            foreach (int hold in holds)
            foreach (int dj in djFrames)
            foreach (int dsh in dashFrames)
            foreach (bool drop in new[] { false, true })
            {
                if (drop && (dir != 0 || hold == 0 || dj >= 0 || dsh >= 0)) continue;
                if (hold == 0 && dj >= 0) continue;
                var m = new PlayerMotor { CanDoubleJump = doubleJump, CanDash = dash };
                m.PlaceFeet(feet);
                m.Step(default, dt, level); // settle onto the ground
                bool airborne = false;
                for (int f = 0; f < 160; f++)
                {
                    var input = new MotorInput
                    {
                        MoveX = dir,
                        JumpPressed = (f == 0 && hold > 0) || f == dj,
                        JumpHeld = f < hold || (dj >= 0 && f >= dj && f < dj + 40),
                        DashPressed = f == dsh,
                        Down = drop,
                    };
                    m.Step(input, dt, level);
                    if (m.TouchingSpikes) break;
                    var b = m.Bounds;
                    for (int ty = b.Top / Level.Tile; ty <= (b.Bottom - 1) / Level.Tile; ty++)
                        for (int tx = (int)MathF.Floor(b.Left / (float)Level.Tile); tx <= (int)MathF.Floor((b.Right - 1) / (float)Level.Tile); tx++)
                            touched.Add(new Point(tx, ty));
                    if (m.Pos.X + PlayerMotor.Width / 2 < 0) { west = true; break; }
                    if (m.Pos.X + PlayerMotor.Width / 2 > level.PixelWidth) { east = true; break; }
                    if (!m.OnGround) airborne = true;
                    if (m.OnGround)
                    {
                        var cell = CellOf(m.Feet);
                        if (ground.Add(cell)) queue.Enqueue(m.Feet);
                        if (airborne) break;
                        if (hold == 0 && dsh < 0 && cell != startCell) break;
                    }
                }
            }
        }
        level.TreatCrackedAsOpen = false;
        level.TreatBrittleAsOpen = false;
        return new Result(ground, touched, west, east);
    }
}
