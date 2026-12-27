using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the dragon of the red star (EB8, Docs/EndgameBosses/RedDragon.md 소리): a throat as wide as a cave,
    // fire let out of it, a body that shakes the ground, and the star's own thin red ringing under all of it. Each is made
    // whole here (22050 Hz, mono).
    static partial class SoundArt
    {
        // A great throat: a saw low down, torn by a slower one beside it, with breath over it.
        static void Growl(List<Part> parts, float at, float len, float from, float to, float vol, int seed, float rough = 0.05f)
        {
            parts.Add(Tone(Wave.Saw, at, len, from, to, vol * 0.62f, attack: len * 0.16f, decay: 1.5f, vibrato: rough, vibratoRate: 23));
            parts.Add(Tone(Wave.Saw, at + 0.012f, len * 0.96f, from * 1.49f, to * 1.52f, vol * 0.34f, attack: len * 0.2f, decay: 1.7f, vibrato: rough * 1.3f, vibratoRate: 31));
            parts.Add(Tone(Wave.Triangle, at, len, from * 0.5f, to * 0.5f, vol * 0.7f, attack: len * 0.1f, decay: 1.3f));
            parts.Add(Noise(at, len, vol * 0.42f, 0.3f, attack: len * 0.18f, decay: 1.6f, seed: seed));
        }

        // The star in it: one thin high note bending down, with its fifth.
        static void RedStar(List<Part> parts, float at, float len, float pitch, float vol)
        {
            parts.Add(Tone(Wave.Sine, at, len, pitch, pitch * 0.94f, vol, attack: len * 0.3f, decay: 1.6f, vibrato: 0.01f, vibratoRate: 6));
            parts.Add(Tone(Wave.Sine, at + len * 0.1f, len * 0.9f, pitch * 1.498f, pitch * 1.4f, vol * 0.5f, attack: len * 0.4f, decay: 1.8f, vibrato: 0.012f, vibratoRate: 7));
        }

        public static float[] DragonRoar()
        {
            var parts = new List<Part>();
            Growl(parts, 0, 0.5f, 92, 210, 0.5f, 1301);
            Growl(parts, 0.28f, 1.7f, 236, 66, 1, 1303, 0.07f);
            parts.Add(Noise(0.3f, 1.5f, 0.6f, 0.55f, attack: 0.08f, decay: 1.8f, seed: 1305));
            parts.Add(Tone(Wave.Sine, 0.3f, 1.7f, 58, 34, 0.7f, attack: 0.05f, decay: 1.3f));
            Growl(parts, 0.62f, 1.5f, 180, 58, 0.26f, 1307);
            RedStar(parts, 0.4f, 1.5f, 1244, 0.05f);
            return Mix(parts, 0.98f);
        }

        // Struck where it is soft.
        public static float[] DragonHurt()
        {
            var parts = new List<Part>();
            Growl(parts, 0, 0.62f, 330, 118, 0.9f, 1311, 0.09f);
            Growl(parts, 0.42f, 0.8f, 128, 62, 0.6f, 1313);
            parts.Add(Tone(Wave.Sine, 0.46f, 0.5f, 74, 30, 0.8f, attack: 0.004f, decay: 4));
            return Mix(parts, 0.95f);
        }

        public static float[] DragonStep()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 78, 32, 1, attack: 0.003f, decay: 6));
            parts.Add(Noise(0, 0.05f, 0.4f, 0.25f, attack: 0.001f, decay: 9, seed: 1321));
            Crackle(parts, 0.03f, 0.2f, 5, 0.12f, 1323);
            return Mix(parts, 0.7f);
        }

        // A part of it gives: horn and scale going, and what was hot behind them.
        public static float[] DragonBreak()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.07f, 1, 0.8f, attack: 0.001f, decay: 9, seed: 1331));
            parts.Add(Tone(Wave.Triangle, 0, 0.16f, 720, 180, 0.6f, attack: 0.001f, decay: 7));
            parts.Add(Tone(Wave.Sine, 0.01f, 0.5f, 120, 40, 0.9f, attack: 0.002f, decay: 5));
            Crackle(parts, 0.04f, 0.6f, 18, 0.34f, 1333);
            parts.Add(Noise(0.05f, 0.6f, 0.4f, 0.4f, attack: 0.02f, decay: 4, seed: 1335));
            return Mix(parts, 0.98f);
        }

        // The star that was filling in its breast is put out.
        public static float[] DragonStarBreak()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.1f, 1, 0.9f, attack: 0.001f, decay: 7, seed: 1341));
            foreach (var (at, pitch) in new[] { (0f, 1975f), (0.03f, 1480f), (0.07f, 1109f), (0.13f, 740f), (0.2f, 494f) }) Bell(parts, at, 0.9f, pitch, 0.28f);
            parts.Add(Tone(Wave.Sine, 0, 1.2f, 160, 28, 1, attack: 0.002f, decay: 3));
            parts.Add(Noise(0.06f, 1.3f, 0.45f, 0.2f, attack: 0.03f, decay: 2.6f, seed: 1343));
            Crackle(parts, 0.1f, 1.0f, 20, 0.22f, 1345);
            return Mix(parts, 0.98f);
        }

        // Asleep, and then not: one long breath through a coal.
        public static float[] DragonBreathe()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.9f, 0.5f, 0.12f, attack: 0.5f, decay: 1.2f, seed: 1351));
            Growl(parts, 0.7f, 1.0f, 52, 68, 0.6f, 1353);
            Crackle(parts, 0.6f, 1.0f, 9, 0.1f, 1355);
            return Mix(parts, 0.8f);
        }

        // It shakes the ash off, scales rattling down its length.
        public static float[] DragonShake()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 9; k++) parts.Add(Noise(0.055f * k, 0.09f, 0.55f - 0.04f * k, 0.5f + 0.04f * (k % 3), attack: 0.006f, decay: 5, seed: 1361 + k));
            Crackle(parts, 0, 0.6f, 24, 0.2f, 1375);
            return Mix(parts, 0.75f);
        }

        // A paw with all of it behind it.
        public static float[] DragonSlam()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.9f, 0.6f, attack: 0.001f, decay: 9, seed: 1381));
            parts.Add(Tone(Wave.Sine, 0, 0.7f, 116, 30, 1, attack: 0.002f, decay: 4.4f));
            foreach (float at in new[] { 0f, 0.016f, 0.034f }) parts.Add(Noise(at, 0.13f, 0.34f, 0.85f, attack: 0.002f, decay: 7, seed: 1383 + (int)(at * 1000)));
            Crackle(parts, 0.05f, 0.6f, 14, 0.28f, 1391);
            return Mix(parts, 0.98f);
        }

        public static float[] DragonCrack()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.7f, 0.7f, attack: 0.001f, decay: 9, seed: 1401));
            parts.Add(Tone(Wave.Sine, 0, 0.36f, 92, 40, 0.7f, attack: 0.003f, decay: 5));
            Crackle(parts, 0.01f, 0.4f, 16, 0.4f, 1403);
            return Mix(parts, 0.8f);
        }

        // As long as a tree, coming round.
        public static float[] DragonTail()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.42f, 0.8f, 0.4f, attack: 0.09f, decay: 3.4f, seed: 1411));
            parts.Add(Tone(Wave.Sine, 0, 0.4f, 150, 60, 0.4f, attack: 0.05f, decay: 3.4f));
            parts.Add(Noise(0.1f, 0.5f, 0.45f, 0.16f, attack: 0.02f, decay: 3.4f, seed: 1413));
            Crackle(parts, 0.1f, 0.4f, 10, 0.2f, 1415);
            return Mix(parts, 0.9f);
        }

        // Spines let go, six at once.
        public static float[] DragonSpike()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 6; k++)
            {
                parts.Add(Tone(Wave.Triangle, 0.012f * k, 0.12f, 1250 - 90 * k, 420, 0.24f, attack: 0.001f, decay: 7));
                parts.Add(Noise(0.012f * k, 0.09f, 0.3f, 0.8f, attack: 0.001f, decay: 7, seed: 1421 + k));
            }
            parts.Add(Tone(Wave.Sine, 0, 0.25f, 130, 55, 0.5f, attack: 0.002f, decay: 6));
            return Mix(parts, 0.85f);
        }

        // Fire let out of it.
        public static float[] DragonFlame()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.8f, 0.95f, 0.34f, attack: 0.03f, decay: 2.4f, seed: 1431));
            parts.Add(Noise(0.02f, 0.6f, 0.5f, 0.75f, attack: 0.02f, decay: 3.4f, seed: 1433));
            Growl(parts, 0, 0.7f, 74, 48, 0.4f, 1435);
            Crackle(parts, 0.1f, 0.7f, 12, 0.2f, 1437);
            return Mix(parts, 0.95f);
        }

        // Red light drawn in: it runs backwards, up and cut off.
        public static float[] DragonInhale()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.5f, 0.6f, 0.4f, attack: 0.44f, decay: 0.6f, seed: 1441));
            parts.Add(Tone(Wave.Sine, 0, 0.5f, 90, 260, 0.45f, attack: 0.4f, decay: 0.8f));
            RedStar(parts, 0, 0.6f, 988, 0.16f);
            parts.Add(Tone(Wave.Sine, 0.48f, 0.3f, 84, 38, 0.7f, attack: 0.002f, decay: 5));
            return Mix(parts, 0.85f);
        }

        // A stone of its star, down.
        public static float[] DragonMeteor()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.08f, 0.95f, 0.5f, attack: 0.001f, decay: 7, seed: 1451));
            parts.Add(Tone(Wave.Sine, 0, 0.7f, 140, 32, 1, attack: 0.002f, decay: 4));
            Bell(parts, 0.01f, 0.7f, 622, 0.14f);
            Bell(parts, 0.03f, 0.6f, 932, 0.08f);
            parts.Add(Noise(0.03f, 0.7f, 0.5f, 0.24f, attack: 0.02f, decay: 3.4f, seed: 1453));
            Crackle(parts, 0.06f, 0.6f, 12, 0.24f, 1455);
            return Mix(parts, 0.95f);
        }

        // Links of it pulled tight.
        public static float[] DragonChain()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 6; k++) Clink(parts, 0.028f * k, 520 * MathF.Pow(1.122f, k % 4), 0.55f - 0.04f * k, 1462 + k);
            Clash(parts, 0.17f, 0.4f, 1469, ring: 0.6f, pitch: 0.7f);
            parts.Add(Noise(0.15f, 0.14f, 0.5f, 0.8f, attack: 0.002f, decay: 6, seed: 1461));
            parts.Add(Tone(Wave.Sine, 0.15f, 0.4f, 110, 48, 0.7f, attack: 0.002f, decay: 5));
            return Mix(parts, 0.85f);
        }

        // Its heart, with nothing before it.
        public static float[] DragonHeart()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.34f, 86, 36, 1, attack: 0.004f, decay: 5));
            parts.Add(Tone(Wave.Sine, 0.17f, 0.5f, 68, 30, 0.85f, attack: 0.004f, decay: 4.4f));
            parts.Add(Noise(0.16f, 0.4f, 0.24f, 0.2f, attack: 0.01f, decay: 4, seed: 1471));
            parts.Add(Swish(0.14f, 0.46f, 0.3f, 500, 1500, 260, 1473, q: 1.6f, crest: 0.25f));
            return Mix(parts, 0.95f);
        }

        // Two wings the size of sails, once.
        public static float[] DragonWing()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.5f, 0.9f, 0.2f, attack: 0.12f, decay: 3, seed: 1481));
            parts.Add(Tone(Wave.Sine, 0.02f, 0.4f, 70, 44, 0.6f, attack: 0.08f, decay: 3.4f));
            parts.Add(Noise(0.12f, 0.3f, 0.35f, 0.5f, attack: 0.03f, decay: 5, seed: 1483));
            return Mix(parts, 0.8f);
        }

        // All of it out of the air at once.
        public static float[] DragonCrash()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.09f, 1, 0.5f, attack: 0.001f, decay: 6, seed: 1491));
            parts.Add(Tone(Wave.Sine, 0, 1.4f, 104, 24, 1, attack: 0.002f, decay: 2.8f));
            parts.Add(Noise(0.03f, 1.4f, 0.6f, 0.2f, attack: 0.02f, decay: 2.4f, seed: 1493));
            Crackle(parts, 0.08f, 1.2f, 26, 0.3f, 1495);
            Growl(parts, 0.05f, 0.6f, 96, 52, 0.3f, 1497);
            return Mix(parts, 0.98f);
        }

        // Its last: it goes on breathing out for a long time, the star's note with it, and that stops too.
        public static float[] DragonFall()
        {
            var parts = new List<Part>();
            Growl(parts, 0, 1.0f, 250, 96, 0.85f, 1501, 0.08f);
            Growl(parts, 0.9f, 1.5f, 104, 40, 0.65f, 1503, 0.03f);
            parts.Add(Noise(1.4f, 1.9f, 0.32f, 0.14f, attack: 0.5f, decay: 1.6f, seed: 1505));
            RedStar(parts, 0.6f, 2.7f, 1318, 0.12f);
            RedStar(parts, 2.0f, 1.4f, 659, 0.09f);
            return Mix(parts, 0.95f);
        }

        // ---- 떨어지는 별비, 붉은 초신성 ----

        // It calls up, and something answers a long way off, coming nearer: the air of it, falling, again and again.
        public static float[] DragonRainCharge()
        {
            var parts = new List<Part>();
            Growl(parts, 0, 1.3f, 110, 262, 0.62f, 1511);
            for (int k = 0; k < 7; k++)
            {
                parts.Add(Swish(0.5f + 0.16f * k, 0.5f, 0.2f + 0.06f * k, 3000, 2600 - 180 * k, 500 - 30 * k, 1515 + k, q: 3, crest: 0.4f));
                parts.Add(Tone(Wave.Sine, 0.5f + 0.16f * k, 0.4f, 392 - 24 * k, 196 - 12 * k, 0.07f + 0.015f * k, attack: 0.15f, decay: 2));
            }
            parts.Add(Noise(0.7f, 1.3f, 0.5f, 0.3f, attack: 1.0f, decay: 1, seed: 1513));
            return Mix(parts, 0.95f);
        }

        // One goes by low overhead.
        public static float[] DragonRainFall()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Triangle, 0, 0.36f, 1700, 190, 0.35f, attack: 0.02f, decay: 3));
            parts.Add(Noise(0, 0.6f, 0.9f, 0.6f, attack: 0.05f, decay: 3.4f, seed: 1521));
            parts.Add(Tone(Wave.Sine, 0.05f, 0.7f, 120, 34, 0.9f, attack: 0.01f, decay: 4));
            Crackle(parts, 0.1f, 0.6f, 12, 0.2f, 1523);
            return Mix(parts, 0.95f);
        }

        // Its breast opens and the star in it turns up: four notes piling up and a beat coming faster.
        public static float[] DragonNovaCharge()
        {
            var parts = new List<Part>();
            float at = 0;
            for (int k = 0; k < 8; k++)
            {
                parts.Add(Tone(Wave.Sine, at, 0.24f, 78 + 5 * k, 36, 0.4f + 0.05f * k, attack: 0.004f, decay: 5));
                at += 0.32f - 0.025f * k;
            }
            foreach (var (from, pitch) in new[] { (0f, 330f), (0.4f, 494f), (0.8f, 659f), (1.2f, 988f) }) RedStar(parts, from, 2.1f - from, pitch, 0.12f);
            parts.Add(Noise(0.3f, 1.8f, 0.45f, 0.3f, attack: 1.6f, decay: 0.8f, seed: 1531));
            return Mix(parts, 0.95f);
        }

        // It goes: nothing for the first instant but its light, and then all of it.
        public static float[] DragonNovaRelease()
        {
            var parts = new List<Part>();
            Bell(parts, 0, 1.4f, 1318, 0.2f);
            Bell(parts, 0.01f, 1.3f, 1976, 0.12f);
            parts.Add(Noise(0.05f, 0.1f, 1, 0.8f, attack: 0.002f, decay: 6, seed: 1541));
            parts.Add(Tone(Wave.Sine, 0.05f, 1.7f, 130, 22, 1, attack: 0.004f, decay: 2.2f));
            parts.Add(Noise(0.07f, 1.7f, 0.7f, 0.3f, attack: 0.03f, decay: 2, seed: 1543));
            parts.Add(Noise(0.3f, 1.4f, 0.3f, 0.12f, attack: 0.3f, decay: 1.6f, seed: 1545));
            Crackle(parts, 0.2f, 1.4f, 22, 0.2f, 1547);
            return Mix(parts, 0.98f);
        }
    }
}
