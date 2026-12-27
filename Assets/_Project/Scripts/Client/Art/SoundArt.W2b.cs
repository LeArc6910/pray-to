using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the monk, the warden, the bard and the chronomancer (Docs/ClassW2). The monk is breath, cloth and
    // the dull thump of a hand; the warden paper and glass; the bard a lute, each skill a phrase of its own; the
    // chronomancer a clock's tick and running sand. SoundArt.Skill comes here before the older kits.
    static partial class SoundArt
    {
        // A hand or a foot landing: a low note falling fast and a short dull slap.
        static void Thump(List<Part> parts, float start, float pitch, float volume, int seed)
        {
            parts.Add(Tone(Wave.Sine, start, 0.14f, pitch, pitch * 0.45f, volume, attack: 0.003f, decay: 8));
            parts.Add(Noise(start, 0.05f, volume * 0.6f, 0.4f, attack: 0.002f, decay: 9, seed: seed));
        }

        // Cloth and air: noise that swells and goes.
        static void Whoosh(List<Part> parts, float start, float seconds, float volume, float bright, int seed)
            => parts.Add(Noise(start, seconds, volume, bright, attack: seconds * 0.45f, decay: 3, seed: seed));

        // A lute string: a quick bright pluck, its octave above it, the nail on the string.
        static void Pluck(List<Part> parts, float start, float pitch, float volume, float seconds = 0.4f)
        {
            parts.Add(Tone(Wave.Triangle, start, seconds, pitch, pitch * 0.995f, volume, attack: 0.002f, decay: 7));
            parts.Add(Tone(Wave.Sine, start, seconds * 0.7f, pitch * 2, pitch * 2, volume * 0.3f, attack: 0.002f, decay: 9));
            parts.Add(Noise(start, 0.012f, volume * 0.4f, 0.8f, attack: 0.001f, decay: 20, seed: (int)pitch));
        }

        // One tooth of a clock's wheel.
        static void Tick(List<Part> parts, float start, float pitch, float volume)
        {
            parts.Add(Noise(start, 0.012f, volume, 0.95f, attack: 0.001f, decay: 25, seed: (int)pitch));
            parts.Add(Tone(Wave.Sine, start, 0.05f, pitch, pitch * 0.9f, volume * 0.6f, attack: 0.001f, decay: 12));
        }

        const float A3 = 220, C4 = 261.6f, D4 = 293.7f, E4 = 329.6f, F4 = 349.2f, G4 = 392, A4 = 440, B4 = 493.9f, C5 = 523.3f, D5 = 587.3f, E5 = 659.3f, G5 = 784;

        static float[] W2bSkill(string id)
        {
            var parts = new List<Part>();
            float level = 0.7f;
            switch (id)
            {
                // ---- 무도가 ----
                case "flurry_fist":
                    for (int k = 0; k < 3; k++) { Whoosh(parts, k * 0.08f, 0.05f, 0.25f, 0.7f, 1200 + k); Thump(parts, 0.03f + k * 0.08f, 150 + 20 * k, 0.6f, 1210 + k); }
                    break;
                case "deflect":
                    // A sleeve through the air and the blow slapped aside: wood on wood, nothing rings.
                    Whoosh(parts, 0, 0.09f, 0.35f, 0.75f, 1220);
                    parts.Add(Tone(Wave.Triangle, 0.07f, 0.08f, 520, 330, 0.5f, attack: 0.002f, decay: 8));
                    parts.Add(Noise(0.07f, 0.03f, 0.45f, 0.7f, attack: 0.001f, decay: 8, seed: 1221));
                    Thump(parts, 0.07f, 170, 0.35f, 1222);
                    break;
                case "beckon":
                    for (int k = 0; k < 2; k++) parts.Add(Tone(Wave.Sine, k * 0.18f, 0.16f, 200, 270, 0.4f, attack: 0.05f, decay: 3));
                    Whoosh(parts, 0, 0.4f, 0.2f, 0.5f, 1230);
                    break;
                case "afterimage_step":
                    Whoosh(parts, 0, 0.14f, 0.45f, 0.85f, 1240);
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 500, 1500, 0.15f, attack: 0.03f, decay: 3));
                    Thump(parts, 0.12f, 190, 0.3f, 1241);
                    break;
                case "redirect":
                    Whoosh(parts, 0, 0.3f, 0.35f, 0.6f, 1250);
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.28f, 720, 340, 0.15f, attack: 0.05f, decay: 2, vibrato: 0.05f, vibratoRate: 9));
                    parts.Add(Tone(Wave.Triangle, 0.26f, 0.08f, 430, 330, 0.35f, attack: 0.002f, decay: 9));
                    break;
                case "iron_mountain":
                    Whoosh(parts, 0, 0.16f, 0.4f, 0.4f, 1260);
                    Thump(parts, 0.13f, 110, 0.9f, 1261);
                    parts.Add(Noise(0.13f, 0.3f, 0.5f, 0.3f, attack: 0.004f, decay: 5, seed: 1262));
                    level = 0.9f;
                    break;
                case "whirlwind_kick":
                    for (int k = 0; k < 2; k++)
                    {
                        Whoosh(parts, k * 0.2f, 0.2f, 0.45f, 0.7f, 1270 + k);
                        parts.Add(Tone(Wave.Sine, k * 0.2f, 0.2f, 380, 620, 0.1f, attack: 0.08f, decay: 3));
                    }
                    Thump(parts, 0.36f, 170, 0.5f, 1272);
                    break;
                case "collapse_fist":
                    parts.Add(Tone(Wave.Sine, 0, 0.1f, 620, 130, 0.2f, attack: 0.02f, decay: 2));
                    Thump(parts, 0.1f, 92, 1, 1280);
                    parts.Add(Noise(0.1f, 0.06f, 0.6f, 0.9f, attack: 0.001f, decay: 8, seed: 1281));
                    parts.Add(Noise(0.14f, 0.45f, 0.35f, 0.25f, attack: 0.02f, decay: 4, seed: 1282));
                    level = 0.95f;
                    break;
                case "ki_wave":
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 200, 520, 0.3f, attack: 0.06f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.4f, 330, 190, 0.4f, attack: 0.005f, decay: 3, vibrato: 0.04f, vibratoRate: 14));
                    parts.Add(Noise(0.1f, 0.45f, 0.4f, 0.55f, attack: 0.01f, decay: 3, seed: 1290));
                    level = 0.85f;
                    break;
                case "flow_stance":
                    parts.Add(Noise(0, 0.55f, 0.22f, 0.35f, attack: 0.3f, decay: 2, seed: 1300));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.6f, 220, 220, 0.25f, attack: 0.2f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.5f, 330, 330, 0.15f, attack: 0.2f, decay: 2));
                    level = 0.6f;
                    break;
                case "ki_burst":
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 260, 660, 0.25f, attack: 0.07f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.35f, 180, 48, 0.9f, attack: 0.003f, decay: 4));
                    parts.Add(Noise(0.1f, 0.32f, 0.55f, 0.6f, attack: 0.003f, decay: 4, seed: 1310));
                    Bell(parts, 0.1f, 0.4f, 660, 0.2f);
                    level = 0.95f;
                    break;
                case "hundred_fists":
                    for (int k = 0; k < 12; k++) Thump(parts, k * 0.055f, 140 + 35 * (k % 3), 0.45f, 1320 + k);
                    Whoosh(parts, 0, 0.7f, 0.2f, 0.7f, 1335);
                    Thump(parts, 0.76f, 100, 0.9f, 1336);
                    parts.Add(Tone(Wave.Saw, 0.7f, 0.25f, 170, 230, 0.25f, attack: 0.03f, decay: 3, vibrato: 0.04f, vibratoRate: 18));
                    level = 0.9f;
                    break;
                case "shadowless_step":
                    for (int k = 0; k < 6; k++)
                    {
                        parts.Add(Noise(k * 0.07f, 0.04f, 0.4f, 0.9f, attack: 0.012f, decay: 6, seed: 1340 + k));
                        parts.Add(Tone(Wave.Sine, k * 0.07f + 0.02f, 0.06f, 1300 + 170 * ((k * 5) % 4), 900, 0.14f, attack: 0.002f, decay: 9));
                    }
                    Thump(parts, 0.5f, 150, 0.5f, 1347);
                    break;

                // ---- 결계술사 ----
                case "ward_bolt":
                    parts.Add(Noise(0, 0.035f, 0.4f, 0.85f, attack: 0.004f, decay: 10, seed: 1400));
                    Shard(parts, 0.03f, 1400, 0.3f, 1401);
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.18f, 900, 700, 0.15f, decay: 5));
                    level = 0.6f;
                    break;
                case "protect_sign":
                    parts.Add(Noise(0, 0.035f, 0.35f, 0.8f, attack: 0.004f, decay: 10, seed: 1410));
                    Bell(parts, 0.08f, 0.3f, 880, 0.3f);
                    Bell(parts, 0.2f, 0.4f, 1320, 0.3f);
                    level = 0.6f;
                    break;
                case "raise_barrier":
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 120, 250, 0.4f, attack: 0.1f, decay: 2));
                    Bell(parts, 0.14f, 0.4f, 520, 0.35f);
                    Bell(parts, 0.18f, 0.4f, 780, 0.25f);
                    parts.Add(Noise(0.14f, 0.04f, 0.3f, 0.5f, decay: 8, seed: 1420));
                    break;
                case "recall_wards":
                    for (int k = 0; k < 3; k++) Shard(parts, k * 0.08f, 1800 - 300 * k, 0.2f + 0.1f * k, 1430 + k);
                    Whoosh(parts, 0, 0.3f, 0.3f, 0.7f, 1433);
                    Bell(parts, 0.3f, 0.35f, 600, 0.4f);
                    break;
                case "reflect_veil":
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, 1000, 1010, 0.22f, attack: 0.08f, decay: 2, vibrato: 0.02f, vibratoRate: 12));
                    Bell(parts, 0.05f, 0.5f, 1500, 0.25f);
                    parts.Add(Noise(0, 0.5f, 0.1f, 0.9f, attack: 0.1f, decay: 2, seed: 1440));
                    level = 0.6f;
                    break;
                case "seal_circle":
                    for (int k = 0; k < 4; k++)
                    {
                        parts.Add(Noise(k * 0.05f, 0.02f, 0.35f, 0.7f, attack: 0.001f, decay: 12, seed: 1450 + k));
                        parts.Add(Tone(Wave.Triangle, k * 0.05f, 0.05f, 300 + 20 * k, 260, 0.2f, decay: 9));
                    }
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.5f, 150, 150, 0.35f, attack: 0.08f, decay: 2));
                    Bell(parts, 0.22f, 0.5f, 440, 0.3f);
                    break;
                case "drawing_ward":
                    parts.Add(Noise(0, 0.38f, 0.35f, 0.6f, attack: 0.33f, decay: 1, seed: 1460));
                    parts.Add(Tone(Wave.Sine, 0, 0.38f, 300, 950, 0.2f, attack: 0.25f, decay: 1));
                    Shard(parts, 0.38f, 1250, 0.4f, 1461);
                    break;
                case "resonance":
                    for (int k = 0; k < 3; k++)
                    {
                        parts.Add(Tone(Wave.Sine, k * 0.12f, 0.5f, 740, 740, 0.18f + 0.07f * k, decay: 3));
                        parts.Add(Tone(Wave.Sine, k * 0.12f, 0.5f, 748, 748, 0.14f + 0.05f * k, decay: 3));
                    }
                    Bell(parts, 0.24f, 0.4f, 1480, 0.15f);
                    break;
                case "ward_burst":
                    parts.Add(Noise(0.08f, 0.22f, 0.7f, 0.95f, attack: 0.001f, decay: 6, seed: 1470));
                    for (int k = 0; k < 5; k++) Shard(parts, 0.09f + k * 0.035f, 2100 - 230 * ((k * 3) % 5), 0.3f, 1471 + k);
                    parts.Add(Tone(Wave.Sine, 0.08f, 0.2f, 160, 60, 0.6f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.08f, 900, 1500, 0.15f, attack: 0.05f, decay: 1));
                    level = 0.9f;
                    break;
                case "dual_ward":
                    Shard(parts, 0, 1000, 0.35f, 1480);
                    Shard(parts, 0.07f, 1500, 0.35f, 1481);
                    level = 0.5f;
                    break;
                case "guardian_circle":
                    for (int k = 0; k < 6; k++) Shard(parts, k * 0.05f, 660 * (float)Math.Pow(1.122f, k), 0.28f, 1490 + k);
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.6f, 165, 165, 0.3f, attack: 0.15f, decay: 2));
                    break;
                case "sanctuary":
                    Bell(parts, 0, 0.9f, 392, 0.3f);
                    Bell(parts, 0.08f, 0.9f, 523, 0.26f);
                    Bell(parts, 0.16f, 0.9f, 659, 0.22f);
                    Bell(parts, 0.24f, 0.9f, 784, 0.2f);
                    parts.Add(Tone(Wave.Sine, 0, 1.1f, 196, 196, 0.3f, attack: 0.25f, decay: 1.5f));
                    level = 0.8f;
                    break;
                case "net_of_heaven":
                    parts.Add(Tone(Wave.Sine, 0, 0.32f, 2000, 600, 0.2f, attack: 0.02f, decay: 1, vibrato: 0.03f, vibratoRate: 25));
                    for (int k = 0; k < 6; k++) Shard(parts, k * 0.05f, 1900 - 200 * k, 0.15f, 1500 + k);
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.3f, 130, 60, 0.6f, decay: 4));
                    Bell(parts, 0.3f, 0.6f, 500, 0.35f);
                    parts.Add(Noise(0.3f, 0.25f, 0.25f, 0.6f, decay: 4, seed: 1507));
                    level = 0.9f;
                    break;

                // ---- 음유시인 ----
                case "sound_note":
                    Pluck(parts, 0, A4, 0.5f, 0.3f);
                    level = 0.6f;
                    break;
                case "war_song":
                    Thump(parts, 0, 100, 0.6f, 1600);
                    Pluck(parts, 0, D4, 0.4f); Pluck(parts, 0.02f, A4, 0.4f); Pluck(parts, 0.04f, D5, 0.4f);
                    Thump(parts, 0.2f, 100, 0.5f, 1601);
                    Pluck(parts, 0.2f, E4, 0.4f); Pluck(parts, 0.22f, A4, 0.4f); Pluck(parts, 0.24f, E5, 0.45f, 0.5f);
                    level = 0.8f;
                    break;
                case "guard_song":
                    Pluck(parts, 0, C4, 0.45f, 0.5f); Pluck(parts, 0.12f, G4, 0.4f, 0.5f); Pluck(parts, 0.24f, C5, 0.4f, 0.6f);
                    Bell(parts, 0.24f, 0.5f, C5, 0.15f);
                    break;
                case "gale_song":
                {
                    float[] run = { E4, G4, A4, B4, D5, E5 };
                    for (int k = 0; k < run.Length; k++) Pluck(parts, k * 0.045f, run[k], 0.35f, 0.25f);
                    Whoosh(parts, 0, 0.35f, 0.15f, 0.8f, 1610);
                    break;
                }
                case "calm_song":
                    Pluck(parts, 0, C4, 0.35f, 0.6f); Pluck(parts, 0.16f, E4, 0.32f, 0.6f); Pluck(parts, 0.32f, G4, 0.32f, 0.7f);
                    parts.Add(Tone(Wave.Sine, 0, 0.9f, C4 / 2, C4 / 2, 0.15f, attack: 0.2f, decay: 2));
                    level = 0.6f;
                    break;
                case "discord":
                    Pluck(parts, 0, C4, 0.4f); Pluck(parts, 0.005f, 370, 0.4f); Pluck(parts, 0.01f, B4 * 1.02f, 0.4f);
                    parts.Add(Tone(Wave.Square, 0, 0.25f, 185, 178, 0.12f, attack: 0.002f, decay: 5, vibrato: 0.06f, vibratoRate: 31));
                    parts.Add(Noise(0, 0.08f, 0.3f, 0.7f, attack: 0.001f, decay: 8, seed: 1620));
                    level = 0.8f;
                    break;
                case "lullaby":
                {
                    float[] fall = { E5, C5, A4 };
                    for (int k = 0; k < 3; k++) parts.Add(Tone(Wave.Sine, k * 0.2f, 0.6f, fall[k], fall[k], 0.3f, attack: 0.01f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.4f, 0.7f, A3, A3, 0.15f, attack: 0.1f, decay: 2));
                    level = 0.55f;
                    break;
                }
                case "encore":
                    Pluck(parts, 0, A4, 0.35f, 0.15f); Pluck(parts, 0.07f, A4, 0.35f, 0.15f); Pluck(parts, 0.14f, A4, 0.38f, 0.15f); Pluck(parts, 0.24f, E5, 0.45f, 0.5f);
                    break;
                case "echo":
                    for (int k = 0; k < 3; k++) Pluck(parts, k * 0.2f, G4, 0.5f / (1 << k), 0.35f);
                    break;
                case "ballad":
                    Pluck(parts, 0, A3, 0.4f, 0.8f); Pluck(parts, 0.06f, E4, 0.35f, 0.8f); Pluck(parts, 0.12f, A4, 0.35f, 0.8f); Pluck(parts, 0.18f, C5, 0.35f, 0.9f);
                    level = 0.65f;
                    break;
                case "harmony":
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, C5, C5, 0.3f, attack: 0.02f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.01f, 0.6f, E5, E5, 0.25f, attack: 0.02f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.5f, G5, G5, 0.2f, attack: 0.02f, decay: 3));
                    level = 0.55f;
                    break;
                case "grand_chorus":
                {
                    float[] chord = { C4, E4, G4, C5, E5 };
                    for (int k = 0; k < chord.Length; k++) Pluck(parts, k * 0.025f, chord[k], 0.35f, 0.9f);
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.9f, C4, C4, 0.2f, attack: 0.25f, decay: 1.5f, vibrato: 0.01f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.9f, G4, G4, 0.18f, attack: 0.25f, decay: 1.5f, vibrato: 0.01f, vibratoRate: 5.5f));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.9f, C5, C5, 0.15f, attack: 0.25f, decay: 1.5f, vibrato: 0.01f, vibratoRate: 6));
                    level = 0.9f;
                    break;
                }
                case "requiem":
                    Bell(parts, 0, 1.2f, 110, 0.5f);
                    Pluck(parts, 0.1f, A3, 0.35f, 0.7f); Pluck(parts, 0.35f, 174.6f, 0.35f, 0.7f); Pluck(parts, 0.6f, 164.8f, 0.4f, 0.9f);
                    parts.Add(Tone(Wave.Sine, 0, 1.3f, 55, 55, 0.3f, attack: 0.2f, decay: 1.5f));
                    level = 0.85f;
                    break;

                // ---- 시간술사 ----
                case "time_bolt":
                    Tick(parts, 0, 1800, 0.45f);
                    Tick(parts, 0.06f, 1400, 0.4f);
                    parts.Add(Tone(Wave.Sine, 0, 0.16f, 700, 1100, 0.12f, attack: 0.03f, decay: 3));
                    level = 0.6f;
                    break;
                case "haste":
                {
                    float[] at = { 0, 0.1f, 0.17f, 0.22f, 0.26f, 0.29f, 0.315f };
                    for (int k = 0; k < at.Length; k++) Tick(parts, at[k], 1400 + 120 * k, 0.4f);
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.3f, 500, 1300, 0.12f, attack: 0.15f, decay: 2));
                    level = 0.6f;
                    break;
                }
                case "rewind":
                {
                    float[] at = { 0, 0.03f, 0.07f, 0.12f, 0.19f, 0.28f };
                    for (int k = 0; k < at.Length; k++) Tick(parts, at[k], 1300 + 110 * k, 0.35f);
                    parts.Add(Noise(0, 0.3f, 0.3f, 0.7f, attack: 0.27f, decay: 0.5f, seed: 1700));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 300, 1250, 0.18f, attack: 0.2f, decay: 0.5f, vibrato: 0.05f, vibratoRate: 30));
                    break;
                }
                case "slow_field":
                {
                    float[] at = { 0, 0.06f, 0.14f, 0.25f, 0.4f };
                    for (int k = 0; k < at.Length; k++) Tick(parts, at[k], 1500 - 180 * k, 0.4f);
                    parts.Add(Tone(Wave.Sine, 0, 0.7f, 150, 95, 0.35f, attack: 0.1f, decay: 2));
                    break;
                }
                case "afterimage":
                    Tick(parts, 0, 1600, 0.35f);
                    Tick(parts, 0.025f, 1600, 0.25f);
                    parts.Add(Tone(Wave.Sine, 0, 0.14f, 660, 660, 0.2f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0.09f, 0.16f, 672, 672, 0.14f, decay: 5));
                    level = 0.55f;
                    break;
                case "stasis":
                    Tick(parts, 0, 1700, 0.5f);
                    Bell(parts, 0.03f, 0.3f, 1900, 0.3f);
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.26f, 1200, 1200, 0.25f, attack: 0.002f, decay: 0.3f));
                    parts.Add(Noise(0.03f, 0.03f, 0.3f, 0.95f, attack: 0.001f, decay: 10, seed: 1710));
                    break;
                case "time_leap":
                    Tick(parts, 0, 1500, 0.45f);
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.08f, 300, 2400, 0.2f, attack: 0.02f, decay: 1));
                    Whoosh(parts, 0.04f, 0.1f, 0.25f, 0.9f, 1720);
                    Tick(parts, 0.16f, 1100, 0.5f);
                    level = 0.6f;
                    break;
                case "premonition":
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 990, 990, 0.3f, attack: 0.26f, decay: 0.5f));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.5f, 1480, 1490, 0.12f, attack: 0.2f, decay: 2, vibrato: 0.02f, vibratoRate: 7));
                    Tick(parts, 0.3f, 1600, 0.4f);
                    level = 0.55f;
                    break;
                case "aging":
                    parts.Add(Noise(0, 0.7f, 0.3f, 0.5f, attack: 0.2f, decay: 2, seed: 1730));
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, 500, 180, 0.2f, attack: 0.05f, decay: 2));
                    parts.Add(Tone(Wave.Saw, 0.1f, 0.4f, 92, 70, 0.14f, attack: 0.05f, decay: 2, vibrato: 0.08f, vibratoRate: 11));
                    break;
                case "hourglass":
                    Bell(parts, 0, 0.25f, 1200, 0.3f);
                    parts.Add(Noise(0.04f, 0.3f, 0.2f, 0.75f, attack: 0.05f, decay: 3, seed: 1740));
                    level = 0.5f;
                    break;
                case "haste_field":
                    for (int k = 0; k < 9; k++) Tick(parts, k * 0.05f, 1700 + 60 * (k & 1), 0.3f);
                    parts.Add(Tone(Wave.Triangle, 0, 0.5f, 300, 620, 0.2f, attack: 0.1f, decay: 2, vibrato: 0.04f, vibratoRate: 24));
                    break;
                case "time_stop":
                    Tick(parts, 0, 1500, 0.6f);
                    Tick(parts, 0.12f, 1150, 0.6f);
                    Tick(parts, 0.24f, 1500, 0.6f);
                    parts.Add(Noise(0.05f, 0.31f, 0.5f, 0.6f, attack: 0.3f, decay: 0.2f, seed: 1750));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.31f, 700, 180, 0.3f, attack: 0.2f, decay: 0.3f));
                    parts.Add(Tone(Wave.Sine, 0.36f, 0.4f, 120, 40, 0.9f, attack: 0.002f, decay: 4));
                    Bell(parts, 0.62f, 0.6f, 2000, 0.25f);
                    level = 1;
                    break;
                case "regression":
                {
                    float[] at = { 0, 0.03f, 0.08f, 0.15f, 0.24f };
                    for (int k = 0; k < at.Length; k++) Tick(parts, at[k], 1000 + 150 * k, 0.3f);
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.6f, C5, C5, 0.25f, attack: 0.1f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.26f, 0.55f, E5, E5, 0.2f, attack: 0.1f, decay: 2));
                    break;
                }
                default:
                    return null;
            }
            return Mix(parts, level);
        }
    }
}
