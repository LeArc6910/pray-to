using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What every blade in the game is made of: air and iron, never a note left ringing. A cut is heard as air parted,
    // a band of noise that rushes up past the ear and falls away again within a fifth of a second. A held high sine
    // at that place is heard as a bell, however quiet it is, because the noise around it is over long before it is
    // (Docs/SoundCredits.md 6차). ArtPreview --only sounds stops when an attack's sound rings like that again.
    static partial class SoundArt
    {
        // Noise through a narrow band whose middle moves from one pitch up to another and on to a third: the "슉" of
        // something fast going by. crest 0..1 is where in it the band is highest and loudest; q how narrow the band is
        // (1 air, 3 a whistle of it); flutter how much it stutters, for steel along wood.
        static Part Swish(float start, float seconds, float volume, float from, float peak, float to, int seed, float q = 1.1f, float crest = 0.35f, float flutter = 0)
        {
            return new Part
            {
                Start = start,
                Seconds = seconds,
                Render = (buffer, offset) =>
                {
                    int count = Samples(seconds);
                    uint state = 0x9E3779B9u * (uint)seed + 1;
                    float first = 0, second = 0, third = 0, fourth = 0, k = 1 / q, rough = 1;
                    for (int i = 0; i < count && offset + i < buffer.Length; i++)
                    {
                        state ^= state << 13;
                        state ^= state >> 17;
                        state ^= state << 5;
                        float white = (state & 0xFFFF) / 32767.5f - 1;
                        float along = i / (float)count;
                        float centre = along < crest
                            ? from * (float)Math.Pow(peak / from, along / crest)
                            : peak * (float)Math.Pow(to / peak, (along - crest) / (1 - crest));
                        float g = (float)Math.Tan(Math.PI * Math.Min(centre, 9800) / SampleRate);
                        float a = 1 / (1 + g * (g + k));
                        float band = a * (first + g * (white - second));
                        float low = second + g * band;
                        first = 2 * band - first;
                        second = 2 * low - second;
                        // Twice through the same band: once leaves so much hiss around it that the rush is not heard.
                        float again = a * (third + g * (band * k - fourth));
                        low = fourth + g * again;
                        third = 2 * again - third;
                        fourth = 2 * low - fourth;
                        float t = i / (float)SampleRate;
                        float swell = along < crest ? along / crest : (float)Math.Exp(-3.6f * (along - crest) / (1 - crest));
                        if (along < crest) swell *= swell;
                        if (flutter > 0 && i % 180 == 0) rough = 1 - flutter * ((state >> 16) & 0xFF) / 255f;
                        // The narrower and lower the band, the less of the noise is left in it.
                        float gain = Math.Min(5, (float)Math.Sqrt(7600 * q / Math.Max(200, centre)));
                        float tail = Math.Min(1, (seconds - t) / 0.005f);
                        buffer[offset + i] += again * k * gain * volume * swell * rough * Math.Max(0, tail);
                    }
                },
            };
        }

        // One stroke of a blade. weight 0 a thin quick one, 1 a big one with the whole body behind it; bright moves all
        // of it up or down, so that two swords are not the same sword.
        static void Cut(List<Part> parts, float at, float volume, int seed, float weight = 0, float bright = 1)
        {
            float seconds = 0.17f + 0.13f * weight;
            float peak = (5600 - 2300 * weight) * bright;
            float crest = 0.3f + 0.06f * weight;
            parts.Add(Swish(at, seconds, volume, 850 * bright, peak, (900 - 350 * weight) * bright, seed, q: 1.3f, crest: crest));
            // The edge itself: a hair of hiss where the stroke is fastest.
            parts.Add(Noise(at + seconds * crest - 0.012f, 0.035f, volume * (0.42f - 0.14f * weight), 0.97f, attack: 0.008f, decay: 7, seed: seed + 1));
            // And the weight of the arm under it, felt more than heard.
            parts.Add(Tone(Wave.Sine, at + seconds * crest * 0.6f, 0.1f + 0.1f * weight, 170 - 30 * weight, 62 - 18 * weight, volume * (0.3f + 0.5f * weight), attack: 0.012f, decay: 5));
        }

        // Steel along a scabbard, up as it comes out and down as it goes home: rough air, no note in it.
        static void Scrape(List<Part> parts, float at, float seconds, float volume, float from, float to, int seed)
        {
            float middle = (float)Math.Sqrt(from * to);
            parts.Add(Swish(at, seconds, volume, from, to > from ? to : middle, to, seed, q: 2.2f, crest: to > from ? 0.86f : 0.3f, flutter: 0.75f));
            parts.Add(Swish(at, seconds, volume * 0.4f, from * 2.1f, (to > from ? to : middle) * 1.9f, to * 2, seed + 1, q: 1.4f, crest: to > from ? 0.86f : 0.3f, flutter: 0.9f));
        }

        // The guard against the scabbard's mouth: wood and iron, dry.
        static void Clack(List<Part> parts, float at, float volume, int seed)
        {
            parts.Add(Noise(at, 0.022f, volume, 0.95f, attack: 0.001f, decay: 10, seed: seed));
            parts.Add(Tone(Wave.Triangle, at, 0.045f, 1240, 620, volume * 0.6f, attack: 0.001f, decay: 9));
            parts.Add(Tone(Wave.Triangle, at + 0.004f, 0.06f, 430, 240, volume * 0.7f, attack: 0.001f, decay: 8));
        }

        // Iron on iron: a burst and a handful of partials that do not belong together, gone before any of them is heard
        // as a note. ring 0..1 how long they are let live (at 1 the loudest is a fifth of a second).
        static void Clash(List<Part> parts, float at, float volume, int seed, float ring = 0.5f, float pitch = 1)
        {
            parts.Add(Noise(at, 0.045f, volume, 0.95f, attack: 0.001f, decay: 8, seed: seed));
            parts.Add(Noise(at + 0.004f, 0.09f + 0.09f * ring, volume * 0.35f, 0.7f, attack: 0.002f, decay: 6, seed: seed + 1));
            float[] partials = { 710, 1190, 1730, 2470, 3390, 4610 };
            for (int i = 0; i < partials.Length; i++)
            {
                float seconds = (0.06f + 0.16f * ring) * (1 - 0.1f * i);
                parts.Add(Tone(Wave.Sine, at, seconds, partials[i] * pitch, partials[i] * pitch * 0.985f, volume * (0.2f - 0.02f * i), attack: 0.001f, decay: 6));
            }
            parts.Add(Tone(Wave.Triangle, at, 0.07f, 260 * pitch, 110 * pitch, volume * 0.5f, attack: 0.001f, decay: 6));
        }

        // A small piece of iron struck: a link, a cog, a plate. The knock of it and two partials out of tune, a sixteenth
        // of a second, so that a run of them rattles instead of playing a tune.
        static void Clink(List<Part> parts, float at, float pitch, float volume, int seed)
        {
            parts.Add(Noise(at, 0.018f, volume, 0.92f, attack: 0.001f, decay: 9, seed: seed));
            parts.Add(Tone(Wave.Square, at, 0.04f, pitch, pitch * 0.9f, volume * 0.3f, attack: 0.001f, decay: 8));
            parts.Add(Tone(Wave.Triangle, at, 0.06f, pitch * 2.41f, pitch * 2.3f, volume * 0.35f, attack: 0.001f, decay: 7));
        }

        // Small hard splinters flung out and landing: ice, crystal, glass. Each is a tick with a pitch, not a chime.
        static void Splinters(List<Part> parts, float at, float seconds, int count, float volume, float pitch, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                uint state = 0x9E3779B9u * (uint)(seed + i) + 1;
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                float where = at + seconds * (i + (state & 0xFF) / 255f * 0.8f) / count;
                float high = pitch * (0.7f + ((state >> 8) & 0xFF) / 255f * 0.9f);
                float loud = volume * (1 - 0.6f * i / count);
                parts.Add(Noise(where, 0.016f, loud, 0.96f, attack: 0.001f, decay: 9, seed: seed + 40 + i));
                parts.Add(Tone(Wave.Triangle, where, 0.035f, high, high * 0.8f, loud * 0.45f, attack: 0.001f, decay: 8));
            }
        }
    }
}
