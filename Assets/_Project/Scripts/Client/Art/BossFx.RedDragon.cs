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
                case BossFx.DragonStrike: life = DragonStrike(c, t, o); return true;
                case BossFx.DragonChain: DragonChain(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonChainSnap: life = DragonChainSnap(c, t, o); return true;
                case BossFx.DragonGust: life = DragonGust(c, t, o); return true;
                case BossFx.DragonPulse: life = DragonPulse(c, t, o); return true;
                case BossFx.DragonStreak: life = DragonStreak(c, t, o); return true;
                case BossFx.DragonNova: life = DragonNova(c, t, o); return true;
                case BossFx.DragonShower: DragonShower(c, t, o); life = float.MaxValue; return true;
                case BossFx.DragonShowerFell: life = DragonShowerFell(c, t, o); return true;
                case BossFx.DragonCore: DragonCore(c, t, o); life = float.MaxValue; return true;
                default: life = 0; return false;
            }
        }

        // Fire out of its mouth, filling a cone: it leaves narrow and white and quick, opens, rolls up in tongues at its
        // end, and the smoke goes on a little after. Size its length, Width its degrees, Dir where.
        static float DragonFlame(in BossContext c, float t, List<FxStamp> o)
        {
            const float blows = 0.34f, lives = 0.4f;
            int n = c.Big ? 46 : 34;
            FxLayers.Light(o, FxRamp.Fire, Math.Min(190, c.Size * 0.6f), 1 - U(t, blows, blows + lives), Cos(c.Dir) * c.Size * 0.45f, Sin(c.Dir) * c.Size * 0.45f, t < 0.08f ? 3 : 1);
            for (int i = 0; i < n; i++)
            {
                float leaves = blows * i / n, u = (t - leaves) / (lives * (0.8f + 0.4f * Rnd(c.Seed, i, 901)));
                if (u < 0 || u >= 1) continue;
                float gone = Out(u), far = c.Size * gone * (0.72f + 0.28f * Rnd(c.Seed, i, 902));
                float off = c.Width * 0.5f * (2 * Rnd(c.Seed, i, 903) - 1) * (0.35f + 0.65f * gone), way = c.Dir + off;
                float size = (6 + 20 * gone) * (c.Big ? 1.25f : 1);
                float x = Cos(way) * far, y = Sin(way) * far + 7 * u * u;
                if (u < 0.3f) Put(o, FxShape.Streak, FxRamp.Gold, Even(8 + 26 * u), 2, x, y, 1, way);
                // Laid along the way it flies while it still flies; standing up once it has stopped.
                if (u < 0.72f) Put(o, FxShape.Flame, DragonHeat(u), Even(size), (i + (int)(t * 14)) & 3, x, y, Math.Min(1, 2.8f * (1 - u)), (way - 90) * (1 - gone * 0.7f));
                else Put(o, FxShape.Smoke, FxRamp.Smoke, Even(size * 0.9f), Math.Min(3, (int)((u - 0.72f) * 14)), x, y + 5, 0.5f * (1 - u) / 0.28f);
                if (i % 3 == 0) Put(o, FxShape.Ember, FxRamp.Fire, 5, u < 0.5f ? 0 : 1, x + 7 * Sin(400 * u + i * 40), y + 10 * u, 1 - u, way);
            }
            return blows + lives * 1.2f;
        }

        // What its claws leave: three furrows torn out along the way it struck, white-hot at first and red as they cool,
        // the floor's chips thrown out before them.
        static float DragonRake(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.1f;
            float open = Out(U(t, 0, 0.12f)), cool = U(t, 0.12f, life);
            var ramp = cool < 0.15f ? FxRamp.Gold : cool < 0.6f ? FxRamp.Fire : FxRamp.Danger;
            FxLayers.Shock(o, FxRamp.Dust, t, 0, c.Size * 1.1f, 0, 0, 0.3f, true);
            FxLayers.Light(o, FxRamp.Fire, c.Size * 0.9f, 0.8f * (1 - U(t, 0.05f, 0.5f)), 0, 0, t < 0.07f ? 3 : 1);
            for (int k = -1; k <= 1; k++)
            {
                float side = k * c.Size * 0.26f, x = Cos(c.Dir + 90) * side, y = Sin(c.Dir + 90) * side, lean = c.Dir + k * 7;
                for (int j = 0; j < 4; j++)
                {
                    float along = (j - 1.5f) * c.Size * 0.32f * open;
                    Put(o, FxShape.Crack, ramp, SkillFxArt.Step4(c.Size * (k == 0 ? 0.46f : 0.38f)), SkillFxArt.SplitFrame(c.Seed + j + k, cool < 0.3f ? 0 : cool < 0.7f ? 1 : 2), x + Cos(lean) * along, y + Sin(lean) * along, Math.Min(1, 2 * (1 - cool)), lean, true);
                }
            }
            for (int i = 0; i < 12; i++)
            {
                float u = t / (0.4f + 0.25f * Rnd(c.Seed, i, 911));
                if (u >= 1) continue;
                float way = c.Dir + 130 * (Rnd(c.Seed, i, 912) - 0.5f), far = c.Size * (0.4f + 0.7f * Rnd(c.Seed, i, 913)) * Out(u);
                Put(o, FxShape.Chunk, FxRamp.Dust, Even(5 + 5 * Rnd(c.Seed, i, 914)), i & 3, Cos(way) * far, Sin(way) * far + 4 * 22 * u * (1 - u), Math.Min(1, 3 * (1 - u)), 300 * u + 40 * i);
            }
            return life;
        }

        // Fire drawn in to a point from Size about it, curling as it comes. A loop; Progress how full it is.
        static void DragonInhale(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            int n = 10 + (int)(14 * p);
            for (int i = 0; i < n; i++)
            {
                float own = 0.7f - 0.3f * p, u = (t + own * Rnd(c.Seed, i, 921)) / own;
                int round = (int)u;
                u -= round;
                float way = 360 * Rnd(c.Seed + round, i, 922) + 70 * u, far = c.Size * (1 - u * u) * (0.6f + 0.4f * Rnd(c.Seed, i, 923));
                float x = Cos(way) * far, y = Sin(way) * far * 0.72f, bright = Math.Min(1, 4 * u) * (0.5f + 0.5f * p);
                if (i % 3 == 0) Put(o, FxShape.Streak, DragonHeat(1 - u), Even(8 + 12 * u), 1, x, y, bright, way);
                else Put(o, FxShape.Ember, DragonHeat(1 - u), 5, 0, x, y, bright, way);
            }
            FxLayers.Light(o, FxRamp.Fire, 14 + 34 * p, 0.35f + 0.6f * p, 0, 0, p > 0.8f ? 3 : 1);
        }

        // A stone of its star on its way down onto a mark: it comes in on a slant, burning, its tail behind it. Progress
        // how near it is.
        static void DragonStone(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1);
            // The last part of the mark's time only: until then the floor alone tells.
            float fall = Math.Clamp((p - 0.4f) / 0.6f, 0, 1);
            if (fall <= 0) return;
            float left = 1 - fall * fall, x = -150 * left * (c.Count > 0 ? 1 : -1), y = 330 * left, slant = (float)(Math.Atan2(-330, 150 * (c.Count > 0 ? 1 : -1)) * 180 / Math.PI);
            float size = Math.Clamp(c.Size * 0.42f, 14, 40);
            for (int i = 8; i >= 1; i--)
            {
                float back = i * size * 0.34f, wave = 3 * Sin(t * 900 + i * 60);
                float tx = x - Cos(slant) * back + wave, ty = y - Sin(slant) * back;
                Put(o, i > 5 ? FxShape.Smoke : FxShape.Flame, i > 5 ? FxRamp.Smoke : i > 2 ? FxRamp.Danger : FxRamp.Fire, Even(size * (1.15f - 0.09f * i)), i > 5 ? i - 5 : (i + (int)(t * 16)) & 3, tx, ty, i > 5 ? 0.55f : 0.95f, i > 5 ? 0 : slant + 90);
            }
            Put(o, FxShape.Chunk, FxRamp.Blood, Even(size), c.Seed & 3, x, y, 1, t * 420);
            Put(o, FxShape.Lump, FxRamp.Fire, Even(size * 0.62f), 4 + ((int)(t * 12) & 3), x + 2, y - 2, 0.9f);
            FxLayers.Light(o, FxRamp.Fire, size * 1.6f, 0.75f, x, y, 2);
        }

        // It strikes: the stone breaks, its red star's light stands out of the hole for a moment, and pieces fly.
        static float DragonStrike(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.95f;
            float full = Out(U(t, 0, 0.16f));
            FxLayers.Light(o, FxRamp.Fire, Math.Min(190, c.Size * 1.4f), 1 - U(t, 0.05f, 0.6f), 0, 0, t < 0.08f ? 3 : 1);
            FxLayers.Shock(o, FxRamp.Fire, t, 0, c.Size * 1.05f, 0, 0, 0.3f, true);
            FxLayers.Shock(o, FxRamp.Dust, t, 0.08f, c.Size * 1.2f, 0, 0, 0.4f, true);
            // A cross of light for the star in it.
            float star = 1 - U(t, 0.02f, 0.3f);
            if (star > 0)
                for (int k = 0; k < 4; k++) Put(o, FxShape.Streak, k % 2 == 0 ? FxRamp.Gold : FxRamp.Danger, Even(c.Size * (k % 2 == 0 ? 1.5f : 0.9f) * star), 2, 0, 6, star, k * 45);
            int n = c.Big ? 26 : 16;
            for (int i = 0; i < n; i++)
            {
                float own = 0.45f + 0.35f * Rnd(c.Seed, i, 931), u = t / own, way = 360f * i / n + 20 * Rnd(c.Seed, i, 932);
                if (u >= 1) continue;
                float far = c.Size * (0.35f + 0.75f * Rnd(c.Seed, i, 933)) * Out(u), up = 4 * (18 + 22 * Rnd(c.Seed, i, 934)) * u * (1 - u);
                float x = Cos(way) * far, y = Sin(way) * far * 0.7f;
                if (i % 2 == 0) Put(o, FxShape.Chunk, u < 0.45f ? FxRamp.Fire : FxRamp.Blood, Even(6 + 6 * Rnd(c.Seed, i, 935)), i & 3, x, y + up, Math.Min(1, 3 * (1 - u)), 360 * u);
                else Tongue(o, Cos(way) * c.Size * 0.6f * full, Sin(way) * c.Size * 0.42f * full, c.Big ? 26 : 18, u, i, u < 0.4f ? FxRamp.Fire : FxRamp.Danger);
            }
            for (int i = 0; i < 6; i++)
            {
                float u = U(t, 0.18f + 0.04f * i, life);
                if (u > 0 && u < 1) Put(o, FxShape.Smoke, FxRamp.Smoke, Even(16 + 16 * u), Math.Min(3, (int)(u * 4)), c.Size * 0.4f * Cos(i * 60), c.Size * 0.25f * Sin(i * 60) + 26 * u, 0.6f * (1 - u));
            }
            return life;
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
            // A star holds each of its ends.
            for (int e = 0; e < 2; e++)
                Put(o, FxShape.Glint, p > 0.8f ? FxRamp.Gold : FxRamp.Danger, Odd(9 + 7 * p + 2 * Sin(t * 700)), 0, Cos(c.Dir) * c.Size * e, Sin(c.Dir) * c.Size * e, Math.Min(1, 3 * p), t * 60);
        }

        static readonly int[] Sides = { -1, 1 };

        // It is pulled tight and gives.
        static float DragonChainSnap(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.55f;
            int n = Math.Max(3, (int)(c.Size / 12));
            float glow = 1 - U(t, 0.04f, 0.3f);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) * c.Size / n, x = Cos(c.Dir) * along, y = Sin(c.Dir) * along;
                if (glow > 0) Put(o, FxShape.Streak, t < 0.05f ? FxRamp.Gold : FxRamp.Fire, Even(22), 2, x, y, glow, c.Dir);
                float u = t / (0.35f + 0.2f * Rnd(c.Seed, i, 941));
                if (u >= 1) continue;
                float way = c.Dir + (i % 2 == 0 ? 90 : -90) + 50 * (Rnd(c.Seed, i, 942) - 0.5f), far = 34 * Out(u);
                Put(o, FxShape.Cut, u < 0.4f ? FxRamp.Gold : FxRamp.Fire, Even(14), u < 0.5f ? 2 : 6, x + Cos(way) * far, y + Sin(way) * far + 26 * u * (1 - u), 1 - u, way + 420 * u);
            }
            FxLayers.Light(o, FxRamp.Fire, Math.Min(150, c.Size), glow, Cos(c.Dir) * c.Size / 2, Sin(c.Dir) * c.Size / 2, 2);
            return life;
        }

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

        // Its heart beats with its breast open: light out of it in rays, and one ring the size of what it does.
        static float DragonPulse(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.6f;
            float u = U(t, 0, life);
            FxLayers.Light(o, FxRamp.Fire, 90, 1 - u, 0, 0, t < 0.1f ? 3 : 2);
            FxLayers.Shock(o, FxRamp.Fire, t, 0, c.Size, 0, -c.Inner, 0.42f, true);
            FxLayers.Shock(o, FxRamp.Danger, t, 0.07f, c.Size, 0, -c.Inner, 0.42f, true);
            for (int i = 0; i < 12; i++)
            {
                float way = i * 30 + 13 * Rnd(c.Seed, i, 961), far = 14 + 60 * Out(u);
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Gold : FxRamp.Fire, Even(34 * (1 - u)), i % 3 == 0 ? 2 : 1, Cos(way) * far, Sin(way) * far, 1 - u, way);
            }
            return life;
        }

        // ---- 떨어지는 별비, 붉은 초신성 ----

        // A star gone by low over the crater, end to end of a lane: Size its length, Width its breadth, along Dir. The head
        // crosses in a moment and the lane burns behind it.
        static float DragonStreak(in BossContext c, float t, List<FxStamp> o)
        {
            const float cross = 0.22f, life = 1.0f;
            float head = U(t, 0, cross);
            int n = (int)(c.Size / 13);
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.5f) / n;
                if (along > head) break;
                float u = (t - along * cross) / (0.4f + 0.35f * Rnd(c.Seed, i, 971));
                if (u >= 1) continue;
                float side = c.Width * 0.9f * (Rnd(c.Seed, i, 972) - 0.5f) * (0.4f + 0.6f * Out(u)), x = Cos(c.Dir) * along * c.Size - Sin(c.Dir) * side, y = Sin(c.Dir) * along * c.Size + Cos(c.Dir) * side;
                if (u < 0.25f) Put(o, FxShape.Streak, FxRamp.Gold, 40, 2, x, y, 1, c.Dir);
                Tongue(o, x, y, 24, u, i, DragonHeat(u));
                if (i % 3 == 0) Put(o, FxShape.Glint, FxRamp.Danger, Odd(13 * (1 - u)), 0, x, y + 12 * u, 1 - u);
            }
            if (head < 1)
            {
                float x = Cos(c.Dir) * head * c.Size, y = Sin(c.Dir) * head * c.Size;
                for (int i = 6; i >= 0; i--) Put(o, FxShape.Flame, i > 3 ? FxRamp.Danger : FxRamp.Fire, Even(44 - 4 * i), i & 3, x - Cos(c.Dir) * i * 13, y - Sin(c.Dir) * i * 13, 1, c.Dir + 90);
                Put(o, FxShape.Lump, FxRamp.Gold, 34, 4 + ((int)(t * 20) & 3), x, y, 1);
                FxLayers.Light(o, FxRamp.Fire, 110, 1, x, y, 3);
            }
            return life;
        }

        // Its star bursts: everything goes white-gold out from the middle, two rings of it running over the crater one
        // behind the other, and red cinders hang after. Count which of the three it is.
        static float DragonNova(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f;
            float run = Out(U(t, 0, 0.42f));
            FxLayers.Light(o, FxRamp.Gold, 190, 1 - U(t, 0.1f, 0.7f), 0, 0, t < 0.16f ? 3 : 2);
            Front(o, FxRamp.Gold, c.Size * run, 5, 1 - U(t, 0.22f, 0.5f), 36);
            Front(o, FxRamp.Danger, c.Size * Out(U(t, 0.1f, 0.6f)), 4, 1 - U(t, 0.35f, 0.75f), 36);
            for (int i = 0; i < 44; i++)
            {
                float way = i * 137.5f, far = c.Size * (0.12f + 0.86f * SkillFx.Frac(i * 0.618f)), u = (t - 0.42f * far / c.Size) / (0.5f + 0.4f * Rnd(c.Seed, i, 981));
                if (u < 0 || u >= 1) continue;
                float x = Cos(way) * far, y = Sin(way) * far;
                if (i % 2 == 0) Tongue(o, x, y, 30, u, i, DragonHeat(u));
                else Put(o, FxShape.Streak, DragonHeat(u), Even(46 * (1 - u)), 2, x * (1 + 0.1f * u), y * (1 + 0.1f * u), 1 - u, way);
            }
            for (int i = 0; i < 20; i++)
            {
                float u = U(t, 0.4f + 0.02f * i, life);
                if (u > 0 && u < 1) Put(o, FxShape.Ember, FxRamp.Danger, 5, u < 0.6f ? 0 : 1, c.Size * 0.8f * Rnd(c.Seed, i, 983) * Cos(i * 97), c.Size * 0.8f * Rnd(c.Seed, i, 984) * Sin(i * 97) + 30 * u, 1 - u, 90);
            }
            return life;
        }

        // Where each of a shower's stars comes down: all about what is spared (Inner round where it is put), as far as Size
        // from the crater's middle, which lies Width off along Dir. False: this one would fall where there is nothing.
        const int ShowerStars = 58;
        static bool ShowerAt(in BossContext c, int i, out float x, out float y)
        {
            float way = i * 137.5f + 40 * Rnd(c.Seed, i, 985) + c.Seed % 360, far = c.Size * MathF.Sqrt((i + 0.5f) / ShowerStars), mx = Cos(c.Dir) * c.Width, my = Sin(c.Dir) * c.Width;
            (x, y) = (mx + Cos(way) * far, my + Sin(way) * far);
            return x * x + y * y > (c.Inner + 10) * (c.Inner + 10);
        }

        // Its star's rain on its way down everywhere but one place: under each of them the floor's own small mark, over it
        // the star, on a slant. About the place it spares, gold. Count 1: stones shaken loose in place of stars.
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
                // Its wings take what would come down on the place under them.
                float over = MathF.Sqrt(sx * sx + sy * sy);
                if (over < c.Inner + 4) continue;
                if (c.Count > 0)
                {
                    Put(o, FxShape.Chunk, FxRamp.Blood, Even(12), i & 3, sx + 60 * left, sy, 1, 300 * t + i * 40);
                    Put(o, FxShape.Ember, FxRamp.Fire, 5, 0, sx + 60 * left, sy + 8, 0.9f);
                    continue;
                }
                Put(o, FxShape.Streak, FxRamp.Danger, 36, 2, sx - 13, sy + 35, 0.7f, -70);
                Put(o, FxShape.Streak, FxRamp.Fire, 24, 2, sx - 6, sy + 16, 1, -70);
                Put(o, FxShape.Glint, FxRamp.Gold, Odd(11), 0, sx, sy, 1, 200 * t);
            }
            Spared(c, t, o, p);
        }

        // The place that is spared: a gold ring round it, its arcs going about, and the closer it is the brighter.
        static void Spared(in BossContext c, float t, List<FxStamp> o, float p)
        {
            if (c.Inner < 8) return;
            int arcs = Math.Max(8, (int)(c.Inner / 6));
            float long_ = 2 * MathF.PI * c.Inner / arcs * 0.62f;
            for (int i = 0; i < arcs; i++)
            {
                float way = 360f * i / arcs + 34 * t;
                Put(o, FxShape.Streak, p > 0.7f && (int)(t * 12) % 2 == 0 ? FxRamp.Holy : FxRamp.Gold, Even(long_ + 4), 2, Cos(way) * c.Inner, Sin(way) * c.Inner, 0.55f + 0.45f * p, way + 90);
            }
        }

        // And all of it down in one moment.
        static float DragonShowerFell(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            for (int i = 0; i < ShowerStars; i++)
            {
                if (!ShowerAt(c, i, out float x, out float y)) continue;
                float late = 0.07f * Rnd(c.Seed, i, 988), u = (t - late) / (0.42f + 0.25f * Rnd(c.Seed, i, 989));
                if (u < 0 || u >= 1) continue;
                FxRamp ramp = c.Count > 0 ? u < 0.3f ? FxRamp.Fire : FxRamp.Dust : DragonHeat(u);
                if (u < 0.25f) Put(o, FxShape.Glint, FxRamp.Gold, Odd(30 - 40 * u), 0, x, y + 3, 1);
                Put(o, FxShape.Edge, ramp, Even(12 + 30 * Out(u)), u < 0.4f ? 2 : 1, x, y, 1 - u, 0, true);
                if (c.Count > 0) Put(o, FxShape.Smoke, FxRamp.Dust, Even(14 + 14 * u), Math.Min(3, (int)(u * 4)), x, y + 9 * u, 0.8f * (1 - u));
                else Tongue(o, x, y, 24, u, i, ramp);
                for (int k = 0; k < 2; k++) Put(o, FxShape.Ember, FxRamp.Fire, 5, u < 0.5f ? 0 : 1, x + (k == 0 ? -1 : 1) * 16 * Out(u), y + 40 * u * (1 - u), 1 - u, 90);
            }
            return life;
        }

        // The red star itself, seen through whatever part of it it is in: a hard gold heart, its light coming out between
        // the scales in rays that turn, more of them and longer the nearer it is to letting go.
        static void DragonCore(in BossContext c, float t, List<FxStamp> o)
        {
            float p = Math.Clamp(c.Progress, 0, 1), beat = 0.5f + 0.5f * Sin(t * (500 + 700 * p));
            FxLayers.Light(o, FxRamp.Danger, c.Size * (1.9f + 0.5f * p), 1, 0, 0, 1);
            FxLayers.Light(o, FxRamp.Fire, c.Size * (1.1f + 0.3f * beat), 1, 0, 0, 2);
            for (int i = 0; i < 12; i++)
            {
                float way = i * 30 + (i % 2 == 0 ? 60 : -45) * t, long_ = c.Size * (i % 3 == 0 ? 1.1f : 0.6f) * (0.6f + 0.6f * p + 0.15f * Sin(t * 900 + i * 70));
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Gold : FxRamp.Fire, Even(long_), i % 3 == 0 ? 2 : 1, Cos(way) * (long_ * 0.5f + c.Size * 0.2f), Sin(way) * (long_ * 0.5f + c.Size * 0.2f), 0.9f, way);
            }
            // White at the heart of it, then gold, then red where it meets what holds it in.
            int turn = (int)(t * 16);
            Put(o, FxShape.Lump, FxRamp.Danger, Even(c.Size * (0.78f + 0.12f * beat)), 4 + (turn & 3), 0, 0, 0.85f);
            Put(o, FxShape.Lump, FxRamp.Fire, Even(c.Size * (0.6f + 0.1f * beat)), 4 + (turn + 1 & 3), 0, 0, 1);
            Put(o, FxShape.Lump, FxRamp.Gold, Even(c.Size * (0.42f + 0.08f * beat)), 4 + (turn + 2 & 3), 0, 0, 1);
            Put(o, FxShape.Lump, FxRamp.Holy, Even(c.Size * (0.22f + 0.06f * beat)), 4 + (turn + 3 & 3), 0, 0, 1);
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(c.Size * (0.75f + 0.35f * beat)), 0, 0, 0, 1, 40 * t);
        }
    }
}
