// 261206_code
// 261205_documentation

using Microsoft.Xna.Framework;
using TheVampireAndHisDog.Audio;
using TheVampireAndHisDog.Data;
using TheVampireAndHisDog.Rules;

namespace TheVampireAndHisDog.Scenes;

/// <summary>
/// What the characters say. A click on a portrait babbles one of that character's lines in its voice (both come from
/// AppData: the line and the voice name from the character's file, the voice from <c>Game/Voices.json</c>) and shows the
/// line in a caption beside the portrait for as long as it sounds.
/// </summary>
internal sealed partial class GameBoardScene
{
    private const string VoicesFile = "Game/Voices.json";
    private const string PronunciationsFile = "Game/Pronunciations.json";

    private readonly VoiceSettings _voices;
    private readonly BabbleVoicePlayer _voicePlayer;

    /// <summary>The line being said, and the seconds it still has to show.</summary>
    private (Side Side, TipText Words, float Remaining)? _speech;

    /// <summary>Checks that every character in the match names a voice that exists, so a typo shows when the match starts.</summary>
    private void CheckVoices()
    {
        foreach (Side side in Match.BothSides)
        {
            if (_sides[side].Character.Voice is { } name)
                _ = _voices.Find(name, VoicesFile);
        }
    }

    /// <summary>Ends any line being said, as when a new match starts.</summary>
    private void ForgetSpeech()
    {
        _speech = null;
        _voicePlayer.Silence();
    }

    /// <summary>Says a line for the side whose portrait is under the pointer, if it has a voice.</summary>
    /// <returns>True if a portrait was clicked and its character spoke, so the click is used up.</returns>
    private bool SpeakIfPortraitClicked()
    {
        foreach (Side side in SidesTopFirst)
        {
            if (OverPortrait(side, _pointer) && Speak(side))
                return true;
        }

        return false;
    }

    /// <summary>Has a side's character say one of its lines, at random, in its voice.</summary>
    /// <param name="side">The side.</param>
    /// <returns>True if it has a voice and spoke.</returns>
    private bool Speak(Side side)
    {
        CharacterData character = _sides[side].Character;
        if (character.Voice is not { } name || character.Lines is not { Length: > 0 } lines)
            return false;

        VoiceProfile voice = _voices.Find(name, VoicesFile);
        string line = lines[_random.Next(lines.Length)];
        _voicePlayer.Speak(line, voice);
        _speech = (side, new TipText(character.Name, line), _voicePlayer.SecondsFor(line, voice) + _voices.CaptionLingerSeconds);
        return true;
    }

    /// <summary>Counts down the time the caption of the line being said still has to show.</summary>
    /// <param name="seconds">Time since the previous update.</param>
    private void FollowSpeech(float seconds)
    {
        if (_speech is not { } speech)
            return;

        _speech = speech.Remaining - seconds > 0 ? speech with { Remaining = speech.Remaining - seconds } : null;
    }

    /// <summary>Draws the caption of the line being said, beside the speaker's portrait.</summary>
    private void DrawSpeech()
    {
        if (_speech is not { } speech)
            return;

        (_, float outer) = RingRadii(speech.Side);
        (float scale, Vector2 offset) = Fit();
        var anchor = new Vector2(ColumnX() + outer, PortraitCentreY(speech.Side)) * scale + offset;
        DrawNote(speech.Words, anchor.ToPoint());
    }
}
