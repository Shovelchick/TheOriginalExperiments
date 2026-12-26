namespace Aetherfall.Client.Audio;

/// <summary>Music and effects for both presentation modes, written as code.</summary>
internal static class Score
{
    // The original Aetherfall progression and melody (D minor), kept as the series leitmotif.
    private static readonly int[][] Theme =
    [
        [38, 57, 62, 65], [34, 53, 58, 62], [41, 57, 60, 65], [36, 55, 60, 64],
        [38, 57, 62, 65], [34, 53, 58, 62], [43, 55, 58, 62], [45, 57, 61, 64],
    ];
    private static readonly int[] Melody = [74, 81, 77, 76, 72, 77, 76, 72, 76, 81, 79, 74, 74, 79, 76, 73];

    // ------------------------------------------------------------------ fancy

    /// <summary>Title overture: harp alone, then the horns take the theme, then choir and full orchestra.</summary>
    public static byte[] Title()
    {
        const double bar = 4 * 60 / 72.0, beat = bar / 4;
        var s = new Synth(bar * 24, loop: true);
        for (int b = 0; b < 24; b++)
        {
            int section = b / 8;
            var c = Theme[b % 8];
            double t = b * bar;
            s.Strings(t, bar, c[0], 0.22, -0.1f, 0.6, 700);
            for (int v = 1; v < 4; v++) s.Strings(t, bar, c[v], 0.07 + section * 0.012, (v - 2) * 0.45f, 0.8, 1500 + section * 700);
            for (int n = 0; n < 8; n++)
                s.Harp(t + n * beat / 2, c[1 + new[] { 0, 1, 2, 1, 2, 0, 2, 1 }[n]] + (n is 2 or 4 or 6 ? 12 : 0), section == 2 ? 0.09 : 0.16, 0.4f - n * 0.1f);
            int m1 = Melody[b % 8 * 2], m2 = Melody[b % 8 * 2 + 1];
            if (section == 0 && b >= 4) { s.Flute(t, beat * 1.9, m1, 0.07, 0.25f); s.Flute(t + beat * 2, beat * 1.9, m2, 0.07, 0.25f); }
            if (section >= 1)
            {
                s.Horn(t, beat * 2.4, m1 - 12, 0.2, -0.25f);
                s.Horn(t + beat * 2.5, beat * 1.4, m2 - 12, 0.18, -0.25f);
                s.Drum(t, 38, 0.34, 0, 3.5);
                if (b % 2 == 1) s.Drum(t + beat * 3.5, 33, 0.2, 0.2f, 5);
            }
            if (section == 2)
            {
                s.Choir(t, bar, c[2] + 12, 0.09, -0.4f);
                s.Choir(t, bar, c[3], 0.08, 0.4f);
                s.Strings(t, beat * 1.9, m1, 0.09, 0.3f, 0.2, 4200);
                s.Strings(t + beat * 2, beat * 1.9, m2, 0.09, 0.3f, 0.2, 4200);
                s.Strings(t, bar, c[0] - 12, 0.16, 0, 0.3, 500);
                s.Drum(t + beat * 2, 38, 0.24, -0.2f, 4);
            }
            if (b % 8 == 7) { s.Wash(t + beat * 1, beat * 3, 2.2, 0.16, 3000, 11000, 0.1f, 0.6); for (int r = 0; r < 8; r++) s.Drum(t + beat * 2 + r * beat / 4, 36, 0.08 + r * 0.025, 0, 9); }
            if (b % 8 == 0) s.Bell(t, c[1] + 24, 0.05, 0.5f, 4);
        }
        return s.Render(0.82f, 0.62f, 0.86f);
    }

