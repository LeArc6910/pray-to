using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The hunter's effects (Docs/PlayerMotion.md 4): nothing here is thrown at anyone, it is laid down and waits. Each thing
    // comes out of the pouch in bits (a link, a tooth, an end of rope), is pressed to the ground, and what holds is drawn
    // taut: rope and hide in brown, iron in grey. Only the powder under a blast trap burns.
    // The times are the motions' (HeroArt.Skills.Hunter.cs).
    static partial class SkillFx
    {
        static partial void HunterNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: HunterGrand(skill, c, t, o); life = Math.Max(HunterCast(skill, c, t, o), HunterGrandLife(skill)); break;
                case FxProgram.Hit: HunterGrandHit(skill, c, t, o); life = HunterHit(skill, c, t, o); break;
                case FxProgram.Shot: life = HunterShot(skill, c, t, o); break;
                case FxProgram.Loop: life = HunterLoop(skill, c, t, o); break;
                case FxProgram.Later: life = HunterLater(skill, c, t, o); break;
            }
        }

        const FxRamp HunterHide = FxRamp.Hide, HunterIron = FxRamp.Steel, HunterDust = FxRamp.Dust;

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

        // Pressed to the ground: dust out from under it, and a stitched ring round where it lies.
        static void HunterPress(List<FxStamp> o, float t, float at, float x, float y, float R, int seed)
        {
            Puffs(o, HunterDust, 6, t, at, at + 0.4f, 2, R, seed, 6, 0.6f, x, y + 1, 3);
            if (!In(t, at, at + 0.36f)) return;
            float u = (t - at) / 0.36f;
            Put(o, FxShape.Broken, HunterHide, SkillFxArt.Even(2 * R * (0.5f + 0.5f * Out(u))), SkillFxArt.BrokenFrame(u < 0.5f ? 2 : 1, 8, 0), x, y, 1 - u * u, 0, true);
        }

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
                    // Thrown out low; then the end in the hand is hauled, and it lies.
                    if (t < 0.06f) Put(o, FxShape.Glint, HunterHide, 9, 2, hx, hy - 4, 1);
                    HunterBits(o, 5, t, 0.04f, 0.42f, 4, 34, seed, hx, hy, 9, 110, face);
                    HunterPress(o, t, 0.12f, dx * 30, dy * 30, 22, seed);
                    Slash(o, HunterHide, t, 0.05f, 0.2f, 44, 3, hx + dx * 14, hy - 4 + dy * 14, face);
                    HunterPress(o, t, 0.26f, 0, 0, 15, seed + 3);
                    Put(o, FxShape.Glint, HunterHide, 7, 1, hx, hy - 5, In(t, 0.24f, 0.36f) ? 1 : 0);
                    return 0.72f;
                case "bear_trap":
                    HunterBits(o, 6, t, 0.03f, 0.45f, 3, 30, seed, hx, 4 + dy * 8, 12, 200, face);
                    HunterPress(o, t, 0.05f, dx * 14, dy * 14, 20, seed);
                    HunterGleam(o, t, 0.1f, 0.18f, dx * 20, dy * 20 + 4, 96, seed);
                    // The boot on the spring.
                    HunterPress(o, t, 0.25f, dx * 16, dy * 16, 30, seed + 5);
                    FxLayers.Embers(o, HunterIron, 7, t, 0.25f, 20, seed, dx * 18, dy * 18 + 4, 360, 0, 0.26f);
                    return 0.8f;
                case "hunters_shot":
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.06f + 0.09f * i, turn = face + (i == 0 ? 0 : i == 1 ? 6 : -6);
                        if (t < at && t > at - 0.05f) Put(o, FxShape.Glint, HunterIron, 7, 1, hx, hy, 1);
                        Fly(o, FxShape.Streak, HunterHide, 8, 2, 4, t, at, 0.2f, 6, 30 + 6 * i, seed + i, cx: hx, cy: hy, aimed: true, cone: 50, toward: turn);
                        HunterBits(o, 2, t, at, 0.34f, 2, 20, seed + 7 * i, hx, hy, 7, 120, face + 180, 6);
                    }
                    HunterPress(o, t, 0.24f, 0, 0, 16, seed);
                    return 0.66f;
                case "net_throw":
                    // Swung once about the head and let go.
                    Sweep(o, HunterHide, t, 0, 0.16f, 21, 200, 0, Body + 6, face - 30, true, 0.9f);
                    HunterBits(o, 5, t, 0.08f, 0.45f, 6, 38, seed, hx, hy, 6, 70, face, 8);
                    Fly(o, FxShape.Dot, HunterIron, 2, 2, 8, t, 0.09f, 0.3f, 10, 54, seed, 3, 0, hx, hy, false, 70, face);
                    HunterPress(o, t, 0.09f, 0, 0, 18, seed);
                    return 0.74f;
                case "thorn_fence":
                {
                    float x = dx * 32, y = dy * 32;
                    // The cord pulled out of the pouch between the hands, and at the last the dust and hair coming down along it.
                    HunterBits(o, 4, t, 0, 0.3f, 3, 22, seed + 5, hx, hy, 9, 160, face);
                    Puffs(o, HunterDust, 7, t, 0.55f, 1.1f, 10, 62, seed + 6, 7, 0.5f, x, y + 2, 5);
                    Float(o, FxShape.Dot, HunterHide, 2, 2, 6, t, 0.6f, 1.1f, 52, 12, seed + 7, x, y + 10);
                    HunterPress(o, t, 0.06f, dx * 10, dy * 10, 18, seed);
                    FxLayers.Embers(o, HunterIron, 6, t, 0.06f, 14, seed, dx * 12, dy * 12 + 6, 360, 0, 0.2f);
                    // The line it runs along in the ground before it stands.
                    if (In(t, 0.08f, 0.5f))
                        for (int i = -4; i <= 4; i++)
                            Put(o, FxShape.Crack, HunterHide, 12, i & 3, x - dy * i * 8 * U(t, 0.06f, 0.16f), y + dx * i * 8 * U(t, 0.06f, 0.16f), 1 - U(t, 0.36f, 0.5f), face + 90, true);
                    for (int i = 0; i < 4; i++) HunterBits(o, 3, t, 0.16f + 0.035f * i, 0.55f, 2, 26, seed + 11 * i, x - dy * (i - 1.5f) * 18, y + dx * (i - 1.5f) * 18, 20, 300, face, 8);
                    HunterPress(o, t, 0.36f, x, y, 34, seed + 2);
                    return 1.1f;
                }
                case "decoy":
                    HunterBits(o, 6, t, 0.08f, 0.5f, 4, 34, seed, hx, hy, 14, 120, face);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 2, 1, 8, t, 0.1f, 0.5f, 3, 30, seed, 12, -6, hx, hy, false, 140, face);
                    HunterPress(o, t, 0.1f, 0, 0, 16, seed);
                    for (int i = 0; i < 3; i++) if (In(t, 0.24f + 0.24f * i, 0.5f + 0.24f * i)) Put(o, FxShape.Glint, FxRamp.Gold, 7 + 2 * i, 1, dx * 26 + (i % 2 == 0 ? -8 : 8), 52 + dy * 18, 1 - U(t, 0.34f + 0.24f * i, 0.5f + 0.24f * i));
                    return 1.2f;
                case "hunter_roll":
                {
                    float L = Math.Max(24, c.Length);
                    for (int i = 0; i < 5; i++)
                    {
                        // Dust where a shoulder, a hip and a heel went over.
                        float at = 0.02f + 0.045f * i, far = -L * (1 - i / 4f);
                        Puffs(o, HunterDust, 3, t, at, at + 0.5f, 2, 14, seed + i, 8, 0.65f, dx * far, dy * far + 2, 7);
                    }
                    HunterBits(o, 8, t, 0.04f, 0.55f, 0, 26, seed, -dx * L * 0.7f, -dy * L * 0.7f, 12);
                    HunterBits(o, 6, t, 0.16f, 0.5f, 0, 24, seed + 9, -dx * L * 0.3f, -dy * L * 0.3f, 12);
                    HunterPress(o, t, 0.3f, 0, 0, 22, seed);
                    return 1.0f;
                }
                case "blast_trap":
                {
                    float x = dx * 22, y = dy * 22;
                    HunterPress(o, t, 0.05f, x, y, 26, seed);
                    HunterBits(o, 6, t, 0.03f, 0.5f, 3, 34, seed, hx, 5, 12, 220, face);
                    for (int i = 0; i < 2; i++) FxLayers.Embers(o, HunterIron, 9, t, 0.15f + 0.09f * i, 16 + 8 * i, seed + i, x, y + 6, 150, 90, 0.3f);
                    // The spark gone round the rim, twice, quicker the second time.
                    if (In(t, 0.26f, 1.0f))
                    {
                        float go = U(t, 0.26f, 1.0f), a = 90 - 720 * go * go;
                        for (int i = 0; i < 5; i++) Put(o, i == 0 ? FxShape.Glint : FxShape.Dot, HunterIron, i == 0 ? 9 : 3 - i / 2, i == 0 ? 2 : 1, x + Cos(a + 9 * i) * 62, y + 4 + Sin(a + 9 * i) * 36, 1 - 0.18f * i);
                    }
                    for (int i = 0; i < 4; i++) HunterGleam(o, t, 1.0f, 0.22f, x, y + 4, 60 + 40 * i, seed + i);
                    return 1.4f;
                }
                case "hunting_instinct":
                {
                    float x = c.AwayX, y = c.AwayY;
                    HunterPress(o, t, 0.05f, x, y, 24, seed);
                    Fly(o, FxShape.Streak, HunterHide, 8, 1, 10, t, 0.05f, 0.3f, 8, 44, seed, cx: x, cy: y, aimed: true);
                    // Everything that has gone by here lately, seen all at once.
                    for (int i = 0; i < 5; i++) HunterTracks(o, HunterHide, 6, t, 0.12f + 0.05f * i, 0.07f, 0.8f, x, y, 20 + 72 * i + 30 * Rnd(seed, i, 821), 20, 15);
                    Float(o, FxShape.Dot, HunterHide, 2, 2, 12, t, 0.4f, 1.5f, 40, 40, seed, x, y + 4);
                    return 1.6f;
                }
                case "trap_volley":
                    HunterBits(o, 9, t, 0.1f, 0.6f, 5, 60, seed, hx, hy, 18, 90, face);
                    Sweep(o, HunterHide, t, 0.06f, 0.2f, 26, 130, 0, Body, face, true);
                    HunterPress(o, t, 0.13f, 0, 0, 20, seed);
                    for (int i = -1; i <= 1; i++)
                    {
                        float way = face + 30 * i, at = 0.36f + 0.09f * (i + 1);
                        HunterPress(o, t, at, Cos(way) * 62, Sin(way) * 62, 30, seed + i);
                        HunterGleam(o, t, at + 0.06f, 0.2f, Cos(way) * 62, Sin(way) * 62 + 5, 62, seed + i);
                    }
                    return 1.4f;
                case "hunting_field":
                {
                    // Both fists to the ground, and what lies under it hauled up by its chains.
                    float x = c.AwayX, y = c.AwayY;
                    HunterPress(o, t, 0.07f, x, y, 26, seed);
                    HunterBits(o, 8, t, 0.07f, 0.55f, 4, 40, seed, x, y, 14);
                    for (int i = 0; i < 3; i++) HunterPress(o, t, 0.36f + 0.24f * i, x, y, 20 + 5 * i, seed + i);
                    HunterPress(o, t, 1.25f, x, y, 42, seed + 9);
                    HunterBits(o, 12, t, 1.25f, 0.6f, 6, 56, seed + 4, x, y, 20);
                    FxLayers.Embers(o, HunterIron, 10, t, 1.25f, 30, seed, x, y + 4);
                    return 2.0f;
                }
                case "drive_hunt":
                {
                    float x = c.AwayX, y = c.AwayY;
                    HunterPress(o, t, 0.06f, x, y, 22, seed);
                    for (int i = 0; i < 2; i++)
                    {
                        // Breath out of the horn, twice, longer the second time.
                        float at = 0.06f + 0.34f * i;
                        for (int k = 0; k < 3; k++)
                        {
                            float from = at + 0.08f * k, u = U(t, from, from + 0.34f);
                            if (u > 0 && u < 1) Put(o, Sg, HunterHide, 2, SkillFxArt.SignWave, x + 62 + 40 * Out(u), y + 74 + 22 * Out(u), 1 - u, 30);
                        }
                    }
                    HunterTracks(o, HunterHide, 5, t, 0.5f, 0.06f, 0.8f, x, y, face, 16, 14);
                    HunterPress(o, t, 1.2f, x, y, 34, seed + 5);
                    HunterBits(o, 8, t, 1.46f, 0.5f, 4, 36, seed, x, y + 10, 12);
                    return 1.95f;
                }
                default:
                    return -1;
            }
        }

        // ---- in flight ----

        static float HunterShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), speed = c.Span > 0 ? c.Length / c.Span : 320, come = Math.Max(6, speed * t);
            int seed = c.Seed;
            switch (skill)
            {
                case "hunters_shot":
                {
                    // An iron barb as long as an arm, and its chain running out behind.
                    float long_ = Math.Min(64, come);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterChain + ((int)(t * 30) & 1) * 4, long_, -dx * (6 + long_ / 2), -dy * (6 + long_ / 2), 0.95f, 0, face, false);
                    Put(o, FxShape.OfHunter, HunterHide, 16, SkillFxArt.HunterScrap + SkillFxArt.ScrapTooth, 0, 0, 1, face);
                    for (int side = -1; side < 2; side += 2) Put(o, FxShape.Shard, HunterIron, 7, 0, -dx * 5 - dy * side * 3, -dy * 5 + dx * side * 3, 1, face + 180 - 32 * side);
                    Put(o, FxShape.Streak, HunterHide, 14, 2, -dx * 13, -dy * 13, 0.75f, face);
                    Aura(o, HunterHide, 24, 0, 0, 0.55f);
                    for (int i = 0; i < 3; i++)
                    {
                        float age = Frac(t * 6 + i / 3f), back = 10 + 34 * age;
                        if (back < come) Put(o, FxShape.Dot, HunterDust, 2, 1, -dx * back + dy * (i - 1) * 4, -dy * back - dx * (i - 1) * 4 - 5 * age, 1 - age);
                    }
                    FxLayers.Light(o, HunterHide, 18, 0.35f);
                    return 0;
                }
                case "net_throw":
                {
                    // It opens as it goes: a bundle, a mouth, and at the end nearly the round it will cover.
                    float open = U(t, 0.02f, 0.3f), size = 24 + 40 * Out(open);
                    HunterPiece(o, HunterHide, SkillFxArt.HunterNet + (open < 0.12f ? SkillFxArt.NetRolled : SkillFxArt.NetFlies), size, 0, 2 * Sin(t * 900), 1, 0, face + 5 * Sin(t * 1100), false);
                    for (int i = 0; i < 4; i++)
                    {
                        // Its weights drag lines out of the air.
                        float side = (i - 1.5f) / 1.5f * size * 0.36f, back = 8 + 5 * (i & 1);
                        if (come > 16) Put(o, FxShape.Streak, HunterHide, 14, 1, -dx * back - dy * side, -dy * back + dx * side, 0.7f, face);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float age = Frac(t * 4 + i / 4f), back = size * 0.4f + 26 * age;
                        if (back < come) Put(o, FxShape.OfHunter, HunterHide, 6, SkillFxArt.HunterScrap + (seed + i & 1) + 2, -dx * back - dy * (i - 1.5f) * 7, -dy * back + dx * (i - 1.5f) * 7 - 6 * age, 1 - age, 500 * age + 90 * i);
                    }
                    Aura(o, HunterHide, size * 1.2f, 0, 0, 0.35f);
                    FxLayers.Light(o, HunterHide, 24, 0.3f);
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
                    if (t < 0.05f) Put(o, FxShape.Glint, HunterHide, 9, 2, 0, 2, 1);
                    HunterPress(o, t, 0, 0, 0, R * 1.2f, seed);
                    HunterBits(o, 6, t, 0.08f, 0.45f, 4, R * 1.5f, seed, 0, 4, 12);
                    // Drawn tight: everything in to the middle, and the knot bites.
                    for (int i = 0; i < 8; i++)
                    {
                        float u = U(t, 0.02f, 0.14f), a = i * 45 + 20;
                        if (u > 0 && u < 1) Put(o, FxShape.Streak, HunterHide, 8, 2, Cos(a) * R * (1.5f - 1.1f * u), 2 + Sin(a) * R * (1.5f - 1.1f * u), 1, a + 180);
                    }
                    if (In(t, 0.14f, 0.3f)) Put(o, FxShape.Glint, HunterHide, 13, 2, 0, 4, 1 - U(t, 0.2f, 0.3f));
                    Ring(o, HunterHide, t, 0.14f, R * 1.1f, 2, ground: true);
                    return 0.75f;
                case "bear_trap":
                    HunterPress(o, t, 0.06f, 0, 0, R * 1.3f, seed);
                    for (int i = 0; i < 8; i++)
                    {
                        // Teeth driven in from every side, to where they meet.
                        float u = U(t, 0, 0.07f), a = i * 45 + 22;
                        Put(o, FxShape.Shard, HunterIron, 9, 0, Cos(a) * R * (1.4f - 0.75f * u), 5 + Sin(a) * R * (1.2f - 0.7f * u), t < 0.07f ? 1 : 1 - U(t, 0.2f, 0.34f), a + 180);
                    }
                    if (In(t, 0.05f, 0.2f)) Put(o, FxShape.Glint, HunterIron, 15, 2, 0, 6, 1 - U(t, 0.12f, 0.2f));
                    FxLayers.Embers(o, HunterIron, 10, t, 0.06f, R * 1.1f, seed, 0, 6);
                    HunterBits(o, 6, t, 0.07f, 0.5f, 4, R * 1.7f, seed, 0, 4, 14, size: 8);
                    Ring(o, HunterIron, t, 0.06f, R * 1.2f, 2, ground: true);
                    return 0.9f;
                case "hunters_shot":
                    // Barbed: it goes in and will not come out.
                    if (t < 0.09f) Put(o, FxShape.Glint, HunterIron, 11, 2, 0, 0, 1);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = face + 180 + 38 * (i - 1), far = 5 + 9 * Out(U(t, 0, 0.12f));
                        Put(o, FxShape.Shard, HunterIron, 9, 0, Cos(a) * far, Sin(a) * far, 1 - U(t, 0.2f, 0.36f), a);
                    }
                    Slash(o, HunterHide, t, 0, 0.18f, 36, 3, 0, 0, face);
                    HunterBits(o, 5, t, 0.02f, 0.36f, 3, 24, seed, 0, 0, 7, 200, face + 180, 7);
                    Ring(o, HunterHide, t, 0, 14, 2);
                    Puffs(o, HunterDust, 3, t, 0.02f, 0.34f, 2, 12, seed, 5, 0.5f);
                    FxLayers.Light(o, HunterHide, 24, 0.4f * (1 - U(t, 0, 0.3f)));
                    return 0.5f;
                case "net_throw":
                    // The weights come down all round, one after another, and the round is shut.
                    for (int i = 0; i < 12; i++)
                    {
                        float at = 0.02f + 0.006f * (i * 5 % 12), a = i * 30 + 15;
                        if (!In(t, at, at + 0.4f)) continue;
                        float u = (t - at) / 0.4f;
                        Put(o, FxShape.Smoke, HunterDust, 8, Math.Min(3, (int)(u * 4)), Cos(a) * R * (1 + 0.2f * u), Sin(a) * R * (1 + 0.2f * u) + 3 * u, 0.7f * (1 - u), 0, true);
                    }
                    Ring(o, HunterHide, t, 0, R, 3, 0.06f, 0.4f, ground: true);
                    HunterBits(o, 6, t, 0.04f, 0.45f, R * 0.5f, R * 1.4f, seed, 0, 2, 9);
                    for (int i = 0; i < 8; i++)
                    {
                        float u = U(t, 0.3f, 0.42f), a = i * 45;
                        if (u > 0 && u < 1) Put(o, FxShape.Streak, HunterHide, 9, 2, Cos(a) * R * (1.1f - 0.6f * u), 2 + Sin(a) * R * (1.1f - 0.6f * u), 1, a + 180);
                    }
                    if (In(t, 0.4f, 0.54f)) Put(o, FxShape.Glint, HunterHide, 11, 2, 0, 5, 1 - U(t, 0.46f, 0.54f));
                    return 0.95f;
                case "decoy":
                {
                    float blast = FxLayers.Blast(o, t, R, HunterHide, seed, 12, 5, true, 1.05f);
                    Fly(o, FxShape.Streak, FxRamp.Gold, 6, 1, 16, t, 0.02f, 0.7f, 4, R * 1.5f, seed, 20, -12, 0, 8, true);
                    HunterBits(o, 9, t, 0.02f, 0.7f, 4, R * 1.6f, seed + 3, 0, 8, 22, size: 10);
                    // Its bell, thrown up, still ringing.
                    if (In(t, 0.03f, 0.8f))
                    {
                        float u = U(t, 0.03f, 0.8f);
                        Put(o, FxShape.Glint, FxRamp.Gold, 9, (int)(t * 24) & 1, R * 0.5f * u, 14 + 150 * u * (1 - u), 1 - u * u, 700 * u);
                    }
                    Sound(o, FxRamp.Gold, t, 0.03f, R * 1.3f, 0.7f);
                    Sound(o, FxRamp.Gold, t, 0.25f, R * 1.7f, 0.5f);
                    return Math.Max(blast, 1.1f);
                }
                case "blast_trap":
                {
                    float blast = FxLayers.Blast(o, t, R, FxRamp.Powder, seed, 16, 7, true, 1.2f);
                    HunterBits(o, 12, t, 0.02f, 0.75f, 6, R * 2f, seed, 0, 6, 28, size: 10);
                    FxLayers.Embers(o, FxRamp.Powder, 12, t, 0.12f, R * 1.4f, seed + 5, 0, 6, life: 0.5f);
                    return Math.Max(blast, 1.4f);
                }
                case "drive_hunt":
                {
                    const float shut = 0.05f;
                    FxLayers.Embers(o, HunterIron, 16, t, shut, R * 1.2f, seed, 0, 30, life: 0.5f);
                    HunterBits(o, 16, t, shut, 0.8f, 10, R * 2.6f, seed, 0, 12, 34, size: 12);
                    HunterPress(o, t, shut, 0, 0, R, seed);
                    HunterPress(o, t, 0.46f, 0, 0, R * 1.3f, seed + 1);
                    FxLayers.Embers(o, HunterIron, 12, t, 0.46f, R, seed + 2, 0, 50, life: 0.4f);
                    // As it comes to pieces.
                    HunterBits(o, 14, t, 1.24f, 0.8f, 20, R * 2.2f, seed + 7, 0, 40, 12, size: 12);
                    Ring(o, HunterIron, t, shut, R, 3, 0.05f, 0.4f, ground: true);
                    return 2.5f;
                }
                default:
                    return -1;
            }
        }

        // ---- while it lasts ----

        static float HunterLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "hunting_instinct") return -1;
            int seed = c.Seed;
            // A slow heart: two beats and a wait, close round the feet; prints that come and go, and scent off the ground.
            float beat = Frac(t / 1.1f) * 1.1f;
            for (int i = 0; i < 2; i++)
            {
                float u = U(beat, 0.2f * i, 0.2f * i + 0.4f);
                if (u > 0 && u < 1) Put(o, FxShape.Broken, HunterHide, SkillFxArt.Even(16 + 16 * Out(u)), SkillFxArt.BrokenFrame(1, 6, 0), 0, 0, 0.6f * (1 - u), 0, true);
            }
            for (int i = 0; i < 4; i++)
            {
                float at = t * 0.8f + i * 0.25f, u = Frac(at), way = Rnd(seed, (int)at * 4 + i, 831) * 360, far = 15 + 8 * Rnd(seed, (int)at * 4 + i, 832);
                Put(o, Sg, HunterHide, 1, SkillFxArt.SignStep, Cos(way) * far, Sin(way) * far * 0.8f, 0.75f * (float)Math.Sin(u * Math.PI), way - 90, true);
            }
            for (int i = 0; i < 5; i++)
            {
                float at = t * 0.7f + i * 0.2f, u = Frac(at), x = (Rnd(seed, (int)at * 5 + i, 833) - 0.5f) * 26;
                Put(o, FxShape.Dot, HunterHide, 2, i % 2 == 0 ? 2 : 1, x + 2 * Sin(u * 400 + 70 * i), 22 * u, 0.8f * (float)Math.Sin(u * Math.PI));
            }
            Aura(o, HunterHide, 32, 0, 2, 0.28f + 0.1f * (1 - U(beat, 0, 0.3f)), true);
            return 0;
        }
    }
}
