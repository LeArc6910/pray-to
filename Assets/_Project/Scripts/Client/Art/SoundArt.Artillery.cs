using System.Collections.Generic;

namespace Game.Client
{
    // The artillerist's sounds (Docs/ClassW3/artillery.md): a workshop that shoots. Hammer on iron, a ratchet counting,
    // brass locking and steam let go are in every skill; the guns are hollow tubes that thud (a mortar coughs, the
    // scatter gun coughs wide, the great one shakes the floor), never the gunner's dry crack.
    static partial class SoundArt
    {
        // A hammer or the wrench on iron: the knock, two short pitches that do not agree, and the weight of it.
        static void Knock(List<Part> parts, float start, float pitch, float volume, int seed)
        {
            parts.Add(Noise(start, 0.03f, volume * 0.8f, 0.6f, attack: 0.001f, decay: 10, seed: seed));
            parts.Add(Tone(Wave.Triangle, start, 0.07f, pitch, pitch * 0.9f, volume * 0.4f, attack: 0.001f, decay: 9));
            parts.Add(Tone(Wave.Triangle, start, 0.05f, pitch * 1.47f, pitch * 1.3f, volume * 0.25f, attack: 0.001f, decay: 11));
            parts.Add(Tone(Wave.Sine, start, 0.11f, 190, 75, volume * 0.7f, attack: 0.001f, decay: 7));
        }

        // A ratchet turned: its teeth one after another, quicker or slower.
        static void Ratchet(List<Part> parts, float start, float seconds, int teeth, float pitch, float volume, int seed)
        {
            for (int k = 0; k < teeth; k++)
            {
                float at = start + seconds * k / teeth;
                parts.Add(Noise(at, 0.012f, volume, 0.8f, attack: 0.001f, decay: 16, seed: seed + k));
                parts.Add(Tone(Wave.Square, at, 0.016f, pitch + 12 * k, pitch * 0.7f, volume * 0.22f, attack: 0.001f, decay: 12));
            }
        }

        // Steam let out of a valve.
        static void Hiss(List<Part> parts, float start, float seconds, float volume, int seed) =>
            parts.Add(Noise(start, seconds, volume, 0.85f, attack: 0.02f, decay: 2.6f, seed: seed));

        // A gun of a turret: a hollow tube, thud first, the smoke rolling out after it. Weight 0 to 1.
        static void Tube(List<Part> parts, float start, float weight, float volume, int seed)
        {
            parts.Add(Tone(Wave.Sine, start, 0.12f + 0.3f * weight, 190 - 100 * weight, 58 - 24 * weight, volume, attack: 0.001f, decay: 5 - 1.5f * weight));
            parts.Add(Tone(Wave.Triangle, start, 0.05f + 0.05f * weight, 340 - 120 * weight, 120 - 40 * weight, volume * 0.55f, attack: 0.001f, decay: 7));
            parts.Add(Noise(start, 0.04f + 0.03f * weight, volume * 0.75f, 0.45f - 0.15f * weight, attack: 0.001f, decay: 7, seed: seed));
            parts.Add(Noise(start + 0.02f, 0.14f + 0.5f * weight, volume * 0.4f, 0.22f - 0.1f * weight, attack: 0.01f, decay: 3.5f, seed: seed + 1));
        }

