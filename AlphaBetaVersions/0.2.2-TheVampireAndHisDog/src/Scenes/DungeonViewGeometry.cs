// 261207_code
// 261207_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>What a piece of the dungeon view shows.</summary>
internal enum DungeonFaceKind
{
    /// <summary>The darkness beyond the furthest cells drawn.</summary>
    Far,
    /// <summary>A band of ceiling across the view.</summary>
    Ceiling,
    /// <summary>A band of floor across the view.</summary>
    Floor,
    /// <summary>The face of a wall that looks straight at the party.</summary>
    Front,
    /// <summary>The side of a wall, running away from the party.</summary>
    Side,
    /// <summary>A door, of any kind, that looks straight at the party.</summary>
    Door,
    /// <summary>A door, of any kind, in a wall that runs away from the party.</summary>
    SideDoor,
    /// <summary>A message's board that looks straight at the party, on a wall ahead or on a signpost, painted with its text.</summary>
    SignBoard,
    /// <summary>A message's board on a wall that runs away from the party, painted with its text.</summary>
    SignBoardSide,
    /// <summary>The post of a signpost.</summary>
    Post,
    /// <summary>A torch on a wall that looks straight at the party, painted by <see cref="TorchArt"/> with clear corners.</summary>
    Torch,
    /// <summary>A torch on a wall that runs away from the party.</summary>
    TorchSide,
    /// <summary>The warm light of a torch on the wall round it, drawn by adding to what is there, behind the torch.</summary>
    Glow,
    /// <summary>The light of a torch on a wall that runs away from the party.</summary>
    GlowSide,
}

/// <summary>One four-cornered piece of the dungeon view, in screen pixels.</summary>
/// <param name="Kind">What it shows.</param>
/// <param name="Corners">Its corners in order round its edge.</param>
/// <param name="Fog">How far it has faded into the distance, from 0 (near) to 1 (as far as the view goes).</param>
/// <param name="StartU">The horizontal fraction of a face removed by the near clip plane.</param>
/// <param name="Sign">For a message's board, the cell whose message it shows.</param>
/// <param name="HeightCells">How tall the face is in cells, 1 for a whole wall; a board is shorter.</param>
/// <param name="Light">How brightly the torches light the face, from 0 to 1 (<see cref="DungeonFloor.LightAt"/>); for a torch or its glow, the cell it is in is in <paramref name="Sign"/>.</param>
/// <param name="Dark"><see langword="true"/> for a face in a Darkness cell: it is black except where torchlight reaches it.</param>
internal readonly record struct DungeonFace(
    DungeonFaceKind Kind, Vector2[] Corners, float Fog, float StartU = 0, (int X, int Y)? Sign = null, float HeightCells = 1, float Light = 0, bool Dark = false);

/// <summary>
/// Works out the first-person view of a dungeon floor: the walls, doors, floor and ceiling the party sees, as flat
/// pieces in perspective, listed from the furthest to the nearest so that drawing them in order hides what is behind.
/// The party stands near the back of its own cell: a cell <c>a</c> steps ahead runs from distance
/// <c>a - 1 + near</c> to <c>a + near</c>, and a cell at distance <c>near</c> fills the view's height.
/// </summary>
internal static class DungeonViewGeometry
{
    /// <summary>Nothing nearer than this distance is drawn, so the walls beside the party stay finite.</summary>
    private const float ClipDistance = 0.05f;

    /// <summary>A signpost nearer than this is not drawn, since it would be on top of the party.</summary>
    private const float PostClipDistance = 0.3f;

    /// <summary>Half the width of a torch's picture, in cells; the picture is twice as tall as wide.</summary>
    private const float TorchHalfWidth = 0.14f;

    /// <summary>The top and bottom of a torch's picture on a wall, in cells from the wall's middle, down being positive.</summary>
    private const float TorchTop = -0.42f, TorchBottom = 0.14f;

    /// <summary>How far along a wall a torch moves aside when the cell's sign is on the same wall, in cells.</summary>
    private const float TorchBesideSign = 0.4f;


