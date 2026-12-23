using System.Buffers.Binary;
using GloomAndGlitter2.Audio;

namespace GloomAndGlitter2.Tests;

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

    [Theory]
    [InlineData("title")]
    [InlineData("manor")]
    [InlineData("neon")]
    [InlineData("disco")]
    [InlineData("ballroom")]
    [InlineData("citadel")]
    [InlineData("boss")]
    [InlineData("final")]
    public void MusicLoopsAreAudibleStereoAndFinite(string track)
    {
        var buf = MusicComposer.Compose(track);
        Assert.True(buf.Length > Synth.Rate * 10);
        Assert.True(Math.Sqrt(buf.Average(v => (double)v * v)) > 0.01);
        Assert.All(buf, v => Assert.True(float.IsFinite(v)));
        Assert.True(HasDistinctChannels(FancyAudio.Stereo(buf, loop: true, 0.62f)));
    }

    [Fact]
    public void EveryRoomAndBossAsksForAComposedTrack()
    {
        foreach (var area in World.WorldData.Areas) Assert.Contains(area.Id, MusicComposer.Tracks);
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