        // The battery's own sounds, for the marks of the snapshot (WorldView.Shown.Artillery.cs).
        static float[] BatterySound(Sound sound)
        {
            var parts = new List<Part>();
            float level = 0.6f;
            switch (sound)
            {
                case Sound.TurretShot:
                    // One round, and its case on the floor.
                    Tube(parts, 0, 0.12f, 0.9f, 2300);
                    Latch(parts, 0.07f, 780, 0.22f, 2302);
                    parts.Add(Noise(0.17f, 0.012f, 0.16f, 0.9f, attack: 0.001f, decay: 14, seed: 2303));
                    level = 0.45f;
                    break;
                case Sound.TurretMortar:
                    // The cough up the tube, the plate under it.
                    Tube(parts, 0, 0.4f, 1, 2304);
                    parts.Add(Tone(Wave.Sine, 0.01f, 0.16f, 150, 330, 0.4f, attack: 0.01f, decay: 5));
                    Knock(parts, 0.05f, 240, 0.35f, 2306);
                    level = 0.6f;
                    break;
                case Sound.TurretScatter:
                    Tube(parts, 0, 0.3f, 1, 2307);
                    parts.Add(Noise(0, 0.16f, 0.6f, 0.6f, attack: 0.002f, decay: 6, seed: 2309));
                    for (int k = 0; k < 6; k++) parts.Add(Noise(0.05f + 0.018f * k, 0.018f, 0.3f - 0.035f * k, 0.85f, attack: 0.001f, decay: 10, seed: 2310 + k));
                    level = 0.6f;
                    break;
                case Sound.TurretSiege:
                    // It goes through the floor, comes back off the walls, and the breech is thrown open.
                    Tube(parts, 0, 1, 1, 2316);
                    parts.Add(Tone(Wave.Sine, 0, 0.6f, 74, 30, 0.9f, attack: 0.002f, decay: 2.6f));
                    parts.Add(Noise(0.2f, 0.4f, 0.24f, 0.1f, attack: 0.05f, decay: 2.5f, seed: 2318));
                    Knock(parts, 0.34f, 300, 0.4f, 2319);
                    Hiss(parts, 0.4f, 0.3f, 0.16f, 2320);
                    level = 0.95f;
                    break;
                case Sound.ShellWhistle:
                    // A heavy shell overhead, coming down: low and rough, not a clean whistle.
                    parts.Add(Tone(Wave.Triangle, 0, 0.55f, 980, 340, 0.24f, attack: 0.12f, decay: 0.5f, vibrato: 0.05f, vibratoRate: 26));
                    parts.Add(Noise(0, 0.56f, 0.4f, 0.45f, attack: 0.35f, decay: 0.8f, seed: 2321));
                    level = 0.35f;
                    break;
                case Sound.ShellBurst:
                    // Earth thrown up, and coming down again.
                    parts.Add(Noise(0, 0.05f, 1, 0.55f, attack: 0.001f, decay: 6, seed: 2322));
                    parts.Add(Tone(Wave.Sine, 0, 0.36f, 135, 36, 1, attack: 0.001f, decay: 3.6f));
                    parts.Add(Noise(0.01f, 0.4f, 0.7f, 0.2f, attack: 0.004f, decay: 4, seed: 2323));
                    for (int k = 0; k < 7; k++) parts.Add(Noise(0.2f + 0.045f * k + 0.01f * (k % 3), 0.025f, 0.24f - 0.025f * k, 0.4f, attack: 0.001f, decay: 9, seed: 2324 + k));
                    level = 0.8f;
                    break;
                case Sound.TurretUp:
                    // Legs thrown out, the ratchet, the pin.
                    Thump(parts, 0, 120, 0.8f, 2332);
                    Ratchet(parts, 0.07f, 0.2f, 7, 520, 0.4f, 2333);
                    Knock(parts, 0.3f, 460, 0.7f, 2341);
                    level = 0.6f;
                    break;
                case Sound.TurretDown:
                    // Let out of its pin and folded; its last breath.
                    Latch(parts, 0, 620, 0.5f, 2342);
                    Hiss(parts, 0.03f, 0.3f, 0.35f, 2343);
                    Ratchet(parts, 0.06f, 0.16f, 5, 420, 0.3f, 2344);
                    Knock(parts, 0.26f, 300, 0.45f, 2350);
                    level = 0.5f;
                    break;
            }
            return Mix(parts, level);
        }

