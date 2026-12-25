using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The berserker's reworked effects (Docs/PlayerMotion.md 3 and 4): strokes torn rather than drawn, floor that breaks
    // and stands up in slabs, blood in drops and in steam. Dark crimson, dust, iron; embers for heat, never a fire. The
    // times are the motions' (HeroArt.Skills.Berserker.cs).
    static partial class SkillFx
    {
        static partial void BerserkerNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = BerserkerCast(skill, c, t, o); break;
                case FxProgram.Hit: life = BerserkerHit(skill, c, t, o); break;
                case FxProgram.Loop: life = BerserkerLoop(skill, c, t, o); break;
            }
        }

        // ---- the class's own pieces ----

        // A stroke torn through the air round an angle: two broad sweeps that do not lie on each other, and splinters
        // ripped off their outer edge as the blade passes, leaning the way it went.
        static void BerserkerRip(List<FxStamp> o, float t, float from, float life, float radius, int degrees, float cx, float cy, float angle, int seed, int teeth, bool clockwise = false)
        {
            if (!In(t, from, from + life)) return;
            int way = clockwise ? -1 : 1;
            Sweep(o, Blood, t, from, life * 0.85f, radius, degrees, cx, cy, angle, clockwise);
            Sweep(o, Blood, t, from + 0.02f, life * 0.8f, radius * 0.74f, (int)(degrees * 0.8f), cx + Cos(angle) * 2, cy + Sin(angle) * 2 - 1, angle - way * 17, clockwise, 0.9f);
            for (int i = 0; i < teeth; i++)
            {
                float along = (i + 0.2f + 0.6f * Rnd(seed, i, 71)) / teeth, born = from + 0.05f * along, own = life * (0.6f + 0.4f * Rnd(seed, i, 72)), u = (t - born) / own;
                if (u < 0 || u >= 1) continue;
                float at = angle + way * (along - 0.5f) * degrees * 0.95f, far = radius * (0.9f + 0.05f * Rnd(seed, i, 73)) + radius * 0.3f * Out(u);
                int size = Math.Max(3, (int)(radius * (0.2f + 0.16f * Rnd(seed, i, 74)) * (1 - 0.6f * u)));
                Put(o, FxShape.Shard, Blood, size, i % 3 == 0 ? 2 : 0, cx + Cos(at) * far, cy + Sin(at) * far, 1 - u * u, at + way * (58 - 26 * u));
            }
        }

        // Drops of blood thrown along a stroke, falling as they go. Long ones first, dots after.
        static void BerserkerDrops(List<FxStamp> o, int count, float t, float from, float life, float near, float far, int seed, float cx, float cy, float cone, float toward)
        {
            if (!In(t, from, from + life * 1.2f)) return;
            for (int i = 0; i < count; i++)
            {
                float own = life * (0.7f + 0.5f * Rnd(seed, i, 75)), u = (t - from) / own;
                if (u >= 1) continue;
                float at = toward + ((i + Rnd(seed, i, 76)) / count - 0.5f) * cone, d = near + (far * (0.5f + 0.5f * Rnd(seed, i, 77)) - near) * Out(u);
                float x = cx + Cos(at) * d, y = cy + Sin(at) * d * 0.9f + 9 * u * (1 - 1.9f * u);
                if (u < 0.45f) Put(o, FxShape.Ember, Blood, i % 2 == 0 ? 6 : 4, u < 0.2f ? 1 : 2, x, y, 1, at);
                else Put(o, FxShape.Dot, Blood, i % 3 == 0 ? 3 : 2, u < 0.7f ? 2 : 1, x, y, 1 - 0.7f * U(u, 0.7f, 1));
            }
        }

        // Floor broken open: cracks forking away inside a cone (a whole round at 360), one in three lit from below.
        static void BerserkerGround(List<FxStamp> o, float t, float from, float until, float reach, int count, float cx, float cy, float cone, float toward, int seed)
        {
            if (!In(t, from, until)) return;
            float age = t - from, open = Out(U(age, 0, 0.1f)), fade = U(until - t, 0, 0.3f);
            for (int i = 0; i < count; i++)
            {
                float at = toward + ((i + 0.25f + 0.5f * Rnd(seed, i, 78)) / count - 0.5f) * cone, far = reach * (0.65f + 0.35f * Rnd(seed, i, 79)) * open;
                int size = SkillFxArt.Step4(far);
                bool lit = i % 3 == 0;
                Put(o, FxShape.Crack, lit ? Blood : FxRamp.Dust, size, SkillFxArt.SplitFrame(i + seed, lit ? age < 0.3f ? 0 : age < 0.7f ? 1 : 2 : 2), cx + Cos(at) * size / 2, cy + Sin(at) * size / 2 * 0.9f, fade, at, true);
            }
        }

        // A slab heaved out of the floor on its end: up in a jolt, it stands, and it goes to pieces where it stood.
        static void BerserkerSlab(List<FxStamp> o, float t, float from, float stands, int tall, float x, float y, float lean, int seed)
        {
            float age = t - from;
            if (age < 0 || age >= stands + 0.34f) return;
            if (age < stands)
            {
                float up = age < 0.07f ? 0.35f + 0.8f * age / 0.07f : 1.1f - 0.1f * U(age, 0.07f, 0.13f);
                // A heaved-up lump of dark rock, every other one with a slab tipped over behind it, and rubble round the
                // foot. (Slabs standing straight in pairs read as fir trees.)
                int size = Math.Max(5, (int)(tall * up)), side = (seed & 2) == 0 ? 1 : -1;
                bool slab = (seed & 1) == 0;
                float tilt = 90 + lean * 0.5f - side * 32;
                if (slab) Put(o, FxShape.Shard, FxRamp.Smoke, size, 2, x + Cos(tilt) * size * 0.38f, y + Sin(tilt) * size * 0.38f, 1, tilt);
                else Put(o, FxShape.Puddle, FxRamp.Smoke, SkillFxArt.Even(Math.Max(6, size * 0.85f)), seed >> 1 & 3, x, y + size * 0.34f);
                Put(o, FxShape.Puddle, FxRamp.Dust, SkillFxArt.Even(Math.Max(6, size * 0.52f)), (seed >> 1) + 1 & 3, x - side * size * (slab ? 0.1f : 0.32f), y + size * 0.14f);
                Put(o, FxShape.Chunk, FxRamp.Smoke, 5, 4 + (seed & 3), x + side * 5, y);
                return;
            }
            float u = (age - stands) / 0.34f;
            for (int k = 0; k < 2; k++)
            {
                float way = k == 0 ? -1 : 1;
                Put(o, FxShape.Chunk, FxRamp.Dust, 5 - k, 4 + ((seed + k) & 3), x + way * (2 + 7 * u), y + tall * (0.3f + 0.35f * k) * (1 - u * u) + 6 * u * (1 - u), 1 - U(u, 0.75f, 1));
            }
            Put(o, FxShape.Smoke, FxRamp.Dust, 9, Math.Min(3, (int)(u * 4)), x, y + 3 + 4 * u, 0.6f * (1 - 0.6f * u));
        }

        // Blood coming off a body as steam: clots of it climbing, swelling and thinning, never a flame's tongue.
        static void BerserkerSteam(List<FxStamp> o, float t, float from, float until, int count, float wide, float high, float big, int seed, float cx, float cy, float alpha = 1)
        {
            if (!In(t, from, until)) return;
            float all = alpha * Math.Min(1, (t - from) / 0.08f) * U(until - t, 0, 0.35f);
            for (int i = 0; i < count; i++)
            {
                float turn = (t - from) * (1.1f + 0.5f * Rnd(seed, i, 80)) + Rnd(seed, i, 81), p = Frac(turn);
                float x = cx + (Rnd(seed, i + 13 * (int)turn, 82) - 0.5f) * wide * (1 - 0.35f * p) + 3 * (float)Math.Sin(p * 7 + i), y = cy + high * p;
                int size = Math.Max(4, (int)(big * (i % 2 == 0 ? 0.5f + 0.5f * p : 0.35f + 0.3f * p)));
                Put(o, FxShape.Smoke, Blood, size, Math.Min(3, (int)(p * 4)), x, y, all * (1 - 0.6f * p));
                if (i % 3 == 0) Put(o, FxShape.Dot, Blood, 2, 2, x + 4, y + 5 * p, all * (1 - p));
            }
        }

        // The feet set as the button goes down, before the blow itself has come.
        static void BerserkerBrace(List<FxStamp> o, float t, int seed, float cx, float cy)
        {
            BerserkerDrops(o, 3, t, 0, 0.22f, 3, 11, seed + 61, cx, cy, 160, 90);
            Puffs(o, FxRamp.Dust, 3, t, 0, 0.3f, 3, 11, seed + 60, 5, 0.6f, cx, cy, 2);
        }

        // The floor shoved outward: a ring that has come apart into arcs, never a clean circle.
        static void BerserkerShove(List<FxStamp> o, FxRamp ramp, float t, float at, float reach, float life, float cx, float cy, int seed)
        {
            float u = U(t, at, at + life);
            if (u <= 0 || u >= 1) return;
            Put(o, FxShape.Broken, ramp, SkillFxArt.Even(2 * reach * (0.35f + 0.65f * Out(u))), SkillFxArt.BrokenFrame(3 - (int)(2.4f * u), 5 + (seed & 1), seed), cx, cy, 1 - u * u, 0, true);
        }

        // A heart's beat over the floor: a thick ring and a thinner one close behind it.
        static void BerserkerBeat(List<FxStamp> o, float t, float at, float radius, float cx, float cy)
        {
            Ring(o, Blood, t, at, radius, 3, 0.14f, 0.3f, cx, cy, true);
            Ring(o, Blood, t, at + 0.05f, radius * 0.62f, 2, 0.12f, 0.24f, cx, cy, true);
        }

        // ---- what they do ----

        static float BerserkerCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            switch (skill)
            {
                // 1: one torn stroke, right to left, and what it draws.
                case "blood_slash":
                {
                    BerserkerRip(o, t, 0.03f, 0.3f, R - 3, 160, 0, 4, face, seed, 7);
                    BerserkerDrops(o, 11, t, 0.06f, 0.46f, R * 0.6f, R * 1.35f, seed, 0, 4, 130, face + 34);
                    Puffs(o, FxRamp.Dust, 3, t, 0.05f, 0.5f, 3, 11, seed, 6, 0.4f, -dx * 4, -dy * 4, 3);
                    if (In(t, 0.03f, 0.2f)) FxLayers.Light(o, Blood, R, 0.7f * (1 - U(t, 0.08f, 0.2f)), dx * R * 0.5f, 4 + dy * R * 0.5f, 2);
                    return 0.62f;
                }
                // 3: a roar that the floor feels: broken arcs shoved out ahead of the mouth, grit jumping, heat off the back.
                case "berserk_cry":
                {
                    const float roar = 0.09f;
                    for (int k = 0; k < 3; k++)
                    {
                        float from = roar + 0.09f * k, u = U(t, from, from + 0.34f);
                        if (u <= 0 || u >= 1) continue;
                        Put(o, FxShape.Broken, k == 1 ? FxRamp.Dust : Blood, SkillFxArt.Even(14 + 46 * Out(u)), SkillFxArt.BrokenFrame(u < 0.4f ? 3 : 2, 5 + k, k * 3 + (int)(u * 3)), 0, 2, 1 - u * u, 0, true);
                    }
                    BerserkerBrace(o, t, seed, c.AwayX, c.AwayY);
                    BerserkerGround(o, t, roar, 0.78f, 15, 5, 0, 0, 360, seed * 31, seed);
                    Fly(o, FxShape.Chunk, FxRamp.Dust, 3, 4 + (seed & 3), 6, t, roar + 0.02f, 0.42f, 8, 24, seed, 11, 0, 0, 0);
                    BerserkerSteam(o, t, roar, 0.86f, 6, 16, 20, 10, seed, c.AwayX, c.AwayY + 8);
                    if (In(t, roar, 0.4f)) FxLayers.Light(o, Blood, 34, 0.8f * (1 - U(t, 0.15f, 0.4f)), 0, Body, 2);
                    return 0.88f;
                }
                // 5: the kick off the floor and the way through the air, bent and red. The landing is the Hit's.
                case "leap_strike":
                {
                    // Already down when it is seen here, more often than not: then only the end of the way is drawn, behind them.
                    float ax = c.AwayX, ay = c.AwayY, way = (float)Math.Sqrt(ax * ax + ay * ay), bx = 0, by = 0;
                    bool landed = way < 12;
                    if (landed) { ax = dx * 46; ay = dy * 46; bx = c.AwayX - ax; by = c.AwayY - ay; }
                    else BerserkerGround(o, t, 0, 0.5f, 12, 4, 0, 0, 200, face + 180, seed);
                    Puffs(o, FxRamp.Dust, 5, t, 0, 0.5f, 3, 15, seed, 8, 0.6f, bx * 0.5f, by * 0.5f, 4);
                    Fly(o, FxShape.Chunk, FxRamp.Dust, 3, 5, 4, t, 0, 0.36f, 3, 16, seed, 9, 0, bx * 0.5f, by * 0.5f, cone: 140, toward: face + 180);
                    const int marks = 9;
                    for (int i = 0; i < marks; i++)
                    {
                        // The arc of the leap, thickest where it comes down.
                        float p = (i + 0.5f) / marks, from = 0.1f * p, u = (t - from) / (0.2f + 0.12f * p);
                        if (u < 0 || u >= 1 || landed && i < 2) continue;
                        float high = 4 + 26 * 4 * p * (1 - p), tilt = (float)Math.Atan2(ay + 104 * (1 - 2 * p), ax) * Deg;
                        Put(o, FxShape.Streak, Blood, 8 + (int)(6 * p), u < 0.4f ? 3 : u < 0.7f ? 2 : 1, bx + ax * p, by + ay * p + high, 1 - u * u, tilt);
                        if (i % 2 == 0) Put(o, FxShape.Dot, Blood, 2, 2, bx + ax * p - 3, by + ay * p + high - 12 * u, 1 - u);
                    }
                    return 0.54f;
                }
                // 8: the palm drawn down the blade, the fist closed on it, and the heart that answers, twice.
                case "bloodthirst":
                {
                    float sx = c.AwayX, sy = c.AwayY, px = sx + dx * 6 - dy * 2, py = sy + 8 + dy * 6 + dx * 2;
                    BerserkerBrace(o, t, seed, sx, sy);
                    if (In(t, 0.06f, 0.24f))
                    {
                        float u = U(t, 0.06f, 0.18f);
                        for (int k = 0; k < 4; k++) if (u > k * 0.22f) Put(o, FxShape.Ember, Blood, 5, k & 1, px + dx * (k * 3 - 2) - dy * k * 2, py + dy * (k * 3 - 2) + dx * k * 2, 1 - U(t, 0.18f, 0.24f), face + 30);
                    }
                    BerserkerDrops(o, 7, t, 0.12f, 0.36f, 2, 13, seed, px, py, 200, -90);
                    if (In(t, 0.16f, 0.36f))
                    {
                        // Drawn back into the fist.
                        float u = U(t, 0.16f, 0.36f);
                        for (int i = 0; i < 9; i++)
                        {
                            float at = i * 40 + 100 * u, far = 24 * (1 - u * u) * (0.7f + 0.3f * Rnd(seed, i, 83)) + 2;
                            Put(o, FxShape.Ember, Blood, 5, 1, px + Cos(at) * far, py + Sin(at) * far, 0.4f + 0.6f * u, at + 200);
                        }
                    }
                    if (In(t, 0.3f, 0.42f)) Put(o, FxShape.Glint, Blood, t < 0.35f ? 11 : 7, 1, px, py, 1 - U(t, 0.36f, 0.42f));
                    BerserkerBeat(o, t, 0.34f, 26, sx, sy);
                    BerserkerBeat(o, t, 0.48f, 38, sx, sy);
                    for (int k = 0; k < 2; k++) if (In(t, 0.34f + 0.14f * k, 0.42f + 0.14f * k)) Put(o, FxShape.Lump, Blood, 6 + k, 4 + k, sx + dx * 2, sy + Body + 1, 0.9f);
                    BerserkerSteam(o, t, 0.36f, 0.92f, 4, 12, 15, 8, seed, sx, sy + 9);
                    if (In(t, 0.34f, 0.75f)) FxLayers.Light(o, Blood, 32, 0.75f * (1 - U(t, 0.5f, 0.75f)), sx, sy + Body, 2);
                    return 0.94f;
                }
                // 11: the first heave of it and, two seconds on, what is left on the floor. The turning is the Loop's.
                case "berserk_whirl":
                {
                    BerserkerRip(o, t, 0.03f, 0.32f, R * 0.95f, 260, 0, 4, face + 40, seed, 9);
                    BerserkerGround(o, t, 0.06f, 1.1f, R * 0.6f, 6, 0, 0, 360, seed * 17, seed);
                    Puffs(o, FxRamp.Dust, 7, t, 0.05f, 0.6f, 8, R, seed, 9, 0.55f, 0, 0, 5);
                    BerserkerDrops(o, 8, t, 0.08f, 0.44f, R * 0.5f, R * 1.3f, seed, 0, 4, 360, face);
                    if (In(t, 0.03f, 0.3f)) FxLayers.Light(o, Blood, R * 1.1f, 0.8f * (1 - U(t, 0.1f, 0.3f)), 0, 4, 2);
                    return 1.12f;
                }
                // 15: the fist on the chest. Iron closes about them at the first, and the second rings it.
                case "ignore_pain":
                {
                    const float one = 0.08f, two = 0.26f, stands = 0.46f;
                    float sx = c.AwayX, sy = c.AwayY;
                    BerserkerBrace(o, t, seed, sx, sy);
                    for (int k = 0; k < 6; k++)
                    {
                        // Six rough plates, slammed in from outside, settling closer at the second blow, thrown wide at the last.
                        if (!In(t, one, 0.98f)) break;
                        float at = 30 + 60 * k, near = 34 - 18 * Out(U(t, one, one + 0.09f)) - 3 * Out(U(t, two, two + 0.05f)) + 5 * Out(U(t, stands, stands + 0.1f)), fall = U(t, 0.74f, 0.98f);
                        Put(o, FxShape.Shard, FxRamp.Steel, 12 - (k & 1) * 2, 2, sx + Cos(at) * near, sy + Body + Sin(at) * near * 0.9f - 9 * fall * fall, 1 - fall, at + 90 + (k % 2 == 0 ? 8 : -8) + 50 * fall);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float from = k == 0 ? one : two;
                        if (In(t, from, from + 0.1f)) Put(o, FxShape.Glint, k == 0 ? Blood : FxRamp.Steel, 9 + 4 * k, 2, sx + dx * 3, sy + Body + dy * 3, 1 - U(t, from + 0.05f, from + 0.1f));
                        FxLayers.Embers(o, k == 0 ? Blood : FxRamp.Fire, 5 + 2 * k, t, from, 14 + 6 * k, seed + k, sx + dx * 3, sy + Body, life: 0.24f);
                        BerserkerShove(o, k == 0 ? Blood : FxRamp.Steel, t, from, 15 + 11 * k, 0.3f, sx, sy, seed + k);
                    }
                    BerserkerGround(o, t, two, 1.05f, 18, 6, sx, sy, 360, seed * 13, seed);
                    BerserkerSteam(o, t, stands, 1.05f, 5, 16, 16, 9, seed, sx, sy + 8);
                    if (In(t, one, 0.6f)) FxLayers.Light(o, Blood, 36, 0.8f * (1 - U(t, 0.3f, 0.6f)), sx, sy + Body, 2);
                    return 1.06f;
                }
                // 19: down with all of it, and a boot after it. The floor goes twice, the second time standing up.
                case "crush":
                {
                    const float down = 0.09f, stamp = 0.36f, life = 1.16f;
                    float hx = dx * R * 0.55f, hy = dy * R * 0.55f;
                    BerserkerBrace(o, t, seed, 0, 0);
                    if (In(t, 0.05f, 0.2f))
                    {
                        // The fall of the blade, a broad stroke straight down the way faced.
                        float u = U(t, 0.05f, 0.2f);
                        for (int k = -1; k <= 1; k++) Put(o, FxShape.Streak, k == 0 ? FxRamp.Steel : Blood, 26 - 4 * Math.Abs(k), 3 - (int)(2 * u), hx - dy * k * 3, hy + dx * k * 3 + 8 * (1 - u), 1 - u * u, face);
                    }
                    BerserkerGround(o, t, down, life, R, 7, dx * 7, dy * 7, 100, face, seed);
                    Put(o, FxShape.Scorch, FxRamp.Dust, 24, 4 + (seed & 3), hx, hy, In(t, down, life) ? 0.7f * U(life - t, 0, 0.35f) : 0, 0, true);
                    Puffs(o, FxRamp.Dust, 6, t, down, 0.4f, 5, R * 0.55f, seed + 9, 6, 0.7f, hx, hy + 1, 3);
                    BerserkerShove(o, Blood, t, down, R * 0.75f, 0.3f, hx, hy, seed);
                    BerserkerDrops(o, 8, t, down, 0.42f, 4, R * 1.1f, seed, hx, hy + 3, 150, face);
                    for (int k = 0; k < 5; k++)
                    {
                        float at = face + (k - 2) * 27, far = R * (k % 2 == 0 ? 0.92f : 0.56f);
                        BerserkerSlab(o, t, stamp + 0.02f * Math.Abs(k - 2), 0.36f + 0.05f * (k & 1), k == 2 ? 19 : k % 2 == 0 ? 15 : 12, Cos(at) * far, Sin(at) * far * 0.95f - 3, Cos(at) * -14 + (k - 2) * 4, seed + k);
                    }
                    BerserkerShove(o, FxRamp.Dust, t, stamp, R * 0.85f, 0.34f, hx, hy, seed + 3);
                    Puffs(o, FxRamp.Dust, 5, t, stamp, 0.95f, 5, R * 0.8f, seed, 8, 0.5f, hx, hy, 6);
                    if (In(t, down, 0.6f)) FxLayers.Light(o, Blood, R * 1.1f, 0.85f * (1 - U(t, 0.2f, 0.6f)), hx, hy + 3, 2);
                    return life;
                }
                // 28: thrown, taut, hauled: three beats of the same chain.
                case "chain_pull": return BerserkerChainFx(c, t, o, dx, dy, face);
                // 32: down on a knee, and the floor sinks with them; what is left climbs up off them; and they stand.
                case "last_stand":
                {
                    const float down = 0.1f, rise = 0.32f, stand = 0.6f, life = 1.5f;
                    float sx = c.AwayX, sy = c.AwayY;
                    Darken(o, FxRamp.Smoke, t, 0, 0.1f, stand, 0.3f, 54, 0.5f, sx, sy);
                    BerserkerGround(o, t, down, life, 34, 9, sx, sy, 360, seed * 23, seed);
                    BerserkerShove(o, FxRamp.Dust, t, down, 30, 0.3f, sx, sy, seed);
                    FxLayers.Embers(o, FxRamp.Steel, 5, t, down, 14, seed, sx + dx * 6, sy + dy * 6, life: 0.2f);
                    if (In(t, rise, stand))
                    {
                        // Blood on the floor running back up into them, faster as they rise.
                        float u = U(t, rise, stand);
                        for (int i = 0; i < 14; i++)
                        {
                            float p = Frac(u * 1.6f + Rnd(seed, i, 84)), at = i * 25.7f + 60 * p, far = 40 * (1 - p) + 3;
                            Put(o, FxShape.Ember, Blood, p < 0.5f ? 4 : 6, 1, sx + Cos(at) * far, sy + Sin(at) * far * 0.7f + 10 * p * p, 0.3f + 0.7f * p, at + 190);
                        }
                    }
                    for (int k = 0; k < 6; k++)
                    {
                        // A ring of slabs stands up with them, leaning out.
                        float at = 30 + 60 * k;
                        BerserkerSlab(o, t, stand + 0.015f * k, 0.44f + 0.04f * (k & 1), 14 + 4 * (k & 1), sx + Cos(at) * 29, sy + Sin(at) * 21 - 3, Cos(at) * -20, seed + k);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float from = stand + 0.08f * k, u = U(t, from, from + 0.4f);
                        if (u > 0 && u < 1) Put(o, FxShape.Broken, Blood, SkillFxArt.Even(24 + 66 * Out(u)), SkillFxArt.BrokenFrame(3 - (int)(2 * u), 6 + k, 2 * k), sx, sy + 2, 1 - u * u, 0, true);
                    }
                    if (In(t, stand, stand + 0.16f)) Put(o, FxShape.Glint, FxRamp.Steel, t < stand + 0.07f ? 15 : 9, 2, sx + dy * 8, sy + 26, 1 - U(t, stand + 0.09f, stand + 0.16f));
                    BerserkerSteam(o, t, stand - 0.04f, life, 9, 24, 32, 14, seed, sx, sy + 6);
                    if (In(t, down, stand)) FxLayers.Light(o, Blood, 30, 0.5f + 0.3f * U(t, rise, stand), sx, sy, 1);
                    if (In(t, stand, life)) FxLayers.Light(o, Blood, 62, 1 - 0.9f * U(t, stand + 0.1f, life), sx, sy + Body, 2);
                    return life;
                }
                case "blood_frenzy": return BerserkerFrenzyFx(c, t, o, dx, dy, face);
                case "ground_rift": return BerserkerRiftFx(c, t, o, dx, dy, face);
                default: return -1;
            }
        }

        static float BerserkerChainFx(in FxContext c, float t, List<FxStamp> o, float dx, float dy, float face)
        {
            const float thrown = 0.07f, bites = 0.15f, first = 0.24f, second = 0.38f, home = 0.5f, life = 0.98f;
            int seed = c.Seed;
            float reach = c.Length > 0 ? Math.Max(12, c.Length - 6) : ChainReach, x0 = dx * 7, y0 = 6 + dy * 7;
            float tip = t < bites ? reach * U(t, thrown, bites) : t < first ? reach : t < second ? reach * (1 - 0.45f * Out(U(t, first, first + 0.09f))) : reach * 0.55f * (1 - Out(U(t, second, home)));
            BerserkerBrace(o, t, seed, 0, 0);
            if (In(t, thrown, home) && tip > 6)
            {
                // Links, turned face and edge by turns: slack and waving on the way out, a bar when it bites, jumping at each haul.
                float slack = t < bites ? 5 : t < bites + 0.05f ? 2.5f : t < first ? 0 : 2.2f * (1 - U(Frac((t - first) / 0.14f), 0, 0.6f));
                int links = Math.Clamp((int)(tip / 6), 1, 16);
                for (int i = 0; i < links; i++)
                {
                    float p = (i + 0.5f) / links, d = tip * p, wave = slack * (float)Math.Sin(p * 9 + t * 50) * (float)Math.Sin(p * Math.PI);
                    float x = x0 + dx * d - dy * wave, y = y0 + dy * d + dx * wave;
                    if (i % 2 == 0) Put(o, FxShape.Edge, FxRamp.Steel, 6, 1, x, y);
                    else Put(o, FxShape.Streak, FxRamp.Steel, 7, 2, x, y, 1, face);
                }
                Put(o, FxShape.Shard, FxRamp.Steel, 11, 2, x0 + dx * (tip + 3), y0 + dy * (tip + 3), 1, face);
                for (int k = -1; k <= 1; k += 2) Put(o, FxShape.Shard, FxRamp.Steel, 7, 0, x0 + dx * tip - dy * 4 * k, y0 + dy * tip + dx * 4 * k, 1, face + 180 - 42 * k);
            }
            // Torn air along the throw, blood at the bite.
            if (In(t, thrown, 0.26f)) for (int k = -1; k <= 1; k += 2)
                Put(o, FxShape.Streak, Blood, SkillFxArt.Step4(reach * 0.5f), t < 0.16f ? 2 : 1, x0 + dx * tip * 0.6f - dy * 5 * k, y0 + dy * tip * 0.6f + dx * 5 * k, 1 - U(t, 0.15f, 0.26f), face);
            float ex = x0 + dx * reach, ey = y0 + dy * reach;
            BerserkerDrops(o, 9, t, bites, 0.42f, 3, 22, seed, ex, ey, 200, face + 180);
            BerserkerShove(o, Blood, t, bites, 19, 0.28f, ex, ey - 6, seed);
            if (In(t, bites, bites + 0.1f)) Put(o, FxShape.Glint, FxRamp.Steel, t < bites + 0.05f ? 13 : 7, 2, ex, ey);
            // The furrow of what is dragged, and their own heels dug in.
            const int furrow = 5;
            for (int j = 0; j < furrow; j++)
            {
                float p = 1 - (j + 0.5f) / furrow, from = first + 0.045f * j;
                if (!In(t, from, life)) continue;
                Put(o, FxShape.Crack, j % 2 == 0 ? Blood : FxRamp.Dust, SkillFxArt.Step4(reach / furrow + 2), SkillFxArt.SplitFrame(j + seed, t - from < 0.25f ? 0 : 1), dx * (8 + reach * p), dy * (8 + reach * p), U(life - t, 0, 0.3f), face + 180, true);
                float u = (t - from) / 0.42f;
                if (u < 1) Put(o, FxShape.Smoke, FxRamp.Dust, 8, Math.Min(3, (int)(u * 4)), dx * (8 + reach * p) - dy * (j % 2 == 0 ? 5 : -5), dy * (8 + reach * p) + 5 * u, 0.6f * (1 - 0.6f * u));
            }
            for (int k = 0; k < 2; k++)
            {
                float at = k == 0 ? first : second;
                BerserkerGround(o, t, at, life, 13 + 4 * k, 4, dx * 4, dy * 4, 150, face, seed + k);
                Fly(o, FxShape.Chunk, FxRamp.Dust, 3, 4 + k, 4, t, at, 0.34f, 3, 15, seed + k, 8, 0, dx * 4, dy * 4, cone: 160, toward: face);
            }
            // And it arrives.
            BerserkerRip(o, t, home - 0.02f, 0.34f, 32, 170, dx * 2, 5 + dy * 2, face, seed, 8, true);
            BerserkerShove(o, FxRamp.Dust, t, home, 34, 0.34f, dx * 10, dy * 10, seed + 1);
            BerserkerDrops(o, 7, t, home, 0.4f, 8, 38, seed + 4, dx * 8, 5 + dy * 8, 170, face);
            for (int k = 0; k < 3; k++) BerserkerSlab(o, t, home + 0.02f * k, 0.22f, 13 + 3 * (k & 1), Cos(face + 48 * (k - 1)) * 27, Sin(face + 48 * (k - 1)) * 24 - 3, (k - 1) * 9, seed + k);
            if (In(t, bites, 0.4f)) FxLayers.Light(o, Blood, 30, 0.8f * (1 - U(t, 0.2f, 0.4f)), ex, ey, 2);
            if (In(t, home - 0.05f, 0.75f)) FxLayers.Light(o, Blood, 34, 0.7f * (1 - U(t, home, 0.75f)), dx * 8, 6 + dy * 8, 2);
            return life;
        }

        // The ultimate that is a state of mind. The light goes and every drop about runs in to them; it breaks out and
        // does not stop: four cuts nobody aimed, wider and wider, in a column of red steam; one breath in the air; and
        // the blade into the floor, slabs up all round. Then blood rains, and they steam.
        static float BerserkerFrenzyFx(in FxContext c, float t, List<FxStamp> o, float dx, float dy, float face)
        {
            const float breaks = HeroArt.BerserkerBreaks, final = HeroArt.BerserkerFinal, life = 2.7f;
            float sx = c.AwayX, sy = c.AwayY, hx = sx + dx * 14, hy = sy + dy * 14;
            int seed = c.Seed;
            Darken(o, FxRamp.Smoke, t, 0, 0.3f, final + 0.1f, 0.6f, 112, 0.68f, sx, sy);
            // 1. Drawn in, in rounds that come quicker, the heart under it.
            if (In(t, 0.02f, breaks))
            {
                float u = U(t, 0.02f, breaks);
                for (int k = 0; k < 3; k++)
                {
                    float p = Frac(u * (1 + u) + k / 3f);
                    Put(o, FxShape.Swarm, Blood, SkillFxArt.Step4(12 + 84 * (1 - p) * (1 - p)), k, sx, sy + 5, 0.35f + 0.65f * p, k * 120 + 200 * p);
                    Put(o, FxShape.Swarm, Blood, SkillFxArt.Step4(12 + 84 * (1 - p) * (1 - p)), k + 1, sx, sy + 5, 0.35f + 0.65f * p, k * 120 + 170 + 200 * p);
                }
                for (int i = 0; i < 12; i++)
                {
                    float p = Frac(u * 1.7f + Rnd(seed, i, 85)), at = i * 30 + 70 * p, far = 78 * (1 - p) + 4;
                    Put(o, FxShape.Ember, Blood, p < 0.4f ? 5 : 8, 1, sx + Cos(at) * far, sy + 5 + Sin(at) * far * 0.8f, 0.4f + 0.6f * p, at + 200);
                }
                BerserkerBeat(o, t, 0.06f, 24, sx, sy);
                BerserkerBeat(o, t, 0.24f, 34, sx, sy);
            }
            // 2. Out.
            BerserkerGround(o, t, breaks, life - 0.3f, 52, 12, sx, sy, 360, seed * 29, seed);
            for (int k = 0; k < 3; k++)
            {
                float from = breaks + 0.05f * k, u = U(t, from, from + 0.42f);
                if (u > 0 && u < 1) Put(o, FxShape.Broken, k == 1 ? FxRamp.Dust : Blood, SkillFxArt.Even(30 + (90 + 14 * k) * Out(u)), SkillFxArt.BrokenFrame(3 - (int)(2 * u), 5 + k, 2 * k), sx, sy, 1 - u * u, 0, true);
            }
            for (int k = 0; k < 6; k++)
            {
                float u = U(t, breaks, breaks + 0.5f);
                if (u > 0 && u < 1) Put(o, FxShape.Swarm, Blood, SkillFxArt.Step4(16 + 64 * Out(u)), k, sx, sy + 5 - 10 * u * u, 1 - u * u, k * 60 + 20 * u);
            }
            BerserkerSteam(o, t, breaks, final + 0.2f, 16, 34, 62, 20, seed, sx, sy + 3);
            // The cuts, each past the last one's end.
            var cuts = HeroArt.BerserkerCuts;
            for (int k = 0; k < cuts.Length; k++)
            {
                bool back = k == 1, round = k == 3;
                float from = cuts[k] - 0.05f - (round ? 0.06f : 0), radius = 42 + 9 * k;
                BerserkerRip(o, t, from, round ? 0.44f : 0.36f, radius, round ? 330 : 190, sx, sy + (k == 2 ? 1 : 6), face + (k == 0 ? 24 : k == 1 ? -30 : k == 2 ? 8 : 150), seed + k, round ? 12 : 8, back);
                BerserkerDrops(o, 6, t, from + 0.03f, 0.5f, radius * 0.6f, radius * 1.45f, seed + 9 * k, sx, sy + 5, 170, face + (back ? -70 : 70));
            }
            // 3. The breath: a gleam on the raised blade, everything hanging.
            if (In(t, 1.22f, final - 0.05f)) Put(o, FxShape.Glint, Blood, t < 1.27f ? 15 : 11, 2, sx, sy + 32, 1);
            // 4. And down.
            if (In(t, final - 0.05f, final + 0.12f))
            {
                float u = U(t, final - 0.05f, final + 0.12f);
                for (int k = -2; k <= 2; k++)
                    Put(o, FxShape.Streak, k == 0 ? FxRamp.Steel : Blood, 44 - 7 * Math.Abs(k), u < 0.5f ? 3 : 2, hx - dy * k * 4, hy + dx * k * 4 + 22 * (1 - Out(u)), 1 - u * u, face);
            }
            Puffs(o, Blood, 9, t, final, final + 0.42f, 10, 34, seed + 9, 9, 0.8f, hx, hy, 4);
            BerserkerShove(o, Blood, t, final, 78, 0.46f, hx, hy, seed);
            BerserkerShove(o, Blood, t, final + 0.1f, 58, 0.4f, hx, hy, seed + 5);
            BerserkerShove(o, FxRamp.Dust, t, final + 0.04f, 80, 0.5f, hx, hy, seed + 2);
            BerserkerGround(o, t, final, life, 72, 11, hx, hy, 360, face, seed + 5);
            for (int k = 0; k < 12; k++)
            {
                bool outer = k % 2 == 1;
                float at = face + 15 + 30 * k, far = outer ? 56 : 32;
                BerserkerSlab(o, t, final + (outer ? 0.07f : 0.02f), 0.5f + 0.16f * Rnd(seed, k, 86), (outer ? 24 : 17) + (k & 2), hx + Cos(at) * far, hy + Sin(at) * far * 0.78f - 4, Cos(at) * -22, seed + k);
            }
            for (int k = 0; k < 6; k++)
            {
                float u = U(t, final + 0.02f, final + 0.62f);
                if (u > 0 && u < 1) Put(o, FxShape.Swarm, Blood, SkillFxArt.Step4(20 + 74 * Out(u)), k + 1, hx, hy + 6 - 14 * u * u, 1 - u * u, k * 60 + 30 - 16 * u);
            }
            // What went up comes down, a long while.
            for (int i = 0; i < 22; i++)
            {
                float late = 0.5f * Rnd(seed, i, 87), u = (t - final - 0.16f - late) / 0.62f;
                if (u < 0 || u >= 1) continue;
                float at = Rnd(seed, i, 88) * 360, far = 82 * (float)Math.Sqrt(Rnd(seed, i, 89)), x = sx + Cos(at) * far, y = sy + Sin(at) * far * 0.75f;
                if (u < 0.6f) Put(o, FxShape.Streak, Blood, 6, 1, x, y + 46 * (1 - u / 0.6f), 0.9f, -90);
                else Put(o, FxShape.Smear, Blood, 4, 200, x, y, 0.8f * (1 - U(u, 0.6f, 1)), 90 * i, true);
            }
            BerserkerSteam(o, t, final + 0.2f, life, 9, 26, 38, 14, seed + 3, sx, sy + 5, 0.9f);
            if (In(t, 0.05f, breaks)) FxLayers.Light(o, Blood, 30, 0.3f + 0.6f * U(t, 0.05f, breaks), sx, sy + Body, 1);
            if (In(t, breaks, final + 0.1f)) FxLayers.Light(o, Blood, 96, 1 - 0.35f * U(t, breaks, 0.6f), sx, sy + Body, 2);
            if (In(t, final, life)) FxLayers.Light(o, Blood, 120, 1 - 0.9f * U(t, final + 0.15f, life), hx, hy + 4, 2);
            return life;
        }

        // The ultimate that is the ground's. A hush under the raised blade; in, and the floor runs open ten squares; it
        // lies there, red below, and shudders; and on the second blow (the host's, a second and a half on) the whole
        // length of it stands up in rock.
        static float BerserkerRiftFx(in FxContext c, float t, List<FxStamp> o, float dx, float dy, float face)
        {
            const float splits = HeroArt.BerserkerSplits, runs = 0.34f, erupts = HeroArt.BerserkerErupts, life = 2.9f;
            const int parts = 7;
            int seed = c.Seed;
            float step = (RiftReach - 10f) / parts;
            for (int k = 0; k < 3; k++)
                Darken(o, FxRamp.Smoke, t, 0, 0.1f, erupts + 0.1f, 0.6f, 66, 0.6f, dx * (10 + 62 * k), dy * (10 + 62 * k));
            if (In(t, 0.03f, splits + 0.1f))
            {
                float u = U(t, 0.03f, splits + 0.1f);
                for (int k = -1; k <= 1; k++)
                    Put(o, FxShape.Streak, k == 0 ? FxRamp.Steel : Blood, 36 - 6 * Math.Abs(k), 3 - (int)(1.9f * u), dx * 18 - dy * k * 4, dy * 18 + dx * k * 4 + 24 * (1 - Out(u)), 1 - u * u, face);
            }
            Puffs(o, FxRamp.Dust, 8, t, splits, splits + 0.45f, 9, 30, seed + 9, 9, 0.75f, dx * 14, dy * 14, 4);
            BerserkerShove(o, Blood, t, splits, 40, 0.36f, dx * 12, dy * 12, seed);
            BerserkerDrops(o, 9, t, splits, 0.5f, 6, 46, seed, dx * 12, dy * 12 + 4, 110, face);
            float shudder = In(t, 0.95f, erupts) ? ((int)(t * 32) & 1) * 1f : 0;
            for (int j = 0; j < parts; j++)
            {
                float far = 12 + step * (j + 0.5f), born = splits + runs * j / parts, up = erupts + 0.022f * j;
                if (!In(t, born, life)) continue;
                float bend = (j % 2 == 0 ? 1 : -1) * (2 + 2 * Rnd(seed, j, 90)) + shudder, x = dx * far - dy * bend, y = dy * far + dx * bend, fade = U(life - 0.03f * j - t, 0, 0.45f);
                bool hot = t > up && t < up + 0.35f || t < born + 0.3f;
                // The rent itself, each stretch turned against the last; it gapes as the second blow comes.
                float gape = t < up ? 3 * Out(U(t, born, born + 0.12f)) + 3 * U(t, 0.9f, erupts) : 9 * (1 - U(t, up + 0.2f, life));
                bool alight = t < born + 0.3f || t > erupts - 0.3f && t < up + 0.7f;
                if (gape >= 1) Put(o, FxShape.Rent, alight ? Blood : FxRamp.Dust, 32, SkillFxArt.RentFrame((int)gape, j + seed), x, y, fade, face + (j % 2 == 0 ? -13 : 13), true);
                else Put(o, FxShape.Crack, Blood, 28, SkillFxArt.SplitFrame(j + seed, 2), x, y, fade, face, true);
                // Between the blows its lips are only broken earth, and the red lies at the bottom.
                if (gape >= 1 && !alight) Put(o, FxShape.Crack, Blood, 28, SkillFxArt.SplitFrame(j + seed, 1), x, y, 0.9f * fade, face + (j % 2 == 0 ? -13 : 13), true);
                for (int side = -1; side <= 1; side += 2)
                {
                    float turn = face + side * (48 + 16 * Rnd(seed, j * 2 + side, 91));
                    Put(o, FxShape.Crack, hot ? Blood : FxRamp.Dust, SkillFxArt.Step4((t < up ? 13 : 20) + 4 * Rnd(seed, j, 92)), SkillFxArt.SplitFrame(j + side + seed + 1, hot ? 0 : 2), x + Cos(turn) * 11, y + Sin(turn) * 11, fade, turn, true);
                }
                // First passing: a jolt of grit off each stretch.
                float p = (t - born) / 0.4f;
                if (p < 1)
                {
                    Put(o, FxShape.Chunk, FxRamp.Dust, 4 + (j & 1), 4 + (j & 3), x - dy * 7 * (j % 2 == 0 ? 1 : -1) * (1 + p), y + dx * 7 * (j % 2 == 0 ? 1 : -1) * (1 + p) + 52 * p * (1 - p));
                    Put(o, FxShape.Smoke, FxRamp.Dust, 9, Math.Min(3, (int)(p * 4)), x, y + 5 * p, 0.6f * (1 - 0.6f * p));
                }
                // The wait: red breath out of it, quicker toward the end.
                if (In(t, born + 0.3f, erupts))
                {
                    float q = Frac((t - born) * (0.9f + 1.2f * U(t, 0.8f, erupts)) + 0.37f * j);
                    Put(o, FxShape.Smoke, Blood, 8, Math.Min(3, (int)(q * 4)), x + 3 * Rnd(seed, j, 93), y + 14 * q, 0.7f * (1 - 0.7f * q));
                    if (t > 1) Put(o, FxShape.Dot, FxRamp.Dust, 2, 3, x - dy * 6 + dx * 5, y + dx * 6 + dy * 5 + 6 * Math.Abs((float)Math.Sin(t * 26 + j)), 1);
                }
                // The second blow: slabs up along both lips, the tallest in the middle of the way, blood behind them.
                float grown = 20 + 12 * (float)Math.Sin((j + 1f) / (parts + 1) * Math.PI);
                for (int side = -1; side <= 1; side += 2)
                    BerserkerSlab(o, t, up + (side > 0 ? 0.03f : 0), 0.52f + 0.2f * Rnd(seed, j * 2 + side, 94), (int)(grown * (side > 0 ? 0.78f : 1)), x - dy * 9 * side + dx * 4 * side, y + dx * 9 * side + dy * 4 * side - 5, side * dy * 14 + (j % 2 == 0 ? 8 : -8), seed + j * 2 + side);
                float g = U(t, up, up + 0.44f);
                if (g > 0 && g < 1)
                {
                    Put(o, FxShape.Smoke, Blood, 13 + (int)(5 * g), Math.Min(3, (int)(g * 4)), x, y + 10 + 34 * Out(g), 1 - g * g);
                    Put(o, FxShape.Streak, Blood, 22 - (int)(12 * g), g < 0.4f ? 3 : 2, x + 3, y + 8 + 44 * Out(g), 1 - g * g, 90);
                    if (j % 2 == 0) for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Swarm, Blood, SkillFxArt.Step4(16 + 34 * Out(g)), j + side + 1, x, y + 6 - 6 * g, 1 - g * g, face + side * 90);
                }
                float d = U(t, up + 0.06f, up + 1);
                if (d > 0 && d < 1) Put(o, FxShape.Plume, FxRamp.Smoke, SkillFxArt.Even(12 + 8 * d), Math.Min(5, (int)(d * 6)), x + dx * 5, y + 8 + 24 * d, 0.7f * (1 - 0.5f * d));
            }
            for (int k = 0; k < 3; k++)
                BerserkerShove(o, k == 1 ? FxRamp.Dust : Blood, t, erupts + 0.05f * k, 46, 0.4f, dx * (30 + 48 * k), dy * (30 + 48 * k), seed + k);
            for (int i = 0; i < 16; i++)
            {
                // Bits of it still coming down long after.
                float u = (t - erupts - 0.1f - 0.3f * Rnd(seed, i, 95)) / 0.7f;
                if (u < 0 || u >= 1) continue;
                float far = 14 + (RiftReach - 14) * (i + 0.5f) / 16, aside = (Rnd(seed, i, 96) - 0.5f) * 70 * (0.4f + 0.6f * u);
                float x = dx * far - dy * aside, y = dy * far + dx * aside + 52 * (1 - u * u) - 6;
                if (i % 2 == 0) Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 2) / 2, 4 + (i & 3), x, y, 1 - U(u, 0.85f, 1));
                else Put(o, FxShape.Dot, Blood, 2, 2, x, y, 1 - U(u, 0.8f, 1));
            }
            if (In(t, splits, erupts)) FxLayers.Light(o, Blood, 60, 0.9f - 0.5f * U(t, 0.3f, 0.7f) + 0.4f * U(t, 1, erupts), dx * 44, dy * 44, 2);
            if (In(t, splits + 0.15f, erupts)) FxLayers.Light(o, Blood, 60, 0.8f - 0.4f * U(t, 0.4f, 0.8f) + 0.4f * U(t, 1, erupts), dx * 122, dy * 122, 2);
            if (In(t, erupts, life)) for (int k = 0; k < 2; k++) FxLayers.Light(o, Blood, 84, 1 - 0.95f * U(t, erupts + 0.1f, life - 0.2f), dx * (44 + 78 * k), dy * (44 + 78 * k) + 4, 2);
            return life;
        }

        static float BerserkerHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                case "blood_slash":
                    BerserkerDrops(o, 6, t, 0.02f, 0.36f, 2, 18, seed, 0, Body, 360, face);
                    if (In(t, 0.02f, 0.12f)) Put(o, FxShape.Shard, Blood, t < 0.07f ? 16 : 10, 0, 0, Body, 1, 35 + 110 * Rnd(seed, 0, 97));
                    return 0.44f;
                case "crush":
                    BerserkerDrops(o, 6, t, 0.06f, 0.4f, 3, 20, seed, 0, 5, 200, 90);
                    Fly(o, FxShape.Chunk, FxRamp.Dust, 3, 5, 3, t, 0.06f, 0.36f, 3, 14, seed, 9);
                    return 0.56f;
                // The landing: a moment after the host's, when the feet are down. Floor split all round, slabs out of the rim.
                case "leap_strike":
                {
                    const float down = 0.09f;
                    R = Math.Max(R, 24);
                    BerserkerGround(o, t, down, 0.96f, R * 0.95f, 8, 0, 0, 360, seed * 19, seed);
                    Puffs(o, FxRamp.Dust, 8, t, down, 0.5f, R * 0.35f, R * 0.95f, seed, 9, 0.6f, 0, 0, 4);
                    BerserkerShove(o, Blood, t, down, R, 0.34f, 0, 0, seed);
                    BerserkerRip(o, t, down - 0.03f, 0.24f, R * 0.6f, 170, 0, 4, face, seed, 4);
                    for (int k = 0; k < 3; k++) BerserkerSlab(o, t, down + 0.02f, 0.26f + 0.05f * k, 10 + 2 * (k & 1), Cos(80 + 120 * k) * R * 0.72f, Sin(80 + 120 * k) * R * 0.6f - 2, Cos(80 + 120 * k) * -16, seed + k);
                    BerserkerDrops(o, 5, t, down, 0.4f, 5, R, seed, 0, 4, 360, face);
                    if (In(t, down, 0.45f)) FxLayers.Light(o, Blood, R * 1.3f, 0.9f * (1 - U(t, 0.16f, 0.45f)), 0, 0, 2);
                    return 0.98f;
                }
                case "chain_pull":
                    if (In(t, 0.12f, 0.24f)) Put(o, FxShape.Glint, FxRamp.Steel, 11, t < 0.18f ? 2 : 0, 0, Body);
                    FxLayers.Embers(o, FxRamp.Steel, 5, t, 0.12f, 12, seed, 0, Body, life: 0.2f);
                    BerserkerDrops(o, 5, t, 0.14f, 0.36f, 2, 15, seed, 0, Body, 360, face);
                    return 0.58f;
                // Twice for every stretch, as it opens and as it goes up: only what each adds, for the Cast has the rest.
                case "ground_rift":
                    BerserkerDrops(o, 4, t, 0.02f, 0.42f, 3, 20, seed, 0, 5, 150, 90);
                    Puffs(o, FxRamp.Dust, 2, t, 0.02f, 0.5f, 3, 12, seed, 7, 0.45f, 0, 0, 6);
                    return 0.54f;
                case "berserk_whirl":
                case "ignore_pain":
                case "last_stand":
                case "blood_frenzy":
                {
                    // An answer thrown out all round them.
                    float reach = Math.Max(skill == "berserk_whirl" ? R * 1.45f : skill == "ignore_pain" ? 40 : R, 36);
                    BerserkerRip(o, t, 0, 0.36f, reach * 0.94f, 330, 0, 5, face, seed, 11);
                    BerserkerShove(o, skill == "ignore_pain" ? FxRamp.Steel : Blood, t, 0, reach, 0.34f, 0, 0, seed);
                    BerserkerGround(o, t, 0.02f, 0.72f, reach * 0.7f, 6, 0, 0, 360, seed * 11, seed);
                    BerserkerDrops(o, 9, t, 0.03f, 0.44f, reach * 0.4f, reach * 1.15f, seed, 0, Body, 360, face);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, Blood, reach * 1.2f, 0.8f * (1 - U(t, 0.12f, 0.4f)), 0, Body, 2);
                    return 0.74f;
                }
                default: return -1;
            }
        }

        // What stays on them, each its own way: heat off the shoulders, drops drawn to the chest, iron going round, the
        // floor cracked underfoot, a column of steam.
        static float BerserkerLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            switch (skill)
            {
                case "berserk_cry":
                    for (int i = 0; i < 6; i++)
                    {
                        float turn = t * 1.5f + i * 0.37f, p = Frac(turn), side = i % 2 == 0 ? -1 : 1;
                        Put(o, FxShape.Smoke, Blood, 5 + (int)(3 * p), Math.Min(3, (int)(p * 4)), side * (6 + 3 * p + 2 * Rnd(seed, i + (int)turn * 7, 101)), 12 + 11 * p, 0.85f * (1 - p));
                    }
                    return 0;
                case "bloodthirst":
                {
                    float beat = Frac(t / 0.9f);
                    for (int i = 0; i < 6; i++)
                    {
                        float p = Frac(t * 0.9f + i / 6f), at = i * 137.5f + 80 * p, far = 21 * (1 - p) + 2;
                        Put(o, FxShape.Dot, Blood, p < 0.6f ? 2 : 3, p < 0.5f ? 1 : 2, Cos(at) * far, Body + Sin(at) * far * 0.8f, Math.Min(1, p * 3));
                    }
                    if (beat < 0.5f) Put(o, FxShape.Edge, Blood, SkillFxArt.Even(12 + 22 * Out(beat * 2)), beat < 0.2f ? 2 : 1, 0, 0, 0.8f * (1 - beat * 2), 0, true);
                    if (beat < 0.12f || beat > 0.2f && beat < 0.3f) Put(o, FxShape.Lump, Blood, 5, 4, 0, Body, 0.85f);
                    return 0;
                }
                case "berserk_whirl": return BerserkerWhirlLoop(t, o, seed);
                case "ignore_pain":
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float at = t * 70 + 90 * k, y = Sin(at);
                        // Behind the body it is hidden, not drawn over the face.
                        if (y > 0 && Math.Abs(Cos(at)) < 0.6f) continue;
                        Put(o, FxShape.Shard, FxRamp.Steel, 9, 2, Cos(at) * 15, Body - 1 + y * 8, y > 0 ? 0.6f : 0.95f, 90 + 14 * Cos(at));
                    }
                    int spark = (int)(t * 2.5f);
                    FxLayers.Embers(o, Blood, 3, Frac(t * 2.5f) / 2.5f, 0, 9, seed + spark, Cos(spark * 97) * 8, Body, 120, spark * 97, 0.2f);
                    return 0;
                }
                case "last_stand":
                {
                    float breath = 0.5f + 0.5f * (float)Math.Sin(t * 5);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = 72 * i + 20;
                        Put(o, FxShape.Crack, Blood, 16, SkillFxArt.SplitFrame(i + seed, breath > 0.6f ? 0 : 1), Cos(at) * 11, Sin(at) * 9, 0.55f + 0.35f * breath, at, true);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float p = Frac(t * 0.8f + i * 0.29f);
                        Put(o, FxShape.Dot, i == 0 ? FxRamp.Fire : Blood, 2, 2, Cos(i * 100 + 40) * 13 + 2 * (float)Math.Sin(p * 6), 24 * p, 1 - p);
                    }
                    return 0;
                }
                case "blood_frenzy":
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float turn = t * (1.1f + 0.1f * (i % 3)) + i * 0.29f, p = Frac(turn), x = (Rnd(seed, i + 9 * (int)turn, 102) - 0.5f) * 24;
                        Put(o, FxShape.Smoke, Blood, (i % 3 == 2 ? 6 : 8) + (int)(5 * p), Math.Min(3, (int)(p * 4)), x * (1 - 0.3f * p), 3 + 34 * p, 0.8f * (1 - p));
                    }
                    // Now and again it gets away from them.
                    float wild = Frac(t / 0.8f) * 0.8f;
                    int which = (int)(t / 0.8f);
                    Sweep(o, Blood, t: wild, from: 0, life: 0.26f, radius: 26, degrees: 120, cx: 0, cy: 6, angle: Rnd(seed, which, 103) * 360, clockwise: which % 2 == 0, alpha: 0.7f);
                    return 0;
                }
                default: return -1;
            }
        }

        // The whirl, turning with the body (a round in half a second): two torn strokes on each other's heels at its
        // reach, splinters off them, dust wound up from under.
        static float BerserkerWhirlLoop(float t, List<FxStamp> o, int seed)
        {
            const float orbit = 36;
            float turn = t * 720;
            for (int k = 0; k < 2; k++)
            {
                float at = turn + 180 * k;
                Put(o, FxShape.Arc, Blood, SkillFxArt.Step4(orbit), SkillFxArt.ArcFrame(230, 2), 0, 5, 0.95f, at - 100);
                Put(o, FxShape.Arc, Blood, SkillFxArt.Step4(orbit * 0.76f), SkillFxArt.ArcFrame(200, 3), 0, 4, 0.85f, at - 130);
                for (int i = 0; i < 5; i++)
                {
                    // Torn off and left behind, further out the longer ago.
                    float back = at - 22 * i - 6, far = orbit + 2 + 2.6f * i;
                    Put(o, FxShape.Shard, Blood, 9 - i, 0, Cos(back) * far, 5 + Sin(back) * far, 1 - 0.18f * i, back + 76);
                }
            }
            for (int i = 0; i < 6; i++)
            {
                float own = t * 1.9f + i / 6f, p = Frac(own), at = turn * 0.45f + i * 60, far = orbit * (0.55f + 0.5f * p);
                Put(o, FxShape.Smoke, FxRamp.Dust, 9, Math.Min(3, (int)(p * 4)), Cos(at) * far, Sin(at) * far * 0.8f + 6 * p, 0.6f * (1 - 0.7f * p));
                Put(o, FxShape.Dot, i % 2 == 0 ? Blood : FxRamp.Dust, 2, 2, Cos(at + 30) * (far + 8), 4 + Sin(at + 30) * (far + 8) * 0.9f + 8 * p * (1 - p), 1 - p);
            }
            return 0;
        }
    }
}
