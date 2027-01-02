using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The hunter's effects (Docs/PlayerMotion.md 4, Docs/EffectReview/hunter.md): nothing here is thrown at anyone, it is
    // laid down and waits. Each thing is pressed to the ground with a little low dust, and what holds is drawn taut. No ring
    // goes out from a thing that is only laid, nothing is drawn wider than what it does, and each trap has its own picture:
    // rope for the snare, iron for the bear trap, mesh for the net, thorn for the fence, fire for the blast trap.
    // What is drawn where a trap really lies comes with the trap (HunterLaid), not with the use of the skill, so it is there
    // only when one was really laid. The times are the motions' (HeroArt.Skills.Hunter.cs).
    static partial class SkillFx
    {
        static partial void HunterNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast:
                    life = HunterCast(skill, c, t, o);
                    if (skill is "decoy" or "blast_trap" or "hunting_instinct" or "trap_volley" or "hunting_field" or "drive_hunt") Heels(o, HunterDust, c, t);
                    break;
                case FxProgram.Hit: life = HunterHit(skill, c, t, o); break;
                case FxProgram.Shot: life = HunterShot(skill, c, t, o); break;
                case FxProgram.Loop: life = HunterLoop(skill, c, t, o); break;
                case FxProgram.Later: life = HunterLater(skill, c, t, o); break;
            }
        }

        const FxRamp HunterHide = FxRamp.Hide, HunterIron = FxRamp.Steel, HunterDust = FxRamp.Dust;

        // Dark blood: nothing like the red of a boss's warning.
        const uint HunterBlood = 0x8A2A30u;

        // Bits out of the pouch, turning over as they go: links, teeth, ends of rope, tufts.
        static void HunterBits(List<FxStamp> o, int count, float t, float from, float life, float near, float far, int seed, float cx = 0, float cy = 0, float hop = 8, float cone = 360, float toward = 0, int size = 8, FxRamp ramp = HunterHide)
        {
            if (!In(t, from, from + life * 1.25f)) return;
            for (int i = 0; i < count; i++)
            {
                float own = life * (0.8f + 0.45f * Rnd(seed, i, 811)), u = (t - from) / own;
                if (u >= 1) continue;
                float way = toward + ((i + Rnd(seed, i, 812)) / count - 0.5f) * cone, at = near + (far * (0.55f + 0.45f * Rnd(seed, i, 813)) - near) * Out(u), up = hop * (0.7f + 0.6f * Rnd(seed, i, 814)) * 4 * u * (1 - u);
                Put(o, FxShape.OfHunter, ramp, size + 2 * (i % 3 == 0 ? 1 : 0), SkillFxArt.HunterFrame(SkillFxArt.HunterScrap + (seed + i & 3), u < 0.7f ? 0 : u < 0.88f ? 1 : 2), cx + Cos(way) * at, cy + Sin(way) * at * 0.8f + up, 1 - 0.4f * u, way + (i % 2 == 0 ? 1 : -1) * 620 * u);
            }
        }

        // Pressed to the ground: a little dust out from under it that stays low. No ring.
        static void HunterLow(List<FxStamp> o, float t, float at, float x, float y, float R, int seed, int count = 4, float alpha = 0.5f) =>
            Puffs(o, HunterDust, count, t, at, at + 0.28f, 1, R, seed, 5, alpha, x, y, 1);

        static void HunterPress(List<FxStamp> o, float t, float at, float x, float y, float R, int seed) => HunterLow(o, t, at, x, y + 1, Math.Min(14, R * 0.7f), seed);

        // Prints going off one way, one foot after the other.
        static void HunterTracks(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float each, float stays, float x, float y, float way, float start, float step, float alpha = 1)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + each * i, far = start + step * i, side = i % 2 == 0 ? 3.5f : -3.5f;
                if (!In(t, at, at + stays)) continue;
                float u = (t - at) / stays;
                Put(o, Sg, ramp, 1, SkillFxArt.SignStep, x + Cos(way) * far - Sin(way) * side, y + Sin(way) * far + Cos(way) * side, alpha * (u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f), way - 90, true);
            }
        }

        // Iron catching the light along a hoop's teeth, from one end to the other.
        static void HunterGleam(List<FxStamp> o, float t, float from, float life, float x, float y, float wide, int seed)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            for (int i = 0; i < 3; i++)
            {
                float v = u - 0.12f * i;
                if (v <= 0) continue;
                Put(o, FxShape.Glint, HunterIron, i == 0 ? 9 : 5, i == 0 ? 2 : 1, x - Cos(180 * v) * wide / 2, y + Sin(180 * v) * wide * 0.24f, 1 - 0.3f * i);
            }
        }

        // ---- used ----

        static float HunterCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 9, hy = Body + dy * 8;
            int seed = c.Seed;
            switch (skill)
            {
                case "snare":
                    // Only what the hand does: the loop leaves it, and the end left in it is hauled. The rope itself is the trap's.
                    if (t < 0.06f) Put(o, FxShape.Glint, HunterHide, 9, 2, hx, hy - 4, 1);
                    Warmth(o, HunterHide, t, 0, 0.3f, 88, dx * 16, dy * 16, 0.7f);
                    Slash(o, HunterHide, t, 0, 0.13f, 30, 2, hx + dx * 16, hy + dy * 16, face, 0.9f);
                    HunterBits(o, 4, t, 0, 0.34f, 4, 24, seed + 1, hx, hy, 6, 80, face, 6);
                    HunterLow(o, t, 0.26f, -dx * 5, -dy * 5, 13, seed, 5);
                    if (In(t, 0.26f, 0.38f)) Put(o, FxShape.Glint, HunterHide, 7, 1, hx, hy - 5, 1 - U(t, 0.32f, 0.38f));
                    return 0.56f;
                case "bear_trap":
                    HunterLow(o, t, 0.05f, dx * 12, dy * 12, 10, seed);
                    HunterBits(o, 4, t, 0.03f, 0.34f, 3, 22, seed, hx, 5 + dy * 8, 8, 140, face, 6);
                    Warmth(o, HunterIron, t, 0.05f, 0.3f, 80, dx * 13, dy * 13, 0.45f);
                    // The boot that holds the spring down; it lets go of nothing.
                    HunterLow(o, t, 0.25f, dx * 13, dy * 13, 15, seed + 5, 5);
                    Burning(o, HunterIron, 5, t, 0.25f, 26, seed + 6, dx * 13, dy * 13 + 2, 180, 90);
                    return 0.56f;
                case "hunters_shot":
                {
                    // The two outer lines first, thin on the ground, and nothing between the three.
                    for (int side = -1; side < 2; side += 2)
                    {
                        float turn = face + 9 * side, far = 26 + 60 * Out(U(t, 0, 0.1f));
                        if (t < 0.34f) Put(o, FxShape.Streak, HunterHide, SkillFxArt.Wide(far - 14), 1, Cos(turn) * (14 + far) / 2, 4 + Sin(turn) * (14 + far) / 2, 0.55f * (1 - U(t, 0.14f, 0.34f)), turn, true);
                        // Two short lines bending forward off the ends of the bow.
                        for (int k = 0; k < 3; k++)
                        {
                            float at = 0.05f + 0.09f * k, u = U(t, at, at + 0.14f);
                            if (u <= 0 || u >= 1) continue;
                            float ox = hx - dy * side * 11 + dx * 9 * u, oy = hy + dx * side * 11 + dy * 9 * u;
                            Put(o, FxShape.Streak, HunterHide, 8, 1, ox, oy, 0.9f * (1 - u), face - 34 * side * (1 - u));
                        }
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.05f + 0.09f * i, turn = face + (i == 0 ? 0 : i == 1 ? 9 : -9);
                        if (In(t, at, at + 0.05f)) Put(o, FxShape.Glint, HunterIron, 7, 2, hx + Cos(turn) * 8, hy + Sin(turn) * 8, 1);
                    }
                    // Each string sings: light on the floor the way it went, and bits of fletching shaken off.
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.05f + 0.09f * i, turn = face + (i == 0 ? 0 : i == 1 ? 9 : -9);
                        Warmth(o, HunterHide, t, at, 0.3f, 112, Cos(turn) * 30, Sin(turn) * 30, 0.8f);
                        Slash(o, HunterIron, t, at, 0.1f, 40, 1, hx + Cos(turn) * 26, hy + Sin(turn) * 26, turn, 0.85f);
                        HunterBits(o, 3, t, at, 0.34f, 4, 26, seed + i, hx, hy, 6, 70, turn, 6);
                    }
                    HunterLow(o, t, 0.06f, -dx * 4, -dy * 4, 12, seed, 5);
                    return 0.56f;
                }
                case "net_throw":
                    // Swung once about the head and let go.
                    Sweep(o, HunterHide, t, 0, 0.14f, 18, 170, 0, Body + 6, face - 30, true, 0.8f);
                    Warmth(o, HunterHide, t, 0.08f, 0.34f, 120, dx * 26, dy * 26, 0.8f);
                    for (int i = -1; i < 2; i++) Slash(o, HunterHide, t, 0.09f, 0.14f, i == 0 ? 34 : 24, i == 0 ? 2 : 1, hx + Cos(face + 16 * i) * 16, hy + Sin(face + 16 * i) * 16, face + 16 * i);
                    HunterBits(o, 5, t, 0.09f, 0.36f, 5, 30, seed + 2, hx, hy, 7, 80, face, 6);
                    HunterLow(o, t, 0.09f, -dx * 6, -dy * 6, 14, seed, 5);
                    return 0.56f;
                case "thorn_fence":
                    // The cord out of the pouch and the first stake struck by hand; the fence draws itself where it stands.
                    HunterBits(o, 6, t, 0, 0.36f, 3, 24, seed + 5, hx, hy, 8, 140, face, 6);
                    Warmth(o, HunterHide, t, 0.06f, 0.3f, 88, dx * 12, dy * 12, 0.7f);
                    if (In(t, 0.06f, 0.16f)) Put(o, FxShape.Glint, HunterHide, 9, 2, dx * 11, dy * 11 + 8, 1 - U(t, 0.1f, 0.16f));
                    HunterLow(o, t, 0.06f, dx * 10, dy * 10, 9, seed);
                    HunterLow(o, t, 0.36f, -dx * 3, -dy * 3, 8, seed + 2, 3);
                    return 0.7f;
                case "decoy":
                    HunterBits(o, 6, t, 0.08f, 0.38f, 3, 26, seed, hx, hy, 11, 110, face, 6);
                    Warmth(o, HunterHide, t, 0.06f, 0.32f, 96, dx * 12, dy * 12, 0.7f);
                    HunterLow(o, t, 0.1f, dx * 6, dy * 6, 9, seed);
                    return 0.5f;
                case "hunter_roll":
                {
                    // Short scuffs along the way it went and dust that thins back to where it began; nothing ahead of it, no ring
                    // at either end. Where it lands there are two prints.
                    float L = Math.Max(24, c.Length);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = 0.02f + 0.05f * i, far = -L * (1 - 0.19f * i) + 4;
                        if (In(t, at, at + 0.5f)) Put(o, FxShape.Streak, HunterDust, 10 + 2 * (i % 2), 1, dx * far - dy * (i % 2 == 0 ? 3 : -3), dy * far + dx * (i % 2 == 0 ? 3 : -3), 0.75f * (1 - U(t, at + 0.2f, at + 0.5f)), face, true);
                        Puffs(o, HunterDust, 1 + i / 2, t, at + 0.03f, at + 0.3f, 1, 2 + 1.4f * i, seed + i, 3 + i / 2, 0.3f + 0.05f * i, dx * far, dy * far + 1, 2);
                    }
                    if (In(t, 0.02f, 0.26f))
                    {
                        // Behind the shoulder, as long as the body is in the air.
                        float on = -L * (1 - U(t, 0, 0.27f)) - 9;
                        for (int k = -1; k < 2; k += 2) Put(o, FxShape.Streak, HunterHide, 12, 1, dx * on - dy * 4 * k, dy * on + dx * 4 * k + 8, 0.7f * (1 - U(t, 0.18f, 0.26f)), face);
                    }
                    for (int k = 0; k < 2; k++)
                        if (In(t, 0.28f + 0.04f * k, 0.9f)) Put(o, Sg, HunterHide, 1, SkillFxArt.SignStep, dx * (3 * k - 5) - dy * (k == 0 ? 4 : -4), dy * (3 * k - 5) + dx * (k == 0 ? 4 : -4), 1 - U(t, 0.55f, 0.9f), face - 90, true);
                    HunterLow(o, t, 0.28f, -dx * 5, -dy * 5, 7, seed, 3);
                    // Where it kicked off: earth thrown back the way it came from, and light where the boot bit. Dust rolls off
                    // both sides of the way, never on it; coming up, the heels throw a little more out behind.
                    Warmth(o, HunterDust, t, 0, 0.36f, 120, -dx * L, -dy * L, 0.9f);
                    HunterLow(o, t, 0.01f, -dx * (L + 7), -dy * (L + 7), 20, seed + 11, 6, 0.6f);
                    FxLayers.Rubble(o, HunterDust, 4, t, 0.01f, 24, seed + 12, -dx * (L + 4), -dy * (L + 4));
                    HunterBits(o, 4, t, 0.02f, 0.36f, 4, 28, seed + 13, -dx * L, -dy * L, 8, 90, face + 180, 6);
                    for (int i = 0; i < 4; i++)
                        for (int k = -1; k < 2; k += 2)
                        {
                            float far = -L * (0.85f - 0.22f * i);
                            Puffs(o, HunterDust, 1, t, 0.05f + 0.05f * i, 0.46f + 0.05f * i, 1, 5, seed + 3 * i + k, 7, 0.5f, dx * far - dy * (9 + 2 * i) * k, dy * far + dx * (9 + 2 * i) * k, 3);
                        }
                    Warmth(o, HunterDust, t, 0.28f, 0.3f, 88, -dx * 4, -dy * 4, 0.7f);
                    HunterLow(o, t, 0.29f, -dx * 12, -dy * 12, 13, seed + 14, 4, 0.55f);
                    return 0.9f;
                }
                case "blast_trap":
                    HunterLow(o, t, 0.05f, dx * 12, dy * 12, 9, seed);
                    for (int i = 0; i < 2; i++) FxLayers.Embers(o, FxRamp.Powder, 3, t, 0.15f + 0.09f * i, 7, seed + i, hx + dx * 4, 7 + dy * 8, 90, 90, 0.18f);
                    return 0.6f;
                case "hunting_instinct":
                {
                    float x = c.AwayX, y = c.AwayY;
                    // One great pad under the feet, pressed once.
                    if (In(t, 0.05f, 0.6f)) HunterPiece(o, HunterHide, SkillFxArt.HunterPaw, 34, x, y, 0.4f * U(t, 0.05f, 0.1f), U(t, 0.3f, 0.6f), 0, true, HunterDeep);
                    // The ground answers: gold runs out over it from the pad, and motes of it go up well clear of the hunter.
                    Warmth(o, FxRamp.Gold, t, 0.05f, 0.6f, 176, x, y, 0.9f, true);
                    Burning(o, FxRamp.Gold, 12, t, 0.07f, 60, seed + 4, x, y + 4);
                    FxLayers.Rubble(o, HunterDust, 4, t, 0.05f, 30, seed + 5, x, y - 2);
                    // And once more, smaller, when all of it has come home.
                    Warmth(o, FxRamp.Gold, t, 0.52f, 0.5f, 120, x, y, 0.8f);
                    Burning(o, FxRamp.Gold, 8, t, 0.52f, 40, seed + 6, x + hx, y + hy, 200, 90);
                    // The tracks it has read come in to the hunter, left and right by turns, from everywhere but before the bow,
                    // and they move as the hunter moves.
                    for (int i = 0; i < 4; i++)
                    {
                        float way = face + 75 + 70 * i + 16 * (Rnd(seed, i, 821) - 0.5f);
                        for (int k = 0; k < 5; k++)
                        {
                            float at = 0.1f + 0.05f * i + 0.085f * k, far = 54 - 10 * k, side = (k & 1) == 0 ? 4 : -4;
                            if (!In(t, at, at + 0.36f)) continue;
                            Put(o, Sg, HunterHide, 1, SkillFxArt.SignStep, x + Cos(way) * (far + side * 0.5f) - Sin(way) * side, y + Sin(way) * (far + side * 0.5f) + Cos(way) * side, 1 - U(t, at + 0.16f, at + 0.36f), way + 90, true);
                        }
                    }
                    // What they bring stays on the bow and the boots.
                    float keeps = U(t, 0.5f, 0.62f) * (1 - U(t, 1.2f, 1.5f));
                    if (keeps > 0)
                    {
                        Put(o, FxShape.Glint, FxRamp.Gold, t < 0.74f ? 11 : 7, t < 0.74f ? 2 : 1, x + hx, y + hy, keeps);
                        for (int k = -1; k < 2; k += 2) Put(o, FxShape.Streak, FxRamp.Gold, 6, 1, x + 4 * k, y + 2, 0.9f * keeps, 0, true);
                        FxLayers.Light(o, FxRamp.Gold, 14, 0.25f * keeps, x + hx, y + hy);
                    }
                    return 1.5f;
                }
                case "trap_volley":
                    // Three ropes part in the hand; each is then its own trap's.
                    for (int i = -1; i <= 1; i++) Slash(o, HunterHide, t, 0.06f, 0.16f, 34, 2, hx + Cos(face + 35 * i) * 18, hy + Sin(face + 35 * i) * 18, face + 35 * i);
                    // Each goes off with its own light down its own way, and scraps of cord after it.
                    for (int i = -1; i <= 1; i++)
                    {
                        float way = face + 35 * i;
                        Warmth(o, HunterHide, t, 0.05f, 0.34f, 104, Cos(way) * 32, Sin(way) * 32, 0.8f);
                        HunterBits(o, 3, t, 0.06f, 0.34f, 5, 30, seed + 3 + i, hx, hy, 7, 34, way, 6);
                    }
                    HunterLow(o, t, 0.13f, -dx * 6, -dy * 6, 14, seed, 5);
                    return 0.42f;
                case "hunting_field":
                {
                    // Both fists to the ground, then three hauls on the ropes.
                    float x = c.AwayX, y = c.AwayY;
                    HunterLow(o, t, 0.07f, x, y, 18, seed, 7);
                    FxLayers.Rubble(o, HunterDust, 5, t, 0.07f, 30, seed + 1, x, y - 2);
                    for (int i = 0; i < 3; i++) HunterLow(o, t, 0.36f + 0.24f * i, x, y - 2, 9, seed + i, 3, 0.4f);
                    HunterLow(o, t, 1.25f, x, y - 2, 12, seed + 9);
                    return 1.55f;
                }
                case "drive_hunt":
                {
                    float x = c.AwayX, y = c.AwayY;
                    HunterLow(o, t, 0.06f, x, y, 9, seed, 3);
                    for (int i = 0; i < 2; i++)
                        for (int k = 0; k < 3; k++)
                        {
                            // Breath out of the horn's mouth, twice, longer the second time.
                            float from = 0.06f + 0.34f * i + 0.08f * k, u = U(t, from, from + 0.3f), side = dx < 0 ? -1 : 1, far = 13 + (16 + 6 * i) * Out(u);
                            if (u > 0 && u < 1) Put(o, Sg, HunterHide, 1, SkillFxArt.SignWave, x + side * far, y + Body + 8 + far * 0.4f, 1 - u, side > 0 ? 22 : 158);
                        }
                    HunterLow(o, t, 1.46f, x + dx * 6, y + dy * 6, 11, seed + 5);
                    return 1.8f;
                }
                default:
                    return -1;
            }
        }

        // ---- laid ----

        public const int LaidSnare = 0, LaidBear = 1, LaidBlast = 2, LaidDecoy = 3, LaidFence = 4;

        // What is seen where a thing is really laid, once: its shadow, what makes it what it is, and low dust under it. The
        // rope runs from the hunter's hand wherever that is by now (rolling away, it pays out behind).
        static float HunterLaid(in FxContext c, float t, List<FxStamp> o)
        {
            int kind = (int)c.Mark, seed = c.Seed;
            float ax = c.AwayX, ay = c.AwayY + Body, far = (float)Math.Sqrt(ax * ax + ay * ay);
            switch (kind)
            {
                case LaidSnare:
                {
                    // The end flies out, makes its loop where it lands, and the rest is drawn back off the ground.
                    float fly = Out(U(t, 0, 0.14f)), back = U(t, 0.24f, 0.42f);
                    if (far > 10 && far < 110 && back < 1) HunterRope(o, ax, ay, 7, 0, 5 * (1 - U(t, 0.1f, 0.3f)), 0.95f, back, fly);
                    if (t < 0.12f) Put(o, FxShape.Shadow, FxRamp.Smoke, 12, 0, 0, -1, 0.5f * fly, 0, true);
                    if (In(t, 0.06f, 0.4f)) HunterPiece(o, HunterHide, SkillFxArt.HunterNoose + 1, 19, 0, 0, 1 - U(t, 0.26f, 0.4f), 0, far > 10 ? (float)Math.Atan2(ay, ax) * Deg : 0);
                    Warmth(o, HunterHide, t, 0.1f, 0.3f, 72, 0, 0, 0.7f);
                    HunterLow(o, t, 0.12f, 0, -1, 15, seed, 6, 0.5f);
                    HunterBits(o, 3, t, 0.12f, 0.28f, 6, 18, seed + 2, 0, 0, 5, 360, 0, 6);
                    if (In(t, 0.2f, 0.34f)) Put(o, FxShape.Glint, HunterHide, 7, 1, 7, 1, 1 - U(t, 0.27f, 0.34f));
                    return 0.45f;
                }
                case LaidBear:
                    // Forced open against its springs, and there it stays.
                    HunterJaws(o, HunterHide, t, 0, 0.22f, false, 0.34f, 0.01f, 30, 0, -1, 1 - U(t, 0.26f, 0.34f));
                    HunterLow(o, t, 0.05f, -12, -2, 7, seed, 3, 0.45f);
                    HunterLow(o, t, 0.05f, 12, -2, 7, seed + 1, 3, 0.45f);
                    // Steel grates over the springs: sparks at either hinge.
                    Warmth(o, HunterIron, t, 0.02f, 0.34f, 80, 0, -1, 0.5f);
                    for (int k = -1; k < 2; k += 2) Burning(o, HunterIron, 5, t, 0.08f, 28, seed + 3 + k, 14 * k, 1, 110, k > 0 ? 35 : 145);
                    return 0.4f;
                case LaidBlast:
                    // Only the fuse on the pan is lit.
                    HunterLow(o, t, 0.05f, 0, -1, 9, seed, 4, 0.45f);
                    for (int i = 0; i < 2; i++) FxLayers.Embers(o, FxRamp.Powder, 3, t, 0.15f + 0.09f * i, 6, seed + i, 0, 4, 80, 90, 0.2f);
                    if (In(t, 0.24f, 0.8f))
                    {
                        Put(o, FxShape.Glint, FxRamp.Powder, (int)(t * 16) % 2 == 0 ? 7 : 5, 1, 0, 4, 1 - U(t, 0.6f, 0.8f));
                        FxLayers.Light(o, FxRamp.Powder, 12, 0.3f * (1 - U(t, 0.6f, 0.8f)), 0, 4);
                    }
                    return 0.85f;
                case LaidDecoy:
                    // Its hat comes down last; the dust is over as soon as the post is in.
                    if (t < 0.24f)
                    {
                        float up = 26 * (1 - U(t, 0, 0.16f)), a = 0.8f * (1 - U(t, 0.12f, 0.24f));
                        Put(o, FxShape.Streak, HunterHide, 18, 2, 0, 23 + up, a);
                        Put(o, FxShape.Blob, HunterHide, 8, 1, 0, 26 + up, a);
                    }
                    Warmth(o, HunterHide, t, 0.05f, 0.3f, 88, 0, 0, 0.75f);
                    HunterLow(o, t, 0.06f, 0, 0, 17, seed, 7, 0.55f);
                    FxLayers.Rubble(o, HunterDust, 4, t, 0.05f, 24, seed + 1);
                    return 0.36f;
                default:
                {
                    // A fence: a stake at either end, then the briar run in from both to the middle; the dust goes out along the
                    // feet of it from the middle to its ends, one foot after another.
                    float half = c.Length / 2, wx = (float)Math.Cos(c.Dir), wy = (float)Math.Sin(c.Dir), run = Out(U(t, 0.05f, 0.24f)), a = 1 - U(t, 0.4f, 0.6f);
                    for (int side = -1; side < 2; side += 2)
                    {
                        float ex = wx * half * side, ey = wy * half * side;
                        HunterRope(o, ex, ey + 9, 0, 9, 3, a, 0, run, false);
                        if (In(t, 0.01f, 0.14f)) Put(o, FxShape.Glint, HunterHide, 9, 2, ex, ey + 14, 1 - U(t, 0.07f, 0.14f));
                        HunterLow(o, t, 0.02f, ex, ey, 12, seed + side, 5, 0.5f);
                        Warmth(o, HunterHide, t, 0.01f, 0.34f, 88, ex, ey, 0.8f);
                        FxLayers.Rubble(o, HunterDust, 3, t, 0.01f, 22, seed + 4 + side, ex, ey);
                    }
                    Warmth(o, HunterHide, t, 0.2f, 0.34f, 120, 0, 0, 0.7f);
                    int feet = Math.Max(2, (int)Math.Round(c.Length / 11f));
                    for (int i = 1; i < feet; i++)
                    {
                        float off = (float)i / feet - 0.5f;
                        HunterLow(o, t, 0.1f + 0.5f * Math.Abs(off), wx * c.Length * off, wy * c.Length * off, 9, seed + i, 3, 0.45f);
                        // Thorns snap up along it as the briar is hauled tight.
                        HunterBits(o, 2, t, 0.1f + 0.5f * Math.Abs(off), 0.34f, 3, 20, seed + 20 + i, wx * c.Length * off, wy * c.Length * off + 6, 9, 150, 90, 6);
                    }
                    return 0.7f;
                }
            }
        }

        // ---- in flight ----

        static float HunterShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), speed = c.Span > 0 ? c.Length / c.Span : 320, come = Math.Max(6, speed * t);
            switch (skill)
            {
                case "hunters_shot":
                {
                    // The head is the bright thing: a dark edge about it, so three over one body are still three. The shaft
                    // behind is short, and its tail goes out from the bow's end first.
                    Put(o, FxShape.OfHunter, HunterIron, 12, SkillFxArt.HunterScrap + SkillFxArt.ScrapTooth, 0, 0, 1, face);
                    for (int side = -1; side < 2; side += 2) Put(o, FxShape.Shard, HunterIron, 7, 0, -dx * 4 - dy * side * 3, -dy * 4 + dx * side * 3, 1, face + 180 - 32 * side);
                    for (int i = 0; i < 5; i++)
                    {
                        float back = 11 + 9 * i;
                        if (back + 4 < come) Put(o, FxShape.Streak, i == 0 ? HunterIron : HunterHide, 11 - i, i < 2 ? 2 : 1, -dx * back, -dy * back, 0.9f - 0.17f * i, face);
                    }
                    // Sparks shed off the head, and its light running along the floor under it.
                    for (int i = 0; i < 4; i++)
                    {
                        float u = Frac(t * 6 + i * 0.25f), off = (i % 2 == 0 ? 1 : -1) * (2 + 6 * u);
                        if (8 + 30 * u < come) Put(o, FxShape.Dot, HunterIron, u < 0.5f ? 2 : 1, 2, -dx * (8 + 30 * u) - dy * off, -dy * (8 + 30 * u) + dx * off, 1 - u);
                    }
                    Lit(o, HunterHide, 64, -dx * 6, -3 - dy * 6, 0.8f);
                    FxLayers.Light(o, HunterIron, 24, 0.4f);
                    return 0;
                }
                case "net_throw":
                {
                    // It opens as it goes, narrow: two weights lead it and the mesh is folded behind them. It is only as wide as
                    // it will be when it is down.
                    float open = U(t, 0.02f, 0.3f), size = 24 + 20 * Out(open);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNet + (open < 0.12f ? SkillFxArt.NetRolled : SkillFxArt.NetFlies), size, 0, 2 * Sin(t * 900), 1, 0, face + 4 * Sin(t * 1100), false);
                    // Its light runs over the floor beneath, and knots shake loose behind.
                    Lit(o, HunterHide, 88, 0, -6, 0.6f);
                    for (int i = 0; i < 4; i++)
                    {
                        float u = Frac(t * 5 + i * 0.25f), off = (i % 2 == 0 ? 1 : -1) * (5 + 8 * u), behind = size * 0.4f + 26 * u;
                        if (behind < come) Put(o, FxShape.Dot, HunterHide, u < 0.5f ? 3 : 2, 1, -dx * behind - dy * off, -dy * behind + dx * off, 1 - u);
                    }
                    for (int side = -1; side < 2; side += 2)
                    {
                        float ahead = size * 0.46f, wide = size * 0.15f;
                        Put(o, FxShape.Dot, HunterIron, 4, 2, dx * ahead - dy * side * wide, dy * ahead + dx * side * wide, 1);
                        if (come > 22) Put(o, FxShape.Streak, HunterHide, 10, 1, -dx * (size * 0.5f) - dy * side * 4, -dy * (size * 0.5f) + dx * side * 4, 0.55f, face);
                    }
                    return 0;
                }
                default:
                    return -1;
            }
        }

        // ---- what it does to them ----

        static float HunterHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(8, c.Radius), face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            switch (skill)
            {
                case "snare":
                {
                    // The loop that lay there is drawn tight where it lay, its free end in toward the knot; only dust goes out.
                    int step = t < 0.04f ? 1 : t < 0.09f ? 2 : 3;
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNoose + step, 32, 0, 1, 1, U(t, 0.4f, 0.62f), 0, true, t < 0.1f ? 0xFFFFFFu : HunterFar);
                    // The free end goes in through the knot.
                    if (t < 0.16f) HunterRope(o, R * (1.5f - 0.6f * U(t, 0, 0.1f)), 1, R * 0.3f, 1, 0, 1 - U(t, 0.1f, 0.16f));
                    if (In(t, 0.1f, 0.22f)) Put(o, FxShape.Glint, HunterHide, 9, 2, R * 0.55f, 2, 1 - U(t, 0.15f, 0.22f));
                    HunterLow(o, t, 0.1f, 0, 0, R * 0.9f, seed, 6);
                    // Hauled tight: what lay round it jumps away from it, and the floor about it, not under it, is lit.
                    Warmth(o, HunterHide, t, 0.08f, 0.42f, Math.Max(120, R * 6), 0, 0, 1, true);
                    Roller(o, HunterDust, 8, t, 0.1f, 0.5f, R * 0.9f, R + 20, 11, seed + 2, alpha: 0.7f);
                    HunterBits(o, 7, t, 0.1f, 0.42f, R, R + 30, seed + 3, 0, 2, 10, 360, 0, 6);
                    Burning(o, HunterHide, 8, t, 0.1f, R + 32, seed + 4, 0, 2);
                    return 0.64f;
                }
                case "bear_trap":
                {
                    // The two jaws fold up about the hinges at either side and meet, once. No wider than what they bite.
                    float size = 2 * R * 1.06f, gone = U(t, 0.42f, 0.8f);
                    HunterStands(o, HunterHide, SkillFxArt.HunterHoop + (t < 0.02f ? 0 : t < 0.04f ? 1 : t < 0.065f ? 2 : 3), size, 0, -3, 1, gone, false, t < 0.16f ? 0xFFFFFFu : HunterFar);
                    for (int k = -1; k < 2; k += 2) FxLayers.Embers(o, HunterIron, 4, t, 0.065f, 9, seed + k, k * R * 0.95f, 1, 80, k > 0 ? 20 : 160, 0.2f);
                    if (In(t, 0.06f, 0.14f)) Put(o, FxShape.Glint, HunterIron, 11, 2, 0, R * 0.55f, 1 - U(t, 0.1f, 0.14f));
                    HunterDrops(o, t, 0.08f, 5, R * 0.6f, 7, seed);
                    HunterLow(o, t, 0.06f, 0, -2, R, seed, 4);
                    // Iron on iron: a fan of sparks off both hinges, the floor round it white for an instant, and clods kicked out.
                    Warmth(o, HunterIron, t, 0.05f, 0.44f, Math.Max(136, R * 6), 0, 0, 1, true);
                    for (int k = -1; k < 2; k += 2) Burning(o, FxRamp.Powder, 9, t, 0.065f, 54, seed + 5 + k, k * R * 0.95f, 2, 110, k > 0 ? 25 : 155);
                    Roller(o, HunterDust, 8, t, 0.065f, 0.5f, R, R + 22, 12, seed + 7, alpha: 0.7f);
                    FxLayers.Rubble(o, HunterDust, 6, t, 0.06f, R + 28, seed + 8);
                    Quake(o, t, 0.06f, 0.16f);
                    return 0.82f;
                }
                case "hunters_shot":
                    // In, and out on the far side: the feathers go on past the body, and nothing comes back.
                    if (t < 0.08f) Put(o, FxShape.Glint, HunterIron, t < 0.04f ? 17 : 11, 2, 0, 0, 1);
                    Warmth(o, HunterHide, t, 0, 0.36f, 112, 0, -3, 1);
                    Burning(o, HunterIron, 8, t, 0, 30, seed, 0, 0, 70, face);
                    if (t < 0.22f)
                    {
                        float on = 4 + 24 * Out(U(t, 0, 0.22f)), a = 1 - U(t, 0.1f, 0.22f);
                        Put(o, FxShape.Streak, HunterHide, 10, 2, dx * on, dy * on, a, face);
                        for (int side = -1; side < 2; side += 2) Put(o, FxShape.Shard, HunterHide, 7, 0, dx * (on - 4) - dy * side * 3, dy * (on - 4) + dx * side * 3, a, face + 180 - 24 * side);
                    }
                    HunterBits(o, 2, t, 0.02f, 0.28f, 4, 18, seed, 0, 0, 4, 50, face, 6);
                    return 0.36f;
                case "net_throw":
                {
                    // The weights open from the middle to the real edge and touch down there, and the mesh between them settles after.
                    const float down = 0.12f;
                    float open = Out(U(t, 0, down)), size = R * 208 / 92 * (0.35f + 0.65f * open), gone = U(t, 0.6f, 0.92f);
                    // The floor round it lit as it comes down, under the mesh so that every cord still shows.
                    Warmth(o, HunterHide, t, down - 0.04f, 0.46f, R * 4, 0, 0, 1, true);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNet + (t < 0.3f ? SkillFxArt.NetOpen : SkillFxArt.NetFallen), size, 0, t < down ? 5 * (1 - open) : t < 0.3f ? 2 * (1 - U(t, down, 0.3f)) : 0, 0.95f, gone, 0, true);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30, far = R * (0.35f + 0.65f * open), sink = 2.5f * U(t, 0.5f, 0.62f);
                        // The heavy things go first when it is taken up, too.
                        if (t < 0.92f) Put(o, FxShape.Dot, HunterIron, 4, t < 0.2f ? 2 : 1, Cos(a) * far, Sin(a) * far - sink, 1 - U(t, 0.62f, 0.9f), 0, true);
                        if (i % 2 == 0) HunterLow(o, t, down, Cos(a) * R, Sin(a) * R, 4, seed + i, 2, 0.45f);
                        if (i % 3 == 0) Burning(o, HunterIron, 3, t, down, 24, seed + 30 + i, Cos(a) * R, Sin(a) * R, 100, a);
                    }
                    // All the weights down at once: dust rolled out from under its edge.
                    Roller(o, HunterDust, 12, t, down, 0.5f, R, R + 22, 11, seed + 5, alpha: 0.65f);
                    FxLayers.Rubble(o, HunterDust, 6, t, down, R + 24, seed + 6);
                    return 0.94f;
                }
                case "decoy":
                {
                    float blast = FxLayers.Blast(o, t, R, HunterHide, seed, 8, 4, true, 0.9f);
                    Warmth(o, FxRamp.Powder, t, 0, 0.5f, R * 4.4f, 0, 0, 1);
                    if (t < 0.12f) Put(o, FxShape.Rays, FxRamp.Powder, SkillFxArt.Wide(R * 2.6f), seed & 3, 0, 2, 0.85f * (1 - U(t, 0.04f, 0.12f)), 0, true);
                    Burning(o, FxRamp.Powder, 12, t, 0.02f, R * 1.6f, seed + 4, 0, 5);
                    HunterBits(o, 12, t, 0.02f, 0.64f, 4, R * 1.5f, seed + 3, 0, 8, 22);
                    // Its bell, thrown up.
                    if (In(t, 0.03f, 0.7f))
                    {
                        float u = U(t, 0.03f, 0.7f);
                        Put(o, FxShape.Glint, FxRamp.Gold, 7, (int)(t * 24) & 1, R * 0.5f * u, 14 + 120 * u * (1 - u), 1 - u * u, 700 * u);
                    }
                    return Math.Max(blast, 0.9f);
                }
                case "blast_trap":
                {
                    // White, then fire, then smoke. The edge is the real reach, and the fire gets to it in many tongues, not as a band.
                    Warmth(o, FxRamp.Powder, t, 0, 0.6f, R * 4.6f, 0, 0, 1);
                    if (t < 0.12f) Put(o, FxShape.Rays, FxRamp.Powder, SkillFxArt.Wide(R * 3), seed & 3, 0, 2, 0.9f * (1 - U(t, 0.04f, 0.12f)), 0, true);
                    FxLayers.Splits(o, FxRamp.Powder, 7, t, 0.02f, 1.1f, R * 1.15f, seed);
                    FxLayers.Ball(o, FxRamp.Powder, t, 0, R * 0.78f, seed, 0, 2);
                    // Two more go off in the first one's fire, each to a side, both inside the reach.
                    for (int k = 0; k < 2; k++)
                    {
                        float a = 40 + 180 * k + 60 * Rnd(seed, k, 873);
                        FxLayers.Ball(o, FxRamp.Powder, t, 0.03f + 0.03f * k, R * 0.34f, seed + k + 1, Cos(a) * R * 0.6f, 2 + Sin(a) * R * 0.5f);
                    }
                    HunterTongues(o, t, 0.03f, R, 13, seed);
                    Burning(o, FxRamp.Powder, 18, t, 0.03f, R * 1.5f, seed, 0, 4);
                    FxLayers.Rubble(o, HunterDust, 6, t, 0.04f, R * 1.1f, seed);
                    FxLayers.Pall(o, t, 0.2f, R * 0.8f, 0, 4);
                    FxLayers.Plumes(o, 6, t, 0.26f, R * 0.9f, seed, 0, 10, ground: true);
                    FxLayers.Scorch(o, t, 0.12f, 1.2f, R, seed);
                    if (t < 0.4f) FxLayers.Light(o, FxRamp.Powder, R * 1.5f, 0.8f * (1 - U(t, 0.06f, 0.4f)), 0, 2);
                    Quake(o, t, 0, 0.3f);
                    return 1.2f;
                }
                case "drive_hunt":
                    HunterBite(t, o, R, seed);
                    return 0.75f;
                default:
                    return -1;
            }
        }

        // Fire out to the edge in separate tongues, each its own length until all have been as far as the reach; then they
        // die back from the middle.
        static void HunterTongues(List<FxStamp> o, float t, float from, float R, int count, int seed)
        {
            if (!In(t, from, from + 0.34f)) return;
            for (int i = 0; i < count; i++)
            {
                float way = (i + 0.6f * Rnd(seed, i, 871)) / count * 360, late = 0.05f * Rnd(seed, i, 872), u = U(t, from + late, from + late + 0.1f), cool = U(t, from + 0.14f, from + 0.34f), far = R * Out(u);
                if (u <= 0) continue;
                float long_ = Math.Max(8, (far - R * 0.3f) * (1 - cool)), mid = far - long_ / 2;
                Put(o, FxShape.Streak, FxRamp.Powder, (int)long_, cool < 0.5f ? 2 : 1, Cos(way) * mid, 1 + Sin(way) * mid, 1 - cool, way);
                Put(o, FxShape.Shard, FxRamp.Powder, cool < 0.5f ? 9 : 6, 1, Cos(way) * (far - 4), 1 + Sin(way) * (far - 4), 1 - cool, way, false, cool < 0.3f ? 0xFFC060u : 0xE07830u);
            }
        }

        // Dark drops that fall from where the teeth are in.
        static void HunterDrops(List<FxStamp> o, float t, float from, int count, float wide, float high, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + 0.05f * i, x = (Rnd(seed, i, 881) - 0.5f) * 2 * wide, u = U(t, at, at + 0.16f);
                if (!In(t, at, at + 0.5f)) continue;
                Put(o, FxShape.Dot, HunterIron, u < 1 ? 3 : 2, 2, x, high * (1 - u * u) - 1, 1 - U(t, at + 0.3f, at + 0.5f), 0, u >= 1, HunterBlood);
            }
        }

        // ---- while it lasts ----

        static float HunterLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "hunting_instinct") return -1;
            // A little gold where a boot has just come down, left and right by turns, and as it leaves the string. Nothing circles.
            const float stride = 0.34f;
            int step = (int)(t / stride);
            float u = Frac(t / stride), side = (step & 1) == 0 ? 4 : -4;
            Put(o, Sg, HunterHide, 1, SkillFxArt.SignStep, side, -1, 0.8f * (1 - u), 0, true);
            if (u < 0.5f) Put(o, FxShape.Streak, FxRamp.Gold, 6, 1, side, 1, 0.8f * (1 - 2 * u), 0, true);
            // Let go: the string's own line in gold across the bow's end, closing on the grip and gone. It stays off the arrow's way.
            if (c.Mark > 0)
            {
                Lit(o, FxRamp.Gold, 88, (float)Math.Cos(c.Dir) * 22, (float)Math.Sin(c.Dir) * 22, 0.7f * c.Mark);
                float way = c.Dir * Deg, far = 11 - 3 * (1 - c.Mark), x = Cos(way) * far, y = Body + Sin(way) * far, half = 2 + 4 * c.Mark;
                for (int k = -1; k < 2; k += 2) Put(o, FxShape.Streak, FxRamp.Gold, 6, 0, x - Sin(way) * half * k, y + Cos(way) * half * k, 0.9f * c.Mark, way + 90 - 16 * k);
            }
            return 0;
        }
    }
}
