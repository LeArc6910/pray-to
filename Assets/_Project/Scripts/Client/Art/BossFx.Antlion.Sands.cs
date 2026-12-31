using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What each of the antlion's blows is made of (Docs/EffectReview/antlion.md), over the drift it shares with the others
    // (BossFx.Antlion.cs): sand drawn in to one point, jaws that meet, a side caving in, gravel and what it ploughs, a fountain,
    // a length of its path, courses that rise and that sink, teeth breaking on what they bite. The weight of each is in one
    // place and most of it lies under the warnings, so that the ground by whoever plays and the mark that comes next are seen.
    static partial class BossEffects
    {
        static bool AntlionSands(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Grit: GritGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Grit: life = GritBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Grit: life = GritAsh(c, t, o); return true;
                case BossFx.AntlionPull: life = AntlionPull(c, t, o); return true;
                case BossFx.AntlionSnap: life = AntlionSnap(c, t, o); return true;
                case BossFx.AntlionCave: life = AntlionCave(c, t, o); return true;
                case BossFx.AntlionFurrow: life = AntlionFurrow(c, t, o); return true;
                case BossFx.AntlionFount: life = AntlionFount(c, t, o); return true;
                case BossFx.AntlionTrail: life = AntlionTrail(c, t, o); return true;
                case BossFx.AntlionPuff: life = AntlionPuff(c, t, o); return true;
                case BossFx.AntlionSink: life = AntlionSink(c, t, o); return true;
                case BossFx.AntlionRise: life = AntlionCourses(c, t, o, true); return true;
                case BossFx.AntlionStrata: life = AntlionCourses(c, t, o, false); return true;
                case BossFx.AntlionTeeth: life = AntlionTeeth(c, t, o); return true;
                case BossFx.AntlionGleam: life = AntlionGleam(c, t, o); return true;
                case BossFx.AntlionImplode: life = AntlionImplode(c, t, o); return true;
                case BossFx.AntlionStirs: life = AntlionStirs(c, t, o); return true;
                case BossFx.AntlionSting: life = AntlionSting(c, t, o); return true;
                case BossFx.AntlionSplit: life = AntlionSplit(c, t, o); return true;
            }
            life = float.MaxValue;
            switch (fx)
            {
                case BossFx.AntlionGroove: AntlionGroove(c, t, o); return true;
                case BossFx.AntlionCracks: AntlionCracks(c, t, o); return true;
                case BossFx.AntlionStem: AntlionStem(c, t, o); return true;
                case BossFx.AntlionBrink: AntlionBrink(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // A piece under the warnings that is turned.
        static void PutUnder(List<FxStamp> o, FxShape shape, FxRamp ramp, int size, int frame, float x, float y, float alpha, float angle = 0)
        {
            if (alpha <= 0.03f || size <= 0) return;
            o.Add(new FxStamp { Shape = shape, Ramp = ramp, Size = size, Frame = frame, X = x, Y = y, Alpha = Math.Min(1, alpha), Angle = angle, Low = true });
        }

        // ---- What every beat of it has: grains and little else ----

        static void GritGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), own = 0.6f - 0.2f * p;
            int n = Math.Min(10, 4 + SurgeCount(c, 1400) / 2);
            for (int i = 0; i < n; i++)
            {
                float u = t / own + Rnd(c.Seed, i, 1401);
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 17 * round, 1402) > 0.3f + 0.5f * p) continue;
                (float along, float across) = SurgeSpot(c.Seed + round, i, n, 1403);
                var (x, y, way) = SurgeAt(c, along, across);
                float far = 12 * (1 - u) * (1 + p);
                Put(o, i % 3 == 0 ? FxShape.Dot : FxShape.Grains, c.Ramp, i % 3 == 0 ? 2 : 8, (int)(t * 12) + i, x + Cos(way) * far, y + Sin(way) * far, Math.Min(1, 4 * u) * (1 - u * u) * (0.35f + 0.35f * p), way);
            }
        }

        static float GritBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.18f, life = 0.55f;
            var middle = c.Form == HazardForm.Cone || c.Form == HazardForm.Band || c.Form == HazardForm.Arc ? SurgeAt(c, 0.5f * Out(U(t, 0, run)), 0.5f) : (X: 0f, Y: 0f, Way: 0f);
            float lit = 1 - U(t, 0.04f, 0.22f);
            if (lit > 0 && c.Form != HazardForm.Donut) FxLayers.Light(o, c.Glow, Math.Min(110, SurgeReach(c)), 0.4f * lit, middle.X, middle.Y);
            int n = Math.Min(16, SurgeCount(c, 760));
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 1411);
                float u = (t - run * along) / (0.24f + 0.12f * Rnd(c.Seed, i, 1413));
                if (u < 0 || u >= 1) continue;
                var (x, y, way) = SurgeAt(c, along, across);
                float far = (8 + 12 * Rnd(c.Seed, i, 1415)) * Out(u);
                x += Cos(way) * far;
                y += Sin(way) * far;
                if (i % 3 == 0) Put(o, FxShape.Ember, c.Glow, 3, 0, x, y + 34 * u * (1 - u), 1 - u * u, way);
                else Put(o, FxShape.Grains, c.Ramp, 8 + 2 * (i & 1), (int)(t * 14) + i, x, y + 18 * u * (1 - u), 0.8f * (1 - u * u), way);
            }
            return life;
        }

        static float GritAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? Math.Max(0.1f, c.Progress) : SurgeAshSeconds * 0.4f, gone = Math.Min(1, t / life);
            int n = Math.Min(7, 3 + SurgeCount(c, 1700) / 2);
            for (int i = 0; i < n; i++)
            {
                float own = c.Big ? 0.8f - 0.4f * gone : 0.9f, u = t / own + Rnd(c.Seed, i, 1425);
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 13 * round, 1426) > (c.Big ? 0.35f + 0.5f * gone : 0.55f * (1 - gone))) continue;
                (float along, float across) = SurgeSpot(c.Seed + round, i, n, 1421);
                var (x, y, way) = SurgeAt(c, along, across);
                PutUnder(o, FxShape.Grains, c.Ramp, 8, (int)(t * 8) + i, x, y - 5 * u, 0.6f * Math.Min(1, 4 * u) * (1 - u), -80 + 20 * Rnd(c.Seed, i, 1427));
            }
            return life;
        }

        // ---- Blows ----

        // Sand and small stones over the whole wedge drawn in to where it comes from, slow far out and quicker and quicker, and
        // all of it one line and one spark at the last.
        static float AntlionPull(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f, meet = 0.34f;
            float R = c.Size, half = Math.Min(c.Width * 0.48f, 95);
            for (int i = 0; i < 26; i++)
            {
                float own = (t - 0.12f * Rnd(c.Seed, i, 1431)) / (meet - 0.04f);
                if (own < 0 || own >= 1) continue;
                float a0 = half * (2 * SkillFx.Frac(i * 0.618f + Rnd(c.Seed, 1, 1432)) - 1), start = R * (0.35f + 0.6f * Rnd(c.Seed, i, 1433)), far = start * (1 - own * own * own) + 5, a = c.Dir + a0 * (0.25f + 0.75f * far / R);
                float x = Cos(a) * far, y = Sin(a) * far;
                if (i % 5 == 0) Put(o, FxShape.Chunk, FxRamp.Sand, 5 - (int)(2 * own), i & 3, x, y, 0.95f, a);
                else if (i % 5 < 3) Put(o, FxShape.Streak, i % 5 == 1 ? FxRamp.Gold : c.Ramp, Even(14 + 20 * own), 3, x, y, 0.45f + 0.5f * own, a + 180);
                else Put(o, FxShape.Grains, i % 3 == 0 ? FxRamp.Gold : c.Ramp, Even(7 + 14 * own * own), (int)(t * 16) + i, x, y, 0.55f + 0.4f * own, a + 180);
            }
            // The grooves it leaves, bent in.
            for (int k = -1; k <= 1; k++)
                for (int i = 0; i < 4; i++)
                {
                    float f = (i + 1) / 5f, a = c.Dir + k * half * 0.6f * (0.2f + 0.8f * f);
                    PutUnder(o, FxShape.Streak, FxRamp.Soil, Even(R * 0.16f), 1, Cos(a) * R * f, Sin(a) * R * f, 0.55f * (1 - U(t, 0.25f, life)), a + 180 + k * 12);
                }
            float hit = U(t, meet - 0.02f, meet + 0.14f);
            if (hit > 0 && hit < 1)
            {
                Put(o, FxShape.Glint, FxRamp.Holy, Even(22 - 14 * hit), 1, Cos(c.Dir) * 5, Sin(c.Dir) * 5, 1 - hit * hit);
                FxLayers.Light(o, FxRamp.Gold, 46, 0.7f * (1 - hit), Cos(c.Dir) * 5, Sin(c.Dir) * 5);
            }
            return life;
        }

        // Two jaws of dark horn over the middle that lock into each other, one spark where they meet, short splits out of it.
        static float AntlionSnap(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f, shut = 0.12f;
            float R = Math.Min(70, c.Size * 0.62f), open = t < shut ? 1 - (t / shut) * (t / shut) : 0, fade = 1 - U(t, 0.3f, 0.52f);
            // Sand off the rim going in with them.
            for (int i = 0; i < 18; i++)
            {
                float q = t / 0.26f - 0.4f * Rnd(c.Seed, i, 1441);
                if (q < 0 || q >= 1) continue;
                float a = i * 20 + 12 * Rnd(c.Seed, i, 1442), far = c.Size * (0.95f - 0.85f * q * q);
                Put(o, FxShape.Grains, c.Ramp, Even(8 + 8 * q), (int)(t * 16) + i, Cos(a) * far, Sin(a) * far, 0.6f + 0.3f * q, a + 180);
            }
            PutLow(o, FxShape.Shadow, FxRamp.Shade, Even(R * 1.5f), 0, 0, -4, 0.55f * fade);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 6; i++)
                {
                    float f = (i + 0.5f) / 6 * 2 - 1, bow = R * 0.42f * (1 - f * f);
                    float x = f * R + side * 4, y = side * (bow * (0.35f + 0.65f * open) + R * 0.5f * open - 3 * (1 - open));
                    Put(o, FxShape.Shard, FxRamp.Hide, Even(20 - 7 * Math.Abs(f)), 2, x, y, fade, -side * 90 + side * f * 26);
                }
            if (t < shut) return life;
            float u = U(t, shut, shut + 0.14f), late = U(t, shut, life);
            if (u < 1)
            {
                Put(o, FxShape.Glint, FxRamp.Holy, Even(28 - 16 * u), 1, 0, 0, 1 - u * u);
                FxLayers.Light(o, FxRamp.Gold, 60, 0.8f * (1 - u));
            }
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51 + 20 * Rnd(c.Seed, i, 1443), far = R * (0.4f + 0.5f * Out(Math.Min(1, 3 * late)));
                if (i % 2 == 0) Put(o, FxShape.Crack, FxRamp.Soil, Even(R * 0.5f), i & 3, Cos(a) * far * 0.6f, Sin(a) * far * 0.5f, 0.9f * (1 - late), a, true);
                Put(o, FxShape.Chunk, FxRamp.Hide, 4 + (i & 1), 4 + (i & 3), Cos(a) * far, Sin(a) * far * 0.8f + 60 * late * (1 - late), 1 - late * late, 40 * i + 300 * late);
            }
            return life;
        }

        // A side gives way at two ends and the middle goes down between them: dark first, then crumbs running in, and dust short.
        static float AntlionCave(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f;
            float R = c.Size, down = Out(U(t, 0, 0.16f)), fade = 1 - U(t, 0.4f, life);
            PutLow(o, FxShape.Shadow, FxRamp.Shade, Even(R * (0.6f + 0.7f * down)), 0, 0, 0, 0.6f * fade);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45 + 24 * Rnd(c.Seed, i, 1451);
                Put(o, FxShape.Crack, FxRamp.Soil, Even(Math.Min(44, R * 0.6f)), i & 3, Cos(a) * R * 0.45f, Sin(a) * R * 0.42f, 0.95f * fade, a, true);
            }
            // From both sides the bite touched (across the way it runs), then the rest of the rim.
            for (int i = 0; i < 24; i++)
            {
                float side = (i & 1) == 0 ? 90 : -90, spread = (i / 24f) * 90, a = c.Inner + side + (Rnd(c.Seed, i, 1452) - 0.5f) * 2 * (18 + spread), q = (t - 0.26f * i / 24f) / 0.34f;
                if (q < 0 || q >= 1) continue;
                float far = R * (0.94f - 0.7f * q * q), x = Cos(a) * far, y = Sin(a) * far * 0.9f;
                if (i % 5 == 0) Put(o, FxShape.Chunk, FxRamp.Sand, 4, 4 + (i & 3), x, y, 1 - q * q, a + 200 * q);
                else Put(o, FxShape.Grains, c.Ramp, 10 + 2 * (i & 1), (int)(t * 14) + i, x, y, 0.95f * (1 - q * q), a + 180);
            }
            Dust(o, FxRamp.Dust, 6, t, 0.08f, R * 0.7f, 8, c.Seed, life: 0.4f);
            if (t < 0.14f) FxLayers.Light(o, FxRamp.Gold, Math.Min(80, R * 1.2f), 0.45f * (1 - t / 0.14f));
            return life;
        }

        // Coarse gravel come down aslant, bouncing on and ploughing three furrows the way it went.
        static float AntlionFurrow(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f;
            float R = c.Size, dx = Cos(c.Inner), dy = Sin(c.Inner);
            for (int k = -1; k <= 1; k++)
            {
                float off = k * R * 0.42f, run = R * (0.7f + 0.3f * Rnd(c.Seed, k + 3, 1461)) * Out(U(t, 0, 0.18f)), fade = 1 - U(t, 0.45f, life);
                for (int i = 0; i < 3; i++)
                {
                    float at = -R * 0.6f + run * (i + 0.5f) / 1.7f;
                    Put(o, FxShape.Streak, FxRamp.Soil, Even(Math.Max(8, run * 0.6f)), 3 - i, dx * at - dy * off, dy * at + dx * off, 0.85f * fade, c.Inner, true);
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float q = (t - 0.08f * Rnd(c.Seed, i, 1462)) / (0.34f + 0.2f * Rnd(c.Seed, i, 1463));
                if (q < 0 || q >= 1) continue;
                float off = (Rnd(c.Seed, i, 1464) - 0.5f) * 1.5f * R * (0.6f + 0.5f * q), at = -R * 0.7f + R * (0.9f + 0.7f * Rnd(c.Seed, i, 1465)) * Out(q), hop = Math.Abs(Sin(360 * q)) * 11 * (1 - q);
                Put(o, FxShape.Chunk, i % 3 == 0 ? FxRamp.Hide : FxRamp.Sand, 4 + i % 3, 4 + (i & 3), dx * at - dy * off, dy * at + dx * off + hop, 1 - q * q * q, 420 * q + 40 * i);
            }
            Dust(o, FxRamp.Dust, 5, t, 0.03f, R * 0.6f, 10, c.Seed, c.Inner, 150, 0.4f);
            if (t < 0.14f) FxLayers.Light(o, FxRamp.Gold, Math.Min(76, R * 1.3f), 0.45f * (1 - t / 0.14f));
            return life;
        }

        // One after another: a narrow bright stem out of a slot, stones that open out at the top of it, and where they come
        // down a ring over the sand. The slot keeps torn lips.
        static float AntlionFount(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float R = c.Size, high = Math.Min(64, 26 + R * 0.6f), up = Out(U(t, 0, 0.12f)), gone = U(t, 0.2f, 0.42f), mouth = Math.Min(30, R * 0.5f);
            float shut = 1 - U(t, 0.55f, life);
            PutLow(o, FxShape.Shadow, FxRamp.Shade, Even(mouth * 1.9f), 0, 0, 0, 0.9f * shut);
            for (int i = 0; i < 8; i++)
            {
                // Lips of torn ground, heaved off to both sides.
                float a = i * 45 + 14 * Rnd(c.Seed, i, 1471), x = Cos(a) * (mouth * 0.9f + 5 * up), y = Sin(a) * mouth * 0.42f + 2 * up;
                Put(o, FxShape.Chunk, FxRamp.Hide, 5 + (i & 1), 4 + (i & 3), x, y, shut, a);
            }
            // The stem: bright at the foot for as long as it blows, thinner upward.
            for (int i = 0; i < 6 && gone < 1; i++)
            {
                float f = (i + 0.5f) / 6, y = high * up * f;
                for (int k = -1; k <= 1; k++)
                    Put(o, FxShape.Streak, i < 2 && k == 0 ? FxRamp.Holy : k == 0 ? FxRamp.Gold : c.Ramp, Even(high * 0.28f), 3, k * (2.4f + 1.6f * f) + 1.2f * Sin(t * 1400 + i * 70), y + 6 - 3 * Math.Abs(k), (1 - gone) * (1 - 0.4f * f), 90);
            }
            int stones = 12;
            for (int i = 0; i < stones; i++)
            {
                float own = (t - 0.09f - 0.05f * Rnd(c.Seed, i, 1472)) / 0.36f, a = i * 360f / stones + 16 * Rnd(c.Seed, i, 1473), wide = R * (0.45f + 0.5f * Rnd(c.Seed, i, 1474));
                if (own < 0) continue;
                float x = Cos(a) * wide, y = Sin(a) * wide * 0.8f;
                if (own < 1)
                {
                    if (i % 2 == 0) Put(o, FxShape.Chunk, FxRamp.Sand, 5 + (i / 2 & 1), i & 3, x * own, y * own + high * (1 - own * own), 0.9f, 500 * own);
                    else Put(o, FxShape.Grains, c.Ramp, 12, (int)(t * 16) + i, x * own, y * own + high * 0.9f * (1 - own * own), 0.6f, own < 0.4f ? 90 : -80);
                    continue;
                }
                float ring = (own - 1) * 0.36f / 0.32f;
                if (ring < 1 && i % 2 == 0) Put(o, FxShape.Ripple, c.Ramp, Even(6 + 12 * ring), ring < 0.4f ? 0 : ring < 0.75f ? 1 : 2, x, y, 0.8f * (1 - ring), 0, true);
            }
            if (t < 0.2f) FxLayers.Light(o, FxRamp.Gold, Math.Min(64, R * 1.1f), 0.65f * (1 - t / 0.2f), 0, 6);
            return life;
        }

        // A length of its path: the new end of it lit, a dark furrow behind, one bank of it slipping in late. Big: where it ends.
        static float AntlionTrail(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.15f;
            float R = c.Size, dx = Cos(c.Inner), dy = Sin(c.Inner), run = Out(U(t, 0, 0.16f)), fade = 1 - U(t, 0.75f, life);
            for (int i = 0; i < 5; i++)
            {
                float f = (i + 0.5f) / 5;
                if (f > run + 0.1f) continue;
                float at = R * (2 * f - 1) * 0.95f;
                // One groove, never quite straight.
                float bend = 2.4f * (Rnd(c.Seed, i, 1486) - 0.5f);
                for (int side = -1; side <= 1; side += 2)
                    Put(o, FxShape.Streak, FxRamp.Soil, Even(R * 0.6f), 3, dx * at - dy * (1.5f * side + bend), dy * at + dx * (1.5f * side + bend), 0.9f * fade, c.Inner + 5 * bend, true);
                float bank = R * 0.3f, stands = 1 - U(t, 0.35f + 0.06f * i, 0.6f + 0.06f * i);
                Put(o, FxShape.Streak, c.Ramp, Even(R * 0.5f), 3, dx * at - dy * 7, dy * at + dx * 7, 0.95f * fade * stands, c.Inner, true);
                Put(o, FxShape.Grains, FxRamp.Gold, Even(R * 0.5f), i, dx * at - dy * bank, dy * at + dx * bank, 0.9f * fade * stands, c.Inner, true);
            }
            // The head of it, and grains thrown on ahead.
            float lit = 1 - U(t, 0.1f, 0.3f), head = R * (2 * run - 1);
            if (lit > 0)
            {
                Put(o, FxShape.Crescent, FxRamp.Gold, Even(R * 0.44f), 80, dx * head * 0.7f, dy * head * 0.7f, 0.8f * lit, c.Inner);
                FxLayers.Light(o, FxRamp.Gold, Math.Min(66, R), 0.5f * lit, dx * head * 0.6f, dy * head * 0.6f);
            }
            for (int i = 0; i < 12; i++)
            {
                float q = t / (0.28f + 0.16f * Rnd(c.Seed, i, 1481)), off = (Rnd(c.Seed, i, 1482) - 0.5f) * R * 1.3f;
                if (q >= 1) break;
                float at = R * (-0.4f + 1.5f * Out(q) * (0.5f + 0.5f * Rnd(c.Seed, i, 1483)));
                Put(o, i % 3 == 0 ? FxShape.Streak : FxShape.Grains, i % 3 == 0 ? FxRamp.Gold : c.Ramp, i % 3 == 0 ? 18 : 14, i % 3 == 0 ? 2 : (int)(t * 14) + i, dx * at - dy * off, dy * at + dx * off + 16 * q * (1 - q), 0.9f * (1 - q * q), c.Inner);
            }
            // The bank goes: gravel down one side of it, after the rest is still.
            for (int i = 0; i < 8; i++)
            {
                float q = (t - 0.34f - 0.05f * i) / 0.3f;
                if (q < 0 || q >= 1) continue;
                float at = R * (2 * (i + 0.5f) / 8 - 1) * 0.85f, off = R * (0.52f - 0.42f * q * q);
                Put(o, FxShape.Chunk, i % 2 == 0 ? FxRamp.Sand : FxRamp.Hide, 4 + i % 3, 4 + (i & 3), dx * at - dy * off, dy * at + dx * off, 1 - q * q, 300 * q);
            }
            if (!c.Big) return life;
            for (int i = 0; i < 16; i++)
            {
                float q = t / (0.45f + 0.25f * Rnd(c.Seed, i, 1484)), a = i * 22.5f + 12 * Rnd(c.Seed, i, 1485);
                if (q >= 1) continue;
                float far = R * (0.3f + 1.1f * Out(q));
                Put(o, i % 3 == 0 ? FxShape.Chunk : FxShape.Shard, i % 3 == 0 ? FxRamp.Hide : FxRamp.Sand, i % 3 == 0 ? 6 : 12, i % 3 == 0 ? 4 + (i & 3) : 0, Cos(a) * far, Sin(a) * far * 0.85f + 70 * q * (1 - q), 1 - q * q, i % 3 == 0 ? 400 * q : a);
            }
            for (int i = 0; i < 6; i++) Put(o, FxShape.Crack, FxRamp.Soil, Even(R * 0.8f), i & 3, Cos(i * 60 + 15) * R * 0.6f, Sin(i * 60 + 15) * R * 0.5f, 0.9f * fade, i * 60 + 15, true);
            return life;
        }

        // The small ones of its two finishers: a short dark puff and a hole, gone before the next.
        static float AntlionPuff(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.42f;
            float R = c.Size, u = t / life;
            PutLow(o, FxShape.Shadow, FxRamp.Shade, Even(R * (0.8f + 0.5f * Out(u))), 0, 0, 0, 0.6f * (1 - u));
            for (int i = 0; i < 9; i++)
            {
                float q = t / (0.26f + 0.14f * Rnd(c.Seed, i, 1491)), a = i * 40 + 20 * Rnd(c.Seed, i, 1492);
                if (q >= 1) continue;
                float far = R * (0.25f + 0.65f * Out(q));
                PutUnder(o, FxShape.Grains, i % 2 == 0 ? FxRamp.Hide : c.Ramp, 10, (int)(t * 14) + i, Cos(a) * far, Sin(a) * far * 0.8f + 14 * q * (1 - q), 0.75f * (1 - q), a);
            }
            Dust(o, FxRamp.Dust, 4, t, 0, R * 0.5f, 8, c.Seed, life: 0.34f);
            return life;
        }

        // What fell goes on down: quick and dark near the middle, slow and thin far out, round one deep hole. Plain: a ring's.
        static float AntlionSink(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            bool ring = c.Form == HazardForm.Donut;
            float R = ring ? Math.Min(c.Size, c.Width + 80) : c.Size, eye = ring ? c.Width : 6, turn = c.Big ? 1 : -1, fade = 1 - U(t, 0.55f, life);
            if (!ring)
                for (int i = 0; i < 3; i++) PutLow(o, FxShape.Shadow, FxRamp.Shade, Even(R * (0.42f + 0.34f * i)), 0, 0, 0, (0.75f - 0.2f * i) * fade);
            for (int i = 0; i < 34; i++)
            {
                float start = (i + 0.5f) / 34, slow = 0.35f + 0.4f * start, q = (t - 0.1f * Rnd(c.Seed, i, 1501)) / slow;
                if (q < 0 || q >= 1) continue;
                float far = eye + (R - eye) * start * (1 - q * q), a = i * 137.5f + turn * (150 * q * q * (1.3f - start));
                float near = 1 - far / R;
                if (i % 3 == 0) Put(o, FxShape.Streak, c.Ramp, Even(14 + 12 * near), 3, Cos(a) * far, Sin(a) * far, (1 - q * q * q) * (0.6f + 0.35f * near), a + turn * (110 + 40 * near));
                else Put(o, FxShape.Grains, near > 0.6f ? FxRamp.Hide : c.Ramp, Even(10 + 10 * near), (int)(t * 14) + i, Cos(a) * far, Sin(a) * far, (1 - q * q * q) * (0.6f + 0.35f * near), a + turn * (110 + 40 * near));
            }
            // The arms of it, their inner ends gone first.
            for (int arm = 0; arm < 5 && !ring; arm++)
                for (int i = 0; i < 4; i++)
                {
                    float f = (i + 1) / 5f, a = arm * 72 + turn * (-110 * (1 - f) + 60 * t), own = 1 - U(t, 0.15f + 0.12f * f + 0.04f * arm, 0.4f + 0.3f * f);
                    PutUnder(o, FxShape.Streak, FxRamp.Soil, Even(R * 0.24f), 1 + (i == 0 ? 1 : 0), Cos(a) * R * f, Sin(a) * R * f, 0.7f * own, a + turn * 118);
                }
            return life;
        }

        // Courses of the ground, one behind another along the way the sand goes: they stand up (rise), or each goes down a step
        // in its turn and what lay on it runs after.
        static float AntlionCourses(in BossContext c, float t, List<FxStamp> o, bool rise)
        {
            const float life = 0.95f;
            bool ring = c.Form == HazardForm.Donut;
            float length = SandFrontLength(c);
            int courses = 3, each = Math.Clamp((int)(length / (ring ? 36 : 28)), 4, 7);
            for (int k = 0; k < courses; k++)
            {
                float own = t - 0.07f * (rise ? courses - 1 - k : k);
                if (own < 0) continue;
                float step = rise ? own < 0.1f ? Out(own / 0.1f) : 1 - U(own, 0.28f, 0.62f) : Out(U(own, 0, 0.18f)), fade = 1 - U(own, 0.26f, 0.54f);
                if (ring || c.Form == HazardForm.Circle && c.Size < 60)
                {
                    // Round a ring a course is a broken hoop: its shade on the floor, and its lit edge heaved over that.
                    float round = 2 * (ring ? c.Width + 4 + 13 * k : c.Size - 13 * k);
                    if (round < 20 || round > 158) continue;
                    int size = SkillFxArt.Even(round), turn = k * 3 + (c.Seed & 3);
                    PutUnder(o, FxShape.Broken, FxRamp.Soil, size, SkillFxArt.BrokenFrame(2, 5 + k, turn), 0, -2, 0.75f * fade);
                    Put(o, FxShape.Broken, c.Ramp, size, SkillFxArt.BrokenFrame(3, 5 + k, turn), 0, 1 + (rise ? 8 * step : 3 * (1 - step)), 0.95f * fade * (rise ? 1 : 1 - 0.5f * step), 0, !rise);
                    continue;
                }
                for (int i = 0; i < each; i++)
                {
                    var (x, y, way) = SandFront(c, (i + 0.5f + 0.25f * (k & 1)) / (each + 0.25f));
                    float back = 15 * k - 4, wx = Cos(way), wy = Sin(way), lift = rise ? 8 * step : 3 * (1 - step);
                    // Laid along the ring of where it is, piece against piece, so that a course is one ledge.
                    float lie = MathF.Atan2(y, x) * 57.29578f + 90;
                    x -= wx * back;
                    y -= wy * back;
                    int wide = Even(Math.Min(46, length / each * 1.12f));
                    // The dark under it, its lit edge, and grains lying on it.
                    PutUnder(o, FxShape.Streak, FxRamp.Soil, wide, 3, x, y - 2, 0.55f * fade, lie);
                    Put(o, FxShape.Streak, c.Ramp, wide, 3, x, y + 1 + lift, 0.85f * fade * (rise ? 1 : 1 - 0.55f * step), lie, !rise);
                    if ((i + k) % 2 == 0) Put(o, FxShape.Grains, c.Ramp, wide, i + k, x, y + 4 + lift, 0.9f * fade, lie, !rise);
                }
            }
            for (int i = 0; i < 14; i++)
            {
                float q = (t - 0.1f - 0.3f * Rnd(c.Seed, i, 1513)) / 0.34f;
                if (q < 0 || q >= 1) continue;
                var (x, y, way) = SandFront(c, SkillFx.Frac(i * 0.618f));
                float go = -30 + 46 * q * q;
                Put(o, i % 4 == 0 ? FxShape.Chunk : FxShape.Grains, i % 4 == 0 ? FxRamp.Hide : c.Ramp, i % 4 == 0 ? 4 : 10, i % 4 == 0 ? 4 + (i & 3) : (int)(t * 14) + i, x + Cos(way) * go, y + Sin(way) * go, 0.85f * (1 - q * q), way);
            }
            return life;
        }

        // The teeth about the well shut: a rim of them struck in from outside, some of them breaking on the sand they bite.
        static float AntlionTeeth(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f, shut = 0.13f;
            float R = c.Size, p = Math.Min(1, t / shut), far = R * (1.35f - 0.35f * p * p), fade = 1 - U(t, 0.34f, 0.6f);
            const int teeth = 18;
            for (int i = 0; i < teeth; i++)
            {
                float a = i * 360f / teeth + 7 * Rnd(c.Seed, i, 1521), size = 20 + 8 * Rnd(c.Seed, i, 1522);
                bool breaks = i % 4 == 1;
                if (!breaks || t < shut)
                {
                    Put(o, FxShape.Shard, FxRamp.Holy, Even(size), 2, Cos(a) * far, Sin(a) * far, fade, a + 180);
                    continue;
                }
                // Split where it was thickest, and what it had hold of runs out.
                float q = U(t, shut, 0.6f);
                for (int k = 0; k < 3; k++)
                {
                    float b = a + (k - 1) * 9 * (1 + 2 * Out(q)), own = far - 6 + (10 + 10 * k) * Out(q);
                    Put(o, FxShape.Shard, FxRamp.Holy, Even(12 - 2 * k), 0, Cos(b) * own, Sin(b) * own + 40 * q * (1 - q), 1 - q * q, a + 180 + (k - 1) * 140 * q);
                    Put(o, FxShape.Grains, c.Ramp, 10, (int)(t * 14) + k, Cos(b) * (own - 10 - 18 * q), Sin(b) * (own - 10 - 18 * q), 0.8f * (1 - q), a + 180);
                }
            }
            if (t > shut) return life;
            FxLayers.Light(o, FxRamp.Gold, Math.Min(90, R * 0.8f), 0.45f * p);
            return life;
        }

        // Round the mouth when its teeth close in a step: the only strong light of that place.
        static float AntlionGleam(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            float u = t / life, R = c.Size;
            for (int i = 0; i < 18; i++)
            {
                float a = i * 20 + 6, own = U(t, 0.004f * i, 0.004f * i + 0.36f);
                if (own <= 0 || own >= 1) continue;
                Put(o, FxShape.Streak, FxRamp.Holy, Even(26 - 12 * own), 2, Cos(a) * (R - 8 * own), Sin(a) * (R - 8 * own), 0.9f * (1 - own), a + 180);
                if (i % 3 == 0) Put(o, FxShape.Glint, FxRamp.Gold, Even(12 - 6 * own), 1, Cos(a) * R, Sin(a) * R, 1 - own);
            }
            if (u < 0.6f) FxLayers.Light(o, FxRamp.Gold, Math.Min(150, R * 1.3f), 0.5f * (1 - u / 0.6f));
            return life;
        }

        // The last of its sea: everything from the edge of the screen pressed in to the middle, and one stroke there.
        static float AntlionImplode(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f, meet = 0.2f;
            float R = c.Size;
            for (int i = 0; i < 40 && t < meet + 0.06f; i++)
            {
                float q = Math.Clamp((t - 0.05f * Rnd(c.Seed, i, 1531)) / meet, 0, 1), a = i * 9 + 5 * Rnd(c.Seed, i, 1532), far = R * (1 - q * q * (0.95f - 0.06f * Rnd(c.Seed, i, 1533)));
                if (i % 5 == 0) Put(o, FxShape.Chunk, FxRamp.Hide, 6, 4 + (i & 3), Cos(a) * far, Sin(a) * far, 0.95f, 300 * q);
                else Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Gold : c.Ramp, Even(20 + 24 * q), 2, Cos(a) * far, Sin(a) * far, 0.4f + 0.5f * q, a + 180);
            }
            float u = U(t, meet, life);
            if (u <= 0) return life;
            if (u < 0.4f)
            {
                Put(o, FxShape.Glint, FxRamp.Holy, Even(44 - 60 * u), 1, 0, 0, 1 - u / 0.4f);
                FxLayers.Light(o, FxRamp.Gold, 130, 0.85f * (1 - u / 0.4f));
            }
            for (int i = 0; i < 20; i++)
            {
                float a = i * 18 + 8 * Rnd(c.Seed, i, 1534), far = 14 + 70 * Out(u) * (0.5f + 0.5f * Rnd(c.Seed, i, 1535));
                Put(o, i % 3 == 0 ? FxShape.Chunk : FxShape.Grains, i % 3 == 0 ? FxRamp.Hide : c.Ramp, i % 3 == 0 ? 5 : 14, i % 3 == 0 ? 4 + (i & 3) : i, Cos(a) * far, Sin(a) * far * 0.85f + 50 * u * (1 - u), 1 - u * u, i % 3 == 0 ? 400 * u : a);
            }
            return life;
        }

        // ---- Before they land: loops ----

        // The groove from one mark of its path to the next (Dir; Inner: how far out it starts; Width: how far the next is): sand
        // running along it and nothing red.
        static void AntlionGroove(in BossContext c, float t, List<FxStamp> o)
        {
            float shown = Math.Min(1, 5 * c.Progress), from = c.Inner * 0.8f, to = Math.Max(from + 4, c.Width - c.Inner * 0.7f), dx = Cos(c.Dir), dy = Sin(c.Dir);
            int n = Math.Clamp((int)((to - from) / 12), 1, 7);
            for (int i = 0; i < n; i++)
            {
                float at = from + (to - from) * (i + 0.5f) / n, bend = 3 * Sin(at * 9);
                Put(o, FxShape.Streak, FxRamp.Soil, 16, 2, dx * at - dy * bend, dy * at + dx * bend, 0.75f * shown, c.Dir, true);
            }
            for (int i = 0; i < 4; i++)
            {
                float u = SkillFx.Frac(t * 1.1f + i * 0.25f), at = from + (to - from) * u;
                Put(o, FxShape.Grains, c.Ramp, 8, (int)(t * 12) + i, dx * at - dy * 3 * Sin(at * 9), dy * at + dx * 3 * Sin(at * 9), 0.9f * shown * Math.Min(1, 4 * u) * Math.Min(1, 4 - 4 * u), c.Dir);
            }
        }

        // Just before the floor goes: its edge splits and small stones drop in off it, more of them the nearer it is.
        static void AntlionCracks(in BossContext c, float t, List<FxStamp> o)
        {
            float R = c.Size, p = Math.Clamp((c.Progress - 0.25f) / 0.75f, 0, 1);
            for (int i = 0; i < 9; i++)
            {
                if (i / 9f > p) break;
                float a = i * 160 + 14 * Rnd(c.Seed, i, 1541);
                Put(o, FxShape.Crack, FxRamp.Soil, Even(Math.Min(22, R * 0.6f)), i & 3, Cos(a) * R * 0.92f, Sin(a) * R * 0.92f, 0.95f, a + 180, true);
            }
            for (int i = 0; i < 6; i++)
            {
                float u = t * 2.1f + Rnd(c.Seed, i, 1542);
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 11 * round, 1543) > p) continue;
                float a = 360 * Rnd(c.Seed, i + 13 * round, 1544), far = R * (0.95f - 0.7f * u * u);
                Put(o, FxShape.Chunk, FxRamp.Sand, 3 + (i & 1), 4 + (i & 3), Cos(a) * far, Sin(a) * far, 1 - u * u, 200 * u);
            }
        }

        // Thin threads of grains jumping up out of the middle before the fountain does: under a big one, more of them.
        static void AntlionStem(in BossContext c, float t, List<FxStamp> o)
        {
            float R = c.Size, p = Math.Clamp(c.Progress, 0, 1), high = (10 + 22 * p) * (R > 50 ? 1.3f : 1);
            int stems = R > 50 ? 3 : 1;
            for (int k = 0; k < stems; k++)
                for (int i = 0; i < 4; i++)
                {
                    float u = SkillFx.Frac(t * 2.6f + i * 0.25f + 0.13f * k), x = (stems == 1 ? 0 : k - 1) * R * 0.34f * (1 - 0.8f * u);
                    Put(o, i % 2 == 0 ? FxShape.Grains : FxShape.Dot, i % 2 == 0 ? c.Ramp : FxRamp.Gold, i % 2 == 0 ? 8 : 3, (int)(t * 12) + i, x + (Rnd(c.Seed, i, 1551) - 0.5f) * 4 * u, high * u * (2 - u), 0.85f * (1 - u * u), 90);
                }
        }

        // The brink of its last pit: dark courses round the edge of what is seen, a step further in each act (Count), always
        // going down a little; under the marks.
        static void AntlionBrink(in BossContext c, float t, List<FxStamp> o)
        {
            for (int course = 0; course <= Math.Min(2, c.Count); course++)
            {
                float far = c.Size - 20 * course;
                const int n = 17;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f * (course & 1)) * 360f / n + 5 * Rnd(c.Seed, i + 30 * course, 1561), go = 3 * Sin(t * 60 + i * 47), wide = 2 * (float)Math.PI * far / n;
                    PutUnder(o, FxShape.Streak, FxRamp.Soil, Even(Math.Min(48, wide * 0.92f)), 3, Cos(a) * (far - go), Sin(a) * (far - go), 0.8f * c.Progress, a + 90);
                    if (i % 3 == 0) PutUnder(o, FxShape.Grains, c.Ramp, 16, (int)(t * 6) + i, Cos(a) * (far - 7 - go), Sin(a) * (far - 7 - go), 0.5f * c.Progress, a + 90);
                }
            }
        }

        // ---- Its scorpions ----

        // Under the sand by it, not where any will come up: the floor swells at one point, a dark slot opens, it parts to both
        // sides, and under it all the shadow of a tail goes round.
        static float AntlionStirs(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.15f;
            float R = c.Size, swell = Out(U(t, 0, 0.22f)), slot = Out(U(t, 0.2f, 0.45f)), part = Out(U(t, 0.42f, 0.8f)), fade = 1 - U(t, 0.8f, life);
            // The tail: beads of shadow one behind another round the middle, the last one hooked in.
            for (int i = 0; i < 9; i++)
            {
                float f = i / 8f, a = 90 + 300 * t - 17 * i, far = R * (0.82f - (i == 0 ? 0.16f : 0));
                PutLow(o, FxShape.Shadow, FxRamp.Shade, Even(17 - 8 * f), 0, Cos(a) * far, Sin(a) * far * 0.6f, 0.85f * fade * Math.Min(1, 6 * t));
                if (i == 0) Put(o, FxShape.Fang, FxRamp.Hide, 12, 0, Cos(a) * (far - 7), Sin(a) * (far - 7) * 0.6f, 0.8f * fade, a + 150, true);
            }
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30, side = Cos(a) >= 0 ? 1 : -1, x = Cos(a) * R * 0.34f * swell + side * R * 0.3f * part, y = Sin(a) * R * 0.18f * swell + 5 * swell * (1 - part);
                Put(o, i % 3 == 0 ? FxShape.Chunk : FxShape.Grains, i % 3 == 0 ? FxRamp.Hide : c.Ramp, i % 3 == 0 ? 5 : 12, i % 3 == 0 ? 4 + (i & 3) : i, x, y, 0.95f * fade, i % 3 == 0 ? a : side * 20);
            }
            PutLow(o, FxShape.Shadow, FxRamp.Shade, Even(R * 0.75f * slot), 0, 0, 0, fade);
            for (int i = -1; i <= 1 && slot > 0; i++) Put(o, FxShape.Crack, FxRamp.Soil, Even(R * 0.42f * slot), i + 1, i * R * 0.24f, 0, fade, i < 0 ? 180 : 0, true);
            return life;
        }

        // One comes up: the sand swells, a slot, it parts to both sides; the hook of its sting stands over it a moment, then the
        // print of one claw and the other; a small burrow is left.
        static float AntlionSting(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.7f;
            float R = c.Size, swell = Out(U(t, 0, 0.12f)), slot = Out(U(t, 0.1f, 0.25f)), part = Out(U(t, 0.24f, 0.5f)), fade = 1 - U(t, 1.2f, life);
            PutLow(o, FxShape.Shadow, FxRamp.Shade, Even(R * (0.5f + 1.1f * slot)), 0, 0, 0, fade);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36 + 10, side = Cos(a) >= 0 ? 1 : -1, x = Cos(a) * R * 0.5f * swell + side * R * 0.5f * part, y = Sin(a) * R * 0.3f + 5 * swell * (1 - part);
                Put(o, i % 2 == 0 ? FxShape.Chunk : FxShape.Grains, i % 2 == 0 ? FxRamp.Hide : c.Ramp, i % 2 == 0 ? 4 + (i / 2 & 1) : 10, i % 2 == 0 ? 4 + (i & 3) : i, x, y, 0.95f * fade, a, true);
            }
            // The tail over it: a bow of dark beads to a bright point.
            float up = Out(U(t, 0.14f, 0.34f)), down = 1 - U(t, 0.6f, 0.85f);
            if (up > 0 && down > 0)
                for (int i = 0; i < 6; i++)
                {
                    float f = i / 5f, a = 200 - 230 * f * up, r = R * 0.55f;
                    float x = Cos(a) * r, y = R * 0.6f * up + Sin(a) * r;
                    if (i < 5) Put(o, FxShape.Blob, FxRamp.Hide, Even(9 - 4 * f), 0, x, y, 0.75f * down);
                    else Put(o, FxShape.Fang, FxRamp.Gold, 12, 0, x, y, down, a - 90);
                }
            for (int side = -1; side <= 1; side += 2)
            {
                float own = t - (side < 0 ? 0.4f : 0.54f);
                if (own < 0) continue;
                float x = side * R * 1.05f, print = fade * Math.Min(1, own * 12);
                for (int k = -1; k <= 1; k += 2) Put(o, FxShape.Crescent, FxRamp.Hide, Even(R * 0.3f), 70, x + k * 2, R * 0.12f, print, 90 + k * 62, true);
            }
            return life;
        }

        // A scorpion's sting come down on its strip: the floor cracks from the middle of it out to both ends, and the claws
        // leave a print to each side. No face is laid over the strip.
        static float AntlionSplit(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.7f;
            float run = Out(U(t, 0, 0.12f)), fade = 1 - U(t, 0.35f, life);
            for (int i = 0; i < 6; i++)
            {
                float f = (i + 0.5f) / 3 - 1;
                if (Math.Abs(f) > run + 0.05f) continue;
                var (x, y, way) = SurgeAt(c, 0.5f + 0.48f * f, 0.5f + 0.16f * (i % 2 == 0 ? 1 : -1));
                Put(o, FxShape.Crack, FxRamp.Soil, Even(c.Size * 0.36f), i & 3, x, y, fade, f < 0 ? way + 180 : way);
            }
            for (int i = 0; i < 10; i++)
            {
                float q = t / (0.22f + 0.14f * Rnd(c.Seed, i, 1541));
                if (q >= 1) continue;
                int to = i % 2 == 0 ? 1 : -1;
                var (x, y, way) = SurgeAt(c, 0.5f + to * 0.5f * Out(q) * (0.4f + 0.6f * Rnd(c.Seed, i, 1542)), Rnd(c.Seed, i, 1543));
                Put(o, i % 5 == 0 ? FxShape.Chunk : FxShape.Grains, i % 5 == 0 ? FxRamp.Hide : c.Ramp, i % 5 == 0 ? 4 : 10, i % 5 == 0 ? 4 + (i & 3) : i, x, y + 14 * q * (1 - q), 1 - q * q, to > 0 ? way : way + 180);
            }
            for (int side = 0; side < 2; side++)
            {
                float own = t - 0.05f - 0.07f * side;
                if (own < 0) continue;
                var (x, y, way) = SurgeAt(c, 0.62f, side);
                for (int k = -1; k <= 1; k += 2) Put(o, FxShape.Crescent, FxRamp.Hide, 12, 70, x + k * 2, y, 0.9f * fade, way + k * 62);
            }
            float hit = U(t, 0, 0.12f);
            if (hit < 1)
            {
                var (x, y, _) = SurgeAt(c, 0.5f, 0.5f);
                Put(o, FxShape.Glint, FxRamp.Holy, Even(16 - 8 * hit), 1, x, y, 1 - hit * hit);
            }
            return life;
        }
    }
}
