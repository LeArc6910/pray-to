using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What is the crystal queen's alone on her beats (Docs/Bosses.md 수정 거미 여왕): crystal pushed up out of the floor,
    // light running along a line and turning at a crystal, the same light split into its colours, a crystal's note
    // going out in facets, a hedge of splinters down a cut, two rows of teeth closing, a flower of crystal opening.
    // Sky-blue and pink with a pale heart, never the red of a mark.
    static partial class BossEffects
    {
        // What a stroke of her light is made of, one after another each time it turns: sky, pink, gold, green. No violet
        // (the void monarch's) and nothing near a mark's red.
        // What her light leaves burning on the floor, bright to dark, with no violet in its shadows.
        static readonly Rgba[] QueenRose = { Rgba.Hex("#FFF4FA"), Rgba.Hex("#FFC0E0"), Rgba.Hex("#F47CB4"), Rgba.Hex("#D8507E"), Rgba.Hex("#8A2E48") };
        static readonly Rgba[] QueenSea = { Rgba.Hex("#F0FBFF"), Rgba.Hex("#B4E6FA"), Rgba.Hex("#6FC4E8"), Rgba.Hex("#3A92C8"), Rgba.Hex("#1E5478") };

        public static Rgba[] QueenFloor(FxRamp ramp) => ramp == FxRamp.Crystal ? QueenRose : ramp == FxRamp.Cold ? QueenSea : SkillFxArt.Ramp5(ramp);

        static readonly FxRamp[] QueenBent = { FxRamp.Cold, FxRamp.Crystal, FxRamp.Gold, FxRamp.Heal };
        // The colour her light runs in after so many turns.
        internal static FxRamp QueenBentTo(int turns) => QueenBent[(turns % QueenBent.Length + QueenBent.Length) % QueenBent.Length];
        // The one so many after another in that order.
        static FxRamp QueenNext(FxRamp ramp, int on) => QueenBentTo(Math.Max(0, Array.IndexOf(QueenBent, ramp)) + on);

        static bool QueenWorks(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.QueenGuide: life = QueenGuide(c, t, o); return true;
                case BossFx.QueenPlant: life = QueenPlant(c, t, o); break;
                case BossFx.QueenRay: life = QueenRay(c, t, o); break;
                case BossFx.QueenBend: life = QueenBend(c, t, o); break;
                case BossFx.QueenPrism: life = QueenPrism(c, t, o); break;
                case BossFx.QueenTone: life = QueenTone(c, t, o); break;
                case BossFx.QueenHedge: life = QueenHedge(c, t, o); break;
                case BossFx.QueenGeode: life = QueenGeode(c, t, o); break;
                case BossFx.QueenJaws: life = QueenJaws(c, t, o); break;
                case BossFx.QueenPetals: life = QueenPetals(c, t, o); break;
                case BossFx.QueenPerch: life = QueenPerch(c, t, o); break;
                case BossFx.QueenGlitter: life = QueenGlitter(c, t, o); break;
                case BossFx.QueenShatter: life = QueenShatter(c, t, o); break;
                default: life = 0; return false;
            }
            return true;
        }

        // Before light leaves where it is: a glint swelling there, a hair of the light already feeling its way down the line
        // in the colour it will run in, and sparks sent ahead of it, so who lets it go and where it turns are read off the
        // floor (each frame; Progress how far, Size how long, Width a fan's degrees).
        static float QueenGuide(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), dx = Cos(c.Dir), dy = Sin(c.Dir);
            Put(o, FxShape.Glint, c.Ramp, Odd(9 + 18 * p + 2 * Sin(t * 900)), p > 0.6f ? 2 : 1, 0, 0, 0.5f + 0.5f * p);
            FxLayers.Light(o, c.Ramp, 20 + 26 * p, 0.3f + 0.4f * p, 0, 0, 2);
            float reach = c.Size * Out(p);
            for (float d = 18; d < reach && c.Width <= 0; d += 34) Put(o, FxShape.Streak, c.Ramp, 34, 1, dx * d, dy * d, 0.3f + 0.45f * p, c.Dir);
            for (int i = 0; i < 4; i++)
            {
                float u = SkillFx.Frac(t * (0.8f + 0.9f * p) + i / 4f), at = c.Size * u, turn = c.Dir;
                if (c.Width > 0) turn += (i - 1.5f) * c.Width / 4;
                Put(o, FxShape.Glint, c.Width > 0 ? QueenBent[i] : FxRamp.Holy, Odd(5 + 6 * p), 0, Cos(turn) * at, Sin(turn) * at, Math.Min(1, 4 * u) * (1 - u) * (0.5f + 0.7f * p));
            }
            return float.MaxValue;
        }

        // Crystal pushed up through the floor: the floor cracks, spires lean out all round the one that stays, and break.
        static float QueenPlant(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float R = Math.Max(12, c.Size);
            if (t < 0.08f) FxLayers.Light(o, FxRamp.Crystal, R * 3, 0.9f, 0, 0, 3);
            else if (t < 0.5f) FxLayers.Light(o, FxRamp.Cold, R * 2, 0.7f * (1 - t / 0.5f), 0, 0, 2);
            FxLayers.Splits(o, FxRamp.Cold, 6, t, 0, life, R * 1.1f, c.Seed);
            SkillFx.Crystals(o, FxRamp.Crystal, 7, t, 0, 0.42f, life, R * 0.55f, 22, c.Seed);
            SkillFx.Crystals(o, FxRamp.Cold, 9, t, 0.05f, 0.34f, life - 0.1f, R * 0.9f, 14, c.Seed + 5);
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Crystal, Odd(R * 1.8f), 1, 0, 6, 1 - t / 0.12f);
            FxLayers.Embers(o, FxRamp.Cold, 6, t, 0, R * 1.2f, c.Seed);
            return life;
        }

        // Light along a line: its head gone down it almost at once, a thin white heart in the colour it runs in (Ramp, another
        // at every turn), and either side the next colours of the bow, lying close and drawn apart as it goes out, so what is
        // left is a sheaf of thin coloured lines. Glints wink out along it. Big: brighter and broader. Count 1: one of many
        // at once, with a plain foot, so a frame has room for them all.
        static float QueenRay(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.08f, full = 0.24f, life = 0.8f;
            float L = Math.Max(16, c.Size), W = Math.Max(8, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir);
            float far = Math.Max(6, L * Out(U(t, 0, run))), body = t < full ? 1 : 1 - U(t, full, full + 0.16f);
            if (body > 0)
            {
                BeamBody(o, c.Ramp, far, Even(W * (c.Big ? 0.42f : 0.32f) * body), (int)(t * 25) & 3, c.Dir);
                BeamBody(o, FxRamp.Holy, far, Math.Max(2, Even(W * (c.Big ? 0.17f : 0.12f) * body)), (int)(t * 25) & 3, c.Dir);
                Put(o, FxShape.Glint, c.Ramp, Odd(W * (1.2f + (c.Big ? 0.4f : 0)) * body), 2, dx * far, dy * far);
                if (c.Count == 0) Put(o, FxShape.Glint, FxRamp.Holy, Odd(W * 1.1f * body), 1, 0, 0);
                FxLayers.Light(o, c.Ramp, W * 2.2f, 0.9f * body, dx * far, dy * far, 2);
                FxLayers.Light(o, c.Ramp, W * 2.4f, 0.8f * body, dx * far / 2, dy * far / 2, 2);
            }
            // The bow it is split into: the next colour on one side and the last on the other, drawn apart to the mark's edges.
            float apart = W * (0.24f + 0.24f * Out(U(t, full * 0.5f, life))), left = 1 - U(t, full + 0.1f, life);
            for (int side = -1; side <= 1; side += 2)
                BeamBody(o, QueenNext(c.Ramp, side < 0 ? 3 : 1), far, body > 0 ? 3 : 2, (int)(t * 18) & 3, c.Dir, left, -dy * apart * side, dx * apart * side);
            if (body <= 0) BeamBody(o, QueenNext(c.Ramp, 2), far, 2, (int)(t * 18) & 3, c.Dir, 0.8f * left);
            int n = Math.Clamp((int)(L / (c.Count > 0 ? 60 : 30)), 3, 12);
            for (int i = 0; i < n; i++)
            {
                float at = (i + Rnd(c.Seed, i, 901)) / n * L, own = t - run * at / L - 0.05f - 0.2f * Rnd(c.Seed, i, 902), p = own / 0.42f;
                if (p <= 0 || p >= 1) continue;
                float off = ((i & 1) == 0 ? 1 : -1) * W * (0.2f + 0.3f * Rnd(c.Seed, i, 903));
                Put(o, FxShape.Glint, QueenBent[i & 3], Odd(4 + 9 * Sin(180 * p)), 1, dx * at - dy * off, dy * at + dx * off, 1 - p * p);
            }
            return life;
        }

        // Where light turns: a star on the crystal, a short fan of every colour the way it leaves (Dir), chips off the far side.
        static float QueenBend(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.42f;
            float p = t / life, go = Out(U(t, 0, 0.12f));
            FxLayers.Light(o, FxRamp.Crystal, 52, 1 - p, 0, 6, 3);
            Put(o, FxShape.Glint, c.Ramp, Odd(46 * (1 - p)), 2, 0, 6);
            for (int i = 0; i < 4; i++)
            {
                float dir = c.Dir + (i - 1.5f) * 13 * go;
                Put(o, FxShape.Streak, QueenBent[i], Even(12 + 26 * go), 3, Cos(dir) * (10 + 22 * go), 6 + Sin(dir) * (10 + 22 * go), 1 - p * p, dir);
                float off = c.Dir + 180 + (i - 1.5f) * 34, far = 8 + 20 * Out(p);
                Put(o, FxShape.Shard, FxRamp.Cold, Even(8 - 5 * p), 0, Cos(off) * far, 6 + Sin(off) * far + 20 * p * (1 - p), 1 - p, off + 260 * p);
            }
            return life;
        }

        // The same light let through a prism: a white blade that opens into its colours (Width degrees), sweeping its
        // edges with glints.
        static float QueenPrism(in BossContext c, float t, List<FxStamp> o)
        {
            const float open = 0.12f, full = 0.34f, life = 0.66f;
            float R = Math.Max(24, c.Size), wide = c.Width * (0.12f + 0.88f * Out(U(t, 0, open))), left = 1 - U(t, full, life), far = R * Out(U(t, 0, 0.1f));
            int n = QueenBent.Length;
            float each = wide / n;
            FxLayers.Light(o, FxRamp.Crystal, 60, 0.9f * left, 0, 0, 3);
            for (int i = 0; i < n; i++)
            {
                float dir = c.Dir + each * (i - (n - 1) / 2f), dx = Cos(dir), dy = Sin(dir);
                var ramp = QueenBent[i];
                for (float d = 16; d < far; d += 30)
                {
                    // As wide as its share there, thinning from the foot as it goes out.
                    float share = d * each * MathF.PI / 180 * (0.95f - 0.6f * U(t, full, life));
                    if (share < 1) share = 1;
                    Put(o, FxShape.Beam, ramp, Math.Clamp(Even(share), 2, 40), (int)(t * 20) + i & 3, dx * d, dy * d, 0.62f * left * (d < 30 ? 0.8f : 1), dir);
                }
                // Only the outermost two light the floor.
                if (i == 0 || i == n - 1) FxLayers.Light(o, ramp, R * 0.4f, 0.7f * left, dx * R * 0.6f, dy * R * 0.6f, 2);
            }
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(34 * left), 1, 0, 0);
            for (int i = 0; i < 9; i++)
            {
                float u = SkillFx.Frac(t * 1.6f + Rnd(c.Seed, i, 911)), dir = c.Dir + wide * (Rnd(c.Seed, i, 912) - 0.5f), d = R * (0.25f + 0.7f * Rnd(c.Seed, i, 913));
                Put(o, FxShape.Glint, FxRamp.Holy, Odd(5 + 6 * Sin(180 * u)), 0, Cos(dir) * d, Sin(dir) * d, left * Sin(180 * u));
            }
            return life;
        }

        // A facet's edge round the middle: six straight sides, as crystal rings.
        static void QueenFacets(List<FxStamp> o, FxRamp ramp, float r, float turn, int thick, float alpha)
        {
            if (r < 5 || alpha <= 0) return;
            for (int i = 0; i < 6; i++)
            {
                float way = turn + i * 60;
                Put(o, FxShape.Streak, ramp, Even(r * 1.02f), thick, Cos(way) * r * 0.87f, Sin(way) * r * 0.87f, alpha, way + 90);
            }
        }

        // A crystal's note: three facets one inside another run out to its reach, and what lies on the floor hops as each
        // goes by. Count: which of them sings. Big: all of them together, a shaft of light standing on each.
        static float QueenTone(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f;
            float R = Math.Max(16, c.Size);
            var ramp = QueenBent[c.Count & 3];
            FxLayers.Light(o, ramp, R * 1.6f, 0.9f * (1 - U(t, 0, 0.6f)), 0, 0, 2);
            for (int wave = 0; wave < 3; wave++)
            {
                float own = U(t, wave * 0.13f, wave * 0.13f + 0.5f);
                if (own <= 0 || own >= 1) continue;
                QueenFacets(o, wave == 1 ? FxRamp.Cold : ramp, R * (0.15f + 0.85f * Out(own)), wave * 30 + c.Seed % 60, own < 0.5f ? 3 : 2, 1 - own * own);
            }
            if (c.Big && t < 0.5f)
            {
                float body = t < 0.3f ? 1 : 1 - (t - 0.3f) / 0.2f;
                BeamBody(o, ramp, 84, Even(20 * body), (int)(t * 25) & 3, 90);
            }
            if (t < 0.2f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(R * 1.2f * (1 - t * 3)), 1, 0, 6);
            int n = 10;
            for (int i = 0; i < n; i++)
            {
                float d = R * (0.35f + 0.6f * Rnd(c.Seed, i, 921)), dir = i * 360f / n + 20 * Rnd(c.Seed, i, 922), p = U(t, 0.35f * d / R, 0.35f * d / R + 0.32f);
                if (p <= 0 || p >= 1) continue;
                Put(o, FxShape.Shard, (i & 1) == 0 ? ramp : FxRamp.Cold, Even(9 - 3 * p), 0, Cos(dir) * d, Sin(dir) * d + 40 * p * (1 - p), 1 - p * p, 90 + 30 * Cos(dir));
            }
            return life;
        }

        // A cut down the floor with splinters standing up along it by turns to one side and the other, run out from its
        // middle; they stand and then break from the ends in.
        static float QueenHedge(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float L = Math.Max(24, c.Size), W = Math.Max(8, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir);
            if (t < 0.34f) BeamBody(o, FxRamp.Cold, L, t < 0.06f ? 8 : 3, (int)(t * 20) & 3, c.Dir, 1 - t / 0.34f);
            FxLayers.Light(o, FxRamp.Cold, W * 3, 0.8f * (1 - U(t, 0, 0.5f)), dx * L / 2, dy * L / 2, 2);
            int n = Math.Clamp((int)(L / 15), 8, 34);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.3f + 0.4f * Rnd(c.Seed, i, 931)) / n, from = Math.Abs(u - 0.5f) * 0.24f, breaks = 0.62f - Math.Abs(u - 0.5f) * 0.3f;
                float side = (i & 1) == 0 ? 1 : -1, off = side * W * (0.12f + 0.24f * Rnd(c.Seed, i, 932)), x = dx * L * u - dy * off, y = dy * L * u + dx * off;
                var ramp = i % 3 == 0 ? FxRamp.Cold : i % 3 == 1 ? FxRamp.Crystal : FxRamp.Gold;
                if (In(t, from, breaks))
                {
                    int size = Even((18 + 14 * Rnd(c.Seed, i, 933)) * Out(U(t, from, from + 0.07f)));
                    // Leaning away from the cut, and always up the screen.
                    float lean = 90 - 28 * (-dy * side) - 6 * side * dx;
                    if (size >= 4) Put(o, FxShape.Shard, ramp, size, (i & 1) == 0 ? 1 : 0, x + Cos(lean) * size * 0.4f, y + Sin(lean) * size * 0.4f, 1, lean);
                }
                else if (t >= breaks)
                {
                    float p = U(t, breaks, breaks + 0.26f);
                    if (p < 1) Put(o, FxShape.Shard, ramp, Even(9 - 6 * p), 0, x + side * 10 * Out(p) * -dy, y + 8 + side * 10 * Out(p) * dx - 14 * p * p, 1 - p, 90 + 300 * p * side);
                }
            }
            return life;
        }

        // A geode burst open from below: rings of crystal one inside another, standing in turn from the heart out, all
        // pale at the heart; wider ones have more rings.
        static float QueenGeode(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.86f;
            float R = Math.Max(16, c.Size);
            if (t < 0.09f)
            {
                FxLayers.Light(o, FxRamp.Holy, R * 2.4f, 1, 0, 0, 3);
                Put(o, FxShape.Glint, FxRamp.Holy, Odd(Math.Min(150, R * 1.9f)), 1, 0, 0);
            }
            else FxLayers.Light(o, FxRamp.Crystal, R * 1.8f, 0.8f * (1 - U(t, 0.09f, 0.6f)), 0, 0, 2);
            int rings = R > 50 ? 3 : 2;
            for (int ring = 0; ring < rings; ring++)
            {
                float r = R * (ring + 0.7f) / rings;
                var ramp = ring == 0 ? FxRamp.Holy : (ring & 1) == 1 ? FxRamp.Crystal : FxRamp.Cold;
                SkillFx.Crystals(o, ramp, 5 + 4 * ring, t, 0.045f * ring, 0.36f + 0.05f * ring, life, r, 26 - 3 * ring, c.Seed + 11 * ring);
            }
            FxLayers.Splits(o, FxRamp.Cold, 7, t, 0, life, R, c.Seed);
            FxLayers.Embers(o, FxRamp.Crystal, 8, t, 0, R * 1.15f, c.Seed);
            return life;
        }

        // Her jaws of crystal over a wedge (Width degrees): a row of teeth down each side of it leaps up, and both close
        // to the middle, where they meet in a line of light.
        static float QueenJaws(in BossContext c, float t, List<FxStamp> o)
        {
            const float shut = 0.13f, life = 0.62f;
            float R = Math.Max(24, c.Size), half = c.Width / 2, close = U(t, 0.02f, shut);
            close *= close;
            int n = Math.Clamp((int)(R / 17), 4, 13);
            FxLayers.Light(o, FxRamp.Crystal, R * 0.8f, 0.9f * (1 - U(t, 0, 0.4f)), Cos(c.Dir) * R * 0.5f, Sin(c.Dir) * R * 0.5f, 2);
            if (t >= shut * 0.8f && t < 0.42f)
            {
                BeamBody(o, FxRamp.Cold, R, t < 0.2f ? 7 : 3, (int)(t * 22) & 3, c.Dir, 1 - U(t, 0.16f, 0.42f));
                if (t < 0.24f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(Math.Min(90, R * 0.5f)), 2, Cos(c.Dir) * R * 0.55f, Sin(c.Dir) * R * 0.55f);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < n; i++)
                {
                    float d = R * (i + 0.7f) / n, dir = c.Dir + side * half * (0.92f - 0.84f * close), size = Math.Min(34, 14 + d * 0.14f) * Out(U(t, 0, 0.05f));
                    var ramp = QueenBentTo(side < 0 ? i : i + 2);
                    if (t < 0.34f)
                    {
                        // Each points in across the wedge at the row that comes to meet it.
                        if (size >= 4) Put(o, FxShape.Shard, ramp, Even(size), 1, Cos(dir) * d, Sin(dir) * d, 1 - U(t, 0.22f, 0.34f), c.Dir - side * (90 - 18));
                    }
                    float p = U(t, shut + 0.02f, life);
                    if (p <= 0 || p >= 1 || (i & 1) == 0 && n > 7) continue;
                    float go = side * (4 + 26 * Out(p) * (0.6f + 0.6f * Rnd(c.Seed, i, 941)));
                    Put(o, FxShape.Shard, ramp, Even(9 - 6 * p), 0, Cos(c.Dir) * d - Sin(c.Dir) * go, Sin(c.Dir) * d + Cos(c.Dir) * go + 30 * p * (1 - p), 1 - p * p, c.Dir + side * 320 * p);
                }
            return life;
        }

        // A flower of crystal opening out of a wall or a crystal over a wedge (Width degrees): long petals unfold from a
        // bud, shorter ones between them, and their tips let go.
        static float QueenPetals(in BossContext c, float t, List<FxStamp> o)
        {
            const float unfold = 0.14f, breaks = 0.44f, life = 0.8f;
            float R = Math.Max(24, c.Size), wide = c.Width * (0.2f + 0.8f * Out(U(t, 0, unfold)));
            FxLayers.Light(o, FxRamp.Crystal, R, 0.8f * (1 - U(t, 0.1f, 0.6f)), Cos(c.Dir) * R * 0.4f, Sin(c.Dir) * R * 0.4f, 2);
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(44 * (1 - t * 5)), 1, 0, 0);
            for (int row = 0; row < 3; row++)
            {
                // Rows from the tip in: each next one shorter and in the gaps of the last.
                int n = 5 - (row & 1);
                float reach = R * (1 - 0.3f * row) * Out(U(t, 0.03f * row, 0.03f * row + unfold)), left = 1 - U(t, breaks, breaks + 0.14f);
                if (reach < 8) continue;
                for (int i = 0; i < n; i++)
                {
                    // The bow across it, each row begun one colour on.
                    var ramp = QueenBentTo(i + row);
                    float dir = c.Dir + wide * 0.9f * ((i + 0.5f) / n - 0.5f), size = Math.Min(56, reach * 0.52f);
                    if (left > 0) Put(o, FxShape.Shard, ramp, Even(size), row == 0 ? 1 : 0, Cos(dir) * (reach - size * 0.55f), Sin(dir) * (reach - size * 0.55f), left, dir);
                    if (left > 0 && row == 0) Put(o, FxShape.Streak, FxRamp.Cold, Even(reach * 0.5f), 1, Cos(dir) * reach * 0.42f, Sin(dir) * reach * 0.42f, 0.7f * left, dir);
                    float p = U(t, breaks, life);
                    if (p <= 0 || p >= 1) continue;
                    float at = reach * (0.75f + 0.35f * Out(p));
                    Put(o, FxShape.Shard, ramp, Even(9 - 6 * p), 0, Cos(dir) * at, Sin(dir) * at - 12 * p * p, 1 - p, dir + 240 * p);
                }
            }
            return life;
        }

        // Come down on a seat of crystal: the light in it struck out flat all round over its mark, a wheel of short blades in
        // the bow's colours, chips thrown up and glass rings running out.
        static float QueenPerch(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float R = Math.Max(20, c.Size), go = Out(U(t, 0, 0.16f)), left = 1 - U(t, 0.18f, 0.5f), spin = c.Seed % 45;
            FxLayers.Light(o, FxRamp.Cold, R * 2, 0.9f * (1 - U(t, 0.05f, 0.5f)), 0, 0, 3);
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(R * 1.1f), 2, 0, 4, 1 - t / 0.12f);
            for (int i = 0; i < 12 && left > 0; i++)
            {
                float dir = spin + i * 30, size = R * (i % 2 == 0 ? 0.5f : 0.32f) * go, at = R * go - size * 0.55f;
                Put(o, FxShape.Shard, QueenBent[i & 3], Even(size), i % 2 == 0 ? 1 : 0, Cos(dir) * at, Sin(dir) * at, left, dir);
            }
            QueenFacets(o, FxRamp.Cold, R * (0.3f + 0.7f * Out(U(t, 0.02f, 0.32f))), spin, 3, 1 - U(t, 0.05f, 0.36f));
            QueenFacets(o, FxRamp.Crystal, R * (0.2f + 0.76f * Out(U(t, 0.12f, 0.5f))), spin + 30, 2, 1 - U(t, 0.16f, 0.52f));
            for (int i = 0; i < 9; i++)
            {
                float p = U(t, 0.04f, 0.5f + 0.2f * Rnd(c.Seed, i, 951)), dir = i * 40 + 30 * Rnd(c.Seed, i, 952), d = R * (0.3f + 0.6f * Rnd(c.Seed, i, 953)) * Out(p);
                if (p <= 0 || p >= 1) continue;
                Put(o, FxShape.Shard, QueenBent[i & 3], Even(10 - 6 * p), 0, Cos(dir) * d, Sin(dir) * d + 70 * p * (1 - p), 1 - p * p, dir + 400 * p);
            }
            return life;
        }

        // One of her crystals broken: the light shut in it let out every way at once in four colours, its splinters skipping
        // off over the floor.
        static float QueenShatter(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            float go = Out(U(t, 0, 0.14f)), left = 1 - U(t, 0.12f, 0.36f);
            FxLayers.Light(o, FxRamp.Holy, 70, 1 - U(t, 0, 0.4f), 0, 6, 3);
            if (t < 0.2f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(56 * (1 - t * 4)), 2, 0, 8);
            for (int i = 0; i < 8 && left > 0; i++)
            {
                float dir = c.Seed % 45 + i * 45;
                Put(o, FxShape.Streak, QueenBent[i & 3], Even(10 + 26 * go), 2, Cos(dir) * (6 + 24 * go), 6 + Sin(dir) * (6 + 24 * go), left, dir);
            }
            for (int i = 0; i < 14; i++)
            {
                float p = U(t, 0, 0.45f + 0.3f * Rnd(c.Seed, i, 961)), dir = i * 360f / 14 + 20 * Rnd(c.Seed, i, 962), d = (14 + 26 * Rnd(c.Seed, i, 963)) * Out(p);
                if (p >= 1) continue;
                Put(o, FxShape.Shard, QueenBent[i & 3], Even(12 - 7 * p), i % 3 == 0 ? 1 : 0, Cos(dir) * d, 6 * (1 - p) + Sin(dir) * d * 0.7f + 22 * Math.Abs(Sin(360 * p)) * (1 - p), 1 - p * p, dir + 500 * p);
            }
            return life;
        }

        // What a broken crystal leaves lying: shards on the floor that wink in turn and throw thin threads of colour out, for as
        // long as they scatter her light (each frame; Progress how much of that time is gone).
        static float QueenGlitter(in BossContext c, float t, List<FxStamp> o)
        {
            float left = Math.Min(1, (1 - c.Progress) * 5);
            FxLayers.Light(o, FxRamp.Cold, 34, 0.35f * left, 0, 0, 2);
            for (int i = 0; i < 6; i++)
            {
                float dir = i * 60 + 40 * Rnd(c.Seed, i, 971), d = 5 + 12 * Rnd(c.Seed, i, 972), x = Cos(dir) * d, y = Sin(dir) * d * 0.7f, wink = SkillFx.Frac(t * 0.7f + i / 6f);
                Put(o, FxShape.Shard, QueenBent[i & 3], i % 2 == 0 ? 10 : 8, i % 2, x, y, 0.9f * left, dir + 25);
                if (wink < 0.25f)
                {
                    float up = Sin(wink * 720);
                    Put(o, FxShape.Glint, QueenBent[i & 3], Odd(5 + 9 * up), 1, x, y + 2, left);
                    Put(o, FxShape.Streak, QueenBent[i & 3], Even(10 + 12 * up), 1, x + Cos(dir) * 12, y + Sin(dir) * 12, 0.7f * up * left, dir);
                }
            }
            return float.MaxValue;
        }
    }
}
