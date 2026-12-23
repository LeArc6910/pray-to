using System.Collections.Generic;

namespace Game.Client
{
    // The black-winged apostle's sounds (Docs/PostEndingBosses.md EB10): big soft wings, feathers thrown like a handful
    // of knives, one long thin sword, the ring of a wing that turns a blow, stone lamps taking light and going out, and
    // a choir of a few voices with no words left in it.
    static partial class SoundArt
    {
        // Voices holding a chord: each a soft saw a hair out with its neighbour, swelling and falling.
        static void ApostleVoices(List<Part> parts, float at, float seconds, float volume, params float[] pitches)
        {
            foreach (float pitch in pitches)
            {
                parts.Add(Tone(Wave.Triangle, at, seconds, pitch, pitch, volume, attack: 0.35f, decay: 1.1f, vibrato: 0.006f, vibratoRate: 5));
                parts.Add(Tone(Wave.Sine, at, seconds, pitch * 1.004f, pitch * 1.004f, volume * 0.8f, attack: 0.4f, decay: 1.1f, vibrato: 0.004f, vibratoRate: 4));
                parts.Add(Tone(Wave.Saw, at, seconds, pitch * 0.997f, pitch * 0.997f, volume * 0.16f, attack: 0.45f, decay: 1.2f));
            }
        }

