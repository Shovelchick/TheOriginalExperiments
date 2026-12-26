// 261206_code
// 261205_documentation

namespace TheVampireAndHisDog.Audio;

/// <summary>One speech sound of a word as the pronunciation dictionary spells it out.</summary>
/// <param name="Phoneme">The sound.</param>
/// <param name="Stress">How strongly it is spoken; only a vowel's stress matters.</param>
internal readonly record struct PronouncedSound(Phoneme Phoneme, SpeechStress Stress);

/// <summary>
/// A pronunciation dictionary: words whose sounds and stress are given by hand, because spelling rules get them wrong
/// or cannot tell which syllable is stressed. The words are in <c>AppData/Game/Pronunciations.json</c>; a word that is
/// not in it is spoken by <see cref="LetterToSound"/>'s rules.
/// </summary>
/// <remarks>
/// A pronunciation is the sounds' names (see <see cref="Phoneme"/>) separated by spaces. A vowel may end with a digit
/// for its stress: 1 is the main stress of the word, 0 is a weak syllable that is short and quiet and pulled towards
/// "uh", and no digit is in between. For example <c>"zombie": "Z AA M B IY0"</c>.
/// </remarks>
internal sealed class Lexicon
{
    /// <summary>A dictionary with no words, so every word follows the spelling rules.</summary>
    public static Lexicon Empty { get; } = new([]);

    private readonly Dictionary<string, PronouncedSound[]> _words;
    private readonly Dictionary<string, PronouncedSound[]>.AlternateLookup<ReadOnlySpan<char>> _lookup;

    private Lexicon(Dictionary<string, PronouncedSound[]> words)
    {
        _words = words;
        _lookup = words.GetAlternateLookup<ReadOnlySpan<char>>();
    }

    /// <summary>How many words the dictionary holds.</summary>
    public int Count => _words.Count;

    /// <summary>Builds a dictionary from the words in the data file.</summary>
    /// <param name="words">Each word with its pronunciation, as in the class summary.</param>
    /// <param name="file">The file the words came from, used in the error message.</param>
    /// <returns>The dictionary.</returns>
    /// <exception cref="InvalidDataException">A pronunciation is empty, names a sound that does not exist, or has more than two sounds for each letter.</exception>
    public static Lexicon From(IReadOnlyDictionary<string, string> words, string file)
    {
        var parsed = new Dictionary<string, PronouncedSound[]>(words.Count, StringComparer.OrdinalIgnoreCase);
        foreach ((string word, string pronunciation) in words)
        {
            string[] tokens = pronunciation.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (tokens.Length == 0 || tokens.Length > LetterToSound.MostUnits(word.Length) - 2)
                throw new InvalidDataException($"{file}: the word \"{word}\" needs between 1 and {LetterToSound.MostUnits(word.Length) - 2} sounds.");

            var sounds = new PronouncedSound[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
                sounds[i] = ParseSound(tokens[i], word, file);
            parsed[word] = sounds;
        }

        return new Lexicon(parsed);
    }

    /// <summary>Finds a word without making a string of it.</summary>
    /// <param name="word">The word's letters, in any case.</param>
    /// <param name="sounds">Its sounds, if it is in the dictionary.</param>
    /// <returns>Whether the word was found.</returns>
    public bool TryFind(ReadOnlySpan<char> word, out PronouncedSound[] sounds)
    {
        if (_words.Count > 0 && _lookup.TryGetValue(word, out PronouncedSound[]? found))
        {
            sounds = found;
            return true;
        }

        sounds = [];
        return false;
    }

    /// <summary>Reads one sound such as <c>AH</c> or <c>OW1</c>.</summary>
    /// <param name="token">The sound's name and an optional stress digit.</param>
    /// <param name="word">The word it belongs to, used in the error message.</param>
    /// <param name="file">The file, used in the error message.</param>
    /// <returns>The sound.</returns>
    private static PronouncedSound ParseSound(string token, string word, string file)
    {
        SpeechStress stress = SpeechStress.Normal;
        string name = token;
        if (token.Length > 1 && char.IsAsciiDigit(token[^1]))
        {
            stress = token[^1] switch
            {
                '0' => SpeechStress.Reduced,
                '1' => SpeechStress.Primary,
                _ => SpeechStress.Normal,
            };
            name = token[..^1];
        }

        if (!Enum.TryParse(name, ignoreCase: true, out Phoneme phoneme) || !Enum.IsDefined(phoneme))
            throw new InvalidDataException($"{file}: the word \"{word}\" has the sound \"{token}\", which is not one of {string.Join(", ", Enum.GetNames<Phoneme>())}.");
        return new PronouncedSound(phoneme, stress);
    }
}

/// <summary>The pronunciation dictionary as it is written in <c>AppData/Game/Pronunciations.json</c>.</summary>
/// <param name="Words">Each word with its pronunciation (see <see cref="Lexicon"/>).</param>
internal sealed record PronunciationSettings(Dictionary<string, string> Words)
{
    /// <summary>Checks every pronunciation and builds the dictionary.</summary>
    /// <param name="file">The file the words came from, used in the error message.</param>
    /// <returns>The dictionary.</returns>
    /// <exception cref="InvalidDataException">A pronunciation cannot be read.</exception>
    public Lexicon Build(string file) => Lexicon.From(Words, file);
}
