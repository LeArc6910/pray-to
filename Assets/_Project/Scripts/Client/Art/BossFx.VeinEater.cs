using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // What is the vein eater's alone on his beats (Docs/Bosses.md, 그룸): the ore in him coming out over the whole of the
    // mark. Lumps of iron slam down with sparks off them; crystals run up out of the floor one after another and break;
    // coal goes off in several balls and leaves soot; and what comes whatever he ate is the mine itself, its roof.
    static partial class BossEffects
    {
        // The mark's size in squares of a tile, for how much is thrown over it.
        static float VeinArea(in BossContext c)
        {
            const float tile = 16 * 16;
            switch (c.Form)
            {
                case HazardForm.Band: return 2 * c.Width * c.Size / tile;
                case HazardForm.Cone: return MathF.PI * c.Size * c.Size * Math.Clamp(c.Width, 10, 360) / 360 / tile;
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    float outer = VeinOuter(c);
                    return MathF.PI * (outer * outer - c.Inner * c.Inner) / tile;
                }
                default: return MathF.PI * c.Size * c.Size / tile;
            }
        }

        // A ring that covers the rest of the floor is thrown over only as far as is seen.
        static float VeinOuter(in BossContext c) => Math.Min(c.Size, c.Inner + 6 * 16);

        // The i-th of n places spread evenly over the mark, in the order they are far along it.
        static (float X, float Y) VeinSpot(in BossContext c, int i, int n)
        {
            float u = (i + 0.5f) / n, side = SkillFx.Frac(i * 0.618034f + (c.Seed & 15) * 0.077f);
            float far, way;
            switch (c.Form)
            {
                case HazardForm.Band:
                {
                    float off = (2 * side - 1) * c.Width * 0.85f;
                    return (Cos(c.Dir) * c.Size * u - Sin(c.Dir) * off, Sin(c.Dir) * c.Size * u + Cos(c.Dir) * off);
                }
                case HazardForm.Cone:
                    (far, way) = (c.Size * MathF.Sqrt(u) * 0.95f, c.Dir + Math.Clamp(c.Width, 10, 360) * 0.45f * (2 * side - 1));
                    break;
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    float outer = VeinOuter(c);
                    (far, way) = (MathF.Sqrt(c.Inner * c.Inner + (outer * outer - c.Inner * c.Inner) * (0.06f + 0.88f * u)), 360 * side);
                    break;
                }
                default:
                    (far, way) = (c.Size * 0.9f * MathF.Sqrt(u), 360 * side);
                    break;
            }
            return (Cos(way) * far, Sin(way) * far);
        }

        // A lump lit from above, in an element's colours.
        static void VeinLump(List<FxStamp> o, FxRamp ramp, float size, int i, float x, float y, float alpha)
        {
            Put(o, FxShape.Lump, FxRamp.Smoke, Even(size + 3), 4 * 4 + (i & 3), x, y - 1, alpha);
            Put(o, FxShape.Lump, ramp, Even(size), 4 * 3 + (i & 3), x, y, alpha);
            Put(o, FxShape.Lump, ramp, Even(size * 0.6f), 4 + ((i + 1) & 3), x - size * 0.1f, y + size * 0.14f, alpha);
        }

        static void VeinLight(in BossContext c, FxRamp ramp, float strength, List<FxStamp> o)
        {
            var (x, y) = c.Form == HazardForm.Band || c.Form == HazardForm.Cone ? (Cos(c.Dir) * c.Size * 0.5f, Sin(c.Dir) * c.Size * 0.5f) : (0, 0);
            FxLayers.Light(o, ramp, Math.Min(170, c.Form == HazardForm.Band ? c.Size * 0.5f : c.Size), strength, x, y, 2);
        }

        // Iron: every lump strikes at once, jumps a hand's breadth and lies there, sparks flying off it.
        static float VeinIron(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.0f;
            int n = Math.Clamp((int)(VeinArea(c) / 4.5f), 3, 12);
            VeinLight(c, FxRamp.Fire, 0.9f * (1 - U(t, 0.05f, 0.45f)), o);
            for (int i = 0; i < n; i++)
            {
                var (x, y) = VeinSpot(c, i, n);
                float own = t - 0.05f * Rnd(c.Seed, i, 51), size = 15 + 9 * Rnd(c.Seed, i, 52);
                if (own < 0) continue;
                float hop = 26 * U(own, 0.05f, 0.3f) * (1 - U(own, 0.05f, 0.3f)), fade = 1 - U(own, 0.6f, life - 0.05f);
                if (own < 0.09f) Put(o, FxShape.Glint, FxRamp.Gold, Even(size * 1.9f), 2, x, y + 2, 1);
                Put(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(size * 1.9f), SkillFxArt.SplitFrame(i + c.Seed, 2), x, y - 3, 0.9f * fade, 180 * Rnd(c.Seed, i, 53), true);
                VeinLump(o, FxRamp.Steel, size, i, x, y + hop, fade);
                // One long spark each side.
                float p = U(own, 0.01f, 0.34f);
                if (p < 1 && i < 10)
                {
                    float way = 30 + 120 * Rnd(c.Seed, i, 54);
                    Put(o, FxShape.Ember, FxRamp.Fire, 8, (int)(p * 2.9f), x + Cos(way) * 30 * p, y + Sin(way) * 30 * p - 26 * p * p, 1 - p * p, way);
                }
            }
            return life;
        }

        // Crystal: shards jab up from one end of the mark to the other, stand a breath, and burst.
        static float VeinCrystal(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.16f, stand = 0.36f, life = 0.86f;
            int n = Math.Clamp((int)(VeinArea(c) / 3.4f), 4, 12);
            VeinLight(c, FxRamp.Spirit, 0.75f * (1 - U(t, 0.2f, 0.5f)), o);
            for (int i = 0; i < n; i++)
            {
                float own = t - run * i / n;
                if (own < 0) continue;
                var (x, y) = VeinSpot(c, i, n);
                // One in three stands tall, the rest are stubs round it; each out of a heap of broken earth.
                float tall = i % 3 == 0 ? 32 + 14 * Rnd(c.Seed, i, 61) : 13 + 9 * Rnd(c.Seed, i, 61), lean = 50 * (Rnd(c.Seed, i, 62) - 0.5f);
                EarthLump(o, i % 3 == 0 ? 15 : 10, i + c.Seed, x, y - 2, 1 - U(t, 0.55f, life - 0.04f));
                if (own < stand)
                {
                    int size = Even(tall * Out(U(own, 0, 0.07f)));
                    if (size < 4) continue;
                    Put(o, FxShape.Shard, FxRamp.Spirit, Even(size * 0.62f), 2, x + 6 * (lean > 0 ? -1 : 1), y + size * 0.24f, 1, 90 - lean + 34 * (lean > 0 ? 1 : -1));
                    Put(o, FxShape.Shard, FxRamp.Spirit, size, 2, x, y + size * 0.42f, 1, 90 - lean);
                    if (own < 0.08f) Put(o, FxShape.Glint, FxRamp.Spirit, 14, 1, x, y + size * 0.8f, 1);
                }
                else
                {
                    // Broken: three splinters off each, spinning.
                    float p = U(own, stand, life - run);
                    for (int k = 0; k < 3; k++)
                    {
                        float way = 40 + 50 * k + 30 * Rnd(c.Seed, i, 63 + k);
                        Put(o, FxShape.Shard, FxRamp.Spirit, 8 - 2 * k, 0, x + Cos(way) * 20 * p, y + tall * 0.4f + Sin(way) * 14 * p - 34 * p * p, 1 - p * p, way + 300 * p);
                    }
                }
            }
            return life;
        }

        // Coal: the floor lifts in several balls of fire, one just after another, and is left black and smoking.
        static float VeinCoal(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.35f;
            float area = VeinArea(c);
            // A round mark not too wide goes off as one ball as wide as it is; a wider one, or a strip, as several.
            bool one = c.Form == HazardForm.Circle && c.Size <= 76;
            int n = one ? 1 : Math.Clamp((int)(area / 14), 2, 8);
            float R = one ? c.Size * 0.92f : Math.Clamp(18 * MathF.Sqrt(area / n / MathF.PI), 22, 62);
            VeinLight(c, FxRamp.Fire, 1 - U(t, 0.1f, 0.6f), o);
            for (int i = 0; i < n; i++)
            {
                var (x, y) = one ? (0, 0) : VeinSpot(c, i, n);
                float from = 0.05f * ((i * 3 + c.Seed) % n);
                FxLayers.Scorch(o, t, from + 0.08f, life, R * 0.95f, c.Seed + i, x, y);
                FxLayers.Ball(o, FxRamp.Fire, t, from, R * (one ? 1 : 0.8f + 0.35f * Rnd(c.Seed, i, 73)), (i + c.Seed) & 3, x, y);
                FxLayers.Pall(o, t, from + 0.26f, R * 0.9f, x, y + 6);
                // Burning lumps thrown out of it.
                for (int k = 0; k < 3; k++)
                {
                    float p = U(t - from, 0.03f, 0.6f);
                    if (p <= 0 || p >= 1) continue;
                    float way = 360 * Rnd(c.Seed, i * 3 + k, 71), far = R * (0.6f + 0.7f * Rnd(c.Seed, i * 3 + k, 72)) * p;
                    Put(o, FxShape.Chunk, FxRamp.Smoke, 5, 4 + (k & 3), x + Cos(way) * far, y + Sin(way) * far * 0.8f + 90 * p * (1 - p), 1 - p * p);
                    Put(o, FxShape.Dot, FxRamp.Fire, 2, 2, x + Cos(way) * far, y + Sin(way) * far * 0.8f + 90 * p * (1 - p) + 1, 1 - p);
                }
            }
            return life;
        }

        // The mine: rock let go from the roof, broken where it lands, in dust.
        static float VeinRoof(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            int n = Math.Clamp((int)(VeinArea(c) / 5), 3, 14);
            for (int i = 0; i < n; i++)
            {
                var (x, y) = VeinSpot(c, i, n);
                float own = t - 0.12f * Rnd(c.Seed, i, 81), size = 11 + 9 * Rnd(c.Seed, i, 82);
                if (own < 0) continue;
                float part = Out(U(own, 0, 0.2f)), fade = 1 - U(own, 0.45f, life - 0.12f);
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(size * (1.3f + 1.1f * part)), Math.Min(3, (int)(own * 6)), x, y - 2, 0.8f * (1 - U(own, 0.1f, 0.6f)), 0, true);
                // In two halves.
                for (int half = -1; half <= 1; half += 2)
                    Put(o, FxShape.Lump, FxRamp.Dust, Even(size * (half < 0 ? 0.8f : 0.6f)), 4 * (half < 0 ? 3 : 4) + (i & 3), x + half * size * 0.36f * part, y + (half < 0 ? 1 : 0), fade);
                float p = U(own, 0, 0.45f);
                if (p < 1) Put(o, FxShape.Chunk, FxRamp.Dust, 4, 4 + (i & 3), x + (Rnd(c.Seed, i, 83) - 0.5f) * 40 * p, y + 4 * 18 * p * (1 - p), 1 - p * p);
            }
            return life;
        }

        // A lump of iron as big as a man, let fall and left lying (Progress: for so many seconds) for a shock to break on:
        // sunk in cracked floor, a glint going over it, and shaking as it is about to burst.
        static float VeinLumpLying(in BossContext c, float t, List<FxStamp> o)
        {
            float life = Math.Max(0.4f, c.Progress), size = Math.Clamp(c.Size * 0.95f, 28, 48), left = life - t;
            float drop = 40 * (1 - U(t, 0, 0.06f)), shake = left < 0.5f ? ((int)(t * 30) & 1) * 2 - 1 : 0;
            Put(o, FxShape.Crack, FxRamp.Smoke, SkillFxArt.Step4(size * 1.7f), SkillFxArt.SplitFrame(c.Seed, 2), 0, -size * 0.2f, 0.9f, 180 * Rnd(c.Seed, 0, 91), true);
            for (int i = 0; i < 3; i++)
            {
                float side = i == 0 ? -0.42f : i == 1 ? 0.44f : 0;
                VeinLump(o, FxRamp.Steel, size * (i == 2 ? 1 : 0.6f), i + c.Seed, side * size + shake, (i == 2 ? size * 0.2f : -size * 0.12f) + drop, 1);
            }
            float glint = t * 0.8f % 1;
            if (glint < 0.2f) Put(o, FxShape.Glint, FxRamp.Gold, 14, 1 + (int)(glint * 10) % 2, size * (0.25f - glint), size * 0.45f, 1);
            // Red in its cracks before it goes.
            if (left < 0.6f) FxLayers.Light(o, FxRamp.Fire, size * 1.6f, 0.7f * (1 - left / 0.6f), 0, 0, 2);
            return life;
        }

        // ---- the earth he digs ----

        // Brown earth, dark to pale, multiplied over the plain greys (FxStamp.Tint).
        static readonly uint[] EarthTints = { 0x1745038, 0x18A6648, 0x1B48C62 };

        static void Clod(List<FxStamp> o, FxShape shape, int tint, int size, int frame, float x, float y, float alpha = 1, float angle = 0, bool ground = false)
        {
            int from = o.Count;
            Put(o, shape, FxRamp.Plain, size, frame, x, y, alpha, angle, ground);
            for (int i = from; i < o.Count; i++)
            {
                var one = o[i];
                one.Tint = EarthTints[tint];
                o[i] = one;
            }
        }

        // A clod of earth lit from above.
        static void EarthLump(List<FxStamp> o, float size, int i, float x, float y, float alpha)
        {
            Clod(o, FxShape.Lump, 0, Even(size + 3), 4 * 3 + (i & 3), x, y - 1, alpha);
            Clod(o, FxShape.Lump, 1, Even(size), 4 * 2 + (i & 3), x, y, alpha);
            Clod(o, FxShape.Lump, 2, Even(size * 0.55f), 4 + ((i + 1) & 3), x - size * 0.1f, y + size * 0.16f, alpha);
        }

        // A piece of his tunnel: the ground heaves over him, breaks, and falls to both sides of the furrow.
        static float VeinDig(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float heave = MathF.Sin(MathF.PI * U(t, 0, 0.3f)), gone = 1 - U(t, 0.4f, life);
            for (int i = 0; i < 5; i++)
            {
                float way = 72 * i + 50 * Rnd(c.Seed, i, 101), far = c.Size * (0.3f + 0.6f * Out(U(t, 0.02f, 0.3f)));
                EarthLump(o, 9 + 6 * Rnd(c.Seed, i, 102), i + c.Seed, Cos(way) * far, Sin(way) * far * 0.85f + 15 * heave, gone);
            }
            for (int i = 0; i < 4; i++)
            {
                float p = U(t, 0.02f * i, 0.55f);
                if (p <= 0 || p >= 1) continue;
                float way = 360 * Rnd(c.Seed, i, 103), far = c.Size * (0.7f + 0.9f * Rnd(c.Seed, i, 104)) * p;
                Clod(o, FxShape.Chunk, 1, 5, 4 + (i & 3), x: Cos(way) * far, y: Sin(way) * far * 0.8f + 110 * p * (1 - p), alpha: 1 - p * p);
            }
            float puff = U(t, 0.04f, 0.6f);
            if (puff > 0 && puff < 1) Clod(o, FxShape.Smoke, 2, Even(c.Size * (1 + 0.6f * puff)), Math.Min(3, (int)(puff * 4)), 0, 5 + 8 * puff, 0.55f * (1 - puff), 0, true);
            return life;
        }

        // Up out of the ground: a fountain of earth thrown high from the middle, coming down all over the mark.
        static float VeinBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.05f;
            int n = Math.Clamp((int)(VeinArea(c) / 3.2f), 7, 18);
            float up = Out(U(t, 0, 0.16f)) * (1 - U(t, 0.3f, 0.6f)), R = Math.Min(c.Size, 60);
            // The column itself.
            if (up > 0.05f)
                for (int i = 0; i < 4; i++)
                {
                    float high = up * (10 + 15 * i);
                    EarthLump(o, (0.62f - 0.1f * i) * R, i + c.Seed, 4 * (Rnd(c.Seed, i, 111) - 0.5f), high, 1);
                }
            for (int i = 0; i < n; i++)
            {
                var (x, y) = VeinSpot(c, i, n);
                float from = 0.03f + 0.08f * Rnd(c.Seed, i, 112), flight = 0.34f + 0.2f * Rnd(c.Seed, i, 113), p = U(t, from, from + flight);
                if (p <= 0) continue;
                float size = 7 + 9 * Rnd(c.Seed, i, 114), high = (70 + 60 * Rnd(c.Seed, i, 115)) * 4 * p * (1 - p) * 0.55f;
                if (p >= 1)
                {
                    float since = t - from - flight;
                    if (since < 0.22f) Clod(o, FxShape.Smoke, 2, Even(size * 1.8f), (int)(since * 18), x, y, 0.6f, 0, true);
                }
                EarthLump(o, size, i, x * p, y * p + high, 1 - U(t, 0.72f, life - 0.05f));
            }
            return life;
        }

        // Earth and ore flung out in front of him as he comes up, over the whole wedge.
        static float VeinSpray(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            const int n = 18;
            for (int i = 0; i < n; i++)
            {
                var (x, y) = VeinSpot(c, i, n);
                float flight = 0.2f + 0.3f * (i + 0.5f) / n, p = U(t, 0, flight), size = 8 + 10 * Rnd(c.Seed, i, 122);
                float high = 60 * p * (1 - p) * (1 + (float)i / n);
                if (p < 1) Clod(o, FxShape.Smoke, 2, Even(size * 1.3f), 1, x * Math.Max(0, p - 0.12f), y * Math.Max(0, p - 0.12f) + high * 0.7f, 0.5f);
                EarthLump(o, size, i, x * p, y * p + high, 1 - U(t, 0.6f, life - 0.05f));
            }
            return life;
        }

        // His tunnel falls in: its two lips slide together into it, and dust stands where it was.
        static float VeinFall(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.25f;
            float slide = U(t, 0, 0.3f);
            slide *= slide;
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float way = 360f * i / n + 20 * Rnd(c.Seed, i, 131), far = c.Size * (1.02f - (0.25f + 0.6f * Rnd(c.Seed, i, 132)) * slide), size = 14 + 9 * Rnd(c.Seed, i, 133);
                float drop = 12 * (1 - slide) * Rnd(c.Seed, i, 134);
                EarthLump(o, size, i + c.Seed, Cos(way) * far, Sin(way) * far * 0.9f + drop, 1 - U(t, 0.85f, life - 0.05f));
            }
            for (int i = 0; i < 5; i++)
            {
                float p = U(t, 0.2f + 0.04f * i, 1.1f);
                if (p <= 0 || p >= 1) continue;
                float way = 72 * i + 30, far = c.Size * 0.45f;
                Clod(o, FxShape.Pall, 2, Even(c.Size * 0.85f), Math.Min(5, (int)(p * 6)), Cos(way) * far, Sin(way) * far + 14 * p, 0.75f * (1 - p));
            }
            return life;
        }

        // One prong of his claw: a furrow torn from his feet outwards, wide at the root and running to a point, the earth
        // turned up along both its sides and the ore in him left standing in it. Three of them side by side are his paw.
        static float VeinClaw(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.13f, life = 0.85f;
            var ore = c.Ramp;
            float cos = Cos(c.Dir), sin = Sin(c.Dir), from = 20, reach = c.Size - from, front = U(t, 0, run);
            float root = Math.Min(16, c.Size * MathF.Tan(Math.Min(c.Width, 90) * MathF.PI / 720) * 0.7f);
            // How wide it is torn there, as a share of the way out.
            float Half(float u) => root * (1 - 0.75f * u) * MathF.Min(1, 4 * u + 0.35f);
            float glare = 1 - U(t, run, run + 0.12f);
            if (glare > 0)
            {
                // The drill's point going through.
                float at = from + reach * front;
                Put(o, FxShape.Streak, ore, Even(Math.Min(at, 90)), 3, cos * (at - 40), sin * (at - 40), glare, c.Dir);
                Put(o, FxShape.Glint, ore, 18, 2, cos * at, sin * at, glare);
            }
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, own = t - run * u;
                if (own < 0) continue;
                float far = from + reach * u, half = Half(u), fade = 1 - U(own, 0.5f, life - run), bend = 5 * MathF.Sin(u * 5 + c.Seed % 7);
                for (int side = -1; side <= 1; side += 2)
                {
                    // Thrown up, then lying along the edge.
                    float off = half * (0.5f + 0.7f * Out(U(own, 0, 0.16f))) * side + bend, hop = 16 * U(own, 0, 0.24f) * (1 - U(own, 0, 0.24f)) * 2;
                    float slip = far + 14 * (Rnd(c.Seed, i * 2 + side, 142) - 0.5f);
                    off += 5 * (Rnd(c.Seed, i * 2 + side, 143) - 0.5f);
                    EarthLump(o, 4 + 5 * (1 - u) + 9 * Rnd(c.Seed, i * 2 + side, 141) * (1 - 0.5f * u), i + side, cos * slip - sin * off, sin * slip + cos * off + hop, fade);
                }
                float x = cos * far - sin * bend, y = sin * far + cos * bend;
                if (ore == FxRamp.Spirit && i % 2 == 1)
                {
                    // Crystals left standing in it, leaning the way the claw went, shorter and shorter.
                    float tall = (26 - 12 * u) * Out(U(own, 0.02f, 0.1f));
                    if (tall > 4) Put(o, FxShape.Shard, ore, Even(tall), 2, x + cos * 4, y + tall * 0.35f, fade, 90 - 38 * cos);
                }
                else if (ore == FxRamp.Steel && i % 3 == 1) VeinLump(o, ore, 15 - 5 * u, i, x, y + 1, fade);
                if (own < 0.2f && ore != FxRamp.Dust) Put(o, FxShape.Ember, ore == FxRamp.Steel ? FxRamp.Fire : ore, 6, (int)(own * 14), x + 20 * own * (i % 2 * 2 - 1), y + 60 * own, 1, 60 + 60 * (i & 1));
            }
            return life;
        }

        static bool VeinOres(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.VeinIron: life = VeinIron(c, t, o); return true;
                case BossFx.VeinCrystal: life = VeinCrystal(c, t, o); return true;
                case BossFx.VeinCoal: life = VeinCoal(c, t, o); return true;
                case BossFx.VeinRoof: life = VeinRoof(c, t, o); return true;
                case BossFx.VeinDig: life = VeinDig(c, t, o); return true;
                case BossFx.VeinBurst: life = VeinBurst(c, t, o); return true;
                case BossFx.VeinSpray: life = VeinSpray(c, t, o); return true;
                case BossFx.VeinFall: life = VeinFall(c, t, o); return true;
                case BossFx.VeinClaw: life = VeinClaw(c, t, o); return true;
                case BossFx.VeinLump: life = VeinLumpLying(c, t, o); return true;
                default: life = 0; return false;
            }
        }
    }
}
