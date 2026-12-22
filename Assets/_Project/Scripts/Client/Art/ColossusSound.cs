using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the royal colossus (EB3, Docs/EndgameBosses.md 4): a clock the size of a house. Its beat, its bells,
    // its spring being wound, steam; time drawn in and let go. Each is made whole here (22050 Hz, mono).
    static partial class SoundArt
    {
        // One beat of it: wood and iron, high then low by turns.
        public static float[] ColossusTick(bool low)
        {
            var parts = new List<Part>();
            float pitch = low ? 0.72f : 1;
            parts.Add(Noise(0, 0.02f, 0.6f, 0.9f, attack: 0.001f, decay: 14, seed: 411));
            parts.Add(Tone(Wave.Triangle, 0, 0.09f, 920 * pitch, 640 * pitch, 0.5f, attack: 0.001f, decay: 9));
            parts.Add(Tone(Wave.Sine, 0.005f, 0.16f, 210 * pitch, 130 * pitch, 0.55f, attack: 0.002f, decay: 7));
            return Mix(parts, 0.8f);
        }

        // The hour struck with its own body: a deep bronze bell.
        public static float[] ColossusBell()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.04f, 0.5f, 0.6f, attack: 0.001f, decay: 10, seed: 417));
            Bell(parts, 0, 2.0f, 174.6f, 0.5f);
            Bell(parts, 0.004f, 1.6f, 261.6f, 0.22f);
            parts.Add(Tone(Wave.Sine, 0, 1.8f, 87.3f, 86.6f, 0.5f, attack: 0.003f, decay: 2.4f, vibrato: 0.004f, vibratoRate: 5));
            return Mix(parts, 0.9f);
        }

        // One toll of noon: the greatest bell of the city, its two low voices beating against each other.
        public static float[] ColossusNoon()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.6f, 0.5f, attack: 0.001f, decay: 9, seed: 421));
            Bell(parts, 0, 2.6f, 130.8f, 0.55f);
            Bell(parts, 0.006f, 2.2f, 196f, 0.24f);
            Bell(parts, 0.01f, 1.2f, 523.3f, 0.1f);
            parts.Add(Tone(Wave.Sine, 0, 2.6f, 65.4f, 65.0f, 0.55f, attack: 0.004f, decay: 1.9f));
            parts.Add(Tone(Wave.Sine, 0, 2.4f, 66.6f, 66.2f, 0.4f, attack: 0.004f, decay: 2.1f));
            // Dust and light coming down.
            parts.Add(Noise(0.05f, 1.0f, 0.18f, 0.85f, attack: 0.1f, decay: 4, seed: 423));
            return Mix(parts, 0.95f);
        }

        // Its spring wound: a ratchet, tooth after tooth, quickening, with the strain of the metal under it.
        public static float[] ColossusWind(float seconds, int teeth, bool back = false)
        {
            var parts = new List<Part>();
            for (int k = 0; k < teeth; k++)
            {
                float u = k / (float)teeth;
                float at = seconds * 0.9f * (back ? u * u : 1 - (1 - u) * (1 - u));
                float pitch = back ? 1.4f - 0.6f * u : 0.8f + 0.7f * u;
                parts.Add(Noise(at, 0.018f, 0.55f, 0.92f, attack: 0.001f, decay: 13, seed: 431 + k));
                parts.Add(Tone(Wave.Square, at, 0.035f, 760 * pitch, 520 * pitch, 0.22f, attack: 0.001f, decay: 10));
            }
            parts.Add(Tone(Wave.Saw, 0, seconds, back ? 170 : 85, back ? 80 : 165, 0.16f, attack: seconds * 0.3f, decay: 1.4f, vibrato: 0.03f, vibratoRate: 13));
            return Mix(parts, 0.85f);
        }

        // Steam let go under pressure.
        public static float[] ColossusSteam(float seconds = 0.9f)
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, seconds, 0.7f, 0.95f, attack: 0.02f, decay: 3.2f, seed: 441));
            parts.Add(Noise(0, seconds * 0.8f, 0.4f, 0.6f, attack: 0.03f, decay: 4, seed: 443));
            parts.Add(Tone(Wave.Sine, 0, seconds * 0.5f, 1900, 1500, 0.05f, attack: 0.02f, decay: 4, vibrato: 0.02f, vibratoRate: 17));
            return Mix(parts, 0.8f);
        }

        // Its fist coming down like the hammer of a bell: iron on stone.
        public static float[] ColossusSlam()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.9f, 0.5f, attack: 0.001f, decay: 9, seed: 447));
            parts.Add(Tone(Wave.Sine, 0, 0.55f, 120, 38, 0.95f, attack: 0.002f, decay: 5));
            Bell(parts, 0.004f, 0.9f, 233, 0.22f);
            Crackle(parts, 0.05f, 0.4f, 9, 0.28f, 449);
            return Mix(parts, 0.95f);
        }

        // Cogs flung out of its chest: a rattle of small wheels.
        public static float[] ColossusCogs()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 7; k++)
            {
                float at = k * 0.028f;
                Bell(parts, at, 0.22f, 980 + 170 * (k * 3 % 7), 0.2f);
                parts.Add(Noise(at, 0.02f, 0.35f, 0.9f, attack: 0.001f, decay: 13, seed: 451 + k));
            }
            parts.Add(Noise(0, 0.35f, 0.4f, 0.8f, attack: 0.01f, decay: 5, seed: 461));
            return Mix(parts, 0.85f);
        }

        // Time stopping: every sound drawn in, slower and slower beats, and a hush at the end.
        public static float[] ColossusTimeStop()
        {
            var parts = new List<Part>();
            float[] beats = { 0f, 0.22f, 0.5f, 0.86f, 1.32f, 1.9f };
            for (int k = 0; k < beats.Length; k++)
            {
                float pitch = 1 - 0.1f * k;
                parts.Add(Noise(beats[k], 0.02f, 0.5f, 0.9f, attack: 0.001f, decay: 12, seed: 463 + k));
                parts.Add(Tone(Wave.Triangle, beats[k], 0.12f + 0.03f * k, 900 * pitch, 560 * pitch, 0.45f, attack: 0.001f, decay: 7));
            }
            // Drawn in: rising out of nothing and cut.
            parts.Add(Tone(Wave.Sine, 0.3f, 1.75f, 420, 55, 0.4f, attack: 1.4f, decay: 0.6f, vibrato: 0.02f, vibratoRate: 6));
            parts.Add(Noise(0.4f, 1.6f, 0.35f, 0.5f, attack: 1.4f, decay: 0.8f, seed: 471));
            Bell(parts, 2.05f, 0.6f, 1318, 0.08f);
            return Mix(parts, 0.9f);
        }

        // Time let go: the hands all at once.
        public static float[] ColossusTimeGo()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Saw, 0, 0.9f, 70, 260, 0.35f, attack: 0.05f, decay: 2.5f));
            parts.Add(Noise(0, 1.1f, 0.7f, 0.6f, attack: 0.12f, decay: 2.6f, seed: 477));
            for (int k = 0; k < 12; k++)
                parts.Add(Tone(Wave.Square, k * 0.065f, 0.03f, 900 + 40 * k, 700 + 40 * k, 0.16f, attack: 0.001f, decay: 9));
            Bell(parts, 0, 1.4f, 174.6f, 0.3f);
            return Mix(parts, 0.92f);
        }

        // A hand of the clock setting off over the floor: a low rush with teeth in it.
        public static float[] ColossusHand()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.8f, 0.4f, 0.4f, attack: 0.2f, decay: 2.6f, seed: 481));
            parts.Add(Tone(Wave.Saw, 0, 0.7f, 62, 88, 0.25f, attack: 0.1f, decay: 2.4f));
            for (int k = 0; k < 6; k++) parts.Add(Tone(Wave.Square, 0.05f + k * 0.1f, 0.03f, 430, 350, 0.14f, attack: 0.001f, decay: 10));
            return Mix(parts, 0.75f);
        }

        // A hand stopped by a plate: a clunk that jars the whole works.
        public static float[] ColossusHeld()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.03f, 0.7f, 0.7f, attack: 0.001f, decay: 11, seed: 487));
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 180, 90, 0.7f, attack: 0.001f, decay: 6));
            Bell(parts, 0.01f, 0.7f, 659, 0.2f);
            Bell(parts, 0.06f, 0.6f, 988, 0.12f);
            return Mix(parts, 0.85f);
        }

        // A chain let go: the lock, the links running out, the end striking the floor.
        public static float[] ColossusChain()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.03f, 0.8f, 0.85f, attack: 0.001f, decay: 12, seed: 491));
            Bell(parts, 0, 0.5f, 523, 0.25f);
            for (int k = 0; k < 12; k++)
            {
                float at = 0.06f + 0.05f * k * (1 - 0.018f * k);
                Bell(parts, at, 0.12f, 700 + 230 * (k * 5 % 7) / 2f, 0.12f);
                parts.Add(Noise(at, 0.015f, 0.3f, 0.9f, attack: 0.001f, decay: 13, seed: 493 + k));
            }
            parts.Add(Tone(Wave.Sine, 0.62f, 0.3f, 130, 55, 0.6f, attack: 0.002f, decay: 6));
            return Mix(parts, 0.9f);
        }

        // It wakes: the works catching, tooth by tooth, a chord of old bells, and its breath let go.
        public static float[] ColossusEntrance()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 9; k++)
            {
                float at = 0.02f + 0.16f * k * (1 - 0.03f * k);
                parts.Add(Noise(at, 0.02f, 0.4f, 0.9f, attack: 0.001f, decay: 12, seed: 507 + k));
                parts.Add(Tone(Wave.Square, at, 0.04f, 420 + 30 * k, 320 + 30 * k, 0.16f, attack: 0.001f, decay: 9));
            }
            parts.Add(Tone(Wave.Saw, 0, 1.5f, 40, 78, 0.3f, attack: 0.9f, decay: 1.2f));
            Bell(parts, 1.15f, 1.7f, 146.8f, 0.4f);
            Bell(parts, 1.17f, 1.5f, 220f, 0.22f);
            parts.Add(Noise(1.2f, 1.1f, 0.35f, 0.9f, attack: 0.05f, decay: 3, seed: 521));
            return Mix(parts, 0.92f);
        }

        // Its spring running all the way down.
        public static float[] ColossusFall()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 26; k++)
            {
                float u = k / 26f, at = 2.3f * u * (0.45f + 0.55f * u);
                parts.Add(Tone(Wave.Square, at, 0.04f, 900 - 560 * u, 640 - 420 * u, 0.2f * (1 - 0.5f * u), attack: 0.001f, decay: 9));
                parts.Add(Noise(at, 0.015f, 0.35f * (1 - 0.5f * u), 0.9f, attack: 0.001f, decay: 13, seed: 523 + k));
            }
            parts.Add(Tone(Wave.Saw, 0, 2.4f, 190, 34, 0.24f, attack: 0.05f, decay: 1.2f, vibrato: 0.03f, vibratoRate: 9));
            Bell(parts, 2.3f, 1.2f, 98, 0.5f);
            parts.Add(Tone(Wave.Sine, 2.3f, 0.6f, 90, 34, 0.8f, attack: 0.003f, decay: 5));
            return Mix(parts, 0.95f);
        }
    }
}
