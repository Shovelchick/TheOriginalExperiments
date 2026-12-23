using static GloomAndGlitter.Audio.Synth;

namespace GloomAndGlitter.Audio;

/// <summary>Sound effect identifiers.</summary>
public enum Sfx
{
    Jump, DoubleJump, Dash, Slash, Shot, Hit, EnemyDie, Hurt, Coin, Chest, ItemGet, Save, MenuMove, MenuSelect,
    Door, BossRoar, Bomb, Heal, Pose, Land, BossDie, BlipLux, BlipVillain, WallBreak, Fanfare, GameOver, EnemyShot, Crit,
}

/// <summary>Synthesises every sound effect. Lux's sounds sparkle in major keys; the monsters rumble in minor.</summary>
public static class SfxBank
{
    public static float[] Render(Sfx s)
    {
        var rng = new Random((int)s + 1000);
        float[] B(double sec) => new float[(int)(sec * Rate)];
        float[] buf;
        switch (s)
        {
            case Sfx.Jump:
                buf = B(0.35);
                Sweep(buf, 0, 0.12, 420, 900, 0.5f, square: true);
                Note(buf, 0.05, 0.08, 88, Inst.Chime, 0.25f, rng, false);
                break;
            case Sfx.DoubleJump:
                buf = B(0.8);
                int[] arp = [72, 76, 79, 84, 88];
                for (int i = 0; i < arp.Length; i++) Note(buf, i * 0.045, 0.12, arp[i], Inst.Chime, 0.35f, rng, false);
                Sweep(buf, 0, 0.2, 500, 1400, 0.25f, square: true);
                break;
            case Sfx.Dash:
                buf = B(0.45);
                Noise(buf, 0, 0.25, 0.5f, rng, lowpass: 0.25f);
                for (int i = 0; i < 4; i++) Note(buf, 0.03 * i, 0.1, 84 + i * 3, Inst.Chime, 0.15f, rng, false);
                break;
            case Sfx.Slash:
                buf = B(0.25);
                Noise(buf, 0, 0.12, 0.6f, rng, lowpass: 0.5f, sweepDown: true);
                Note(buf, 0.0, 0.05, 96, Inst.Chime, 0.1f, rng, false);
                break;
            case Sfx.Shot:
                buf = B(0.3);
                Sweep(buf, 0, 0.12, 1600, 500, 0.35f, square: true);
                Note(buf, 0.0, 0.05, 91, Inst.Chime, 0.2f, rng, false);
                break;
            case Sfx.Crit:
                buf = B(0.6);
                Note(buf, 0, 0.1, 84, Inst.Chime, 0.4f, rng, false);
                Note(buf, 0.06, 0.1, 91, Inst.Chime, 0.4f, rng, false);
                Note(buf, 0.12, 0.2, 96, Inst.Chime, 0.4f, rng, false);
                break;
            case Sfx.Hit:
                buf = B(0.2);
                Note(buf, 0, 0.08, 40, Inst.Kick, 0.6f, rng, false);
                Noise(buf, 0, 0.06, 0.4f, rng, lowpass: 0.3f);
                break;
            case Sfx.EnemyDie:
                buf = B(0.7);
                Sweep(buf, 0, 0.5, 300, 60, 0.4f, square: false);
                Noise(buf, 0, 0.5, 0.3f, rng, lowpass: 0.08f);
                break;
            case Sfx.Hurt:
                buf = B(0.4);
                Sweep(buf, 0, 0.25, 700, 250, 0.45f, square: true);
                break;
            case Sfx.Coin:
                buf = B(0.4);
                Note(buf, 0, 0.06, 88, Inst.Chime, 0.35f, rng, false);
                Note(buf, 0.06, 0.15, 95, Inst.Chime, 0.35f, rng, false);
                break;
            case Sfx.Chest:
                buf = B(0.8);
                Noise(buf, 0, 0.15, 0.25f, rng, lowpass: 0.05f);
                Note(buf, 0.12, 0.4, 62, Inst.Organ, 0.3f, rng, false);
                Note(buf, 0.12, 0.4, 69, Inst.Organ, 0.25f, rng, false);
                break;
            case Sfx.ItemGet:
                buf = B(1.4);
                int[] fan = [72, 76, 79, 84];
                for (int i = 0; i < fan.Length; i++) Note(buf, i * 0.09, 0.3, fan[i], Inst.DiscoSynth, 0.3f, rng, false);
                for (int i = 0; i < 8; i++) Note(buf, 0.36 + i * 0.05, 0.1, 96 + (i % 4) * 2, Inst.Chime, 0.15f, rng, false);
                break;
            case Sfx.Save:
                buf = B(2.4);
                foreach (var n in new[] { 57, 62, 66, 69 }) Note(buf, 0, 1.2, n, Inst.Choir, 0.25f, rng, false);
                for (int i = 0; i < 6; i++) Note(buf, 0.2 + i * 0.12, 0.2, 86 + i * 2, Inst.Chime, 0.12f, rng, false);
                buf = Reverb(buf, 0.4f, 0.85f, false);
                break;
            case Sfx.MenuMove:
                buf = B(0.08);
                Note(buf, 0, 0.03, 84, Inst.Chime, 0.3f, rng, false);
                break;
            case Sfx.MenuSelect:
                buf = B(0.3);
                Note(buf, 0, 0.05, 84, Inst.Chime, 0.3f, rng, false);
                Note(buf, 0.05, 0.1, 91, Inst.Chime, 0.3f, rng, false);
                break;
            case Sfx.Door:
                buf = B(0.9);
                Sweep(buf, 0, 0.6, 90, 60, 0.3f, square: true);
                Noise(buf, 0, 0.6, 0.15f, rng, lowpass: 0.03f);
                break;
            case Sfx.BossRoar:
                buf = B(1.6);
                for (int i = 0; i < 3; i++) Sweep(buf, 0, 1.2, 90 + i * 7, 50 + i * 5, 0.3f, square: true);
                Noise(buf, 0, 1.2, 0.35f, rng, lowpass: 0.06f);
                buf = Reverb(buf, 0.35f, 0.8f, false);
                break;
            case Sfx.Bomb:
                buf = B(1.2);
                Note(buf, 0, 0.3, 30, Inst.Kick, 0.8f, rng, false);
                Noise(buf, 0, 0.5, 0.6f, rng, lowpass: 0.12f);
                for (int i = 0; i < 10; i++) Note(buf, 0.1 + rng.NextDouble() * 0.5, 0.1, 88 + rng.Next(12), Inst.Chime, 0.12f, rng, false);
                break;
            case Sfx.WallBreak:
                buf = B(0.9);
                Noise(buf, 0, 0.6, 0.6f, rng, lowpass: 0.07f);
                Note(buf, 0, 0.2, 33, Inst.Kick, 0.6f, rng, false);
                break;
            case Sfx.Heal:
                buf = B(0.9);
                foreach (var (n, i) in new[] { 72, 76, 79, 84 }.Select((n, i) => (n, i))) Note(buf, i * 0.07, 0.3, n, Inst.Bell, 0.18f, rng, false);
                break;
            case Sfx.Pose:
                buf = B(1.2);
                // a finger snap, then a disco stab
                Noise(buf, 0, 0.03, 0.8f, rng, lowpass: 0.9f);
                foreach (var n in new[] { 60, 64, 67, 72 }) Note(buf, 0.1, 0.25, n, Inst.DiscoSynth, 0.22f, rng, false);
                for (int i = 0; i < 6; i++) Note(buf, 0.15 + i * 0.06, 0.1, 91 + i, Inst.Chime, 0.12f, rng, false);
                break;
            case Sfx.Land:
                buf = B(0.12);
                Noise(buf, 0, 0.06, 0.35f, rng, lowpass: 0.1f);
                break;
            case Sfx.BossDie:
                buf = B(3.0);
                Sweep(buf, 0, 2.0, 200, 30, 0.4f, square: true);
                Noise(buf, 0, 2.2, 0.4f, rng, lowpass: 0.05f);
                Note(buf, 0.2, 2.5, 38, Inst.Bell, 0.4f, rng, false);
                buf = Reverb(buf, 0.4f, 0.86f, false);
                break;
            case Sfx.BlipLux:
                buf = B(0.06);
                Note(buf, 0, 0.03, 86 + rng.Next(3), Inst.Chime, 0.18f, rng, false);
                break;
            case Sfx.BlipVillain:
                buf = B(0.1);
                Note(buf, 0, 0.05, 45, Inst.Organ, 0.25f, rng, false);
                break;
            case Sfx.Fanfare:
                buf = B(3.2);
                // disco victory: four on the floor, octave bass, major stabs and a shower of chimes
                double spb = 60.0 / 124;
                int[][] chords = [[60, 64, 67], [57, 60, 64], [53, 57, 60], [55, 59, 62]];
                for (int b = 0; b < 4; b++)
                {
                    Note(buf, b * spb * 1.5, 0.15, 36, Inst.Kick, 0.6f, rng, false);
                    Note(buf, b * spb * 1.5 + spb * 0.75, 0.05, 90, Inst.Hat, 0.3f, rng, false);
                    foreach (var n in chords[b]) Note(buf, b * spb * 1.5, spb * 1.2, n + 12, Inst.DiscoSynth, 0.2f, rng, false);
                    Note(buf, b * spb * 1.5, spb * 0.6, chords[b][0] - 12, Inst.Bass, 0.4f, rng, false);
                    Note(buf, b * spb * 1.5 + spb * 0.75, spb * 0.6, chords[b][0], Inst.Bass, 0.3f, rng, false);
                }
                for (int i = 0; i < 16; i++) Note(buf, 1.8 + i * 0.05, 0.2, 84 + (i * 5) % 17, Inst.Chime, 0.12f, rng, false);
                break;
            case Sfx.GameOver:
                buf = B(4.0);
                foreach (var n in new[] { 38, 45, 50, 53 }) Note(buf, 0, 2.5, n, Inst.Organ, 0.25f, rng, false);
                Note(buf, 0.0, 3, 26, Inst.Bell, 0.3f, rng, false);
                buf = Reverb(buf, 0.5f, 0.88f, false);
                break;
            case Sfx.EnemyShot:
                buf = B(0.3);
                Sweep(buf, 0, 0.2, 300, 150, 0.3f, square: true);
                Noise(buf, 0, 0.1, 0.2f, rng, lowpass: 0.1f);
                break;
            default:
                buf = B(0.1);
                break;
        }
        return buf;
    }

    private static void Sweep(float[] buf, double start, double dur, float f0, float f1, float vol, bool square)
    {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        double ph = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = i / (float)n;
            float f = f0 + (f1 - f0) * t;
            ph += f / Rate;
            float v = square ? ((ph % 1) < 0.5 ? 1 : -1) * 0.6f : MathF.Sin((float)(ph * Math.Tau));
            buf[s0 + i] += v * vol * (1 - t) * MathF.Min(1, i / 60f);
        }
    }

    private static void Noise(float[] buf, double start, double dur, float vol, Random rng, float lowpass, bool sweepDown = false)
    {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        float lp = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = i / (float)n;
            float k = sweepDown ? lowpass * (1 - t * 0.8f) : lowpass;
            lp += ((float)rng.NextDouble() * 2 - 1 - lp) * k;
            buf[s0 + i] += lp * vol * (1 - t);
        }
    }
}
