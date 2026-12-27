using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the void devourer (EB6, Docs/EndgameBossConcepts.md 소리): a whale's call, deep and long, its jaws and
    // its gulp, the breath of stars, isles going down. Each is made whole here (22050 Hz, mono).
    static partial class SoundArt
    {
        // A whale's voice gliding between two notes: a hollow tone with its overtones, wavering, and an echo off nothing.
        static void Moan(List<Part> parts, float at, float len, float from, float to, float vol, float waver = 0.012f)
        {
            float rise = len * 0.28f;
            parts.Add(Tone(Wave.Sine, at, len, from, to, vol, attack: rise, decay: 1.3f, vibrato: waver, vibratoRate: 4.2f));
            parts.Add(Tone(Wave.Triangle, at, len, from * 2, to * 2, vol * 0.3f, attack: rise * 1.2f, decay: 1.7f, vibrato: waver, vibratoRate: 4.2f));
            parts.Add(Tone(Wave.Sine, at + 0.02f, len * 0.9f, from * 3.01f, to * 3.01f, vol * 0.16f, attack: rise * 1.3f, decay: 2.2f, vibrato: waver * 1.4f, vibratoRate: 5));
            parts.Add(Tone(Wave.Sine, at + 0.34f, len * 0.8f, from, to, vol * 0.24f, attack: rise, decay: 1.8f, vibrato: waver, vibratoRate: 4));
        }

        // Stars, high and small, one after another.
        static void Glints(List<Part> parts, float at, float len, int count, float vol, int seed, float pitch = 1)
        {
            int[] steps = { 0, 7, 12, 3, 10, 15, 5, 19 };
            for (int k = 0; k < count; k++)
            {
                float t = at + len * k / count;
                Bell(parts, t, 0.32f, 1046.5f * pitch * MathF.Pow(2, steps[(k * 5 + seed) % steps.Length] / 12f), vol * (0.7f + 0.3f * (k % 2)));
            }
        }

        // Its call: up out of the deep, held, and down again.
        public static float[] WhaleCall()
        {
            var parts = new List<Part>();
            Moan(parts, 0, 1.5f, 82, 196, 0.62f);
            Moan(parts, 1.05f, 1.75f, 208, 70, 0.6f, 0.02f);
            parts.Add(Tone(Wave.Sine, 0, 2.6f, 41, 38, 0.4f, attack: 0.5f, decay: 1.1f));
            parts.Add(Noise(0, 2.4f, 0.1f, 0.12f, attack: 0.8f, decay: 1.4f, seed: 601));
            return Mix(parts, 0.95f);
        }

        // Something under the isles stirs.
        public static float[] WhaleDeep()
        {
            var parts = new List<Part>();
            Moan(parts, 0, 1.8f, 48, 74, 0.7f, 0.02f);
            parts.Add(Noise(0, 1.7f, 0.4f, 0.1f, attack: 1.0f, decay: 1, seed: 603));
            Crackle(parts, 0.5f, 1.2f, 10, 0.16f, 605);
            return Mix(parts, 0.85f);
        }

        // Up through the void: a rush, a burst, stars shaken off.
        public static float[] WhaleBreach()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.9f, 0.85f, 0.45f, attack: 0.04f, decay: 3.2f, seed: 607));
            parts.Add(Tone(Wave.Sine, 0, 0.8f, 60, 170, 0.7f, attack: 0.02f, decay: 2.6f));
            Moan(parts, 0.1f, 1.4f, 130, 246, 0.35f);
            Glints(parts, 0.25f, 1.0f, 9, 0.1f, 1);
            return Mix(parts, 0.95f);
        }

        // All of it coming down.
        public static float[] WhaleCrash()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.06f, 0.9f, 0.4f, attack: 0.001f, decay: 8, seed: 611));
            parts.Add(Tone(Wave.Sine, 0, 1.1f, 96, 27, 1, attack: 0.003f, decay: 3.4f));
            parts.Add(Noise(0.02f, 1.3f, 0.55f, 0.22f, attack: 0.02f, decay: 2.8f, seed: 613));
            Crackle(parts, 0.08f, 0.9f, 16, 0.26f, 615);
            Glints(parts, 0.15f, 0.7f, 5, 0.06f, 3);
            return Mix(parts, 0.97f);
        }

        // Down out of sight.
        public static float[] WhaleDive()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.8f, 0.6f, 0.4f, attack: 0.05f, decay: 3, seed: 617));
            parts.Add(Tone(Wave.Sine, 0, 0.9f, 190, 44, 0.6f, attack: 0.03f, decay: 2.2f, vibrato: 0.02f, vibratoRate: 6));
            return Mix(parts, 0.8f);
        }

        // Going by overhead.
        public static float[] WhalePass()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 1.3f, 0.8f, 0.34f, attack: 0.35f, decay: 2.4f, seed: 619));
            parts.Add(Tone(Wave.Saw, 0, 1.2f, 74, 46, 0.28f, attack: 0.3f, decay: 2.2f, vibrato: 0.02f, vibratoRate: 8));
            Moan(parts, 0.1f, 1.2f, 220, 146, 0.4f, 0.02f);
            return Mix(parts, 0.95f);
        }

        // Stars drawn together.
        public static float[] WhaleGather()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 8; k++) Bell(parts, 0.75f * (1 - MathF.Pow(1 - k / 8f, 1.6f)), 0.25f, 784 * MathF.Pow(2, k * 2 / 12f), 0.12f);
            parts.Add(Tone(Wave.Sine, 0, 0.9f, 110, 330, 0.3f, attack: 0.5f, decay: 1));
            parts.Add(Noise(0, 0.85f, 0.2f, 0.8f, attack: 0.6f, decay: 1.2f, seed: 623));
            return Mix(parts, 0.7f);
        }

        // Thrown out in a fan.
        public static float[] WhaleScatter()
        {
            var parts = new List<Part>();
            parts.Add(Swish(0, 0.34f, 1, 3600, 4200, 380, 627, q: 0.9f, crest: 0.06f));
            parts.Add(Tone(Wave.Sine, 0, 0.35f, 260, 90, 0.6f, attack: 0.002f, decay: 5));
            Splinters(parts, 0, 0.32f, 9, 0.4f, 2200, 628);
            return Mix(parts, 0.85f);
        }

        // The tail drawn back: old hide creaking.
        public static float[] WhaleCreak()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 13; k++) parts.Add(Tone(Wave.Saw, 0.05f * k, 0.05f, 88 + 6 * k, 74 + 6 * k, 0.2f, attack: 0.002f, decay: 6));
            Moan(parts, 0, 0.8f, 96, 150, 0.3f, 0.03f);
            return Mix(parts, 0.65f);
        }

        // And let go.
        public static float[] WhaleTail()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.22f, 0.7f, 0.6f, attack: 0.05f, decay: 5, seed: 631));
            parts.Add(Noise(0.09f, 0.05f, 0.95f, 0.5f, attack: 0.001f, decay: 9, seed: 633));
            parts.Add(Tone(Wave.Sine, 0.09f, 0.6f, 130, 34, 1, attack: 0.002f, decay: 4.6f));
            Crackle(parts, 0.14f, 0.5f, 10, 0.26f, 635);
            return Mix(parts, 0.95f);
        }

        // Everything drawn in, louder and higher until its mouth shuts on it.
        public static float[] WhaleInhale()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 1.4f, 0.75f, 0.5f, attack: 1.15f, decay: 0.8f, seed: 637));
            parts.Add(Noise(0, 1.4f, 0.4f, 0.85f, attack: 1.25f, decay: 0.8f, seed: 639));
            parts.Add(Tone(Wave.Sine, 0, 1.4f, 70, 240, 0.4f, attack: 1.0f, decay: 0.8f, vibrato: 0.03f, vibratoRate: 9));
            return Mix(parts, 0.88f);
        }

        // Its jaws coming open.
        public static float[] WhaleGape()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 9; k++) parts.Add(Tone(Wave.Saw, 0.06f * k, 0.06f, 66 + 3 * k, 58 + 3 * k, 0.26f, attack: 0.002f, decay: 5));
            Moan(parts, 0.1f, 1.1f, 64, 52, 0.6f, 0.03f);
            parts.Add(Noise(0.2f, 0.9f, 0.25f, 0.2f, attack: 0.3f, decay: 2, seed: 641));
            return Mix(parts, 0.85f);
        }

        // And meeting.
        public static float[] WhaleSnap()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.03f, 1, 0.75f, attack: 0.001f, decay: 11, seed: 643));
            parts.Add(Tone(Wave.Triangle, 0, 0.12f, 420, 160, 0.6f, attack: 0.001f, decay: 8));
            parts.Add(Tone(Wave.Sine, 0.005f, 0.45f, 140, 44, 0.95f, attack: 0.002f, decay: 5));
            parts.Add(Noise(0.03f, 0.35f, 0.35f, 0.3f, attack: 0.01f, decay: 5, seed: 645));
            return Mix(parts, 0.95f);
        }

        // Down its throat.
        public static float[] WhaleGulp()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 210, 62, 0.9f, attack: 0.02f, decay: 4));
            parts.Add(Tone(Wave.Sine, 0.2f, 0.42f, 150, 40, 0.9f, attack: 0.03f, decay: 3.6f));
            parts.Add(Noise(0.05f, 0.6f, 0.4f, 0.16f, attack: 0.08f, decay: 3, seed: 647));
            return Mix(parts, 0.9f);
        }

        // Its heart, heard from inside.
        public static float[] WhaleHeart()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.2f, 68, 42, 0.9f, attack: 0.008f, decay: 6));
            parts.Add(Tone(Wave.Sine, 0.2f, 0.26f, 58, 36, 0.7f, attack: 0.008f, decay: 6));
            return Mix(parts, 0.8f);
        }

        // Struck from inside: soft and wet.
        public static float[] WhaleBeat()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.14f, 0.6f, 0.25f, attack: 0.002f, decay: 7, seed: 649));
            parts.Add(Tone(Wave.Sine, 0, 0.2f, 170, 70, 0.8f, attack: 0.002f, decay: 6, vibrato: 0.05f, vibratoRate: 22));
            return Mix(parts, 0.8f);
        }

        // Spat out again.
        public static float[] WhaleSpit()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.22f, 60, 190, 0.7f, attack: 0.05f, decay: 3));
            parts.Add(Noise(0.12f, 0.5f, 0.8f, 0.45f, attack: 0.01f, decay: 5, seed: 653));
            parts.Add(Tone(Wave.Sine, 0.14f, 0.4f, 240, 80, 0.6f, attack: 0.005f, decay: 5));
            return Mix(parts, 0.9f);
        }

        // A ring of stars set alight all round it.
        public static float[] WhaleRing()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.7f, 190, 58, 0.7f, attack: 0.003f, decay: 4));
            parts.Add(Noise(0, 0.6f, 0.5f, 0.65f, attack: 0.02f, decay: 4, seed: 657));
            Bell(parts, 0, 1.2f, 523.3f, 0.28f);
            Bell(parts, 0.03f, 1.1f, 784, 0.2f);
            Glints(parts, 0.08f, 0.5f, 10, 0.12f, 4);
            return Mix(parts, 0.9f);
        }

        // Every star in it running to its throat.
        public static float[] WhaleBreathCharge()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 16; k++)
            {
                float u = k / 16f;
                Bell(parts, 1.7f * (1 - MathF.Pow(1 - u, 1.8f)), 0.22f, 392 * MathF.Pow(2, k * 1.5f / 12f), 0.07f + 0.09f * u);
            }
            parts.Add(Tone(Wave.Saw, 0, 1.85f, 55, 165, 0.24f, attack: 1.3f, decay: 0.7f, vibrato: 0.01f, vibratoRate: 7));
            parts.Add(Noise(0, 1.85f, 0.35f, 0.7f, attack: 1.6f, decay: 0.8f, seed: 659));
            Moan(parts, 0, 1.6f, 98, 196, 0.4f);
            return Mix(parts, 0.9f);
        }

        // The breath of stars, for as long as it goes round (3.2 seconds).
        public static float[] WhaleBreath()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.12f, 0.9f, 0.6f, attack: 0.002f, decay: 6, seed: 661));
            parts.Add(Noise(0, 3.3f, 0.6f, 0.62f, attack: 0.05f, decay: 0.9f, seed: 663));
            parts.Add(Noise(0, 3.3f, 0.45f, 0.2f, attack: 0.05f, decay: 0.9f, seed: 665));
            parts.Add(Tone(Wave.Saw, 0, 3.3f, 110, 104, 0.22f, attack: 0.03f, decay: 0.8f, vibrato: 0.015f, vibratoRate: 11));
            parts.Add(Tone(Wave.Sine, 0, 3.3f, 220, 208, 0.3f, attack: 0.03f, decay: 0.8f, vibrato: 0.02f, vibratoRate: 6));
            Glints(parts, 0.1f, 3.0f, 26, 0.07f, 5);
            return Mix(parts, 0.95f);
        }

        // Under them all, coming up: the longest call of all, and the void drawn in after it.
        public static float[] WhaleWorldCharge()
        {
            var parts = new List<Part>();
            Moan(parts, 0, 1.5f, 146, 55, 0.5f, 0.02f);
            Moan(parts, 1.1f, 1.9f, 46, 110, 0.7f, 0.02f);
            parts.Add(Noise(0.4f, 2.65f, 0.6f, 0.28f, attack: 2.3f, decay: 0.7f, seed: 667));
            parts.Add(Tone(Wave.Saw, 1.0f, 2.05f, 32, 78, 0.3f, attack: 1.7f, decay: 0.7f));
            Crackle(parts, 1.4f, 1.6f, 18, 0.2f, 669);
            return Mix(parts, 0.95f);
        }

        // Its mouth shut on the world.
        public static float[] WhaleWorld()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 1, 0.7f, attack: 0.001f, decay: 8, seed: 671));
            parts.Add(Tone(Wave.Sine, 0, 1.6f, 110, 24, 1, attack: 0.002f, decay: 2.6f));
            parts.Add(Noise(0.02f, 1.5f, 0.6f, 0.25f, attack: 0.02f, decay: 2.4f, seed: 673));
            parts.Add(Tone(Wave.Triangle, 0, 0.16f, 330, 120, 0.6f, attack: 0.001f, decay: 7));
            Glints(parts, 0.4f, 1.0f, 8, 0.07f, 6, 0.75f);
            return Mix(parts, 0.97f);
        }

        // Struck on its scales.
        public static float[] WhaleScale()
        {
            var parts = new List<Part>();
            Clink(parts, 0, 520, 0.5f, 678);
            parts.Add(Noise(0, 0.05f, 0.5f, 0.6f, attack: 0.001f, decay: 9, seed: 677));
            parts.Add(Tone(Wave.Sine, 0, 0.14f, 240, 130, 0.5f, attack: 0.001f, decay: 7));
            return Mix(parts, 0.65f);
        }

        // A part of it broken: glass and starlight, and a cry.
        public static float[] WhalePartBreak()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.9f, 0.85f, attack: 0.001f, decay: 8, seed: 681));
            for (int k = 0; k < 8; k++) Bell(parts, 0.012f * k * k, 0.3f, 1568 - 130 * k, 0.17f);
            Crackle(parts, 0.02f, 0.4f, 12, 0.3f, 683);
            Moan(parts, 0.06f, 0.95f, 330, 165, 0.5f, 0.04f);
            return Mix(parts, 0.95f);
        }

        // And grown back out of starlight.
        public static float[] WhaleRegrow()
        {
            var parts = new List<Part>();
            Glints(parts, 0, 0.7f, 8, 0.14f, 0, 0.75f);
            parts.Add(Tone(Wave.Sine, 0, 1, 130, 294, 0.45f, attack: 0.5f, decay: 1.6f, vibrato: 0.01f, vibratoRate: 6));
            return Mix(parts, 0.75f);
        }

        // An isle shaking loose.
        public static float[] WhaleIsleShake()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 1.95f, 0.6f, 0.13f, attack: 0.9f, decay: 0.9f, seed: 687));
            parts.Add(Tone(Wave.Sine, 0, 1.95f, 36, 48, 0.6f, attack: 0.7f, decay: 0.8f, vibrato: 0.06f, vibratoRate: 13));
            Crackle(parts, 0.1f, 1.7f, 26, 0.3f, 689);
            return Mix(parts, 0.85f);
        }

        // And going down.
        public static float[] WhaleIsleFall()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.08f, 0.95f, 0.5f, attack: 0.001f, decay: 7, seed: 691));
            parts.Add(Tone(Wave.Sine, 0, 1.9f, 100, 22, 0.95f, attack: 0.004f, decay: 1.9f));
            parts.Add(Noise(0.02f, 1.9f, 0.6f, 0.2f, attack: 0.05f, decay: 1.8f, seed: 693));
            Crackle(parts, 0.04f, 1.5f, 30, 0.34f, 695);
            return Mix(parts, 0.95f);
        }

        // Its last call, going down and out.
        public static float[] WhaleFall()
        {
            var parts = new List<Part>();
            Moan(parts, 0, 1.3f, 246, 220, 0.6f, 0.03f);
            Moan(parts, 0.95f, 2.0f, 208, 46, 0.65f, 0.035f);
            parts.Add(Tone(Wave.Sine, 0, 0.6f, 120, 36, 0.7f, attack: 0.003f, decay: 4));
            return Mix(parts, 0.95f);
        }

        // The stars it ate going free.
        public static float[] WhaleStars()
        {
            var parts = new List<Part>();
            int[] rise = { 0, 4, 7, 11, 12, 16, 19, 23, 24, 28, 31 };
            for (int k = 0; k < rise.Length; k++) Bell(parts, 0.11f * k, 0.8f, 523.3f * MathF.Pow(2, rise[k] / 12f), 0.17f);
            parts.Add(Noise(0, 1.6f, 0.2f, 0.85f, attack: 0.2f, decay: 2, seed: 697));
            parts.Add(Tone(Wave.Sine, 0, 1.8f, 130.8f, 130.8f, 0.3f, attack: 0.3f, decay: 1.6f));
            return Mix(parts, 0.85f);
        }
    }
}
