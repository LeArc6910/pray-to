using System.Collections.Generic;

namespace Game.Client
{
    // Kyle the hero's sounds (Docs/EndgameBosses.md EB2): a plain sword drawn and put away, the cuts of it as wind
    // rather than iron, the voices of the five he has fought under the echoes of their blows, and the two finishers.
    static partial class SoundArt
    {
        // The blade scraping out of a scabbard, then left ringing.
        internal static float[] KyleDraw()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.42f, 0.34f, 0.8f, attack: 0.3f, decay: 1.2f, seed: 601));
            parts.Add(Tone(Wave.Saw, 0.04f, 0.38f, 900, 2600, 0.05f, attack: 0.25f, decay: 1));
            parts.Add(Noise(0.4f, 0.07f, 0.5f, 0.9f, decay: 6, seed: 602));
            Bell(parts, 0.41f, 0.9f, 1760, 0.24f);
            Bell(parts, 0.42f, 0.8f, 2637, 0.12f);
            return Mix(parts, 0.8f);
        }

        // Put away: the scrape falling, the guard clicking home.
        internal static float[] KyleSheathe()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.34f, 0.28f, 0.7f, attack: 0.05f, decay: 2, seed: 603));
            parts.Add(Tone(Wave.Saw, 0, 0.32f, 2300, 760, 0.045f, decay: 1.4f));
            parts.Add(Noise(0.35f, 0.05f, 0.55f, 0.6f, decay: 7, seed: 604));
            parts.Add(Tone(Wave.Square, 0.35f, 0.06f, 420, 180, 0.2f, decay: 6));
            Bell(parts, 0.36f, 0.3f, 1320, 0.08f);
            return Mix(parts, 0.75f);
        }

        // A quick cut: air parted, and the thin note of the edge. heavy 1: the whole body behind it.
        internal static float[] KyleCut(float heavy = 0)
        {
            var parts = new List<Part>();
            float seconds = 0.2f + 0.16f * heavy;
            parts.Add(Noise(0, seconds, 0.6f, 0.75f - 0.2f * heavy, attack: 0.03f, decay: 4, seed: 605));
            parts.Add(Tone(Wave.Sine, 0, seconds * 0.9f, 1900 - 500 * heavy, 520 - 200 * heavy, 0.16f, attack: 0.02f, decay: 3));
            Bell(parts, 0.03f, 0.26f + 0.3f * heavy, 2350 - 400 * heavy, 0.09f);
            if (heavy > 0)
            {
                parts.Add(Tone(Wave.Triangle, 0.02f, 0.26f, 170, 60, 0.4f * heavy, decay: 4));
                parts.Add(Noise(0.05f, 0.3f, 0.3f * heavy, 0.3f, decay: 4, seed: 606));
            }
            return Mix(parts, 0.75f + 0.15f * heavy);
        }

        // The stance: a foot set down, the breath held, one thin note waiting.
        internal static float[] KyleStance()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.09f, 0.4f, 0.25f, decay: 6, seed: 607));
            parts.Add(Tone(Wave.Square, 0.1f, 0.04f, 1250, 900, 0.12f, decay: 6));
            parts.Add(Tone(Wave.Sine, 0.14f, 1.1f, 1174, 1174, 0.14f, attack: 0.4f, decay: 1.5f, vibrato: 0.004f, vibratoRate: 5));
            parts.Add(Tone(Wave.Sine, 0.14f, 1.1f, 1181, 1181, 0.1f, attack: 0.4f, decay: 1.5f));
            return Mix(parts, 0.55f);
        }

        // He has seen which way you roll: two sharp notes, up, and a breath drawn in.
        internal static float[] KyleRead()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Pulse, 0, 0.09f, 988, 988, 0.24f, decay: 3));
            parts.Add(Tone(Wave.Pulse, 0.09f, 0.26f, 1480, 1480, 0.26f, decay: 4));
            Bell(parts, 0.09f, 0.5f, 2960, 0.14f);
            parts.Add(Noise(0.05f, 0.4f, 0.12f, 0.7f, attack: 0.3f, decay: 1, seed: 608));
            return Mix(parts, 0.7f);
        }

        // Another's blow called up in his sword: his own ring first, and the owner's voice far under it.
        // 0 the mad general, 1 the shrine samurai, 2 the black knight, 3 the lava titan, 4 the void lord.
        internal static float[] KyleEcho(int whose)
        {
            var parts = new List<Part>();
            Bell(parts, 0, 0.7f, 1318, 0.16f);
            switch (whose)
            {
                case 0:
                    // A war horn and fire taking.
                    parts.Add(Tone(Wave.Saw, 0.06f, 0.8f, 146, 147, 0.26f, attack: 0.08f, decay: 1.6f, vibrato: 0.01f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Saw, 0.06f, 0.8f, 220, 220, 0.16f, attack: 0.1f, decay: 1.8f));
                    parts.Add(Noise(0.1f, 0.7f, 0.3f, 0.35f, attack: 0.2f, decay: 2, seed: 611));
                    Crackle(parts, 0.2f, 0.5f, 6, 0.25f, 612);
                    break;
                case 1:
                    // A shrine bell and the hush before the draw.
                    Bell(parts, 0.05f, 1.1f, 622, 0.26f);
                    Bell(parts, 0.18f, 0.9f, 932, 0.16f);
                    parts.Add(Noise(0.1f, 0.6f, 0.12f, 0.6f, attack: 0.4f, decay: 1, seed: 613));
                    break;
                case 2:
                    // Black iron: a door of it let fall a long way down.
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.7f, 92, 46, 0.6f, decay: 3));
                    parts.Add(Tone(Wave.Square, 0.05f, 0.4f, 233, 224, 0.12f, decay: 3));
                    Bell(parts, 0.05f, 0.9f, 349, 0.22f);
                    parts.Add(Noise(0.05f, 0.24f, 0.4f, 0.2f, decay: 4, seed: 614));
                    break;
                case 3:
                    // The mountain: a rumble that swells, rock cracking in it.
                    parts.Add(Noise(0.02f, 1, 0.8f, 0.06f, attack: 0.4f, decay: 1.4f, seed: 615));
                    parts.Add(Tone(Wave.Saw, 0.05f, 0.9f, 55, 82, 0.24f, attack: 0.3f, decay: 1.4f));
                    Crackle(parts, 0.35f, 0.5f, 7, 0.3f, 616);
                    break;
                default:
                    // The void: a chord that runs backwards.
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.9f, 207, 622, 0.24f, attack: 0.7f, decay: 0.4f, vibrato: 0.02f, vibratoRate: 7));
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.9f, 311, 155, 0.2f, attack: 0.7f, decay: 0.4f));
                    parts.Add(Noise(0.02f, 0.9f, 0.14f, 0.8f, attack: 0.8f, decay: 0.3f, seed: 617));
                    break;
            }
            return Mix(parts, 0.75f);
        }

        // His shadow's stroke, a breath after his own: the same cut heard through a wall.
        internal static float[] KyleShade()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.3f, 0.6f, 0.2f, attack: 0.05f, decay: 3, seed: 621));
            parts.Add(Tone(Wave.Sine, 0, 0.28f, 420, 120, 0.3f, attack: 0.03f, decay: 3));
            parts.Add(Tone(Wave.Sine, 0.02f, 0.3f, 311, 293, 0.14f, attack: 0.05f, decay: 3));
            return Mix(parts, 0.6f);
        }

        // A dummy cut through: straw, a rope going, and the top of it falling in the grass.
        internal static float[] KyleStraw()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.12f, 0.6f, 0.85f, decay: 5, seed: 622));
            Crackle(parts, 0.04f, 0.24f, 6, 0.3f, 623);
            parts.Add(Tone(Wave.Square, 0.02f, 0.07f, 300, 120, 0.2f, decay: 6));
            parts.Add(Noise(0.42f, 0.2f, 0.5f, 0.12f, decay: 5, seed: 624));
            parts.Add(Tone(Wave.Triangle, 0.42f, 0.14f, 110, 60, 0.4f, decay: 5));
            return Mix(parts, 0.7f);
        }

        // The mist drawn in (two seconds, the wind-up of the hero's flash): wind that rises and narrows to one note,
        // then nothing at all just before.
        internal static float[] KyleMistCharge()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 1.8f, 0.5f, 0.12f, attack: 1.4f, decay: 0.3f, seed: 625));
            parts.Add(Noise(0.4f, 1.4f, 0.3f, 0.5f, attack: 1.2f, decay: 0.3f, seed: 626));
            parts.Add(Tone(Wave.Sine, 0.2f, 1.6f, 220, 880, 0.2f, attack: 1.3f, decay: 0.3f));
            parts.Add(Tone(Wave.Sine, 0.6f, 1.2f, 1760, 1764, 0.1f, attack: 1, decay: 0.3f, vibrato: 0.004f, vibratoRate: 6));
            foreach (float at in new[] { 0.1f, 0.7f, 1.15f, 1.45f, 1.65f })
                parts.Add(Tone(Wave.Triangle, at, 0.16f, 74, 48, 0.4f, decay: 4));
            return Mix(parts, 0.75f);
        }

        // The stroke: a white crack, the stop of a breath, then the air closing behind it.
        internal static float[] KyleFlashRelease()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.1f, 0.9f, 0.95f, decay: 5, seed: 627));
            parts.Add(Tone(Wave.Saw, 0, 0.12f, 3200, 700, 0.24f, decay: 3));
            Bell(parts, 0.01f, 1.3f, 2093, 0.3f);
            Bell(parts, 0.02f, 1.1f, 3136, 0.16f);
            parts.Add(Noise(0.17f, 0.9f, 0.8f, 0.3f, attack: 0.02f, decay: 3, seed: 628));
            parts.Add(Tone(Wave.Triangle, 0.17f, 0.6f, 130, 38, 0.7f, decay: 3));
            Crackle(parts, 0.3f, 0.5f, 8, 0.2f, 629);
            return Mix(parts, 0.95f);
        }

        // The last day coming back (its wind-up): a castle's bell a long way off, fire, a low chord that will not
        // resolve.
        internal static float[] KyleDuskCharge()
        {
            var parts = new List<Part>();
            foreach (float at in new[] { 0f, 0.9f, 1.7f }) Bell(parts, at, 1.1f, 196, 0.3f);
            parts.Add(Tone(Wave.Saw, 0, 2.3f, 73.4f, 73.4f, 0.16f, attack: 1, decay: 0.4f));
            parts.Add(Tone(Wave.Saw, 0, 2.3f, 87.3f, 87.3f, 0.12f, attack: 1.3f, decay: 0.4f));
            parts.Add(Tone(Wave.Saw, 0.6f, 1.7f, 103.8f, 103.8f, 0.12f, attack: 1.2f, decay: 0.4f));
            parts.Add(Noise(0, 2.3f, 0.4f, 0.1f, attack: 1.6f, decay: 0.3f, seed: 631));
            Crackle(parts, 0.4f, 1.7f, 9, 0.22f, 632);
            return Mix(parts, 0.85f);
        }

        // Seven strokes: under each stroke's own cut, a heart that beats faster and faster and strings that climb with it.
        internal static float[] KyleSevenRelease()
        {
            var parts = new List<Part>();
            float at = 0;
            for (int k = 0; k < 14; k++)
            {
                parts.Add(Tone(Wave.Triangle, at, 0.15f, 84, 46, 0.55f, decay: 4));
                at += 0.3f - 0.013f * k;
            }
            float[] climb = { 146.8f, 164.8f, 174.6f, 196, 220, 233.1f, 277.2f };
            for (int k = 0; k < climb.Length; k++)
            {
                parts.Add(Tone(Wave.Saw, k * 0.4f, 0.44f, climb[k], climb[k], 0.12f + 0.015f * k, attack: 0.03f, decay: 1));
                parts.Add(Tone(Wave.Saw, k * 0.4f, 0.44f, climb[k] * 2, climb[k] * 2, 0.06f + 0.01f * k, attack: 0.03f, decay: 1, vibrato: 0.008f, vibratoRate: 7));
            }
            return Mix(parts, 0.8f);
        }

        // The evening breaks and it is morning: glass, then a chord of the village's song, a bird.
        internal static float[] KyleDawnBreak()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.16f, 0.6f, 0.95f, decay: 5, seed: 633));
            foreach (var (at, pitch) in new[] { (0f, 2489f), (0.05f, 3322f), (0.11f, 2793f), (0.2f, 3951f) }) Bell(parts, at, 0.5f, pitch, 0.12f);
            foreach (float pitch in new[] { 261.6f, 329.6f, 392f, 523.3f })
                parts.Add(Tone(Wave.Triangle, 0.3f, 1.6f, pitch, pitch, 0.13f, attack: 0.35f, decay: 2));
            foreach (float at in new[] { 1f, 1.16f, 1.42f }) parts.Add(Tone(Wave.Sine, at, 0.1f, 2900, 3700, 0.07f, attack: 0.02f, decay: 3));
            return Mix(parts, 0.75f);
        }

        // It is over: the sword set in the earth, his knee, one breath let out, and the song's first three notes.
        internal static float[] KyleYieldEnd()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.18f, 0.7f, 0.15f, decay: 5, seed: 635));
            parts.Add(Tone(Wave.Triangle, 0, 0.18f, 130, 58, 0.5f, decay: 4));
            Bell(parts, 0.02f, 0.8f, 1174, 0.12f);
            parts.Add(Noise(0.5f, 0.6f, 0.16f, 0.35f, attack: 0.15f, decay: 2.5f, seed: 636));
            foreach (var (at, pitch) in new[] { (0.8f, 261.6f), (1.1f, 329.6f), (1.4f, 392f) })
            {
                parts.Add(Tone(Wave.Triangle, at, 0.55f, pitch, pitch, 0.2f, attack: 0.03f, decay: 2.5f));
                parts.Add(Tone(Wave.Sine, at, 0.55f, pitch * 2, pitch * 2, 0.06f, attack: 0.03f, decay: 3));
            }
            return Mix(parts, 0.65f);
        }
    }
}
