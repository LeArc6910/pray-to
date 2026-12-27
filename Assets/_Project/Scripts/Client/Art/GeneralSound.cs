using System.Collections.Generic;

namespace Game.Client
{
    // The mad general's company of ghosts as it is heard (Docs/BossRemake.md 4): the war drum each step falls on, the
    // horn of an order that turns it, a rank's spears, its archers and its shields.
    static partial class SoundArt
    {
        // A great skin struck in the next valley: deep and round, the stick just heard, a long hollow after it.
        internal static float[] GhostDrum()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.42f, 128, 46, 1, decay: 4));
            parts.Add(Tone(Wave.Triangle, 0, 0.2f, 190, 84, 0.45f, decay: 7));
            parts.Add(Noise(0, 0.05f, 0.7f, 0.5f, decay: 9, seed: 1801));
            parts.Add(Tone(Wave.Sine, 0.1f, 0.5f, 62, 50, 0.4f, attack: 0.05f, decay: 3));
            return Mix(parts, 0.95f);
        }

        // A cracked war horn, two notes the wrong way up, with breath in it.
        internal static float[] GhostOrder()
        {
            var parts = new List<Part>();
            foreach (var (at, seconds, note) in new[] { (0f, 0.2f, 196f), (0.17f, 0.46f, 277f) })
            {
                parts.Add(Tone(Wave.Saw, at, seconds, note * 0.96f, note, 0.42f, attack: 0.03f, decay: 1.6f));
                parts.Add(Tone(Wave.Triangle, at, seconds, note * 1.49f, note * 1.5f, 0.24f, attack: 0.04f, decay: 2));
                parts.Add(Tone(Wave.Sine, at, seconds, note / 2, note / 2, 0.4f, attack: 0.03f, decay: 1.6f));
            }
            parts.Add(Noise(0, 0.6f, 0.16f, 0.35f, attack: 0.1f, decay: 2, seed: 1811));
            return Mix(parts, 0.7f);
        }

        // A rank's spears run out as one: many small slides and the knock of the heads, a grunt of dead men under it.
        internal static float[] GhostSpears()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 4; i++)
            {
                float at = 0.018f * i;
                parts.Add(Swish(at, 0.15f, 0.7f, 900, 4600 - 350 * i, 1200, 1821 + i, q: 1.8f, crest: 0.45f));
                parts.Add(Tone(Wave.Triangle, at + 0.05f, 0.05f, 900 + 130 * i, 700 + 100 * i, 0.16f, attack: 0.001f, decay: 7));
            }
            parts.Add(Tone(Wave.Saw, 0, 0.18f, 118, 82, 0.35f, attack: 0.02f, decay: 5));
            return Mix(parts, 0.75f);
        }

        // Strings let go together, the flight, and heads going into the floor one after another.
        internal static float[] GhostVolley()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.12f, 300, 130, 0.5f, decay: 8));
            parts.Add(Noise(0, 0.22f, 0.45f, 0.8f, attack: 0.04f, decay: 5, seed: 1831));
            for (int i = 0; i < 6; i++)
            {
                parts.Add(Noise(0.04f + 0.027f * i, 0.05f, 0.6f, 0.3f, decay: 9, seed: 1841 + i));
                parts.Add(Tone(Wave.Sine, 0.04f + 0.027f * i, 0.08f, 210 - 9 * i, 110, 0.35f, decay: 8));
            }
            return Mix(parts, 0.8f);
        }

        // Two walls of iron shut on each other: the blow, the plates ringing, a grind along the rims.
        internal static float[] GhostShut()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.35f, 150, 42, 1, decay: 5));
            parts.Add(Noise(0, 0.09f, 1, 0.6f, decay: 8, seed: 1851));
            foreach (float note in new[] { 331f, 487f, 742f, 1130f }) parts.Add(Tone(Wave.Triangle, 0.005f, 0.5f, note, note * 0.985f, 0.17f, decay: 5));
            parts.Add(Noise(0.09f, 0.3f, 0.28f, 0.7f, attack: 0.03f, decay: 4, seed: 1852));
            return Mix(parts, 0.95f);
        }
    }
}
