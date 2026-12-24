using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the cave warden's alone on its beats (Docs/Bosses.md 동굴 수호자): the floor heaving where a pillar is on its
    // way up, the pillar breaking out, the dust thrown off to both sides of one that falls, its foot working loose and
    // kicked back, the floor scoured under one that rolls, is hauled or swung, and the temple's
    // tiles thrown up under its fists. Dust, mossy stone and the pale gold of its core; never fire. The
    // pillars themselves are sprites (WardenArt.Beats.cs).
    static partial class BossEffects
    {
        // Where a pillar is coming (each frame): Progress how far, Size the mark's reach.
        static float WardenRising(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), R = Math.Max(20, Math.Min(46, c.Size)), up = p * p;
            FxLayers.Light(o, FxRamp.Gold, R * 2, 0.12f + 0.4f * up, 0, 0, 1);
            for (int i = 0; i < 6; i++)
            {
                float dir = i * 60 + 22 * Rnd(c.Seed, i, 81);
                int length = SkillFxArt.Step4(R * (0.5f + 0.4f * Rnd(c.Seed, i, 82)) * Out(p));
                if (length < 6) continue;
                Put(o, FxShape.Crack, FxRamp.Gold, length, SkillFxArt.SplitFrame(i + c.Seed, p > 0.75f ? 0 : p > 0.4f ? 1 : 2), Cos(dir) * length / 2, Sin(dir) * length / 2 * 0.8f, 0.9f, dir, true);
            }
            // The floor's slabs tipped up round the middle, shaking as it comes.
            float shake = p > 0.35f ? 1.2f * Sin(t * 2600) : 0;
            for (int i = 0; i < 8; i++)
            {
                float dir = i * 45 + 12, far = R * (0.34f + 0.16f * up), rise = U(p, 0.06f * (i % 4), 0.9f);
                int size = Even((8 + 7 * Rnd(c.Seed, i, 83)) * rise);
                if (size < 4) continue;
                Put(o, FxShape.Shard, FxRamp.MossStone, size, 2, Cos(dir) * far + ((i & 1) == 0 ? shake : -shake), Sin(dir) * far * 0.75f + size * 0.3f + 4 * up, 1, 90 - 38 * Cos(dir));
            }
            // Grit hopping off it, more and more.
            for (int i = 0; i < 9; i++)
            {
                float q = SkillFx.Frac(t * (1.6f + 0.5f * Rnd(c.Seed, i, 84)) + i * 0.23f);
                if (i > 2 + 7 * p) break;
                float dir = i * 137.5f, far = R * (0.2f + 0.65f * Rnd(c.Seed, i, 85));
                Put(o, FxShape.Chunk, FxRamp.MossStone, 3, 4 + (i & 3), Cos(dir) * far, Sin(dir) * far * 0.8f + 4 * (5 + 9 * p) * q * (1 - q), 0.9f);
            }
            return 1;
        }

        // It breaks out: the slabs thrown outward, dust rolling off all round.
        static float WardenBurstOut(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float R = Math.Max(20, Math.Min(56, c.Size));
            if (t < 0.12f) FxLayers.Light(o, FxRamp.Gold, R * 2.6f, 1 - t * 7, 0, 6, 2);
            FxLayers.Splits(o, FxRamp.MossStone, 6, t, 0, life, R, c.Seed);
            for (int i = 0; i < 10; i++)
            {
                float own = 0.42f + 0.2f * Rnd(c.Seed, i, 86), p = U(t, 0, own);
                if (p >= 1) continue;
                float dir = i * 36 + 16 * Rnd(c.Seed, i, 87), far = R * (0.4f + 0.95f * Out(p));
                Put(o, FxShape.Shard, FxRamp.MossStone, Even(9 + 7 * Rnd(c.Seed, i, 88)), 2, Cos(dir) * far, Sin(dir) * far * 0.75f + 4 * (14 + 10 * Rnd(c.Seed, i, 89)) * p * (1 - p), 1 - p * p * p, dir + 260 * p * ((i & 1) == 0 ? 1 : -1));
            }
            WardenDust(o, 9, t, 0.02f, R * 0.5f, R * 0.9f, c.Seed, 0, 360);
            FxLayers.Rubble(o, FxRamp.MossStone, 5, t, 0.03f, R * 0.8f, c.Seed + 2);
            return life;
        }

        // Low puffs rolling out over the floor from `from` pixels, `far` further, over a cone.
        static void WardenDust(List<FxStamp> o, int count, float t, float start, float from, float far, int seed, float toward, float cone, float cx = 0, float cy = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float p = U(t, start, start + 0.4f + 0.22f * Rnd(seed, i, 90));
                if (p <= 0 || p >= 1) continue;
                float dir = toward + ((i + Rnd(seed, i, 91)) / count - 0.5f) * cone, d = from + far * Out(p);
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(13 + 11 * p), Math.Min(3, (int)(p * 4)), cx + Cos(dir) * d, cy + Sin(dir) * d * 0.85f + 3 * p, 0.85f * (1 - p));
            }
        }

        // One that has come down along Dir: Size how far it reaches, Width how wide it is felt. The dust is shoved out from
        // under it to both sides, from the foot outward.
        static float WardenFell(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1f;
            float L = Math.Max(48, c.Size), half = Math.Max(16, c.Width / 2), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = Math.Clamp((int)(L / 24), 3, 9);
            if (t < 0.14f) FxLayers.Light(o, FxRamp.Dust, Math.Min(120, L * 0.6f), 0.9f - t * 6, dx * L / 2, dy * L / 2, 3);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, own = t - 0.09f * along;
                if (own < 0) continue;
                float x = dx * L * along, y = dy * L * along;
                Put(o, FxShape.Crack, FxRamp.Dust, SkillFxArt.Step4(28), SkillFxArt.SplitFrame(i + c.Seed, own < 0.3f ? 1 : 2), x, y, U(life - t, 0, 0.35f), c.Dir + 16 * (Rnd(c.Seed, i, 92) - 0.5f), true);
                float p = U(own, 0, 0.5f + 0.14f * Rnd(c.Seed, i, 93));
                if (p >= 1) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    float off = side * (9 + (half - 12) * Out(p));
                    Put(o, FxShape.Smoke, FxRamp.Dust, Even(17 + 13 * p), Math.Min(3, (int)(p * 4)), x - dy * off, y + dx * off + 4 * p, 0.9f * (1 - p * p));
                    float hop = 4 * (7 + 11 * Rnd(c.Seed + side, i, 94)) * p * (1 - p), flung = side * (6 + (half - 4) * (0.5f + 0.5f * Rnd(c.Seed + side, i, 95)) * p);
                    Put(o, FxShape.Chunk, FxRamp.MossStone, 3 + (i & 1) + (own < 0.2f ? 1 : 0), 4 + (i + side & 3), x - dy * flung + dx * 8 * p, y + dx * flung + dy * 8 * p + hop, 1 - p * p * p);
                }
            }
            // The edge of the blow, running out along both sides and gone.
            float reach = L * U(t, 0, 0.12f), edge = 1 - U(t, 0.1f, 0.3f);
            if (edge > 0)
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 4; i++)
                    {
                        float at = L * (i + 0.5f) / 4;
                        if (at > reach + 14) break;
                        Put(o, FxShape.Streak, FxRamp.Dust, Even(Math.Min(60, L / 4 - 4)), 2, dx * at - dy * side * half * 0.92f, dy * at + dx * side * half * 0.92f, 0.8f * edge, c.Dir);
                    }
            return life;
        }

        // The foot of one that lies, about to kick back along Dir (each frame): Progress how far.
        static float WardenHeel(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), half = Math.Max(16, c.Width / 2), dx = Cos(c.Dir), dy = Sin(c.Dir);
            FxLayers.Light(o, FxRamp.Gold, 40, 0.1f + 0.3f * p, 0, 0, 1);
            for (int i = 0; i < 10; i++)
            {
                if (i > 3 + 7 * p) break;
                float q = SkillFx.Frac(t * (1.9f + 0.4f * Rnd(c.Seed, i, 96)) + i * 0.31f), side = half * 0.7f * (2 * Rnd(c.Seed, i, 97) - 1) * q, far = (14 + 44 * p) * q;
                Put(o, (i & 1) == 0 ? FxShape.Chunk : FxShape.Smoke, (i & 1) == 0 ? FxRamp.MossStone : FxRamp.Dust, (i & 1) == 0 ? 4 : Even(8 + 8 * q), (i & 1) == 0 ? 4 + (i & 3) : Math.Min(3, (int)(q * 4)), dx * far - dy * side, dy * far + dx * side + 4 * 8 * q * (1 - q), 0.9f * (1 - q * q));
            }
            return 1;
        }

        // Kicked: the broken foot and all that lay round it hurled back along Dir, over Size and Width.
        static float WardenKick(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            float L = Math.Max(40, c.Size), half = Math.Max(16, c.Width / 2), dx = Cos(c.Dir), dy = Sin(c.Dir);
            if (t < 0.1f) FxLayers.Light(o, FxRamp.Gold, 80, 1 - t * 8, dx * 10, dy * 10, 2);
            for (int i = 0; i < 24; i++)
            {
                float p = U(t, 0.008f * (i % 5), 0.3f + 0.25f * Rnd(c.Seed, i, 98));
                if (p <= 0 || p >= 1) continue;
                float far = L * (0.3f + 0.7f * SkillFx.Frac(i * 0.618f)) * Out(p), aside = half * 0.95f * (2 * SkillFx.Frac(i * 0.382f + 0.2f) - 1) * (0.3f + 0.7f * Out(p));
                float x = dx * far - dy * aside, y = dy * far + dx * aside;
                Put(o, i % 4 == 0 ? FxShape.Shard : FxShape.Chunk, FxRamp.MossStone, i % 4 == 0 ? Even(9 + 6 * Rnd(c.Seed, i, 99)) : 3 + (i & 3), i % 4 == 0 ? 2 : 4 + (i & 3), x, y + 4 * (6 + 10 * Rnd(c.Seed, i, 100)) * p * (1 - p), 1 - p * p * p, c.Dir + 200 * p);
                if (i % 3 == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(14 + 12 * p), Math.Min(3, (int)(p * 4)), x * 0.85f, y * 0.85f, 0.85f * (1 - p));
            }
            for (int i = -2; i <= 2; i++)
            {
                float p = U(t, 0, 0.22f);
                if (p >= 1) break;
                float at = L * (0.25f + 0.6f * Out(p)), off = i * half * 0.4f;
                Put(o, FxShape.Streak, FxRamp.Dust, Even(34 * (1 - p) + 8), 2, dx * at - dy * off, dy * at + dx * off, 0.9f * (1 - p), c.Dir);
            }
            return life;
        }

        // The floor under one that rolled over it, lying along Dir: Size its length, Width the floor it scoured, Count which
        // side it came from (1 or -1).
        static float WardenGrind(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float L = Math.Max(48, c.Size), half = Math.Max(16, c.Width / 2), dx = Cos(c.Dir), dy = Sin(c.Dir), way = c.Count >= 0 ? 1 : -1;
            int n = Math.Clamp((int)(L / 22), 3, 10);
            for (int i = 0; i < n; i++)
            {
                float along = L * (i + 0.5f) / n, x = dx * along, y = dy * along;
                // Scores left square to it, one behind each drum.
                float off = -way * half * (0.15f + 0.5f * Rnd(c.Seed, i, 101));
                Put(o, FxShape.Streak, FxRamp.Dust, Even(half * 0.8f), 1 + (i & 1), x - dy * off, y + dx * off, 0.7f * U(life - t, 0, 0.5f), c.Dir + 90 * way, true);
                float p = U(t, 0, 0.42f + 0.16f * Rnd(c.Seed, i, 102));
                if (p >= 1) continue;
                float ahead = way * (8 + (half + 6) * Out(p)), behind = -way * half * (0.3f + 0.4f * p);
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(14 + 12 * p), Math.Min(3, (int)(p * 4)), x - dy * ahead, y + dx * ahead + 3 * p, 0.9f * (1 - p));
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(11 + 8 * p), Math.Min(3, 1 + (int)(p * 3)), x - dy * behind, y + dx * behind, 0.6f * (1 - p));
                Put(o, FxShape.Chunk, FxRamp.MossStone, 3 + (i & 1), 4 + (i & 3), x - dy * ahead * 1.1f, y + dx * ahead * 1.1f + 4 * 11 * p * (1 - p), 1 - p * p);
            }
            return life;
        }

        // A tuft of moss shaken off the stone, or a chip of it: hopping `high` pixels up on its way.
        static void MossBit(List<FxStamp> o, int i, float x, float y, float p, float high, int seed)
        {
            bool moss = i % 3 == 1;
            Put(o, moss ? FxShape.Chunk : FxShape.Shard, moss ? FxRamp.Moss : FxRamp.MossStone, moss ? 3 + (i & 1) : Even(7 + 7 * Rnd(seed, i, 111)), moss ? 4 + (i & 3) : 2, x, y + 4 * high * p * (1 - p), 1 - p * p * p, 300 * p * ((i & 1) == 0 ? 1 : -1) + i * 47);
        }

        // Hauled in along Dir (from its boss outward) over Size and Width: two furrows its ends left, and the dust it pushed
        // up at the feet of who pulls.
        static float WardenDragged(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float L = Math.Max(48, c.Size), half = Math.Max(14, c.Width / 2), dx = Cos(c.Dir), dy = Sin(c.Dir), fade = U(life - t, 0, 0.45f);
            int n = Math.Clamp((int)(L / 20), 3, 9);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < n; i++)
                {
                    float at = L * (i + 0.5f) / n, off = side * 11 + 2 * (Rnd(c.Seed + side, i, 112) - 0.5f);
                    Put(o, FxShape.Streak, FxRamp.Dust, Even(L / n + 5), 1, dx * at - dy * off, dy * at + dx * off, 0.75f * fade, c.Dir, true);
                    // Moss scraped off along them.
                    if ((i + side & 1) == 0) Put(o, FxShape.Chunk, FxRamp.Moss, 3, 4 + (i & 3), dx * at - dy * (off + 4 * side), dy * at + dx * (off + 4 * side), fade, 0, true);
                }
            for (int i = 0; i < 14; i++)
            {
                float p = U(t, 0.012f * (i % 6), 0.36f + 0.2f * Rnd(c.Seed, i, 113));
                if (p <= 0 || p >= 1) continue;
                float aside = (half - 4) * (2 * SkillFx.Frac(i * 0.618f) - 1), at = L * (0.85f * (1 - Out(p)) * SkillFx.Frac(i * 0.382f) + 0.04f);
                float x = dx * at - dy * aside, y = dy * at + dx * aside;
                if ((i & 1) == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(12 + 12 * p), Math.Min(3, (int)(p * 4)), x, y + 5 * p, 0.85f * (1 - p));
                else MossBit(o, i, x, y, p, 9, c.Seed);
            }
            return life;
        }

        // Swung about its foot over a wedge (Size its reach, Dir and Width its middle and how wide), Count which way round:
        // a rut for every drum, bent the way it went, and stones off the end of it.
        static float WardenSwung(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float R = Math.Max(48, c.Size), way = c.Count >= 0 ? 1 : -1, from = c.Dir - way * c.Width / 2, gone = U(t, 0, 0.14f), fade = U(life - t, 0, 0.4f);
            for (int ring = 0; ring < 4; ring++)
            {
                float r = R * (0.34f + 0.2f * ring);
                int n = Math.Clamp((int)(r * c.Width / 57 / 18), 3, 14);
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n;
                    if (u > gone) break;
                    float dir = from + way * c.Width * u;
                    Put(o, FxShape.Streak, ring == 3 ? FxRamp.MossStone : FxRamp.Dust, 20, ring == 3 && t < 0.2f ? 2 : 1, Cos(dir) * r, Sin(dir) * r, (0.35f + 0.5f * u) * fade, dir + 90, true);
                    if (ring != 3 || (i & 1) != 0) continue;
                    float p = U(t, 0.14f * u, 0.14f * u + 0.36f);
                    if (p <= 0 || p >= 1) continue;
                    Put(o, FxShape.Smoke, FxRamp.Dust, Even(13 + 13 * p), Math.Min(3, (int)(p * 4)), Cos(dir + way * 14 * p) * (r + 10 * p), Sin(dir + way * 14 * p) * (r + 10 * p) + 4 * p, 0.85f * (1 - p));
                }
            }
            for (int i = 0; i < 10; i++)
            {
                float u = (i + 0.5f) / 10, p = U(t, 0.14f * u, 0.14f * u + 0.3f + 0.16f * Rnd(c.Seed, i, 114));
                if (p <= 0 || p >= 1) continue;
                float dir = from + way * (c.Width * u + 26 * p), r = R * (0.72f + 0.25f * Out(p) * Rnd(c.Seed, i, 115) + 0.03f);
                MossBit(o, i, Cos(dir) * r, Sin(dir) * r, p, 10, c.Seed);
            }
            return life;
        }

        // One broken all along where it lies, its middle at the origin: Dir its way, Size its length. Big: by its boss's
        // fists; else it only crumbles.
        static float WardenShattered(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? 1.1f : 0.8f, L = Math.Max(40, c.Size), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = c.Big ? 26 : 12;
            if (c.Big && t < 0.12f)
                for (int i = -1; i <= 1; i++) FxLayers.Light(o, FxRamp.Gold, 60, 0.8f - 6 * t, dx * L * 0.33f * i, dy * L * 0.33f * i, 2);
            for (int i = 0; i < n; i++)
            {
                float at = L * ((i + 0.5f) / n - 0.5f), side = (i & 1) == 0 ? 1 : -1, p = U(t, 0.006f * (i % 7), 0.36f + 0.3f * Rnd(c.Seed, i, 116));
                float x = dx * at, y = dy * at;
                if (i % 4 == 0) Put(o, FxShape.Crack, FxRamp.Dust, 24, SkillFxArt.SplitFrame(i + c.Seed, t < 0.3f ? 1 : 2), x, y, 0.8f * U(life - t, 0, 0.4f), c.Dir + 60 * (Rnd(c.Seed, i, 117) - 0.5f), true);
                if (p <= 0 || p >= 1) continue;
                float far = side * ((c.Big ? 14 : 5) + (c.Big ? 30 : 12) * Rnd(c.Seed, i, 118)) * Out(p);
                MossBit(o, i, x - dy * far + dx * 6 * side * p, y + dx * far + dy * 6 * side * p, p, c.Big ? 17 : 6, c.Seed);
                if ((i & 1) == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(15 + 13 * p), Math.Min(3, (int)(p * 4)), x - dy * far * 0.6f, y + dx * far * 0.6f + 6 * p, 0.85f * (1 - p));
            }
            return life;
        }

        // The floor under its foot or its fists: the temple's own square tiles tipped up ring after ring, away from it, and
        // set down again. Size how far. Big: the gold of its core in every joint of them. Plain: the core itself bared.
        static float WardenQuake(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size), run = 0.26f + R / 900, life = run + 0.55f;
            FxRamp joint = c.Big ? FxRamp.Gold : FxRamp.Dust;
            if (t < 0.12f) FxLayers.Light(o, c.Big ? FxRamp.Gold : FxRamp.Dust, Math.Min(150, R * 0.8f), 1 - 7 * t, 0, 0, 3);
            int rings = Math.Clamp((int)(R / 26), 3, 8);
            for (int ring = 0; ring < rings; ring++)
            {
                float r = R * (ring + 0.8f) / (rings + 0.3f), own = t - run * r / R;
                if (own < 0) break;
                int n = Math.Min(6 + 3 * ring, 18);
                for (int i = 0; i < n; i++)
                {
                    float dir = 360f * (i + 0.5f * (ring & 1) + 0.3f * Rnd(c.Seed + ring, i, 119)) / n, x = Cos(dir) * r, y = Sin(dir) * r;
                    float p = U(own, 0, 0.32f);
                    if (p < 1)
                    {
                        float high = 4 * p * (1 - p);
                        // Its edge first, then lying flat again.
                        Put(o, FxShape.Shard, i % 5 == 3 ? FxRamp.Moss : FxRamp.MossStone, Even(10 + 6 * Rnd(c.Seed + ring, i, 120)), 2, x, y + 9 * high, 1, dir - 90 + 70 * high);
                        if ((i & 1) == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(10 + 10 * p), Math.Min(3, (int)(p * 4)), x + Cos(dir) * 8 * p, y + Sin(dir) * 8 * p, 0.7f * (1 - p));
                    }
                    if (i % 3 != ring % 3) continue;
                    float left = U(life - t, 0, 0.4f);
                    // The joints between them, square as they were laid.
                    Put(o, FxShape.Streak, joint, 16, c.Big ? 2 : 1, x, y, 0.8f * left, ((i + ring) & 1) * 90, true);
                    Put(o, FxShape.Streak, joint, 12, 1, x + 7, y - 5, 0.6f * left, ((i + ring + 1) & 1) * 90, true);
                }
            }
            if (c.Plain)
            {
                // The core, open for all to see: pale gold straight out of it, no flame.
                float open = U(t, 0, 0.1f) * U(life - t, 0, 0.5f), heart = 12;
                FxLayers.Light(o, FxRamp.Gold, 90, 0.9f * open, 0, heart, 2);
                for (int i = 0; i < 12; i++)
                {
                    float dir = 30 * i + 40 * t, far = 20 + (R * 0.4f) * Out(U(t, 0, 0.3f)) * (0.6f + 0.4f * (i & 1));
                    Put(o, FxShape.Streak, FxRamp.Holy, Even(far * 0.7f), (i & 1) == 0 ? 2 : 1, Cos(dir) * far * 0.6f, heart + Sin(dir) * far * 0.6f, 0.7f * open, dir);
                }
            }
            return life;
        }

        // Up on one that lies there while the floor is about to shake (each frame): Dir its way, Size its length, its middle
        // at the origin, Progress how far the mark is. A pale gold edge, and motes rising off it.
        static float WardenHaven(in BossContext c, float t, List<FxStamp> o)
        {
            float L = Math.Max(40, c.Size), half = Math.Max(10, c.Width / 2), dx = Cos(c.Dir), dy = Sin(c.Dir), beat = 0.5f + 0.5f * Sin(t * 520), show = U(c.Progress, 0, 0.2f);
            for (int i = -1; i <= 1; i++) FxLayers.Light(o, FxRamp.Gold, 52, (0.34f + 0.16f * beat) * show, dx * L * 0.32f * i, dy * L * 0.32f * i, 1);
            // Gold running along both its sides toward its head, and across its two ends: this much of the floor is out of it.
            int n = Math.Max(3, (int)(L / 22));
            float step = L / n, run = SkillFx.Frac(t * 1.6f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < n; i++)
                {
                    float at = Math.Min(L * 0.5f - step * 0.4f, step * (i + run) - L * 0.5f);
                    Put(o, FxShape.Streak, FxRamp.Gold, Even(step - 5), 3, dx * at - dy * side * half, dy * at + dx * side * half, (0.8f + 0.2f * beat) * show, c.Dir);
                }
                for (int i = -1; i <= 1; i += 2)
                    Put(o, FxShape.Streak, FxRamp.Gold, Even(half * 0.9f), 3, dx * side * L * 0.5f - dy * i * half * 0.55f, dy * side * L * 0.5f + dx * i * half * 0.55f, (0.8f + 0.2f * beat) * show, c.Dir + 90 * i);
            }
            for (int i = 0; i < 7; i++)
            {
                float q = SkillFx.Frac(t * 0.9f + i * 0.37f), at = L * (SkillFx.Frac(i * 0.618f) - 0.5f);
                Put(o, FxShape.Chunk, FxRamp.Gold, 3, 4, dx * at, dy * at + 4 + 16 * q, (1 - q) * show);
            }
            return 1;
        }

        static bool WardenWorks(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.WardenRising: life = WardenRising(c, t, o); return true;
                case BossFx.WardenBurstOut: life = WardenBurstOut(c, t, o); return true;
                case BossFx.WardenFell: life = WardenFell(c, t, o); return true;
                case BossFx.WardenHeel: life = WardenHeel(c, t, o); return true;
                case BossFx.WardenKick: life = WardenKick(c, t, o); return true;
                case BossFx.WardenGrind: life = WardenGrind(c, t, o); return true;
                case BossFx.WardenDragged: life = WardenDragged(c, t, o); return true;
                case BossFx.WardenSwung: life = WardenSwung(c, t, o); return true;
                case BossFx.WardenShattered: life = WardenShattered(c, t, o); return true;
                case BossFx.WardenQuake: life = WardenQuake(c, t, o); return true;
                case BossFx.WardenHaven: life = WardenHaven(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
