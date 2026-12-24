using System.Collections.Generic;

namespace Game.Client
{
    // The lava titan's own sounds on its beats (Docs/Bosses.md 용암 거인): a boulder driven into the floor, its heat rolling
    // out over the hall, a stone bursting under it, and one bowled.
    static partial class SoundArt
    {
        // A great weight landing: the blow deep under everything, the stone's own knock, gravel settling.
        internal static float[] TitanBoulder()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.55f, 78, 27, 1, decay: 4));
            parts.Add(Tone(Wave.Triangle, 0, 0.09f, 240, 90, 0.34f, decay: 7));
            parts.Add(Noise(0, 0.22f, 0.7f, 0.2f, decay: 6, seed: 1601));
            for (int i = 0; i < 6; i++) parts.Add(Noise(0.1f + i * 0.048f, 0.05f, 0.3f - i * 0.04f, 0.45f, decay: 8, seed: 1602 + i));
            return Mix(parts, 0.95f);
        }

        // A furnace door thrown open: breath drawn in, then a long low roar rolling away.
        internal static float[] TitanHeat()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.14f, 0.3f, 0.6f, attack: 0.12f, decay: 3, seed: 1621));
            parts.Add(Noise(0.1f, 0.85f, 0.85f, 0.16f, attack: 0.05f, decay: 3, seed: 1622));
            parts.Add(Noise(0.12f, 0.5f, 0.3f, 0.5f, attack: 0.06f, decay: 4, seed: 1623));
            parts.Add(Tone(Wave.Sine, 0.1f, 0.8f, 62, 38, 0.8f, attack: 0.04f, decay: 3));
            parts.Add(Tone(Wave.Saw, 0.1f, 0.5f, 96, 52, 0.13f, attack: 0.05f, decay: 4));
            return Mix(parts, 0.95f);
        }

        // Stone too hot to hold: a sharp crack, and the pieces whistling off.
        internal static float[] TitanSplit()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.07f, 0.9f, 0.85f, decay: 8, seed: 1641));
            parts.Add(Tone(Wave.Triangle, 0, 0.12f, 420, 120, 0.4f, decay: 7));
            parts.Add(Tone(Wave.Sine, 0, 0.26f, 120, 46, 0.7f, decay: 5));
            for (int i = 0; i < 5; i++)
            {
                parts.Add(Tone(Wave.Sine, 0.04f + i * 0.03f, 0.13f, 1500 - i * 190, 720 - i * 80, 0.09f, attack: 0.01f, decay: 6));
                parts.Add(Noise(0.14f + i * 0.045f, 0.05f, 0.32f - i * 0.05f, 0.6f, decay: 8, seed: 1642 + i));
            }
            return Mix(parts, 0.85f);
        }

        // Its tread: the floor's own low note, and what was loose on it jumping.
        internal static float[] TitanStep()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.42f, 64, 25, 1, decay: 5));
            parts.Add(Noise(0, 0.12f, 0.35f, 0.14f, decay: 7, seed: 1681));
            for (int i = 0; i < 4; i++) parts.Add(Noise(0.09f + i * 0.055f, 0.04f, 0.18f - i * 0.035f, 0.5f, decay: 8, seed: 1682 + i));
            return Mix(parts, 0.9f);
        }

        // Thick lava let out: one deep gulp after another over a low roar, spitting.
        internal static float[] TitanFlow()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.75f, 0.6f, 0.13f, attack: 0.03f, decay: 3, seed: 1701));
            parts.Add(Tone(Wave.Sine, 0, 0.5f, 70, 36, 0.7f, attack: 0.02f, decay: 4));
            for (int i = 0; i < 5; i++)
            {
                float at = 0.03f + i * 0.095f;
                parts.Add(Tone(Wave.Sine, at, 0.1f, 95 + i % 2 * 30, 190 + i * 14, 0.5f - i * 0.07f, attack: 0.015f, decay: 5));
                parts.Add(Noise(at + 0.05f, 0.05f, 0.16f, 0.55f, decay: 7, seed: 1702 + i));
            }
            return Mix(parts, 0.9f);
        }

        // Lava setting: a long hiss drawn thin, and the crust ticking as it shrinks.
        internal static float[] TitanCool()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.8f, 0.4f, 0.8f, attack: 0.04f, decay: 4, seed: 1721));
            for (int i = 0; i < 7; i++) parts.Add(Tone(Wave.Triangle, 0.16f + i * 0.07f + i % 3 * 0.024f, 0.025f, 1250 - i * 90, 700, 0.16f, decay: 8));
            return Mix(parts, 0.55f);
        }

        // Bowled: a grinding that comes in turns, once for each time it goes over.
        internal static float[] TitanRoll()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.6f, 52, 40, 0.5f, attack: 0.03f, decay: 3));
            for (int i = 0; i < 6; i++)
            {
                float at = i * 0.085f;
                parts.Add(Tone(Wave.Sine, at, 0.11f, 92 - i * 5, 44, 0.7f - i * 0.07f, decay: 5));
                parts.Add(Noise(at, 0.09f, 0.5f - i * 0.05f, 0.22f, decay: 6, seed: 1661 + i));
            }
            return Mix(parts, 0.9f);
        }
    }
}
