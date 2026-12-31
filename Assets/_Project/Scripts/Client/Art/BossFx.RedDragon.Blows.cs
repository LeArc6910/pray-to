using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What each of the red dragon's blows is made of. They used to end in the same round balls of fire set out in rows, and
    // could not be told apart: its weight now breaks the floor and heaves stone up, its tail is an edge and scales, its
    // starlight lightning, its figure lines between stars, its stones holes in the floor, its heart a core that beats.
    static partial class BossEffects
    {
        static bool BlowsDragon(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.DragonRift: life = DragonRift(c, t, o); return true;
                case BossFx.DragonUpheaval: life = DragonUpheaval(c, t, o); return true;
                case BossFx.DragonSweep: life = DragonSweep(c, t, o); return true;
                case BossFx.DragonSpike: life = DragonSpike(c, t, o); return true;
                case BossFx.DragonBolt: life = DragonBolt(c, t, o); return true;
                case BossFx.DragonLinks: life = DragonLinks(c, t, o); return true;
                case BossFx.DragonGather: DragonGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonCrater: life = DragonCrater(c, t, o); return true;
                case BossFx.DragonThrob: DragonThrob(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonBlaze: life = DragonBlaze(c, t, o); return true;
                case BossFx.DragonHoop: life = DragonHoop(c, t, o); return true;
                case BossFx.DragonGash: life = DragonGash(c, t, o); return true;
                case BossFx.DragonStarburst: life = DragonStarburst(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // What burns down: white, gold, its own red, then only a glow.
        static FxRamp DragonCools(float age, float white, float gold, float fire) => age < white ? FxRamp.Holy : age < gold ? FxRamp.Gold : age < fire ? FxRamp.Fire : FxRamp.Danger;

        // A tongue of its fire from a place, so long, along a way.
        static void DragonJet(List<FxStamp> o, float x, float y, float length, float way, int kind, int burnt, float alpha = 1, bool hearts = false)
        {
            int long_ = Math.Clamp(24 * (int)Math.Round(length / 24), 24, 216);
            Put(o, FxShape.Jet, hearts ? FxRamp.Danger : FxRamp.Fire, long_, RedDragonArt.JetFrame(kind, burnt), x + Cos(way) * long_ / 2, y + Sin(way) * long_ / 2, alpha, way);
        }

        // ---- its weight: 덮쳐 내리기 ----

        // The floor broken open along a lane from the middle out: one crack all the way, and slabs of it heaved up on both
        // sides as it goes by, no two as high or lying the same way. Size how long, Width how broad, along Dir.
        static float DragonRift(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.8f, runs = 0.32f;
            int n = Math.Clamp((int)(c.Size / 28), 4, 10);
            float step = c.Size / n, lasts = U(life - t, 0, 0.5f), last = 0;
            for (int i = 0; i < n; i++)
            {
                float age = t - runs * i / n;
                if (age < 0) break;
                float next = (i % 2 == 0 ? 1 : -1) * c.Width * (0.06f + 0.12f * Rnd(c.Seed, i, 1001)), a = i * step, b = a + step;
                float x0 = Cos(c.Dir) * a - Sin(c.Dir) * last, y0 = Sin(c.Dir) * a + Cos(c.Dir) * last, x1 = Cos(c.Dir) * b - Sin(c.Dir) * next, y1 = Sin(c.Dir) * b + Cos(c.Dir) * next;
                last = next;
                float way = AngleB(y1 - y0, x1 - x0);
                Put(o, FxShape.Crack, age < 0.3f ? FxRamp.Gold : FxRamp.Fire, SkillFxArt.Step4(step * 1.35f), SkillFxArt.SplitFrame(c.Seed + i, age < 0.45f ? 0 : age < 1.3f ? 1 : 2), (x0 + x1) / 2, (y0 + y1) / 2, lasts, way, true);
                if (age < 0.9f) LineB(o, DragonCools(age, 0.1f, 0.3f, 0.6f), x0, y0, x1, y1, age < 0.3f ? 3 : 1, Math.Min(1, 3 * (0.9f - age)), true);
                foreach (int side in Sides)
                {
                    int one = 2 * i + (side + 1) / 2;
                    float rises = age - 0.03f, up = rises / 0.42f, big = c.Width * (0.24f + 0.3f * Rnd(c.Seed, one, 1002));
                    if (rises < 0) continue;
                    float off = side * c.Width * (0.24f + 0.2f * Rnd(c.Seed, one, 1003)), along = a + step * (0.2f + 0.6f * Rnd(c.Seed, one, 1004));
                    float lift = up < 1 ? 4 * (8 + 26 * Rnd(c.Seed, one, 1005)) * up * (1 - up) : 0, lies = 50 * (Rnd(c.Seed, one, 1006) - 0.5f);
                    Put(o, FxShape.Boulder, FxRamp.Dust, Even(Math.Clamp(big, 9, 30)), c.Seed + one & 3 | (age < 1 ? 0 : 4), Cos(c.Dir) * along - Sin(c.Dir) * off, Sin(c.Dir) * along + Cos(c.Dir) * off + lift, lasts, lies + (up < 1 ? side * 80 * (1 - up) : 0), up >= 1);
                }
            }
            return life;
        }

        // It comes down on the floor: lava cracks out along the ways that will go next, stone thrown up in a ring and lying
        // where it falls, and its dust driven outwards, so that the middle is clear first. Size its reach, Dir the first of
        // the ways, Count how many.
        static float DragonUpheaval(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.8f;
            float R = c.Size, lasts = U(life - t, 0, 0.5f);
            int ways = Math.Clamp(c.Count, 4, 8);
            FxLayers.Light(o, FxRamp.Fire, Math.Min(190, R * 1.2f), 0.8f * (1 - U(t, 0.05f, 0.4f)), 0, 0, t < 0.06f ? 3 : 1);
            FxLayers.Shock(o, FxRamp.Dust, t, 0, R * 1.15f, 0, 0, 0.34f, true);
            for (int i = 0; i < ways; i++)
            {
                float way = c.Dir + 360f * i / ways, open = Out(U(t, 0, 0.14f)), bend = 14 * (Rnd(c.Seed, i, 1011) - 0.5f);
                float ax = 0, ay = 0;
                for (int k = 0; k < 2; k++)
                {
                    float own = way + (k == 0 ? bend : -bend), long_ = R * (k == 0 ? 0.5f : 0.48f) * open, bx = ax + Cos(own) * long_, by = ay + Sin(own) * long_;
                    Put(o, FxShape.Crack, t < 0.4f ? FxRamp.Gold : FxRamp.Fire, SkillFxArt.Step4(long_ * 1.2f), SkillFxArt.SplitFrame(c.Seed + i + k, t < 1.1f ? 0 : t < 1.9f ? 1 : 2), (ax + bx) / 2, (ay + by) / 2, lasts, own, true);
                    if (t < 1.4f) LineB(o, DragonCools(t, 0.08f, 0.5f, 1), ax, ay, bx, by, t < 0.4f ? 3 : 2, U(1.4f - t, 0, 0.4f), true);
                    (ax, ay) = (bx, by);
                }
            }
            int stones = c.Big ? 16 : 12;
            for (int i = 0; i < stones; i++)
            {
                float u = t / (0.4f + 0.2f * Rnd(c.Seed, i, 1012)), way = c.Dir + 360f * (i + 0.5f) / stones + 12 * Rnd(c.Seed, i, 1013), far = R * (0.35f + (0.42f + 0.25f * Rnd(c.Seed, i, 1014)) * Math.Min(1, u));
                float lift = u < 1 ? 4 * (14 + 26 * Rnd(c.Seed, i, 1015)) * u * (1 - u) : 0;
                Put(o, FxShape.Boulder, FxRamp.Dust, Even(10 + 16 * Rnd(c.Seed, i, 1016)), i & 3 | (t < 1.2f ? 0 : 4), Cos(way) * far, Sin(way) * far * 0.92f + lift, lasts, 40 * i + 260 * Math.Min(1, u), u >= 1);
            }
            for (int i = 0; i < 14; i++)
            {
                float u = (t - 0.02f) / (0.45f + 0.2f * Rnd(c.Seed, i, 1017)), way = 360f * i / 14 + 10 * Rnd(c.Seed, i, 1018), far = R * (0.5f + 0.75f * Out(Math.Clamp(u, 0, 1)));
                if (u > 0 && u < 1) Put(o, FxShape.Smoke, FxRamp.Dust, Even(14 + 14 * u), Math.Min(3, (int)(u * 4)), Cos(way) * far, Sin(way) * far + 6 * u, 0.7f * (1 - u));
            }
            return life;
        }

        // ---- its tail: 꼬리 쓸기 ----

        // Its tail over the floor: the whole edge of what it reaches lit at once (it strikes at once), and inside it the
        // tail's own curve, as far out as its tip is, going round from one end to the other, scales left along it from broad to fine and grit thrown on
        // ahead. Size its reach, Width how many degrees, Dir the middle of them. Count above 0: round the other way.
        static float DragonSweep(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.7f, runs = 0.26f;
            float R = c.Size, half = c.Width / 2;
            int turns = c.Count > 0 ? -1 : 1, n = Math.Clamp((int)(c.Width / 20), 4, 9);
            float edge = 1 - U(t, 0.2f, 0.36f);
            if (edge > 0)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = c.Dir - half + c.Width * i / n, b = a + c.Width / n;
                    LineB(o, FxRamp.Holy, Cos(a) * R, Sin(a) * R, Cos(b) * R, Sin(b) * R, 2, edge);
                }
                if (c.Width < 350)
                    foreach (int side in Sides)
                    {
                        float a = c.Dir + side * half;
                        for (int k = 0; k < 2; k++) LineB(o, FxRamp.Gold, Cos(a) * R * k / 2, Sin(a) * R * k / 2, Cos(a) * R * (k + 1) / 2, Sin(a) * R * (k + 1) / 2, 2, edge);
                    }
            }
            for (int i = 0; i < n; i++)
            {
                float share = (i + 0.5f) / n, age = t - runs * share, a = c.Dir + turns * (-half + c.Width * i / n), b = c.Dir + turns * (-half + c.Width * (i + 1) / n);
                if (age < 0) break;
                // Three curves that meet at the end it finishes on: a crescent, thick where it is now.
                if (age < 0.34f)
                    for (int k = 0; k < 3; k++)
                    {
                        float r0 = R * (0.74f - k * 0.1f * (1 - share)), r1 = R * (0.74f - k * 0.1f * (1 - share - 1f / n));
                        LineB(o, DragonCools(age + 0.05f * k, 0.08f, 0.2f, 0.4f), Cos(a) * r0, Sin(a) * r0, Cos(b) * r1, Sin(b) * r1, age < 0.1f ? 3 : 2, 1 - age / 0.34f);
                    }
                // A scale off it, lying the way it went.
                float mid = (a + b) / 2, near = R * (0.55f + 0.06f * (i % 2)), old = age / (life - runs);
                if (old < 1)
                {
                    Put(o, FxShape.Shard, DragonCools(age, 0.05f, 0.35f, 0.9f), Even(26 - 16 * share), 2, Cos(mid) * near, Sin(mid) * near, Math.Min(1, 2.2f * (1 - old)), mid + 90 * turns);
                    if (i % 2 == 0) Put(o, FxShape.Shard, DragonCools(age, 0.03f, 0.3f, 0.8f), Even(16 - 8 * share), 2, Cos(mid + 5) * near * 0.84f, Sin(mid + 5) * near * 0.84f, Math.Min(1, 1.9f * (1 - old)), mid + 90 * turns);
                }
                // Grit on ahead of it, and a short line of light after each.
                float u = age / 0.42f;
                if (u >= 1) continue;
                float tx = Cos(mid + 90 * turns), ty = Sin(mid + 90 * turns), fly = 8 + 46 * Out(u), gx = Cos(mid) * R * 0.68f + tx * fly, gy = Sin(mid) * R * 0.68f + ty * fly;
                Put(o, FxShape.Boulder, FxRamp.Dust, Even(6 + 6 * Rnd(c.Seed, i, 1021)), i & 3 | 4, gx, gy + 40 * u * (1 - u), Math.Min(1, 3 * (1 - u)), 300 * u);
                Put(o, FxShape.Streak, FxRamp.Gold, Even(24 * (1 - u)), 1, gx - tx * 14, gy - ty * 14, 1 - u, mid + 90 * turns);
            }
            return life;
        }

        // A spine off its back thrown flat: a white line the whole of the way, thinning to a red thread, with the lane's
        // sides kept a moment; the spine stands where it stopped. Size how far, Width how broad, along Dir.
        static float DragonSpike(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f;
            float head = c.Size * Out(U(t, 0, 0.1f)), cx = Cos(c.Dir), cy = Sin(c.Dir);
            float sides = 1 - U(t, 0.16f, 0.36f), glow = 1 - U(t, 0.5f, 1.25f);
            for (int k = 0; k < 2; k++)
            {
                float a = head * k / 2, b = head * (k + 1) / 2;
                if (glow > 0) LineB(o, DragonCools(t, 0.16f, 0.32f, 0.6f), cx * a, cy * a, cx * b, cy * b, t < 0.2f ? 3 : t < 0.5f ? 2 : 1, glow);
                if (sides > 0)
                    foreach (int side in Sides)
                    {
                        float ox = -cy * side * c.Width / 2, oy = cx * side * c.Width / 2;
                        LineB(o, FxRamp.Gold, cx * a + ox, cy * a + oy, cx * b + ox, cy * b + oy, 1, sides);
                    }
            }
            float ends = U(life - t, 0, 0.3f), shakes = t < 0.3f ? 5 * Sin(t * 3000) * (1 - t / 0.3f) : 0;
            Put(o, FxShape.Shard, t < 0.15f ? FxRamp.Holy : t < 0.6f ? FxRamp.Gold : FxRamp.Blood, 30, 2, cx * (head - 12), cy * (head - 12), ends, c.Dir + shakes);
            float u = (t - 0.08f) / 0.36f;
            if (u > 0 && u < 1)
            {
                float ex = cx * c.Size, ey = cy * c.Size;
                Put(o, FxShape.Edge, FxRamp.Gold, Even(8 + 18 * Out(u)), u < 0.5f ? 2 : 1, ex, ey, 1 - u);
                if (u < 0.4f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(21 * (1 - u)), 1, ex, ey);
                for (int i = 0; i < 4; i++)
                {
                    float way = c.Dir + 70 * (Rnd(c.Seed, i, 1031) - 0.5f), far = 26 * Out(u);
                    Put(o, FxShape.Ember, FxRamp.Fire, 5, u < 0.5f ? 0 : 1, ex + Cos(way) * far, ey + Sin(way) * far, 1 - u, way);
                }
            }
            return life;
        }

        // ---- its starlight: 별빛 들이쉬기 ----

        // Starlight drawn in along a lane, from its far end to its breast in one unbroken bolt that goes on trembling, then a
        // line of it that thins away; a star at the far end for a moment. Size how long, Width how broad, along Dir (out).
        static float DragonBolt(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.6f, runs = 0.08f;
            int n = Math.Max(3, (int)Math.Round(c.Size / 52));
            float step = c.Size / n, cx = Cos(c.Dir), cy = Sin(c.Dir), sides = 1 - U(t, 0.2f, 0.4f);
            int shape = t < 0.36f ? (int)(t * 18) : 7;
            for (int i = 0; i < n; i++)
            {
                float a = c.Size - i * step, b = a - step, age = t - runs * i / n, mx = cx * (a + b) / 2, my = cy * (a + b) / 2;
                if (age < 0) break;
                if (age < 0.44f) Put(o, FxShape.Bolt, age < 0.3f ? FxRamp.Holy : FxRamp.Gold, Even(step) + 2, 24 + (shape + i * 3 + c.Seed & 7), mx, my, age < 0.3f ? 1 : 1 - (age - 0.3f) / 0.14f, c.Dir + 180);
                if (age > 0.24f) LineB(o, DragonCools(age, 0, 0.65f, 1.05f), cx * a, cy * a, cx * b, cy * b, age < 0.7f ? 2 : 1, U(life - t, 0, 0.8f));
                if (sides > 0 && i % 2 == 0)
                    foreach (int side in Sides)
                    {
                        float ox = -cy * side * c.Width / 2, oy = cx * side * c.Width / 2, far = Math.Max(0, b - step);
                        LineB(o, FxRamp.Gold, cx * a + ox, cy * a + oy, cx * far + ox, cy * far + oy, 1, 0.8f * sides);
                    }
            }
            float star = U(t, 0, 0.42f);
            if (star < 1) Put(o, FxShape.Glint, star < 0.5f ? FxRamp.Holy : FxRamp.Gold, Odd(33 * (1 - star) + 6), 1, cx * c.Size, cy * c.Size);
            for (int i = 0; i < 6; i++)
            {
                float u = (t - 0.05f - 0.04f * i) / (0.5f + 0.4f * Rnd(c.Seed, i, 1041)), along = c.Size * (0.12f + 0.8f * Rnd(c.Seed, i, 1042)), off = (i % 2 == 0 ? 1 : -1) * (4 + 14 * Out(Math.Clamp(u, 0, 1)));
                if (u > 0 && u < 1) Put(o, FxShape.Ember, FxRamp.Fire, 4, u < 0.5f ? 0 : 1, cx * along - cy * off, cy * along + cx * off + 8 * u, 1 - u, c.Dir + 90);
            }
            return life;
        }

        // A star opening on the floor with as many points as Count: its outline white, then gold, then a red line that stays a
        // while with the floor to be seen inside it. Size how far its points reach, Dir where the first of them goes.
        static float DragonStarburst(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? 2.2f : 1.5f;
            int points = Math.Clamp(c.Count, 4, 8);
            float open = Out(U(t, 0, 0.14f)), waist = points > 5 ? 0.42f : 0.24f, fade = U(life - t, 0, life * 0.6f);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(170, c.Size), 0.9f * (1 - U(t, 0.05f, 0.4f)), 0, 0, t < 0.08f ? 3 : 1);
            for (int i = 0; i < points; i++)
            {
                float a = c.Dir + 360f * i / points, tip = c.Size * open, ax = Cos(a) * tip, ay = Sin(a) * tip;
                foreach (int side in Sides)
                {
                    float b = a + side * 180f / points, r = tip * waist;
                    LineB(o, DragonCools(t, 0.14f, 0.45f, 0.9f), Cos(b) * r, Sin(b) * r, ax, ay, t < 0.2f ? 3 : t < 0.5f ? 2 : 1, fade);
                }
                float u = (t - 0.1f) / (0.45f + 0.2f * Rnd(c.Seed, i, 1051));
                if (u <= 0 || u >= 1) continue;
                Put(o, FxShape.Glint, u < 0.4f ? FxRamp.Holy : FxRamp.Gold, Odd(19 * (1 - u) + 4), 0, ax * (1 + 0.08f * u), ay * (1 + 0.08f * u), 1 - 0.5f * u);
                Put(o, FxShape.Streak, FxRamp.Gold, Even(30 * (1 - u)), 2, ax * (0.5f + 0.3f * u), ay * (0.5f + 0.3f * u), 1 - u, a);
            }
            if (t < 0.18f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(Math.Min(61, c.Size * 0.6f) * (1 - 3 * t)), 1, 0, 0);
            return life;
        }

        // ---- its figure of stars: 별빛 사슬 ----

        // One side of its figure pulled tight: a flash the length of it, then a fine gold line between two stars that stays,
        // a point of light going along it. Whatever smoke there is goes out from the stars. Size how long, along Dir.
        static float DragonLinks(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.8f;
            float cx = Cos(c.Dir), cy = Sin(c.Dir), lasts = U(life - t, 0, 0.7f), sides = 1 - U(t, 0.12f, 0.3f), ex = cx * c.Size, ey = cy * c.Size;
            LineB(o, DragonCools(t, 0.16f, 3, 3), 0, 0, ex, ey, t < 0.2f ? 3 : t < 0.5f ? 2 : 1, lasts * (t < 0.5f ? 1 : 0.8f));
            if (sides > 0)
                foreach (int side in Sides) LineB(o, FxRamp.Gold, -cy * side * c.Width / 2, cx * side * c.Width / 2, ex - cy * side * c.Width / 2, ey + cx * side * c.Width / 2, 1, sides);
            float goes = t / 0.7f;
            goes -= (int)goes;
            if (t > 0.2f) Put(o, FxShape.Glint, FxRamp.Holy, 7, 0, ex * goes, ey * goes, lasts);
            for (int e = 0; e < 2; e++)
            {
                float x = ex * e, y = ey * e, away = e == 0 ? -1 : 1;
                Put(o, FxShape.Glint, t < 0.2f ? FxRamp.Holy : FxRamp.Gold, Odd(17 + 22 * (1 - Out(U(t, 0, 0.35f))) + 2 * Sin(t * 420)), 1, x, y, lasts);
                for (int i = 0; i < 3; i++)
                {
                    float u = (t - 0.04f) / (0.5f + 0.1f * i), off = (i - 1) * 9, far = 10 + 20 * Out(Math.Clamp(u, 0, 1));
                    if (u > 0 && u < 1) Put(o, FxShape.Smoke, FxRamp.Smoke, Even(8 + 6 * u), Math.Min(3, (int)(u * 4)), x + cx * away * far - cy * off, y + cy * away * far + cx * off, 0.4f * (1 - u));
                }
            }
            for (int i = 0; i < 6; i++)
            {
                float u = t / (0.35f + 0.2f * Rnd(c.Seed, i, 1061)), along = c.Size * (i + 0.5f) / 6, side = i % 2 == 0 ? 1 : -1, far = 26 * Out(Math.Min(1, u));
                if (u < 1) Put(o, FxShape.Cut, u < 0.4f ? FxRamp.Gold : FxRamp.Fire, Even(12), u < 0.5f ? 2 : 6, cx * along - cy * side * far, cy * along + cx * side * far + 18 * u * (1 - u), 1 - u, c.Dir + 420 * u);
            }
            return life;
        }

        // The light of one of its stars running in to the middle along a fine line: where the figure's last blows come from.
        // A loop, from the star; Size how far the middle is, Dir which way, Progress how near the blow.
        static void DragonGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), cx = Cos(c.Dir), cy = Sin(c.Dir), run = c.Size * p * p;
            Put(o, FxShape.Glint, FxRamp.Gold, Odd(17 - 6 * p + 2 * Sin(t * 420)), 1, 0, 0, 1 - 0.5f * p);
            // What it has gone over, brighter towards the light itself.
            for (int k = 0; k < 2; k++) LineB(o, k == 0 ? FxRamp.Fire : FxRamp.Gold, cx * run * k / 2, cy * run * k / 2, cx * run * (k + 1) / 2, cy * run * (k + 1) / 2, 1, 0.55f + 0.35f * k);
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(9 + 6 * p), 0, cx * run, cy * run);
        }

        // ---- its star's stones: 운석 떨구기 ----

        // What a stone leaves: a black hole with its rim pushed up and lying there, and the pieces of it thrown on the way it
        // was going. The fire in it parts in other places each time. Count: which side it came from (DragonStone). Size its reach.
        static float DragonCrater(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.9f;
            float R = c.Size, lasts = U(life - t, 0, 0.6f), on = c.Count > 0 ? 0 : 180;
            FxLayers.Light(o, FxRamp.Fire, Math.Min(170, R * 1.2f), 0.9f * (1 - U(t, 0.04f, 0.4f)), 0, 0, t < 0.06f ? 3 : 1);
            FxLayers.Shock(o, FxRamp.Dust, t, 0, R * 1.05f, 0, 0, 0.32f, true);
            float hole = Math.Min(128, R * (c.Big ? 1.1f : 1.25f));
            for (int k = 0; k < (c.Big ? 3 : 2); k++)
                Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(hole * (1 - 0.3f * k)), 4 + (c.Seed + k & 3), Cos(c.Seed * 40 + 120 * k) * hole * 0.06f, Sin(c.Seed * 40 + 120 * k) * hole * 0.06f, lasts, 0, true);
            int rim = c.Big ? 11 : 7, cracks = c.Big ? 7 : 5;
            for (int i = 0; i < cracks; i++)
            {
                float way = 360f * (i + 0.7f * Rnd(c.Seed, i, 1071)) / cracks, from = hole * 0.3f, long_ = R * (0.35f + 0.25f * Rnd(c.Seed, i, 1072)) * Out(U(t, 0, 0.12f));
                Put(o, FxShape.Crack, t < 0.3f ? FxRamp.Gold : FxRamp.Fire, SkillFxArt.Step4(long_), SkillFxArt.SplitFrame(c.Seed + i, t < 0.7f ? 0 : t < 1.6f ? 1 : 2), Cos(way) * (from + long_ / 2), Sin(way) * (from + long_ / 2), lasts, way, true);
            }
            for (int i = 0; i < rim; i++)
            {
                float way = 360f * i / rim + 20 * Rnd(c.Seed, i, 1073), far = hole * (0.44f + 0.05f * Rnd(c.Seed, i, 1074)), leans = 0.5f + 0.5f * Cos(way - on);
                Put(o, FxShape.Boulder, FxRamp.Dust, Even((c.Big ? 14 : 10) + 9 * leans), i + c.Seed & 3 | (t < 0.9f ? 0 : 4), Cos(way) * far, Sin(way) * far * 0.85f, lasts * U(t, 0.02f, 0.06f), 60 * i, true);
            }
            int thrown = c.Big ? 14 : 8;
            for (int i = 0; i < thrown; i++)
            {
                float u = t / (0.45f + 0.35f * Rnd(c.Seed, i, 1075)), way = on + 120 * (Rnd(c.Seed, i, 1076) - 0.5f), far = R * (0.2f + (0.45f + 0.7f * Rnd(c.Seed, i, 1077)) * u);
                if (u >= 1) continue;
                float lift = 4 * (16 + 30 * Rnd(c.Seed, i, 1078)) * u * (1 - u);
                Put(o, FxShape.Boulder, FxRamp.Dust, Even(8 + (c.Big ? 16 : 10) * Rnd(c.Seed, i, 1079)), i & 3, Cos(way) * far, Sin(way) * far + lift, Math.Min(1, 4 * (1 - u)), 420 * u + 50 * i);
            }
            // Its fire: as many tongues, as long and where, by which stone it is.
            int tongues = 3 + (c.Seed & 1) + (c.Big ? 2 : 0);
            for (int i = 0; i < tongues; i++)
            {
                float age = t - 0.02f * i, way = on + 300 * ((i + 0.6f * Rnd(c.Seed, i, 1080)) / tongues - 0.5f), long_ = R * (0.45f + 0.5f * Rnd(c.Seed, i, 1081)) * (0.5f + 0.5f * Out(U(age, 0, 0.12f)));
                if (age > 0 && age < 0.42f) DragonJet(o, Cos(way) * R * 0.08f, Sin(way) * R * 0.08f, long_, way, c.Seed + i, age < 0.12f ? 0 : age < 0.26f ? 1 : 2, U(0.42f - age, 0, 0.1f));
            }
            if (t < 0.16f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(Math.Min(61, R * 0.7f) * (1 - 4 * t)), 1, 0, 0);
            for (int i = 0; i < 3; i++)
            {
                float u = (t - 0.2f - 0.08f * i) / 0.6f;
                if (u > 0 && u < 1) Put(o, FxShape.Smoke, FxRamp.Smoke, Even(12 + 10 * u), Math.Min(3, (int)(u * 4)), Cos(on) * R * (0.2f + 0.3f * u) + 10 * (i - 1), 6 + 18 * u + 5 * i, 0.32f * (1 - u));
            }
            return life;
        }

        // ---- its heart: 가슴 열기 ----

        // Its heart: a white point in a crimson skin. so far across.
        static void DragonHeartCore(List<FxStamp> o, float across, float t, float alpha)
        {
            int turn = (int)(t * 14);
            Put(o, FxShape.Lump, FxRamp.Blood, Even(across), 12 + (turn & 3), 0, 0, alpha);
            Put(o, FxShape.Lump, FxRamp.Blood, Even(across * 0.84f), 8 + (turn & 3), 0, 0, alpha);
            Put(o, FxShape.Lump, FxRamp.Danger, Even(across * 0.62f), 8 + (turn + 1 & 3), 0, 0, alpha);
            Put(o, FxShape.Lump, FxRamp.Fire, Even(across * 0.46f), 4 + (turn + 2 & 3), 0, 0, alpha);
            Put(o, FxShape.Lump, FxRamp.Holy, Even(across * 0.3f), 4 + (turn + 3 & 3), 0, 0, alpha);
        }

        // It fills and then draws in before it beats: the smaller the nearer, its four rays with it. A loop. Big: the swollen star's, which
        // is drawn already (DragonCore): only a fine gold ring about it as far out as Size, what the end of it is all rings of.
        static void DragonThrob(in BossContext c, float t, List<FxStamp> o)
        {
            if (c.Big)
            {
                DragonRing(o, FxRamp.Gold, 0, -c.Inner, c.Size, 1, 0.35f + 0.55f * Math.Clamp(c.Progress, 0, 1), 22);
                return;
            }
            float p = Math.Clamp(c.Progress, 0, 1), across = 20 + 26 * Sin(180 * (float)Math.Sqrt(p)) + 3 * Sin(t * 900) * p;
            FxLayers.Light(o, FxRamp.Danger, 60 - 24 * p, 0.6f + 0.4f * p, 0, 0, 1);
            for (int k = 0; k < 4; k++)
            {
                float long_ = 34 - 18 * p, far = across * 0.5f + 8 + long_ / 2 + 22 * (1 - p);
                Put(o, FxShape.Streak, k % 2 == 0 ? FxRamp.Danger : FxRamp.Blood, Even(long_), 2, Cos(90 * k) * far, Sin(90 * k) * far, 0.4f + 0.6f * p, 90 * k + 180);
            }
            DragonHeartCore(o, across, t, 1);
        }

        static void DragonRing(List<FxStamp> o, FxRamp ramp, float x, float y, float r, int thick, float alpha, int sides)
        {
            if (r < 4 || alpha <= 0.03f) return;
            for (int i = 0; i < sides; i++)
            {
                float a = 360f * i / sides, b = 360f * (i + 1) / sides;
                LineB(o, ramp, x + Cos(a) * r, y + Sin(a) * r, x + Cos(b) * r, y + Sin(b) * r, thick, alpha);
            }
        }

        // ---- its breath's fire ----

        // A mouthful of it bursting: no ball, but tongues, the ones the way it was blown long and those the other way short,
        // and coals carried on. Size its reach, Dir which way the breath goes. Ramp Danger: out of its heart.
        static float DragonBlaze(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            bool hearts = c.Ramp == FxRamp.Danger;
            FxLayers.Light(o, FxRamp.Fire, Math.Min(170, c.Size * 1.1f), 0.9f * (1 - U(t, 0.05f, 0.4f)), 0, 0, t < 0.06f ? 3 : 1);
            int n = c.Big ? 11 : 9;
            for (int i = 0; i < n; i++)
            {
                float off = 330f * ((i + 0.5f) / n - 0.5f), way = c.Dir + off * (1 - 0.18f * Math.Abs(off) / 165), age = t - 0.012f * i;
                float ahead = 0.5f + 0.5f * Cos(off), long_ = c.Size * (0.42f + 0.62f * ahead * (0.75f + 0.25f * Rnd(c.Seed, i, 1091))) * (0.45f + 0.55f * Out(U(age, 0, 0.14f)));
                float ends = 0.36f + 0.22f * ahead;
                if (age < 0 || age >= ends) continue;
                DragonJet(o, Cos(way) * c.Size * 0.06f, Sin(way) * c.Size * 0.06f, long_, way, c.Seed + i, age < 0.14f ? 0 : age < ends * 0.62f ? 1 : 2, U(ends - age, 0, 0.1f), hearts);
            }
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(Math.Min(41, c.Size * 0.4f)), 1, 0, 0);
            for (int i = 0; i < 16; i++)
            {
                float u = (t - 0.12f - 0.1f * Rnd(c.Seed, i, 1092)) / (0.5f + 0.35f * Rnd(c.Seed, i, 1093)), way = c.Dir + 100 * (Rnd(c.Seed, i, 1094) - 0.5f), far = c.Size * (0.3f + 0.8f * Rnd(c.Seed, i, 1095) * Out(Math.Clamp(u, 0, 1)));
                if (u > 0 && u < 1) Put(o, FxShape.Ember, i % 3 == 0 ? FxRamp.Fire : FxRamp.Danger, 4, u < 0.4f ? 0 : 1, Cos(way) * far, Sin(way) * far + 8 * u, 0.9f * (1 - u), way);
            }
            return life;
        }

        // ---- rings ----

        // A blow in a ring: its two edges lit at once, and what crosses from the one to the other. Size the outer, Inner the
        // inner. Big: inwards, as starlight pulled in. Ramp what it is made of (Dust: stones and grit; else light).
        static float DragonHoop(in BossContext c, float t, List<FxStamp> o)
        {
            const float runs = 0.26f;
            bool dust = c.Ramp == FxRamp.Dust;
            float life = dust ? 0.7f : 0.55f, gone = Out(U(t, 0, runs)), at = c.Big ? c.Size + (c.Inner - c.Size) * gone : c.Inner + (c.Size - c.Inner) * gone;
            DragonRing(o, FxRamp.Gold, 0, 0, c.Big ? c.Size : c.Inner, 1, 0.9f * (1 - U(t, 0.14f, 0.32f)), 20);
            DragonRing(o, dust ? FxRamp.Dust : t < 0.12f ? FxRamp.Holy : FxRamp.Gold, 0, 0, at, dust ? 2 : 3, 1 - U(t, runs, runs + 0.16f), 26);
            for (int i = 0; i < 22; i++)
            {
                float way = 360f * i / 22 + 9 * Rnd(c.Seed, i, 1101), u = (t - 0.05f * Rnd(c.Seed, i, 1102)) / (life * (0.7f + 0.3f * Rnd(c.Seed, i, 1103)));
                if (u < 0 || u >= 1) continue;
                float share = Out(u), far = c.Inner + (c.Size - c.Inner) * (c.Big ? 1 - share : share), x = Cos(way) * far, y = Sin(way) * far;
                if (dust) Put(o, FxShape.Boulder, FxRamp.Dust, Even(6 + 9 * Rnd(c.Seed, i, 1104)), i & 3 | (i % 2 == 0 ? 4 : 0), x, y + 4 * 12 * u * (1 - u), Math.Min(1, 3 * (1 - u)), 240 * u + 30 * i);
                else Put(o, FxShape.Streak, u < 0.5f ? FxRamp.Gold : FxRamp.Fire, Even(26 * (1 - 0.6f * u)), 2, x, y, 1 - u, way + (c.Big ? 180 : 0));
            }
            return life;
        }

        // ---- its claws' cracks ----

        // Three short slashes parting from a point, again and again down the length of a crack out from its paw: the same three
        // claws. Size how long, along Dir, Width how broad.
        static float DragonGash(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2;
            float lasts = U(life - t, 0, 0.6f), long_ = c.Size * 0.27f;
            for (int g = 0; g < 3; g++)
            {
                float age = t - 0.045f * g, along = c.Size * (0.05f + 0.31f * g), x = Cos(c.Dir) * along, y = Sin(c.Dir) * along;
                if (age < 0) break;
                for (int k = -1; k <= 1; k++)
                {
                    float way = c.Dir + k * Math.Min(16, 57 * c.Width * 0.42f / long_), run = long_ * (k == 0 ? 1 : 0.82f) * Out(U(age, 0, 0.09f)), ex = x + Cos(way) * run, ey = y + Sin(way) * run;
                    LineB(o, DragonCools(age, 0.08f, 0.25f, 0.6f), x, y, ex, ey, age < 0.3f ? 3 : age < 0.9f ? 2 : 1, Math.Min(1, 1.4f * (1 - age / life)));
                    if (k == 0) Put(o, FxShape.Crack, FxRamp.Fire, SkillFxArt.Step4(run), SkillFxArt.SplitFrame(c.Seed + g, age < 0.5f ? 0 : age < 1.1f ? 1 : 2), (x + ex) / 2, (y + ey) / 2, lasts, way, true);
                    float u = age / 0.4f;
                    if (u < 1) Put(o, FxShape.Boulder, FxRamp.Dust, 8, g + k + 4 & 3, ex + Cos(way) * 14 * Out(u), ey + Sin(way) * 14 * Out(u) + 30 * u * (1 - u), Math.Min(1, 3 * (1 - u)), 300 * u);
                }
            }
            return life;
        }
    }
}
