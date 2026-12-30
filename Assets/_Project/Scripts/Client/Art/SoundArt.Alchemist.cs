using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the alchemist (Docs/ClassW3): glass and what is in it. A cork that pops, glass that chinks and rings on
    // like a rubbed cup, liquid that gulps out of a narrow neck, and bubbles. Every bottle has its own voice when it
    // breaks its seal: the acid hisses, the balm chimes softly up, the draught of power beats low and twice, the one of
    // haste runs up a scale of glass, the one of guarding sets hard. No bells of a church and no fire.
    static partial class SoundArt
    {
        // A cork out of a bottle.
        static void Cork(List<Part> parts, float start, float volume, int seed)
        {
            parts.Add(Tone(Wave.Sine, start, 0.05f, 420, 980, volume, attack: 0.001f, decay: 7));
            parts.Add(Noise(start, 0.02f, volume * 0.5f, 0.5f, attack: 0.001f, decay: 10, seed: seed));
        }

        // Glass touched with glass: high, thin, two tones that are not quite in tune.
        static void Chink(List<Part> parts, float start, float pitch, float volume)
        {
            parts.Add(Tone(Wave.Sine, start, 0.2f, pitch, pitch, volume, attack: 0.001f, decay: 7));
            parts.Add(Tone(Wave.Sine, start, 0.12f, pitch * 2.71f, pitch * 2.7f, volume * 0.45f, attack: 0.001f, decay: 9));
            parts.Add(Tone(Wave.Triangle, start, 0.02f, pitch * 1.5f, pitch * 1.2f, volume * 0.35f, attack: 0.001f, decay: 14));
        }

        // Liquid out of a narrow neck: a few gulps, each a little lower.
        static void Glug(List<Part> parts, float start, int gulps, float pitch, float volume, float apart = 0.075f)
        {
            for (int i = 0; i < gulps; i++)
            {
                float low = pitch * (1 - 0.07f * i);
                parts.Add(Tone(Wave.Sine, start + apart * i, apart * 0.9f, low * 0.7f, low * 1.45f, volume * (1 - 0.09f * i), attack: 0.012f, decay: 3.4f));
            }
        }

        // Bubbles coming up through something: short, quick, each at its own pitch.
        static void Bubbles(List<Part> parts, float start, float seconds, int count, float pitch, float volume, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float at = start + seconds * (i + 0.8f * Bit(seed, i)) / count, own = pitch * (0.7f + 0.9f * Bit(seed + 7, i));
                parts.Add(Tone(Wave.Sine, at, 0.045f, own, own * 1.6f, volume * (0.6f + 0.4f * Bit(seed + 13, i)), attack: 0.004f, decay: 5));
            }
        }

        static float Bit(int seed, int i)
        {
            unchecked
            {
                uint h = (uint)(seed * 374761393 + i * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 1023) / 1023f;
            }
        }

        // The rim of a glass rubbed: comes up slowly and stays.
        static void Rim(List<Part> parts, float start, float seconds, float pitch, float volume)
        {
            parts.Add(Tone(Wave.Sine, start, seconds, pitch, pitch, volume, attack: seconds * 0.3f, decay: 1.4f, vibrato: 0.004f, vibratoRate: 5));
            parts.Add(Tone(Wave.Sine, start, seconds, pitch * 2.004f, pitch * 2.004f, volume * 0.35f, attack: seconds * 0.35f, decay: 1.8f, vibrato: 0.006f, vibratoRate: 6));
        }

        // Glass going to pieces.
        static void Shatter(List<Part> parts, float start, float volume, int seed)
        {
            parts.Add(Noise(start, 0.05f, volume, 0.98f, attack: 0.001f, decay: 7, seed: seed));
            for (int i = 0; i < 6; i++)
            {
                float pitch = 2100 + 2600 * Bit(seed, i);
                parts.Add(Tone(Wave.Sine, start + 0.012f * i + 0.02f * Bit(seed + 3, i), 0.13f, pitch, pitch * 0.98f, volume * (0.36f - 0.04f * i), attack: 0.001f, decay: 8));
            }
        }

        // Liquid thrown on the floor.
        static void Slop(List<Part> parts, float start, float weight, float volume, int seed)
        {
            parts.Add(Noise(start, 0.12f + 0.2f * weight, volume, 0.34f - 0.08f * weight, attack: 0.006f, decay: 4.4f, seed: seed));
            parts.Add(Tone(Wave.Sine, start, 0.1f + 0.1f * weight, 260 - 90 * weight, 90 - 30 * weight, volume * 0.6f, attack: 0.003f, decay: 5));
        }

        static float[] AlchemistSkill(string id)
        {
            var parts = new List<Part>();
            float level = 0.65f;
            switch (id)
            {
                case "acid_flask":
                    Chink(parts, 0, 1650, 0.4f);
                    Cork(parts, 0.05f, 0.5f, 2101);
                    Whoosh(parts, 0.08f, 0.2f, 0.4f, 0.5f, 2102);
                    parts.Add(Noise(0.1f, 0.3f, 0.16f, 0.97f, attack: 0.05f, decay: 2.6f, seed: 2103));
                    Bubbles(parts, 0.06f, 0.24f, 4, 420, 0.22f, 2104);
                    level = 0.55f;
                    break;
                case "healing_flask":
                    Cork(parts, 0.02f, 0.5f, 2105);
                    Glug(parts, 0.05f, 3, 380, 0.36f, 0.06f);
                    Whoosh(parts, 0.08f, 0.22f, 0.3f, 0.35f, 2106);
                    Rim(parts, 0.08f, 0.6f, 440, 0.26f);
                    Rim(parts, 0.18f, 0.56f, 587, 0.2f);
                    level = 0.55f;
                    break;
                case "power_flask":
                    Cork(parts, 0.02f, 0.6f, 2107);
                    Whoosh(parts, 0.09f, 0.2f, 0.45f, 0.4f, 2108);
                    Thump(parts, 0.12f, 120, 0.7f, 2109);
                    Thump(parts, 0.3f, 96, 0.5f, 2110);
                    Rim(parts, 0.08f, 0.55f, 330, 0.3f);
                    parts.Add(Tone(Wave.Triangle, 0.12f, 0.4f, 165, 220, 0.24f, attack: 0.04f, decay: 2));
                    level = 0.65f;
                    break;
                case "blast_vial":
                    // Shaken twice, hard; it is already singing when it leaves the hand.
                    Chink(parts, 0, 1900, 0.4f);
                    Chink(parts, 0.05f, 2140, 0.4f);
                    Bubbles(parts, 0, 0.3f, 7, 620, 0.26f, 2111);
                    Whoosh(parts, 0.11f, 0.2f, 0.5f, 0.6f, 2112);
                    parts.Add(Noise(0.04f, 0.42f, 0.26f, 0.8f, attack: 0.12f, decay: 1.6f, seed: 2170));
                    parts.Add(Tone(Wave.Sine, 0.04f, 0.4f, 320, 680, 0.24f, attack: 0.05f, decay: 1.4f, vibrato: 0.03f, vibratoRate: 26));
                    level = 0.6f;
                    break;
                case "haste_flask":
                    Cork(parts, 0.01f, 0.4f, 2113);
                    Whoosh(parts, 0.06f, 0.4f, 0.5f, 0.7f, 2114);
                    for (int i = 0; i < 6; i++) Chink(parts, 0.08f + 0.045f * i, 523 * System.MathF.Pow(1.1225f, i * 2), 0.18f);
                    parts.Add(Noise(0.1f, 0.55f, 0.3f, 0.6f, attack: 0.2f, decay: 2, seed: 2115));
                    level = 0.6f;
                    break;
                case "guard_flask":
                    Cork(parts, 0.01f, 0.45f, 2116);
                    Slop(parts, 0.1f, 0.6f, 0.45f, 2117);
                    // Setting hard: six plates of glass, one against the next.
                    for (int i = 0; i < 6; i++) Chink(parts, 0.12f + 0.04f * i, 523 + 66 * (i % 3), 0.34f);
                    Rim(parts, 0.2f, 0.8f, 262, 0.4f);
                    Rim(parts, 0.26f, 0.7f, 392, 0.26f);
                    level = 0.65f;
                    break;
                case "spill_step":
                    Whoosh(parts, 0, 0.26f, 0.6f, 0.45f, 2118);
                    Glug(parts, 0.02f, 5, 460, 0.42f, 0.05f);
                    Slop(parts, 0.08f, 0.5f, 0.5f, 2119);
                    Slop(parts, 0.2f, 0.3f, 0.35f, 2120);
                    Chink(parts, 0.27f, 1480, 0.3f);
                    Rim(parts, 0.1f, 0.6f, 587, 0.18f);
                    level = 0.65f;
                    break;
                case "first_aid":
                    Chink(parts, 0, 1760, 0.4f);
                    Cork(parts, 0.04f, 0.6f, 2121);
                    Whoosh(parts, 0.07f, 0.16f, 0.4f, 0.5f, 2122);
                    Glug(parts, 0.3f, 4, 360, 0.38f, 0.075f);
                    Rim(parts, 0.1f, 0.9f, 392, 0.26f);
                    Rim(parts, 0.26f, 0.85f, 523, 0.24f);
                    Rim(parts, 0.42f, 0.7f, 659, 0.16f);
                    level = 0.65f;
                    break;
                case "catalyst":
                    // The stone crushed, and every pool answering.
                    parts.Add(Noise(0.1f, 0.09f, 0.55f, 0.8f, attack: 0.001f, decay: 5, seed: 2123));
                    Shatter(parts, 0.13f, 0.7f, 2124);
                    parts.Add(Tone(Wave.Sine, 0.13f, 0.7f, 110, 58, 0.8f, attack: 0.002f, decay: 3));
                    Rim(parts, 0, 0.36f, 440, 0.24f);
                    Rim(parts, 0.16f, 1.1f, 294, 0.34f);
                    Rim(parts, 0.2f, 1.0f, 440, 0.26f);
                    Rim(parts, 0.24f, 0.9f, 740, 0.18f);
                    Bubbles(parts, 0.2f, 0.8f, 16, 340, 0.24f, 2125);
                    level = 0.75f;
                    break;
                case "bouncing_vial":
                    Chink(parts, 0, 1320, 0.45f);
                    Cork(parts, 0.04f, 0.4f, 2126);
                    Whoosh(parts, 0.08f, 0.26f, 0.5f, 0.6f, 2127);
                    // Skipping like a stone over water.
                    for (int i = 0; i < 5; i++) parts.Add(Tone(Wave.Sine, 0.14f + 0.12f * i - 0.008f * i * i, 0.09f, 520 + 90 * i, 1100 + 180 * i, 0.4f - 0.05f * i, attack: 0.003f, decay: 5));
                    Rim(parts, 0.12f, 0.9f, 494, 0.22f);
                    level = 0.65f;
                    break;
                case "sages_elixir":
                    // Down in one; then the great flask: five notes run up into it, it holds its breath, and it is poured.
                    Cork(parts, 0, 0.5f, 2128);
                    Glug(parts, 0.04f, 3, 420, 0.4f, 0.07f);
                    parts.Add(Tone(Wave.Sine, 0.05f, 1.15f, 65, 98, 0.5f, attack: 0.6f, decay: 0.8f));
                    for (int i = 0; i < 5; i++)
                    {
                        float pitch = i == 0 ? 294 : i == 1 ? 392 : i == 2 ? 494 : i == 3 ? 587 : 784;
                        Chink(parts, 0.2f + 0.075f * i, pitch * 2, 0.24f);
                        Rim(parts, 0.22f + 0.075f * i, 1.0f, pitch, 0.18f);
                    }
                    Whoosh(parts, 0.95f, 0.3f, 0.5f, 0.4f, 2129);
                    Glug(parts, 1.0f, 6, 260, 0.36f, 0.09f);
                    Shatter(parts, 1.18f, 0.6f, 2130);
                    Slop(parts, 1.18f, 1.6f, 0.9f, 2131);
                    parts.Add(Tone(Wave.Sine, 1.18f, 1.1f, 92, 40, 1, attack: 0.002f, decay: 2.4f));
                    parts.Add(Noise(1.24f, 1.6f, 0.2f, 0.55f, attack: 0.3f, decay: 1.6f, seed: 2132));
                    Rim(parts, 1.2f, 2.0f, 294, 0.3f);
                    Rim(parts, 1.26f, 1.9f, 440, 0.24f);
                    Rim(parts, 1.32f, 1.8f, 740, 0.16f);
                    // The rain of it.
                    for (int i = 0; i < 12; i++) Chink(parts, 1.75f + 0.12f * i, 1175 * (1 + 0.5f * (i * 3 % 4)), 0.13f - 0.006f * i);
                    level = 0.85f;
                    break;
                case "grand_transmutation":
                    // The chalk going round, and the bottle on its way. The work itself is Sound.GrandCircle, where it lands.
                    parts.Add(Noise(0, 0.26f, 0.3f, 0.85f, attack: 0.05f, decay: 1.6f, seed: 2133));
                    parts.Add(Noise(0.2f, 0.2f, 0.22f, 0.9f, attack: 0.04f, decay: 2, seed: 2134));
                    Chink(parts, 0.02f, 880, 0.4f);
                    Whoosh(parts, 0.12f, 0.34f, 0.6f, 0.4f, 2135);
                    parts.Add(Tone(Wave.Sine, 0, 0.9f, 73, 110, 0.55f, attack: 0.3f, decay: 1.2f));
                    Rim(parts, 0.1f, 1.0f, 220, 0.3f);
                    Rim(parts, 0.2f, 0.9f, 330, 0.22f);
                    level = 0.7f;
                    break;
                case "concentration":
                    // The three glasses on the breast, one after another, and the one note they make.
                    for (int i = 0; i < 3; i++) Chink(parts, 0.05f * i, 1319 + 220 * i, 0.3f);
                    Bubbles(parts, 0.1f, 0.4f, 7, 380, 0.24f, 2171);
                    Rim(parts, 0.36f, 0.4f, 494, 0.3f);
                    level = 0.35f;
                    break;
                default: return null;
            }
            return Mix(parts, level);
        }

        // What the world makes of them after they have left the hand.
        static float AlchemistSound(Sound sound, List<Part> parts)
        {
            switch (sound)
            {
                case Sound.FlaskThrow:
                    // Turning over in the air, with the liquid going round in it.
                    for (int i = 0; i < 3; i++) parts.Add(Noise(0.09f * i, 0.08f, 0.3f - 0.05f * i, 0.45f, attack: 0.03f, decay: 3, seed: 2140 + i));
                    Bubbles(parts, 0.02f, 0.26f, 4, 520, 0.2f, 2143);
                    return 0.3f;
                case Sound.FlaskBreak:
                    Shatter(parts, 0, 0.7f, 2144);
                    Slop(parts, 0.015f, 0.6f, 0.7f, 2145);
                    Bubbles(parts, 0.1f, 0.4f, 7, 430, 0.22f, 2146);
                    return 0.55f;
                case Sound.FlaskSpill:
                    Slop(parts, 0, 0.2f, 0.6f, 2147);
                    Glug(parts, 0.03f, 2, 420, 0.3f);
                    Bubbles(parts, 0.1f, 0.26f, 4, 560, 0.2f, 2148);
                    return 0.4f;
                case Sound.FlaskMix:
                    // Two notes sliding into one, and it fizzes over.
                    parts.Add(Tone(Wave.Sine, 0, 0.42f, 392, 587, 0.45f, attack: 0.03f, decay: 2.2f));
                    parts.Add(Tone(Wave.Sine, 0, 0.42f, 880, 587, 0.4f, attack: 0.03f, decay: 2.2f));
                    parts.Add(Noise(0.12f, 0.4f, 0.2f, 0.95f, attack: 0.08f, decay: 3, seed: 2149));
                    Bubbles(parts, 0.08f, 0.42f, 10, 600, 0.26f, 2150);
                    Chink(parts, 0.26f, 1175, 0.3f);
                    return 0.5f;
                case Sound.FlaskBlast:
                    // A wet, round burst, with glass in it.
                    parts.Add(Tone(Wave.Sine, 0, 0.42f, 170, 46, 1, attack: 0.001f, decay: 4));
                    parts.Add(Noise(0, 0.3f, 0.7f, 0.42f, attack: 0.002f, decay: 5, seed: 2151));
                    Shatter(parts, 0, 0.7f, 2152);
                    parts.Add(Tone(Wave.Triangle, 0.02f, 0.2f, 700, 180, 0.4f, attack: 0.002f, decay: 5));
                    parts.Add(Noise(0.1f, 0.6f, 0.2f, 0.96f, attack: 0.08f, decay: 3, seed: 2153));
                    Bubbles(parts, 0.14f, 0.5f, 9, 360, 0.24f, 2154);
                    return 0.7f;
                case Sound.FlaskAid:
                    Glug(parts, 0, 3, 430, 0.4f, 0.06f);
                    for (int i = 0; i < 4; i++) Rim(parts, 0.08f * i, 0.6f, i == 0 ? 523 : i == 1 ? 659 : i == 2 ? 784 : 1047, 0.24f);
                    Chink(parts, 0.3f, 2093, 0.2f);
                    return 0.5f;
                case Sound.FlaskBoil:
                    Bubbles(parts, 0, 0.6f, 15, 300, 0.4f, 2155);
                    parts.Add(Noise(0.04f, 0.5f, 0.2f, 0.7f, attack: 0.1f, decay: 2.6f, seed: 2156));
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 120, 210, 0.4f, attack: 0.05f, decay: 2.4f));
                    return 0.45f;
                case Sound.GrandCircle:
                    // The bottle breaks; five places answer in turn, each on its own note; the serpent has its tail; the
                    // stone comes, and is spent; and it goes on humming.
                    Shatter(parts, 0, 0.7f, 2157);
                    Slop(parts, 0, 1, 0.7f, 2158);
                    parts.Add(Tone(Wave.Sine, 0.1f, 1.55f, 55, 110, 0.55f, attack: 0.9f, decay: 0.6f));
                    for (int i = 0; i < 5; i++)
                    {
                        float at = 0.34f + 0.13f * i, pitch = i == 0 ? 220 : i == 1 ? 262 : i == 2 ? 330 : i == 3 ? 440 : 523;
                        Chink(parts, at, pitch * 3, 0.36f);
                        Rim(parts, at, 1.3f - 0.13f * i, pitch, 0.22f);
                        Slop(parts, at, 0.3f, 0.26f, 2160 + i);
                    }
                    Thump(parts, 1.05f, 90, 0.7f, 2166);
                    parts.Add(Tone(Wave.Sine, 1.05f, 0.56f, 440, 1320, 0.26f, attack: 0.2f, decay: 0.8f, vibrato: 0.01f, vibratoRate: 9));
                    parts.Add(Tone(Wave.Sine, 1.62f, 1.3f, 88, 36, 1.1f, attack: 0.002f, decay: 2.2f));
                    parts.Add(Noise(1.62f, 0.8f, 0.55f, 0.6f, attack: 0.003f, decay: 3.4f, seed: 2167));
                    Shatter(parts, 1.63f, 0.6f, 2168);
                    Rim(parts, 1.66f, 1.7f, 220, 0.34f);
                    Rim(parts, 1.7f, 1.6f, 330, 0.26f);
                    Rim(parts, 1.74f, 1.5f, 554, 0.18f);
                    Bubbles(parts, 1.8f, 1.2f, 18, 380, 0.2f, 2169);
                    return 0.85f;
            }
            return 0;
        }
    }
}
