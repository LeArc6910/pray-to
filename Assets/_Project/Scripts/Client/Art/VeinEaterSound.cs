using System.Collections.Generic;

namespace Game.Client
{
    // The vein eater's own sounds on his beats (Docs/Bosses.md, 그룸): each ore is told by ear as well. Iron rings low and
    // long, crystal is a quick bright run, coal a thud in the chest with a crackle after it, and swallowing one is
    // teeth on ore and a gulp.
    static partial class SoundArt
    {
        // Lumps of iron on stone: an anvil's partials, out of tune with each other, over a heavy drop.
        internal static float[] VeinIron()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.34f, 92, 40, 1, decay: 4));
            parts.Add(Noise(0, 0.07f, 0.6f, 0.5f, attack: 0.001f, decay: 7, seed: 1601));
            parts.Add(Tone(Wave.Triangle, 0, 0.5f, 392, 388, 0.34f, attack: 0.001f, decay: 3.4f));
            parts.Add(Tone(Wave.Sine, 0, 0.42f, 1083, 1078, 0.26f, attack: 0.001f, decay: 4));
            parts.Add(Tone(Wave.Sine, 0, 0.26f, 2117, 2110, 0.16f, attack: 0.001f, decay: 5));
            for (int i = 0; i < 3; i++) parts.Add(Tone(Wave.Triangle, 0.1f + i * 0.06f, 0.16f, 520 + i * 90, 514 + i * 90, 0.13f, attack: 0.001f, decay: 6));
            return Mix(parts, 0.85f);
        }

        // Shards running up out of the floor. Short: they come one close after another.
        internal static float[] VeinCrystal()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.4f, 0.9f, attack: 0.001f, decay: 7, seed: 1611));
            float[] steps = { 1568, 1976, 2349, 2960 };
            for (int i = 0; i < steps.Length; i++) parts.Add(Tone(Wave.Sine, i * 0.028f, 0.16f, steps[i], steps[i] * 0.995f, 0.3f - i * 0.04f, attack: 0.001f, decay: 5));
            parts.Add(Tone(Wave.Triangle, 0, 0.09f, 330, 180, 0.35f, decay: 6));
            parts.Add(Noise(0.09f, 0.09f, 0.16f, 0.96f, attack: 0.002f, decay: 5, seed: 1612));
            return Mix(parts, 0.55f);
        }

        // Coal going off: a deep push, the roar behind it, and embers snapping.
        internal static float[] VeinCoal()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.6f, 78, 26, 1, decay: 3.4f));
            parts.Add(Noise(0, 0.55f, 0.9f, 0.16f, attack: 0.004f, decay: 3.6f, seed: 1621));
            parts.Add(Noise(0.01f, 0.18f, 0.4f, 0.55f, attack: 0.002f, decay: 5, seed: 1622));
            Crackle(parts, 0.18f, 0.5f, 11, 0.26f, 1623);
            return Mix(parts, 0.95f);
        }

        // Swallowed: a crunch, a gulp going down, and the belly taking it, low.
        internal static float[] VeinSwallow()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.1f, 0.8f, 0.42f, attack: 0.002f, decay: 5, seed: 1631));
            parts.Add(Noise(0.12f, 0.1f, 0.7f, 0.38f, attack: 0.002f, decay: 5, seed: 1632));
            parts.Add(Tone(Wave.Sine, 0.26f, 0.2f, 210, 74, 0.7f, attack: 0.03f, decay: 3));
            parts.Add(Tone(Wave.Saw, 0.42f, 0.5f, 52, 70, 0.3f, attack: 0.12f, decay: 1.8f, vibrato: 0.05f, vibratoRate: 9));
            parts.Add(Tone(Wave.Sine, 0.44f, 0.5f, 104, 140, 0.4f, attack: 0.12f, decay: 1.8f));
            return Mix(parts, 0.75f);
        }

        // Earth torn up as he digs along: a dull thud and a scrape of drills through gravel. Short: they come in a run.
        internal static float[] VeinDig()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.16f, 88, 52, 0.9f, attack: 0.004f, decay: 4));
            parts.Add(Noise(0, 0.18f, 0.6f, 0.34f, attack: 0.01f, decay: 3.4f, seed: 1641));
            parts.Add(Tone(Wave.Saw, 0.01f, 0.14f, 74, 60, 0.3f, attack: 0.01f, decay: 3, vibrato: 0.2f, vibratoRate: 34));
            for (int i = 0; i < 3; i++) parts.Add(Noise(0.05f + i * 0.04f, 0.03f, 0.22f, 0.7f, attack: 0.001f, decay: 7, seed: 1642 + i));
            return Mix(parts, 0.6f);
        }

        // A tunnel falling in: a crack, then earth pouring, low and long.
        internal static float[] VeinFall()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.7f, 0.6f, attack: 0.001f, decay: 7, seed: 1651));
            parts.Add(Tone(Wave.Sine, 0.03f, 0.6f, 74, 34, 1, attack: 0.01f, decay: 2.6f));
            parts.Add(Noise(0.06f, 0.8f, 0.7f, 0.26f, attack: 0.05f, decay: 2.2f, seed: 1652));
            for (int i = 0; i < 6; i++) parts.Add(Noise(0.14f + i * 0.09f, 0.05f, 0.26f, 0.5f, attack: 0.002f, decay: 6, seed: 1653 + i));
            return Mix(parts, 0.8f);
        }

        // One layer of the ground dragged over another: a groan that slides, gravel ground between them.
        internal static float[] VeinSlab()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.5f, 92, 38, 1, attack: 0.006f, decay: 2.8f));
            parts.Add(Tone(Wave.Saw, 0.02f, 0.55f, 58, 41, 0.34f, attack: 0.02f, decay: 2, vibrato: 0.12f, vibratoRate: 27));
            parts.Add(Noise(0, 0.6f, 0.75f, 0.3f, attack: 0.02f, decay: 2, seed: 1661));
            for (int i = 0; i < 8; i++) parts.Add(Noise(0.05f + i * 0.055f, 0.04f, 0.24f, 0.62f, attack: 0.001f, decay: 6, seed: 1662 + i));
            return Mix(parts, 0.85f);
        }

        // A beam of the roof coming down: the crack of the wood, twice, and its weight on the floor.
        internal static float[] VeinTimber()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.9f, 0.8f, attack: 0.001f, decay: 8, seed: 1671));
            parts.Add(Tone(Wave.Triangle, 0, 0.09f, 420, 170, 0.6f, attack: 0.001f, decay: 6));
            parts.Add(Noise(0.09f, 0.05f, 0.7f, 0.7f, attack: 0.001f, decay: 8, seed: 1672));
            parts.Add(Tone(Wave.Triangle, 0.09f, 0.1f, 330, 120, 0.5f, attack: 0.001f, decay: 6));
            parts.Add(Tone(Wave.Sine, 0.03f, 0.4f, 96, 40, 0.95f, attack: 0.004f, decay: 3.4f));
            parts.Add(Noise(0.12f, 0.35f, 0.35f, 0.3f, attack: 0.03f, decay: 3, seed: 1673));
            return Mix(parts, 0.85f);
        }

        // A lamp: its glass rings and the flame takes a breath.
        internal static float[] VeinLamp()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.5f, 988, 988, 0.5f, attack: 0.002f, decay: 4));
            parts.Add(Tone(Wave.Sine, 0.015f, 0.35f, 1480, 1480, 0.22f, attack: 0.002f, decay: 5));
            parts.Add(Noise(0.02f, 0.24f, 0.4f, 0.4f, attack: 0.05f, decay: 3.4f, seed: 1681));
            return Mix(parts, 0.55f);
        }
    }
}
