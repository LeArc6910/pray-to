using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The antlion's sand on its beats (Docs/BossRemake.md 4). None of it is thrown up out of the floor: it comes down.
    // Inner is the way it runs (degrees); the rest of the shape is told as the beats' own layers have it (SurgeAt),
    // but for a ring, whose Width is how far out its inner edge is, which is Big where it turns against the clock and Plain where it runs out.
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
                case BossFx.AntlionHump: life = AntlionHump(c, t, o); return true;
                case BossFx.AntlionSpray: life = AntlionSpray(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // Whether a slide is swept round like the hand of a clock: it goes over one of its straight edges first.
        static bool SweptRound(in BossContext c) => c.Form == HazardForm.Cone && Math.Abs(Cos(c.Inner - c.Dir)) < 0.35f;

        // A place on the edge the sand goes over first, f from 0 to 1 along it, and the way it goes there (degrees). A
        // ring's (Width: how far out its inner edge is) goes in over the inner edge from all round, a little aslant.
        static (float X, float Y, float Way) SandFront(in BossContext c, float f)
        {
            switch (c.Form)
            {
                case HazardForm.Donut:
                {
                    float a = 360 * f;
                    return (Cos(a) * c.Width, Sin(a) * c.Width, a + (c.Plain ? 0 : 180) + (c.Big != c.Plain ? -28 : 28));
                }
                case HazardForm.Cone when SweptRound(c):
                {
                    float side = Sin(c.Inner - c.Dir) >= 0 ? 1 : -1, a = c.Dir + side * c.Width / 2, far = c.Size * (0.12f + 0.86f * f);
                    return (Cos(a) * far, Sin(a) * far, a + side * 90);
                }
                case HazardForm.Cone:
                {
                    float a = c.Dir + (f - 0.5f) * c.Width * 0.96f;
                    return (Cos(a) * c.Size * 0.97f, Sin(a) * c.Size * 0.97f, c.Inner);
                }
                default:
                {
                    float a = c.Inner + (f - 0.5f) * 170;
                    return (Cos(a) * c.Size * 0.96f, Sin(a) * c.Size * 0.96f, c.Inner);
                }
            }
        }

        // A place anywhere in the shape, and the way the sand goes there.
        static (float X, float Y, float Way) SandSpot(in BossContext c, float along, float across)
        {
            if (c.Form != HazardForm.Donut)
            {
                var (x, y, _) = SurgeAt(c, along, across);
                return (x, y, c.Inner);
            }
            float a = 360 * across, far = c.Size + (c.Width - c.Size) * (0.06f + 0.88f * along);
            return (Cos(a) * far, Sin(a) * far, a + (c.Plain ? 0 : 180) + (c.Big != c.Plain ? -28 : 28));
        }

        static float SandFrontLength(in BossContext c) => c.Form == HazardForm.Donut ? 5.5f * c.Width : SweptRound(c) ? c.Size : c.Form == HazardForm.Cone ? c.Size * c.Width * 0.01745f : c.Size * 3;

        // The mark while it runs: lumps rolling over one another along its foremost edge, grains streaming after them
        // over the shape, and behind it the furrow it has come down by filling in, so that which way it goes is seen
        // from the first moment. A loop.
        static void AntlionRun(in BossContext c, float t, List<FxStamp> o)
        {
            float shown = Math.Min(1, 6 * c.Progress);
            int rows = Math.Clamp((int)(SandFrontLength(c) / 30), 3, c.Form == HazardForm.Donut ? 22 : 10);
            for (int i = 0; i < rows; i++)
            {
                float roll = SkillFx.Frac(t * 1.7f + Rnd(c.Seed, i, 951));
                var (x, y, way) = SandFront(c, (i + 0.5f) / rows);
                // Over the edge and under again.
                float ahead = 7 * roll - 3, size = 8 + 5 * Sin(180 * roll);
                Put(o, FxShape.Lump, c.Ramp, Even(size), 4 * (roll < 0.5f ? 1 : 2) + (((int)(t * 12) + i) & 3), x + Cos(way) * ahead, y + Sin(way) * ahead + 4 * Sin(180 * roll), 0.95f * shown);
            }
            int grains = Math.Clamp(rows + 3, 6, 18);
            for (int i = 0; i < grains; i++)
            {
                float u = t * 1.9f + Rnd(c.Seed, i, 953);
                int round = (int)u;
                u -= round;
                var (along, across) = SurgeSpot(c.Seed + round, i, grains, 954);
                var (x, y, way) = SandSpot(c, along, across);
                float go = 30 * (u - 0.5f);
                Put(o, FxShape.Grains, c.Ramp, 12 + 4 * (i & 1), (int)(t * 14) + i, x + Cos(way) * go, y + Sin(way) * go, 0.9f * shown * Math.Min(1, 4 * u) * Math.Min(1, 4 - 4 * u), way);
            }
            if (c.Form != HazardForm.Circle) return;
            for (int i = 0; i < 4; i++)
            {
                float u = SkillFx.Frac(t * 1.3f + i * 0.25f), side = (Rnd(c.Seed, i, 956) - 0.5f) * 1.3f * c.Size * (1 - 0.6f * u), back = c.Size * (0.85f + 0.9f * u);
                float x = -Cos(c.Inner) * back - Sin(c.Inner) * side, y = -Sin(c.Inner) * back + Cos(c.Inner) * side;
                Put(o, FxShape.Grains, c.Ramp, 12, (int)(t * 14) + i, x, y, 0.75f * shown * (1 - u), c.Inner);
            }
        }

        // It comes to rest: the edge heaps up against nothing, stands a moment and slumps over forward, and what was
        // behind it goes on pouring down onto it from the back.
        static float AntlionSlump(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.05f, heap = 0.1f, hang = 0.24f;
            float length = SandFrontLength(c);
            // Few enough for the most pieces an effect may show: along a longer edge the lumps are wider, so that it stays closed.
            int rows = Math.Clamp((int)(length / 13), 7, 22);
            float wider = Math.Clamp(length / rows / 12, 1, 1.45f);
            for (int i = 0; i < rows; i++)
            {
                float own = t - 0.05f * Rnd(c.Seed, i, 961);
                if (own < 0) continue;
                var (x, y, way) = SandFront(c, (i + 0.5f) / rows);
                float wx = Cos(way), wy = Sin(way), jut = 9 * (Rnd(c.Seed, i, 963) - 0.5f);
                x += wx * jut;
                y += wy * jut;
                // One ragged bank, high and low by turns, and not a row of heaps.
                float rise = 0.5f + 0.5f * Sin(360 * (rows / 9f) * i / rows + 360 * Rnd(c.Seed, 0, 964)), tall = wider * (10 + 9 * rise + 8 * Rnd(c.Seed, i, 962)), up = own < heap ? Out(own / heap) : 1 - U(own, hang, 0.6f), over = 24 * Out(U(own, hang, 0.75f)), fade = 1 - U(own, 0.55f, life - 0.05f);
                // The drift itself, a dark foot under a lit crest, sinking as it runs on.
                Put(o, FxShape.Lump, c.Ramp, Even(tall * (1 + 0.35f * (1 - up))), 8 + (i & 3), x + wx * over * 0.5f, y + wy * over * 0.5f + 2, 0.9f * fade);
                if (rise > 0.3f || (i & 1) == 0) Put(o, FxShape.Lump, c.Ramp, Even(tall * 0.62f), 4 + (((int)(t * 9) + i) & 3), x + wx * over, y + wy * over + 3 + tall * 0.6f * up, fade);
                if (i % 4 != 0 || own < hang) continue;
                float q = U(own, hang, 0.85f);
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(13 + 9 * q), Math.Min(3, (int)(q * 4)), x + wx * (over + 14 * q), y + wy * (over + 14 * q) + 6 * q, 0.8f * (1 - q));
            }
            // Still pouring: grains running down over the shape to the heap.
            int grains = c.Form == HazardForm.Donut ? 18 : 14;
            for (int i = 0; i < grains; i++)
            {
                var (along, across) = SurgeSpot(c.Seed, i, grains, 965);
                float q = (t - 0.28f * Rnd(c.Seed, i, 967)) / 0.45f;
                if (q < 0 || q >= 1) continue;
                var (x, y, way) = SandSpot(c, along, across);
                float go = 34 * q * q;
                Put(o, FxShape.Grains, c.Ramp, 12 + 4 * (i & 1), (int)(t * 14) + i, x + Cos(way) * go, y + Sin(way) * go, 1 - q * q, way);
            }
            if (t < 0.3f)
                for (int i = 0; i < 3; i++)
                {
                    var (x, y, _) = SandFront(c, (i + 0.5f) / 3);
                    FxLayers.Light(o, FxRamp.Gold, Math.Min(110, length * 0.4f), 0.5f * (1 - t / 0.3f), x, y);
                }
            return life;
        }

        // A load of sand come down in one place: poured from above, a cone of it that stands, then its sides giving way
        // all round until it lies flat, most of it the way it was running (Plain: where it only drops). Thinner where many
        // land at once (Count).
        static float AntlionHeap(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f, pour = 0.14f;
            float R = c.Size, high = Math.Min(40, R * 0.75f), up = t < 0.09f ? Out(t / 0.09f) : 1 - U(t, 0.26f, 0.8f), fade = 1 - U(t, 0.6f, life - 0.05f);
            bool many = c.Count > 4;
            float run = c.Plain ? 0 : 0.5f * R * Out(U(t, 0.1f, 0.7f)), rx = Cos(c.Inner) * run, ry = Sin(c.Inner) * run;
            if (t < pour && !many)
                for (int i = 0; i < 8; i++)
                {
                    float x = (Rnd(c.Seed, i, 971) - 0.5f) * R * 0.8f, y = high + 60 * (1 - t / pour) * (0.5f + 0.5f * Rnd(c.Seed, i, 972));
                    Put(o, FxShape.Grains, c.Ramp, 16, (int)(t * 20) + i, x, y, 0.9f, -90);
                }
            // Courses of the cone, the widest at the foot; as it goes down the lowest runs out furthest.
            for (int course = many ? 1 : 0; course < 3; course++)
            {
                int n = 9 - 3 * course;
                float wide = R * (0.62f - 0.24f * course) + R * 0.36f * (1 - up) * (course == 0 ? 1 : 0.7f);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f * (course & 1)) * 360f / n + 20 * Rnd(c.Seed, i + 10 * course, 973), size = Math.Clamp(R * 0.42f, 10, 26) * (0.8f + 0.3f * Rnd(c.Seed, i + 10 * course, 974));
                    Put(o, FxShape.Lump, c.Ramp, Even(size), 4 * (2 - course) + (i & 3), Cos(a) * wide + rx * (1 - 0.3f * course), Sin(a) * wide * 0.72f + ry * (1 - 0.3f * course) + high * up * course * 0.42f, fade);
                }
            }
            Dust(o, FxRamp.Dust, many ? 4 : 10, t, 0.05f, R * 0.7f, R * 0.35f + 8, c.Seed, life: 0.65f);
            // Little runs of grains down its sides, twisting the way it came round.
            int runs = many ? 5 : 10;
            for (int i = 0; i < runs; i++)
            {
                float a = i * 360f / runs + 14 * Rnd(c.Seed, i, 975), q = (t - 0.2f - 0.25f * Rnd(c.Seed, i, 976)) / 0.4f;
                if (q < 0 || q >= 1) continue;
                float far = R * (0.3f + 0.75f * q);
                Put(o, FxShape.Grains, c.Ramp, 10, (int)(t * 14) + i, Cos(a) * far + rx * q, Sin(a) * far * 0.8f + ry * q + high * up * (1 - q) * 0.6f, 1 - q * q, a);
            }
            if (t < 0.25f) FxLayers.Light(o, FxRamp.Gold, Math.Min(120, R * 1.6f), 0.6f * (1 - t / 0.25f));
            return life;
        }

        // The floor pushed up by what passes beneath: it swells, splits, the two jaws come out of the top of it and shut,
        // and it sinks in on itself as that goes on.
        static float AntlionHump(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f, shut = 0.13f;
            float R = c.Size, up = t < 0.08f ? Out(t / 0.08f) : 1 - U(t, 0.3f, 0.75f), high = Math.Min(30, R * 0.5f) * up, fade = 1 - U(t, 0.55f, life - 0.05f);
            for (int ring = 0; ring < 2; ring++)
            {
                int n = ring == 0 ? 10 : 6;
                float wide = R * (ring == 0 ? 0.78f : 0.4f);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f * ring) * 360f / n, size = Math.Clamp(R * 0.4f, 12, 26) * (0.8f + 0.35f * Rnd(c.Seed, i + 10 * ring, 991));
                    Put(o, FxShape.Lump, c.Ramp, Even(size), 4 * (2 - ring) + (i & 3), Cos(a) * wide, Sin(a) * wide * 0.7f + high * (ring == 0 ? 0.25f : 0.9f), fade);
                }
            }
            // The jaws: two sickles of teeth that meet over the middle, then go under again.
            float down = U(t, 0.26f, 0.5f), open = t < shut ? 1 - t / shut : 0;
            if (down < 1)
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 5; i++)
                    {
                        float f = i / 4f, x = side * (R * 0.5f * (1 - f) + R * 0.45f * open * (0.3f + f) + 3 + 6 * Sin(180 * f)), y = high + R * (0.1f + 0.62f * f) - 34 * down;
                        Put(o, FxShape.Shard, FxRamp.Holy, Even(16 - 6 * f), 0, x, y, 1 - down * down, 90 + side * (48 * f - 20));
                    }
            for (int i = 0; i < 10; i++)
            {
                float q = t / (0.4f + 0.2f * Rnd(c.Seed, i, 993));
                if (q >= 1) continue;
                float a = 20 + i * 15.5f, far = R * (0.35f + 0.7f * Out(q));
                Put(o, FxShape.Grains, c.Ramp, 12, (int)(t * 14) + i, Cos(a) * far, Sin(a) * far * 0.8f + 60 * q * (1 - q), 1 - q * q, a);
            }
            Dust(o, FxRamp.Dust, 6, t, 0.04f, R * 0.7f, 14, c.Seed, life: 0.6f);
            if (t < 0.22f) FxLayers.Light(o, FxRamp.Gold, Math.Min(110, R * 1.6f), 0.55f * (1 - t / 0.22f));
            return life;
        }

        // Sand flicked off its head over a fan: sheets of it one after another, each a curved line of grains going out,
        // dropping short of the rim into little drifts.
        static float AntlionSpray(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f;
            float R = c.Size, half = c.Width * 0.47f;
            for (int sheet = 0; sheet < 3; sheet++)
            {
                float q = (t - 0.07f * sheet) / 0.4f;
                if (q < 0 || q >= 1) continue;
                float far = R * (0.1f + 0.86f * Out(q));
                int n = 4 + (int)(5 * Out(q));
                for (int i = 0; i < n; i++)
                {
                    float a = c.Dir + half * (2 * (i + 0.5f) / n - 1), own = far * (0.9f + 0.1f * Rnd(c.Seed, i + 12 * sheet, 1001));
                    Put(o, FxShape.Grains, c.Ramp, sheet == 0 ? 20 : 14, (int)(t * 16) + i, Cos(a) * own, Sin(a) * own + 30 * q * (1 - q), 1 - q * q * q, a);
                    if (sheet == 0 && (i & 1) == 0) Put(o, FxShape.Lump, c.Ramp, Even(9), 4 + ((int)(t * 14) + i & 3), Cos(a) * own * 1.03f, Sin(a) * own * 1.03f + 44 * q * (1 - q), 1 - q * q);
                }
            }
            for (int i = 0; i < 12; i++)
            {
                float own = t - 0.12f - 0.16f * Rnd(c.Seed, i, 1005), a = c.Dir + half * (2 * ((i * 0.618f) % 1) - 1), far = R * (0.35f + 0.6f * (i + 0.5f) / 12);
                if (own < 0) continue;
                Put(o, FxShape.Lump, c.Ramp, Even(9 + 7 * Rnd(c.Seed, i, 1006)), 8 + (i & 3), Cos(a) * far, Sin(a) * far, 1 - U(own, 0.25f, 0.5f));
                if ((i & 1) == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(12 + 8 * own), Math.Min(3, (int)(own * 7)), Cos(a) * far, Sin(a) * far + 10 * own, 0.7f * (1 - U(own, 0, 0.5f)));
            }
            if (t < 0.2f) FxLayers.Light(o, FxRamp.Gold, Math.Min(120, R * 0.6f), 0.5f * (1 - t / 0.2f), Cos(c.Dir) * R * 0.5f, Sin(c.Dir) * R * 0.5f);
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
