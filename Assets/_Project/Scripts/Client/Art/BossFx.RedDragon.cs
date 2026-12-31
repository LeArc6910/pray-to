using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The red dragon's own effects (EB8, Docs/EndgameBosses/RedDragon.md): its breath out of its mouth, what its claws
    // tear open, the fire it draws in, stones of its star coming down, the chain it lays, and the wind off its wings.
    // Its two finishers' are at the end.
    static partial class BossEffects
    {
        // What a red star is made of: white-hot at first, then its own red, then smoke.
        static FxRamp DragonHeat(float u) => u < 0.22f ? FxRamp.Gold : u < 0.62f ? FxRamp.Fire : FxRamp.Danger;

        static bool FinishersDragon(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.DragonFlame: life = DragonFlame(c, t, o); return true;
                case BossFx.DragonRake: life = DragonRake(c, t, o); return true;
                case BossFx.DragonInhale: DragonInhale(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonStone: DragonStone(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonChain: DragonChain(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonGust: life = DragonGust(c, t, o); return true;
                case BossFx.DragonPulse: life = DragonPulse(c, t, o); return true;
                case BossFx.DragonStreak: life = DragonStreak(c, t, o); return true;
                case BossFx.DragonNova: life = DragonNova(c, t, o); return true;
                case BossFx.DragonShower: DragonShower(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonShowerFell: life = DragonShowerFell(c, t, o); return true;
                case BossFx.DragonCore: DragonCore(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonDrag: DragonDrag(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonCave: DragonCave(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonCaved: life = DragonCaved(c, t, o); return true;
                case BossFx.DragonRayComes: DragonRayComes(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonRay: life = DragonRay(c, t, o); return true;
                case BossFx.DragonPit: DragonPit(c, t, o); life = float.MaxValue; return true;
                default: return BlowsDragon(fx, c, t, o, out life);
            }
        }

        // Fire filling a cone, which is the blow's and starts at its breast, not at its mouth: tongues of it parting to both
        // sides, no two as long; a bright lip runs before them, and coals are left. A thin white stem comes down into the cone
        // from its mouth, Inner off along Progress (degrees), thin as the floor under it is safe; without one it starts where the cone does. Size its length,
        // Width its degrees, Dir where. Ramp Danger: out of its heart, and redder.
        static float DragonFlame(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            bool hearts = c.Ramp == FxRamp.Danger;
            float R = c.Size, half = c.Width * 0.5f, out_ = Out(U(t, 0, 0.16f));
            FxLayers.Light(o, FxRamp.Fire, Math.Min(190, R * 0.6f), 1 - U(t, 0.2f, 0.5f), Cos(c.Dir) * R * 0.4f, Sin(c.Dir) * R * 0.4f, t < 0.08f ? 3 : 1);
            int n = c.Width > 100 ? 8 : c.Width > 40 ? 6 : 3;
            // A tongue is some eight degrees to a side, and none of it may lie outside the cone.
            float spread = Math.Max(half * 0.5f, half - 9);
            for (int i = 0; i < n; i++)
            {
                // The ones in the middle go furthest.
                float share = n == 1 ? 0 : 2f * i / (n - 1) - 1, way = c.Dir + share * spread + 4 * (Rnd(c.Seed, i, 901) - 0.5f), ends = 0.36f + 0.14f * Rnd(c.Seed, i, 902);
                if (t >= ends) continue;
                float far = R * (0.99f - 0.22f * Rnd(c.Seed, i, 903)) * out_, from = Math.Max(R * 0.16f, far - 208), long_ = far - from;
                int burnt = t < 0.16f ? 0 : t < 0.27f ? 1 : 2;
                if (long_ > 16) DragonJet(o, Cos(way) * from, Sin(way) * from, long_, way, c.Seed + i + (int)(t * 11), burnt, U(ends - t, 0, 0.1f), hearts);
                // Shorter ones between them, nearer the mouth.
                if (i == 0 || t > 0.32f) continue;
                float between = way - spread / (n - 1);
                DragonJet(o, Cos(between) * R * 0.1f, Sin(between) * R * 0.1f, R * (0.36f + 0.16f * Rnd(c.Seed, i, 904)) * out_, between, c.Seed + i + 1 + (int)(t * 11), t < 0.2f ? 0 : t < 0.28f ? 1 : 2, 1, hearts);
            }
            if (t < 0.34f)
            {
                float ends = U(0.34f - t, 0, 0.08f);
                if (c.Inner < 16) DragonJet(o, 0, 0, R * 0.4f * out_, c.Dir, 1 + (int)(t * 14), t < 0.24f ? 0 : 1, ends, hearts);
                else
                {
                    float mx = Cos(c.Progress) * c.Inner, my = Sin(c.Progress) * c.Inner, tx = mx + (Cos(c.Dir) * R * 0.45f - mx) * out_, ty = my + (Sin(c.Dir) * R * 0.45f - my) * out_;
                    LineB(o, hearts ? FxRamp.Danger : FxRamp.Fire, mx, my, tx, ty, 6, ends);
                    LineB(o, t < 0.2f ? FxRamp.Holy : FxRamp.Gold, mx, my, tx, ty, 3, ends);
                }
            }
            // Its lip.
            float lip = 1 - U(t, 0.14f, 0.3f);
            if (lip > 0)
            {
                int bits = Math.Max(4, (int)(c.Width / 9));
                for (int i = 0; i < bits; i++)
                {
                    float way = c.Dir + c.Width * ((i + 0.5f) / bits - 0.5f), far = R * (0.96f + 0.05f * Sin(i * 140)) * out_;
                    Put(o, FxShape.Streak, t < 0.12f ? FxRamp.Holy : FxRamp.Gold, Even(12 + 6 * Rnd(c.Seed, i, 905)), 2, Cos(way) * far, Sin(way) * far, lip, way + 90 + 24 * Sin(i * 110));
                }
            }
            for (int i = 0; i < 14; i++)
            {
                float u = (t - 0.2f - 0.1f * Rnd(c.Seed, i, 906)) / (0.35f + 0.3f * Rnd(c.Seed, i, 907));
                if (u <= 0 || u >= 1) continue;
                float way = c.Dir + c.Width * 0.86f * (Rnd(c.Seed, i, 908) - 0.5f), far = R * (0.3f + 0.6f * Rnd(c.Seed, i, 909)) + 14 * u;
                Put(o, FxShape.Ember, FxRamp.Danger, 4, u < 0.3f ? 0 : 1, Cos(way) * far, Sin(way) * far + 6 * u, 0.7f * (1 - u), way);
            }
            return life;
        }

        // What its claws leave: three furrows apart from one another with the floor dark between them, curved the way it
        // struck and thin at the end; white-hot at first, then red for a good while, over the dust. Chips and glowing stone
        // only where the three end. Size the blow's reach, Dir where it struck to.
        static float DragonRake(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.1f;
            float open = U(t, 0, 0.1f), R = c.Size, lasts = U(life - t, 0, 0.7f);
            FxLayers.Light(o, FxRamp.Fire, R * 0.8f, 0.6f * (1 - U(t, 0.05f, 0.35f)), 0, 0, 1);
            float ux = Cos(c.Dir), uy = Sin(c.Dir);
            for (int k = -1; k <= 1; k++)
            {
                float side = k * R * 0.36f, long_ = R * (k == 0 ? 1.62f : 1.36f), back = long_ * 0.52f, age = t - 0.02f * (k + 1), lx = 0, ly = 0;
                const int parts = 5;
                for (int j = 0; j <= parts; j++)
                {
                    float share = (float)j / parts, along = long_ * share - back, bow = side + R * 0.16f * Sin(180 * share), x = ux * along - uy * bow, y = uy * along + ux * bow;
                    if (j > 0 && age > 0 && (j - 1f) / parts <= open)
                    {
                        // The furrow itself, dark under its light.
                        LineB(o, FxRamp.Blood, lx + uy * 3, ly - ux * 3, x + uy * 3, y - ux * 3, 3, 0.9f * lasts, true);
                        LineB(o, DragonCools(age, 0.07f, 0.22f, 0.7f), lx, ly, x, y, j == parts ? 1 : age < 0.5f && j < 4 ? 3 : 2, lasts);
                    }
                    (lx, ly) = (x, y);
                }
                if (open < 1 || age < 0) continue;
                // Where it ends.
                if (age < 1.1f) Put(o, FxShape.Boulder, FxRamp.Dust, 12, k + 1 | (age < 0.7f ? 0 : 4), lx, ly, U(1.1f - age, 0, 0.3f), 50 * k);
                for (int i = 0; i < 3; i++)
                {
                    float u = (age - 0.05f) / (0.34f + 0.2f * Rnd(c.Seed, i + 3 * k, 911)), way = c.Dir + 60 * (Rnd(c.Seed, i + 3 * k, 912) - 0.5f), far = R * (0.1f + 0.5f * Rnd(c.Seed, i + 3 * k, 913)) * Out(Math.Clamp(u, 0, 1));
                    if (u <= 0 || u >= 1) continue;
                    if (i == 0) Put(o, FxShape.Streak, FxRamp.Gold, Even(26 * (1 - u)), 2, lx + Cos(way) * far, ly + Sin(way) * far, 1 - u, way);
                    else Put(o, FxShape.Boulder, FxRamp.Dust, Even(6 + 6 * Rnd(c.Seed, i + 3 * k, 914)), i, lx + Cos(way) * far, ly + Sin(way) * far + 4 * 14 * u * (1 - u), Math.Min(1, 3 * (1 - u)), 300 * u + 40 * i);
                }
            }
            return life;
        }

        // Fire drawn in to a point from Size about it, curling as it comes; at the last what has come in is one star with four
        // points, and that is where it leaves from. A loop; Progress how full it is.
        static void DragonInhale(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), star = U(p, 0.7f, 0.95f);
            int n = (int)((10 + 14 * p) * (1 - 0.8f * star));
            for (int i = 0; i < n; i++)
            {
                float own = 0.7f - 0.3f * p, u = (t + own * Rnd(c.Seed, i, 921)) / own;
                int round = (int)u;
                u -= round;
                float way = 360 * Rnd(c.Seed + round, i, 922) + 70 * u, far = c.Size * (1 - u * u) * (0.6f + 0.4f * Rnd(c.Seed, i, 923)) * (1 - 0.5f * star);
                float x = Cos(way) * far, y = Sin(way) * far * 0.72f, bright = Math.Min(1, 4 * u) * (0.5f + 0.5f * p);
                if (i % 3 == 0) Put(o, FxShape.Streak, DragonHeat(1 - u), Even(8 + 12 * u), 1, x, y, bright, way);
                else Put(o, FxShape.Ember, DragonHeat(1 - u), 5, 0, x, y, bright, way);
            }
            if (star > 0) Put(o, FxShape.Glint, star > 0.6f ? FxRamp.Holy : FxRamp.Gold, Odd(9 + 24 * star), 1, 0, 0);
            FxLayers.Light(o, FxRamp.Fire, 14 + 34 * p, 0.35f + 0.6f * p, 0, 0, p > 0.8f ? 3 : 1);
        }

        // A stone of its star on its way down onto a mark: dark rock with its cracks alight, a tongue of fire blown back off
        // it, and the star it is a piece of before it. Progress how near it is; Count above 0: from the left.
        static void DragonStone(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            // The last part of the mark's time only: until then the floor alone tells.
            float fall = Math.Clamp((p - 0.4f) / 0.6f, 0, 1);
            if (fall <= 0) return;
            float left = 1 - fall * fall, x = -150 * left * (c.Count > 0 ? 1 : -1), y = 330 * left, slant = (float)(Math.Atan2(-330, 150 * (c.Count > 0 ? 1 : -1)) * 180 / Math.PI);
            float size = Math.Clamp(c.Size * 0.36f, 20, 48), cx = Cos(slant), cy = Sin(slant);
            for (int i = 0; i < 3; i++)
            {
                float back = size * (2.6f + 0.7f * i);
                Put(o, FxShape.Smoke, FxRamp.Smoke, Even(size * (0.7f - 0.12f * i)), 1 + i, x - cx * back, y - cy * back, 0.4f);
            }
            DragonJet(o, x + cx * size * 0.2f, y + cy * size * 0.2f, size * 3.4f, slant + 180, (int)(t * 14), 0);
            Put(o, FxShape.Boulder, FxRamp.Dust, Even(size), c.Seed & 3, x, y, 1, 90 * (int)(t * 5));
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(size * 0.5f + 3 * Sin(t * 1400)), 1, x + cx * size * 0.55f, y + cy * size * 0.55f);
            FxLayers.Light(o, FxRamp.Fire, size * 1.6f, 0.75f, x, y, 2);
        }

        // A length of the chain it lays in the floor: links of red light, one flat and one on its edge by turns, coming
        // up out of the floor as it fills. Size its length from where it is put, along Dir.
        static void DragonChain(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            const float link = 11;
            int n = Math.Max(2, (int)(c.Size / link));
            for (int i = 0; i < n; i++)
            {
                float comes = U(p, 0.5f * i / n, 0.5f * i / n + 0.3f);
                if (comes <= 0) continue;
                float along = (i + 0.5f) * c.Size / n, shake = p > 0.75f ? 1.4f * Sin(t * 1500 + i * 80) : 0, x = Cos(c.Dir) * along - Sin(c.Dir) * shake, y = Sin(c.Dir) * along + Cos(c.Dir) * shake;
                bool hot = p > 0.82f || (int)(t * 9 + n - i) % 6 == 0;
                if (i % 2 == 0)
                {
                    // The flat link, as its two sides.
                    foreach (int side in Sides)
                        Put(o, FxShape.Streak, hot ? FxRamp.Gold : FxRamp.Fire, Even(link * 1.5f * comes), 2, x - Sin(c.Dir) * side * 4, y + Cos(c.Dir) * side * 4, comes, c.Dir);
                    Put(o, FxShape.Ember, FxRamp.Danger, 5, 0, x, y, 0.7f * comes, c.Dir);
                }
                else Put(o, FxShape.Streak, hot ? FxRamp.Fire : FxRamp.Danger, Even(link * 1.7f * comes), 1, x, y, comes, c.Dir);
            }
            // A star holds each of its ends, both lit together at the last, and one light goes on along it to the next.
            bool full = p > 0.8f;
            for (int e = 0; e < 2; e++)
                Put(o, FxShape.Glint, full ? FxRamp.Holy : FxRamp.Gold, Odd((full ? 27 : 13 + 8 * p) + 2 * Sin(t * 700)), 1, Cos(c.Dir) * c.Size * e, Sin(c.Dir) * c.Size * e, Math.Min(1, 3 * p));
            float goes = p * 1.5f % 1;
            if (p > 0.1f && !full) Put(o, FxShape.Glint, FxRamp.Holy, 11, 0, Cos(c.Dir) * c.Size * goes, Sin(c.Dir) * c.Size * goes);
        }

        static readonly int[] Sides = { -1, 1 };

        // The wind off its wings along a lane: long streaks, dust rolled before them, embers carried in it.
        static float DragonGust(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            for (int i = 0; i < 16; i++)
            {
                float u = (t - 0.14f * Rnd(c.Seed, i, 951)) / 0.42f;
                if (u < 0 || u >= 1) continue;
                float along = c.Size * Math.Min(1, 0.1f + Out(u)), side = c.Width * (Rnd(c.Seed, i, 952) - 0.5f), wave = 4 * Sin(300 * u + i * 50);
                float x = Cos(c.Dir) * along - Sin(c.Dir) * (side + wave), y = Sin(c.Dir) * along + Cos(c.Dir) * (side + wave);
                if (i % 4 == 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(14 + 12 * u), Math.Min(3, (int)(u * 4)), x, y, 0.75f * (1 - u));
                else if (i % 4 == 1) Put(o, FxShape.Ember, FxRamp.Fire, 5, u < 0.5f ? 0 : 1, x, y + 6 * u, 1 - u, c.Dir);
                else Put(o, FxShape.Streak, FxRamp.Wind, Even(30 * (1 - 0.5f * u)), 1, x, y, 0.8f * (1 - u), c.Dir);
            }
            return life;
        }

        // When a beat of its heart is done with it, and what draws in for the next has it.
        internal const float DragonPulseHands = 0.5f;

        // Its heart beats with its breast open: what drew in (DragonThrob) swells to three times that and goes down again to
        // the small light the next one starts from; four rays, two and two alike, and one ring as far as it does, gone at once.
        // The smoke parts to left and right of it. Inner: how far above the blow's middle its breast is. Big: the swollen star
        // itself is drawn already (DragonCore).
        static float DragonPulse(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.15f;
            float grows = Out(U(t, 0, 0.1f)), sinks = U(t, 0.12f, 0.46f), across = 20 + 52 * grows * (1 - sinks) + 3 * Sin(t * 700), fade = 1 - U(t, DragonPulseHands, DragonPulseHands + 0.14f);
            FxLayers.Light(o, FxRamp.Danger, 100, 1 - U(t, 0.1f, 0.8f), 0, 0, t < 0.1f ? 3 : 1);
            DragonRing(o, t < 0.12f ? FxRamp.Gold : FxRamp.Danger, 0, -c.Inner, c.Size * (0.3f + 0.7f * Out(U(t, 0, 0.24f))), t < 0.2f ? 3 : 2, 1 - U(t, 0.24f, 0.38f), 26);
            for (int k = 0; k < 4; k++)
            {
                float u = U(t, 0.02f, 0.5f), far = across * 0.5f + 12 + 70 * Out(u);
                if (u < 1) Put(o, FxShape.Streak, u < 0.3f ? FxRamp.Holy : u < 0.6f ? FxRamp.Gold : FxRamp.Danger, Even(64 * (1 - 0.7f * u)), 3, Cos(90 * k) * far, Sin(90 * k) * far, 1 - u, 90 * k);
                foreach (int side in Sides)
                    if (u < 1) Put(o, FxShape.Streak, FxRamp.Danger, Even(34 * (1 - 0.7f * u)), 2, Cos(90 * k + 14 * side) * far * 0.8f, Sin(90 * k + 14 * side) * far * 0.8f, 1 - u, 90 * k + 14 * side);
            }
            if (!c.Big) DragonHeartCore(o, across, t, fade);
            for (int i = 0; i < 8; i++)
            {
                float u = (t - 0.12f - 0.03f * (i / 2)) / 0.6f, side = i % 2 == 0 ? 1 : -1;
                if (u > 0 && u < 1) Put(o, FxShape.Smoke, FxRamp.Smoke, Even(12 + 10 * u), Math.Min(3, (int)(u * 4)), side * (36 + 70 * Out(u)), 12 * (i / 2 - 1.5f), 0.45f * (1 - u));
            }
            return life;
        }

        // ---- 떨어지는 별비, 붉은 초신성 ----

        // A star gone by low over the crater, end to end of a lane, and all of the lane is struck: a front as wide as the lane
        // runs down it. Where each star of the rain came down is a point of light and the line it fell along, all of them at
        // the one slant. Size its length, Width its breadth, along Dir.
        static float DragonStreak(in BossContext c, float t, List<FxStamp> o)
        {
            const float cross = 0.26f, life = 1.35f;
            float head = U(t, 0, cross), cx = Cos(c.Dir), cy = Sin(c.Dir), half = c.Width / 2, gone = 1 - U(t, cross, cross + 0.12f);
            // Its front, a little bowed, and what it lights of the lane behind it.
            for (int k = 0; k < 4 && gone > 0; k++)
            {
                float at = Math.Max(0, head * c.Size - 16 * k);
                for (int j = 0; j < 2; j++)
                {
                    float s0 = half * (j - 1), s1 = half * j, bow0 = j == 0 ? -14 : 0, bow1 = j == 0 ? 0 : -14;
                    LineB(o, k == 0 ? FxRamp.Holy : k == 1 ? FxRamp.Gold : k == 2 ? FxRamp.Fire : FxRamp.Danger, cx * (at + bow0) - cy * s0, cy * (at + bow0) + cx * s0, cx * (at + bow1) - cy * s1, cy * (at + bow1) + cx * s1, k < 2 ? 3 : 2, gone * (1 - 0.2f * k));
                }
            }
            for (int k = 0; k < 7; k++)
            {
                float side = half * 0.92f * (k - 3) / 3, long_ = 100 + 50 * Rnd(c.Seed, k, 971), along = long_ / 2 + (c.Size - long_) * Rnd(c.Seed, k, 972), u = (t - cross * along / c.Size) / 0.5f;
                if (u > 0 && u < 1) Put(o, FxShape.Streak, u < 0.35f ? FxRamp.Gold : FxRamp.Danger, Len4(Math.Min(156, long_)), 2, cx * along - cy * side, cy * along + cx * side, 0.75f * (1 - u), c.Dir);
            }
            int n = Math.Clamp((int)(c.Size / 21), 6, 24);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, age = t - along * cross, own = 0.6f + 0.45f * Rnd(c.Seed, i, 973), u = age / own;
                if (u < 0 || u >= 1) continue;
                float side = c.Width * 0.84f * (Rnd(c.Seed, i, 991) - 0.5f), x = cx * along * c.Size - cy * side, y = cy * along * c.Size + cx * side;
                Put(o, FxShape.Glint, u < 0.25f ? FxRamp.Holy : FxRamp.Gold, Odd(25 * (1 - u) + 4), u < 0.5f ? 1 : 0, x, y, 1 - 0.4f * u);
                Put(o, FxShape.Streak, DragonCools(age, 0.06f, 0.4f, 0.8f), Even(60 * (1 - 0.35f * u)), u < 0.4f ? 2 : 1, x - 11, y + 31, 1 - u, -70);
            }
            return life;
        }

        // Its star bursts: the light of it opens from the middle out, so that its front is the bright part and the floor
        // inside is to be seen again at once; little tongues curl off the front, outwards only. What stays is its mark, a
        // fine gold ring with nothing in it. Size how far it goes.
        static float DragonNova(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f;
            float run = Out(U(t, 0, 0.4f)), R = c.Size * run, front = 1 - U(t, 0.3f, 0.5f);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(190, c.Size * 1.2f), 0.9f * (1 - U(t, 0.04f, 0.36f)), 0, 0, t < 0.08f ? 3 : 1);
            DragonRing(o, t < 0.1f ? FxRamp.Holy : FxRamp.Gold, 0, 0, R, 3, front, 26);
            DragonRing(o, FxRamp.Danger, 0, 0, R - 8, 2, 0.8f * front, 18);
            for (int i = 0; i < 16; i++)
            {
                float way = 360f * i / 16 + 14 * Rnd(c.Seed, i, 981), age = t - 0.03f * Rnd(c.Seed, i, 982);
                if (age < 0.03f || age > 0.46f) continue;
                DragonJet(o, Cos(way) * (R - 6), Sin(way) * (R - 6), 48 + 24 * (i % 3 == 0 ? 1 : 0), way + 34 * Sin(i * 100), i, age < 0.16f ? 0 : age < 0.32f ? 1 : 2, U(0.46f - age, 0, 0.1f));
            }
            float mark = U(t, 0.36f, 0.5f) * U(life - t, 0, 0.6f);
            DragonRing(o, FxRamp.Gold, 0, 0, c.Size * 0.42f, 1, 0.8f * mark, 18);
            for (int i = 0; i < 12; i++)
            {
                float u = U(t, 0.35f + 0.02f * i, life), way = 30 * i + 12 * Rnd(c.Seed, i, 983), far = c.Size * (0.7f + 0.25f * Rnd(c.Seed, i, 984));
                if (u > 0 && u < 1) Put(o, FxShape.Ember, FxRamp.Danger, 5, u < 0.6f ? 0 : 1, far * Cos(way), far * Sin(way) + 24 * u, 1 - u, 90);
            }
            return life;
        }

        // Two places on the floor in one number, from where the effect is put and to two pixels: what a shower spares. A
        // place that is not there is none of either (0).
        internal static uint DragonPlaces(float ax, float ay, float bx, float by) => Place(ax, ay) | Place(bx, by) << 16;
        static uint Place(float x, float y)
        {
            byte Half(float v) => (byte)(sbyte)Math.Clamp((int)MathF.Round(v / 2), -127, 127);
            return Math.Max(1u, (uint)(Half(x) << 8 | Half(y)));
        }
        static bool PlaceOf(uint places, int i, out float x, out float y)
        {
            uint one = places >> (16 * i) & 0xFFFF;
            (x, y) = (2 * (sbyte)(one >> 8), 2 * (sbyte)(one & 0xFF));
            return one != 0;
        }

        // Where each of a shower's stars comes down: as far as Size from where it is put, and in none of the places that
        // are spared (Tint, each Inner round). False: this one would fall in one of them.
        const int ShowerStars = 45;
        static bool ShowerAt(in BossContext c, int i, out float x, out float y)
        {
            float way = i * 137.5f + 40 * Rnd(c.Seed, i, 985) + c.Seed % 360, far = c.Size * MathF.Sqrt((i + 0.5f) / ShowerStars);
            (x, y) = (Cos(way) * far, Sin(way) * far);
            for (int k = 0; k < 2; k++)
                if (PlaceOf(c.Tint, k, out float px, out float py) && (x - px) * (x - px) + (y - py) * (y - py) < (c.Inner + 10) * (c.Inner + 10)) return false;
            return true;
        }

        // Its star's rain on its way down everywhere but into the pits: under each of them the floor's own small mark, over
        // it the star, on a slant. About each pit, gold. Count 1: stones shaken loose in place of stars.
        static void DragonShower(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            for (int i = 0; i < ShowerStars; i++)
            {
                if (!ShowerAt(c, i, out float x, out float y)) continue;
                float shown = Math.Clamp(3 * p - 0.8f * Rnd(c.Seed, i, 986), 0, 1);
                if (shown <= 0) continue;
                Put(o, FxShape.Edge, p > 0.75f ? FxRamp.Gold : FxRamp.Danger, Even(26 - 12 * p), 1, x, y, 0.75f * shown, 0, true);
                float fall = U(p, 0.42f + 0.22f * Rnd(c.Seed, i, 987), 1);
                if (fall <= 0) continue;
                float left = 1 - fall, sx = x - 70 * left, sy = y + 190 * left;
                if (c.Count > 0)
                {
                    Put(o, FxShape.Chunk, FxRamp.Blood, Even(12), i & 3, sx + 60 * left, sy, 1, 300 * t + i * 40);
                    Put(o, FxShape.Ember, FxRamp.Fire, 5, 0, sx + 60 * left, sy + 8, 0.9f);
                    continue;
                }
                RainDrop(o, sx, sy, left, i % 2);
            }
            // A pit that keeps whoever is in it: a gold ring round it, its arcs going about, and the closer it is the brighter.
            for (int k = 0; k < 2; k++)
            {
                if (!PlaceOf(c.Tint, k, out float px, out float py)) continue;
                int arcs = Math.Max(8, (int)(c.Inner / 6));
                float long_ = 2 * MathF.PI * c.Inner / arcs * 0.62f;
                for (int i = 0; i < arcs; i++)
                {
                    float way = 360f * i / arcs + 34 * t;
                    Put(o, FxShape.Streak, p > 0.7f && (int)(t * 12) % 2 == 0 ? FxRamp.Holy : FxRamp.Gold, Even(long_ + 4), 2, px + Cos(way) * c.Inner, py + Sin(way) * c.Inner, 0.55f + 0.45f * p, way + 90);
                }
            }
        }

        // One star of the rain, on its slant: a bright star with a short tail, and dots from it on to where it will be.
        // Left: how much of its fall there still is.
        static void RainDrop(List<FxStamp> o, float x, float y, float left, int dots)
        {
            Put(o, FxShape.Streak, FxRamp.Fire, 40, 3, x - 9, y + 25, 1, -70);
            Put(o, FxShape.Glint, FxRamp.Holy, 19, 1, x, y);
            float way = AngleB(-190, 70);
            for (int k = 1; k <= dots && left > 0.12f; k++)
            {
                float on = left * k / 3;
                Put(o, FxShape.Ember, FxRamp.Gold, 5, 0, x + 70 * on, y - 190 * on, 0.8f, way);
            }
        }

        // The rain it drags after it as it flies over: over a lane from its near end to its far one, the stars hanging
        // lower the nearer its passing. Size how long, Width how broad, along Dir.
        static void DragonDrag(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = Math.Clamp((int)(c.Size / 16), 6, 34);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n, side = c.Width * 0.84f * (Rnd(c.Seed, i, 991) - 0.5f);
                float x = Cos(c.Dir) * along * c.Size - Sin(c.Dir) * side, y = Sin(c.Dir) * along * c.Size + Cos(c.Dir) * side;
                float shown = Math.Clamp(3 * p - along, 0, 1);
                if (shown <= 0) continue;
                Put(o, FxShape.Edge, p > 0.75f ? FxRamp.Gold : FxRamp.Danger, Even(24 - 11 * p), 1, x, y, 0.8f * shown, 0, true);
                float fall = U(p, 0.45f + 0.25f * along, 0.9f + 0.1f * along);
                if (fall > 0) RainDrop(o, x - 70 * (1 - fall), y + 190 * (1 - fall), 1 - fall, 2);
            }
        }

        // And all of it down in one moment: a point of light and the line it fell along for each, all at the one slant, and
        // the lines are there a while after the wave has gone by.
        static float DragonShowerFell(in BossContext c, float t, List<FxStamp> o)
        {
            float life = c.Count > 0 ? 0.8f : 1.7f;
            for (int i = 0; i < ShowerStars; i++)
            {
                if (!ShowerAt(c, i, out float x, out float y)) continue;
                float late = 0.07f * Rnd(c.Seed, i, 988), age = t - late, u = age / (c.Count > 0 ? 0.42f + 0.25f * Rnd(c.Seed, i, 989) : 0.9f + 0.7f * Rnd(c.Seed, i, 989));
                if (u < 0 || u >= 1) continue;
                if (c.Count > 0)
                {
                    Put(o, FxShape.Edge, u < 0.3f ? FxRamp.Fire : FxRamp.Dust, Even(12 + 24 * Out(u)), u < 0.4f ? 2 : 1, x, y, 1 - u, 0, true);
                    Put(o, FxShape.Boulder, FxRamp.Dust, Even(8 + 8 * Rnd(c.Seed, i, 990)), i & 3 | (u < 0.5f ? 0 : 4), x + 14 * u * (i % 2 == 0 ? 1 : -1), y + 4 * 14 * u * (1 - u), Math.Min(1, 3 * (1 - u)), 200 * u + 40 * i);
                    continue;
                }
                if (age < 0.4f) Put(o, FxShape.Glint, age < 0.12f ? FxRamp.Holy : FxRamp.Gold, Odd(27 - 52 * age), 1, x, y);
                else Put(o, FxShape.Ember, FxRamp.Fire, 5, 0, x, y, 1 - u, -70);
                Put(o, FxShape.Streak, DragonCools(age, 0.08f, 0.6f, 1.1f), Even(66 * (1 - 0.3f * u)), age < 0.3f ? 3 : 1, x - 12, y + 33, 1 - u, -70);
            }
            return life;
        }

        // The red star itself, seen through whatever part of it it is in: a white heart in a crimson skin, the same from its
        // first swelling to its last burst, its light coming out between the scales in a few short rays that turn.
        static void DragonCore(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), beat = 0.5f + 0.5f * Sin(t * (500 + 700 * p));
            FxLayers.Light(o, FxRamp.Danger, c.Size * (1.9f + 0.5f * p), 1, 0, 0, 1);
            FxLayers.Light(o, FxRamp.Fire, c.Size * (1.1f + 0.3f * beat), 1, 0, 0, 2);
            for (int i = 0; i < 6; i++)
            {
                float way = i * 60 + (i % 2 == 0 ? 50 : -40) * t, long_ = c.Size * (i % 3 == 0 ? 0.75f : 0.5f) * (0.7f + 0.3f * p + 0.12f * Sin(t * 900 + i * 70));
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Gold : FxRamp.Danger, Even(long_), 2, Cos(way) * (long_ * 0.5f + c.Size * 0.3f), Sin(way) * (long_ * 0.5f + c.Size * 0.3f), 0.9f, way);
            }
            DragonHeartCore(o, c.Size * (1 + 0.12f * beat), t, 1);
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(c.Size * (0.75f + 0.35f * beat)), 0, 0, 0, 1, 40 * t);
        }

        // What a star left, seen from above: Count 0 the star itself still in it, about to burst (Progress how soon); 1 the
        // pit, its embers going up; 2 the pit on fire, no place for anyone. Size how far across it is from its middle.
        static void DragonPit(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), R = c.Size;
            if (c.Count == 0)
            {
                float beat = 0.5f + 0.5f * Sin(t * (420 + 1100 * p)), big = 13 + 13 * p + 4 * beat;
                FxLayers.Light(o, FxRamp.Danger, 40 + 60 * p, 0.7f + 0.3f * p, 0, 0, 1);
                Put(o, FxShape.Lump, FxRamp.Danger, Even(big * 1.5f), 4 + ((int)(t * 12) & 3), 0, 0, 0.9f);
                Put(o, FxShape.Lump, FxRamp.Gold, Even(big), 4 + ((int)(t * 12) + 2 & 3), 0, 1, 1);
                Put(o, FxShape.Glint, FxRamp.Holy, Odd(big * (1.1f + 0.7f * p)), 0, 0, 1, 1, 50 * t);
                // Its light getting out along the floor before it does.
                int rays = 3 + (int)(6 * p);
                for (int i = 0; i < rays; i++)
                {
                    float way = i * 360f / rays + 30 * t, long_ = 12 + 34 * p + 6 * beat;
                    Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Gold : FxRamp.Fire, Even(long_), 2, Cos(way) * long_ * 0.7f, Sin(way) * long_ * 0.7f, 0.5f + 0.5f * p, way);
                }
                return;
            }
            bool burns = c.Count == 2;
            int n = burns ? 15 : 5;
            for (int i = 0; i < n; i++)
            {
                float own = burns ? 0.5f : 1.3f, u = t / own + Rnd(c.Seed, i, 992);
                int round = (int)u;
                u -= round;
                float way = 360 * Rnd(c.Seed + round * 7, i, 993), far = R * 0.82f * MathF.Sqrt(Rnd(c.Seed + round * 7, i, 994));
                float x = Cos(way) * far, y = Sin(way) * far;
                if (burns) Tongue(o, x, y, 28, u, i, DragonHeat(u));
                else Put(o, FxShape.Ember, FxRamp.Fire, 5, u < 0.5f ? 0 : 1, x, y + 26 * u, 0.8f * (1 - u), 90);
            }
            if (burns) FxLayers.Light(o, FxRamp.Fire, R * 1.5f, 0.6f, 0, 0, 2);
        }

        // The swollen star about to give way: broken shells of it standing where the blow reaches, dragging inwards. Size
        // where they stand, Inner how small a hollow is left; the middle of the crater lies Width off along Dir.
        static void DragonCave(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            for (int i = 0; i < 48; i++)
            {
                float own = 0.75f - 0.35f * p, u = t / own + Rnd(c.Seed, i, 995);
                u -= (int)u;
                float way = i * 137.5f, far = c.Inner + (c.Size - c.Inner) * (0.15f + 0.85f * Rnd(c.Seed, i, 996)) * (1 - 0.55f * u * u);
                float x = Cos(way) * far, y = Sin(way) * far;
                if (Outside(c, x, y)) continue;
                Put(o, FxShape.Streak, u < 0.5f ? FxRamp.Danger : FxRamp.Fire, Even(12 + 22 * u), u < 0.5f ? 1 : 2, x, y, Math.Min(1, 3 * u) * (0.35f + 0.65f * p), way);
            }
            // The lip of the hollow: white where it holds.
            int arcs = Math.Max(10, (int)(c.Inner / 7));
            for (int i = 0; i < arcs; i++)
            {
                float way = 360f * i / arcs - 50 * t, x = Cos(way) * c.Inner, y = Sin(way) * c.Inner;
                if (Outside(c, x, y)) continue;
                Put(o, FxShape.Streak, p > 0.7f ? FxRamp.Holy : FxRamp.Gold, Even(2 * MathF.PI * c.Inner / arcs * 0.7f), 2, x, y, 0.45f + 0.55f * p, way + 90);
            }
        }

        static bool Outside(in BossContext c, float x, float y)
        {
            const float rim = 17f * 16;
            float mx = Cos(c.Dir) * c.Width - x, my = Sin(c.Dir) * c.Width - y;
            return mx * mx + my * my > rim * rim;
        }

        // It falls in on itself: a front of fire from the rim to the hollow, tongues of it blown inwards where it has gone by.
        static float DragonCaved(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f, runs = 0.26f;
            float gone = U(t, 0, runs), front = c.Inner + (c.Size - c.Inner) * (1 - gone * gone);
            for (int k = 0; k < 2; k++)
            {
                float at = Math.Min(c.Size, front + 16 * k), shown = 1 - U(t, runs, runs + 0.2f);
                const int sides = 44;
                for (int i = 0; i < sides && shown > 0.03f; i++)
                {
                    float way = 360f * i / sides, x = Cos(way) * at, y = Sin(way) * at;
                    if (Outside(c, x, y)) continue;
                    Put(o, FxShape.Streak, k == 0 ? FxRamp.Gold : FxRamp.Danger, Even(2 * MathF.PI * at / sides * 1.2f), 2, x, y, shown, way + 90);
                }
            }
            for (int i = 0; i < 58; i++)
            {
                float way = i * 137.5f, share = MathF.Sqrt((i + 0.5f) / 58), far = c.Inner + 12 + (c.Size - c.Inner - 12) * share, passes = runs * MathF.Sqrt(1 - share);
                float u = (t - passes) / (0.34f + 0.25f * Rnd(c.Seed, i, 997)), x = Cos(way) * far, y = Sin(way) * far;
                if (u < 0 || u >= 1 || Outside(c, x, y)) continue;
                if (i % 3 == 0) Put(o, FxShape.Streak, DragonHeat(u), Even(44 * (1 - u)), 2, x * (1 - 0.12f * u), y * (1 - 0.12f * u), 1 - u, way);
                else DragonJet(o, x, y, 48, way + 180, i, u < 0.3f ? 0 : u < 0.6f ? 1 : 2, Math.Min(1, 3 * (1 - u)));
            }
            return life;
        }

        // A ray about to break out of one part of it: a thread of light along the way it will go, running out to its end
        // and then hard and white. Size how long, Width how many degrees it will open to, Dir where.
        static void DragonRayComes(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), out_ = Out(Math.Min(1, p * 1.7f));
            // Six are drawn at once while the six before them burn, so each keeps to about twenty pieces (DragonRay).
            int n = (int)(c.Size / 32);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n;
                if (along > out_) break;
                bool hot = p > 0.72f || (int)(t * 20 - i) % 5 == 0;
                Put(o, FxShape.Streak, hot ? FxRamp.Gold : FxRamp.Fire, 28, hot ? 2 : 1, Cos(c.Dir) * along * c.Size, Sin(c.Dir) * along * c.Size, 0.5f + 0.5f * p, c.Dir);
                // Its sides close in on the edges of what it will burn.
                if (i % 4 == 1)
                    foreach (int side in Sides)
                    {
                        float way = c.Dir + side * c.Width * 0.5f * p;
                        Put(o, FxShape.Streak, FxRamp.Danger, 14, 1, Cos(way) * along * c.Size, Sin(way) * along * c.Size, 0.35f + 0.5f * p, way);
                    }
            }
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(9 + 16 * p + 3 * Sin(t * 1300)), 0, Cos(c.Dir) * 34, Sin(c.Dir) * 34, 1, 90 * t);
        }

        // And out: both edges of what it burns lit from end to end and kept there while it burns, a blade of white light down
        // the middle that thins to a thread, and tongues of it blown out along the way. Size how long, Width its degrees.
        static float DragonRay(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            // Six go out at once and a frame lays only so many pieces (WorldView.FxMostStamps): one ray keeps to about
            // thirty of them, long strokes, or the last rays would have none at all.
            float head = Out(U(t, 0, 0.1f)), thin = 1 - U(t, 0.16f, 0.46f), half = c.Width * 0.5f, edges = 1 - U(t, 0.34f, 0.56f);
            for (int k = 0; k < 2; k++)
            {
                float a = c.Size * head * (0.1f + 0.45f * k), b = a + c.Size * head * 0.45f;
                if (edges > 0)
                    foreach (int side in Sides)
                    {
                        float way = c.Dir + side * half;
                        LineB(o, t < 0.14f ? FxRamp.Holy : FxRamp.Gold, Cos(way) * a, Sin(way) * a, Cos(way) * b, Sin(way) * b, 2, edges);
                    }
                if (thin > 0) LineB(o, t < 0.24f ? FxRamp.Holy : FxRamp.Gold, Cos(c.Dir) * a, Sin(c.Dir) * a, Cos(c.Dir) * b, Sin(c.Dir) * b, t < 0.24f ? 3 : 1, thin);
            }
            for (int i = 0; i < 9; i++)
            {
                float share = (i + 0.5f) / 9, u = (t - 0.1f * share) / (0.34f + 0.26f * Rnd(c.Seed, i, 998)), way = c.Dir + half * 1.35f * (Rnd(c.Seed, i, 999) - 0.5f), far = c.Size * (0.12f + 0.62f * share);
                if (u > 0 && u < 1) DragonJet(o, Cos(way) * far, Sin(way) * far, 72 + 48 * share, way, i + c.Seed, u < 0.3f ? 0 : u < 0.6f ? 1 : 2, Math.Min(1, 4 * (1 - u)));
            }
            FxLayers.Light(o, FxRamp.Gold, Math.Min(140, c.Size * 0.5f), 0.7f * (1 - U(t, 0.04f, 0.3f)), Cos(c.Dir) * c.Size * 0.3f, Sin(c.Dir) * c.Size * 0.3f, t < 0.08f ? 3 : 1);
            return life;
        }
    }
}
