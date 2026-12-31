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
            WardenDust(o, 7, t, 0.02f, R * 0.85f, R * 0.55f, c.Seed, 0, 360);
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
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(11 + 7 * p), Math.Min(3, 1 + (int)(p * 3)), cx + Cos(dir) * d, cy + Sin(dir) * d * 0.85f + 2 * p, 0.7f * (1 - p));
            }
        }

        // One that has come down along Dir: Size how far it reaches, Width how wide it is felt. The dust is shoved out from
        // under it to both sides, from the foot outward.
        static float WardenFell(in BossContext c, float t, List<FxStamp> o)
        {
            // The splits stay a while after the small stones have settled.
            const float life = 1.5f;
            float L = Math.Max(48, c.Size), half = Math.Max(16, c.Width / 2), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = Math.Clamp((int)(L / 24), 3, 9);
            if (t < 0.14f) FxLayers.Light(o, FxRamp.Dust, Math.Min(120, L * 0.6f), 0.9f - t * 6, dx * L / 2, dy * L / 2, 3);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, own = t - 0.09f * along;
                if (own < 0) continue;
                float x = dx * L * along, y = dy * L * along;
                Put(o, FxShape.Crack, FxRamp.Dust, SkillFxArt.Step4(28), SkillFxArt.SplitFrame(i + c.Seed, own < 0.3f ? 1 : 2), x, y, U(life - t, 0, 0.6f), c.Dir + 16 * (Rnd(c.Seed, i, 92) - 0.5f), true);
                float p = U(own, 0, 0.5f + 0.14f * Rnd(c.Seed, i, 93));
                if (p >= 1) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    // Low, two small puffs side by side, from the edge of the stone out past the mark: its middle is left clear.
                    float off = side * (half * 0.6f + half * 0.55f * Out(p)), lie = 6 * ((i & 1) == 0 ? 1 : -1);
                    Put(o, FxShape.Smoke, FxRamp.Dust, Even(11 + 6 * p), Math.Min(3, 1 + (int)(p * 3)), x - dy * off + dx * lie, y + dx * off + dy * lie + 2 * p, 0.65f * (1 - p));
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
                if (i % 5 == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(10 + 7 * p), Math.Min(3, 1 + (int)(p * 3)), x * 0.85f, y * 0.85f, 0.6f * (1 - p));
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
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(11 + 7 * p), Math.Min(3, 1 + (int)(p * 3)), x - dy * ahead, y + dx * ahead + 3 * p, 0.65f * (1 - p));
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
                if ((i & 1) == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(9 + 7 * p), Math.Min(3, 1 + (int)(p * 3)), x, y + 4 * p, 0.6f * (1 - p));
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
                    Put(o, FxShape.Smoke, FxRamp.Dust, Even(10 + 7 * p), Math.Min(3, 1 + (int)(p * 3)), Cos(dir + way * 14 * p) * (r + 14 * p), Sin(dir + way * 14 * p) * (r + 14 * p) + 3 * p, 0.6f * (1 - p));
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
                        if (i % 4 == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(8 + 5 * p), Math.Min(3, 1 + (int)(p * 3)), x + Cos(dir) * 8 * p, y + Sin(dir) * 8 * p, 0.55f * (1 - p));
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

        // The floor split from one point in many ways, out to the edge of the blow (Size): the bright broken face of the
        // stone in the middle, gold run out along each split to its end and gone, the big pieces thrown first.
        static float WardenCleft(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f;
            float R = Math.Max(48, c.Size), run = Out(U(t, 0, 0.16f)), left = U(life - t, 0, 0.6f), gold = 1 - U(t, 0.16f, 0.55f);
            if (t < 0.14f) FxLayers.Light(o, FxRamp.Gold, Math.Min(130, R * 0.8f), 1 - 6 * t, 0, 0, 3);
            const int ways = 7;
            int steps = Math.Clamp((int)(R / 24), 2, 5);
            for (int i = 0; i < ways; i++)
            {
                float dir = (360f * i + 90 * Rnd(c.Seed, i, 121)) / ways, x = 0, y = 0, bent = dir;
                for (int k = 0; k < steps; k++)
                {
                    bent = dir + 34 * (Rnd(c.Seed + i, k, 122) - 0.5f);
                    float step = R * 0.94f / steps, mx = x + Cos(bent) * step / 2, my = y + Sin(bent) * step / 2;
                    x += Cos(bent) * step;
                    y += Sin(bent) * step;
                    if ((k + 0.5f) / steps > run) break;
                    Put(o, FxShape.Crack, FxRamp.Dust, SkillFxArt.Step4(step * 1.15f), SkillFxArt.SplitFrame(i + k, 1), mx, my, left, bent, true);
                    if (gold > 0 && (k + 1f) / steps > 1 - gold * 1.2f) Put(o, FxShape.Streak, FxRamp.Gold, Even(step), k == 0 ? 2 : 1, mx, my, 0.9f * gold, bent, true);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                float turned = 72 * i + 50 * Rnd(c.Seed, i, 125), off = 6 + 5 * Rnd(c.Seed, i, 126);
                Put(o, FxShape.Shard, t < 0.22f ? FxRamp.Dust : FxRamp.MossStone, Even(8 + 7 * Rnd(c.Seed, i, 127)), t < 0.22f ? 3 : 2, off * Cos(turned), off * 0.7f * Sin(turned) + 2, left, turned + 70 * Rnd(c.Seed, i, 128));
            }
            for (int i = 0; i < 18; i++)
            {
                bool big = i < 6;
                float start = big ? 0 : 0.08f + 0.1f * Rnd(c.Seed, i, 123), p = U(t, start, start + (big ? 0.5f : 0.34f));
                if (p <= 0 || p >= 1) continue;
                float dir = i * 137.5f, far = R * (big ? 0.75f : 0.35f + 0.5f * Rnd(c.Seed, i, 124)) * Out(p), hop = 4 * (big ? 15 : 8) * p * (1 - p);
                Put(o, big ? FxShape.Shard : FxShape.Chunk, i % 5 == 4 ? FxRamp.Moss : FxRamp.MossStone, big ? 16 : 4, big ? 2 : 4 + (i & 3), Cos(dir) * far, Sin(dir) * far * 0.85f + hop, 1 - p * p * p, dir + 220 * p);
            }
            return life;
        }

        // The floor beaten thin and wide: grit hopping a hand high in one line after another, no slab and no split.
        static float WardenHum(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.4f, life = 0.75f;
            float R = Math.Max(48, c.Size);
            for (int ring = 0; ring < 4; ring++)
            {
                float r = R * (0.2f + 0.24f * ring), s = r / R, own = t - run * (1 - (float)Math.Sqrt(Math.Max(0, 1 - s))), p = U(own, 0, 0.26f);
                if (own < 0 || p >= 1) continue;
                int n = 8 + 4 * ring;
                for (int i = 0; i < n; i++)
                {
                    float dir = 360f * (i + 0.5f * (ring & 1)) / n;
                    Put(o, FxShape.Chunk, FxRamp.MossStone, 3, 4 + (i & 3), Cos(dir) * r, Sin(dir) * r + 4 * 5 * p * (1 - p), 0.9f * (1 - p * p));
                }
            }
            return life;
        }

        // Stone dust let go of the roof by the blow: thin threads straight down over the blow's round, pale at the top and
        // going out from the top down, a ring of grit where each comes to the floor.
        static float WardenSift(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float R = Math.Max(40, c.Size);
            int n = Math.Clamp((int)(R / 14), 5, 11);
            for (int i = 0; i < n; i++)
            {
                float dir = i * 137.5f, far = R * 0.92f * (float)Math.Sqrt((i + 0.5f) / n), x = Cos(dir) * far, y = Sin(dir) * far, start = 0.03f * (i % 5), own = t - start;
                if (own < 0) continue;
                float fall = U(own, 0, 0.16f), gone = U(own, 0.16f, 0.5f), tall = 44;
                for (int k = 0; k < 3; k++)
                {
                    float up = tall * (k + 0.5f) / 3;
                    if (1 - fall > up / tall + 0.4f || 1 - gone < up / tall) continue;
                    Put(o, FxShape.Streak, k == 0 ? FxRamp.Gold : FxRamp.Dust, 16, k == 0 ? 2 : 1, x, y + up, 0.8f * (1 - gone), 90);
                }
                float p = U(own, 0.12f, 0.45f);
                if (p > 0 && p < 1)
                    for (int side = -1; side <= 1; side += 2)
                        Put(o, FxShape.Chunk, FxRamp.MossStone, 3, 4 + (i & 3), x + side * 9 * Out(p), y + 4 * 5 * p * (1 - p), 1 - p * p);
            }
            return life;
        }

        // Its arm gone round over a wedge: a thin bright edge at the reach of the fist that goes out behind it at once, chips
        // and moss flung on along the way it went, small ones after.
        static float WardenArm(in BossContext c, float t, List<FxStamp> o)
        {
            const float sweep = 0.12f, life = 0.72f;
            float R = c.Size, wide = Math.Clamp(c.Width, 20, 300), half = wide / 2, swept = U(t, 0, sweep);
            if (t < 0.24f)
                for (int i = 0; i < 16; i++)
                {
                    float u = (i + 0.5f) / 16;
                    if (u > swept) break;
                    float old = swept * sweep - u * sweep + Math.Max(0, t - sweep), fade = 1 - U(old, 0.02f, 0.11f);
                    if (fade <= 0) continue;
                    float dir = c.Dir - half + wide * u;
                    Put(o, FxShape.Streak, old < 0.03f ? FxRamp.Holy : FxRamp.MossStone, Even(R * wide / 57.3f / 16 + 4), old < 0.03f ? 3 : 2, Cos(dir) * R * 0.95f, Sin(dir) * R * 0.95f, fade, dir + 90);
                    if (old < 0.05f) Put(o, FxShape.Streak, FxRamp.Dust, Even(R * wide / 57.3f / 20), 1, Cos(dir) * R * 0.8f, Sin(dir) * R * 0.8f, 0.7f * fade, dir + 90);
                }
            for (int i = 0; i < 22; i++)
            {
                float u = (i + 0.5f) / 22, p = U(t, sweep * u, sweep * u + 0.28f + 0.2f * Rnd(c.Seed, i, 125));
                if (p <= 0 || p >= 1) continue;
                float at = c.Dir - half + wide * u, r = R * (0.62f + 0.32f * Rnd(c.Seed, i, 126)), on = 46 * Out(p);
                // Straight on along the tangent, as they leave the fist.
                float x = Cos(at) * r + Cos(at + 90) * on, y = Sin(at) * r + Sin(at + 90) * on;
                if (i % 3 == 0) MossBit(o, i, x, y, p, 8, c.Seed);
                else Put(o, FxShape.Chunk, i % 3 == 1 ? FxRamp.Moss : FxRamp.MossStone, 3, 4 + (i & 3), x, y + 4 * 5 * p * (1 - p), 1 - p * p);
            }
            WardenDust(o, 6, t, 0.03f, R * 0.95f, 14, c.Seed, c.Dir, wide);
            return life;
        }

        // Where one broke up out of the floor on its way (Size how wide): splits round it that glow orange and cool one after
        // another, and, over Width along Dir, the low split that runs on to where the next will come.
        static float WardenSeam(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.6f;
            float R = Math.Max(16, c.Size), left = U(life - t, 0, 0.7f), cool = U(t, 0.2f, 1.5f);
            var ramp = cool < 0.5f ? FxRamp.Fire : cool < 0.95f ? FxRamp.Gold : FxRamp.Dust;
            for (int i = 0; i < 6; i++)
            {
                float dir = 60 * i + 30 * Rnd(c.Seed, i, 127);
                Put(o, FxShape.Crack, ramp, SkillFxArt.Step4(R * 0.8f), SkillFxArt.SplitFrame(i, cool < 0.4f ? 0 : 1), Cos(dir) * R * 0.62f, Sin(dir) * R * 0.62f, (1 - 0.45f * cool) * left, dir, true);
            }
            int n = Math.Min(8, (int)(c.Width / 18));
            float run = U(t, 0.05f, 0.4f);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n;
                if (u > run) break;
                float far = R + (c.Width - R) * u, off = 5 * (Rnd(c.Seed, i, 128) - 0.5f);
                Put(o, FxShape.Crack, i == (int)(run * n) - 1 && run < 1 ? FxRamp.Gold : FxRamp.Dust, 20, SkillFxArt.SplitFrame(i + 2, 1), Cos(c.Dir) * far - Sin(c.Dir) * off, Sin(c.Dir) * far + Cos(c.Dir) * off, 0.85f * left, c.Dir + 24 * (Rnd(c.Seed, i, 129) - 0.5f), true);
            }
            return life;
        }

        // Up on one that lies there while the floor is about to shake (each frame): Dir its way, Size its length, its middle
        // at the origin, Progress how far the mark is. A gold edge running round it, and motes rising off it. Not to be thinned:
        // cut down to its corners it no longer told that it is safe there (the owner, 2026-12-31).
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

        // Five stones going slowly round over its head, those behind it darker and smaller.
        static float WardenDazed(in BossContext c, float t, List<FxStamp> o)
        {
            for (int i = 0; i < 5; i++)
            {
                float turn = t * 130 + i * 72, near = -Sin(turn);
                int size = i % 2 == 0 ? near > 0 ? 6 : 5 : near > 0 ? 5 : 4;
                Put(o, FxShape.Chunk, i == 1 ? FxRamp.MossStone : FxRamp.Dust, size, 4 + (i & 3), Cos(turn) * 15 * Out(c.Progress), Sin(turn) * 5 + 2 * Sin(turn * 2 + i * 50), near > -0.2f ? 1 : 0.6f);
            }
            return 1;
        }

        // The core's last light: it drops from the chest to the floor, spreads thin under the feet and goes out.
        static float WardenEbbs(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            float down = U(t, 0, 0.45f), gone = 1 - U(t, 0.4f, life);
            FxLayers.Light(o, FxRamp.Gold, Even(Math.Max(10, c.Size * (0.7f + 0.9f * down))), 0.75f * gone, 0, 17 * (1 - down * down), 1);
            for (int i = 0; i < 6; i++)
            {
                float dir = 20 + i * 60 + 24 * Rnd(c.Seed, i, 101), from = U(t, 0.3f, 0.6f), length = SkillFxArt.Step4(c.Size * (0.4f + 0.4f * Rnd(c.Seed, i, 102)) * from);
                if (length < 6) continue;
                Put(o, FxShape.Crack, FxRamp.Gold, (int)length, SkillFxArt.SplitFrame(i + c.Seed, t > 0.8f ? 2 : t > 0.6f ? 1 : 0), Cos(dir) * length / 2, Sin(dir) * length / 2 * 0.7f, gone, dir, true);
            }
            return life;
        }

        // It has come apart: dust rolling away from the edge of the heap, low and to all sides, and a few big stones that
        // hop once on their way out and lie there.
        static float WardenHeap(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.9f;
            float R = c.Size;
            WardenDust(o, 16, t, 0.02f, R * 0.75f, R * 1.1f, c.Seed, 0, 360);
            WardenDust(o, 8, t, 0.16f, R * 0.85f, R * 0.8f, c.Seed + 5, 22, 360);
            for (int i = 0; i < 9; i++)
            {
                float p = U(t, 0.03f * (i % 3), 0.34f + 0.16f * Rnd(c.Seed, i, 103)), dir = i * 40 + 22 * Rnd(c.Seed, i, 104), far = R * (0.55f + (0.35f + 0.6f * Rnd(c.Seed, i, 105)) * Out(p));
                float hop = p < 0.65f ? 4 * 13 * (p / 0.65f) * (1 - p / 0.65f) : 4 * 3 * ((p - 0.65f) / 0.35f) * (1 - (p - 0.65f) / 0.35f);
                int size = 5 + (i * 5 & 3);
                Put(o, FxShape.Shadow, FxRamp.Dust, Even(size + 2), 0, Cos(dir) * far, Sin(dir) * far * 0.75f - size / 2f, 0.6f * U(life - t, 0, 0.5f), 0, true);
                Put(o, FxShape.Chunk, FxRamp.MossStone, size, 4 + (i & 3), Cos(dir) * far, Sin(dir) * far * 0.75f + hop, U(life - t, 0, 0.5f));
            }
            return life;
        }

        // Its strain, at its core (each frame): short lines of light in the joints of its chest and of the shoulder on the side
        // of Dir, in the colour of what it is about to do (Ramp), brighter with Progress. The stone round them stays stone.
        static float WardenStrain(in BossContext c, float t, List<FxStamp> o)
        {
            float p = c.Progress, beat = 0.75f + 0.25f * Sin(t * 900), side = Cos(c.Dir);
            FxLayers.Light(o, c.Ramp, Even(22 + 12 * p), 0.55f * p * beat, 0, 0, 2);
            float lead = Math.Abs(side) < 0.4f ? 0 : side > 0 ? 1 : -1;
            for (int i = 0; i < 7; i++)
            {
                if (p < 0.12f * i) continue;
                bool shoulder = i > 3;
                float x = shoulder ? (lead == 0 ? (i & 1) == 0 ? 15 : -15 : lead * (11 + 3 * (i - 4))) : 9 * Cos(90 * i + 45), y = shoulder ? 9 - 4 * (i - 4) : 7 * Sin(90 * i + 45);
                Put(o, FxShape.Streak, c.Ramp, shoulder ? 8 : 6, 2, x, y, (0.5f + 0.5f * p) * beat, shoulder ? 90 + 25 * (i - 5) : 90 * i + 45);
            }
            return 1;
        }

        // Where it has just run over (Size along Dir, its feet Width apart): two ruts side by side. Where it stopped (Big):
        // the same ones deep and long, the floor broken up at their end and a heap of it pushed up in front.
        static float WardenGouge(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? 2.8f : 1.5f, L = Math.Max(16, c.Size), dx = Cos(c.Dir), dy = Sin(c.Dir), fade = U(life - t, 0, c.Big ? 0.9f : 0.7f);
            int n = Math.Clamp((int)(L / 18), 1, 6);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < n; i++)
                {
                    float at = -L * (i + 0.5f) / n, off = side * c.Width / 2 + 2 * (Rnd(c.Seed + side, i, 131) - 0.5f);
                    Put(o, FxShape.Streak, FxRamp.Smoke, Even(L / n + 6), 1, dx * at - dy * off, dy * at + dx * off, 0.95f * fade, c.Dir, true);
                    Put(o, FxShape.Streak, FxRamp.Smoke, Even(L / n + 6), 1, dx * at - dy * (off - side), dy * at + dx * (off - side), 0.95f * fade, c.Dir, true);
                    Put(o, FxShape.Streak, FxRamp.Dust, Even(L / n + 3), 2, dx * at - dy * (off + 2 * side), dy * at + dx * (off + 2 * side), 0.9f * fade, c.Dir, true);
                    if ((i + side & 1) == 0) Put(o, FxShape.Chunk, FxRamp.MossStone, 3 + (i & 1), 4 + (i & 3), dx * at - dy * (off + 6 * side), dy * at + dx * (off + 6 * side), fade, 0, true);
                }
            if (!c.Big) return life;
            for (int i = 0; i < 3; i++)
                Put(o, FxShape.Crack, FxRamp.Dust, SkillFxArt.Step4(30), SkillFxArt.SplitFrame(i, 1), dx * 14 + Cos(c.Dir + 45 * (i - 1)) * 12, dy * 14 + Sin(c.Dir + 45 * (i - 1)) * 12, fade, c.Dir + 45 * (i - 1), true);
            for (int i = 0; i < 9; i++)
            {
                float p = U(t, 0, 0.22f + 0.1f * Rnd(c.Seed, i, 132)), across = (i - 4) * 5.5f, far = 8 + (12 - 0.35f * Math.Abs(across)) * Out(p) + 5 * Rnd(c.Seed, i, 133), hop = 4 * (5 + 6 * Rnd(c.Seed, i, 134)) * p * (1 - p);
                Put(o, i % 3 == 1 ? FxShape.Chunk : FxShape.Shard, i % 4 == 3 ? FxRamp.Moss : FxRamp.MossStone, i % 3 == 1 ? 4 : Even(9 + 5 * Rnd(c.Seed, i, 135)), i % 3 == 1 ? 4 + (i & 3) : 2, dx * far - dy * across, dy * far + dx * across + hop, fade, i * 47 + 90 * p, p >= 1);
            }
            return life;
        }

        // It calls (each frame), at its feet, Size how far off they will come up: violet down from its chest through the moss in
        // its joints and out along the floor three ways; where each ends the floor goes wet and starts to throw drops.
        static float WardenCalls(in BossContext c, float t, List<FxStamp> o)
        {
            float p = c.Progress, down = U(p, 0, 0.25f), run = U(p, 0.2f, 0.65f), wet = U(p, 0.55f, 0.9f), beat = 0.8f + 0.2f * Sin(t * 700);
            for (int i = 0; i < 4; i++)
                if (down > i * 0.25f) Put(o, FxShape.Streak, FxRamp.Violet, 7, 2, (i & 1) == 0 ? -3 : 3, 20 - 5 * i, beat * (1 - 0.4f * run), 90 + ((i & 1) == 0 ? 25 : -25));
            FxLayers.Light(o, FxRamp.Violet, 22, 0.5f * beat * (1 - 0.5f * run), 0, 21, 2);
            const int steps = 5;
            for (int way = 0; way < 3; way++)
            {
                float dir = 30 + 120 * way, x = 0, y = 0, step = c.Size / steps;
                for (int k = 0; k < steps; k++)
                {
                    float bent = dir + 26 * (Rnd(way + 3, k, 136) - 0.5f), mx = x + Cos(bent) * step / 2, my = y + Sin(bent) * step / 2;
                    x += Cos(bent) * step;
                    y += Sin(bent) * step;
                    if (run * steps < k + 0.3f) break;
                    bool head = run * steps < k + 1.5f;
                    Put(o, FxShape.Crack, FxRamp.Violet, SkillFxArt.Step4(step * 1.2f), SkillFxArt.SplitFrame(way + k, head ? 0 : 1), mx, my, head ? beat : 0.8f, bent, true);
                    Put(o, FxShape.Streak, FxRamp.Violet, Even(step * 0.9f), head ? 2 : 1, mx, my, (head ? 1 : 0.6f) * beat, bent, true);
                    if ((k + way & 1) == 0) Put(o, FxShape.Chunk, FxRamp.Moss, 3, 4 + (k & 3), mx - Sin(bent) * 5, my + Cos(bent) * 5, 0.9f, 0, true);
                }
                if (wet <= 0) continue;
                float ex = Cos(dir) * c.Size, ey = Sin(dir) * c.Size;
                FxLayers.Light(o, FxRamp.Violet, Even(12 + 16 * wet), 0.75f * beat, ex, ey, 2);
                Put(o, FxShape.Glint, FxRamp.Violet, 10, 1 + ((int)(t * 12) & 1), ex, ey, wet);
                for (int i = 0; i < 4; i++)
                {
                    float q = SkillFx.Frac(t * 2.6f + i * 0.27f + way * 0.13f), aside = 9 * (i - 1.5f);
                    Put(o, FxShape.Dot, FxRamp.Heal, 2 + (i & 1), 1, ex + aside * q, ey + 4 * 9 * q * (1 - q), wet * (1 - q * q));
                }
            }
            return 1;
        }

        // One of them comes up: drops of slime thrown out low all round, a point of violet over it, the floor wet after.
        static float WardenPlop(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float p = U(t, 0, 0.42f);
            for (int i = 0; i < 5; i++)
                Put(o, FxShape.Blob, FxRamp.Heal, Even(8 + 3 * (i & 1)), 3, 7 * Cos(72 * i), 3.5f * Sin(72 * i) - 2, 0.55f * U(life - t, 0, 0.5f), 0, true);
            if (t < 0.22f) Put(o, FxShape.Glint, FxRamp.Violet, 16, 1 + (int)(t * 12), 0, 7, 1 - t * 3);
            for (int i = 0; i < 15 && p < 1; i++)
            {
                float dir = i * 137.5f, far = (12 + 10 * Rnd(c.Seed, i, 137)) * Out(p);
                Put(o, i % 3 == 0 ? FxShape.Blob : FxShape.Dot, i % 4 == 1 ? FxRamp.Violet : FxRamp.Heal, i % 3 == 0 ? 6 : 2, i % 3 == 0 ? 2 : 1, Cos(dir) * far, Sin(dir) * far * 0.55f + 4 * (7 + 6 * Rnd(c.Seed, i, 138)) * p * (1 - p), 1 - p * p);
            }
            return life;
        }

        // Which of a trail it is (each frame): as many small stones as go before it and one, on the side the next lies (Dir),
        // each a step nearer to that; gold on them when it is the one about to come.
        static float WardenPeg(in BossContext c, float t, List<FxStamp> o)
        {
            float dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = Math.Clamp(c.Count, 1, 4);
            for (int i = 0; i < n; i++)
            {
                float aside = 7 * (i - (n - 1) / 2f), back = 2.5f * Math.Abs(i - (n - 1) / 2f), x = dx * (c.Size * 0.72f - back) - dy * aside, y = dy * (c.Size * 0.72f - back) + dx * aside;
                Put(o, FxShape.Chunk, FxRamp.MossStone, 5, 4 + (i & 3), x, y, 1);
                if (n == 1) Put(o, FxShape.Chunk, FxRamp.Gold, 3, 4, x, y + 1, 0.7f + 0.3f * Sin(t * 800));
            }
            return 1;
        }

        // A foot about to come down there (each frame): a thin thread of light over its mark that goes out from the top down
        // as Progress runs, and grit falling down along it at the last.
        static float WardenLooms(in BossContext c, float t, List<FxStamp> o)
        {
            float p = c.Progress, top = 52 * (1 - p);
            for (float y = 6; y < top; y += 9) Put(o, FxShape.Streak, FxRamp.Gold, 10, 1, 0, y, 0.55f + 0.35f * p, 90);
            if (top > 6) Put(o, FxShape.Dot, FxRamp.Gold, 4, 1, 0, top, 0.9f);
            for (int i = 0; i < 5; i++)
            {
                float q = SkillFx.Frac(t * 1.7f + i * 0.21f);
                Put(o, FxShape.Chunk, FxRamp.MossStone, 3, 4 + (i & 3), 5 * (i - 2), 40 * (1 - q), p * (1 - q * q));
            }
            return 1;
        }

        // A drum lit across (Width, square to Dir) as the wave goes by under it.
        static float WardenNode(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.26f;
            float left = 1 - t / life;
            FxLayers.Light(o, FxRamp.Gold, 22, 0.6f * left, 0, 0, 2);
            Put(o, FxShape.Streak, FxRamp.Gold, Even(c.Width), t < 0.1f ? 3 : 2, 0, 0, left, c.Dir + 90);
            return life;
        }

        // The core's beam (each frame) from the origin along Dir over Size: both its sides where they hurt (Width apart), and
        // a thin thread of gold down its middle, run on out; all closing with Progress but the sides, which stay where they are.
        static float WardenBeam(in BossContext c, float t, List<FxStamp> o)
        {
            float L = Math.Max(32, c.Size), half = c.Width / 2, dx = Cos(c.Dir), dy = Sin(c.Dir), left = 1 - c.Progress, run = SkillFx.Frac(t * 5);
            int n = Math.Clamp((int)(L / 24), 2, 14);
            float step = L / n;
            for (int i = 0; i < n; i++)
            {
                float at = step * (i + 0.5f);
                for (int side = -1; side <= 1; side += 2)
                    Put(o, FxShape.Streak, FxRamp.Gold, Even(step + 4), 2, dx * at - dy * side * half, dy * at + dx * side * half, 0.9f * Math.Min(1, left * 2), c.Dir);
                float along = step * (i + run);
                Put(o, FxShape.Streak, FxRamp.Gold, Even(step * 0.6f), left > 0.6f ? 3 : 1, dx * along, dy * along, left, c.Dir);
            }
            return 1;
        }

        // Grit sinking through a shaft of daylight (each frame), Progress how far the hole is open; nothing falls outside it.
        static float WardenMotes(in BossContext c, float t, List<FxStamp> o)
        {
            for (int i = 0; i < 8; i++)
            {
                float q = SkillFx.Frac(t * (0.32f + 0.05f * (i % 4)) + i * 0.618f), x = 20 * (Rnd(c.Seed, i, 139) - 0.5f) - 14 * (1 - q);
                Put(o, i % 3 == 0 ? FxShape.Chunk : FxShape.Dot, FxRamp.Dust, 3, i % 3 == 0 ? 4 : 1, x, 52 * (1 - q), 0.75f * c.Progress * (float)Math.Sin(q * Math.PI));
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
                case BossFx.WardenDazed: life = WardenDazed(c, t, o); return true;
                case BossFx.WardenCleft: life = WardenCleft(c, t, o); return true;
                case BossFx.WardenHum: life = WardenHum(c, t, o); return true;
                case BossFx.WardenSift: life = WardenSift(c, t, o); return true;
                case BossFx.WardenArm: life = WardenArm(c, t, o); return true;
                case BossFx.WardenSeam: life = WardenSeam(c, t, o); return true;
                case BossFx.WardenEbbs: life = WardenEbbs(c, t, o); return true;
                case BossFx.WardenHeap: life = WardenHeap(c, t, o); return true;
                case BossFx.WardenStrain: life = WardenStrain(c, t, o); return true;
                case BossFx.WardenGouge: life = WardenGouge(c, t, o); return true;
                case BossFx.WardenCalls: life = WardenCalls(c, t, o); return true;
                case BossFx.WardenPlop: life = WardenPlop(c, t, o); return true;
                case BossFx.WardenPeg: life = WardenPeg(c, t, o); return true;
                case BossFx.WardenLooms: life = WardenLooms(c, t, o); return true;
                case BossFx.WardenNode: life = WardenNode(c, t, o); return true;
                case BossFx.WardenBeam: life = WardenBeam(c, t, o); return true;
                case BossFx.WardenMotes: life = WardenMotes(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
