using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the silk mother's alone on her beats (Docs/BossRemake.md 3): a thread falling down its line and, given way,
    // whipping back in pieces; one swung round its peg; and a peg's knot bursting.
    static partial class BossEffects
    {
        // Along a line from its peg: Size its length, Width how broad it falls, Dir its way. White and dead straight for a
        // blink, then ringing side to side like a plucked string while silk is thrown off both sides. Big: it gives, and
        // its lengths spring back toward the peg, curling.
        static float SilkLash(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? 0.95f : 0.6f;
            float L = Math.Max(32, c.Size), W = Math.Clamp(c.Width, 12, 60), dx = Cos(c.Dir), dy = Sin(c.Dir);
            if (t < 0.12f) FxLayers.Light(o, FxRamp.Mist, Math.Min(170, L * 0.5f), 0.8f * (1 - t / 0.12f), dx * L * 0.5f, dy * L * 0.5f, 2);
            if (t < 0.06f)
            {
                LineB(o, FxRamp.Steel, 0, 0, dx * L, dy * L, 3, 1);
                for (int side = -1; side <= 1; side += 2) LineB(o, FxRamp.Mist, -dy * side * W * 0.42f, dx * side * W * 0.42f, dx * L - dy * side * W * 0.42f, dy * L + dx * side * W * 0.42f, 1, 0.9f);
            }
            else if (!c.Big || t < 0.12f)
            {
                // Ringing: one belly, then two, smaller each time.
                float u = U(t, 0.06f, life), swing = W * 0.42f * (1 - u) * Cos((t - 0.06f) * 2900);
                const int parts = 10;
                float X(int k) => dx * L * k / parts - dy * swing * Sin(180f * k / parts);
                float Y(int k) => dy * L * k / parts + dx * swing * Sin(180f * k / parts);
                for (int k = 0; k < parts; k++) LineB(o, k % 3 == 0 ? FxRamp.Steel : FxRamp.Mist, X(k), Y(k), X(k + 1), Y(k + 1), u < 0.3f ? 2 : 1, 1 - u);
            }
            if (c.Big && t >= 0.12f)
            {
                // Given way: from the far end the lengths come whipping back, turning over.
                const int parts = 13;
                for (int k = 0; k < parts; k++)
                {
                    float own = (t - 0.12f - 0.12f * (1 - k / (float)parts)) / (0.45f + 0.25f * Rnd(c.Seed, k, 61));
                    if (own >= 1) continue;
                    float u = Math.Max(0, own), far = L * (k + 0.5f) / parts * (1 - 0.4f * Out(u)), side = (Rnd(c.Seed, k, 62) - 0.5f) * 2;
                    float off = side * W * 1.1f * Out(u), hop = 26 * u * (1 - u);
                    Put(o, FxShape.Streak, u < 0.25f ? FxRamp.Steel : FxRamp.Mist, Len4(L / parts * (1.1f - 0.5f * u)), u < 0.3f ? 2 : 1, dx * far - dy * off, dy * far + dx * off + hop, 1 - u * u, c.Dir + side * 260 * Out(u));
                }
                if (t < 0.34f) Put(o, FxShape.Glint, FxRamp.Heal, Odd(15 - 30 * (t - 0.12f)), 1, 0, 0, 1 - U(t, 0.12f, 0.34f));
            }
            // Silk off it: short lengths thrown square to the line and floating down.
            int bits = Math.Clamp((int)(L / 18), 6, 22);
            for (int i = 0; i < bits; i++)
            {
                float u = (t - 0.03f - 0.05f * Rnd(c.Seed, i, 63)) / (0.35f + 0.22f * Rnd(c.Seed, i, 64));
                if (u < 0 || u >= 1) continue;
                float along = L * (i + Rnd(c.Seed, i, 65)) / bits, side = (i & 1) == 0 ? 1 : -1, off = side * W * (0.3f + (0.4f + 0.6f * Rnd(c.Seed, i, 66)) * Out(u));
                Put(o, FxShape.Streak, i % 4 == 0 ? FxRamp.Heal : FxRamp.Mist, 4 + 4 * (i % 2), 1, dx * along - dy * off, dy * along + dx * off - 8 * u * u, 1 - u * u, c.Dir + 90 * side + 140 * u * side);
            }
            return life;
        }

        // Swung once round its peg: Size how far the band's outside is, Inner its inside, Dir where it starts. The thread
        // itself round and round, thinner copies of it behind, and the end of it drawing the band.
        static float SilkWhirl(in BossContext c, float t, List<FxStamp> o)
        {
            const float round = 0.3f, life = 0.7f;
            float R = Math.Max(16, c.Size), inner = Math.Clamp(c.Inner, 0, R - 4), mid = (R + inner) / 2;
            float turned = Math.Min(1, t / round), fade = 1 - U(t, round, life);
            if (t < round + 0.06f)
                for (int k = 0; k < 7; k++)
                {
                    float way = c.Dir + 360 * Out(turned) - 9 * k * (1 - 0.4f * turned);
                    LineB(o, k == 0 ? FxRamp.Steel : FxRamp.Mist, Cos(way) * 5, Sin(way) * 5, Cos(way) * (R - 2), Sin(way) * (R - 2), k == 0 ? 2 : 1, (k == 0 ? 1 : 0.6f - 0.08f * k) * (1 - U(t, round - 0.04f, round + 0.06f)), k > 0);
                }
            Put(o, FxShape.Broken, FxRamp.Mist, Even(2 * mid), SkillFxArt.BrokenFrame(1, 8 - (int)(5 * U(t, 0.2f, life)), (int)(t * 18)), 0, 0, 0.85f * fade, 0, true);
            // Silk flung off where the end of it went.
            const int bits = 26;
            for (int i = 0; i < bits; i++)
            {
                float at = i / (float)bits, u = (t - round * at * 0.8f) / (0.3f + 0.15f * Rnd(c.Seed, i, 71));
                if (u < 0 || u >= 1) continue;
                float way = c.Dir + 360 * at + 26 * Out(u), far = inner + (R - inner) * Rnd(c.Seed, i, 72) + 12 * Out(u);
                Put(o, i % 5 == 0 ? FxShape.Glint : FxShape.Streak, i % 4 == 0 ? FxRamp.Heal : FxRamp.Steel, i % 5 == 0 ? 5 : 4 + 4 * (i % 3), 1, Cos(way) * far, Sin(way) * far, 1 - u * u, way + 90 - 60 * u);
            }
            return life;
        }

        // A peg's knot burst: Size how far. The lump swells white and splits; its strands fly out and their ends curl; the
        // venom in it goes up in drops; the barb thrown out of the floor.
        static float SilkKnot(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float R = Math.Max(20, c.Size);
            FxLayers.Light(o, FxRamp.Heal, R * 1.1f, 0.8f * (1 - U(t, 0, 0.35f)), 0, 0, 2);
            if (t < 0.09f) Put(o, FxShape.Glow, FxRamp.Mist, Even(R * (0.6f + 6 * t)), 0, 0, 0, 0.9f);
            FxLayers.Shock(o, FxRamp.Mist, t, 0.02f, R, 0, 0, 0.34f, true);
            const int strands = 18;
            for (int i = 0; i < strands; i++)
            {
                float u = t / (0.42f + 0.3f * Rnd(c.Seed, i, 81));
                if (u >= 1) continue;
                float way = 360f * (i + 0.5f * Rnd(c.Seed, i, 82)) / strands, far = R * (0.15f + 0.75f * Out(u)), bend = (Rnd(c.Seed, i, 83) - 0.5f) * 170 * u;
                Put(o, FxShape.Streak, u < 0.3f ? FxRamp.Steel : i % 3 == 0 ? FxRamp.Heal : FxRamp.Mist, Len4(R * 0.42f * (1 - 0.6f * u)), u < 0.35f ? 2 : 1, Cos(way) * far, Sin(way) * far + 14 * u * (1 - u), 1 - u * u, way + bend);
            }
            for (int i = 0; i < 12; i++)
            {
                float u = (t - 0.02f) / (0.5f + 0.2f * Rnd(c.Seed, i, 84));
                if (u < 0 || u >= 1) continue;
                float way = 360 * Rnd(c.Seed, i, 85), far = R * 0.7f * Rnd(c.Seed, i, 86) * u;
                Put(o, FxShape.Dot, FxRamp.Heal, 2 + i % 2, 3, Cos(way) * far, Sin(way) * far * 0.7f + 4 * 30 * u * (1 - u), 1 - u * u);
            }
            float p = t / 0.75f;
            if (p < 1) Put(o, FxShape.Shard, FxRamp.Violet, 14, 2, R * 0.3f * p * ((c.Seed & 1) == 0 ? 1 : -1), 4 * 34 * p * (1 - p), Math.Min(1, 4 - 4 * p), 90 + 540 * p);
            return life;
        }

        static bool SilkBreaks(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SilkLash: life = SilkLash(c, t, o); return true;
                case BossFx.SilkWhirl: life = SilkWhirl(c, t, o); return true;
                case BossFx.SilkKnot: life = SilkKnot(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
