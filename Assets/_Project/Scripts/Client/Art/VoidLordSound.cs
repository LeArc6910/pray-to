using System.Collections.Generic;

namespace Game.Client
{
    // The void lord's own sounds at his doors (Docs/BossRemake.md 4): a thing drawn down into one, the same thing let out
    // of the other, the floor opened between the two, and the doors going to stand elsewhere.
    static partial class SoundArt
    {
        // Air and voice pulled away down a hole, faster and higher, and shut off.
        internal static float[] VoidDoorIn()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.34f, 0.55f, 0.35f, attack: 0.26f, decay: 1, seed: 1601));
            parts.Add(Tone(Wave.Sine, 0, 0.34f, 96, 420, 0.5f, attack: 0.2f, decay: 1));
            parts.Add(Tone(Wave.Triangle, 0.05f, 0.29f, 230, 990, 0.2f, attack: 0.2f, decay: 1));
            parts.Add(Tone(Wave.Sine, 0.34f, 0.2f, 180, 58, 0.8f, decay: 6));
            parts.Add(Noise(0.34f, 0.05f, 0.4f, 0.8f, decay: 9, seed: 1602));
            return Mix(parts, 0.75f);
        }

        // It comes back lower than it went in: a deep burst, a roar spreading over the floor, ice ringing after it.
        internal static float[] VoidDoorOut()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.6f, 148, 36, 1, decay: 4));
            parts.Add(Tone(Wave.Saw, 0, 0.3f, 210, 60, 0.22f, attack: 0.01f, decay: 5));
            parts.Add(Noise(0, 0.5f, 0.75f, 0.2f, attack: 0.02f, decay: 4, seed: 1611));
            parts.Add(Noise(0, 0.1f, 0.5f, 0.75f, decay: 8, seed: 1612));
            int[] rings = { 1480, 1975, 1318, 2349, 1760 };
            for (int i = 0; i < rings.Length; i++) parts.Add(Tone(Wave.Triangle, 0.1f + i * 0.055f, 0.2f, rings[i], rings[i] * 0.98f, 0.13f - i * 0.015f, decay: 6));
            return Mix(parts, 0.95f);
        }

        // Two notes drawn towards each other from the two doors until they beat, and break.
        internal static float[] VoidDoorRoad()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.3f, 98, 164, 0.4f, attack: 0.04f, decay: 1.5f));
            parts.Add(Tone(Wave.Triangle, 0, 0.3f, 262, 172, 0.4f, attack: 0.04f, decay: 1.5f));
            parts.Add(Tone(Wave.Sine, 0.18f, 0.55f, 120, 40, 0.95f, decay: 4));
            parts.Add(Noise(0.18f, 0.4f, 0.6f, 0.3f, attack: 0.02f, decay: 4, seed: 1621));
            parts.Add(Tone(Wave.Sine, 0.2f, 0.4f, 1560, 780, 0.12f, decay: 5));
            return Mix(parts, 0.9f);
        }

        // Quiet, under his wind-up: two soft knocks, away here, there again, a breath of glass between.
        internal static float[] VoidDoorShift()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.16f, 320, 130, 0.5f, decay: 5));
            parts.Add(Tone(Wave.Sine, 0.17f, 0.26f, 150, 300, 0.5f, attack: 0.01f, decay: 4));
            parts.Add(Tone(Wave.Triangle, 0.05f, 0.3f, 1180, 1570, 0.1f, attack: 0.08f, decay: 3));
            parts.Add(Noise(0, 0.32f, 0.14f, 0.5f, attack: 0.1f, decay: 3, seed: 1631));
            return Mix(parts, 0.55f);
        }
    }
}
