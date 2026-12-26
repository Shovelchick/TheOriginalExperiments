// 261207_code
// 261207_documentation

using Dungine.Data;

namespace Dungine.Rules;

/// <summary>One floor file in the floors folder.</summary>
/// <param name="File">The file's path inside AppData.</param>
/// <param name="Number">The floor's number, or 0 if the file could not be read.</param>
/// <param name="Name">The floor's name, or the file's name if the file could not be read.</param>
internal sealed record FloorEntry(string File, int Number, string Name);

/// <summary>
/// The floors in a folder, in order of their numbers: listing them, inserting a blank floor below one and removing one.
/// Inserting and removing renumber the floors after it (their files become <c>Floor&lt;NN&gt;.json</c> for the new
/// number), so the numbers stay 1, 2, 3 and so on.
/// </summary>
internal static class FloorLibrary
{
    /// <summary>The width and height of a blank floor, in cells.</summary>
    public const int BlankSize = 20;

    /// <summary>The name of the file for a floor number.</summary>
    /// <param name="number">The floor's number.</param>
    /// <returns>The file's name, such as <c>Floor03.json</c>.</returns>
    public static string FileName(int number) => $"Floor{number:00}.json";

    /// <summary>The name a floor is given until it is renamed.</summary>
    /// <param name="number">The floor's number.</param>
    /// <returns>The name, such as <c>Level 3</c>.</returns>
    public static string DefaultName(int number) => $"Level {number}";

    /// <summary>Lists the floor files in a folder.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="folder">The folder inside AppData.</param>
    /// <returns>The floors from the lowest number up; files that cannot be read come last.</returns>
    public static List<FloorEntry> List(GameData data, string folder)
    {
        string directory = data.AssetPath(folder);
        var entries = new List<FloorEntry>();
        if (!Directory.Exists(directory))
            return entries;

        foreach (string path in Directory.GetFiles(directory, "*.json"))
        {
            string name = Path.GetFileName(path);
            string file = $"{folder}/{name}";
            try
            {
                DungeonFloorFile floor = data.Load<DungeonFloorFile>(file);
                entries.Add(new FloorEntry(file, floor.Floor, floor.Name));
            }
            catch (InvalidDataException)
            {
                entries.Add(new FloorEntry(file, 0, Path.GetFileNameWithoutExtension(name)));
            }
        }

        return [.. entries.OrderBy(entry => entry.Number == 0 ? int.MaxValue : entry.Number)
            .ThenBy(entry => entry.File, StringComparer.Ordinal)];
    }

    /// <summary>Makes a blank floor: open cells inside a wall all the way round, with the party at the lower left facing north.</summary>
    /// <param name="number">The floor's number.</param>
    /// <param name="name">The floor's name.</param>
    /// <param name="width">The number of cells across.</param>
    /// <param name="height">The number of cells down.</param>
    /// <returns>The floor.</returns>
    public static DungeonFloorFile Blank(int number, string name, int width = BlankSize, int height = BlankSize)
    {
        string[] map = new string[2 * height + 1];
        for (int row = 0; row < map.Length; row++)
        {
            var line = new char[2 * width + 1];
            for (int column = 0; column < line.Length; column++)
            {
                bool edgeRow = row % 2 == 0, edgeColumn = column % 2 == 0;
                line[column] = edgeRow && edgeColumn ? DungeonFloorFile.Corner
                    : edgeRow ? (row == 0 || row == map.Length - 1 ? '#' : ' ')
                    : edgeColumn ? (column == 0 || column == line.Length - 1 ? '#' : ' ')
                    : ' ';
            }

            map[row] = new string(line);
        }

        return new DungeonFloorFile(number, name, "", new DungeonStart(0, height - 1, Facing.North), width, height, map);
    }

