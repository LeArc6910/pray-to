using System.Collections.Generic;

namespace Game.Client
{
    // The crystal queen's own sounds on her beats (Docs/Bosses.md 수정 거미 여왕): crystal growing out of the floor, light
    // running and turning, a prism opening, the four crystals' notes and all of them together, splinters down a cut and
    // a geode bursting. All glass: high partials that are not quite a chord's, over a small low knock.
    static partial class SoundArt
    {
        // Struck glass: a note and the uneven partials that make it glass and not a bell.
        static void QueenGlass(List<Part> parts, float at, float note, float volume, float seconds)
        {
            parts.Add(Tone(Wave.Sine, at, seconds, note, note, volume, decay: 4));
            parts.Add(Tone(Wave.Sine, at, seconds * 0.7f, note * 2.76f, note * 2.76f, volume * 0.42f, decay: 5));
            parts.Add(Tone(Wave.Sine, at, seconds * 0.4f, note * 5.4f, note * 5.4f, volume * 0.18f, decay: 7));
            parts.Add(Noise(at, 0.02f, volume * 0.3f, 0.95f, decay: 9, seed: 1700 + (int)(note / 7)));
        }

        // Grown in a breath: a crackle that climbs, then the last spire snapping to its height.
        internal static float[] QueenPlant()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.24f, 130, 58, 0.7f, decay: 5));
            for (int i = 0; i < 7; i++)
            {
                parts.Add(Noise(i * 0.026f, 0.04f, 0.42f - i * 0.03f, 0.8f, decay: 8, seed: 1711 + i));
                parts.Add(Tone(Wave.Triangle, i * 0.026f, 0.07f, 520 + i * 170, 640 + i * 190, 0.13f, decay: 6));
            }
            QueenGlass(parts, 0.17f, 1175, 0.24f, 0.11f);
            Splinters(parts, 0.18f, 0.16f, 5, 0.3f, 2700, 1719);
            return Mix(parts, 0.85f);
        }

        // Light let go down a line: a hard ray tearing by, glass cracking where it strikes.
        internal static float[] QueenRay()
        {
            var parts = new List<Part>();
            parts.Add(Swish(0, 0.22f, 1, 5200, 6000, 900, 1731, q: 1.4f, crest: 0.08f));
            parts.Add(Tone(Wave.Saw, 0, 0.14f, 1500, 220, 0.18f, decay: 5));
            parts.Add(Tone(Wave.Sine, 0, 0.14f, 150, 70, 0.55f, decay: 5));
            QueenGlass(parts, 0.07f, 1480, 0.2f, 0.09f);
            Splinters(parts, 0.08f, 0.14f, 5, 0.34f, 2900, 1733);
            return Mix(parts, 0.85f);
        }

        // The whole of it at once, back the way it came: the same ray climbing, wide and heavy.
        internal static float[] QueenRayBack()
        {
            var parts = new List<Part>();
            parts.Add(Swish(0, 0.42f, 1.1f, 600, 5200, 900, 1741, q: 1.1f, crest: 0.42f));
            parts.Add(Tone(Wave.Saw, 0, 0.26f, 180, 900, 0.16f, attack: 0.02f, decay: 3));
            parts.Add(Tone(Wave.Sine, 0, 0.4f, 96, 40, 0.9f, decay: 4));
            for (int i = 0; i < 3; i++) QueenGlass(parts, 0.14f + i * 0.05f, 880 + i * 290, 0.16f, 0.09f);
            Splinters(parts, 0.16f, 0.24f, 7, 0.34f, 2500, 1743);
            return Mix(parts, 0.95f);
        }

        // A prism opening: five notes run up one after another into a shimmer.
        internal static float[] QueenPrism()
        {
            var parts = new List<Part>();
            float[] notes = { 659, 784, 988, 1175, 1480 };
            for (int i = 0; i < notes.Length; i++)
            {
                parts.Add(Tone(Wave.Sine, i * 0.022f, 0.5f - i * 0.04f, notes[i], notes[i] * 1.01f, 0.2f, attack: 0.008f, decay: 3, vibrato: 0.012f, vibratoRate: 9));
                parts.Add(Tone(Wave.Triangle, i * 0.022f, 0.16f, notes[i] * 2, notes[i] * 2, 0.06f, decay: 6));
            }
            parts.Add(Noise(0, 0.36f, 0.26f, 0.85f, attack: 0.02f, decay: 4, seed: 1751));
            parts.Add(Tone(Wave.Sine, 0, 0.2f, 140, 62, 0.5f, decay: 5));
            return Mix(parts, 0.85f);
        }

        // The four crystals' notes, each higher than the last, with the floor humming under them.
        static readonly float[] QueenScale = { 587, 740, 880, 1175 };

        internal static float[] QueenTone(int which)
        {
            var parts = new List<Part>();
            QueenGlass(parts, 0, QueenScale[which & 3], 0.55f, 0.8f);
            parts.Add(Tone(Wave.Sine, 0, 0.5f, QueenScale[which & 3] / 4, QueenScale[which & 3] / 4, 0.4f, decay: 4, vibrato: 0.02f, vibratoRate: 14));
            parts.Add(Tone(Wave.Sine, 0, 0.16f, 120, 54, 0.6f, decay: 5));
            return Mix(parts, 0.85f);
        }

        internal static float[] QueenChord()
        {
            var parts = new List<Part>();
            foreach (float note in QueenScale) QueenGlass(parts, 0, note, 0.28f, 1);
            parts.Add(Tone(Wave.Sine, 0, 0.6f, 110, 48, 0.9f, decay: 4));
            parts.Add(Noise(0, 0.3f, 0.4f, 0.4f, decay: 5, seed: 1761));
            return Mix(parts, 0.95f);
        }

        // Splinters standing up down a cut: a tearing run of clicks that opens out.
        internal static float[] QueenHedge()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.22f, 170, 64, 0.7f, decay: 5));
            parts.Add(Noise(0, 0.09f, 0.6f, 0.75f, decay: 6, seed: 1771));
            for (int i = 0; i < 9; i++)
            {
                float at = 0.012f + i * 0.021f;
                parts.Add(Tone(Wave.Triangle, at, 0.05f, 1500 - i * 80, 1100 - i * 60, 0.15f, decay: 7));
                parts.Add(Noise(at, 0.035f, 0.32f - i * 0.025f, 0.9f, decay: 9, seed: 1772 + i));
            }
            return Mix(parts, 0.85f);
        }

        // A geode burst open: a thump from under, a sheet of glass going, its pieces raining down.
        internal static float[] QueenGeode()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.42f, 104, 38, 1, decay: 4));
            parts.Add(Noise(0, 0.2f, 0.75f, 0.7f, decay: 5, seed: 1791));
            QueenGlass(parts, 0, 988, 0.26f, 0.4f);
            for (int i = 0; i < 8; i++)
                parts.Add(Tone(Wave.Sine, 0.1f + i * 0.043f + (i % 3) * 0.011f, 0.09f, 2300 - (i * 5 % 8) * 160, 2200 - (i * 5 % 8) * 160, 0.12f - i * 0.009f, decay: 7));
            return Mix(parts, 0.95f);
        }

        // Off a seat: the crystal pushed away creaks and rings, a breath of air after it.
        internal static float[] QueenLeap()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.14f, 150, 88, 0.6f, decay: 5));
            parts.Add(Noise(0.02f, 0.3f, 0.34f, 0.35f, attack: 0.08f, decay: 3, seed: 1801));
            for (int i = 0; i < 4; i++) parts.Add(Tone(Wave.Triangle, i * 0.03f, 0.08f, 900 + i * 260, 1050 + i * 300, 0.12f, decay: 6));
            return Mix(parts, 0.7f);
        }

        // Down on a seat: eight feet of crystal on crystal, a heavy knock under a run of glass.
        internal static float[] QueenPerch()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.34f, 118, 42, 1, decay: 4));
            parts.Add(Noise(0, 0.12f, 0.6f, 0.6f, decay: 6, seed: 1811));
            for (int i = 0; i < 6; i++) parts.Add(Noise(0.01f + i * 0.024f, 0.03f, 0.4f - i * 0.05f, 0.92f, decay: 9, seed: 1812 + i));
            QueenGlass(parts, 0.02f, 740, 0.3f, 0.6f);
            QueenGlass(parts, 0.08f, 1109, 0.2f, 0.5f);
            return Mix(parts, 0.95f);
        }

        // One of hers broken: a sharp crack, and the light in it let out down four short notes.
        internal static float[] QueenShatter()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.12f, 0.9f, 0.85f, decay: 7, seed: 1821));
            parts.Add(Tone(Wave.Sine, 0, 0.12f, 240, 110, 0.5f, decay: 6));
            for (int i = 0; i < 4; i++) QueenGlass(parts, 0.04f + i * 0.06f, QueenScale[3 - i] * 1.5f, 0.2f - i * 0.03f, 0.09f);
            Splinters(parts, 0.03f, 0.3f, 8, 0.4f, 2600, 1823);
            return Mix(parts, 0.85f);
        }

        // Light turned at a crystal: a short ping that slides up to its note, a step higher every turn.
        internal static float[] QueenTurn(int which)
        {
            float note = QueenScale[which & 3] * 1.5f;
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.07f, note * 0.7f, note, 0.4f, decay: 2));
            QueenGlass(parts, 0.05f, note, 0.45f, 0.45f);
            parts.Add(Noise(0.04f, 0.12f, 0.16f, 0.95f, decay: 6, seed: 1831 + which));
            return Mix(parts, 0.75f);
        }
    }
}
