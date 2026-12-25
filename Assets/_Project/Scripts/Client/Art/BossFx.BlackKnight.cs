using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the black knight's alone on his beats (Docs/BossRemake.md 4.1): all of it comes out of the splits his hammer
    // left. A blow running along one from the hammer, the glow of one drawn back in, one torn open, and the dust and
    // rubble round the flagstones that come up (the stones themselves are WorldView.BlackKnight.Stones.cs).
    static partial class BossEffects
    {
        // The light in the splits is the red of the deep, or the cold of his blue blow; the first of it is brighter.
        static FxRamp Hot(FxRamp ramp) => ramp == FxRamp.Blood ? FxRamp.Danger : ramp;

        // A split along the origin's line, lit up as far as the head has got and cooling behind it. Back: from the far end
        // to the origin.
        static void SplitRun(in BossContext c, float t, float run, bool back, float hot, List<FxStamp> o, out float head)
        {
            float L = Math.Max(24, c.Size), dx = Cos(c.Dir), dy = Sin(c.Dir);
            head = U(t, 0, run);
            int n = Math.Clamp((int)(L / 26), 1, 12);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, own = t - run * along;
                if (own < 0 || own > hot + 0.3f) continue;
                float at = back ? 1 - along : along;
                int cool = own < hot * 0.4f ? 0 : own < hot * 0.8f ? 1 : 2;
                Put(o, FxShape.Crack, c.Ramp, SkillFxArt.Step4((int)(L / n) + 8), SkillFxArt.SplitFrame(c.Seed + i, cool), dx * L * at, dy * L * at, 1 - U(own, hot, hot + 0.3f), c.Dir, true);
            }
        }

        // From the origin along Dir, Size long and Width across: the blow runs down the split and its red light bursts out
        // sideways as far as it hurts, with sparks of iron at its head.
        static float KnightRide(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f, life = 0.8f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 16, 90), dx = Cos(c.Dir), dy = Sin(c.Dir);
            SplitRun(c, t, run, false, 0.35f, o, out float head);
            FxLayers.Light(o, c.Ramp, W * 1.6f, 0.9f * (1 - U(t, run, 0.5f)), dx * L * head, dy * L * head, 2);
            int n = Math.Clamp((int)(L / 15), 4, 16);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.3f + 0.4f * Rnd(c.Seed, i, 51)) / n, u = (t - run * along) / 0.3f;
                if (u < 0 || u >= 1) continue;
                int side = (i & 1) == 0 ? 1 : -1;
                float x = dx * L * along, y = dy * L * along, out_ = W * 0.5f * Out(u);
                // A tongue of light thrown out of the split to the edge of the mark, short-lived.
                Put(o, FxShape.Shard, u < 0.35f ? Hot(c.Ramp) : c.Ramp, Even(W * 0.55f * (1 - 0.6f * u)), 0, x - dy * side * out_ * 0.6f, y + dx * side * out_ * 0.6f, 1 - u * u, c.Dir + side * (72 + 14 * Rnd(c.Seed, i, 52)), true);
                Put(o, FxShape.Chunk, FxRamp.Smoke, 3 + i % 3, 4 + (i & 3), x - dy * side * out_, y + dx * side * out_ + 4 * 13 * u * (1 - u), 1 - u * u);
            }
            if (t < run + 0.06f)
            {
                Put(o, FxShape.Glint, FxRamp.Gold, 17, 2, dx * L * head, dy * L * head + 3);
                for (int i = 0; i < 5; i++) Put(o, FxShape.Ember, FxRamp.Gold, 6, i % 2, dx * (L * head - 6 * i) - dy * (i - 2) * 5, dy * (L * head - 6 * i) + dx * (i - 2) * 5 + 4, 1 - i * 0.12f, c.Dir + 180 + 30 * (i - 2));
            }
            return life;
        }

        // The other way about: the glow all over the mark's width drawn into the split and up along it to the hammer.
        static float KnightDraw(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.24f, life = 0.8f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 24, 120), dx = Cos(c.Dir), dy = Sin(c.Dir);
            SplitRun(c, t, run, true, 0.4f, o, out float head);
            FxLayers.Light(o, c.Ramp, W * 1.3f, 1 - U(t, run, 0.55f), dx * L * (1 - head), dy * L * (1 - head), 2);
            int n = Math.Clamp((int)(L * W / 260), 10, 34);
            for (int i = 0; i < n; i++)
            {
                float along = SkillFx.Frac(i * 0.618034f + Rnd(c.Seed, 1, 61)), u = (t - run * (1 - along) * 0.7f) / 0.34f;
                if (u < 0 || u >= 1) continue;
                int side = (i & 1) == 0 ? 1 : -1;
                float off = side * W * 0.5f * (0.45f + 0.55f * Rnd(c.Seed, i, 62)) * (1 - u * u), at = L * along * (1 - 0.35f * u * u);
                float lean = c.Dir + 180 + side * (58 - 46 * u);
                Put(o, FxShape.Streak, u < 0.3f ? Hot(c.Ramp) : c.Ramp, Even(16 + 14 * u), 2, dx * at - dy * off, dy * at + dx * off, Math.Min(1, 5 * (1 - u)), lean);
                if (i % 4 == 0) Put(o, FxShape.Chunk, FxRamp.Smoke, 3, 4 + (i & 3), dx * at - dy * off * 0.8f, dy * at + dx * off * 0.8f + 3, 1 - u);
            }
            return life;
        }

        // Along a line from the origin: Size its length, Width how wide it tears, Dir its way. Red light stands out of it.
        static float KnightFault(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.16f, life = 1.05f;
            float L = Math.Max(24, c.Size), W = Math.Clamp(c.Width, 20, 90), dx = Cos(c.Dir), dy = Sin(c.Dir);
            SplitRun(c, t, run, false, 0.6f, o, out _);
            float hot = 1 - U(t, 0.15f, 0.6f);
            FxLayers.Light(o, c.Ramp, Math.Min(150, L * 0.6f), hot, dx * L * 0.5f, dy * L * 0.5f, 2);
            int n = Math.Clamp((int)(L / 13), 3, 16);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, own = t - run * along;
                if (own < 0) continue;
                float x = dx * L * along, y = dy * L * along, up = own < 0.07f ? own / 0.07f : 1 - U(own, 0.1f, 0.42f);
                // The light of the deep in tongues straight up out of it.
                int tall = Even((20 + 18 * Rnd(c.Seed, i, 31)) * up);
                if (tall >= 4) Put(o, FxShape.Shard, own < 0.12f ? Hot(c.Ramp) : c.Ramp, tall, 0, x + W * 0.18f * (Rnd(c.Seed, i, 32) - 0.5f), y + tall * 0.45f, 0.95f, 90);
                float p = own / 0.6f;
                if (p >= 1) continue;
                int side = (i & 1) == 0 ? 1 : -1;
                Put(o, FxShape.Chunk, FxRamp.Smoke, 4 + (i & 1), 4 + (i & 3), x - dy * side * W * 0.5f * p, y + dx * side * W * 0.5f * p + 4 * 24 * p * (1 - p), 1 - p * p);
                if (i % 2 == 0) Put(o, FxShape.Smoke, FxRamp.Smoke, Even(12 + 16 * p), Math.Min(3, (int)(p * 4)), x - dy * side * W * 0.4f, y + dx * side * W * 0.4f + 8 * p, 0.7f * (1 - p));
            }
            return life;
        }

        // Along a line from the origin, Size long and Width across: dust out of the gaps on both sides of the stones coming
        // up there, one after another, and the Ramp's light from under them.
        static float KnightSlab(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float L = Math.Max(16, c.Size), W = Math.Clamp(c.Width, 16, 110), dx = Cos(c.Dir), dy = Sin(c.Dir), run = L > W * 1.5f ? 0.2f : 0;
            float head = run == 0 ? 0.5f : U(t, 0, run);
            FxLayers.Light(o, c.Ramp, W, 0.8f * (1 - U(t, run, run + 0.25f)), dx * L * head, dy * L * head, 2);
            int n = Math.Clamp((int)((L + W) / 12), 6, 22);
            for (int i = 0; i < n; i++)
            {
                // Round the edge of the mark, an even step at a time.
                float round = (i + Rnd(c.Seed, i, 41) * 0.6f) / n * 2 * (L + W), along, across;
                if (round < L) (along, across) = (round, -W / 2);
                else if (round < L + W) (along, across) = (L, round - L - W / 2);
                else if (round < 2 * L + W) (along, across) = (2 * L + W - round, W / 2);
                else (along, across) = (0, 2 * L + 1.5f * W - round);
                float u = (t - run * along / L) / (0.36f + 0.16f * Rnd(c.Seed, i, 42));
                if (u < 0 || u >= 1) continue;
                float x = dx * along - dy * across, y = dy * along + dx * across, far = 1 + 0.18f * Out(u);
                float ox = x - dx * L / 2, oy = y - dy * L / 2;
                Put(o, FxShape.Smoke, FxRamp.Smoke, Even(9 + 10 * u), Math.Min(3, (int)(u * 4)), dx * L / 2 + ox * far, dy * L / 2 + oy * far, 0.8f * (1 - u), 0, true);
                if (i % 2 == 0) Put(o, FxShape.Chunk, FxRamp.Smoke, 3 + (i & 1), 4 + (i & 3), dx * L / 2 + ox * far, dy * L / 2 + oy * far + 4 * 18 * u * (1 - u), 1 - u * u);
                if (c.Ramp != FxRamp.Smoke && u < 0.4f) Put(o, FxShape.Shard, c.Ramp, 12, 0, x, y + 5, 1 - u / 0.4f, 90);
            }
            return life;
        }

        // A standing stone come down along a line: a broad thump of dust, and its halves skidding on to the end of it.
        static float KnightTopple(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float L = Math.Max(32, c.Size), W = Math.Clamp(c.Width, 16, 90), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = 26;
            for (int i = 0; i < n; i++)
            {
                float along = L * (0.1f + 0.9f * SkillFx.Frac(i * 0.618034f)), off = W * (Rnd(c.Seed, i, 71) - 0.5f), u = (t - 0.18f * along / L) / (0.4f + 0.25f * Rnd(c.Seed, i, 72));
                if (u < 0 || u >= 1) continue;
                float skid = along + 14 * Out(u), x = dx * skid - dy * off, y = dy * skid + dx * off;
                Put(o, FxShape.Smoke, FxRamp.Smoke, Even(14 + 14 * u), Math.Min(3, (int)(u * 4)), x, y, 0.8f * (1 - u), 0, true);
                Put(o, FxShape.Chunk, FxRamp.Smoke, 4 + i % 3, 4 + (i & 3), x, y + 4 * 16 * u * (1 - u), 1 - u * u);
            }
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
                Put(o, FxShape.Chunk, FxRamp.Smoke, 3 + (i & 1) + (int)(1.5f * p), 4 + (i & 3), x, y + hop, 0.45f + 0.5f * p);
                if (u < 0.3f && i % 3 == 0) Put(o, FxShape.Smoke, FxRamp.Smoke, 8, 2, x, y - 1, 0.35f * p, 0, true);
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
                if (u < 0.75f) Put(o, FxShape.Smoke, FxRamp.Smoke, Even(9 + 10 * u), Math.Min(3, (int)(u * 5)), x, y - 2, 0.6f * (1 - u), 0, true);
                Flag(o, x + 7 * Out(u) * Cos(way), y + 5 * Out(u) * Sin(way) + hop, 9 + (int)(6 * Rnd(c.Seed, i, 816)), u + 0.3f * Rnd(c.Seed, i, 817), Math.Min(1, 3 * (1 - u)), i);
            }
            int grit = Math.Max(5, 14 - 2 * c.Count);
            for (int i = 0; i < grit; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, grit, 821);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.4f + 0.25f * Rnd(c.Seed, i, 823));
                if (u < 0 || u >= 1) continue;
                Put(o, FxShape.Chunk, FxRamp.Smoke, 3 + i % 3, 4 + (i & 3), x + Cos(way) * 26 * Out(u), y + Sin(way) * 26 * Out(u) + 4 * 20 * u * (1 - u), Math.Min(1, 3 * (1 - u)));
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
                Put(o, FxShape.Dot, FxRamp.Smoke, size + 1, 4, x + off, y + lean - 1, alpha);
                Put(o, FxShape.Dot, FxRamp.Smoke, size, 2 + ((k + kind) & 1), x + off, y + lean, alpha);
                if (half > 2) Put(o, FxShape.Dot, FxRamp.Smoke, 2, 1, x + off - size * 0.2f, y + lean + size * 0.25f, alpha);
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
                Put(o, FxShape.Chunk, FxRamp.Smoke, 4 + (i & 1) + (i % 3 == 0 ? 1 : 0), 4 + (i & 3), x, y + shake, fade, 0, true);
                if (i % 2 == 0) Put(o, FxShape.Chunk, FxRamp.Smoke, 3, 4 + ((i + 1) & 3), x + 5, y - 2 + shake, fade, 0, true);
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
                case BossFx.KnightRide: life = KnightRide(c, t, o); return true;
                case BossFx.KnightDraw: life = KnightDraw(c, t, o); return true;
                case BossFx.KnightTopple: life = KnightTopple(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
