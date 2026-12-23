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

        // ---- The layers every beat gets (BossFx.Surge.cs), of the hall's own stone: SurgeMotif.Stone ----

        // Filling: grit and pebbles that jump on the shaking floor, higher and more of them as the hammer comes. A loop.
        static void StoneGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Min(18, 6 + SurgeCount(c, 900) / 2);
            for (int i = 0; i < n; i++)
            {
                float own = 0.34f + 0.1f * Rnd(c.Seed, i, 801), u = (t + own * Rnd(c.Seed, i, 802)) / own;
                int round = (int)u;
                u -= round;
                (float along, float across) = SurgeSpot(c.Seed, i, n, 803);
                if ((i + 0.5f) / n > 0.3f + 0.8f * p) continue;
                var (x, y, _) = SurgeAt(c, along, across);
                float hop = (3 + 9 * p) * (0.5f + 0.5f * Rnd(c.Seed, i + 17 * round, 804)) * 4 * u * (1 - u);
                Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (i & 1) + (int)(1.5f * p), 4 + (i & 3), x, y + hop, 0.45f + 0.5f * p);
                if (u < 0.3f && i % 3 == 0) Put(o, FxShape.Smoke, FxRamp.Dust, 8, 2, x, y - 1, 0.35f * p, 0, true);
            }
            if (p < 0.8f) return;
            float last = (p - 0.8f) / 0.2f;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(150, SurgeReach(c)) * (0.5f + 0.7f * last), 0.7f * last, middle.X, middle.Y, 2);
        }

        // It lands: flagstones heaved out of the floor from where it struck to where it ends, each tipped up on its edge
        // and turning over as it drops, dust from under them, and pebbles thrown along the way it runs.
        static float StoneBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f;
            int n = Math.Min(34, SurgeCount(c, 330));
            var front = c.Form == HazardForm.Band || c.Form == HazardForm.Cone ? SurgeAt(c, 0.6f * Out(U(t, 0, run)), 0.5f) : default;
            FxLayers.Light(o, c.Ramp, Math.Min(170, SurgeReach(c) * 1.2f), 0.8f * (1 - U(t, 0.06f, 0.4f)), front.X, front.Y, t < 0.07f ? 3 : 1);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 811);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.44f + 0.14f * Rnd(c.Seed, i, 813));
                if (u < 0 || u >= 1) continue;
                float hop = (c.Big ? 24 : 17) * (0.5f + 0.7f * Rnd(c.Seed, i, 814)) * 4 * u * (1 - u);
                if (u < 0.75f) Put(o, FxShape.Smoke, FxRamp.Dust, Even(9 + 10 * u), Math.Min(3, (int)(u * 5)), x, y - 2, 0.6f * (1 - u), 0, true);
                Flag(o, x + 7 * Out(u) * Cos(way), y + 5 * Out(u) * Sin(way) + hop, 9 + (int)(6 * Rnd(c.Seed, i, 816)), u + 0.3f * Rnd(c.Seed, i, 817), Math.Min(1, 3 * (1 - u)), i);
            }
            int grit = Math.Max(5, 14 - 2 * c.Count);
            for (int i = 0; i < grit; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, grit, 821);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.4f + 0.25f * Rnd(c.Seed, i, 823));
                if (u < 0 || u >= 1) continue;
                Put(o, FxShape.Chunk, FxRamp.Dust, 3 + i % 3, 4 + (i & 3), x + Cos(way) * 26 * Out(u), y + Sin(way) * 26 * Out(u) + 4 * 20 * u * (1 - u), Math.Min(1, 3 * (1 - u)));
            }
            return SurgeSeconds;
        }

        // A flagstone in the air: a slab seen flat, on its edge and flat again as it turns, lit along the top.
        static void Flag(List<FxStamp> o, float x, float y, int wide, float turn, float alpha, int kind)
        {
            float flat = MathF.Abs(Cos(turn * 360));
            int tall = Math.Max(2, (int)(wide * 0.55f * flat)), half = Math.Max(2, tall / 2 + 1);
            // Of two or three square blocks side by side, so that it reads as cut stone and not as a splinter.
            int blocks = 2 + (kind & 1), size = Math.Max(3, Math.Min(wide / blocks + 1, tall + 2));
            for (int k = 0; k < blocks; k++)
            {
                float off = (k - (blocks - 1) / 2f) * size, lean = off * Sin(turn * 200 + kind * 40) * 0.6f;
                Put(o, FxShape.Dot, FxRamp.Dust, size + 1, 4, x + off, y + lean - 1, alpha);
                Put(o, FxShape.Dot, FxRamp.Dust, size, 2 + ((k + kind) & 1), x + off, y + lean, alpha);
                if (half > 2) Put(o, FxShape.Dot, FxRamp.Dust, 2, 1, x + off - size * 0.2f, y + lean + size * 0.25f, alpha);
            }
        }

        // Left there: broken stone lying about, gone a piece at a time; or (Big) all of it till it falls again.
        static float StoneAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? c.Progress : SurgeAshSeconds, left = c.Big ? 1 : 1 - U(t, 0.4f, life);
            int n = Math.Min(SurgeAshPieces, 5 + SurgeCount(c, 700) / 3);
            for (int i = 0; i < n; i++)
            {
                float stays = (i + 0.5f) / n, fade = c.Big ? 1 : U(left, stays * 0.8f, stays * 0.8f + 0.2f);
                if (fade <= 0) continue;
                (float along, float across) = SurgeSpot(c.Seed, i, n, 834);
                var (x, y, _) = SurgeAt(c, along, across);
                float shake = c.Big ? 0.8f * Sin(t * 1900 + i * 80) : 0;
                Put(o, FxShape.Chunk, FxRamp.Dust, 4 + (i & 1) + (i % 3 == 0 ? 1 : 0), 4 + (i & 3), x, y + shake, fade, 0, true);
                if (i % 2 == 0) Put(o, FxShape.Chunk, FxRamp.Dust, 3, 4 + ((i + 1) & 3), x + 5, y - 2 + shake, fade, 0, true);
            }
            return life;
        }

        static bool KnightBreaks(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Stone: StoneGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Stone: life = StoneBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Stone: life = StoneAsh(c, t, o); return true;
                case BossFx.KnightFault: life = KnightFault(c, t, o); return true;
                case BossFx.KnightSlab: life = KnightSlab(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
