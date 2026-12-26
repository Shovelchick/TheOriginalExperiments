// 261207_code
// 261207_documentation

using Dungine.Data;
using Dungine.Rules;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the dungeon crawler's data, its movement on a floor and the shape of its first-person view.</summary>
public class DungeonTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    // A corridor one cell wide and three long, running north from (0, 2) to (0, 0), walled on both sides and at the far end.
    private static readonly DungeonFloor Corridor = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
        ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+#+"]).Validate("test.json");

    /// <summary>The shipped settings load and are valid, and every file they name exists.</summary>
    [Fact]
    public void ShippedDungeonLoads()
    {
        using var data = new GameData(AppData);
        DungeonSettings settings = data.Load<DungeonSettings>("DungeonCrawler/UI/DungeonCrawlerUI.json").Validate("DungeonCrawler/UI/DungeonCrawlerUI.json");
        Assert.True(File.Exists(Path.Combine(AppData, settings.Font)));
        Assert.True(File.Exists(Path.Combine(AppData, settings.View.StoneTexture)));
        Assert.All(settings.Party.Members, member =>
        {
            Assert.True(File.Exists(Path.Combine(AppData, member.Portrait)));
            Assert.False(string.IsNullOrWhiteSpace(data.Load<CharacterData>(member.Character).Name));
        });
        Assert.Contains(settings.Question, data.Load<DialogSettings>("Game/Dialog.json").Dialogs.Keys);
        Assert.Equal(DialogAction.ReturnToTitle, data.Load<DialogSettings>("Game/Dialog.json").Dialogs[settings.Question].OnConfirm);
    }

    /// <summary>The panels and buttons sit inside the design area and do not overlap one another.</summary>
    [Fact]
    public void ScreenPartsFitTheDesignAreaWithoutOverlapping()
    {
        using var data = new GameData(AppData);
        DungeonSettings settings = data.Load<DungeonSettings>("DungeonCrawler/UI/DungeonCrawlerUI.json");
        var design = new Rectangle(0, 0, settings.DesignWidth, settings.DesignHeight);
        DungeonPartySettings party = settings.Party;
        var partyArea = new Rectangle(party.X, party.Y, party.Width,
            party.Members.Length * party.MemberHeight + (party.Members.Length - 1) * party.Gap);
        Rectangle[] parts = [settings.View.Bounds, settings.Log.Bounds, partyArea, settings.Compass.Bounds, settings.DebugMap.Bounds];

        Assert.All(parts, part => Assert.True(design.Contains(part), $"{part} is outside the design area"));
        for (int i = 0; i < parts.Length; i++)
            for (int j = i + 1; j < parts.Length; j++)
                Assert.False(parts[i].Intersects(parts[j]), $"{parts[i]} overlaps {parts[j]}");
    }

    /// <summary>A blank floor fits inside the debug map's area, and the party's marker and facing mark sit on its cell.</summary>
    [Fact]
    public void DebugMapFitsItsAreaAndMarksThePartyAndItsFacing()
    {
        using var data = new GameData(AppData);
        DungeonSettings settings = data.Load<DungeonSettings>("DungeonCrawler/UI/DungeonCrawlerUI.json");
        DungeonFloor floor = FloorLibrary.Blank(1, "Level 1", settings.BlankFloor.Width, settings.BlankFloor.Height).Validate("blank");

        (Point origin, int cell) = DungeonLayout.MapCells(settings.DebugMap, floor.Width, floor.Height);
        var drawn = new Rectangle(origin.X, origin.Y, cell * floor.Width, cell * floor.Height);
        Assert.True(cell > 1);
        Assert.True(settings.DebugMap.Bounds.Contains(drawn));

        var position = new DungeonPosition(3, 2, Facing.East);
        var cellArea = new Rectangle(origin.X + 3 * cell, origin.Y + 2 * cell, cell, cell);
        Assert.True(cellArea.Contains(DungeonLayout.PartyMarker(origin, cell, 3, 2)));
        Rectangle mark = DungeonLayout.FacingMark(origin, cell, position);
        Assert.True(mark.Center.X >= cellArea.Right - 1 && mark.Center.X <= cellArea.Right + 1);
        Assert.InRange(mark.Center.Y, cellArea.Center.Y - 1, cellArea.Center.Y + 1);
        Assert.True(DungeonLayout.FacingMark(origin, cell, position with { Facing = Facing.North }).Center.Y <= cellArea.Top + 1);
    }

    /// <summary>The party steps along open floor, is stopped by walls, and turns on the spot.</summary>
    [Fact]
    public void PartyStepsTurnsAndBumps()
    {
        var position = new DungeonPosition(0, 2, Facing.North);

        (position, bool blocked) = position.Apply(Corridor, DungeonMove.Forward);
        Assert.Equal((new DungeonPosition(0, 1, Facing.North), false), (position, blocked));
        (position, blocked) = position.Apply(Corridor, DungeonMove.StrafeLeft);
        Assert.Equal((new DungeonPosition(0, 1, Facing.North), true), (position, blocked));
        (position, _) = position.Apply(Corridor, DungeonMove.TurnRight);
        Assert.Equal(Facing.East, position.Facing);
        (position, blocked) = position.Apply(Corridor, DungeonMove.StrafeLeft);
        Assert.Equal((new DungeonPosition(0, 0, Facing.East), false), (position, blocked));
        (position, _) = position.Apply(Corridor, DungeonMove.TurnLeft);
        (position, _) = position.Apply(Corridor, DungeonMove.TurnLeft);
        Assert.Equal(Facing.West, position.Facing);
        (position, blocked) = position.Apply(Corridor, DungeonMove.Back);
        Assert.True(blocked);
        Assert.Equal((2, 1), new DungeonPosition(1, 1, Facing.West).Relative(-1, 0));
        Assert.True(Corridor.CellAt(-1, 0) == DungeonCell.Rock && Corridor.CellAt(1, 99) == DungeonCell.Rock);
    }

    /// <summary>
    /// In the corridor, the view shows the far wall straight ahead, centred and smaller with distance, the walls on
    /// both sides, and floor below and ceiling above; the pieces come furthest first.
    /// </summary>
    [Fact]
    public void CorridorViewShowsTheEndWallAndBothSides()
    {
        var view = new Rectangle(0, 0, 800, 500);
        List<DungeonFace> faces = DungeonViewGeometry.Build(Corridor, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f);

        // Straight ahead, the nearest wall face is the end of the corridor.
        DungeonFace end = CentredFronts(faces, view).MaxBy(face => face.Corners[3].Y - face.Corners[0].Y);
        // The end wall is three cells ahead: its face is at distance 2.6, so it is 0.6 / 2.6 of the view's height.
        Assert.Equal(500 * 0.6f / 2.6f, end.Corners[3].Y - end.Corners[0].Y, 2);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Side && face.Corners[0].X < view.Center.X);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Side && face.Corners[0].X > view.Center.X);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Floor && face.Corners[0].Y > view.Center.Y);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Ceiling && face.Corners[0].Y < view.Center.Y);
        Assert.Equal(DungeonFaceKind.Far, faces[0].Kind);
        Assert.All(faces, face => Assert.InRange(face.Fog, 0f, 1f));
        Assert.True(faces.IndexOf(end) < faces.FindLastIndex(face => face.Kind == DungeonFaceKind.Side),
            "the nearest walls are drawn after the far one");
    }

    /// <summary>A wall right in front of the party fills the view's height.</summary>
    [Fact]
    public void AWallAheadFillsTheView()
    {
        var view = new Rectangle(0, 0, 800, 500);
        List<DungeonFace> faces = DungeonViewGeometry.Build(Corridor, new DungeonPosition(0, 0, Facing.North), view, 4, 0.6f);
        DungeonFace wall = CentredFronts(faces, view).MaxBy(face => face.Corners[3].Y - face.Corners[0].Y);

        Assert.Equal(0, wall.Corners[0].Y, 2);
        Assert.Equal(500, wall.Corners[3].Y, 2);
    }

    /// <summary>The wall faces straight ahead of the party, in the middle of the view.</summary>
    private static IEnumerable<DungeonFace> CentredFronts(List<DungeonFace> faces, Rectangle view) =>
        faces.Where(face => face.Kind == DungeonFaceKind.Front
            && Math.Abs((face.Corners[0].X + face.Corners[1].X) / 2 - view.Center.X) < 0.5f);

    /// <summary>A door in the corridor's far end is drawn as a doorway over its wall, and a door beside the party as a side door.</summary>
    [Fact]
    public void DoorsAreDrawnAsDoors()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor doors = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(0, 1, Facing.North), 1, 2,
            ["+d+", "# #", "+ +", "# d", "+#+"]).Validate("test.json");
        List<DungeonFace> faces = DungeonViewGeometry.Build(doors, new DungeonPosition(0, 1, Facing.North), view, 4, 0.6f);

        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Door);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.SideDoor && face.Corners[0].X > view.Center.X);
        // Each doorway is drawn straight after the stone it stands in, covering the same ground.
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i].Kind is not (DungeonFaceKind.Door or DungeonFaceKind.SideDoor))
                continue;

            Assert.Equal(faces[i].Kind == DungeonFaceKind.Door ? DungeonFaceKind.Front : DungeonFaceKind.Side, faces[i - 1].Kind);
            Assert.Equal(faces[i - 1].Corners, faces[i].Corners);
        }
    }

    /// <summary>On a side wall a torch is turned toward the party, and one sharing the wall with a sign stands clear of it.</summary>
    [Theory]
    [InlineData("East", 1)]
    [InlineData("West", 0)]
    public void ASideWallTorchFacesThePartyAndKeepsOffTheSign(string wall, int column)
    {
        var view = new Rectangle(0, 0, 800, 500);
        // Two columns with nothing between them; the cell ahead of the party has its sign and torch on the outer wall.
        DungeonFloor hall = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(column, 2, Facing.North), 2, 3,
            ["+#+#+", "#   #", "+ + +", "#   #", "+ + +", "#   #", "+#+#+"],
            Notes: [new DungeonCellNotes(column, 1, Message: "Beware the dog", Torches: FloorOptions.Letter(Enum.Parse<Facing>(wall)).ToString())]).Validate("test.json");
        List<DungeonFace> faces = DungeonViewGeometry.Build(hall, new DungeonPosition(column, 2, Facing.North), view, 4, 0.6f);

        DungeonFace torch = Assert.Single(faces, face => face.Kind == DungeonFaceKind.TorchSide);
        DungeonFace sign = Assert.Single(faces, face => face.Kind == DungeonFaceKind.SignBoardSide);
        float width = Math.Abs(torch.Corners[1].X - torch.Corners[0].X), height = torch.Corners[3].Y - torch.Corners[0].Y;
        Assert.True(width > 0.35f * height, $"the torch is seen edge on: {width} wide, {height} high");
        float middle = Math.Abs(torch.Corners.Average(corner => corner.X) - view.Center.X);
        Assert.All(sign.Corners, corner => Assert.True(Math.Abs(corner.X - view.Center.X) > middle));
    }

    // A room three cells across and three down with no walls inside it, a message in its middle cell.
    private static DungeonFloor Room(params DungeonCellNotes[] notes) => new DungeonFloorFile(
        1, "Test", "In.", new DungeonStart(1, 2, Facing.North), 3, 3,
        ["+#+#+#+", "#     #", "+ + + +", "#     #", "+ + + +", "#     #", "+#+#+#+"], Notes: notes).Validate("test.json");

    /// <summary>A message in a cell with a wall is a sign on that wall, seen when the party faces it from that cell.</summary>
    [Fact]
    public void AMessageOnAWallIsASign()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor corridor = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
            ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+#+"], Notes: [new DungeonCellNotes(0, 0, Message: "Hi")]).Validate("test.json");

        Assert.Equal("Hi", corridor.MessageAt(0, 0));
        Assert.Equal(Facing.North, corridor.MessageWall(0, 0));
        Assert.Null(corridor.MessageAt(0, 1));
        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f);
        DungeonFace board = Assert.Single(faces, face => face.Kind == DungeonFaceKind.SignBoard);
        Assert.Equal((0, 0), board.Sign);
        Assert.Equal(DungeonSign.Of("Hi").Height, board.HeightCells, 4);
        Assert.DoesNotContain(faces, face => face.Kind == DungeonFaceKind.Post);

        // The board is on the end wall, drawn after it, and smaller than it.
        DungeonFace end = CentredFronts(faces, view).MaxBy(face => face.Corners[3].Y - face.Corners[0].Y);
        DungeonFace sign = board;
        Assert.True(faces.IndexOf(sign) > faces.IndexOf(end));
        Assert.True(sign.Corners[0].X > end.Corners[0].X && sign.Corners[2].X < end.Corners[2].X);
        Assert.True(sign.Corners[0].Y > end.Corners[0].Y && sign.Corners[2].Y < end.Corners[2].Y);

        // From the other end the sign, on the north wall, is behind the party; from the side it is on a side wall.
        Assert.DoesNotContain(DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 0, Facing.South), view, 4, 0.6f),
            face => face.Kind is DungeonFaceKind.SignBoard or DungeonFaceKind.SignBoardSide);
        DungeonFloor east = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
            ["+d+", "# #", "+ +", "# #", "+ +", "# #", "+#+"], Notes: [new DungeonCellNotes(0, 0, Message: "Hi")]).Validate("test.json");
        Assert.Equal(Facing.East, east.MessageWall(0, 0));
        Assert.Contains(DungeonViewGeometry.Build(east, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f),
            face => face.Kind == DungeonFaceKind.SignBoardSide && face.Sign == (0, 0) && face.Corners[0].X > view.Center.X);
    }

    /// <summary>A message in a cell with no wall is a signpost facing the party, and nothing is drawn for a floor with no messages.</summary>
    [Fact]
    public void AMessageWithoutAWallIsASignpost()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor room = Room(new DungeonCellNotes(1, 1, Message: "Hi"));

        Assert.Null(room.MessageWall(1, 1));
        List<DungeonFace> faces = DungeonViewGeometry.Build(room, new DungeonPosition(1, 2, Facing.North), view, 4, 0.6f);
        Assert.Single(faces, face => face.Kind == DungeonFaceKind.Post);
        Assert.Single(faces, face => face.Kind == DungeonFaceKind.SignBoard);
        DungeonFace post = faces.Single(face => face.Kind == DungeonFaceKind.Post);
        Assert.InRange((post.Corners[0].X + post.Corners[1].X) / 2, view.Center.X - 1, view.Center.X + 1);
        Assert.True(faces.IndexOf(faces.Single(face => face.Kind == DungeonFaceKind.SignBoard)) > faces.IndexOf(post));

        Assert.DoesNotContain(Build(Room(), new DungeonPosition(1, 2, Facing.North), view),
            face => face.Kind is DungeonFaceKind.SignBoard or DungeonFaceKind.SignBoardSide or DungeonFaceKind.Post);
        // Standing in the cell with the post, it is not drawn on top of the party.
        Assert.DoesNotContain(Build(room, new DungeonPosition(1, 1, Facing.North), view), face => face.Kind == DungeonFaceKind.Post);
    }

    /// <summary>A torch is drawn on the wall of the side the cell notes, ahead or beside the party, never from behind, and not on a wall that is a door.</summary>
    [Fact]
    public void ATorchIsOnTheWallOfItsSide()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor corridor = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
            ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+#+"],
            Notes: [new DungeonCellNotes(0, 0, Torches: "N"), new DungeonCellNotes(0, 1, Torches: "ES")]).Validate("test.json");

        Assert.True(corridor.HasTorch(0, 0, Facing.North));
        Assert.False(corridor.HasTorch(0, 0, Facing.South));
        Assert.True(corridor.HasTorch(0, 1, Facing.East) && corridor.HasTorch(0, 1, Facing.South));

        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f);
        DungeonFace ahead = Assert.Single(faces, face => face.Kind == DungeonFaceKind.Torch);
        Assert.Equal(DungeonFaceKind.TorchSide, Assert.Single(faces, face => face.Kind == DungeonFaceKind.TorchSide).Kind);
        Assert.True(ahead.Corners[0].X < view.Center.X && ahead.Corners[1].X > view.Center.X);
        Assert.True(ahead.HeightCells > 0.4f);

        // From the other end the wall ahead (the south wall of the last cell) has no torch.
        List<DungeonFace> back = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 0, Facing.South), view, 4, 0.6f);
        Assert.DoesNotContain(back, face => face.Kind == DungeonFaceKind.Torch);
    }

    /// <summary>Torchlight is full at the torch, fades with distance to nothing at its reach, and a view puts a glow behind each torch and light on the walls near it.</summary>
    [Fact]
    public void TorchesLightWhatIsNearThem()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor corridor = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(0, 5, Facing.North), 1, 6,
            ["+#+", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+ +", "# #", "+#+"],
            Notes: [new DungeonCellNotes(0, 0, Torches: "N")]).Validate("test.json");

        float atTorch = corridor.LightAt(0.5f, 0.05f);
        Assert.True(atTorch > 0.9f && atTorch <= 1);
        Assert.True(corridor.LightAt(0.5f, 1.5f) < atTorch && corridor.LightAt(0.5f, 1.5f) > 0);
        Assert.Equal(0, corridor.LightAt(0.5f, 0.05f + DungeonFloor.LightReach + 0.1f));

        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 6, 0.6f);
        int glow = faces.FindIndex(face => face.Kind == DungeonFaceKind.Glow);
        int torch = faces.FindIndex(face => face.Kind == DungeonFaceKind.Torch);
        Assert.True(glow >= 0 && torch == glow + 1);
        Assert.Equal((0, 0), faces[torch].Sign);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Side && face.Light > 0);
        Assert.Contains(faces, face => face.Kind == DungeonFaceKind.Floor && face.Light > 0);

        // Far from any torch there is no light and no glow.
        List<DungeonFace> dark = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 5, Facing.South), view, 2, 0.6f);
        Assert.DoesNotContain(dark, face => face.Light > 0 || face.Kind is DungeonFaceKind.Glow or DungeonFaceKind.Torch);
    }

    /// <summary>A wall, a door or rock stops torchlight; an open edge does not.</summary>
    [Fact]
    public void WallsAndDoorsStopTorchlight()
    {
        // Two cells side by side with the torch on the north wall of the left one; the edge between them is varied.
        DungeonFloor Pair(char between) => new DungeonFloorFile(1, "Test", "In.", new DungeonStart(0, 0, Facing.East), 2, 1,
            ["+#+#+", $"# {between} #", "+#+#+"], Notes: [new DungeonCellNotes(0, 0, Torches: "N")]).Validate("test.json");

        float open = Pair(' ').LightAt(1.5f, 0.5f);
        Assert.True(open > 0);
        Assert.Equal(0, Pair('#').LightAt(1.5f, 0.5f));
        Assert.Equal(0, Pair('d').LightAt(1.5f, 0.5f));
        // The same wall that stops the light still lights the face of it that the torch looks at.
        Assert.True(Pair('#').LightAt(0.99f, 0.5f) > 0);
    }

    /// <summary>The faces in a Darkness cell are marked dark, and one a torch lights has light, while a lit cell's faces are not dark.</summary>
    [Fact]
    public void DarknessCellsAreDarkUnlessATorchLightsThem()
    {
        var view = new Rectangle(0, 0, 800, 500);
        // A corridor of three cells, the middle one a Darkness cell ('~'), a torch on the far wall.
        DungeonFloor corridor = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(0, 2, Facing.North), 1, 3,
            ["+#+", "# #", "+ +", "#~#", "+ +", "# #", "+#+"],
            Notes: [new DungeonCellNotes(0, 0, Torches: "N")]).Validate("test.json");

        Assert.True(corridor.IsDark(0, 1) && !corridor.IsDark(0, 0));
        List<DungeonFace> faces = DungeonViewGeometry.Build(corridor, new DungeonPosition(0, 2, Facing.North), view, 4, 0.6f);
        Assert.Contains(faces, face => face.Dark);
        Assert.Contains(faces, face => face.Dark && face.Light > 0);
    }

    /// <summary>The floor and ceiling are drawn cell by cell, so Darkness to one side does not spread across the view.</summary>
    [Fact]
    public void DarknessToOneSideDarkensOnlyItsOwnFloorAndCeiling()
    {
        var view = new Rectangle(0, 0, 800, 500);
        // An open room with a Darkness cell ahead and to the left of the party.
        DungeonFloor room = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(1, 2, Facing.North), 3, 3,
            ["+#+#+#+", "#     #", "+ + + +", "#~    #", "+ + + +", "#     #", "+#+#+#+"]).Validate("test.json");

        List<DungeonFace> faces = Build(room, new DungeonPosition(1, 2, Facing.North), view);
        foreach (DungeonFaceKind kind in new[] { DungeonFaceKind.Floor, DungeonFaceKind.Ceiling })
        {
            DungeonFace dark = Assert.Single(faces, face => face.Kind == kind && face.Dark);
            Assert.True(dark.Corners.Max(corner => corner.X) < view.Center.X);
        }
    }

    /// <summary>A signpost and its board in a Darkness cell are dark.</summary>
    [Fact]
    public void ASignpostInDarknessIsDark()
    {
        var view = new Rectangle(0, 0, 800, 500);
        DungeonFloor room = new DungeonFloorFile(1, "Test", "In.", new DungeonStart(1, 2, Facing.North), 3, 3,
            ["+#+#+#+", "#     #", "+ + + +", "#  ~  #", "+ + + +", "#     #", "+#+#+#+"],
            Notes: [new DungeonCellNotes(1, 1, Message: "Hi")]).Validate("test.json");

        List<DungeonFace> faces = Build(room, new DungeonPosition(1, 2, Facing.North), view);
        Assert.True(faces.Single(face => face.Kind == DungeonFaceKind.Post).Dark);
        Assert.True(faces.Single(face => face.Kind == DungeonFaceKind.SignBoard).Dark);
    }

    private static List<DungeonFace> Build(DungeonFloor floor, DungeonPosition position, Rectangle view) =>
        DungeonViewGeometry.Build(floor, position, view, 4, 0.6f);
}
