using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the black hydra (EB9, Docs/BlackHydra.md). It does not speak: three throats hiss, and water does the
    // rest. The fierce head's throat is hoarse and in the middle, the sly one's thin and high, the drowsy one's wide, low
    // and always late; heard one by one they tell which head it is. Nothing here has a saw in it (that is the dragon's)
    // and no note is a chord until the lake is clear. Each is made whole here (22050 Hz, mono).
    static partial class SoundArt
    {
        // Air or water forced through a narrow place: noise with only the pitches about one left in it. The place
        // slides from one pitch to the other; width is how much is let through beside it (0.1 whistles, 1.5 roars);
        // flutter shakes it, a share of its loudness, so many times a second.
        static Part Breath(float start, float seconds, float volume, float from, float to, float width,
            float attack = 0.02f, float decay = 1.6f, float flutter = 0, float flutterRate = 0, int seed = 1)
        {
            return new Part
            {
                Start = start,
                Seconds = seconds,
                Render = (buffer, offset) =>
                {
                    int count = Samples(seconds);
                    uint state = 0x9E3779B9u * (uint)seed + 1;
                    float low = 0, band = 0;
                    // The narrower the place the less comes through it; made up for, so that volume means the same.
                    float gain = volume * 0.9f / (float)Math.Sqrt(Math.Max(0.05f, width));
                    for (int i = 0; i < count && offset + i < buffer.Length; i++)
                    {
                        state ^= state << 13;
                        state ^= state >> 17;
                        state ^= state << 5;
                        float white = (state & 0xFFFF) / 32767.5f - 1;
                        float t = i / (float)SampleRate;
                        double pitch = Math.Min(9000, from * Math.Pow(to / from, t / seconds));
                        float g = (float)Math.Tan(Math.PI * pitch / SampleRate);
                        float through = 1 / (1 + g * (g + width));
                        float next = through * (band + g * (white - low));
                        float deep = low + g * next;
                        band = 2 * next - band;
                        low = 2 * deep - low;
                        float shake = flutter > 0 ? 1 - flutter * (0.5f + 0.5f * (float)Math.Sin(2 * Math.PI * flutterRate * t)) : 1;
                        buffer[offset + i] += next * width * gain * 2.2f * shake * Envelope(t, seconds, attack, decay) * Ease(t, seconds);
                    }
                },
            };
        }

        // Water never stops at once: the last third of anything long runs out.
        static float Ease(float t, float seconds)
        {
            float left = Math.Clamp((seconds - t) / (seconds * 0.34f), 0, 1);
            return left * left * (3 - 2 * left);
        }

        // A tone that runs out in the same way instead of being held to its end.
        static Part Long(Part tone)
        {
            return new Part
            {
                Start = tone.Start,
                Seconds = tone.Seconds,
                Render = (buffer, offset) =>
                {
                    var alone = new float[Samples(tone.Seconds)];
                    tone.Render(alone, 0);
                    for (int i = 0; i < alone.Length && offset + i < buffer.Length; i++) buffer[offset + i] += alone[i] * Ease(i / (float)SampleRate, tone.Seconds);
                },
            };
        }

        // One throat each, by World.HydraHead's order.
        static void Throat(List<Part> parts, int head, float at, float len, float vol, int seed, float bend = 0.8f)
        {
            if (head == 0)
            {
                parts.Add(Breath(at, len, vol, 2300, 2300 * bend, 0.42f, len * 0.1f, 1.7f, 0.6f, 38, seed));
                parts.Add(Breath(at, len * 0.9f, vol * 0.5f, 860, 860 * bend, 0.3f, len * 0.08f, 2, 0.75f, 38, seed + 1));
            }
            else if (head == 1)
            {
                parts.Add(Breath(at, len, vol * 0.95f, 5200, 5200 * bend, 0.2f, len * 0.22f, 1.4f, 0.15f, 9, seed));
                parts.Add(Breath(at, len, vol * 0.2f, 7600, 7600 * bend, 0.3f, len * 0.3f, 1.6f, seed: seed + 1));
            }
            else
            {
                parts.Add(Breath(at, len, vol, 620, 620 * bend, 0.34f, len * 0.34f, 1.2f, 0.35f, 6.5f, seed));
                parts.Add(Breath(at, len, vol * 0.45f, 1350, 1350 * bend, 0.4f, len * 0.36f, 1.4f, 0.3f, 6.5f, seed + 1));
            }
        }

        // A bubble let go: a round note that slides up as it rises.
        static Part Gulp(float at, float pitch, float vol, float len = 0.09f)
            => Tone(Wave.Sine, at, len, pitch, pitch * 1.9f, vol, attack: 0.006f, decay: 3.4f);

        // So many bubbles over a time, each somewhere about the pitch.
        static void Gurgle(List<Part> parts, float at, float len, int count, float pitch, float vol, int seed)
        {
            for (int k = 0; k < count; k++)
            {
                float when = at + len * (k + PixelNoise.Value(k, seed, 1501)) / count;
                float how = pitch * (0.6f + 0.9f * PixelNoise.Value(k, seed, 1502));
                parts.Add(Gulp(when, how, vol * (0.55f + 0.45f * PixelNoise.Value(k, seed, 1503)), 0.05f + 0.06f * PixelNoise.Value(k, seed, 1504)));
            }
        }

        // Drops falling back on a wet bed: tiny, high, quick.
        static void Droplets(List<Part> parts, float at, float len, int count, float vol, int seed)
        {
            for (int k = 0; k < count; k++)
            {
                float when = at + len * (k + PixelNoise.Value(k, seed, 1505)) / count;
                float pitch = 1500 + 2600 * PixelNoise.Value(k, seed, 1506);
                float loud = vol * (0.4f + 0.6f * PixelNoise.Value(k, seed, 1507));
                parts.Add(Breath(when, 0.045f, loud, pitch, pitch * 0.7f, 0.5f, 0.001f, 5, seed: seed * 7 + k));
                if (k % 3 == 0) parts.Add(Tone(Wave.Sine, when, 0.05f, pitch * 0.5f, pitch * 0.62f, loud * 0.35f, attack: 0.002f, decay: 5));
            }
        }

        // A weight of water coming down on the ground: the thump, the slap of it and the sheet going outward.
        static void Slap(List<Part> parts, float at, float vol, float deep, int seed, float spread = 0.5f)
        {
            parts.Add(Tone(Wave.Sine, at, 0.34f, deep, deep * 0.42f, vol, attack: 0.003f, decay: 5));
            parts.Add(Breath(at, 0.12f, vol * 0.9f, 1500, 700, 1.3f, 0.001f, 6, seed: seed));
            parts.Add(Breath(at + 0.03f, spread, vol * 0.5f, 3000, 900, 0.9f, 0.02f, 3.2f, seed: seed + 1));
        }

        // Wet hide drawn over hide: slow catches of a creak, no two alike.
        static void Hide(List<Part> parts, float at, float len, int catches, float pitch, float rise, float vol, int seed)
        {
            for (int k = 0; k < catches; k++)
            {
                float along = k / (float)catches;
                float when = at + len * (along + 0.4f * PixelNoise.Value(k, seed, 1508) / catches);
                float how = pitch * (1 + rise * along) * (0.9f + 0.2f * PixelNoise.Value(k, seed, 1509));
                parts.Add(Tone(Wave.Triangle, when, 0.075f, how, how * 1.16f, vol * 0.5f, attack: 0.01f, decay: 3.5f, vibrato: 0.08f, vibratoRate: 60));
                parts.Add(Breath(when, 0.07f, vol * 0.8f, how * 4, how * 5, 0.24f, 0.012f, 3, seed: seed * 11 + k));
            }
        }

        // Two rows of teeth meeting.
        static void Teeth(List<Part> parts, float at, float vol, int seed)
        {
            parts.Add(Breath(at, 0.03f, vol, 3400, 2600, 0.5f, 0.0005f, 6, seed: seed));
            parts.Add(Tone(Wave.Triangle, at, 0.05f, 940, 520, vol * 0.7f, attack: 0.001f, decay: 6));
            parts.Add(Breath(at + 0.022f, 0.03f, vol * 0.7f, 2700, 2100, 0.5f, 0.0005f, 6, seed: seed + 1));
            parts.Add(Tone(Wave.Sine, at, 0.13f, 210, 88, vol * 0.8f, attack: 0.002f, decay: 5));
        }

        // The three of them breathing over one another, idly: the fierce one first, the drowsy one last.
        public static float[] HydraHiss()
        {
            var parts = new List<Part>();
            Throat(parts, 0, 0, 0.42f, 0.7f, 1501);
            Throat(parts, 1, 0.13f, 0.55f, 0.6f, 1503);
            Throat(parts, 2, 0.24f, 0.72f, 0.8f, 1505, 0.7f);
            return Mix(parts, 0.62f);
        }

        // It wakes, or grows angrier: the three set in one after another and end together, and the lake answers under them.
        public static float[] HydraRoar()
        {
            var parts = new List<Part>();
            Throat(parts, 2, 0, 1.95f, 1, 1511, 1.35f);
            Throat(parts, 0, 0.24f, 1.7f, 1.05f, 1513, 1.3f);
            Throat(parts, 1, 0.48f, 1.46f, 0.95f, 1515, 1.2f);
            // Three voices of hollow water, a tone and a half-tone apart: they beat against each other.
            foreach (var (at, pitch) in new[] { (0f, 69f), (0.24f, 98f), (0.48f, 103.8f) })
                parts.Add(Long(Tone(Wave.Triangle, at, 1.95f - at, pitch, pitch * 1.22f, 0.42f, attack: 0.3f, decay: 0.9f, vibrato: 0.03f, vibratoRate: 7 + at * 9)));
            parts.Add(Long(Tone(Wave.Sine, 0.1f, 1.8f, 41, 52, 0.7f, attack: 0.5f, decay: 1)));
            Gurgle(parts, 0.1f, 1.6f, 16, 240, 0.2f, 1517);
            return Mix(parts, 0.98f);
        }

        // The drowsy head: a jaw let down as far as it goes, air drawn in, and out with a bubble in it.
        public static float[] HydraYawn()
        {
            var parts = new List<Part>();
            parts.Add(Breath(0, 0.75f, 0.7f, 420, 980, 0.2f, 0.4f, 0.8f, seed: 1521));
            parts.Add(Long(Tone(Wave.Sine, 0.1f, 0.65f, 92, 150, 0.32f, attack: 0.3f, decay: 1, vibrato: 0.03f, vibratoRate: 5)));
            parts.Add(Breath(0.7f, 0.95f, 0.8f, 880, 300, 0.24f, 0.12f, 1.5f, 0.3f, 8, 1523));
            parts.Add(Long(Tone(Wave.Sine, 0.7f, 0.85f, 146, 66, 0.4f, attack: 0.1f, decay: 1.6f, vibrato: 0.05f, vibratoRate: 6)));
            Gurgle(parts, 1.05f, 0.5f, 5, 210, 0.24f, 1525);
            return Mix(parts, 0.66f);
        }

        // Struck where it hurts: the three throats shut at once, and black water comes up.
        public static float[] HydraHurt()
        {
            var parts = new List<Part>();
            parts.Add(Breath(0, 0.36f, 1, 3300, 1200, 0.3f, 0.004f, 3.4f, 0.6f, 47, 1531));
            parts.Add(Breath(0.02f, 0.3f, 0.7f, 6100, 2900, 0.2f, 0.004f, 3.4f, seed: 1533));
            parts.Add(Breath(0.05f, 0.5f, 0.9f, 900, 380, 0.3f, 0.01f, 2.6f, 0.5f, 21, 1535));
            Gurgle(parts, 0.2f, 0.42f, 7, 320, 0.4f, 1537);
            return Mix(parts, 0.86f);
        }

        // A foot set down in a thin sheet of water over mud.
        public static float[] HydraStep()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.26f, 66, 34, 1, attack: 0.004f, decay: 5));
            parts.Add(Breath(0, 0.13f, 0.7f, 900, 420, 0.8f, 0.002f, 4, seed: 1541));
            parts.Add(Breath(0.12f, 0.15f, 0.34f, 480, 1250, 0.3f, 0.05f, 2, seed: 1543));
            Droplets(parts, 0.08f, 0.22f, 5, 0.22f, 1545);
            return Mix(parts, 0.6f);
        }

        // A head comes down with its jaws open.
        public static float[] HydraBite()
        {
            var parts = new List<Part>();
            parts.Add(Breath(0, 0.14f, 0.55f, 900, 3400, 0.4f, 0.07f, 0.6f, 0.4f, 38, 1551));
            Teeth(parts, 0.13f, 1, 1553);
            Slap(parts, 0.14f, 0.7f, 96, 1555, 0.34f);
            return Mix(parts, 0.86f);
        }

        // The three come round together along the ground: three jaws, one after another, too close to count.
        public static float[] HydraSnap()
        {
            var parts = new List<Part>();
            parts.Add(Breath(0, 0.24f, 0.8f, 700, 2600, 0.6f, 0.13f, 0.5f, seed: 1561));
            Teeth(parts, 0.2f, 0.8f, 1563);
            Teeth(parts, 0.255f, 0.9f, 1565);
            Teeth(parts, 0.32f, 1, 1567);
            parts.Add(Breath(0.24f, 0.5f, 0.6f, 2200, 600, 0.9f, 0.01f, 3, seed: 1569));
            Droplets(parts, 0.38f, 0.4f, 8, 0.26f, 1571);
            return Mix(parts, 0.92f);
        }

        // A thin hard line of water let go: a whistle first, then the weight of it going by.
        public static float[] HydraJet()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.08f, 300, 900, 0.5f, attack: 0.01f, decay: 2));
            parts.Add(Breath(0.05f, 0.62f, 1, 5600, 2100, 0.16f, 0.006f, 1.8f, seed: 1581));
            parts.Add(Breath(0.05f, 0.66f, 0.9f, 1700, 900, 0.7f, 0.01f, 2, 0.35f, 27, 1583));
            parts.Add(Tone(Wave.Sine, 0.05f, 0.4f, 118, 60, 0.6f, attack: 0.005f, decay: 3));
            Droplets(parts, 0.45f, 0.4f, 9, 0.24f, 1585);
            return Mix(parts, 0.88f);
        }

        // The drowsy throat empties itself: gulps, and a mouthful of black water going up.
        public static float[] HydraSpew()
        {
            var parts = new List<Part>();
            for (int k = 0; k < 3; k++) parts.Add(Tone(Wave.Sine, k * 0.085f, 0.1f, 120 + 34 * k, 230 + 60 * k, 0.8f, attack: 0.02f, decay: 2));
            parts.Add(Breath(0.24f, 0.85f, 1, 480, 1500, 0.55f, 0.03f, 1.8f, 0.5f, 15, 1591));
            parts.Add(Breath(0.26f, 0.75f, 0.45f, 1900, 3600, 0.5f, 0.05f, 2, seed: 1593));
            Gurgle(parts, 0.26f, 0.7f, 12, 260, 0.36f, 1595);
            return Mix(parts, 0.86f);
        }

        // What it threw up comes down again: single heavy drops, then all of it.
        public static float[] HydraRain()
        {
            var parts = new List<Part>();
            Droplets(parts, 0, 0.45f, 12, 0.6f, 1601);
            parts.Add(Breath(0.2f, 0.95f, 0.75f, 2600, 1700, 1.2f, 0.25f, 1.9f, seed: 1603));
            for (int k = 0; k < 4; k++) parts.Add(Tone(Wave.Sine, 0.1f + 0.13f * k, 0.18f, 150 - 14 * k, 62, 0.5f, attack: 0.003f, decay: 5));
            Droplets(parts, 0.5f, 0.8f, 18, 0.4f, 1605);
            return Mix(parts, 0.8f);
        }

        // The ground swells and lets go of it.
        public static float[] HydraGeyser()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.2f, 44, 128, 0.8f, attack: 0.1f, decay: 0.6f));
            Gurgle(parts, 0, 0.18f, 5, 170, 0.4f, 1611);
            parts.Add(Tone(Wave.Sine, 0.18f, 0.5f, 140, 36, 1, attack: 0.003f, decay: 4));
            parts.Add(Breath(0.18f, 0.75f, 1, 640, 2900, 0.8f, 0.008f, 2.2f, seed: 1613));
            Droplets(parts, 0.62f, 0.55f, 14, 0.32f, 1615);
            return Mix(parts, 0.94f);
        }

        // The tail along the shallows: a long low swing with a sheet of water thrown off the end of it.
        public static float[] HydraTail()
        {
            var parts = new List<Part>();
            parts.Add(Breath(0, 0.42f, 0.9f, 260, 900, 0.5f, 0.2f, 0.8f, seed: 1621));
            Slap(parts, 0.3f, 0.9f, 84, 1623, 0.6f);
            parts.Add(Breath(0.34f, 0.5f, 0.45f, 4200, 1800, 0.6f, 0.03f, 2.8f, seed: 1625));
            return Mix(parts, 0.86f);
        }

        // The whole of it goes under: the lake shuts over it, and what it breathed out comes up.
        public static float[] HydraDive()
        {
            var parts = new List<Part>();
            Slap(parts, 0, 1, 104, 1631, 0.5f);
            parts.Add(Breath(0.06f, 1.1f, 0.9f, 1500, 190, 0.5f, 0.05f, 1.7f, seed: 1633));
            parts.Add(Long(Tone(Wave.Sine, 0.1f, 1.0f, 96, 32, 0.7f, attack: 0.05f, decay: 1.8f)));
            Gurgle(parts, 0.45f, 0.95f, 14, 250, 0.34f, 1635);
            return Mix(parts, 0.92f);
        }

        // And comes up somewhere else.
        public static float[] HydraSurface()
        {
            var parts = new List<Part>();
            Gurgle(parts, 0, 0.3f, 8, 150, 0.45f, 1641);
            parts.Add(Tone(Wave.Sine, 0, 0.34f, 34, 104, 0.9f, attack: 0.2f, decay: 0.6f));
            parts.Add(Tone(Wave.Sine, 0.32f, 0.6f, 118, 34, 1, attack: 0.003f, decay: 3.6f));
            parts.Add(Breath(0.32f, 0.9f, 1, 420, 2100, 1.1f, 0.01f, 2, seed: 1643));
            Throat(parts, 0, 0.5f, 0.5f, 0.4f, 1645, 1.2f);
            Throat(parts, 1, 0.58f, 0.5f, 0.35f, 1647, 1.1f);
            Droplets(parts, 0.8f, 0.7f, 18, 0.34f, 1649);
            return Mix(parts, 0.98f);
        }

        // Three necks wound into one: wet hide creaking tighter and tighter.
        public static float[] HydraBraid()
        {
            var parts = new List<Part>();
            Hide(parts, 0, 0.9f, 13, 96, 0.9f, 0.9f, 1651);
            Hide(parts, 0.08f, 0.8f, 9, 143, 0.8f, 0.55f, 1653);
            parts.Add(Breath(0, 0.95f, 0.4f, 380, 760, 0.3f, 0.5f, 0.6f, seed: 1655));
            return Mix(parts, 0.78f);
        }

        // The rope of them brought down on the bed, or let go of itself.
        public static float[] HydraCrack()
        {
            var parts = new List<Part>();
            parts.Add(Breath(0, 0.09f, 0.6f, 900, 4200, 0.4f, 0.06f, 0.4f, seed: 1661));
            parts.Add(Breath(0.085f, 0.05f, 1.3f, 3000, 1300, 1.4f, 0.0005f, 6, seed: 1663));
            parts.Add(Tone(Wave.Triangle, 0.085f, 0.12f, 480, 110, 0.9f, attack: 0.001f, decay: 5));
            parts.Add(Tone(Wave.Sine, 0.09f, 0.5f, 88, 30, 1, attack: 0.002f, decay: 4));
            parts.Add(Breath(0.12f, 0.5f, 0.5f, 1800, 500, 0.9f, 0.01f, 3, seed: 1665));
            return Mix(parts, 0.98f);
        }

        // Heads at each other over what lies between them: hisses that break in on one another.
        public static float[] HydraQuarrel()
        {
            var parts = new List<Part>();
            Throat(parts, 0, 0, 0.2f, 0.9f, 1671, 1.3f);
            Throat(parts, 1, 0.13f, 0.2f, 0.9f, 1673, 1.15f);
            Teeth(parts, 0.27f, 0.55f, 1675);
            Throat(parts, 0, 0.32f, 0.17f, 1, 1677, 1.4f);
            Throat(parts, 1, 0.43f, 0.24f, 0.9f, 1679, 0.7f);
            Throat(parts, 2, 0.4f, 0.55f, 0.9f, 1681, 0.8f);
            Teeth(parts, 0.62f, 0.6f, 1683);
            return Mix(parts, 0.84f);
        }

        // One of them pulls, and the other two come with it.
        public static float[] HydraYank()
        {
            var parts = new List<Part>();
            Hide(parts, 0, 0.3f, 7, 180, 1.4f, 0.9f, 1691);
            parts.Add(Breath(0.05f, 0.34f, 0.7f, 400, 2200, 0.4f, 0.25f, 0.3f, seed: 1693));
            parts.Add(Tone(Wave.Triangle, 0.3f, 0.2f, 300, 82, 0.9f, attack: 0.002f, decay: 4));
            Slap(parts, 0.31f, 0.9f, 90, 1695, 0.45f);
            return Mix(parts, 0.92f);
        }

        // A neck is cut: the hiss in it stops short, the head falls in the water, and what was held back runs out until it
        // is only drops.
        public static float[] HydraCut()
        {
            var parts = new List<Part>();
            parts.Add(Breath(0, 0.05f, 1.3f, 4600, 3000, 0.9f, 0.0005f, 5, seed: 1701));
            parts.Add(Breath(0.01f, 0.17f, 1, 2600, 5200, 0.14f, 0.004f, 0.6f, 0.5f, 52, 1703));
            // Its breath, bubbling: loud, less, a last one.
            parts.Add(Breath(0.2f, 0.9f, 0.85f, 1200, 420, 0.5f, 0.02f, 2.2f, 0.85f, 13, 1705));
            Gurgle(parts, 0.22f, 0.8f, 13, 300, 0.42f, 1707);
            Slap(parts, 0.62f, 0.85f, 92, 1709, 0.4f);
            foreach (var (at, pitch) in new[] { (1.18f, 620f), (1.4f, 560f), (1.7f, 500f) }) parts.Add(Gulp(at, pitch, 0.3f, 0.08f));
            return Mix(parts, 0.98f);
        }

        // And there it is again: water drawn back up a throat, hide filling, a first new breath.
        public static float[] HydraRegrow()
        {
            var parts = new List<Part>();
            Gurgle(parts, 0, 0.9f, 20, 170, 0.34f, 1711);
            parts.Add(Long(Tone(Wave.Sine, 0, 0.95f, 48, 190, 0.7f, attack: 0.5f, decay: 0.4f, vibrato: 0.05f, vibratoRate: 11)));
            Hide(parts, 0.25f, 0.7f, 12, 120, 1.6f, 0.6f, 1713);
            parts.Add(Breath(0.1f, 0.88f, 0.6f, 300, 2300, 0.24f, 0.7f, 0.2f, seed: 1715));
            Throat(parts, 0, 0.98f, 0.62f, 1, 1717, 1.2f);
            Throat(parts, 2, 0.98f, 0.62f, 0.6f, 1719, 1.2f);
            return Mix(parts, 0.94f);
        }

        // The black pillar: the lake stands up all round the one dry place, and hangs there.
        public static float[] HydraPillar()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.4f, 30, 74, 0.9f, attack: 0.3f, decay: 0.3f));
            parts.Add(Long(Tone(Wave.Sine, 0.36f, 1.3f, 82, 31, 1, attack: 0.004f, decay: 2.4f)));
            parts.Add(Breath(0.3f, 1.5f, 1, 240, 1500, 0.9f, 0.06f, 1.5f, seed: 1721));
            parts.Add(Breath(0.36f, 1.4f, 0.5f, 1500, 4400, 0.5f, 0.1f, 1.7f, 0.3f, 17, 1723));
            // The hollow in the middle of it, like a jar under water.
            parts.Add(Long(Tone(Wave.Sine, 0.4f, 1.3f, 207, 220, 0.24f, attack: 0.3f, decay: 1.4f, vibrato: 0.02f, vibratoRate: 5)));
            Droplets(parts, 1.0f, 0.85f, 18, 0.24f, 1725);
            return Mix(parts, 0.98f);
        }

        // One great drop gathering over someone and letting go.
        public static float[] HydraDrip()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.13f, 1240, 690, 0.4f, attack: 0.02f, decay: 1.2f));
            parts.Add(Gulp(0.14f, 420, 1, 0.13f));
            parts.Add(Tone(Wave.Sine, 0.14f, 0.24f, 130, 58, 0.8f, attack: 0.002f, decay: 5));
            parts.Add(Breath(0.14f, 0.18f, 0.5f, 2400, 900, 0.7f, 0.001f, 4.5f, seed: 1731));
            Droplets(parts, 0.22f, 0.3f, 6, 0.3f, 1733);
            return Mix(parts, 0.76f);
        }

        // The mother's tide: a wall of it, heard before it is seen, and past.
        public static float[] HydraWave()
        {
            var parts = new List<Part>();
            parts.Add(Long(Tone(Wave.Sine, 0, 1.5f, 38, 58, 0.8f, attack: 0.7f, decay: 0.8f)));
            parts.Add(Breath(0, 0.8f, 0.9f, 170, 620, 0.7f, 0.65f, 0.2f, seed: 1741));
            parts.Add(Breath(0.62f, 1.15f, 1.1f, 760, 300, 1.3f, 0.12f, 2, seed: 1743));
            parts.Add(Breath(0.68f, 1.0f, 0.55f, 4000, 1500, 0.7f, 0.08f, 2.4f, 0.4f, 11, 1745));
            parts.Add(Tone(Wave.Sine, 0.7f, 0.6f, 92, 33, 0.9f, attack: 0.01f, decay: 3));
            return Mix(parts, 0.98f);
        }

        // The water is drawn back off the bed over the stones, toward where it stands: what comes next is the largest.
        public static float[] HydraEbb()
        {
            var parts = new List<Part>();
            parts.Add(Breath(0, 1.5f, 0.9f, 2200, 420, 0.5f, 0.6f, 0.7f, seed: 1751));
            for (int k = 0; k < 16; k++)
                parts.Add(Tone(Wave.Triangle, 0.15f + 0.075f * k, 0.035f, 520 - 17 * k + 90 * PixelNoise.Value(k, 3, 1753), 380 - 10 * k, 0.17f, attack: 0.001f, decay: 6));
            parts.Add(Long(Tone(Wave.Sine, 0.2f, 1.4f, 110, 36, 0.55f, attack: 0.6f, decay: 0.9f)));
            Gurgle(parts, 0.9f, 0.7f, 9, 200, 0.26f, 1755);
            return Mix(parts, 0.8f);
        }

        // The three go down one after another, each breath longer than the last, then the body, then the water that was in it.
        public static float[] HydraFall()
        {
            var parts = new List<Part>();
            Throat(parts, 0, 0, 0.6f, 0.9f, 1761, 0.5f);
            Slap(parts, 0.5f, 0.6f, 98, 1763, 0.35f);
            Throat(parts, 1, 0.5f, 0.75f, 0.8f, 1765, 0.45f);
            Slap(parts, 1.1f, 0.65f, 90, 1767, 0.35f);
            Throat(parts, 2, 0.95f, 1.15f, 1, 1769, 0.4f);
            parts.Add(Tone(Wave.Sine, 1.85f, 1.1f, 92, 26, 1.2f, attack: 0.004f, decay: 3));
            Slap(parts, 1.86f, 1, 72, 1771, 0.8f);
            parts.Add(Breath(1.95f, 1.35f, 0.8f, 900, 240, 0.8f, 0.1f, 2, seed: 1773));
            Gurgle(parts, 2.1f, 1.1f, 14, 220, 0.3f, 1775);
            return Mix(parts, 0.98f);
        }

        // The lake is clear: drops one by one, and for the first time they make a chord (D major with its ninth), over
        // water that only laps.
        public static float[] HydraClear()
        {
            var parts = new List<Part>();
            float[] notes = { 293.66f, 440, 587.33f, 739.99f, 880, 1174.66f, 1318.51f, 1479.98f };
            for (int k = 0; k < notes.Length; k++)
            {
                float at = 0.05f + 0.14f * k + (k % 2 == 1 ? 0.03f : 0);
                parts.Add(Tone(Wave.Sine, at, 0.035f, notes[k] * 0.72f, notes[k], 0.2f, attack: 0.004f, decay: 1));
                Bell(parts, at + 0.03f, 2.7f - at, notes[k], 0.34f - 0.022f * k);
            }
            // The chord itself, coming up under them like light through it.
            foreach (var (pitch, vol) in new[] { (146.83f, 0.26f), (220f, 0.2f), (369.99f, 0.17f), (587.33f, 0.1f) })
                parts.Add(Long(Tone(Wave.Sine, 0.4f, 2.5f, pitch, pitch, vol, attack: 0.9f, decay: 1.5f, vibrato: 0.004f, vibratoRate: 4)));
            parts.Add(Breath(0.2f, 1.3f, 0.12f, 900, 2200, 0.7f, 0.6f, 1.4f, seed: 1781));
            parts.Add(Breath(1.4f, 1.4f, 0.1f, 1900, 800, 0.7f, 0.5f, 1.6f, seed: 1783));
            return Mix(parts, 0.8f);
        }
    }
}
