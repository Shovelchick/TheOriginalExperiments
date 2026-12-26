// 261206_code
// 261206_documentation

using TheVampireAndHisDog.Data;

namespace TheVampireAndHisDog.Rules;

/// <summary>One mob a combat square can name.</summary>
/// <param name="Id">The mob's folder name, which a floor file keeps, such as <c>SlimeBlue</c>.</param>
/// <param name="Name">The name people see, such as <c>Blue Slime</c>.</param>
internal sealed record MobChoice(string Id, string Name);

/// <summary>The mobs a combat square in the Dungeon Crawler Map Editor can pick from.</summary>
internal static class MobChoices
{
    /// <summary>Lists every mob in a folder, from the one whose name comes first.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="folder">The folder inside AppData that holds one folder for each mob, such as <c>Actor/Mob</c>.</param>
    /// <returns>The mobs; empty if the folder is not there. A folder with no data file named for it is not a mob.</returns>
    /// <exception cref="InvalidDataException">A mob's data file cannot be read.</exception>
    public static List<MobChoice> List(GameData data, string folder)
    {
        string directory = data.AssetPath(folder);
        if (!Directory.Exists(directory))
            return [];

        return [.. Directory.GetDirectories(directory)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(id => File.Exists(data.AssetPath($"{folder}/{id}/{id}.json")))
            .Select(id => new MobChoice(id, data.Load<CharacterData>($"{folder}/{id}/{id}.json").Name))
            .OrderBy(mob => mob.Name, StringComparer.OrdinalIgnoreCase)];
    }
}
