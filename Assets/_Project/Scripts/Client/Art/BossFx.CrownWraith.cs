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
            const float run = 0.24f, life = 0.7f;
            float R = Math.Max(20, c.Size), wide = Math.Clamp(c.Width, 20, 200), rad = wide * MathF.PI / 180;
            int rows = Math.Clamp((int)(R / 30), 3, 10);
            for (int k = 0; k < rows; k++)
            {
                float far = R * (k + 0.6f) / rows, own = t - run * k / rows;
                if (own < 0 || own > 0.42f) continue;
                int n = Math.Clamp((int)(far * rad / 24), 1, 6);
                float up = Out(U(own, 0, 0.06f)), left = 1 - U(own, 0.16f, 0.42f), tall = Math.Min(38, 20 + 2.2f * k) * up * (0.35f + 0.65f * left);
                for (int i = 0; i < n; i++)
                {
                    float a = c.Dir + wide * ((i + 0.5f) / n - 0.5f) + ((k & 1) == 0 ? 1.5f : -1.5f), x = Cos(a) * far, y = Sin(a) * far;
                    Put(o, FxShape.Shard, c.Ramp, Even(tall), 1, x, y + tall * 0.35f, left, 90 - Cos(a) * 42);
                    // Broken floor at its foot as it comes.
                    if (own < 0.1f) Put(o, FxShape.Crescent, FxRamp.Gold, Even(16 + k), 80, x, y, 1 - own / 0.1f, a);
                    else if ((i + k) % 3 == 0) Put(o, FxShape.Dot, FxRamp.Gold, 3, i & 1, x + 8 * Sin(own * 700 + 90 * i), y + 60 * own, left);
                }
            }
            FxLayers.Light(o, c.Ramp, Math.Min(170, R * 0.8f), 0.7f * (1 - U(t, 0.08f, 0.45f)), Cos(c.Dir) * R * 0.5f, Sin(c.Dir) * R * 0.5f, 2);
            return life;
        }

        // The crown takes a stroke out of the dark and hands it down to the floor all round it: Size the circle.
        static float CrownRod(in BossContext c, float t, List<FxStamp> o)
        {
            const float up = 30, life = 0.95f;
            float R = Math.Max(16, c.Size), on = Math.Max(Flick(t), Flick(t - 0.2f));
            if (on > 0)
            {
                float lean = (Rnd(c.Seed + (int)(t * 25), 0, 402) - 0.5f) * 26;
                LongArc(o, t, lean, 170, 0, up, c.Seed, true, on, true, 9);
                for (int i = 0; i < 5; i++)
                {
                    float a = c.Dir + 36 + 72 * i + 14 * (Rnd(c.Seed + (int)(t * 25), i, 403) - 0.5f);
                    LongArc(o, t, 0, up, Cos(a) * R * 0.86f, Sin(a) * R * 0.86f, c.Seed + 7 * i, i % 2 == 0, on, false, 8);
                }
                Put(o, FxShape.Glint, FxRamp.Gold, Odd(35), 1, 0, up, on);
            }
            for (int ring = 0; ring < 2; ring++)
            {
                float p = U(t, 0.05f * ring, 0.35f + 0.05f * ring);
                if (p > 0 && p < 1) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(20 + 46 * Out(p)), 3 - ring, 0, up, 1 - p);
            }
            FxLayers.Light(o, FxRamp.Gold, Math.Min(180, R * 2.2f), Math.Max(on, 0.5f * (1 - U(t, 0, 0.6f))), 0, 0, 3);
            Teeth(o, t, 0.02f, 12, R * 0.8f, 30, c.Dir);
            Dust(o, t, 0.1f, life, R * 0.9f, 12, c.Seed);
            FxLayers.Shock(o, FxRamp.Gold, t, 0.02f, Math.Min(76, R), 0, 0, 0.34f, true);
            Crawl(o, t, 0.06f, 0.6f, R, 7, c.Seed);
            FxLayers.Embers(o, FxRamp.Gold, 8, t, 0.03f, R, c.Seed);
            return life;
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
            // Gold thrown up off the couple it struck.
            for (int i = 0; i < 4; i++)
            {
                float p = U(own, 0.02f * i, 0.45f + 0.02f * i), a = i * 137.5f + c.Dir, at = R * MathF.Sqrt((i + 0.4f) / 4) * 0.7f;
                if (p <= 0 || p >= 1) continue;
                Put(o, FxShape.Shard, FxRamp.Gold, Even(18 * Math.Min(1, p * 6)), i % 2, Cos(a) * at, Sin(a) * at + 22 * p * (1 - 0.6f * p), Math.Min(1, 2.5f * (1 - p)), 90 - Cos(a) * 24);
            }
            FxLayers.Light(o, FxRamp.Gold, R * 1.8f, 0.8f * (1 - U(own, 0, 0.4f)), 0, 0, 2);
            Teeth(o, own, 0, 8, R * 0.78f, 24, c.Dir, 0.2f);
            Dust(o, own, 0.08f, life - run, R * 0.85f, 9, c.Seed);
            FxLayers.Shock(o, FxRamp.Gold, own, 0, Math.Min(76, R), 0, 0, 0.3f, true);
            Crawl(o, own, 0.03f, 0.5f, R, 5, c.Seed);
            return life;
        }

        // The lance: three strands of lightning plaited down a line, gold along the middle of them. Size its length,
        // Width how wide, Dir its way. Big: it starts at the crown, which flares as it turns it aside.
        static float CrownBend(in BossContext c, float t, List<FxStamp> o)
        {
            const float race = 0.09f, life = 0.8f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 14, 90), dx = Cos(c.Dir), dy = Sin(c.Dir);
            float head = Out(U(t, 0, race)), body = 1 - U(t, 0.26f, 0.46f);
            int n = Math.Clamp((int)(L / 38), 2, 9);
            (float X, float Y) On(float along, int strand)
            {
                float off = W * 0.4f * Sin(along * L * 1.7f + strand * 120 + t * 260);
                return (dx * L * along - dy * off, dy * L * along + dx * off);
            }
            if (body > 0)
                for (int strand = 0; strand < 3; strand++)
                    for (int i = 0; i < n; i++)
                    {
                        float from = i / (float)n, to = Math.Min(head, (i + 1) / (float)n);
                        if (to <= from) break;
                        var (x0, y0) = On(from, strand);
                        var (x1, y1) = On(to, strand);
                        Arc(o, t, x0, y0, x1, y1, c.Seed + strand * 31 + i * 5, strand != 2, body, strand == 0);
                    }
            // Its core: one long pale streak that thins, gold at the end that struck the crown.
            if (t < 0.34f)
                for (int i = 0; i < n; i++)
                {
                    float along = (i + 0.5f) / n;
                    if (along > head) break;
                    Put(o, FxShape.Streak, FxRamp.Gold, 44, t < 0.14f ? 3 : t < 0.24f ? 2 : 1, dx * L * along, dy * L * along, 1 - U(t, 0.12f, 0.34f), c.Dir);
                }
            for (int i = 0; i < 8; i++)
            {
                float p = U(t, 0.1f + 0.02f * i, 0.55f + 0.03f * i), along = (i + 0.2f + 0.6f * Rnd(c.Seed, i, 404)) / 8, side = (i & 1) == 0 ? 1 : -1;
                if (p <= 0 || p >= 1) continue;
                float off = side * W * (0.25f + 0.45f * Out(p));
                Put(o, FxShape.Wisp, FxRamp.Spirit, 5, (int)(t * 10) + i, dx * L * along - dy * off, dy * L * along + dx * off + 12 * p, 0.95f * (1 - p * p), 90);
            }
            if (c.Big && t < 0.4f)
            {
                float p = t / 0.4f;
                Put(o, FxShape.Glint, FxRamp.Gold, Odd(49 * (1 - p)), 2, 0, 10, 1 - p);
                for (int ring = 0; ring < 2; ring++) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(24 + (36 + 26 * ring) * Out(p)), 3 - ring, 0, 10, 1 - p);
                for (int i = 0; i < 5; i++)
                {
                    float a = c.Dir + 180 + 38 * (i - 2);
                    Put(o, FxShape.Shard, FxRamp.Gold, 14, 1, Cos(a) * 40 * Out(p), Sin(a) * 40 * Out(p) + 10, 1 - p, a);
                }
            }
            FxLayers.Light(o, FxRamp.Gold, Math.Min(150, W * 2.4f), body, dx * L * 0.3f, dy * L * 0.3f, 2);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(150, W * 2.4f), body * head, dx * L * 0.8f, dy * L * 0.8f, 2);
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
                float along = (i + 0.5f) / n, own = t - race * along, p = own / 0.45f;
                if (own < 0 || p >= 1) continue;
                float x = dx * L * along, y = dy * L * along;
                for (int hem = 0; hem < 2; hem++)
                {
                    float turn = along * L * 3.2f + 180 * hem, off = W * 0.42f * Sin(turn), slant = 38 * Cos(turn);
                    Put(o, FxShape.Streak, hem == 0 ? FxRamp.Gold : c.Ramp, 26, p < 0.35f ? 3 : p < 0.65f ? 2 : 1, x - dy * off, y + dx * off, 1 - p, c.Dir + slant);
                    if (i % 4 == 2 * hem) Put(o, FxShape.Glint, FxRamp.Gold, Odd(13 * (1 - p)), 0, x - dy * off, y + dx * off + 14 * p, 1 - p);
                }
                float side = (i & 1) == 0 ? 5 : -5;
                Put(o, FxShape.Lump, FxRamp.Gold, 8, 4 + (i & 3), x - dy * side, y + dx * side, (1 - p) * 0.9f);
            }
            // The turn it ends on.
            float end = t - race;
            if (end > 0 && end < 0.34f)
            {
                float p = end / 0.34f;
                for (int i = 0; i < 6; i++)
                {
                    float a = 60 * i + 260 * Out(p), at = 10 + W * 0.3f * Out(p);
                    Put(o, FxShape.Crescent, FxRamp.Gold, Even(20), 90, dx * L + Cos(a) * at, dy * L + Sin(a) * at, 1 - p, a + 60);
                }
            }
            FxLayers.Light(o, c.Ramp, Math.Min(140, W * 1.8f), 0.7f * (1 - U(t, 0.05f, 0.45f)), dx * L / 2, dy * L / 2, 2);
            return life;
        }

        // Where a couple brushed shoulders the crown comes down turning: its teeth flung out round it in two arms of a whirl.
        // Size the circle, Dir the way they crossed.
        static float CrownMeet(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float R = Math.Clamp(c.Size, 24, 130);
            for (int arm = 0; arm < 2; arm++)
                for (int i = 0; i < 11; i++)
                {
                    float u = (i + 1) / 11f, own = t - 0.16f * u;
                    if (own < 0 || own > 0.4f) continue;
                    float a = c.Dir + 180 * arm + 250 * u + 90 * Out(own / 0.4f), at = R * 0.94f * u, left = 1 - U(own, 0.12f, 0.4f);
                    Put(o, FxShape.Shard, FxRamp.Gold, Even((14 + 18 * u) * (0.5f + 0.5f * left)), 1, Cos(a) * at, Sin(a) * at + 5, left, a + 70);
                    if (own < 0.12f) Put(o, FxShape.Crescent, i % 3 == 0 ? FxRamp.Gold : FxRamp.Gold, Even(18 + 10 * u), 80, Cos(a) * at, Sin(a) * at, 1 - own / 0.12f, a + 90);
                }
            if (t < 0.24f) Put(o, FxShape.Glint, FxRamp.Gold, Odd(49 * (1 - t / 0.24f)), 2, 0, 8, 1 - t / 0.24f);
            Teeth(o, t, 0.12f, 14, R * 0.86f, 24, c.Dir, 0.18f);
            FxLayers.Shock(o, FxRamp.Gold, t, 0.02f, Math.Min(76, R), 0, 0, 0.32f, true);
            Dust(o, t, 0.12f, life, R * 0.9f, 14, c.Seed);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(170, R * 1.7f), 0.85f * (1 - U(t, 0.12f, 0.6f)), 0, 0, 2);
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
            FxLayers.Shock(o, FxRamp.Gold, t, 0.04f, Math.Min(76, R), 0, 0, 0.3f, true);
            Dust(o, t, 0.1f, life, R * 0.9f, 10, c.Seed);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(150, R * 1.6f), 0.8f * (1 - U(t, 0.08f, 0.5f)), 0, 0, 2);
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
            for (int wave = 0; wave < 3; wave++)
            {
                float p = U(t, 0.09f * wave, 0.5f + 0.09f * wave);
                if (p <= 0 || p >= 1) continue;
                float at = I + 10 + (R - I) * Out(p) * (1 - 0.12f * wave);
                int n = 14 - 2 * wave;
                for (int i = 0; i < n; i++)
                {
                    float a = c.Dir + (i + 0.5f * wave) * 360f / n;
                    Put(o, FxShape.Crescent, wave == 1 ? FxRamp.Spirit : FxRamp.Gold, Even(22 + 26 * p), 90, Cos(a) * at, Sin(a) * at, Math.Min(1, 2 * (1 - p)), a);
                }
            }
            // The points of it thrown up as it bites the floor, leaning out from the safe place.
            float stood = 1 - U(t, 0.35f, 0.7f);
            for (int i = 0; i < 12 && stood > 0; i++)
            {
                float a = c.Dir + 15 + 30 * i, tall = 24 * Out(U(t, 0, 0.08f));
                Put(o, FxShape.Shard, FxRamp.Gold, Even(tall), i % 2, Cos(a) * (I + 9), Sin(a) * (I + 9) + 7, stood, 90 - Cos(a) * 34);
            }
            if (t < 0.4f) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(2 * I + 8), 3, 0, 0, 1 - t / 0.4f, 0, true);
            for (int i = 0; i < 6; i++)
            {
                if (!In(t, 0.04f * i, 0.04f * i + 0.2f)) continue;
                float a = c.Dir + 60 * i + 40 * Rnd(c.Seed, i, 406), at = I + (R - I) * (0.35f + 0.55f * Rnd(c.Seed, i, 407));
                LongArc(o, t, Cos(a) * at + 8, Sin(a) * at + 80, Cos(a) * at, Sin(a) * at, c.Seed + i, true, Flick(t - 0.04f * i), true, 8);
            }
            FxLayers.Light(o, FxRamp.Gold, Math.Min(150, I * 2.6f), 1 - U(t, 0.1f, 0.6f), 0, 0, 3);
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
                if (t < 0.35f) Put(o, FxShape.Lump, FxRamp.Soul, Even((c.Big ? 18 : 12) * (1 - t / 0.35f)), 4 + (i & 3), bx, by - 2, 1 - t / 0.35f);
            }
            float ring = U(t, 0, 0.4f);
            if (ring < 1) Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(Math.Min(158, 2 * R * (0.35f + 0.6f * Out(ring)))), ring < 0.5f ? 3 : 1, 0, 0, 1 - ring, 0, true);
            if (In(t, held, held + 0.24f)) FxLayers.Shock(o, FxRamp.Spirit, t, held, Math.Min(70, R * 0.7f), 0, 8, 0.24f);
            Crawl(o, t, 0.02f, c.Big ? 0.5f : 0.3f, R, c.Big ? 4 : 3, c.Seed);
            Souls(o, t, held, 3, R * 0.8f, c.Seed);
            FxLayers.Light(o, FxRamp.Spirit, Math.Min(180, R * 1.5f), 0.9f * (1 - U(t, 0.1f, 0.6f)), 0, 0, 2);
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
                    float far = near + (c.Size - near) * (first ? 0.88f : ring ? 0.3f : 0.46f);
                    return (Cos(a) * far, Sin(a) * far, -Cos(a) * 24, round, (place & 1) == 0);
                }
            }
        }

        static void TineGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Min(16, 6 + SurgeCount(c, 900) / 2);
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

        static float TineBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f;
            int n = SurgeCount(c);
            for (int i = 0; i < n; i++)
            {
                var (x, y, lean, when, high) = TineSpot(c, i, n);
                float u = (t - run * when) / 0.5f;
                if (u < 0 || u >= 1) continue;
                float tall = (c.Big ? 32 : 25) * (high ? 1 : 0.62f), grown = Out(Math.Min(1, u / 0.14f)), sink = u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f;
                Put(o, FxShape.Shard, high ? c.Glow : c.Ramp, Even(tall * grown * sink), u < 0.12f ? 1 : 0, x, y + tall * grown * sink * 0.4f, 1, 90 + lean);
                // A pale flame on the tip of a tall one here and there, no more than that of the drowned.
                if (high && i % 5 == 0) Put(o, FxShape.Flame, FxRamp.Spirit, Even(9 * grown), (int)(t * 12 + i) & 3, x, y + tall * grown * sink * 0.85f + 4, 0.7f * Math.Min(1, 2.6f * (1 - u)));
            }
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(190, SurgeReach(c) * 1.3f), 1 - U(t, 0.1f, 0.6f), middle.X, middle.Y, t < 0.07f ? 3 : 1);
            return SurgeSeconds;
        }

        static float TineAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? c.Progress : SurgeAshSeconds, left = c.Big ? 1 : 1 - U(t, 0.4f, life);
            int n = Math.Min(SurgeAshPieces, 5 + SurgeCount(c, 700) / 3);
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
