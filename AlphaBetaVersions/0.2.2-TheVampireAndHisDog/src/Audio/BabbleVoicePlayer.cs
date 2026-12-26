// 261206_code
// 261205_documentation

using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Audio;

namespace TheVampireAndHisDog.Audio;

/// <summary>
/// Plays a line of speech, babble or formant speech by the voice (see <see cref="VoiceSynthesizer"/>), through one streaming sound. A new line cuts off the old one, so
/// a speaker never talks over themselves. Its one buffer only grows, so after the longest line has been said once, saying
/// more allocates nothing; the work is done when a line starts, never every frame.
/// </summary>
/// <remarks>If the computer has no audio device the player stays quiet, as the rest of the game's sounds do.</remarks>
internal sealed class BabbleVoicePlayer : IDisposable
{
    private readonly int _sampleRate;
    private readonly float _volume;
    private readonly Lexicon? _lexicon;
    private readonly DynamicSoundEffectInstance? _sound;
    private byte[] _bytes = [];

    /// <summary>Opens the sound.</summary>
    /// <param name="settings">The sample rate and overall volume.</param>
    /// <param name="lexicon">The pronunciation dictionary for formant voices, or null for the spelling rules alone.</param>
    public BabbleVoicePlayer(VoiceSettings settings, Lexicon? lexicon = null)
    {
        _lexicon = lexicon;
        _sampleRate = settings.SampleRate;
        _volume = settings.Volume;
        try
        {
            _sound = new DynamicSoundEffectInstance(_sampleRate, AudioChannels.Mono);
        }
        catch (NoAudioHardwareException)
        {
            _sound = null;
        }
    }

    /// <summary>How long a line takes to say, so a caption can stay as long as the sound does.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <returns>The time in seconds.</returns>
    public float SecondsFor(string text, VoiceProfile voice) =>
        (float)VoiceSynthesizer.SampleCount(text, voice, _sampleRate, _lexicon) / _sampleRate;

    /// <summary>Starts saying a line, cutting off any line still sounding.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    public void Speak(string text, VoiceProfile voice)
    {
        if (_sound is null)
            return;

        int samples = VoiceSynthesizer.SampleCount(text, voice, _sampleRate, _lexicon);
        if (samples == 0)
            return;

        if (_bytes.Length < samples * sizeof(short))
            _bytes = new byte[samples * sizeof(short)];
        VoiceSynthesizer.Render(text, voice, _sampleRate, _volume, MemoryMarshal.Cast<byte, short>(_bytes.AsSpan()), _lexicon);
        _sound.Stop();
        _sound.SubmitBuffer(_bytes, 0, samples * sizeof(short));
        _sound.Play();
    }

    /// <summary>Stops the line, if one is sounding.</summary>
    public void Silence() => _sound?.Stop();

    /// <inheritdoc/>
    public void Dispose() => _sound?.Dispose();
}
