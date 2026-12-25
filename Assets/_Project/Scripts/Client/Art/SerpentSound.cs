using System.Collections.Generic;

namespace Game.Client
{
    // The tide serpent's own sounds on its beats (Docs/BossRemake.md 4): the lake coming in and going out, the bed heaved
    // up, a bubble giving way, and a wet back breaking the water.
    static partial class SoundArt
    {
        // Coming in: a rush that swells to where it breaks, stones rolled along under it.
        internal static float[] SerpentTide()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.55f, 0.62f, 0.2f, attack: 0.2f, decay: 3, seed: 2801));
            parts.Add(Noise(0.16f, 0.5f, 0.5f, 0.5f, attack: 0.08f, decay: 4, seed: 2802));
            parts.Add(Tone(Wave.Sine, 0, 0.6f, 48, 78, 0.6f, attack: 0.18f, decay: 3));
            for (int i = 0; i < 5; i++) parts.Add(Tone(Wave.Triangle, 0.12f + i * 0.06f, 0.05f, 210 - i * 17, 120, 0.12f, decay: 8));
            return Mix(parts, 0.85f);
        }

        // Going out: the same rush turned round, thinning to a suck and a few drops.
        internal static float[] SerpentDrain()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.5f, 0.5f, 0.55f, attack: 0.02f, decay: 3, seed: 2811));
            parts.Add(Noise(0.05f, 0.5f, 0.45f, 0.14f, attack: 0.05f, decay: 3, seed: 2812));
            parts.Add(Tone(Wave.Sine, 0.05f, 0.5f, 170, 52, 0.42f, attack: 0.05f, decay: 3));
            for (int i = 0; i < 4; i++) parts.Add(Tone(Wave.Sine, 0.38f + i * 0.07f, 0.06f, 520 + (i * 5 % 3) * 130, 900, 0.16f, decay: 7));
            return Mix(parts, 0.75f);
        }

        // The bed heaved up: a deep push, then the weight of it falling back.
        internal static float[] SerpentHeave()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.45f, 58, 112, 0.9f, attack: 0.02f, decay: 4));
            parts.Add(Noise(0, 0.28f, 0.65f, 0.35f, attack: 0.02f, decay: 5, seed: 2821));
            for (int i = 0; i < 5; i++) parts.Add(Noise(0.24f + i * 0.06f, 0.14f, 0.38f - i * 0.05f, 0.62f, decay: 6, seed: 2822 + i));
            return Mix(parts, 0.9f);
        }

        // A bubble's skin strained, then gone.
        internal static float[] SerpentBubble()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.08f, 190, 460, 0.55f, attack: 0.02f, decay: 2));
            parts.Add(Tone(Wave.Sine, 0.07f, 0.12f, 720, 150, 0.7f, decay: 6));
            parts.Add(Noise(0.07f, 0.16f, 0.5f, 0.7f, decay: 7, seed: 2831));
            for (int i = 0; i < 3; i++) parts.Add(Tone(Wave.Sine, 0.15f + i * 0.045f, 0.05f, 640 + i * 170, 980 + i * 170, 0.14f, decay: 7));
            return Mix(parts, 0.7f);
        }

        // A length of it breaking the water as it goes by: a rush that passes, and wet slaps down its back.
        internal static float[] SerpentSlide()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.26f, 0.55f, 0.5f, attack: 0.04f, decay: 5, seed: 2861));
            parts.Add(Tone(Wave.Sine, 0, 0.24f, 120, 58, 0.7f, attack: 0.02f, decay: 4));
            for (int i = 0; i < 4; i++) parts.Add(Noise(0.03f + i * 0.05f, 0.05f, 0.42f - i * 0.06f, 0.72f, decay: 7, seed: 2862 + i));
            return Mix(parts, 0.7f);
        }

        // Its back out of the water: scales dragged past one another, wet, and the slap of it going under.
        internal static float[] SerpentCoil()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.22f, 0.6f, 0.45f, decay: 5, seed: 2841));
            parts.Add(Tone(Wave.Sine, 0, 0.4f, 92, 44, 0.9f, decay: 4));
            for (int i = 0; i < 9; i++) parts.Add(Noise(0.08f + i * 0.045f, 0.03f, 0.26f, 0.85f, decay: 7, seed: 2842 + i));
            parts.Add(Tone(Wave.Saw, 0.06f, 0.4f, 66, 54, 0.16f, attack: 0.08f, decay: 3));
            parts.Add(Noise(0.5f, 0.2f, 0.45f, 0.3f, decay: 6, seed: 2855));
            return Mix(parts, 0.9f);
        }

        // The roar, under the sea: a voice too low to be one, two of it a little apart, and the bed shaken by it.
        internal static float[] SerpentAbyss()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Saw, 0, 0.95f, 74, 40, 0.5f, attack: 0.06f, decay: 2.4f));
            parts.Add(Tone(Wave.Saw, 0, 0.95f, 79, 42, 0.36f, attack: 0.09f, decay: 2.4f));
            parts.Add(Tone(Wave.Sine, 0, 1, 50, 30, 0.9f, attack: 0.03f, decay: 2.6f));
            parts.Add(Tone(Wave.Triangle, 0.05f, 0.7f, 236, 118, 0.2f, attack: 0.12f, decay: 3));
            parts.Add(Noise(0, 0.8f, 0.6f, 0.12f, attack: 0.05f, decay: 3, seed: 2871));
            for (int i = 0; i < 6; i++) parts.Add(Tone(Wave.Sine, 0.4f + i * 0.08f, 0.07f, 420 + (i * 7 % 4) * 90, 760 + i * 40, 0.13f, decay: 7));
            return Mix(parts, 0.95f);
        }

        // All of it out at once: the whole weight of it let go, a long rush away and the last of it down a hole.
        internal static float[] SerpentEbb()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.4f, 90, 36, 1, attack: 0.01f, decay: 4));
            parts.Add(Noise(0, 1.1f, 0.75f, 0.42f, attack: 0.03f, decay: 2.6f, seed: 2881));
            parts.Add(Noise(0.2f, 1, 0.45f, 0.14f, attack: 0.1f, decay: 2.6f, seed: 2882));
            parts.Add(Tone(Wave.Sine, 0.25f, 0.8f, 230, 58, 0.36f, attack: 0.1f, decay: 2.8f));
            for (int i = 0; i < 6; i++) parts.Add(Tone(Wave.Sine, 0.8f + i * 0.075f, 0.06f, 560 + (i * 5 % 3) * 150, 980, 0.15f, decay: 7));
            return Mix(parts, 0.95f);
        }

        // A name coming up from the deep: the pressure of it first, then its bubbles running on ahead.
        internal static float[] SerpentRises()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.75f, 36, 104, 0.9f, attack: 0.3f, decay: 2.4f));
            parts.Add(Tone(Wave.Triangle, 0.1f, 0.65f, 72, 208, 0.24f, attack: 0.3f, decay: 2.6f));
            for (int i = 0; i < 9; i++) parts.Add(Tone(Wave.Sine, 0.12f + i * 0.055f, 0.06f, 260 + i * 62, 430 + i * 84, 0.17f, decay: 6));
            parts.Add(Tone(Wave.Triangle, 0.4f, 0.6f, 415, 415, 0.3f, decay: 3));
            return Mix(parts, 0.85f);
        }

        // A name left by a wave: one run of it over the sand, and the sand drinking.
        internal static float[] SerpentSwash()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.5f, 0.8f, 0.5f, attack: 0.16f, decay: 3.4f, seed: 2891));
            parts.Add(Tone(Wave.Sine, 0, 0.45f, 66, 46, 0.7f, attack: 0.1f, decay: 3));
            for (int i = 0; i < 10; i++) parts.Add(Noise(0.36f + i * 0.04f, 0.03f, 0.22f - i * 0.016f, 0.9f, decay: 6, seed: 2892 + i));
            return Mix(parts, 0.85f);
        }
    }
}
