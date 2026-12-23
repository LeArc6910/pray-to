using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The antlion's sand on its beats (Docs/BossRemake.md 4). None of it is thrown up out of the floor: it comes down.
    // Inner is the way it runs (degrees); the rest of the shape is told as the beats' own layers have it (SurgeAt).
    static partial class BossEffects
    {
        static bool AntlionSand(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.AntlionRun: AntlionRun(c, t, o); life = float.MaxValue; return true;
                case BossFx.AntlionSlump: life = AntlionSlump(c, t, o); return true;
                case BossFx.AntlionHeap: life = AntlionHeap(c, t, o); return true;
                case BossFx.AntlionShears: life = AntlionShears(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // A place on the edge the sand goes over first, f from 0 to 1 along it.
        static (float X, float Y) SandFront(in BossContext c, float f)
        {
            switch (c.Form)
            {
                case HazardForm.Band:
                {
                    float side = Cos(c.Inner - c.Dir - 90) >= 0 ? 1 : -1, off = side * c.Width / 2, far = f * c.Size;
                    return (Cos(c.Dir) * far - Sin(c.Dir) * off, Sin(c.Dir) * far + Cos(c.Dir) * off);
                }
                case HazardForm.Cone:
                {
                    float a = c.Dir + (f - 0.5f) * c.Width * 0.96f;
                    return (Cos(a) * c.Size * 0.97f, Sin(a) * c.Size * 0.97f);
                }
                default:
                {
                    float a = c.Inner + (f - 0.5f) * 170;
                    return (Cos(a) * c.Size * 0.96f, Sin(a) * c.Size * 0.96f);
                }
            }
        }

        static float SandFrontLength(in BossContext c) => c.Form == HazardForm.Band ? c.Size : c.Form == HazardForm.Cone ? c.Size * c.Width * 0.01745f : c.Size * 3;

        // The mark while it runs: lumps rolling over one another along its foremost edge, and grains streaming after them
        // over the shape, so that which way it goes is seen from the first moment. A loop.
        static void AntlionRun(in BossContext c, float t, List<FxStamp> o)
        {
            float wx = Cos(c.Inner), wy = Sin(c.Inner), shown = Math.Min(1, 6 * c.Progress);
            int rows = Math.Clamp((int)(SandFrontLength(c) / 30), 3, 10);
            for (int i = 0; i < rows; i++)
            {
                float roll = SkillFx.Frac(t * 1.7f + Rnd(c.Seed, i, 951));
                var (x, y) = SandFront(c, (i + 0.5f) / rows);
                // Over the edge and under again.
                float ahead = 7 * roll - 3, size = 8 + 5 * Sin(180 * roll);
                Put(o, FxShape.Lump, c.Ramp, Even(size), 4 * (roll < 0.5f ? 1 : 2) + (((int)(t * 12) + i) & 3), x + wx * ahead, y + wy * ahead + 4 * Sin(180 * roll), 0.95f * shown);
            }
            int grains = Math.Clamp(rows + 3, 6, 12);
            for (int i = 0; i < grains; i++)
            {
                float u = t * 1.9f + Rnd(c.Seed, i, 953);
                int round = (int)u;
                u -= round;
                var (along, across) = SurgeSpot(c.Seed + round, i, grains, 954);
                var (x, y, _) = SurgeAt(c, along, across);
                float go = 30 * (u - 0.5f);
                Put(o, FxShape.Grains, c.Ramp, 12 + 4 * (i & 1), (int)(t * 14) + i, x + wx * go, y + wy * go, 0.9f * shown * Math.Min(1, 4 * u) * Math.Min(1, 4 - 4 * u), c.Inner);
            }
        }

        // It comes to rest: the edge heaps up against nothing, stands a moment and slumps over forward, and what was
        // behind it goes on pouring down onto it from the back.
        static float AntlionSlump(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.05f, heap = 0.1f, hang = 0.24f;
            float wx = Cos(c.Inner), wy = Sin(c.Inner), length = SandFrontLength(c);
            int rows = Math.Clamp((int)(length / 22), 5, 15);
            for (int i = 0; i < rows; i++)
            {
                float own = t - 0.05f * Rnd(c.Seed, i, 961);
                if (own < 0) continue;
                var (x, y) = SandFront(c, (i + 0.5f) / rows);
                float tall = 15 + 9 * Rnd(c.Seed, i, 962), up = own < heap ? Out(own / heap) : 1 - U(own, hang, 0.6f), over = 24 * Out(U(own, hang, 0.75f)), fade = 1 - U(own, 0.55f, life - 0.05f);
                // The drift itself, a dark foot under a lit crest, sinking as it runs on.
                Put(o, FxShape.Lump, c.Ramp, Even(tall * (1 + 0.35f * (1 - up))), 8 + (i & 3), x + wx * over * 0.5f, y + wy * over * 0.5f + 2, 0.9f * fade);
                Put(o, FxShape.Lump, c.Ramp, Even(tall * 0.75f), 4 + (((int)(t * 9) + i) & 3), x + wx * over, y + wy * over + 3 + tall * 0.6f * up, fade);
                if ((i & 1) != 0 || own < hang) continue;
                float q = U(own, hang, 0.85f);
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(13 + 9 * q), Math.Min(3, (int)(q * 4)), x + wx * (over + 14 * q), y + wy * (over + 14 * q) + 6 * q, 0.8f * (1 - q));
            }
            // Still pouring: grains running down over the shape to the heap.
            for (int i = 0; i < 16; i++)
            {
                var (along, across) = SurgeSpot(c.Seed, i, 16, 965);
                float q = (t - 0.28f * Rnd(c.Seed, i, 967)) / 0.45f;
                if (q < 0 || q >= 1) continue;
                var (x, y, _) = SurgeAt(c, along, across);
                float go = 34 * q * q;
                Put(o, FxShape.Grains, c.Ramp, 12 + 4 * (i & 1), (int)(t * 14) + i, x + wx * go, y + wy * go, 1 - q * q, c.Inner);
            }
            if (t < 0.3f)
                for (int i = 0; i < 3; i++)
                {
                    var (x, y) = SandFront(c, (i + 0.5f) / 3);
                    FxLayers.Light(o, FxRamp.Gold, Math.Min(110, length * 0.4f), 0.5f * (1 - t / 0.3f), x, y);
                }
            return life;
        }

        // A load of sand come down in one place: poured from above, a cone of it that stands, then its sides giving way
        // all round until it lies flat.
        static float AntlionHeap(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f, pour = 0.14f;
            float R = c.Size, high = Math.Min(40, R * 0.75f), up = t < 0.09f ? Out(t / 0.09f) : 1 - U(t, 0.26f, 0.8f), fade = 1 - U(t, 0.6f, life - 0.05f);
            if (t < pour)
                for (int i = 0; i < 8; i++)
                {
                    float x = (Rnd(c.Seed, i, 971) - 0.5f) * R * 0.8f, y = high + 60 * (1 - t / pour) * (0.5f + 0.5f * Rnd(c.Seed, i, 972));
                    Put(o, FxShape.Grains, c.Ramp, 16, (int)(t * 20) + i, x, y, 0.9f, -90);
                }
            // Courses of the cone, the widest at the foot; as it goes down the lowest runs out furthest.
            for (int course = 0; course < 3; course++)
            {
                int n = 9 - 3 * course;
                float wide = R * (0.62f - 0.24f * course) + R * 0.36f * (1 - up) * (course == 0 ? 1 : 0.7f);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f * (course & 1)) * 360f / n + 20 * Rnd(c.Seed, i + 10 * course, 973), size = Math.Clamp(R * 0.42f, 10, 26) * (0.8f + 0.3f * Rnd(c.Seed, i + 10 * course, 974));
                    Put(o, FxShape.Lump, c.Ramp, Even(size), 4 * (2 - course) + (i & 3), Cos(a) * wide, Sin(a) * wide * 0.72f + high * up * course * 0.42f, fade);
                }
            }
            Dust(o, FxRamp.Dust, 10, t, 0.05f, R * 0.7f, R * 0.35f + 8, c.Seed, life: 0.65f);
            // Little runs of grains down its sides.
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36 + 14 * Rnd(c.Seed, i, 975), q = (t - 0.2f - 0.25f * Rnd(c.Seed, i, 976)) / 0.4f;
                if (q < 0 || q >= 1) continue;
                float far = R * (0.3f + 0.75f * q);
                Put(o, FxShape.Grains, c.Ramp, 10, (int)(t * 14) + i, Cos(a) * far, Sin(a) * far * 0.8f + high * up * (1 - q) * 0.6f, 1 - q * q, a);
            }
            if (t < 0.25f) FxLayers.Light(o, FxRamp.Gold, Math.Min(120, R * 1.6f), 0.6f * (1 - t / 0.25f));
            return life;
        }

        // The jaws drawn shut over the wedge: a row of teeth swept in from each side of it with the sand they cut heaped
        // before them, and where they meet the line of the bite left in the floor.
        static float AntlionShears(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f, shut = 0.12f;
            float R = c.Size, half = Math.Min(80, c.Width / 2), p = Math.Min(1, t / shut), swept = 1 - p * p, fade = 1 - U(t, 0.16f, 0.4f);
            int teeth = Math.Clamp((int)(R / 17), 5, 10);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < teeth; i++)
                {
                    float f = (i + 0.7f) / teeth, far = R * f * 0.98f;
                    // A sickle: bowed out in the middle, its tip coming in ahead.
                    float a = c.Dir + side * (half * swept + (2 + 10 * Sin(180 * f)) * (0.4f + 0.6f * swept)), x = Cos(a) * far, y = Sin(a) * far;
                    if (fade > 0)
                    {
                        Put(o, FxShape.Shard, FxRamp.Holy, Even(12 + 6 * Sin(180 * f)), 0, x, y, fade, a - side * 78);
                        if (p < 1) Put(o, FxShape.Lump, c.Ramp, Even(10 + 5 * (i & 1)), 4 + (i & 3), Cos(a - side * 5) * far, Sin(a - side * 5) * far, 0.9f);
                    }
                }
            if (t < shut) return life;
            // Bitten: the scar down the middle, sand thrown off to both sides of it.
            float u = (t - shut) / (life - shut), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int marks = Math.Max(3, teeth / 2);
            for (int i = 0; i < marks; i++)
            {
                float far = R * (i + 0.6f) / marks;
                Put(o, FxShape.Cut, FxRamp.Holy, Even(26), u < 0.25f ? 2 : u < 0.55f ? 5 : 9, dx * far, dy * far, 1 - u, c.Dir + (i % 2 == 0 ? 14 : -14));
            }
            for (int i = 0; i < 16; i++)
            {
                float q = u / (0.7f + 0.3f * Rnd(c.Seed, i, 981));
                if (q >= 1) continue;
                float side = (i & 1) == 0 ? 1 : -1, far = R * (i + 0.5f) / 16, off = side * (4 + 24 * Out(q));
                Put(o, FxShape.Grains, c.Ramp, 12, (int)(t * 14) + i, dx * far - dy * off, dy * far + dx * off + 26 * q * (1 - q), 1 - q * q, c.Dir + side * 70);
            }
            if (u < 0.3f) FxLayers.Light(o, FxRamp.Gold, Math.Min(120, R * 0.7f), 0.7f * (1 - u / 0.3f), dx * R * 0.5f, dy * R * 0.5f);
            return life;
        }
    }
}