        static float[] ArtillerySkill(string id)
        {
            var parts = new List<Part>();
            float level = 0.7f;
            switch (id)
            {
                case "gun_turret":
                    // Slammed down, cranked open, rapped once with the wrench: the turret's own TurretUp lies under it.
                    Thump(parts, 0.04f, 105, 0.9f, 2360);
                    Knock(parts, 0.05f, 380, 0.5f, 2361);
                    Ratchet(parts, 0.13f, 0.44f, 12, 560, 0.45f, 2362);
                    Knock(parts, 0.7f, 620, 0.9f, 2375);
                    level = 0.7f;
                    break;
                case "shell_shot":
                    // The heavy tube itself, and the shell grinding away.
                    Tube(parts, 0.02f, 0.65f, 1, 2376);
                    parts.Add(Tone(Wave.Triangle, 0.08f, 0.4f, 520, 260, 0.18f, attack: 0.08f, decay: 2, vibrato: 0.06f, vibratoRate: 30));
                    Knock(parts, 0.4f, 330, 0.55f, 2378);
                    level = 0.9f;
                    break;
                case "mortar_turret":
                    // The plate, stamped home; the shell sliding down the tube.
                    Thump(parts, 0.04f, 85, 1, 2379);
                    Knock(parts, 0.05f, 260, 0.6f, 2380);
                    Thump(parts, 0.29f, 95, 0.9f, 2381);
                    Knock(parts, 0.29f, 230, 0.6f, 2382);
                    parts.Add(Tone(Wave.Triangle, 0.45f, 0.18f, 620, 210, 0.3f, attack: 0.01f, decay: 2));
                    parts.Add(Noise(0.45f, 0.18f, 0.22f, 0.5f, attack: 0.03f, decay: 2, seed: 2383));
                    Knock(parts, 0.64f, 200, 0.7f, 2384);
                    level = 0.75f;
                    break;
                case "move_turrets":
                    // The hook swung round on its chain, let go, and iron leaving the ground.
                    for (int k = 0; k < 3; k++) Whoosh(parts, 0.09f * k, 0.12f, 0.35f + 0.1f * k, 0.5f, 2385 + k);
                    for (int k = 0; k < 6; k++) parts.Add(Noise(0.04f * k, 0.014f, 0.2f, 0.9f, attack: 0.001f, decay: 14, seed: 2388 + k));
                    Knock(parts, 0.31f, 420, 0.85f, 2394);
                    Whoosh(parts, 0.33f, 0.36f, 0.6f, 0.3f, 2395);
                    level = 0.75f;
                    break;
                case "scatter_turret":
                    // Kicked open: spring, wrench, and the horn of it tried on the air.
                    Knock(parts, 0.04f, 300, 0.9f, 2396);
                    Creak(parts, 0.08f, 0.16f, 140, 330, 0.25f);
                    Knock(parts, 0.29f, 560, 0.8f, 2397);
                    Tube(parts, 0.36f, 0.35f, 0.8f, 2398);
                    parts.Add(Noise(0.36f, 0.3f, 0.4f, 0.5f, attack: 0.01f, decay: 4, seed: 2400));
                    level = 0.8f;
                    break;
                case "focus_fire":
                    // The flare off, then every mount coming round at once and locking.
                    Tube(parts, 0.02f, 0.15f, 0.55f, 2401);
                    Hiss(parts, 0.05f, 0.4f, 0.35f, 2403);
                    Ratchet(parts, 0.14f, 0.28f, 14, 380, 0.45f, 2404);
                    for (int k = 0; k < 3; k++) Knock(parts, 0.45f + 0.035f * k, 360 + 90 * k, 0.85f - 0.15f * k, 2420 + k);
                    level = 0.8f;
                    break;
                case "ammo_crate":
                    // Down hard, the lid, and brass rolling in it.
                    Thump(parts, 0.04f, 78, 1, 2423);
                    parts.Add(Noise(0.05f, 0.12f, 0.5f, 0.3f, attack: 0.002f, decay: 6, seed: 2424));
                    Knock(parts, 0.38f, 280, 0.7f, 2425);
                    Creak(parts, 0.36f, 0.14f, 210, 150, 0.16f);
                    for (int k = 0; k < 8; k++) Latch(parts, 0.46f + 0.045f * k, 620 + 70 * (k * 3 % 5), 0.38f - 0.03f * k, 2426 + k);
                    level = 0.75f;
                    break;
                case "bunker_field":
                    // Driven into the floor, and plate after plate coming up and shutting.
                    Thump(parts, 0.04f, 70, 1, 2434);
                    parts.Add(Tone(Wave.Saw, 0.06f, 0.4f, 46, 82, 0.3f, attack: 0.05f, decay: 1));
                    for (int k = 0; k < 8; k++) Knock(parts, 0.1f + 0.042f * k, 210 + 22 * k, 0.45f, 2435 + k);
                    Knock(parts, 0.47f, 170, 1, 2443);
                    Thump(parts, 0.47f, 60, 0.9f, 2444);
                    Hiss(parts, 0.52f, 0.35f, 0.3f, 2445);
                    level = 0.9f;
                    break;
                case "gunnery":
                    // The gauge ticking up to its pin, and the valve.
                    Ratchet(parts, 0, 0.18f, 5, 460, 0.4f, 2446);
                    Knock(parts, 0.2f, 520, 0.5f, 2451);
                    Hiss(parts, 0.24f, 0.26f, 0.35f, 2452);
                    level = 0.5f;
                    break;
                case "detonate":
                    // The plunger home; the wires; and everything at once.
                    Ratchet(parts, 0, 0.05f, 4, 300, 0.5f, 2453);
                    Knock(parts, 0.05f, 260, 1, 2457);
                    parts.Add(Noise(0.07f, 0.1f, 0.4f, 0.95f, attack: 0.01f, decay: 1, seed: 2458));
                    for (int k = 0; k < 4; k++) Tube(parts, 0.12f + 0.07f * k, 0.85f, 0.9f - 0.12f * k, 2459 + 2 * k);
                    parts.Add(Tone(Wave.Sine, 0.12f, 0.8f, 66, 28, 0.9f, attack: 0.002f, decay: 2.2f));
                    parts.Add(Noise(0.3f, 0.7f, 0.35f, 0.14f, attack: 0.08f, decay: 2.2f, seed: 2467));
                    level = 1;
                    break;
                case "fire_mission":
                    // The signal up, orders passed along the line in knocks, the arm down and the far guns answering.
                    Tube(parts, 0.02f, 0.2f, 0.7f, 2468);
                    Hiss(parts, 0.05f, 0.55f, 0.35f, 2470);
                    for (int k = 0; k < 4; k++) Knock(parts, 0.26f + 0.09f * k, 330 + 50 * k, 0.4f, 2471 + k);
                    for (int k = 0; k < 5; k++) Tube(parts, 0.72f + 0.1f * k, 0.8f, 0.5f - 0.05f * k, 2475 + 2 * k);
                    parts.Add(Tone(Wave.Sine, 0.72f, 0.7f, 60, 34, 0.5f, attack: 0.03f, decay: 2));
                    level = 0.95f;
                    break;
                case "siege_cannon":
                    // Built where it stands: bed, wheels, breech, barrel; a long breath; the cord; and the first of it.
                    Thump(parts, 0.04f, 62, 1, 2486);
                    parts.Add(Tone(Wave.Saw, 0.1f, 0.6f, 38, 66, 0.3f, attack: 0.2f, decay: 1));
                    Ratchet(parts, 0.16f, 0.5f, 14, 260, 0.4f, 2487);
                    for (int k = 0; k < 4; k++)
                    {
                        Knock(parts, 0.74f + 0.24f * k, 340 - 45 * k, 0.75f + 0.08f * k, 2502 + k);
                        Thump(parts, 0.74f + 0.24f * k, 90 - 8 * k, 0.8f, 2506 + k);
                    }
                    Hiss(parts, 1.52f, 0.28f, 0.3f, 2510);
                    Creak(parts, 1.7f, 0.3f, 90, 210, 0.2f);
                    Tube(parts, 2.06f, 1, 1, 2511);
                    parts.Add(Tone(Wave.Sine, 2.06f, 1.1f, 62, 24, 1, attack: 0.002f, decay: 1.8f));
                    parts.Add(Noise(2.08f, 1.2f, 0.45f, 0.16f, attack: 0.02f, decay: 2, seed: 2513));
                    parts.Add(Noise(2.5f, 0.8f, 0.18f, 0.08f, attack: 0.15f, decay: 1.8f, seed: 2514));
                    level = 1;
                    break;
                case "battery":
                    // Four set down one after another, the order, a rolling fire, a held breath and all four together.
                    for (int k = 0; k < 4; k++)
                    {
                        Thump(parts, 0.27f + 0.19f * k, 120 - 8 * k, 0.75f, 2515 + k);
                        Knock(parts, 0.27f + 0.19f * k, 300 + 60 * k, 0.6f, 2519 + k);
                    }
                    Thump(parts, 0.04f, 80, 0.8f, 2523);
                    Ratchet(parts, 1.02f, 0.24f, 8, 420, 0.45f, 2524);
                    Knock(parts, 1.31f, 560, 0.9f, 2532);
                    for (int k = 0; k < 9; k++) Tube(parts, 1.62f + 0.118f * k, 0.35f, 0.62f + 0.03f * (k % 4), 2533 + 2 * k);
                    parts.Add(Tone(Wave.Sine, 1.62f, 1.05f, 58, 44, 0.4f, attack: 0.1f, decay: 1));
                    for (int k = 0; k < 4; k++) Tube(parts, 3.0f + 0.012f * k, 0.9f, 0.6f, 2552 + 2 * k);
                    parts.Add(Tone(Wave.Sine, 3.0f, 0.9f, 64, 26, 0.9f, attack: 0.002f, decay: 2));
                    parts.Add(Noise(3.02f, 0.9f, 0.4f, 0.14f, attack: 0.02f, decay: 2, seed: 2560));
                    level = 1;
                    break;
                default:
                    return null;
            }
            return Mix(parts, level);
        }
    }
}
