using System.Collections.Generic;

namespace Game.Client
{
    // The cave warden's own sounds round its pillars (Docs/Bosses.md 동굴 수호자): one driven up, one giving at the foot,
    // one coming down along its length, a foot kicked loose, and one rolling over.
    static partial class SoundArt
    {
        // Stone shoved up through stone: a rising grind, then the knock of its standing.
        internal static float[] WardenRise()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.2f, 58, 128, 0.5f, attack: 0.02f, decay: 3));
            for (int i = 0; i < 5; i++) parts.Add(Noise(i * 0.034f, 0.05f, 0.34f + i * 0.05f, 0.24f + i * 0.05f, decay: 6, seed: 1701 + i));
            parts.Add(Tone(Wave.Sine, 0.17f, 0.4f, 96, 38, 0.95f, decay: 5));
            parts.Add(Noise(0.17f, 0.1f, 0.6f, 0.4f, decay: 8, seed: 1707));
            return Mix(parts, 0.9f);
        }

        // It gives: a slow groan bending down, and ticks of stone coming quicker and quicker.
        internal static float[] WardenCreak()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Saw, 0, 0.75f, 74, 47, 0.2f, attack: 0.1f, decay: 2));
            parts.Add(Tone(Wave.Triangle, 0.05f, 0.7f, 151, 92, 0.2f, attack: 0.12f, decay: 2));
            float at = 0;
            for (int i = 0; i < 8; i++)
            {
                parts.Add(Noise(at, 0.022f, 0.2f + i * 0.05f, 0.75f, decay: 9, seed: 1721 + i));
                at += 0.17f - i * 0.016f;
            }
            return Mix(parts, 0.7f);
        }

        // Down its whole length: the drums strike one after another away from the foot, and the dust after.
        internal static float[] WardenTopple()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.6f, 88, 30, 1, decay: 4));
            parts.Add(Noise(0, 0.12f, 0.8f, 0.5f, decay: 7, seed: 1741));
            for (int i = 0; i < 5; i++)
            {
                parts.Add(Tone(Wave.Triangle, 0.03f + i * 0.042f, 0.12f, 190 - i * 14, 70, 0.4f - i * 0.05f, decay: 7));
                parts.Add(Noise(0.03f + i * 0.042f, 0.07f, 0.5f - i * 0.06f, 0.36f, decay: 7, seed: 1742 + i));
            }
            parts.Add(Noise(0.1f, 0.6f, 0.34f, 0.12f, attack: 0.05f, decay: 3, seed: 1749));
            return Mix(parts, 0.95f);
        }

        // Its foot comes loose: a hard knock and stones skipping off.
        internal static float[] WardenHeel()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.22f, 148, 52, 0.9f, decay: 6));
            parts.Add(Tone(Wave.Triangle, 0, 0.06f, 520, 210, 0.36f, decay: 8));
            float at = 0.07f;
            for (int i = 0; i < 5; i++)
            {
                parts.Add(Tone(Wave.Triangle, at, 0.05f, 330 + i * 38, 180, 0.3f - i * 0.045f, decay: 8));
                parts.Add(Noise(at, 0.035f, 0.32f - i * 0.05f, 0.6f, decay: 8, seed: 1761 + i));
                at += 0.085f - i * 0.011f;
            }
            return Mix(parts, 0.85f);
        }

        // A long stone going over on its flutes: low knocks close together, slowing.
        internal static float[] WardenRoll()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.62f, 0.4f, 0.13f, attack: 0.05f, decay: 2, seed: 1781));
            float at = 0;
            for (int i = 0; i < 8; i++)
            {
                parts.Add(Tone(Wave.Sine, at, 0.09f, 112 - i * 4, 58, 0.62f - i * 0.05f, decay: 6));
                parts.Add(Noise(at, 0.04f, 0.32f - i * 0.03f, 0.3f, decay: 7, seed: 1782 + i));
                at += 0.052f + i * 0.007f;
            }
            return Mix(parts, 0.85f);
        }

        // Hauled over the floor: stone teeth on stone in three long pulls, and set down.
        internal static float[] WardenDrag()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 3; i++)
            {
                parts.Add(Noise(i * 0.15f, 0.2f, 0.46f + 0.06f * i, 0.2f + 0.03f * i, attack: 0.04f, decay: 3, seed: 1801 + i));
                parts.Add(Tone(Wave.Saw, i * 0.15f, 0.17f, 66 + 7 * i, 52, 0.22f, attack: 0.03f, decay: 3));
            }
            parts.Add(Tone(Wave.Sine, 0.46f, 0.3f, 92, 36, 0.85f, decay: 5));
            parts.Add(Noise(0.46f, 0.08f, 0.45f, 0.34f, decay: 8, seed: 1805));
            return Mix(parts, 0.85f);
        }

        // One breaks all along its length: a crack, then its drums coming apart and settling.
        internal static float[] WardenShatter()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.9f, 0.7f, decay: 9, seed: 1811));
            parts.Add(Tone(Wave.Sine, 0.01f, 0.4f, 104, 33, 0.9f, decay: 5));
            float at = 0.04f;
            for (int i = 0; i < 10; i++)
            {
                parts.Add(Tone(Wave.Triangle, at, 0.07f, 260 - i * 13, 110, 0.36f - i * 0.028f, decay: 8));
                parts.Add(Noise(at, 0.05f, 0.4f - i * 0.03f, 0.42f - i * 0.02f, decay: 7, seed: 1812 + i));
                at += 0.03f + i * 0.008f;
            }
            return Mix(parts, 0.9f);
        }
    }
}