        // One beat of the wings: the air pushed down, the small rattle of the quills.
        internal static float[] ApostleWing()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.32f, 0.62f, 0.18f, attack: 0.3f, decay: 3, seed: 701));
            parts.Add(Tone(Wave.Sine, 0.02f, 0.26f, 120, 58, 0.42f, attack: 0.2f, decay: 3));
            parts.Add(Noise(0.08f, 0.2f, 0.18f, 0.8f, attack: 0.2f, decay: 4, seed: 702));
            return Mix(parts, 0.75f);
        }

        // Feathers let fly: one sweep of the wing and a run of thin edges after it.
        internal static float[] ApostleFeathers()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.22f, 0.5f, 0.35f, attack: 0.06f, decay: 4, seed: 703));
            for (int i = 0; i < 6; i++)
            {
                float at = 0.02f + i * 0.026f;
                parts.Add(Noise(at, 0.09f, 0.3f, 0.95f, decay: 6, seed: 704 + i));
                parts.Add(Tone(Wave.Sine, at, 0.1f, 2900 - i * 170, 1700 - i * 90, 0.09f, decay: 5));
            }
            return Mix(parts, 0.75f);
        }

        // Feathers standing into stone, one after another.
        internal static float[] ApostleQuills()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 7; i++)
            {
                float at = i * 0.032f;
                parts.Add(Noise(at, 0.05f, 0.42f, 0.7f, decay: 8, seed: 712 + i));
                parts.Add(Tone(Wave.Triangle, at, 0.07f, 900 + 130 * (i * 5 % 7), 300, 0.16f, decay: 7));
            }
            Bell(parts, 0.05f, 0.4f, 2093, 0.05f);
            return Mix(parts, 0.7f);
        }

        // Feathers called back to the lamp: drawn out of the stone, then a rush that rises as they come together at it.
        internal static float[] ApostleRecall()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 6; i++)
            {
                float at = i * 0.018f;
                parts.Add(Noise(at, 0.04f, 0.34f, 0.8f, decay: 8, seed: 771 + i));
                parts.Add(Tone(Wave.Triangle, at, 0.3f, 420 + 60 * i, 1500 + 190 * i, 0.07f, attack: 0.3f, decay: 2.4f));
            }
            parts.Add(Noise(0.03f, 0.34f, 0.46f, 0.55f, attack: 0.65f, decay: 5, seed: 778));
            parts.Add(Tone(Wave.Sine, 0.04f, 0.32f, 90, 260, 0.34f, attack: 0.6f, decay: 4));
            Bell(parts, 0.32f, 0.5f, 1568, 0.09f);
            return Mix(parts, 0.75f);
        }

        // A white feather touched: it goes quiet, and those beside it with it.
        internal static float[] ApostleStill()
        {
            var parts = new List<Part>();
            Bell(parts, 0, 1.1f, 1318, 0.2f);
            Bell(parts, 0.07f, 1.0f, 1976, 0.13f);
            Bell(parts, 0.15f, 0.9f, 2637, 0.08f);
            parts.Add(Noise(0, 0.4f, 0.14f, 0.3f, attack: 0.2f, decay: 3, seed: 781));
            return Mix(parts, 0.7f);
        }

        // The light of the judgment climbing: the shades run out from the feathers.
        internal static float[] ApostleShade()
        {
            var parts = new List<Part>();
            parts.Add(Tone(Wave.Sine, 0, 0.6f, 196, 98, 0.42f, attack: 0.15f, decay: 2.2f));
            parts.Add(Noise(0, 0.5f, 0.24f, 0.14f, attack: 0.3f, decay: 2.5f, seed: 784));
            Bell(parts, 0.04f, 0.8f, 988, 0.08f);
            return Mix(parts, 0.7f);
        }

        // The long sword: thinner and higher than a hero's, a note left on the air. heavy 1: both hands, the rush down.
        internal static float[] ApostleBlade(float heavy = 0)
        {
            var parts = new List<Part>();
            float seconds = 0.2f + 0.18f * heavy;
            parts.Add(Noise(0, seconds, 0.55f, 0.85f - 0.25f * heavy, attack: 0.02f, decay: 4, seed: 721));
            parts.Add(Tone(Wave.Sine, 0, seconds, 2600 - 700 * heavy, 700 - 260 * heavy, 0.17f, attack: 0.02f, decay: 3));
            Bell(parts, 0.02f, 0.5f + 0.3f * heavy, 2794 - 500 * heavy, 0.12f);
            Bell(parts, 0.03f, 0.4f, 3520 - 700 * heavy, 0.06f);
            if (heavy > 0) parts.Add(Tone(Wave.Triangle, 0.02f, 0.28f, 150, 52, 0.45f, decay: 4));
            return Mix(parts, 0.75f + 0.12f * heavy);
        }

        // The rush: wings shut, the air torn along the stones.
        internal static float[] ApostleRush()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.44f, 0.7f, 0.42f, attack: 0.08f, decay: 3, seed: 723));
            parts.Add(Noise(0.02f, 0.3f, 0.3f, 0.9f, attack: 0.05f, decay: 4, seed: 724));
            parts.Add(Tone(Wave.Saw, 0, 0.36f, 420, 95, 0.1f, attack: 0.05f, decay: 3));
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 150, 48, 0.4f, decay: 3));
            return Mix(parts, 0.85f);
        }

        // The wing raised before him: quills closing one on another like a row of blades, then a low note held.
        internal static float[] ApostleGuard()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 8; i++)
            {
                parts.Add(Noise(i * 0.034f, 0.04f, 0.3f, 0.85f, decay: 7, seed: 731 + i));
                parts.Add(Tone(Wave.Square, i * 0.034f, 0.035f, 700 + 90 * i, 620 + 90 * i, 0.07f, decay: 6));
            }
            Bell(parts, 0.27f, 0.9f, 587, 0.2f);
            parts.Add(Tone(Wave.Triangle, 0.27f, 1f, 146.8f, 146.8f, 0.26f, attack: 0.2f, decay: 1.6f));
            return Mix(parts, 0.65f);
        }

        // A blow turned by it: iron on iron, and it does not stop ringing.
        internal static float[] ApostleParry()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.05f, 0.7f, 0.95f, decay: 8, seed: 741));
            parts.Add(Tone(Wave.Square, 0, 0.06f, 1800, 900, 0.22f, decay: 7));
            Bell(parts, 0, 1.3f, 1175, 0.34f);
            Bell(parts, 0.005f, 1.1f, 1761, 0.2f);
            Bell(parts, 0.01f, 0.8f, 2793, 0.12f);
            parts.Add(Tone(Wave.Triangle, 0, 0.2f, 190, 70, 0.4f, decay: 5));
            return Mix(parts, 0.9f);
        }

        // A stone lamp taking light: a breath, a flame, one small bell.
        internal static float[] ApostleLamp()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.3f, 0.4f, 0.3f, attack: 0.12f, decay: 3, seed: 751));
            Crackle(parts, 0.08f, 0.4f, 7, 0.14f, 752);
            Bell(parts, 0.05f, 1.2f, 880, 0.24f);
            Bell(parts, 0.09f, 1, 1318.5f, 0.12f);
            return Mix(parts, 0.65f);
        }

        // And put out: the flame pinched, the same bell a half step down and dead.
        internal static float[] ApostleSnuff()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.5f, 0.5f, 0.6f, attack: 0.01f, decay: 5, seed: 753));
            parts.Add(Tone(Wave.Sine, 0, 0.5f, 415, 104, 0.36f, decay: 3));
            Bell(parts, 0.02f, 0.5f, 830.6f, 0.18f);
            parts.Add(Tone(Wave.Triangle, 0.05f, 0.9f, 73.4f, 69.3f, 0.36f, attack: 0.1f, decay: 2));
            return Mix(parts, 0.8f);
        }

        // Down from the sky onto a lamp's light: stone, and the wind he brought with him.
        internal static float[] ApostleLand()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.12f, 0.8f, 0.3f, decay: 6, seed: 755));
            parts.Add(Tone(Wave.Sine, 0, 0.4f, 130, 34, 0.75f, decay: 4));
            parts.Add(Noise(0.03f, 0.55f, 0.4f, 0.22f, attack: 0.05f, decay: 3, seed: 756));
            Crackle(parts, 0.05f, 0.4f, 9, 0.18f, 757);
            Bell(parts, 0.01f, 0.7f, 1568, 0.1f);
            return Mix(parts, 0.95f);
        }

        // A wall of feathers coming down across the court.
        internal static float[] ApostleWall()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.34f, 0.62f, 0.45f, attack: 0.03f, decay: 4, seed: 761));
            for (int i = 0; i < 12; i++)
            {
                float at = 0.01f + 0.019f * i;
                parts.Add(Noise(at, 0.045f, 0.34f, 0.8f, decay: 8, seed: 762 + i));
                parts.Add(Tone(Wave.Triangle, at, 0.05f, 760 + 90 * (i * 7 % 9), 240, 0.1f, decay: 7));
            }
            parts.Add(Tone(Wave.Sine, 0, 0.3f, 110, 44, 0.5f, decay: 4));
            return Mix(parts, 0.85f);
        }

        // His voice under the words: three low voices and none of them his.
        internal static float[] ApostleSpeak()
        {
            var parts = new List<Part>();
            ApostleVoices(parts, 0, 1.6f, 0.16f, 146.8f, 220, 293.7f);
            Bell(parts, 0.04f, 1.4f, 587.3f, 0.1f);
            return Mix(parts, 0.6f);
        }

        // The rain called: wings straight up, and the voices climbing after him.
        internal static float[] ApostleRainCharge()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 4; i++)
            {
                parts.Add(Noise(i * 0.3f, 0.26f, 0.4f + 0.06f * i, 0.2f, attack: 0.3f, decay: 3, seed: 775 + i));
                parts.Add(Tone(Wave.Sine, i * 0.3f, 0.22f, 110 + 12 * i, 56, 0.34f, attack: 0.2f, decay: 3));
            }
            ApostleVoices(parts, 0, 0.75f, 0.13f, 146.8f, 220);
            ApostleVoices(parts, 0.5f, 0.8f, 0.14f, 174.6f, 261.6f, 349.2f);
            ApostleVoices(parts, 1, 0.95f, 0.15f, 196, 293.7f, 392, 587.3f);
            return Mix(parts, 0.8f);
        }

        // He lands with the last of it: the bell, the stone, the choir cut short.
        internal static float[] ApostleRainRelease()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.2f, 0.9f, 0.5f, decay: 5, seed: 781));
            parts.Add(Tone(Wave.Sine, 0, 0.7f, 110, 28, 0.85f, decay: 3));
            parts.Add(Noise(0.05f, 0.9f, 0.4f, 0.3f, attack: 0.05f, decay: 3, seed: 782));
            for (int i = 0; i < 10; i++) parts.Add(Noise(0.1f + 0.05f * i, 0.05f, 0.24f, 0.85f, decay: 7, seed: 783 + i));
            Bell(parts, 0.01f, 1.6f, 587.3f, 0.24f);
            ApostleVoices(parts, 0, 0.9f, 0.1f, 146.8f, 220, 349.2f);
            return Mix(parts, 1);
        }

        // The name called with no name in it: the whole choir swelling on a chord that will not settle, and the scratch
        // of a sword's point writing on stone under it.
        internal static float[] ApostleNameCharge()
        {
            var parts = new List<Part>();
            ApostleVoices(parts, 0, 1.3f, 0.1f, 146.8f, 220, 277.2f);
            ApostleVoices(parts, 0.7f, 1.2f, 0.13f, 155.6f, 233.1f, 311.1f, 466.2f);
            ApostleVoices(parts, 1.35f, 1.1f, 0.17f, 164.8f, 246.9f, 329.6f, 493.9f, 659.3f);
            for (int i = 0; i < 9; i++)
            {
                parts.Add(Noise(0.1f + 0.22f * i, 0.15f, 0.12f + 0.02f * i, 0.9f, attack: 0.2f, decay: 3, seed: 791 + i));
                Bell(parts, 0.1f + 0.22f * i, 0.4f, 1174.7f + 110 * i, 0.04f + 0.006f * i);
            }
            parts.Add(Tone(Wave.Saw, 0.6f, 1.8f, 55, 82, 0.12f, attack: 0.7f, decay: 1));
            return Mix(parts, 0.85f);
        }

        // Judged: one stroke, the light of it, and the chord at last where it belongs.
        internal static float[] ApostleNameRelease()
        {
            var parts = new List<Part>();
            parts.Add(Noise(0, 0.3f, 1, 0.75f, decay: 5, seed: 801));
            parts.Add(Tone(Wave.Sine, 0, 1.1f, 96, 26, 0.95f, decay: 2.5f));
            parts.Add(Tone(Wave.Saw, 0, 0.5f, 1400, 90, 0.16f, decay: 4));
            Bell(parts, 0.01f, 1.9f, 293.7f, 0.3f);
            Bell(parts, 0.02f, 1.7f, 587.3f, 0.22f);
            Bell(parts, 0.03f, 1.4f, 880, 0.12f);
            ApostleVoices(parts, 0.05f, 1.85f, 0.11f, 146.8f, 220, 370, 587.3f);
            parts.Add(Noise(0.2f, 1.4f, 0.3f, 0.2f, attack: 0.1f, decay: 3, seed: 802));
            return Mix(parts, 1);
        }

        // Coming down out of the night: far wings, near wings, the stones, the choir opening.
        internal static float[] ApostleEntrance()
        {
            var parts = new List<Part>();
            for (int i = 0; i < 3; i++)
            {
                parts.Add(Noise(i * 0.36f, 0.32f, 0.2f + 0.14f * i, 0.14f + 0.04f * i, attack: 0.3f, decay: 3, seed: 811 + i));
                parts.Add(Tone(Wave.Sine, i * 0.36f, 0.3f, 100, 52, 0.18f + 0.1f * i, attack: 0.25f, decay: 3));
            }
            ApostleVoices(parts, 0.7f, 1.3f, 0.12f, 146.8f, 220, 293.7f, 440);
            Bell(parts, 0.95f, 1, 587.3f, 0.16f);
            return Mix(parts, 0.85f);
        }

        // Done: the sword let go, the wings coming apart, one voice left and then not.
        internal static float[] ApostleEnd()
        {
            var parts = new List<Part>();
            Bell(parts, 0, 0.7f, 2349, 0.2f);
            Bell(parts, 0.22f, 0.5f, 1864, 0.13f);
            Bell(parts, 0.36f, 0.4f, 2093, 0.09f);
            for (int i = 0; i < 12; i++) parts.Add(Noise(0.5f + 0.1f * i, 0.16f, 0.2f - 0.01f * i, 0.45f, attack: 0.2f, decay: 4, seed: 821 + i));
            ApostleVoices(parts, 0.3f, 0.9f, 0.12f, 146.8f, 220, 293.7f);
            ApostleVoices(parts, 1, 0.98f, 0.12f, 440);
            return Mix(parts, 0.8f);
        }
    }
}
