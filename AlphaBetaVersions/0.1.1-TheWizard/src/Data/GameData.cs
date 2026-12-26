// 261130_code
// 261130_documentation

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using TheWizard.Rules;

namespace TheWizard.Data;

/// <summary>Reads the files in the AppData folder that define the game. Owns loaded textures and sounds.</summary>
/// <param name="root">The path of the AppData folder.</param>
internal sealed class GameData(string root) : IDisposable
{
    // A missing or misspelled setting is an error, so a typo cannot be silently ignored.
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new HexColorConverter(), new JsonStringEnumConverter() },
    };

    private readonly Dictionary<string, Texture2D> _textures = [];
    private readonly Dictionary<string, SoundEffect?> _sounds = [];

    /// <summary>Resolves an AppData path for assets read directly from disk.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The absolute asset path.</returns>
    internal string AssetPath(string file) => Path.GetFullPath(Path.Combine(root, file));

    /// <summary>Reads a JSON file.</summary>
    /// <typeparam name="T">The shape of the file.</typeparam>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The file's contents.</returns>
    /// <exception cref="InvalidDataException">
    /// The file is empty, or is not valid JSON for <typeparamref name="T"/>.
    /// </exception>
    public T Load<T>(string file)
    {
        string path = Path.GetFullPath(Path.Combine(root, file));
        try
        {
            using FileStream stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, Options)
                ?? throw new InvalidDataException($"{path} is empty.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(Describe(path, error), error);
        }
    }

    /// <summary>Says which file is wrong, at which line, and why.</summary>
    /// <param name="path">The file.</param>
    /// <param name="error">What the JSON reader found.</param>
    /// <returns>The message shown to the person who has to fix it.</returns>
    private static string Describe(string path, JsonException error)
    {
        // The reader counts lines from zero, and repeats its position at the end of its message.
        string reason = error.Message;
        foreach (string position in new[] { " Path: ", " LineNumber: " })
        {
            int at = reason.IndexOf(position, StringComparison.Ordinal);
            if (at >= 0)
                reason = reason[..at];
        }

        string line = error.LineNumber is { } number ? $", line {number + 1}" : "";
        return $"{path}{line} is not valid.\n{reason}";
    }

    /// <summary>Reads every set in the Set folder as one library, so a new set only needs its file.</summary>
    /// <returns>The cards of all the sets.</returns>
    /// <exception cref="InvalidDataException">
    /// There are no sets, or two cards share an id.
    /// </exception>
    public CardSet LoadSets()
    {
        Dictionary<string, (CardDefinition Card, string File)> cards = [];
        foreach (string path in Directory.GetFiles(Path.Combine(root, "Set"), "*.json").Order(StringComparer.Ordinal))
        {
            string file = $"Set/{Path.GetFileName(path)}";
            foreach (CardDefinition card in Load<CardSet>(file).Cards)
            {
                if (!cards.TryAdd(card.Id, (card, file)))
                {
                    throw new InvalidDataException(
                        $"{file} repeats the card id \"{card.Id}\" already in {cards[card.Id].File}.");
                }
            }
        }

        return cards.Count > 0
            ? new CardSet([.. cards.Values.Select(entry => entry.Card)])
            : throw new InvalidDataException($"{Path.Combine(root, "Set")} has no cards.");
    }

    /// <summary>Reads one side's deck from the cards in all the sets, and checks it against the rules.</summary>
    /// <param name="side">The files the side uses.</param>
    /// <param name="rules">The rules giving the deck size.</param>
    /// <returns>The cards in the deck.</returns>
    /// <exception cref="InvalidDataException">
    /// The deck is in neither or both of the character file and a deck file, or it is not a valid deck.
    /// </exception>
    public List<CardDefinition> LoadDeck(SideSettings side, GameRules rules)
    {
        DeckEntry[]? own = Load<CharacterData>(side.Character).Deck;
        if ((own is null) == (side.Deck is null))
        {
            throw new InvalidDataException(
                $"{side.Character} needs a \"deck\", or Match.json needs a deck file for it, but not both.");
        }

        DeckList deck = own is null ? Load<DeckList>(side.Deck!) : new DeckList(own);
        return deck.Build(LoadSets(), rules.DeckSize, side.Deck ?? side.Character, rules.MaxCopies);
    }

    /// <summary>Reads how a side plays when the computer controls it.</summary>
    /// <param name="side">The files the side uses.</param>
    /// <returns>The behaviour in the side's character file.</returns>
    /// <exception cref="InvalidDataException">
    /// The file has no behaviour, or it does not rank every kind of slot once.
    /// </exception>
    public OpponentBehavior LoadBehavior(SideSettings side) =>
        (Load<CharacterData>(side.Character).Behavior
            ?? throw new InvalidDataException($"{side.Character} needs a \"behavior\" to play as the opponent."))
        .Validate(side.Character);

    /// <summary>Loads an image, or returns it if already loaded.</summary>
    /// <param name="device">The graphics device to load it on.</param>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The texture, which this loader disposes.</returns>
    /// <exception cref="InvalidDataException">The file is not an image the game can read.</exception>
    public Texture2D LoadTexture(GraphicsDevice device, string file)
    {
        if (!_textures.TryGetValue(file, out Texture2D? texture))
        {
            using FileStream stream = File.OpenRead(Path.Combine(root, file));
            try
            {
                texture = Texture2D.FromStream(device, stream, DefaultColorProcessors.PremultiplyAlpha);
            }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException)
            {
                throw new InvalidDataException(
                    $"{Path.GetFullPath(Path.Combine(root, file))} is not an image the game can read.\n{error.Message}", error);
            }
            _textures.Add(file, texture);
        }

        return texture;
    }

    /// <summary>Loads or reuses a WAV sound effect owned by this loader.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The loaded sound, or null if there is no audio device.</returns>
    public SoundEffect? LoadSound(string file)
    {
        if (_sounds.TryGetValue(file, out SoundEffect? sound))
            return sound;

        string path = Path.Combine(root, file);
        using FileStream stream = File.OpenRead(path);
        try
        {
            sound = SoundEffect.FromStream(stream);
        }
        catch (NoAudioHardwareException)
        {
            sound = null;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            throw new InvalidDataException(
                $"{Path.GetFullPath(path)} is not a WAV sound the game can read.\n{error.Message}", error);
        }

        _sounds.Add(file, sound);
        return sound;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (Texture2D texture in _textures.Values)
            texture.Dispose();
        _textures.Clear();
        foreach (SoundEffect? sound in _sounds.Values)
            sound?.Dispose();
        _sounds.Clear();
    }

    /// <summary>Reads colours written as "#RRGGBB".</summary>
    private sealed class HexColorConverter : JsonConverter<Color>
    {
        /// <inheritdoc/>
        public override Color Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            string? text = reader.GetString();
            if (text is ['#', .. var digits] && digits.Length == 6
                && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint rgb))
            {
                return new Color((int)(rgb >> 16), (int)(rgb >> 8) & 255, (int)rgb & 255);
            }

            throw new JsonException($"\"{text}\" is not a colour in the form #RRGGBB.");
        }

        /// <inheritdoc/>
        public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
            writer.WriteStringValue($"#{value.R:X2}{value.G:X2}{value.B:X2}");
    }
}
