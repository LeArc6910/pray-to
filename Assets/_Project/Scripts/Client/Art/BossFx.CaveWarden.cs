using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the cave warden's alone on its beats (Docs/Bosses.md 동굴 수호자): the floor heaving where a pillar is on its
    // way up, the pillar breaking out, the dust thrown off to both sides of one that falls, its foot working loose and
    // kicked back, and the floor scoured under one that rolls. Dust, stone and the amber of its core; never fire. The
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
                Put(o, FxShape.Shard, FxRamp.Dust, size, 2, Cos(dir) * far + ((i & 1) == 0 ? shake : -shake), Sin(dir) * far * 0.75f + size * 0.3f + 4 * up, 1, 90 - 38 * Cos(dir));
            }
            // Grit hopping off it, more and more.
            for (int i = 0; i < 9; i++)
            {
                float q = SkillFx.Frac(t * (1.6f + 0.5f * Rnd(c.Seed, i, 84)) + i * 0.23f);
                if (i > 2 + 7 * p) break;
                float dir = i * 137.5f, far = R * (0.2f + 0.65f * Rnd(c.Seed, i, 85));
                Put(o, FxShape.Chunk, FxRamp.Dust, 3, 4 + (i & 3), Cos(dir) * far, Sin(dir) * far * 0.8f + 4 * (5 + 9 * p) * q * (1 - q), 0.9f);
            }
            return 1;
        }

        // It breaks out: the slabs thrown outward, dust rolling off all round.
        static float WardenBurstOut(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float R = Math.Max(20, Math.Min(56, c.Size));
            if (t < 0.12f) FxLayers.Light(o, FxRamp.Gold, R * 2.6f, 1 - t * 7, 0, 6, 2);
            FxLayers.Splits(o, FxRamp.Dust, 6, t, 0, life, R, c.Seed);
            for (int i = 0; i < 10; i++)
            {
                float own = 0.42f + 0.2f * Rnd(c.Seed, i, 86), p = U(t, 0, own);
                if (p >= 1) continue;
                float dir = i * 36 + 16 * Rnd(c.Seed, i, 87), far = R * (0.4f + 0.95f * Out(p));
                Put(o, FxShape.Shard, FxRamp.Dust, Even(9 + 7 * Rnd(c.Seed, i, 88)), 2, Cos(dir) * far, Sin(dir) * far * 0.75f + 4 * (14 + 10 * Rnd(c.Seed, i, 89)) * p * (1 - p), 1 - p * p * p, dir + 260 * p * ((i & 1) == 0 ? 1 : -1));
            }
            WardenDust(o, 9, t, 0.02f, R * 0.5f, R * 0.9f, c.Seed, 0, 360);
            FxLayers.Rubble(o, FxRamp.Dust, 5, t, 0.03f, R * 0.8f, c.Seed + 2);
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
                    Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 1) + (own < 0.2f ? 1 : 0), 4 + (i + side & 3), x - dy * flung + dx * 8 * p, y + dx * flung + dy * 8 * p + hop, 1 - p * p * p);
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
                Put(o, (i & 1) == 0 ? FxShape.Chunk : FxShape.Smoke, FxRamp.Dust, (i & 1) == 0 ? 4 : Even(8 + 8 * q), (i & 1) == 0 ? 4 + (i & 3) : Math.Min(3, (int)(q * 4)), dx * far - dy * side, dy * far + dx * side + 4 * 8 * q * (1 - q), 0.9f * (1 - q * q));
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
                Put(o, i % 4 == 0 ? FxShape.Shard : FxShape.Chunk, FxRamp.Dust, i % 4 == 0 ? Even(9 + 6 * Rnd(c.Seed, i, 99)) : 3 + (i & 3), i % 4 == 0 ? 2 : 4 + (i & 3), x, y + 4 * (6 + 10 * Rnd(c.Seed, i, 100)) * p * (1 - p), 1 - p * p * p, c.Dir + 200 * p);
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
                Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 1), 4 + (i & 3), x - dy * ahead * 1.1f, y + dx * ahead * 1.1f + 4 * 11 * p * (1 - p), 1 - p * p);
            }
            return life;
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
                default: life = 0; return false;
            }
        }
    }
}