    /// <summary>
    /// Writes a blank floor 1 (see <see cref="Blank"/>) if the file asked for is floor 1's and it is not there, making
    /// its folder if need be. A file that is there is left as it is, and so is any other floor's name.
    /// </summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="file">The floor file inside AppData that is about to be played.</param>
    /// <param name="blank">The name and size of the blank floor.</param>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public static void EnsureFirst(GameData data, string file, BlankFloorSettings blank)
    {
        string path = data.AssetPath(file);
        if (Path.GetFileName(path) != FileName(1) || File.Exists(path))
            return;

        data.WriteText(file, Blank(1, blank.Name, blank.Width, blank.Height).ToJson());
    }

    /// <summary>Inserts a blank floor below a floor: it takes the next number, and every floor after it moves down one.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="folder">The folder inside AppData.</param>
    /// <param name="after">The number of the floor to insert below; 0 to insert at the top.</param>
    /// <returns>The new floor.</returns>
    /// <exception cref="IOException">A file cannot be written, or a file already has the name a floor would be moved to.</exception>
    /// <exception cref="InvalidDataException">A floor file cannot be read.</exception>
    public static FloorEntry Insert(GameData data, string folder, int after)
    {
        foreach (FloorEntry entry in List(data, folder).Where(entry => entry.Number > after).OrderByDescending(entry => entry.Number))
            Move(data, folder, entry, entry.Number + 1);

        int number = after + 1;
        DungeonFloorFile blank = Blank(number, DefaultName(number));
        string file = $"{folder}/{FileName(number)}";
        if (File.Exists(data.AssetPath(file)))
            throw new IOException($"{file} is already there.");

        data.WriteText(file, blank.ToJson());
        return new FloorEntry(file, number, blank.Name);
    }

    /// <summary>Removes a floor: its file is deleted, and every floor after it moves up one.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="folder">The folder inside AppData.</param>
    /// <param name="number">The number of the floor to remove.</param>
    /// <exception cref="IOException">A file cannot be written or deleted, or a file already has the name a floor would be moved to.</exception>
    /// <exception cref="InvalidDataException">A floor file cannot be read, or there is no floor with that number.</exception>
    public static void Remove(GameData data, string folder, int number)
    {
        List<FloorEntry> entries = List(data, folder);
        FloorEntry gone = entries.FirstOrDefault(entry => entry.Number == number)
            ?? throw new InvalidDataException($"{folder} has no floor {number}.");
        File.Delete(data.AssetPath(gone.File));
        foreach (FloorEntry entry in entries.Where(entry => entry.Number > number).OrderBy(entry => entry.Number))
            Move(data, folder, entry, entry.Number - 1);
    }

    /// <summary>Where a floor's number ends up after a floor is inserted below another.</summary>
    /// <param name="number">The floor's number before.</param>
    /// <param name="after">The number of the floor the new one went below.</param>
    /// <returns>The number now.</returns>
    public static int AfterInsert(int number, int after) => number > after ? number + 1 : number;

    /// <summary>Where a floor's number ends up after a floor is removed.</summary>
    /// <param name="number">The floor's number before.</param>
    /// <param name="removed">The number of the floor removed.</param>
    /// <returns>The number now, or <see langword="null"/> if it is the floor that was removed.</returns>
    public static int? AfterRemove(int number, int removed) =>
        number == removed ? null : number > removed ? number - 1 : number;

    // Writes a floor under its new number and deletes the old file. A name that was the default for its old number follows it.
    private static void Move(GameData data, string folder, FloorEntry entry, int number)
    {
        DungeonFloorFile floor = data.Load<DungeonFloorFile>(entry.File);
        string name = floor.Name == DefaultName(floor.Floor) ? DefaultName(number) : floor.Name;
        string target = $"{folder}/{FileName(number)}";
        bool same = string.Equals(Path.GetFullPath(data.AssetPath(target)), Path.GetFullPath(data.AssetPath(entry.File)), StringComparison.Ordinal);
        if (!same && File.Exists(data.AssetPath(target)))
            throw new IOException($"{target} is already there.");

        data.WriteText(target, (floor with { Floor = number, Name = name }).ToJson());
        if (!same)
            File.Delete(data.AssetPath(entry.File));
    }
}
