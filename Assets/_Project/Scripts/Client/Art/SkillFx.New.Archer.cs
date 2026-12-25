using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The ranger's reworked effects (Docs/PlayerMotion.md 4): the pull and the twang. A shot snaps the air in front of
    // the bow, and what it leaves is the wind's: leaves blown one way and feathers rocking down. Gold for the arrow and
    // the aim, green for the leaves, pale wind for the air. A druid's leaves grow and wither; these are only carried.
    // The times are the motions' (HeroArt.Skills.Archer.cs).
    static partial class SkillFx
    {
        static partial void ArcherNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = ArcherCast(skill, c, t, o); break;
                case FxProgram.Hit: life = ArcherHit(skill, c, t, o); break;
                case FxProgram.Shot: life = ArcherShot(skill, c, t, o); break;
                case FxProgram.Loop: life = ArcherLoop(skill, c, t, o); break;
            }
        }

        const FxRamp ArcherGold = FxRamp.Gold, ArcherLeaf = FxRamp.Leaf, ArcherWind = FxRamp.Wind;

        // The string let go: the air snapped into an arc before the bow, a second paler one after it, and three short
        // lines thrown forward. Every shot has it, in its own size, and nothing else in the game does.
        static void ArcherTwang(List<FxStamp> o, float t, float at, float x, float y, float face, float size, FxRamp ramp = ArcherGold)
        {
            if (In(t, 0, at + 0.08f)) Put(o, FxShape.Glint, ramp, t < at ? 5 : size > 14 ? 13 : 9, t < at ? 0 : 2, x, y, 1 - 0.5f * U(t, at + 0.04f, at + 0.08f));
            float bx = x - Cos(face) * size * 0.75f, by = y - Sin(face) * size * 0.75f;
            ArcherArc(o, ramp, t, at, 0.2f, size, 100, bx, by, face, true);
            ArcherArc(o, ArcherWind, t, at + 0.04f, 0.24f, size * 1.4f, 80, bx, by, face, false, 0.8f);
            Fly(o, FxShape.Streak, ramp, size > 14 ? 11 : 8, 1, 3, t, at, 0.18f, 4, size * 2.2f, 5, cx: x, cy: y, aimed: true, cone: 30, toward: face);
        }

        // Leaves the wind has: all one way, fluttering over as they go, sinking at the end.
        static void ArcherLeaves(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float spread, float drift, float toward, int seed, FxRamp ramp = ArcherLeaf, int size = 4)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from - life * 0.28f * Rnd(seed, i, 610)) / (life * 0.72f);
                if (u < 0 || u >= 1) continue;
                float turn = Rnd(seed, i, 611) * 360, off = spread * (float)Math.Sqrt(Rnd(seed, i, 612));
                float gone = drift * (0.55f + 0.6f * Rnd(seed, i, 613)) * Out(u), wave = (float)Math.Sin(u * 7 + i * 1.9f) * 3;
                Put(o, FxShape.Petal, ramp, i % 3 == 0 ? size - 1 : size, ((int)(t * 10) + i) & 3, x + Cos(turn) * off + Cos(toward) * gone - Sin(toward) * wave,
                    y + Sin(turn) * off * 0.8f + Sin(toward) * gone + Cos(toward) * wave - 7 * u * u, u < 0.7f ? 1 : 1 - (u - 0.7f) / 0.3f, i * 57 + 170 * u);
            }
        }

        // Feathers shaken loose: they rock from side to side all the way down.
        static void ArcherQuills(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float spread, float drop, int seed, int size = 8)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from - life * 0.25f * Rnd(seed, i, 620)) / (life * 0.75f);
                if (u < 0 || u >= 1) continue;
                float rock = u * 9 + i * 2.1f, turn = Rnd(seed, i, 621) * 360, off = spread * (float)Math.Sqrt(Rnd(seed, i, 622));
                Put(o, FxShape.Quill, FxRamp.Plain, size - (i & 1), 1, x + Cos(turn) * off + (float)Math.Sin(rock) * 4, y + Sin(turn) * off * 0.6f - drop * u,
                    u < 0.75f ? 1 : 1 - (u - 0.75f) / 0.25f, 28 * (float)Math.Cos(rock) + (i & 1) * 180);
            }
        }

        // An arrow standing where it struck, its tail still shaking; it goes as splinters.
        static void ArcherStuck(List<FxStamp> o, float t, float at, float until, float x, float y, float angle, int size, int seed, bool ground = false)
        {
            if (!In(t, at, until)) return;
            float age = t - at, shake = 9 * (float)(Math.Sin(age * 70) * Math.Exp(-age * 9)), left = until - t;
            if (left > 0.12f)
            {
                float a = angle + shake;
                Put(o, FxShape.Arrow, ArcherGold, size, 0, x - Cos(a) * size * 0.42f, y - Sin(a) * size * 0.42f, 1, a, ground);
                return;
            }
            float u = 1 - left / 0.12f;
            for (int i = 0; i < 2; i++)
                Put(o, FxShape.Streak, ArcherGold, Math.Max(3, size / 2 - 1), 1, x - Cos(angle) * size * (0.2f + 0.5f * i) + (i * 2 - 1) * 3 * u, y - Sin(angle) * size * (0.2f + 0.5f * i) + 2 * u, 1 - u, angle + (i * 2 - 1) * 40 * u, ground);
        }

        // One arrow of a rain: its shadow first, the arrow down its line, and then it stands there.
        static void ArcherDrop(List<FxStamp> o, float t, float at, float stay, float x, float y, float angle, int size, int seed, float high = 130)
        {
            const float fall = 0.16f;
            if (In(t, at - fall, at))
            {
                float u = (t - at + fall) / fall, far = high * (1 - u) + size * 0.5f;
                Put(o, FxShape.Shadow, FxRamp.Night, 4 + (int)(4 * u), 0, x, y, 0.3f + 0.4f * u, 0, true);
                Put(o, FxShape.Streak, ArcherWind, 26, 1, x - Cos(angle) * (far + 16), y - Sin(angle) * (far + 16), 0.75f, angle);
                Put(o, FxShape.Arrow, ArcherGold, size, 0, x - Cos(angle) * far, y - Sin(angle) * far, 1, angle);
                return;
            }
            if (In(t, at, at + 0.16f))
            {
                float u = (t - at) / 0.16f;
                Put(o, FxShape.Smoke, FxRamp.Dust, 6 + (int)(4 * u), Math.Min(3, (int)(u * 4)), x, y + 1 + 2 * u, 0.7f * (1 - u));
            }
            ArcherStuck(o, t, at, at + stay, x, y, angle, size, seed);
        }

        // A straight line of light in 32 pixel lengths: thick and then thin, and worn away from the archer's end.
        static void ArcherRay(List<FxStamp> o, FxRamp ramp, float x, float y, float face, float length, int thick, float alpha, int frame, float worn = 0)
        {
            int pieces = Math.Max(1, (int)Math.Round(length / 32));
            float step = length / pieces;
            for (int i = 0; i < pieces; i++)
            {
                float near = (i + 0.5f) / pieces, a = alpha * Math.Clamp((near - worn) * 5 + 1, 0, 1);
                Put(o, FxShape.Beam, ramp, thick, (frame + i) & 3, x + Cos(face) * (i + 0.5f) * step, y + Sin(face) * (i + 0.5f) * step, a, face);
            }
        }

        // Moving air: a sweep combed into lines from the start, never the solid blade a swordsman's is.
        static void ArcherArc(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float radius, int degrees, float cx, float cy, float angle, bool clockwise = false, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Put(o, FxShape.Arc, ramp, SkillFxArt.Step4(radius * (0.86f + 0.14f * Out(u))), SkillFxArt.ArcFrame(degrees, u < 0.45f ? 2 : 3, clockwise), cx, cy, alpha * (u < 0.6f ? 1 : 1 - 0.7f * (u - 0.6f) / 0.4f),
                angle + (clockwise ? -1 : 1) * 26 * Out(u));
        }

        // A ring of vapour an arrow has gone through, seen from the side: narrow along the flight, wide across it. A
        // clean line as it is thrown open; then the line parts, and each part drifts off thinner with a wisp of mist.
        static void ArcherCloud(List<FxStamp> o, float t, float at, float life, float x, float y, float face, float wide, int count, int seed)
        {
            if (!In(t, at, at + life)) return;
            float u = (t - at) / life, big = wide * (0.3f + 0.7f * Out(Math.Min(1, u * 2.4f))) + 5 * u, part = U(u, 0.3f, 1);
            float cos = Cos(face), sin = Sin(face);
            for (int i = 0; i < count; i++)
            {
                float turn = (i + 0.5f) * 360 / count, c = Cos(turn), n = Sin(turn), off = 1 + 0.3f * part * Rnd(seed, i, 630);
                float along = c * big * 0.36f * off - 7 * u * u, across = n * big * off;
                float px = x + cos * along - sin * across, py = y + sin * along + cos * across;
                float way = face + (float)Math.Atan2(c, -n * 0.36f) * Deg;
                float whole = big * 6.2832f / count * (float)Math.Sqrt(n * n * 0.13f + c * c);
                Put(o, FxShape.Streak, ArcherWind, Math.Max(3, (int)Math.Round(whole * (1.15f - 0.75f * part)) + 1), u < 0.3f ? 3 : 1, px, py, 1 - 0.85f * part * part, way + (n > 0 ? 0 : 180));
                if (i % 4 == 0 && u > 0.3f) Put(o, FxShape.Smoke, FxRamp.Mist, 5 + (int)(4 * part), 2 + (part > 0.5f ? 1 : 0), px, py, 0.4f * (1 - part), i * 90);
            }
        }

        // Air blown past along a direction: long thin lines one after another.
        static void ArcherGusts(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float toward, float length, float wide, int seed, FxRamp ramp = ArcherWind, int size = 18)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from - life * 0.4f * i / count) / (life * 0.6f);
                if (u < 0 || u >= 1) continue;
                float along = length * u, side = (Rnd(seed, i, 640) - 0.5f) * 2 * wide;
                Put(o, FxShape.Streak, ramp, size - 4 * (i % 3), i % 3 == 0 ? 2 : 1, x + Cos(toward) * along - Sin(toward) * side, y + Sin(toward) * along + Cos(toward) * side, (float)Math.Sin(u * Math.PI), toward);
            }
        }

        static float ArcherCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            // The bow, held out before the body, and where the body is by now if the effect was left behind.
            float hx = dx * 9, hy = Body + dy * 8, ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: five strings of light opened like a hand.
                case "volley":
                {
                    ArcherTwang(o, t, 0.04f, hx, hy, face, 14);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = 0.03f + 0.012f * i, u = U(t, at, at + 0.2f), a = face + (2 - i) * 12;
                        if (!In(t, at, at + 0.2f)) continue;
                        Put(o, FxShape.Streak, i == 2 ? ArcherGold : ArcherWind, 18, 1, hx + Cos(a) * (10 + 30 * Out(u)), hy + Sin(a) * (10 + 30 * Out(u)), 1 - u * u, a);
                    }
                    ArcherLeaves(o, 5, t, 0.06f, 0.6f, hx, hy, 5, 26, face, seed);
                    ArcherQuills(o, 1, t, 0.02f, 0.66f, -dx * 14 + dy * 10, Body + 6, 3, 13, seed, 7);
                    return 0.66f;
                }
                // 3: the finger's point; a hair of light goes out to the prey.
                case "hunters_mark":
                {
                    float fx = dx * 11, fy = Body + 3 + dy * 10;
                    if (In(t, 0, 0.2f)) Put(o, FxShape.Glint, ArcherGold, t < 0.03f ? 5 : t < 0.12f ? 11 : 7, t < 0.12f ? 2 : 0, fx, fy, 1 - U(t, 0.12f, 0.2f));
                    if (In(t, 0.04f, 0.3f))
                        for (int i = 0; i < 4; i++)
                        {
                            float u = U(t, 0.04f + 0.03f * i, 0.24f + 0.02f * i);
                            Put(o, FxShape.Tether, ArcherGold, 12, (int)(t * 18) & 3, fx + dx * (8 + 14 * i), fy + dy * (8 + 14 * i), u > 0 ? 1 - u : 0, face);
                        }
                    if (In(t, 0.05f, 0.34f))
                    {
                        float u = U(t, 0.05f, 0.34f);
                        Put(o, FxShape.Reticle, ArcherGold, SkillFxArt.Even(10 + 8 * Out(u)), 0, fx, fy, 1 - u, 60 * u);
                    }
                    ArcherQuills(o, 2, t, 0.06f, 0.6f, fx, fy + 3, 4, 14, seed, 7);
                    ArcherLeaves(o, 3, t, 0.04f, 0.5f, fx, fy, 4, 22, face, seed);
                    return 0.62f;
                }
                // 5: gone with the wind; leaves turn where the ranger stood, and the wind's lines are the way taken.
                case "gale_step":
                {
                    float L = c.Length, sx = -dx * L, sy = -dy * L;
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.03f * i;
                        if (In(t, 0, 0.16f + at)) Put(o, FxShape.Ghost, i == 2 ? ArcherLeaf : ArcherWind, 20, 0, sx * (1 - 0.3f * i), sy * (1 - 0.3f * i) + Body, 0.6f * (1 - U(t, at, 0.16f + at)));
                    }
                    ArcherGusts(o, 7, t, 0, 0.36f, sx * 1.1f, sy * 1.1f + Body - 1, face, L * 1.25f, 9, seed, size: 26);
                    if (In(t, 0, 0.6f))
                        for (int i = 0; i < 8; i++)
                        {
                            // The eddy at the start: it winds out and the leaves lift off it.
                            float u = U(t, 0.02f * i, 0.42f + 0.02f * i), turn = i * 45 + 300 * Out(u), far = 5 + 15 * Out(u);
                            Put(o, FxShape.Petal, ArcherLeaf, i % 3 == 0 ? 3 : 4, ((int)(t * 11) + i) & 3, sx + Cos(turn) * far, sy + 4 + Sin(turn) * far * 0.55f + 10 * u, 1 - U(u, 0.65f, 1), turn);
                        }
                    ArcherArc(o, ArcherWind, t, 0, 0.3f, 16, 230, sx, sy + 3, face + 180, false, 0.8f);
                    // The stop: heels dug in, and the wind going on without its rider.
                    ArcherArc(o, ArcherWind, t, 0.05f, 0.26f, 20, 110, -dx * 4, Body - 3 - dy * 4, face, true);
                    Puffs(o, FxRamp.Dust, 5, t, 0.03f, 0.44f, 3, 14, seed, 4, 0.45f, rise: 3);
                    ArcherLeaves(o, 6, t, 0.06f, 0.7f, -dx * 8, Body - dy * 8, 9, 34, face, seed + 3);
                    return 0.76f;
                }
                // 8: the string pulled to the ear. The air is drawn in, and it kicks back.
                case "power_shot":
                {
                    const float loose = 0.08f;
                    Gather(o, ArcherGold, t, loose, 26, 8, seed, hx, hy);
                    ArcherTwang(o, t, loose, hx, hy, face, 22);
                    FxLayers.Shock(o, ArcherGold, t, loose, 15, hx, hy, 0.24f);
                    // Thrown off behind by the kick.
                    ArcherArc(o, ArcherWind, t, loose + 0.02f, 0.26f, 18, 120, 0, Body, face + 180, false, 0.8f);
                    ArcherGusts(o, 4, t, loose, 0.3f, hx, hy, face, 58, 5, seed, ArcherGold, 22);
                    Puffs(o, FxRamp.Dust, 5, t, loose, 0.55f, 4, 16, seed, 5, 0.45f, -dx * 6, -dy * 6, 3);
                    ArcherLeaves(o, 7, t, loose, 0.75f, hx, hy, 7, 36, face, seed);
                    ArcherQuills(o, 2, t, loose, 0.8f, -dx * 17 + dy * 14, Body + 8, 6, 16, seed);
                    if (In(t, loose, 0.26f)) FxLayers.Light(o, ArcherGold, 26, 0.7f * (1 - U(t, loose, 0.26f)), hx, hy, 2);
                    return 0.86f;
                }
                // 11: pressed into the ground and covered over with leaves: a trap is a thing hidden.
                case "trap":
                {
                    float gx = dx * 8, gy = dy * 7 - 1;
                    Puffs(o, FxRamp.Dust, 7, t, 0.03f, 0.5f, 4, 16, seed, 5, 0.45f, gx, gy, 2);
                    if (In(t, 0, 0.2f)) Put(o, FxShape.Glint, FxRamp.Steel, t < 0.04f ? 5 : 9, 2, gx, gy + 1, 1 - U(t, 0.1f, 0.2f));
                    if (In(t, 0.02f, 0.62f))
                    {
                        // The jaws lie open, and then nothing is to be seen of them.
                        float hid = 1 - U(t, 0.36f, 0.62f);
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60 + 30;
                            Put(o, FxShape.Shard, FxRamp.Steel, 5, 0, gx + Cos(a) * 9, gy + Sin(a) * 6, hid, a, true);
                        }
                        Put(o, FxShape.Edge, FxRamp.Steel, 18, 1, gx, gy, 0.8f * hid, 0, true);
                    }
                    Ring(o, ArcherGold, t, 0.05f, 15, 1, 0.14f, 0.3f, gx, gy, true);
                    if (In(t, 0.14f, 0.96f))
                        for (int i = 0; i < 9; i++)
                        {
                            float at = 0.14f + 0.03f * i, u = U(t, at, at + 0.3f), turn = i * 137, far = 8 * (float)Math.Sqrt(Rnd(seed, i, 650));
                            if (t < at) continue;
                            Put(o, FxShape.Petal, i % 4 == 3 ? FxRamp.Sand : ArcherLeaf, i % 3 == 0 ? 4 : 5, u < 1 ? ((int)(t * 11) + i) & 3 : i & 3, gx + Cos(turn) * (far + 13 * (1 - u)), gy + Sin(turn) * (far * 0.7f + 6 * (1 - u)) + 12 * (1 - u) * (1 - u),
                                1 - U(t, 0.78f, 0.96f), i * 63 + 150 * (1 - Out(u)), u >= 1);
                        }
                    return 0.98f;
                }
                // 15: the hawk goes over, and for a while its eyes are the ranger's.
                case "eagle_eye":
                {
                    if (In(t, 0, 0.3f)) Put(o, FxShape.Glint, ArcherGold, t < 0.05f ? 7 : t < 0.16f ? 15 : 9, t < 0.16f ? 2 : 1, dx * 5, Body + 9, 1 - U(t, 0.18f, 0.3f));
                    if (In(t, 0.02f, 0.72f))
                    {
                        // Over the head from behind, its shadow on the ground under it.
                        float u = U(t, 0.02f, 0.72f), side = dx < 0 ? -1 : 1, bx = side * (-54 + 108 * u), by = Body + 34 - 12 * (float)Math.Sin(u * Math.PI);
                        int beat = u < 0.2f || u > 0.75f ? (int)(t * 14) % 3 : 0;
                        float seen = Math.Min(1, 6 * u) * (1 - U(u, 0.8f, 1));
                        Put(o, FxShape.Bird, FxRamp.Night, 26, beat, bx, -5, 0.4f * seen, side < 0 ? 180 : 0, true);
                        Put(o, FxShape.Bird, FxRamp.Sand, 26, beat, bx, by, seen, side < 0 ? 180 + 8 : -8 + 16 * u);
                        for (int i = 0; i < 2; i++) Put(o, FxShape.Streak, ArcherWind, 18, 1, bx - side * (22 + 3 * i), by + 5 - 10 * i, 0.7f * seen, side < 0 ? 180 : 0);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.05f + 0.13f * i, u = U(t, at, at + 0.42f);
                        if (In(t, at, at + 0.42f)) Put(o, i == 1 ? FxShape.Edge : FxShape.Reticle, i == 1 ? ArcherWind : ArcherGold, SkillFxArt.Even(12 + (26 + 14 * i) * Out(u)), 1, 0, Body, 1 - u * u, 40 * u);
                    }
                    ArcherQuills(o, 5, t, 0.2f, 0.9f, 0, Body + 26, 20, 26, seed, 9);
                    ArcherLeaves(o, 5, t, 0.1f, 0.8f, dx < 0 ? 14 : -14, Body, 12, 34, dx < 0 ? 180 : 0, seed);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, ArcherGold, 30, 0.6f * (1 - U(t, 0.1f, 0.5f)), 0, Body + 4);
                    return 1.12f;
                }
                // 19: a coal at the head of the arrow, and the sparks of its going.
                case "explosive_arrow":
                {
                    const float loose = 0.06f;
                    ArcherTwang(o, t, loose, hx, hy, face, 18, FxRamp.Fire);
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Flame, FxRamp.Fire, t < loose ? 8 : 12, (int)(t * 40) & 3, hx + dx * 4, hy + dy * 4 + 3);
                    FxLayers.Embers(o, FxRamp.Fire, 9, t, loose, 30, seed, hx, hy, 70, face, 0.4f);
                    FxLayers.Embers(o, FxRamp.Fire, 5, t, loose, 16, seed + 5, hx, hy, 100, face + 180, 0.3f);
                    Puffs(o, FxRamp.Smoke, 5, t, loose, 0.72f, 4, 20, seed, 8, 0.5f, hx, hy, 9);
                    Puffs(o, FxRamp.Dust, 4, t, loose, 0.45f, 4, 14, seed + 2, 4, 0.45f, -dx * 5, -dy * 5, 2);
                    ArcherLeaves(o, 7, t, loose, 0.85f, hx, hy, 6, 34, face, seed, FxRamp.Fire);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, FxRamp.Fire, 28, 0.8f * (1 - U(t, loose, 0.3f)), hx, hy, 2);
                    return 0.92f;
                }
                // 23: so hard a shot that the air is holed; the ring stands there after the arrow has gone.
                case "piercing_arrow":
                {
                    const float loose = 0.07f;
                    Gather(o, ArcherWind, t, loose, 30, 10, seed, hx, hy);
                    ArcherTwang(o, t, loose, hx, hy, face, 26);
                    if (In(t, loose, 0.5f))
                    {
                        float u = U(t, loose, 0.5f);
                        ArcherRay(o, ArcherGold, hx, hy, face, 128, t < loose + 0.04f ? 6 : u < 0.35f ? 4 : 2, 1 - 0.5f * u, (int)(t * 20), 1.3f * u);
                    }
                    ArcherCloud(o, t, loose + 0.01f, 0.62f, hx + dx * 12, hy + dy * 12, face, 19, 10, seed);
                    ArcherCloud(o, t, loose + 0.05f, 0.56f, hx + dx * 46, hy + dy * 46, face, 12, 7, seed + 4);
                    ArcherGusts(o, 5, t, loose, 0.4f, hx, hy, face, 110, 10, seed, size: 26);
                    ArcherArc(o, ArcherWind, t, loose + 0.02f, 0.3f, 22, 140, 0, Body, face + 180, false, 0.8f);
                    Puffs(o, FxRamp.Dust, 6, t, loose, 0.6f, 5, 20, seed, 5, 0.45f, -dx * 7, -dy * 7, 3);
                    ArcherLeaves(o, 10, t, loose + 0.04f, 1.05f, hx + dx * 16, hy + dy * 16, 13, 60, face, seed);
                    ArcherQuills(o, 4, t, loose + 0.04f, 1.1f, hx + dx * 34, hy + dy * 34 + 14, 16, 22, seed, 9);
                    if (In(t, loose, 0.34f)) FxLayers.Light(o, ArcherGold, 40, 0.8f * (1 - U(t, loose, 0.34f)), hx + dx * 10, hy + dy * 10, 2);
                    return 1.2f;
                }
                // 28: off the arm and up in a widening turn, once round overhead, and away.
                case "hunting_hawk":
                {
                    float px = dx * 9, py = Body + 7 + dy * 5, spin = dx < 0 ? 1 : -1;
                    const float up = 0.07f, gone = 1.05f;
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, ArcherGold, 11, 2, px, py, 1 - U(t, 0.06f, 0.14f));
                    FxLayers.Shock(o, ArcherWind, t, up, 15, px, py, 0.26f);
                    Fly(o, FxShape.Quill, FxRamp.Plain, 8, 1, 7, t, up, 0.5f, 4, 30, seed, hop: 6, cx: px, cy: py, aimed: true);
                    if (In(t, 0, gone))
                    {
                        for (int k = 5; k >= 0; k--)
                        {
                            // The hawk and, behind it, the line its wing has drawn.
                            float u = U(t - k * 0.028f, up, gone), turn = 270 + spin * 430 * u, wide = 40 * (float)Math.Sin(Math.Min(1, u * 1.5f) * Math.PI / 2);
                            float x = px * (1 - u) + Cos(turn) * wide * u * 1.3f, y = py + 40 * Out(u) + (1 + Sin(turn)) * wide * 0.4f * Math.Min(1, u * 3);
                            float later = u + 0.02f, turn2 = 270 + spin * 430 * later, wide2 = 40 * (float)Math.Sin(Math.Min(1, later * 1.5f) * Math.PI / 2);
                            float x2 = px * (1 - later) + Cos(turn2) * wide2 * later * 1.3f, y2 = py + 40 * Out(later) + (1 + Sin(turn2)) * wide2 * 0.4f * Math.Min(1, later * 3);
                            float way = (float)Math.Atan2(y2 - y, x2 - x) * Deg, seen = 1 - U(t, gone - 0.16f, gone);
                            if (k > 0) { if (u > 0) Put(o, FxShape.Streak, k < 3 ? ArcherGold : ArcherWind, 10, k < 3 ? 2 : 1, x, y, (0.9f - 0.14f * k) * seen, way); }
                            else
                            {
                                Put(o, FxShape.Bird, FxRamp.Night, 24, (int)(t * 15) % 3, x, -4, 0.35f * seen * Math.Min(1, u * 5), way, true);
                                Put(o, FxShape.Bird, FxRamp.Sand, 28, u > 0.45f && u < 0.75f ? 0 : (int)(t * 15) % 3, x, y, seen, way);
                            }
                        }
                    }
                    for (int i = 0; i < 2; i++) ArcherArc(o, i == 0 ? ArcherWind : ArcherGold, t, 0.12f + 0.2f * i, 0.42f, 28 + 12 * i, 200, 0, Body + 14 + 12 * i, 90 + 120 * i, spin > 0, 0.75f);
                    ArcherQuills(o, 7, t, 0.25f, 1.15f, 0, Body + 36, 30, 38, seed, 10);
                    ArcherLeaves(o, 9, t, 0.08f, 1.0f, 0, Body - 4, 14, 30, 90, seed);
                    Ring(o, ArcherGold, t, up, 24, 2, 0.16f, 0.4f, 0, 0, true);
                    if (In(t, 0, 0.45f)) FxLayers.Light(o, ArcherGold, 34, 0.7f * (1 - U(t, 0.1f, 0.45f)), px, py + 4);
                    return 1.42f;
                }
                // 32: everything goes still but the sight, closing on one point.
                case "sniper_stance":
                {
                    float gx = dx * 62, gy = Body + dy * 62;
                    const float locked = 0.34f;
                    FxLayers.Shock(o, FxRamp.Dust, t, 0.03f, 18, 0, 0, 0.3f, true);
                    Puffs(o, FxRamp.Dust, 6, t, 0.02f, 0.5f, 5, 18, seed, 4, 0.45f, rise: 2);
                    Darken(o, FxRamp.Night, t, 0.0f, 0.2f, 0.8f, 0.4f, 60, 0.45f);
                    if (In(t, 0, 1.0f))
                    {
                        float u = Out(U(t, 0, locked)), hold = 1 - U(t, 0.78f, 1.0f);
                        Put(o, FxShape.Reticle, ArcherGold, SkillFxArt.Even(58 - 34 * u), 0, gx, gy, hold, 90 * u);
                        Put(o, FxShape.Broken, ArcherWind, SkillFxArt.Even(76 - 44 * u), SkillFxArt.BrokenFrame(1, 4, (int)(u * 6)), gx, gy, 0.8f * hold);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float a = face + side * 32 * (1 - u);
                            for (int i = 0; i < 3; i++) Put(o, FxShape.Tether, ArcherGold, 16, (int)(t * 14) & 3, Cos(a) * (14 + 16 * i), Body + Sin(a) * (14 + 16 * i), 0.8f * hold, a);
                        }
                    }
                    // The breath let out: rings of air come in to the feet and stay.
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.02f + 0.1f * i, u = U(t, at, at + 0.4f);
                        if (In(t, at, at + 0.4f)) Put(o, FxShape.Edge, ArcherWind, SkillFxArt.Even(70 - 46 * Out(u)), 1, 0, 0, 0.8f * (float)Math.Sin(u * Math.PI), 0, true);
                    }
                    if (In(t, locked, locked + 0.18f)) Put(o, FxShape.Glint, ArcherGold, t < locked + 0.08f ? 17 : 9, 2, gx, gy, 1 - U(t, locked + 0.08f, locked + 0.18f));
                    for (int i = 0; i < 4; i++)
                        if (In(t, locked, locked + 0.4f)) Put(o, FxShape.Shard, ArcherGold, 6, 0, gx + Cos(i * 90) * (14 - 5 * Out(U(t, locked, locked + 0.08f))), gy + Sin(i * 90) * (14 - 5 * Out(U(t, locked, locked + 0.08f))), 1 - U(t, locked + 0.2f, locked + 0.4f), i * 90 + 180);
                    // Leaves that hang in the air instead of blowing by.
                    if (In(t, 0.1f, 1.3f))
                        for (int i = 0; i < 9; i++)
                        {
                            float turn = i * 40 + 24 * Out(U(t, 0.1f, 0.8f)), far = 26 + 12 * Rnd(seed, i, 660), sink = U(t, 0.8f, 1.3f);
                            Put(o, FxShape.Petal, ArcherLeaf, i % 3 == 0 ? 3 : 4, t < 0.8f ? ((int)(t * 4) + i) & 3 : ((int)(t * 9) + i) & 3, Cos(turn) * far, Body - 2 + Sin(turn) * far * 0.6f - 11 * sink * sink, U(t, 0.1f, 0.25f) * (1 - sink), i * 50);
                        }
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, ArcherGold, 26, 0.6f * U(t, 0, 0.2f) * (1 - U(t, 0.4f, 0.7f)), gx, gy);
                    return 1.32f;
                }
                // 37: one shot at the sky, which opens round it, and then the bow drawn down like a signal.
                case "arrow_rain":
                {
                    const float loose = 0.06f, signal = 0.42f;
                    float ux = dx * 4, uy = Body + 14;
                    ArcherTwang(o, t, loose, ux, uy, 90, 22);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = loose + 0.03f * i, u = U(t, at, at + 0.3f), a = 90 + (i - 2) * 7 - dx * 6;
                        if (!In(t, at, at + 0.3f)) continue;
                        Put(o, FxShape.Arrow, ArcherGold, 11, 0, ux + Cos(a) * (8 + 190 * u), uy + Sin(a) * (8 + 190 * u), 1 - U(u, 0.8f, 1), a);
                        Put(o, FxShape.Streak, ArcherWind, 28, 2, ux + Cos(a) * (190 * u - 14), uy + Sin(a) * (190 * u - 14), 0.9f * (1 - u), a);
                    }
                    ArcherCloud(o, t, loose + 0.04f, 0.7f, ux, uy + 34, 90, 20, 10, seed);
                    ArcherCloud(o, t, loose + 0.1f, 0.64f, ux, uy + 72, 90, 13, 7, seed + 3);
                    // The shadows of what is coming run ahead over the ground.
                    if (In(t, 0.24f, 0.86f))
                        for (int i = 0; i < 9; i++)
                        {
                            float at = 0.24f + 0.03f * i, u = U(t, at, at + 0.36f), side = (Rnd(seed, i, 670) - 0.5f) * 60, along = 6 + 110 * u;
                            Put(o, FxShape.Arrow, FxRamp.Night, 11, 0, dx * along - dy * side, dy * along + dx * side, 0.55f * (float)Math.Sin(u * Math.PI), face, true);
                        }
                    ArcherArc(o, ArcherGold, t, signal, 0.3f, 30, 150, ax + dx * 2, ay + Body, face + 20, true);
                    ArcherArc(o, ArcherWind, t, signal + 0.05f, 0.34f, 42, 130, ax + dx * 2, ay + Body, face + 10, true, 0.8f);
                    ArcherGusts(o, 5, t, signal, 0.42f, ax, ay + Body, face, 90, 16, seed, size: 26);
                    Ring(o, ArcherGold, t, loose, 26, 2, 0.16f, 0.42f, 0, 0, true);
                    Puffs(o, FxRamp.Dust, 6, t, loose, 0.55f, 5, 20, seed, 5, 0.45f, rise: 3);
                    ArcherLeaves(o, 7, t, loose, 0.9f, 0, Body, 14, 34, 90, seed);
                    ArcherLeaves(o, 8, t, signal, 0.95f, ax, ay + Body, 14, 60, face, seed + 7);
                    ArcherQuills(o, 4, t, 0.2f, 1.15f, -dx * 20, Body + 34, 16, 38, seed, 9);
                    if (In(t, loose, 0.4f)) FxLayers.Light(o, ArcherGold, 40, 0.8f * (1 - U(t, loose, 0.4f)), ux, uy, 2);
                    return 1.42f;
                }
                case "arrow_storm": return ArcherStormCast(c, t, o);
                case "sky_piercer": return ArcherSkyCast(c, t, o);
            }
            return -1;
        }

        // Ultimate. The sky is filled in three shots, the light goes, and the shadows of a thousand arrows cross the
        // ground before one has fallen; then the arms open, the wind turns about the ranger, and the bow comes down.
        static float ArcherStormCast(in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), ax = c.AwayX, ay = c.AwayY;
            int seed = c.Seed;
            const float land = 0.57f, open = 0.7f, down = 1.24f, end = 2.6f;
            Darken(o, FxRamp.Night, t, 0, 0.3f, 1.6f, 0.8f, 128, 0.62f, ax * 0.5f, ay * 0.5f);
            // Three volleys, each more than the last.
            for (int k = 0; k < 3; k++)
            {
                float at = k == 0 ? 0.05f : k == 1 ? 0.17f : 0.37f, ux = dx * 4, uy = Body + 14 + (k == 2 ? 10 : 0);
                if (k == 0 || t >= at - 0.03f) ArcherTwang(o, t, at, ux, uy, 90, 18 + 6 * k);
                int arrows = 4 + 2 * k;
                if (In(t, at, at + 0.36f))
                    for (int i = 0; i < arrows; i++)
                    {
                        float u = U(t, at + 0.012f * i, at + 0.26f + 0.012f * i), a = 90 + (i - (arrows - 1) / 2f) * (34f / arrows) - dx * 5, far = 10 + 230 * u;
                        if (u <= 0 || u >= 1) continue;
                        Put(o, FxShape.Arrow, ArcherGold, 13, 0, ux + Cos(a) * far, uy + Sin(a) * far, 1, a);
                        Put(o, FxShape.Streak, i % 2 == 0 ? ArcherGold : ArcherWind, 34, 2, ux + Cos(a) * (far - 24), uy + Sin(a) * (far - 24), 0.9f, a);
                    }
                ArcherCloud(o, t, at + 0.03f, 0.7f, ux, uy + 30 + 24 * k, 90, 18 + 8 * k, 8 + 2 * k, seed + k);
                Ring(o, k == 1 ? ArcherWind : ArcherGold, t, at, 26 + 14 * k, 2, 0.16f, 0.4f, 0, 0, true);
                if (In(t, at, at + 0.2f)) FxLayers.Light(o, ArcherGold, 40 + 14 * k, 0.8f * (1 - U(t, at, at + 0.2f)), ux, uy, 2);
            }
            // The shadows: the sky passing over.
            if (In(t, 0.4f, 1.5f))
                for (int i = 0; i < 48; i++)
                {
                    float at = 0.4f + 0.62f * i / 48, u = U(t, at, at + 0.46f);
                    if (u <= 0 || u >= 1) continue;
                    float side = (Rnd(seed, i, 700) - 0.5f) * 230, along = -120 + 270 * u + 30 * Rnd(seed, i, 701);
                    Put(o, FxShape.Arrow, FxRamp.Night, 15 + 3 * (i % 3), 0, dx * along - dy * side, dy * along + dx * side, 0.95f * Math.Min(1, 5 * u) * (1 - U(u, 0.8f, 1)), face, true);
                }
            // The landing, and the wind that comes up round it.
            FxLayers.Shock(o, ArcherWind, t, land, 40, ax, ay, 0.4f, true);
            Puffs(o, FxRamp.Dust, 9, t, land, land + 0.6f, 6, 34, seed, 6, 0.45f, ax, ay, 4);
            for (int i = 0; i < 4; i++)
                ArcherArc(o, i % 2 == 0 ? ArcherWind : ArcherGold, t, open + 0.1f * i, 0.44f, 30 + 14 * i, 170, ax, ay + Body - 2, i * 100 + face, false, 0.85f);
            if (In(t, open, down + 0.9f))
                for (int i = 0; i < 30; i++)
                {
                    // Leaves and feathers wound up in a widening turn, and let go when the bow falls.
                    float u = U(t, open + 0.006f * i, down), turn = i * 137 + 520 * u * u + 90 * u, far = (16 + 50 * Rnd(seed, i, 702)) * (0.4f + 0.6f * Out(u)), loose = Out(U(t, down, down + 0.9f));
                    float x = ax + Cos(turn) * far + dx * 120 * loose * (0.4f + 0.8f * Rnd(seed, i, 703)), y = ay + Body - 6 + Sin(turn) * far * 0.6f + 18 * u * Rnd(seed, i, 704) + dy * 120 * loose * (0.4f + 0.8f * Rnd(seed, i, 703)) - 8 * loose;
                    float seen = Math.Min(1, 6 * u) * (1 - U(t, down + 0.5f, down + 0.9f));
                    if (i % 4 == 0) Put(o, FxShape.Quill, FxRamp.Plain, 10, 1, x, y, seen, turn + 90);
                    else Put(o, FxShape.Petal, ArcherLeaf, i % 3 == 0 ? 4 : 5, ((int)(t * 12) + i) & 3, x, y, seen, turn);
                }
            // The bow comes down: go.
            if (In(t, down, down + 0.2f)) Put(o, FxShape.Glint, ArcherGold, t < down + 0.08f ? 21 : 13, 2, ax + dx * 14, ay + Body + dy * 14, 1 - U(t, down + 0.08f, down + 0.2f));
            ArcherArc(o, ArcherGold, t, down, 0.34f, 44, 160, ax, ay + Body, face + 14, true);
            ArcherArc(o, ArcherWind, t, down + 0.05f, 0.42f, 64, 140, ax, ay + Body, face + 6, true, 0.9f);
            ArcherArc(o, ArcherWind, t, down + 0.11f, 0.46f, 88, 110, ax, ay + Body, face, true, 0.7f);
            ArcherGusts(o, 10, t, down, 0.6f, ax, ay + Body, face, 150, 34, seed, size: 34);
            ArcherQuills(o, 10, t, 1.3f, end - 1.3f, ax + dx * 20, ay + Body + 40, 76, 50, seed, 11);
            ArcherLeaves(o, 12, t, 1.45f, end - 1.45f, ax, ay + Body + 14, 60, 60, face, seed + 9);
            if (In(t, down, down + 0.35f)) FxLayers.Light(o, ArcherGold, 60, 0.8f * (1 - U(t, down, down + 0.35f)), ax + dx * 14, ay + Body, 2);
            return end;
        }

        // Where the clouds stand on the way of the great arrow, in pixels from the archer.
        static float ArcherGate(int k) => 44 + 48 * k;

        // Ultimate. A breath in which all the light goes to the arrowhead; the string; one line over the whole screen
        // (it is the shot's, which stays where it was drawn), and long after it feathers come down out of the clear sky.
        static float ArcherSkyCast(in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 9, hy = Body + dy * 9;
            int seed = c.Seed;
            const float loose = 0.09f, end = 2.9f;
            Darken(o, FxRamp.Night, t, 0, 0.08f, 1.1f, 0.9f, 128, 0.85f, dx * 40, dy * 40);
            Gather(o, ArcherGold, t, loose, 60, 18, seed, hx, hy);
            ArcherTwang(o, t, loose, hx, hy, face, 40);
            if (In(t, 0, 0.42f)) Put(o, FxShape.Glint, ArcherGold, t < loose ? 13 : t < 0.2f ? 29 : 17, 2, hx, hy, 1 - U(t, 0.24f, 0.42f));
            // The three clouds it has gone through, which stay when it has gone, and the kick behind the back foot.
            for (int k = 0; k < 3; k++)
            {
                float d = ArcherGate(k);
                ArcherCloud(o, t, loose + d / 480, 1.15f + 0.12f * k, hx + dx * d, hy + dy * d, face, 34 + 9 * k, 14 + k, seed + k);
            }
            FxLayers.Shock(o, ArcherGold, t, loose, 22, hx, hy, 0.24f);
            for (int i = 0; i < 3; i++) ArcherArc(o, i == 1 ? ArcherGold : ArcherWind, t, loose + 0.03f + 0.05f * i, 0.42f, 26 + 14 * i, 130, 0, Body, face + 180, i == 1, 0.85f);
            ArcherGusts(o, 8, t, loose, 0.5f, 0, Body, face + 180, 70, 20, seed, size: 26);
            Puffs(o, FxRamp.Dust, 9, t, loose, 0.8f, 6, 36, seed, 6, 0.45f, -dx * 10, -dy * 10, 4);
            FxLayers.Splits(o, ArcherGold, 4, t, loose, 1.3f, 26, seed, -dx * 6, -dy * 6);
            if (In(t, loose, 1.05f))
            {
                float u = U(t, loose, 1.05f), line = Math.Min(144, 480 * (t - loose) + 8);
                ArcherRay(o, ArcherGold, hx, hy, face, line, u < 0.08f ? 11 : u < 0.4f ? 6 : u < 0.7f ? 4 : 2, 1 - 0.5f * u, (int)(t * 20), 2.2f * U(u, 0.55f, 1));
            }
            // The stillness: the line is gone, and gold sifts down where it was.
            if (In(t, 0.55f, 2.0f))
                for (int i = 0; i < 26; i++)
                {
                    float at = 0.55f + 0.5f * Rnd(seed, i, 710), u = U(t, at, at + 0.85f), d = 12 + 280 * (i + Rnd(seed, i, 711)) / 26;
                    if (u <= 0 || u >= 1) continue;
                    float side = (Rnd(seed, i, 712) - 0.5f) * 16 * Out(u);
                    Put(o, i % 3 == 0 ? FxShape.Glint : FxShape.Dot, ArcherGold, i % 3 == 0 ? 5 : 2, i % 3 == 0 ? 0 : 3, hx + dx * d - dy * side + 6 * u, hy + dy * d + dx * side - 14 * u * u, (float)Math.Sin(u * Math.PI));
                }
            // The last beat: the way it went rings once more, cloud after cloud.
            for (int k = 0; k < 3; k++)
            {
                float d = ArcherGate(k), at = 1.16f + 0.07f * k;
                if (In(t, at, at + 0.24f)) Put(o, FxShape.Glint, k == 1 ? ArcherWind : ArcherGold, t < at + 0.06f ? 25 : t < at + 0.14f ? 17 : 9, 2, hx + dx * d, hy + dy * d, 1 - U(t, at + 0.12f, at + 0.24f));
                Ring(o, k == 1 ? ArcherWind : ArcherGold, t, at, 26, 2, 0.14f, 0.36f, hx + dx * d, hy + dy * d);
            }
            if (In(t, 1.16f, 1.44f)) ArcherRay(o, ArcherGold, hx + dx * 20, hy + dy * 20, face, 160, t < 1.24f ? 4 : 2, 1 - 0.7f * U(t, 1.22f, 1.44f), (int)(t * 20), 1.2f * U(t, 1.26f, 1.44f));
            // And what the sky gives back.
            for (int k = 0; k < 4; k++)
            {
                float d = 10 + 78 * k;
                ArcherQuills(o, 4, t, 0.8f + 0.12f * k, 1.7f, hx + dx * d, hy + dy * d + 34, 34, 52, seed + 11 * k, 12);
                ArcherLeaves(o, 5, t, 0.3f + 0.12f * k, 1.4f, hx + dx * d, hy + dy * d, 20, 54, face, seed + 7 * k, ArcherLeaf, 5);
            }
            if (In(t, 0, 0.6f)) FxLayers.Light(o, ArcherGold, 90, 0.95f * U(t, 0, loose) * (1 - U(t, 0.2f, 0.6f)), hx, hy, t < 0.18f ? 3 : 1);
            return end;
        }

        static float ArcherShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), speed = c.Span > 0 ? c.Length / c.Span : 320;
            int seed = c.Seed;
            // How far it has come: a tail is never longer than the way.
            float come = Math.Max(10, speed * t);
            switch (skill)
            {
                case "volley":
                    Put(o, FxShape.Streak, ArcherGold, (int)Math.Min(20, come), 1, -dx * (6 + Math.Min(20, come) / 2), -dy * (6 + Math.Min(20, come) / 2), 0.75f, face);
                    Put(o, FxShape.Arrow, ArcherGold, 10, 0, 0, 0, 1, face);
                    ArcherShed(o, 1, t, speed, 0.3f, 0.16f, face, dx, dy, seed);
                    return 0;
                case "power_shot":
                {
                    int tail = (int)Math.Min(44, come);
                    Put(o, FxShape.Streak, ArcherGold, tail, 3, -dx * (6 + tail / 2), -dy * (6 + tail / 2), 0.9f, face);
                    Put(o, FxShape.Spear, ArcherGold, 20, 1, -dx * 10, -dy * 10, 0.8f, face);
                    Put(o, FxShape.Arrow, ArcherGold, 14, 0, 0, 0, 1, face);
                    Put(o, FxShape.Glint, ArcherGold, 7, (int)(t * 24) & 1, dx * 6, dy * 6);
                    for (int k = 0; k < 2; k++) ArcherCloud(o, t, (40 + 56 * k) / speed, 0.34f, dx * (40 + 56 * k - speed * t), dy * (40 + 56 * k - speed * t), face, 11, 6, seed + k);
                    ArcherShed(o, 3, t, speed, 0.34f, 0.1f, face, dx, dy, seed);
                    FxLayers.Light(o, ArcherGold, 14, 0.5f);
                    return 0;
                }
                case "explosive_arrow":
                {
                    int tail = (int)Math.Min(30, come);
                    Put(o, FxShape.Streak, FxRamp.Fire, tail, 3, -dx * (6 + tail / 2), -dy * (6 + tail / 2), 0.9f, face);
                    Put(o, FxShape.Arrow, ArcherGold, 13, 0, -dx * 3, -dy * 3, 1, face);
                    Put(o, FxShape.Fireball, FxRamp.Fire, 8, (int)(t * 18) % 3, dx * 5, dy * 5, 1, face);
                    for (int i = 0; i < 5; i++)
                    {
                        // Smoke and sparks stay where they were shed.
                        float phase = Frac(t * 3.2f + i / 5f), back = Math.Min(come, phase / 3.2f * speed);
                        Put(o, FxShape.Smoke, FxRamp.Smoke, 5 + (int)(5 * phase), Math.Min(3, (int)(phase * 4)), -dx * back, -dy * back + 5 * phase, 0.55f * (1 - phase));
                        if (i < 4) Put(o, FxShape.Dot, FxRamp.Fire, 2, 3, -dx * back * 0.8f - dy * (i - 1.5f) * 5 * phase, -dy * back * 0.8f + dx * (i - 1.5f) * 5 * phase - 4 * phase, 1 - phase);
                    }
                    FxLayers.Light(o, FxRamp.Fire, 20, 0.7f, dx * 5, dy * 5, 2);
                    return 0;
                }
                case "piercing_arrow":
                {
                    float line = Math.Min(96, come);
                    ArcherRay(o, ArcherGold, -dx * (line + 4), -dy * (line + 4), face, line, 4, 0.85f, (int)(t * 20), 0.35f);
                    Put(o, FxShape.Spear, ArcherGold, 26, 0, -dx * 5, -dy * 5, 1, face);
                    Put(o, FxShape.Glint, ArcherGold, 11, (int)(t * 24) & 1, dx * 8, dy * 8);
                    ArcherArc(o, ArcherWind, Frac(t * 7) * 0.14f, 0, 0.14f, 10, 100, -dx * 4, -dy * 4, face, seed % 2 == 0, 0.9f);
                    for (int k = 0; k < 4; k++) ArcherCloud(o, t, (56 + 56 * k) / speed, 0.36f, dx * (56 + 56 * k - speed * t), dy * (56 + 56 * k - speed * t), face, 15, 8, seed + k);
                    ArcherShed(o, 7, t, speed, 0.42f, 0.06f, face, dx, dy, seed);
                    FxLayers.Light(o, ArcherGold, 24, 0.7f, 0, 0, 2);
                    return 0;
                }
                case "sky_piercer":
                {
                    // The whole line back to where it was loosed, a core and its glow, standing in the world.
                    float line = Math.Min(come, 320);
                    ArcherRay(o, ArcherWind, -dx * line, -dy * line, face, line, t < 0.3f ? 14 : t < 0.5f ? 10 : 6, 0.6f - 0.3f * U(t, 0.3f, 0.66f), (int)(t * 16));
                    ArcherRay(o, ArcherGold, -dx * line, -dy * line, face, line, t < 0.3f ? 8 : t < 0.5f ? 5 : 3, 1 - 0.4f * U(t, 0.4f, 0.66f), (int)(t * 20));
                    for (int k = 0; k < 3; k++)
                    {
                        float d = ArcherGate(k), x = dx * (d - speed * t), y = dy * (d - speed * t);
                        if (In(t, d / speed, d / speed + 0.1f)) Put(o, FxShape.Glint, ArcherGold, 17, 2, x, y);
                    }
                    for (int k = 0; k < 3; k++) ArcherArc(o, k == 1 ? ArcherGold : ArcherWind, Frac(t * 6 + k / 3f) * 0.16f, 0, 0.16f, 14 + 8 * k, 110, -dx * (6 + 9 * k), -dy * (6 + 9 * k), face, k == 1, 0.9f);
                    Put(o, FxShape.Streak, ArcherGold, 56, 3, -dx * 34, -dy * 34, 1, face);
                    Put(o, FxShape.Spear, ArcherGold, 44, 0, -dx * 8, -dy * 8, 1, face);
                    Put(o, FxShape.Glint, ArcherGold, (int)(t * 24) % 2 == 0 ? 25 : 17, 2, dx * 13, dy * 13);
                    ArcherShed(o, 7, t, speed, 0.4f, 0.055f, face, dx, dy, seed);
                    FxLayers.Light(o, ArcherGold, 54, 0.95f, 0, 0, 2);
                    return 0;
                }
            }
            return -1;
        }

        // Leaves torn up by a passing arrow: each is left in the world where it was shed and blown aside.
        static void ArcherShed(List<FxStamp> o, int count, float t, float speed, float life, float every, float face, float dx, float dy, int seed)
        {
            int last = (int)(t / every);
            for (int k = Math.Max(0, last - count); k <= last; k++)
            {
                float age = t - k * every, u = age / life;
                if (age < 0 || u >= 1) continue;
                float side = ((k & 1) * 2 - 1) * (3 + 15 * Out(u) * (0.5f + 0.5f * Rnd(seed, k, 680))), back = speed * age * 0.86f;
                Put(o, FxShape.Petal, ArcherLeaf, 4, ((int)(t * 12) + k) & 3, -dx * back - dy * side, -dy * back + dx * side - 4 * u, 1 - u * u, k * 70 + 200 * u);
            }
        }

        static float ArcherHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), lean = dx < 0 ? -112 : -68;
            int seed = c.Seed;
            switch (skill)
            {
                case "volley":
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, ArcherGold, t < 0.05f ? 9 : 5, 2, 0, 0, 1 - U(t, 0.05f, 0.1f));
                    ArcherStuck(o, t, 0, 0.46f, dx * 2, dy * 2, face, 10, seed);
                    Fly(o, FxShape.Streak, ArcherGold, 5, 1, 4, t, 0, 0.2f, 3, 15, seed, aimed: true, cone: 110, toward: face + 180);
                    ArcherLeaves(o, 2, t, 0.02f, 0.44f, 0, 0, 3, 16, face, seed);
                    return 0.48f;
                case "hunters_mark":
                {
                    // Round, gold and closing: the sight comes down on the prey and four barbs shut on it.
                    const float shut = 0.16f;
                    if (In(t, 0, 0.72f))
                    {
                        float u = Out(U(t, 0, shut)), hold = 1 - U(t, 0.5f, 0.72f);
                        Put(o, FxShape.Reticle, ArcherGold, SkillFxArt.Even(46 - 24 * u), 0, 0, 0, hold, 90 * u);
                        for (int i = 0; i < 4; i++)
                        {
                            float a = 45 + i * 90 + 90 * (1 - u), far = 30 - 17 * u + (t > shut ? 2 * (float)(Math.Sin((t - shut) * 60) * Math.Exp(-(t - shut) * 14)) : 0);
                            Put(o, FxShape.Shard, ArcherGold, 7, 0, Cos(a) * far, Sin(a) * far, hold, a + 180);
                        }
                    }
                    Ring(o, ArcherWind, t, shut, 19, 1, 0.1f, 0.28f);
                    if (In(t, shut, shut + 0.14f)) Put(o, FxShape.Glint, ArcherGold, 13, 2, 0, 0, 1 - U(t, shut + 0.06f, shut + 0.14f));
                    ArcherQuills(o, 2, t, shut, 0.66f, 0, 14, 6, 18, seed);
                    ArcherLeaves(o, 4, t, shut, 0.6f, 0, 0, 8, 20, face, seed);
                    return 0.84f;
                }
                case "power_shot":
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, ArcherGold, t < 0.06f ? 17 : 11, 2, 0, 0, 1 - U(t, 0.06f, 0.12f));
                    FxLayers.Shock(o, ArcherGold, t, 0, 18, 0, 0, 0.26f);
                    FxLayers.Embers(o, ArcherGold, 9, t, 0, 34, seed, 0, 0, 70, face, 0.36f);
                    Fly(o, FxShape.Streak, ArcherWind, 9, 2, 5, t, 0, 0.24f, 5, 30, seed, aimed: true, cone: 60, toward: face);
                    ArcherStuck(o, t, 0, 0.66f, dx * 3, dy * 3, face, 14, seed);
                    ArcherLeaves(o, 5, t, 0.02f, 0.68f, 0, 0, 6, 28, face, seed);
                    if (In(t, 0, 0.2f)) FxLayers.Light(o, ArcherGold, 24, 0.7f * (1 - U(t, 0, 0.2f)), 0, 0, 2);
                    return 0.72f;
                case "trap":
                {
                    // Two rows of teeth thrown up out of the leaves and shut from either side.
                    const float shut = 0.07f;
                    if (In(t, 0, 0.86f))
                    {
                        float u = Out(U(t, 0, shut)), hold = 1 - U(t, 0.68f, 0.86f), shake = t > shut ? (float)(Math.Sin((t - shut) * 70) * Math.Exp(-(t - shut) * 10)) : 0;
                        for (int side = -1; side <= 1; side += 2)
                            for (int i = 0; i < 4; i++)
                            {
                                float x = side * (15 - 9 * u + 1.5f * shake), y = -3 + i * 3.4f + 3 * u;
                                Put(o, FxShape.Shard, FxRamp.Steel, 9 - (i == 0 || i == 3 ? 2 : 0), 0, x, y, hold, side > 0 ? 180 - 40 * (1 - u) : 40 * (1 - u));
                            }
                        Put(o, FxShape.Edge, FxRamp.Steel, 24, 2, 0, 0, hold, 0, true);
                    }
                    if (In(t, shut, shut + 0.14f)) Put(o, FxShape.Glint, FxRamp.Steel, 15, 2, 0, 6, 1 - U(t, shut + 0.06f, shut + 0.14f));
                    Ring(o, ArcherGold, t, 0.03f, Math.Max(20, R), 2, 0.12f, 0.4f, 0, 0, true);
                    Puffs(o, FxRamp.Dust, 5, t, 0.02f, 0.5f, 4, 20, seed, 5, 0.45f, rise: 4);
                    Fly(o, FxShape.Petal, ArcherLeaf, 5, 1, 10, t, 0.02f, 0.62f, 3, 27, seed, hop: 24, cy: 2, aimed: true);
                    ArcherLeaves(o, 6, t, 0.3f, 0.75f, 0, 10, 16, 16, face, seed);
                    if (In(t, shut, 0.26f)) FxLayers.Light(o, FxRamp.Steel, 22, 0.6f * (1 - U(t, shut, 0.26f)), 0, 5);
                    return 1.06f;
                }
                case "explosive_arrow":
                {
                    float r = Math.Max(R, 24);
                    FxLayers.Blast(o, t, r, FxRamp.Fire, seed, 12, 5, true, 1.15f);
                    // What was the arrow goes eight ways, burning.
                    if (In(t, 0.03f, 0.42f))
                        for (int i = 0; i < 8; i++)
                        {
                            float u = U(t, 0.03f, 0.3f + 0.12f * Rnd(seed, i, 690)), a = i * 45 + 20 * Rnd(seed, i, 691), far = r * (0.3f + 1.0f * Out(u));
                            if (u >= 1) continue;
                            Put(o, FxShape.Arrow, i % 2 == 0 ? ArcherGold : FxRamp.Fire, 9, 0, Cos(a) * far, Body + Sin(a) * far, 1 - u * u, a);
                            Put(o, FxShape.Streak, FxRamp.Fire, 14, 1, Cos(a) * (far - 11), Body + Sin(a) * (far - 11), 0.8f * (1 - u), a);
                        }
                    ArcherLeaves(o, 9, t, 0.1f, 1.05f, 0, Body + 4, r * 0.7f, 26, 90, seed, FxRamp.Fire);
                    return 1.2f;
                }
                case "piercing_arrow":
                    // The end of its flight: it comes apart into the wind that carried it.
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, ArcherGold, t < 0.07f ? 17 : 11, 2, 0, 0, 1 - U(t, 0.07f, 0.14f));
                    if (In(t, 0, 0.36f)) ArcherRay(o, ArcherGold, -dx * 96, -dy * 96, face, 96, t < 0.1f ? 4 : 2, 1 - U(t, 0.05f, 0.36f), (int)(t * 20), 1.1f * U(t, 0, 0.36f));
                    ArcherCloud(o, t, 0, 0.6f, 0, 0, face, 20, 10, seed);
                    Fly(o, FxShape.Streak, ArcherGold, 11, 2, 6, t, 0, 0.32f, 6, 46, seed, aimed: true, cone: 80, toward: face);
                    ArcherLeaves(o, 7, t, 0.03f, 0.95f, 0, 0, 10, 48, face, seed);
                    ArcherQuills(o, 4, t, 0.05f, 0.98f, 0, 12, 14, 26, seed, 9);
                    if (In(t, 0, 0.24f)) FxLayers.Light(o, ArcherGold, 30, 0.7f * (1 - U(t, 0, 0.24f)), 0, 0, 2);
                    return 1.04f;
                case "hunting_hawk":
                {
                    // Down out of the sun, three claws, and up again. It comes every 0.7 s, so it is short and light.
                    const float strike = 0.08f;
                    float side = (seed & 1) == 0 ? 1 : -1;
                    if (In(t, 0, 0.5f))
                    {
                        bool before = t < strike;
                        float u = before ? t / strike : U(t, strike, 0.5f), x = before ? -side * 34 * (1 - u) : side * 52 * u, y = before ? 8 + 38 * (1 - u) : 8 + 46 * u * u, way = before ? -48 : 20 + 38 * u;
                        if (side < 0) way = 180 - way;
                        float seen = before ? 1 : 1 - U(u, 0.7f, 1);
                        Put(o, FxShape.Streak, ArcherWind, 20, 2, x - Cos(way) * 18, y - Sin(way) * 18, 0.8f * seen, way);
                        Put(o, FxShape.Bird, FxRamp.Sand, 24, before ? 2 : (int)(t * 16) % 3, x, y, seen, way);
                    }
                    if (In(t, strike, strike + 0.24f))
                        for (int i = 0; i < 3; i++)
                        {
                            float u = U(t, strike + 0.015f * i, strike + 0.24f), a = side > 0 ? -58 : -122;
                            Put(o, FxShape.Streak, ArcherGold, 20 - 4 * Math.Abs(i - 1), 2, (i - 1) * 6 + Cos(a) * (5 * Out(u) - 2), 6 + Sin(a) * (5 * Out(u) - 2), 1 - u * u, a);
                        }
                    if (In(t, strike, strike + 0.1f)) Put(o, FxShape.Glint, ArcherGold, 11, 2, 0, 6, 1 - U(t, strike + 0.04f, strike + 0.1f));
                    ArcherQuills(o, 4, t, strike, 0.6f, 0, 14, 10, 18, seed);
                    return 0.7f;
                }
                case "arrow_rain":
                {
                    // Every half second; each beat's arrows still stand when the next beat's come.
                    float r = Math.Max(R, 24);
                    if (In(t, 0, 0.9f)) Put(o, FxShape.Broken, ArcherGold, SkillFxArt.Even(2 * r), SkillFxArt.BrokenFrame(1, 4, (int)(t * 8) & 3), 0, 0, 0.55f * Math.Min(1, t * 20 + 0.4f) * (1 - U(t, 0.5f, 0.9f)), 0, true);
                    for (int i = 0; i < 11; i++)
                    {
                        float turn = i * 137.5f + 360 * Rnd(seed, 0, 692), far = r * 0.92f * (float)Math.Sqrt((i + 0.5f) / 11), at = 0.05f + 0.42f * ((i * 7 % 11) / 11f);
                        ArcherDrop(o, t, at, 0.5f, Cos(turn) * far, Sin(turn) * far * 0.9f, lean + (Rnd(seed, i, 693) - 0.5f) * 8, 13, seed + i);
                    }
                    ArcherGusts(o, 5, t, 0, 0.5f, -Cos(lean) * r, r * 1.6f, lean, r * 1.9f, r * 0.9f, seed, size: 30);
                    ArcherLeaves(o, 8, t, 0.05f, 0.9f, 0, 6, r * 0.8f, 24, dx < 0 ? 180 : 0, seed);
                    ArcherQuills(o, 3, t, 0.1f, 0.86f, 0, 18, r * 0.7f, 24, seed, 9);
                    return 0.98f;
                }
                case "arrow_storm":
                {
                    // Every half second for four: a sheet of arrows driven on the wind, the ground bristling, and the
                    // storm's rim turning round it all.
                    float r = Math.Max(R, 48);
                    Darken(o, FxRamp.Night, t, 0, 0.12f, 0.45f, 0.4f, r * 1.2f, 0.42f);
                    for (int k = 0; k < 6; k++)
                    {
                        float turn = k * 60 + t * 220 + (seed % 60);
                        if (In(t, 0, 0.66f)) Put(o, FxShape.Arc, k % 2 == 0 ? ArcherWind : ArcherGold, SkillFxArt.Step4(r * (k % 2 == 0 ? 1 : 0.84f)), SkillFxArt.ArcFrame(64, 2, false), 0, 0, 0.8f * U(t, -0.03f, 0.08f) * (1 - U(t, 0.42f, 0.66f)), turn, true);
                    }
                    for (int i = 0; i < 24; i++)
                    {
                        float turn = i * 137.5f + 360 * Rnd(seed, 0, 694), far = r * 0.94f * (float)Math.Sqrt((i + 0.5f) / 24), at = 0.03f + 0.46f * ((i * 11 % 24) / 24f);
                        ArcherDrop(o, t, at, 0.42f + 0.16f * Rnd(seed, i, 695), Cos(turn) * far, Sin(turn) * far * 0.92f, lean + (Rnd(seed, i, 696) - 0.5f) * 8, 15, seed + i, 170);
                    }
                    ArcherGusts(o, 9, t, 0, 0.55f, -Cos(lean) * r, r * 1.5f, lean, r * 2, r, seed, size: 44);
                    if (In(t, 0, 0.95f))
                        for (int i = 0; i < 16; i++)
                        {
                            float turn = i * 22.5f + 200 * t + 20 * Rnd(seed, i, 697), far = r * (0.62f + 0.42f * Rnd(seed, i, 698));
                            float seen = U(t, -0.02f, 0.12f) * (1 - U(t, 0.6f, 0.95f)), x = Cos(turn) * far, y = 8 + Sin(turn) * far * 0.85f + 10 * t;
                            if (i % 5 == 0) Put(o, FxShape.Quill, FxRamp.Plain, 11, 1, x, y, seen, turn + 90);
                            else Put(o, FxShape.Petal, ArcherLeaf, i % 3 == 0 ? 4 : 5, ((int)(t * 12) + i) & 3, x, y, seen, turn + 90);
                        }
                    for (int i = 0; i < 2; i++) FxLayers.Shock(o, ArcherGold, t, 0.08f + 0.22f * i, 22, Cos(seed * 77 + i * 160) * r * 0.45f, Sin(seed * 77 + i * 160) * r * 0.4f, 0.3f, true);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, ArcherGold, r * 0.7f, 0.4f * (1 - U(t, 0.05f, 0.4f)));
                    return 1.08f;
                }
                case "sky_piercer":
                {
                    // Where the great arrow leaves the world: the last cloud, thrown wide, and the line come to pieces.
                    if (In(t, 0, 0.3f)) Put(o, FxShape.Glint, ArcherGold, t < 0.08f ? 31 : t < 0.18f ? 23 : 13, 2, 0, 0, 1 - U(t, 0.16f, 0.3f));
                    if (In(t, 0, 0.8f))
                    {
                        float u = U(t, 0, 0.8f);
                        ArcherRay(o, ArcherGold, -dx * 176, -dy * 176, face, 176, t < 0.08f ? 9 : u < 0.35f ? 5 : u < 0.6f ? 4 : 2, 1 - 0.6f * u, (int)(t * 20), 1.3f * U(u, 0.3f, 1));
                    }
                    ArcherCloud(o, t, 0, 1.0f, 0, 0, face, 48, 14, seed);
                    FxLayers.Shock(o, ArcherGold, t, 0, 44, 0, 0, 0.4f);
                    Ring(o, ArcherGold, t, 0.02f, 60, 3, 0.2f, 0.5f);
                    Fly(o, FxShape.Streak, ArcherGold, 18, 3, 9, t, 0, 0.4f, 10, 96, seed, aimed: true, cone: 110, toward: face);
                    FxLayers.Embers(o, ArcherGold, 6, t, 0.02f, 80, seed, 0, 0, 200, face, 0.7f);
                    ArcherLeaves(o, 9, t, 0.08f, 1.5f, 0, 0, 30, 78, face, seed, ArcherLeaf, 5);
                    ArcherQuills(o, 9, t, 0.5f, 1.8f, 0, 34, 56, 62, seed, 12);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, ArcherGold, 80, 0.9f * (1 - U(t, 0.05f, 0.5f)), 0, 0, t < 0.09f ? 3 : 1);
                    return 2.3f;
                }
            }
            return -1;
        }

        static float ArcherLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            switch (skill)
            {
                // The hawk's eye: a small gold ring open before the brow, a glint that comes and goes, a feather.
                case "eagle_eye":
                {
                    float breath = 0.5f + 0.5f * (float)Math.Sin(t * 3), ex = dx * 8, ey = Body + 11 + dy * 4;
                    Put(o, FxShape.Reticle, ArcherGold, breath > 0.5f ? 14 : 12, 0, ex, ey, 0.5f + 0.3f * breath);
                    float wink = Frac(t / 1.7f);
                    if (wink < 0.12f) Put(o, FxShape.Glint, ArcherGold, wink < 0.06f ? 9 : 5, wink < 0.06f ? 2 : 0, ex, ey);
                    for (int i = 0; i < 2; i++)
                    {
                        float u = Frac(t / 2.2f + i * 0.5f), rock = u * 9 + i * 2;
                        Put(o, FxShape.Quill, FxRamp.Plain, 7, 1, (i * 2 - 1) * 12 + (float)Math.Sin(rock) * 4, Body + 16 - 24 * u, 0.9f * (float)Math.Sin(u * Math.PI), 28 * (float)Math.Cos(rock));
                    }
                    return 0;
                }
                // The sniper: a faint line to where the shot will go, a sight at its end, a slow ring round planted feet.
                case "sniper_stance":
                {
                    float breath = 0.5f + 0.5f * (float)Math.Sin(t * 2);
                    for (int i = 0; i < 4; i++) Put(o, FxShape.Tether, ArcherGold, 12, (int)(t * 6) & 3, dx * (20 + 13 * i), Body + dy * (20 + 13 * i), 0.5f - 0.07f * i, face);
                    Put(o, FxShape.Reticle, ArcherGold, breath > 0.5f ? 18 : 16, 0, dx * 76, Body + dy * 76, 0.75f);
                    Put(o, FxShape.Broken, ArcherWind, 30, SkillFxArt.BrokenFrame(1, 4, (int)(t * 3) & 7), 0, 0, 0.45f + 0.2f * breath, 0, true);
                    for (int i = 0; i < 3; i++)
                    {
                        // Leaves hanging about the still ranger.
                        float turn = i * 120 + t * 22;
                        Put(o, FxShape.Petal, ArcherLeaf, 4, ((int)(t * 3) + i) & 3, Cos(turn) * 20, 5 + Sin(turn) * 11 + 2 * (float)Math.Sin(t * 2 + i), 0.8f, turn, Sin(turn) > 0);
                    }
                    return 0;
                }
            }
            return -1;
        }
    }
}
