using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The bosses' own finisher effects (F2, Docs/BossFinishers.md 4), laid over the shared frame (WorldView.Finisher.cs):
    // each at most BossEffects.FinisherMost pieces and FxLayers.FinisherMostLights lights at once. Wide rings stay Low
    // (under the warnings) so the safe ground is still read through them.
    static partial class BossEffects
    {
        // ---- the lava titan · 화산 폭발 ----

        // Lava's heat drawn in to its heart: streaks running in from Size out, more and brighter as the wind-up fills.
        // A loop: t is the clock, Progress the wind-up.
        static void TitanGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(24, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int count = 10 + (int)(22 * p);
            for (int i = 0; i < count; i++)
            {
                float speed = 0.9f + 0.6f * Rnd(c.Seed, i, 80);
                float u = (t * speed + Rnd(c.Seed, i, 81)) % 1f;
                float angle = Rnd(c.Seed, i, 82) * 360 + 40 * t * (Rnd(c.Seed, i, 83) - 0.5f);
                float far = R * (1 - u) * (1 - u) + 6;
                float x = Cos(angle) * far, y = Sin(angle) * far * 0.8f;
                float alpha = Math.Min(1, 3 * u) * (0.45f + 0.55f * p);
                Put(o, FxShape.Streak, FxRamp.Fire, Even(6 + 10 * (1 - u)), u < 0.6f ? 1 : 2, x, y, alpha, angle + 180);
            }
            // The heart taking it in: a glow at the middle, growing.
            Put(o, FxShape.Ember, FxRamp.Fire, 3 + (int)(4 * p), 0, 0, 0, 0.5f + 0.5f * p);
            FxLayers.Light(o, FxRamp.Fire, R * (0.5f + 0.5f * p), 0.35f + 0.45f * p, 0, 0, p > 0.7f ? 3 : 2);
        }

        // The volcano going off: three rings out one after another, columns of fire shooting up round it, a ball at
        // the middle and sparks. Count columns (0: six).
        static float TitanEruption(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(32, c.Size);
            int columns = c.Count > 0 ? c.Count : 6;
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Fire, R * 1.6f, 1, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Fire, R * 1.1f, 0.9f * U(1.2f - t, 0, 0.8f));
            FxLayers.Ball(o, FxRamp.Fire, t, 0, R * 0.35f, c.Seed & 3);
            // Three rings, each a step further and later, low under the warnings.
            for (int ring = 0; ring < 3; ring++)
            {
                int from = o.Count;
                FxLayers.Shock(o, FxRamp.Fire, t, 0.15f * ring, R * (0.45f + 0.3f * ring), 0, 0, 0.4f + 0.08f * ring);
                for (int k = from; k < o.Count; k++)
                {
                    var s = o[k];
                    s.Low = true;
                    o[k] = s;
                }
            }
            // Columns of fire shooting up round it, one after another.
            for (int i = 0; i < columns; i++)
            {
                float start = 0.08f + 0.06f * i, own = 0.7f;
                float u = (t - start) / own;
                if (u < 0 || u >= 1) continue;
                float angle = (i + 0.3f * Rnd(c.Seed, i, 84)) / columns * 360;
                float x = Cos(angle) * R * 0.55f, y = Sin(angle) * R * 0.45f;
                float rise = Out(U(u, 0, 0.3f)), fade = 1 - U(u, 0.6f, 1);
                for (int k = 0; k < 3; k++)
                    Put(o, FxShape.Flame, FxRamp.Fire, Even(14 + 6 * k * rise), ((int)(t * 14) + i + k) & 3, x, y + k * 12 * rise, fade);
                Put(o, FxShape.Puddle, FxRamp.Fire, Even(14), (i + (int)(t * 6)) & 3, x, y - 2, 0.8f * fade, 0, true);
            }
            FxLayers.Embers(o, FxRamp.Fire, 24, t, 0.04f, R * 0.9f, c.Seed, 0, 0, 360, 0, 0.6f);
            FxLayers.Rubble(o, FxRamp.Fire, 8, t, 0.05f, R * 0.6f, c.Seed);
            return 1.3f;
        }

        // The cracks it leaves round its feet, cooling from glowing to dull to dark over its life, ash drifting up.
        static float TitanCooling(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5.5f;
            float R = Math.Max(24, c.Size);
            int cooled = t < 1.2f ? 0 : t < 3f ? 1 : 2;
            float fade = U(life - t, 0, 1);
            for (int i = 0; i < 10; i++)
            {
                float angle = (i + 0.5f * Rnd(c.Seed, i, 85)) / 10 * 360;
                int length = SkillFxArt.Step4(R * (0.5f + 0.45f * Rnd(c.Seed, i, 86)) * Out(U(t, 0, 0.15f)));
                Put(o, FxShape.Crack, FxRamp.Fire, length, SkillFxArt.SplitFrame(i + c.Seed, cooled),
                    Cos(angle) * length / 2, Sin(angle) * length / 2, 0.9f * fade, angle, true);
            }
            // Ash drifting up off them.
            for (int i = 0; i < 10; i++)
            {
                float u = (t * 0.35f + Rnd(c.Seed, i, 87)) % 1f;
                float x = (Rnd(c.Seed, i, 88) - 0.5f) * R * 1.4f + 6 * Sin(t * 60 + i * 37);
                float y = (Rnd(c.Seed, i, 89) - 0.5f) * R * 0.8f + u * 28;
                Put(o, FxShape.Dot, cooled == 0 ? FxRamp.Fire : FxRamp.Smoke, 1 + (i & 1), cooled == 0 ? 2 : 1, x, y, fade * Math.Min(1, 3 * (1 - u)));
            }
            if (cooled == 0) FxLayers.Light(o, FxRamp.Fire, R * 0.9f, 0.5f * (1 - t / 1.2f));
            return life;
        }
    }
}
