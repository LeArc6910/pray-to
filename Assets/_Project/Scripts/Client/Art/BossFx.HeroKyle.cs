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
                default: life = 0; return false;
            }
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

        // The seven strokes' air (the origin is the middle of the clearing; each stroke draws its own line, WorldView):
        // a wave out as the first falls, embers whipped round faster and faster until the last.
        static float KyleSeven(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 3.1f;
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
