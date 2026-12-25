using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The old demon king's blows (Docs/EndgameBosses.md EB5): black fire with a red edge that stands up out of the
    // floor, a player's own shadow striking back in violet, the mirror crown's black lances and the ash they leave,
    // Lou's likeness breaking like glass, and the night that comes in three waves and ends in a morning.
    static partial class BossEffects
    {
        const FxRamp Black = FxRamp.Blackfire;

        static bool FinishersDemon(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.DemonFire: life = DemonFire(c, t, o); return true;
                case BossFx.DemonSpear: life = DemonSpear(c, t, o); return true;
                case BossFx.DemonShade: life = DemonShade(c, t, o); return true;
                case BossFx.DemonGlass: life = DemonGlass(c, t, o); return true;
                case BossFx.DemonCrown: DemonCrown(c, t, o); life = float.MaxValue; return true;
                case BossFx.DemonLance: life = DemonLance(c, t, o); return true;
                case BossFx.DemonAsh: life = DemonAsh(c, t, o); return true;
                case BossFx.DemonDusk: DemonDusk(c, t, o); life = float.MaxValue; return true;
                case BossFx.DemonNight: life = DemonNight(c, t, o); return true;
                case BossFx.DemonDawn: life = DemonDawn(c, t, o); return true;
                case BossFx.DemonTide: life = DemonTide(c, t, o); return true;
                case BossFx.DemonCurl: life = DemonCurl(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // One tongue of it at a place on the floor: up fast, then thin and gone (u its age, 0 to 1).
        static void Tongue(List<FxStamp> o, float x, float y, float size, float u, int seed, FxRamp ramp = FxRamp.Blackflame)
        {
            if (u < 0 || u >= 1) return;
            float grown = u < 0.18f ? 0.4f + 0.6f * u / 0.18f : 1 - 0.45f * (u - 0.18f) / 0.82f;
            Put(o, FxShape.Flame, ramp, Even(size * grown), (seed + (int)(u * 14)) & 3, x, y + size * grown * 0.32f + 5 * u, Math.Min(1, 2.6f - 2.6f * u));
        }

        // A front running out over the floor (the ring shapes stop at 80 pixels): a ring of straight pieces.
        static void Front(List<FxStamp> o, FxRamp ramp, float radius, int thick, float alpha, int sides = 24)
        {
            if (radius < 4 || alpha <= 0.03f) return;
            for (int i = 0; i < sides; i++)
            {
                float a = 360f * i / sides, b = 360f * (i + 1) / sides;
                LineB(o, ramp, Cos(a) * radius, Sin(a) * radius, Cos(b) * radius, Sin(b) * radius, thick, alpha);
            }
        }

        // Black fire standing up all over a circle: from its rim in, so that where it ends is seen first.
        static float DemonFire(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.85f;
            float R = Math.Max(14, c.Size);
            if (t < 0.05f) FxLayers.Light(o, Black, R * 1.4f, 1, 0, 0, 3);
            FxLayers.Light(o, Black, R * 1.2f, 0.7f * (1 - t / life), 0, 0, 2);
            int from = o.Count;
            Put(o, FxShape.Scorch, Black, Even(2 * R * Out(U(t, 0, 0.1f))), c.Seed & 3, 0, 0, 0.75f * (1 - U(t, 0.4f, life)));
            FxLayers.Shock(o, Black, t, 0, R * 1.15f, 0, 0, 0.7f);
            Lower(o, from);
            int rim = Math.Max(8, (int)(R * 0.42f)), inner = Math.Max(5, (int)(R * 0.3f));
            for (int i = 0; i < rim; i++)
            {
                float a = 360f * i / rim + 9 * Rnd(c.Seed, i, 701);
                Tongue(o, Cos(a) * (R - 5), Sin(a) * (R - 5) * 0.96f, 11 + 7 * Rnd(c.Seed, i, 702), (t - 0.05f * Rnd(c.Seed, i, 703)) / 0.55f, i);
            }
            for (int i = 0; i < inner; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 704);
                float far = (R - 9) * (float)Math.Sqrt(sr) * 0.85f;
                Tongue(o, Cos(sa * 360) * far, Sin(sa * 360) * far, 15 + 11 * Rnd(c.Seed, i, 705), (t - 0.03f - 0.1f * (1 - sr)) / 0.65f, i + 7);
            }
            for (int i = 0; i < 12; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 706);
                float u = (t - 0.05f) / (0.5f + 0.25f * Rnd(c.Seed, i, 707));
                if (u < 0 || u >= 1) continue;
                Put(o, FxShape.Ember, Black, 5, u < 0.5f ? 0 : 1, Cos(sa * 360) * R * sr * (1 + 0.4f * u), Sin(sa * 360) * R * sr + 34 * Out(u), 1 - u, 90);
            }
            return life;
        }

        // Lances standing up out of the floor along a line, from the print they are drawn through (its middle) out to both
        // walls: two staggered files of black blades with a pale spine, up at once, held, and gone to ash from the root.
        static float DemonSpear(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.9f, held = 0.42f;
            float L = Math.Max(32, c.Size), half = Math.Max(5, c.Width / 2), dx = Cos(c.Dir), dy = Sin(c.Dir);
            FxLayers.Light(o, FxRamp.Violet, 60, 0.9f * (1 - U(t, 0.2f, life)), dx * L / 2, dy * L / 2, 2);
            int from = o.Count;
            float run = L / 2 * Out(U(t, 0, 0.14f)), shut = 1 - U(t, held, life);
            for (int side = -1; side <= 1; side += 2)
                LineB(o, FxRamp.Violet, dx * L / 2, dy * L / 2, dx * (L / 2 + side * run), dy * (L / 2 + side * run), 3, 0.9f * shut);
            Lower(o, from);
            int lances = Math.Min(34, Math.Max(4, (int)(L / 16)));
            for (int i = 0; i < lances; i++)
            {
                float along = L * (i + 0.5f) / lances, far = Math.Abs(along - L / 2) / (L / 2), born = 0.13f * far;
                float up = Out(U(t, born, born + 0.09f)), gone = U(t, held + 0.12f * Rnd(c.Seed, i, 722), life);
                if (t < born || gone >= 1) continue;
                float across = ((i & 1) == 0 ? 1 : -1) * half * (0.3f + 0.3f * Rnd(c.Seed, i, 721)), size = (30 + 12 * Rnd(c.Seed, i, 723)) * up * (1 - 0.5f * gone);
                float x = dx * along - dy * across, y = dy * along + dx * across;
                Put(o, FxShape.Shard, i % 3 == 0 ? FxRamp.Violet : FxRamp.Blackflame, Even(size), i % 3 == 0 ? 1 : 0, x, y + size * 0.42f, 1 - gone * gone, 90 + 10 * (Rnd(c.Seed, i, 724) - 0.5f));
            }
            for (int i = 0; i < 18; i++)
            {
                // Splinters as they break the floor, then the ash they go to.
                float along = L * (i + 0.5f) / 18, u = (t - (i % 3 == 0 ? held : 0.13f * Math.Abs(along - L / 2) / (L / 2))) / 0.42f;
                if (u < 0 || u >= 1) continue;
                float across = ((i & 1) == 0 ? 1 : -1) * (half * 0.5f + 12 * Out(u));
                float x = dx * along - dy * across, y = dy * along + dx * across;
                if (i % 3 == 0) Put(o, FxShape.Smoke, FxRamp.Shade, 10, Math.Min(3, (int)(u * 4)), x, y + 14 * u, 0.8f * (1 - u));
                else Put(o, FxShape.Shard, FxRamp.Shade, 8, 0, x, y + 20 * u * (1 - u) * 2, 1 - u, c.Dir + 220 * u);
            }
            return life;
        }

        // An echo's ring: his crown laid round the floor, a tall point and two low ones all the way about, with the rings
        // it was a moment ago still faint inside (or outside, Count 1, when it draws in).
        static float DemonTide(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.75f;
            float R = Math.Max(14, c.Size), fade = 1 - U(t, 0.3f, life);
            FxLayers.Light(o, FxRamp.Violet, Math.Min(150, R * 1.2f), 0.6f * fade, 0, 0, 2);
            int from = o.Count;
            Front(o, FxRamp.Violet, R - 2, 2, 0.9f * fade, 18);
            for (int k = 1; k <= 2; k++) Front(o, FxRamp.Shade, R + (c.Count == 1 ? 1 : -1) * (9 * k + 10 * Out(t / life)), 1, 0.6f * fade / k, 12);
            Lower(o, from);
            int points = Math.Min(30, Math.Max(9, (int)(R * 0.3f) / 3 * 3));
            for (int i = 0; i < points; i++)
            {
                float a = 360f * i / points + c.Seed * 7, up = Out(U(t, 0.02f * (i % 3), 0.1f)), size = (i % 3 == 0 ? 26 : 14) * up * (1 - 0.4f * U(t, 0.35f, life));
                if (i % 3 == 0) Put(o, FxShape.Shard, FxRamp.Blackflame, Even(size), 0, Cos(a) * (R - 6), Sin(a) * (R - 6) + size * 0.4f, fade, 90);
                else Tongue(o, Cos(a) * (R - 6), Sin(a) * (R - 6), 14, t / 0.6f, i);
            }
            return life;
        }

        // The spiral's fire round the comma that stands in it (OldDemonKingArt.Curl): the licks it throws off, the way the
        // arm turns (Count 1 as angles grow).
        static float DemonCurl(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            const int licks = 9;
            float R = Math.Max(14, c.Size), way = c.Count == 1 ? 1 : -1, dir = c.Dir;
            FxLayers.Light(o, Black, R * 1.2f, 0.7f * (1 - t / life), 0, 0, 2);
            int from = o.Count;
            Put(o, FxShape.Scorch, Black, Even(2 * R * Out(U(t, 0, 0.1f))), c.Seed & 3, 0, 0, 0.7f * (1 - U(t, 0.4f, life)));
            (float X, float Y) At(float p)
            {
                float a = dir + way * (40 - 400 * p) + way * 60 * t, far = (R - 5) * (1 - 0.82f * p);
                return (Cos(a) * far, Sin(a) * far);
            }
            Lower(o, from);
            for (int i = 0; i < licks; i++)
            {
                float p = (i + 0.5f) / licks;
                var (x, y) = At(p);
                Tongue(o, x, y, 20 - 10 * p, (t - 0.14f * p) / 0.6f, i);
            }
            return life;
        }

        // A player's shadow strikes as they did a moment ago: two violet claws across, smoke that does not rise.
        static float DemonShade(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.5f;
            float R = Math.Max(16, c.Size), open = c.Width > 0 ? c.Width : 120;
            FxLayers.Light(o, FxRamp.Shade, R, 0.6f * (1 - t / life), Cos(c.Dir) * R * 0.4f, Sin(c.Dir) * R * 0.4f, 2);
            for (int k = 0; k < 3; k++)
            {
                // Three claws raking across side by side, each fat in the middle and hooked at its end.
                float u = (t - 0.03f * k) / 0.34f;
                if (u < 0 || u >= 1) continue;
                float swept = Out(Math.Min(1, 3.2f * u)), far = R * (0.96f - 0.21f * k), start = c.Dir - open * (0.46f - 0.05f * k);
                const int parts = 7;
                for (int i = 0; i < parts; i++)
                {
                    float p = i / (float)parts * swept, q = (i + 1) / (float)parts * swept, end = i == parts - 1 ? 0.8f : 1;
                    float a = start + open * 0.92f * p, b = start + open * 0.92f * q;
                    LineB(o, k == 1 ? Black : FxRamp.Shade, Cos(a) * far, Sin(a) * far, Cos(b) * far * end, Sin(b) * far * end, i is 0 or parts - 1 ? 1 : i is 1 or parts - 2 ? 2 : 3, 1 - u * u);
                }
            }
            for (int i = 0; i < 12; i++)
            {
                float a = c.Dir + open * ((i + 0.5f) / 12 - 0.5f), u = (t - 0.01f * i) / 0.4f;
                if (u < 0 || u >= 1) continue;
                Put(o, FxShape.Smoke, FxRamp.Shade, 8 + (int)(5 * u), Math.Min(3, (int)(u * 4)), Cos(a) * R * (0.5f + 0.5f * Out(u)), Sin(a) * R * (0.5f + 0.5f * Out(u)), 0.8f * (1 - u));
            }
            return life;
        }

        // A likeness that breaks: pale shards that hang where it stood, then fall inward and out.
        static float DemonGlass(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 0.8f;
            float R = Math.Max(12, c.Size);
            FxLayers.Light(o, FxRamp.Violet, R * 1.6f, 0.7f * (1 - t / life), 0, 8, 2);
            for (int i = 0; i < 26; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 731);
                float u = t / (0.5f + 0.3f * Rnd(c.Seed, i, 732));
                if (u >= 1) continue;
                float hang = u < 0.25f ? 0 : Out((u - 0.25f) / 0.75f), far = R * 0.35f + R * (0.2f + 0.8f * sr) * hang;
                Put(o, FxShape.Shard, i % 3 == 0 ? FxRamp.Violet : i % 3 == 1 ? FxRamp.Steel : FxRamp.Shade, 7 + 3 * (i % 3), i & 1, Cos(sa * 360) * far, Sin(sa * 360) * far * 0.8f + 12 - 26 * hang * u, 1 - u * u, sa * 720 + 220 * hang);
            }
            if (t < 0.16f) Put(o, FxShape.Glint, FxRamp.Violet, Odd(19 - 60 * t), 2, 0, 12, 1);
            return life;
        }

        // The mirror crown called (the origin is his heart): black light runs in along the floor from every side and
        // up over his head, where a ring of dark points turns, one more for each crown to come.
        static void DemonCrown(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Inner > 0 ? c.Inner : c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int from = o.Count;
            for (int i = 0; i < 40; i++)
            {
                float u = (t * (0.5f + 0.7f * p) + i * 0.618034f) % 1f, a = 360 * Rnd(c.Seed, i, 746) + 46 * u, far = 12 + R * (1 - u) * (1 - 0.4f * u);
                Put(o, i % 3 == 0 ? FxShape.Wisp : FxShape.Streak, i % 4 == 0 ? Black : FxRamp.Shade, i % 3 == 0 ? 7 : 14, i % 3 == 0 ? i & 3 : 1, Cos(a) * far, Sin(a) * far - 14, Math.Min(1, 4 * u) * (0.25f + 0.7f * p), a + 180 + 30 * u);
            }
            Put(o, FxShape.Broken, FxRamp.Violet, Even(2 * R), SkillFxArt.BrokenFrame(1, 6, (int)(t * 3)), 0, -14, 0.15f + 0.45f * p);
            Lower(o, from);
            for (int i = 0; i < 9; i++)
            {
                if (p < 0.08f * i) break;
                float a = i * 40 + t * 130, depth = Sin(a);
                Put(o, FxShape.Shard, i % 3 == 0 ? Black : FxRamp.Shade, 9, 1, Cos(a) * (15 + 5 * p), 42 + depth * 5, depth > 0 ? 0.55f : 1, 90);
            }
            for (int i = 0; i < 12; i++)
            {
                float u = (t * 1.2f + i / 12f) % 1f;
                Tongue(o, 11 * Sin(i * 97 + t * 60) * (1 - 0.5f * u), 34 + 14 * u, 9 + 5 * p, u, i);
            }
            if (p > 0.8f) Put(o, FxShape.Glint, FxRamp.Violet, Odd(7 + 14 * (p - 0.8f) * 5), 2, 0, 46, (p - 0.8f) * 5);
            FxLayers.Light(o, FxRamp.Violet, R * (0.4f + 0.3f * p), 0.2f + 0.5f * p, 0, 20, 2);
        }

        // Where a lance came down: the floor split, a high ring of black fire, splinters of black glass.
        static float DemonLance(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.05f;
            float R = Math.Max(20, c.Size);
            if (t < 0.06f) FxLayers.Light(o, Black, R * 2, 1, 0, 0, 4);
            FxLayers.Light(o, Black, R * 1.5f, 0.85f * (1 - t / life), 0, 0, 3);
            int from = o.Count;
            Put(o, FxShape.Scorch, Black, Even(2 * R * Out(U(t, 0, 0.08f))), c.Seed & 3, 0, 0, 0.9f * (1 - U(t, 0.6f, life)));
            for (int i = 0; i < 6; i++) Put(o, FxShape.Crack, Black, Even(R * 0.9f), i & 3, Cos(i * 60 + 20) * R * 0.5f, Sin(i * 60 + 20) * R * 0.5f, 1 - U(t, 0.3f, life), i * 60 + 20);
            FxLayers.Shock(o, Black, t, 0, R * 1.5f, 0, 0, 0.8f);
            FxLayers.Shock(o, FxRamp.Violet, t, 0.07f, R * 1.15f, 0, 0, 0.6f);
            Lower(o, from);
            // A pillar where it stands.
            for (int i = 0; i < 7; i++) Tongue(o, 6 * Sin(i * 71), 6 + i * 9 * Out(U(t, 0, 0.1f)), 24 - 2 * i, (t - 0.012f * i) / 0.55f, i);
            int rim = Math.Max(12, (int)(R * 0.5f));
            for (int i = 0; i < rim; i++)
            {
                float a = 360f * i / rim, far = (R - 6) * Out(U(t, 0, 0.12f));
                Tongue(o, Cos(a) * far, Sin(a) * far, 15 + 9 * Rnd(c.Seed, i, 741), (t - 0.06f * Rnd(c.Seed, i, 742)) / 0.7f, i);
            }
            for (int i = 0; i < 22; i++)
            {
                float a = i * 137.5f, u = t / (0.45f + 0.3f * Rnd(c.Seed, i, 743));
                if (u >= 1) continue;
                float far = R * (0.2f + 1.25f * Out(u) * (0.5f + 0.5f * Rnd(c.Seed, i, 744)));
                Put(o, FxShape.Shard, i % 3 == 0 ? Black : FxRamp.Shade, 8 + 3 * (i % 3), 0, Cos(a) * far, Sin(a) * far + 30 * u * (1 - u) * 2, 1 - u * u, a + 240 * u);
            }
            return life;
        }

        // The lances gone to ash: flakes drifting down over the hall, a red spark in some.
        static float DemonAsh(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.4f;
            float R = Math.Max(32, c.Size);
            for (int i = 0; i < 64; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 751);
                float u = (t - 0.6f * Rnd(c.Seed, i, 752)) / 1.7f;
                if (u < 0 || u >= 1) continue;
                float x = Cos(sa * 360) * R * (float)Math.Sqrt(sr) + 7 * Sin(t * 150 + i * 53), y = Sin(sa * 360) * R * (float)Math.Sqrt(sr) + 34 * (1 - u);
                Put(o, i % 6 == 0 ? FxShape.Ember : FxShape.Dot, i % 6 == 0 ? Black : i % 2 == 0 ? FxRamp.Plain : FxRamp.Shade, i % 6 == 0 ? 6 : 3 + (i & 1), i % 6 == 0 ? 1 : 0, x, y, Math.Min(1, 5 * u) * Math.Min(1, 2 - 2 * u));
            }
            return life;
        }

        // The last night drawn up (the origin is the middle of the hall): the light sinks toward him from the rim, the
        // floor smokes black, sparks of a light that will not last.
        static void DemonDusk(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Inner > 0 ? c.Inner : c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int from = o.Count;
            for (int i = 0; i < 44; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 761);
                float u = (t * 0.6f + i * 0.618034f) % 1f, far = R * (float)Math.Sqrt(sr) * (1 - 0.3f * u);
                Put(o, FxShape.Plume, FxRamp.Shade, Even(12 + 16 * u), Math.Min(5, (int)(u * 6)), Cos(sa * 360) * far, Sin(sa * 360) * far + 12 * u, (0.2f + 0.7f * p) * Math.Min(1, 5 * u) * (1 - u));
            }
            for (int i = 0; i < 22; i++)
            {
                float u = (t * (0.7f + p) + i * 0.381966f) % 1f, a = 360 * Rnd(c.Seed, i, 764), far = R * (1 - u * u);
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Gold : FxRamp.Violet, 16, 1, Cos(a) * far, Sin(a) * far, Math.Min(1, 4 * u) * (1 - u) * (1.2f - 0.6f * p), a + 180);
            }
            Lower(o, from);
            for (int i = 0; i < 34; i++)
            {
                // Black fire licking up all over the floor, more of it as the night comes.
                (float sa, float sr) = Strewn(c.Seed, i, 765);
                if (Rnd(c.Seed, i, 766) > p * 1.1f) continue;
                float far = R * (float)Math.Sqrt(sr);
                Tongue(o, Cos(sa * 360) * far, Sin(sa * 360) * far, 10 + 12 * p, (t * 1.3f + i * 0.618f) % 1f, i);
            }
            FxLayers.Light(o, FxRamp.Violet, R * 0.8f, 0.3f * (1 - p), 0, 0, 1);
        }

        // One wave of it: a wall of black fire from his feet to the walls, and what it leaves burning.
        static float DemonNight(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.0f;
            float R = Math.Max(48, c.Size), far = 10 + R * U(t, 0, 0.42f);
            FxLayers.Light(o, Black, Math.Min(150, far), 0.9f * (1 - t / life), 0, 0, 3);
            int from = o.Count;
            Front(o, Black, far, 3, 1 - U(t, 0.4f, 0.55f));
            Front(o, FxRamp.Shade, far - 9, 3, 0.8f * (1 - U(t, 0.36f, 0.5f)));
            Lower(o, from);
            for (int ring = 0; ring < 5; ring++)
            {
                float at = R * (ring + 0.8f) / 5.2f, born = 0.42f * at / R;
                int many = 8 + ring * 6;
                for (int i = 0; i < many; i++)
                {
                    float a = 360f * (i + 0.5f * (ring & 1)) / many + 8 * Rnd(c.Seed, ring * 50 + i, 771);
                    Tongue(o, Cos(a) * at, Sin(a) * at, 26 + 12 * Rnd(c.Seed, ring * 50 + i, 772), (t - born) / 0.45f, i + ring);
                }
            }
            return life;
        }

        // Morning after all: bars of light lean across the hall, the dark falls off in flakes, warm motes go up.
        static float DemonDawn(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 3f;
            float R = Math.Max(48, c.Size), u = t / life;
            if (t < 0.1f) FxLayers.Light(o, FxRamp.Holy, R * 1.3f, 1, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Holy, R, 0.75f * Math.Min(1, 2.4f - 2.4f * u), 0, 0, 3);
            int from = o.Count;
            Front(o, FxRamp.Holy, 10 + R * 1.1f * Out(U(t, 0, 0.7f)), 3, 1 - U(t, 0.3f, 0.7f));
            for (int k = 0; k < 7; k++)
            {
                // Leaning bars from a window high in the east.
                float x = -R + 2 * R * (k + 0.5f) / 7 + 8 * Sin(k * 131), wide = Math.Min(1, t / 0.5f) * Math.Min(1, 3 - 3 * u);
                for (int n = 0; n < 3; n++)
                    for (int m = 0; m < 3; m++)
                    {
                        float y0 = R * (0.9f - 0.42f * m), y1 = y0 - R * 0.8f;
                        LineB(o, FxRamp.Holy, x + 0.4f * y0 + n * 3, y0, x + 0.4f * y1 + n * 3, y1, 3, 0.2f * wide * (0.7f + 0.3f * Sin(t * 60 + k * 70)));
                    }
            }
            Lower(o, from);
            for (int i = 0; i < 40; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 781);
                float v = t / (0.6f + 0.5f * Rnd(c.Seed, i, 782));
                if (v >= 1) continue;
                Put(o, FxShape.Shard, i % 3 == 0 ? FxRamp.Violet : FxRamp.Shade, 8 + 3 * (i % 4), i & 1, Cos(sa * 360) * R * (float)Math.Sqrt(sr) * (1 + 0.25f * v), Sin(sa * 360) * R * (float)Math.Sqrt(sr) + 20 - 46 * v * v, Math.Min(1, 2 - 2 * v), sa * 720 + 200 * v);
            }
            for (int i = 0; i < 46; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 783);
                float v = (t - 0.2f - 0.9f * Rnd(c.Seed, i, 784)) / 1.7f;
                if (v < 0 || v >= 1) continue;
                Put(o, i % 5 == 0 ? FxShape.Glint : FxShape.Dot, i % 4 == 0 ? FxRamp.Gold : FxRamp.Holy, i % 5 == 0 ? 7 : 2, i % 5 == 0 ? 0 : 1, Cos(sa * 360) * R * sr, Sin(sa * 360) * R * sr + 30 * v, Math.Min(1, 5 * v) * (1 - v));
            }
            return life;
        }
    }
}
