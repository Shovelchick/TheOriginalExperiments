// 261206_code
// 261206_documentation

namespace TheVampireAndHisDog.Rules;

/// <summary>The four ways the party can face on a dungeon map. North is up the map, towards its first row.</summary>
internal enum Facing
{
    /// <summary>Up the map.</summary>
    North,
    /// <summary>To the right of the map.</summary>
    East,
    /// <summary>Down the map.</summary>
    South,
    /// <summary>To the left of the map.</summary>
    West,
}

/// <summary>A step or turn the party can make in the dungeon.</summary>
internal enum DungeonMove
{
    /// <summary>One cell ahead.</summary>
    Forward,
    /// <summary>One cell behind, still facing the same way.</summary>
    Back,
    /// <summary>One cell to the left, still facing the same way.</summary>
    StrafeLeft,
    /// <summary>One cell to the right, still facing the same way.</summary>
    StrafeRight,
    /// <summary>A quarter turn to the left, on the spot.</summary>
    TurnLeft,
    /// <summary>A quarter turn to the right, on the spot.</summary>
    TurnRight,
}

/// <summary>Where the party starts on a floor.</summary>
/// <param name="X">The column, counted from 0 at the left.</param>
/// <param name="Y">The row, counted from 0 at the top.</param>
/// <param name="Facing">The way the party faces.</param>
internal sealed record DungeonStart(int X, int Y, Facing Facing);

/// <summary>Where the party stands on a floor and which way it faces.</summary>
/// <param name="X">The column.</param>
/// <param name="Y">The row.</param>
/// <param name="Facing">The way the party faces.</param>
internal readonly record struct DungeonPosition(int X, int Y, Facing Facing)
{
    /// <summary>The cell a number of steps ahead of the party and to its side, as the party sees it.</summary>
    /// <param name="ahead">Cells ahead; 0 is the party's own row.</param>
    /// <param name="right">Cells to the right; negative is to the left.</param>
    /// <returns>The cell's column and row on the map.</returns>
    public (int X, int Y) Relative(int ahead, int right) => Facing switch
    {
        Facing.North => (X + right, Y - ahead),
        Facing.East => (X + ahead, Y + right),
        Facing.South => (X - right, Y + ahead),
        _ => (X - ahead, Y - right),
    };

    /// <summary>Makes a move, if the floor allows it. A turn always works; a step into a wall leaves the party where it is.</summary>
    /// <param name="floor">The floor.</param>
    /// <param name="move">The move.</param>
    /// <returns>The new position, and whether a step was blocked by a wall or rock.</returns>
    public (DungeonPosition Position, bool Blocked) Apply(DungeonFloor floor, DungeonMove move)
    {
        if (move is DungeonMove.TurnLeft or DungeonMove.TurnRight)
        {
            int quarter = move == DungeonMove.TurnRight ? 1 : 3;
            return (this with { Facing = (Facing)(((int)Facing + quarter) % 4) }, false);
        }

        Facing direction = move switch
        {
            DungeonMove.Forward => Facing,
            DungeonMove.Back => (Facing)(((int)Facing + 2) % 4),
            DungeonMove.StrafeLeft => (Facing)(((int)Facing + 3) % 4),
            _ => (Facing)(((int)Facing + 1) % 4),
        };
        if (!floor.CanStep(X, Y, direction))
            return (this, true);

        (int x, int y) = (this with { Facing = direction }).Relative(1, 0);
        return (this with { X = x, Y = y }, false);
    }
}
