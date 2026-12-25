using System.Collections.Generic;

namespace Game.Client
{
    // The silk mother's own sounds on her beats (Docs/BossRemake.md 3): a barb driven in, the threads drawn tight, let fall,
    // and giving way.
    static partial class SoundArt
    {
        // A barb through the flagstone: a dry knock, its quiver, and the wet turn of silk about it.
        internal static float[] SilkPin()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.9f, 0.7f, decay: 8, seed: 1601));
            parts.Add(Tone(Wave.Sine, 0, 0.16f, 190, 70, 0.9f, decay: 5));
            parts.Add(Tone(Wave.Triangle, 0.02f, 0.22f, 540, 500, 0.3f, decay: 5, vibrato: 0.06f, vibratoRate: 34));
            parts.Add(Noise(0.06f, 0.14f, 0.4f, 0.3f, attack: 0.02f, decay: 5, seed: 1602));
            return Mix(parts, 0.65f);
        }

        // Drawn tight: the pitch climbing in small slips, a creak under it.
        internal static float[] SilkTaut()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.55f, 196, 415, 0.45f, attack: 0.12f, decay: 1.2f, vibrato: 0.02f, vibratoRate: 13));
            parts.Add(Tone(Wave.Sine, 0.05f, 0.5f, 392, 830, 0.18f, attack: 0.15f, decay: 1.4f));
            for (int i = 0; i < 6; i++) parts.Add(Noise(0.05f + i * 0.075f, 0.03f, 0.16f + i * 0.03f, 0.82f, decay: 8, seed: 1611 + i));
            return Mix(parts, 0.45f);
        }

        // Let fall: the whip's crack, the string ringing down.
        internal static float[] SilkLash()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.035f, 1, 0.92f, attack: 0.0005f, decay: 7, seed: 1621));
            parts.Add(Tone(Wave.Triangle, 0, 0.45f, 294, 208, 0.75f, attack: 0.001f, decay: 4, vibrato: 0.04f, vibratoRate: 21));
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 588, 416, 0.3f, attack: 0.001f, decay: 5));
            parts.Add(Tone(Wave.Sine, 0, 0.22f, 96, 48, 0.7f, decay: 5));
            return Mix(parts, 0.7f);
        }

        // Giving way: a tearing crack, the pitch gone out of it, and the ends whipping back one after another.
        internal static float[] SilkBreak()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 1, 0.9f, attack: 0.0005f, decay: 6, seed: 1631));
            parts.Add(Tone(Wave.Saw, 0, 0.12f, 1900, 240, 0.5f, attack: 0.0005f, decay: 5));
            parts.Add(Tone(Wave.Sine, 0, 0.4f, 110, 40, 0.95f, decay: 4));
            parts.Add(Tone(Wave.Triangle, 0.02f, 0.3f, 440, 110, 0.5f, attack: 0.002f, decay: 4, vibrato: 0.07f, vibratoRate: 25));
            for (int i = 0; i < 4; i++) parts.Add(Noise(0.09f + i * 0.055f, 0.05f, 0.42f - i * 0.08f, 0.85f, attack: 0.012f, decay: 7, seed: 1632 + i));
            return Mix(parts, 0.85f);
        }
    }
}
