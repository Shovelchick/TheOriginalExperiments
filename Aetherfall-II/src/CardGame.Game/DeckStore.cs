using CardGame.Core;

namespace Aetherfall.Client;

/// <summary>Saves and loads player decks as JSON files under the user's application-data folder.</summary>
public static class DeckStore
{
    public static string Folder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AetherfallII", "Decks");

    public static string PathFor(string name)
    {
        var safe = string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' ? c : '_')).Trim();
        if (safe.Length == 0) safe = "Deck";
        return Path.Combine(Folder, safe + ".json");
    }

    public static void Save(DeckList deck) => deck.Save(PathFor(deck.Name));

    public static List<DeckList> LoadAll()
    {
        var list = new List<DeckList>();
        if (!Directory.Exists(Folder)) return list;
        foreach (var f in Directory.GetFiles(Folder, "*.json").Order(StringComparer.OrdinalIgnoreCase))
        {
            try { list.Add(DeckList.Load(f)); } catch { /* ignore unreadable decks */ }
        }
        return list;
    }

    public static void Delete(DeckList deck)
    {
        var p = PathFor(deck.Name);
        if (File.Exists(p)) File.Delete(p);
    }
}