    /// <summary>Duel music: low string ostinato and war drums that build and fall back over 32 bars.</summary>
    public static byte[] Battle()
    {
        const double bar = 4 * 60 / 96.0, beat = bar / 4;
        var s = new Synth(bar * 32, loop: true);
        int[] ost = [0, 0, 12, 0, 7, 0, 10, 7];
        for (int b = 0; b < 32; b++)
        {
            int section = b / 8;
            var c = Theme[(section == 2 ? b + 4 : b) % 8];
            double t = b * bar;
            double heat = section switch { 0 => 0.55, 1 => 0.8, 2 => 1.0, _ => 0.45 };
            for (int n = 0; n < 8; n++)
                s.Strings(t + n * beat / 2, beat * 0.22, c[0] + ost[n], (n % 4 == 0 ? 0.2 : 0.13) * heat, -0.2f, 0.015, 900 + section * 300);
            for (int v = 1; v < 4; v++) s.Strings(t, bar, c[v], 0.045, (v - 2) * 0.6f, 1.0, 1300);
            if (section is 1 or 2)
            {
                s.Drum(t, 36, 0.42 * heat, -0.15f, 5);
                s.Drum(t + beat * 1.5, 43, 0.2 * heat, 0.35f, 9);
                s.Drum(t + beat * 2, 36, 0.3 * heat, -0.15f, 5);
                s.Drum(t + beat * 3, 45, 0.15 * heat, 0.3f, 10);
                s.Drum(t + beat * 3.5, 45, 0.2 * heat, 0.3f, 10);
            }
            else s.Drum(t, 33, 0.22, 0, 3);
            if (section == 1 && b % 2 == 0) { s.Flute(t + beat, beat * 2, Melody[b % 16], 0.06, 0.35f); s.Flute(t + bar, beat * 3, Melody[(b + 1) % 16], 0.055, 0.35f); }
            if (section == 2)
            {
                s.Horn(t, beat * 1.4, Melody[b % 8 * 2] - 12, 0.17, 0.25f);
                s.Horn(t + beat * 1.5, beat * 2.2, Melody[b % 8 * 2 + 1] - 12, 0.15, 0.25f);
                if (b % 2 == 0) s.Choir(t, bar * 2 - 0.3, c[2] + 12, 0.075, -0.3f);
            }
            if (section is 0 or 3)
                for (int n = 0; n < 4; n++) s.Harp(t + n * beat + beat / 2, c[1 + (n + b) % 3] + 12, 0.09, 0.3f);
            if (b % 8 == 7) s.Wash(t + beat, beat * 3, 1.6, section == 2 ? 0.1 : 0.17, 2500, 10000, 0, 0.5);
        }
        return s.Render(0.75f, 0.45f, 0.82f);
    }

