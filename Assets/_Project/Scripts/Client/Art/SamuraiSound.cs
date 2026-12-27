using System.Collections.Generic;

namespace Game.Client
{
    // The shrine samurai's own sounds on her beats (Docs/BossRemake.md 4.4): the blade through the air, the blade drawn
    // slowly home along the scabbard, the guard's click, and a cut coming apart.
    static partial class SoundArt
    {
        // One stroke and it is past: air parted, no note after it. What it cut has not noticed yet.
        internal static float[] SamuraiCutAir()
        {
            var parts = new List<Part>();
            Cut(parts, 0, 0.9f, 1601, weight: 0.15f, bright: 1.08f);
            parts.Add(Swish(0.02f, 0.2f, 0.3f, 2400, 1500, 420, 1603, q: 0.8f, crest: 0.2f));
            return Mix(parts, 0.8f);
        }

        // Steel along lacquered wood, the grain of it under the blade as the last of it goes in.
        internal static float[] SamuraiSlide()
        {
            var parts = new List<Part>();
            Scrape(parts, 0, 0.62f, 0.5f, 1500, 2900, 1611);
            for (int i = 0; i < 6; i++) parts.Add(Noise(0.08f + i * 0.085f, 0.03f, 0.13f, 0.9f, decay: 9, seed: 1612 + i));
            return Mix(parts, 0.55f);
        }

        // The guard against the scabbard's mouth: two dry clacks as one, and the hush after them left alone.
        internal static float[] SamuraiClick()
        {
            var parts = new List<Part>();
            Clack(parts, 0, 0.7f, 1621);
            Clack(parts, 0.034f, 0.9f, 1622);
            parts.Add(Tone(Wave.Sine, 0.034f, 0.12f, 190, 90, 0.4f, attack: 0.002f, decay: 6));
            return Mix(parts, 0.9f);
        }

        // A cut coming apart: the tear, a low blow under it, and what was cut flung out in small hard pieces.
        internal static float[] SamuraiOpen()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.34f, 128, 46, 0.85f, decay: 5));
            parts.Add(Swish(0, 0.26f, 0.9f, 3800, 4600, 420, 1631, q: 0.9f, crest: 0.05f));
            parts.Add(Noise(0, 0.05f, 0.6f, 0.9f, attack: 0.001f, decay: 8, seed: 1632));
            parts.Add(Tone(Wave.Saw, 0, 0.12f, 900, 240, 0.14f, decay: 6));
            Splinters(parts, 0.04f, 0.16f, 6, 0.22f, 2300, 1633);
            return Mix(parts, 0.85f);
        }
    }
}
