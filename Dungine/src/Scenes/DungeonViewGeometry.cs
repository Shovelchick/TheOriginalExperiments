// 261207_code
// 261207_documentation

using Dungine.Rules;
using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>What a piece of the dungeon view shows.</summary>
internal enum DungeonFaceKind
{
    /// <summary>The darkness beyond the furthest cells drawn.</summary>
    Far,
    /// <summary>The ceiling of one cell.</summary>
    Ceiling,
    /// <summary>The floor of one cell.</summary>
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
    private const float TorchBesideSign = 0.5f - TorchHalfWidth;

    /// <summary>How far out from a side wall the middle of its torch stands, in cells.</summary>
    private const float SideTorchOut = 0.07f;

    /// <summary>
    /// How much of a side wall's torch is turned toward the party: the sine and cosine of the angle its picture makes with the
    /// wall. Flat on the wall it would be seen edge on, as a thin stick.
    /// </summary>
    private const float SideTorchSine = 0.866f, SideTorchCosine = 0.5f;

    /// <summary>The gap left between a sign and a torch on the same wall, and between the sign and the wall's far end.</summary>
    private const float SignGap = 0.02f;

    /// <summary>
    /// Where a sign goes on a wall: how far along it from the middle its centre is, and how much it is shrunk. A sign sharing
    /// its wall with a torch moves, and if it must shrinks, so the torch is beside it and not in front of its words.
    /// </summary>
    /// <param name="sign">The sign.</param>
    /// <param name="besideTorch">Whether the wall also has a torch.</param>
    /// <returns>The centre, to the left as read being negative, and the scale of the sign's width and height.</returns>
    internal static (float Centre, float Scale) SignPlace(DungeonSign sign, bool besideTorch)
    {
        if (!besideTorch)
            return (0, 1);

        const float left = -0.5f + SignGap, right = TorchBesideSign - TorchHalfWidth - SignGap;
        float scale = Math.Min(1, (right - left) / (2 * sign.HalfWidth));
        return (Math.Min(0, right - scale * sign.HalfWidth), scale);
    }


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

        // The far darkness, then the floor and ceiling of each cell from the far end towards the party.
        float far = depth + near;
        int reach = (int)MathF.Ceiling(view.Width / 2f / focal * far + 0.5f);
        faces.Add(Quad(DungeonFaceKind.Far, 1,
            new(view.Left, Project(0, -0.5f, far).Y), new(view.Right, Project(0, -0.5f, far).Y),
            new(view.Right, Project(0, 0.5f, far).Y), new(view.Left, Project(0, 0.5f, far).Y)));
        for (int ahead = depth; ahead >= 0; ahead--)
        {
            float back = ahead + near, front = Math.Max(ClipDistance, ahead - 1 + near);
            float fog = Fog((back + front) / 2);
            for (int right = -reach; right <= reach; right++)
            {
                float left = right - 0.5f, across = right + 0.5f;
                // A cell wholly off to one side of the view is left out.
                if (Project(left, 0, back).X > view.Right || Project(across, 0, back).X < view.Left)
                    continue;

                (int x, int y) = position.Relative(ahead, right);
                float light = floor.LightAt(x + 0.5f, y + 0.5f);
                bool dark = floor.IsDark(x, y);
                faces.Add(Quad(DungeonFaceKind.Ceiling, fog, Project(left, -0.5f, front), Project(across, -0.5f, front),
                    Project(across, -0.5f, back), Project(left, -0.5f, back), light: light, dark: dark));
                faces.Add(Quad(DungeonFaceKind.Floor, fog, Project(left, 0.5f, back), Project(across, 0.5f, back),
                    Project(across, 0.5f, front), Project(left, 0.5f, front), light: light, dark: dark));
            }
        }

        // Walls and doors stand on the edges between cells, far rows first. In a row the sides come first, the outer
        // ones before the inner, so the inner cover them; then the faces that look straight at the party.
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

