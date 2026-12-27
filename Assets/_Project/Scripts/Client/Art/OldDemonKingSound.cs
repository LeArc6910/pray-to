using System.Collections.Generic;

namespace Game.Client
{
    // The old demon king's sounds (Docs/EndgameBosses.md EB5): black fire that hums low, a shadow's making as a breath
    // wound backwards, a lullaby on a child's music box under it all, and one bird at the end.
    static partial class SoundArt
    {
        // The first notes of the lullaby, as the music has it too.
        static readonly float[] Lullaby = { 659.3f, 587.3f, 523.3f, 587.3f, 659.3f, 880f };

        // Black fire gathering in a palm: a hum that thickens, sparks drawn in.
        internal static float[] DemonFireAim()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Saw, 0, 0.85f, 62, 88, 0.26f, attack: 0.5f, decay: 0.6f, vibrato: 0.02f, vibratoRate: 9));
            parts.Add(Tone(Wave.Sine, 0, 0.85f, 124, 178, 0.24f, attack: 0.5f, decay: 0.6f));
            parts.Add(Noise(0, 0.85f, 0.3f, 0.25f, attack: 0.6f, decay: 0.5f, seed: 701));
            Crackle(parts, 0.15f, 0.6f, 6, 0.16f, 702);
            return Mix(parts, 0.55f);
        }

        // It bursts: a soft deep thud with no ring to it, and the flame left breathing.
        internal static float[] DemonFire()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.4f, 128, 36, 0.8f, decay: 3));
            parts.Add(Noise(0, 0.22f, 0.7f, 0.35f, decay: 4, seed: 703));
            parts.Add(Noise(0.08f, 0.8f, 0.45f, 0.14f, attack: 0.1f, decay: 2, seed: 704));
            parts.Add(Tone(Wave.Saw, 0.04f, 0.7f, 74, 55, 0.18f, attack: 0.05f, decay: 2, vibrato: 0.04f, vibratoRate: 11));
            Crackle(parts, 0.1f, 0.5f, 7, 0.2f, 705);
            return Mix(parts, 0.8f);
        }

        // A sweep of the arm and the fan of flame that follows it.
        internal static float[] DemonGesture()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.34f, 0.8f, 0.55f, attack: 0.06f, decay: 3, seed: 706));
            parts.Add(Noise(0.06f, 0.6f, 0.6f, 0.2f, attack: 0.08f, decay: 2.4f, seed: 707));
            parts.Add(Tone(Wave.Saw, 0, 0.4f, 210, 70, 0.22f, attack: 0.03f, decay: 2.5f));
            parts.Add(Tone(Wave.Triangle, 0.03f, 0.3f, 110, 48, 0.5f, decay: 4));
            return Mix(parts, 0.75f);
        }

        // A lance pulled up out of the shadow: a long thin scrape under water.
        internal static float[] DemonSpearAim()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.7f, 0.3f, 0.5f, attack: 0.4f, decay: 0.8f, seed: 708));
            parts.Add(Tone(Wave.Saw, 0, 0.7f, 180, 540, 0.1f, attack: 0.4f, decay: 0.8f));
            parts.Add(Tone(Wave.Sine, 0.1f, 0.65f, 392, 415, 0.16f, attack: 0.3f, decay: 1.2f));
            return Mix(parts, 0.5f);
        }

        // Thrown home.
        internal static float[] DemonSpear()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.14f, 0.9f, 0.8f, decay: 5, seed: 709));
            parts.Add(Tone(Wave.Saw, 0, 0.2f, 1500, 180, 0.24f, decay: 4));
            parts.Add(Tone(Wave.Triangle, 0.02f, 0.34f, 150, 42, 0.7f, decay: 4));
            Bell(parts, 0.03f, 0.7f, 466, 0.16f);
            Bell(parts, 0.04f, 0.6f, 494, 0.1f);
            return Mix(parts, 0.8f);
        }

        // He turns and the embers leave him one after another.
        internal static float[] DemonSpiral()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 8; k++)
            {
                parts.Add(Noise(k * 0.055f, 0.16f, 0.34f, 0.6f, attack: 0.01f, decay: 4, seed: 711 + k));
                parts.Add(Tone(Wave.Sine, k * 0.055f, 0.16f, 300 + 34 * k, 190 + 20 * k, 0.2f, decay: 4));
            }
            parts.Add(Tone(Wave.Saw, 0, 0.7f, 82, 62, 0.2f, attack: 0.04f, decay: 2));
            return Mix(parts, 0.65f);
        }

        // Your own shadow stands up: a breath wound backwards, ending in a knock.
        internal static float[] DemonShadeRise()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.85f, 0.5f, 0.45f, attack: 0.82f, decay: 0.1f, seed: 721));
            parts.Add(Tone(Wave.Sine, 0, 0.85f, 130, 392, 0.24f, attack: 0.8f, decay: 0.1f));
            parts.Add(Tone(Wave.Sine, 0.1f, 0.75f, 139, 415, 0.16f, attack: 0.7f, decay: 0.1f));
            parts.Add(Noise(0.86f, 0.1f, 0.6f, 0.2f, decay: 6, seed: 722));
            parts.Add(Tone(Wave.Triangle, 0.86f, 0.2f, 96, 50, 0.6f, decay: 5));
            return Mix(parts, 0.7f);
        }

        // The stroke you made a breath ago, made again by it.
        internal static float[] DemonShade()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.26f, 0.7f, 0.22f, attack: 0.04f, decay: 3, seed: 723));
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 330, 98, 0.34f, attack: 0.02f, decay: 3));
            parts.Add(Tone(Wave.Triangle, 0.02f, 0.22f, 104, 52, 0.4f, decay: 4));
            return Mix(parts, 0.65f);
        }

        // The mirror crown called (its wind-up, 2.2 s): an organ's chord swelling, a glass rubbed round its rim.
        internal static float[] DemonCrownCharge()
        {
            var parts = new List<Part>();
            foreach (var (pitch, late) in new[] { (55f, 0f), (82.4f, 0.2f), (110f, 0.4f), (130.8f, 0.7f), (155.6f, 1.1f) })
            {
                parts.Add(Tone(Wave.Square, late, 2.15f - late, pitch, pitch, 0.09f, attack: 0.7f, decay: 0.3f));
                parts.Add(Tone(Wave.Sine, late, 2.15f - late, pitch * 2, pitch * 2, 0.08f, attack: 0.7f, decay: 0.3f));
            }
            parts.Add(Tone(Wave.Sine, 0.3f, 1.85f, 1244, 1318, 0.12f, attack: 1.4f, decay: 0.2f, vibrato: 0.006f, vibratoRate: 6));
            parts.Add(Noise(0, 2.15f, 0.3f, 0.12f, attack: 1.7f, decay: 0.2f, seed: 724));
            return Mix(parts, 0.75f);
        }

        // The crown over your head stops where it is: a cold iron clamp shut once.
        internal static float[] DemonCrownLock()
        {
            var parts = new List<Part>();
            Clink(parts, 0, 620, 0.5f, 725);
            Clink(parts, 0.05f, 410, 0.7f, 726);
            parts.Add(Tone(Wave.Triangle, 0.05f, 0.16f, 165, 92, 0.5f, attack: 0.002f, decay: 5));
            return Mix(parts, 0.55f);
        }

        // Lances out of the sky, all at once.
        internal static float[] DemonLance()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.16f, 1, 0.7f, decay: 4, seed: 726));
            parts.Add(Tone(Wave.Triangle, 0, 0.6f, 140, 30, 0.9f, decay: 3));
            parts.Add(Tone(Wave.Saw, 0, 0.16f, 1900, 240, 0.2f, decay: 4));
            Bell(parts, 0.03f, 1.1f, 311, 0.22f);
            Bell(parts, 0.05f, 0.9f, 330, 0.14f);
            parts.Add(Noise(0.1f, 0.8f, 0.5f, 0.15f, attack: 0.05f, decay: 2.4f, seed: 727));
            return Mix(parts, 0.9f);
        }

        // The lances going to ash.
        internal static float[] DemonAsh()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 1.3f, 0.4f, 0.6f, attack: 0.15f, decay: 1.8f, seed: 728));
            Crackle(parts, 0, 1, 12, 0.18f, 729);
            return Mix(parts, 0.4f);
        }

        // Lou's face (its sign): everything goes far off, and a child breathes in her sleep.
        internal static float[] DemonLou()
        {
            var parts = new List<Part>();
            foreach (float at in new[] { 0.05f, 0.95f })
            {
                parts.Add(Noise(at, 0.42f, 0.2f, 0.42f, attack: 0.3f, decay: 0.8f, seed: 731));
                parts.Add(Noise(at + 0.5f, 0.5f, 0.15f, 0.3f, attack: 0.14f, decay: 1.6f, seed: 732));
            }
            for (int k = 0; k < 4; k++) Bell(parts, 0.12f + k * 0.4f, 0.6f, Lullaby[k] * 2, 0.07f);
            parts.Add(Tone(Wave.Sine, 0, 1.9f, 220, 218, 0.06f, attack: 0.5f, decay: 0.6f));
            return Mix(parts, 0.45f);
        }

        // Struck through her, and he is the stronger for it: the box's comb torn, and a laugh of low fire.
        internal static float[] DemonLouHurt()
        {
            var parts = new List<Part>();
            foreach (var (at, pitch) in new[] { (0f, 1318f), (0.03f, 1397f), (0.07f, 988f) }) Bell(parts, at, 0.5f, pitch, 0.16f);
            parts.Add(Noise(0, 0.12f, 0.5f, 0.8f, decay: 5, seed: 733));
            foreach (float at in new[] { 0.12f, 0.3f, 0.48f })
                parts.Add(Tone(Wave.Saw, at, 0.17f, 92, 66, 0.4f, attack: 0.02f, decay: 2.5f, vibrato: 0.05f, vibratoRate: 14));
            return Mix(parts, 0.75f);
        }

        // He throws off the child's shape.
        internal static float[] DemonLouBreak()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.9f, 0.7f, 0.28f, attack: 0.03f, decay: 2.4f, seed: 734));
            parts.Add(Tone(Wave.Saw, 0, 0.8f, 58, 116, 0.34f, attack: 0.05f, decay: 2, vibrato: 0.03f, vibratoRate: 10));
            parts.Add(Tone(Wave.Triangle, 0, 0.4f, 150, 44, 0.6f, decay: 3));
            return Mix(parts, 0.8f);
        }

        // The steps wound back: the box played the wrong way round, footfalls in it.
        internal static float[] DemonStepsAim()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 6; k++)
            {
                float at = 0.04f + k * 0.23f;
                parts.Add(Tone(Wave.Sine, at, 0.22f, Lullaby[5 - k], Lullaby[5 - k], 0.17f, attack: 0.2f, decay: 0.1f));
                parts.Add(Noise(at + 0.17f, 0.06f, 0.4f, 0.15f, attack: 0.02f, decay: 4, seed: 741 + k));
            }
            parts.Add(Noise(0, 1.45f, 0.25f, 0.3f, attack: 1.2f, decay: 0.2f, seed: 747));
            return Mix(parts, 0.6f);
        }

        // One step gone over again: a small flame where a foot was.
        internal static float[] DemonStep()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.16f, 110, 52, 0.6f, decay: 4));
            parts.Add(Noise(0, 0.4f, 0.5f, 0.3f, attack: 0.02f, decay: 3, seed: 748));
            parts.Add(Tone(Wave.Sine, 0, 0.24f, 233, 156, 0.2f, attack: 0.02f, decay: 3));
            return Mix(parts, 0.55f);
        }

        // A mirror going dark: it cracks across, the pieces go, and what was in it goes down.
        internal static float[] DemonMirror()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.14f, 0.7f, 0.95f, decay: 5, seed: 751));
            Splinters(parts, 0.01f, 0.4f, 10, 0.5f, 2400, 752);
            parts.Add(Swish(0.02f, 0.4f, 0.4f, 4200, 3000, 500, 753, q: 1.4f, crest: 0.05f));
            parts.Add(Tone(Wave.Triangle, 0.02f, 0.5f, 98, 40, 0.4f, decay: 3));
            return Mix(parts, 0.65f);
        }

        // The long dark (the last finisher's wind-up): the organ falls a step at a time and does not come up.
        internal static float[] DemonNightCharge()
        {
            var parts = new List<Part>();
            float[] fall = { 110, 103.8f, 98, 92.5f };
            for (int k = 0; k < fall.Length; k++)
                foreach (float times in new[] { 0.5f, 1, 1.189f, 1.5f })
                    parts.Add(Tone(Wave.Square, k * 0.42f, 0.5f, fall[k] * times, fall[k] * times, 0.07f, attack: 0.06f, decay: 0.7f));
            parts.Add(Noise(0, 1.75f, 0.6f, 0.08f, attack: 1.4f, decay: 0.2f, seed: 752));
            return Mix(parts, 0.8f);
        }

        // The dark breaking over the hall in waves.
        internal static float[] DemonNight()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 3; k++)
            {
                float at = k * 0.25f;
                parts.Add(Noise(at, 0.7f, 0.8f, 0.1f, attack: 0.05f, decay: 2.4f, seed: 753 + k));
                parts.Add(Tone(Wave.Triangle, at, 0.5f, 84 - 8 * k, 30, 0.8f, attack: 0.02f, decay: 3));
            }
            parts.Add(Tone(Wave.Saw, 0, 1.3f, 55, 41, 0.24f, attack: 0.05f, decay: 2));
            return Mix(parts, 0.95f);
        }

        // And it is morning all the same: the lullaby's chord in its major, and one bird.
        internal static float[] DemonDawn()
        {
            var parts = new List<Part>();
            foreach (float pitch in new[] { 220f, 277.2f, 329.6f, 440f })
                parts.Add(Tone(Wave.Triangle, 0, 1.9f, pitch, pitch, 0.13f, attack: 0.5f, decay: 1.6f));
            Bell(parts, 0.1f, 1.2f, 1318, 0.1f);
            Bell(parts, 0.4f, 1.2f, 1760, 0.08f);
            foreach (var (at, from, to) in new[] { (0.85f, 2700f, 3500f), (1f, 3300f, 2900f), (1.18f, 3000f, 3900f), (1.42f, 3700f, 3100f), (1.55f, 3000f, 3500f) })
                parts.Add(Tone(Wave.Sine, at, 0.11f, from, to, 0.085f, attack: 0.02f, decay: 2.5f));
            return Mix(parts, 0.7f);
        }

        // A flame of the past lit: a lamp taking, and a note of the box.
        internal static float[] DemonMemory()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.22f, 0.3f, 0.5f, attack: 0.05f, decay: 3, seed: 756));
            Bell(parts, 0.05f, 0.9f, Lullaby[0], 0.24f);
            Bell(parts, 0.22f, 0.9f, Lullaby[2], 0.2f);
            Bell(parts, 0.39f, 1.1f, Lullaby[5], 0.22f);
            return Mix(parts, 0.6f);
        }

        // The hall coming down round the carpet.
        internal static float[] DemonHallFalls()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 1.7f, 0.9f, 0.07f, attack: 0.1f, decay: 1.5f, seed: 757));
            parts.Add(Tone(Wave.Triangle, 0, 0.9f, 72, 28, 0.8f, decay: 2));
            Crackle(parts, 0.05f, 1.1f, 14, 0.4f, 758);
            foreach (var (at, pitch) in new[] { (0.12f, 1976f), (0.3f, 2489f), (0.55f, 1661f) }) Bell(parts, at, 0.4f, pitch, 0.08f);
            return Mix(parts, 0.9f);
        }

        // The entrance (5 s on the screen): a music box that runs down, and under it the organ that was waiting. The child's
        // shadow rises (1 s), grows (to 3 s), and the crown lights (4 s).
        internal static float[] DemonEntrance()
        {
            var parts = new List<Part>();
            float at = 0;
            for (int k = 0; k < Lullaby.Length; k++)
            {
                Bell(parts, at, 0.8f, Lullaby[k], 0.2f - 0.015f * k);
                at += 0.24f + 0.06f * k;
            }
            parts.Add(Noise(0.7f, 2.4f, 0.5f, 0.14f, attack: 2, decay: 0.3f, seed: 761));
            foreach (var (pitch, late) in new[] { (55f, 0.9f), (82.4f, 1.4f), (110f, 1.9f), (164.8f, 2.4f) })
                parts.Add(Tone(Wave.Square, late, 4.4f - late, pitch, pitch, 0.085f, attack: 0.8f, decay: 1));
            parts.Add(Noise(3.5f, 0.9f, 0.8f, 0.2f, attack: 0.04f, decay: 2, seed: 762));
            parts.Add(Tone(Wave.Triangle, 3.5f, 0.7f, 120, 36, 0.7f, decay: 3));
            return Mix(parts, 0.85f);
        }

        // Put to sleep: the crown's fires gone out one by one, his knee, and the whole lullaby once, in the light.
        internal static float[] DemonFall()
        {
            var parts = new List<Part>();
            foreach (float at in new[] { 0.05f, 0.25f, 0.42f }) parts.Add(Noise(at, 0.24f, 0.35f, 0.5f, attack: 0.02f, decay: 4, seed: 763));
            parts.Add(Tone(Wave.Triangle, 0.95f, 0.25f, 104, 50, 0.55f, decay: 4));
            parts.Add(Noise(0.95f, 0.3f, 0.5f, 0.15f, decay: 4, seed: 764));
            for (int k = 0; k < Lullaby.Length; k++) Bell(parts, 1.3f + 0.3f * k, 1.1f, Lullaby[k], 0.2f);
            foreach (float pitch in new[] { 220f, 277.2f, 329.6f })
                parts.Add(Tone(Wave.Triangle, 2.3f, 1.6f, pitch, pitch, 0.1f, attack: 0.6f, decay: 1.6f));
            return Mix(parts, 0.7f);
        }
    }
}