    public static byte[] Effect(Cue cue)
    {
        var s = new Synth(cue is Cue.Victory or Cue.Defeat ? 6 : cue is Cue.Fanfare or Cue.Quake ? 3.2 : 1.9, loop: false);
        switch (cue)
        {
            case Cue.Navigate: s.Harp(0, 81, 0.5, 0, 0.6); s.Harp(0.03, 88, 0.3, 0, 0.6); break;
            case Cue.Card: s.Wash(0, 0.04, 0.16, 0.7, 900, 6000, 0, 0.2); s.Drum(0.1, 48, 0.35, 0, 18); s.Bell(0.1, 86, 0.08, 0, 0.8); break;
            case Cue.Draw: s.Wash(0, 0.06, 0.14, 0.55, 1800, 8000, 0, 0.2, 1); break;
            case Cue.Shard: foreach (var (n, i) in new[] { 74, 81, 86, 93 }.Select((n, i) => (n, i))) s.Bell(i * 0.07, n, 0.22, (i - 1.5f) * 0.3f, 1.5); s.Drum(0, 38, 0.3, 0, 8); break;
            case Cue.Clash: s.Drum(0, 36, 0.9, 0, 9); s.Wash(0, 0.005, 0.25, 0.9, 1200, 7000); s.Bell(0, 59, 0.3, -0.2f, 0.9); s.Bell(0.01, 66, 0.2, 0.2f, 0.7); break;
            case Cue.Fire: s.Wash(0, 0.18, 1.1, 1.0, 150, 2600, 0, 0.3, 1.5); for (int i = 0; i < 26; i++) s.Wash(0.1 + i * 0.045 + i % 3 * 0.011, 0.002, 0.03, 0.5, 2000, 9000, (i % 5 - 2) * 0.3f); s.Drum(0.16, 31, 0.6, 0, 5); break;
            case Cue.Water: s.Wash(0, 0.45, 1.0, 1.0, 300, 3200, -0.2f, 0.5, -0.6); for (int i = 0; i < 9; i++) s.Sweep(0.3 + i * 0.09, 0.08, 500 + i * 130 % 700, 1300 + i * 90 % 600, 0.14, false, (i % 3 - 1) * 0.5f, 0.6); break;
            case Cue.Nature: for (int i = 0; i < 7; i++) s.Harp(i * 0.06, 50 + new[] { 0, 7, 12, 15, 19, 24, 27 }[i], 0.5, (i - 3) * 0.2f, 1.2); s.Wash(0, 0.3, 0.8, 0.35, 500, 2500); s.Drum(0, 40, 0.4, 0, 7); break;
            case Cue.Death: s.Choir(0, 0.7, 50, 0.35, -0.3f); s.Choir(0, 0.7, 51, 0.3, 0.3f); s.Sweep(0, 1.3, 380, 60, 0.3, false, 0, 0.7); s.Bell(0.05, 46, 0.35, 0, 1.6); break;
            case Cue.Light: foreach (var n in new[] { 62, 69, 74, 78 }) s.Choir(0, 0.7, n, 0.2, (n - 70) * 0.05f); for (int i = 0; i < 5; i++) s.Bell(i * 0.08, 86 + i * 3, 0.14, (i - 2) * 0.3f, 1.3); break;
            case Cue.Rift: s.Sweep(0, 0.9, 60, 900, 0.3, false, -0.5f, 0.7); s.Sweep(0.05, 0.9, 63, 850, 0.3, false, 0.5f, 0.7); s.Sweep(0.8, 0.7, 1400, 40, 0.35); s.Wash(0.5, 0.35, 0.5, 0.6, 200, 4000, 0, 0.6, 2); s.Drum(0.85, 29, 0.8, 0, 4); break;
            case Cue.Quake: s.Drum(0, 28, 1.0, 0, 2.6); s.Drum(0.16, 31, 0.7, -0.4f, 3.5); s.Drum(0.34, 26, 0.8, 0.4f, 3); s.Wash(0, 0.08, 2.2, 1.0, 30, 500, 0, 0.5); s.Wash(0, 0.01, 0.5, 0.6, 1000, 6000); break;
            case Cue.Fanfare: s.Wash(0, 0.45, 1.4, 0.35, 3000, 11000); foreach (var n in new[] { 50, 57, 62, 66 }) s.Horn(0.45, 1.5, n, 0.2, (n - 58) * 0.05f); s.Horn(0.05, 0.14, 57, 0.25); s.Horn(0.22, 0.16, 62, 0.25); s.Drum(0.45, 33, 0.8, 0, 3); foreach (var n in new[] { 74, 78, 81 }) s.Choir(0.45, 1.3, n, 0.12); break;
            case Cue.Victory:
                for (int i = 0; i < 4; i++) { s.Horn(i * 0.22, i == 3 ? 2.6 : 0.18, new[] { 62, 66, 69, 74 }[i], 0.24); s.Drum(i * 0.22, 38, 0.4, 0, 5); }
                foreach (var n in new[] { 50, 57, 66 }) s.Strings(0.66, 2.8, n, 0.18, (n - 58) * 0.06f, 0.2, 3000);
                s.Choir(0.66, 2.6, 74, 0.2); s.Choir(0.66, 2.6, 78, 0.15, 0.3f); s.Wash(0.3, 0.36, 2.4, 0.3, 3000, 11000); break;
            case Cue.Defeat:
                foreach (var (n, i) in new[] { 62, 60, 58, 57 }.Select((n, i) => (n, i))) { s.Strings(i * 0.8, 0.9, n, 0.25, -0.2f, 0.15, 1500); s.Strings(i * 0.8, 0.9, n - 12, 0.25, 0.2f, 0.15, 900); }
                s.Drum(0, 30, 0.6, 0, 2.5); s.Drum(2.4, 26, 0.7, 0, 2); s.Choir(2.4, 1.8, 50, 0.25); break;
        }
        return s.Render(cue is Cue.Navigate or Cue.Draw ? 0.45f : 0.85f, 0.5f, 0.83f);
    }

    // ------------------------------------------------------------------ procedural (chip)

    public static byte[] ChipTitle() => ChipSong(120, 16, drums: false);
    public static byte[] ChipBattle() => ChipSong(140, 32, drums: true);