    /// <summary>Lists the pieces of the view, furthest first.</summary>
    /// <param name="floor">The floor.</param>
    /// <param name="position">Where the party stands and faces.</param>
    /// <param name="view">The view's area on the screen.</param>
    /// <param name="depth">How many cells ahead are drawn.</param>
    /// <param name="near">The distance at which a cell fills the view's height; see the class summary.</param>
    /// <returns>The pieces, to be drawn in order.</returns>
    public static List<DungeonFace> Build(DungeonFloor floor, DungeonPosition position, Rectangle view, int depth, float near)
    {
        var faces = new List<DungeonFace>();
        Vector2 centre = view.Center.ToVector2();
        float focal = view.Height * near;
        Vector2 Project(float x, float y, float z) => centre + new Vector2(x, y) * (focal / z);
        float Fog(float z) => Math.Clamp((z - near) / depth, 0, 1);

        // The far darkness, then the floor and ceiling from the far end towards the party.
        float far = depth + near;
        faces.Add(Quad(DungeonFaceKind.Far, 1,
            new(view.Left, Project(0, -0.5f, far).Y), new(view.Right, Project(0, -0.5f, far).Y),
            new(view.Right, Project(0, 0.5f, far).Y), new(view.Left, Project(0, 0.5f, far).Y)));
        for (int ahead = depth; ahead >= 0; ahead--)
        {
            float back = ahead + near, front = Math.Max(ClipDistance, ahead - 1 + near);
            float fog = Fog((back + front) / 2);
            (int bandX, int bandY) = position.Relative(ahead, 0);
            float bandLight = floor.LightAt(bandX + 0.5f, bandY + 0.5f);
            float ceilingFar = Project(0, -0.5f, back).Y, ceilingNear = Project(0, -0.5f, front).Y;
            float floorFar = Project(0, 0.5f, back).Y, floorNear = Project(0, 0.5f, front).Y;
            faces.Add(Quad(DungeonFaceKind.Ceiling, fog, new(view.Left, ceilingNear), new(view.Right, ceilingNear),
                new(view.Right, ceilingFar), new(view.Left, ceilingFar), light: bandLight, dark: floor.IsDark(bandX, bandY)));
            faces.Add(Quad(DungeonFaceKind.Floor, fog, new(view.Left, floorFar), new(view.Right, floorFar),
                new(view.Right, floorNear), new(view.Left, floorNear), light: bandLight, dark: floor.IsDark(bandX, bandY)));
        }

        // Walls and doors stand on the edges between cells, far rows first. In a row the sides come first, the outer
        // ones before the inner, so the inner cover them; then the faces that look straight at the party.
        int reach = (int)MathF.Ceiling(view.Width / 2f / focal * far + 0.5f);
        Facing toLeft = Turned(position.Facing, 3), toRight = Turned(position.Facing, 1);
        for (int ahead = depth; ahead >= 0; ahead--)
        {
            float back = ahead + near, front = ahead - 1 + near;
            float sideNear = Math.Max(ClipDistance, front);
            for (int outward = reach; outward >= 0; outward--)
            {
                AddSide(-outward);
                AddSide(outward + 1);
            }

            if (front <= ClipDistance)
                continue;
            for (int right = -reach; right <= reach; right++)
            {
                (int x, int y) = position.Relative(ahead - 1, right);
                if (floor.CellAt(x, y) == DungeonCell.Rock || floor.EdgeToward(x, y, position.Facing) is var edge && edge == DungeonEdge.Open)
                    continue;

                faces.Add(Quad(edge == DungeonEdge.Wall ? DungeonFaceKind.Front : DungeonFaceKind.Door, Fog(front),
                    Project(right - 0.5f, -0.5f, front), Project(right + 0.5f, -0.5f, front),
                    Project(right + 0.5f, 0.5f, front), Project(right - 0.5f, 0.5f, front), light: WallLight(floor, x, y, position.Facing), dark: floor.IsDark(x, y)));
                if (edge == DungeonEdge.Wall && floor.MessageWall(x, y) == position.Facing)
                    AddBoard(DungeonFaceKind.SignBoard, floor, (x, y), Fog(front), (u, v) => Project(right + u, v, front));
                if (edge == DungeonEdge.Wall && floor.HasTorch(x, y, position.Facing))
                {
                    // A torch beside a sign on the same wall, not in front of it.
                    float shift = floor.MessageWall(x, y) == position.Facing ? TorchBesideSign : 0;
                    faces.Add(Quad(DungeonFaceKind.Glow, Fog(front), Project(right - 0.5f, -0.5f, front), Project(right + 0.5f, -0.5f, front),
                        Project(right + 0.5f, 0.5f, front), Project(right - 0.5f, 0.5f, front), 0, (x, y)));
                    AddTorch(DungeonFaceKind.Torch, (x, y), Fog(front), (u, v) => Project(right + shift + u, v, front));
                }
            }

            // A message in a cell with no wall stands on a signpost in the middle of the cell, facing the party.
            for (int right = -reach; right <= reach && front > ClipDistance; right++)
            {
                (int x, int y) = position.Relative(ahead - 1, right);
                float post = front - 0.5f;
                if (floor.CellAt(x, y) == DungeonCell.Rock || floor.MessageAt(x, y) is null || floor.MessageWall(x, y) is not null
                    || post < PostClipDistance)
                    continue;

                float fog = Fog(post);
                float boardBottom = DungeonSign.Of(floor.MessageAt(x, y)!).Bottom;
                faces.Add(Quad(DungeonFaceKind.Post, fog, Project(right - 0.04f, boardBottom, post), Project(right + 0.04f, boardBottom, post),
                    Project(right + 0.04f, 0.5f, post), Project(right - 0.04f, 0.5f, post)));
                AddBoard(DungeonFaceKind.SignBoard, floor, (x, y), fog, (u, v) => Project(right + u, v, post));
            }

            // The side between the cells at lateral boundary - 1 and boundary, seen from the party's own side of it.
            void AddSide(int boundary)
            {
                int nearer = boundary >= 1 ? boundary - 1 : boundary;
                (int x, int y) = position.Relative(ahead, nearer);
                if (floor.CellAt(x, y) == DungeonCell.Rock
                    || floor.EdgeToward(x, y, boundary >= 1 ? toRight : toLeft) is var edge && edge == DungeonEdge.Open)
                    return;

                float across = boundary - 0.5f;
                faces.Add(Quad(edge == DungeonEdge.Wall ? DungeonFaceKind.Side : DungeonFaceKind.SideDoor,
                    Fog((back + sideNear) / 2),
                    Project(across, -0.5f, sideNear), Project(across, -0.5f, back),
                    Project(across, 0.5f, back), Project(across, 0.5f, sideNear), sideNear - front, null, 1,
                    WallLight(floor, x, y, boundary >= 1 ? toRight : toLeft), floor.IsDark(x, y)));
                // A sign bolted to this wall, along the middle of the cell's length of it.
                float middle = front + 0.5f;
                if (edge == DungeonEdge.Wall && floor.MessageWall(x, y) == (boundary >= 1 ? toRight : toLeft)
                    && middle - DungeonSign.Of(floor.MessageAt(x, y)!).HalfWidth > ClipDistance)
                    AddBoard(DungeonFaceKind.SignBoardSide, floor, (x, y), Fog(middle),
                        (u, v) => Project(across, v, middle + (boundary >= 1 ? -u : u)));
                if (edge == DungeonEdge.Wall && floor.HasTorch(x, y, boundary >= 1 ? toRight : toLeft) && middle - TorchHalfWidth > ClipDistance)
                {
                    float shift = floor.MessageWall(x, y) == (boundary >= 1 ? toRight : toLeft) ? TorchBesideSign : 0;
                    faces.Add(Quad(DungeonFaceKind.GlowSide, Fog(middle), Project(across, -0.5f, sideNear), Project(across, -0.5f, back),
                        Project(across, 0.5f, back), Project(across, 0.5f, sideNear), sideNear - front, (x, y)));
                    AddTorch(DungeonFaceKind.TorchSide, (x, y), Fog(middle),
                        (u, v) => Project(across, v, middle + (boundary >= 1 ? -(u + shift) : u + shift)));
                }
            }

            // A torch, drawn in a plane like a board: u along the wall as it is read and v up and down it, from the wall's middle.
            void AddTorch(DungeonFaceKind kind, (int X, int Y) cell, float fog, Func<float, float, Vector2> at) =>
                faces.Add(Quad(kind, fog, at(-TorchHalfWidth, TorchTop), at(TorchHalfWidth, TorchTop),
                    at(TorchHalfWidth, TorchBottom), at(-TorchHalfWidth, TorchBottom), 0, cell, TorchBottom - TorchTop));

            // A message's board, drawn in a plane: u runs along it (left to right as it is read) and v up and down it,
            // both from the board's middle; its size comes from its text.
            void AddBoard(DungeonFaceKind kind, DungeonFloor source, (int X, int Y) cell, float fog, Func<float, float, Vector2> at)
            {
                DungeonSign sign = DungeonSign.Of(source.MessageAt(cell.X, cell.Y)!);
                faces.Add(Quad(kind, fog, at(-sign.HalfWidth, sign.Top), at(sign.HalfWidth, sign.Top),
                    at(sign.HalfWidth, sign.Bottom), at(-sign.HalfWidth, sign.Bottom), 0, cell, sign.Height));
            }
        }

        return faces;
    }

    private static Facing Turned(Facing facing, int quarters) => (Facing)(((int)facing + quarters) % 4);

    private static DungeonFace Quad(DungeonFaceKind kind, float fog, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float startU = 0,
        (int X, int Y)? sign = null, float heightCells = 1, float light = 0, bool dark = false) =>
        new(kind, [a, b, c, d], fog, startU, sign, heightCells, light, dark);

    // The light on the wall of a side of a cell, at the middle of that wall.
    private static float WallLight(DungeonFloor floor, int x, int y, Facing side)
    {
        (float dx, float dy) = side switch { Facing.North => (0f, -1f), Facing.East => (1f, 0f), Facing.South => (0f, 1f), _ => (-1f, 0f) };
        // A hair inside the cell, so a wall is lit from the cell it faces, not from the one behind it.
        return floor.LightAt(x + 0.5f + dx * 0.49f, y + 0.5f + dy * 0.49f);
    }
}
