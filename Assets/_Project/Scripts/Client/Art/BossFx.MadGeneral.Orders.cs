using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Which of the mad general's orders a blow is (BossContext.Count of the effects below). His company does much the same
    // thing in many of them, so each has something on the floor that is its own.
    enum GeneralOrder { None, Cleave, Cross, Spiral, Wake, Ring, Cavalry, Hellfire, Volley, Meteors, Charge, Call, Risen, Hoof }

    static partial class BossEffects
    {
        // Once, over one mark of an order, from its near edge the way it faces (a circle's from its middle).
        static float GhostOrder(in BossContext c, float t, List<FxStamp> o)
        {
            switch ((GeneralOrder)c.Count)
            {
                case GeneralOrder.Cleave: return c.Big ? CleaveCuts(c, t, o) : CleaveFalls(c, t, o);
                case GeneralOrder.Cross: return c.Big ? CrossTears(c, t, o) : CrossFog(c, t, o);
                case GeneralOrder.Spiral: return SpiralTail(c, t, o);
                case GeneralOrder.Wake: return WakeBurns(c, t, o);
                case GeneralOrder.Ring: return RingFlies(c, t, o);
                case GeneralOrder.Cavalry: return CavalryTears(c, t, o);
                case GeneralOrder.Hellfire: return HellCracks(c, t, o);
                case GeneralOrder.Volley: return VolleyFlies(c, t, o);
                case GeneralOrder.Charge: return ChargeDust(c, t, o);
                case GeneralOrder.Call: return CallSplits(c, t, o);
                case GeneralOrder.Risen: return SoldierRises(c, t, o);
                case GeneralOrder.Hoof: return HoofBurns(c, t, o);
                default: return 0;
            }
        }

        // His own blade goes over the floor before him, short and red, and from its end the points of his men light one
        // after another the way they will go.
        static float CleaveCuts(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            float half = c.Size / 2, fade = 1 - U(t, 0.3f, life);
            Put(o, FxShape.Cut, FxRamp.Danger, Even(c.Size), t < 0.08f ? 2 : t < 0.2f ? 5 : 9, Cos(c.Dir) * half, Sin(c.Dir) * half, fade, c.Dir);
            if (t > 0.08f) Put(o, FxShape.Crack, FxRamp.Danger, SkillFxArt.Step4(c.Size), SkillFxArt.SplitFrame(1, t < 0.3f ? 1 : 2), 0, 0, fade, c.Dir, true);
            for (int i = 0; i < 6; i++)
            {
                float late = 0.1f + 0.06f * i, u = U(t, late, late + 0.2f);
                if (u <= 0 || u >= 1) continue;
                float far = c.Size + 13 * (i / 2 + 1), off = (i % 2 == 0 ? 1 : -1) * 9 * (i / 2 + 1);
                Put(o, FxShape.Glint, i % 2 == 0 ? FxRamp.Danger : FxRamp.Mist, Odd(15 - 9 * u), 1, Cos(c.Dir) * far - Sin(c.Dir) * off, Sin(c.Dir) * far + Cos(c.Dir) * off + 8, 1 - 0.5f * u);
            }
            return life;
        }

        // The cut comes down: one crack along the middle, a short light falling on it, dust off the feet behind.
        static float CleaveFalls(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            int parts = Math.Max(2, (int)(c.Size / 26));
            for (int i = 0; i < parts; i++)
            {
                var (x, y) = InBand(c, c.Size * i / parts, 0);
                Put(o, FxShape.Crack, FxRamp.Danger, SkillFxArt.Step4(c.Size / parts + 4), SkillFxArt.SplitFrame(i & 3, t < 0.08f ? 0 : t < 0.24f ? 1 : 2), x, y, 1 - U(t, 0.25f, life), c.Dir + (i % 2 == 0 ? 5 : -5), true);
            }
            if (t < 0.16f)
            {
                var (x, y) = InBand(c, c.Size * 0.8f, 0);
                float falls = 1 - Out(U(t, 0, 0.07f));
                for (int side = -1; side <= 1; side++)
                    Put(o, FxShape.Streak, side == 0 ? FxRamp.Mist : FxRamp.Danger, side == 0 ? 34 : 20, side == 0 ? 3 : 1, x + 4 * side, y + 14 + 26 * falls + 3 * Math.Abs(side), 1 - 6 * Math.Max(0, t - 0.06f) / 0.6f, -90);
                if (t > 0.05f) Put(o, FxShape.Glint, FxRamp.Mist, Odd(17 - 90 * (t - 0.05f)), 1, x, y, 1);
            }
            for (int i = 0; i < 4; i++)
            {
                float u = U(t, 0, 0.32f + 0.05f * i);
                if (u >= 1) continue;
                var (x, y) = InBand(c, c.Size * 0.12f - 7 * Out(u), (i + 0.5f) / 4 - 0.5f);
                Put(o, FxShape.Smoke, FxRamp.Dust, Even(6 + 5 * u), Math.Min(3, (int)(4 * u)), x, y + 5 * u, 0.7f * (1 - u));
            }
            return life;
        }

        // Black fog runs between the shafts toward the crossing and goes from the outside in.
        static float CrossFog(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.55f;
            for (int i = 0; i < 9; i++)
            {
                float along = (i + 0.5f) / 9, ends = 0.2f + 0.3f * along, u = U(t, 0.04f * along, ends);
                if (u <= 0 || u >= 1) continue;
                var (x, y) = InBand(c, c.Size * along + 9 * Out(u), ((i * 2) % 5 - 2) / 5f);
                Put(o, i % 3 == 1 ? FxShape.Wisp : FxShape.Smoke, FxRamp.Shade, i % 3 == 1 ? 7 : Even(9 + 5 * u), i % 3 == 1 ? i & 1 : Math.Min(3, (int)(4 * u)), x, y + 2 * u, 0.85f * (1 - u), i % 3 == 1 ? c.Dir : 0);
            }
            return life;
        }

        // Where the two ways cross: a small white blow, and the fog there torn off four ways.
        static float CrossTears(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            if (t < 0.2f)
            {
                Put(o, FxShape.Glint, FxRamp.Mist, Odd(33 - 120 * t), 2, 0, 0, 1);
                Put(o, FxShape.Shock, FxRamp.Mist, Even(14 + 110 * t), Math.Min(3, (int)(t * 20)), 0, 0, 1 - 4 * t, 0, true);
            }
            float u = U(t, 0.03f, life);
            for (int i = 0; i < 8 && u > 0; i++)
            {
                float a = c.Dir + 45 + 90 * (i / 2) + (i % 2 == 0 ? 11 : -11), far = 8 + 34 * Out(u) * (0.7f + 0.5f * Rnd(c.Seed, i, 1101));
                Put(o, FxShape.Wisp, FxRamp.Blackfire, 7, i & 1, Cos(a) * far, Sin(a) * far, 1 - u, a);
            }
            FxLayers.Light(o, FxRamp.Mist, 44, 0.7f * (1 - U(t, 0, 0.2f)), 0, 0, 3);
            return life;
        }

        // A short tail of embers at the head of the files, blown over the way the next ones come.
        static float SpiralTail(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.42f;
            for (int i = 0; i < 10; i++)
            {
                float u = U(t, 0.012f * i, 0.24f + 0.018f * i);
                if (u <= 0 || u >= 1) continue;
                float off = (i % 5 + 0.5f) / 5 - 0.5f, bend = 60 * Out(u);
                var (x, y) = InBand(c, c.Size * (0.94f - 0.03f * i), off);
                x += Cos(c.Dir + bend) * 16 * Out(u);
                y += Sin(c.Dir + bend) * 16 * Out(u);
                Put(o, FxShape.Ember, i % 3 == 0 ? FxRamp.Danger : FxRamp.Fire, 7, u < 0.4f ? 0 : 1, x, y + 4, 1 - u, c.Dir + bend + 20);
            }
            return life;
        }

        // Charcoal and small flames where the feet went, one after another and out in the same order.
        static float WakeBurns(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, born = 0.12f * along, own = 0.34f + 0.42f * along, u = U(t, born, born + own);
                if (t < born || u >= 1) continue;
                var (x, y) = InBand(c, c.Size * along, (i % 2 == 0 ? 0.075f : -0.075f) + 0.03f * (Rnd(c.Seed, i, 1111) - 0.5f));
                Put(o, FxShape.Lump, FxRamp.Smoke, 5, 4 * 3 + (i & 3), x, y - 2, 0.9f * (1 - U(u, 0.75f, 1)), 0, true);
                float tall = (7 + 5 * Rnd(c.Seed, i, 1112)) * (1 - 0.55f * u);
                Put(o, FxShape.Flame, FxRamp.Fire, Even(tall), (int)((t + 0.07f * i) / 0.09f) & 3, x, y + tall / 2 - 1, 1 - U(u, 0.7f, 1));
                if (i % 3 == 0 && u < 0.7f) Put(o, FxShape.Ember, FxRamp.Fire, 4, u < 0.3f ? 0 : 1, x + 5 * u, y + 6 + 18 * u, 1 - u, 80);
            }
            return life;
        }

        // Tongues along the rank's outer end and sparks flung out, away from the banner.
        static float RingFlies(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            // Big: the ranks are leaving the banner; else they face it, and it stands at their front.
            float end = c.Big ? 0.94f : 0.06f, way = c.Big ? 1 : -1;
            for (int i = 0; i < 7; i++)
            {
                float off = (i + 0.5f) / 7 - 0.5f, late = 0.05f * Math.Abs(i - 3), u = U(t, late, late + 0.3f);
                if (t < late || u >= 1) continue;
                // Bowed, so that the ranks together show a ring.
                var (x, y) = InBand(c, c.Size * (end - way * 0.5f * off * off), off);
                float tall = 9 + 7 * Rnd(c.Seed, i, 1121);
                Put(o, FxShape.Flame, FxRamp.Fire, Even(tall * (1 - 0.5f * u)), (int)((t + 0.05f * i) / 0.08f) & 3, x, y + tall / 2, 0.85f * (1 - U(u, 0.6f, 1)));
            }
            for (int i = 0; i < 8; i++)
            {
                float u = U(t, 0.1f, 0.38f + 0.2f * Rnd(c.Seed, i, 1122));
                if (u <= 0 || u >= 1) continue;
                var (x, y) = InBand(c, c.Size * (0.5f + way * 0.42f * Out(u)), 0.8f * ((i + 0.5f) / 8 - 0.5f));
                Put(o, FxShape.Ember, FxRamp.Fire, 6, u < 0.4f ? 0 : u < 0.7f ? 1 : 2, x, y + 24 * u * (1 - u), 1 - u, c.Dir + (way > 0 ? 0 : 180));
            }
            return life;
        }

        // The last of the horses: their mist torn off behind them.
        static float CavalryTears(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            for (int i = 0; i < 6; i++)
            {
                float along = (i + 0.5f) / 6, late = 0.1f * along, u = U(t, late, late + 0.45f);
                if (t < late || u >= 1) continue;
                var (x, y) = InBand(c, c.Size * along - 14 * Out(u), (i % 3 - 1) * 0.3f);
                Put(o, FxShape.Wisp, FxRamp.Mist, 9, i & 1, x, y + 6 * u, 0.6f * (1 - u), c.Dir);
            }
            return life;
        }

        // Fire in the cracks under the arrows, out from the middle, and tongues of different heights round it.
        static float HellCracks(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            for (int i = 0; i < 5; i++)
            {
                float late = 0.03f * i;
                if (t < late) continue;
                Put(o, FxShape.Crack, FxRamp.Fire, SkillFxArt.Step4(c.Size * (0.55f + 0.3f * Rnd(c.Seed, i, 1131))), SkillFxArt.SplitFrame(i & 3, t < late + 0.12f ? 0 : t < late + 0.45f ? 1 : 2), 0, 0, 1 - U(t, 0.5f, life), c.Dir + 72 * i + 26 * Rnd(c.Seed, i, 1132), true);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = 40 * i + 20 * Rnd(c.Seed, i, 1133), far = c.Size * (0.45f + 0.4f * Rnd(c.Seed, i, 1134)), late = 0.16f * far / c.Size, own = 0.2f + 0.45f * Rnd(c.Seed, i, 1135), u = U(t, late, late + own);
                if (t < late || u >= 1) continue;
                float tall = (8 + 13 * Rnd(c.Seed, i, 1136)) * (1 - 0.5f * u);
                Put(o, FxShape.Flame, FxRamp.Fire, Even(tall), (int)((t + 0.06f * i) / 0.09f) & 3, Cos(a) * far, Sin(a) * far + tall / 2, 0.9f * (1 - U(u, 0.65f, 1)));
            }
            return life;
        }

        // Quarrels of the four walls, or feathers and heads round the mark, in to the middle of it.
        static float VolleyFlies(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.34f;
            if (c.Form == HazardForm.Circle)
            {
                for (int i = 0; i < 8; i++)
                {
                    float u = U(t, 0, 0.1f + 0.02f * (i % 3)), a = 45 * i, far = c.Size * (1 - 0.86f * Out(u)), fade = 1 - U(t, 0.16f, life);
                    Put(o, i % 2 == 0 ? FxShape.Arrow : FxShape.Quill, i % 2 == 0 ? FxRamp.Soul : FxRamp.Mist, i % 2 == 0 ? 14 : 10, 0, Cos(a) * far, Sin(a) * far + 3, fade, a + 180);
                }
                return life;
            }
            for (int i = 0; i < 6; i++)
            {
                float u = U(t, 0, 0.2f);
                if (u >= 1) break;
                var (x, y) = InBand(c, c.Size * (0.35f + 0.75f * Out(u)), (i + 0.5f) / 6 - 0.5f);
                Put(o, FxShape.Arrow, FxRamp.Mist, 14, 0, x, y + 6, 1 - U(u, 0.6f, 1), c.Dir);
            }
            return life;
        }

        // Brown earth off the hooves, close behind them; where it was spearmen who shut on the way, a low line of it.
        static float ChargeDust(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            int n = c.Big ? 14 : 6;
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, late = c.Big ? 0.16f * along : 0, own = 0.3f + 0.24f * Rnd(c.Seed, i, 1141), u = U(t, late, late + own);
                if (t < late || u >= 1) continue;
                float side = i % 2 == 0 ? 1 : -1;
                var (x, y) = c.Big ? InBand(c, c.Size * along - 12 * Out(u), side * (0.2f + 0.14f * Out(u))) : InBand(c, c.Size * 0.96f, along - 0.5f);
                Put(o, FxShape.Smoke, FxRamp.Dust, Even((c.Big ? 12 : 7) + 9 * u), Math.Min(3, (int)(4 * u)), x, y + 8 * u, 0.95f * (1 - u));
                if (i % 2 == 0) Put(o, FxShape.Lump, FxRamp.Dust, 4, 4 * 2 + (i & 3), x + 5 * side * u, y + 40 * u * (1 - u), 1 - u);
            }
            return life;
        }

        // His call: a wave about him in two strands with torn ends that opens, then breaks into small flames. Size its
        // widest reach.
        static float CallSplits(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            const int n = 11;
            float r = c.Size * (0.4f + 0.6f * Out(U(t, 0, 0.4f))), breaks = U(t, 0.45f, life);
            for (int strand = 0; strand < 2; strand++)
                for (int i = 0; i < n; i++)
                {
                    // Thick at its middle and torn toward both its ends, one tooth in four out of it.
                    float mid = Math.Abs(i - (n - 1) / 2f) / ((n - 1) / 2f), a = c.Dir + 180 * strand + (i - (n - 1) / 2f) * 12.5f + 40 * t;
                    if (i % 4 == 3 && mid > 0.2f) continue;
                    float own = r + (i % 3 - 1) * 2.4f + 12 * breaks * Rnd(c.Seed, i + n * strand, 1151), x = Cos(a) * own, y = Sin(a) * own;
                    if (breaks <= 0)
                    {
                        Put(o, FxShape.Lump, FxRamp.Violet, Even(7 - 3.4f * mid), 4 * (mid < 0.5f ? 0 : 1) + (i & 3), x, y, Math.Min(1, 8 * t));
                        Put(o, FxShape.Wisp, FxRamp.Violet, Odd(7 - 3 * mid), i & 1, x + Cos(a) * 4, y + Sin(a) * 4, 0.9f, a + 90);
                    }
                    else if (breaks < 1 && i % 2 == 0) Put(o, FxShape.Flame, FxRamp.Violet, Even(12 - 7 * breaks), (int)((t + 0.05f * i) / 0.09f) & 3, x, y + 12 * breaks, 1 - breaks);
                }
            return life;
        }

        // A soldier of flesh comes at the call: a small light under his feet that stays, then black earth thrown up and
        // violet sparks up both his sides.
        static float SoldierRises(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f, hit = 0.12f;
            float stays = 1 - U(t, 0.9f, life);
            Put(o, FxShape.Edge, FxRamp.Violet, Odd(9 + 8 * Out(U(t, 0, hit))), t < 0.4f ? 2 : 1, 0, -2, stays, 0, true);
            Put(o, FxShape.Glint, FxRamp.Violet, Odd(t < hit ? 15 : 9), 1, 0, -2, stays, 0, true);
            FxLayers.Light(o, FxRamp.Violet, 30, 0.8f * stays, 0, 0, 1);
            for (int i = 0; i < 8; i++)
            {
                float u = U(t, hit, hit + 0.34f + 0.16f * Rnd(c.Seed, i, 1161));
                if (u <= 0 || u >= 1) continue;
                float x = (i - 3.5f) * 3 * (1 + Out(u));
                Put(o, i % 2 == 0 ? FxShape.Smoke : FxShape.Lump, i % 2 == 0 ? FxRamp.Smoke : FxRamp.Dust, i % 2 == 0 ? Even(9 + 7 * u) : 4, i % 2 == 0 ? Math.Min(3, (int)(3 * u)) : 4 * 4 + (i & 3), x, -3 + (i % 2 == 0 ? 20 : 74 * (1 - u)) * u, 1 - 0.7f * u);
            }
            for (int i = 0; i < 10; i++)
            {
                float from = hit + 0.05f * i, u = U(t, from, from + 0.4f);
                if (t < from || u >= 1) continue;
                float side = i % 2 == 0 ? 1 : -1;
                Put(o, FxShape.Ember, FxRamp.Violet, 5, u < 0.5f ? 0 : 1, side * (8 - 3 * u), -3 + 27 * u, 1 - u, 90);
            }
            return life;
        }

        // The blue fire a hoof of the horse without a rider leaves.
        static float HoofBurns(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            float u = U(t, 0, life);
            for (int i = 0; i < 2; i++)
            {
                float tall = (i == 0 ? 11 : 8) * (1 - 0.6f * u);
                Put(o, FxShape.Flame, FxRamp.Cold, Even(tall), ((int)(t / 0.09f) + i + c.Seed) & 3, (i == 0 ? -3 : 3) * -Sin(c.Dir) - 5 * i * Cos(c.Dir), (i == 0 ? -3 : 3) * Cos(c.Dir) - 5 * i * Sin(c.Dir) + tall / 2, 0.95f * (1 - U(u, 0.5f, 1)));
            }
            return life;
        }

        // While something of his is still to come. t is the clock; Progress how near it is.
        static void GhostSign(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            switch ((GeneralOrder)c.Count)
            {
                case GeneralOrder.Volley:
                {
                    // The archers' aim: a thin ray from each of four sides, narrowing onto the middle just before it lands.
                    float u = U(p, 0.62f, 1);
                    if (u <= 0) return;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 45 + 90 * i, far = c.Size * (1.9f - 1.35f * Out(u));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float off = side * 7 * (1 - u);
                            Put(o, FxShape.Streak, FxRamp.Gold, Even(24 - 8 * u), 1, Cos(a) * far - Sin(a) * off, Sin(a) * far + Cos(a) * off, 0.35f + 0.6f * u, a + 180);
                        }
                        if (u > 0.55f) Put(o, i % 2 == 0 ? FxShape.Arrow : FxShape.Quill, FxRamp.Gold, 12, 0, Cos(a) * (far - 9), Sin(a) * (far - 9), 1, a + 180);
                    }
                    return;
                }
                case GeneralOrder.Ring:
                {
                    // Broken fire about the standard: its gaps shut as the ranks gather. Inner: what is left of it. The
                    // foot of its pole over all that is laid there.
                    Put(o, FxShape.Edge, FxRamp.Gold, 13, 2, 0, 0, c.Inner);
                    const int n = 26;
                    for (int i = 0; i < n; i++)
                    {
                        float part = (i % 13) / 13f;
                        if (part > 0.42f + 0.6f * p) continue;
                        float a = 360f * i / n + 14 * Sin(t * 70), r = c.Size + 2 * Sin(t * 300 + 97 * i), tall = 7 + 5 * Rnd(7, i + (int)(t * 9), 1171);
                        // Each tongue leans the way round and in, to the pole.
                        Put(o, FxShape.Flame, FxRamp.Fire, Even(tall), ((int)(t / 0.09f) + i) & 3, Cos(a) * r, Sin(a) * r * 0.94f + tall / 2, 0.92f * c.Inner);
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float u = SkillFx.Frac(t * 0.9f + i / 6f), a = 60 * i + 130 * u, r = c.Size * (1 - 0.78f * u);
                        Put(o, FxShape.Ember, FxRamp.Fire, 5, u < 0.6f ? 0 : 1, Cos(a) * r, Sin(a) * r + 5, 0.9f * c.Inner * (1 - u), a + 200);
                    }
                    return;
                }
                case GeneralOrder.Charge:
                {
                    // The colours' red at the head of whoever charges next.
                    if (p < 0.45f) return;
                    float u = U(p, 0.45f, 0.7f);
                    for (int i = 0; i < 3; i++)
                    {
                        float tall = 13 - 3 * i;
                        Put(o, FxShape.Flame, FxRamp.Danger, Even(tall), ((int)(t / 0.1f) + i) & 3, -Cos(c.Dir) * 6 * i, 12 - Sin(c.Dir) * 6 * i + tall / 2, u);
                    }
                    Put(o, FxShape.Glint, FxRamp.Danger, 11, 1, 0, 12, u);
                    FxLayers.Light(o, FxRamp.Danger, 34, 0.75f * u, 0, 8, 1);
                    return;
                }
                case GeneralOrder.Hellfire:
                {
                    // An ember on each head as it leaves the bow (GhostVolley's arrows in the air).
                    float fly = 70, high = 46, off = 1.7f - 1.1f * p;
                    for (int i = 0; i < 14; i++)
                    {
                        (float along, float across) = SurgeSpot(c.Seed, i, 14, 911);
                        float a = across * 360, far = c.Size * 0.9f * (float)Math.Sqrt(along), u = off + 0.2f * Rnd(c.Seed, i, 915);
                        float x = Cos(a) * far - Cos(c.Dir) * fly * u, y = Sin(a) * far - Sin(c.Dir) * fly * u + high * u;
                        float lean = (float)(Math.Atan2(Sin(c.Dir) * fly - high, Cos(c.Dir) * fly) * 180 / Math.PI);
                        Put(o, FxShape.Ember, FxRamp.Fire, 6, 0, x + Cos(lean) * 7, y + Sin(lean) * 7, Math.Min(1, 0.25f + 1.6f * p), lean);
                        if (p > 0.3f) Put(o, FxShape.Dot, FxRamp.Fire, 2, 1, x + Cos(lean) * 9, y + Sin(lean) * 9 + 1, 1);
                    }
                    return;
                }
            }
        }

        // A spark in the ramp's colour off this place to one Size away along Dir, there after Progress seconds, bowed to one
        // side (Width) and with a tail; a glint where it takes.
        static float GhostLeap(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Progress + 0.22f;
            for (int i = 0; i < 8; i++)
            {
                float u = (t - 0.022f * i) / c.Progress;
                if (u < 0 || u > 1) continue;
                float along = c.Size * u, bow = c.Width * 4 * u * (1 - u);
                float x = Cos(c.Dir) * along - Sin(c.Dir) * bow, y = Sin(c.Dir) * along + Cos(c.Dir) * bow;
                float turn = c.Dir + (float)(Math.Atan2(c.Width * 4 * (1 - 2 * u), Math.Max(1, c.Size)) * 180 / Math.PI);
                Put(o, i == 0 ? FxShape.Wisp : FxShape.Ember, c.Ramp, i == 0 ? 9 : 7, i == 0 ? (int)(t / 0.06f) & 1 : i < 4 ? 0 : 1, x, y, 1 - 0.1f * i, turn);
            }
            if (t > c.Progress)
            {
                float v = U(t, c.Progress, life);
                Put(o, FxShape.Glint, c.Ramp, Odd(17 - 12 * v), 1, Cos(c.Dir) * c.Size, Sin(c.Dir) * c.Size, 1 - v);
            }
            return life;
        }
    }
}
