using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the berserker's effects (Docs/PlayerMotion.md 4): laid before the drops and splinters themselves,
    // so what is fine is seen over what is wide. A beast made of their blood opens its jaws behind them and closes them on what
    // they strike; an axe as big as a hill comes down where theirs does; and the floor never survives it. Beats come in pairs,
    // the second on the heels of the first, and the next is always bigger.
    static partial class SkillFx
    {
        // ---- the class's great pieces ----

        // The last piece laid, darker, so that who stands before it is seen.
        static void BerserkerShade(List<FxStamp> o, uint tint)
        {
            FxStamp last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // The head of the beast with its mouth round x, y: gape is how far apart the jaws stand (0 shut, 1 as wide as they go).
        static void BerserkerBeast(List<FxStamp> o, float width, float x, float y, float gape, float alpha, int worn = 0, float shake = 0, uint tint = 0xC4BED0u)
        {
            int wide = SkillFxArt.Wide(width);
            if (SkillFxArt.BersPainted)
            {
                // Painted whole, its jaw a part of it; the mouth, not the picture, has its middle at x, y.
                int open = (int)(gape * SkillFxArt.BersGapes + 0.5f);
                Put(o, FxShape.OfBerserker, Blood, wide, SkillFxArt.BersFrame(SkillFxArt.BersUpper, worn, open), x + shake, y + wide * (SkillFxArt.BersTeeth + SkillFxArt.BersDrop * 0.5f * gape), alpha, 0, true);
                BerserkerShade(o, tint);
                return;
            }
            Put(o, FxShape.OfBerserker, Blood, wide, SkillFxArt.BersFrame(SkillFxArt.BersUpper, worn), x + shake, y + wide * (0.2f + 0.17f * gape), alpha, 0, true);
            BerserkerShade(o, tint);
            Put(o, FxShape.OfBerserker, Blood, wide, SkillFxArt.BersFrame(SkillFxArt.BersLower, worn), x - shake, y - wide * (0.12f + 0.2f * gape), alpha, 0, true);
            BerserkerShade(o, tint);
        }

        // It comes with its mouth open, snaps it at shut, grinds, and runs away to nothing.
        static void BerserkerBite(List<FxStamp> o, float t, float from, float shut, float until, float width, float x, float y)
        {
            const float gone = 0.32f;
            if (!In(t, from, until + gone)) return;
            float come = U(t, from, Math.Min(shut, from + 0.08f)), snap = U(t, shut - 0.05f, shut), v = U(t, until, until + gone);
            float grind = In(t, shut, shut + 0.16f) ? ((int)(t * 50) & 1) * 2 - 1 : 0;
            BerserkerBeast(o, width * (0.8f + 0.2f * Out(come)), x, y, (0.55f + 0.45f * come) * (1 - snap * snap), Math.Min(1, 0.3f + come) * (1 - 0.5f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), grind);
        }

        // The great axe about its far end: swung over from behind until its edge is in the floor at x, y, and left standing there.
        static void BerserkerAxe(List<FxStamp> o, float t, float at, float until, float width, float x, float y, float dx, float swing = 0.12f)
        {
            const float gone = 0.3f;
            if (!In(t, at - swing, until + gone)) return;
            float side = dx >= 0 ? 1 : -1, lies = side > 0 ? -22 : 202, u = U(t, at - swing, at), v = U(t, until, until + gone);
            int wide = SkillFxArt.Wide(width);
            float a = lies + side * 118 * (1 - u * u), hx = x, hy = y + wide * 0.17f, jolt = In(t, at, at + 0.06f) ? -3 : 0;
            float px = hx - Cos(lies) * wide * 0.746f, py = hy - Sin(lies) * wide * 0.746f;
            // Where it was a moment ago, still in the eye.
            if (u < 1)
            {
                float b = a + side * 20;
                Put(o, FxShape.OfBerserker, Blood, wide, SkillFxArt.BersFrame(SkillFxArt.BersAxe, 1), px + Cos(b) * wide * 0.46f, py + Sin(b) * wide * 0.46f, 0.45f, b, true);
            }
            Put(o, FxShape.OfBerserker, Blood, wide, SkillFxArt.BersFrame(SkillFxArt.BersAxe, v <= 0 ? 0 : 1 + (int)(2.9f * v)), px + Cos(a) * wide * 0.46f, py + Sin(a) * wide * 0.46f + jolt, Math.Min(1, 0.5f + u) * (1 - 0.4f * v), a, true);
            BerserkerShade(o, 0xCCC6D2u);
        }

        // Air torn by claws, out along where turn points; it spreads as it goes and hangs in rags.
        static void BerserkerGash(List<FxStamp> o, float t, float from, float life, float R, float x, float y, float turn, int seed, float alpha = 1, float spin = 0)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Put(o, FxShape.OfBerserker, Blood, SkillFxArt.Wide(2 * R * (0.74f + 0.26f * Out(U(u, 0, 0.4f)))), SkillFxArt.BersFrame(SkillFxArt.BersRip, u < 0.36f ? 0 : 1 + (int)((u - 0.36f) * 4.6f), seed & 3), x, y, alpha * (u < 0.4f ? 1 : 1 - 0.9f * (u - 0.4f)), turn + spin * Out(u), true);
        }

        // Blood thrown out all round, to R.
        static void BerserkerThrow(List<FxStamp> o, float t, float from, float life, float R, float x, float y, int seed, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Put(o, FxShape.OfBerserker, Blood, SkillFxArt.Wide(2 * R * (0.6f + 0.4f * Out(U(u, 0, 0.8f)))), SkillFxArt.BersFrame(SkillFxArt.BersSplash, u < 0.2f ? 0 : u < 0.42f ? 1 : u < 0.72f ? 2 : 3, seed & 1), x, y, alpha * (u < 0.6f ? 1 : 1 - (u - 0.6f) * 1.6f), 0, true);
        }

        // The floor smashed in: red hot, then only red, then dark.
        static void BerserkerCrater(List<FxStamp> o, float t, float at, float until, float R, float x, float y, int seed, float alpha = 1)
        {
            const float gone = 0.36f;
            if (!In(t, at, until + gone)) return;
            float age = t - at, cool = age / Math.Max(0.2f, until + gone - at);
            Put(o, FxShape.OfBerserker, Blood, SkillFxArt.Wide(2 * R * (0.7f + 0.3f * Out(U(age, 0, 0.08f)))), SkillFxArt.BersFrame(SkillFxArt.BersCrater, cool < 0.3f ? 0 : cool < 0.6f ? 1 : cool < 0.85f ? 2 : 3, seed & 3), x, y, alpha * U(until + gone - t, 0, gone), 0, true);
        }

        // Crooked rock heaved up at one place, standing, and gone to pieces from the top.
        static void BerserkerCrag(List<FxStamp> o, float t, float at, float until, float width, float x, float foot, int seed)
        {
            const float up = 0.09f, gone = 0.4f;
            if (!In(t, at, until + gone)) return;
            float u = U(t, at, at + up), v = U(t, until, until + gone);
            int wide = SkillFxArt.Wide(width), sunk = u < 1 ? (int)(7.9f * (1 - u) * (1 - u)) : 0, tall = Math.Max(2, 2 * (SkillFxArt.BersHeight(SkillFxArt.BersRock, wide) * (8 - sunk) / 16));
            Put(o, FxShape.OfBerserker, FxRamp.Dust, wide, SkillFxArt.BersFrame(SkillFxArt.BersRock, v <= 0 ? 0 : 1 + (int)(2.9f * v), seed & 3, sunk), x, foot + tall / 2f + (In(t, at + up, at + up + 0.05f) ? 3 : 0), 1 - 0.4f * v, 0, true);
            // Down among the dust: who stands before it is lighter than it is.
            BerserkerShade(o, 0xA89CA4u);
        }

        // Rock in a ring, uneven in place, size and time; the far ones first, so the near stand before them.
        static void BerserkerCrags(List<FxStamp> o, float t, float at, float until, float R, int count, float width, int seed, float x, float y, float step = 0.012f)
        {
            if (!In(t, at, until + 0.6f)) return;
            for (int n = 0; n < count; n++)
            {
                int pair = (n + 1) / 2;
                float a = 90 + (n % 2 == 0 ? 1 : -1) * pair * 360f / count + 16 * (Rnd(seed, n, 861) - 0.5f), far = R * (0.88f + 0.24f * Rnd(seed, n, 862));
                BerserkerCrag(o, t, at + step * pair, until + 0.12f * Rnd(seed, n, 863), width * (0.6f + 0.7f * Rnd(seed, n, 864)), x + Cos(a) * far, y + Sin(a) * far * 0.78f - 8, seed + n);
            }
        }

        // Where it lands: a flat red light, the flash, splinters. The flash lies on the floor: who stands in it is a dark shape on it.
        static void BerserkerBlow(List<FxStamp> o, float t, float from, float x, float y, float size, int seed, float life = 0.24f)
        {
            if (In(t, from, from + 0.5f)) Aura(o, Blood, Math.Min(size * 1.5f, 256), x, y, 0.95f * (1 - U(t, from + 0.08f, from + 0.5f)), true, true);
            Flare(o, Blood, t, from, life, size, x, y + 2, seed, 1, true);
            Spray(o, Blood, SkillFxArt.Shards, t, from + 0.02f, 0.42f, size * 1.25f, x, y + 2, seed);
        }

        // ---- a skill's great layer ----

        static void BerserkerGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), sx = c.AwayX, sy = c.AwayY;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: the air ahead torn open, and blood thrown out of the tear.
                case "blood_slash":
                {
                    float hx = dx * R * 0.7f, hy = 4 + dy * R * 0.7f;
                    Aura(o, Blood, 72, dx * 8, dy * 8, 0.6f * (1 - U(t, 0.2f, 0.56f)), true);
                    BerserkerGash(o, t, 0.03f, 0.44f, Math.Max(46, R * 2.1f), 0, 4, face, seed);
                    BerserkerBlow(o, t, 0.07f, hx, hy, 60, seed, 0.2f);
                    BerserkerThrow(o, t, 0.07f, 0.48f, Math.Max(42, R * 1.8f), hx, hy, seed);
                    break;
                }
                // 3: what roars is behind them: the beast's head, for the first time, small and gone with the breath.
                case "berserk_cry":
                {
                    const float roar = 0.09f;
                    Aura(o, Blood, 96, sx, sy + 6, 0.75f * U(t, 0, 0.06f) * (1 - U(t, 0.4f, 0.86f)), true);
                    if (In(t, 0.02f, 0.8f))
                    {
                        float open = Out(U(t, 0.05f, roar + 0.05f)), v = U(t, 0.48f, 0.8f);
                        BerserkerBeast(o, 80, sx, sy + 10, open * (1 - 0.3f * v), Math.Min(1, (t - 0.02f) / 0.05f) * (1 - 0.6f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), In(t, roar, 0.42f) ? ((int)(t * 40) & 1) * 2 - 1 : 0);
                    }
                    BerserkerBlow(o, t, roar, sx, sy + 10, 64, seed, 0.2f);
                    BerserkerThrow(o, t, roar, 0.46f, 72, sx, sy + 4, seed);
                    Surge(o, Blood, t, roar, 0.36f, 56, sx, sy);
                    Surge(o, Blood, t, roar + 0.12f, 0.4f, 70, sx, sy);
                    break;
                }
                // 5: the kick off the floor. The rest is where they land.
                case "leap_strike":
                {
                    Aura(o, Blood, 64, sx, sy, 0.6f * (1 - U(t, 0.1f, 0.5f)), true);
                    Roller(o, FxRamp.Dust, 4, t, 0, 0.5f, 8, 26, 34, seed, sx * 0.4f, sy * 0.4f, 0.7f);
                    break;
                }
                // 8: the beast drinks: its mouth opens round them at the first beat and shuts at the second.
                case "bloodthirst":
                {
                    Aura(o, Blood, 112, sx, sy + 6, 0.8f * U(t, 0, 0.2f) * (1 - U(t, 0.6f, 0.92f)), true);
                    if (In(t, 0.04f, 0.34f))
                    {
                        // Drawn in from all round.
                        float u = U(t, 0.04f, 0.34f);
                        Put(o, FxShape.OfBerserker, Blood, SkillFxArt.Wide(112 * (1 - 0.6f * u * u)), SkillFxArt.BersFrame(SkillFxArt.BersSplash, u < 0.4f ? 3 : u < 0.75f ? 2 : 1), sx, sy + 4, 0.4f + 0.6f * u, 0, true);
                    }
                    BerserkerBite(o, t, 0.2f, 0.48f, 0.6f, 96, sx, sy + 8);
                    BerserkerBlow(o, t, 0.34f, sx, sy + 6, 48, seed, 0.12f);
                    BerserkerBlow(o, t, 0.48f, sx, sy + 6, 76, seed + 1, 0.2f);
                    BerserkerThrow(o, t, 0.48f, 0.46f, 78, sx, sy + 4, seed);
                    Surge(o, Blood, t, 0.48f, 0.4f, 60, sx, sy);
                    break;
                }
                // 11: the storm of it: a great axe carried once round, the air torn after it, dust walling it in.
                case "berserk_whirl":
                {
                    const float again = 0.3f;
                    Night(o, FxRamp.Smoke, t, 0, 0.08f, 0.7f, 0.4f, 0.5f);
                    Tide(o, Blood, t, 0.03f, 0.5f, 0.24f);
                    Aura(o, Blood, 176, 0, 4, 0.8f * (1 - U(t, 0.5f, 1.1f)), true);
                    BerserkerCrater(o, t, 0.06f, 0.74f, R * 1.05f, 0, 0, seed);
                    BerserkerGash(o, t, 0.03f, 0.46f, R * 1.75f, 0, 4, face + 40, seed, 1, 70);
                    BerserkerGash(o, t, 0.12f, 0.46f, R * 1.75f, 0, 4, face + 220, seed + 1, 1, 70);
                    BerserkerGash(o, t, again, 0.6f, R * 2.1f, 0, 4, face + 130, seed + 2, 1, 90);
                    if (In(t, 0, 0.62f))
                    {
                        float u = U(t, 0, 0.5f), a = face - 150 + 600 * u * (1.25f - 0.25f * u);
                        int wide = SkillFxArt.Wide(R * 2);
                        Put(o, FxShape.OfBerserker, Blood, wide, SkillFxArt.BersFrame(SkillFxArt.BersAxe, t < 0.46f ? 0 : 1 + (int)((t - 0.46f) * 18)), Cos(a) * wide * 0.42f, 4 + Sin(a) * wide * 0.42f, 1, a, true);
                    }
                    BerserkerBlow(o, t, 0.05f, 0, 4, 96, seed);
                    BerserkerBlow(o, t, again, 0, 4, 128, seed + 1);
                    BerserkerThrow(o, t, again, 0.46f, 84, 0, 2, seed);
                    Surge(o, Blood, t, again, 0.44f, 100, 0, 0);
                    Roller(o, FxRamp.Dust, 8, t, 0.08f, 0.95f, R * 0.7f, 92, 56, seed, 0, 0, 0.8f);
                    break;
                }
                // 15: two blows on the breast. At the first the floor heaves up round them; at the second it is a wall, and rings.
                case "ignore_pain":
                {
                    const float one = 0.08f, two = 0.26f;
                    Night(o, FxRamp.Smoke, t, 0, 0.07f, 0.66f, 0.38f, 0.5f);
                    Tide(o, Blood, t, two, 0.42f, 0.26f);
                    Aura(o, Blood, 192, sx, sy + 4, 0.8f * U(t, 0, one) * (1 - U(t, 0.5f, 1.02f)), true);
                    BerserkerCrater(o, t, one, 0.7f, 58, sx, sy, seed);
                    BerserkerCrags(o, t, one, 0.66f, 44, 5, 34, seed, sx, sy);
                    BerserkerCrags(o, t, two, 0.72f, 78, 7, 52, seed + 7, sx, sy);
                    BerserkerBlow(o, t, one, sx, sy + 8, 80, seed);
                    BerserkerBlow(o, t, two, sx, sy + 8, 136, seed + 1);
                    BerserkerThrow(o, t, two, 0.5f, 92, sx, sy, seed);
                    Surge(o, Blood, t, two, 0.46f, 112, sx, sy);
                    Roller(o, FxRamp.Dust, 8, t, two, 0.78f, 40, 100, 52, seed, sx, sy, 0.8f);
                    break;
                }
                // 19: the great axe comes down with theirs, and the boot after it stands the floor on end.
                case "crush":
                {
                    const float down = 0.09f, stamp = 0.36f;
                    float hx = dx * R * 0.55f, hy = dy * R * 0.55f;
                    Night(o, FxRamp.Smoke, t, 0, 0.06f, 0.72f, 0.4f, 0.52f);
                    Tide(o, Blood, t, down, 0.3f, 0.24f);
                    Tide(o, Blood, t, stamp, 0.44f, 0.26f);
                    Quake(o, t, down, 0.12f);
                    Quake(o, t, stamp, 0.18f);
                    Aura(o, Blood, 192, hx, hy, 0.85f * (1 - U(t, 0.5f, 1.1f)), true);
                    BerserkerCrater(o, t, down, 0.78f, 74, hx, hy, seed);
                    BerserkerCrags(o, t, stamp, 0.74f, 80, 9, 56, seed, hx, hy);
                    BerserkerAxe(o, t, down, 0.62f, 160, hx + dx * 14, hy - 4, dx);
                    BerserkerBlow(o, t, down, hx, hy, 112, seed);
                    BerserkerBlow(o, t, stamp, hx, hy, 144, seed + 1);
                    BerserkerThrow(o, t, down, 0.4f, 78, hx, hy, seed);
                    BerserkerThrow(o, t, stamp, 0.5f, 104, hx, hy, seed + 1);
                    Surge(o, Blood, t, stamp, 0.46f, 124, hx, hy);
                    Roller(o, FxRamp.Dust, 8, t, stamp, 0.8f, 40, 108, 58, seed, hx, hy, 0.8f);
                    break;
                }
                case "chain_pull": BerserkerChainGrand(c, t, o, dx, dy, face); break;
                // 32: down on a knee and the floor goes; the blood comes back; and the thing stands up behind them, as high as a house.
                case "last_stand":
                {
                    const float down = 0.1f, rise = 0.32f, stand = 0.6f, again = 0.8f, life = 1.7f;
                    Night(o, FxRamp.Smoke, t, 0, 0.1f, 1.2f, 0.5f, 0.62f);
                    Tide(o, Blood, t, stand, 0.6f, 0.34f);
                    Blaze(o, Blood, t, stand, 0.2f);
                    Quake(o, t, down, 0.12f);
                    Quake(o, t, stand, 0.25f, 0.1f);
                    Quake(o, t, again, 0.16f);
                    Aura(o, Blood, 192, sx, sy + 8, (0.5f + 0.5f * U(t, rise, stand)) * U(t, 0, down) * (1 - U(t, 1.1f, life)), true);
                    BerserkerCrater(o, t, down, 1.2f, 88, sx, sy, seed);
                    if (In(t, rise - 0.06f, stand))
                    {
                        float u = U(t, rise - 0.06f, stand);
                        Put(o, FxShape.OfBerserker, Blood, SkillFxArt.Wide(224 * (1 - 0.72f * u * u)), SkillFxArt.BersFrame(SkillFxArt.BersSplash, u < 0.35f ? 3 : u < 0.7f ? 2 : 1, 1), sx, sy, 0.5f + 0.5f * u, 0, true);
                    }
                    if (In(t, stand - 0.12f, life - 0.04f))
                    {
                        float come = U(t, stand - 0.12f, stand + 0.02f), v = U(t, 1.16f, life - 0.04f), roar = In(t, stand, 1.02f) ? ((int)(t * 44) & 1) * 2 - 1 : 0;
                        BerserkerBeast(o, 128, sx, sy - 4 - 30 * (1 - Out(come)), t < again ? 0.5f * Out(come) : 0.5f + 0.2f * Out(U(t, again, again + 0.06f)) - 0.25f * v, come * (1 - 0.5f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), roar);
                    }
                    BerserkerCrags(o, t, stand, 1.14f, 96, 9, 58, seed, sx, sy);
                    BerserkerBlow(o, t, down, sx, sy, 96, seed);
                    BerserkerBlow(o, t, stand, sx, sy + 8, 160, seed + 1, 0.24f);
                    BerserkerThrow(o, t, stand, 0.54f, 120, sx, sy, seed);
                    Surge(o, Blood, t, stand, 0.5f, 112, sx, sy);
                    Surge(o, Blood, t, again, 0.5f, 150, sx, sy);
                    Roller(o, FxRamp.Dust, 9, t, stand, 0.95f, 48, 128, 64, seed, sx, sy, 0.8f);
                    Drift(o, Blood, SkillFxArt.Motes, t, stand, life, 208, 20, sx, sy + 10, 0.9f);
                    break;
                }
                case "blood_frenzy": BerserkerFrenzyGrand(c, t, o); break;
                case "ground_rift": BerserkerRiftGrand(c, t, o); break;
            }
        }

        // 28: the chain has teeth. The beast's head goes out on it and closes on them; it is hauled back, twice, with the floor
        // splitting under it; and it is all let go at their feet.
        static void BerserkerChainGrand(in FxContext c, float t, List<FxStamp> o, float dx, float dy, float face)
        {
            const float bites = 0.15f, first = 0.24f, second = 0.38f, home = 0.5f, life = 1.4f;
            int seed = c.Seed;
            float reach = c.Length > 0 ? Math.Max(12, c.Length - 6) : ChainReach, ex = dx * (7 + reach), ey = dy * (7 + reach);
            float gone = t < first ? 1 : t < second ? 1 - 0.45f * Out(U(t, first, first + 0.09f)) : 0.55f * (1 - Out(U(t, second, home)));
            Night(o, FxRamp.Smoke, t, 0, 0.06f, 0.98f, 0.4f, 0.6f);
            Tide(o, Blood, t, home, 0.55f, 0.34f);
            Blaze(o, Blood, t, home, 0.16f);
            Quake(o, t, bites, 0.1f);
            Quake(o, t, first, 0.1f);
            Quake(o, t, second, 0.12f);
            Quake(o, t, home, 0.24f, 0.1f);
            Aura(o, Blood, 176, dx * 20, dy * 20, U(t, 0, bites) * (1 - U(t, 0.9f, life - 0.05f)), true);
            // The furrow, wider at each haul.
            if (In(t, bites, life - 0.02f))
            {
                int wide = SkillFxArt.Wide(reach + 48), gape = t < first ? 1 : t < second ? 2 : t < home ? 3 : t < 0.95f ? 4 : 3;
                Put(o, FxShape.OfBerserker, Blood, wide, SkillFxArt.BersFrame(SkillFxArt.BersRent, t < 0.75f ? 0 : t < 1 ? 1 : 2, gape), dx * (reach / 2 + 12), dy * (reach / 2 + 12), U(life - t, 0, 0.36f), face, true);
            }
            BerserkerCrater(o, t, home, 0.98f, 70, dx * 10, dy * 10, seed);
            for (int k = 0; k < 6; k++)
            {
                // Rock left standing along the way it was dragged.
                float p = 1 - (k / 2 + 0.4f) / 3, side = k % 2 == 0 ? 1 : -1, at = first + 0.1f * (k / 2);
                BerserkerCrag(o, t, at, 0.86f + 0.05f * k, 38 + 8 * (k & 1), dx * (12 + reach * p) - dy * 30 * side, dy * (12 + reach * p) + dx * 30 * side - 10, seed + k);
            }
            BerserkerCrags(o, t, home, 0.96f, 92, 9, 54, seed + 3, dx * 10, dy * 10);
            // The bite, dragged home with what it holds, and torn open there.
            float x = dx * (7 + reach * gone), y = dy * (7 + reach * gone) + 6;
            if (t < home + 0.06f) BerserkerBite(o, t, 0.02f, bites, home + 0.02f, 112, x, y);
            else BerserkerBite(o, t, home + 0.06f, 0.66f, 0.84f, 128, dx * 12, dy * 12 + 2);
            BerserkerBlow(o, t, bites, ex, ey + 4, 104, seed);
            BerserkerBlow(o, t, home, dx * 10, dy * 10 + 4, 160, seed + 1, 0.24f);
            BerserkerThrow(o, t, bites, 0.4f, 62, ex, ey, seed);
            BerserkerThrow(o, t, home, 0.54f, 116, dx * 10, dy * 10, seed + 1);
            BerserkerGash(o, t, home - 0.02f, 0.42f, 96, dx * 4, dy * 4 + 4, face, seed);
            Surge(o, Blood, t, home, 0.5f, 112, dx * 10, dy * 10);
            Roller(o, FxRamp.Dust, 7, t, home, 0.86f, 48, 126, 56, seed, dx * 10, dy * 10, 0.8f);
            Drift(o, Blood, SkillFxArt.Falling, t, home + 0.1f, life, 224, -16, dx * 20, dy * 20, 0.9f);
        }

        static void BerserkerGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "blood_slash":
                    if (In(t, 0, 0.3f)) Aura(o, Blood, 40, 0, Body, 0.8f * (1 - U(t, 0.08f, 0.3f)), true, true);
                    BerserkerThrow(o, t, 0.02f, 0.4f, 24, 0, 4, seed);
                    break;
                case "leap_strike":
                {
                    const float down = 0.09f;
                    R = Math.Max(R, 24);
                    Aura(o, Blood, 112, 0, 0, 0.8f * U(t, 0, down) * (1 - U(t, 0.4f, 0.9f)), true);
                    BerserkerCrater(o, t, down, 0.58f, R * 1.25f, 0, 0, seed);
                    BerserkerCrags(o, t, down + 0.05f, 0.5f, R * 1.3f, 5, 28, seed, 0, 0);
                    BerserkerBlow(o, t, down, 0, 0, 80, seed, 0.2f);
                    BerserkerThrow(o, t, down, 0.5f, R * 2.7f, 0, 0, seed);
                    Surge(o, Blood, t, down + 0.05f, 0.4f, 64, 0, 0);
                    Roller(o, FxRamp.Dust, 6, t, down, 0.7f, R * 0.8f, R * 2.1f, 36, seed, 0, 0, 0.75f);
                    break;
                }
                case "chain_pull":
                    BerserkerThrow(o, t, 0.12f, 0.42f, 32, 0, 4, seed);
                    break;
                case "crush":
                    BerserkerThrow(o, t, 0.06f, 0.42f, 30, 0, 2, seed);
                    break;
                case "berserk_whirl":
                case "ignore_pain":
                case "last_stand":
                case "blood_frenzy":
                {
                    float reach = Math.Max(skill == "berserk_whirl" ? R * 1.45f : skill == "ignore_pain" ? 40 : R, 36);
                    BerserkerGash(o, t, 0, 0.42f, reach * 1.25f, 0, 4, c.Dir * Deg, seed, 1, 50);
                    BerserkerGash(o, t, 0, 0.42f, reach * 1.25f, 0, 4, c.Dir * Deg + 180, seed + 1, 1, 50);
                    BerserkerThrow(o, t, 0.02f, 0.46f, reach * 1.35f, 0, 0, seed);
                    BerserkerBlow(o, t, 0, 0, 6, reach * 1.6f, seed);
                    Surge(o, Blood, t, 0.02f, 0.4f, reach * 1.5f, 0, 0);
                    break;
                }
            }
        }

        // ---- the ultimates ----

        // The rage gets out. The light goes and all the blood about runs in; it breaks out of them, and it has a face; four cuts,
        // each past the last one's end, and at every one it snaps; one breath with nothing in it; and the great axe down.
        static void BerserkerFrenzyGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float breaks = HeroArt.BerserkerBreaks, breath = 1.2f, final = HeroArt.BerserkerFinal, life = BerserkerFrenzyLife;
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), sx = c.AwayX, sy = c.AwayY, hx = sx + dx * 14, hy = sy + dy * 14;
            int seed = c.Seed;
            var cuts = HeroArt.BerserkerCuts;
            Night(o, FxRamp.Smoke, t, 0, 0.16f, 2.5f, life - 2.5f, 0.7f);
            Tide(o, Blood, t, breaks, 0.4f, 0.34f);
            for (int k = 0; k < cuts.Length; k++) Tide(o, Blood, t, cuts[k] - 0.02f, 0.24f, 0.2f + 0.04f * k);
            Tide(o, Blood, t, final, 1.1f, 0.42f);
            Blaze(o, Blood, t, breaks, 0.24f);
            Blaze(o, Blood, t, final, 0.36f);
            Quake(o, t, breaks, 0.3f, 0.1f);
            for (int k = 0; k < cuts.Length; k++) Quake(o, t, cuts[k], 0.16f + 0.05f * k);
            Quake(o, t, final, 0.75f, 0.16f);
            Aura(o, Blood, 320, sx, sy + 8, U(t, 0, 0.3f) * (In(t, breath, final) ? 0.45f : 1) * (1 - 0.9f * U(t, final + 0.5f, life)), true);

            // 1. Drawn in, from the edge of the light to the breast.
            for (int k = 0; k < 2; k++)
            {
                float from = 0.02f + 0.16f * k, u = U(t, from, from + 0.24f);
                if (u <= 0 || u >= 1) continue;
                Put(o, FxShape.OfBerserker, Blood, SkillFxArt.Wide((k == 0 ? 320 : 256) * (1 - 0.78f * u * u)), SkillFxArt.BersFrame(SkillFxArt.BersSplash, u < 0.4f ? 3 : u < 0.75f ? 2 : 1, k), sx, sy + 4, 0.5f + 0.5f * u, 0, true);
            }
            // 2. Out of them, and standing over them.
            BerserkerCrater(o, t, breaks, final - 0.36f, 104, sx, sy, seed);
            BerserkerBlow(o, t, breaks, sx, sy + 8, 224, seed, 0.28f);
            BerserkerThrow(o, t, breaks, 0.5f, 176, sx, sy, seed);
            Surge(o, Blood, t, breaks, 0.5f, 170, sx, sy);
            // 3. The cuts, wider and wider; the last goes all the way round.
            for (int k = 0; k < cuts.Length; k++)
            {
                float from = cuts[k] - 0.04f, turn = face + (k == 0 ? 24 : k == 1 ? 156 : k == 2 ? 8 : 150), far = 104 + 26 * k;
                BerserkerGash(o, t, from, k < 3 ? 0.32f : 0.4f, far, sx, sy + 5, turn, seed + k, 1, k == 1 ? -40 : 40);
                if (k == 3) BerserkerGash(o, t, from + 0.04f, 0.4f, far, sx, sy + 5, turn + 180, seed + 1, 1, 40);
                Flare(o, Blood, t, cuts[k], 0.14f, 128 + 32 * k, sx + Cos(turn) * 30, sy + 8 + Sin(turn) * 30, seed + k);
                if (k > 0) BerserkerThrow(o, t, cuts[k], 0.36f, 90 + 24 * k, sx + Cos(turn) * 24, sy + Sin(turn) * 24, seed + k);
            }
            // It stands before the torn air and behind them.
            if (In(t, breaks - 0.06f, 2.3f))
            {
                float come = U(t, breaks - 0.06f, breaks + 0.05f), v = U(t, final + 0.34f, 2.3f), gape = 0.75f * Out(come), roar = ((int)(t * 44) & 1) * 2 - 1;
                for (int k = 0; k < cuts.Length; k++)
                {
                    // Shut on each cut, open again before the next.
                    float since = t - cuts[k];
                    if (since > -0.04f && since < 0.12f) gape = since < 0 ? 0.75f * -since / 0.04f : 0.75f * Out(U(since, 0.03f, 0.12f));
                }
                // The breath: it waits with its mouth all but closed.
                if (t > breath) { gape = t < final ? 0.14f : 0.9f; roar *= t < final ? 0 : t < final + 0.3f ? 1 : 0; }
                BerserkerBeast(o, 144 + 16 * U(t, breaks, breath), sx, sy - 2 - 40 * (1 - Out(come)), gape, come * (In(t, breath, final) ? 0.75f : 1) * (1 - 0.5f * v), v <= 0 ? 0 : 1 + (int)(2.9f * v), roar);
            }
            // 4. Down.
            BerserkerCrater(o, t, final, life - 0.5f, 168, hx, hy, seed + 1);
            BerserkerCrags(o, t, final + 0.03f, 2.24f, 84, 7, 58, seed, hx, hy);
            BerserkerCrags(o, t, final + 0.12f, 2.36f, 146, 9, 96, seed + 20, hx, hy);
            BerserkerAxe(o, t, final, 2.26f, 256, hx + dx * 26, hy - 6, dx, 0.14f);
            BerserkerBlow(o, t, final, hx, hy, 224, seed + 2, 0.26f);
            BerserkerThrow(o, t, final, 0.6f, 272, hx, hy, seed + 1);
            BerserkerThrow(o, t, final + 0.16f, 0.6f, 120, hx, hy, seed);
            Surge(o, Blood, t, final, 0.6f, 220, hx, hy);
            Roller(o, FxRamp.Dust, 11, t, final, 1.25f, 72, 190, 80, seed, hx, hy, 0.8f);
            Spray(o, Blood, SkillFxArt.Outward, t, final + 0.03f, 0.6f, 320, hx, hy, seed + 3);
            // 5. What went up comes down, a long while.
            Drift(o, Blood, SkillFxArt.Motes, t, breaks, final, 256, 26, sx, sy + 10, 0.9f);
            Drift(o, Blood, SkillFxArt.Falling, t, final + 0.25f, life, 320, -20, sx, sy + 8, 1);
        }

        const float BerserkerFrenzyLife = 3.1f, BerserkerRiftLife = 3.2f;

        // The ground's. A hush under the raised axe; the great one falls, and the floor runs open ten squares; it gapes, wider at each
        // shudder; it goes still; and the whole length of it stands up in rock with the blood of it behind.
        static void BerserkerRiftGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float splits = HeroArt.BerserkerSplits, runs = 0.34f, still = 1.36f, erupts = HeroArt.BerserkerErupts, life = BerserkerRiftLife;
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), mx = dx * 84, my = dy * 84;
            int seed = c.Seed;
            Night(o, FxRamp.Smoke, t, 0, 0.09f, 2.6f, life - 2.6f, 0.7f);
            Tide(o, Blood, t, splits, 0.5f, 0.32f);
            Tide(o, Blood, t, erupts, 1.1f, 0.42f);
            Blaze(o, Blood, t, splits, 0.26f);
            Blaze(o, Blood, t, erupts, 0.36f);
            Quake(o, t, splits, 0.4f, 0.12f);
            Quake(o, t, erupts, 0.8f, 0.18f);
            Quake(o, t, erupts + 0.2f, 0.4f, 0.1f);
            float hush = In(t, still, erupts) ? 0.5f : 1;
            Aura(o, Blood, 416, mx * 0.6f, my * 0.6f, U(t, 0, splits) * hush * (1 - 0.9f * U(t, erupts + 0.6f, life)), true);
            // The shudders between the blows, each opening it further.
            const int shudders = 3;
            int gape = 1;
            for (int k = 0; k < shudders; k++)
            {
                float at = 0.56f + 0.27f * k;
                if (t >= at) gape = 2 + k;
                Tide(o, Blood, t, at, 0.26f, 0.2f + 0.04f * k);
                Quake(o, t, at, 0.14f + 0.05f * k);
                Surge(o, Blood, t, at, 0.44f, 104 + 22 * k, dx * (36 + 44 * k), dy * (36 + 44 * k));
                BerserkerThrow(o, t, at, 0.44f, 66 + 16 * k, dx * (36 + 44 * k), dy * (36 + 44 * k), seed + k);
                Flare(o, Blood, t, at, 0.18f, 128 + 32 * k, dx * (36 + 44 * k), dy * (36 + 44 * k), seed + k);
            }
            if (t >= erupts) gape = 5;
            BerserkerCrater(o, t, splits, 1.2f, 92, dx * 14, dy * 14, seed);
            // It runs out to its end, then only gapes.
            if (In(t, splits, life - 0.04f))
            {
                float open = U(t, splits, splits + runs);
                int wide = SkillFxArt.Wide(224 * (0.3f + 0.7f * open));
                float jump = In(t, 0.9f, still) ? ((int)(t * 32) & 1) * 2 - 1 : 0;
                Put(o, FxShape.OfBerserker, Blood, wide, SkillFxArt.BersFrame(SkillFxArt.BersRent, In(t, still, erupts) ? 1 : t < erupts + 0.7f ? 0 : t < erupts + 1.1f ? 1 : 2, gape), dx * (wide / 2f - 16) - dy * jump, dy * (wide / 2f - 16) + dx * jump, U(life - t, 0, 0.5f), face, true);
            }
            BerserkerAxe(o, t, splits, 0.92f, 224, dx * 34, dy * 34 - 4, dx, 0.11f);
            BerserkerBlow(o, t, splits, dx * 14, dy * 14, 224, seed, 0.28f);
            BerserkerThrow(o, t, splits, 0.5f, 140, dx * 14, dy * 14, seed);
            Surge(o, Blood, t, splits, 0.5f, 160, dx * 14, dy * 14);
            Roller(o, FxRamp.Dust, 8, t, splits, 0.9f, 40, 150, 72, seed, dx * 14, dy * 14, 0.8f);
            Drift(o, Blood, SkillFxArt.Motes, t, 0.5f, still, 256, 24, mx * 0.8f, my * 0.8f, 0.9f);

            // The second blow. Rock, both sides, near to far and in two rows, the outer higher.
            if (In(t, erupts, life))
            {
                BerserkerCrater(o, t, erupts, life - 0.5f, 176, mx, my, seed + 2);
                for (int k = 0; k < 3; k++) Column(o, Blood, t, erupts + 0.04f * k, erupts + 0.5f + 0.08f * k, dx * (30 + 56 * k), dy * (30 + 56 * k), 72, 176, 0.75f, true);
                for (int row = 1; row >= 0; row--)
                    for (int k = 0; k < (row == 0 ? 12 : 8); k++)
                    {
                        // Laid from the top of the screen down.
                        int j = k / 2, last = row == 0 ? 5 : 3, side = (dx >= 0 ? k % 2 == 0 : k % 2 == 1) ? 1 : -1;
                        if (dy > 0.3f) j = last - j;
                        float far = (row == 0 ? 20 + 28 * j : 34 + 44 * j) + 12 * Rnd(seed, k + 20 * row, 871), aside = side * (row == 0 ? 30 : 74) * (0.85f + 0.3f * Rnd(seed, k + 20 * row, 872));
                        BerserkerCrag(o, t, erupts + 0.022f * (row == 0 ? j : 2 * j) + 0.07f * row, 2.3f + 0.03f * j + 0.1f * Rnd(seed, k, 873), (row == 0 ? 46 : 92) * (0.65f + 0.6f * Rnd(seed, k + 20 * row, 874)), dx * far - dy * aside, dy * far + dx * aside - 14, seed + k + row);
                    }
                BerserkerBlow(o, t, erupts, mx * 0.6f, my * 0.6f, 256, seed + 1, 0.26f);
                BerserkerThrow(o, t, erupts, 0.6f, 288, mx * 0.6f, my * 0.6f, seed);
                Flare(o, Blood, t, erupts + 0.08f, 0.26f, 224, mx * 1.6f, my * 1.6f, seed + 2);
                BerserkerThrow(o, t, erupts + 0.16f, 0.6f, 120, mx * 1.3f, my * 1.3f, seed + 1);
                Surge(o, Blood, t, erupts, 0.6f, 220, mx, my);
                Roller(o, FxRamp.Dust, 12, t, erupts, 1.3f, 60, 190, 84, seed + 1, mx, my, 0.8f);
                Spray(o, Blood, SkillFxArt.Outward, t, erupts + 0.03f, 0.6f, 320, mx, my, seed + 3);
                Drift(o, Blood, SkillFxArt.Falling, t, erupts + 0.3f, life, 320, -20, mx * 0.7f, my * 0.7f, 1);
            }
        }
    }
}