                DungeonFace wall = Quad(DungeonFaceKind.Front, Fog(front),
                    Project(right - 0.5f, -0.5f, front), Project(right + 0.5f, -0.5f, front),
                    Project(right + 0.5f, 0.5f, front), Project(right - 0.5f, 0.5f, front), light: WallLight(floor, x, y, position.Facing), dark: floor.IsDark(x, y));
                faces.Add(wall);
                // A door stands in the wall: its doorway is drawn over the stone.
                if (edge != DungeonEdge.Wall)
                    faces.Add(wall with { Kind = DungeonFaceKind.Door });
                if (edge == DungeonEdge.Wall && floor.MessageWall(x, y) == position.Facing)
                    AddBoard(DungeonFaceKind.SignBoard, floor, (x, y), Fog(front), (u, v) => Project(right + u, v, front),
                        floor.HasTorch(x, y, position.Facing));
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
                bool dark = floor.IsDark(x, y);
                faces.Add(Quad(DungeonFaceKind.Post, fog, Project(right - 0.04f, boardBottom, post), Project(right + 0.04f, boardBottom, post),
                    Project(right + 0.04f, 0.5f, post), Project(right - 0.04f, 0.5f, post),
                    light: dark ? floor.LightAt(x + 0.5f, y + 0.5f) : 0, dark: dark));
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
                Facing wallSide = boundary >= 1 ? toRight : toLeft;
                DungeonFace wall = Quad(DungeonFaceKind.Side, Fog((back + sideNear) / 2),
                    Project(across, -0.5f, sideNear), Project(across, -0.5f, back),
                    Project(across, 0.5f, back), Project(across, 0.5f, sideNear), sideNear - front, null, 1,
                    WallLight(floor, x, y, wallSide), floor.IsDark(x, y));
                faces.Add(wall);
                if (edge != DungeonEdge.Wall)
                    faces.Add(wall with { Kind = DungeonFaceKind.SideDoor });
                // A sign bolted to this wall, along the middle of the cell's length of it. Along a wall as it is read, the
                // right-hand end is the nearer one on the party's right and the further one on its left. A torch sharing the
                // wall takes the further end: turned toward the party, one at the nearer end would stand in front of the sign.
                float middle = front + 0.5f;
                float towardParty = boundary >= 1 ? 1 : -1;
                bool torch = floor.HasTorch(x, y, wallSide);
                if (edge == DungeonEdge.Wall && floor.MessageWall(x, y) == wallSide)
                {
                    DungeonSign sign = DungeonSign.Of(floor.MessageAt(x, y)!);
                    (float centre, float scale) = SignPlace(sign, torch);
                    if (middle + centre - scale * sign.HalfWidth > ClipDistance)
                        AddBoard(DungeonFaceKind.SignBoardSide, floor, (x, y), Fog(middle),
                            (u, v) => Project(across, v, middle - towardParty * u), torch, -towardParty);
                }

                float torchDepth = middle + (floor.MessageWall(x, y) == wallSide ? TorchBesideSign : 0);
                if (edge == DungeonEdge.Wall && torch && torchDepth - TorchHalfWidth * SideTorchCosine > ClipDistance)
                {
                    faces.Add(Quad(DungeonFaceKind.GlowSide, Fog(middle), Project(across, -0.5f, sideNear), Project(across, -0.5f, back),
                        Project(across, 0.5f, back), Project(across, 0.5f, sideNear), sideNear - front, (x, y)));
                    AddTorch(DungeonFaceKind.TorchSide, (x, y), Fog(middle),
                        (u, v) => Project(across - towardParty * SideTorchOut + u * SideTorchSine, v, torchDepth - towardParty * u * SideTorchCosine));
                }
            }

            // A torch, drawn in a plane like a board: u along the wall as it is read and v up and down it, from the wall's middle.
            void AddTorch(DungeonFaceKind kind, (int X, int Y) cell, float fog, Func<float, float, Vector2> at) =>
                faces.Add(Quad(kind, fog, at(-TorchHalfWidth, TorchTop), at(TorchHalfWidth, TorchTop),
                    at(TorchHalfWidth, TorchBottom), at(-TorchHalfWidth, TorchBottom), 0, cell, TorchBottom - TorchTop));

            // A message's board, drawn in a plane: u runs along it (left to right as it is read) and v up and down it,
            // both from the board's middle; its size comes from its text, and from whether a torch shares its wall. mirror is -1
            // when that torch is at the left end as read.
            void AddBoard(DungeonFaceKind kind, DungeonFloor source, (int X, int Y) cell, float fog, Func<float, float, Vector2> at,
                bool besideTorch = false, float mirror = 1)
            {
                DungeonSign sign = DungeonSign.Of(source.MessageAt(cell.X, cell.Y)!);
                (float centre, float scale) = SignPlace(sign, besideTorch);
                centre *= mirror;
                float half = scale * sign.HalfWidth, bottom = sign.Top + scale * sign.Height;
                // In Darkness a sign shows only by the light where it stands: on its wall, or in the middle of its cell.
                bool dark = source.IsDark(cell.X, cell.Y);
                float light = !dark ? 0
                    : source.MessageWall(cell.X, cell.Y) is { } wall ? WallLight(source, cell.X, cell.Y, wall)
                    : source.LightAt(cell.X + 0.5f, cell.Y + 0.5f);
                faces.Add(Quad(kind, fog, at(centre - half, sign.Top), at(centre + half, sign.Top),
                    at(centre + half, bottom), at(centre - half, bottom), 0, cell, scale * sign.Height, light, dark));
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
