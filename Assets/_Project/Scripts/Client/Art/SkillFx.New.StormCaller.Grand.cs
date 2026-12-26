using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the storm caller's effects (Docs/PlayerMotion.md 4): laid before the bolts themselves, so what is
    // fine is seen over what is wide. Light with a body here is always one of the class's own: trunks out of the sky,
    // trees burnt into the floor, rings made of bolts; never a smooth wave (the fire mage's) nor a round light alone.
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        // A trunk as thick as an arm with its branches: on, a blink off, on again as another, then its violet path in pieces.
        // Turn swings it round its foot: 0 straight up, else its foot leads where (turn - 90) points.
        static void StormTrunk(List<FxStamp> o, float t, float from, float x, float y, float height, int seed, float hold = 0, float turn = 0, bool ground = false, float alpha = 1)
        {
            float age = t - from;
            if (!In(age, 0, 0.6f + hold)) return;
            int spent, variant = seed + (int)(age * 14);
            var ramp = FxRamp.Bolt;
            if (age < 0.07f + hold) spent = age > 0.07f && Rnd(seed, StormCallerTick(t), 301) < 0.3f ? 1 : 0;
            else if (age < 0.09f + hold) return;
            else if (age < 0.16f + hold) spent = 0;
            else
            {
                age -= hold;
                variant = seed + 2;
                ramp = age < 0.22f ? FxRamp.Bolt : FxRamp.Violet;
                spent = age < 0.36f ? 1 : age < 0.48f ? 2 : 3;
            }
            int size = SkillFxArt.Wide(height);
            Put(o, FxShape.OfStormCaller, ramp, size, SkillFxArt.StormFrame(SkillFxArt.StormTrunk, variant, spent), x - Sin(turn) * size / 2, y + Cos(turn) * size / 2, alpha, turn, ground);
        }

        // The tree it burns into the floor: blazing, then violet, then the last of it going out branch by branch.
        static void StormTree(List<FxStamp> o, float t, float from, float x, float y, float size, int seed, float life = 0.9f, float alpha = 1)
        {
            float age = t - from;
            if (!In(age, 0, life)) return;
            float u = age / life;
            int spent = age < 0.06f || In(age, 0.09f, 0.15f) ? 0 : u < 0.6f ? 1 : u < 0.8f ? 2 : 3;
            int wide = SkillFxArt.Wide(size * (age < 0.05f ? 0.7f : 1));
            Put(o, FxShape.OfStormCaller, age < 0.22f ? FxRamp.Bolt : FxRamp.Violet, wide, SkillFxArt.StormFrame(SkillFxArt.StormTree, seed, spent), x, y, alpha * (u < 0.7f ? 1 : 1 - (u - 0.7f) * 2), 0, true);
        }

        // A ring made of bolts, opening fast to its reach and falling to pieces there.
        static void StormRing(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x, float y, int seed, bool ground = true, float start = 0.25f, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int spent = u < 0.45f ? 0 : u < 0.65f ? 1 : u < 0.85f ? 2 : 3;
            Put(o, FxShape.OfStormCaller, ramp, SkillFxArt.Wide(2 * R * (start + (1 - start) * Out(U(u, 0, 0.6f)))), SkillFxArt.StormFrame(SkillFxArt.StormRing, seed + (int)(t * 12), spent), x, y, alpha * (u < 0.6f ? 1 : 1.75f * (1 - u) + 0.3f), 0, ground);
        }

        // Where a great bolt goes in: its tree, its burst of light, its light on the floor, bits thrown out.
        static void StormBlow(List<FxStamp> o, float t, float from, float x, float y, float size, int seed, float tree = 0.9f)
        {
            Aura(o, FxRamp.Violet, size * 1.5f, x, y, 0.95f * (1 - U(t, from + 0.12f, from + 0.6f)) * (t >= from ? 1 : 0), true, true);
            StormTree(o, t, from, x, y, size, seed, tree);
            Flare(o, FxRamp.Bolt, t, from, 0.26f, size * 0.8f, x, y, seed);
            Spray(o, FxRamp.Bolt, SkillFxArt.Outward, t, from + 0.03f, 0.4f, size * 1.15f, x, y, seed);
        }

        // Banks of thundercloud: dark, and burning from within for as long as the light says (0 to 1).
        static void StormBank(List<FxStamp> o, float x, float y, float width, int variant, int worn, float light, float alpha, bool ground)
        {
            Bank(o, FxRamp.Violet, width, x, y, variant, worn, alpha, ground, light > 0);
            if (light > 0.5f || alpha <= 0) return;
            var last = o[o.Count - 1];
            last.Tint = ground ? 0x57507Au : 0x6A6488u;
            o[o.Count - 1] = last;
        }

        // ---- a skill's great layer ----

        static void StormCallerGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg, R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "chain_lightning":
                {
                    var (sx, sy) = StormCallerHand("chain", c, HeroArt.StormCallerHold.Stone);
                    Aura(o, FxRamp.Violet, 160, sx, 2, 0.9f * (1 - U(t, 0.12f, 0.5f)) * U(t, 0.02f, 0.05f), true, true);
                    StormTree(o, t, 0.05f, 0, 0, 80, seed, 0.6f);
                    StormRing(o, FxRamp.Bolt, t, 0.05f, 0.3f, 42, sx, sy, seed);
                    Flare(o, FxRamp.Bolt, t, 0.05f, 0.24f, 88, sx, sy, seed);
                    StormTrunk(o, t, 0.05f, sx + dx * 72, sy + dy * 72, 72, seed, 0, way + 90);
                    Spray(o, FxRamp.Bolt, SkillFxArt.Outward, t, 0.06f, 0.36f, 104, sx + dx * 14, sy + dy * 14, seed);
                    break;
                }
                case "static_charge":
                {
                    Aura(o, FxRamp.Violet, 144, 0, 0, 0.9f * U(t, 0, 0.08f) * (1 - U(t, 0.4f, 0.78f)), true, true);
                    StormBlow(o, t, 0.09f, 0, 0, 96, seed, 0.7f);
                    StormTrunk(o, t, 0.09f, 0, 2, 128, seed);
                    StormRing(o, FxRamp.Violet, t, 0.12f, 0.36f, 44, 0, 2, seed + 1);
                    StormRing(o, FxRamp.Bolt, t, 0.34f, 0.32f, 26, 0, Body, seed + 2, false, 1.6f);
                    Drift(o, FxRamp.Bolt, SkillFxArt.Motes, t, 0.12f, 0.8f, 72, 34, 0, 12, 1, 0.5f);
                    break;
                }
                case "lightning_leap":
                {
                    float L = c.Length, sx = -dx * L, sy = -dy * L;
                    StormBlow(o, t, 0.03f, 0, 0, 104, seed, 0.76f);
                    StormTree(o, t, 0, sx, sy, 72, seed + 1, 0.6f);
                    StormTrunk(o, t, 0, 0, 4, Math.Max(48, L + 16), seed, 0.05f, way + 90);
                    StormTrunk(o, t, 0.05f, 0, 2, 112, seed + 2);
                    StormRing(o, FxRamp.Violet, t, 0, 0.3f, 30, sx, sy, seed);
                    StormRing(o, FxRamp.Bolt, t, 0.05f, 0.36f, 50, 0, 0, seed + 1);
                    break;
                }
                case "thunderclap":
                {
                    var (hx, hy) = StormCallerHand("clap", c, HeroArt.StormCallerHold.Both);
                    Tide(o, FxRamp.Violet, t, 0.06f, 0.4f, 0.3f);
                    Quake(o, t, 0.07f, 0.2f);
                    StormBlow(o, t, 0.06f, 0, 0, 2 * R + 24, seed, 0.8f);
                    Flare(o, FxRamp.Bolt, t, 0.06f, 0.24f, 120, hx, hy, seed + 1);
                    StormRing(o, FxRamp.Bolt, t, 0.07f, 0.4f, R * 1.12f, 0, 0, seed);
                    StormRing(o, FxRamp.Violet, t, 0.16f, 0.44f, R * 1.5f, 0, 0, seed + 1);
                    Roller(o, FxRamp.Smoke, 8, t, 0.1f, 0.6f, 14, R * 1.2f, 36, seed, 0, 0, 0.8f);
                    for (int i = 0; i < 4; i++) StormTrunk(o, t, 0.09f + 0.025f * i, Cos(45 + i * 90 + seed % 30) * R * 0.9f, Sin(45 + i * 90 + seed % 30) * R * 0.75f, 104, seed + i);
                    break;
                }
                case "overload":
                {
                    float r = Math.Min(R, 104);
                    Night(o, FxRamp.Violet, t, 0, 0.07f, 0.5f, 0.5f, 0.34f);
                    Quake(o, t, 0.07f, 0.15f);
                    Quake(o, t, 0.44f, 0.22f);
                    Aura(o, FxRamp.Violet, 2.4f * r, 0, 0, 0.85f * U(t, 0.05f, 0.12f) * (1 - U(t, 0.55f, 1f)), true);
                    StormTree(o, t, 0.08f, 0, 0, 2 * r, seed, 0.38f);
                    StormTree(o, t, 0.44f, 0, 0, 2 * r, seed + 1, 0.62f);
                    StormRing(o, FxRamp.Bolt, t, 0.08f, 0.38f, r, 0, 0, seed);
                    StormRing(o, FxRamp.Violet, t, 0.44f, 0.42f, r * 1.1f, 0, 0, seed + 2);
                    Flare(o, FxRamp.Bolt, t, 0.07f, 0.26f, 136, 0, 4, seed);
                    Spray(o, FxRamp.Bolt, SkillFxArt.Outward, t, 0.45f, 0.45f, 2.1f * r, 0, 0, seed);
                    for (int i = 0; i < 5; i++) StormTrunk(o, t, 0.43f + 0.02f * i, Cos(i * 72 + seed % 40) * r * 0.66f, Sin(i * 72 + seed % 40) * r * 0.55f, 128, seed + i);
                    Drift(o, FxRamp.Bolt, SkillFxArt.Motes, t, 0.2f, 1.1f, 1.7f * r, 26, 0, 4);
                    break;
                }
                case "ball_lightning":
                {
                    var (px, py) = StormCallerHand("ball", c, HeroArt.StormCallerHold.Both);
                    Night(o, FxRamp.Violet, t, 0, 0.09f, 0.45f, 0.35f, 0.46f);
                    Aura(o, FxRamp.Violet, 160, px, 2, U(t, 0, 0.07f) * (1 - U(t, 0.15f, 0.6f)), true, true);
                    StormRing(o, FxRamp.Bolt, t, 0, 0.09f, 40, px, py, seed, false, 1.4f);
                    StormTree(o, t, 0.09f, -dx * 6, -dy * 6, 128, seed, 0.75f);
                    Flare(o, FxRamp.Bolt, t, 0.08f, 0.28f, 144, px, py, seed);
                    StormRing(o, FxRamp.Violet, t, 0.09f, 0.44f, 66, px, py, seed + 1);
                    Roller(o, FxRamp.Smoke, 7, t, 0.09f, 0.6f, 10, 52, 40, seed, 0, 0, 0.8f);
                    Spray(o, FxRamp.Violet, SkillFxArt.Outward, t, 0.09f, 0.45f, 136, px, py, seed);
                    break;
                }
                case "storm_mantle":
                {
                    Night(o, FxRamp.Violet, t, 0, 0.12f, 0.55f, 0.45f, 0.36f);
                    Quake(o, t, 0.37f, 0.2f);
                    Aura(o, FxRamp.Violet, 176, 0, 0, U(t, 0.05f, 0.3f) * (1 - U(t, 0.6f, 1f)), true, true);
                    // The storm itself wound round them, high and wide and then tight.
                    if (t < 0.95f)
                        for (int i = 0; i < 6; i++)
                        {
                            float a = way + i * 60 - 560 * Out(U(t, 0, 0.6f)) - 80 * t, wide = 62 - 34 * U(t, 0.1f, 0.4f) + 34 * U(t, 0.42f, 0.95f), y = 16 - 14 * U(t, 0.1f, 0.4f) + Sin(a) * wide * 0.5f;
                            StormBank(o, Cos(a) * wide, y, 60, i, (int)(3.9f * U(t, 0.4f, 0.95f)), In(t, 0.35f, 0.5f) || (StormCallerTick(t) + i) % 5 == 0 ? 1 : 0, U(t, 0, 0.08f) * (1 - 0.5f * U(t, 0.5f, 0.95f)), Sin(a) > -0.2f || t > 0.42f);
                        }
                    StormBlow(o, t, 0.36f, 0, 0, 144, seed, 0.7f);
                    StormTrunk(o, t, 0.36f, 0, 2, 208, seed);
                    StormRing(o, FxRamp.Bolt, t, 0.37f, 0.4f, 60, 0, 0, seed);
                    StormRing(o, FxRamp.Violet, t, 0.45f, 0.46f, 88, 0, 0, seed + 1);
                    Drift(o, FxRamp.Bolt, SkillFxArt.Motes, t, 0.4f, 1.05f, 104, 34, 0, 10);
                    break;
                }
                case "current_chain":
                {
                    var (bx, by) = StormCallerHand("bind", c, HeroArt.StormCallerHold.Stone);
                    float gx = dx * 52, gy = dy * 52 - c.Lift;
                    Night(o, FxRamp.Violet, t, 0, 0.1f, 0.85f, 0.45f, 0.42f);
                    Quake(o, t, 0.24f, 0.2f);
                    Quake(o, t, 0.95f, 0.25f);
                    Aura(o, FxRamp.Violet, 208, gx, gy, U(t, 0.08f, 0.16f) * (0.8f + 0.2f * Rnd(seed, StormCallerTick(t), 302)) * (1 - U(t, 1f, 1.3f)), true);
                    StormTrunk(o, t, 0.03f, gx, gy + 4, 60, seed, 0.05f, way + 90);
                    StormBlow(o, t, 0.1f, gx, gy, 144, seed, 0.6f);
                    StormRing(o, FxRamp.Bolt, t, 0.1f, 0.36f, 72, gx, gy, seed);
                    // The cage: it keeps going round and drawing in until it all lets go.
                    for (int k = 0; k < 3; k++) StormRing(o, k == 1 ? FxRamp.Bolt : FxRamp.Violet, t, 0.34f + 0.2f * k, 0.24f, 40, gx, gy, seed + k, true, 1.7f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = way + 45 + i * 90, x = gx + Cos(a) * 40, y = gy + Sin(a) * 32;
                        StormTrunk(o, t, 0.2f + 0.025f * i, x, y, 160, seed + i);
                        StormTree(o, t, 0.2f + 0.025f * i, x, y, 56, seed + i, 0.5f);
                    }
                    StormBlow(o, t, 0.95f, gx, gy, 176, seed + 1, 0.4f);
                    StormTrunk(o, t, 0.94f, gx, gy, 208, seed + 5);
                    StormRing(o, FxRamp.Bolt, t, 0.95f, 0.38f, 100, gx, gy, seed + 3);
                    Drift(o, FxRamp.Violet, SkillFxArt.Motes, t, 0.3f, 1.3f, 120, 30, gx, gy + 6);
                    break;
                }
                case "lightning_rod":
                {
                    var (sx, sy) = StormCallerHand("rod", c, HeroArt.StormCallerHold.Stone);
                    sy = Math.Min(sy, dy * 14 + 1);
                    Night(o, FxRamp.Violet, t, 0, 0.08f, 0.8f, 0.5f, 0.46f);
                    Blaze(o, FxRamp.Bolt, t, 0.09f, 0.2f);
                    Quake(o, t, 0.09f, 0.25f, 0.12f);
                    Aura(o, FxRamp.Violet, 256, sx, sy, U(t, 0.08f, 0.12f) * (1 - U(t, 0.6f, 1.25f)), true);
                    StormBlow(o, t, 0.09f, sx, sy, 208, seed, 1.2f);
                    for (int i = 0; i < 2; i++) StormRing(o, i == 0 ? FxRamp.Bolt : FxRamp.Violet, t, 0.1f + 0.1f * i, 0.5f, 90 + 44 * i, sx, sy, seed + i);
                    for (int i = 0; i < 2; i++) StormRing(o, i == 0 ? FxRamp.Violet : FxRamp.Bolt, t, 0.5f + 0.18f * i, 0.32f, 26, sx, sy, seed + 4 + i, true, 2.6f);
                    Roller(o, FxRamp.Smoke, 9, t, 0.12f, 0.8f, 20, 92, 56, seed, sx, sy, 0.8f);
                    // The cloud it calls, over all their heads, waking from the middle.
                    if (In(t, 0.16f, 1.35f))
                        for (int i = 0; i < 5; i++)
                        {
                            float open = Out(U(t, 0.16f, 0.5f)), left = U(1.35f - t, 0, 0.4f);
                            bool lit = StormCallerBlink(t - 0.34f - 0.2f * (i & 1) - 0.03f * i) > 0;
                            StormBank(o, (i - 2) * 44 * open + 5 * (float)Math.Sin(t * 2 + i), 88 + ((i & 1) == 0 ? 5 : -5), 104, i, (int)((1 - left) * 3.9f), lit ? 1 : 0, 0.95f * U(t, 0.16f, 0.3f), false);
                        }
                    StormTrunk(o, t, 0.09f, sx, sy, 224, seed, 0.06f);
                    StormTrunk(o, t, 0.12f, sx + 2, sy, 208, seed + 1);
                    for (int i = 0; i < 2; i++) StormTrunk(o, t, 0.4f + 0.2f * i, sx + (i == 0 ? -1 : 1) * 62, sy + 8 - 20 * i, 192, seed + 3 + i);
                    break;
                }
                case "static_field":
                {
                    Night(o, FxRamp.Violet, t, 0, 0.1f, 0.85f, 0.45f, 0.42f);
                    Quake(o, t, 0.09f, 0.22f, 0.12f);
                    Aura(o, FxRamp.Violet, 3.2f * R, 0, 0, U(t, 0.05f, 0.15f) * (1 - U(t, 0.8f, 1.3f)), true);
                    StormBlow(o, t, 0.08f, 0, 0, 2.3f * R, seed, 1.25f);
                    StormRing(o, FxRamp.Bolt, t, 0.09f, 0.42f, R * 1.2f, 0, 0, seed);
                    StormRing(o, FxRamp.Violet, t, 0.2f, 0.5f, R * 1.9f, 0, 0, seed + 1);
                    // The rim stands up: a fence of bolts, going round.
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 40 + seed % 40, at = 0.2f + 0.06f * i;
                        StormTrunk(o, t, at, Cos(a) * R, Sin(a) * R * 0.92f, 88, seed + i, 0, 0, Sin(a) > 0.3f);
                    }
                    Drift(o, FxRamp.Bolt, SkillFxArt.Motes, t, 0.12f, 1.35f, 2.2f * R, 42, 0, 10);
                    Drift(o, FxRamp.Violet, SkillFxArt.Shards, t, 0.2f, 1.3f, 2 * R, 30, 0, 8, 0.9f, 0.9f);
                    break;
                }
                case "thunderfall":
                {
                    Night(o, FxRamp.Violet, t, 0, 0.12f, 1f, 0.5f, 0.5f);
                    Blaze(o, FxRamp.Bolt, t, 0.62f, 0.2f);
                    // The ceiling of cloud, right across; each stroke wakes a wider piece of it.
                    float open = Out(U(t, 0, 0.34f)), left = U(1.5f - t, 0, 0.4f), woken = 0;
                    for (int k = 0; k < 3; k++) woken = Math.Max(woken, StormCallerBlink(t - (k == 0 ? 0.06f : k == 1 ? 0.33f : 0.62f)) * (k + 1));
                    if (t < 1.5f)
                        for (int i = 0; i < 9; i++)
                        {
                            float off = (i % 5 - 2) * 62 + (i / 5) * 31, x = dx * 18 + off * (0.6f + 0.4f * open) + 6 * (float)Math.Sin(t * 1.6f + i);
                            StormBank(o, x, 92 - 15 * (i / 5) + 22 * (1 - open), 128 - 24 * (i / 5), i, (int)((1 - left) * 3.9f), woken > 0 && Math.Abs(off) < 50 + 45 * woken ? 1 : 0, 0.95f * U(t, 0, 0.12f), false);
                        }
                    for (int k = 0; k < 3; k++)
                    {
                        float at = k == 0 ? 0.06f : k == 1 ? 0.33f : 0.62f;
                        var (hx, hy) = StormCallerHand(k == 1 ? "fall_right" : "fall_left", c, k == 1 ? HeroArt.StormCallerHold.Stone : HeroArt.StormCallerHold.Left);
                        Quake(o, t, at, 0.1f + 0.07f * k);
                        StormTrunk(o, t, at, hx, hy, 96, seed + k);
                        Flare(o, FxRamp.Bolt, t, at, 0.22f, 72 + 24 * k, hx, hy, seed + k);
                        StormTree(o, t, at, 0, 0, 96 + 40 * k, seed + k, 0.5f);
                        StormRing(o, (k & 1) == 0 ? FxRamp.Bolt : FxRamp.Violet, t, at + 0.02f, 0.4f, 60 + 34 * k, 0, 0, seed + k);
                    }
                    break;
                }
            }
        }

        // Where the god's eight drums hang: a horseshoe over its shoulders. Open 1 is in place, more is flung away.
        static (float X, float Y) StormGodDrum(int i, float open, float ax, float ay)
        {
            float a = 200 - i * 220f / 7;
            return (ax + Cos(a) * 108 * open, ay + 26 + Sin(a) * 62 * open);
        }

        // The two of them that a beat of the host's falls on: one of each side.
        static (int One, int Other) StormGodStruck(int beat)
        {
            int one = ((beat * 3) % 8 + 8) % 8;
            return (one, 7 - one);
        }

        // The thunder god itself, as wide as the view, behind the one who called it. The screen goes to night and cloud; the
        // drums crack into place; it stands up out of the bolt with both sticks high and strikes the first beat. Each beat of
        // the host's one arm falls; in the roll both; at the last everything it is burns, and it comes apart into the cloud.
        static void StormCallerGodGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Stamp = 0.42f, Roll = 2.55f, Last = 3.05f, Gone = 4.1f;
            float ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed, tick = StormCallerTick(t), beat = (int)Math.Floor((t - Stamp) / 0.25f);
            var (one, other) = StormGodStruck(beat);
            float since = t - Stamp - beat * 0.25f, hit = t < Stamp ? StormCallerBlink(t - 0.09f) : t < Roll ? 1 - U(since, 0.02f, 0.2f) : t < Last ? (tick & 1) == 0 ? 1 : 0.5f : 1 - U(t, Last + 0.1f, Last + 0.6f);
            Night(o, FxRamp.Violet, t, 0, 0.1f, 3.5f, 0.8f, 0.74f);
            Tide(o, FxRamp.Violet, t, Stamp, 0.35f, 0.4f);
            Tide(o, FxRamp.Violet, t, Last, 0.7f, 0.6f);

            // Cloud boiling up from both sides to behind its shoulders, lit by each stroke.
            float open = Out(U(t, 0.02f, 0.5f)), left = 1 - U(t, Last + 0.35f, 4.3f);
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1 : 1, row = i / 2, x = ax + side * (34 + 40 * row + 90 * (1 - open) + 50 * (1 - left)) + 6 * (float)Math.Sin(t * 1.3f + i), y = ay + (row < 1 ? 84 : 74 - 40 * (row - 1)) + 3 * (float)Math.Sin(t * 1.9f + i * 2);
                bool lit = t < Stamp ? hit > 0 : t < Roll ? since < 0.11f && (beat + i) % 3 == 0 : t < Last ? (tick / 2 + i) % 3 == 0 : t < Last + 0.3f;
                StormBank(o, x, y, 160, i, (int)((1 - left) * 3.9f), lit ? 1 : 0, U(t, 0.02f, 0.2f) * (0.55f + 0.45f * left), true);
            }
            Aura(o, FxRamp.Violet, 288 + 32 * hit, ax, ay + 34, U(t, 0.08f, 0.2f) * (0.55f + 0.45f * hit) * (1 - U(t, Last + 0.5f, Gone)), true);
            if (t >= Stamp && t < Roll && since < 0.16f) Put(o, FxShape.Rays, FxRamp.Violet, 288, (beat & 3) + (since > 0.08f ? 4 : 0), ax, ay + 34, 0.7f * (1 - since / 0.16f), 0, true);

            // The drums, flung off broken at the end.
            float flung = Out(U(t, Last + 0.02f, Last + 0.5f));
            for (int i = 0; i < 8; i++)
            {
                float born = 0.08f + 0.035f * Math.Abs(i - 3.5f);
                if (t < born || t > Last + 0.5f) continue;
                bool struck = t < Stamp ? t < born + 0.07f : t < Roll ? since < 0.12f && (beat == 0 || i == one || i == other) : t < Last ? (tick + i) % 3 == 0 : t < Last + 0.12f;
                var (x, y) = StormGodDrum(i, 0.4f + 0.6f * Out(U(t, born, born + 0.14f)) + 0.7f * flung, ax, ay);
                if (struck) Aura(o, FxRamp.Bolt, 72, x, y, 0.9f, true);
                Put(o, FxShape.OfStormCaller, struck ? FxRamp.Bolt : FxRamp.Gold, struck ? 48 : 40, SkillFxArt.StormFrame(SkillFxArt.StormDrum, i, flung > 0.45f ? 3 : flung > 0.05f ? 2 : struck ? 0 : 1), x + (struck ? ((tick & 1) == 0 ? 1 : -1) : 0), y, 1 - 0.7f * flung, 0, true);
            }

            // It.
            if (In(t, 0.12f, Gone))
            {
                float up = Out(U(t, 0.12f, 0.36f));
                int pose, worn = t < 0.36f ? 3 - (int)(U(t, 0.12f, 0.36f) * 3.9f) : t < Last + 0.35f ? 0 : 1 + (int)(U(t, Last + 0.35f, Gone) * 2.9f);
                bool burning;
                if (t < Stamp) (pose, burning) = (0, t > 0.3f);
                else if (t < Roll) (pose, burning) = (since > 0.15f ? 0 : beat == 0 ? 3 : 1 + (beat & 1), since < 0.08f);
                else if (t < Last) (pose, burning) = (t > Last - 0.12f ? 0 : (tick >> 1 & 1) == 0 ? 3 : 0, (tick & 3) == 0 || t > Last - 0.12f);
                else (pose, burning) = (3, t < Last + 0.35f);
                float drop = pose == 0 ? 0 : -2, rise = 10 * U(t, Last + 0.35f, Gone);
                // The painted one is wide enough for its arms flung out, stands whole under the edge of a screen lying on its
                // side, and has an arm half way between.
                bool whole = SkillFxArt.StormPainted, half = false;
                if (whole && t >= Stamp && t < Last - 0.12f)
                {
                    int struck = beat == 0 ? 3 : 1 + (beat & 1);
                    if (t < Roll) (pose, half) = since > 0.19f ? (0, false) : (struck, since > 0.13f);
                    else (pose, half) = ((tick & 3) == 3 ? 0 : 3, (tick & 3) == 2);
                }
                Put(o, FxShape.OfStormCaller, burning ? FxRamp.Bolt : FxRamp.Violet, SkillFxArt.Wide(whole ? 320 : 208), SkillFxArt.StormGod + pose + (burning ? 4 : 0) + 8 * Math.Clamp(worn, 0, 3) + (half ? SkillFxArt.StormHalf : 0), ax, ay + (whole ? 28 : 32) - 26 * (1 - up) + drop + rise, 1 - 0.6f * U(t, Last + 0.5f, Gone), 0, true);
                // Its waist is in cloud, until the last stroke blows that away.
                if (whole && t < Last)
                    for (int side = -1; side <= 1; side += 2)
                        StormBank(o, ax + side * 32 + 3 * (float)Math.Sin(t * 1.7f + side), ay - 51, 112, side + 1, 0, t < Stamp + 0.2f && hit > 0.6f ? 1 : 0, 0.9f * up, true);
            }

            // What its strokes do to the floor.
            StormTrunk(o, t, 0.09f, ax, ay, 224, seed, 0.05f);
            Flare(o, FxRamp.Bolt, t, 0.09f, 0.22f, 128, ax, ay, seed);
            Blaze(o, FxRamp.Bolt, t, Stamp, 0.26f);
            Quake(o, t, Stamp, 0.5f, 0.16f);
            StormTree(o, t, Stamp, ax, ay - 6, 320, seed, 1.1f);
            for (int i = 0; i < 2; i++) StormRing(o, i == 0 ? FxRamp.Bolt : FxRamp.Violet, t, Stamp + 0.09f * i, 0.5f, 130 + 50 * i, ax, ay, seed + i);
            Roller(o, FxRamp.Smoke, 9, t, Stamp + 0.02f, 0.7f, 20, 120, 64, seed, ax, ay, 0.7f);
            if (In(t, Stamp + 0.25f, Roll))
            {
                float at = Stamp + beat * 0.25f;
                Quake(o, t, at, 0.18f);
                StormRing(o, (beat & 1) == 0 ? FxRamp.Bolt : FxRamp.Violet, t, at, 0.25f, 88 + 14 * (beat % 3), ax, ay, seed + beat, true, 0.4f);
                for (int k = 0; k < 2; k++)
                {
                    // Each stroke brings down one far to either side.
                    float bx = ax + (k == 0 ? -1 : 1) * (60 + 78 * Rnd(seed, beat, 303 + k)), by = ay - 40 + 74 * Rnd(seed, beat, 305 + k);
                    if (since < 0.24f) StormTrunk(o, t, at, bx, by, 176, seed + beat + k, 0, 0, true);
                    StormTree(o, t, at, bx, by, 72, seed + beat + k, 0.25f);
                }
            }
            if (In(t, Roll, Last))
                for (int k = 0; k < 2; k++)
                {
                    float at = t - Roll - k * 0.12f, step = 0.24f, p = Frac(at / step) * step;
                    if (at >= 0) StormRing(o, k == 0 ? FxRamp.Bolt : FxRamp.Violet, p, 0, step, 24, ax, ay, seed + k + (int)(at / step), true, 6f);
                }

            // The last stroke.
            Blaze(o, FxRamp.Bolt, t, Last, 0.38f);
            Quake(o, t, Last, 0.8f, 0.3f);
            StormTree(o, t, Last, ax, ay - 4, 448, seed + 1, 1.25f);
            Flare(o, FxRamp.Bolt, t, Last, 0.42f, 352, ax, ay + 20, seed, 1, true);
            Flare(o, FxRamp.Bolt, t, Last, 0.24f, 144, ax, ay + 6, seed + 1);
            for (int i = 0; i < 2; i++) StormRing(o, i == 1 ? FxRamp.Violet : FxRamp.Bolt, t, Last + 0.02f + 0.14f * i, 0.62f, 210 - 48 * i, ax, ay, seed + 3 + i);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51.4f + 12, far = i % 2 == 0 ? 124 : 74;
                StormTrunk(o, t, Last + 0.018f * i, ax + Cos(a) * far, ay + Sin(a) * far * 0.6f, 224, seed + i, i % 3 == 0 ? 0.05f : 0, 0, true);
            }
            Roller(o, FxRamp.Violet, 10, t, Last + 0.06f, 1f, 30, 170, 88, seed + 1, ax, ay, 0.7f);
            Spray(o, FxRamp.Bolt, SkillFxArt.Outward, t, Last + 0.02f, 0.6f, 352, ax, ay, seed);
            Drift(o, FxRamp.Bolt, SkillFxArt.Motes, t, 0.3f, 4.35f, 224, 60, ax, ay + 20, 0.9f);
            Drift(o, FxRamp.Violet, SkillFxArt.Motes, t, Last + (SkillFxArt.StormPainted ? 0.55f : 0.2f), 4.35f, 320, 40, ax, ay, 1, 0.8f);
        }

        // The storm itself: out of the bolt that takes the staff a wheel of cloud opens over the whole floor and turns round
        // the way it is sent; hauled down, its eye bursts; it turns on, burning wherever the host's bolts come out of it.
        // Then every light goes out and the wheel shuts on its eye, and out of that comes the last, a pillar as wide as a house.
        static void StormCallerStormGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Struck = 0.24f, Down = 0.7f, Hush = 3f, Last = 3.18f, End = 4.35f;
            float cx = (float)Math.Cos(c.Dir) * 34, cy = (float)Math.Sin(c.Dir) * 26;
            int seed = c.Seed, tick = StormCallerTick(t);
            var (sx, sy) = StormCallerHand("storm", c, HeroArt.StormCallerHold.Stone);
            float hush = U(t, Hush - 0.08f, Hush) * (1 - U(t, Last, Last + 0.03f));
            Night(o, FxRamp.Violet, t, 0, 0.14f, 3.7f, 0.62f, 0.76f);
            Tide(o, FxRamp.Violet, t, Struck, 0.4f, 0.4f);
            Tide(o, FxRamp.Violet, t, Down, 0.45f, 0.5f);
            Tide(o, FxRamp.Violet, t, Last, 0.9f, 0.7f);

            // The wheel: two rims of cloud, the inner the faster, drawn in at the breath and blown apart by the last.
            if (t > Struck)
            {
                float open = Out(U(t, Struck, Struck + 0.5f)), shut = Out(U(t, Hush - 0.1f, Last)) * (1 - U(t, Last, Last + 0.1f)), blown = Out(U(t, Last, End)), worn = U(t, Last + 0.2f, End);
                float x0 = sx + (cx - sx) * open, y0 = sy + (cy - sy) * open;
                for (int i = 0; i < 12; i++)
                {
                    bool inner = i >= 8;
                    float a = inner ? (i - 8) * 90 - t * 115 : i * 45 - t * 52, far = (inner ? 72 : 148) * (open * (1 - 0.45f * shut) + 0.5f * blown);
                    int turn = (int)(t * 7.1f + i * 0.37f);
                    bool lit = hush < 0.5f && (t < Struck + 0.12f || In(t, Down, Down + 0.12f) || In(t, Last, Last + 0.3f) || Rnd(seed + i, turn, 306) < 0.2f && Frac(t * 7.1f + i * 0.37f) < 0.6f);
                    StormBank(o, x0 + Cos(a) * far, y0 + Sin(a) * far * 0.66f, inner ? 120 : 176, i, (int)(worn * 3.9f), lit ? 1 : 0, U(t, Struck, Struck + 0.14f) * (1 - 0.55f * worn), true);
                }
                Aura(o, FxRamp.Violet, 176, x0, y0, 0.9f * open * (1 - hush) * (0.7f + 0.3f * Rnd(seed, tick / 2, 307)) * (1 - worn), true, true);
            }
            // Its eye, a ring of bolts that never closes.
            if (In(t, Down, Hush))
            {
                float p = Frac((t - Down) / 0.5f);
                int turn = (int)((t - Down) / 0.5f);
                StormRing(o, (turn & 1) == 0 ? FxRamp.Violet : FxRamp.Bolt, p * 0.5f, 0, 0.5f, 60 + 60 * (turn % 3 == 0 ? 1 : 0.4f), cx, cy, seed + turn, true, 0.5f, 0.8f);
                if (p < 0.3f) StormTree(o, p * 0.5f, 0, cx, cy, 256, seed + turn, 0.3f, 0.8f);
            }

            // The sky takes the staff.
            Blaze(o, FxRamp.Bolt, t, Struck, 0.26f);
            Quake(o, t, Struck, 0.4f, 0.12f);
            StormTrunk(o, t, Struck, sx, sy, 224, seed, 0.06f);
            StormTrunk(o, t, Struck + 0.13f, sx, sy, 208, seed + 1);
            StormTree(o, t, Struck, 0, 0, 208, seed, 0.6f);
            Flare(o, FxRamp.Bolt, t, Struck, 0.3f, 176, sx, sy, seed);
            StormRing(o, FxRamp.Bolt, t, Struck + 0.02f, 0.4f, 110, 0, 0, seed);

            // Hauled down.
            Blaze(o, FxRamp.Bolt, t, Down, 0.3f);
            Quake(o, t, Down, 0.55f, 0.2f);
            StormTree(o, t, Down, cx, cy, 384, seed + 1, 1f);
            for (int i = 0; i < 2; i++) StormRing(o, i == 0 ? FxRamp.Bolt : FxRamp.Violet, t, Down + 0.02f + 0.1f * i, 0.55f, 200 - 40 * i, cx, cy, seed + i);
            for (int i = 0; i < 7; i++)
            {
                float a = c.Dir * Deg + (i - 3) * 36, far = 62 + 30 * (i & 1);
                StormTrunk(o, t, Down + 0.035f * i, Cos(a) * far, Sin(a) * far * 0.72f, 208, seed + i, 0, 0, true);
            }
            Roller(o, FxRamp.Violet, 9, t, Down + 0.04f, 0.8f, 30, 160, 80, seed, cx, cy, 0.7f);
            for (int k = 0; k < 7; k++) Quake(o, t, 1.2f + 0.26f * k, 0.16f);
            Drift(o, FxRamp.Bolt, SkillFxArt.Falling, t, 0.6f, Hush, 320, -90, cx, cy + 10, 0.8f, 0.45f);

            // The last.
            Blaze(o, FxRamp.Bolt, t, Last, 0.38f);
            Quake(o, t, Last, 0.8f, 0.34f);
            Column(o, FxRamp.Violet, t, Last, Last + 0.62f, cx, cy - 6, 132, 176, 0.9f, true);
            Column(o, FxRamp.Bolt, t, Last, Last + 0.45f, cx, cy - 4, 72, 176, 0.95f);
            for (int i = 0; i < 5; i++) StormTrunk(o, t, Last + 0.03f * i, cx + (i - 2) * 26, cy + Math.Abs(i - 2) * 5, 224, seed + i, i == 2 ? 0.12f : 0.04f, 0, i != 2);
            StormTree(o, t, Last, cx, cy, 448, seed + 2, 1.17f);
            Flare(o, FxRamp.Bolt, t, Last, 0.45f, 384, cx, cy, seed, 1, true);
            for (int i = 0; i < 2; i++) StormRing(o, i == 1 ? FxRamp.Violet : FxRamp.Bolt, t, Last + 0.02f + 0.14f * i, 0.66f, 216 - 48 * i, cx, cy, seed + 4 + i);
            Spray(o, FxRamp.Bolt, SkillFxArt.Outward, t, Last + 0.02f, 0.6f, 384, cx, cy, seed);
            Drift(o, FxRamp.Violet, SkillFxArt.Motes, t, Last + 0.15f, End, 320, 46, cx, cy, 1, 0.8f);
        }

        // The great layer of what flies.
        static void StormCallerGrandShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), way = c.Dir * Deg;
            int seed = c.Seed, tick = StormCallerTick(t);
            if (skill == "chain_lightning")
            {
                int size = SkillFxArt.Wide(Math.Min(88, 24 + t * 260));
                Aura(o, FxRamp.Violet, 112, 0, -Body, 0.9f, true, true);
                Put(o, FxShape.OfStormCaller, FxRamp.Violet, size, SkillFxArt.StormFrame(SkillFxArt.StormTrunk, tick / 2 + 1, 1), -dx * size * 0.8f, -dy * size * 0.8f, 0.8f, way + 90);
                Put(o, FxShape.OfStormCaller, FxRamp.Bolt, size, SkillFxArt.StormFrame(SkillFxArt.StormTrunk, tick / 2, 0), -dx * size / 2, -dy * size / 2, 1, way + 90);
                Put(o, FxShape.Rays, FxRamp.Bolt, 40 + 8 * (tick & 1), tick & 3, 0, 0);
            }
            else if (skill == "ball_lightning")
            {
                float R = c.Radius > 0 ? Math.Min(c.Radius, 40) : 32, beat = (tick & 3) < 2 ? 1 : 0;
                Aura(o, FxRamp.Violet, 4 * R, 0, -Body, 0.95f, true, true);
                StormTree(o, t, (float)Math.Floor(t / 0.24f) * 0.24f, 0, -Body, 2.2f * R, seed + (int)(t / 0.24f), 0.3f);
                Put(o, FxShape.OfStormCaller, FxRamp.Violet, SkillFxArt.Wide(2 * R + 8), SkillFxArt.StormFrame(SkillFxArt.StormRing, tick / 2, 1), 0, -2, 0.8f, 0, true);
                Aura(o, FxRamp.Violet, 80 + 8 * beat, 0, 0, 0.8f);
                Put(o, FxShape.Rays, FxRamp.Bolt, 56 + 8 * (int)beat, tick / 2 & 3, 0, 0, 0.9f);
                Put(o, FxShape.OfStormCaller, FxRamp.Bolt, 48, SkillFxArt.StormFrame(SkillFxArt.StormRing, tick / 2 + 1, 0), 0, 0);
                Spray(o, FxRamp.Violet, SkillFxArt.Outward, t, (float)Math.Floor(t / 0.3f) * 0.3f, 0.3f, 88, 0, 0, seed + (int)(t / 0.3f), 0.8f);
            }
        }

        // The great layer of where it lands. A skill that lands many times lays less for each.
        static void StormCallerGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "chain_lightning":
                    StormBlow(o, t, 0, 0, 0, 80, seed, 0.5f);
                    StormRing(o, FxRamp.Violet, t, 0, 0.32f, 36, 0, 0, seed);
                    break;
                case "ball_lightning":
                {
                    float r = R > 0 ? R : 32;
                    StormBlow(o, t, 0, 0, 0, 2 * r + 32, seed, 0.5f);
                    StormRing(o, FxRamp.Bolt, t, 0.02f, 0.36f, r * 1.1f, 0, 0, seed);
                    break;
                }
                case "overload":
                    StormBlow(o, t, 0.01f, 0, 0, 80, seed, 0.6f);
                    StormTrunk(o, t, 0.01f, 0, 0, 112, seed);
                    break;
                case "lightning_rod":
                    StormBlow(o, t, 0, 0, 0, 128, seed, 0.8f);
                    StormTrunk(o, t, 0, 0, 0, 224, seed);
                    StormRing(o, FxRamp.Bolt, t, 0.01f, 0.42f, 62, 0, 0, seed);
                    Roller(o, FxRamp.Smoke, 6, t, 0.06f, 0.6f, 10, 48, 36, seed, 0, 0, 0.75f);
                    break;
                case "thunderfall":
                {
                    float r = R > 0 ? R : 24;
                    Quake(o, t, 0, 0.2f);
                    StormBlow(o, t, 0, 0, 0, 5 * r, seed, 0.95f);
                    StormTrunk(o, t, 0, 0, 0, 224, seed, 0.04f);
                    StormRing(o, FxRamp.Bolt, t, 0.01f, 0.44f, 2.4f * r, 0, 0, seed);
                    Roller(o, FxRamp.Smoke, 7, t, 0.06f, 0.7f, 10, 2.3f * r, 40, seed, 0, 0, 0.8f);
                    break;
                }
                case "thunder_god":
                    StormTree(o, t, 0, 0, 0, 2.6f * (R > 0 ? R : 32), seed, 0.3f);
                    break;
                case "thunder_storm":
                    StormTrunk(o, t, 0, 0, 0, 192, seed, 0, 0, true);
                    StormTree(o, t, 0, 0, 0, 72, seed, 0.5f);
                    if (seed % 2 == 0) Flare(o, FxRamp.Bolt, t, 0, 0.18f, 64, 0, 0, seed);
                    break;
            }
        }
    }
}
