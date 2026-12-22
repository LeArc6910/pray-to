using System.Collections.Generic;

namespace Game.Client
{
    // The plague marshal's sounds (Docs/EndgameBosses.md EB4): rats by the hundred under loose plates of brass. He has
    // no voice of his own; what is heard is squeaking, claws on stone, the plates knocking, and spores bursting.
    static partial class SoundArt
    {
        // Many rats at once: short squeaks, each up and quickly down, spread over a stretch of time. near 1: close by.
        static void Squeaks(List<Part> parts, float from, float seconds, int count, float volume, int seed, float pitch = 1, float gather = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float at = PixelNoise.Value(i, seed, 71), high = PixelNoise.Value(i, seed, 72), loud = PixelNoise.Value(i, seed, 73);
                // gather above 0: ever closer together; below 0: a burst that thins out.
                float when = gather > 0 ? 1 - at * at : gather < 0 ? at * at : at;
                float hz = (1500 + 1700 * high) * pitch, own = 0.045f + 0.06f * loud;
                parts.Add(Tone(Wave.Saw, from + seconds * when, own * 0.45f, hz * 0.8f, hz * 1.25f, volume * (0.4f + 0.6f * loud), attack: 0.2f, decay: 1));
                parts.Add(Tone(Wave.Sine, from + seconds * when + own * 0.4f, own, hz * 1.3f, hz * 0.75f, volume * (0.5f + 0.5f * loud), decay: 2.5f, vibrato: 0.03f, vibratoRate: 60));
            }
        }

