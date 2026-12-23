using System.Collections.Generic;

namespace Game.Client
{
    // The antlion's own sounds on its beats (Docs/BossRemake.md 4): sand let go on the slope, sand coming to rest, and the
    // jaws drawn shut through it.
    static partial class SoundArt
    {
        // Let go: a dry hiss that opens and runs on, grains ticking over one another in it.
        internal static float[] AntlionSlide()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.9f, 0.42f, 0.78f, attack: 0.22f, decay: 2.2f, seed: 3101));
            parts.Add(Noise(0.08f, 0.8f, 0.3f, 0.4f, attack: 0.3f, decay: 2.5f, seed: 3102));
            for (int i = 0; i < 12; i++) parts.Add(Noise(0.1f + i * 0.058f + 0.013f * (i * 5 % 3), 0.02f, 0.2f, 0.95f, decay: 9, seed: 3103 + i));
            parts.Add(Tone(Wave.Sine, 0.05f, 0.7f, 62, 50, 0.22f, attack: 0.25f, decay: 2.5f));
            return Mix(parts, 0.6f);
        }

        // Come to rest: the soft weight of it all at once, then what is behind it still pouring over.
        internal static float[] AntlionSlump()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.32f, 96, 40, 0.95f, decay: 6));
            parts.Add(Noise(0, 0.12f, 0.7f, 0.18f, decay: 7, seed: 3121));
            parts.Add(Noise(0.03f, 0.55f, 0.5f, 0.7f, attack: 0.03f, decay: 4, seed: 3122));
            for (int i = 0; i < 6; i++) parts.Add(Noise(0.2f + i * 0.055f, 0.03f, 0.2f - i * 0.025f, 0.9f, decay: 8, seed: 3123 + i));
            return Mix(parts, 0.85f);
        }

        // The two sickles drawn past one another through the sand: a double rasp, a hard clack where they meet.
        internal static float[] AntlionShears()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 2; i++) parts.Add(Noise(i * 0.03f, 0.1f, 0.45f, 0.6f + 0.2f * i, attack: 0.03f, decay: 4, seed: 3141 + i));
            parts.Add(Noise(0.08f, 0.05f, 0.8f, 0.85f, decay: 9, seed: 3143));
            parts.Add(Tone(Wave.Triangle, 0.08f, 0.09f, 340, 190, 0.6f, decay: 8));
            parts.Add(Tone(Wave.Square, 0.085f, 0.05f, 610, 420, 0.18f, decay: 9));
            parts.Add(Tone(Wave.Sine, 0.08f, 0.22f, 120, 52, 0.7f, decay: 6));
            return Mix(parts, 0.85f);
        }
    }
}
