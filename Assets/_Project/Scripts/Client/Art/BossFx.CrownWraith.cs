using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the crown wraith's alone on its beats (Docs/BossRemake.md 4): the crown's blows are gold, its own and the
    // drowned ones' a faint pale green, and lightning runs between the two. Its teeth standing up over a wedge, a stroke the crown
    // calls on itself and what forks from it over the floor, a lance plaited of lightning turned aside at the crown, the
    // whirl of a dancer down its line and the crown coming down where a couple passed, a step of its waltz standing up in
    // gold, the crown set down as a wall, shut again, and the hands that come up over it and are hauled to it. What stays
    // in the air after is gold dust, never soot.
    static partial class BossEffects
    {
        // The crown's teeth standing up out of the floor in a ring, all at once, and sunk again. R how wide the ring.
        static void Teeth(List<FxStamp> o, float t, float from, int count, float R, float size, float turn, float held = 0.3f)
        {
            float up = Out(U(t, from, from + 0.07f)), left = 1 - U(t, from + held, from + held + 0.25f);
            if (up <= 0 || left <= 0) return;
            for (int i = 0; i < count; i++)
            {
                float a = turn + i * 360f / count, tall = size * ((i & 1) == 0 ? 1 : 0.68f) * up * (0.4f + 0.6f * left);
                Put(o, FxShape.Shard, FxRamp.Gold, Even(tall), 1, Cos(a) * R, Sin(a) * R + tall * 0.3f, left, 90 - Cos(a) * 34);
            }
        }

        // Gold dust where another's blow would leave soot: it hangs, turning slowly round the middle as dancers do.
        static void Dust(List<FxStamp> o, float t, float from, float until, float R, int count, int seed)
        {
            float p = U(t, from, until);
            if (p <= 0 || p >= 1) return;
            for (int i = 0; i < count; i++)
            {
                float a = i * 137.5f + 60 * p + 40 * Rnd(seed, i, 431), at = R * MathF.Sqrt((i + 0.5f) / count);
                Put(o, i % 4 == 0 ? FxShape.Glint : FxShape.Dot, FxRamp.Gold, i % 4 == 0 ? 7 : 3, i % 4 == 0 ? 0 : i & 1, Cos(a) * at, Sin(a) * at + 10 * p, 1 - p * p);
            }
        }

        // The teeth of the crown over a wedge: row after row of them standing up out of the floor, out from it to the end,
        // each row taller and wider than the last. Size its reach, Width its angle, Dir its middle.
        static float CrownClaw(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.24f, life = 0.66f;
            float R = Math.Max(20, c.Size), wide = Math.Clamp(c.Width, 20, 200), rad = wide * MathF.PI / 180;
            int rows = Math.Clamp((int)(R / 30), 3, 10);
            for (int k = 0; k < rows; k++)
            {
                float far = R * (k + 0.6f) / rows, own = t - run * k / rows;
                if (own < 0 || own > 0.42f) continue;
                // Near the crown only sparks: the wedges meet there, and it must stay open to be seen through.
                bool stands = far > 104 || k == rows - 1;
                int n = Math.Clamp((int)(far * rad / (stands ? 30 : 44)), 1, 5);
                float up = Out(U(own, 0, 0.06f)), left = 1 - U(own, 0.14f, 0.36f), tall = Math.Min(38, 20 + 2.2f * k) * up * (0.35f + 0.65f * left);
                for (int i = 0; i < n; i++)
                {
                    float a = c.Dir + wide * ((i + 0.5f) / n - 0.5f) + ((k & 1) == 0 ? 1.5f : -1.5f), x = Cos(a) * far, y = Sin(a) * far;
                    if (!stands)
                    {
                        if (own < 0.24f) Put(o, FxShape.Ember, i % 2 == 0 ? FxRamp.Gold : c.Ramp, 4, own < 0.1f ? 0 : 1, x + Cos(a) * 50 * own, y + Sin(a) * 50 * own, 1 - own / 0.24f, a);
                        continue;
                    }
                    Put(o, FxShape.Shard, c.Ramp, Even(tall), 1, x, y + tall * 0.35f, left, 90 - Cos(a) * 42);
                    // Broken floor at its foot as it comes.
                    if (own < 0.1f) Put(o, FxShape.Crescent, FxRamp.Gold, Even(16 + k), 80, x, y, 1 - own / 0.1f, a);
                }
            }
            // The sinew it was drawn by, still taut back to the crown for a moment.
            if (t < 0.3f)
                for (int i = 0; i < 4; i++)
                    Put(o, FxShape.Streak, FxRamp.Spirit, 40, t < 0.12f ? 2 : 1, Cos(c.Dir) * (34 + 38 * i), Sin(c.Dir) * (34 + 38 * i), 0.8f * (1 - t / 0.3f), c.Dir);
            FxLayers.Light(o, c.Ramp, Math.Min(150, R * 0.6f), 0.5f * (1 - U(t, 0.06f, 0.3f)), Cos(c.Dir) * R * 0.6f, Sin(c.Dir) * R * 0.6f, 2);
            return life;
        }

        // The crown takes a stroke out of the dark and hands it down to the floor all round it: Size the circle.
        // Plain: one of the storm's brands: a single stroke whose light is at the one point it goes in by.
        static float CrownRod(in BossContext c, float t, List<FxStamp> o)
        {
            const float up = 30;
            float life = c.Plain ? 0.5f : 0.8f, R = Math.Max(16, c.Size), on = Math.Max(Flick(t), Flick(t - 0.2f));
            int arms = c.Plain ? 3 : 5;
            float dir = c.Dir;
            float Arm(int i, int seed) => CrownArm(dir, i, arms, seed);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(150, R * (c.Plain ? 1.2f : 1.7f)), 0.7f * Math.Max(on, 0.4f * (1 - U(t, 0, 0.35f))), 0, 0, 3);
            if (!c.Plain)
            {
                for (int i = 0; i < arms; i++) Torn(o, t, 0.02f + 0.012f * i, Arm(i, c.Seed), R, c.Seed + i);
                Dust(o, t, 0.1f, life, R * 0.6f, 5, c.Seed);
            }
            if (on > 0)
            {
                float lean = (Rnd(c.Seed + (int)(t * 25), 0, 402) - 0.5f) * 26;
                for (int i = 0; i < arms; i++)
                {
                    float a = Arm(i, c.Seed);
                    LongArc(o, t, 0, c.Plain ? 0 : up, Cos(a) * R * 0.86f, Sin(a) * R * 0.86f, c.Seed + 7 * i, i % 2 == 0, on, false, 8);
                }
                LongArc(o, t, lean, 170, 0, c.Plain ? 0 : up, c.Seed, true, on, !c.Plain, 9);
                Put(o, FxShape.Glint, FxRamp.Gold, Odd(c.Plain ? 27 : 35), 1, 0, c.Plain ? 0 : up, on);
            }
            float p = U(t, 0, 0.3f);
            if (p > 0 && p < 1 && !c.Plain) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(20 + 40 * Out(p)), 2, 0, up, 1 - p);
            return life;
        }

        // The way the i-th of so many strands runs from where the crown was struck: its cracks lie the same way after.
        public static float CrownArm(float dir, int i, int arms, int seed) => dir + 36 + 360f / arms * i + 14 * (Rnd(seed, i, 403) - 0.5f);

        // What a stroke tears up along the one way it ran over the floor, and nowhere else: a crack and two splinters.
        static void Torn(List<FxStamp> o, float t, float from, float way, float R, int seed)
        {
            float own = t - from;
            if (own < 0 || own > 0.5f) return;
            for (int k = 0; k < 3; k++)
            {
                float u = 0.34f + 0.26f * k, p = own / (0.3f + 0.06f * k), at = R * u;
                if (own > 0.02f * k && own < 0.44f) Put(o, FxShape.Streak, FxRamp.Gold, Even(R * 0.24f), own < 0.1f ? 2 : 1, Cos(way) * at, Sin(way) * at, (1 - U(own, 0.12f, 0.44f)) * 0.9f, way + 16 * (Rnd(seed, k, 409) - 0.5f), true);
                if (k == 0 || p >= 1) continue;
                float off = 5 * (Rnd(seed, k, 410) - 0.5f);
                Put(o, FxShape.Shard, FxRamp.Gold, Even(9 + 3 * k), k & 1, Cos(way) * at - Sin(way) * off, Sin(way) * at + Cos(way) * off + 34 * p * (1 - p), Math.Min(1, 2.4f * (1 - p)), 90 - Cos(way) * 30 + 120 * p);
            }
        }

        // What forks from it, run over the floor to this circle: Size the circle, Dir the way back to the crown, Width
        // how far that is.
        static float CrownFork(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.1f, life = 0.8f;
            float R = Math.Max(14, c.Size), far = Math.Clamp(c.Width, R, Math.Max(R, 220)), left = 1 - U(t, 0.12f, 0.3f);
            if (left > 0 && ((int)(t * 25) % 4 != 3 || t < run))
            {
                float gone = Out(U(t, 0, run)), bx = Cos(c.Dir) * far, by = Sin(c.Dir) * far;
                LongArc(o, t, bx, by, bx * (1 - gone), by * (1 - gone), c.Seed, true, left, true, 12);
            }
            if (t < run * 0.6f) return life;
            float own = t - run * 0.6f, on = Flick(own);
            for (int i = 0; i < 4 && on > 0; i++)
            {
                float a = c.Dir + 180 + 42 * (i - 1.5f);
                LongArc(o, t, 0, 0, Cos(a) * R * 0.95f, Sin(a) * R * 0.95f, c.Seed + 11 * i, i % 3 != 0, on, false, 7);
            }
            // Torn up only along the ways it forked by.
            for (int i = 0; i < 4; i++) Torn(o, own, 0.012f * i, c.Dir + 180 + 42 * (i - 1.5f), R, c.Seed + i);
            FxLayers.Light(o, FxRamp.Gold, R * 1.3f, 0.6f * (1 - U(own, 0, 0.25f)), 0, 0, 2);
            Dust(o, own, 0.08f, life - run, R * 0.6f, 4, c.Seed);
            return life;
        }

        // The lance: three strands of lightning plaited down a line, gold along the middle of them. Size its length,
        // Width how wide, Dir its way. Big: it starts at the crown, which flares as it turns it aside.
        static float CrownBend(in BossContext c, float t, List<FxStamp> o)
        {
            const float race = 0.12f, life = 0.72f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 14, 90), dx = Cos(c.Dir), dy = Sin(c.Dir);
            float head = Out(U(t, 0, race));
            int n = Math.Clamp((int)(L / 38), 2, 9);
            // What it leaves goes from its tail on, thinner the further behind the point.
            float Left(float along) => 1 - U(t, 0.08f + 0.2f * along, 0.22f + 0.24f * along);
            (float X, float Y) On(float along, int strand)
            {
                float off = W * 0.34f * Sin(along * L * 1.7f + strand * 180 + t * 260) * (1 - 0.7f * U(along, head - 0.35f, head));
                return (dx * L * along - dy * off, dy * L * along + dx * off);
            }
            for (int i = 0; i < n; i++)
            {
                float from = i / (float)n, to = Math.Min(head, (i + 1) / (float)n), left = Left(from);
                if (to <= from) break;
                if (left <= 0) continue;
                for (int strand = 0; strand < 2; strand++)
                {
                    var (x0, y0) = On(from, strand);
                    var (x1, y1) = On(to, strand);
                    Arc(o, t, x0, y0, x1, y1, c.Seed + strand * 31 + i * 5, strand == 0, left * 0.85f, false);
                }
            }
            // The fire of a drowned one drawn out long inside it: the same blue as burns where its own face should be.
            for (int i = 0; i < 6; i++)
            {
                float along = (i + 0.6f) / 6, own = t - race * along, p = own / (0.34f + 0.05f * i);
                if (own < 0 || p >= 1) continue;
                float x = dx * L * along, y = dy * L * along + 7 * p * p;
                Put(o, FxShape.Streak, FxRamp.Spirit, 40, p < 0.4f ? 3 : p < 0.7f ? 2 : 1, x, y, 0.9f * (1 - p * p), c.Dir);
                Put(o, FxShape.Flame, FxRamp.Spirit, Even(13 * (1 - 0.4f * p)), (int)(t * 12 + i) & 3, x + dx * 14, y + dy * 14 + 2, 0.95f * (1 - p * p));
            }
            // Its one thin bright line, whole to the point; the flash rides on the point itself.
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, left = Left(along);
                if (along > head) break;
                if (left > 0) Put(o, FxShape.Streak, FxRamp.Gold, 44, left > 0.75f && along > 0.4f ? 2 : 1, dx * L * along, dy * L * along, left, c.Dir);
            }
            if (t < 0.24f)
            {
                float p = U(t, race, 0.24f);
                Put(o, FxShape.Glint, FxRamp.Gold, Odd(41 * (1 - 0.7f * p)), 1, dx * L * head, dy * L * head, 1 - p);
                Put(o, FxShape.Shard, FxRamp.Gold, 30, 1, dx * (L * head - 8), dy * (L * head - 8), 1 - p, c.Dir);
            }
            if (c.Big && t < 0.3f)
            {
                float p = t / 0.3f;
                Put(o, FxShape.Glint, FxRamp.Gold, Odd(35 * (1 - p)), 2, 0, 10, 1 - p);
                Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(24 + 36 * Out(p)), 2, 0, 10, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Gold, Math.Min(110, W * 1.7f), 0.7f * (1 - U(t, race, 0.36f)), dx * L * head * 0.85f, dy * L * head * 0.85f, 2);
            return life;
        }

        // Where a dancer ran through to the other side: Size how far, Width how wide, Dir its way. The hem of it whirling
        // down the line, a turn to every few steps, and the prints of its shoes left right left between.
        static float CrownDash(in BossContext c, float t, List<FxStamp> o)
        {
            const float race = 0.2f, life = 0.8f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 14, 120), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = Math.Clamp((int)(L / 13), 6, 26);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, own = t - race * along, p = own / 0.42f;
                if (own < 0 || p >= 1) continue;
                float x = dx * L * along, y = dy * L * along, back = 12 * Out(p);
                // The ends of its cloak drawn out behind it, spreading, but never past the straight sides of the line.
                for (int hem = -1; hem <= 1; hem += 2)
                {
                    float off = hem * W * (0.14f + 0.26f * Out(p)) * (0.72f + 0.28f * Sin(along * L * 2.4f + 90 * hem));
                    Put(o, FxShape.Streak, ((i + hem) & 2) == 0 ? FxRamp.Gold : c.Ramp, 26, p < 0.3f ? 3 : p < 0.6f ? 2 : 1, x - dx * back - dy * off, y - dy * back + dx * off, 0.95f * (1 - p), c.Dir - hem * 7 * (1 - p));
                }
                if ((i & 1) == 0) Put(o, FxShape.Lump, FxRamp.Gold, 8, 4 + (i & 3), x - dy * ((i & 2) == 0 ? 5 : -5), y + dx * ((i & 2) == 0 ? 5 : -5), (1 - p) * 0.7f);
            }
            // The turn it ends on.
            float end = t - race;
            if (end > 0 && end < 0.3f)
            {
                float p = end / 0.3f;
                for (int i = 0; i < 4; i++)
                {
                    float a = 90 * i + 220 * Out(p), at = 8 + W * 0.24f * Out(p);
                    Put(o, FxShape.Crescent, FxRamp.Gold, Even(18), 90, dx * L + Cos(a) * at, dy * L + Sin(a) * at, 1 - p, a + 60);
                }
            }
            FxLayers.Light(o, c.Ramp, Math.Min(100, W * 1.2f), 0.45f * (1 - U(t, 0.05f, 0.35f)), dx * L / 2, dy * L / 2, 2);
            return life;
        }

        // Where a couple brushed shoulders the crown comes down turning: its teeth flung out round it in two arms of a whirl.
        // Size the circle, Dir the way they crossed.
        static float CrownMeet(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float R = Math.Clamp(c.Size, 24, 130);
            for (int arm = 0; arm < 2; arm++)
                for (int i = 0; i < 7; i++)
                {
                    // Nothing stands in the middle of it, where the lines it lies on cross.
                    float u = 0.4f + 0.6f * (i + 1) / 7f, own = t - 0.16f * u;
                    if (own < 0 || own > 0.4f) continue;
                    float a = c.Dir + 180 * arm + 250 * u + 90 * Out(own / 0.4f), at = R * 0.94f * u, left = 1 - U(own, 0.12f, 0.4f);
                    Put(o, FxShape.Shard, FxRamp.Gold, Even((14 + 18 * u) * (0.5f + 0.5f * left)), 1, Cos(a) * at, Sin(a) * at + 5, left, a + 70);
                    if (own < 0.12f) Put(o, FxShape.Crescent, FxRamp.Gold, Even(18 + 10 * u), 80, Cos(a) * at, Sin(a) * at, 1 - own / 0.12f, a + 90);
                }
            if (t < 0.24f) Put(o, FxShape.Glint, FxRamp.Gold, Odd(49 * (1 - t / 0.24f)), 2, 0, 8, 1 - t / 0.24f);
            Teeth(o, t, 0.12f, 10, R * 0.8f, 18, c.Dir, 0.1f);
            FxLayers.Shock(o, FxRamp.Gold, t, 0.02f, Math.Min(60, R * 0.72f), 0, 0, 0.28f, true);
            Dust(o, t, 0.12f, life, R * 0.8f, 8, c.Seed);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(130, R * 1.3f), 0.6f * (1 - U(t, 0.08f, 0.36f)), 0, 0, 2);
            return life;
        }

        // A step of the waltz come down where they are going: the outline of a great shoe in standing gold, toe to heel.
        // Size the circle, Dir the way it steps.
        static float CrownToe(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            float R = Math.Clamp(c.Size, 14, 130), cx = Cos(c.Dir), cy = Sin(c.Dir);
            void Tooth(float along, float across, float late, float size)
            {
                float own = t - late;
                if (own < 0 || own > 0.45f) return;
                float up = Out(U(own, 0, 0.06f)), left = 1 - U(own, 0.2f, 0.45f), tall = size * up * (0.4f + 0.6f * left), x = cx * along - cy * across, y = cy * along + cx * across;
                Put(o, FxShape.Shard, FxRamp.Gold, Even(tall), 1, x, y + tall * 0.35f, left, 90 - across / R * 30);
                if (own < 0.08f) Put(o, FxShape.Dot, FxRamp.Gold, 5, 0, x, y, 1);
            }
            // The heel first, then the ball of the foot.
            for (int i = 0; i < 6; i++) Tooth(-R * 0.68f + R * 0.16f * Cos(60 * i), R * 0.22f * Sin(60 * i), 0, 22);
            for (int i = 0; i < 14; i++) Tooth(R * 0.24f + R * 0.62f * Cos(i * 360f / 14), R * 0.4f * Sin(i * 360f / 14), 0.05f + 0.03f * (1 + Cos(i * 360f / 14)), 30);
            for (int i = 0; i < 4; i++) Tooth(R * (-0.05f + 0.2f * i), R * 0.1f * ((i & 1) == 0 ? 1 : -1), 0.08f, 24);
            FxLayers.Shock(o, FxRamp.Gold, t, 0.04f, Math.Min(60, R * 0.72f), 0, 0, 0.26f, true);
            Dust(o, t, 0.1f, life, R * 0.8f, 6, c.Seed);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(120, R * 1.2f), 0.55f * (1 - U(t, 0.06f, 0.34f)), 0, 0, 2);
            return life;
        }

        // Every hand still out hauled over the floor to the crown: Size how far it lies, Width how wide the drag, Dir its
        // way. The furrows their nails leave, the hands themselves sliding down them, and the gold they are pulled by.
        static float CrownDrag(in BossContext c, float t, List<FxStamp> o)
        {
            const float haul = 0.3f, life = 0.85f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 20, 150), dx = Cos(c.Dir), dy = Sin(c.Dir);
            const int rows = 5;
            for (int r = 0; r < rows; r++)
            {
                float across = (r + 0.5f) / rows - 0.5f, late = 0.05f * Rnd(c.Seed, r, 422), head = U(t, late, haul + late);
                head *= head;
                // They draw together as they near it.
                (float X, float Y) On(float along)
                {
                    float off = W * 0.95f * across * (1 - 0.35f * along);
                    return (dx * L * along - dy * off, dy * L * along + dx * off);
                }
                for (int i = 0; i < 7; i++)
                {
                    float along = (i + 0.5f) / 7;
                    if (along > head) break;
                    float left = 1 - U(t, 0.25f + 0.25f * along, 0.45f + 0.3f * along);
                    if (left <= 0) continue;
                    var (x, y) = On(along);
                    Put(o, FxShape.Streak, r % 2 == 0 ? FxRamp.Gold : FxRamp.Spirit, Even(Math.Min(44, L / 6)), left > 0.6f ? 3 : left > 0.3f ? 2 : 1, x, y, left, c.Dir);
                }
                if (head < 1)
                {
                    var (hx, hy) = On(head);
                    Put(o, FxShape.Lump, FxRamp.Spirit, 14, 4 + (r & 3), hx, hy + 3, 1);
                    // Its nails trailing back the way it came.
                    for (int k = -1; k <= 1; k++) Put(o, FxShape.Shard, FxRamp.Gold, 12, 1, hx - dx * 9 - dy * 5 * k, hy - dy * 9 + dx * 5 * k + 3, 1, c.Dir + 180 - 16 * k);
                }
            }
            if (t < 0.34f) LongArc(o, t, 0, 0, dx * L, dy * L, c.Seed, false, 1 - t / 0.34f, true, W * 0.2f);
            // And the crown they are brought up against.
            float struck = t - haul;
            if (struck > 0 && struck < 0.36f)
            {
                float p = struck / 0.36f;
                Put(o, FxShape.Glint, FxRamp.Gold, Odd(49 * (1 - p)), 2, dx * L, dy * L + 8, 1 - p);
                Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(24 + 60 * Out(p)), 3, dx * L, dy * L, 1 - p, 0, true);
            }
            FxLayers.Light(o, FxRamp.Gold, Math.Min(170, W * 1.6f), 0.8f * (1 - U(t, 0.2f, 0.6f)), dx * L * 0.3f, dy * L * 0.3f, 2);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(170, W * 1.6f), U(t, 0.1f, haul) * (1 - U(t, haul, 0.75f)), dx * L * 0.8f, dy * L * 0.8f, 2);
            return life;
        }

        // The crown grown wide and set down: outside it the drowned tide, driven off its wall in three waves. Size how
        // far they go, Inner the wall.
        static float CrownSeat(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.05f;
            float I = Math.Clamp(c.Inner, 16, 90), R = Math.Clamp(c.Size, I + 40, 280);
            // The waves only once the flare of the blow is off the floor, and from well outside the wall: nothing of it lies
            // over the one round there is to stand in.
            for (int wave = 0; wave < 3; wave++)
            {
                float p = U(t, 0.16f + 0.09f * wave, 0.6f + 0.09f * wave);
                if (p <= 0 || p >= 1) continue;
                float at = I + 30 + (R - I - 30) * Out(p) * (1 - 0.12f * wave);
                int n = 12 - 2 * wave;
                for (int i = 0; i < n; i++)
                {
                    float a = c.Dir + (i + 0.5f * wave) * 360f / n;
                    Put(o, FxShape.Crescent, wave == 1 ? FxRamp.Spirit : FxRamp.Gold, Even(20 + 24 * p), 90, Cos(a) * at, Sin(a) * at, Math.Min(1, 2 * (1 - p)), a);
                }
            }
            // The points of it thrown down flat, outward, as it bites the floor: cut off short of its edge.
            float stood = 1 - U(t, 0.2f, 0.42f);
            for (int i = 0; i < 12 && stood > 0; i++)
            {
                float a = c.Dir + 15 + 30 * i, tall = 20 * Out(U(t, 0, 0.08f)), at = I + 10 + tall * 0.5f;
                Put(o, FxShape.Shard, FxRamp.Gold, Even(tall), i % 2, Cos(a) * at, Sin(a) * at, stood, a);
            }
            if (t < 0.4f) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(2 * I + 4), 3, 0, 0, 1 - t / 0.4f, 0, true);
            for (int i = 0; i < 6; i++)
            {
                if (!In(t, 0.04f * i, 0.04f * i + 0.2f)) continue;
                float a = c.Dir + 60 * i + 40 * Rnd(c.Seed, i, 406), at = I + (R - I) * (0.45f + 0.45f * Rnd(c.Seed, i, 407));
                LongArc(o, t, Cos(a) * at + 8, Sin(a) * at + 80, Cos(a) * at, Sin(a) * at, c.Seed + i, true, Flick(t - 0.04f * i), true, 8);
            }
            FxLayers.Light(o, FxRamp.Gold, Math.Min(110, I * 1.8f), 0.4f * (1 - U(t, 0.04f, 0.24f)), 0, 0, 3);
            return life;
        }

        // It shuts on what is still inside: its points driven together over the middle. Size how wide it was.
        static float CrownClose(in BossContext c, float t, List<FxStamp> o)
        {
            const float bite = 0.13f, life = 0.85f;
            float R = Math.Clamp(c.Size, 24, 110), p = U(t, 0, bite), away = U(t, bite, 0.6f);
            for (int i = 0; i < 10; i++)
            {
                float a = c.Dir + 36 * i, at = t < bite ? R * (1 - 0.82f * p * p) : R * (0.18f + 0.75f * Out(away)), hop = t < bite ? 0 : 60 * away * (1 - away);
                Put(o, FxShape.Shard, FxRamp.Gold, Even(t < bite ? 34 : 26 * (1 - 0.6f * away)), i % 2, Cos(a) * at, Sin(a) * at + 6 + hop, 1 - away * away, t < bite ? a + 180 : a + 400 * away);
            }
            if (t < bite) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(Math.Min(158, 2 * R * (1 - 0.8f * p))), 3, 0, 0, 1);
            else
            {
                float on = Math.Max(Flick(t - bite), Flick(t - bite - 0.18f));
                if (on > 0)
                {
                    LongArc(o, t, 10, 170, 0, 0, c.Seed, true, on, true, 10);
                    Put(o, FxShape.Glint, FxRamp.Gold, Odd(41), 2, 0, 6, on);
                }
                FxLayers.Shock(o, FxRamp.Gold, t, bite, Math.Min(76, R), 0, 0, 0.34f, true);
                Crawl(o, t, bite, 0.65f, R, 8, c.Seed);
                Souls(o, t, bite + 0.05f, 6, R, c.Seed);
                FxLayers.Embers(o, FxRamp.Gold, 9, t, bite, R, c.Seed);
            }
            FxLayers.Light(o, FxRamp.Gold, Math.Min(170, R * 1.9f), t < bite ? 0.4f + 0.6f * p : 1 - away, 0, 0, 3);
            return life;
        }

        // A drowned hand up out of the floor over the sunk crown, its fingers shut on whoever stands there. Size the
        // circle it takes. Big: one of those left out, clenching with all the others at once: taller and thicker.
        static float CrownHand(in BossContext c, float t, List<FxStamp> o)
        {
            const float rise = 0.1f, held = 0.3f, life = 0.85f;
            float R = Math.Clamp(c.Size, 14, 160);
            const int fingers = 5, joints = 3;
            float up = Out(U(t, 0, rise)), curl = Out(U(t, rise * 0.8f, held)), sunk = U(t, 0.42f, 0.7f), high = c.Big ? 56 : 34;
            for (int i = 0; i < fingers && sunk < 1; i++)
            {
                // Four fingers and a thumb round the ring, each bent over at the knuckle, its nail stopping short of the middle.
                float a = c.Dir + (i + 0.5f) * 360f / fingers, bx = Cos(a) * R * 0.78f, by = Sin(a) * R * 0.78f, px = bx, py = by;
                float stand = high * up * (1 - sunk) * (0.8f + 0.35f * Rnd(c.Seed, i, 408));
                for (int j = 1; j <= joints; j++)
                {
                    float u = j / (float)joints, fold = curl * u * u * 0.62f;
                    float qx = bx * (1 - fold), qy = by * (1 - fold) + stand * (Sin(110 * u) - 0.55f * curl * u * u);
                    float ddx = qx - px, ddy = qy - py, len = MathF.Sqrt(ddx * ddx + ddy * ddy), way = MathF.Atan2(ddy, ddx) * 180 / MathF.PI;
                    if (len > 2)
                    {
                        float x = (px + qx) / 2, y = (py + qy) / 2, thick = c.Big ? 14 : 8;
                        if (j < joints) Put(o, FxShape.Lump, FxRamp.Spirit, Even(thick * (1.1f - 0.3f * u)), 4 + (j & 3), qx, qy, 1 - sunk * sunk);
                        Put(o, j == joints ? FxShape.Shard : FxShape.Streak, j == joints ? FxRamp.Gold : FxRamp.Spirit, Even(j == joints ? thick * 1.5f : Math.Max(12, len * 1.3f)), j == joints ? 1 : 3, x, y, 1 - sunk * sunk, way);
                    }
                    (px, py) = (qx, qy);
                }
                // Where the water parts round its wrist: a short bright line on the floor, and no splash higher than that.
                float wet = 1 - U(t, 0.4f, 0.68f);
                Put(o, FxShape.Streak, FxRamp.Shade, c.Big ? 24 : 18, 3, bx, by - 3, 0.7f * wet, 0, true);
                Put(o, FxShape.Streak, FxRamp.Spirit, c.Big ? 22 : 16, 2, bx, by - 1, wet, 0, true);
                // Bright drops only off the ends of the fingers, as they shut.
                float drop = U(t, held * 0.5f + 0.02f * i, held * 0.5f + 0.32f + 0.02f * i);
                if (drop > 0 && drop < 1)
                    for (int k = 0; k < 2; k++) Put(o, FxShape.Dot, k == 0 ? FxRamp.Gold : FxRamp.Spirit, 3, k, px + (k * 8 - 4) * drop, py + 14 * drop * (1 - 2.2f * drop), 1 - drop * drop);
            }
            float ring = U(t, 0, 0.4f);
            if (ring < 1) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(Math.Min(158, 2 * R * (0.35f + 0.6f * Out(ring)))), ring < 0.5f ? 3 : 1, 0, 0, 1 - ring, 0, true);
            Souls(o, t, held, 3, R * 0.8f, c.Seed);
            FxLayers.Light(o, FxRamp.Spirit, Math.Min(130, R * 1.1f), 0.5f * (1 - U(t, 0.06f, 0.36f)), 0, 0, 2);
            return life;
        }

        // ---- What its beats are made of (SurgeMotif.Tine): the points of drowned crowns, gold, standing up out of the
        // floor with pale fire between them. ----

        // Where the i-th of n teeth stands: never strewn, always a crown's rim or a waltz. A round blow has rims one in
        // another, a line a rim down either side and the three steps of a waltz between, a wedge rows across it. When: how
        // far on in the blow it comes up (a round one goes round, as the dancers do); High: a tall tooth or a short one.
        static (float X, float Y, float Lean, float When, bool High) TineSpot(in BossContext c, int i, int n)
        {
            bool high = (i & 1) == 0;
            switch (c.Form)
            {
                case HazardForm.Band:
                {
                    int rims = n * 2 / 3;
                    float along, across;
                    if (i < rims) (along, across) = ((i / 2 + 0.5f) / Math.Max(1, (rims + 1) / 2), (i & 1) == 0 ? 0.02f : 0.98f);
                    else
                    {
                        int step = i - rims;
                        (along, across) = ((step + 0.5f) / (n - rims), step % 3 == 0 ? 0.5f : step % 3 == 1 ? 0.28f : 0.72f);
                        high = step % 3 == 0;
                    }
                    if (i < rims) high = (i / 2 & 1) == 0;
                    var (x, y, _) = SurgeAt(c, along, across);
                    return (x, y, 0, along, high);
                }
                case HazardForm.Cone:
                {
                    // Two in twelve near the point, the rest further out.
                    int row = i % 6 == 0 ? 0 : i % 6 < 3 ? 1 : 2, of = row == 0 ? (n + 5) / 6 : row == 1 ? n / 3 : n / 2;
                    int place = row == 0 ? i / 6 : row == 1 ? i / 6 * 2 + i % 6 - 1 : i / 6 * 3 + i % 6 - 3;
                    float along = row == 0 ? 0.3f : row == 1 ? 0.62f : 0.94f;
                    var (x, y, way) = SurgeAt(c, along, Math.Min(1, (place + 0.5f) / Math.Max(1, of)));
                    return (x, y, -Cos(way) * 20, along, (place & 1) == 0);
                }
                default:
                {
                    bool ring = c.Form != HazardForm.Circle;
                    int outer = n * 3 / 5;
                    bool first = i < outer;
                    int place = first ? i : i - outer, of = first ? outer : n - outer;
                    float round = (float)place / of, a = c.Dir + 360 * round, near = ring ? c.Inner : 0;
                    // Never by the inner edge of a ring: what is safe is right inside it.
                    float far = near + (c.Size - near) * (first ? 0.88f : 0.5f);
                    return (Cos(a) * far, Sin(a) * far, -Cos(a) * 24, round, (place & 1) == 0);
                }
            }
        }

        static void TineGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = c.Shut == 1 ? 6 : Math.Min(12, 5 + SurgeCount(c, 900) / 2);
            for (int i = 0; i < n; i++)
            {
                var (x, y, lean, _, _) = TineSpot(c, i, n);
                if (i % 2 == 0)
                {
                    // Their tips show, and work up out of it, trembling at the last.
                    float shown = U(p, 0.15f + 0.4f * Rnd(c.Seed, i, 412), 1);
                    if (shown > 0) Put(o, FxShape.Shard, c.Glow, Even(4 + 9 * shown), 0, x + (p > 0.75f && (int)(t * 20 + i) % 2 == 0 ? 1 : 0), y + 4 * shown, 0.4f + 0.6f * shown, 90 + lean);
                    continue;
                }
                float own = 0.8f, u = (t + own * Rnd(c.Seed, i, 414)) / own;
                u -= (int)u;
                Put(o, FxShape.Wisp, i % 8 == 1 ? FxRamp.Spirit : c.Ramp, 4, (int)(t * 8) + i, x + 3 * Sin(u * 400), y + 16 * u, 0.9f * (0.3f + 0.7f * p) * Math.Min(1, 4 * u) * (1 - u), 90);
            }
            if (p < 0.8f) return;
            float last = (p - 0.8f) / 0.2f;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(150, SurgeReach(c)) * (0.5f + 0.7f * last), 0.7f * last, middle.X, middle.Y, 2);
        }

        // Shut 1: a blow whose own picture says where it went (lightning, a hand): next to nothing of this stands there.
        static float TineBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f;
            bool bare = c.Shut == 1;
            int n = bare ? 4 : SurgeCount(c);
            for (int i = 0; i < n; i++)
            {
                var (x, y, lean, when, high) = TineSpot(c, i, n);
                float u = (t - run * when) / 0.5f;
                if (u < 0 || u >= 1) continue;
                // Over a wedge or a line tall ones stand only at its far end and along its sides: the rest are sparks.
                if (bare || c.Form == HazardForm.Cone && when < 0.9f || c.Form == HazardForm.Band && (i >= n * 2 / 3 || when < 0.3f))
                {
                    if (u < 0.6f && (i & 1) == 0) Put(o, FxShape.Dot, c.Glow, 3, 0, x, y + 14 * u, 1 - u / 0.6f);
                    continue;
                }
                float tall = (c.Big ? 32 : c.Form == HazardForm.Band ? 16 : 25) * (high ? 1 : 0.62f), grown = Out(Math.Min(1, u / 0.14f)), sink = u < 0.4f ? 1 : 1 - (u - 0.4f) / 0.6f;
                Put(o, FxShape.Shard, high ? c.Glow : c.Ramp, Even(tall * grown * sink), u < 0.12f ? 1 : 0, x, y + tall * grown * sink * 0.4f, 1, 90 + lean);
                // A pale flame on the tip of a tall one here and there, no more than that of the drowned.
                if (high && i % 5 == 0) Put(o, FxShape.Flame, FxRamp.Spirit, Even(9 * grown), (int)(t * 12 + i) & 3, x, y + tall * grown * sink * 0.85f + 4, 0.7f * Math.Min(1, 2.6f * (1 - u)));
            }
            if (bare) return SurgeSeconds;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(140, SurgeReach(c)), 0.6f * (1 - U(t, 0.05f, 0.35f)), middle.X, middle.Y, t < 0.07f ? 3 : 1);
            return SurgeSeconds;
        }

        static float TineAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? c.Progress : SurgeAshSeconds, left = c.Big ? 1 : 1 - U(t, 0.4f, life);
            int n = c.Shut == 1 ? 3 : Math.Min(SurgeAshPieces, 4 + SurgeCount(c, 700) / 4);
            for (int i = 0; i < n; i++)
            {
                float stays = (i + 0.5f) / n, fade = c.Big ? 1 : U(left, stays * 0.8f, stays * 0.8f + 0.2f);
                if (fade <= 0) continue;
                var (x, y, _, _, _) = TineSpot(c, i, n);
                if (i % 3 == 0) Put(o, FxShape.Shard, c.Glow, Even(9), 2, x, y + 2, 0.8f * fade, 70 + 140 * Rnd(c.Seed, i, 420));
                else Put(o, FxShape.Wisp, i % 6 == 1 ? FxRamp.Spirit : c.Ramp, 4, (int)(t * 6) + i, x + 2 * Sin(t * 150 + i * 50), y + 5 + 2 * Sin(t * 110 + i * 80), 0.75f * fade, 90);
            }
            var middle = c.Form == HazardForm.Band || c.Form == HazardForm.Cone ? SurgeAt(c, 0.5f, 0.5f) : default;
            if (left > 0.2f) FxLayers.Light(o, c.Glow, Math.Min(110, SurgeReach(c)), 0.22f * left, middle.X, middle.Y, 0);
            return life;
        }

        static bool CrownFx(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.CrownClaw: life = CrownClaw(c, t, o); return true;
                case BossFx.CrownRod: life = CrownRod(c, t, o); return true;
                case BossFx.CrownFork: life = CrownFork(c, t, o); return true;
                case BossFx.CrownBend: life = CrownBend(c, t, o); return true;
                case BossFx.CrownDash: life = CrownDash(c, t, o); return true;
                case BossFx.CrownMeet: life = CrownMeet(c, t, o); return true;
                case BossFx.CrownToe: life = CrownToe(c, t, o); return true;
                case BossFx.CrownSeat: life = CrownSeat(c, t, o); return true;
                case BossFx.CrownClose: life = CrownClose(c, t, o); return true;
                case BossFx.CrownHand: life = CrownHand(c, t, o); return true;
                case BossFx.CrownDrag: life = CrownDrag(c, t, o); return true;
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Tine: TineGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Tine: life = TineBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Tine: life = TineAsh(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
