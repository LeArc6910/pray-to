using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the black knight's alone on his beats (Docs/BossRemake.md 4.1): a split in the floor tearing open, both of
    // its lips heaved up from one end to the other, and the flagstones between two splits dropped and thrown back up.
    static partial class BossEffects
    {
        // Along a line from the origin: Size its length, Width how wide it tears, Dir its way.
        static float KnightFault(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.16f, stand = 0.42f, life = 1.05f;
            float L = Math.Max(32, c.Size), W = Math.Clamp(c.Width, 14, 60), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = Math.Clamp((int)(L / 20), 3, 20);
            // The heat of the deep showing in the split while it is open.
            float hot = 1 - U(t, 0.12f, 0.4f);
            if (hot > 0) FxLayers.Light(o, FxRamp.Fire, Math.Min(150, L * 0.5f), 0.8f * hot, dx * L * 0.5f, dy * L * 0.5f, 2);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, own = t - run * along;
                if (own < 0) continue;
                float x = dx * L * along, y = dy * L * along, up = Out(U(own, 0, 0.08f)), sink = U(own, stand, life - run);
                float tall = 15 + 11 * Rnd(c.Seed, i, 31);
                // The lip on either side by turns, leaning away from the split, then sinking back in pieces.
                int side = (i & 1) == 0 ? 1 : -1;
                float off = side * W * (0.28f + 0.12f * Rnd(c.Seed, i, 32)), px = x - dy * off, py = y + dx * off * 0.9f;
                int size = Even(tall * up * (1 - 0.6f * sink));
                if (size >= 4 && sink < 1) Put(o, FxShape.Shard, FxRamp.Dust, size, 2, px, py + size * 0.4f, 1 - sink * sink, 90 - side * (dx >= 0 ? 18 : -18));
                if (own < 0.3f) Put(o, FxShape.Shard, own < 0.1f ? FxRamp.Gold : FxRamp.Fire, Even(8 + W * 0.3f * up), 0, x, y, 1 - own / 0.3f, c.Dir + 24 * (Rnd(c.Seed, i, 33) - 0.5f), true);
                float p = U(own, 0.02f, 0.62f);
                if (p < 1) Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 3), 4 + (i & 3), px + side * -dy * 16 * p, py + 4 * 20 * p * (1 - p) + side * dx * 10 * p, 1 - p * p);
            }
            return life;
        }

        // A wedge from the origin: Size its reach, Width its angle, Dir its middle. The stones drop out of true at once,
        // then their edges are thrown up from the middle outward.
        static float KnightSlab(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float R = Math.Max(24, c.Size), wide = Math.Clamp(c.Width, 20, 180);
            int n = 26;
            for (int i = 0; i < n; i++)
            {
                float far = R * MathF.Sqrt((i + 0.5f) / n), way = c.Dir + wide * 0.47f * (2 * SkillFx.Frac(i * 0.618034f) - 1);
                float own = t - 0.2f * far / R;
                if (own < 0) continue;
                float x = Cos(way) * far, y = Sin(way) * far, u = own / 0.6f;
                if (u >= 1) continue;
                int size = 5 + (int)(4 * Rnd(c.Seed, i, 41));
                // A stone tipped up on its edge, hanging a moment, down again.
                float hop = 4 * (10 + 12 * Rnd(c.Seed, i, 42)) * u * (1 - u);
                Put(o, FxShape.Shard, FxRamp.Dust, Even(size * 2.4f), 2, x, y + hop, Math.Min(1, 3 * (1 - u)), 40 * (Rnd(c.Seed, i, 43) - 0.5f) + 200 * u * ((i & 1) == 0 ? 1 : -1));
                if (i % 2 == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(12 + 12 * u), Math.Min(3, (int)(u * 4)), x, y - 2, 0.8f * (1 - u), 0, true);
            }
            // The wedge's own two edges, where it broke off.
            if (t < 0.4f)
                for (int side = -1; side <= 1; side += 2)
                    for (float d = 22; d < R; d += 34)
                        Put(o, FxShape.Crack, FxRamp.Dust, SkillFxArt.Step4(34), SkillFxArt.SplitFrame((int)d + side, t < 0.15f ? 0 : t < 0.28f ? 1 : 2), Cos(c.Dir + side * wide / 2) * d, Sin(c.Dir + side * wide / 2) * d, 1 - t / 0.4f, c.Dir + side * wide / 2, true);
            return life;
        }

        static bool KnightBreaks(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.KnightFault: life = KnightFault(c, t, o); return true;
                case BossFx.KnightSlab: life = KnightSlab(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
