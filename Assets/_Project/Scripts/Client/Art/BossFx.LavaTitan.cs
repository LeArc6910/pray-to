using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the lava titan's alone on its beats (Docs/Bosses.md 용암 거인): the tail of a boulder coming down, the crater
    // it makes, a tongue of its heat running out over the floor till a stone stops it, and the slag blown off that stone
    // down the very strip that was shade.
    static partial class BossEffects
    {
        // Over the mark a boulder falls to (each frame): Progress how far, Size the mark's. The stone itself is a sprite.
        static float TitanFalling(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), high = TitanHigh(p);
            FxLayers.Light(o, FxRamp.Fire, Math.Min(110, c.Size * 2.4f), 0.25f + 0.5f * p, 0, 0, 1);
            for (int i = 0; i < 7; i++)
            {
                float back = 12 + i * 9, sway = 3 * Sin(t * 700 + i * 80);
                Put(o, i < 4 ? FxShape.Flame : FxShape.Smoke, i < 4 ? FxRamp.Fire : FxRamp.Smoke, Even(i < 4 ? 20 - 3 * i : 14 + 2 * i), (int)(t * 14) + i & 3, sway, high + 12 + back, (1 - i / 8f) * U(p, 0.05f, 0.2f));
            }
            // Cinders ahead of it, straight down.
            for (int i = 0; i < 4; i++)
            {
                float q = SkillFx.Frac(t * 2.2f + i * 0.27f);
                Put(o, FxShape.Dot, FxRamp.Fire, 2, 1 + (i & 1), c.Size * 0.7f * (2 * Rnd(c.Seed + 3, i, 61) - 1), high * (1 - q), 0.8f * (1 - q));
            }
            return 1;
        }

        // How high over its mark a boulder is, in pixels: hanging at first, then all at once.
        public static float TitanHigh(float progress) => 190 * (1 - progress * progress * progress);

        // A boulder driven into the floor: Size the mark's reach.
        static float TitanCrater(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float R = Math.Max(16, c.Size);
            if (t < 0.1f) FxLayers.Light(o, FxRamp.Fire, R * 3, 1 - t * 6, 0, 0, 3);
            FxLayers.Splits(o, FxRamp.Fire, 7, t, 0, life, R * 1.35f, c.Seed);
            // The floor's own slabs heaved up all round it, leaning out, and sinking back.
            for (int i = 0; i < 9; i++)
            {
                float dir = i * 40 + 14 * Rnd(c.Seed, i, 62), far = R * (0.78f + 0.14f * Rnd(c.Seed, i, 63)), up = Out(U(t, 0, 0.09f)), sink = U(t, 0.4f, life);
                int size = Even((13 + 8 * Rnd(c.Seed, i, 64)) * up * (1 - 0.5f * sink));
                if (size < 4 || sink >= 1) continue;
                Put(o, FxShape.Shard, FxRamp.Smoke, size, 2, Cos(dir) * far, Sin(dir) * far * 0.8f + size * 0.3f, 1 - sink * sink, 90 - 32 * Cos(dir));
            }
            for (int i = 0; i < 14; i++)
            {
                float p = U(t, 0, 0.45f + 0.25f * Rnd(c.Seed, i, 65));
                if (p >= 1) continue;
                float dir = i * 25.7f + 12 * Rnd(c.Seed, i, 66), far = R * (0.5f + 1.1f * Rnd(c.Seed, i, 67)) * Out(p);
                Put(o, FxShape.Chunk, i % 3 == 0 ? FxRamp.Fire : FxRamp.Smoke, 3 + (i & 3), 4 + (i & 3), Cos(dir) * far, Sin(dir) * far * 0.7f + 4 * 26 * p * (1 - p), 1 - p * p);
            }
            FxLayers.Plumes(o, 5, t, 0.05f, R, c.Seed, 0, 0, 0.7f);
            return life;
        }

        // One part of its heat: from Inner to Size along Dir, a wall Width degrees wide. Count 1: a stone stopped it, and it piles up there.
        static float TitanHeat(in BossContext c, float t, List<FxStamp> o)
        {
            const float speed = 900, life = 0.62f;
            float dx = Cos(c.Dir), dy = Sin(c.Dir), from = c.Inner, to = Math.Max(from + 8, c.Size), front = Math.Min(to, from + speed * t * (0.45f + t * 2));
            for (float d = from + 14; d <= front; d += 34)
            {
                float own = (front - d) / speed + (front >= to ? t - (to - from) / (speed * 0.8f) : 0), left = 1 - U(own, 0.02f, 0.4f);
                if (left <= 0) continue;
                int i = (int)(d / 34);
                float side = 8 * (Rnd(c.Seed, i, 68) - 0.5f);
                int size = Even(12 + 16 * left);
                Put(o, FxShape.Flame, FxRamp.Fire, size, (int)(t * 16) + i & 3, dx * d - dy * side, dy * d + dx * side + size * 0.4f, Math.Min(1, left * 1.5f) * (1 - U(t, 0.45f, life)));
            }
            // The wall of it, as wide as what no stone holds off (Width in degrees): a bright edge, and fire standing close
            // behind that, thinning where it has been.
            float gone = 1 - U(t, 0.4f, life), arc = c.Width * MathF.PI / 180;
            for (int row = 0; row < 5 && c.Width > 0; row++)
            {
                float d = front - row * 20;
                if (d < from) break;
                int n = Math.Clamp((int)(d * arc / (row < 3 ? 17 : 26)), 1, 13);
                for (int i = 0; i < n; i++)
                {
                    float way = c.Dir + c.Width * ((i + 0.5f + (row & 1) * 0.3f * (Rnd(c.Seed, i, 74) - 0.5f)) / n - 0.5f), at = d + (row == 0 ? 0 : 12 * (Rnd(c.Seed + row, i, 75) - 0.5f));
                    if (row == 0) Put(o, FxShape.Streak, FxRamp.Fire, Even(Math.Min(44, d * arc / n + 6)), 3, Cos(way) * at, Sin(way) * at, 0.9f * gone, way + 90);
                    int size = Even(36 - 4 * row + 8 * Rnd(c.Seed + row, i, 76));
                    Put(o, FxShape.Flame, FxRamp.Fire, size, (int)(t * 16) + i + row & 3, Cos(way) * at, Sin(way) * at + size * 0.4f, (1 - 0.18f * row) * gone);
                }
            }
            // Broken on the stone: thrown up and aside, never past it.
            if (c.Count == 1 && front >= to)
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 2; k++)
                    {
                        float p = U(t, 0.1f, 0.5f), out_ = 12 + 20 * p + 8 * k;
                        Put(o, FxShape.Flame, FxRamp.Gold, Even(20 * (1 - p) + 6), (int)(t * 16) + k, dx * (to - 6 * p) - dy * side * out_, dy * (to - 6 * p) + dx * side * out_ + 10, 1 - p);
                    }
            return life;
        }

        // What bursts off a stone down its own shade: Size how far, Width how wide, Dir which way.
        static float TitanSlag(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float L = Math.Max(32, c.Size), W = Math.Max(16, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir);
            if (t < 0.12f) FxLayers.Light(o, FxRamp.Fire, 90, 1 - t * 6, 0, 8, 3);
            for (int i = 0; i < 20; i++)
            {
                float speed = 0.5f + 0.5f * Rnd(c.Seed, i, 69), p = U(t, 0.01f * (i % 4), 0.22f + 0.22f * speed);
                if (p <= 0) continue;
                float far = L * (0.25f + 0.75f * SkillFx.Frac(i * 0.618f)) * Out(p), aside = W * 0.46f * (2 * SkillFx.Frac(i * 0.382f + 0.1f) - 1) * (0.35f + 0.65f * p);
                float x = dx * far - dy * aside, y = dy * far + dx * aside + 10 * (1 - p), lie = 1 - U(t, 0.45f, life);
                if (p < 1) Put(o, FxShape.Shard, i % 3 == 0 ? FxRamp.Fire : FxRamp.Smoke, Even(12 + 10 * Rnd(c.Seed, i, 70)), i % 3 == 0 ? 1 : 2, x, y, 1, c.Dir + 26 * (Rnd(c.Seed, i, 71) - 0.5f));
                // Stuck smoking in the floor where it fell.
                else Put(o, FxShape.Chunk, i % 3 == 0 ? FxRamp.Fire : FxRamp.Smoke, 3 + (i & 3), 4 + (i & 3), x, y, lie);
                if (p < 1 && i % 2 == 0) Put(o, FxShape.Streak, FxRamp.Fire, Even(26 * (1 - p) + 6), 2, x - dx * 14, y - dy * 14, 0.8f, c.Dir);
            }
            FxLayers.Plumes(o, 3, t, 0.05f, 24, c.Seed, dx * L * 0.3f, dy * L * 0.3f, 0.5f);
            return life;
        }

        // The furrow a bowled boulder tears: Size how far, Width how wide, Dir which way.
        static float TitanFurrow(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.3f, life = 1.05f;
            float L = Math.Max(32, c.Size), W = Math.Max(16, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = Math.Clamp((int)(L / 26), 3, 14);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, own = t - run * along;
                if (own < 0) continue;
                float x = dx * L * along, y = dy * L * along;
                Put(o, FxShape.Crack, FxRamp.Fire, SkillFxArt.Step4(30), SkillFxArt.SplitFrame(i + c.Seed, own < 0.2f ? 0 : own < 0.45f ? 1 : 2), x, y, U(life - t, 0, 0.3f), c.Dir + 8 * (Rnd(c.Seed, i, 72) - 0.5f), true);
                float p = U(own, 0, 0.42f);
                if (p >= 1) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    float off = side * W * (0.3f + 0.32f * Out(p)), hop = 4 * (9 + 8 * Rnd(c.Seed, i, 73)) * p * (1 - p);
                    Put(o, FxShape.Chunk, side > 0 == ((i & 1) == 0) ? FxRamp.Smoke : FxRamp.Fire, 4 + (i & 1), 4 + (i & 3), x - dy * off, y + dx * off + hop, 1 - p * p);
                }
                if ((i & 1) == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(12 + 14 * p), Math.Min(3, (int)(p * 4)), x, y, 0.7f * (1 - p));
            }
            return life;
        }

        // A thick stream breaking out and running to its end: a front of molten lumps shouldering forward, drops thrown
        // ahead and off both banks, and red steam and ash standing over where it has gone by.
        static float TitanFlow(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.32f, life = 1.15f;
            float L = Math.Max(24, c.Size), W = Math.Max(16, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir), head = L * U(t, 0, run);
            FxLayers.Light(o, FxRamp.Fire, Math.Min(120, W * 1.4f), 1 - U(t, run, 0.7f), dx * head, dy * head, t < run ? 2 : 1);
            if (t < 0.12f) FxLayers.Light(o, FxRamp.Fire, Math.Min(90, W), 1, 0, 0, 3);
            int wide = Math.Clamp((int)(W / 9), 3, 8);
            if (t < run + 0.18f)
            {
                float set = U(t, run, run + 0.18f);
                for (int i = 0; i < wide; i++)
                {
                    float side = 2 * (i + 0.5f) / wide - 1, across = side * W * 0.43f, back = 0.24f * W * side * side + 5 * Rnd(c.Seed, i, 81) + 2 * Sin(t * 900 + i * 90);
                    float along = Math.Max(0, head - back - 4);
                    Gobbet(o, (15 - 4 * Math.Abs(side)) * (1 - 0.4f * set), 0.12f + 0.3f * Math.Abs(side) + 0.5f * set, t, i, dx * along - dy * across, dy * along + dx * across, 1 - set);
                    // Thrown on ahead of it.
                    float q = SkillFx.Frac(t * 5 + i * 0.37f), far = along + 6 + 20 * q;
                    if (t < run) Gobbet(o, 5 - 3 * q, 0.2f + 0.5f * q, t, i + 9, dx * far - dy * across * 1.05f, dy * far + dx * across * 1.05f + 36 * q * (1 - q), 1 - q * q);
                }
            }
            int stations = Math.Clamp((int)(L / 22), 2, 11);
            for (int i = 0; i < stations; i++)
            {
                float along = (i + 0.5f) / stations, own = t - run * along;
                if (own < 0) continue;
                float x = dx * L * along, y = dy * L * along;
                int side = (i & 1) == 0 ? 1 : -1;
                float p = own / 0.45f;
                if (p < 1)
                {
                    // Off the banks, and back down in drops.
                    for (int k = 0; k < 2; k++)
                    {
                        float off = (k == 0 ? side : -side) * W * (0.42f + 0.3f * Out(p)) * (k == 0 ? 1 : 0.85f), hop = 4 * (11 + 9 * Rnd(c.Seed, i + 20 * k, 82)) * p * (1 - p);
                        Gobbet(o, (k == 0 ? 7 : 5) * (1 - 0.6f * p), 0.15f + 0.8f * p, t, i + k, x - dy * off, y + dx * off + hop, 1 - p * p * p);
                    }
                }
                float s = U(own, 0.12f, 0.8f);
                if (s <= 0 || s >= 1) continue;
                float sway = W * 0.3f * (2 * Rnd(c.Seed, i, 83) - 1);
                if (i % 2 == 0) Put(o, FxShape.Smoke, FxRamp.Danger, Even(12 + 14 * s), Math.Min(3, (int)(s * 4)), x - dy * sway, y + dx * sway + 6 + 22 * s, 0.6f * (1 - s));
                else Put(o, FxShape.Plume, FxRamp.Smoke, Even(10 + 8 * s), Math.Min(5, (int)(s * 6)), x - dy * sway, y + dx * sway + 8 + 26 * s, 0.7f * (1 - s));
                Put(o, FxShape.Dot, FxRamp.Smoke, 2, i & 1, x + dy * sway + 5 * Sin(s * 300 + i * 50), y - dx * sway + 34 * s, 1 - s);
            }
            return life;
        }

        // A vent spewing: gouts of molten iron lobbed out over a wedge, far ones last, each splashing flat where it drops
        // and smoking there.
        static float TitanSpew(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.15f;
            float R = Math.Max(24, c.Size), wide = Math.Clamp(c.Width, 20, 300), reach = R * Out(U(t, 0, 0.32f));
            FxLayers.Light(o, FxRamp.Fire, Math.Min(130, R * 0.9f), 1 - U(t, 0.3f, 0.8f), Cos(c.Dir) * reach * 0.55f, Sin(c.Dir) * reach * 0.55f, t < 0.08f ? 3 : 1);
            // Its mouth, still welling after.
            for (int i = 0; i < 4; i++)
            {
                float q = SkillFx.Frac(t * 2.6f + i * 0.25f), dir = c.Dir + 50 * (Rnd(c.Seed, i, 101) - 0.5f);
                if (t < 0.6f) Gobbet(o, 11 - 5 * q, 0.1f + 0.5f * q, t, i, Cos(dir) * 18 * q, Sin(dir) * 18 * q + 40 * q * (1 - q), 1 - U(t, 0.4f, 0.6f));
            }
            int n = Math.Clamp((int)(wide * R / 57.3f / 9), 10, 20);
            for (int i = 0; i < n; i++)
            {
                float far = R * (float)Math.Sqrt((i + 0.6f) / n), dir = c.Dir + wide * (SkillFx.Frac(i * 0.618f + 0.1f * Rnd(c.Seed, i, 102)) - 0.5f) * 0.94f;
                float air = 0.16f + 0.24f * far / R, own = t - 0.05f * Rnd(c.Seed, i, 103), x = Cos(dir) * far, y = Sin(dir) * far;
                if (own < 0) continue;
                float size = 9 + 5 * Rnd(c.Seed, i, 104);
                if (own < air)
                {
                    float p = own / air, hop = (20 + 0.16f * far) * 4 * p * (1 - p);
                    Gobbet(o, size, 0.05f + 0.3f * p, t, i, x * p, y * p + hop, 1);
                    // The string it drags.
                    for (int k = 1; k <= 2; k++)
                    {
                        float b = p - 0.09f * k;
                        if (b > 0) Gobbet(o, size * (0.75f - 0.22f * k), 0.25f + 0.25f * k, t, i + k, x * b, y * b + (20 + 0.16f * far) * 4 * b * (1 - b), 0.9f);
                    }
                    continue;
                }
                float s = (own - air) / 0.55f;
                if (s >= 1) continue;
                Gobbet(o, size * (1.25f - 0.5f * s), 0.4f + 0.6f * s, 0, i, x, y, Math.Min(1, 2.5f * (1 - s)));
                if (s < 0.45f)
                    for (int k = -1; k <= 1; k += 2) Gobbet(o, 4, 0.3f + s, t, i + k + 1, x + k * 24 * s, y + 90 * s * (0.45f - s), 1 - s);
                if (i % 3 == 0) Put(o, FxShape.Smoke, FxRamp.Danger, Even(9 + 12 * s), Math.Min(3, (int)(s * 4)), x, y + 5 + 22 * s, 0.6f * (1 - s));
            }
            return life;
        }

        // A crust stoked till it gives: its slabs heaved up off the glow and dropped back, fire out of the seams between.
        static float TitanStoke(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.05f;
            float L = Math.Max(24, c.Size), W = Math.Max(16, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir);
            for (int i = 0; i < 3; i++) FxLayers.Light(o, FxRamp.Fire, Math.Min(100, W * 1.1f), 0.95f * (1 - U(t, 0.15f, 0.7f)), dx * L * (i + 0.5f) / 3, dy * L * (i + 0.5f) / 3, t < 0.07f ? 3 : 1);
            int n = Math.Clamp((int)(L / 16), 4, 14);
            for (int i = 0; i < n; i++)
            {
                float own = t - 0.12f * Rnd(c.Seed, i, 91);
                if (own < 0) continue;
                float along = (i + 0.2f + 0.6f * Rnd(c.Seed, i, 92)) / n * L, across = W * 0.34f * (2 * SkillFx.Frac(i * 0.618f + 0.1f * Rnd(c.Seed, i, 93)) - 1);
                float x = dx * along - dy * across, y = dy * along + dx * across, lean = (Rnd(c.Seed, i, 94) - 0.5f) * 110;
                Put(o, FxShape.Crack, FxRamp.Fire, SkillFxArt.Step4(20 + 10 * Rnd(c.Seed, i, 95)), SkillFxArt.SplitFrame(i + c.Seed, own < 0.35f ? 0 : own < 0.65f ? 1 : 2), x, y, U(life - t, 0, 0.3f), c.Dir + lean, true);
                float p = own / (0.36f + 0.1f * Rnd(c.Seed, i, 96));
                if (p < 1)
                {
                    float hop = 4 * (12 + 12 * Rnd(c.Seed, i, 97)) * p * (1 - p);
                    Put(o, FxShape.Chunk, FxRamp.Smoke, 8 + 2 * (i % 3), i & 3, x - dy * 8 * p * Math.Sign(across), y + dx * 8 * p * Math.Sign(across) + 3 + hop, 1);
                    int tall = Even(22 * Sin(180 * Math.Min(1, p * 1.05f)));
                    if (tall > 3) Put(o, FxShape.Flame, FxRamp.Fire, tall, (int)(t * 16) + i & 3, x + dx * 7, y + dy * 7 + tall * 0.4f, 1);
                    if ((i & 1) == 0) Gobbet(o, 6 - 3 * p, 0.1f + 0.8f * p, t, i, x + 14 * p * (i % 4 == 0 ? 1 : -1), y + hop * 1.5f, 1 - p * p);
                }
                float s = U(own, 0.2f, 0.85f);
                if (s > 0 && s < 1 && i % 3 != 2) Put(o, FxShape.Smoke, i % 3 == 0 ? FxRamp.Danger : FxRamp.Smoke, Even(10 + 12 * s), Math.Min(3, (int)(s * 4)), x, y + 8 + 24 * s, 0.6f * (1 - s));
            }
            return life;
        }

        static bool TitanWorks(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.TitanFalling: life = TitanFalling(c, t, o); return true;
                case BossFx.TitanCrater: life = TitanCrater(c, t, o); return true;
                case BossFx.TitanHeat: life = TitanHeat(c, t, o); return true;
                case BossFx.TitanSlag: life = TitanSlag(c, t, o); return true;
                case BossFx.TitanFurrow: life = TitanFurrow(c, t, o); return true;
                case BossFx.TitanFlow: life = TitanFlow(c, t, o); return true;
                case BossFx.TitanStoke: life = TitanStoke(c, t, o); return true;
                case BossFx.TitanSpew: life = TitanSpew(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
