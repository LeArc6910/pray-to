using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The knight's reworked effects (Docs/PlayerMotion.md 4): a wall that is set down. Everything is a plate, a shield or
    // an edge of a hexagon: it drops, bites into the floor, holds dead still, and is broken up. Steel for the weight and
    // gold for the crest; nothing round and nothing that floats, which is the priest's. The times are the motions'
    // (HeroArt.Skills.Warrior.cs).
    static partial class SkillFx
    {
        static partial void WarriorNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = WarriorCast(skill, c, t, o); break;
                case FxProgram.Hit: life = WarriorHit(skill, c, t, o); break;
                case FxProgram.Loop: life = WarriorLoop(skill, c, t, o); break;
            }
        }

        // How flat a hexagon lies on the floor: hardly, for its corners are the skill's real reach.
        const float WarriorLie = 0.92f;

        // One straight edge from point to point, worn thinner over its life.
        static void WarriorEdge(List<FxStamp> o, FxRamp ramp, float x0, float y0, float x1, float y1, int thick, float worn, bool ground, float alpha = 1)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 2) return;
            int faded = worn < 0.45f ? 0 : worn < 0.75f ? 1 : 2;
            // A cut's ends taper, so it reaches a little past its corners.
            Put(o, FxShape.Cut, ramp, CutLength(length * 1.12f), Math.Clamp(worn < 0.7f ? thick : 1, 1, 3) + 4 * faded, (x0 + x1) / 2, (y0 + y1) / 2, alpha * (1 - 0.5f * worn),
                (float)Math.Atan2(dy, dx) * Deg, ground);
        }

        // The hexagon of force: the knight's ring. It snaps out to R and stands there while it wears away.
        static void WarriorHex(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, int thick, float cx = 0, float cy = 0, bool ground = true, float start = 0.35f,
            float turn = 0, float grow = 0.12f)
        {
            if (!In(t, from, from + life)) return;
            float r = R * (start + (1 - start) * Out(U(t, from, from + grow))), worn = U(t, from + grow, from + life), lie = ground ? WarriorLie : 0.9f;
            for (int i = 0; i < 6; i++)
            {
                float a = turn + i * 60, b = a + 60;
                WarriorEdge(o, ramp, cx + Cos(a) * r, cy + Sin(a) * r * lie, cx + Cos(b) * r, cy + Sin(b) * r * lie, thick, worn, ground);
            }
        }

        // The wall before him: three edges of a hexagon across the way he faces, pushed out to R.
        static void WarriorFront(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float face, int thick, float cy = Body, float start = 0.4f, float wide = 40)
        {
            if (!In(t, from, from + life)) return;
            float r = R * (start + (1 - start) * Out(U(t, from, from + 0.1f))), worn = U(t, from + 0.1f, from + life);
            float x = Cos(face - wide * 1.5f) * r, y = Sin(face - wide * 1.5f) * r;
            for (int i = 0; i < 3; i++)
            {
                float a = face + (i - 0.5f) * wide, nx = Cos(a) * r, ny = Sin(a) * r;
                WarriorEdge(o, ramp, x, cy + y, nx, cy + ny, thick, worn, false);
                x = nx;
                y = ny;
            }
        }

        // A plate set down: it drops the last stretch in a blink, bites in, rings gold, stands, and is broken into slivers.
        // Its foot is at x, y. Three pieces at the most while it stands, four as it breaks.
        static void WarriorPlate(List<FxStamp> o, float t, float at, float until, float x, float y, int size, int seed, bool light = false, float drop = 34)
        {
            const float fall = 0.07f, gone = 0.26f;
            if (!In(t, at - fall, until + gone)) return;
            float foot = y + size / 2f - 3;
            if (t < at)
            {
                float u = (t - at + fall) / fall, high = drop * (1 - u * u);
                Put(o, FxShape.Shadow, FxRamp.Smoke, SkillFxArt.Even(size * 0.6f), 0, x, y, 0.5f * u, 0, true);
                Put(o, FxShape.Shield, light ? Gold : Steel, size, light ? 1 : 0, x, foot + high);
                Put(o, FxShape.Streak, Gold, 9, 1, x, foot + high + size * 0.7f, 0.8f, 90);
                return;
            }
            if (t < until)
            {
                Put(o, FxShape.Cut, light ? Gold : Steel, CutLength(size), 2 + (t < at + 0.12f ? 0 : 4), x, y - 1, 0.9f, 0, true);
                if (!light) Put(o, FxShape.Shield, Steel, size, 0, x, foot);
                if (light || t < at + 0.1f || t > until - 0.08f) Put(o, FxShape.Shield, Gold, size, 1, x, foot);
                return;
            }
            float v = U(t, until, until + gone);
            if (v < 0.4f) Put(o, FxShape.Shield, Gold, size, 1, x, foot, 0.9f - v * 1.5f);
            for (int i = 0; i < 3; i++)
            {
                float side = (i - 1) * (0.7f + 0.5f * Rnd(seed, i, 720)), go = Out(v);
                Put(o, FxShape.Shard, i == 1 ? Gold : Steel, v < 0.6f ? 5 : 3, 2, x + side * (3 + 9 * go), foot + (i - 1) * 2 + 7 * go - 20 * v * v, 1 - 0.8f * v, 70 * i + 160 * v * side);
            }
        }

        // The great sword of light, standing on its point at x, y: a broad blade built of a core and two edges, a guard with
        // the crest on it. Nine pieces.
        static void WarriorGreatSword(List<FxStamp> o, float t, float x, float y, int length, float alpha, int faded = 0)
        {
            float guard = y + length * 6 / 7f - 1;
            int edge = CutLength(length * 0.72f);
            for (int side = -1; side <= 1; side += 2)
            {
                if (length > 60) Put(o, FxShape.Cut, Steel, CutLength(length * 0.5f), 2 + 4 * faded, x + side * 7, guard - length * 0.25f + 3, alpha, 90);
                Put(o, FxShape.Cut, Gold, edge, 3 + 4 * faded, x + side * 4, guard - edge / 2f + 4, alpha, 90);
            }
            Put(o, FxShape.Blade, Gold, length, 1, x, y + length / 2f, alpha, -90);
            Put(o, FxShape.Cut, Gold, CutLength(length * 0.34f), 3 + 4 * faded, x, guard, alpha);
            Put(o, FxShape.Cut, Steel, CutLength(length * 0.26f), 1, x, guard, alpha);
            Put(o, FxShape.Shield, Steel, length > 80 ? 17 : 11, 0, x, guard - 1, alpha);
        }

        // Iron on iron: a star, a small hard hexagon and chips thrown back.
        static void WarriorClang(List<FxStamp> o, float t, float from, int seed, float cx, float cy, float cone = 360, float toward = 0)
        {
            if (In(t, from, from + 0.16f)) Put(o, FxShape.Glint, Gold, t - from < 0.08f ? 11 : 7, t - from < 0.08f ? 1 : 0, cx, cy);
            WarriorHex(o, Steel, t, from, 0.2f, 10, 1, cx, cy, false, 0.4f, 30, 0.08f);
            FxLayers.Embers(o, Gold, 4, t, from, 9, seed, cx, cy, cone, toward, 0.2f);
            Fly(o, FxShape.Shard, Steel, 3, 2, 3, t, from, 0.26f, 4, 15, seed + 3, 4, 0, cx, cy, false, cone, toward);
        }

        // Dust pressed out low from under something heavy, along the six sides.
        static void WarriorDust(List<FxStamp> o, int count, float t, float from, float R, int seed, float cx = 0, float cy = 0, int size = 7)
            => Puffs(o, FxRamp.Dust, count, t, from, from + 0.42f, R * 0.35f, R, seed, size, 0.55f, cx, cy, 3);

        static float WarriorCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            float ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: the shield driven forward: one plate of light, one flat blow, stopped dead.
                case "shield_bash":
                {
                    const float hit = 0.09f;
                    if (In(t, 0, 0.3f))
                    {
                        float go = t < hit ? (float)Math.Pow(t / hit, 2) : 1, far = 6 + (R * 0.62f - 6) * go;
                        Put(o, FxShape.Shield, Gold, 26, 1, dx * far, Body + dy * far, t < 0.2f ? 1 : 1 - U(t, 0.2f, 0.3f));
                        if (t < hit)
                            for (int i = -1; i <= 1; i++) Put(o, FxShape.Streak, Steel, 11, 1, dx * (far - 14) - dy * i * 7, Body + dy * (far - 14) + dx * i * 7, 0.9f, face);
                    }
                    WarriorFront(o, Gold, t, hit, 0.4f, R, face, 2, Body, 0.6f, 32);
                    WarriorFront(o, Steel, t, hit + 0.05f, 0.34f, R * 0.8f, face, 1, Body, 0.6f, 32);
                    WarriorClang(o, t, hit, seed, dx * R * 0.7f, Body + dy * R * 0.7f, 110, face);
                    Fly(o, FxShape.Shard, Steel, 5, 2, 5, t, 0.2f, 0.4f, R * 0.6f, R * 1.05f, seed + 1, 4, -6, 0, Body, false, 80, face);
                    WarriorDust(o, 3, t, hit, 14, seed + 2);
                    if (In(t, 0.04f, 0.34f)) FxLayers.Light(o, Gold, R, 0.7f * (1 - U(t, 0.14f, 0.34f)), dx * R * 0.5f, Body + dy * R * 0.5f);
                    return 0.64f;
                }
                // 3: three plates shut together before him.
                case "block_stance":
                {
                    const float shut = 0.09f;
                    if (In(t, 0, 0.66f))
                    {
                        float close = Out(U(t, 0, shut)), fade = 1 - U(t, 0.5f, 0.66f);
                        for (int i = -1; i <= 1; i++)
                        {
                            float a = face + i * (46 + 40 * (1 - close)), far = 16 + 8 * (1 - close);
                            Put(o, FxShape.Shield, Gold, i == 0 ? 20 : 17, 1, Cos(a) * far, Body + Sin(a) * far * 0.85f, fade);
                        }
                    }
                    WarriorFront(o, Steel, t, shut, 0.36f, 24, face, 2);
                    if (In(t, shut, shut + 0.14f)) Put(o, FxShape.Glint, Gold, t < shut + 0.07f ? 11 : 7, 1, dx * 17, Body + dy * 15);
                    WarriorHex(o, Steel, t, shut + 0.02f, 0.4f, 16, 1);
                    WarriorDust(o, 3, t, shut, 14, seed);
                    if (In(t, shut - 0.03f, 0.4f)) FxLayers.Light(o, Gold, 26, 0.5f * (1 - U(t, 0.15f, 0.4f)), dx * 10, Body + dy * 10);
                    return 0.7f;
                }
                // 5: iron struck twice, then the shout: three hexagons, each wider, and every eye drawn in along straight lines.
                case "taunt":
                {
                    float hx = dx * 9, hy = Body + 1 + dy * 7;
                    // The sword comes to the shield: a spark along its edge before it rings.
                    if (In(t, 0, 0.08f)) Put(o, FxShape.Glint, Steel, t < 0.04f ? 5 : 7, 0, hx, hy + 5 - 5 * U(t, 0, 0.08f));
                    WarriorClang(o, t, 0.08f, seed, hx, hy);
                    WarriorHex(o, Steel, t, 0.08f, 0.26f, R * 0.42f, 2);
                    WarriorClang(o, t, 0.22f, seed + 7, hx, hy);
                    WarriorHex(o, Steel, t, 0.22f, 0.28f, R * 0.68f, 2);
                    WarriorHex(o, Gold, t, 0.34f, 0.46f, R, 3, 0, 0, true, 0.2f, 0, 0.16f);
                    if (In(t, 0.44f, 0.86f))
                    {
                        float u = U(t, 0.44f, 0.86f), far = R * (0.94f - 0.7f * u * u);
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60 + 30;
                            Put(o, FxShape.Streak, Gold, 11, 2, Cos(a) * far, Body * u + Sin(a) * far * WarriorLie, u < 0.75f ? 1 : (1 - u) * 4, (float)Math.Atan2(-Sin(a) * WarriorLie, -Cos(a)) * Deg);
                        }
                    }
                    if (In(t, 0.84f, 0.98f)) Put(o, FxShape.Shield, Gold, 21, 1, 0, Body + 4, 1 - U(t, 0.88f, 0.98f));
                    if (In(t, 0.06f, 0.6f)) FxLayers.Light(o, Gold, t < 0.34f ? 28 : R * 0.8f, (t < 0.34f ? 0.4f : 0.7f) * (1 - U(t, 0.4f, 0.6f)), 0, Body);
                    return 1.0f;
                }
                // 8: he is already there: the way he came is ploughed straight, and what he met is thrown up.
                case "charge":
                {
                    const float met = 0.05f, lift = 0.13f;
                    float L = Math.Max(24, c.Length);
                    // Two furrows and the plates he pushed through, going out from the far end.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float sx = -dy * side * 7, sy = dx * side * 5;
                        if (In(t, 0, 0.6f)) WarriorEdge(o, FxRamp.Dust, -dx * L + sx, -dy * L + sy - 2, sx, sy - 2, 3, U(t, 0.16f, 0.6f), true);
                        if (In(t, 0, 0.22f)) WarriorEdge(o, Steel, -dx * L * (1 - U(t, 0.06f, 0.22f)) + sx, -dy * L * (1 - U(t, 0.06f, 0.22f)) + sy + Body, sx, sy + Body, 2, U(t, 0, 0.22f), false);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float from = 0.02f * i, far = L * (0.8f - 0.27f * i);
                        if (In(t, 0, 0.16f + from * 3)) Put(o, FxShape.Shield, Gold, 21, 1, -dx * far, Body + 1 - dy * far, 0.75f * (1 - U(t, 0.04f + from, 0.16f + from * 3)));
                    }
                    WarriorFront(o, Gold, t, met, 0.36f, R + 10, face, 2, Body, 0.6f);
                    WarriorClang(o, t, met, seed, dx * 14, Body + dy * 13, 150, face);
                    // The heave: straight up.
                    if (In(t, lift, 0.42f))
                    {
                        float u = U(t, lift, 0.42f);
                        for (int i = 0; i < 3; i++) Put(o, FxShape.Streak, i == 1 ? Gold : Steel, 11, 2, dx * 16 + (i - 1) * 6, dy * 14 + 6 + (26 + 6 * (i & 1)) * Out(u), 1 - u, 90);
                    }
                    Fly(o, FxShape.Chunk, FxRamp.Dust, 4, 5, 4, t, lift, 0.5f, 4, 17, seed + 1, 18, 0, dx * 14, dy * 12);
                    Puffs(o, FxRamp.Dust, 5, t, met, 0.72f, 6, 22, seed + 2, 9, 0.55f, dx * 8, dy * 8 - 2, 4);
                    if (In(t, 0, 0.36f)) FxLayers.Light(o, Gold, 30, 0.6f * (1 - U(t, 0.1f, 0.36f)), dx * 12, Body + dy * 12);
                    return 0.78f;
                }
                // 11: the sword raised in salute, then the oath laid down: his crest underfoot, and a shield sent to stand by another.
                case "guardian_oath":
                {
                    const float salute = 0.09f, kneel = 0.29f, there = 0.44f;
                    float far = 46;
                    if (In(t, 0, kneel))
                    {
                        float up = Out(U(t, 0, salute));
                        Put(o, FxShape.Streak, Gold, 11, 2, 2, Body + 8 + 10 * up, t < 0.2f ? 1 : 1 - U(t, 0.2f, kneel), 90);
                        if (t > 0.06f) Put(o, FxShape.Glint, Gold, t < 0.16f ? 11 : 7, 1, 2, Body + 22, 1 - U(t, 0.2f, kneel));
                    }
                    WarriorHex(o, Gold, t, kneel, 0.8f, 24, 2, 0, 0, true, 0.5f);
                    WarriorHex(o, Steel, t, kneel + 0.05f, 0.72f, 15, 1, 0, 0, true, 0.5f, 30);
                    WarriorDust(o, 4, t, kneel, 20, seed);
                    WarriorClang(o, t, kneel, seed, dx * 6, 2 + dy * 5);
                    // The second shield goes out on a straight chain and is set down.
                    if (In(t, kneel, there))
                    {
                        float u = Out(U(t, kneel, there));
                        Put(o, FxShape.Shield, Gold, 21, 1, dx * far * u, Body + 2 + dy * far * u);
                        Put(o, FxShape.Streak, Gold, 11, 2, dx * (far * u - 12), Body + dy * (far * u - 12), 0.8f, face);
                    }
                    WarriorPlate(o, t, there, 0.94f, dx * far, dy * far, 23, seed + 3, true, 8);
                    if (In(t, kneel + 0.03f, 1.0f))
                    {
                        float reach = Out(U(t, kneel, there)), pull = Frac((t - kneel) * 2.4f);
                        for (int i = 0; i < 6; i++)
                        {
                            float at = (i + 0.8f) / 6.6f;
                            if (at > reach) break;
                            bool lit = Math.Abs(pull - at) < 0.16f;
                            Put(o, FxShape.Shard, Gold, lit ? 5 : 3, 2, dx * far * at, 4 + dy * far * at, (lit ? 1 : 0.65f) * (1 - U(t, 0.8f, 1.0f)), face);
                        }
                    }
                    WarriorHex(o, Gold, t, there, 0.42f, 17, 2, dx * far, dy * far);
                    if (In(t, 0.04f, 0.85f)) FxLayers.Light(o, Gold, 34, 0.55f * (1 - U(t, 0.4f, 0.85f)), 0, Body);
                    return 1.2f;
                }
                // 15: one turn. The round of the swing is caught side by side into a hexagon, and it drops.
                case "whirlwind":
                {
                    const float from = 0.03f, end = 0.2f, set = 0.26f;
                    if (In(t, from, 0.32f))
                    {
                        float turn = face - 120 + 360 * Out(U(t, from, end));
                        float worn = U(t, end, 0.32f);
                        Put(o, FxShape.Arc, Steel, SkillFxArt.Step4(R - 2), SkillFxArt.ArcFrame(t < 0.08f ? 120 : 210, worn < 0.3f ? 0 : worn < 0.7f ? 1 : 2), 0, Body, 1 - 0.6f * worn, turn);
                        Put(o, FxShape.Arc, Gold, SkillFxArt.Step4(R * 0.62f), SkillFxArt.ArcFrame(120, worn < 0.3f ? 0 : 2), 0, Body, 0.8f - 0.6f * worn, turn + 180);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        // Each side shuts as the blade goes by it, waits, and falls to the floor with the others.
                        float at = 0.06f + 0.025f * i, a = face - 120 + i * 60;
                        if (!In(t, at, 0.8f)) continue;
                        float down = U(t, set - 0.05f, set), lie = 0.92f + (WarriorLie - 0.92f) * down, y = Body * (1 - down), r = R * 0.98f;
                        WarriorEdge(o, t < set + 0.08f ? Gold : Steel, Cos(a) * r, y + Sin(a) * r * lie, Cos(a + 60) * r, y + Sin(a + 60) * r * lie, t < set + 0.08f ? 3 : 2, U(t, set + 0.1f, 0.8f), down >= 1);
                        if (t < at + 0.08f) Put(o, FxShape.Glint, Gold, 5, 0, Cos(a) * r, y + Sin(a) * r * lie);
                    }
                    Fly(o, FxShape.Shard, Steel, 3, 2, 8, t, 0.07f, 0.34f, R * 0.6f, R * 1.15f, seed, 2, 0, 0, Body);
                    WarriorDust(o, 6, t, set, R * 0.95f, seed + 2);
                    Fly(o, FxShape.Chunk, FxRamp.Dust, 4, 4, 5, t, set, 0.4f, R * 0.5f, R, seed + 5, 9);
                    if (In(t, 0.02f, 0.5f)) FxLayers.Light(o, Steel, R, 0.55f * (1 - U(t, 0.25f, 0.5f)), 0, Body);
                    return 0.86f;
                }
                // 19: turned aside on the shield, and paid back down the same line; the floor opens a moment after.
                case "counter_strike":
                {
                    const float parry = 0.05f, cut = 0.1f, open = 0.24f;
                    WarriorClang(o, t, parry - 0.02f, seed, dx * 10 - dy * 6, Body + 2 + dy * 9 + dx * 5, 120, face + 70);
                    if (In(t, 0, 0.2f)) Put(o, FxShape.Shield, Gold, 21, 1, dx * 10 - dy * (6 + 14 * Out(U(t, parry, 0.2f))), Body + 1 + dy * 9 + dx * (5 + 12 * Out(U(t, parry, 0.2f))), 1 - U(t, 0.1f, 0.2f));
                    // The answer: the whole weight of the arm, over and down.
                    Sweep(o, Steel, t, cut - 0.02f, 0.28f, R - 2, 130, 0, Body, face - 8, true);
                    Sweep(o, Gold, t, cut + 0.01f, 0.24f, R * 0.7f, 110, 0, Body, face - 8, true, 0.8f);
                    Slash(o, Gold, t, cut, 0.2f, R, 3, dx * R * 0.52f, Body + dy * R * 0.52f, face, 1);
                    WarriorClang(o, t, cut + 0.02f, seed + 5, dx * R * 0.72f, 3 + dy * R * 0.72f, 200, face);
                    if (In(t, open, 1.05f))
                    {
                        int cooled = t < open + 0.22f ? 0 : t < open + 0.45f ? 1 : 2;
                        for (int i = -1; i <= 1; i++)
                        {
                            float a = face + i * 34, long_ = SkillFxArt.Step4(R * (i == 0 ? 0.86f : 0.6f) * Out(U(t, open, open + 0.08f)) + 4);
                            Put(o, FxShape.Crack, Gold, (int)long_, SkillFxArt.SplitFrame(i + 1 + seed, cooled), Cos(a) * (long_ / 2 + 5), Sin(a) * (long_ / 2 + 5) * 0.85f, 1 - U(t, 0.75f, 1.05f), a, true);
                        }
                    }
                    WarriorFront(o, Gold, t, open, 0.42f, R * 1.02f, face, 3, 1, 0.55f);
                    Fly(o, FxShape.Chunk, FxRamp.Dust, 4, 6, 6, t, open, 0.46f, R * 0.3f, R * 0.95f, seed + 1, 15, 0, 0, 0, false, 110, face);
                    Puffs(o, FxRamp.Dust, 5, t, open, 0.85f, R * 0.4f, R * 0.95f, seed + 2, 7, 0.5f, dx * 8, dy * 8, 5);
                    if (In(t, 0.02f, 0.55f)) FxLayers.Light(o, Gold, R, (t < cut ? 0.4f : 0.7f) * (1 - U(t, 0.24f, 0.55f)), dx * R * 0.4f, Body + dy * R * 0.4f);
                    return 1.05f;
                }
                // 23: plates come in from all six sides and lock on him; he shrugs them home and the floor takes the weight.
                case "iron_skin":
                {
                    const float first = 0.03f, locked = 0.12f, gleam = 0.4f;
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60 + 30, at = first + 0.014f * i;
                        if (!In(t, 0, 0.6f)) continue;
                        float u = U(t, at - 0.05f, at + 0.02f), far = 42 - 26 * u * u, x = Cos(a) * far, y = Body + 1 + Sin(a) * far * 0.95f;
                        float tight = t > locked ? 1 - 0.15f * Out(U(t, locked, locked + 0.04f)) : 1;
                        Put(o, FxShape.Shield, Steel, 11, 0, x * tight, Body + 1 + (y - Body - 1) * tight, t < 0.44f ? 1 : 1 - U(t, 0.44f, 0.6f));
                        if (u < 1) Put(o, FxShape.Streak, Steel, 11, 1, Cos(a) * (far + 11), Body + 1 + Sin(a) * (far + 11), 0.8f, a);
                        else if (t < at + 0.1f) Put(o, FxShape.Glint, Gold, 7, 0, x, y);
                    }
                    // Home: a cold white ring of iron, the hexagon round the body, and the floor giving under him.
                    WarriorHex(o, Steel, t, locked, 0.34f, 30, 3, 0, Body, false, 0.45f, 30);
                    WarriorHex(o, Gold, t, locked + 0.03f, 0.3f, 23, 1, 0, Body, false, 0.6f, 30);
                    FxLayers.Rubble(o, FxRamp.Dust, 5, t, locked, 24, seed);
                    WarriorDust(o, 6, t, locked, 34, seed + 2, 0, 0, 9);
                    FxLayers.Splits(o, Steel, 5, t, locked, 1.0f, 30, seed);
                    // The gleam drawn once down the whole of him, and the last ring of it.
                    if (In(t, gleam, gleam + 0.24f))
                    {
                        float u = U(t, gleam, gleam + 0.24f);
                        for (int i = -1; i <= 1; i++) Put(o, FxShape.Cut, i == 0 ? Steel : Gold, 24 - 8 * Math.Abs(i), i == 0 ? 2 : 1, 0, 24 - 24 * u + i * 4, 1 - Math.Max(0, u - 0.7f) * 3, -14);
                    }
                    if (In(t, gleam + 0.22f, gleam + 0.42f)) Put(o, FxShape.Glint, Steel, t < gleam + 0.32f ? 15 : 11, 2, 5, Body + 8, 1 - U(t, gleam + 0.32f, gleam + 0.42f));
                    WarriorHex(o, Steel, t, gleam + 0.24f, 0.36f, 22, 1);
                    if (In(t, 0.1f, 0.7f)) FxLayers.Light(o, Steel, 40, 0.65f * (1 - U(t, 0.25f, 0.7f)), 0, Body);
                    return 1.08f;
                }
                // 28: wound up and let go: the wall opens forward for it, and it comes home to the arm with a ring.
                case "shield_throw":
                {
                    const float go = 0.1f, home = 0.42f;
                    if (In(t, 0, go)) Put(o, FxShape.Glint, Gold, t < 0.05f ? 7 : 11, 1, -dx * 8 - dy * 6, Body + 2 - dy * 7 + dx * 4);
                    Sweep(o, Gold, t, 0.05f, 0.2f, 19, 160, 0, Body, face, true, 0.85f);
                    // One gate of force where it leaves the arm: the disc goes through it, and what it hits is left clear.
                    WarriorFront(o, Gold, t, go, 0.2f, 24, face, 1, Body, 0.7f, 26);
                    if (In(t, go, 0.34f))
                    {
                        float u = U(t, go, 0.34f);
                        for (int i = -1; i <= 1; i++)
                        {
                            float far = 14 + (56 - 8 * Math.Abs(i)) * Out(u);
                            Put(o, FxShape.Streak, i == 0 ? Gold : Steel, 11, i == 0 ? 3 : 1, dx * far - dy * i * 6, Body + dy * far + dx * i * 6, 1 - u, face);
                        }
                    }
                    WarriorDust(o, 5, t, go, 22, seed + 2);
                    // Caught.
                    float hx = ax + dx * 7, hy = ay + Body + 1 + dy * 6;
                    WarriorClang(o, t, home, seed + 9, hx, hy);
                    if (In(t, home, home + 0.22f)) Put(o, FxShape.Shield, Gold, 21, 1, hx, hy, 1 - U(t, home + 0.06f, home + 0.22f));
                    WarriorHex(o, Gold, t, home, 0.4f, 25, 2, ax, ay);
                    WarriorHex(o, Steel, t, home + 0.05f, 0.36f, 15, 1, ax, ay, true, 0.35f, 30);
                    Puffs(o, FxRamp.Dust, 4, t, home, home + 0.42f, 8, 22, seed + 4, 7, 0.5f, ax, ay, 3);
                    if (In(t, 0.04f, 0.4f)) FxLayers.Light(o, Gold, 40, 0.6f * (1 - U(t, 0.15f, 0.4f)), dx * 16, Body + dy * 16);
                    if (In(t, home, home + 0.3f)) FxLayers.Light(o, Gold, 30, 0.6f * (1 - U(t, home + 0.08f, home + 0.3f)), ax, ay + Body);
                    return 0.9f;
                }
                // 32: his sword goes up and six more answer it, point to the sky, one at each corner of the ground he holds.
                case "war_cry":
                {
                    const float cry = 0.11f, down = 0.86f;
                    float r = Math.Min(R, 60);
                    if (In(t, 0.02f, 0.5f))
                    {
                        float up = Out(U(t, 0.05f, cry)), thin = 1 - U(t, 0.24f, 0.5f);
                        for (int k = -1; k <= 1; k++) Put(o, FxShape.Cut, k == 0 ? Steel : Gold, CutLength((k == 0 ? 72 : 48) * up), k == 0 ? 1 + (thin > 0.6f ? 1 : 0) : 1, 2 + k * 5, Body + 20 + (k == 0 ? 36 : 24) * up, thin, 90);
                        Put(o, FxShape.Glint, Gold, t < 0.2f ? 15 : 11, 2, 2, Body + 20, thin);
                    }
                    WarriorHex(o, Gold, t, cry, 0.5f, R, 3, 0, 0, true, 0.15f, 0, 0.22f);
                    WarriorHex(o, Steel, t, cry + 0.08f, 0.5f, R * 0.7f, 2, 0, 0, true, 0.15f, 0, 0.2f);
                    WarriorDust(o, 5, t, cry, 26, seed);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60, at = 0.26f + 0.045f * i, x = Cos(a) * r, y = Sin(a) * r * WarriorLie, off = down + 0.02f * i;
                        if (In(t, at, off))
                        {
                            float up = Out(U(t, at, at + 0.08f)), jolt = t < at + 0.12f ? 2 : 0;
                            Put(o, FxShape.Cut, Gold, 16, 2, x, y, 0.8f, 0, true);
                            Put(o, FxShape.Blade, Gold, 32, 1, x, y - 6 + 22 * up + jolt, 1, 90);
                            if (t < at + 0.14f) Put(o, FxShape.Glint, Gold, 7, 1, x, y + 32);
                        }
                        else if (In(t, off, off + 0.3f))
                        {
                            // Raised once more together, and broken off.
                            float u = U(t, off, off + 0.3f);
                            for (int k = 0; k < 3; k++) Put(o, FxShape.Shard, k == 1 ? Steel : Gold, u < 0.5f ? 5 : 3, 2, x + (k - 1) * (2 + 8 * Out(u)), y + 8 + k * 8 + 10 * Out(u) - 14 * u * u, 1 - u, 90 + (k - 1) * 90 * u);
                        }
                    }
                    WarriorHex(o, Gold, t, down - 0.04f, 0.4f, r, 2, 0, 0, true, 0.9f);
                    if (In(t, 0.04f, 0.7f)) FxLayers.Light(o, Gold, R * 0.8f, 0.7f * (1 - U(t, 0.2f, 0.7f)), 0, Body + 4);
                    if (In(t, 0.5f, 1.1f)) FxLayers.Light(o, Gold, r, 0.35f * (1 - U(t, 0.8f, 1.1f)), 0, 4);
                    return 1.3f;
                }
                // 37: the shield brought down flat with all of him behind it. The floor breaks into slabs, and they come up.
                case "ground_slam":
                {
                    const float hit = 0.11f, slabs = 0.2f;
                    if (In(t, 0, 0.36f))
                    {
                        float u = U(t, 0.03f, hit), high = 26 * (1 - u * u);
                        Put(o, FxShape.Shield, Gold, 32, 1, 0, 9 + high, t < 0.22f ? 1 : 1 - U(t, 0.22f, 0.36f));
                        if (t < hit) for (int i = -1; i <= 1; i++) Put(o, FxShape.Streak, Steel, 11, 2, i * 10, 32 + high + 4 * Math.Abs(i), 0.9f, 90);
                    }
                    if (In(t, hit, hit + 0.12f)) Put(o, FxShape.Glint, Gold, t < hit + 0.05f ? 15 : 11, 2, 0, 2);
                    WarriorHex(o, Gold, t, hit, 0.55f, R, 3, 0, 0, true, 0.3f);
                    FxLayers.Splits(o, Gold, 6, t, hit, 1.35f, R, seed);
                    // Six slabs of the floor thrown on edge, standing a moment, and going back down.
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60 + 30, at = slabs + 0.018f * i;
                        if (!In(t, at, 0.94f)) continue;
                        float up = Out(U(t, at, at + 0.07f)) * (1 - U(t, 0.78f, 0.94f)), x = Cos(a) * R * 0.72f, y = Sin(a) * R * 0.72f * WarriorLie;
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 14, 0, x, y - 1, 0.6f * up, 0, true);
                        for (int k = -1; k <= 1; k++)
                            Put(o, FxShape.Shard, k == 0 ? Steel : FxRamp.Dust, k == 0 ? 13 : 9, 2, x + k * 5, y - 4 + (k == 0 ? 11 : 7) * up, up > 0.1f ? 1 : 0, 90 - k * 16 - Cos(a) * 14);
                    }
                    FxLayers.Rubble(o, FxRamp.Dust, 6, t, hit, R * 0.75f, seed);
                    WarriorDust(o, 7, t, hit, R * 0.9f, seed + 2, 0, 0, 9);
                    WarriorDust(o, 5, t, 0.8f, R * 0.8f, seed + 6);
                    if (In(t, 0.04f, 0.55f)) FxLayers.Light(o, Gold, R * 1.1f, (t < hit ? 0.35f : 0.8f) * (1 - U(t, 0.2f, 0.55f)), 0, 4);
                    if (In(t, slabs, 0.9f)) FxLayers.Light(o, Gold, R * 0.6f, 0.35f * (1 - U(t, 0.5f, 0.9f)), 0, 2);
                    return 1.4f;
                }
                case "bulwark": return WarriorBulwark(c, t, o);
                case "judgement_sword": return WarriorRaise(c, t, o);
            }
            return -1;
        }

        // The wall (필살기): he drives his sword in, and the plates of a fortress come down round him one by one until it is
        // shut; it stands without a sound; then it is struck once from inside and goes out as a wave.
        static float WarriorBulwark(in FxContext c, float t, List<FxStamp> o)
        {
            const float plant = 0.11f, first = 0.34f, step = 0.044f, shut = 1.04f, crown = 1.28f, fall = 2.3f, life = 3.2f;
            const int plates = 16;
            // The wall stands closer in than its reach, plate against plate; the last wave goes to the true edge.
            const float lie = 0.8f;
            float R = c.Radius, r = R * 0.62f;
            int seed = c.Seed;
            Darken(o, FxRamp.Night, t, 0, 0.2f, 1.9f, 0.6f, R * 1.25f, 0.6f);
            // The sword goes in: his own crest cut into the floor, the lines running out to where the wall will be.
            WarriorClang(o, t, plant, seed, 0, 3);
            WarriorHex(o, Gold, t, plant, 0.5f, 26, 3);
            WarriorDust(o, 5, t, plant, 26, seed + 1);
            for (int i = 0; i < 6; i++)
            {
                if (!In(t, plant, fall + 0.2f)) break;
                float a = i * 60, run = Out(U(t, plant + 0.03f, first));
                WarriorEdge(o, Gold, Cos(a) * 14, Sin(a) * 14 * lie, Cos(a) * (14 + (r - 14) * run), Sin(a) * (14 + (r - 14) * run) * lie, 1,
                    t < fall ? 0 : U(t, fall, fall + 0.2f), true, t < shut ? 0.8f : 0.45f);
            }
            // The plates, from the back round to the front on both sides, so the last ones shut before him.
            for (int n = 0; n < plates; n++)
            {
                int pair = (n + 1) / 2;
                float a = 90 + (n % 2 == 0 ? 1 : -1) * pair * (360f / plates), at = first + step * n;
                float x = Cos(a) * r, y = Sin(a) * r * lie;
                WarriorPlate(o, t, at, fall + 0.01f * pair, x, y, 32, seed + n, false, 120);
                Puffs(o, FxRamp.Dust, 1, t, at, at + 0.26f, 2, 9, seed + n, 9, 0.6f, x, y - 2, 3);
                // The second course, light on the iron, once the ring is shut.
                float over = crown + 0.012f * n;
                if (In(t, over, fall + 0.02f * pair))
                {
                    float rise = Out(U(t, over, over + 0.1f));
                    Put(o, FxShape.Shield, Gold, 32, 1, x, y + 13 + 25 * rise, (0.55f + 0.35f * (1 - U(t, over, over + 0.3f))) * rise);
                }
            }
            // Shut: one heavy ring of iron, then quiet.
            WarriorHex(o, Gold, t, shut, 0.5f, R, 3, 0, 0, true, 0.75f);
            WarriorHex(o, Steel, t, shut + 0.04f, 0.44f, r * 0.7f, 1, 0, 0, true, 0.3f);
            if (In(t, shut, shut + 0.16f)) Put(o, FxShape.Glint, Gold, t < shut + 0.08f ? 15 : 11, 2, 0, -r * lie + 14);
            // Over him the crest of the wall, while it stands.
            if (In(t, crown, fall + 0.1f))
            {
                float land = U(t, crown, crown + 0.08f), y = 44 + 26 * (1 - land * land);
                Put(o, FxShape.Shield, Gold, 32, 1, 0, y, 1 - U(t, fall - 0.05f, fall + 0.1f));
                Put(o, FxShape.Shield, Steel, 21, 0, 0, y + 1, 1 - U(t, fall - 0.05f, fall + 0.1f));
                if (t < crown + 0.2f && land >= 1) Put(o, FxShape.Glint, Gold, 15, 1, 0, y + 6);
            }
            // The last blow: the wall goes out as a wave, in two hexagons, and the slivers rain down.
            WarriorHex(o, Gold, t, fall, 0.6f, R * 1.12f, 3, 0, 0, true, 0.7f, 0, 0.16f);
            WarriorHex(o, Steel, t, fall + 0.06f, 0.6f, R * 0.9f, 3, 0, 0, true, 0.3f, 30, 0.2f);
            WarriorDust(o, 8, t, fall, R, seed + 5, 0, 0, 11);
            if (In(t, fall + 0.1f, life))
                for (int i = 0; i < 10; i++)
                {
                    float own = fall + 0.1f + 0.3f * Rnd(seed, i, 732), u = U(t, own, own + 0.5f);
                    if (u <= 0 || u >= 1) continue;
                    float a = i * 36 + 20 * Rnd(seed, i, 733), far = R * (0.3f + 0.65f * Rnd(seed, i, 734));
                    Put(o, FxShape.Shard, i % 3 == 0 ? Steel : Gold, 3, 2, Cos(a) * far, Sin(a) * far * WarriorLie + 26 * (1 - u * u), 1 - Math.Max(0, u - 0.6f) * 2.4f, 200 * u + i * 40);
                }
            if (In(t, fall + 0.2f, life)) WarriorHex(o, Gold, t, fall + 0.2f, life - fall - 0.2f, 26, 1, 0, 0, true, 0.9f);
            if (In(t, 0.02f, 0.5f)) FxLayers.Light(o, Gold, 40, 0.7f * (1 - U(t, 0.15f, 0.5f)), 0, Body);
            if (In(t, first, fall + 0.5f)) FxLayers.Light(o, Gold, R, (0.25f + 0.3f * U(t, first, shut)) * (1 - U(t, fall, fall + 0.5f)), 0, 4);
            return life;
        }

        // The sword of judgement, where he stands: his own blade held up to it, and the word given.
        static float WarriorRaise(in FxContext c, float t, List<FxStamp> o)
        {
            const float up = 0.09f, word = 0.38f, life = 2.0f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed;
            Darken(o, FxRamp.Night, t, 0, 0.14f, 1.1f, 0.6f, 150, 0.5f, dx * 24, dy * 24);
            if (In(t, 0.02f, word))
            {
                float rise = Out(U(t, 0.02f, up)), thin = 1 - U(t, 0.26f, word);
                for (int k = 0; k < 4; k++) Put(o, FxShape.Beam, Gold, 2, 0, 2, Body + 30 + k * 32, 0.9f * rise * thin, 90);
                Put(o, FxShape.Glint, Gold, t < 0.2f ? 15 : 11, 2, 2, Body + 22, rise * thin);
            }
            WarriorHex(o, Gold, t, up, 0.5f, 30, 3);
            WarriorHex(o, Steel, t, up + 0.05f, 0.45f, 19, 1, 0, 0, true, 0.35f, 30);
            WarriorDust(o, 4, t, up, 24, seed);
            // The word: the blade comes down and the floor is ruled in a straight line to the place.
            Sweep(o, Steel, t, word - 0.03f, 0.26f, 28, 130, 0, Body, face, true);
            Sweep(o, Gold, t, word, 0.22f, 20, 110, 0, Body, face, true, 0.8f);
            for (int side = -1; side <= 1; side += 2)
                if (In(t, word, 1.1f))
                {
                    float run = 62 * Out(U(t, word, word + 0.08f)), sx = -dy * side * 8, sy = dx * side * 6;
                    WarriorEdge(o, Gold, dx * 10 + sx, dy * 10 + sy, dx * (10 + run) + sx, dy * (10 + run) + sy, 2, U(t, word + 0.2f, 1.1f), true);
                }
            WarriorClang(o, t, word, seed + 3, dx * 16, 4 + dy * 14, 160, face);
            WarriorDust(o, 4, t, word, 26, seed + 4);
            // His shield before him while the light goes over, and the crest going out under him last.
            if (In(t, word + 0.04f, 0.95f)) Put(o, FxShape.Shield, Gold, 26, 1, dx * 13, Body + 2 + dy * 12, 0.8f * (1 - U(t, 0.7f, 0.95f)));
            WarriorHex(o, Gold, t, 0.9f, life - 0.9f, 24, 2, 0, 0, true, 0.9f);
            if (In(t, 0.02f, 0.7f)) FxLayers.Light(o, Gold, 40, 0.6f * (1 - U(t, 0.3f, 0.7f)), 0, Body);
            return life;
        }

        static float WarriorHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            switch (skill)
            {
                case "block_stance":
                    // Stopped dead: the blow breaks on a plate, square-edged.
                    WarriorClang(o, t, 0, seed, 0, Body);
                    if (In(t, 0, 0.2f)) Put(o, FxShape.Shield, Gold, 23, 1, 0, Body, 1 - U(t, 0.08f, 0.2f));
                    WarriorHex(o, Gold, t, 0, 0.3f, 19, 3, 0, Body, false, 0.5f, 30, 0.08f);
                    Fly(o, FxShape.Shard, Steel, 3, 2, 5, t, 0.02f, 0.3f, 6, 20, seed + 1, 5, 0, 0, Body);
                    if (In(t, 0, 0.24f)) FxLayers.Light(o, Gold, 22, 0.6f * (1 - U(t, 0.05f, 0.24f)), 0, Body);
                    return 0.36f;
                case "shield_throw":
                    // Edge on: the disc stops for a blink where it bit.
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Shield, Steel, 15, 2 + ((int)(t / 0.04f) & 1), 0, Body + 2, 1 - U(t, 0.08f, 0.12f));
                    if (In(t, 0, 0.16f)) Put(o, FxShape.Glint, Gold, t < 0.08f ? 15 : 9, t < 0.08f ? 2 : 1, 0, Body);
                    Fly(o, FxShape.Shard, Gold, 6, 2, 5, t, 0.02f, 0.34f, 5, 22, seed + 1, 6, 0, 0, Body);
                    WarriorDust(o, 3, t, 0.02f, 15, seed + 2);
                    if (In(t, 0, 0.26f)) FxLayers.Light(o, Gold, 26, 0.65f * (1 - U(t, 0.05f, 0.26f)), 0, Body);
                    return 0.46f;
                case "judgement_sword": return WarriorJudgement(c, t, o);
            }
            return -1;
        }

        // The sword of judgement (필살기), where it falls: a sword as tall as the screen above it hangs over the place, comes down at the
        // knight's word, stands in the split floor while everything is still, and then its crest cracks and it all goes.
        static float WarriorJudgement(in FxContext c, float t, List<FxStamp> o)
        {
            const float hang = 0.12f, drop = 0.36f, land = 0.42f, crack = 1.5f, burst = 1.76f, life = 2.9f;
            const int tall = 92;
            float R = c.Radius;
            int seed = c.Seed;
            // The place is marked first: a hexagon ruled on the floor at the true reach.
            WarriorHex(o, Gold, t, 0, 0.5f, R, 2, 0, 0, true, 1.15f, 0, 0.3f);
            if (In(t, 0.04f, burst))
            {
                float foot = t < drop ? 46 + 10 * U(t, hang, drop) : t < land ? 56 - 61 * (float)Math.Pow(U(t, drop, land), 2) : -5;
                float shown = t < drop ? 0.25f + 0.75f * U(t, 0.04f, 0.2f) : 1;
                // The light it hangs in, shut off as it lands.
                float column = t < land ? shown * 0.45f : 0.8f * (1 - U(t, land, 0.86f));
                if (column > 0.02f)
                    for (int k = 0; k < 5; k++) Put(o, FxShape.Beam, Gold, t < land ? 2 : SkillFxArt.Even(12 + 28 * (1 - U(t, land, 0.86f))), (int)(t * 24) & 3, 0, 14 + k * 32, column * (1 - 0.12f * k), 90);
                WarriorGreatSword(o, t, 0, foot + (In(t, land, land + 0.1f) ? 2 * Cos(t * 3600) : 0), tall, shown, t > crack + 0.12f ? 1 : 0);
                if (t < land) Put(o, FxShape.Shadow, FxRamp.Smoke, SkillFxArt.Even(10 + 20 * U(t, 0.04f, land)), 0, 0, 0, 0.6f, 0, true);
                if (In(t, drop, land)) for (int i = -1; i <= 1; i += 2) Put(o, FxShape.Streak, Gold, 11, 3, i * 14, foot + 60, 1, 90);
            }
            if (In(t, land, land + 0.05f)) Put(o, FxShape.Glint, Gold, 15, 2, 0, 4);
            // It strikes: the floor splits to the edge, in six straight ways.
            WarriorHex(o, Gold, t, land, 0.6f, R, 3, 0, 0, true, 0.25f);
            WarriorHex(o, Steel, t, land + 0.05f, 0.56f, R * 0.68f, 3, 0, 0, true, 0.25f, 30);
            WarriorHex(o, Gold, t, land + 0.12f, 0.5f, R * 1.25f, 2, 0, 0, true, 0.6f, 0, 0.2f);
            FxLayers.Splits(o, Gold, 9, t, land, life, R, seed);
            FxLayers.Rubble(o, FxRamp.Dust, 14, t, land, R * 0.6f, seed);
            FxLayers.Embers(o, Gold, 12, t, land, R * 0.6f, seed, 0, 6);
            WarriorDust(o, 9, t, land, R * 0.95f, seed + 2, 0, 0, 11);
            // Six lesser blades answer round it, one after another, at the corners.
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60 + 30, at = 0.62f + 0.06f * i, x = Cos(a) * R * 0.74f, y = Sin(a) * R * 0.74f * WarriorLie;
                if (In(t, at - 0.07f, burst))
                {
                    float u = U(t, at - 0.07f, at);
                    Put(o, FxShape.Blade, Gold, 32, 1, x, y + 12 + 70 * (1 - u * u), 1, -90);
                    if (t >= at) Put(o, FxShape.Cut, Gold, 20, 2 + (t < at + 0.15f ? 0 : 4), x, y - 1, 0.9f, 0, true);
                    if (In(t, at, at + 0.12f)) Put(o, FxShape.Glint, Gold, 11, 1, x, y + 2);
                }
                // Its last: broken off with the great one.
                Fly(o, FxShape.Shard, i % 2 == 0 ? Gold : Steel, 5, 2, 3, t, burst, 0.45f, 2, 14, seed + 20 + i, 12, 0, x, y + 14);
            }
            // The crest cracks: light runs up the blade, and stops.
            if (In(t, crack, burst))
            {
                float u = U(t, crack, crack + 0.14f);
                for (int i = 0; i < 4; i++)
                    if (u > i / 4f) Put(o, FxShape.Crack, Steel, 16, SkillFxArt.SplitFrame(i + seed, 0), (i & 1) * 4 - 2, 16 + i * 17, 1, 62 + (i & 1) * 56);
                Put(o, FxShape.Glint, Steel, t < crack + 0.1f ? 15 : 11, 2, 0, 74);
            }
            // The last blow: the sword goes to pieces from the point up, and they come down all over the place.
            WarriorHex(o, Gold, t, burst, 0.7f, R * 1.15f, 3, 0, 0, true, 0.2f, 0, 0.16f);
            WarriorHex(o, Steel, t, burst + 0.05f, 0.6f, R * 0.8f, 2, 0, 0, true, 0.2f, 30, 0.16f);
            WarriorDust(o, 7, t, burst, R, seed + 6, 0, 0, 9);
            for (int i = 0; i < 32; i++)
            {
                float from = burst + 0.004f * i, own = 0.7f + 0.4f * Rnd(seed, i, 741), u = (t - from) / own;
                if (u < 0 || u >= 1) continue;
                float side = i % 2 == 0 ? 1 : -1, high = 4 + i * 3.3f, far = side * (3 + R * (0.25f + 0.65f * Rnd(seed, i, 742)) * Out(u)), floor = (Rnd(seed, i, 743) - 0.5f) * R * 0.9f;
                Put(o, FxShape.Shard, i % 4 == 0 ? Steel : Gold, u < 0.5f ? 7 : u < 0.8f ? 5 : 3, 2, far, high + (floor - high) * u * u + 10 * u * (1 - u), 1 - Math.Max(0, u - 0.75f) * 3, side * 260 * u + i * 47);
            }
            if (In(t, 0, 0.42f)) FxLayers.Light(o, Gold, R * 0.7f, 0.45f * U(t, 0, 0.2f) + 0.1f, 0, 6);
            else if (In(t, land, burst)) FxLayers.Light(o, Gold, R * 1.2f, 0.4f + 0.5f * (1 - U(t, land, 0.9f)), 0, 6);
            else if (In(t, burst, 2.5f)) FxLayers.Light(o, Gold, R * 1.2f, 0.85f * (1 - U(t, burst + 0.05f, 2.5f)), 0, 6);
            return life;
        }

        static float WarriorLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            switch (skill)
            {
                case "block_stance":
                {
                    // The covered front, three square edges, a gleam going along them.
                    float r = 21, along = Frac(t / 0.4f) * 3;
                    for (int i = 0; i < 3; i++)
                    {
                        float a = face + (i - 1.5f) * 40, b = a + 40;
                        WarriorEdge(o, Gold, Cos(a) * r, Body + Sin(a) * r, Cos(b) * r, Body + Sin(b) * r, (int)along == i ? 2 : 1, 0, false, (int)along == i ? 1 : 0.7f);
                    }
                    return 1;
                }
                case "guardian_oath":
                {
                    // The oath kept: a small shield by his shoulder, and the crest dim underfoot, each beat a little brighter.
                    float beat = Frac(t / 1.2f), lit = beat < 0.2f ? 1 : 0.5f;
                    for (int i = 0; i < 6; i++) WarriorEdge(o, Gold, Cos(i * 60) * 15, Sin(i * 60) * 15 * WarriorLie, Cos(i * 60 + 60) * 15, Sin(i * 60 + 60) * 15 * WarriorLie, 1, 0, true, lit);
                    Put(o, FxShape.Shield, Gold, 11, 1, -12, Body + 14 + (beat < 0.1f ? 1 : 0), 0.6f + 0.4f * lit);
                    return 1;
                }
                case "iron_skin":
                {
                    // Four plates held close, never moving; a gleam goes down him now and then.
                    for (int i = 0; i < 4; i++)
                        Put(o, FxShape.Shield, Steel, 7, 0, i % 2 == 0 ? -10 : 10, i < 2 ? Body + 7 : Body - 3, 0.9f);
                    float pass = Frac(t / 1.6f) / 0.25f;
                    if (pass < 1) Put(o, FxShape.Cut, Steel, 20, 1, 0, 22 - 22 * pass, 0.9f, -14);
                    return 1;
                }
                case "war_cry":
                {
                    // Two small blades standing at his sides, points up, jolting to the beat of the march.
                    float beat = Frac(t / 0.8f), jolt = beat < 0.12f ? 2 : 0;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Put(o, FxShape.Blade, Gold, 16, 1, side * 14, Body + 3 + jolt, 0.8f, 90);
                        if (beat < 0.16f) Put(o, FxShape.Glint, Gold, 5, 0, side * 14, Body + 12 + jolt);
                    }
                    return 1;
                }
            }
            return -1;
        }
    }
}
