using System.Collections.Generic;

namespace Game.Client
{
    // The crown wraith's own sounds about its crown (Docs/BossRemake.md 4): all of them one old ring of metal, struck,
    // spun, set down, sunk and shut, with the drowned under it.
    static partial class SoundArt
    {
        // The notes the crown rings at when it is struck: not in tune with each other, as a cracked bell's.
        static readonly float[] CrownNotes = { 523, 698, 1109, 1480 };

        static void CrownRings(List<Part> parts, float at, float seconds, float volume, float higher, float decay)
        {
            for (int i = 0; i < CrownNotes.Length; i++)
            {
                float note = CrownNotes[i] * higher;
                parts.Add(Tone(i == 0 ? Wave.Triangle : Wave.Sine, at, seconds * (1 - 0.13f * i), note, note * 0.995f, volume * (0.42f - 0.08f * i), decay: decay));
            }
        }

        // Lifted off a head: a scrape, and the ring let go.
        internal static float[] CrownLeaves()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.22f, 0.3f, 0.75f, attack: 0.12f, decay: 2, seed: 1701));
            CrownRings(parts, 0.14f, 1.0f, 0.75f, 0.84f, 3);
            parts.Add(Tone(Wave.Sine, 0.1f, 0.8f, 140, 262, 0.25f, attack: 0.3f, decay: 2));
            return Mix(parts, 0.7f);
        }

        // A stroke of lightning taken on the metal: the crack, then all of it singing.
        internal static float[] CrownStruck()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.07f, 1, 0.9f, decay: 9, seed: 1711));
            parts.Add(Noise(0.02f, 0.6f, 0.65f, 0.16f, decay: 4, seed: 1712));
            parts.Add(Tone(Wave.Saw, 0, 0.16f, 1900, 90, 0.35f, decay: 6));
            parts.Add(Tone(Wave.Sine, 0, 0.5f, 110, 38, 0.95f, decay: 4));
            CrownRings(parts, 0.03f, 0.9f, 0.6f, 1, 3.5f);
            return Mix(parts, 0.95f);
        }

        // Something thrown is turned aside on its rim: a bright glance and a whirr going off another way.
        internal static float[] CrownTurns()
        {
            var parts = new List<Part>();
            CrownRings(parts, 0, 0.55f, 0.85f, 1.34f, 5);
            parts.Add(Tone(Wave.Saw, 0, 0.26f, 420, 1500, 0.22f, attack: 0.01f, decay: 3));
            parts.Add(Noise(0.02f, 0.3f, 0.5f, 0.55f, attack: 0.02f, decay: 5, seed: 1721));
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 170, 60, 0.7f, decay: 5));
            return Mix(parts, 0.9f);
        }

        // A drowned hand up through wet stone, and shut.
        internal static float[] CrownHand()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.2f, 0.7f, 0.2f, attack: 0.03f, decay: 4, seed: 1731));
            parts.Add(Tone(Wave.Sine, 0, 0.24f, 62, 190, 0.8f, attack: 0.03f, decay: 3));
            parts.Add(Noise(0.2f, 0.06f, 0.7f, 0.7f, decay: 8, seed: 1732));
            parts.Add(Tone(Wave.Triangle, 0.2f, 0.2f, 210, 82, 0.55f, decay: 6));
            CrownRings(parts, 0.05f, 0.4f, 0.16f, 0.5f, 5);
            return Mix(parts, 0.85f);
        }

        // Grown wide and dropped on the floor: heavy metal, once, and the tide going out from it.
        internal static float[] CrownSits()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.7f, 104, 33, 1, decay: 3.5f));
            parts.Add(Noise(0, 0.05f, 0.8f, 0.8f, decay: 8, seed: 1741));
            CrownRings(parts, 0, 1.2f, 0.8f, 0.5f, 2.6f);
            parts.Add(Noise(0.05f, 0.9f, 0.6f, 0.12f, attack: 0.12f, decay: 2.5f, seed: 1742));
            return Mix(parts, 0.95f);
        }

        // Its points driven together: many small blades and one bite.
        internal static float[] CrownShuts()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 6; i++) parts.Add(Tone(Wave.Triangle, i * 0.018f, 0.12f, 1900 - 150 * i, 1500 - 150 * i, 0.22f, decay: 6));
            parts.Add(Noise(0.12f, 0.1f, 1, 0.75f, decay: 8, seed: 1751));
            parts.Add(Tone(Wave.Sine, 0.12f, 0.5f, 150, 36, 1, decay: 4));
            CrownRings(parts, 0.12f, 0.9f, 0.7f, 0.75f, 3.2f);
            return Mix(parts, 0.95f);
        }

        // A step of the waltz: the low string of a music box and a heel for the long one, two high notes' worth of glass
        // for each of the short.
        internal static float[] WaltzStep(bool isLong)
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.03f, 0.35f, isLong ? 0.25f : 0.6f, decay: 9, seed: isLong ? 1761 : 1762));
            if (isLong) parts.Add(Tone(Wave.Sine, 0, 0.5f, 98, 92, 0.9f, decay: 5));
            foreach (float note in isLong ? new[] { 294f, 440 } : new[] { 587f, 698 })
                parts.Add(Tone(Wave.Triangle, 0.005f, isLong ? 0.6f : 0.35f, note, note, 0.4f, attack: 0.003f, decay: 6));
            return Mix(parts, isLong ? 0.7f : 0.5f);
        }
    }
}
