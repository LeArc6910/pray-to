using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The two finishers of Kyle the hero (Docs/EndgameBosses.md EB2): the hero's flash, for which he draws the dawn
    // mist in and then parts it with one stroke, and the last day of the demon king's castle, a red evening that
    // stands for seven strokes and breaks up into the dawn it really is.
    static partial class BossEffects
    {
        static bool FinishersKyle(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.KyleMist: KyleMist(c, t, o); life = float.MaxValue; return true;
                case BossFx.KyleFlash: life = KyleFlash(c, t, o); return true;
                case BossFx.KyleParted: life = KyleParted(c, t, o); return true;
                case BossFx.KyleDusk: KyleDusk(c, t, o); life = float.MaxValue; return true;
                case BossFx.KyleSeven: life = KyleSeven(c, t, o); return true;
                case BossFx.KyleDawn: life = KyleDawn(c, t, o); return true;
                case BossFx.KyleWake: life = KyleWake(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // Whose blow an echo of his is (BossContext.Count of a KyleWake): 0 is his own.
        public const int WakeGeneral = 1, WakeSamurai = 2, WakeKnight = 3, WakeTitan = 4, WakeVoid = 5;

        // Where his sword went: one clean stroke, and for an echo the matter of the boss it is of besides: burning arrows, blades
        // that follow the white one, iron off a hammer, clods with melt under them, sand running back to the sword.
        static float KyleWake(in BossContext c, float t, List<FxStamp> o)
        {
            float life = KyleClean(c, t, o, c.Count);
            return c.Count switch
            {
                WakeGeneral => Math.Max(life, KyleFletched(c, t, o)),
                WakeSamurai => Math.Max(life, KyleFollowed(c, t, o)),
                WakeKnight => Math.Max(life, KyleHammered(c, t, o)),
                WakeTitan => Math.Max(life, KyleMolten(c, t, o)),
                WakeVoid => Math.Max(life, KyleRunBack(c, t, o)),
                _ => life,
            };
        }

        // The i-th of n places over the shape of a blow, and the way out of it from there.
        static (float X, float Y, float Way) WakeSpot(in BossContext c, int i, int n, int salt)
        {
            float R = Math.Max(16, c.Size), share = (i + 0.5f) / n, off = Rnd(c.Seed, i, salt) - 0.5f;
            switch (c.Form)
            {
                case HazardForm.Band:
                {
                    float u = R * (0.04f + 0.94f * share), v = c.Width * 0.8f * off;
                    return (Cos(c.Dir) * u - Sin(c.Dir) * v, Sin(c.Dir) * u + Cos(c.Dir) * v, c.Dir + (off > 0 ? 75 : -75));
                }
                case HazardForm.Cone:
                {
                    float a = c.Dir + (share - 0.5f) * c.Width * 0.94f, r = R * (0.72f + 0.5f * off);
                    return (Cos(a) * r, Sin(a) * r, a);
                }
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    float a = share * 360, r = (c.Inner + R) / 2 + (R - c.Inner) * 0.8f * off;
                    return (Cos(a) * r, Sin(a) * r, a);
                }
                default:
                {
                    float a = i * 137.5f, r = R * 0.9f * (float)Math.Sqrt(share);
                    return (Cos(a) * r, Sin(a) * r, a);
                }
            }
        }

        // The general's: arrows come down slantwise and burn by their feathers, ankle high; a tail of fire falls in, sparks go aside.
        static float KyleFletched(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            bool band = c.Form == HazardForm.Band;
            int n = band ? Math.Clamp((int)(c.Size / 30), 4, 14) : 14;
            for (int i = 0; i < n; i++)
            {
                var (x, y, way) = WakeSpot(c, i, n, 901);
                float born = 0.09f * Rnd(c.Seed, i, 902), u = (t - born) / (life - born);
                if (u < 0) continue;
                float drop = Math.Max(0, 1 - (t - born) / 0.07f), shown = Math.Min(1, 2.5f * (1 - u));
                // The shaft, then its fire low down by its feathers.
                float fx = x + 5 + 24 * drop, fy = y + 11 + 54 * drop;
                LineB(o, FxRamp.Dust, x + 24 * drop, y + 54 * drop, fx, fy, 1, shown);
                if (drop > 0) LineB(o, FxRamp.Fire, fx, fy, fx + 11, fy + 25, 2, 0.8f);
                else if (i % 2 == 0) Put(o, FxShape.Flame, FxRamp.Fire, 7, (int)(t * 12 + i) & 3, x, y + 3, shown, 0);
                float s = (t - born - 0.06f) / 0.3f;
                if (s is > 0 and < 1) Put(o, FxShape.Dot, FxRamp.Fire, 2, 1, x + (i % 2 == 0 ? 1 : -1) * 20 * Out(s), y + 9 * s * (1 - s), 1 - s);
            }
            if (band) return life;
            // Feathers alight thrown on by the sword's sweep.
            for (int i = 0; i < 9; i++)
            {
                float u = (t - 0.012f * i) / 0.4f;
                if (u < 0 || u >= 1) continue;
                var (x, y, way) = WakeSpot(c, i, 9, 903);
                float far = 22 * Out(u), turn = way + 90 - 60 * u;
                LineB(o, FxRamp.Fire, x + Cos(turn) * far, y + Sin(turn) * far, x + Cos(turn) * (far + 8), y + Sin(turn) * (far + 8), 2, 1 - u);
            }
            return life;
        }

        // The samurai's: two blades in his violet a beat behind the white one, shorter than it.
        static float KyleFollowed(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            float R = Math.Max(16, c.Size);
            for (int i = 0; i < 2; i++)
            {
                float u = (t - 0.08f - 0.06f * i) / 0.28f;
                if (u < 0 || u >= 1) continue;
                float shown = (0.85f - 0.25f * i) * Math.Min(1, 2 * (1 - u));
                if (c.Form == HazardForm.Cone) KyleRim(o, FxRamp.Violet, c, R * (0.86f - 0.12f * i), Out(Math.Min(1, 2.4f * u)), 0.34f - 0.08f * i, 2, shown);
                else
                {
                    float a = (c.Form == HazardForm.Band ? c.Dir : 180 * Rnd(c.Seed, 1, 873) - 36 + 72 * i) + 3, from = c.Form == HazardForm.Band ? 0.1f : -0.8f, to = from + (0.85f - from) * Out(Math.Min(1, 2.4f * u));
                    LineB(o, FxRamp.Violet, Cos(a) * R * from, Sin(a) * R * from, Cos(a) * R * to, Sin(a) * R * to, 2, shown);
                }
            }
            return life;
        }

        // The knight's: one flat flash where the head of the hammer meets the floor, and its iron thrown low.
        static float KyleHammered(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            bool cone = c.Form == HazardForm.Cone;
            float x = cone ? Cos(c.Dir) * c.Size * 0.55f : 0, y = cone ? Sin(c.Dir) * c.Size * 0.55f : 0;
            if (c.Form == HazardForm.Band)
            {
                x = Cos(c.Dir) * 14;
                y = Sin(c.Dir) * 14;
            }
            else if (t < 0.12f)
            {
                LineB(o, FxRamp.Steel, x - 26 + 90 * t, y, x + 26 - 90 * t, y, 3, 1);
                LineB(o, FxRamp.Gold, x - 14, y + 2, x + 14, y + 2, 2, 0.9f);
            }
            // A square of iron going out from under it once.
            float ring = U(t, 0.02f, 0.3f);
            if (ring < 1 && c.Form != HazardForm.Band)
            {
                float h = 12 + 34 * Out(ring);
                for (int k = 0; k < 4; k++)
                {
                    float a = 90 * k, cx = x + Cos(a) * h, cy = y + Sin(a) * h * 0.75f, l = h * 0.7f;
                    if (k % 2 == 0) LineB(o, FxRamp.Steel, cx, cy - l * 0.75f, cx, cy + l * 0.75f, 1, 0.8f * (1 - ring));
                    else LineB(o, FxRamp.Steel, cx - l, cy, cx + l, cy, 1, 0.8f * (1 - ring));
                }
            }
            for (int i = 0; i < 9; i++)
            {
                float u = t / (0.28f + 0.16f * Rnd(c.Seed, i, 911));
                if (u >= 1) continue;
                float a = c.Form == HazardForm.Band || cone ? c.Dir + (i - 4) * 19 : i * 40, far = (18 + 38 * Rnd(c.Seed, i, 912)) * Out(u);
                Put(o, FxShape.Shard, i % 3 == 0 ? FxRamp.Dust : FxRamp.Steel, 5, 1, x + Cos(a) * far, y + Sin(a) * far * 0.6f + 9 * u * (1 - u), 1 - u * u, a + 300 * u);
            }
            return life;
        }

        // The titan's: clods go up first, then the melt shows under them and goes black from its sides; embers run out along it.
        static float KyleMolten(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            bool band = c.Form == HazardForm.Band;
            int n = band ? Math.Clamp((int)(c.Size / 26), 5, 14) : 14;
            for (int i = 0; i < n; i++)
            {
                var (x, y, _) = WakeSpot(c, i, n, 921);
                float born = band ? 0.1f * i / n : 0.05f * Rnd(c.Seed, i, 922), u = (t - born) / 0.42f;
                if (u is > 0 and < 1) Put(o, FxShape.Chunk, i % 3 == 0 ? FxRamp.Fire : FxRamp.Dust, 7 + 2 * (i % 3), i & 1, x, y + 62 * u * (1 - u), Math.Min(1, 3 * (1 - u)), 200 * u);
                float e = (t - 0.14f - born) / 0.5f;
                if (e is > 0 and < 1)
                {
                    float run = band ? 30 * e : 0;
                    Put(o, FxShape.Dot, FxRamp.Fire, 3, e < 0.5f ? 1 : 0, x + Cos(c.Dir) * run, y + Sin(c.Dir) * run + 5 * e, 1 - e);
                }
            }
            return life;
        }

        // The void lord's: its grains gather out of what has been passed and run back to where the sword is.
        static float KyleRunBack(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            for (int i = 0; i < 16; i++)
            {
                var (x, y, _) = WakeSpot(c, i, 16, 931);
                float u = (t - 0.1f - 0.1f * Rnd(c.Seed, i, 932)) / 0.38f;
                if (u < 0 || u >= 1) continue;
                float back = c.Form == HazardForm.Band ? 0.3f * u * u : u * u;
                Put(o, i % 3 == 0 ? FxShape.Shard : FxShape.Dot, FxRamp.Violet, i % 3 == 0 ? 5 : 2, 1, x * (1 - back), y * (1 - back) + 6 * u * (1 - u), 1 - 0.6f * u, 300 * u);
            }
            return life;
        }

        // A piece of a wide cut's rim, from a share of its sweep back over a tail: widest at the blade and a hair at its end.
        static void KyleRim(List<FxStamp> o, FxRamp m, in BossContext c, float r, float head, float tail, int wide, float alpha)
        {
            const int parts = 7;
            for (int i = 0; i < parts; i++)
            {
                float s1 = head - tail * i / parts, s0 = Math.Max(0, head - tail * (i + 1) / parts);
                if (s1 <= 0) break;
                float a0 = c.Dir + (s0 - 0.5f) * c.Width, a1 = c.Dir + (s1 - 0.5f) * c.Width;
                LineB(o, m, Cos(a0) * r, Sin(a0) * r, Cos(a1) * r, Sin(a1) * r, Math.Max(1, wide - wide * i / parts), alpha * (1 - 0.1f * i));
            }
        }

        // One stroke and nothing over. A straight cut is silver and narrows to its point, hairs at its two edges till it is out; a
        // wide one is only its rim, the strand at the blade leading, with a short light by the hand; a round one is once each way.
        static float KyleClean(in BossContext c, float t, List<FxStamp> o, int echo = 0)
        {
            const float life = 0.42f, run = 0.1f;
            float R = Math.Max(16, c.Size), fade = Math.Min(1, 2.4f * (1 - t / life));
            var m = c.Ramp;
            void Stroke(float x0, float y0, float x1, float y1, float strong)
            {
                float dx = x1 - x0, dy = y1 - y0, l = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy)), nx = -dy / l, ny = dx / l;
                for (int side = -1; side <= 1; side += 2) LineB(o, m, x0 + nx * side * 3, y0 + ny * side * 3, x0 + dx * 0.86f, y0 + dy * 0.86f, t < 0.12f ? 2 : 1, 0.7f * strong);
                // In three lengths, each thinner than the last.
                int thick = t < 0.14f ? 3 : t < 0.24f ? 2 : 1;
                for (int i = 0; i < 3; i++) LineB(o, FxRamp.Steel, x0 + dx * (0.04f + 0.34f * i), y0 + dy * (0.04f + 0.34f * i), x0 + dx * Math.Min(1, 0.4f + 0.34f * i), y0 + dy * Math.Min(1, 0.4f + 0.34f * i), Math.Max(1, thick - i), strong);
            }
            switch (c.Form)
            {
                case HazardForm.Band:
                {
                    float dx = Cos(c.Dir), dy = Sin(c.Dir), head = R * Out(U(t, 0, run)), tail = R * 0.92f * U(t, echo == WakeKnight ? 0.08f : 0.2f, echo == WakeKnight ? 0.26f : life);
                    if (head > tail) Stroke(dx * tail, dy * tail, dx * head, dy * head, fade);
                    float hair = Math.Min(1, 1 - U(t, 0.16f, 0.36f));
                    if (hair > 0)
                        for (int side = -1; side <= 1; side += 2)
                            LineB(o, m, -dy * side * c.Width * 0.46f, dx * side * c.Width * 0.46f, dx * head - dy * side * c.Width * 0.46f, dy * head + dx * side * c.Width * 0.46f, 1, 0.8f * hair);
                    if (t < 0.2f) Put(o, FxShape.Glint, FxRamp.Steel, Odd(15 - 50 * t), 2, dx * head, dy * head, 1, c.Dir);
                    break;
                }
                case HazardForm.Cone:
                {
                    // (A hammer does not sweep.)
                    if (echo == WakeKnight) break;
                    float swept = Out(U(t, 0, 0.16f)), a = c.Dir + (swept - 0.5f) * c.Width, late = 1 - U(t, 0.14f, 0.34f);
                    KyleRim(o, m, c, R * 0.93f, swept, 0.5f * late + 0.08f, 3, 0.9f * fade);
                    KyleRim(o, FxRamp.Steel, c, R * 0.965f, swept, 0.34f * late + 0.05f, 3, fade);
                    if (t < 0.13f) LineB(o, FxRamp.Steel, Cos(a) * R * 0.1f, Sin(a) * R * 0.1f, Cos(a) * R * 0.3f, Sin(a) * R * 0.3f, 2, 0.9f);
                    break;
                }
                case HazardForm.Donut:
                case HazardForm.Gapped:
                {
                    if (echo == WakeKnight) break;
                    float turned = 360 * Out(U(t, 0, 0.24f)), middle = (c.Inner + R) / 2, half = Math.Max(10, (R - c.Inner) * 0.46f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = c.Dir + turned - 14 * i, lean = a + 62, x = Cos(a) * middle, y = Sin(a) * middle;
                        if (i == 0) Stroke(x - Cos(lean) * half, y - Sin(lean) * half, x + Cos(lean) * half, y + Sin(lean) * half, fade);
                        else LineB(o, m, x - Cos(lean) * half, y - Sin(lean) * half, x + Cos(lean) * half, y + Sin(lean) * half, 1, fade * (0.7f - 0.12f * i));
                    }
                    break;
                }
                default:
                    if (echo == WakeKnight) break;
                    for (int i = 0; i < 2; i++)
                    {
                        float born = 0.08f * i, a = 180 * Rnd(c.Seed, 1, 873) + (i == 0 ? -36 : 36), drawn = Out(U(t, born, born + run));
                        if (drawn > 0) Stroke(-Cos(a) * R * 0.95f, -Sin(a) * R * 0.95f, Cos(a) * R * (1.9f * drawn - 0.95f), Sin(a) * R * (1.9f * drawn - 0.95f), fade);
                    }
                    break;
            }
            return life;
        }

        // The mist of the clearing drawn in to the sword behind his back: puffs set out from all over the floor, slow
        // and then fast, thin threads of wind among them, a ring that closes on his feet, the edge glinting last.
        static void KyleMist(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(32, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int from = o.Count;
            const int puffs = 44;
            for (int i = 0; i < puffs; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 611);
                float u = (t * (0.45f + 0.5f * p) + i * 0.618034f) % 1f;
                float far = R * (0.35f + 0.65f * (float)Math.Sqrt(sr)) * (1 - u * u);
                float angle = sa * 360 + 40 * u * u;
                float alpha = Math.Min(1, 5 * u) * Math.Min(1, 4 - 4 * u) * (0.3f + 0.5f * p);
                Put(o, FxShape.Wash, FxRamp.Mist, SkillFxArt.Step4(14 + 30 * (1 - u) + 10 * Rnd(c.Seed, i, 612)), i & 3, Cos(angle) * far, Sin(angle) * far * 0.8f + 4, alpha);
            }
            for (int i = 0; i < 18; i++)
            {
                float u = (t * (0.9f + 0.8f * p) + i * 0.381966f) % 1f, angle = i * 137.5f + 20 * u;
                float far = R * 0.9f * (1 - u) * (1 - 0.3f * u);
                if (far < 10) continue;
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Steel : FxRamp.Mist, 12 + 4 * (i % 3), 1, Cos(angle) * far, Sin(angle) * far, Math.Min(1, 4 * u) * (0.25f + 0.6f * p), angle + 180);
            }
            float ring = (t * (0.6f + p)) % 1f;
            Put(o, FxShape.Edge, FxRamp.Steel, Even(2 * (10 + R * 0.55f * (1 - ring) * (1 - ring))), 1, 0, 0, Math.Min(1, 4 * ring) * (1 - ring) * (0.25f + 0.5f * p));
            Lower(o, from);
            if (p > 0.72f)
            {
                float glint = U(p, 0.72f, 1);
                float back = c.Dir + 180;
                Put(o, FxShape.Glint, FxRamp.Steel, Odd(5 + 12 * glint + 2 * Sin(t * 1300)), 2, Cos(back) * 12, Sin(back) * 8 + 12, 0.5f + 0.5f * glint);
            }
            FxLayers.Light(o, FxRamp.Steel, R * (0.35f + 0.3f * p), 0.15f + 0.35f * p, 0, 8, 2);
        }

        // One white stroke from end to end of the clearing (the origin is he; Dir is its way): there at once, held for
        // the stop of a breath, then torn in two lines that part; the wind of it runs along both its sides.
        static float KyleFlash(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float R = Math.Max(32, c.Inner > 0 ? c.Inner : c.Size), dx = Cos(c.Dir), dy = Sin(c.Dir);
            float start = -48, end = 2 * R;
            if (t < 0.08f) FxLayers.Light(o, FxRamp.Steel, R * 1.3f, 1, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Steel, R * 0.8f, 0.6f * (1 - t / life), dx * R * 0.4f, dy * R * 0.4f, 2);
            float drawn = Out(U(t, 0, 0.05f));
            // The held stroke: a thick core with thin lines close along it.
            if (t < 0.2f)
            {
                for (int k = -2; k <= 2; k++)
                {
                    float off = k * 3f;
                    // From both its ends to a bright middle, so that neither end of it is dim for long.
                    float head = start + (end - start) * drawn, middle = start + (head - start) * 0.5f;
                    LineB(o, FxRamp.Steel, dx * start - dy * off, dy * start + dx * off, dx * middle - dy * off, dy * middle + dx * off, k == 0 ? 3 : 2, k == 0 ? 1 : 0.9f);
                    LineB(o, FxRamp.Steel, dx * head - dy * off, dy * head + dx * off, dx * middle - dy * off, dy * middle + dx * off, k == 0 ? 3 : 2, k == 0 ? 1 : 0.9f);
                }
                Put(o, FxShape.Glint, FxRamp.Steel, Odd(21 - 60 * t), 2, dx * 14, dy * 14 + 10, 1, c.Dir);
            }
            else
            {
                float u = (t - 0.2f) / (life - 0.2f), apart = 4 + 40 * Out(u);
                for (int side = -1; side <= 1; side += 2)
                    LineB(o, u < 0.3f ? FxRamp.Steel : FxRamp.Mist, dx * (start + 40 * u) - dy * apart * side, dy * (start + 40 * u) + dx * apart * side, dx * end - dy * apart * side, dy * end + dx * apart * side, u < 0.4f ? 2 : 1, 0.9f * (1 - u));
            }
            for (int i = 0; i < 34; i++)
            {
                float u = (t - 0.012f * (i % 9)) / 0.6f;
                if (u < 0 || u >= 1) continue;
                float along = start + (end - start) * ((i * 0.618034f) % 1f) + 60 * Out(u), side = (i & 1) == 0 ? 1 : -1;
                float across = side * (6 + 10 * Rnd(c.Seed, i, 621) + 46 * Out(u) * (0.4f + 0.6f * Rnd(c.Seed, i, 622)));
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Mist : FxRamp.Steel, 12 + 4 * (i % 4), 1 + (i % 2), dx * along - dy * across, dy * along + dx * across, 0.9f * (1 - u), c.Dir + side * 16);
            }
            return life;
        }

        // The mist parted: two banks of it rolling away from where the stroke went, and the clear air between.
        static float KyleParted(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.2f;
            float R = Math.Max(32, c.Size), dx = Cos(c.Dir), dy = Sin(c.Dir), u = t / life;
            int from = o.Count;
            for (int i = 0; i < 48; i++)
            {
                float own = 0.75f + 0.25f * Rnd(c.Seed, i, 631), v = u / own;
                if (v >= 1) continue;
                float along = -24 + (2 * R + 12) * ((i + 0.5f) / 48) + 12 * v, side = (i & 1) == 0 ? 1 : -1;
                float across = side * (14 + R * 0.55f * Out(v) * (0.55f + 0.45f * Rnd(c.Seed, i, 632)));
                Put(o, FxShape.Wash, FxRamp.Mist, SkillFxArt.Step4(20 + 34 * v + 12 * Rnd(c.Seed, i, 633)), i & 3, dx * along - dy * across, dy * along + dx * across + 5 * v, 0.65f * Math.Min(1, 6 * v) * (1 - v));
            }
            Lower(o, from);
            // Dew shaken into the air, catching the first light.
            for (int i = 0; i < 22; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 634);
                float wink = Sin(t * 260 + i * 97);
                if (wink < 0.1f) continue;
                Put(o, FxShape.Glint, FxRamp.Holy, i % 4 == 0 ? 7 : 5, 0, Cos(sa * 360) * R * sr, Sin(sa * 360) * R * sr + 10 * u, wink * Math.Min(1, 3 - 3 * u));
            }
            return life;
        }

        // The red evening: embers rise all over the floor, black smoke pours up off the sword (the origin is his
        // heart), and the light goes the colour of a burning castle.
        static void KyleDusk(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(32, c.Inner > 0 ? c.Inner : c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int from = o.Count;
            for (int i = 0; i < 46; i++)
            {
                if (i > 46 * (0.2f + 0.8f * p)) break;
                (float sa, float sr) = Strewn(c.Seed, i, 641);
                float u = (t * (0.35f + 0.2f * Rnd(c.Seed, i, 642)) + i * 0.618034f) % 1f, far = R * (float)Math.Sqrt(sr);
                Put(o, FxShape.Ember, i % 4 == 0 ? FxRamp.Gold : FxRamp.Fire, 4 + (i % 4), u < 0.6f ? 0 : 1, Cos(sa * 360) * far + 4 * Sin(t * 120 + i * 60), Sin(sa * 360) * far + 34 * u, Math.Min(1, 6 * u) * (1 - u) * (0.5f + 0.5f * p), 90);
            }
            Put(o, FxShape.Broken, FxRamp.Blood, Even(2 * R), SkillFxArt.BrokenFrame(1, 7, (int)(t * 2)), 0, 0, 0.2f + 0.45f * p);
            Lower(o, from);
            for (int i = 0; i < 16; i++)
            {
                float u = (t * 0.8f + i * 0.0625f) % 1f;
                Put(o, FxShape.Plume, FxRamp.Shade, Even(6 + 12 * u), Math.Min(5, (int)(u * 6)), 7 * Sin(i * 131 + t * 90) * u + 3, 8 + 40 * u, (0.3f + 0.6f * p) * Math.Min(1, 6 * u) * (1 - 0.7f * u));
            }
            for (int i = 0; i < 7; i++)
            {
                // Seven sparks lit round him one after another: how many strokes are coming.
                float born = 0.12f + i * 0.11f;
                if (p < born) break;
                float angle = 90 - i * 360f / 7, lit = Math.Min(1, (p - born) * 10);
                Put(o, FxShape.Glint, FxRamp.Blood, Odd(5 + 4 * (1 - lit)), 1, Cos(angle) * 24, Sin(angle) * 17, 0.5f + 0.5f * lit);
            }
            FxLayers.Light(o, FxRamp.Fire, R * (0.6f + 0.5f * p), 0.2f + 0.45f * p, 0, 0, 1);
        }

        // The seven beats' air (the origin is the middle of the clearing; each stroke draws its own line, WorldView):
        // a wave out as the first falls, embers whipped round faster and faster until the last.
        static float KyleSeven(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 3.6f;
            float R = Math.Max(32, c.Size), u = t / life;
            int from = o.Count;
            FxLayers.Shock(o, FxRamp.Blood, t, 0, R * 0.7f, 0, 0, 0.5f);
            Put(o, FxShape.Broken, FxRamp.Blood, Even(2 * R), SkillFxArt.BrokenFrame(2, 7, (int)(t * 6)), 0, 0, 0.6f * Math.Min(1, 4 - 4 * u));
            for (int i = 0; i < 52; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 651);
                float far = R * (0.25f + 0.75f * (float)Math.Sqrt(sr)), turn = 60 * t + 45 * t * t, angle = sa * 360 + turn * (1.4f - 0.7f * far / R);
                float wave = 0.55f + 0.45f * Sin(t * 420 + i * 47);
                Put(o, i % 3 == 0 ? FxShape.Streak : FxShape.Ember, i % 5 == 0 ? FxRamp.Shade : FxRamp.Fire, i % 3 == 0 ? 20 : 6, i % 3 == 0 ? 2 : 0, Cos(angle) * far, Sin(angle) * far, wave * Math.Min(1, 8 * u) * Math.Min(1, 6 - 6 * u), angle + 90);
            }
            Lower(o, from);
            FxLayers.Light(o, FxRamp.Fire, R * 1.1f, 0.6f * Math.Min(1, 5 - 5 * u), 0, 0, 1);
            return life;
        }

        // The evening breaks like glass and it is morning: dark red shards fall away outward, light comes up from the
        // ground, motes rise in it.
        static float KyleDawn(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.4f;
            float R = Math.Max(32, c.Size);
            if (t < 0.1f) FxLayers.Light(o, FxRamp.Holy, R * 1.2f, 0.9f, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Holy, R, 0.55f * (1 - t / life), 0, 0, 2);
            int from = o.Count;
            FxLayers.Shock(o, FxRamp.Holy, t, 0.02f, R * 0.9f, 0, 0, 0.6f);
            Lower(o, from);
            for (int i = 0; i < 46; i++)
            {
                float own = 0.7f + 0.4f * Rnd(c.Seed, i, 661), u = t / own;
                if (u >= 1) continue;
                (float sa, float sr) = Strewn(c.Seed, i, 662);
                float far = R * (float)Math.Sqrt(sr) * (1 + 0.35f * Out(u)), angle = sa * 360;
                Put(o, FxShape.Shard, i % 3 == 0 ? FxRamp.Fire : FxRamp.Blood, 8 + 3 * (i % 5), 0, Cos(angle) * far, Sin(angle) * far + 18 - 40 * u * u, Math.Min(1, 2 - 2 * u), angle + 260 * u * ((i & 1) == 0 ? 1 : -1));
            }
            for (int i = 0; i < 44; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 663);
                float u = (t - 0.25f - 0.6f * Rnd(c.Seed, i, 664)) / 1.4f;
                if (u < 0 || u >= 1) continue;
                Put(o, i % 5 == 0 ? FxShape.Glint : FxShape.Dot, i % 4 == 0 ? FxRamp.Blossom : FxRamp.Holy, i % 5 == 0 ? 7 : 2, i % 5 == 0 ? 0 : 1, Cos(sa * 360) * R * sr, Sin(sa * 360) * R * sr + 26 * u, Math.Min(1, 5 * u) * (1 - u));
            }
            return life;
        }
    }
}
