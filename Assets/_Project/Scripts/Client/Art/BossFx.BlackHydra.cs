using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The black hydra's own effects (EB9, Docs/BlackHydra.md): three teeth meeting, water out of a throat and the groove
    // it leaves, black rain coming down and standing up again, what a wet neck dragged over the floor leaves, what is
    // under the water, three necks laid up as a rope, and its lake coming on. Drawn of its own pieces (SkillFxArt.Lake.cs).
    // Whatever is left on the floor stays about three seconds. Its finishers' sit with the rest: they are the same water.
    static partial class BossEffects
    {
        // How long what it leaves on the floor stays.
        public const float HydraStays = 3.1f;

        static bool FinishersHydra(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.SurgeGather when c.Motif == SurgeMotif.Ripple: RippleGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SurgeBurst when c.Motif == SurgeMotif.Ripple: life = RippleBurst(c, t, o); return true;
                case BossFx.SurgeAsh when c.Motif == SurgeMotif.Ripple: life = RippleAsh(c, t, o); return true;
                case BossFx.HydraFangs: life = HydraFangs(c, t, o); return true;
                case BossFx.HydraHoles: life = HydraHoles(c, t, o); return true;
                case BossFx.HydraJet: life = HydraJet(c, t, o); return true;
                case BossFx.HydraGouge: life = HydraGouge(c, t, o); return true;
                case BossFx.HydraColumn: life = HydraColumn(c, t, o); return true;
                case BossFx.HydraPool: life = HydraPool(c, t, o); return true;
                case BossFx.HydraScales: life = HydraScales(c, t, o); return true;
                case BossFx.HydraSweep: life = HydraSweep(c, t, o); return true;
                case BossFx.HydraWhirl: life = HydraWhirl(c, t, o); return true;
                case BossFx.HydraRings: life = HydraRings(c, t, o); return true;
                case BossFx.HydraDropping: HydraDropping(c, t, o); life = float.MaxValue; return true;
                case BossFx.HydraWell: HydraWell(c, t, o); life = float.MaxValue; return true;
                case BossFx.HydraTugging: HydraTugging(c, t, o); life = float.MaxValue; return true;
                case BossFx.HydraTug: life = HydraTug(c, t, o); return true;
                case BossFx.HydraBraiding: HydraBraiding(c, t, o); life = float.MaxValue; return true;
                case BossFx.HydraRopeHit: life = HydraRopeHit(c, t, o); return true;
                case BossFx.HydraRopeFell: life = HydraRopeFell(c, t, o); return true;
                case BossFx.HydraMaw: HydraMaw(c, t, o); life = float.MaxValue; return true;
                case BossFx.HydraCut: life = HydraCut(c, t, o); return true;
                case BossFx.HydraSprout: life = HydraSprout(c, t, o); return true;
                case BossFx.HydraPelt: life = HydraPelt(c, t, o); return true;
                case BossFx.HydraClear: life = HydraClear(c, t, o); return true;
                case BossFx.HydraSign: life = HydraSign(c, t, o); return true;
                case BossFx.HydraFroth: life = HydraFroth(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // ---- what every beat of it has ----

        // Water drawn along the floor to where the blow starts, ripples shivering where it will land.
        static void RippleGather(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Min(18, 7 + SurgeCount(c, 900) / 2);
            for (int i = 0; i < n; i++)
            {
                float own = 0.65f, u = (t + own * Rnd(c.Seed, i, 1201)) / own;
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 17 * round, 1202) > 0.4f + 0.6f * p) continue;
                (float along, float across) = SurgeSpot(c.Seed + round, i, n, 1203);
                var (x, y, way) = SurgeAt(c, along, across);
                if (i % 3 == 0) Put(o, FxShape.Ripple, c.Ramp, Even(8 + (16 + 8 * p) * u), u < 0.4f ? 0 : u < 0.7f ? 1 : 2, x, y, (1 - u) * (0.5f + 0.5f * p), 0, true);
                else
                {
                    // A bead running in the way the blow is not yet going: back to its start.
                    float far = 16 * (1 - u) * (1 + p);
                    Put(o, FxShape.Bead, i % 3 == 1 ? c.Glow : c.Ramp, Even(6 + 6 * p), i & 1, x + Cos(way) * far, y + Sin(way) * far + 4 * Sin(180 * u), Math.Min(1, 4 * u) * (1 - u * u) * (0.5f + 0.5f * p), way + 180);
                }
            }
            if (p < 0.8f) return;
            float last = (p - 0.8f) / 0.2f;
            var middle = SurgeAt(c, c.Form == HazardForm.Circle ? 0 : 0.5f, 0.5f);
            FxLayers.Light(o, c.Glow, Math.Min(150, SurgeReach(c)) * (0.5f + 0.7f * last), 0.6f * last, middle.X, middle.Y, 2);
        }

        // Crowns of water thrown up over all of the shape, first where the blow starts, and drops off them.
        static float RippleBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float run = 0.2f;
            int n = Math.Min(26, SurgeCount(c, 420));
            var middle = c.Form == HazardForm.Cone || c.Form == HazardForm.Band || c.Form == HazardForm.Arc ? SurgeAt(c, 0.5f * Out(U(t, 0, run)), 0.5f) : (X: 0f, Y: 0f, Way: 0f);
            FxLayers.Light(o, c.Glow, Math.Min(190, SurgeReach(c) * 1.3f), 0.9f * (1 - U(t, 0.1f, 0.6f)), middle.X, middle.Y, t < 0.07f ? 3 : 1);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 1211);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.42f + 0.14f * Rnd(c.Seed, i, 1213));
                if (u < 0 || u >= 1) continue;
                int wide = Even((c.Big ? 26 : 18) + 12 * Rnd(c.Seed, i, 1214));
                HydraCrown(o, c.Ramp, x, y, wide, u);
            }
            int drops = Math.Max(5, 14 - 2 * c.Count);
            for (int i = 0; i < drops; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, drops, 1221);
                var (x, y, way) = SurgeAt(c, along, across);
                float u = (t - run * along) / (0.4f + 0.25f * Rnd(c.Seed, i, 1223));
                if (u < 0 || u >= 1) continue;
                HydraDrop(o, c.Glow, x, y, way, 34, 26, 8, u, i);
            }
            return SurgeSeconds;
        }

        // After: wet floor drying from its rims, ripples still going out over it now and then. A Big one is where it comes
        // again, and quickens as it does.
        static float RippleAsh(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? Math.Max(0.1f, c.Progress) : SurgeAshSeconds, gone = Math.Min(1, t / life);
            int n = Math.Min(12, 4 + SurgeCount(c, 1100) / 2);
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 1231);
                var (x, y, _) = SurgeAt(c, along, across);
                if (i % 2 == 0)
                {
                    int dry = gone < 0.4f ? 0 : gone < 0.75f ? 1 : 2;
                    Put(o, FxShape.Slick, c.Ramp, Even(26 + 18 * Rnd(c.Seed, i, 1233)), (i / 2 & 3) + 4 * dry, x, y, (c.Big ? 0.5f : 0.85f) * Math.Min(1, 3 * (1 - gone)), 0, true);
                }
                float own = c.Big ? 0.9f - 0.5f * gone : 1.1f, u = (t + own * Rnd(c.Seed, i, 1235)) / own;
                int round = (int)u;
                u -= round;
                if (Rnd(c.Seed, i + 13 * round, 1236) > (c.Big ? 0.35f + 0.5f * gone : 0.75f * (1 - gone))) continue;
                Put(o, FxShape.Ripple, c.Ramp, Even(6 + 22 * u), u < 0.35f ? 0 : u < 0.7f ? 1 : 2, x, y, 1 - u, 0, true);
            }
            return life;
        }

        // A crown of water standing at x, y through its life u; its foot stays where it is.
        static void HydraCrown(List<FxStamp> o, FxRamp m, float x, float y, int wide, float u)
        {
            int frame = Math.Min(5, (int)(u * 6));
            Put(o, FxShape.Crown, m, wide, frame, x, y + wide * 0.4f, Math.Min(1, 3.4f * (1 - u)));
        }

        // A drop thrown out and up, turning over the way it goes.
        static void HydraDrop(List<FxStamp> o, FxRamp m, float x, float y, float way, float far, float high, float size, float u, int i)
        {
            float dx = Cos(way) * far, dy = Sin(way) * far + high * 4 * (1 - 2 * u);
            Put(o, FxShape.Bead, m, Even(size), i & 1, x + dx * u, y + Sin(way) * far * u + high * 4 * u * (1 - u), Math.Min(1, 3 * (1 - u)), (float)(Math.Atan2(dy, dx) * 180 / Math.PI));
        }

        static int HydraDried(float gone) => gone < 0.4f ? 0 : gone < 0.75f ? 1 : 2;

        // ---- bites ----

        // Where the teeth of a bite are: two rows, over and under, that lock past one another. By head (Count): the fierce
        // one's are quick and few, the sly one's thin and many, the drowsy one's great, with the lake running out between.
        // A blow between two heads (Big) has no rows: a pair from each of two ways, crossing.
        static int HydraTeeth(in BossContext c) => c.Big ? 4 : c.Count == 1 ? 9 : c.Count == 0 ? 7 : 5;

        // The k-th one: where its tip ends, which way it points, how long it is.
        static (float X, float Y, float Way, float Long) HydraTooth(in BossContext c, int k)
        {
            if (c.Big)
            {
                float a = c.Dir + (k < 2 ? 0 : 74) + (k & 1) * 180, aside = c.Size * (k < 2 ? 0.16f : 0.2f);
                return (Cos(a) * c.Size * 0.12f - Sin(a) * aside, Sin(a) * c.Size * 0.12f + Cos(a) * aside, a + 180, c.Size * 0.62f);
            }
            int n = HydraTeeth(c);
            bool over = (k & 1) == 0;
            float across = ((k + 0.5f) / n - 0.5f) * 2, bend = 1 - 0.45f * across * across;
            return (c.Size * 0.74f * across, (over ? 1 : -1) * c.Size * 0.05f, (over ? -90 : 90) + (over ? 1 : -1) * 14 * across, c.Size * (c.Count == 1 ? 0.62f : c.Count == 0 ? 0.68f : 0.8f) * bend);
        }

        static float HydraFangs(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.72f;
            int head = c.Count, n = HydraTeeth(c);
            float shut = head == 0 ? 0.09f : head == 1 ? 0.12f : 0.17f, u = U(t, 0, shut), hold = U(t, shut + 0.16f, life), fade = Math.Min(1, 2 * (1 - hold));
            // Narrow: the light is in the gap they shut on, not over all the round.
            FxLayers.Light(o, FxRamp.Lake, Math.Min(110, c.Size * 0.9f), 0.8f * (1 - U(t, 0.06f, 0.3f)), 0, 0, t < 0.08f ? 3 : 1);
            for (int k = 0; k < n; k++)
            {
                var (tipX, tipY, way, long_) = HydraTooth(c, k);
                float back = c.Size * 0.75f * (1 - u * u) + 6 * hold, jolt = t > shut && t < shut + 0.12f ? 2 * Sin(t * 5000 + k * 90) : 0;
                float x = tipX - Cos(way) * (back + long_ * 0.5f), y = tipY - Sin(way) * (back + long_ * 0.5f);
                // The lake comes up after its root, black.
                for (int i = 0; i < 2; i++) Put(o, FxShape.Gush, FxRamp.Blackwater, 24, (((int)(t * 16) + k) & 3) + (i == 0 && head == 2 ? 4 : 0), x - Cos(way) * (long_ * 0.42f + 13 * i), y - Sin(way) * (long_ * 0.42f + 13 * i), fade * (i == 0 ? 0.95f : 0.6f), way);
                Put(o, FxShape.Fang, FxRamp.Lake, Even(long_), hold > 0.45f ? 1 : 0, x + jolt, y, fade, way);
            }
            if (t < shut) return life;
            float s = U(t, shut, shut + 0.42f);
            if (s >= 1) return life;
            if (t < shut + 0.13f)
                // White only between the tips.
                for (int i = -1; i <= 1; i++) Put(o, FxShape.Streak, FxRamp.Lake, Even(20 - 5 * Math.Abs(i)), 3, i * c.Size * 0.26f, 0, 1 - U(t, shut + 0.05f, shut + 0.13f), 0);
            // The ring of it is open where the teeth came in.
            Put(o, FxShape.Broken, FxRamp.Lake, Even(c.Size * (1.2f + 0.8f * Out(s))), (s < 0.4f ? 1 : 0) + 3 * Math.Min(5, n - 3), 0, 0, 0.9f * (1 - s), 0, true);
            // Outward only: what they shut on stays to be seen.
            int drops = head == 2 ? 14 : 9;
            for (int i = 0; i < drops; i++)
            {
                float a = c.Dir + 360f * (i + Rnd(c.Seed, i, 1301)) / drops;
                HydraDrop(o, i % 3 == 0 ? FxRamp.Blackwater : FxRamp.Lake, Cos(a) * c.Size * 0.62f, Sin(a) * c.Size * 0.62f, a, c.Size * (0.35f + 0.4f * Rnd(c.Seed, i, 1302)), 10 + 8 * Rnd(c.Seed, i, 1303), 8 + 5 * Rnd(c.Seed, i, 1304), s, i);
            }
            return life;
        }

        // The holes those left, water standing in them.
        static float HydraHoles(in BossContext c, float t, List<FxStamp> o)
        {
            float gone = t / HydraStays, fade = Math.Min(1, 3 * (1 - gone));
            int head = c.Count, n = HydraTeeth(c);
            Put(o, FxShape.Slick, FxRamp.Lake, Even(c.Size * 0.95f), (c.Seed & 3) + 4 * HydraDried(gone), 0, 0, 0.8f * fade, 0, true);
            for (int k = 0; k < n; k++)
            {
                var (tipX, tipY, way, long_) = HydraTooth(c, k);
                Put(o, FxShape.Fang, FxRamp.Lake, Even(long_ * 0.86f), 2, tipX - Cos(way) * long_ * 0.5f, tipY - Sin(way) * long_ * 0.5f, fade, way, true);
                // The fierce head tears as it lets go.
                if (head == 0 && (c.Big || k % 3 == 0)) Put(o, FxShape.Furrow, FxRamp.Lake, 32, 2 * HydraDried(gone), tipX - Cos(way) * long_ * 1.05f, tipY - Sin(way) * long_ * 1.05f, 0.8f * fade, way, true);
            }
            for (int i = 0; i < 3; i++) HydraStill(o, c.Seed, i, t, gone, 0.5f * c.Size);
            return HydraStays;
        }

        // A ripple going out over standing water once in a while.
        static void HydraStill(List<FxStamp> o, int seed, int i, float t, float gone, float reach, float cx = 0, float cy = 0)
        {
            float own = 1.05f, u = t / own + i * 0.37f;
            int round = (int)u;
            u -= round;
            if (Rnd(seed, i + 7 * round, 1311) > 0.9f - 0.7f * gone) return;
            float a = 360 * Rnd(seed, i + 7 * round, 1312), far = reach * (float)Math.Sqrt(Rnd(seed, i + 7 * round, 1313));
            Put(o, FxShape.Ripple, FxRamp.Lake, Even(6 + 26 * Out(u)), u < 0.35f ? 0 : u < 0.7f ? 1 : 2, cx + Cos(a) * far, cy + Sin(a) * far, 1 - u, 0, true);
        }

        // ---- jets ----

        // Water shot from a mouth: down out of the air to the middle of the road it is marked along, and straight along that
        // to the end, where it stands up. The road is what hits, so only the light in the water winds. Size its length, Width
        // its breadth, Inner and Progress where the mouth is from its start.
        static float HydraJet(in BossContext c, float t, List<FxStamp> o)
        {
            const float runs = 0.07f, holds = 0.24f, life = 0.52f;
            float front = Out(U(t, 0, runs)), back = U(t, holds, life - 0.1f), toX = Cos(c.Dir), toY = Sin(c.Dir), mouthX = c.Inner, mouthY = c.Progress;
            int n = Math.Clamp((int)Math.Ceiling(c.Size / 21f), 3, 17), thick = Math.Clamp((int)(c.Width * 0.45f - 7) / 6 + 1, 1, 4), beat = (int)(t * 24) & 3;
            // Where it comes down: beside the mouth, no farther on than a quarter of it.
            float down = Math.Clamp((mouthX * toX + mouthY * toY) / c.Size, 0, 0.25f) * c.Size;
            if (t < holds + 0.06f)
                for (int i = 0; i < 5; i++)
                {
                    (float X, float Y) Air(float s) => (mouthX * (1 - s) * (1 - s) + toX * down * (1 - (1 - s) * (1 - s)), mouthY * (1 - s * s) + toY * down * s * s);
                    var (x0, y0) = Air(i / 5f);
                    var (x1, y1) = Air((i + 1) / 5f);
                    if ((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0) < 4) break;
                    Put(o, FxShape.Gush, FxRamp.Lake, 24, beat + 4 * Math.Min(thick - 1, i), (x0 + x1) / 2, (y0 + y1) / 2, 1 - U(t, holds - 0.06f, holds + 0.06f), (float)(Math.Atan2(y1 - y0, x1 - x0) * 180 / Math.PI));
                }
            // Teal foam outside, and in it the lake's own dark.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    float s0 = i / (float)n, d = (i + 0.5f) / n * c.Size;
                    if (s0 > front || (i + 1f) / n <= back) continue;
                    Put(o, FxShape.Gush, pass == 0 ? FxRamp.Lake : FxRamp.Blackwater, 32, beat + 4 * (pass == 0 ? thick : Math.Max(0, thick - 2)), toX * d, toY * d, pass == 0 ? 0.9f : 1, c.Dir);
                }
            // What winds is the light inside it, short of its edges and in broken lengths.
            for (int i = 0; i < n; i += 2)
            {
                float d = (i + (t * 7) % 2) / n * c.Size, swing = c.Width * 0.15f;
                if (d > front * c.Size || d < back * c.Size || d > c.Size - 10) continue;
                float off = swing * Sin(d * 3.4f + t * 500), slope = (float)(Math.Atan(swing * 0.059f * Cos(d * 3.4f + t * 500)) * 180 / Math.PI);
                Put(o, FxShape.Streak, FxRamp.Lake, 18, 1, toX * d - toY * off, toY * d + toX * off, 0.75f, c.Dir + slope);
            }
            for (int i = 0; i < 12 && t < 0.42f; i++)
            {
                // Foam at both sides runs the way it is shot.
                int side = i % 2 == 0 ? 1 : -1;
                float d = (Rnd(c.Seed, i, 1321) + t * 3.2f) % 1 * c.Size, off = side * c.Width * (0.3f + 0.12f * Rnd(c.Seed, i, 1322));
                if (d < front * c.Size && d > back * c.Size) Put(o, FxShape.Bead, FxRamp.Lake, Even(8 + 4 * Rnd(c.Seed, i, 1323)), i / 2 & 1, toX * d - toY * off, toY * d + toX * off, 0.85f, c.Dir + 6 * side);
            }
            // The one ring of its force is at its head.
            if (t < 0.13f) Put(o, FxShape.Ripple, FxRamp.Lake, Even(c.Width * (0.5f + 0.5f * front)), 0, toX * front * c.Size, toY * front * c.Size, 1 - U(t, 0.08f, 0.13f));
            if (front >= 1)
            {
                float u = U(t, runs, life);
                HydraCrown(o, FxRamp.Lake, toX * c.Size, toY * c.Size, Even(c.Width * 1.05f), u);
                Put(o, FxShape.Ripple, FxRamp.Lake, Even(c.Width * (0.7f + 1.1f * u)), u < 0.5f ? 0 : 1, toX * c.Size, toY * c.Size, 1 - u, 0, true);
            }
            FxLayers.Light(o, FxRamp.Lake, Math.Min(110, c.Width * 1.8f), 0.55f * (1 - U(t, 0.12f, 0.36f)), toX * c.Size * 0.5f, toY * c.Size * 0.5f, t < 0.07f ? 3 : 1);
            return life;
        }

        // The groove a jet left from one end of its line to the other, full of water, drying.
        static float HydraGouge(in BossContext c, float t, List<FxStamp> o)
        {
            float gone = t / HydraStays, fade = Math.Min(1, 3 * (1 - gone));
            int dry = HydraDried(gone), rows = c.Width > 60 ? 2 : 1;
            for (int row = 0; row < rows; row++)
            {
                float off = rows == 1 ? 0 : (row - 0.5f) * c.Width * 0.34f, from = c.Size * (0.12f + 0.05f * row);
                for (float d = from + 16; d < c.Size; d += 32)
                    Put(o, FxShape.Furrow, FxRamp.Lake, 32, ((c.Seed + row) & 1) + 2 * dry, Cos(c.Dir) * d - Sin(c.Dir) * off, Sin(c.Dir) * d + Cos(c.Dir) * off, fade, c.Dir, true);
            }
            for (int i = 0; i < 5; i++)
            {
                float d = c.Size * (0.25f + 0.17f * i), off = (Rnd(c.Seed, i, 1331) - 0.5f) * c.Width * 0.7f;
                Put(o, FxShape.Slick, FxRamp.Lake, Even(c.Width * (0.45f + 0.3f * Rnd(c.Seed, i, 1332))), (i & 3) + 4 * dry, Cos(c.Dir) * d - Sin(c.Dir) * off, Sin(c.Dir) * d + Cos(c.Dir) * off, 0.75f * fade, 0, true);
                HydraStill(o, c.Seed + i, i, t, gone, 5, Cos(c.Dir) * d, Sin(c.Dir) * d);
            }
            // Deepest where it stopped.
            Put(o, FxShape.Slick, FxRamp.Lake, Even(c.Width * 0.95f), (c.Seed & 3) + 4 * dry, Cos(c.Dir) * c.Size * 0.97f, Sin(c.Dir) * c.Size * 0.97f, fade, 0, true);
            return HydraStays;
        }

        // ---- the black rain ----

        // A pillar of black water: come down out of the dark (Count 0), or stood up out of what is lying there (1), or only what is thrown up
        // about something else that stands there (2: a neck).
        static float HydraColumn(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Big ? 1.1f : 0.85f, tall = c.Big ? 230 : c.Count == 0 ? 190 : 150;
            int wide = Even(Math.Min(c.Big ? 84 : 56, c.Size * 0.62f)), beat = (int)(t * 16) & 3;
            float top, foot;
            if (c.Count == 0)
            {
                // It strikes at once; its tail comes down after it.
                foot = 0;
                top = tall * (1 - U(t, 0.14f, life * 0.62f) * U(t, 0.14f, life * 0.62f));
            }
            else
            {
                float up = Out(U(t, 0, 0.16f)), fall = U(t, 0.34f, life * 0.8f);
                (foot, top) = (0, tall * up * (1 - fall * fall));
            }
            bool rain = c.Count == 0 && !c.Big;
            for (float d = foot + 14; c.Count != 2 && d < top; d += 28)
            {
                bool head = d + 28 >= top;
                if (head && c.Count == 1)
                {
                    // Its top is not one lid: streams of it, each as high as it got, going to drops from the outside in.
                    float over = U(t, 0.16f, life * 0.75f);
                    for (int k = -2; k <= 2; k++)
                    {
                        float off = k * wide * 0.23f, high = Math.Min(d, top) + (k == 0 ? 12 : 9 * Rnd(c.Seed, k + 2, 1346) - 7 * Math.Abs(k)) - 26 * over * Math.Abs(k), left = 1 - U(over, 0.75f - 0.25f * Math.Abs(k), 1.05f - 0.25f * Math.Abs(k));
                        if (left > 0) Put(o, FxShape.Column, FxRamp.Blackwater, Even(wide * (k == 0 ? 0.42f : 0.32f)), 4 + ((beat + k + 4) & 3), off, high, left);
                        if (k != 0 && over > 0.2f) Put(o, FxShape.Bead, FxRamp.Lake, 8, k & 1, off * (1 + 0.9f * over), high + 16 + 14 * Sin(180 * over), 1 - over, k > 0 ? 60 : 120);
                    }
                    continue;
                }
                Put(o, FxShape.Column, FxRamp.Blackwater, wide, (head ? 8 : 0) + (c.Count == 0 ? beat : 3 - beat), 0, Math.Min(d, top), 1);
            }
            if (rain)
                // Rain, not a burst: thin lines of it coming down about the big one.
                for (int i = 0; i < 8; i++)
                {
                    float a = 45 * i + 40 * Rnd(c.Seed, i, 1347), far = c.Size * (0.45f + 0.45f * Rnd(c.Seed, i, 1348)), u = U(t, 0.02f * i, 0.02f * i + 0.3f);
                    if (u > 0 && u < 1) Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Lake : FxRamp.Blackwater, 40, 1, Cos(a) * far * (1.2f - 0.2f * u), Sin(a) * far + 110 * (1 - u) + 20, 0.9f * (1 - u * u), -90 - 6 * Cos(a));
                }
            // The foam about it goes before the pillar does.
            float s = U(t, 0, rain ? 0.34f : c.Big ? 0.5f : 0.42f), ring = U(t, 0.02f, rain ? 0.8f : 0.6f);
            HydraCrown(o, FxRamp.Lake, 0, -5, Even(Math.Min(c.Big ? 190 : 120, c.Size * (rain ? 0.8f : 1.35f))), s);
            foreach (int side in Sides) if (t > 0.07f && !rain) HydraCrown(o, FxRamp.Lake, side * c.Size * 0.6f, -2, Even(c.Size * 0.42f), U(t, 0.07f, 0.4f));
            for (int k = 0; k < (rain ? 3 : 2); k++)
            {
                float u = U(ring, 0.18f * k, 1);
                if (u > 0 && u < 1) Put(o, FxShape.Ripple, FxRamp.Lake, Even(c.Size * (0.6f + 1.4f * Out(u))), u < 0.4f ? 0 : u < 0.7f ? 1 : 2, 0, 0, 1 - u, 0, true);
            }
            int drops = c.Big ? 26 : rain ? 7 : 14;
            for (int i = 0; i < drops; i++)
            {
                float u = (t - 0.02f - 0.1f * Rnd(c.Seed, i, 1341)) / (0.4f + 0.15f * Rnd(c.Seed, i, 1342));
                if (u > 0 && u < 1) HydraDrop(o, i % 3 == 0 ? FxRamp.Lake : FxRamp.Blackwater, 0, 6, 360f * i / drops, c.Size * (0.7f + 0.5f * Rnd(c.Seed, i, 1343)), 16 + 22 * Rnd(c.Seed, i, 1344), 9 + 6 * Rnd(c.Seed, i, 1345), u, i);
            }
            // At the foot, and gone from there by the time its front is out (HydraRings carries it on).
            FxLayers.Light(o, FxRamp.Lake, Math.Min(c.Big ? 130 : 190, c.Size * 2), 0.9f * (1 - U(t, 0.1f, c.Big ? 0.34f : 0.6f)), 0, 10, t < 0.08f ? 3 : 1);
            return life;
        }

        // Black water lying in a round, rain still pricking it. Progress over one: how long it lies (a mark that will go
        // off again), else three seconds.
        static float HydraPool(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Progress > 1 ? c.Progress : HydraStays, gone = t / life, fade = Math.Min(1, 3 * (1 - gone));
            int n = c.Size > 90 ? 12 : c.Size > 60 ? 8 : 6, dry = c.Progress > 1 ? 0 : HydraDried(gone);
            float grown = 0.5f + 0.5f * Out(U(t, 0, 0.25f));
            for (int i = 0; i < 2 * n; i++)
            {
                // Their rims first, then the water over those that lie inside it: one pool, not a heap of them.
                float a = (i % n) * 137.5f + c.Seed * 40, far = c.Size * 0.78f * (float)Math.Sqrt((i % n + 0.3f) / n) * grown, wide = c.Size * (c.Size > 90 ? 0.86f : 1) * (1 - 0.12f * dry);
                bool over = i >= n;
                Put(o, FxShape.Slick, FxRamp.Blackwater, Even(wide * (over ? 0.9f : 1)), (i & 3) + (over ? 12 : 4 * Math.Min(1, dry)), Cos(a) * far, Sin(a) * far, (over ? 0.75f : 0.9f) * fade, 0, true);
            }
            for (int i = 0; i < (c.Size > 90 ? 7 : 4); i++) HydraStill(o, c.Seed, i, t, gone, c.Size * 0.8f);
            return life;
        }

        // The lake breaking over a back that goes down into it or comes up through it: white water heaped along Dir, Size
        // half its length, Width how far it spreads aside (flat on the floor already). Big: it comes up, and throws more.
        static float HydraFroth(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.62f;
            int n = Math.Clamp((int)(c.Size / 9), 2, 9);
            for (int i = 0; i < n; i++)
            {
                float own = 0.16f * Rnd(c.Seed, i, 1601), u = (t - own) / (life - own);
                if (u <= 0 || u >= 1) continue;
                float along = c.Size * (2 * (i + Rnd(c.Seed, i, 1605)) / n - 1), aside = c.Width * (2 * Rnd(c.Seed, i, 1602) - 1);
                float x = Cos(c.Dir) * along - Sin(c.Dir) * aside * 1.7f, y = 0.62f * Sin(c.Dir) * along + aside * 0.62f;
                HydraCrown(o, FxRamp.Lake, x, y, Even((c.Big ? 24 : 16) + (c.Big ? 26 : 20) * Rnd(c.Seed, i, 1603)), u);
                if (i % 2 == 0) Put(o, FxShape.Ripple, FxRamp.Lake, Even(24 + 60 * Out(u)), u < 0.4f ? 0 : u < 0.7f ? 1 : 2, x, y, 0.9f * (1 - u), 0, true);
                if (c.Big || i % 2 == 1) HydraDrop(o, FxRamp.Lake, x, y + 4, 360 * Rnd(c.Seed, i, 1604), 26, c.Big ? 22 : 12, 9, u, i);
            }
            return life;
        }

        // Something of it falling: its shade closing on the floor, a drop drawn out black above it. A loop.
        static void HydraDropping(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), size = Math.Min(46, c.Size * (c.Big ? 0.9f : 0.62f));
            Put(o, FxShape.Shadow, FxRamp.Blackwater, Even(c.Size * (0.4f + 0.7f * p)), 0, 0, 0, 0.35f + 0.5f * p, 0, true);
            float high = 210 * (1 - p * p);
            if (p > 0.25f)
            {
                Put(o, FxShape.Bead, FxRamp.Blackwater, Even(size * 1.3f), 2, 0, high + size * 0.5f, Math.Min(1, 5 * (p - 0.25f)), -90);
                // Light down one side of it, and the same light on the floor where it will be.
                Put(o, FxShape.Bead, FxRamp.Lake, Even(size * 0.45f), 0, size * 0.22f, high + size * 0.95f, Math.Min(1, 5 * (p - 0.25f)), -90);
                Put(o, FxShape.Streak, FxRamp.Lake, Even(size * 0.95f), 2, -size * 0.2f, high + size * 0.55f, Math.Min(1, 5 * (p - 0.25f)), -90);
                Put(o, FxShape.Ripple, FxRamp.Lake, Even(10 + 8 * p), 0, 0, 0, 0.95f, 0, true);
            }
            for (int i = 0; i < 7; i++)
            {
                // What runs ahead of it, leaning in to the middle of its own round.
                float own = 0.42f, u = (t / own + Rnd(c.Seed, i, 1351)) % 1, a = 360 * Rnd(c.Seed, i + (int)(t / own) * 7, 1352), far = c.Size * 0.85f * (float)Math.Sqrt(Rnd(c.Seed, i, 1353)), x = Cos(a) * far, y = Sin(a) * far;
                if (Rnd(c.Seed, i, 1354) > 0.3f + p) continue;
                if (u < 0.5f) Put(o, FxShape.Bead, FxRamp.Blackwater, Even(8 + 5 * p), 0, x * (1.9f - 1.8f * u), y + 90 * (0.5f - u), Math.Min(1, 4 * u), -90 - 18 * Cos(a) * far / Math.Max(1, c.Size));
                else Put(o, FxShape.Ripple, FxRamp.Lake, Even(6 + 30 * (u - 0.5f)), u < 0.75f ? 0 : 1, x, y, 2 * (1 - u), 0, true);
            }
        }

        // ---- necks and tail ----

        // The print of wet scales over what a neck was dragged through: across a fan (Inner's sign the way it went), along a
        // band, or round a ring.
        static float HydraScales(in BossContext c, float t, List<FxStamp> o)
        {
            float gone = t / HydraStays, fade = Math.Min(1, 3 * (1 - gone));
            int dry = HydraDried(gone), size = c.Form == HazardForm.Band ? 56 : c.Size > 200 ? 72 : 56, sign = c.Dir < 0 ? -1 : 1;
            // How much of it is down yet: it prints as it goes.
            float laid = U(t, 0, 0.24f);
            if (c.Form == HazardForm.Band)
            {
                for (float d = size * 0.6f; d < c.Size; d += size * 0.86f)
                    if (d / c.Size <= laid + 0.05f) Put(o, FxShape.Scales, FxRamp.Lake, size, dry, Cos(c.Dir) * d, Sin(c.Dir) * d, fade, c.Dir, true);
            }
            else
            {
                float span = c.Form == HazardForm.Cone ? c.Width : 360, near = c.Form == HazardForm.Cone ? 34 : c.Inner + size * 0.3f, step = c.Form == HazardForm.Cone ? size * 0.72f : size * 0.95f;
                int way = c.Count < 0 ? -1 : 1, row = 0;
                for (float r = near; r < c.Size - size * 0.1f && o.Count < 58; r += step, row++)
                {
                    int n = Math.Max(1, (int)(r * span * Math.PI / 180 / (size * (span < 360 ? 1f : 1.25f))));
                    for (int i = 0; i < n; i++)
                    {
                        float s = (i + 0.5f) / n;
                        if (s > laid + 0.05f) break;
                        // Not every length of it touched.
                        if (Rnd(c.Seed, i + row * 31, 1361) < 0.14f) continue;
                        float a = c.Dir + way * span * (s - 0.5f);
                        Put(o, FxShape.Scales, FxRamp.Lake, size, dry, Cos(a) * r, Sin(a) * r, fade * 0.95f, a + 90 * way, true);
                    }
                }
            }
            for (int i = 0; i < 4; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, 4, 1365);
                var (x, y, _) = SurgeAt(c, along, across);
                HydraStill(o, c.Seed + i, i, t, gone, 12, x, y);
            }
            return HydraStays;
        }

        // The neck going round over the fan: the water it shoves before it, standing up along the whole of it, and thrown off
        // the end. Count's sign the way it goes.
        static float HydraSweep(in BossContext c, float t, List<FxStamp> o)
        {
            const float goes = 0.26f, life = 0.72f;
            int way = c.Count < 0 ? -1 : 1;
            float u = U(t, 0, goes), done = U(t, goes, life), at = c.Dir + way * c.Width * (u * (2 - u) - 0.5f);
            int rows = Math.Max(3, (int)(c.Size / 46));
            for (int k = 0; k < 3; k++)
            {
                // Itself, and where it was a moment ago.
                float lag = u < 1 ? k * 13 * (1 - 0.5f * u) : k * 13 * 0.5f, a = at - way * lag, alpha = (k == 0 ? 1 : k == 1 ? 0.6f : 0.3f) * (1 - done);
                if (Math.Abs(a - c.Dir) > c.Width / 2 + 2 || alpha < 0.05f) continue;
                for (int i = 0; i < rows; i++)
                {
                    float r = c.Size * (i + 0.6f) / rows, trail = way * 7 * (1 - (i + 1f) / rows);
                    Put(o, FxShape.Crest, k == 0 ? FxRamp.Lake : FxRamp.Blackwater, 52, (i + (int)(t * 18)) & 3, Cos(a + trail) * r, Sin(a + trail) * r + 4 + 5 * done, alpha, a + trail + 90 * way);
                }
            }
            // Three black flows out of its root, that come together farther out. Thin at both ends, or they end square.
            for (int i = 0; i < 9 && done < 0.5f; i++)
            {
                int flow = i % 3 - 1;
                float r = 20 + 24 * (i / 3), a = at - way * 5 + flow * 15 * (1 - i / 3 * 0.42f);
                if (Math.Abs(a - c.Dir) < c.Width / 2) Put(o, FxShape.Gush, FxRamp.Blackwater, Even((i / 3 == 1 ? 28 : 18) * (1 - done)), ((int)(t * 18) + i & 3) + 4, Cos(a) * r, Sin(a) * r, 0.9f * (1 - 2 * done), a - flow * 14);
            }
            // The one long white line along its front, unbroken from her to the rim.
            if (done < 0.7f)
                for (float r = 16; r < c.Size - 8; r += 17)
                {
                    float trail = way * 7 * (1 - r / c.Size), a = at + trail + way * 1.5f;
                    if (Math.Abs(a - c.Dir) < c.Width / 2) Put(o, FxShape.Streak, FxRamp.Lake, 26, 3, Cos(a) * r, Sin(a) * r + 5, 1 - done / 0.7f, a - way * 6);
                }
            for (int i = 0; i < 16; i++)
            {
                float s = (i + 0.5f) / 16, leaves = goes * (1 - (float)Math.Sqrt(1 - s)), v = (t - leaves) / (0.35f + 0.15f * Rnd(c.Seed, i, 1371));
                if (v < 0 || v >= 1) continue;
                float a = c.Dir + way * c.Width * (s - 0.5f), r = c.Size * (0.45f + 0.5f * Rnd(c.Seed, i, 1372));
                HydraDrop(o, FxRamp.Lake, Cos(a) * r, Sin(a) * r, a + 70 * way, 38, 14, 11 - 6 * v, v, i);
            }
            FxLayers.Light(o, FxRamp.Lake, 150, 0.8f * (1 - done), Cos(at) * c.Size * 0.6f, Sin(at) * c.Size * 0.6f, t < 0.07f ? 3 : 1);
            return life;
        }

        // ---- under the water ----

        // Where something of it is coming up: the floor boiling over its shape, its eyes opening as it nears. Count 0 a head,
        // 1 all of it, 2 only the water. A loop.
        static void HydraWell(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            Put(o, FxShape.Slick, FxRamp.Blackwater, Even(c.Size * (0.9f + 1.0f * p)), (int)(t * 3) & 3, 0, 0, 0.55f + 0.4f * p, 0, true);
            if (c.Count < 2)
            {
                float size = c.Size * (c.Count == 1 ? 1.5f : 1.1f) * (0.55f + 0.45f * p), sway = 4 * (1 - p) * Sin(t * 200);
                Put(o, FxShape.Murk, FxRamp.Blackwater, Even(size), (c.Count == 1 ? 1 : 0) + (p > 0.55f ? 2 : 0), sway, 2 * Sin(t * 140), 0.4f + 0.6f * p, c.Dir, true);
            }
            int n = c.Size > 100 ? 14 : 9;
            for (int i = 0; i < n; i++)
            {
                // At one rate: the time given is the whole session's, and a rate that changed would throw it about.
                float own = 0.5f, v = t / own + Rnd(c.Seed, i, 1381);
                int round = (int)v;
                v -= round;
                if (Rnd(c.Seed, i + round * 13, 1382) > 0.35f + 0.65f * p) continue;
                float a = 360 * Rnd(c.Seed, i + round * 13, 1383), far = c.Size * 0.92f * (float)Math.Sqrt(Rnd(c.Seed, i + round * 13, 1384)), x = Cos(a) * far, y = Sin(a) * far;
                if (i % 3 == 0 && p > 0.5f) HydraCrown(o, FxRamp.Lake, x, y, Even(12 + 14 * p), v);
                else Put(o, FxShape.Ripple, FxRamp.Lake, Even(8 + 22 * v), v < 0.4f ? 0 : v < 0.7f ? 1 : 2, x, y, 1 - v, 0, true);
            }
        }

        // Its lake let go in a round: a front of it running out from Inner to Size (Count 1: in, from Size to Inner).
        static float HydraRings(in BossContext c, float t, List<FxStamp> o)
        {
            float runs = c.Big ? 0.42f : 0.34f, life = runs + 0.34f, u = Out(U(t, 0, runs)), done = U(t, runs, life);
            bool inward = c.Count == 1;
            for (int k = 0; k < 2; k++)
            {
                float s = Math.Clamp(u - 0.22f * k, 0, 1), r = inward ? c.Size + (c.Inner - c.Size) * s : c.Inner + (c.Size - c.Inner) * s, alpha = (k == 0 ? 1 : 0.5f) * (1 - done);
                if (alpha < 0.05f || (k == 1 && u < 0.24f)) continue;
                int n = Math.Clamp((int)(r * 6.283f / (k == 0 ? 42 : 64)), 8, k == 0 ? 42 : 20);
                for (int i = 0; i < n; i++)
                {
                    float a = 360f * (i + 0.5f * k) / n + c.Seed * 11;
                    Put(o, FxShape.Crest, k == 0 ? FxRamp.Lake : FxRamp.Blackwater, r * 6.283f / n > 54 ? 64 : 52, (i + (int)(t * 14)) & 3, Cos(a) * r, Sin(a) * r + 3, alpha, inward ? a + 180 : a);
                }
            }
            for (int i = 0; i < 10 && o.Count < 70; i++)
            {
                float v = (t - runs * 0.6f) / 0.4f, a = 36 * i + 360 * Rnd(c.Seed, i, 1391) / 10;
                if (v > 0 && v < 1) HydraDrop(o, FxRamp.Lake, Cos(a) * c.Size * 0.8f, Sin(a) * c.Size * 0.8f, inward ? a + 180 : a, 30, 16, 11, v, i);
            }
            FxLayers.Light(o, FxRamp.Lake, 190, 0.8f * (1 - done), 0, 0, t < 0.07f ? 3 : 1);
            return life;
        }

        // ---- the rope ----

        // Three strands laid along the band, wide of one another at first and drawing up tight: what its necks are doing in
        // the air, told on the floor. A loop.
        static void HydraBraiding(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            // All of the breadth is struck, not the strands: just before, a thin sheet of water closes the gaps between them.
            float film = U(p, 0.7f, 0.95f);
            for (int i = 0; i < 12 && film > 0; i++)
            {
                float d = c.Size * (i / 2 + 0.5f) / 6, off = (i % 2 == 0 ? 0.25f : -0.25f) * c.Width;
                Put(o, FxShape.Slick, FxRamp.Lake, Even(c.Width * 0.62f), (i & 3) + 12, Cos(c.Dir) * d - Sin(c.Dir) * off, Sin(c.Dir) * d + Cos(c.Dir) * off, 0.7f * film, 0, true);
            }
            HydraStrands(o, c, p, FxShape.Gush, FxRamp.Lake, 32, ((int)(t * 12) & 3) + (c.Width > 80 ? 8 : 4), 0.4f + 0.6f * p, 0.95f - 0.45f * p * p, 0.8f + 1.3f * p, false);
            FxLayers.Light(o, FxRamp.Lake, 120, 0.4f * p, Cos(c.Dir) * c.Size * 0.5f, Sin(c.Dir) * c.Size * 0.5f, 2);
        }

        // Three strands over and under: how far along they have come, how wide they swing (a share of half the breadth) and how
        // many turns there are in the length. Their ends are turned in, short of the band's.
        static void HydraStrands(List<FxStamp> o, in BossContext c, float come, FxShape shape, FxRamp ramp, int size, int frame, float alpha, float swing, float turns, bool ground)
        {
            int n = Math.Clamp((int)(c.Size / (size * (ground ? 0.8f : 0.72f))), 4, ground ? 18 : 14);
            for (int i = 0; i < n; i++)
            {
                float s = (i + 0.5f) / n;
                if (s > come * 1.15f) break;
                float ends = Math.Min(1, Math.Min(s, 1 - s) * 6), curl = 0.25f + 0.75f * ends, d = (0.02f + 0.96f * s) * c.Size;
                // The one behind first.
                for (int depth = 0; depth < 3; depth++)
                    for (int k = 0; k < 3; k++)
                    {
                        float turn = 360 * (s * turns + k / 3f), near = Cos(turn + 90);
                        if ((near < -0.4f ? 0 : near < 0.45f ? 1 : 2) != depth) continue;
                        float off = Sin(turn) * swing * curl * c.Width * 0.42f, slope = Cos(turn) * swing * curl * c.Width * 0.42f * turns * 6.283f / c.Size;
                        float x = Cos(c.Dir) * d - Sin(c.Dir) * off, y = Sin(c.Dir) * d + Cos(c.Dir) * off, way = c.Dir + (float)(Math.Atan(slope) * 180 / Math.PI) + (s > 0.9f ? -30 * Math.Sign(off) : s < 0.1f ? 30 * Math.Sign(off) : 0);
                        // Where it goes under another its white thread is broken off: there it is only dark water.
                        bool under = !ground && depth == 0;
                        // Longer where it runs steep, or it comes apart there.
                        int len = ground ? size : size + 6 * Math.Clamp((int)(slope * slope * 3), 0, 2);
                        Put(o, shape, under ? FxRamp.Blackwater : ramp, len, frame, x, y, alpha * (0.72f + 0.28f * near), way, ground);
                        // A dark core in each, that shows the way it turns.
                        if (!ground && !under && i % 2 == k % 2) Put(o, shape, FxRamp.Blackwater, len, frame & 3, x, y, alpha * 0.9f, way);
                    }
            }
        }

        // The rope brought down: the floor's water thrown out on both sides of it from one end to the other.
        static float HydraRopeHit(in BossContext c, float t, List<FxStamp> o)
        {
            const float runs = 0.1f, life = 0.75f;
            int n = Math.Max(5, (int)(c.Size / 40));
            // The first light is where the strands cross, and parts from there to both sides.
            for (int i = 0; i < 6 && t < 0.2f; i++)
            {
                float d = c.Size * (i + 0.5f) / 6, off = c.Width * 0.42f * Out(U(t, 0.03f, 0.2f));
                foreach (int side in Sides) Put(o, FxShape.Streak, FxRamp.Lake, 30, 3, Cos(c.Dir) * d - Sin(c.Dir) * side * off, Sin(c.Dir) * d + Cos(c.Dir) * side * off, 1 - U(t, 0.12f, 0.2f), c.Dir + 90 * side);
            }
            for (int i = 0; i < n; i++)
            {
                foreach (int side in Sides)
                {
                    // Their tops are not opposite each other, nor evenly apart.
                    float s = Math.Clamp((i + 0.5f + 0.7f * (Rnd(c.Seed, i * 2 + (side + 1) / 2, 1404) - 0.5f)) / n, 0.04f, 0.95f), u = (t - runs * s) / (0.38f + 0.14f * Rnd(c.Seed, i * 2 + (side + 1) / 2, 1405));
                    if (u < 0 || u >= 1) continue;
                    float off = side * c.Width * (0.1f + 0.45f * Out(u)), d = s * c.Size;
                    Put(o, FxShape.Crest, FxRamp.Lake, 52, (i + (int)(t * 16)) & 3, Cos(c.Dir) * d - Sin(c.Dir) * off, Sin(c.Dir) * d + Cos(c.Dir) * off + 14 * Sin(180 * u), Math.Min(1, 2.2f * (1 - u)), c.Dir + 90 * side);
                }
            }
            // The lash of it ends hardest.
            float e = U(t, runs, life), ex = Cos(c.Dir) * c.Size * 0.93f, ey = Sin(c.Dir) * c.Size * 0.93f;
            if (e > 0 && e < 1)
            {
                HydraCrown(o, FxRamp.Lake, ex, ey, Even(c.Width * 0.95f), e);
                Put(o, FxShape.Ripple, FxRamp.Lake, Even(c.Width * (0.6f + 1.1f * Out(e))), e < 0.4f ? 0 : e < 0.7f ? 1 : 2, ex, ey, 1 - e, 0, true);
            }
            for (int i = 0; i < 20; i++)
            {
                float s = Rnd(c.Seed, i, 1401), u = (t - runs * s) / (0.45f + 0.2f * Rnd(c.Seed, i, 1402));
                if (u > 0 && u < 1) HydraDrop(o, i % 3 == 0 ? FxRamp.Blackwater : FxRamp.Lake, Cos(c.Dir) * s * c.Size, Sin(c.Dir) * s * c.Size, c.Dir + (i % 2 == 0 ? 90 : -90) + 30 * (Rnd(c.Seed, i, 1403) - 0.5f), c.Width * 0.8f, 18, 11, u, i);
            }
            FxLayers.Light(o, FxRamp.Lake, 120, 0.8f * (1 - U(t, 0.08f, 0.4f)), Cos(c.Dir) * c.Size * 0.6f, Sin(c.Dir) * c.Size * 0.6f, t < 0.08f ? 3 : 1);
            return life;
        }

        // What it left: a plait of scales pressed in the floor, a groove down its middle.
        static float HydraRopeFell(in BossContext c, float t, List<FxStamp> o)
        {
            float gone = t / HydraStays, fade = Math.Min(1, 3 * (1 - gone));
            int dry = HydraDried(gone);
            for (float d = 24; d < c.Size && o.Count < 14; d += 32) Put(o, FxShape.Furrow, FxRamp.Lake, 32, (c.Seed & 1) + 2 * dry, Cos(c.Dir) * d, Sin(c.Dir) * d, 0.9f * fade, c.Dir, true);
            HydraStrands(o, c, 1, FxShape.Scales, FxRamp.Lake, 40, dry, fade, 0.72f, 1.6f, true);
            for (int i = 0; i < 3; i++) HydraStill(o, c.Seed, i, t, gone, 20, Cos(c.Dir) * c.Size * (0.3f + 0.25f * i), Sin(c.Dir) * c.Size * (0.3f + 0.25f * i));
            return HydraStays;
        }

        // ---- the quarrel ----

        // Water drawn in along a road of it, back to where the three pull from (the band's start). A loop.
        static void HydraTugging(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            for (int i = 0; i < 20; i++)
            {
                float own = 0.75f, u = (t / own + i / 20f) % 1, d = c.Size * (1 - u), off = c.Width * 0.36f * Sin(i * 137) * (0.4f + 0.6f * (1 - u));
                Put(o, FxShape.Gush, FxRamp.Lake, 32, (((int)(t * 14) + i) & 3) + (i % 3 == 0 ? 4 : 0), Cos(c.Dir) * d - Sin(c.Dir) * off, Sin(c.Dir) * d + Cos(c.Dir) * off, Math.Min(1, 5 * u) * Math.Min(1, 5 * (1 - u)) * (0.35f + 0.6f * p), c.Dir + 180, true);
            }
            for (int i = 0; i < 4; i++)
            {
                float u = (t * 1.6f + i * 0.25f) % 1, d = c.Size * (0.2f + 0.22f * i);
                Put(o, FxShape.Ripple, FxRamp.Lake, Even(10 + 20 * (1 - u)), u < 0.5f ? 1 : 0, Cos(c.Dir) * d, Sin(c.Dir) * d, u * p, 0, true);
            }
        }

        // Pulled out from under: the road's water torn loose at its far end and gone back up it in one rope.
        static float HydraTug(in BossContext c, float t, List<FxStamp> o)
        {
            const float goes = 0.22f, life = 0.62f;
            float u = U(t, 0, goes), tail = 1 - u * u;
            for (int i = 0; i < 14; i++)
            {
                float d = c.Size * (i + 0.5f) / 14;
                if (d > c.Size * tail) break;
                // Its light is broken along the way it runs; it is whole only where another road crosses (Inner).
                bool lit = c.Inner > 0 && Math.Abs(d - c.Inner) < c.Width * 0.6f || (i + (int)(t * 20)) % 3 == 0;
                foreach (int side in Sides) Put(o, FxShape.Gush, lit ? FxRamp.Lake : FxRamp.Blackwater, 32, (((int)(t * 20) + i) & 3) + (side == 1 ? 4 : 0), Cos(c.Dir) * d - Sin(c.Dir) * side * c.Width * 0.14f, Sin(c.Dir) * d + Cos(c.Dir) * side * c.Width * 0.14f + 3, 1, c.Dir + 180);
            }
            if (u < 1) Put(o, FxShape.Crest, FxRamp.Lake, Even(Math.Min(72, c.Width * 1.15f)), (int)(t * 20) & 3, Cos(c.Dir) * c.Size * tail, Sin(c.Dir) * c.Size * tail + 4, 1, c.Dir + 180);
            for (int i = 0; i < 12; i++)
            {
                float s = 1 - (i + 0.5f) / 12, v = (t - goes * (float)Math.Sqrt(1 - s)) / 0.4f;
                if (v > 0 && v < 1) HydraDrop(o, FxRamp.Lake, Cos(c.Dir) * s * c.Size, Sin(c.Dir) * s * c.Size, c.Dir + 180 + 40 * (Rnd(c.Seed, i, 1411) - 0.5f), 40, 14, 11, v, i);
            }
            float h = U(t, goes, life);
            if (h > 0 && h < 1) HydraCrown(o, FxRamp.Lake, 0, 0, Even(c.Width * 1.1f), h);
            FxLayers.Light(o, FxRamp.Lake, 130, 0.8f * (1 - U(t, 0.2f, 0.6f)), Cos(c.Dir) * c.Size * tail * 0.6f, Sin(c.Dir) * c.Size * tail * 0.6f, t < 0.07f ? 3 : 1);
            return life;
        }

        // ---- its mouths ----

        // Water drawn up into an open mouth, round it and in. Size how far off it comes from. A loop.
        static void HydraMaw(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            for (int i = 0; i < 12; i++)
            {
                float own = 0.45f, u = (t / own + Rnd(c.Seed, i, 1421)) % 1, r = c.Size * (1 - u) * (1 - u), a = 360f * i / 12 + 200 * u;
                if (Rnd(c.Seed, i, 1422) > 0.3f + 0.8f * p) continue;
                Put(o, FxShape.Bead, i % 3 == 0 ? FxRamp.Blackwater : FxRamp.Lake, Even(6 + 5 * p), 0, Cos(a) * r, Sin(a) * r * 0.8f, Math.Min(1, 3 * u), a + 180 + 50 * (1 - u));
            }
            int swell = Even(6 + 12 * p);
            Put(o, FxShape.Crown, FxRamp.Lake, swell + 4, 1 + ((int)(t * 12) & 1), 0, swell * 0.3f, 0.5f + 0.5f * p);
            FxLayers.Light(o, FxRamp.Lake, 30 + 50 * p, 0.7f * p, 0, 0, 2);
        }

        // A head off: the cut across the neck, and the lake gone up out of it. Dir the way it was struck.
        static float HydraCut(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            if (t < 0.3f) Put(o, FxShape.Cut, FxRamp.Steel, Even(c.Size * 2.2f * Out(U(t, 0, 0.07f)) + 8), t < 0.1f ? 2 : t < 0.2f ? 5 : 9, 0, 0, 1 - U(t, 0.16f, 0.3f), c.Dir);
            float up = Out(U(t, 0.04f, 0.2f)) * (1 - U(t, 0.45f, 0.9f));
            for (float d = 12; d < 74 * up; d += 28) Put(o, FxShape.Column, FxRamp.Blackwater, Even(c.Size * 0.75f), (d + 28 >= 74 * up ? 4 : 0) + (3 - ((int)(t * 16) & 3)), 2 * Sin(t * 700), d, 1);
            for (int i = 0; i < 26; i++)
            {
                float u = (t - 0.03f - 0.35f * Rnd(c.Seed, i, 1431)) / (0.45f + 0.3f * Rnd(c.Seed, i, 1432));
                if (u > 0 && u < 1) HydraDrop(o, i % 2 == 0 ? FxRamp.Blackwater : FxRamp.Lake, 0, 4, 360 * Rnd(c.Seed, i, 1433), c.Size * (0.8f + 0.9f * Rnd(c.Seed, i, 1434)), 18 + 26 * Rnd(c.Seed, i, 1435), 9 + 7 * Rnd(c.Seed, i, 1436), u, i);
            }
            FxLayers.Shock(o, FxRamp.Lake, t, 0.02f, c.Size * 2);
            FxLayers.Light(o, FxRamp.Lake, 150, 1 - U(t, 0.1f, 0.8f), 0, 0, t < 0.08f ? 3 : 1);
            return life;
        }

        // And grown again: the water runs back up the neck and stands up as a head.
        static float HydraSprout(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.3f, comes = 0.55f;
            float u = U(t, 0, comes), s = U(t, comes, life);
            for (int i = 0; i < 14 && u < 1; i++)
            {
                float v = Math.Clamp(u * 1.4f - 0.4f * Rnd(c.Seed, i, 1441), 0, 1), a = 360f * i / 14 + 90 * v, r = c.Size * 1.8f * (1 - v);
                if (v > 0 && v < 1) Put(o, FxShape.Bead, i % 2 == 0 ? FxRamp.Lake : FxRamp.Blackwater, 14, 0, Cos(a) * r, Sin(a) * r * 0.6f, Math.Min(1, 4 * v), a + 150);
            }
            float high = 96 * Out(u) * (1 - s);
            for (float d = 12; d < high; d += 28) Put(o, FxShape.Column, FxRamp.Blackwater, Even(c.Size * 0.62f), (d + 28 >= high ? 4 : 0) + (3 - ((int)(t * 16) & 3)), 0, d, 1 - s * s);
            if (s > 0 && s < 1)
            {
                // Breaking off it, high up, teeth first.
                HydraCrown(o, FxRamp.Lake, 0, 60, Even(c.Size * 1.6f), s);
                for (int k = -1; k <= 1; k++) Put(o, FxShape.Fang, FxRamp.Lake, Even(c.Size * 0.6f), k < 0 ? 5 : 1, k * c.Size * (0.35f + 0.4f * s), 78 + 26 * Out(s), Math.Min(1, 2 * (1 - s)), 90 - 34 * k);
                for (int i = 0; i < 14; i++) HydraDrop(o, FxRamp.Lake, 0, 70, 360f * i / 14, c.Size * 1.5f, 16, 12, s, i);
            }
            Put(o, FxShape.Ripple, FxRamp.Lake, Even(c.Size * (2.4f - 1.4f * u + 2 * s)), s < 0.5f ? 0 : 1, 0, 0, s > 0 ? 1 - s : u, 0, true);
            FxLayers.Light(o, FxRamp.Lake, 140, u * (1 - s), 0, 50, 1);
            return life;
        }

        // ---- the lake itself ----

        // The middles of what the necks keep dry in the whirl that lands now (degrees), and where the lake is kept off as the
        // pillar comes down (pixels from the middle). Told just before the effect is put down.
        public static readonly List<float> HydraLees = new List<float>();
        public static readonly List<(float X, float Y)> HydraKept = new List<(float, float)>();

        static bool HydraInLee(in BossContext c, float a, float far)
        {
            if (far > c.Inner) return false;
            foreach (float lee in HydraLees)
            {
                float off = (a - lee) % 360;
                if (off > 180) off -= 360;
                if (off < -180) off += 360;
                if (Math.Abs(off) < c.Width / 2 + 1) return true;
            }
            return false;
        }

        // All of it goes round at once, the way of Count (1 left about): arms of it from the middle to the rim, each bent back,
        // that break on the necks and leave what is behind them (Width wide, Inner long) dry.
        static float HydraWhirl(in BossContext c, float t, List<FxStamp> o)
        {
            const float runs = 0.5f, life = 0.86f;
            const int arms = 4;
            int n = Math.Max(6, (int)(c.Size * 0.85f / 38));
            float u = Out(U(t, 0, runs)), done = U(t, runs * 0.8f, life);
            for (int arm = 0; arm < arms; arm++)
                for (int k = 0; k < n; k++)
                    for (int back = 0; back < 2; back++)
                    {
                        float far = c.Size * (0.12f + 0.85f * (k + 0.5f) / n), share = far / c.Size, a = arm * 360f / arms + c.Count * (150 * u - 40 * share - back * 1300 / (far + 40));
                        if (HydraInLee(c, a, far)) continue;
                        float alpha = (back == 0 ? 1 : 0.6f) * (1 - done) * Math.Min(1, 0.4f + 8 * t);
                        Put(o, FxShape.Crest, back == 0 ? FxRamp.Lake : FxRamp.Blackwater, 64, (arm + back + (int)(t * 14)) & 3, Cos(a) * far, Sin(a) * far, alpha, a + c.Count * (90 - (float)(Math.Atan(0.7f * share) * 180 / Math.PI)));
                    }
            // Where it breaks on a neck it stands up white.
            foreach (float lee in HydraLees)
                for (int i = 1; i <= 5; i++)
                {
                    float a = lee - c.Count * (c.Width / 2 + 5), far = c.Inner * i / 5.4f, v = (t - 0.04f * i) / 0.42f;
                    if (v > 0 && v < 1) HydraCrown(o, FxRamp.Lake, Cos(a) * far, Sin(a) * far, Even(c.Big ? 48 : 36), v);
                }
            for (int i = 0; i < 18; i++)
            {
                float v = (t - runs * 0.6f * Rnd(c.Seed, i, 1451)) / 0.42f;
                if (v < 0 || v >= 1) continue;
                float far = c.Size * (0.2f + 0.76f * Rnd(c.Seed, i, 1453)), a = 360 * Rnd(c.Seed, i, 1452) + c.Count * 60 * v;
                if (!HydraInLee(c, a, far)) HydraDrop(o, FxRamp.Lake, Cos(a) * far, Sin(a) * far, a + 70 * c.Count, 46, 20, 12, v, i);
            }
            FxLayers.Light(o, FxRamp.Lake, c.Big ? 260 : 190, 0.9f * (1 - done), 0, 0, t < 0.07f ? 3 : 1);
            return life;
        }

        // The lake thrown up over a wide round and come down again, but not on the stumps (HydraKept; Width how wide each).
        static float HydraPelt(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            int n = c.Big ? 46 : 36;
            for (int i = 0; i < n; i++)
            {
                (float along, float across) = SurgeSpot(c.Seed, i, n, 1471);
                float far = c.Size * 0.97f * (float)Math.Sqrt(along), x = Cos(across * 360) * far, y = Sin(across * 360) * far;
                bool kept = false;
                foreach (var (kx, ky) in HydraKept) kept |= (x - kx) * (x - kx) + (y - ky) * (y - ky) < (c.Width + 14) * (c.Width + 14);
                if (kept) continue;
                float at = 0.22f * Rnd(c.Seed, i, 1473), u = (t - at) / 0.48f;
                if (u < 0)
                {
                    if (t > at - 0.12f) Put(o, FxShape.Gush, FxRamp.Blackwater, 32, i & 3, x, y + 500 * (at - t) + 16, 1, -90);
                    continue;
                }
                if (u >= 1) continue;
                if (u < 0.35f) Put(o, FxShape.Column, FxRamp.Blackwater, 18, (int)(t * 16) & 3, x, y + 16, 1 - u * 2);
                HydraCrown(o, FxRamp.Lake, x, y - 2, Even(34 + 18 * Rnd(c.Seed, i, 1474)), u);
            }
            FxLayers.Light(o, FxRamp.Lake, 190, 0.8f * (1 - U(t, 0.2f, 0.7f)), 0, 0, 1);
            return life;
        }

        // Its lake left clear: ripples going out from where it fell, wider and wider, and light coming up through them.
        static float HydraClear(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4.2f;
            for (int k = 0; k < 6; k++)
            {
                float u = (t - 0.5f * k) / 1.9f;
                if (u <= 0 || u >= 1) continue;
                float r = c.Size * Out(u);
                int n = Math.Clamp((int)(r / 14), 5, 14);
                for (int i = 0; i < n; i++) Put(o, FxShape.Ripple, FxRamp.Lake, Even(22 + 34 * u), u < 0.55f ? 0 : u < 0.8f ? 1 : 2, Cos(360f * i / n + k * 19) * r, Sin(360f * i / n + k * 19) * r * 0.62f, 1 - u, 0, true);
            }
            for (int i = 0; i < 20; i++)
            {
                float u = (t - 0.6f - 2.4f * Rnd(c.Seed, i, 1481)) / 1.1f;
                if (u <= 0 || u >= 1) continue;
                float a = 360 * Rnd(c.Seed, i, 1482), r = c.Size * 0.8f * (float)Math.Sqrt(Rnd(c.Seed, i, 1483));
                Put(o, i % 3 == 0 ? FxShape.Glint : FxShape.Bead, i % 3 == 0 ? FxRamp.Holy : FxRamp.Lake, i % 3 == 0 ? 7 : 8, 0, Cos(a) * r, Sin(a) * r * 0.62f + 40 * u, Math.Min(1, 4 * u) * (1 - u), i % 3 == 0 ? 0 : 90);
            }
            FxLayers.Light(o, FxRamp.Lake, 60 + 110 * U(t, 0, 1.5f), 0.8f * (1 - U(t, 2.4f, life)));
            return life;
        }
    }
}
