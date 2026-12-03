using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The sounds of the skills added with the full fire mage, storm caller and cryomancer kits and the warrior's
    // second ultimate, and of the summoner's calls that used to share one sound between two or three skills
    // (2026-12-01). SoundArt.Skill falls through to here for an id it does not know itself.
    static partial class SoundArt
    {
        static float[] KitSkill(string id)
        {
            var parts = new List<Part>();
            float level;
            switch (id)
            {
                // ---- Knight (Docs/ClassW1/knight.md): iron struck and ringing, and under the oaths a low warm note ----
                case "shield_bash":
                    // A short push of air, then the flat of the shield landing: a dull thud with iron in it.
                    parts.Add(Noise(0, 0.07f, 0.35f, 0.75f, attack: 0.03f, decay: 2, seed: 570));
                    parts.Add(Tone(Wave.Sine, 0.06f, 0.22f, 150, 52, 1, decay: 4));
                    parts.Add(Noise(0.06f, 0.09f, 0.7f, 0.35f, decay: 5, seed: 571));
                    Bell(parts, 0.06f, 0.28f, 410, 0.3f);
                    level = 0.9f;
                    break;
                case "block_stance":
                    // The shield brought up and set: leather creaking short, one firm knock of iron.
                    parts.Add(Noise(0, 0.08f, 0.3f, 0.85f, attack: 0.03f, decay: 2, seed: 572));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.1f, 240, 180, 0.6f, decay: 5));
                    Bell(parts, 0.05f, 0.35f, 620, 0.4f);
                    level = 0.6f;
                    break;
                case "taunt":
                    // The sword beaten twice on the shield, and a short shout behind it.
                    for (int k = 0; k < 2; k++)
                    {
                        parts.Add(Noise(k * 0.14f, 0.04f, 0.6f, 0.5f, decay: 6, seed: 573 + k));
                        Bell(parts, k * 0.14f, 0.3f, 480 + 40 * k, 0.45f);
                    }
                    parts.Add(Tone(Wave.Saw, 0.26f, 0.34f, 150, 200, 0.4f, attack: 0.04f, decay: 2, vibrato: 0.04f, vibratoRate: 18));
                    parts.Add(Tone(Wave.Square, 0.26f, 0.34f, 300, 400, 0.12f, attack: 0.04f, decay: 2, vibrato: 0.04f, vibratoRate: 18));
                    level = 0.8f;
                    break;
                case "guardian_oath":
                    // An oath: a low note held, a fifth laid over it, and one small bell as it is sealed.
                    parts.Add(Tone(Wave.Triangle, 0, 0.8f, 196, 196, 0.5f, attack: 0.08f, decay: 1.5f));
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.7f, 294, 294, 0.4f, attack: 0.08f, decay: 1.5f));
                    parts.Add(Tone(Wave.Sine, 0.24f, 0.6f, 392, 392, 0.3f, attack: 0.06f, decay: 2));
                    Bell(parts, 0.4f, 0.6f, 1176, 0.25f);
                    level = 0.6f;
                    break;
                case "counter_strike":
                    // The blow caught, a knock, and at once the blade back across: a quick bright whoosh that ends in a ring.
                    parts.Add(Noise(0, 0.03f, 0.6f, 0.5f, decay: 6, seed: 575));
                    parts.Add(Tone(Wave.Triangle, 0, 0.06f, 300, 220, 0.5f, decay: 5));
                    parts.Add(Noise(0.05f, 0.16f, 0.6f, 0.6f, attack: 0.05f, decay: 2.5f, seed: 576));
                    parts.Add(Tone(Wave.Saw, 0.05f, 0.14f, 500, 1300, 0.2f, attack: 0.03f, decay: 2));
                    Bell(parts, 0.14f, 0.4f, 930, 0.35f);
                    level = 0.85f;
                    break;
                case "shield_throw":
                    // The shield let go and turning: a whoosh that flutters as it spins, a clang where it strikes.
                    parts.Add(Noise(0, 0.5f, 0.45f, 0.7f, attack: 0.04f, decay: 1.2f, seed: 577));
                    parts.Add(Tone(Wave.Triangle, 0, 0.5f, 260, 340, 0.3f, attack: 0.03f, decay: 1.2f, vibrato: 0.2f, vibratoRate: 22));
                    parts.Add(Noise(0.2f, 0.04f, 0.6f, 0.45f, decay: 6, seed: 578));
                    Bell(parts, 0.2f, 0.5f, 700, 0.45f);
                    Bell(parts, 0.2f, 0.4f, 1050, 0.25f);
                    level = 0.8f;
                    break;
                case "bulwark":
                    // A wall set down: shields locking one after another, a deep note under them, a chord of iron ringing on.
                    for (int k = 0; k < 4; k++)
                    {
                        parts.Add(Noise(k * 0.07f, 0.04f, 0.5f, 0.45f, decay: 6, seed: 579 + k));
                        parts.Add(Tone(Wave.Triangle, k * 0.07f, 0.08f, 200 + 30 * k, 150 + 30 * k, 0.4f, decay: 5));
                    }
                    parts.Add(Tone(Wave.Sine, 0.28f, 1.1f, 82, 62, 0.9f, attack: 0.03f, decay: 2));
                    Bell(parts, 0.3f, 1.2f, 392, 0.4f);
                    Bell(parts, 0.34f, 1.1f, 588, 0.3f);
                    Bell(parts, 0.38f, 1, 784, 0.22f);
                    parts.Add(Noise(0.28f, 0.5f, 0.35f, 0.1f, attack: 0.02f, decay: 3, seed: 583));
                    level = 1;
                    break;
                case "judgement_sword":
                    // Light drawn up, a breath of quiet, then the sword coming down: a falling shriek, the blow, and a
                    // bright chord ringing over the rumble.
                    parts.Add(Tone(Wave.Triangle, 0, 0.34f, 440, 1320, 0.3f, attack: 0.1f, decay: 1));
                    parts.Add(Noise(0, 0.34f, 0.2f, 0.9f, attack: 0.2f, decay: 1, seed: 584));
                    parts.Add(Tone(Wave.Saw, 0.38f, 0.12f, 1800, 300, 0.3f, attack: 0.01f, decay: 1));
                    parts.Add(Tone(Wave.Sine, 0.5f, 0.8f, 100, 30, 1, decay: 2.5f));
                    parts.Add(Noise(0.5f, 0.12f, 0.8f, 0.4f, decay: 5, seed: 585));
                    parts.Add(Noise(0.52f, 0.9f, 0.5f, 0.06f, attack: 0.04f, decay: 2.5f, seed: 586));
                    Bell(parts, 0.5f, 1.2f, 523, 0.45f);
                    Bell(parts, 0.52f, 1.1f, 784, 0.35f);
                    Bell(parts, 0.54f, 1, 1047, 0.25f);
                    Crackle(parts, 0.56f, 0.5f, 6, 0.4f, 587);
                    level = 1;
                    break;

                // ---- Summoner: the calls that used to share a sound with another ----
                case "beast_call":
                    // A growl rising to a snarl, and claws raking.
                    parts.Add(Tone(Wave.Saw, 0, 0.5f, 70, 120, 0.5f, attack: 0.08f, decay: 1.5f, vibrato: 0.12f, vibratoRate: 26));
                    parts.Add(Tone(Wave.Square, 0, 0.5f, 140, 240, 0.15f, attack: 0.08f, decay: 1.5f, vibrato: 0.12f, vibratoRate: 26));
                    parts.Add(Noise(0, 0.5f, 0.4f, 0.3f, attack: 0.08f, decay: 1.5f, seed: 460));
                    foreach (float at in new[] { 0.4f, 0.46f, 0.52f })
                        parts.Add(Noise(at, 0.09f, 0.6f, 0.8f, attack: 0.01f, decay: 4, seed: 461 + (int)(at * 100)));
                    level = 0.75f;
                    break;
                case "phantom_call":
                    // A hollow horn from far off, a ghostly voice sliding up to meet it, and a heavy footfall.
                    parts.Add(Tone(Wave.Triangle, 0, 0.7f, 147, 147, 0.4f, attack: 0.12f, decay: 1.5f, vibrato: 0.02f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.7f, 220, 221, 0.25f, attack: 0.12f, decay: 1.5f));
                    parts.Add(Tone(Wave.Sine, 0.15f, 0.5f, 440, 880, 0.2f, attack: 0.1f, decay: 1.5f, vibrato: 0.06f, vibratoRate: 7));
                    parts.Add(Noise(0, 0.7f, 0.25f, 0.9f, attack: 0.25f, decay: 2, seed: 465));
                    parts.Add(Tone(Wave.Sine, 0.55f, 0.25f, 100, 40, 0.5f, decay: 4));
                    level = 0.7f;
                    break;
                case "phantom_king":
                    // A low choir an octave down, a great bell, and the king landing.
                    foreach (var (pitch, volume) in new[] { (110f, 0.35f), (165f, 0.28f), (220f, 0.22f), (262f, 0.18f) })
                        parts.Add(Tone(Wave.Sine, 0, 1.3f, pitch, pitch, volume, attack: 0.2f, decay: 1, vibrato: 0.015f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Saw, 0, 1.2f, 55, 55, 0.2f, attack: 0.2f, decay: 1));
                    Bell(parts, 0.15f, 1.1f, 440, 0.35f);
                    Bell(parts, 0.15f, 1.1f, 659, 0.2f);
                    parts.Add(Tone(Wave.Sine, 0.6f, 0.6f, 85, 28, 0.9f, decay: 3));
                    parts.Add(Noise(0.6f, 0.4f, 0.8f, 0.08f, decay: 3, seed: 466));
                    level = 1;
                    break;
                case "wild":
                    // A quick heartbeat of drums speeding up under a short howl.
                    foreach (float at in new[] { 0f, 0.16f, 0.29f, 0.39f, 0.47f, 0.54f })
                        parts.Add(Tone(Wave.Sine, at, 0.12f, 170, 70, 0.6f, decay: 5));
                    parts.Add(Tone(Wave.Triangle, 0.1f, 0.55f, 392, 660, 0.3f, attack: 0.08f, decay: 1.5f, vibrato: 0.04f, vibratoRate: 9));
                    parts.Add(Noise(0.1f, 0.5f, 0.2f, 0.6f, attack: 0.15f, decay: 2, seed: 467));
                    level = 0.65f;
                    break;
                case "spirit_legion":
                    // A whole host: bells tumbling over each other faster and faster, on a swelling chord.
                    var host = new[] { 1047f, 1319, 1568, 1175, 1760, 1397, 2093, 1568, 2349, 1760, 2637, 2093, 3136, 2349 };
                    float when = 0;
                    for (int k = 0; k < host.Length; k++)
                    {
                        Bell(parts, when, 0.4f, host[k], 0.22f);
                        when += 0.09f - 0.004f * k;
                    }
                    foreach (var (pitch, volume) in new[] { (262f, 0.25f), (392f, 0.2f), (523f, 0.15f) })
                        parts.Add(Tone(Wave.Sine, 0, 1.2f, pitch, pitch, volume, attack: 0.5f, decay: 1, vibrato: 0.015f, vibratoRate: 5));
                    parts.Add(Noise(0, 1.2f, 0.3f, 0.9f, attack: 0.5f, decay: 1.5f, seed: 468));
                    level = 0.9f;
                    break;
                case "swap":
                    // Gone here, there at once: a note sliding down, its mirror sliding up, and a soft pop.
                    parts.Add(Tone(Wave.Sine, 0, 0.16f, 1200, 300, 0.4f, decay: 2, vibrato: 0.06f, vibratoRate: 30));
                    parts.Add(Tone(Wave.Sine, 0.14f, 0.16f, 300, 1200, 0.4f, decay: 2, vibrato: 0.06f, vibratoRate: 30));
                    parts.Add(Noise(0.13f, 0.06f, 0.5f, 0.5f, decay: 6, seed: 469));
                    parts.Add(Noise(0.2f, 0.3f, 0.2f, 0.9f, attack: 0.02f, decay: 3, seed: 470));
                    level = 0.6f;
                    break;
                case "command":
                    // A two-note horn call, and the spirits answering.
                    parts.Add(Tone(Wave.Saw, 0, 0.16f, 294, 294, 0.3f, attack: 0.02f, decay: 1.5f));
                    parts.Add(Tone(Wave.Triangle, 0, 0.16f, 294, 294, 0.3f, attack: 0.02f, decay: 1.5f));
                    parts.Add(Tone(Wave.Saw, 0.18f, 0.4f, 440, 440, 0.3f, attack: 0.02f, decay: 2, vibrato: 0.01f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Triangle, 0.18f, 0.4f, 440, 440, 0.3f, attack: 0.02f, decay: 2));
                    foreach (float at in new[] { 0.34f, 0.4f, 0.46f }) Bell(parts, at, 0.3f, 1175 + at * 1500, 0.15f);
                    level = 0.7f;
                    break;

                // ---- Fire mage: the rest of the kit ----
                case "burning_ground":
                    // A whump as the ground catches, then a low steady burn with embers popping.
                    parts.Add(Tone(Wave.Sine, 0, 0.2f, 160, 70, 0.6f, decay: 4));
                    parts.Add(Noise(0, 0.9f, 0.9f, 0.12f, attack: 0.08f, decay: 1.5f, seed: 310));
                    parts.Add(Noise(0.05f, 0.85f, 0.25f, 0.6f, attack: 0.1f, decay: 1.5f, seed: 311));
                    Crackle(parts, 0.15f, 0.7f, 6, 0.3f, 312);
                    level = 0.75f;
                    break;
                case "ignite":
                    // A sharp spark, a breath drawn in, and every ember bursting at once.
                    parts.Add(Noise(0, 0.03f, 0.7f, 0.95f, attack: 0.001f, decay: 8, seed: 313));
                    parts.Add(Noise(0.02f, 0.2f, 0.4f, 0.5f, attack: 0.18f, decay: 0.3f, seed: 314));
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.2f, 240, 900, 0.25f, attack: 0.1f, decay: 0.5f));
                    parts.Add(Noise(0.22f, 0.35f, 1, 0.3f, attack: 0.002f, decay: 4, seed: 315));
                    parts.Add(Tone(Wave.Sine, 0.22f, 0.3f, 150, 50, 0.8f, decay: 4));
                    Crackle(parts, 0.24f, 0.2f, 4, 0.4f, 316);
                    level = 0.9f;
                    break;
                case "flame_shield":
                    // Fire wrapping round: a whoosh closing in and a warm hum that stays.
                    parts.Add(Noise(0, 0.45f, 0.8f, 0.35f, attack: 0.12f, decay: 2.5f, seed: 317));
                    parts.Add(Tone(Wave.Triangle, 0, 0.4f, 520, 260, 0.3f, attack: 0.05f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.25f, 0.6f, 196, 196, 0.35f, attack: 0.1f, decay: 2, vibrato: 0.03f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Sine, 0.25f, 0.6f, 294, 294, 0.22f, attack: 0.1f, decay: 2, vibrato: 0.03f, vibratoRate: 6));
                    Crackle(parts, 0.3f, 0.4f, 3, 0.2f, 318);
                    level = 0.65f;
                    break;
                case "fire_pillar":
                    // A rumble under the feet, then the column roaring straight up.
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 50, 75, 0.5f, attack: 0.1f, decay: 0.5f, vibrato: 0.1f, vibratoRate: 14));
                    parts.Add(Noise(0.25f, 0.7f, 1, 0.3f, attack: 0.03f, decay: 2.5f, seed: 319));
                    parts.Add(Tone(Wave.Saw, 0.25f, 0.6f, 90, 360, 0.35f, attack: 0.02f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.25f, 0.5f, 300, 1400, 0.2f, attack: 0.02f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.25f, 0.3f, 110, 40, 0.7f, decay: 4));
                    Crackle(parts, 0.4f, 0.45f, 4, 0.3f, 320);
                    level = 0.95f;
                    break;
                case "combustion":
                    // One hard bang on the target and the fire leaping outward from it.
                    parts.Add(Noise(0, 0.07f, 1, 0.8f, attack: 0.001f, decay: 6, seed: 321));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 130, 40, 0.9f, decay: 4));
                    parts.Add(Noise(0.06f, 0.5f, 0.7f, 0.22f, attack: 0.1f, decay: 2.5f, seed: 322));
                    parts.Add(Tone(Wave.Triangle, 0.06f, 0.4f, 180, 520, 0.25f, attack: 0.05f, decay: 2));
                    Crackle(parts, 0.1f, 0.4f, 5, 0.35f, 323);
                    level = 0.9f;
                    break;
                case "meteor_shower":
                    // Four whistles falling one after another, each ending in its own crash.
                    for (int k = 0; k < 4; k++)
                    {
                        float at = 0.26f * k;
                        parts.Add(Tone(Wave.Sine, at, 0.3f, 2100 - 150 * k, 500, 0.22f, attack: 0.05f, decay: 0.8f));
                        parts.Add(Tone(Wave.Sine, at + 0.28f, 0.35f, 100 - 8 * k, 32, 0.8f, decay: 3.5f));
                        parts.Add(Noise(at + 0.28f, 0.3f, 0.8f, 0.14f, decay: 4, seed: 324 + k));
                    }
                    Crackle(parts, 0.35f, 1, 6, 0.3f, 329);
                    level = 1;
                    break;
                case "phoenix_descent":
                    // The firebird's cry, falling, over the rush of its wings out and back.
                    parts.Add(Tone(Wave.Saw, 0, 0.5f, 1500, 2300, 0.22f, attack: 0.03f, decay: 1.2f, vibrato: 0.04f, vibratoRate: 22));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 1500, 2300, 0.3f, attack: 0.03f, decay: 1.2f, vibrato: 0.04f, vibratoRate: 22));
                    parts.Add(Tone(Wave.Sine, 0.45f, 0.5f, 2300, 900, 0.3f, decay: 2, vibrato: 0.05f, vibratoRate: 18));
                    parts.Add(Noise(0.1f, 0.6f, 1, 0.3f, attack: 0.25f, decay: 1.5f, seed: 330));
                    parts.Add(Noise(0.7f, 0.6f, 1, 0.22f, attack: 0.25f, decay: 2, seed: 331));
                    parts.Add(Tone(Wave.Sine, 0.1f, 1.1f, 80, 55, 0.4f, attack: 0.2f, decay: 1.5f));
                    Crackle(parts, 0.3f, 0.9f, 6, 0.25f, 332);
                    level = 1;
                    break;

                // ---- Storm caller: the rest of the kit ----
                case "static_charge":
                    // A hum winding up and three little snaps of static.
                    parts.Add(Tone(Wave.Saw, 0, 0.5f, 120, 360, 0.25f, attack: 0.05f, decay: 1, vibrato: 0.03f, vibratoRate: 55));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 600, 1800, 0.15f, attack: 0.05f, decay: 1));
                    foreach (float at in new[] { 0.2f, 0.33f, 0.43f })
                        parts.Add(Noise(at, 0.025f, 0.6f, 0.95f, attack: 0.001f, decay: 8, seed: 340 + (int)(at * 100)));
                    level = 0.6f;
                    break;
                case "lightning_leap":
                    // A crack where the caster stood, a zip through the air, a crack where they land.
                    Zap(parts, 0, 0.07f, 0.8f, 345);
                    parts.Add(Tone(Wave.Square, 0.04f, 0.14f, 500, 3200, 0.2f, attack: 0.01f, decay: 1, vibrato: 0.2f, vibratoRate: 70));
                    Zap(parts, 0.18f, 0.1f, 1, 346);
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.25f, 140, 50, 0.6f, decay: 4));
                    level = 0.8f;
                    break;
                case "overload":
                    // A whine climbing until it breaks, and the charge going off all round.
                    parts.Add(Tone(Wave.Square, 0, 0.3f, 300, 2600, 0.2f, attack: 0.1f, decay: 0.3f, vibrato: 0.15f, vibratoRate: 45));
                    parts.Add(Tone(Wave.Saw, 0, 0.3f, 75, 160, 0.3f, attack: 0.1f, decay: 0.3f));
                    Zap(parts, 0.3f, 0.12f, 1, 347);
                    Crackle(parts, 0.32f, 0.3f, 6, 0.8f, 348);
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.35f, 110, 38, 0.8f, decay: 3.5f));
                    level = 0.95f;
                    break;
                case "ball_lightning":
                    // A slow throbbing orb, spitting sparks as it drifts.
                    parts.Add(Tone(Wave.Saw, 0, 0.9f, 82, 96, 0.4f, attack: 0.1f, decay: 1.2f, vibrato: 0.06f, vibratoRate: 9));
                    parts.Add(Tone(Wave.Square, 0, 0.9f, 164, 192, 0.15f, attack: 0.1f, decay: 1.2f, vibrato: 0.25f, vibratoRate: 48));
                    parts.Add(Tone(Wave.Sine, 0, 0.9f, 900, 1100, 0.12f, attack: 0.1f, decay: 1.2f, vibrato: 0.1f, vibratoRate: 9));
                    Crackle(parts, 0.1f, 0.7f, 5, 0.45f, 349);
                    level = 0.7f;
                    break;
                case "current_chain":
                    // Five links snapping shut one after another, each a step higher, then a held buzz.
                    for (int k = 0; k < 5; k++)
                    {
                        float at = 0.07f * k;
                        parts.Add(Noise(at, 0.03f, 0.7f, 0.9f, attack: 0.001f, decay: 8, seed: 350 + k));
                        parts.Add(Tone(Wave.Square, at, 0.07f, 700 + 220 * k, 600 + 220 * k, 0.2f, decay: 4, vibrato: 0.2f, vibratoRate: 80));
                    }
                    parts.Add(Tone(Wave.Saw, 0.35f, 0.4f, 150, 140, 0.3f, attack: 0.01f, decay: 2, vibrato: 0.04f, vibratoRate: 60));
                    parts.Add(Noise(0.35f, 0.4f, 0.25f, 0.9f, decay: 2, seed: 356));
                    level = 0.7f;
                    break;
                case "lightning_rod":
                    // Iron driven into the ground, ringing, and the first bolt finding it.
                    parts.Add(Noise(0, 0.03f, 0.6f, 0.7f, decay: 7, seed: 357));
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 180, 70, 0.5f, decay: 5));
                    Bell(parts, 0, 0.7f, 1245, 0.35f);
                    Bell(parts, 0.02f, 0.6f, 1865, 0.2f);
                    Zap(parts, 0.3f, 0.09f, 0.8f, 358);
                    parts.Add(Tone(Wave.Square, 0.3f, 0.2f, 2400, 500, 0.15f, decay: 3, vibrato: 0.3f, vibratoRate: 65));
                    level = 0.7f;
                    break;
                case "static_field":
                    // A wide, dry fizz spreading out, with a mains hum under it.
                    parts.Add(Noise(0, 0.8f, 0.4f, 0.95f, attack: 0.25f, decay: 1.5f, seed: 359));
                    parts.Add(Tone(Wave.Saw, 0, 0.8f, 100, 100, 0.3f, attack: 0.15f, decay: 1.5f, vibrato: 0.015f, vibratoRate: 50));
                    parts.Add(Tone(Wave.Square, 0, 0.8f, 200, 200, 0.08f, attack: 0.15f, decay: 1.5f, vibrato: 0.3f, vibratoRate: 37));
                    Crackle(parts, 0.15f, 0.6f, 7, 0.3f, 360);
                    level = 0.6f;
                    break;
                case "thunderfall":
                    // Five strikes in a row, each a crack and a boom.
                    for (int k = 0; k < 5; k++)
                    {
                        float at = 0.14f * k;
                        Zap(parts, at, 0.06f, 0.9f - 0.05f * k, 361 + k);
                        parts.Add(Tone(Wave.Sine, at, 0.3f, 105 - 9 * k, 34, 0.6f, decay: 4));
                    }
                    parts.Add(Noise(0.5f, 0.8f, 0.9f, 0.05f, attack: 0.1f, decay: 2, seed: 367));
                    level = 1;
                    break;
                case "thunder_god":
                    // A great clap, a low chord swelling with power, and lightning crawling over it.
                    Zap(parts, 0, 0.1f, 1, 368);
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, 80, 30, 0.8f, decay: 3));
                    foreach (var (pitch, volume) in new[] { (110f, 0.35f), (165f, 0.28f), (220f, 0.22f) })
                        parts.Add(Tone(Wave.Saw, 0.1f, 1.3f, pitch, pitch * 1.06f, volume, attack: 0.3f, decay: 1, vibrato: 0.02f, vibratoRate: 50));
                    parts.Add(Tone(Wave.Sine, 0.1f, 1.3f, 440, 880, 0.15f, attack: 0.3f, decay: 1));
                    Crackle(parts, 0.3f, 1, 8, 0.5f, 369);
                    level = 1;
                    break;
                case "thunder_storm":
                    // Wind and rain closing in, rolling thunder, and bolts landing here and there.
                    parts.Add(Noise(0, 1.7f, 0.5f, 0.6f, attack: 0.3f, decay: 1, seed: 370));
                    parts.Add(Noise(0, 1.7f, 1, 0.04f, attack: 0.2f, decay: 1, seed: 371));
                    parts.Add(Tone(Wave.Sine, 0, 1.6f, 55, 40, 0.5f, attack: 0.2f, decay: 1, vibrato: 0.15f, vibratoRate: 7));
                    foreach (float at in new[] { 0.2f, 0.55f, 0.75f, 1.15f })
                    {
                        Zap(parts, at, 0.07f, 0.8f, 372 + (int)(at * 20));
                        parts.Add(Tone(Wave.Sine, at, 0.35f, 100, 35, 0.6f, decay: 3.5f));
                    }
                    level = 1;
                    break;

                // ---- Cryomancer: glass, cracks and cold wind ----
                case "ice_bolt":
                    // A short glassy dart and a tick of ice.
                    parts.Add(Tone(Wave.Sine, 0, 0.16f, 1900, 2700, 0.35f, decay: 2.5f));
                    parts.Add(Noise(0, 0.14f, 0.3f, 0.9f, attack: 0.01f, decay: 3, seed: 380));
                    Shard(parts, 0.12f, 3520, 0.35f, 381);
                    level = 0.55f;
                    break;
                case "rime_ring":
                    // Frost racing outward over the ground: a rising hiss and brittle little cracks.
                    parts.Add(Noise(0, 0.5f, 0.6f, 0.9f, attack: 0.03f, decay: 2.5f, seed: 382));
                    parts.Add(Tone(Wave.Triangle, 0, 0.4f, 900, 1800, 0.2f, decay: 2));
                    foreach (float at in new[] { 0.05f, 0.14f, 0.21f, 0.3f })
                        Shard(parts, at, 2093 + at * 3000, 0.22f, 383 + (int)(at * 100));
                    parts.Add(Tone(Wave.Sine, 0, 0.15f, 220, 110, 0.3f, decay: 4));
                    level = 0.6f;
                    break;
                case "ice_armor":
                    // Plates of ice locking on one by one, then a clear ring.
                    foreach (float at in new[] { 0f, 0.1f, 0.2f })
                    {
                        parts.Add(Noise(at, 0.04f, 0.6f, 0.6f, decay: 7, seed: 390 + (int)(at * 10)));
                        parts.Add(Tone(Wave.Triangle, at, 0.08f, 500 + at * 1500, 420 + at * 1500, 0.35f, decay: 4));
                    }
                    Bell(parts, 0.3f, 0.7f, 1568, 0.35f);
                    Bell(parts, 0.3f, 0.7f, 2349, 0.2f);
                    level = 0.6f;
                    break;
                case "ice_field":
                    // The ground freezing over: a groan of ice and a creeping crackle.
                    parts.Add(Tone(Wave.Sine, 0, 0.8f, 180, 120, 0.4f, attack: 0.05f, decay: 2, vibrato: 0.06f, vibratoRate: 13));
                    parts.Add(Noise(0, 0.9f, 0.35f, 0.85f, attack: 0.15f, decay: 1.5f, seed: 393));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.7f, 2600, 2100, 0.1f, attack: 0.1f, decay: 2));
                    for (int k = 0; k < 6; k++) Shard(parts, 0.08f + 0.12f * k, 2800 - 150 * k, 0.2f, 394 + k);
                    level = 0.65f;
                    break;
                case "deep_freeze":
                    // Everything stopping at once: a falling whoosh cut off by one hard crack and a held high note.
                    parts.Add(Noise(0, 0.22f, 0.8f, 0.5f, attack: 0.15f, decay: 0.5f, seed: 400));
                    parts.Add(Tone(Wave.Sine, 0, 0.22f, 1400, 500, 0.3f, attack: 0.05f, decay: 0.5f));
                    parts.Add(Noise(0.22f, 0.05f, 1, 0.85f, attack: 0.001f, decay: 6, seed: 401));
                    parts.Add(Tone(Wave.Sine, 0.22f, 0.2f, 150, 60, 0.6f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0.22f, 0.6f, 2794, 2794, 0.25f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.22f, 0.6f, 3729, 3729, 0.15f, decay: 3));
                    level = 0.8f;
                    break;
                case "frost_spear":
                    // Heavier than the lance: a thrown weight of ice whistling and punching through twice.
                    parts.Add(Tone(Wave.Triangle, 0, 0.3f, 700, 1500, 0.3f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 2000, 2600, 0.2f, decay: 2));
                    parts.Add(Noise(0, 0.3f, 0.5f, 0.6f, attack: 0.02f, decay: 2.5f, seed: 402));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.12f, 240, 90, 0.5f, decay: 5));
                    Shard(parts, 0.2f, 2637, 0.4f, 403);
                    parts.Add(Tone(Wave.Sine, 0.32f, 0.12f, 200, 80, 0.4f, decay: 5));
                    Shard(parts, 0.32f, 3136, 0.3f, 404);
                    level = 0.7f;
                    break;
                case "shatter":
                    // Frozen things bursting: a thump and a spray of glass falling.
                    parts.Add(Noise(0, 0.08f, 1, 0.9f, attack: 0.001f, decay: 5, seed: 405));
                    parts.Add(Tone(Wave.Sine, 0, 0.25f, 170, 55, 0.7f, decay: 4));
                    var glass = new[] { 4186f, 3136, 3729, 2637, 3322, 2349, 2794, 1976 };
                    for (int k = 0; k < glass.Length; k++) Shard(parts, 0.03f + 0.045f * k, glass[k], 0.3f - 0.02f * k, 406 + k);
                    parts.Add(Noise(0.05f, 0.45f, 0.3f, 0.95f, decay: 3, seed: 415));
                    level = 0.85f;
                    break;
                case "ice_wall":
                    // Five blocks thudding up out of the ground in a row.
                    for (int k = 0; k < 5; k++)
                    {
                        float at = 0.08f * k;
                        parts.Add(Tone(Wave.Sine, at, 0.14f, 150 + 12 * k, 70, 0.6f, decay: 4));
                        parts.Add(Noise(at, 0.05f, 0.5f, 0.5f, decay: 6, seed: 416 + k));
                        parts.Add(Tone(Wave.Triangle, at, 0.1f, 1300 + 120 * k, 1500 + 120 * k, 0.15f, decay: 4));
                    }
                    Bell(parts, 0.4f, 0.4f, 2093, 0.2f);
                    level = 0.75f;
                    break;
                case "frost_spirit":
                    // A cold little voice answering: glass chimes running down and a breath of wind.
                    Arpeggio(parts, Wave.Sine, 0.08f, 0.4f, 0.3f, 2093, 1568, 1319, 1047);
                    Arpeggio(parts, Wave.Triangle, 0.08f, 0.3f, 0.1f, 4186, 3136, 2637, 2093);
                    parts.Add(Noise(0, 0.7f, 0.3f, 0.8f, attack: 0.25f, decay: 2, seed: 421));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.4f, 660, 990, 0.2f, attack: 0.08f, decay: 2, vibrato: 0.05f, vibratoRate: 8));
                    level = 0.6f;
                    break;
                case "chill_aura":
                    // A thin cold breath and a shivering high drone.
                    parts.Add(Noise(0, 0.8f, 0.5f, 0.7f, attack: 0.3f, decay: 1.5f, seed: 422));
                    parts.Add(Tone(Wave.Sine, 0, 0.8f, 1760, 1740, 0.2f, attack: 0.2f, decay: 1.5f, vibrato: 0.012f, vibratoRate: 16));
                    parts.Add(Tone(Wave.Sine, 0, 0.8f, 2637, 2600, 0.12f, attack: 0.2f, decay: 1.5f, vibrato: 0.012f, vibratoRate: 19));
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, 330, 290, 0.2f, attack: 0.2f, decay: 1.5f));
                    level = 0.55f;
                    break;
                case "snowstorm":
                    // Close and thick: a gusting low wind, shorter than the blizzard, with hail ticking in it.
                    parts.Add(Noise(0, 1, 1, 0.12f, attack: 0.15f, decay: 1.2f, seed: 423));
                    parts.Add(Noise(0.25f, 0.6f, 0.6f, 0.4f, attack: 0.2f, decay: 1.5f, seed: 424));
                    parts.Add(Tone(Wave.Sine, 0, 0.9f, 420, 560, 0.18f, attack: 0.15f, decay: 1.2f, vibrato: 0.12f, vibratoRate: 4));
                    for (int k = 0; k < 7; k++)
                        parts.Add(Noise(0.1f + 0.11f * k + k % 3 * 0.02f, 0.02f, 0.3f, 0.95f, attack: 0.001f, decay: 8, seed: 425 + k));
                    level = 0.75f;
                    break;
                case "absolute_zero":
                    // All sound drawn down into silence, then the world cracking white.
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 2400, 300, 0.3f, attack: 0.05f, decay: 0.5f));
                    parts.Add(Noise(0, 0.5f, 0.6f, 0.5f, attack: 0.4f, decay: 0.3f, seed: 432));
                    parts.Add(Noise(0.55f, 0.08f, 1, 0.9f, attack: 0.001f, decay: 6, seed: 433));
                    parts.Add(Tone(Wave.Sine, 0.55f, 0.7f, 85, 28, 1, decay: 3));
                    parts.Add(Noise(0.55f, 0.9f, 0.5f, 0.9f, attack: 0.01f, decay: 2.5f, seed: 434));
                    foreach (var (pitch, volume) in new[] { (2093f, 0.25f), (3136f, 0.2f), (4186f, 0.12f) })
                        parts.Add(Tone(Wave.Sine, 0.55f, 1.1f, pitch, pitch, volume, decay: 2));
                    for (int k = 0; k < 5; k++) Shard(parts, 0.62f + 0.09f * k, 3729 - 300 * k, 0.25f, 435 + k);
                    level = 1;
                    break;
                case "glacier":
                    // A wall of ice grinding up, holding, and then breaking apart.
                    parts.Add(Tone(Wave.Saw, 0, 0.6f, 55, 95, 0.4f, attack: 0.1f, decay: 1, vibrato: 0.1f, vibratoRate: 17));
                    parts.Add(Noise(0, 0.6f, 1, 0.07f, attack: 0.1f, decay: 1, seed: 440));
                    Crackle(parts, 0.05f, 0.5f, 5, 0.4f, 441);
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.5f, 1976, 1976, 0.15f, attack: 0.1f, decay: 2));
                    parts.Add(Noise(0.85f, 0.1f, 1, 0.8f, attack: 0.001f, decay: 5, seed: 442));
                    parts.Add(Tone(Wave.Sine, 0.85f, 0.5f, 100, 30, 1, decay: 3));
                    for (int k = 0; k < 6; k++) Shard(parts, 0.88f + 0.06f * k, 3520 - 280 * k, 0.3f - 0.03f * k, 443 + k);
                    parts.Add(Noise(0.9f, 0.5f, 0.4f, 0.1f, decay: 3, seed: 450));
                    level = 1;
                    break;

                // ---- Ranger (Docs/ClassW1/ranger.md): the hunt ----
                case "hunters_mark":
                    // A sight clicking shut on the prey: two ticks closing in and a cold high note.
                    parts.Add(Noise(0, 0.03f, 0.5f, 0.9f, attack: 0.001f, decay: 8, seed: 480));
                    parts.Add(Noise(0.09f, 0.03f, 0.7f, 0.9f, attack: 0.001f, decay: 8, seed: 481));
                    parts.Add(Tone(Wave.Square, 0.09f, 0.08f, 1400, 1900, 0.12f, decay: 4));
                    Bell(parts, 0.16f, 0.5f, 1976, 0.3f);
                    Bell(parts, 0.16f, 0.4f, 2960, 0.12f);
                    level = 0.55f;
                    break;
                case "trap":
                    // A spring wound back with a ratchet, and the catch dropping home.
                    for (int k = 0; k < 4; k++) parts.Add(Noise(0.05f * k, 0.025f, 0.35f + 0.08f * k, 0.85f, attack: 0.001f, decay: 8, seed: 482 + k));
                    parts.Add(Tone(Wave.Saw, 0, 0.22f, 180, 320, 0.15f, attack: 0.02f, decay: 1, vibrato: 0.1f, vibratoRate: 22));
                    parts.Add(Noise(0.24f, 0.05f, 0.9f, 0.6f, attack: 0.001f, decay: 6, seed: 486));
                    parts.Add(Tone(Wave.Triangle, 0.24f, 0.25f, 880, 820, 0.35f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0.24f, 0.12f, 160, 90, 0.5f, decay: 4));
                    level = 0.65f;
                    break;
                case "piercing_arrow":
                    // A tight, hard twang and a thin whistle that keeps going.
                    Twang(parts, 0, 0.7f, 487);
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.45f, 3200, 1500, 0.3f, attack: 0.01f, decay: 2));
                    parts.Add(Noise(0.03f, 0.4f, 0.4f, 0.85f, attack: 0.01f, decay: 2.5f, seed: 488));
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 700, 240, 0.5f, decay: 5));
                    level = 0.7f;
                    break;
                case "hunting_hawk":
                    // A hawk's scream falling, twice, and its wings beating in.
                    parts.Add(Tone(Wave.Saw, 0, 0.32f, 2500, 1700, 0.3f, attack: 0.02f, decay: 1.5f, vibrato: 0.05f, vibratoRate: 32));
                    parts.Add(Tone(Wave.Sine, 0, 0.32f, 2500, 1700, 0.3f, attack: 0.02f, decay: 1.5f, vibrato: 0.05f, vibratoRate: 32));
                    parts.Add(Tone(Wave.Saw, 0.36f, 0.22f, 2300, 1500, 0.2f, attack: 0.02f, decay: 2, vibrato: 0.05f, vibratoRate: 32));
                    for (int k = 0; k < 3; k++) parts.Add(Noise(0.3f + 0.11f * k, 0.09f, 0.45f - 0.1f * k, 0.25f, attack: 0.03f, decay: 3, seed: 489 + k));
                    level = 0.6f;
                    break;
                case "sniper_stance":
                    // A boot set down, the string drawn slow and creaking, and a breath held on one quiet note.
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 110, 60, 0.7f, decay: 4));
                    parts.Add(Noise(0, 0.08f, 0.4f, 0.2f, attack: 0.001f, decay: 5, seed: 492));
                    parts.Add(Tone(Wave.Saw, 0.08f, 0.4f, 70, 125, 0.22f, attack: 0.08f, decay: 0.5f, vibrato: 0.2f, vibratoRate: 26));
                    parts.Add(Tone(Wave.Sine, 0.4f, 0.5f, 1175, 1175, 0.22f, attack: 0.06f, decay: 2));
                    parts.Add(Noise(0.4f, 0.03f, 0.3f, 0.9f, attack: 0.001f, decay: 8, seed: 493));
                    level = 0.55f;
                    break;
                case "arrow_storm":
                    // (ultimate) A horn of wind, the whole quiver loosed in a rattle of strings, and the air full of whistling.
                    parts.Add(Noise(0, 1.3f, 0.7f, 0.35f, attack: 0.25f, decay: 1, seed: 494));
                    parts.Add(Tone(Wave.Sine, 0, 1.2f, 300, 700, 0.2f, attack: 0.2f, decay: 1, vibrato: 0.08f, vibratoRate: 7));
                    for (int k = 0; k < 6; k++) Twang(parts, 0.1f + 0.07f * k, 0.5f, 495 + k);
                    for (int k = 0; k < 9; k++) parts.Add(Tone(Wave.Sine, 0.45f + 0.085f * k, 0.28f, 2600 - 130 * (k % 5), 1000, 0.16f, decay: 2));
                    parts.Add(Tone(Wave.Triangle, 0.1f, 0.5f, 196, 196, 0.35f, attack: 0.02f, decay: 2));
                    parts.Add(Tone(Wave.Triangle, 0.1f, 0.5f, 294, 294, 0.25f, attack: 0.02f, decay: 2));
                    level = 0.95f;
                    break;
                case "sky_piercer":
                    // (ultimate) Everything drawn to a point and held, then one crack and a note of light climbing out of hearing.
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 300, 1500, 0.3f, attack: 0.1f, decay: 0.5f));
                    parts.Add(Noise(0, 0.3f, 0.4f, 0.6f, attack: 0.25f, decay: 0.3f, seed: 501));
                    parts.Add(Noise(0.3f, 0.07f, 1, 0.95f, attack: 0.001f, decay: 6, seed: 502));
                    parts.Add(Tone(Wave.Triangle, 0.3f, 0.35f, 420, 70, 1, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.9f, 1760, 3520, 0.3f, decay: 2, vibrato: 0.01f, vibratoRate: 11));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.9f, 2637, 5274, 0.14f, decay: 2.5f));
                    parts.Add(Noise(0.34f, 0.8f, 0.45f, 0.75f, attack: 0.01f, decay: 2.5f, seed: 503));
                    Bell(parts, 0.34f, 0.9f, 1319, 0.25f);
                    level = 1;
                    break;
                // ---- Priest (Docs/ClassW1/priest.md): light. Healing is soft bells; the nova and heaven's grace are a choir. ----
                case "holy_bolt":
                    // A bright dart: a quick rising note and one small bell.
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 1100, 1900, 0.4f, attack: 0.005f, decay: 3));
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 550, 950, 0.25f, decay: 4));
                    parts.Add(Noise(0, 0.14f, 0.2f, 0.9f, attack: 0.005f, decay: 4, seed: 510));
                    Bell(parts, 0.04f, 0.35f, 1568, 0.3f);
                    level = 0.55f;
                    break;
                case "heal":
                    // Three soft bells going up over a warm breath.
                    parts.Add(Tone(Wave.Sine, 0, 0.55f, 392, 392, 0.25f, attack: 0.1f, decay: 1.5f));
                    Bell(parts, 0, 0.5f, 784, 0.3f);
                    Bell(parts, 0.09f, 0.5f, 988, 0.28f);
                    Bell(parts, 0.18f, 0.6f, 1175, 0.3f);
                    level = 0.5f;
                    break;
                case "blessing":
                    // A word spoken over the party: a held fifth and a run of bells up to the octave.
                    parts.Add(Tone(Wave.Sine, 0, 0.7f, 330, 330, 0.25f, attack: 0.08f, decay: 1.2f, vibrato: 0.01f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.7f, 494, 494, 0.18f, attack: 0.1f, decay: 1.2f));
                    for (int k = 0; k < 4; k++) Bell(parts, 0.06f + 0.07f * k, 0.5f, new[] { 659f, 831, 988, 1319 }[k], 0.26f);
                    level = 0.55f;
                    break;
                case "holy_shield":
                    // A shell closing: a swell that rises and locks on two glassy notes.
                    parts.Add(Tone(Wave.Triangle, 0, 0.22f, 300, 620, 0.35f, attack: 0.04f, decay: 1));
                    parts.Add(Noise(0, 0.22f, 0.25f, 0.85f, attack: 0.1f, decay: 2, seed: 511));
                    Bell(parts, 0.2f, 0.6f, 1047, 0.35f);
                    Bell(parts, 0.2f, 0.5f, 1568, 0.22f);
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.14f, 150, 110, 0.4f, decay: 4));
                    level = 0.6f;
                    break;
                case "purify":
                    // A clean wash of air and three high drops of glass.
                    parts.Add(Noise(0, 0.5f, 0.35f, 0.92f, attack: 0.15f, decay: 2, seed: 512));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 900, 1500, 0.15f, attack: 0.08f, decay: 2));
                    for (int k = 0; k < 3; k++) Bell(parts, 0.1f + 0.09f * k, 0.45f, new[] { 1760f, 2093, 2637 }[k], 0.24f);
                    level = 0.5f;
                    break;
                case "holy_spring":
                    // Water welling up, bright, and two bells over it.
                    foreach (float at in new[] { 0f, 0.08f, 0.15f, 0.23f }) parts.Add(Tone(Wave.Sine, at, 0.07f, 620 + at * 900, 1250 + at * 900, 0.28f, decay: 5));
                    parts.Add(Noise(0, 0.4f, 0.15f, 0.8f, attack: 0.1f, decay: 2, seed: 513));
                    Bell(parts, 0.12f, 0.5f, 784, 0.28f);
                    Bell(parts, 0.24f, 0.6f, 1175, 0.28f);
                    level = 0.55f;
                    break;
                case "holy_nova":
                    // The loud one: a breath in, a deep thump, and a chord of voices thrown wide with a bell on top.
                    parts.Add(Noise(0, 0.1f, 0.3f, 0.9f, attack: 0.08f, decay: 1, seed: 514));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.3f, 130, 48, 0.9f, decay: 3));
                    parts.Add(Noise(0.1f, 0.35f, 0.55f, 0.5f, attack: 0.003f, decay: 3, seed: 515));
                    foreach (float note in new[] { 392f, 494, 587, 784 })
                    {
                        parts.Add(Tone(Wave.Saw, 0.1f, 0.6f, note, note, 0.11f, attack: 0.02f, decay: 2, vibrato: 0.012f, vibratoRate: 6));
                        parts.Add(Tone(Wave.Sine, 0.1f, 0.6f, note, note, 0.2f, attack: 0.02f, decay: 2, vibrato: 0.012f, vibratoRate: 6));
                    }
                    Bell(parts, 0.1f, 0.7f, 1568, 0.35f);
                    Bell(parts, 0.16f, 0.6f, 2349, 0.18f);
                    level = 0.9f;
                    break;
                case "guardian_angel":
                    // Wings opening on the air and three voices holding one soft chord.
                    for (int k = 0; k < 2; k++) parts.Add(Noise(0.02f + 0.16f * k, 0.14f, 0.35f - 0.1f * k, 0.3f, attack: 0.05f, decay: 3, seed: 516 + k));
                    foreach (float note in new[] { 523f, 659, 784 }) parts.Add(Tone(Wave.Sine, 0.08f, 0.75f, note, note, 0.2f, attack: 0.12f, decay: 1.5f, vibrato: 0.012f, vibratoRate: 5.5f));
                    Bell(parts, 0.3f, 0.6f, 2093, 0.2f);
                    level = 0.6f;
                    break;
                case "faith_aura":
                    // A low hum settling in, a fifth over it, one bell to say it is lit.
                    parts.Add(Tone(Wave.Sine, 0, 0.75f, 196, 196, 0.4f, attack: 0.15f, decay: 1, vibrato: 0.01f, vibratoRate: 4));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.7f, 294, 294, 0.2f, attack: 0.15f, decay: 1, vibrato: 0.01f, vibratoRate: 4));
                    Bell(parts, 0.14f, 0.6f, 880, 0.3f);
                    Bell(parts, 0.14f, 0.5f, 1319, 0.14f);
                    level = 0.5f;
                    break;
                case "light_chain":
                    // Links running out: four bright ticks climbing, a zip of light, and a ring where it catches.
                    for (int k = 0; k < 4; k++)
                    {
                        parts.Add(Tone(Wave.Square, 0.04f * k, 0.03f, 1200 + 260 * k, 1300 + 260 * k, 0.14f, decay: 6));
                        parts.Add(Noise(0.04f * k, 0.02f, 0.3f, 0.9f, attack: 0.001f, decay: 8, seed: 518 + k));
                    }
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.2f, 900, 2400, 0.3f, attack: 0.01f, decay: 2));
                    Bell(parts, 0.18f, 0.5f, 1976, 0.32f);
                    Bell(parts, 0.18f, 0.4f, 2960, 0.14f);
                    level = 0.65f;
                    break;
                case "great_heal":
                    // The heal's bells, more of them and wider, over a full warm chord.
                    parts.Add(Tone(Wave.Sine, 0, 0.9f, 262, 262, 0.28f, attack: 0.12f, decay: 1.2f));
                    parts.Add(Tone(Wave.Sine, 0, 0.9f, 392, 392, 0.22f, attack: 0.14f, decay: 1.2f, vibrato: 0.01f, vibratoRate: 5));
                    for (int k = 0; k < 5; k++) Bell(parts, 0.05f + 0.075f * k, 0.6f, new[] { 523f, 659, 784, 1047, 1319 }[k], 0.26f);
                    parts.Add(Noise(0, 0.6f, 0.15f, 0.9f, attack: 0.2f, decay: 2, seed: 522));
                    level = 0.7f;
                    break;
                case "resurrection":
                    // The ultimate: voices swelling from nothing, a light climbing through them, bells at the top.
                    foreach (float note in new[] { 262f, 392, 523, 659 })
                    {
                        parts.Add(Tone(Wave.Sine, 0, 1.15f, note, note, 0.22f, attack: 0.3f, decay: 1, vibrato: 0.012f, vibratoRate: 5.5f));
                        parts.Add(Tone(Wave.Saw, 0, 1.15f, note, note, 0.07f, attack: 0.35f, decay: 1, vibrato: 0.012f, vibratoRate: 5.5f));
                    }
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.5f, 400, 1568, 0.2f, attack: 0.1f, decay: 1.5f));
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.3f, 110, 55, 0.6f, attack: 0.02f, decay: 3));
                    for (int k = 0; k < 3; k++) Bell(parts, 0.5f + 0.1f * k, 0.6f, new[] { 1047f, 1568, 2093 }[k], 0.3f);
                    parts.Add(Noise(0.1f, 0.8f, 0.2f, 0.9f, attack: 0.3f, decay: 1.5f, seed: 523));
                    level = 0.85f;
                    break;
                case "heavens_grace":
                    // The ultimate: the sky opening. A deep strike, a wide chord of voices, and bells coming down like light.
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 110, 40, 1f, decay: 2.5f));
                    parts.Add(Noise(0, 0.5f, 0.5f, 0.45f, attack: 0.004f, decay: 2.5f, seed: 524));
                    foreach (float note in new[] { 294f, 440, 587, 880 })
                    {
                        parts.Add(Tone(Wave.Saw, 0.04f, 1.1f, note, note, 0.1f, attack: 0.08f, decay: 1, vibrato: 0.012f, vibratoRate: 6));
                        parts.Add(Tone(Wave.Sine, 0.04f, 1.1f, note, note, 0.2f, attack: 0.08f, decay: 1, vibrato: 0.012f, vibratoRate: 6));
                    }
                    for (int k = 0; k < 5; k++) Bell(parts, 0.2f + 0.11f * k, 0.6f, new[] { 2349f, 1760, 1480, 1175, 880 }[k], 0.3f);
                    parts.Add(Noise(0.1f, 0.9f, 0.22f, 0.92f, attack: 0.3f, decay: 1.5f, seed: 525));
                    level = 1f;
                    break;

                // ---------------- berserker (Docs/ClassW1/berserker.md): heavy, rough, iron and breath ----------------
                case "blood_slash":
                    // A wide heavy swing: a low whoosh, the blade's rasp, a wet bite at its end.
                    parts.Add(Noise(0, 0.22f, 0.7f, 0.8f, attack: 0.05f, decay: 2, seed: 530));
                    parts.Add(Tone(Wave.Saw, 0.02f, 0.18f, 420, 150, 0.3f, attack: 0.02f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.16f, 130, 55, 0.8f, decay: 3));
                    parts.Add(Noise(0.12f, 0.12f, 0.45f, 0.35f, decay: 4, seed: 531));
                    level = 0.8f;
                    break;
                case "berserk_cry":
                    // A roar from the chest: low rough voices beating against each other, breath over them, the floor under.
                    parts.Add(Tone(Wave.Saw, 0, 0.7f, 92, 118, 0.5f, attack: 0.03f, decay: 1.5f, vibrato: 0.05f, vibratoRate: 23));
                    parts.Add(Tone(Wave.Saw, 0, 0.7f, 97, 110, 0.4f, attack: 0.03f, decay: 1.5f, vibrato: 0.04f, vibratoRate: 17));
                    parts.Add(Tone(Wave.Square, 0, 0.6f, 46, 58, 0.35f, attack: 0.03f, decay: 1.5f));
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 70, 34, 0.7f, decay: 2));
                    parts.Add(Noise(0, 0.6f, 0.4f, 0.6f, attack: 0.04f, decay: 1.5f, seed: 532));
                    level = 0.95f;
                    break;
                case "leap_strike":
                    // Off the floor with a grunt of air, then the whole weight coming down.
                    parts.Add(Noise(0, 0.2f, 0.4f, 0.85f, attack: 0.06f, decay: 2, seed: 533));
                    parts.Add(Tone(Wave.Sine, 0, 0.2f, 140, 260, 0.25f, attack: 0.02f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.42f, 95, 30, 1f, decay: 3));
                    parts.Add(Noise(0.2f, 0.34f, 0.7f, 0.1f, decay: 3, seed: 534));
                    Crackle(parts, 0.26f, 0.3f, 7, 0.3f, 535);
                    level = 0.95f;
                    break;
                case "bloodthirst":
                    // Two beats of a heart and a breath drawn in through the teeth.
                    parts.Add(Tone(Wave.Sine, 0, 0.14f, 85, 48, 0.9f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.18f, 75, 42, 1f, decay: 3.5f));
                    parts.Add(Noise(0.05f, 0.4f, 0.3f, 0.9f, attack: 0.25f, decay: 1, seed: 536));
                    parts.Add(Tone(Wave.Saw, 0.1f, 0.34f, 150, 210, 0.14f, attack: 0.12f, decay: 2));
                    level = 0.7f;
                    break;
                case "berserk_whirl":
                    // The axe going round: four low whooshes one into the next, iron humming through them.
                    for (int k = 0; k < 4; k++)
                    {
                        parts.Add(Noise(k * 0.13f, 0.17f, 0.6f, 0.82f, attack: 0.06f, decay: 2, seed: 537 + k));
                        parts.Add(Tone(Wave.Saw, k * 0.13f, 0.15f, 190, 300, 0.16f, attack: 0.05f, decay: 2));
                    }
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, 60, 75, 0.4f, attack: 0.05f, decay: 1.5f));
                    level = 0.8f;
                    break;
                case "ignore_pain":
                    // Iron set: a dull clang with no ring to it, a short hard breath out.
                    parts.Add(Tone(Wave.Square, 0, 0.2f, 210, 190, 0.35f, decay: 4));
                    parts.Add(Tone(Wave.Triangle, 0, 0.3f, 318, 300, 0.3f, decay: 3.5f));
                    parts.Add(Tone(Wave.Sine, 0, 0.22f, 110, 60, 0.7f, decay: 3));
                    parts.Add(Noise(0.06f, 0.24f, 0.35f, 0.7f, attack: 0.03f, decay: 2.5f, seed: 541));
                    level = 0.75f;
                    break;
                case "crush":
                    // The chop coming down: a short rasp, a blow that cracks, stone falling after it.
                    parts.Add(Noise(0, 0.1f, 0.5f, 0.7f, attack: 0.03f, decay: 2, seed: 542));
                    parts.Add(Tone(Wave.Sine, 0.09f, 0.34f, 120, 34, 1f, decay: 3));
                    parts.Add(Tone(Wave.Square, 0.09f, 0.08f, 260, 90, 0.4f, decay: 4));
                    parts.Add(Noise(0.09f, 0.22f, 0.8f, 0.15f, decay: 3.5f, seed: 543));
                    Crackle(parts, 0.13f, 0.34f, 9, 0.4f, 544);
                    level = 0.95f;
                    break;
                case "frenzy":
                    // A passive's cue: a quick rising growl.
                    parts.Add(Tone(Wave.Saw, 0, 0.26f, 80, 150, 0.4f, attack: 0.03f, decay: 2, vibrato: 0.05f, vibratoRate: 26));
                    parts.Add(Noise(0, 0.22f, 0.25f, 0.6f, attack: 0.05f, decay: 2, seed: 545));
                    level = 0.55f;
                    break;
                case "chain_pull":
                    // The chain thrown, its links rattling out, the hook biting and iron dragged back over stone.
                    parts.Add(Noise(0, 0.12f, 0.4f, 0.75f, attack: 0.03f, decay: 2, seed: 546));
                    for (int k = 0; k < 9; k++)
                    {
                        float at = 0.02f + k * 0.045f;
                        parts.Add(Tone(Wave.Square, at, 0.035f, 1250 + 330 * (k % 3), 980 + 210 * (k % 2), 0.16f, decay: 5));
                        parts.Add(Noise(at, 0.03f, 0.2f, 0.05f, decay: 5, seed: 547 + k));
                    }
                    parts.Add(Tone(Wave.Triangle, 0.14f, 0.12f, 520, 330, 0.4f, decay: 4));
                    parts.Add(Noise(0.2f, 0.36f, 0.5f, 0.3f, attack: 0.05f, decay: 1.5f, seed: 556));
                    parts.Add(Tone(Wave.Saw, 0.2f, 0.36f, 70, 55, 0.3f, attack: 0.05f, decay: 1.5f, vibrato: 0.08f, vibratoRate: 31));
                    level = 0.8f;
                    break;
                case "last_stand":
                    // The foot stamped down and a low iron note held: not one step back.
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 90, 36, 1f, decay: 3));
                    parts.Add(Noise(0, 0.14f, 0.5f, 0.2f, decay: 4, seed: 557));
                    parts.Add(Tone(Wave.Saw, 0.05f, 0.6f, 73, 73, 0.3f, attack: 0.05f, decay: 1.2f, vibrato: 0.02f, vibratoRate: 9));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.6f, 110, 110, 0.35f, attack: 0.05f, decay: 1.2f));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.5f, 220, 219, 0.15f, attack: 0.05f, decay: 2));
                    level = 0.85f;
                    break;
                case "slaughter":
                    // A passive's cue: one short wet cut.
                    parts.Add(Noise(0, 0.1f, 0.6f, 0.6f, attack: 0.02f, decay: 3, seed: 558));
                    parts.Add(Tone(Wave.Saw, 0, 0.1f, 600, 220, 0.25f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.12f, 110, 60, 0.6f, decay: 4));
                    level = 0.6f;
                    break;
                case "blood_frenzy":
                    // The ultimate: a blow in the chest, then a roar that climbs and does not stop, a heart hammering under it.
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 100, 30, 1f, decay: 2.5f));
                    parts.Add(Noise(0, 0.3f, 0.6f, 0.2f, decay: 3, seed: 559));
                    parts.Add(Tone(Wave.Saw, 0.05f, 1.1f, 80, 150, 0.45f, attack: 0.08f, decay: 1, vibrato: 0.06f, vibratoRate: 24));
                    parts.Add(Tone(Wave.Saw, 0.05f, 1.1f, 86, 139, 0.35f, attack: 0.08f, decay: 1, vibrato: 0.05f, vibratoRate: 19));
                    parts.Add(Tone(Wave.Square, 0.05f, 1f, 40, 75, 0.3f, attack: 0.08f, decay: 1));
                    for (int k = 0; k < 5; k++) parts.Add(Tone(Wave.Sine, 0.3f + k * 0.17f, 0.12f, 82, 44, 0.6f, decay: 4));
                    parts.Add(Noise(0.05f, 1.1f, 0.35f, 0.7f, attack: 0.2f, decay: 1, seed: 560));
                    level = 1f;
                    break;
                case "ground_rift":
                    // The ultimate: the blade driven in, then the floor tearing open away from it, stone grinding and breaking.
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 85, 26, 1f, decay: 2.5f));
                    parts.Add(Noise(0, 0.25f, 0.8f, 0.12f, decay: 3.5f, seed: 561));
                    parts.Add(Tone(Wave.Square, 0, 0.08f, 300, 110, 0.35f, decay: 4));
                    parts.Add(Noise(0.1f, 1f, 0.55f, 0.25f, attack: 0.1f, decay: 1.2f, seed: 562));
                    parts.Add(Tone(Wave.Saw, 0.1f, 1f, 48, 36, 0.4f, attack: 0.1f, decay: 1.2f, vibrato: 0.1f, vibratoRate: 37));
                    Crackle(parts, 0.12f, 0.95f, 22, 0.45f, 563);
                    level = 1f;
                    break;

                // ---- Rogue (Docs/ClassW2/rogue.md): a knife's short hiss and tick, breath and smoke under it. Quiet where
                // the knight rings: nothing here is a bell except the one small note of a blade's edge. ----
                case "vital_stab":
                    // One thrust: a short tight hiss, the point going in with a tick, a small high edge of steel.
                    parts.Add(Noise(0, 0.06f, 0.5f, 0.8f, attack: 0.02f, decay: 3, seed: 900));
                    parts.Add(Tone(Wave.Saw, 0, 0.06f, 700, 1500, 0.15f, attack: 0.02f, decay: 3));
                    parts.Add(Noise(0.06f, 0.04f, 0.7f, 0.45f, decay: 7, seed: 901));
                    parts.Add(Tone(Wave.Sine, 0.06f, 0.1f, 190, 90, 0.6f, decay: 5));
                    Bell(parts, 0.06f, 0.22f, 2100, 0.18f);
                    level = 0.75f;
                    break;
                case "stealth":
                    // Going out: a breath drawn in and hushed, the air closing over, a low note sinking away.
                    parts.Add(Noise(0, 0.5f, 0.45f, 0.3f, attack: 0.12f, decay: 2.5f, seed: 902));
                    parts.Add(Noise(0.05f, 0.3f, 0.2f, 0.85f, attack: 0.1f, decay: 3, seed: 903));
                    parts.Add(Tone(Wave.Sine, 0, 0.55f, 330, 110, 0.35f, attack: 0.05f, decay: 2.5f));
                    parts.Add(Tone(Wave.Triangle, 0.1f, 0.4f, 660, 240, 0.12f, attack: 0.08f, decay: 3));
                    level = 0.5f;
                    break;
                case "poison_coat":
                    // The blade drawn through the vial: a thin scrape of steel, then three wet drops, each lower.
                    parts.Add(Noise(0, 0.2f, 0.3f, 0.9f, attack: 0.08f, decay: 2, seed: 904));
                    parts.Add(Tone(Wave.Saw, 0, 0.2f, 1800, 2600, 0.08f, attack: 0.08f, decay: 2));
                    for (int k = 0; k < 3; k++)
                    {
                        parts.Add(Tone(Wave.Sine, 0.24f + k * 0.11f, 0.07f, 520 - 90 * k, 1050 - 150 * k, 0.45f, decay: 4));
                        parts.Add(Noise(0.24f + k * 0.11f, 0.02f, 0.25f, 0.5f, decay: 6, seed: 905 + k));
                    }
                    parts.Add(Tone(Wave.Sine, 0.22f, 0.4f, 140, 120, 0.2f, attack: 0.1f, decay: 2, vibrato: 0.05f, vibratoRate: 9));
                    level = 0.6f;
                    break;
                case "shadow_step":
                    // Gone and there: the air sucked in where the body was, a gap, and a soft thump as it comes out.
                    parts.Add(Noise(0, 0.12f, 0.5f, 0.4f, attack: 0.1f, decay: 0.5f, seed: 908));
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 220, 880, 0.3f, attack: 0.08f, decay: 1));
                    parts.Add(Tone(Wave.Sine, 0.16f, 0.14f, 170, 60, 0.7f, decay: 4));
                    parts.Add(Noise(0.16f, 0.14f, 0.5f, 0.6f, decay: 4, seed: 909));
                    Bell(parts, 0.2f, 0.2f, 1700, 0.14f);
                    level = 0.7f;
                    break;
                case "smoke_bomb":
                    // A clay shell cracks at the feet, a dull pop, and smoke pours out in a long soft hiss.
                    parts.Add(Noise(0, 0.03f, 0.8f, 0.7f, decay: 7, seed: 910));
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.16f, 130, 48, 0.9f, decay: 4));
                    parts.Add(Noise(0.04f, 1.1f, 0.5f, 0.4f, attack: 0.06f, decay: 1.6f, seed: 911));
                    parts.Add(Noise(0.04f, 0.5f, 0.2f, 0.9f, attack: 0.04f, decay: 3, seed: 912));
                    level = 0.75f;
                    break;
                case "fan_of_knives":
                    // Five knives off the hand one after another: five thin whistles climbing, each with its own tick of steel.
                    for (int k = 0; k < 5; k++)
                    {
                        float at = k * 0.035f;
                        parts.Add(Noise(at, 0.07f, 0.35f, 0.9f, attack: 0.01f, decay: 3, seed: 913 + k));
                        parts.Add(Tone(Wave.Sine, at, 0.09f, 1500 + 160 * k, 2300 + 200 * k, 0.14f, attack: 0.01f, decay: 3));
                    }
                    parts.Add(Noise(0, 0.2f, 0.3f, 0.5f, attack: 0.06f, decay: 2, seed: 918));
                    level = 0.65f;
                    break;
                case "rend":
                    // Torn, not cut: a rough ripping rasp, a second pull across it, and something wet falling after.
                    parts.Add(Noise(0, 0.16f, 0.7f, 0.55f, attack: 0.03f, decay: 2, seed: 919));
                    parts.Add(Tone(Wave.Saw, 0, 0.16f, 260, 120, 0.3f, attack: 0.02f, decay: 2, vibrato: 0.3f, vibratoRate: 46));
                    parts.Add(Noise(0.09f, 0.14f, 0.55f, 0.7f, attack: 0.03f, decay: 2.5f, seed: 920));
                    Crackle(parts, 0.02f, 0.22f, 9, 0.4f, 921);
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.1f, 300, 140, 0.4f, decay: 4));
                    parts.Add(Noise(0.2f, 0.12f, 0.35f, 0.3f, decay: 4, seed: 922));
                    level = 0.8f;
                    break;
                case "shadow_clone":
                    // The shadow stands up: a low hollow note split into two a little apart, beating, and a hush of smoke.
                    parts.Add(Tone(Wave.Triangle, 0, 0.6f, 147, 147, 0.4f, attack: 0.06f, decay: 2));
                    parts.Add(Tone(Wave.Triangle, 0.12f, 0.5f, 147, 156, 0.4f, attack: 0.06f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.4f, 440, 468, 0.15f, attack: 0.05f, decay: 2.5f));
                    parts.Add(Noise(0, 0.4f, 0.35f, 0.35f, attack: 0.1f, decay: 2.5f, seed: 923));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.12f, 300, 600, 0.2f, attack: 0.03f, decay: 3));
                    level = 0.6f;
                    break;
                case "assassinate":
                    // Out of hiding: a held breath let go, one hard hiss, the blow deep and final, and a long thin edge ringing off.
                    parts.Add(Noise(0, 0.08f, 0.3f, 0.3f, attack: 0.06f, decay: 1, seed: 924));
                    parts.Add(Noise(0.07f, 0.07f, 0.75f, 0.85f, attack: 0.02f, decay: 3, seed: 925));
                    parts.Add(Tone(Wave.Saw, 0.07f, 0.07f, 500, 1900, 0.2f, attack: 0.02f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.14f, 0.34f, 140, 38, 1, decay: 3.5f));
                    parts.Add(Noise(0.14f, 0.1f, 0.8f, 0.4f, decay: 5, seed: 926));
                    Bell(parts, 0.14f, 0.5f, 1560, 0.25f);
                    Bell(parts, 0.16f, 0.45f, 2340, 0.12f);
                    level = 0.95f;
                    break;
                case "evasion_mastery":
                    // A slip aside: one quick soft swish of cloth, nothing else.
                    parts.Add(Noise(0, 0.14f, 0.4f, 0.65f, attack: 0.05f, decay: 2.5f, seed: 927));
                    parts.Add(Tone(Wave.Sine, 0, 0.12f, 500, 900, 0.12f, attack: 0.04f, decay: 2.5f));
                    level = 0.4f;
                    break;
                case "death_mark":
                    // The mark set: a dry click, then two low notes a half step apart, the second lower: a sentence passed.
                    parts.Add(Noise(0, 0.025f, 0.6f, 0.8f, decay: 7, seed: 928));
                    parts.Add(Tone(Wave.Square, 0, 0.03f, 1200, 800, 0.2f, decay: 6));
                    parts.Add(Tone(Wave.Triangle, 0.08f, 0.3f, 233, 233, 0.5f, attack: 0.02f, decay: 2.5f));
                    parts.Add(Tone(Wave.Triangle, 0.3f, 0.6f, 220, 220, 0.55f, attack: 0.02f, decay: 2, vibrato: 0.02f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.6f, 110, 110, 0.4f, attack: 0.02f, decay: 2));
                    parts.Add(Noise(0.3f, 0.5f, 0.2f, 0.25f, attack: 0.1f, decay: 2, seed: 929));
                    level = 0.65f;
                    break;
                case "shadow_execution":
                    // The light goes out: a deep drop and a rush of dark air, then six cuts, quick and quickening, and one last edge ringing.
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 160, 34, 0.9f, attack: 0.02f, decay: 2));
                    parts.Add(Noise(0, 0.5f, 0.5f, 0.22f, attack: 0.15f, decay: 2, seed: 930));
                    for (int k = 0; k < 6; k++)
                    {
                        float at = 0.3f + 0.6f * (1 - (float)Math.Pow(1 - k / 6f, 1.6f));
                        parts.Add(Noise(at, 0.07f, 0.6f, 0.85f, attack: 0.015f, decay: 3, seed: 931 + k));
                        parts.Add(Tone(Wave.Saw, at, 0.06f, 700 + 120 * k, 1700 + 200 * k, 0.16f, attack: 0.015f, decay: 3));
                        parts.Add(Tone(Wave.Sine, at + 0.04f, 0.08f, 180, 80, 0.4f, decay: 5));
                    }
                    Bell(parts, 0.92f, 0.6f, 1760, 0.3f);
                    parts.Add(Tone(Wave.Sine, 0.92f, 0.5f, 110, 55, 0.5f, decay: 3));
                    level = 1f;
                    break;
                case "smoke_storm":
                    // A great burst and the smoke turning: a deep thump, a long rolling roar of air that swells and falls,
                    // and knives flicking inside it.
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 120, 36, 1, decay: 3));
                    parts.Add(Noise(0, 0.05f, 0.8f, 0.6f, decay: 6, seed: 937));
                    parts.Add(Noise(0.04f, 1.5f, 0.6f, 0.3f, attack: 0.25f, decay: 1.4f, seed: 938));
                    parts.Add(Noise(0.04f, 1.2f, 0.25f, 0.8f, attack: 0.3f, decay: 2, seed: 939));
                    parts.Add(Tone(Wave.Saw, 0.04f, 1.4f, 62, 50, 0.3f, attack: 0.2f, decay: 1.5f, vibrato: 0.2f, vibratoRate: 5));
                    for (int k = 0; k < 5; k++)
                    {
                        float at = 0.3f + k * 0.21f;
                        parts.Add(Noise(at, 0.05f, 0.4f, 0.9f, attack: 0.01f, decay: 4, seed: 940 + k));
                        parts.Add(Tone(Wave.Sine, at, 0.07f, 1900 - 130 * k, 2600 - 100 * k, 0.12f, decay: 4));
                    }
                    level = 1f;
                    break;
                // ---- Samurai (Docs/ClassW2/samurai.md): a clean blade. The draw is a quick hiss and a thin high ring
                // of steel that hangs on after it, the sheath a wooden click, and the quiet skills are quiet. ----
                case "iaido":
                    // One draw: the hiss of the blade leaving the sheath, the ring of it, and nothing after.
                    parts.Add(Noise(0, 0.09f, 0.6f, 0.8f, attack: 0.004f, decay: 5, seed: 950));
                    parts.Add(Tone(Wave.Saw, 0, 0.07f, 900, 2600, 0.14f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.5f, 2480, 2440, 0.3f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.4f, 3725, 3700, 0.12f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0, 0.1f, 180, 90, 0.3f, decay: 5));
                    level = 0.7f;
                    break;
                case "sheathe":
                    // The blade slid home: steel whispering down the sheath, the guard clicking against its mouth, then a breath held.
                    parts.Add(Noise(0, 0.18f, 0.3f, 0.6f, attack: 0.03f, decay: 1.2f, seed: 951));
                    parts.Add(Tone(Wave.Sine, 0, 0.18f, 2300, 1500, 0.1f, attack: 0.02f, decay: 1.5f));
                    parts.Add(Noise(0.18f, 0.03f, 0.9f, 0.5f, decay: 9, seed: 952));
                    parts.Add(Tone(Wave.Square, 0.18f, 0.03f, 520, 300, 0.4f, decay: 8));
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.08f, 190, 120, 0.5f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.35f, 196, 196, 0.16f, attack: 0.08f, decay: 2));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.35f, 294, 294, 0.1f, attack: 0.08f, decay: 2));
                    level = 0.65f;
                    break;
                case "waning_moon":
                    // Three wide cuts one after another, each a lower sweep of air than the last, a ring on the third.
                    for (int k = 0; k < 3; k++)
                    {
                        parts.Add(Noise(k * 0.09f, 0.13f, 0.55f, 0.55f - 0.1f * k, attack: 0.03f, decay: 3, seed: 953 + k));
                        parts.Add(Tone(Wave.Triangle, k * 0.09f, 0.13f, 620 - 90 * k, 260 - 30 * k, 0.22f, attack: 0.02f, decay: 3));
                    }
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.4f, 2060, 2030, 0.2f, decay: 4));
                    level = 0.72f;
                    break;
                case "retreat_slash":
                    // The cut and the step back in one: a short bite of steel, then the feet sliding away over the floor.
                    parts.Add(Noise(0, 0.07f, 0.65f, 0.75f, decay: 5, seed: 956));
                    parts.Add(Tone(Wave.Sine, 0.01f, 0.3f, 2250, 2200, 0.24f, decay: 5));
                    parts.Add(Tone(Wave.Triangle, 0, 0.1f, 500, 220, 0.25f, decay: 4));
                    parts.Add(Noise(0.06f, 0.26f, 0.35f, 0.25f, attack: 0.04f, decay: 2, seed: 957));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.07f, 120, 70, 0.45f, decay: 6));
                    level = 0.7f;
                    break;
                case "foresight":
                    // An inch of steel shown and the breath stopped: a small bright tick and one thin note held high.
                    parts.Add(Noise(0, 0.02f, 0.5f, 0.85f, decay: 9, seed: 958));
                    parts.Add(Tone(Wave.Sine, 0, 0.08f, 1800, 1800, 0.3f, decay: 6));
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.5f, 3140, 3140, 0.2f, attack: 0.02f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.03f, 0.5f, 3152, 3152, 0.12f, attack: 0.02f, decay: 2.5f));
                    level = 0.6f;
                    break;
                case "gale_slash":
                    // Through and past: a gust that rises and tears by, the blade singing inside it, the air closing behind.
                    parts.Add(Noise(0, 0.34f, 0.6f, 0.45f, attack: 0.08f, decay: 2, seed: 959));
                    parts.Add(Noise(0.04f, 0.2f, 0.4f, 0.85f, attack: 0.05f, decay: 3, seed: 960));
                    parts.Add(Tone(Wave.Triangle, 0, 0.3f, 300, 760, 0.2f, attack: 0.06f, decay: 2, vibrato: 0.03f, vibratoRate: 14));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.4f, 2350, 2280, 0.22f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.14f, 150, 70, 0.4f, decay: 5));
                    level = 0.75f;
                    break;
                case "blossom_cut":
                    // One turn all the way round: the air swept in a circle, then petals coming down, soft and many.
                    parts.Add(Noise(0, 0.24f, 0.55f, 0.5f, attack: 0.07f, decay: 2.5f, seed: 961));
                    parts.Add(Tone(Wave.Triangle, 0, 0.24f, 380, 520, 0.2f, attack: 0.06f, decay: 2.5f, vibrato: 0.05f, vibratoRate: 8));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.4f, 1975, 1960, 0.2f, decay: 4));
                    for (int k = 0; k < 5; k++) parts.Add(Tone(Wave.Sine, 0.2f + k * 0.07f, 0.16f, 1320 + (k * 5 % 4) * 220, 1300 + (k * 5 % 4) * 220, 0.1f, decay: 5));
                    parts.Add(Noise(0.2f, 0.5f, 0.18f, 0.9f, attack: 0.1f, decay: 1.5f, seed: 962));
                    level = 0.72f;
                    break;
                case "still_water":
                    // A single drop into still water, and its rings going out: no steel in it at all.
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.09f, 520, 1250, 0.5f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.7f, 660, 656, 0.22f, attack: 0.02f, decay: 2.5f));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.7f, 990, 986, 0.1f, attack: 0.02f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.36f, 0.06f, 700, 1100, 0.16f, decay: 6));
                    parts.Add(Noise(0.12f, 0.6f, 0.08f, 0.2f, attack: 0.1f, decay: 1.5f, seed: 963));
                    level = 0.6f;
                    break;
                case "flying_swallow":
                    // A cut thrown off the blade: a flick, and a thin whistle going away that climbs as it goes.
                    parts.Add(Noise(0, 0.06f, 0.6f, 0.8f, decay: 5, seed: 964));
                    parts.Add(Tone(Wave.Sine, 0.02f, 0.3f, 1500, 2700, 0.24f, attack: 0.02f, decay: 2.5f, vibrato: 0.02f, vibratoRate: 22));
                    parts.Add(Noise(0.04f, 0.28f, 0.25f, 0.7f, attack: 0.04f, decay: 2.5f, seed: 965));
                    parts.Add(Tone(Wave.Triangle, 0, 0.08f, 420, 240, 0.25f, decay: 5));
                    level = 0.68f;
                    break;
                case "triple_draw":
                    // Three draws on one breath: three hisses and three rings a step apart, the last the highest and the longest.
                    for (int k = 0; k < 3; k++)
                    {
                        float at = k * 0.1f;
                        parts.Add(Noise(at, 0.07f, 0.6f, 0.8f, attack: 0.004f, decay: 5, seed: 966 + k));
                        parts.Add(Tone(Wave.Saw, at, 0.05f, 900, 2400, 0.12f, decay: 4));
                        parts.Add(Tone(Wave.Sine, at + 0.02f, k == 2 ? 0.55f : 0.2f, 2200 + 280 * k, 2180 + 280 * k, 0.26f, decay: k == 2 ? 3.5f : 5));
                    }
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.12f, 170, 80, 0.4f, decay: 5));
                    level = 0.75f;
                    break;
                case "no_mind":
                    // Everything let go: a long breath out and one low still note under a far thin one, hardly there.
                    parts.Add(Noise(0, 0.7f, 0.2f, 0.3f, attack: 0.25f, decay: 1.2f, seed: 969));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.85f, 147, 147, 0.4f, attack: 0.2f, decay: 1.2f));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.85f, 220.5f, 220, 0.2f, attack: 0.25f, decay: 1.2f));
                    parts.Add(Tone(Wave.Sine, 0.36f, 0.5f, 1760, 1760, 0.07f, attack: 0.05f, decay: 2.5f));
                    level = 0.6f;
                    break;
                case "issen":
                    // The ultimate. The draw, cut short; nothing for half a second; then the cut opens all at once:
                    // a great bright ring of steel over a blow that falls away, and the air tearing after it.
                    parts.Add(Noise(0.06f, 0.07f, 0.7f, 0.85f, attack: 0.004f, decay: 6, seed: 970));
                    parts.Add(Tone(Wave.Saw, 0.06f, 0.05f, 1200, 3200, 0.16f, decay: 5));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.4f, 3520, 3520, 0.05f, attack: 0.02f, decay: 1));
                    parts.Add(Tone(Wave.Sine, 0.55f, 0.9f, 2637, 2600, 0.4f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.55f, 0.9f, 2652, 2611, 0.25f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.55f, 0.6f, 3951, 3900, 0.14f, decay: 4));
                    parts.Add(Tone(Wave.Sine, 0.55f, 0.45f, 110, 32, 1f, decay: 2.5f));
                    parts.Add(Noise(0.55f, 0.3f, 0.8f, 0.6f, decay: 3, seed: 971));
                    parts.Add(Noise(0.6f, 0.7f, 0.3f, 0.85f, attack: 0.05f, decay: 1.5f, seed: 972));
                    Crackle(parts, 0.57f, 0.2f, 7, 0.4f, 973);
                    level = 1f;
                    break;
                case "senbonzakura":
                    // The ultimate. A breath drawn, then the storm of petals: a long rushing whisper that swells and
                    // turns, small blades ringing in it everywhere, each on a different note.
                    parts.Add(Tone(Wave.Sine, 0, 0.5f, 120, 40, 0.8f, decay: 2.5f));
                    parts.Add(Noise(0.1f, 1.3f, 0.5f, 0.85f, attack: 0.25f, decay: 0.8f, seed: 974));
                    parts.Add(Noise(0.1f, 1.3f, 0.35f, 0.3f, attack: 0.3f, decay: 0.8f, seed: 975));
                    parts.Add(Tone(Wave.Triangle, 0.1f, 1.3f, 330, 440, 0.16f, attack: 0.3f, decay: 0.8f, vibrato: 0.06f, vibratoRate: 5));
                    for (int k = 0; k < 9; k++)
                    {
                        float at = 0.16f + k * 0.13f + (k * 7 % 3) * 0.02f, pitch = 1760 + (k * 5 % 7) * 196;
                        parts.Add(Noise(at, 0.04f, 0.35f, 0.8f, decay: 6, seed: 976 + k));
                        parts.Add(Tone(Wave.Sine, at, 0.28f, pitch, pitch - 20, 0.16f, decay: 5));
                    }
                    level = 1f;
                    break;
                // ---- Necromancer (Docs/ClassW2/necromancer.md): a hollow breath and a low wavering moan for the souls,
                // dry knocks pitched like sticks for the bones, and nothing bright but the small cold ring of a soul let go ----
                case "soul_bolt":
                    // A soul let fly: a quick hollow whoosh, a thin wail falling away behind it.
                    parts.Add(Noise(0, 0.16f, 0.4f, 0.6f, attack: 0.02f, decay: 3, seed: 1000));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 620, 300, 0.5f, attack: 0.01f, decay: 3, vibrato: 0.05f, vibratoRate: 22));
                    parts.Add(Tone(Wave.Triangle, 0.02f, 0.2f, 310, 180, 0.25f, decay: 4));
                    level = 0.65f;
                    break;
                case "soul_drink":
                    // Souls drawn in and swallowed: a breath sucked inward, a moan climbing, one soft gulp at the end.
                    parts.Add(Noise(0, 0.6f, 0.35f, 0.8f, attack: 0.45f, decay: 1, seed: 1001));
                    parts.Add(Tone(Wave.Sine, 0.05f, 0.6f, 150, 330, 0.45f, attack: 0.3f, decay: 1.5f, vibrato: 0.04f, vibratoRate: 9));
                    parts.Add(Tone(Wave.Sine, 0.62f, 0.14f, 240, 110, 0.6f, decay: 5));
                    Bell(parts, 0.66f, 0.4f, 880, 0.15f);
                    level = 0.6f;
                    break;
                case "raise_skeleton":
                    // The ground breaking and bones knocking together as they stand: a low crumble, four dry knocks rising.
                    parts.Add(Noise(0, 0.3f, 0.5f, 0.9f, attack: 0.03f, decay: 2, seed: 1002));
                    parts.Add(Tone(Wave.Sine, 0, 0.25f, 90, 60, 0.6f, attack: 0.02f, decay: 3));
                    for (int k = 0; k < 4; k++)
                    {
                        parts.Add(Tone(Wave.Triangle, 0.14f + k * 0.07f, 0.05f, 520 + 130 * k, 430 + 110 * k, 0.5f, attack: 0.001f, decay: 8));
                        parts.Add(Noise(0.14f + k * 0.07f, 0.02f, 0.3f, 0.2f, decay: 8, seed: 1010 + k));
                    }
                    level = 0.7f;
                    break;
                case "bone_prison":
                    // Ribs driven up out of the floor round the foe and shut: a scrape upward, three hard knocks close together.
                    parts.Add(Noise(0, 0.14f, 0.5f, 0.35f, attack: 0.08f, decay: 2, seed: 1003));
                    parts.Add(Tone(Wave.Saw, 0, 0.14f, 140, 320, 0.25f, attack: 0.05f, decay: 2));
                    for (int k = 0; k < 3; k++)
                    {
                        parts.Add(Tone(Wave.Square, 0.14f + k * 0.045f, 0.06f, 380 - 60 * k, 300 - 50 * k, 0.4f, attack: 0.001f, decay: 7));
                        parts.Add(Noise(0.14f + k * 0.045f, 0.03f, 0.45f, 0.3f, decay: 7, seed: 1014 + k));
                    }
                    parts.Add(Tone(Wave.Sine, 0.23f, 0.2f, 120, 70, 0.6f, decay: 4));
                    level = 0.75f;
                    break;
                case "curse":
                    // A curse spoken: two low notes a tritone apart, wavering sourly, under a whisper.
                    parts.Add(Tone(Wave.Saw, 0, 0.55f, 147, 139, 0.3f, attack: 0.06f, decay: 2, vibrato: 0.03f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Triangle, 0.08f, 0.5f, 208, 196, 0.4f, attack: 0.06f, decay: 2, vibrato: 0.05f, vibratoRate: 7));
                    parts.Add(Noise(0.02f, 0.4f, 0.25f, 0.3f, attack: 0.1f, decay: 2, seed: 1004));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.35f, 416, 370, 0.15f, attack: 0.05f, decay: 3, vibrato: 0.06f, vibratoRate: 11));
                    level = 0.6f;
                    break;
                case "corpse_explosion":
                    // A wet burst and a deep thump, then the bones it threw clattering down.
                    parts.Add(Noise(0, 0.22f, 0.9f, 0.7f, decay: 4, seed: 1005));
                    parts.Add(Tone(Wave.Sine, 0, 0.3f, 130, 42, 1, decay: 4));
                    parts.Add(Noise(0, 0.06f, 0.6f, 0.2f, decay: 6, seed: 1018));
                    for (int k = 0; k < 4; k++)
                        parts.Add(Tone(Wave.Triangle, 0.2f + k * 0.065f + (k & 1) * 0.02f, 0.04f, 900 - 110 * k, 760 - 100 * k, 0.3f - 0.05f * k, attack: 0.001f, decay: 8));
                    level = 0.95f;
                    break;
                case "bone_armor":
                    // Bones called round the body and locked: quick knocks one after another, a hollow note under them.
                    for (int k = 0; k < 5; k++)
                        parts.Add(Tone(Wave.Triangle, k * 0.055f, 0.05f, 700 + (k % 3) * 140, 600 + (k % 3) * 120, 0.45f, attack: 0.001f, decay: 8));
                    parts.Add(Noise(0, 0.3f, 0.2f, 0.4f, attack: 0.05f, decay: 2, seed: 1006));
                    parts.Add(Tone(Wave.Sine, 0.26f, 0.4f, 165, 165, 0.5f, attack: 0.02f, decay: 3));
                    parts.Add(Tone(Wave.Square, 0.26f, 0.12f, 330, 330, 0.12f, decay: 6));
                    level = 0.6f;
                    break;
                case "life_drain":
                    // Life pulled down a line: a steady sour hum, a pulse beating in it, the pitch climbing as it fills.
                    parts.Add(Tone(Wave.Saw, 0, 0.7f, 110, 165, 0.25f, attack: 0.08f, decay: 1.5f, vibrato: 0.02f, vibratoRate: 14));
                    parts.Add(Tone(Wave.Sine, 0, 0.7f, 220, 330, 0.4f, attack: 0.08f, decay: 1.5f));
                    for (int k = 0; k < 4; k++) parts.Add(Tone(Wave.Sine, 0.1f + k * 0.14f, 0.1f, 95, 60, 0.6f, attack: 0.01f, decay: 5));
                    parts.Add(Noise(0, 0.6f, 0.2f, 0.7f, attack: 0.2f, decay: 1.5f, seed: 1007));
                    level = 0.6f;
                    break;
                case "skeleton_mage":
                    // Bones stacking up one on another, then the staff's light waking: knocks rising, a cold ring held.
                    for (int k = 0; k < 5; k++)
                        parts.Add(Tone(Wave.Triangle, 0.05f + k * 0.09f, 0.05f, 440 + 90 * k, 380 + 80 * k, 0.4f, attack: 0.001f, decay: 8));
                    parts.Add(Noise(0, 0.5f, 0.2f, 0.85f, attack: 0.1f, decay: 2, seed: 1008));
                    Bell(parts, 0.55f, 0.6f, 740, 0.4f);
                    parts.Add(Tone(Wave.Sine, 0.55f, 0.5f, 370, 392, 0.3f, attack: 0.05f, decay: 2, vibrato: 0.03f, vibratoRate: 8));
                    level = 0.6f;
                    break;
                case "plague":
                    // Sickness let out over the ground: a long low hiss, wet bubbles breaking in it, a drone sinking.
                    parts.Add(Noise(0, 1.0f, 0.4f, 0.55f, attack: 0.15f, decay: 1.5f, seed: 1009));
                    parts.Add(Tone(Wave.Saw, 0, 0.9f, 98, 82, 0.25f, attack: 0.1f, decay: 1.5f, vibrato: 0.04f, vibratoRate: 5));
                    for (int k = 0; k < 5; k++)
                        parts.Add(Tone(Wave.Sine, 0.12f + k * 0.15f + (k & 1) * 0.04f, 0.07f, 260 + 70 * ((k * 3) % 4), 420 + 90 * ((k * 3) % 4), 0.35f, attack: 0.01f, decay: 6));
                    level = 0.6f;
                    break;
                case "lord_of_dead":
                    // A crown of bone taken up: a deep slow chord in fifths, hollow, and a far knell.
                    parts.Add(Tone(Wave.Triangle, 0, 0.9f, 73, 73, 0.6f, attack: 0.1f, decay: 1.2f));
                    parts.Add(Tone(Wave.Saw, 0.08f, 0.8f, 110, 110, 0.2f, attack: 0.12f, decay: 1.5f, vibrato: 0.02f, vibratoRate: 5));
                    parts.Add(Tone(Wave.Sine, 0.16f, 0.7f, 147, 147, 0.4f, attack: 0.1f, decay: 1.5f));
                    Bell(parts, 0.3f, 0.7f, 294, 0.45f);
                    parts.Add(Noise(0, 0.5f, 0.2f, 0.9f, attack: 0.2f, decay: 2, seed: 1019));
                    level = 0.7f;
                    break;
                case "army_of_dead":
                    // The whole floor giving up its dead: a long rumble, many bones rattling over each other, a moan of many.
                    parts.Add(Noise(0, 1.1f, 0.6f, 0.92f, attack: 0.2f, decay: 1.2f, seed: 1020));
                    parts.Add(Tone(Wave.Sine, 0, 1.1f, 58, 48, 0.7f, attack: 0.15f, decay: 1.2f));
                    for (int k = 0; k < 10; k++)
                        parts.Add(Tone(Wave.Triangle, 0.2f + k * 0.075f + ((k * 7) % 3) * 0.015f, 0.04f, 480 + 95 * ((k * 5) % 7), 400 + 85 * ((k * 5) % 7), 0.3f, attack: 0.001f, decay: 8));
                    parts.Add(Tone(Wave.Saw, 0.3f, 0.8f, 131, 175, 0.15f, attack: 0.2f, decay: 1.5f, vibrato: 0.05f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Saw, 0.36f, 0.75f, 139, 165, 0.12f, attack: 0.2f, decay: 1.5f, vibrato: 0.04f, vibratoRate: 7.5f));
                    level = 0.9f;
                    break;
                case "soul_harvest":
                    // The scythe swung round twice and the souls it cuts loose crying out: two long sweeps of air, wails rising.
                    for (int k = 0; k < 2; k++)
                    {
                        parts.Add(Noise(k * 0.4f, 0.34f, 0.6f, 0.5f, attack: 0.16f, decay: 3, seed: 1021 + k));
                        parts.Add(Tone(Wave.Sine, k * 0.4f, 0.34f, 900 - 100 * k, 380, 0.15f, attack: 0.12f, decay: 3));
                    }
                    for (int k = 0; k < 3; k++)
                        parts.Add(Tone(Wave.Sine, 0.5f + k * 0.2f, 0.5f, 330 + 60 * k, 520 + 90 * k, 0.3f, attack: 0.1f, decay: 2, vibrato: 0.06f, vibratoRate: 10 + 2 * k));
                    parts.Add(Tone(Wave.Triangle, 0, 1.2f, 82, 82, 0.4f, attack: 0.1f, decay: 1.2f));
                    level = 0.85f;
                    break;
                // ---- Druid (Docs/ClassW2/druid.md): leaves, wood and beasts. Each skill its own sound: what grows
                // rustles and creaks, what claws swishes, and each form has its voice (a howl, a growl, a creak, a roar). ----
                case "thorn_vine":
                {
                    // A vine whips out of the floor: a quick rising rustle, a snap, small thorny ticks after.
                    parts.Add(Noise(0, 0.16f, 0.4f, 0.4f, attack: 0.03f, decay: 4, seed: 1100));
                    parts.Add(Tone(Wave.Triangle, 0.02f, 0.12f, 240, 520, 0.22f, attack: 0.01f, decay: 5));
                    parts.Add(Noise(0.12f, 0.04f, 0.5f, 0.15f, decay: 8, seed: 1101));
                    parts.Add(Tone(Wave.Square, 0.17f, 0.03f, 900, 700, 0.07f, decay: 9));
                    parts.Add(Tone(Wave.Square, 0.23f, 0.03f, 1050, 800, 0.05f, decay: 9));
                    level = 0.65f;
                    break;
                }
                case "wolf_form":
                {
                    // Leaves whirl in, then the wolf's voice: a howl that climbs, holds and falls away.
                    parts.Add(Noise(0, 0.28f, 0.32f, 0.5f, attack: 0.1f, decay: 3, seed: 1110));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.22f, 330, 610, 0.34f, attack: 0.06f, decay: 0.4f, vibrato: 0.012f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Sine, 0.42f, 0.5f, 610, 430, 0.34f, attack: 0.002f, decay: 2.2f, vibrato: 0.02f, vibratoRate: 6));
                    parts.Add(Tone(Wave.Triangle, 0.2f, 0.7f, 660, 860, 0.07f, attack: 0.08f, decay: 2.5f, vibrato: 0.02f, vibratoRate: 6));
                    parts.Add(Noise(0.2f, 0.6f, 0.08f, 0.6f, attack: 0.1f, decay: 2, seed: 1111));
                    level = 0.7f;
                    break;
                }
                case "bear_form":
                {
                    // The bear lands heavy and growls: a thud, then a low rough voice with a rattle in it.
                    parts.Add(Noise(0, 0.2f, 0.3f, 0.5f, attack: 0.08f, decay: 3, seed: 1120));
                    parts.Add(Tone(Wave.Sine, 0.18f, 0.2f, 110, 48, 0.55f, decay: 4));
                    parts.Add(Noise(0.18f, 0.12f, 0.4f, 0.8f, decay: 5, seed: 1121));
                    parts.Add(Tone(Wave.Saw, 0.26f, 0.6f, 92, 64, 0.3f, attack: 0.08f, decay: 1.6f, vibrato: 0.09f, vibratoRate: 27));
                    parts.Add(Tone(Wave.Pulse, 0.26f, 0.55f, 138, 96, 0.1f, attack: 0.1f, decay: 2, vibrato: 0.08f, vibratoRate: 23));
                    parts.Add(Noise(0.26f, 0.55f, 0.16f, 0.75f, attack: 0.1f, decay: 2, seed: 1122));
                    level = 0.75f;
                    break;
                }
                case "regrowth_rain":
                {
                    // A soft rain over the pack: a long hush of drops and three gentle rising notes of healing.
                    parts.Add(Noise(0, 1.0f, 0.22f, 0.3f, attack: 0.15f, decay: 1.5f, seed: 1130));
                    for (int i = 0; i < 7; i++)
                        parts.Add(Tone(Wave.Sine, 0.08f + 0.11f * i, 0.05f, 1500 + 230 * ((i * 5) % 7), 1100, 0.06f, decay: 8));
                    parts.Add(Tone(Wave.Sine, 0.1f, 0.4f, 392, 392, 0.14f, attack: 0.04f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.3f, 0.4f, 494, 494, 0.14f, attack: 0.04f, decay: 3));
                    parts.Add(Tone(Wave.Sine, 0.5f, 0.55f, 587, 587, 0.15f, attack: 0.04f, decay: 2.5f));
                    level = 0.65f;
                    break;
                }
                case "claw":
                {
                    // Three claws through the air, one after another, and a small snarl under them.
                    for (int i = 0; i < 3; i++)
                    {
                        parts.Add(Noise(0.045f * i, 0.07f, 0.45f, 0.25f, attack: 0.012f, decay: 6, seed: 1140 + i));
                        parts.Add(Tone(Wave.Sine, 0.045f * i, 0.07f, 1900 - 150 * i, 800, 0.08f, attack: 0.01f, decay: 6));
                    }
                    parts.Add(Tone(Wave.Saw, 0, 0.16f, 210, 150, 0.12f, attack: 0.01f, decay: 4, vibrato: 0.06f, vibratoRate: 30));
                    level = 0.65f;
                    break;
                }
                case "maul":
                {
                    // The paw comes down: a short wind, then a heavy blow that shakes the floor and tears.
                    parts.Add(Noise(0, 0.14f, 0.3f, 0.6f, attack: 0.1f, decay: 2, seed: 1150));
                    parts.Add(Tone(Wave.Sine, 0.14f, 0.3f, 130, 40, 0.6f, decay: 4));
                    parts.Add(Noise(0.14f, 0.2f, 0.5f, 0.8f, decay: 5, seed: 1151));
                    parts.Add(Noise(0.16f, 0.1f, 0.3f, 0.2f, decay: 6, seed: 1152));
                    parts.Add(Tone(Wave.Saw, 0.1f, 0.3f, 120, 80, 0.16f, attack: 0.03f, decay: 3, vibrato: 0.08f, vibratoRate: 25));
                    level = 0.8f;
                    break;
                }
                case "entangling_roots":
                {
                    // The floor splits and roots creak up: a low rumble, wood bending in three strained steps.
                    parts.Add(Noise(0, 0.5f, 0.3f, 0.85f, attack: 0.05f, decay: 2.5f, seed: 1160));
                    parts.Add(Tone(Wave.Sine, 0, 0.4f, 70, 50, 0.3f, attack: 0.03f, decay: 3));
                    parts.Add(Tone(Wave.Pulse, 0.08f, 0.12f, 150, 205, 0.13f, attack: 0.02f, decay: 2, vibrato: 0.05f, vibratoRate: 38));
                    parts.Add(Tone(Wave.Pulse, 0.22f, 0.12f, 185, 250, 0.13f, attack: 0.02f, decay: 2, vibrato: 0.05f, vibratoRate: 41));
                    parts.Add(Tone(Wave.Pulse, 0.36f, 0.16f, 220, 320, 0.13f, attack: 0.02f, decay: 2.5f, vibrato: 0.05f, vibratoRate: 44));
                    parts.Add(Noise(0.5f, 0.04f, 0.3f, 0.3f, decay: 8, seed: 1161));
                    level = 0.7f;
                    break;
                }
                case "pack_howl":
                {
                    // The pack answers: two voices howl a fifth apart, the second a little late, long and ringing.
                    parts.Add(Tone(Wave.Sine, 0, 0.2f, 300, 520, 0.3f, attack: 0.05f, decay: 0.4f, vibrato: 0.012f, vibratoRate: 5.5f));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.7f, 520, 470, 0.3f, attack: 0.002f, decay: 1.8f, vibrato: 0.022f, vibratoRate: 5.5f));
                    parts.Add(Tone(Wave.Sine, 0.14f, 0.2f, 450, 780, 0.2f, attack: 0.05f, decay: 0.4f, vibrato: 0.012f, vibratoRate: 6.5f));
                    parts.Add(Tone(Wave.Sine, 0.34f, 0.6f, 780, 700, 0.2f, attack: 0.002f, decay: 2, vibrato: 0.022f, vibratoRate: 6.5f));
                    parts.Add(Tone(Wave.Triangle, 0.05f, 0.8f, 1040, 940, 0.04f, attack: 0.1f, decay: 2));
                    parts.Add(Noise(0, 0.8f, 0.07f, 0.6f, attack: 0.1f, decay: 2, seed: 1170));
                    level = 0.7f;
                    break;
                }
                case "pack_hunt":
                {
                    // A short bark to call, then paws drumming out over the floor.
                    parts.Add(Tone(Wave.Saw, 0, 0.09f, 380, 250, 0.26f, attack: 0.005f, decay: 4, vibrato: 0.05f, vibratoRate: 30));
                    parts.Add(Noise(0, 0.08f, 0.3f, 0.5f, decay: 5, seed: 1180));
                    parts.Add(Tone(Wave.Saw, 0.13f, 0.08f, 430, 270, 0.2f, attack: 0.005f, decay: 4, vibrato: 0.05f, vibratoRate: 30));
                    for (int i = 0; i < 6; i++)
                    {
                        parts.Add(Tone(Wave.Sine, 0.24f + 0.055f * i, 0.05f, 150 - 6 * i, 80, 0.26f - 0.03f * i, decay: 7));
                        parts.Add(Noise(0.24f + 0.055f * i, 0.03f, 0.16f - 0.02f * i, 0.6f, decay: 8, seed: 1181 + i));
                    }
                    level = 0.7f;
                    break;
                }
                case "thick_hide":
                {
                    // Bark closes over the skin: plates knock into place one by one, the last one deep.
                    for (int i = 0; i < 4; i++)
                    {
                        parts.Add(Tone(Wave.Triangle, 0.055f * i, 0.06f, 520 - 70 * i, 380 - 60 * i, 0.26f, decay: 8));
                        parts.Add(Noise(0.055f * i, 0.025f, 0.3f, 0.35f, decay: 9, seed: 1190 + i));
                    }
                    parts.Add(Tone(Wave.Sine, 0.24f, 0.25f, 170, 120, 0.4f, decay: 4));
                    parts.Add(Noise(0.24f, 0.2f, 0.2f, 0.55f, attack: 0.01f, decay: 4, seed: 1195));
                    level = 0.7f;
                    break;
                }
                case "nature_wrath":
                {
                    // A storm of leaves and thorns: wind rising and swirling, the ground humming under it.
                    parts.Add(Noise(0, 0.7f, 0.42f, 0.45f, attack: 0.25f, decay: 1.5f, seed: 1200));
                    parts.Add(Noise(0.1f, 0.6f, 0.2f, 0.15f, attack: 0.2f, decay: 2, seed: 1201));
                    parts.Add(Tone(Wave.Sine, 0, 0.7f, 380, 760, 0.1f, attack: 0.2f, decay: 1.5f, vibrato: 0.06f, vibratoRate: 4));
                    parts.Add(Tone(Wave.Triangle, 0, 0.6f, 82, 110, 0.3f, attack: 0.1f, decay: 2));
                    for (int i = 0; i < 5; i++)
                        parts.Add(Tone(Wave.Square, 0.2f + 0.09f * i, 0.03f, 1100 + 120 * ((i * 3) % 5), 800, 0.05f, decay: 9));
                    level = 0.75f;
                    break;
                }
                case "ancient_treant":
                {
                    // An old tree wakes: a long slow creak of the trunk, deep knocks of wood, leaves settling after.
                    parts.Add(Tone(Wave.Sine, 0, 0.9f, 62, 46, 0.4f, attack: 0.1f, decay: 1.5f));
                    parts.Add(Tone(Wave.Pulse, 0.05f, 0.5f, 105, 190, 0.15f, attack: 0.1f, decay: 1, vibrato: 0.06f, vibratoRate: 34));
                    parts.Add(Tone(Wave.Pulse, 0.5f, 0.35f, 190, 130, 0.13f, attack: 0.02f, decay: 2, vibrato: 0.06f, vibratoRate: 29));
                    parts.Add(Tone(Wave.Triangle, 0.3f, 0.12f, 190, 120, 0.4f, decay: 6));
                    parts.Add(Tone(Wave.Triangle, 0.52f, 0.12f, 150, 95, 0.4f, decay: 6));
                    parts.Add(Tone(Wave.Triangle, 0.78f, 0.25f, 118, 70, 0.5f, decay: 4));
                    parts.Add(Noise(0.78f, 0.2f, 0.3f, 0.8f, decay: 5, seed: 1210));
                    parts.Add(Noise(0.2f, 1.0f, 0.2f, 0.4f, attack: 0.3f, decay: 2, seed: 1211));
                    level = 0.8f;
                    break;
                }
                case "dragon_awakening":
                {
                    // The dragon wakes: fire draws in, then a roar that starts high, breaks and rolls on low.
                    parts.Add(Noise(0, 0.25f, 0.3f, 0.6f, attack: 0.2f, decay: 1, seed: 1220));
                    parts.Add(Tone(Wave.Sine, 0.2f, 0.4f, 140, 36, 0.6f, decay: 3));
                    parts.Add(Noise(0.2f, 1.0f, 0.5f, 0.7f, attack: 0.03f, decay: 2, seed: 1221));
                    parts.Add(Tone(Wave.Saw, 0.22f, 0.25f, 300, 170, 0.3f, attack: 0.03f, decay: 0.6f, vibrato: 0.1f, vibratoRate: 31));
                    parts.Add(Tone(Wave.Saw, 0.45f, 0.75f, 170, 70, 0.32f, attack: 0.002f, decay: 2, vibrato: 0.12f, vibratoRate: 24));
                    parts.Add(Tone(Wave.Pulse, 0.22f, 0.9f, 228, 100, 0.12f, attack: 0.04f, decay: 2, vibrato: 0.1f, vibratoRate: 19));
                    parts.Add(Noise(0.3f, 0.9f, 0.2f, 0.25f, attack: 0.1f, decay: 2.5f, seed: 1222));
                    level = 0.85f;
                    break;
                }
                default:
                    return null;
            }
            return Mix(parts, level);
        }

        static readonly string[] Necromancer =
        {
            "soul_bolt", "soul_drink", "raise_skeleton", "bone_prison", "curse", "corpse_explosion", "bone_armor", "life_drain", "skeleton_mage", "plague", "lord_of_dead", "army_of_dead", "soul_harvest",
        };

        static readonly string[] Rogue =
        {
            "vital_stab", "stealth", "poison_coat", "shadow_step", "smoke_bomb", "fan_of_knives", "rend", "shadow_clone", "assassinate", "evasion_mastery", "death_mark", "shadow_execution", "smoke_storm",
        };

        // A stroke of lightning close by: a white crack and a buzzing fall.
        static void Zap(List<Part> parts, float start, float seconds, float volume, int seed)
        {
            parts.Add(Noise(start, seconds, volume, 0.95f, attack: 0.001f, decay: 6, seed: seed));
            parts.Add(Tone(Wave.Square, start, seconds * 1.5f, 2600, 400, volume * 0.25f, decay: 3, vibrato: 0.3f, vibratoRate: 70));
        }

        // A splinter of ice: a tick and a tiny glass note.
        static void Shard(List<Part> parts, float start, float pitch, float volume, int seed)
        {
            parts.Add(Noise(start, 0.02f, volume, 0.95f, attack: 0.001f, decay: 8, seed: seed));
            parts.Add(Tone(Wave.Sine, start, 0.12f, pitch, pitch * 0.98f, volume * 0.7f, decay: 5));
        }
    }
}