    private static byte[] ChipSong(double bpm, int bars, bool drums)
    {
        double bar = 4 * 60 / bpm, step = bar / 16;
        var s = new Synth(bar * bars, loop: true);
        for (int b = 0; b < bars; b++)
        {
            var c = Theme[b % 8];
            double t = b * bar;
            for (int n = 0; n < 16; n++)
            {
                if (n % 2 == 0) s.Chip(t + n * step, step * 1.6, c[0] + (n % 4 == 2 ? 12 : 0), 0.2, 0);
                s.Chip(t + n * step, step * 0.8, c[1 + (n % 3)] + (n / 3 % 2) * 12, 0.045, 0.125, n % 2 == 0 ? -0.5f : 0.5f);
                if (!drums) continue;
                if (n % 8 == 0) s.Sweep(t + n * step, 0.09, 180, 45, 0.45, false, 0, 0);
                if (n % 8 == 4) s.ChipNoise(t + n * step, 0.1, 0.13);
                if (n % 2 == 1) s.ChipNoise(t + n * step, 0.025, 0.05, 1);
            }
            if (!drums || b % 16 >= 4)
            {
                s.Chip(t, bar * 0.45, Melody[b % 8 * 2], 0.1, b % 16 >= 8 ? 0.25 : 0.5);
                s.Chip(t + bar / 2, bar * 0.45, Melody[b % 8 * 2 + 1], 0.1, b % 16 >= 8 ? 0.25 : 0.5);
            }
        }
        return s.Render(0.55f, 0.15f, 0.7f);
    }

    public static byte[] ChipEffect(Cue cue)
    {
        var s = new Synth(cue is Cue.Victory or Cue.Defeat ? 2.4 : cue is Cue.Fanfare or Cue.Quake ? 1.4 : 0.8, loop: false);
        void Arp(double gap, double len, double duty, params int[] notes) { for (int i = 0; i < notes.Length; i++) s.Chip(i * gap, len, notes[i], 0.5, duty); }
        switch (cue)
        {
            case Cue.Navigate: Arp(0.04, 0.05, 0.25, 81, 88); break;
            case Cue.Card: Arp(0.035, 0.06, 0.5, 62, 69, 74); s.ChipNoise(0, 0.05, 0.3, 3); break;
            case Cue.Draw: s.Sweep(0, 0.14, 500, 1400, 0.4, true); break;
            case Cue.Shard: Arp(0.06, 0.12, 0.125, 74, 81, 86, 93, 98); break;
            case Cue.Clash: s.ChipNoise(0, 0.28, 0.8, 10); s.Sweep(0, 0.2, 320, 50, 0.6, true); break;
            case Cue.Fire: for (int i = 0; i < 6; i++) s.ChipNoise(i * 0.07, 0.14, 0.6 - i * 0.07, 4 + i * 5); s.Sweep(0, 0.4, 220, 70, 0.3, true); break;
            case Cue.Water: for (int i = 0; i < 7; i++) s.Sweep(i * 0.07, 0.09, 300 + i * 60, 900 + i * 90, 0.4, true); break;
            case Cue.Nature: Arp(0.06, 0.1, 0, 50, 57, 62, 65, 69, 74, 77); break;
            case Cue.Death: Arp(0.11, 0.14, 0.25, 62, 61, 56, 55, 50, 44); break;
            case Cue.Light: Arp(0.05, 0.3, 0.5, 74, 78, 81, 86); break;
            case Cue.Rift: s.Sweep(0, 0.4, 80, 1500, 0.4, true); s.Sweep(0.38, 0.4, 1600, 50, 0.4, true); break;
            case Cue.Quake: s.ChipNoise(0, 1.1, 0.9, 40); s.Sweep(0, 0.9, 110, 30, 0.6, true); break;
            case Cue.Fanfare: Arp(0.11, 0.12, 0.25, 62, 66, 69); s.Chip(0.33, 0.8, 74, 0.5, 0.25); s.Chip(0.33, 0.8, 66, 0.35, 0.5); break;
            case Cue.Victory: Arp(0.14, 0.15, 0.25, 62, 66, 69, 74, 69, 74); s.Chip(0.84, 1.3, 78, 0.45, 0.25); s.Chip(0.84, 1.3, 50, 0.5, 0); break;
            case Cue.Defeat: Arp(0.32, 0.35, 0.5, 62, 58, 57, 50); s.Chip(1.28, 1.0, 38, 0.6, 0); break;
        }
        return s.Render(cue is Cue.Navigate or Cue.Draw ? 0.25f : 0.5f, 0.1f, 0.7f);
    }
}
