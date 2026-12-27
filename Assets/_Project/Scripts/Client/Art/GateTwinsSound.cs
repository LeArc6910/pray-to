using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the gate twins, Frost and Ember (Docs/EndgameBosses.md 2.3). Frost is glass: ice ticking, cracking,
    // ringing thin and high. Ember is breath and coals: a low roar, sparks spitting. The cord between them is one
    // string, its two halves a hair out of tune so it beats. Each is made whole here and played as any clip
    // (22050 Hz, mono, SoundArt.SampleRate).
    static partial class SoundArt
    {
        // Ice giving way: a sharp snap, splinters ticking after it, the crack running on into the block. strength 0 (a
        // hairline in the shell or a wall) to 1 (a wall or the shell bursting, with the fall of the pieces).
        public static float[] GateIceCrack(float strength = 0.5f)
        {
            strength = Math.Clamp(strength, 0, 1);
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.03f, 0.8f, 0.95f, attack: 0.001f, decay: 14, seed: 311));
            parts.Add(Tone(Wave.Square, 0, 0.05f, 2400, 900, 0.25f, attack: 0.001f, decay: 12));
            parts.Add(Swish(0.005f, 0.16f + 0.1f * strength, 0.45f, 5200, 3600, 1300, 312, q: 2.2f, crest: 0.05f));
            Crackle(parts, 0.03f, 0.18f + 0.3f * strength, 6 + (int)(14 * strength), 0.4f, 313);
            Splinters(parts, 0.02f, 0.22f + 0.3f * strength, 5 + (int)(6 * strength), 0.34f, 2500, 315);
            if (strength > 0.6f)
            {
                // The pieces coming down: a low knock and a wash of splinters.
                parts.Add(Tone(Wave.Sine, 0.02f, 0.25f, 140, 60, 0.5f, attack: 0.003f, decay: 6));
                parts.Add(Noise(0.06f, 0.5f, 0.35f, 0.8f, attack: 0.02f, decay: 4, seed: 317));
                Crackle(parts, 0.25f, 0.4f, 10, 0.25f, 319);
            }
            return Mix(parts, 0.9f);
        }

        // Coals and sparks: a soft breath of fire with sparks spitting out of it. seconds long (the spiral, the wall
        // passing, the ash coming down); strength 0 (a few sparks off the cape) to 1 (a wall of it).
        public static float[] GateEmbers(float seconds = 0.8f, float strength = 0.5f)
        {
            strength = Math.Clamp(strength, 0, 1);
            seconds = Math.Max(0.2f, seconds);
            var parts = new List<Part>();
            parts.Add(Noise(0, seconds, 0.25f + 0.35f * strength, 0.25f, attack: seconds * 0.3f, decay: 2.5f, seed: 331));
            parts.Add(Noise(0, seconds, 0.12f + 0.2f * strength, 0.7f, attack: seconds * 0.15f, decay: 3, seed: 337));
            parts.Add(Tone(Wave.Sine, 0, seconds, 90, 70, 0.2f * strength, attack: seconds * 0.3f, decay: 2, vibrato: 0.04f, vibratoRate: 9));
            Crackle(parts, 0.02f, seconds * 0.9f, (int)(seconds * (10 + 22 * strength)), 0.35f, 347);
            return Mix(parts, 0.85f);
        }

        // The bound cord: one string struck and left to ring, its cold half and its fire half a few hertz apart so
        // it beats. strain 0 (caught between the sword points) to 1 (drawn tight: higher, harsher, about to burn).
        public static float[] GateCordHum(float strain = 0)
        {
            strain = Math.Clamp(strain, 0, 1);
            float pitch = 110 * (1 + 0.5f * strain);
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.02f, 0.4f, 0.8f, attack: 0.001f, decay: 16, seed: 353));
            parts.Add(Tone(Wave.Triangle, 0, 1.4f, pitch, pitch, 0.5f, attack: 0.004f, decay: 2.5f));
            parts.Add(Tone(Wave.Triangle, 0, 1.4f, pitch * 1.018f, pitch * 1.018f, 0.5f, attack: 0.004f, decay: 2.5f));
            parts.Add(Tone(Wave.Sine, 0, 1.0f, pitch * 3, pitch * 3.01f, 0.14f, attack: 0.004f, decay: 4));
            parts.Add(Tone(Wave.Saw, 0, 1.2f, pitch * 2, pitch * 2, 0.06f + 0.2f * strain, attack: 0.01f, decay: 3, vibrato: 0.01f + 0.02f * strain, vibratoRate: 11));
            // Its two ends: a tick of ice, a spit of fire.
            Bell(parts, 0.0f, 0.5f, 1976, 0.1f);
            Crackle(parts, 0.05f, 0.5f, 5, 0.2f, 359);
            return Mix(parts, 0.85f);
        }

        // One beat of the reviving: a low heart-thump with the standing twin's light in it. progress is the share of
        // the wait gone by (0 to 1): the beat grows louder, higher and brighter, and at the end rings. Played once a
        // beat by whoever shows the wait (GateTwinsArt's Downed pose beats faster as it goes).
        public static float[] GateRevivePulse(float progress)
        {
            progress = Math.Clamp(progress, 0, 1);
            float pitch = 55 * (1 + 0.6f * progress);
            float loud = 0.35f + 0.65f * progress;
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.22f, pitch * 1.6f, pitch * 0.8f, 0.8f * loud, attack: 0.004f, decay: 6));
            parts.Add(Tone(Wave.Sine, 0.13f, 0.26f, pitch * 1.3f, pitch * 0.7f, 0.55f * loud, attack: 0.004f, decay: 6));
            parts.Add(Noise(0, 0.05f, 0.25f * loud, 0.3f, attack: 0.002f, decay: 9, seed: 367));
            if (progress > 0.3f)
            {
                Bell(parts, 0.0f, 0.5f, 660 * (1 + 0.5f * progress), 0.12f * progress);
                parts.Add(Tone(Wave.Triangle, 0, 0.4f, pitch * 4, pitch * 4.2f, 0.18f * progress, attack: 0.05f, decay: 3));
            }
            if (progress > 0.85f) parts.Add(Noise(0.02f, 0.35f, 0.25f, 0.85f, attack: 0.15f, decay: 3, seed: 373));
            return Mix(parts, 0.9f);
        }

        // The reviving done: the last beat opens into a rising chord, ice ringing over a gust of fire.
        public static float[] GateRevived()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 110, 55, 0.8f, attack: 0.004f, decay: 5));
            parts.Add(Tone(Wave.Triangle, 0.02f, 0.9f, 110, 220, 0.4f, attack: 0.05f, decay: 2.5f));
            parts.Add(Tone(Wave.Triangle, 0.08f, 0.9f, 165, 330, 0.3f, attack: 0.05f, decay: 2.5f));
            Bell(parts, 0.25f, 0.9f, 1320, 0.2f);
            Bell(parts, 0.33f, 0.8f, 1760, 0.14f);
            parts.Add(Noise(0.05f, 0.7f, 0.4f, 0.35f, attack: 0.2f, decay: 3, seed: 379));
            Crackle(parts, 0.2f, 0.6f, 10, 0.25f, 383);
            return Mix(parts, 0.9f);
        }

        // The entrance, one bar: the shell ticking and cracking (0 to 0.9 s), bursting (0.9), two swords drawn ringing
        // out of the stone, one cold and high, one low and hot (1.0, 1.25), and the two notes held together, a bare
        // fifth over a low drone, as they are raised (1.5 to 3.0). For one twin alone pass ember; the same bar's half.
        public static float[] GateEntrance(bool frost = true, bool ember = true)
        {
            var parts = new List<Part>();
            Crackle(parts, 0, 0.85f, 14, 0.3f, 389);
            parts.Add(Tone(Wave.Sine, 0, 0.9f, 48, 62, 0.35f, attack: 0.5f, decay: 2, vibrato: 0.03f, vibratoRate: 7));
            parts.Add(Noise(0.4f, 0.03f, 0.5f, 0.95f, attack: 0.001f, decay: 14, seed: 397));
            parts.Add(Noise(0.68f, 0.03f, 0.6f, 0.95f, attack: 0.001f, decay: 14, seed: 401));
            // The burst.
            parts.Add(Noise(0.9f, 0.5f, 0.8f, 0.7f, attack: 0.003f, decay: 5, seed: 409));
            parts.Add(Tone(Wave.Sine, 0.9f, 0.4f, 160, 50, 0.7f, attack: 0.003f, decay: 5));
            if (frost)
            {
                Crackle(parts, 0.92f, 0.5f, 14, 0.3f, 419);
                // Frost's sword: a thin scrape upward, then a high clear note.
                parts.Add(Noise(1.0f, 0.22f, 0.3f, 0.9f, attack: 0.1f, decay: 4, seed: 421));
                parts.Add(Tone(Wave.Saw, 1.0f, 0.22f, 900, 2600, 0.1f, attack: 0.08f, decay: 3));
                Bell(parts, 1.2f, 1.6f, 1318.5f, 0.22f);
                parts.Add(Tone(Wave.Triangle, 1.5f, 1.5f, 659.3f, 659.3f, 0.3f, attack: 0.15f, decay: 2, vibrato: 0.004f, vibratoRate: 5));
            }
            if (ember)
            {
                parts.Add(Noise(0.92f, 0.6f, 0.35f, 0.3f, attack: 0.1f, decay: 3, seed: 431));
                // Ember's: a lower scrape, a gust, a low note.
                parts.Add(Noise(1.25f, 0.25f, 0.3f, 0.6f, attack: 0.1f, decay: 4, seed: 433));
                parts.Add(Tone(Wave.Saw, 1.25f, 0.25f, 300, 900, 0.12f, attack: 0.08f, decay: 3));
                Crackle(parts, 1.45f, 0.8f, 10, 0.25f, 439);
                parts.Add(Tone(Wave.Triangle, 1.5f, 1.5f, 220, 220, 0.4f, attack: 0.12f, decay: 2, vibrato: 0.006f, vibratoRate: 6));
                parts.Add(Tone(Wave.Saw, 1.5f, 1.5f, 110, 110, 0.14f, attack: 0.15f, decay: 2));
            }
            parts.Add(Tone(Wave.Sine, 1.5f, 1.5f, 55, 55, 0.45f, attack: 0.1f, decay: 1.5f));
            return Mix(parts, 0.9f);
        }

        // Frost mirror, gathering: light drawn along the blade, cold air that climbs and narrows over glass ticking faster and
        // faster, for the warning's length (seconds).
        public static float[] GateFrostMirrorCharge(float seconds = 1.6f)
        {
            seconds = Math.Max(0.4f, seconds);
            var parts = new List<Part>();
            parts.Add(Swish(0, seconds, 0.7f, 500, 3000, 3600, 443, q: 2.6f, crest: 0.92f));
            parts.Add(Tone(Wave.Triangle, 0, seconds, 110, 330, 0.3f, attack: seconds * 0.85f, decay: 0.5f, vibrato: 0.012f, vibratoRate: 8));
            Crackle(parts, seconds * 0.2f, seconds * 0.75f, (int)(seconds * 12), 0.2f, 449);
            for (int i = 0; i < 9; i++) Splinters(parts, seconds * (float)Math.Sqrt((i + 1) / 10f), 0.02f, 1, 0.16f + 0.025f * i, 1700 + 160 * i, 451 + i);
            return Mix(parts, 0.8f);
        }

        // Frost mirror, let go: the beam, a hard ray of cold tearing by, and it glancing off each mirror in turn (bounces, each a
        // crack of glass a little higher).
        public static float[] GateFrostMirrorFire(int bounces = 3)
        {
            bounces = Math.Clamp(bounces, 0, 6);
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.8f, 0.95f, attack: 0.001f, decay: 10, seed: 457));
            parts.Add(Tone(Wave.Saw, 0, 0.4f, 620, 130, 0.26f, attack: 0.003f, decay: 4));
            parts.Add(Tone(Wave.Sine, 0, 0.35f, 200, 70, 0.6f, attack: 0.003f, decay: 5));
            parts.Add(Swish(0, 0.7f, 0.9f, 4600, 5200, 700, 461, q: 1.3f, crest: 0.06f));
            for (int i = 0; i < bounces; i++)
            {
                float at = 0.07f + 0.075f * i;
                Splinters(parts, at, 0.05f, 3, 0.45f, 1900 * (float)Math.Pow(1.189f, i), 463 + 4 * i);
                parts.Add(Swish(at, 0.12f, 0.5f, 2600 + 500 * i, 5200 + 600 * i, 1800, 483 + i, q: 2, crest: 0.2f));
            }
            return Mix(parts, 0.9f);
        }

        // Door vow, gathering: the two swords crossed, their two notes (Frost's high, Ember's low) grinding closer
        // and louder over a rumble, for the warning's length (seconds).
        public static float[] GateDoorVowCharge(float seconds = 2.2f)
        {
            seconds = Math.Max(0.6f, seconds);
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, seconds, 40, 70, 0.6f, attack: seconds * 0.8f, decay: 0.5f, vibrato: 0.05f, vibratoRate: 10));
            parts.Add(Tone(Wave.Triangle, 0, seconds, 1318.5f, 880, 0.2f, attack: seconds * 0.85f, decay: 0.5f, vibrato: 0.005f, vibratoRate: 7));
            parts.Add(Tone(Wave.Saw, 0, seconds, 110, 220, 0.18f, attack: seconds * 0.85f, decay: 0.5f));
            parts.Add(Tone(Wave.Saw, 0, seconds, 440, 870, 0.1f, attack: seconds * 0.9f, decay: 0.5f, vibrato: 0.01f, vibratoRate: 13));
            parts.Add(Noise(0, seconds, 0.3f, 0.3f, attack: seconds * 0.9f, decay: 0.5f, seed: 467));
            Crackle(parts, seconds * 0.15f, seconds * 0.8f, (int)(seconds * 14), 0.25f, 479);
            // The blades scraping where they cross.
            for (int i = 0; i < 3; i++) parts.Add(Noise(seconds * (0.25f + 0.22f * i), 0.12f, 0.2f + 0.08f * i, 0.92f, attack: 0.05f, decay: 5, seed: 487 + i));
            return Mix(parts, 0.85f);
        }

        // Door vow, let go: two beats. The freeze: a great crack and the whole hall splitting like glass. Then, gap
        // seconds after (the time between GateTwinsArt.StrikeFrame and VowSecondBeat as it is played), the burn: a
        // roar of fire rolling out with the ice shattering in it.
        public static float[] GateDoorVowRelease(float gap = 0.32f)
        {
            gap = Math.Max(0.1f, gap);
            var parts = new List<Part>();
            // The freeze.
            parts.Add(Noise(0, 0.04f, 0.9f, 0.97f, attack: 0.001f, decay: 12, seed: 491));
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 180, 60, 0.7f, attack: 0.003f, decay: 6));
            parts.Add(Swish(0, gap, 0.7f, 5600, 4200, 900, 493, q: 1.6f, crest: 0.05f));
            Splinters(parts, 0.02f, gap, 9, 0.45f, 2300, 495);
            Crackle(parts, 0.03f, gap, 16, 0.35f, 499);
            parts.Add(Noise(0.02f, gap, 0.25f, 0.9f, attack: 0.01f, decay: 4, seed: 503));
            // The burn.
            parts.Add(Tone(Wave.Sine, gap, 0.6f, 130, 36, 0.9f, attack: 0.004f, decay: 4));
            parts.Add(Noise(gap, 1.1f, 0.75f, 0.3f, attack: 0.02f, decay: 3, seed: 509));
            parts.Add(Noise(gap, 0.8f, 0.4f, 0.7f, attack: 0.01f, decay: 4, seed: 521));
            parts.Add(Tone(Wave.Saw, gap, 0.8f, 220, 82, 0.2f, attack: 0.01f, decay: 3, vibrato: 0.03f, vibratoRate: 12));
            Crackle(parts, gap + 0.05f, 1.0f, 26, 0.35f, 523);
            return Mix(parts, 0.95f);
        }

        // A brand taking on someone: a hiss drawn in, and two dull knocks, the second lower, that say it is not good.
        public static float[] GateBrandTaken()
        {
            var parts = new List<Part>();
            parts.Add(Swish(0, 0.2f, 0.7f, 1400, 5000, 2600, 541, q: 1.6f, crest: 0.5f));
            parts.Add(Tone(Wave.Triangle, 0.08f, 0.09f, 494, 470, 0.4f, attack: 0.002f, decay: 6));
            parts.Add(Tone(Wave.Triangle, 0.18f, 0.16f, 349, 311, 0.5f, attack: 0.002f, decay: 6));
            Crackle(parts, 0.1f, 0.25f, 6, 0.25f, 547);
            return Mix(parts, 0.8f);
        }

        // A brand bursting: the bell again, cut off by a hard crack, a drop underneath and splinters.
        public static float[] GateBrandBursting()
        {
            var parts = new List<Part>();
            Bell(parts, 0, 0.12f, 2217, 0.25f);
            parts.Add(Noise(0.05f, 0.05f, 0.95f, 0.95f, attack: 0.001f, decay: 10, seed: 557));
            parts.Add(Tone(Wave.Sine, 0.05f, 0.5f, 190, 38, 0.9f, attack: 0.002f, decay: 5));
            parts.Add(Noise(0.06f, 0.55f, 0.55f, 0.45f, attack: 0.005f, decay: 5, seed: 563));
            Crackle(parts, 0.1f, 0.5f, 18, 0.4f, 569);
            Bell(parts, 0.07f, 0.6f, 554.4f, 0.16f);
            return Mix(parts, 0.95f);
        }

        // A leaf of the black door slammed: stone on stone, very low, the hall answering, a chain rattling after.
        public static float[] GateDoorSlammed()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.9f, 0.5f, attack: 0.001f, decay: 9, seed: 571));
            parts.Add(Tone(Wave.Sine, 0, 0.7f, 96, 30, 1f, attack: 0.002f, decay: 4));
            parts.Add(Tone(Wave.Triangle, 0, 0.35f, 220, 70, 0.4f, attack: 0.001f, decay: 7));
            parts.Add(Noise(0.02f, 0.9f, 0.4f, 0.15f, attack: 0.01f, decay: 3.5f, seed: 577));
            parts.Add(Tone(Wave.Sine, 0.16f, 0.6f, 74, 34, 0.35f, attack: 0.01f, decay: 4));
            Crackle(parts, 0.12f, 0.45f, 12, 0.3f, 587);
            Bell(parts, 0.02f, 0.9f, 207.7f, 0.14f);
            return Mix(parts, 0.95f);
        }

        // A likeness coming up in the glass: air drawn in through it, faster and thinner, and the skin of the glass giving.
        public static float[] GateLikenessRises()
        {
            var parts = new List<Part>();
            parts.Add(Swish(0, 0.34f, 0.8f, 600, 3800, 3000, 593, q: 2.2f, crest: 0.86f));
            parts.Add(Tone(Wave.Sine, 0, 0.32f, 165, 330, 0.3f, attack: 0.24f, decay: 1));
            Splinters(parts, 0.29f, 0.1f, 4, 0.36f, 2600, 595);
            return Mix(parts, 0.7f);
        }

        // Ember's foot: a heavy plate set down on coals, which crunch and spit.
        public static float[] GateEmberStride()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.22f, 110, 44, 0.9f, attack: 0.002f, decay: 6));
            parts.Add(Noise(0, 0.09f, 0.5f, 0.35f, attack: 0.001f, decay: 8, seed: 599));
            Crackle(parts, 0.04f, 0.2f, 7, 0.3f, 601);
            return Mix(parts, 0.8f);
        }
    }
}
