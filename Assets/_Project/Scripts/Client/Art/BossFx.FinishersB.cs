using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The finishers' own effects of the black knight, the shrine samurai, the tide serpent, the silk mother (F2, Docs/BossFinishers.md 4; what each is told: BossFx's comment and
    // WorldView.Finisher.cs OwnOf). Each at most FinisherMost pieces and FxLayers.FinisherMostLights lights at once;
    // wide rings and floor marks Low or Ground, so the warnings and the green safe ground read through them.
    static partial class BossEffects
    {
        static bool FinishersB(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.KnightGather: KnightGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.KnightJudgement: life = KnightJudgement(c, t, o); return true;
                case BossFx.KnightRift: life = KnightRift(c, t, o); return true;
                case BossFx.SamuraiGather: SamuraiGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SamuraiFlash: life = SamuraiFlash(c, t, o); return true;
                case BossFx.SamuraiPetals: life = SamuraiPetals(c, t, o); return true;
                case BossFx.SerpentGather: SerpentGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SerpentTsunami: life = SerpentTsunami(c, t, o); return true;
                case BossFx.SerpentFoam: life = SerpentFoam(c, t, o); return true;
                case BossFx.SilkLegsGather: SilkLegsGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SilkLegs: life = SilkLegs(c, t, o); return true;
                case BossFx.SilkLegsVenom: life = SilkLegsVenom(c, t, o); return true;
                case BossFx.SilkWebGather: SilkWebGather(c, t, o); life = float.MaxValue; return true;
                case BossFx.SilkWebBurst: life = SilkWebBurst(c, t, o); return true;
                case BossFx.SilkWebShreds: life = SilkWebShreds(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // ---- shared by these four ----

        static float AngleB(float y, float x) => (float)(Math.Atan2(y, x) * 180 / Math.PI);
        static int Len4(float length) => Math.Max(4, 4 * (int)Math.Round(length / 4));

        // Two numbers 0 to 1 for the i-th of a set, spread evenly over the square (no clumps), turned by the seed.
        static (float u, float v) Strewn(int seed, int i, int salt)
        {
            float u = (i + 1) * 0.7548777f + Rnd(seed, 0, salt), v = (i + 1) * 0.5698403f + Rnd(seed, 1, salt);
            return (u - (float)Math.Floor(u), v - (float)Math.Floor(v));
        }

        // A thin line from one point to another, brightest at the second: a thread, a leg's stroke, a cut.
        static void LineB(List<FxStamp> o, FxRamp m, float x0, float y0, float x1, float y1, int thick, float alpha, bool ground = false)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 3) return;
            Put(o, FxShape.Streak, m, Len4(length), thick, (x0 + x1) / 2, (y0 + y1) / 2, alpha, AngleB(dy, dx), ground);
        }

        // ---- the black knight · 심판의 일격 ----

        // The hammer held up to the sky taking in light (the origin is the hammer's head; his feet are under it). A
        // pillar of pale light stands up off the head and thickens; sparks and motes of steel are drawn in to it;
        // rings close on it under the warnings; the joints of his armour glow red and hotter as the wind-up fills,
        // heat lifting off them, the floor under him reddening. At the end the head throbs.
        static void KnightGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            float feet = -0.47f * R;
            bool throb = p > 0.8f;
            float beat = throb ? 0.5f + 0.5f * Sin(t * 1400) : 0;
            // The floor under him taking the heat.
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.8f + 0.8f * p)), 0, 0, feet, 0.25f + 0.45f * p, 0, true);
            for (int k = 0; k < 2; k++)
            {
                float u = (t * 0.8f + 0.5f * k) % 1f;
                int from = o.Count;
                Put(o, FxShape.Broken, FxRamp.Steel, Even(2 * R * (1 - u) * (1 - u) + 12), SkillFxArt.BrokenFrame(1, 4, (int)(t * 5) + 3 * k), 0, 0, Math.Min(1, 3 * u) * (0.3f + 0.4f * p));
                Lower(o, from);
            }
            // The pillar of light off the hammer's head: a wide faint shell, a thin bright core, motes running up it.
            float high = R * (0.7f + 1.1f * p);
            BeamBody(o, FxRamp.Steel, high, Even(6 + 6 * p + 2 * beat), (int)(t * 10) & 3, 90, 0.3f + 0.25f * p, 0, 2);
            BeamBody(o, FxRamp.Steel, high * 0.92f, 2 + (p > 0.5f ? 2 : 0), (int)(t * 14) & 3, 90, 0.6f + 0.4f * p, 0, 2);
            for (int i = 0; i < 6; i++)
            {
                float u = (t * (0.9f + 0.5f * Rnd(c.Seed, i, 110)) + Rnd(c.Seed, i, 111)) % 1f;
                Put(o, FxShape.Dot, FxRamp.Steel, 1 + (i & 1), 3, (Rnd(c.Seed, i, 112) - 0.5f) * (6 + 6 * p), 4 + u * high, (0.4f + 0.6f * p) * Math.Min(1, 3 * (1 - u)));
            }
            // Sparks drawn in to the head from all round, red far off and white as they arrive.
            int sparks = 8 + (int)(12 * p);
            for (int i = 0; i < sparks; i++)
            {
                float speed = 0.9f + 0.6f * Rnd(c.Seed, i, 113);
                float u = (t * speed + Rnd(c.Seed, i, 114)) % 1f;
                float angle = i * 137.5f + 40 * Rnd(c.Seed, i, 115) + 60 * u;
                float far = R * 0.95f * (1 - u) * (1 - u) + 5;
                Put(o, FxShape.Streak, u < 0.55f ? FxRamp.Fire : FxRamp.Steel, Even(4 + 8 * (1 - u)), 1 + (i & 1), Cos(angle) * far, Sin(angle) * far * 0.9f,
                    Math.Min(1, 3 * u) * (0.45f + 0.5f * p), angle + 180 + 25);
            }
            // The joints of his armour: red, then orange, then yellow; heat lifting off them.
            int shade = p < 0.35f ? 1 : p < 0.7f ? 2 : 3;
            for (int i = 0; i < 7; i++)
            {
                float x = (Rnd(c.Seed, i, 116) - 0.5f) * R * 0.42f, y = feet + R * (0.12f + 0.36f * Rnd(c.Seed, i, 117));
                bool on = (((int)(t * 9) + i * 5) % 7) != 0;
                Put(o, FxShape.Dot, p < 0.35f ? FxRamp.Danger : FxRamp.Fire, 1 + (i % 3 == 0 ? 1 : 0), shade, x, y, on ? 0.35f + 0.65f * p : 0.2f);
                float u = (t * 0.8f + Rnd(c.Seed, i, 118)) % 1f;
                if (p > 0.3f) Put(o, FxShape.Streak, FxRamp.Fire, 4 + 2 * (i & 1), 1, x + 1.5f * Sin(t * 300 + i * 80), y + 3 + 16 * u, (p - 0.2f) * Math.Min(1, 3 * (1 - u)), 90);
            }
            // The head itself: a white core, a star, and at the end a ring thrown off it.
            Put(o, FxShape.Lump, FxRamp.Steel, Even(5 + 7 * p + 2 * beat), ((int)(t * 16) & 3), 0, 0, 0.7f + 0.3f * p);
            Put(o, FxShape.Glint, FxRamp.Steel, Odd(8 + 18 * p + 4 * beat), p > 0.6f ? 2 : 1, 0, 0, 0.55f + 0.45f * p);
            if (throb)
            {
                float u = (t * 2.5f) % 1f;
                int from = o.Count;
                Put(o, FxShape.Shock, FxRamp.Steel, Even(R * (0.4f + 0.7f * u)), u < 0.5f ? 0 : 1, 0, 0, 0.8f * (1 - u));
                Lower(o, from);
                FxLayers.Light(o, FxRamp.Steel, R * 0.6f, 0.5f + 0.4f * beat, 0, 0, 3);
            }
            FxLayers.Light(o, FxRamp.Steel, R * (0.5f + 0.6f * p), 0.35f + 0.45f * p, 0, 0, 2);
            FxLayers.Light(o, FxRamp.Fire, R * (0.4f + 0.4f * p), 0.2f + 0.4f * p, 0, feet + R * 0.2f, 1);
        }

        // The splits his blow opens in the arena's floor, the same for the blow and for what it leaves: ten long ones
        // that fork near their ends and six short ones between, open how far they have run (0 to 1). Hot: glowing
        // (0), dull (1) or dark (2) by cooled(i). Deep: a black crack under each.
        static void KnightSplits(List<FxStamp> o, int seed, float R, float open, float alpha, bool deep, float t, float coolAt)
        {
            for (int i = 0; i < 16; i++)
            {
                bool minor = i >= 10;
                float angle = minor ? (i - 10 + 0.5f + 0.3f * Rnd(seed, i, 120)) / 6 * 360 : (i + 0.5f * Rnd(seed, i, 120)) / 10 * 360;
                float reach = R * (minor ? 0.2f + 0.16f * Rnd(seed, i, 121) : 0.62f + 0.36f * Rnd(seed, i, 121));
                // Each cools in its own time, the short and the far ends first.
                float late = minor ? -0.4f : 1.2f * Rnd(seed, i, 122);
                int cooled = t < coolAt + late ? 0 : t < coolAt + 1.6f + late ? 1 : 2;
                int root = SkillFxArt.Step4(reach * (minor ? 1 : 0.6f) * Math.Min(1, open * (minor ? 1 : 1.6f)));
                float cx = Cos(angle) * root / 2, cy = Sin(angle) * root / 2;
                if (deep) Put(o, FxShape.Crack, FxRamp.Smoke, root, i & 3, cx, cy, alpha, angle, true);
                Put(o, FxShape.Crack, FxRamp.Fire, root, SkillFxArt.SplitFrame(i + seed, cooled), cx, cy, 0.95f * alpha, angle, true);
                if (minor) continue;
                float run = U(open, 0.55f, 1);
                if (run <= 0) continue;
                float ex = Cos(angle) * root, ey = Sin(angle) * root;
                for (int fork = 0; fork < 2; fork++)
                {
                    float turn = angle + (fork == 0 ? 1 : -1) * (14 + 16 * Rnd(seed, i, 123 + fork));
                    int length = SkillFxArt.Step4(reach * (fork == 0 ? 0.42f : 0.24f) * run);
                    float fx = ex + Cos(turn) * length / 2, fy = ey + Sin(turn) * length / 2;
                    if (deep && fork == 0) Put(o, FxShape.Crack, FxRamp.Smoke, length, (i + 1) & 3, fx, fy, alpha, turn, true);
                    Put(o, FxShape.Crack, FxRamp.Fire, length, SkillFxArt.SplitFrame(i + fork + 1 + seed, Math.Min(2, cooled + fork)), fx, fy, 0.9f * alpha, turn, true);
                }
            }
        }

        // The hammer come down. A shaft of light down onto the spot and a white ball; three waves out over the floor
        // (low, under the warnings); the floor split from the middle to the arena's edge, glowing in the splits; dust
        // thrown off in two rounds; slabs and stones thrown up; white and red sparks; heat spurting from the splits.
        static float KnightJudgement(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.4f;
            float R = Math.Max(32, c.Size);
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Steel, R * 1.5f, 1, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Steel, R * 0.9f, 0.9f * U(0.9f - t, 0, 0.7f), 0, 0, 2);
            FxLayers.Light(o, FxRamp.Fire, R * 0.8f, 0.7f * U(1.3f - t, 0, 0.9f));
            Put(o, FxShape.Glow, FxRamp.Steel, Even(2 * R * (0.35f + 0.5f * Out(U(t, 0, 0.2f)))), 0, 0, 0, 0.7f * U(0.7f - t, 0, 0.5f), 0, true);
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * 1.3f), 0, 0, 0, 0.6f * U(t, 0.1f, 0.3f) * U(life - t, 0, 0.6f), 0, true);
            FxLayers.Scorch(o, t, 0.1f, life, R * 0.3f, c.Seed);
            KnightSplits(o, c.Seed, R, Out(U(t, 0, 0.22f)), U(life - t, 0, 0.5f), false, t, 0.55f);
            for (int ring = 0; ring < 3; ring++)
            {
                int from = o.Count;
                FxLayers.Shock(o, ring == 1 ? FxRamp.Fire : FxRamp.Steel, t, 0.1f * ring, R * (0.4f + 0.28f * ring), 0, 0, 0.36f + 0.06f * ring);
                Lower(o, from);
            }
            // Dust off the blow, and again further out as the wave passes.
            Dust(o, FxRamp.Dust, 12, t, 0.02f, R * 0.22f, R * 0.3f + 6, c.Seed, 0, 360, 0.7f);
            Dust(o, FxRamp.Dust, 12, t, 0.16f, R * 0.62f, R * 0.25f, c.Seed + 7, 15, 360, 0.7f);
            // The shaft of light the head came down in, thinning; the ball where it struck.
            if (t < 0.22f)
            {
                float thin = 1 - t / 0.22f;
                BeamBody(o, FxRamp.Steel, R * 0.9f, Even(4 + 10 * thin), (int)(t * 30) & 3, 90, 0.5f + 0.5f * thin, 0, 4);
                Put(o, FxShape.Glint, FxRamp.Steel, Odd(Math.Min(41, R * 0.36f) * (0.6f + 0.4f * thin)), 2, 0, 3, thin);
            }
            FxLayers.Ball(o, FxRamp.Steel, t, 0, R * 0.3f, c.Seed & 3);
            FxLayers.Pall(o, t, 0.25f, R * 0.26f, 0, 4, 0.5f);
            // Heat spurting up out of the long splits, part way along them.
            for (int i = 0; i < 10; i++)
            {
                float u = (t - 0.12f - 0.02f * i) / 0.6f;
                if (u < 0 || u >= 1) continue;
                float angle = (i + 0.5f * Rnd(c.Seed, i, 120)) / 10 * 360, far = R * (0.3f + 0.3f * Rnd(c.Seed, i, 126));
                int size = Even(6 + 8 * (float)Math.Sin(u * Math.PI));
                Put(o, FxShape.Flame, FxRamp.Fire, size, ((int)(t * 14) + i) & 3, Cos(angle) * far, Sin(angle) * far + size / 2f - 2, 1 - u * u);
            }
            FxLayers.Rubble(o, FxRamp.Dust, 10, t, 0.03f, R * 0.7f, c.Seed);
            FxLayers.Rubble(o, FxRamp.Steel, 6, t, 0.02f, R * 0.35f, c.Seed + 3);
            FxLayers.Embers(o, FxRamp.Steel, 12, t, 0, R * 0.8f, c.Seed, 0, 0, 360, 0, 0.4f);
            FxLayers.Embers(o, FxRamp.Fire, 14, t, 0.05f, R * 0.6f, c.Seed + 5, 0, 0, 360, 0, 0.55f);
            FxLayers.Plumes(o, 5, t, 0.75f, R * 0.6f, c.Seed, 0, 6, 0.6f);
            return life;
        }

        // What it leaves: the same splits, black and deep, their glow going dull and then dark; soot in the middle;
        // smoke lifting out of them (under the warnings); cinders winking along them; grit drifting.
        static float KnightRift(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5f;
            float R = Math.Max(32, c.Size);
            float fade = U(life - t, 0, 1.2f);
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 0.8f), 4 + (c.Seed & 3), 0, 0, 0.7f * U(t, 0, 0.4f) * fade, 0, true);
            if (t < 1.8f) Put(o, FxShape.Glow, FxRamp.Fire, Even(R * 1.2f), 0, 0, 0, 0.5f * U(1.8f - t, 0, 1.4f), 0, true);
            KnightSplits(o, c.Seed, R, 1, fade, true, t, 0.5f);
            // Smoke out of the long splits.
            for (int i = 0; i < 9; i++)
            {
                float strength = U(t, 0.2f, 0.9f) * U(4.2f - t, 0, 1.2f);
                if (strength <= 0) break;
                float u = (t * 0.42f + Rnd(c.Seed, i, 127)) % 1f;
                float angle = (i + 0.5f * Rnd(c.Seed, i, 120)) / 10 * 360, far = R * (0.2f + 0.6f * Rnd(c.Seed, i, 128));
                int from = o.Count;
                Put(o, FxShape.Plume, FxRamp.Smoke, Even(8 + 8 * u), Math.Min(5, 1 + (int)(u * 5)), Cos(angle) * far + 3 * Sin(t * 50 + i * 90), Sin(angle) * far + 2 + u * 28,
                    0.7f * strength * (1 - 0.6f * u));
                Lower(o, from);
            }
            // Cinders along them while they are still warm; grit all the while.
            for (int i = 0; i < 14; i++)
            {
                float angle = ((i % 10) + 0.5f * Rnd(c.Seed, i % 10, 120)) / 10 * 360, far = R * (0.1f + 0.5f * Rnd(c.Seed, i, 129));
                if (t < 2.6f + Rnd(c.Seed, i, 130) && (((int)(t * 5) + i * 3) % 4) != 0)
                    Put(o, FxShape.Dot, FxRamp.Fire, 1 + (i & 1), t < 1.2f ? 3 : 2, Cos(angle) * far, Sin(angle) * far, 0.9f);
                float u = (t * 0.3f + Rnd(c.Seed, i, 131)) % 1f;
                Put(o, FxShape.Dot, i % 3 == 0 ? FxRamp.Steel : FxRamp.Smoke, 1, 2, (Rnd(c.Seed, i, 132) - 0.5f) * R * 1.5f + 4 * Sin(t * 60 + i * 37),
                    (Rnd(c.Seed, i, 133) - 0.5f) * R * 1.2f + u * 26, 0.8f * fade * Math.Min(1, 3 * (1 - u)));
            }
            FxLayers.Light(o, FxRamp.Fire, R * 0.7f, 0.5f * U(2.2f - t, 0, 2.2f));
            return life;
        }

        // ---- the shrine samurai · 오의 천섬 ----

        // A petal: a sliver of pink lying at a slant; pale ones among them.
        static void Petal(List<FxStamp> o, int i, float x, float y, float alpha, float turn, bool ground = false) =>
            Put(o, FxShape.Shard, i % 5 == 0 ? FxRamp.Steel : FxRamp.Crystal, 4 + (i % 3), i % 4 == 0 ? 2 : 0, x, y, alpha, turn, ground);

        // The cuts of the technique: Count lines (0: nine) across the arena, each a chord that passes the ring of safe
        // ground round her (safe) and never through it. Where its middle is, its way and half its length.
        static (float x, float y, float way, float half) SamuraiCut(int seed, int k, int n, float R, float safe)
        {
            float way = (k * 4 % n + 0.7f * Rnd(seed, k, 140)) / n * 360 + 37 * (seed & 7) - 90;
            float off = safe + 4 + (R * 0.72f - safe) * ((k * 0.618034f + Rnd(seed, 0, 141)) % 1f);
            return (Cos(way + 90) * off, Sin(way + 90) * off, way, (float)Math.Sqrt(Math.Max(0, R * R - off * off)) * 0.97f);
        }

        // The ground she stands safe in is a fifth of the reach (1.6 of 8 tiles): nothing is laid inside it.
        const float SamuraiSafe = 0.2f;

        // Petals hanging still in the air all over the arena, more of them as the wind-up fills, none in the safe
        // ring round her; the barrier's ring of petals at the arena's edge shining (low), a ring closing in from it;
        // at the end the edge of her blade catches the light.
        static void SamuraiGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(32, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            float safe = R * SamuraiSafe + 6;
            // The barrier: a broken ring turning slowly, and petals round it lit one after another.
            int from = o.Count;
            Put(o, FxShape.Broken, FxRamp.Crystal, Even(2 * R), SkillFxArt.BrokenFrame(1, 8, (int)(t * 3)), 0, 0, 0.3f + 0.5f * p);
            Put(o, FxShape.Edge, FxRamp.Crystal, Even(2 * R + 6), 1, 0, 0, 0.15f + 0.3f * p);
            for (int i = 0; i < 28; i++)
            {
                float angle = i * 360f / 28 + 6 * t, wave = 0.5f + 0.5f * Sin(t * 220 - i * 360f / 7);
                Put(o, FxShape.Lump, FxRamp.Crystal, 4 + 2 * (i & 1), 4 * (wave > 0.7f ? 0 : 1 + (i & 1)) + (i & 3), Cos(angle) * R, Sin(angle) * R, (0.35f + 0.6f * p) * (0.5f + 0.5f * wave));
            }
            float u = (t * 0.5f) % 1f;
            Put(o, FxShape.Edge, FxRamp.Crystal, Even(2 * (safe + (R - safe) * (1 - u) * (1 - u))), 1, 0, 0, Math.Min(1, 4 * u) * (1 - u) * (0.3f + 0.4f * p));
            Lower(o, from);
            // The petals held in the air: each comes to be at its own moment of the wind-up and then only shimmers.
            const int petals = 96;
            for (int i = 0; i < petals; i++)
            {
                float born = 0.85f * i / petals - 0.12f;
                if (p < born) break;
                (float sa, float sr) = Strewn(c.Seed, i, 142);
                float angle = sa * 360, far = (float)Math.Sqrt(safe * safe + (R * R * 0.88f - safe * safe) * sr);
                float shimmer = 0.75f + 0.25f * Sin(t * 160 + i * 53);
                Petal(o, i, Cos(angle) * far, Sin(angle) * far + 1.2f * Sin(t * 90 + i * 71), Math.Min(1, (p - born) * 8) * shimmer, Rnd(c.Seed, i, 144) * 180);
            }
            // The edge of her blade, at the end (on herself: her picture is there, no ground is hidden).
            if (p > 0.7f)
            {
                float glint = U(p, 0.7f, 1);
                Put(o, FxShape.Glint, FxRamp.Steel, Odd(5 + 8 * glint + 2 * Sin(t * 1200)), 1, 0, R * 0.07f, 0.6f + 0.4f * glint);
            }
            FxLayers.Light(o, FxRamp.Crystal, R * (0.5f + 0.3f * p), 0.25f + 0.35f * p, 0, 0, 2);
        }

        // Every cut at once: Count white lines drawn across the arena in an instant, brightest at their middles, pink
        // as they fade; a glint at each; the barrier's ring thrown outward; and the held petals let go in a storm
        // that turns round her and out. Nothing in the safe ring.
        static float SamuraiFlash(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(32, c.Size), safe = R * SamuraiSafe + 6;
            int cuts = c.Count > 0 ? c.Count : 9;
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Steel, R * 1.2f, 0.9f, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Crystal, R * 0.9f, 0.7f * U(0.9f - t, 0, 0.7f), 0, 0, 2);
            // The barrier going, and two waves out (low).
            int from = o.Count;
            if (t < 0.5f) Put(o, FxShape.Broken, FxRamp.Crystal, Even(2 * R * (1 + 0.12f * Out(t / 0.5f))), SkillFxArt.BrokenFrame(2, 8, (int)(t * 12)), 0, 0, 0.8f * (1 - t / 0.5f));
            FxLayers.Shock(o, FxRamp.Crystal, t, 0.02f, R * 0.6f, 0, 0, 0.4f);
            FxLayers.Shock(o, FxRamp.Steel, t, 0.12f, R * 0.85f, 0, 0, 0.45f);
            Lower(o, from);
            // The storm of petals: turning round her, further out as they go, lifting and thinning.
            const int petals = 64;
            for (int i = 0; i < petals; i++)
            {
                float own = 0.75f + 0.4f * Rnd(c.Seed, i, 145), u = t / own;
                if (u >= 1) continue;
                (float sa, float sr) = Strewn(c.Seed, i, 142);
                float start = (float)Math.Sqrt(safe * safe + (R * R * 0.8f - safe * safe) * sr);
                float angle = sa * 360 + (120 + 80 * Rnd(c.Seed, i, 146)) * Out(u) * (start < R * 0.5f ? 1.3f : 0.8f);
                float far = Math.Max(safe, start + R * 0.25f * Out(u));
                Petal(o, i, Cos(angle) * far, Sin(angle) * far + 14 * u, Math.Min(1, 2.4f - 2.4f * u), angle + 90 + 400 * u);
            }
            // The wind that carries them: short pink streaks running round her.
            for (int i = 0; i < 24; i++)
            {
                float u = (t - 0.02f * (i % 6)) / 0.7f;
                if (u < 0 || u >= 1) continue;
                float far = safe + 6 + (R * 0.9f - safe) * ((i * 0.618034f) % 1f) + R * 0.1f * u, angle = i * 137.5f + (150 - 60 * far / R) * Out(u);
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Steel : FxRamp.Crystal, 16 + 4 * (i % 3), 2, Cos(angle) * far, Sin(angle) * far, 0.9f * Math.Min(1, 6 * u) * (1 - u), angle + 90);
            }
            // The cuts.
            for (int k = 0; k < cuts; k++)
            {
                (float x, float y, float way, float half) = SamuraiCut(c.Seed, k, cuts, R, safe);
                float dx = Cos(way), dy = Sin(way), drawn = half * (0.35f + 0.65f * Out(U(t, 0, 0.05f)));
                bool white = t < 0.14f;
                float alpha = white ? 1 : t < 0.32f ? 0.9f : 0.8f * U(0.75f - t, 0, 0.43f);
                if (alpha <= 0) continue;
                int thick = t < 0.32f ? 3 : 1;
                var m = white ? FxRamp.Steel : FxRamp.Crystal;
                LineB(o, m, x - dx * drawn, y - dy * drawn, x, y, thick, alpha);
                LineB(o, m, x + dx * drawn, y + dy * drawn, x, y, thick, alpha);
                if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Steel, Odd(13 - 60 * t), 2, x, y, 1, way);
                // Petals cut and flung along it.
                float u = t / 0.45f;
                if (u < 1)
                    for (int side = -1; side <= 1; side += 2)
                        Put(o, FxShape.Ember, FxRamp.Crystal, 3 + (int)(3 * (1 - u)), u < 0.5f ? 0 : 1, x + side * dx * half * (0.2f + 0.7f * Out(u)), y + side * dy * half * (0.2f + 0.7f * Out(u)),
                            1 - u * u, side > 0 ? way : way + 180);
            }
            return life;
        }

        // After: the cuts left as thin lines on the floor, fading; petals coming down slowly all over the arena,
        // swaying; those that have landed lying on the floor a while. Nothing in the safe ring.
        static float SamuraiPetals(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5f;
            float R = Math.Max(32, c.Size), safe = R * SamuraiSafe + 6;
            int cuts = c.Count > 0 ? c.Count : 9;
            float fade = U(life - t, 0, 1.2f);
            for (int k = 0; k < cuts; k++)
            {
                (float x, float y, float way, float half) = SamuraiCut(c.Seed, k, cuts, R, safe);
                float dx = Cos(way), dy = Sin(way), alpha = 0.55f * U(3f + 0.1f * k - t, 0, 2.2f);
                if (alpha <= 0) continue;
                var m = t < 0.8f ? FxRamp.Steel : FxRamp.Crystal;
                LineB(o, m, x - dx * half, y - dy * half, x, y, 1, alpha, true);
                LineB(o, m, x + dx * half, y + dy * half, x, y, 1, alpha, true);
            }
            // Coming down: each falls, lands, lies there, and another starts.
            for (int i = 0; i < 64; i++)
            {
                float u = (t * (0.22f + 0.12f * Rnd(c.Seed, i, 147)) + Rnd(c.Seed, i, 148)) % 1f;
                (float sa, float sr) = Strewn(c.Seed, i, 147);
                float angle = sa * 360, far = (float)Math.Sqrt(safe * safe + (R * R * 0.95f - safe * safe) * sr);
                float x = Cos(angle) * far, y = Sin(angle) * far;
                if (u < 0.7f)
                {
                    float fall = u / 0.7f;
                    Petal(o, i, x + 5 * Sin(fall * 500 + i * 40) * (1 - fall), y + 26 * (1 - fall), fade * Math.Min(1, 5 * fall), 40 * Sin(fall * 700 + i * 90) + Rnd(c.Seed, i, 144) * 180);
                }
                else Petal(o, i, x, y, fade * 0.8f * (1 - (u - 0.7f) / 0.3f), Rnd(c.Seed, i, 144) * 180, true);
            }
            // Those the storm left lying.
            for (int i = 0; i < 28; i++)
            {
                (float sa, float sr) = Strewn(c.Seed, i, 149);
                float angle = sa * 360, far = (float)Math.Sqrt(safe * safe + (R * R - safe * safe) * sr);
                Petal(o, i + 1, Cos(angle) * far, Sin(angle) * far, 0.7f * U(t, 0, 0.4f) * U(life - 0.04f * i - t, 0, 1.5f), Rnd(c.Seed, i, 151) * 180, true);
            }
            FxLayers.Light(o, FxRamp.Crystal, R * 0.6f, 0.35f * U(2f - t, 0, 2f), 0, 0, 2);
            return life;
        }

        // ---- the tide serpent · 해일 ----

        // A place in the half of the arena the wave takes: along its way (0 the middle line to 1 the edge) and
        // across it (-1 to 1 of the chord there).
        static (float x, float y) SerpentHalf(float dir, float R, float along, float across)
        {
            float d = R * along, w = (float)Math.Sqrt(Math.Max(0, R * R - d * d)) * across;
            return (Cos(dir) * d - Sin(dir) * w, Sin(dir) * d + Cos(dir) * w);
        }

        // Water standing up into a wall along the arena's edge on the side it will take (Dir), higher as the wind-up
        // fills and highest in the middle, heaving, foam along its head and drops blown off it; the water of that
        // half drawn out toward it in thin runs and arcs (low). Nothing on the other half.
        static void SerpentGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Inner > 0 ? c.Inner : c.Size), p = Math.Clamp(c.Progress, 0, 1);
            // The floor of that half going out to the wall: arcs running outward, runs of water along the way.
            int from = o.Count;
            for (int i = 0; i < 26; i++)
            {
                float u = (t * (0.5f + 0.4f * Rnd(c.Seed, i, 160)) + i * 0.618034f) % 1f;
                (float x, float y) = SerpentHalf(c.Dir, R, 0.1f + 0.75f * u, ((i * 0.7548777f) % 1f - 0.5f) * 1.8f);
                if (i % 4 == 0) Water(o, 6, 1, t, i, x, y, Math.Min(1, 4 * u) * (1 - u) * (0.4f + 0.4f * p));
                else Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Mist : FxRamp.Cold, 12 + 4 * (i & 1), 1 + (i & 1), x, y, Math.Min(1, 4 * u) * (1 - u) * (0.4f + 0.5f * p), c.Dir);
            }
            Lower(o, from);
            // The wall: columns of water along the edge, dark at the foot and pale at the head.
            const int columns = 21;
            for (int layer = 0; layer < 4; layer++)
            {
                for (int i = 0; i < columns; i++)
                {
                    float turn = (i / (float)(columns - 1) - 0.5f) * 160, tall = (9 + 36 * p) * (0.3f + 0.7f * Cos(turn)) + 2.5f * Sin(t * 260 + i * 67);
                    int lumps = Math.Clamp(1 + (int)(tall / 10), 2, 4);
                    if (layer >= lumps) continue;
                    float x = Cos(c.Dir + turn) * R * 0.97f, y = Sin(c.Dir + turn) * R * 0.97f;
                    bool head = layer == lumps - 1;
                    Water(o, head ? 12 + 4 * p : 22 - 3 * layer, head ? (i % 3 == 0 ? 1 : 0) : layer == 0 ? 4 : layer == 1 ? 3 : 2, t, i + layer, x + 1.5f * Sin(t * 200 + (i + layer) * 90), y + tall * layer / Math.Max(1, lumps - 1 + 0.3f),
                        0.6f + 0.4f * p);
                }
            }
            // Drops blown off its head, back over the wall.
            for (int i = 0; i < 10; i++)
            {
                float u = (t * (0.9f + 0.5f * Rnd(c.Seed, i, 163)) + Rnd(c.Seed, i, 164)) % 1f;
                float turn = ((i * 0.618034f) % 1f - 0.5f) * 130, tall = (9 + 36 * p) * (0.3f + 0.7f * Cos(turn));
                Put(o, FxShape.Ember, FxRamp.Cold, 3, 0, Cos(c.Dir + turn) * R * (0.97f - 0.08f * u), Sin(c.Dir + turn) * R * (0.97f - 0.08f * u) + tall + 12 * u * (1 - u) * 4,
                    (0.4f + 0.6f * p) * (1 - u), c.Dir + 180);
            }
            (float lx, float ly) = SerpentHalf(c.Dir, R, 0.85f, 0);
            FxLayers.Light(o, FxRamp.Cold, R * (0.4f + 0.3f * p), 0.3f + 0.4f * p, lx, ly, 2);
        }

        // The wall comes down across its half: a front of water straight across, from the edge to the arena's middle
        // line in half a second, a pale crest before it and churned water behind (low); spray thrown ahead; where
        // it meets the middle line it breaks into foam and drops straight up, and the water behind sinks away.
        // Almost nothing on the other half.
        static float SerpentTsunami(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.3f, cross = 0.5f;
            float R = Math.Max(48, c.Inner > 0 ? c.Inner : c.Size);
            float at = 1 - Out(U(t, 0, cross)) * 0.97f;
            float left = U(life - t, 0, 0.45f);
            (float lx, float ly) = SerpentHalf(c.Dir, R, Math.Max(0.15f, at), 0);
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Cold, R * 0.9f, 0.9f, lx, ly, 3);
            FxLayers.Light(o, FxRamp.Cold, R * 0.7f, 0.7f * left, lx, ly, 2);
            // The water behind the front: churned lumps over all it has passed, heaving, sinking away at the end.
            int from = o.Count;
            for (int i = 0; i < 44; i++)
            {
                (float sa, float sb) = Strewn(c.Seed, i, 166);
                float along = 0.06f + 0.9f * sa;
                if (along < at) continue;
                (float x, float y) = SerpentHalf(c.Dir, R, along, (sb - 0.5f) * 1.9f);
                float since = U(along - at, 0, 0.12f);
                Water(o, 18 + 10 * Rnd(c.Seed, i, 168), i % 5 == 0 ? 1 : 2 + (i % 3 == 0 ? 2 : i % 3 == 1 ? 1 : 0), t, i, x + 3 * Sin(t * 200 + i * 70), y + 2 * Sin(t * 260 + i * 40), 0.75f * since * left);
            }
            Lower(o, from);
            // The front itself while it runs: a deep body, a row behind it, a pale crest leading.
            if (t < cross + 0.12f)
            {
                float fade = t < cross ? 1 : 1 - (t - cross) / 0.12f;
                const int row = 13;
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 0; i < row; i++)
                    {
                        float across = (i + 0.5f) / row * 2 - 1;
                        float lead = pass == 0 ? 0.07f : pass == 1 ? 0 : -0.035f;
                        (float x, float y) = SerpentHalf(c.Dir, R, Math.Min(0.98f, at + lead), across);
                        float heave = 3 * Sin(t * 500 + i * 80);
                        if (pass == 0) Water(o, 18, 3, t, i, x, y + heave, 0.85f * fade);
                        else if (pass == 1) Water(o, 20 + 2 * (i & 1), 2, t, i + 3, x, y + 3 + heave, fade);
                        else Water(o, 12 + 2 * (i & 1), i % 3 == 0 ? 1 : 0, t, i + 5, x, y + 8 + heave, fade);
                    }
                }
                // Spray thrown ahead of it.
                for (int i = 0; i < 12; i++)
                {
                    float u = (t * 3.2f + Rnd(c.Seed, i, 169)) % 1f;
                    (float x, float y) = SerpentHalf(c.Dir, R, Math.Max(0.03f, at - 0.1f * u), (Rnd(c.Seed, i, 170) - 0.5f) * 1.8f);
                    Put(o, FxShape.Ember, FxRamp.Cold, 3 + (i & 1), 0, x, y + 8 + 14 * u * (1 - u) * 4, fade * (1 - u), c.Dir + 180);
                }
            }
            // Breaking on the middle line: foam heaped along it, drops straight up and back down.
            float broke = (t - cross + 0.04f) / 0.6f;
            if (broke >= 0 && broke < 1)
            {
                for (int i = 0; i < 13; i++)
                {
                    (float x, float y) = SerpentHalf(c.Dir, R, 0.05f + 0.05f * broke, ((i + 0.5f) / 13 * 2 - 1) * 0.96f);
                    float up = (10 + 8 * Rnd(c.Seed, i, 171)) * (float)Math.Sin(broke * Math.PI);
                    Water(o, 12 + 4 * (1 - broke), i & 1, t, i, x, y + 3 + up, 1 - broke * broke);
                }
                for (int i = 0; i < 16; i++)
                {
                    float own = 0.6f + 0.4f * Rnd(c.Seed, i, 172), u = broke / own;
                    if (u >= 1) continue;
                    (float x, float y) = SerpentHalf(c.Dir, R, 0.05f + 0.12f * Rnd(c.Seed, i, 173), (Rnd(c.Seed, i, 174) - 0.5f) * 1.9f);
                    Put(o, FxShape.Ember, FxRamp.Cold, 3 + (i & 1), 0, x, y + (30 + 18 * Rnd(c.Seed, i, 175)) * 4 * u * (1 - u), 1 - u * u, u < 0.5f ? 90 : -90);
                }
            }
            return life;
        }

        // What it leaves on that half: pools lying on the floor that shrink away, rings spreading on them, scraps of
        // foam sliding back out toward the edge (low), and drops hanging in the air, drifting up. Nothing on the
        // other half.
        static float SerpentFoam(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5f;
            float R = Math.Max(48, c.Inner > 0 ? c.Inner : c.Size);
            float fade = U(life - t, 0, 1.2f), open = U(t, 0, 0.3f);
            for (int i = 0; i < 16; i++)
            {
                (float sa, float sb) = Strewn(c.Seed, i, 176);
                (float x, float y) = SerpentHalf(c.Dir, R, 0.12f + 0.74f * sa, (sb - 0.5f) * 1.6f);
                float dry = U(life - 0.15f * i - t, 0, 2.4f);
                int size = Even((16 + 20 * Rnd(c.Seed, i, 178)) * (0.55f + 0.45f * dry));
                Put(o, FxShape.Puddle, FxRamp.Cold, size, (i + (int)(t * 2)) & 3, x, y, 0.7f * open * dry, 0, true);
                // A ring spreading on it now and then.
                float u = (t * 0.45f + Rnd(c.Seed, i, 179)) % 1f;
                if ((i & 1) == 0 && u < 0.6f) Put(o, FxShape.Edge, FxRamp.Mist, Even(size * (0.3f + 1.0f * u / 0.6f)), 1, x, y, 0.6f * (1 - u / 0.6f) * dry * open, 0, true);
            }
            int from = o.Count;
            for (int i = 0; i < 16; i++)
            {
                float u = (t * (0.16f + 0.1f * Rnd(c.Seed, i, 180)) + Rnd(c.Seed, i, 181)) % 1f;
                (float x, float y) = SerpentHalf(c.Dir, R, 0.1f + 0.8f * u, ((i * 0.618034f) % 1f - 0.5f) * 1.7f);
                Water(o, 5 + 3 * (i & 1), i % 3 == 0 ? 0 : 1, t * 0.3f, i, x, y, 0.65f * fade * Math.Min(1, 5 * u) * Math.Min(1, 4 - 4 * u) * U(3.8f - t, 0, 1.5f));
            }
            Lower(o, from);
            // Drops in the air.
            for (int i = 0; i < 22; i++)
            {
                float u = (t * (0.2f + 0.12f * Rnd(c.Seed, i, 183)) + Rnd(c.Seed, i, 184)) % 1f;
                (float sa, float sb) = Strewn(c.Seed, i, 185);
                (float x, float y) = SerpentHalf(c.Dir, R, 0.08f + 0.84f * sa, (sb - 0.5f) * 1.8f);
                Put(o, FxShape.Lump, i % 4 == 0 ? FxRamp.Mist : FxRamp.Cold, 2 + (i % 3), 4 * (i % 3 == 0 ? 0 : 1) + (i & 3), x + 3 * Sin(t * 70 + i * 50), y + 6 + 22 * u,
                    fade * Math.Min(1, 4 * u) * Math.Min(1, 3 - 3 * u));
            }
            (float lx, float ly) = SerpentHalf(c.Dir, R, 0.45f, 0);
            FxLayers.Light(o, FxRamp.Cold, R * 0.6f, 0.35f * U(2.5f - t, 0, 2.5f), lx, ly, 1);
            return life;
        }

        // ---- the silk mother · 여덟 다리 내려찍기 ----

        // Her legs raised like a crown over her: eight thin strokes up and out to their points, a glint on each and
        // venom beading there; on the floor the threads to where each will come down, shining (the eight ways from
        // Dir); a ring closing (low); venom's glow under her and motes lifting.
        static void SilkLegsGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(16, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            bool throb = p > 0.8f;
            Put(o, FxShape.Glow, FxRamp.Heal, Even(R * (0.9f + 0.8f * p)), 0, 0, 0, 0.25f + 0.4f * p, 0, true);
            // The threads on the floor, one to each place a leg will strike.
            for (int k = 0; k < 8; k++)
            {
                float way = c.Dir + 45 * k, reach = R * (0.45f + 0.5f * p), mid = R * 0.2f + reach / 2;
                Put(o, FxShape.Tether, FxRamp.Mist, Len4(reach), (int)(t * 16) + 3 * k, Cos(way) * mid, Sin(way) * mid, 0.4f + 0.5f * p, way, true);
                float bead = (t * 1.3f + k / 8f) % 1f;
                Put(o, FxShape.Dot, FxRamp.Steel, 1, 3, Cos(way) * (R * 0.2f + reach * (1 - bead)), Sin(way) * (R * 0.2f + reach * (1 - bead)), (0.5f + 0.5f * p) * Math.Min(1, 4 * bead), 0, true);
            }
            int from = o.Count;
            float close = (t * 0.9f) % 1f;
            Put(o, FxShape.Broken, FxRamp.Heal, Even(2 * R * (1 - close) * (1 - close) + 14), SkillFxArt.BrokenFrame(1, 8, (int)(t * 6)), 0, 0, Math.Min(1, 3 * close) * (0.3f + 0.4f * p));
            if (throb)
            {
                float u = (t * 2.5f) % 1f;
                Put(o, FxShape.Shock, FxRamp.Heal, Even(R * (0.4f + 0.8f * u)), u < 0.5f ? 0 : 1, 0, 0, 0.8f * (1 - u));
            }
            Lower(o, from);
            // The legs: up and out, the points drawn in over her like a crown's, trembling at the end.
            for (int k = 0; k < 8; k++)
            {
                float spread = 18 + (k + 0.5f) * 18, lift = 0.35f + 0.65f * Out(p);
                float shake = throb ? 1.2f * Sin(t * 1500 + k * 90) : 0;
                float kx = Cos(spread) * R * 0.85f, ky = R * (0.05f + 0.2f * lift) + Sin(spread) * R * 0.3f * lift;
                float tx = kx * (1.05f - 0.2f * lift) + shake, ty = ky + R * (0.15f + 0.4f * lift) * (0.7f + 0.3f * Sin(spread));
                LineB(o, FxRamp.Mist, Cos(spread) * 4, R * 0.08f, kx, ky, 2, 0.55f + 0.35f * p);
                LineB(o, FxRamp.Steel, kx, ky, tx, ty, 2, 0.65f + 0.35f * p);
                Put(o, FxShape.Glint, FxRamp.Heal, Odd(3 + 6 * p), p > 0.6f ? 1 : 0, tx, ty, 0.5f + 0.5f * p);
                // Venom beading at the point and dropping.
                if (p > 0.35f)
                {
                    float u = (t * (0.8f + 0.1f * k) + k * 0.37f) % 1f;
                    Put(o, FxShape.Lump, FxRamp.Heal, 2 + (u < 0.3f ? 1 : 0), 4 * (1 + (k & 1)) + (k & 3), tx, ty - 2 - 18 * u * u, (p - 0.2f) * (1 - u * u));
                }
            }
            for (int i = 0; i < 8; i++)
            {
                float u = (t * 0.6f + Rnd(c.Seed, i, 190)) % 1f;
                Put(o, FxShape.Dot, FxRamp.Heal, 1 + (i & 1), 2, (Rnd(c.Seed, i, 191) - 0.5f) * R * 1.2f, (Rnd(c.Seed, i, 192) - 0.5f) * R * 0.6f + u * 22, (0.3f + 0.6f * p) * Math.Min(1, 3 * (1 - u)));
            }
            FxLayers.Light(o, FxRamp.Heal, R * (0.6f + 0.5f * p), 0.3f + 0.4f * p, 0, 0, 1);
        }

        // All eight down at once: Count strokes (0: eight) out from her, Dir the first and the rest every 45 degrees;
        // each a white streak out to its point, short splits and dirt thrown up all the way along it, a burst and
        // stones at its end, venom flung on from there and left in a small pool. A wave from the middle (low).
        static float SilkLegs(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.2f;
            float R = Math.Max(32, c.Size);
            int legs = c.Count > 0 ? c.Count : 8;
            float left = U(life - t, 0, 0.4f);
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Heal, R * 1.2f, 0.9f, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Heal, R * 0.8f, 0.7f * U(1 - t, 0, 0.8f));
            Put(o, FxShape.Glow, FxRamp.Heal, Even(R * (0.6f + 0.6f * Out(U(t, 0, 0.2f)))), 0, 0, 0, 0.6f * U(0.9f - t, 0, 0.6f), 0, true);
            int from = o.Count;
            FxLayers.Shock(o, FxRamp.Mist, t, 0, R * 0.45f, 0, 0, 0.34f);
            FxLayers.Shock(o, FxRamp.Heal, t, 0.12f, R * 0.75f, 0, 0, 0.42f);
            Lower(o, from);
            for (int k = 0; k < legs; k++)
            {
                float way = c.Dir + k * 360f / legs, dx = Cos(way), dy = Sin(way);
                float age = t - 0.005f * (k * 3 % legs), run = Out(U(age, 0, 0.14f));
                if (age < 0) continue;
                // The floor split in short lengths all the way out, hot with venom, then dull.
                int cooled = age < 0.4f ? 0 : age < 0.8f ? 1 : 2;
                for (int j = 0; j < 4; j++)
                {
                    float at = 0.16f + 0.2f * j;
                    if (run < at) break;
                    int length = SkillFxArt.Step4(R * (0.2f + 0.06f * Rnd(c.Seed, k * 4 + j, 193)));
                    float bend = way + (Rnd(c.Seed, k * 4 + j, 194) - 0.5f) * 36, far = R * at;
                    Put(o, FxShape.Crack, FxRamp.Heal, length, SkillFxArt.SplitFrame(k + j + c.Seed, cooled), dx * far + Cos(bend) * length / 2, dy * far + Sin(bend) * length / 2, 0.9f * left, bend, true);
                }
                // Dirt thrown up along it as it passes (low).
                for (int j = 0; j < 3; j++)
                {
                    float u = (age - 0.035f * j) / 0.5f;
                    if (u < 0 || u >= 1) continue;
                    float far = R * (0.3f + 0.25f * j);
                    PutLow(o, FxShape.Smoke, FxRamp.Dust, Even(8 + 6 * u), Math.Min(3, (int)(u * 4)), dx * far + 3 * Sin(k * 70 + j * 40), dy * far + 2 + 6 * u, 0.75f * (1 - u));
                }
                // The stroke itself, for a moment.
                if (age < 0.2f)
                    LineB(o, age < 0.08f ? FxRamp.Steel : FxRamp.Mist, dx * R * 0.1f, dy * R * 0.1f, dx * R * run, dy * R * run, age < 0.1f ? 3 : 1, 1 - age / 0.2f);
                // Where its point came down: a star, a puff, a stone, venom thrown on and a pool left.
                float hit = age - 0.12f, ex = dx * R * 0.96f, ey = dy * R * 0.96f;
                if (hit < 0) continue;
                if (hit < 0.1f) Put(o, FxShape.Glint, FxRamp.Steel, Odd(11 - 50 * hit), 2, ex, ey);
                if (hit < 0.35f) Put(o, FxShape.Lump, FxRamp.Dust, Even(8 + 10 * hit / 0.35f), 4 * (hit < 0.15f ? 1 : 2) + ((int)(t * 12) & 3), ex, ey + 2 + 5 * hit, 0.8f * (1 - hit / 0.35f));
                if (hit < 0.5f)
                {
                    float u = hit / 0.5f;
                    Put(o, FxShape.Chunk, FxRamp.Dust, 3 + (k & 1), 4 + (k & 3), ex + dx * 8 * u - dy * 5 * u, ey + dy * 8 * u + 56 * u * (1 - u));
                }
                Put(o, FxShape.Puddle, FxRamp.Heal, Even(8 + 4 * U(hit, 0, 0.2f)), (k + (int)(t * 6)) & 3, ex, ey - 1, 0.85f * left, 0, true);
                for (int j = 0; j < 2; j++)
                {
                    float u = hit / (0.4f + 0.15f * j);
                    if (u >= 1) continue;
                    float turn = way + (j == 0 ? 25 : -25), far = R * 0.14f * Out(u);
                    Put(o, FxShape.Lump, FxRamp.Heal, 3 + (j == 0 ? 1 : 0), 4 * (1 + j) + ((int)(t * 14) + k & 3), ex + Cos(turn) * far, ey + Sin(turn) * far + 40 * u * (1 - u), 1 - u * u);
                }
            }
            FxLayers.Embers(o, FxRamp.Heal, 12, t, 0, R * 0.5f, c.Seed, 0, 0, 360, 0, 0.45f);
            return life;
        }

        // What it leaves: venom lying in the pattern of the blow, a pool under her and a band along each of the eight
        // ways with a pool at its end, all shrinking; bubbles and wisps of vapour off it (low).
        static float SilkLegsVenom(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4.5f;
            float R = Math.Max(24, c.Size);
            int legs = c.Count > 0 ? c.Count : 8;
            float fade = U(life - t, 0, 1.2f), open = U(t, 0, 0.3f), dry = 1 - 0.35f * U(t, 1.5f, life);
            int heave = (int)(t * 3);
            Put(o, FxShape.Puddle, FxRamp.Heal, Even(R * 0.55f * dry), heave & 3, 0, 0, 0.8f * open * fade, 0, true);
            for (int k = 0; k < legs; k++)
            {
                float way = c.Dir + k * 360f / legs, dx = Cos(way), dy = Sin(way);
                float length = R * (0.5f + 0.08f * Rnd(c.Seed, k, 195)) * dry, mid = R * 0.3f + length / 2;
                Put(o, FxShape.Strip, FxRamp.Heal, 6 + 2 * (k & 1), SkillFxArt.StripFrame(length, heave + k), dx * mid, dy * mid, 0.75f * open * fade, way, true);
                Put(o, FxShape.Puddle, FxRamp.Heal, Even((12 + 4 * (k & 1)) * dry), (heave + k) & 3, dx * R * 0.95f, dy * R * 0.95f, 0.8f * open * fade, 0, true);
                // A bubble on it, and vapour.
                float u = (t * (0.5f + 0.07f * k) + k * 0.29f) % 1f, far = R * (0.3f + 0.6f * Rnd(c.Seed, k + (int)(t * (0.5f + 0.07f * k) + k * 0.29f), 196));
                Put(o, FxShape.Edge, FxRamp.Heal, u < 0.7f ? 4 : 6, 1, dx * far, dy * far + 1, (u < 0.8f ? 0.9f : 0.4f) * fade * open, 0, true);
                float v = (t * 0.4f + k * 0.13f) % 1f;
                int from = o.Count;
                Put(o, FxShape.Wisp, FxRamp.Heal, 3 + (k & 1), (int)(t * 8) + k, dx * R * (0.35f + 0.5f * Rnd(c.Seed, k, 197)) + 3 * Sin(v * 400 + k * 60), dy * R * (0.35f + 0.5f * Rnd(c.Seed, k, 197)) + 4 + 22 * v,
                    0.6f * fade * open * Math.Min(1, 3 * (1 - v)), 90);
                Lower(o, from);
            }
            FxLayers.Light(o, FxRamp.Heal, R * 0.7f, 0.4f * U(2.5f - t, 0, 2.5f));
            return life;
        }

        // ---- the silk mother · 그물 폭발 ----

        const int WebSpokes = 12;
        static readonly float[] WebRings = { 0.24f, 0.44f, 0.64f, 0.84f, 1f };

        static float WebSpoke(int seed, int k) => (k + 0.3f * (Rnd(seed, k, 200) - 0.5f)) * 360f / WebSpokes + 11 * (seed & 7);

        // The whole web drawn tight under the arena, all of it low (under the warnings): threads out from her to the
        // edge and rings across them, slack and trembling at first, taut and bright as the wind-up fills; beads of
        // light running in along the threads; the knots winking; at the end a wave off the middle.
        static void SilkWebGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(48, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            float taut = U(p, 0.45f, 0.9f), tremble = 1.6f * (1 - 0.6f * taut);
            Put(o, FxShape.Glow, FxRamp.Heal, Even(R * (0.5f + 0.5f * p)), 0, 0, 0, 0.25f + 0.35f * p, 0, true);
            int from = o.Count;
            for (int k = 0; k < WebSpokes; k++)
            {
                float way = WebSpoke(c.Seed, k), dx = Cos(way), dy = Sin(way);
                float shake = tremble * Sin(t * 1300 + k * 100);
                float mid = R * 0.06f + R * 0.47f;
                Put(o, FxShape.Tether, FxRamp.Mist, Len4(R * 0.94f), (int)(t * 20) + 5 * k, dx * mid - dy * shake, dy * mid + dx * shake, 0.45f + 0.3f * p, way);
                if (taut > 0) LineB(o, FxRamp.Steel, dx * R * 0.06f, dy * R * 0.06f, dx * R, dy * R, 1, 0.75f * taut);
                // A bead of light running in along it.
                float u = (t * (0.7f + 0.5f * p) + Rnd(c.Seed, k, 201)) % 1f;
                Put(o, FxShape.Glint, FxRamp.Mist, 5, 1, dx * R * (1 - u), dy * R * (1 - u), (0.4f + 0.6f * p) * Math.Min(1, 4 * u) * Math.Min(1, 4 - 4 * u));
            }
            for (int ring = 0; ring < WebRings.Length; ring++)
            {
                float wobble = tremble * Sin(t * 1100 + ring * 130);
                int size = Even(2 * R * WebRings[ring] + (Math.Abs(wobble) > 0.8f ? 2 * Math.Sign(wobble) : 0));
                if (taut < 1) Put(o, FxShape.Broken, FxRamp.Mist, size, SkillFxArt.BrokenFrame(1, 8, ring + (int)(t * 10)), 0, 0, (0.45f + 0.3f * p) * (1 - taut));
                if (taut > 0) Put(o, FxShape.Edge, ring == WebRings.Length - 1 ? FxRamp.Heal : FxRamp.Mist, size, 1, 0, 0, (0.4f + 0.4f * p) * taut);
            }
            // The knots, winking; more of them lit as it tightens.
            for (int i = 0; i < 24; i++)
            {
                int k = i % WebSpokes, ring = (i * 5 + i / WebSpokes) % WebRings.Length;
                if ((((int)(t * 8) + i * 7) % (p > 0.7f ? 3 : 6)) != 0) continue;
                float way = WebSpoke(c.Seed, k), far = R * WebRings[ring];
                Put(o, FxShape.Dot, i % 4 == 0 ? FxRamp.Heal : FxRamp.Steel, 1 + (p > 0.6f ? 1 : 0), 3, Cos(way) * far, Sin(way) * far, 0.5f + 0.5f * p);
            }
            if (p > 0.8f)
            {
                float u = (t * 2.2f) % 1f;
                Put(o, FxShape.Shock, FxRamp.Heal, Even(R * (0.3f + 1.2f * u)), u < 0.5f ? 0 : 1, 0, 0, 0.7f * (1 - u));
            }
            Lower(o, from);
            FxLayers.Light(o, FxRamp.Mist, R * (0.4f + 0.4f * p), 0.25f + 0.35f * p, 0, 0, 2);
        }

        // Every thread at once: the web white for an instant, then each thread snapped into lengths that spring back
        // and curl away; the knots popping; waves out (low); venom flung from the middle; and scraps of thread
        // coming down like rain over the whole arena.
        static float SilkWebBurst(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.3f;
            float R = Math.Max(48, c.Size);
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Mist, R * 1.2f, 0.9f, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Heal, R * 0.8f, 0.6f * U(1 - t, 0, 0.8f));
            int from = o.Count;
            FxLayers.Shock(o, FxRamp.Mist, t, 0, R * 0.5f, 0, 0, 0.36f);
            FxLayers.Shock(o, FxRamp.Heal, t, 0.1f, R * 0.8f, 0, 0, 0.44f);
            // The rings going: bright, then broken and thrown a little outward.
            for (int ring = 0; ring < WebRings.Length; ring++)
            {
                float u = t / 0.45f;
                if (u >= 1) break;
                if (t < 0.07f) Put(o, FxShape.Edge, FxRamp.Steel, Even(2 * R * WebRings[ring]), 2, 0, 0);
                else Put(o, FxShape.Broken, FxRamp.Mist, Even(2 * R * WebRings[ring] * (1 + 0.08f * u)), SkillFxArt.BrokenFrame(1, 8 - (int)(u * 4), ring * 3 + (int)(t * 16)), 0, 0, 0.9f * (1 - u));
            }
            Lower(o, from);
            // The threads: whole and white, then in three lengths each, sprung back toward the edge and turning.
            for (int k = 0; k < WebSpokes; k++)
            {
                float way = WebSpoke(c.Seed, k), dx = Cos(way), dy = Sin(way);
                if (t < 0.07f)
                {
                    LineB(o, FxRamp.Steel, dx * R * 0.06f, dy * R * 0.06f, dx * R, dy * R, 3, 1);
                    continue;
                }
                for (int j = 0; j < 3; j++)
                {
                    float own = 0.5f + 0.3f * Rnd(c.Seed, k * 3 + j, 202), u = (t - 0.07f) / own;
                    if (u >= 1) continue;
                    float far = R * (0.2f + 0.3f * j) + R * 0.1f * Out(u) * (j + 1) / 3f, turn = way + (Rnd(c.Seed, k * 3 + j, 203) - 0.5f) * 220 * Out(u);
                    float side = (Rnd(c.Seed, k * 3 + j, 204) - 0.5f) * 20 * u;
                    Put(o, FxShape.Streak, u < 0.3f ? FxRamp.Steel : FxRamp.Mist, Len4(R * 0.24f * (1 - 0.5f * u)), u < 0.25f ? 2 : 1, dx * far - dy * side, dy * far + dx * side + 10 * u * (1 - u), 1 - u * u, turn);
                }
            }
            // The knots popping.
            if (t < 0.22f)
                for (int i = 0; i < 20; i++)
                {
                    float way = WebSpoke(c.Seed, i % WebSpokes), far = R * WebRings[(i * 5 + i / WebSpokes) % WebRings.Length];
                    Put(o, FxShape.Glint, i % 3 == 0 ? FxRamp.Heal : FxRamp.Steel, Odd(9 - 30 * t), 1, Cos(way) * far, Sin(way) * far, 1 - t / 0.22f);
                }
            // Scraps of thread coming down all over, turning as they fall.
            for (int i = 0; i < 64; i++)
            {
                float own = 0.5f + 0.3f * Rnd(c.Seed, i, 205), u = (t - 0.1f - 0.5f * Rnd(c.Seed, i, 206)) / own;
                if (u < 0 || u >= 1) continue;
                (float sa, float sr) = Strewn(c.Seed, i, 207);
                float angle = sa * 360, far = R * (float)Math.Sqrt(sr) * 0.98f;
                Put(o, FxShape.Streak, i % 4 == 0 ? FxRamp.Heal : i % 3 == 0 ? FxRamp.Steel : FxRamp.Mist, 4 + 2 * (i % 3), 1, Cos(angle) * far + 3 * Sin(u * 300 + i * 50), Sin(angle) * far + 30 * (1 - u),
                    Math.Min(1, 5 * u) * Math.Min(1, 3 - 3 * u), Rnd(c.Seed, i, 209) * 360 + 200 * u);
            }
            FxLayers.Embers(o, FxRamp.Heal, 12, t, 0.02f, R * 0.4f, c.Seed, 0, 0, 360, 0, 0.5f);
            return life;
        }

        // What it leaves: broken thread lying over the floor, short lengths at all angles and a few arcs of the
        // rings, going out one after another; the last scraps still coming down at first.
        static float SilkWebShreds(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 4.5f;
            float R = Math.Max(48, c.Size);
            for (int ring = 0; ring < WebRings.Length; ring++)
            {
                float alpha = 0.35f * U(t, 0, 0.3f) * U(1.6f + 0.3f * ring - t, 0, 1.2f);
                Put(o, FxShape.Broken, FxRamp.Mist, Even(2 * R * WebRings[ring] * 1.04f), SkillFxArt.BrokenFrame(1, 4 + (ring & 1), ring * 3 + c.Seed), 0, 0, alpha, 0, true);
            }
            for (int i = 0; i < 72; i++)
            {
                // Along the threads they came from, strewn a little off them.
                float way = WebSpoke(c.Seed, i % WebSpokes) + (Rnd(c.Seed, i, 210) - 0.5f) * 22, far = R * (float)Math.Sqrt(0.02f + 0.94f * ((i * 0.618034f) % 1f));
                float gone = 1.6f + 2.8f * Rnd(c.Seed, i, 212);
                float alpha = 0.8f * U(t, 0, 0.3f) * U(gone - t, 0, 0.8f);
                if (alpha <= 0) continue;
                int length = 4 + 4 * (i % 4);
                Put(o, i % 5 == 0 ? FxShape.Tether : FxShape.Streak, i % 6 == 0 ? FxRamp.Steel : FxRamp.Mist, length, i % 5 == 0 ? i : 1, Cos(way) * far, Sin(way) * far, alpha,
                    way + (Rnd(c.Seed, i, 213) - 0.5f) * 150, true);
            }
            for (int i = 0; i < 20; i++)
            {
                float u = (t - 0.06f * i) / 0.7f;
                if (u < 0 || u >= 1) continue;
                float angle = Rnd(c.Seed, i, 214) * 360, far = R * (float)Math.Sqrt(Rnd(c.Seed, i, 215)) * 0.95f;
                Put(o, FxShape.Streak, FxRamp.Mist, 4 + 2 * (i % 3), 1, Cos(angle) * far + 3 * Sin(u * 300 + i * 50), Sin(angle) * far + 26 * (1 - u), Math.Min(1, 3 - 3 * u), Rnd(c.Seed, i, 216) * 360 + 200 * u);
            }
            FxLayers.Light(o, FxRamp.Mist, R * 0.5f, 0.3f * U(1.5f - t, 0, 1.5f));
            return life;
        }
    }
}
