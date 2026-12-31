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
                case BossFx.QueenDazed: life = QueenDazed(c, t, o); break;
                case BossFx.QueenCrumbs: life = QueenCrumbs(c, t, o); break;
                case BossFx.QueenUndone: life = QueenUndone(c, t, o); break;
                case BossFx.QueenShatter: life = QueenShatter(c, t, o); break;
                case BossFx.QueenCharge: life = QueenCharge(c, t, o); break;
                case BossFx.QueenEdge: life = QueenEdge(c, t, o); break;
                case BossFx.QueenBead: life = QueenBead(c, t, o); break;
                case BossFx.QueenCross: life = QueenCross(c, t, o); break;
                case BossFx.QueenCall: life = QueenCall(c, t, o); break;
                case BossFx.QueenCallThread: life = QueenCallThread(c, t, o); break;
                case BossFx.QueenHop: life = QueenHop(c, t, o); break;
                case BossFx.QueenKnot: life = QueenKnot(c, t, o); break;
                case BossFx.QueenDust: life = QueenDust(c, t, o); break;
                default: life = 0; return false;
            }
            return true;
        }

        // How light runs, by attack (Count of a guide and of a ray): plain; down a thread of silk; round a cut facet; two that
        // meet; beads of venom; a note. 6: a thread drawn between stars, faint.
        internal const int QueenLight = 0, QueenSilk = 1, QueenCut = 2, QueenMeet = 3, QueenVenom = 4, QueenNote = 5, QueenSign = 6;

        // Before light leaves where it is, each frame: a glint swelling there, and down the line what tells the attack
        // (Count). Big: it is the next to go; what goes later only shows where its ends are. Size 0: her crown gathering;
        // Width a fan's degrees; Inner, round a facet, which third of the turn is its own.
        static float QueenGuide(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), dx = Cos(c.Dir), dy = Sin(c.Dir), L = c.Size;
            bool next = c.Big;
            float strong = next ? 1 : 0.4f;
            if (next)
            {
                Put(o, FxShape.Glint, c.Ramp, Odd(9 + 18 * p + 2 * Sin(t * 900)), p > 0.6f ? 2 : 1, 0, 0, 0.5f + 0.5f * p);
                FxLayers.Light(o, c.Ramp, 20 + 26 * p, 0.3f + 0.4f * p, 0, 0, 2);
            }
            else Put(o, FxShape.Glint, c.Ramp, 7, 1, 0, 0, 0.6f);
            if (L <= 0) return float.MaxValue;
            if (c.Width > 0)
            {
                // A fan: what is in it runs out by its colours, or in drops.
                for (int i = 0; i < 4 && next; i++)
                {
                    float u = SkillFx.Frac(t * (0.8f + 0.9f * p) + i / 4f), at = L * u, turn = c.Dir + (i - 1.5f) * c.Width / 4, shown = Math.Min(1, 4 * u) * (1 - u) * (0.5f + 0.7f * p);
                    if (c.Count == QueenVenom) Put(o, FxShape.Blob, FxRamp.Heal, Even(5 + 4 * p), 1, Cos(turn) * at, Sin(turn) * at, shown);
                    else Put(o, FxShape.Glint, QueenBent[i], Odd(5 + 6 * p), 0, Cos(turn) * at, Sin(turn) * at, shown);
                }
                return float.MaxValue;
            }
            Put(o, FxShape.Glint, c.Ramp, next ? Odd(7 + 6 * p) : 7, 1, dx * L, dy * L, next ? 0.6f + 0.4f * p : 0.6f);
            switch (c.Count)
            {
                case QueenSilk:
                {
                    // A thread that sways, and is drawn taut as it comes.
                    int n = Math.Clamp((int)(L / 28), 3, 16);
                    float step = L / n, sway = 7 * (1 - Out(p)) + 1.5f * (1 - p);
                    for (int i = 0; i < n; i++)
                    {
                        float a = Sin(180f * i / n) * sway * Sin(t * 420 + i * 70), b = Sin(180f * (i + 1) / n) * sway * Sin(t * 420 + (i + 1) * 70), mid = (i + 0.5f) * step, off = (a + b) / 2;
                        Put(o, FxShape.Streak, c.Ramp, Even(step + 4), 1, dx * mid - dy * off, dy * mid + dx * off, (0.35f + 0.5f * p) * strong, c.Dir + MathF.Atan2(b - a, step) * 180 / MathF.PI);
                    }
                    if (next) Put(o, FxShape.Glint, FxRamp.Holy, Odd(7 + 6 * p), 0, dx * L * SkillFx.Frac(t * 1.3f), dy * L * SkillFx.Frac(t * 1.3f), 0.9f);
                    break;
                }
                case QueenCut:
                {
                    // A diamond on the corner it leaves by, and a splinter going round corner to corner, side after side.
                    float r = 7 + 3 * p;
                    for (int i = 0; i < 4; i++) Put(o, FxShape.Streak, c.Ramp, Even(r * 1.5f), next ? 2 : 1, Cos(45 + 90 * i) * r * 0.7f, 6 + Sin(45 + 90 * i) * r * 0.7f, strong, 135 + 90 * i);
                    float turn = SkillFx.Frac(t * 0.9f) * 3 - c.Inner * 3;
                    if (turn >= 0 && turn < 1)
                    {
                        Put(o, FxShape.Shard, c.Ramp, 16, 3, dx * L * turn, dy * L * turn, 0.5f + 0.5f * strong, c.Dir);
                        for (int i = 1; i < 4; i++) if (L * turn > 13 * i) Put(o, FxShape.Shard, c.Ramp, Even(9 - 2 * i), 0, dx * (L * turn - 13 * i), dy * (L * turn - 13 * i), strong * (0.8f - 0.2f * i), c.Dir);
                    }
                    break;
                }
                case QueenMeet:
                    // From both ends towards the middle, as far as the time that has gone.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float at = side < 0 ? p * L / 2 : L - p * L / 2, back = side < 0 ? 0 : 180;
                        Put(o, FxShape.Shard, c.Ramp, next ? 18 : 12, 3, dx * at, dy * at, 0.4f + 0.6f * strong, c.Dir + back);
                        if (next) Put(o, FxShape.Streak, c.Ramp, 22, 2, dx * (at + side * 16), dy * (at + side * 16), 0.8f, c.Dir + back);
                        Put(o, FxShape.Glint, c.Ramp, next ? 11 : 7, 1, side < 0 ? 0 : dx * L, 8 + (side < 0 ? 0 : dy * L), 0.5f + 0.5f * strong);
                    }
                    break;
                case QueenVenom:
                    for (int i = 0; i < 4; i++)
                    {
                        float u = SkillFx.Frac(t * (0.7f + 0.8f * p) + i / 4f);
                        Put(o, FxShape.Blob, FxRamp.Heal, Even(5 + 4 * p), 1, dx * L * u, dy * L * u + 3 * Sin(u * 720), Math.Min(1, 4 * u) * Math.Min(1, 4 - 4 * u) * strong);
                    }
                    break;
                case QueenNote:
                {
                    float u = SkillFx.Frac(t * (0.7f + 0.6f * p));
                    QueenFacets(o, c.Ramp, 6 + 7 * u, 30, next ? 2 : 1, 0.9f * Sin(180 * u) * strong);
                    for (int i = 0; i < 2; i++)
                    {
                        float at = L * SkillFx.Frac(u + 0.5f * i);
                        Put(o, FxShape.Streak, c.Ramp, 16, next ? 2 : 1, dx * at, dy * at, 0.8f * strong, c.Dir + 90);
                    }
                    break;
                }
                default:
                {
                    float reach = L * Out(p), faint = c.Count == QueenSign ? 0.5f : 1;
                    for (float d = 18; d < reach; d += 34) Put(o, FxShape.Streak, c.Ramp, 34, 1, dx * d, dy * d, (0.3f + 0.45f * p) * strong * faint, c.Dir);
                    for (int i = 0; i < 3 && next && faint == 1; i++)
                    {
                        float u = SkillFx.Frac(t * (0.8f + 0.9f * p) + i / 3f);
                        Put(o, FxShape.Glint, FxRamp.Holy, Odd(5 + 6 * p), 0, dx * L * u, dy * L * u, Math.Min(1, 4 * u) * (1 - u) * (0.5f + 0.7f * p));
                    }
                    break;
                }
            }
            return float.MaxValue;
        }

        // A note swelling in its crystal before it sounds, in the colour it will sound in (each frame; Progress, Big: next).
        // Just before, everything draws in to the crystal.
        static float QueenCharge(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), shut = U(p, 0.78f, 1), strong = c.Big ? 1 : 0.35f;
            QueenFacets(o, c.Ramp, shut > 0 ? 32 - 24 * shut * shut : 14 + 8 * p + 2 * Sin(t * 500), 30 + (c.Big ? 40 * t : 0), c.Big ? shut > 0 ? 3 : 2 : 1, strong * (0.5f + 0.5f * p));
            Put(o, FxShape.Glint, shut > 0.4f ? FxRamp.Holy : c.Ramp, Odd((8 + 12 * p + 16 * shut) * (c.Big ? 1 : 0.6f)), c.Big ? 1 : 0, 0, 10, 0.4f + 0.6f * strong);
            if (!c.Big) return float.MaxValue;
            FxLayers.Light(o, c.Ramp, 26 + 40 * p, 0.3f + 0.5f * p, 0, 8, 2);
            for (int i = 0; i < 6; i++)
            {
                float u = SkillFx.Frac(t * 1.2f + i / 6f), dir = i * 60 + 25 * Rnd(c.Seed, i, 971), far = 34 * (1 - u);
                Put(o, FxShape.Shard, c.Ramp, 7, 0, Cos(dir) * far, 8 + Sin(dir) * far, u * p, dir + 180);
            }
            return float.MaxValue;
        }

        // The edge of a mark wider than the floor's own pictures reach, a pixel or two wide as every other's is (each frame).
        // Not laid as ground: her sky and her glass floor would lie over it.
        // Width a wedge's degrees, or 0: a ring whose inside (Inner) is safe. Big: next. Glass set into a ring's edge where
        // the crystals stand (Dir the first of six).
        static float QueenEdge(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), strong = c.Big ? 0.95f : 0.45f;
            if (c.Width > 0)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float dir = c.Dir + side * c.Width / 2;
                    for (float d = 62; d < c.Size; d += c.Big ? 122 : 150) Put(o, FxShape.Streak, FxRamp.Danger, 124, c.Big ? 2 : 1, Cos(dir) * d, Sin(dir) * d, strong, dir);
                    // Splinters set along it, pointing out: the light that will leave.
                    for (int i = 0; i < 3 && c.Big; i++)
                    {
                        float at = 40 + 150 * SkillFx.Frac(t * 0.8f + i / 3f);
                        Put(o, FxShape.Shard, FxRamp.Heal, 10, 3, Cos(dir) * at, Sin(dir) * at, 0.8f * p, dir);
                    }
                }
                return float.MaxValue;
            }
            if (c.Inner > 0) Put(o, FxShape.Edge, FxRamp.Danger, Even(2 * c.Inner), c.Big ? 2 : 1, 0, 0, strong, 0);
            float r = c.Inner > 0 ? c.Inner : c.Size;
            for (int i = 0; i < 6; i++)
            {
                float dir = c.Dir + i * 60;
                for (int k = -1; k <= 1; k += 2) Put(o, FxShape.Streak, FxRamp.Cold, 14, 1, Cos(dir + k * 5) * r, Sin(dir + k * 5) * r, 0.75f * strong, dir + 90);
                Put(o, FxShape.Glint, FxRamp.Holy, 5, 0, Cos(dir) * r, Sin(dir) * r, strong * (0.5f + 0.5f * Sin(t * 300 + i * 120)));
            }
            // Which side of it goes: short strokes on that side, there before the floor has filled.
            float first = 1 - U(p, 0.35f, 0.6f), way = c.Inner > 0 ? 1 : -1;
            for (int i = 0; i < 24 && first > 0; i++)
            {
                float dir = c.Dir + 7.5f + i * 15, d = r + way * (7 + 7 * U(p, 0, 0.15f));
                Put(o, FxShape.Streak, FxRamp.Danger, 12, 1, Cos(dir) * d, Sin(dir) * d, 0.85f * first * strong, dir + 35);
            }
            return float.MaxValue;
        }

        // A bead of venom thrown over and back between two crystals before their lights cross (each frame; Dir and Size to
        // the other one): it stretches as it flies, and the one it comes to swells.
        static float QueenBead(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), beat = SkillFx.Frac(t * 0.75f) * 2;
            bool back = beat > 1;
            float u = back ? 2 - beat : beat, dx = Cos(c.Dir), dy = Sin(c.Dir);
            u = u * u * (3 - 2 * u);
            for (int i = 3; i >= 0; i--)
            {
                float late = Math.Clamp(u + (back ? 1 : -1) * 0.05f * i, 0, 1);
                Put(o, FxShape.Blob, FxRamp.Heal, Even(12 - 2.5f * i), i & 1, dx * c.Size * late, dy * c.Size * late + 8 + 20 * Sin(180 * late), 1 - 0.2f * i);
            }
            for (int end = 0; end < 2; end++)
            {
                float near = U(end == 0 ? 1 - u : u, 0.8f, 1), x = dx * c.Size * end, y = dy * c.Size * end + 8;
                Put(o, FxShape.Blob, FxRamp.Heal, Even(8 + 9 * near), 2, x, y, 0.45f + 0.5f * near);
                Put(o, FxShape.Glint, FxRamp.Heal, Odd(7 + 10 * near), 1, x, y + 2, 0.4f + 0.6f * near);
            }
            FxLayers.Light(o, FxRamp.Heal, 30, 0.6f * p, dx * c.Size * u, dy * c.Size * u + 8, 2);
            return float.MaxValue;
        }

        // The silk of two walls tied round the foot of a crystal, drawn tighter as they fill (each frame; Progress).
        static float QueenKnot(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), r = 11 - 5 * p;
            for (int i = 0; i < 2; i++)
                for (int side = -1; side <= 1; side += 2)
                    Put(o, FxShape.Streak, p > 0.7f ? FxRamp.Holy : FxRamp.Cold, Even(2 * r), 1, 0, side * r * 0.35f - 3 + 4 * i, 0.6f + 0.4f * p, side * (14 + 10 * p));
            if (p > 0) Put(o, FxShape.Glint, FxRamp.Holy, Odd(5 + 8 * p), 0, 0, -1, 0.5f + 0.5f * p);
            return float.MaxValue;
        }

        // A piece of a wall gone to splinters, all of them flying one way (Dir) and falling.
        static float QueenDust(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            float go = Out(t / life), left = 1 - U(t, 0.3f, life);
            for (int i = 0; i < 6; i++)
            {
                float dir = c.Dir + 56 * (Rnd(c.Seed, i, 981) - 0.5f), d = 4 + (16 + 34 * Rnd(c.Seed, i, 982)) * go, side = c.Size * (Rnd(c.Seed, i, 983) - 0.5f);
                Put(o, FxShape.Shard, i % 3 == 2 ? FxRamp.Crystal : c.Ramp, Even(12 - 5 * go), 3, Cos(dir) * d - Sin(c.Dir) * side, Sin(dir) * d + Cos(c.Dir) * side + 6 * Sin(180 * go), left, dir + 240 * t * ((i & 1) == 0 ? 1 : -1));
            }
            return life;
        }

        // Where two of her lines meet (Dir, and Width degrees on from it): one star, struck along both, gone at once.
        static float QueenCross(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.3f;
            float p = t / life, go = Out(p);
            FxLayers.Light(o, FxRamp.Holy, 60, 1 - p, 0, 0, 2);
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(44 * (1 - p)), 2, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                float dir = (i & 1) == 0 ? c.Dir + 90 * i : c.Width + 90 * (i - 1);
                Put(o, FxShape.Shard, (i & 1) == 0 ? c.Ramp : FxRamp.Crystal, Even(20 - 12 * p), 3, Cos(dir) * (8 + 26 * go), Sin(dir) * (8 + 26 * go), 1 - p * p, dir);
            }
            return life;
        }

        // The line of a bat's wing, from her shoulder out along its top and home under it.
        static readonly (float X, float Y)[] QueenWing = { (0.06f, 0.1f), (0.34f, 0.58f), (0.72f, 0.6f), (1, 0.22f), (0.76f, 0.12f), (0.62f, -0.16f), (0.42f, 0.04f), (0.27f, -0.24f), (0.06f, -0.06f) };

        // Her call: pairs of wings, one after another, opening over the hall.
        static float QueenCall(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float R = Math.Max(24, c.Size);
            FxLayers.Light(o, FxRamp.Violet, 70, 1 - U(t, 0, 0.6f), 0, 0, 2);
            for (int wave = 0; wave < 3; wave++)
            {
                float own = U(t, 0.14f * wave, 0.14f * wave + 0.65f);
                if (own <= 0 || own >= 1) continue;
                float r = R * (0.12f + 0.88f * Out(own)), beat = 1 - 0.35f * Sin(own * 360);
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i + 1 < QueenWing.Length; i++)
                    {
                        float ax = QueenWing[i].X * r * side, ay = QueenWing[i].Y * r * beat, bx = QueenWing[i + 1].X * r * side, by = QueenWing[i + 1].Y * r * beat;
                        float long_ = MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                        if (long_ > 3) Put(o, FxShape.Streak, i < 3 ? FxRamp.Violet : FxRamp.Crystal, Math.Min(126, Even(long_ + 3)), i < 3 && own < 0.6f ? 2 : 1, (ax + bx) / 2, (ay + by) / 2, (1 - own * own) * (wave == 0 ? 1 : 0.7f), MathF.Atan2(by - ay, bx - ax) * 180 / MathF.PI);
                    }
            }
            return life;
        }

        // A thread of crystal from her crown to one that heard (Dir, Size), shot out and snapped in the middle.
        static float QueenCallThread(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.55f;
            float dx = Cos(c.Dir), dy = Sin(c.Dir), far = c.Size * Out(U(t, 0, 0.14f)), gap = c.Size * 0.5f * U(t, 0.24f, life), left = 1 - U(t, 0.3f, life);
            for (float d = 8; d < far; d += 16)
            {
                if (Math.Abs(d - c.Size / 2) < gap) continue;
                float off = gap > 0 ? 3 * Sin(d * 9 + t * 1400) * left : 0;
                Put(o, FxShape.Streak, (int)(d / 16) % 3 == 0 ? FxRamp.Violet : FxRamp.Cold, 16, 1, dx * d - dy * off, dy * d + dx * off, left, c.Dir);
            }
            if (t < 0.36f)
            {
                float p = U(t, 0.1f, 0.36f);
                Put(o, FxShape.Glint, FxRamp.Violet, Odd(5 + 14 * Sin(180 * p)), 1, dx * c.Size, dy * c.Size);
                for (int i = -1; i <= 1; i += 2) Put(o, FxShape.Streak, FxRamp.Violet, Even(6 + 8 * p), 2, dx * c.Size + i * (7 + 5 * p), dy * c.Size + 3 + 3 * p, 1 - p, 90 - i * 60);
            }
            return life;
        }

        // Where she will spring to: a thread thrown in an arc from where she is to the seat (each frame; Dir, Size, Progress).
        static float QueenHop(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), dx = Cos(c.Dir), dy = Sin(c.Dir), high = Math.Min(40, c.Size * 0.3f);
            int n = Math.Clamp((int)(c.Size / 12), 4, 22);
            float reach = Out(U(p, 0, 0.5f));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n;
                if (u > reach || (i & 1) == 1) continue;
                float slope = MathF.Atan2(dy * c.Size + high * 180 * Cos(180 * u) * MathF.PI / 180, dx * c.Size) * 180 / MathF.PI;
                Put(o, FxShape.Streak, FxRamp.Cold, 12, 1, dx * c.Size * u, dy * c.Size * u + high * Sin(180 * u), 0.85f * (1 - 0.5f * U(p, 0.8f, 1)), slope);
            }
            if (reach >= 1) for (int i = 0; i < 4; i++) Put(o, FxShape.Streak, FxRamp.Holy, 10, 1, dx * c.Size + 7 * Cos(45 + 90 * i), dy * c.Size + 7 * Sin(45 + 90 * i), 0.8f, 45 + 90 * i);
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
        // left is a sheaf of thin coloured lines. Glints wink out along it. Big: brighter and broader. Plain: one of many
        // at once, with a plain foot, so a frame has room for them all. Count: how it runs (QueenSilk and on): what goes from
        // crystal to crystal starts and ends under them; a thread shakes after; a facet's side sheds splinters to one side
        // only (Inner, 1 or -1).
        static float QueenRay(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.08f, full = 0.24f;
            float life = c.Count == QueenMeet ? 0.5f : 0.8f, W = Math.Max(8, c.Width), dx = Cos(c.Dir), dy = Sin(c.Dir);
            float foot = c.Count == QueenCut || c.Count == QueenMeet ? 10 : 0, L = Math.Max(16, c.Size - 2 * foot), fx = dx * foot, fy = dy * foot;
            float far = Math.Max(6, L * Out(U(t, 0, run))), body = t < full ? 1 : 1 - U(t, full, full + 0.16f);
            if (body > 0)
            {
                BeamBody(o, c.Ramp, far, Even(W * (c.Big ? 0.42f : 0.32f) * body), (int)(t * 25) & 3, c.Dir, 1, fx, fy);
                BeamBody(o, FxRamp.Holy, far, Math.Max(2, Even(W * (c.Big ? 0.17f : 0.12f) * body)), (int)(t * 25) & 3, c.Dir, 1, fx, fy);
                // Where three sides meet their three heads would burn white: those have none.
                if (c.Count != QueenCut) Put(o, FxShape.Glint, c.Ramp, Odd(W * (1.2f + (c.Big ? 0.4f : 0)) * body), 2, fx + dx * far, fy + dy * far);
                if (!c.Plain && c.Count != QueenCut) Put(o, FxShape.Glint, FxRamp.Holy, Odd(W * 1.1f * body), 1, fx, fy);
                FxLayers.Light(o, c.Ramp, W * 2.2f, (c.Count == QueenCut ? 0.5f : 0.9f) * body, dx * far, dy * far, 2);
                FxLayers.Light(o, c.Ramp, W * 2.4f, 0.8f * body, dx * far / 2, dy * far / 2, 2);
            }
            float left = 1 - U(t, full + 0.1f, life);
            if (c.Count == QueenSilk)
            {
                // The thread it ran down, let go: it shakes, and the shake dies out from where it began.
                int m = Math.Clamp((int)(L / 26), 3, c.Plain ? 6 : 14);
                float step = L / m;
                for (int i = 0; i < m && t > full * 0.6f; i++)
                {
                    float Off(int k) => Sin(180f * k / m) * 8 * (1 - U(t, full + 0.25f * k / m, full + 0.3f + 0.25f * k / m)) * Sin(t * 1500 + k * 110);
                    float a = Off(i), b = Off(i + 1), mid = (i + 0.5f) * step, off = (a + b) / 2;
                    Put(o, FxShape.Streak, i % 2 == 0 ? c.Ramp : FxRamp.Holy, Even(step + 4), 1, dx * mid - dy * off, dy * mid + dx * off, left, c.Dir + MathF.Atan2(b - a, step) * 180 / MathF.PI);
                    // Its knots are pulled tight one after another and come undone.
                    float knot = t - 0.05f - 0.3f * i / m;
                    if ((i & 1) == 1 && knot > 0 && knot < 0.2f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(5 + 10 * Sin(180 * knot / 0.2f)), 1, dx * mid, dy * mid);
                }
                // And the crystal it left, driven into the floor.
                if (!c.Plain) FxLayers.Splits(o, FxRamp.Cold, 4, t, 0, life, 26, c.Seed);
            }
            else
            {
                // The bow it is split into: the next colour on one side and the last on the other, drawn apart to the edges.
                float apart = W * (0.24f + 0.24f * Out(U(t, full * 0.5f, life)));
                for (int side = -1; side <= 1; side += 2)
                    BeamBody(o, QueenNext(c.Ramp, side < 0 ? 3 : 1), far, body > 0 ? 3 : 2, (int)(t * 18) & 3, c.Dir, left, fx - dy * apart * side, fy + dx * apart * side);
                if (body <= 0 && c.Count != QueenMeet) BeamBody(o, QueenNext(c.Ramp, 2), far, 2, (int)(t * 18) & 3, c.Dir, 0.8f * left, fx, fy);
            }
            int n = Math.Clamp((int)(L / (c.Plain ? 60 : 30)), 3, c.Count == QueenMeet ? 5 : 12);
            for (int i = 0; i < n; i++)
            {
                float at = (i + Rnd(c.Seed, i, 901)) / n * L, own = t - run * at / L - 0.05f - 0.2f * Rnd(c.Seed, i, 902), p = own / 0.42f;
                if (p <= 0 || p >= 1) continue;
                float off = ((i & 1) == 0 ? 1 : -1) * W * (0.2f + 0.3f * Rnd(c.Seed, i, 903));
                if (c.Count == QueenCut && c.Inner != 0)
                {
                    // Splinters, thrown out of the ring and never into it.
                    off = c.Inner * W * (0.3f + 0.8f * Out(p));
                    Put(o, FxShape.Shard, QueenBent[i & 3], Even(12 - 7 * p), 3, fx + dx * at - dy * off, fy + dy * at + dx * off, 1 - p * p, c.Dir + 90 * c.Inner + 50 * (Rnd(c.Seed, i, 904) - 0.5f));
                    continue;
                }
                Put(o, FxShape.Glint, QueenBent[i & 3], Odd(4 + 9 * Sin(180 * p)), 1, fx + dx * at - dy * off, fy + dy * at + dx * off, 1 - p * p);
            }
            if (c.Count == QueenVenom) QueenDrops(o, c, t, L, W * 0.3f, 6);
            return life;
        }

        // The end of a venomous light, come apart into drops and crystal dust (R how far out, wide how broad there, pixels).
        static void QueenDrops(List<FxStamp> o, in BossContext c, float t, float R, float wide, int n)
        {
            float dx = Cos(c.Dir), dy = Sin(c.Dir);
            for (int i = 0; i < n; i++)
            {
                float p = U(t, 0.06f + 0.1f * Rnd(c.Seed, i, 981), 0.45f + 0.2f * Rnd(c.Seed, i, 982));
                if (p <= 0 || p >= 1) continue;
                float at = R - 6 + (10 + 16 * Rnd(c.Seed, i, 983)) * Out(p) * ((i & 1) == 0 ? 1 : -0.4f), off = wide * (2 * (i + 0.5f) / n - 1) * (0.6f + 0.5f * p);
                Put(o, i % 3 == 2 ? FxShape.Shard : FxShape.Blob, i % 3 == 2 ? FxRamp.Cold : FxRamp.Heal, Even((i % 3 == 2 ? 9 : 10) * (1 - 0.6f * p)), i % 3 == 2 ? 0 : i & 1, dx * at - dy * off, dy * at + dx * off + 10 * p * (1 - p), 1 - p * p, i % 3 == 2 ? c.Dir + 200 * p : 0);
            }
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
                    float share = d * each * MathF.PI / 180 * (1.05f - 0.6f * U(t, full, life));
                    if (share < 1) share = 1;
                    Put(o, FxShape.Beam, ramp, Math.Clamp(Even(share), 2, 40), (int)(t * 20) + i & 3, dx * d, dy * d, left * (0.78f - 0.42f * d / R), dir);
                }
                // Only the outermost two light the floor.
                if (i == 0 || i == n - 1) FxLayers.Light(o, ramp, R * 0.4f, 0.7f * left, dx * R * 0.6f, dy * R * 0.6f, 2);
            }
            // Brightest where it leaves: its ring lights once, and out at the end it comes apart into drops.
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(42 * left), 2, 0, 0);
            if (t < 0.16f) Put(o, FxShape.Edge, FxRamp.Holy, Even(20 + 60 * t), 2, 0, 0, 1 - t / 0.2f);
            QueenDrops(o, c, t, R, R * c.Width * MathF.PI / 360, 10);
            for (int i = 0; i < 5; i++)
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

        // A crystal's note: two facets one inside another run out to its reach, and what lies on the floor hops as each
        // goes by. Count: which of them sings. Big: all of them together, a shaft of light standing on each.
        static float QueenTone(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f;
            float R = Math.Max(16, c.Size);
            var ramp = QueenBent[c.Count & 3];
            FxLayers.Light(o, ramp, R * 1.6f, 0.9f * (1 - U(t, 0, 0.6f)), 0, 0, 2);
            for (int wave = 0; wave < 2; wave++)
            {
                float own = U(t, wave * 0.17f, wave * 0.17f + 0.5f);
                if (own <= 0 || own >= 1) continue;
                QueenFacets(o, wave == 1 ? FxRamp.Cold : ramp, R * (0.15f + 0.85f * Out(own)), wave * 30 + c.Seed % 60, own < 0.5f ? 3 : 2, 1 - own * own);
            }
            if (c.Big && t < 0.5f)
            {
                float body = t < 0.3f ? 1 : 1 - (t - 0.3f) / 0.2f;
                // It stands to the height of crystals of many lengths, and leaves light bent flat at its foot.
                BeamBody(o, ramp, 66, Even(20 * body), (int)(t * 25) & 3, 90);
                for (int i = -2; i <= 2; i++)
                {
                    int tall = Even((44 - 9 * Math.Abs(i) + 8 * Rnd(c.Seed, i + 2, 925)) * Out(U(t, 0, 0.08f)) * (0.5f + 0.5f * body));
                    if (tall > 4) Put(o, FxShape.Shard, i % 2 == 0 ? ramp : FxRamp.Cold, tall, 3, i * 5, 62 + tall * 0.35f - 5 * Math.Abs(i), body, 90 - 5 * i);
                }
                for (int side = -1; side <= 1; side += 2) Put(o, FxShape.Streak, ramp, Even(34 * body), 3, side * 24, 2 - side * 2, body, side > 0 ? -8 : 188);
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
        // pale at the heart; wider ones have more rings. A wide one leaves its middle clear, and one that goes off round a
        // place that is safe (Inner) stands only outside it.
        static float QueenGeode(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.86f;
            float R = Math.Max(16, c.Size), heart = c.Inner > 0 ? c.Inner : R > 60 ? 0.42f * R : 0;
            if (heart > 0) FxLayers.Light(o, FxRamp.Cold, R * 1.8f, 0.3f * (1 - U(t, 0, 0.35f)), 0, 0, 2);
            else if (t < 0.09f)
            {
                FxLayers.Light(o, FxRamp.Holy, R * 2.4f, 1, 0, 0, 3);
                Put(o, FxShape.Glint, FxRamp.Holy, Odd(Math.Min(150, R * 1.9f)), 1, 0, 0);
            }
            else FxLayers.Light(o, FxRamp.Crystal, R * 1.8f, 0.8f * (1 - U(t, 0.09f, 0.6f)), 0, 0, 2);
            int rings = R > 50 ? 3 : 2;
            for (int ring = 0; ring < rings; ring++)
            {
                float r = heart + (R - heart) * (ring + (heart > 0 ? 0.35f : 0.7f)) / rings;
                var ramp = ring == 0 ? FxRamp.Holy : (ring & 1) == 1 ? FxRamp.Crystal : FxRamp.Cold;
                SkillFx.Crystals(o, ramp, 5 + 4 * ring, t, 0.045f * ring, 0.36f + 0.05f * ring, life, r, 26 - 3 * ring, c.Seed + 11 * ring);
            }
            if (heart <= 0) FxLayers.Splits(o, FxRamp.Cold, 7, t, 0, life, R, c.Seed);
            else
                // Splinters thrown out from its inner edge.
                for (int i = 0; i < 14; i++)
                {
                    float dir = i * 360f / 14 + 14 * Rnd(c.Seed, i, 991), d = heart + (R - heart) * (0.1f + 0.9f * Out(t / 0.6f)) * (0.6f + 0.4f * Rnd(c.Seed, i, 992));
                    Put(o, FxShape.Shard, (i & 1) == 0 ? FxRamp.Cold : FxRamp.Crystal, Even(14 - 6 * U(t, 0, 0.6f)), 3, Cos(dir) * d, Sin(dir) * d, 1 - U(t, 0.35f, 0.65f), dir);
                }
            if (heart <= 0) FxLayers.Embers(o, FxRamp.Crystal, 8, t, 0, R * 1.15f, c.Seed);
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
                // They meet along a saw, tooth into tooth, that tears open.
                int saw = Math.Clamp((int)(R / 13), 5, 14);
                for (int i = 0; i < saw; i++)
                {
                    float d = R * (i + 0.5f) / saw, tilt = (i & 1) == 0 ? 38 : -38, open = 5 * U(t, 0.2f, 0.42f) * ((i & 1) == 0 ? 1 : -1);
                    Put(o, FxShape.Streak, t < 0.24f ? FxRamp.Holy : FxRamp.Cold, Even(R / saw * 1.35f), t < 0.24f ? 3 : 2, Cos(c.Dir) * d - Sin(c.Dir) * open, Sin(c.Dir) * d + Cos(c.Dir) * open, 1 - U(t, 0.24f, 0.42f), c.Dir + tilt);
                }
            }
            // White strokes driven in from both sides, and the two fangs behind them with venom at their tips.
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = c.Dir + side * half * (1 - 0.8f * close), turned = c.Dir - side * 90;
                for (int i = 0; i < 3 && t < 0.17f; i++)
                {
                    float d = R * (0.35f + 0.24f * i);
                    Put(o, FxShape.Streak, FxRamp.Holy, Even(18 + 12 * i), 3, Cos(edge) * d, Sin(edge) * d, 1 - 0.6f * close, turned);
                }
                if (t >= 0.4f) continue;
                int fang = Even(Math.Min(58, R * 0.42f) * Out(U(t, 0, 0.06f)));
                float at = R * 0.62f, left = 1 - U(t, 0.27f, 0.4f), reach = c.Dir + side * half * (0.95f - 0.72f * close), fx = Cos(reach) * at, fy = Sin(reach) * at;
                if (fang < 8) continue;
                for (int k = 0; k < 2; k++) Put(o, FxShape.Shard, k == 0 ? FxRamp.Cold : FxRamp.Holy, fang - 14 * k, k == 0 ? 2 : 3, fx, fy, left, turned + side * 14);
                float tip = turned + side * 14, drip = U(t, 0.12f, 0.4f);
                Put(o, FxShape.Blob, FxRamp.Heal, Even(12 - 3 * drip), 0, fx + Cos(tip) * fang * 0.5f, fy + Sin(tip) * fang * 0.5f - 8 * drip * drip, left);
                Put(o, FxShape.Blob, FxRamp.Heal, 6, 1, fx + Cos(tip) * fang * 0.4f + 5 * side, fy + Sin(tip) * fang * 0.4f - 16 * drip * drip, left);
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
                    if (left > 0) Put(o, FxShape.Shard, ramp, Even(size), 3, Cos(dir) * (reach - size * 0.55f), Sin(dir) * (reach - size * 0.55f), left, dir);
                    float p = U(t, breaks, life);
                    if (p <= 0 || p >= 1) continue;
                    float at = reach * (0.75f + 0.35f * Out(p));
                    Put(o, FxShape.Shard, ramp, Even(9 - 6 * p), 0, Cos(dir) * at, Sin(dir) * at - 12 * p * p, 1 - p, dir + 240 * p);
                }
            }
            return life;
        }

        // Come down on a seat of crystal: the light in it struck out flat all round over its mark, low blades in
        // the bow's colours, the floor cracked from where each of her feet struck, dust, and a split heart of crystal.
        static float QueenPerch(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float R = Math.Max(20, c.Size), go = Out(U(t, 0, 0.16f)), left = 1 - U(t, 0.18f, 0.5f), spin = c.Seed % 45;
            FxLayers.Light(o, FxRamp.Cold, R * 2, 0.9f * (1 - U(t, 0.05f, 0.5f)), 0, 0, 3);
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(R * 1.1f), 2, 0, 4, 1 - t / 0.12f);
            if (t < 0.4f) Put(o, FxShape.Shadow, FxRamp.Shade, Even(58 - 30 * t), 0, 0, -4, 0.8f * (1 - U(t, 0.15f, 0.4f)), 0, true);
            for (int i = 0; i < 8; i++)
            {
                // Her feet: four a side, further out before and behind.
                float side = i < 4 ? 1 : -1, x = side * (15 + 9 * Sin(40 + 40 * (i & 3))), y = 9 - 7 * (i & 3), dir = MathF.Atan2(y * 1.4f, x) * 180 / MathF.PI;
                if (t < 0.62f) Put(o, FxShape.Crack, FxRamp.Cold, Even(Math.Min(40, R * 0.5f) * (0.5f + 0.5f * go)), SkillFxArt.SplitFrame(i + c.Seed, t > 0.3f ? 2 : t > 0.12f ? 1 : 0), x + Cos(dir) * 12, y + Sin(dir) * 12, 1 - U(t, 0.36f, 0.62f), dir, true);
                float p = U(t, 0.02f, 0.45f);
                if (p < 1) Put(o, FxShape.Smoke, FxRamp.Dust, Even(10 + 8 * p), Math.Min(3, (int)(p * 4)), Cos(dir) * (24 + R * 0.55f * Out(p)), Sin(dir) * (16 + R * 0.45f * Out(p)), 0.55f * (1 - p));
                if (left <= 0) continue;
                float blade = spin + i * 45, size = R * 0.36f * go, at = R * go - size * 0.55f;
                Put(o, FxShape.Shard, QueenBent[i & 3], Even(size), 3, Cos(blade) * at, Sin(blade) * at, 0.75f * left, blade);
            }
            // The heart: one crystal in two halves, parting.
            for (int side = -1; side <= 1 && t < 0.5f; side += 2)
                Put(o, FxShape.Shard, side < 0 ? FxRamp.Cold : FxRamp.Crystal, Even(26 * go), 2, side * (3 + 9 * Out(U(t, 0.05f, 0.35f))), 2, 1 - U(t, 0.3f, 0.5f), 90 - side * (8 + 26 * U(t, 0.05f, 0.4f)));
            QueenFacets(o, FxRamp.Cold, R * (0.3f + 0.7f * Out(U(t, 0.02f, 0.26f))), spin, 2, 1 - U(t, 0.05f, 0.26f));
            for (int i = 0; i < 6; i++)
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

        // Three splinters of her crown going slowly round over it, the one behind smaller and dimmer.
        static float QueenDazed(in BossContext c, float t, List<FxStamp> o)
        {
            float wide = 15 * Out(c.Progress);
            for (int i = 0; i < 3; i++)
            {
                float turn = t * 105 + i * 120, near = -Sin(turn);
                Put(o, FxShape.Shard, i == 1 ? FxRamp.Crystal : i == 0 ? FxRamp.Cold : FxRamp.Holy, near > -0.2f ? 12 : 10, i & 1, Cos(turn) * wide, 4 + Sin(turn) * 4.5f + 1.5f * Sin(t * 160 + i * 90), (near > -0.2f ? 1 : 0.65f) * Math.Min(1, c.Progress * 2), 70 + 40 * i + t * 60);
            }
            return float.MaxValue;
        }

        // A few splinters knocked off, which hop once and lie a moment. Dir, Width: which way, over what part of the round.
        static float QueenCrumbs(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            for (int i = 0; i < c.Count; i++)
            {
                float p = U(t, 0, 0.34f + 0.12f * Rnd(c.Seed, i, 981)), dir = c.Dir + c.Width * ((i + 0.5f) / c.Count - 0.5f) + 14 * (Rnd(c.Seed, i, 982) - 0.5f), d = c.Size * (0.6f + 0.6f * Rnd(c.Seed, i, 983)) * Out(p);
                Put(o, FxShape.Shard, QueenBent[(i + c.Seed) % 2], i % 3 == 0 ? 10 : 8, i & 1, Cos(dir) * d, Sin(dir) * d * 0.7f + 30 * p * (1 - p) - (c.Dir == 90 ? 10 * p * p : 0), 1 - U(t, 0.42f, life), dir + (p < 1 ? 420 * p : 420));
            }
            return life;
        }

        // A thin ring running out over the floor, open in the middle, and long splinters thrown from round its edge.
        static float QueenUndone(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float run = Out(U(t, 0, 0.32f)), edge = c.Size * (0.55f + 0.75f * run), left = 1 - U(t, 0.12f, 0.34f);
            FxLayers.Light(o, FxRamp.Cold, Even(c.Size * 2), 0.5f * (1 - U(t, 0, 0.35f)), 0, 0, 2);
            if (left > 0)
                for (int i = 0; i < 20; i++)
                {
                    float dir = i * 18;
                    Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Crystal : FxRamp.Cold, Even(8 + 8 * run), 1, Cos(dir) * edge, Sin(dir) * edge * 0.6f - 6, left, dir + 90, true);
                }
            int count = c.Big ? 14 : 22;
            for (int i = 0; i < count; i++)
            {
                // Off the edge first, the ones further in after them.
                float p = U(t, c.Big ? 0 : 0.012f * i, 0.4f + 0.3f * Rnd(c.Seed, i, 991)), dir = i * 137.5f, from = c.Size * (0.5f - 0.4f * i / count), d = from + c.Size * (0.5f + 0.7f * Rnd(c.Seed, i, 992)) * Out(p);
                if (p <= 0 || p >= 1) continue;
                Put(o, FxShape.Shard, QueenBent[i % 3 == 0 ? 1 : 0], Even(14 - 8 * p), i % 4 == 0 ? 1 : 0, Cos(dir) * d, Sin(dir) * d * 0.7f + 60 * p * (1 - p) - 8 * p, 1 - p * p, dir + 460 * p);
            }
            return life;
        }
    }
}
