// 261130_code
// 261130_documentation

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheKnight.Rules;

namespace TheKnight.Data;

/// <summary>Reads the files in the AppData folder that define the game. Owns the textures it loads.</summary>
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

    /// <summary>Reads a JSON file.</summary>
    /// <typeparam name="T">The shape of the file.</typeparam>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The file's contents.</returns>
    /// <exception cref="InvalidDataException">
    /// The file is empty, or is not valid JSON for <typeparamref name="T"/>.
    /// </exception>
    public T Load<T>(string file)
    {
        string path = Path.Combine(root, file);
        try
        {
            using FileStream stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, Options)
                ?? throw new InvalidDataException($"{path} is empty.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"{path} is not valid: {error.Message}", error);
        }
    }

    /// <summary>Reads one side's cards and deck, and checks them against the rules.</summary>
    /// <param name="side">The files the side uses.</param>
    /// <param name="rules">The rules giving the deck size.</param>
    /// <returns>The cards in the deck.</returns>
    public List<CardDefinition> LoadDeck(SideSettings side, GameRules rules) =>
        Load<DeckList>(side.Deck).Build(Load<CardSet>(side.Cards), rules.DeckSize, side.Deck);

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
    public Texture2D LoadTexture(GraphicsDevice device, string file)
    {
        if (!_textures.TryGetValue(file, out Texture2D? texture))
        {
            using FileStream stream = File.OpenRead(Path.Combine(root, file));
            texture = Texture2D.FromStream(device, stream, DefaultColorProcessors.PremultiplyAlpha);
            _textures.Add(file, texture);
        }

        return texture;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (Texture2D texture in _textures.Values)
            texture.Dispose();
        _textures.Clear();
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