        // Claws running over stone: a patter of tiny ticks. gather as for the squeaks.
        static void Patter(List<Part> parts, float from, float seconds, int count, float volume, int seed, float gather = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float at = (i + PixelNoise.Value(i, seed, 74)) / count;
                float when = gather > 0 ? 1 - (1 - at) * (1 - at) : gather < 0 ? at * at : at;
                parts.Add(Noise(from + seconds * when, 0.016f + 0.012f * PixelNoise.Value(i, seed, 75), volume * (0.4f + 0.6f * PixelNoise.Value(i, seed, 76)), 0.5f, decay: 6, seed: seed + i));
            }
        }

        // Loose plates of brass knocking together.
        static void Plates(List<Part> parts, float from, float seconds, int count, float volume, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + seconds * (i + 0.7f * PixelNoise.Value(i, seed, 77)) / count, hz = 430 + 520 * PixelNoise.Value(i, seed, 78);
                float loud = volume * (0.5f + 0.5f * PixelNoise.Value(i, seed, 79));
                parts.Add(Tone(Wave.Square, at, 0.05f, hz, hz * 0.9f, loud * 0.35f, decay: 6));
                parts.Add(Tone(Wave.Triangle, at, 0.13f, hz * 2.41f, hz * 2.38f, loud * 0.5f, decay: 5));
                parts.Add(Noise(at, 0.03f, loud * 0.6f, 0.6f, decay: 7, seed: seed + i));
            }
        }

        // Drawing itself up for a blow: the plates slide, something underneath shifts.
        internal static float[] MarshalRattle()
        {
            var parts = new List<Part>();
            Plates(parts, 0, 0.4f, 7, 0.7f, 700);
            Patter(parts, 0.05f, 0.4f, 12, 0.2f, 710);
            Squeaks(parts, 0.12f, 0.3f, 3, 0.12f, 720);
            return Mix(parts, 0.6f);
        }

        // The long spear going in: a rush of air and iron that has not been oiled in a hundred years.
        internal static float[] MarshalThrust()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.22f, 0.6f, 0.5f, attack: 0.05f, decay: 3.5f, seed: 731));
            parts.Add(Tone(Wave.Saw, 0, 0.16f, 620, 210, 0.2f, decay: 3));
            parts.Add(Tone(Wave.Triangle, 0.07f, 0.2f, 150, 60, 0.6f, decay: 4));
            Plates(parts, 0.06f, 0.2f, 4, 0.5f, 732);
            return Mix(parts, 0.8f);
        }

        // Running as rats run: a drum of claws under it.
        internal static float[] MarshalCharge()
        {
            var parts = new List<Part>();
            Patter(parts, 0, 0.75f, 46, 0.55f, 740);
            Squeaks(parts, 0, 0.7f, 10, 0.16f, 741);
            Plates(parts, 0, 0.7f, 9, 0.45f, 742);
            parts.Add(Noise(0, 0.75f, 0.35f, 0.15f, attack: 0.2f, decay: 1.6f, seed: 743));
            return Mix(parts, 0.75f);
        }

        // The call: the butt of the spear on the stone, and the walls answer.
        internal static float[] MarshalCall()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.3f, 180, 48, 0.9f, decay: 4));
            parts.Add(Noise(0, 0.1f, 0.5f, 0.3f, decay: 5, seed: 750));
            Plates(parts, 0.01f, 0.12f, 3, 0.4f, 751);
            Squeaks(parts, 0.16f, 0.75f, 20, 0.22f, 752, gather: 1);
            return Mix(parts, 0.8f);
        }

        // Air drawn in through a long beak.
        internal static float[] MarshalInhale()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.85f, 0.5f, 0.55f, attack: 0.75f, decay: 0.3f, seed: 760));
            parts.Add(Tone(Wave.Sine, 0, 0.85f, 260, 720, 0.12f, attack: 0.7f, decay: 0.4f, vibrato: 0.05f, vibratoRate: 17));
            Patter(parts, 0.2f, 0.6f, 14, 0.14f, 761);
            return Mix(parts, 0.55f);
        }

        // Blown out: a wet cough, then spores bursting wherever they come down.
        internal static float[] MarshalSpores()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.5f, 0.7f, 0.25f, attack: 0.03f, decay: 3, seed: 770));
            parts.Add(Tone(Wave.Saw, 0, 0.22f, 130, 62, 0.35f, decay: 3, vibrato: 0.2f, vibratoRate: 34));
            for (int i = 0; i < 9; i++)
            {
                float at = 0.05f + 0.055f * i + 0.03f * PixelNoise.Value(i, 771, 1), hz = 240 + 260 * PixelNoise.Value(i, 772, 1);
                parts.Add(Tone(Wave.Sine, at, 0.08f, hz, hz * 2.1f, 0.3f, decay: 3));
                parts.Add(Noise(at + 0.05f, 0.05f, 0.22f, 0.5f, decay: 6, seed: 773 + i));
            }
            return Mix(parts, 0.75f);
        }

        // It comes apart: every plate at once, and a burst of rats running off all ways.
        internal static float[] MarshalScatter()
        {
            var parts = new List<Part>();
            Plates(parts, 0, 0.5f, 14, 0.8f, 780);
            Squeaks(parts, 0.02f, 1.1f, 34, 0.26f, 781, gather: -1);
            Patter(parts, 0.05f, 1.15f, 52, 0.4f, 782, gather: -1);
            parts.Add(Noise(0, 0.35f, 0.4f, 0.2f, decay: 4, seed: 783));
            return Mix(parts, 0.85f);
        }

        // They run together: closer and closer, faster and faster.
        internal static float[] MarshalGathers()
        {
            var parts = new List<Part>();
            Squeaks(parts, 0, 1.5f, 32, 0.24f, 790, gather: 1);
            Patter(parts, 0, 1.6f, 64, 0.38f, 791, gather: 1);
            parts.Add(Noise(0, 1.6f, 0.3f, 0.12f, attack: 0.9f, decay: 0.2f, seed: 792));
            return Mix(parts, 0.7f);
        }

        // One body again, coming down on its spear.
        internal static float[] MarshalLands()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.5f, 150, 34, 1, decay: 3.5f));
            parts.Add(Noise(0, 0.35f, 0.8f, 0.2f, decay: 4, seed: 800));
            Plates(parts, 0, 0.4f, 12, 0.9f, 801);
            Bell(parts, 0.02f, 0.5f, 392, 0.16f);
            Squeaks(parts, 0.05f, 0.35f, 7, 0.14f, 802, gather: -1);
            return Mix(parts, 0.95f);
        }

        // A heap's bite: a squeal and a snap.
        internal static float[] MarshalBite()
        {
            var parts = new List<Part>();
            Squeaks(parts, 0, 0.12f, 4, 0.3f, 810);
            parts.Add(Noise(0.05f, 0.04f, 0.7f, 0.7f, decay: 7, seed: 811));
            parts.Add(Noise(0.09f, 0.05f, 0.5f, 0.5f, decay: 7, seed: 812));
            parts.Add(Tone(Wave.Square, 0.05f, 0.06f, 320, 140, 0.25f, decay: 5));
            return Mix(parts, 0.65f);
        }

        // A heap broken: they squeal and are gone every way.
        internal static float[] MarshalHeapBreaks()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.18f, 210, 70, 0.6f, decay: 4));
            Squeaks(parts, 0, 0.5f, 16, 0.32f, 820, pitch: 1.12f, gather: -1);
            Patter(parts, 0.05f, 0.6f, 22, 0.3f, 821, gather: -1);
            Plates(parts, 0, 0.2f, 4, 0.5f, 822);
            return Mix(parts, 0.8f);
        }

        // The king's helm was only a pot with rats in it: it rings hollow, and everything stops.
        internal static float[] MarshalHelmRings()
        {
            var parts = new List<Part>();
            Bell(parts, 0, 0.9f, 523, 0.5f);
            Bell(parts, 0.24f, 0.7f, 494, 0.3f);
            Bell(parts, 0.42f, 0.5f, 466, 0.2f);
            parts.Add(Noise(0, 0.05f, 0.5f, 0.6f, decay: 6, seed: 830));
            Squeaks(parts, 0.02f, 0.3f, 8, 0.2f, 831, gather: -1);
            return Mix(parts, 0.75f);
        }

        // A dead rat stirring in the spores: a creak and a small wrong squeak.
        internal static float[] MarshalCarrion()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Saw, 0, 0.45f, 90, 150, 0.25f, attack: 0.4f, decay: 1.4f, vibrato: 0.12f, vibratoRate: 23));
            parts.Add(Noise(0, 0.4f, 0.2f, 0.3f, attack: 0.3f, decay: 2, seed: 840));
            parts.Add(Tone(Wave.Saw, 0.36f, 0.2f, 1100, 640, 0.25f, attack: 0.1f, decay: 2, vibrato: 0.06f, vibratoRate: 44));
            return Mix(parts, 0.6f);
        }

        // The rotten banner going up: a low drone that swells, spores popping quicker and quicker, a horn with a cold.
        internal static float[] MarshalBannerCharge()
        {
            const float seconds = 1.6f;
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Saw, 0, seconds, 73, 78, 0.35f, attack: 0.6f, decay: 0.3f, vibrato: 0.02f, vibratoRate: 5));
            parts.Add(Tone(Wave.Saw, 0, seconds, 110, 116, 0.22f, attack: 0.6f, decay: 0.3f, vibrato: 0.03f, vibratoRate: 7));
            parts.Add(Noise(0, seconds, 0.3f, 0.3f, attack: 0.85f, decay: 0.2f, seed: 850));
            for (int i = 0; i < 16; i++)
            {
                float u = i / 16f, at = seconds * (1 - (1 - u) * (1 - u) * 0.95f) - 0.1f, hz = 260 + 340 * PixelNoise.Value(i, 851, 1);
                parts.Add(Tone(Wave.Sine, at < 0 ? 0 : at, 0.09f, hz, hz * 2, 0.2f, decay: 3));
            }
            return Mix(parts, 0.75f);
        }

        // Driven in: the ground gives under it and a cloud goes up off the cloth.
        internal static float[] MarshalBannerRelease()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.7f, 140, 30, 1, decay: 3));
            parts.Add(Noise(0, 0.2f, 0.7f, 0.3f, decay: 5, seed: 860));
            parts.Add(Noise(0.05f, 1.2f, 0.6f, 0.35f, attack: 0.12f, decay: 2.6f, seed: 861));
            parts.Add(Tone(Wave.Saw, 0.02f, 0.9f, 98, 65, 0.4f, attack: 0.05f, decay: 2, vibrato: 0.03f, vibratoRate: 9));
            Plates(parts, 0.02f, 0.3f, 6, 0.4f, 862);
            return Mix(parts, 1);
        }

        // Every rat of the warren behind the wall, coming.
        internal static float[] MarshalFloodCharge()
        {
            const float seconds = 1.6f;
            var parts = new List<Part>();
            Patter(parts, 0, seconds, 88, 0.34f, 870, gather: 1);
            Squeaks(parts, 0.1f, seconds - 0.1f, 40, 0.2f, 871, gather: 1);
            parts.Add(Noise(0, seconds, 0.7f, 0.08f, attack: 0.9f, decay: 0.1f, seed: 872));
            parts.Add(Tone(Wave.Saw, 0, seconds, 49, 65, 0.3f, attack: 0.8f, decay: 0.2f));
            return Mix(parts, 0.8f);
        }

        // Let go: a wall of them over the stone.
        internal static float[] MarshalFloodRelease()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.6f, 120, 32, 0.9f, decay: 3));
            parts.Add(Noise(0, 1.7f, 0.85f, 0.12f, attack: 0.06f, decay: 1.8f, seed: 880));
            Patter(parts, 0, 1.5f, 80, 0.36f, 881, gather: -1);
            Squeaks(parts, 0, 1.4f, 42, 0.22f, 882, gather: -1);
            Plates(parts, 0, 0.3f, 6, 0.4f, 883);
            return Mix(parts, 1);
        }

        // Its way in: they pour out of the walls, climb, the plates lock one after another, and it looks up.
        internal static float[] MarshalArises()
        {
            var parts = new List<Part>();
            Patter(parts, 0, 1.3f, 60, 0.36f, 890);
            Squeaks(parts, 0, 1.2f, 22, 0.18f, 891);
            Plates(parts, 0.5f, 1.2f, 15, 0.6f, 892);
            parts.Add(Tone(Wave.Triangle, 1.7f, 0.25f, 160, 60, 0.7f, decay: 4));
            Bell(parts, 1.7f, 0.28f, 330, 0.18f);
            return Mix(parts, 0.85f);
        }

        // The end: the plates go down one by one, the rats run off thinner and thinner, the helm rolls and is still.
        internal static float[] MarshalEnds()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.3f, 130, 48, 0.8f, decay: 4));
            Plates(parts, 0.1f, 1, 9, 0.7f, 900);
            Squeaks(parts, 0.1f, 1.4f, 26, 0.2f, 901, gather: -1);
            Patter(parts, 0.1f, 1.5f, 50, 0.3f, 902, gather: -1);
            Bell(parts, 1.3f, 0.4f, 392, 0.3f);
            Bell(parts, 1.52f, 0.3f, 392, 0.18f);
            Bell(parts, 1.66f, 0.26f, 392, 0.1f);
            return Mix(parts, 0.9f);
        }
    }
}
