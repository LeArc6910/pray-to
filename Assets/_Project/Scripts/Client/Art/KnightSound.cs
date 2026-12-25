using System.Collections.Generic;

namespace Game.Client
{
    // The black knight's own sounds on his beats (Docs/BossRemake.md 4.1): stone splitting away from under the hammer, a
    // floor's worth of flagstones let go and landing, and the split torn open from one end to the other.
    static partial class SoundArt
    {
        // The hammer's blow, short and dry, then the crack running off through the stone.
        internal static float[] KnightCrack()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 105, 42, 0.8f, decay: 4));
            parts.Add(Noise(0, 0.16f, 0.6f, 0.3f, decay: 6, seed: 1501));
            for (int i = 0; i < 9; i++)
            {
                float at = 0.05f + i * 0.026f + (i * 7 % 3) * 0.007f;
                parts.Add(Noise(at, 0.045f, 0.5f - i * 0.035f, 0.85f, decay: 9, seed: 1502 + i));
                parts.Add(Tone(Wave.Triangle, at, 0.05f, 620 - i * 38, 210, 0.16f, decay: 8));
            }
            return Mix(parts, 0.85f);
        }

        // Slabs of stone dropping a hand's breadth and grinding against each other as they settle.
        internal static float[] KnightSlab()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.5f, 70, 30, 1, decay: 4));
            parts.Add(Tone(Wave.Square, 0, 0.16f, 88, 44, 0.12f, decay: 6));
            parts.Add(Noise(0, 0.3f, 0.7f, 0.14f, decay: 5, seed: 1515));
            for (int i = 0; i < 4; i++) parts.Add(Noise(0.07f + i * 0.075f, 0.12f, 0.36f - i * 0.06f, 0.24f, attack: 0.05f, decay: 6, seed: 1516 + i));
            return Mix(parts, 0.95f);
        }

        // Torn open: a rip rising out of the deep along its length, and rubble coming down after it.
        internal static float[] KnightFault()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Saw, 0, 0.34f, 46, 128, 0.32f, attack: 0.08f, decay: 3));
            parts.Add(Tone(Wave.Sine, 0.02f, 0.6f, 84, 33, 0.95f, decay: 4));
            parts.Add(Noise(0, 0.42f, 0.8f, 0.22f, attack: 0.04f, decay: 4, seed: 1531));
            parts.Add(Noise(0.03f, 0.2f, 0.42f, 0.75f, decay: 5, seed: 1532));
            for (int i = 0; i < 7; i++) parts.Add(Noise(0.24f + i * 0.055f, 0.06f, 0.3f - i * 0.03f, 0.5f, decay: 8, seed: 1533 + i));
            return Mix(parts, 0.95f);
        }
    }
}
