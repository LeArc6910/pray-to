using System.Collections.Generic;

namespace Game.Client
{
    // The shrine samurai's own sounds on her beats (Docs/BossRemake.md 4.4): the blade through the air, the blade drawn
    // slowly home along the scabbard, the guard's click, and a cut coming apart.
    static partial class SoundArt
    {
        // Thin and high, with nothing struck at the end of it: what it cut has not noticed yet.
        internal static float[] SamuraiCutAir()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.13f, 0.5f, 0.92f, attack: 0.02f, decay: 7, seed: 1601));
            parts.Add(Tone(Wave.Sine, 0.01f, 0.5f, 2350, 2290, 0.2f, decay: 5));
            parts.Add(Tone(Wave.Sine, 0.01f, 0.42f, 3530, 3470, 0.1f, decay: 6));
            parts.Add(Tone(Wave.Triangle, 0, 0.09f, 1500, 520, 0.2f, decay: 6));
            return Mix(parts, 0.7f);
        }

        // Steel along lacquered wood, rising as the last of it goes in.
        internal static float[] SamuraiSlide()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.62f, 0.34f, 0.7f, attack: 0.3f, decay: 1.2f, seed: 1611));
            parts.Add(Tone(Wave.Sine, 0.04f, 0.56f, 1180, 1960, 0.09f, attack: 0.3f, decay: 1.4f));
            for (int i = 0; i < 6; i++) parts.Add(Noise(0.08f + i * 0.085f, 0.03f, 0.13f, 0.9f, decay: 9, seed: 1612 + i));
            return Mix(parts, 0.6f);
        }

        // The guard against the scabbard's mouth: two dry clicks as one, and a small bell of steel after.
        internal static float[] SamuraiClick()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.025f, 0.9f, 0.95f, decay: 10, seed: 1621));
            parts.Add(Tone(Wave.Triangle, 0, 0.05f, 1240, 620, 0.6f, decay: 9));
            parts.Add(Noise(0.03f, 0.03f, 0.6f, 0.6f, decay: 10, seed: 1622));
            parts.Add(Tone(Wave.Triangle, 0.03f, 0.07f, 540, 300, 0.5f, decay: 8));
            parts.Add(Tone(Wave.Sine, 0.03f, 0.7f, 2960, 2940, 0.12f, decay: 5));
            return Mix(parts, 0.9f);
        }

        // A cut coming apart: the tear, a low blow under it, and the small ones inside it like glass.
        internal static float[] SamuraiOpen()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.34f, 128, 46, 0.85f, decay: 5));
            parts.Add(Noise(0, 0.22f, 0.7f, 0.62f, decay: 5, seed: 1631));
            parts.Add(Tone(Wave.Saw, 0, 0.12f, 900, 240, 0.16f, decay: 6));
            for (int i = 0; i < 6; i++) parts.Add(Tone(Wave.Sine, 0.03f + i * 0.022f, 0.2f, 2100 + 290 * (i * 5 % 6), 2000 + 290 * (i * 5 % 6), 0.09f, decay: 7));
            return Mix(parts, 0.85f);
        }
    }
}
