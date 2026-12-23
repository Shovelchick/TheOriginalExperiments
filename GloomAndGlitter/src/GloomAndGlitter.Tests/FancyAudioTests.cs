using System.Buffers.Binary;
using GloomAndGlitter.Audio;

namespace GloomAndGlitter.Tests;

public sealed class FancyAudioTests
{
    [Fact]
    public void EveryFancyEffectProducesAudibleStereoWithAQuietTail()
    {
        foreach (var effect in Enum.GetValues<Sfx>())
        {
            var samples = FancyAudio.RenderEffect(effect);
            Assert.All(samples, sample => Assert.True(float.IsFinite(sample)));
            var stereo = FancyAudio.Stereo(samples, loop: false, 0.72f);
            Assert.Equal(samples.Length * 4, stereo.Length);
            Assert.True(HasDistinctChannels(stereo), effect.ToString());
            Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(stereo.AsSpan(stereo.Length - 4)));
        }
    }

    [Fact]
    public void FancyTitleKeepsTheOriginalLoopLengthAndUsesADifferentMix()
    {
        var original = MusicComposer.Compose("title");
        var fancy = MusicComposer.Compose("title", fancy: true);

        Assert.Equal(original.Length, fancy.Length);
        Assert.False(original.AsSpan().SequenceEqual(fancy));
        var stereo = FancyAudio.Stereo(fancy, loop: true, 0.60f);
        Assert.True(HasDistinctChannels(stereo));
    }

    private static bool HasDistinctChannels(byte[] stereo)
    {
        for (int i = 0; i < stereo.Length; i += 4)
        {
            short left = BinaryPrimitives.ReadInt16LittleEndian(stereo.AsSpan(i, 2));
            short right = BinaryPrimitives.ReadInt16LittleEndian(stereo.AsSpan(i + 2, 2));
            if (left != right) return true;
        }
        return false;
    }
}

