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

        // Lava's heat drawn in to its heart. On the floor under its feet the ground glows and splits, dark at first
        // and hotter as the wind-up fills; lumps of lava spiral in from Size out, dark far off and white-hot as they
        // arrive, with thin sparks between them; rings close on the heart, which swells and at the end throbs.
        // A loop: t is the clock, Progress the wind-up. Drawn round the heart: the feet are a quarter of Size below.
        static void TitanGather(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(24, c.Size), p = Math.Clamp(c.Progress, 0, 1);
            float feet = -0.26f * R;
            bool throb = p > 0.8f;
            // The floor heating: a glow, and splits that go from cold to dull to glowing.
            Put(o, FxShape.Glow, FxRamp.Fire, Even(R * (0.7f + 0.7f * p)), 0, 0, feet, 0.3f + 0.5f * p, 0, true);
            int heat = p < 0.3f ? 2 : p < 0.65f ? 1 : 0;
            for (int i = 0; i < 6; i++)
            {
                float angle = (i + 0.5f * Rnd(c.Seed, i, 90)) / 6 * 360;
                int length = SkillFxArt.Step4(R * (0.2f + 0.5f * p) * (0.7f + 0.3f * Rnd(c.Seed, i, 91)));
                Put(o, FxShape.Crack, FxRamp.Fire, length, SkillFxArt.SplitFrame(i + c.Seed, heat), Cos(angle) * length / 2, feet + Sin(angle) * length / 2,
                    0.55f + 0.4f * p, angle, true);
            }
            // Rings closing on the heart, under the warnings.
            for (int k = 0; k < 2; k++)
            {
                float u = (t * 0.9f + 0.5f * k) % 1f;
                int from = o.Count;
                Put(o, FxShape.Broken, FxRamp.Fire, Even(2 * R * (1 - u) * (1 - u) + 14), SkillFxArt.BrokenFrame(1, 5, (int)(t * 6) + 3 * k), 0, 0,
                    Math.Min(1, 3 * u) * (0.3f + 0.4f * p));
                Lower(o, from);
            }
            // Lumps of lava spiralling in, each with the streak it leaves.
            int lumps = 8 + (int)(12 * p);
            for (int i = 0; i < lumps; i++)
            {
                float speed = 0.55f + 0.35f * Rnd(c.Seed, i, 80);
                float u = (t * speed + Rnd(c.Seed, i, 81)) % 1f;
                float turn = Rnd(c.Seed, i, 82) * 360;
                (float x, float y) = Spiral(R, turn, u);
                (float bx, float by) = Spiral(R, turn, u - 0.05f);
                float alpha = Math.Min(1, 4 * u) * (0.6f + 0.4f * p);
                float heading = (float)(Math.Atan2(y - by, x - bx) * 180 / Math.PI);
                Put(o, FxShape.Streak, FxRamp.Fire, Even(8 + 8 * (1 - u)), 2, (x + bx) / 2, (y + by) / 2, 0.7f * alpha, heading);
                Put(o, FxShape.Lump, FxRamp.Fire, 3 + (int)(3 * (1 - u)), Math.Clamp(3 - (int)(u * 4), 0, 4) * 4 + (((int)(t * 20) + i) & 3), x, y, alpha);
            }
            // Thin sparks straight in between them.
            int sparks = 6 + (int)(10 * p);
            for (int i = 0; i < sparks; i++)
            {
                float speed = 1.1f + 0.7f * Rnd(c.Seed, i, 83);
                float u = (t * speed + Rnd(c.Seed, i, 92)) % 1f;
                float angle = Rnd(c.Seed, i, 93) * 360;
                float far = R * 0.9f * (1 - u) * (1 - u) + 8;
                Put(o, FxShape.Streak, FxRamp.Fire, Even(4 + 8 * (1 - u)), 1, Cos(angle) * far, Sin(angle) * far * 0.85f, Math.Min(1, 3 * u) * (0.4f + 0.5f * p), angle + 180);
            }
            // Cinders lifting off the hot floor.
            for (int i = 0; i < 6; i++)
            {
                float u = (t * 0.6f + Rnd(c.Seed, i, 94)) % 1f;
                Put(o, FxShape.Dot, FxRamp.Fire, 1 + (i & 1), 2, (Rnd(c.Seed, i, 95) - 0.5f) * R * 0.9f, feet + (Rnd(c.Seed, i, 96) - 0.5f) * R * 0.4f + u * 26,
                    (0.3f + 0.6f * p) * Math.Min(1, 3 * (1 - u)));
            }
            // The heart taking it in: a shell, a white core, a glint; at the end a ring throbbing off it.
            float beat = throb ? 0.5f + 0.5f * Sin(t * 1400) : 0;
            Put(o, FxShape.Lump, FxRamp.Fire, Even(8 + 12 * p + 2 * beat), 2 * 4 + ((int)(t * 12) & 3), 0, 0, 0.55f + 0.3f * p);
            Put(o, FxShape.Lump, FxRamp.Fire, Even(4 + 8 * p + 2 * beat), ((int)(t * 16) & 3), 0, 0, 0.7f + 0.3f * p);
            Put(o, FxShape.Glint, FxRamp.Fire, Odd(8 + 16 * p + 4 * beat), p > 0.6f ? 2 : 1, 0, 0, 0.5f + 0.5f * p);
            if (throb)
            {
                float u = (t * 2.5f) % 1f;
                int from = o.Count;
                Put(o, FxShape.Shock, FxRamp.Fire, Even(R * (0.3f + 0.5f * u)), u < 0.5f ? 0 : 1, 0, 0, 0.8f * (1 - u));
                Lower(o, from);
                FxLayers.Light(o, FxRamp.Fire, R * 0.5f, 0.5f + 0.4f * beat, 0, 0, 3);
            }
            FxLayers.Light(o, FxRamp.Fire, R * (0.5f + 0.5f * p), 0.35f + 0.45f * p, 0, 0, p > 0.7f ? 2 : 1);
        }

        // Where a lump is on its way in: far out at u 0, at the heart at u 1, curving round as it comes.
        static (float, float) Spiral(float R, float turn, float u)
        {
            u = Math.Clamp(u, 0, 1);
            float far = R * (1 - u) * (1 - u) + 5, angle = turn + 150 * u;
            return (Cos(angle) * far, Sin(angle) * far * 0.85f);
        }

        // Puts the pieces laid since from under the warnings.
        static void Lower(List<FxStamp> o, int from)
        {
            for (int k = from; k < o.Count; k++)
            {
                var s = o[k];
                s.Low = true;
                o[k] = s;
            }
        }

        // The volcano going off. A flash and a ball at its feet; a pillar of lava straight up out of the middle that
        // stands and falls back; three rings out one after another (low, under the warnings); Count vents round it
        // (0: six) spouting one after another, then a second, smaller round further out; lava bombs lobbed from the
        // pillar's head that land between them and burn; sparks, rocks, and smoke at the end.
        static float TitanEruption(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.5f;
            float R = Math.Max(32, c.Size);
            int columns = c.Count > 0 ? c.Count : 6;
            if (t < 0.06f) FxLayers.Light(o, FxRamp.Fire, R * 1.6f, 1, 0, 0, 3);
            FxLayers.Light(o, FxRamp.Fire, R * 1.1f, 0.9f * U(1.3f - t, 0, 0.8f));
            // The floor lit under it all, and the soot the middle leaves.
            Put(o, FxShape.Glow, FxRamp.Fire, Even(2 * R * (0.4f + 0.6f * Out(U(t, 0, 0.25f)))), 0, 0, 0, 0.8f * U(1.2f - t, 0, 0.7f), 0, true);
            FxLayers.Scorch(o, t, 0.15f, life, R * 0.3f, c.Seed);
            // Three rings, each a step further and later, low under the warnings.
            for (int ring = 0; ring < 3; ring++)
            {
                int from = o.Count;
                FxLayers.Shock(o, FxRamp.Fire, t, 0.15f * ring, R * (0.45f + 0.3f * ring), 0, 0, 0.4f + 0.08f * ring);
                Lower(o, from);
            }
            // The vents round it: a pool, lava stacked up out of it white at the root, a flame on top.
            for (int i = 0; i < columns; i++)
            {
                float u = (t - 0.1f - 0.05f * i) / 0.75f;
                if (u < 0 || u >= 1) continue;
                float angle = (i + 0.3f * Rnd(c.Seed, i, 84)) / columns * 360;
                Vent(o, t, u, i, Cos(angle) * R * 0.55f, Sin(angle) * R * 0.45f, 16, 4, 34 + 8 * Rnd(c.Seed, i, 97));
            }
            for (int i = 0; i < columns; i++)
            {
                float u = (t - 0.5f - 0.04f * i) / 0.55f;
                if (u < 0 || u >= 1) continue;
                float angle = (i + 0.5f + 0.3f * Rnd(c.Seed, i, 98)) / columns * 360;
                Vent(o, t, u, i + 3, Cos(angle) * R * 0.88f, Sin(angle) * R * 0.72f, 10, 2, 16 + 6 * Rnd(c.Seed, i, 99));
            }
            FxLayers.Ball(o, FxRamp.Fire, t, 0, R * 0.4f, c.Seed & 3);
            FxLayers.Pall(o, t, 0.3f, R * 0.3f, 0, 4, 0.5f);
            // The pillar: up fast, standing, falling back.
            float top = 0;
            if (t >= 0.04f && t < 0.95f)
            {
                float rise = (t - 0.04f) / 0.91f, high = R * 0.95f;
                top = high * (rise < 0.2f ? Out(rise / 0.2f) : rise < 0.6f ? 1 : 1 - (rise - 0.6f) / 0.4f);
                float thin = rise < 0.6f ? 1 : 1 - 0.5f * (rise - 0.6f) / 0.4f;
                // An orange shell behind, a white core in front that yellows up it.
                for (int i = 0; i < 6; i++)
                    Gobbet(o, Math.Max(8, R * (0.36f - 0.02f * i) * thin), 0.5f + 0.04f * i, t, i + 9, 2.5f * Sin(t * 700 + i * 110), 3 + top * (i + 0.5f) / 6);
                for (int i = 0; i < 8; i++)
                {
                    float at = top * (i + 0.5f) / 8, wob = 2.5f * Sin(t * 900 + i * 70);
                    Gobbet(o, Math.Max(5, R * (0.24f - 0.016f * i) * thin), i < 3 ? 0.05f : 0.25f + 0.06f * (i - 3), t, i, wob, 4 + at);
                }
                // Its head, spreading as it stands.
                if (rise > 0.15f && rise < 0.75f)
                {
                    float spread = U(rise, 0.15f, 0.5f);
                    for (int k = -1; k <= 1; k++)
                        Gobbet(o, R * 0.15f, 0.35f + 0.15f * spread, t, 20 + k, k * R * 0.14f * spread, 4 + top + (k == 0 ? 5 : 1 - 3 * spread));
                }
                FxLayers.Light(o, FxRamp.Fire, R * 0.5f, 0.7f * thin, 0, top * 0.6f, 2);
            }
            // Lava bombs off the pillar's head: a shadow where each will land, the lump and its tail, a pool and a
            // flame where it lands.
            for (int i = 0; i < 8; i++)
            {
                float u = (t - 0.24f - 0.03f * i) / 0.55f;
                if (u < 0) continue;
                float angle = (i + 0.2f + 0.5f * Rnd(c.Seed, i, 100)) / 8 * 360, far = R * (0.6f + 0.35f * Rnd(c.Seed, i, 101));
                float lx = Cos(angle) * far, ly = Sin(angle) * far * 0.8f;
                if (u < 1)
                {
                    float height = 30 + 20 * Rnd(c.Seed, i, 102);
                    Put(o, FxShape.Shadow, FxRamp.Smoke, Even(4 + 6 * u), 0, lx, ly - 1, 0.3f + 0.4f * u, 0, true);
                    for (int k = 1; k >= 0; k--)
                    {
                        float w = Math.Max(0, u - 0.09f * k);
                        Gobbet(o, 6 - 2 * k, 0.15f + 0.3f * w + 0.25f * k, t, i + k, lx * w, R * 0.95f * (1 - w) + ly * w + 4 * height * w * (1 - w), k == 0 ? 1 : 0.8f);
                    }
                }
                else
                {
                    float burn = (u - 1) / 0.6f;
                    if (burn >= 1) continue;
                    Put(o, FxShape.Puddle, FxRamp.Fire, Even(12 - 4 * burn), (i + (int)(t * 6)) & 3, lx, ly - 1, 0.9f * (1 - burn), 0, true);
                    Put(o, FxShape.Flame, FxRamp.Fire, Even(12 - 8 * burn), ((int)(t * 14) + i) & 3, lx, ly + 4 - 3 * burn, 1 - burn * burn);
                }
            }
            FxLayers.Embers(o, FxRamp.Fire, 20, t, 0.04f, R * 0.9f, c.Seed, 0, 0, 360, 0, 0.6f);
            FxLayers.Rubble(o, FxRamp.Fire, 6, t, 0.05f, R * 0.6f, c.Seed);
            FxLayers.Plumes(o, 5, t, 0.8f, R * 0.7f, c.Seed, 0, 6, 0.6f);
            return life;
        }

        // One vent's spout at u of its life: a pool on the floor, lumps stacked up out of it (white at the root,
        // cooling up it), a flame at its head; up fast, standing, sinking back.
        static void Vent(List<FxStamp> o, float t, float u, int i, float x, float y, int wide, int lumps, float high)
        {
            float rise = Out(U(u, 0, 0.2f)) * (1 - U(u, 0.65f, 1)), fade = 1 - U(u, 0.75f, 1);
            Put(o, FxShape.Puddle, FxRamp.Fire, Even(wide * (0.6f + 0.4f * Out(U(u, 0, 0.2f)))), (i + (int)(t * 6)) & 3, x, y - 2, 0.9f * fade, 0, true);
            for (int k = 0; k < lumps; k++)
            {
                float at = high * rise * (k + 0.5f) / (lumps + 1);
                Gobbet(o, Math.Max(3, wide * (0.55f - 0.07f * k)), 0.05f + 0.22f * k, t, i * 5 + k, x + 1.5f * Sin(t * 900 + (i + k) * 80), y + 1 + at, fade);
            }
            int flame = Even(wide * (0.6f + 0.5f * rise));
            Put(o, FxShape.Flame, FxRamp.Fire, flame, ((int)(t * 14) + i) & 3, x, y + high * rise * lumps / (lumps + 1) + flame / 2f - 2, fade);
        }

        // What it leaves round its feet, cooling over its life: soot; a pool of lava that crusts over; long splits
        // with short ones between them that go from glowing to dull to dark, the short ones and the far ones first;
        // flames along them that burn down to cinders; then smoke and ash drifting up.
        static float TitanCooling(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 5.5f;
            float R = Math.Max(24, c.Size);
            float fade = U(life - t, 0, 1), open = Out(U(t, 0, 0.15f));
            Put(o, FxShape.Scorch, FxRamp.Smoke, SkillFxArt.Step4(R * 1.3f), 4 + (c.Seed & 3), 0, 0, 0.75f * U(t, 0, 0.4f) * fade, 0, true);
            if (t < 2f) Put(o, FxShape.Glow, FxRamp.Fire, Even(R * 1.7f), 0, 0, 0, 0.7f * U(2f - t, 0, 1.5f) * open, 0, true);
            // The pool in the middle: lava, then crust shrinking away.
            if (t < 3.4f)
            {
                bool crust = t > 1.7f;
                Put(o, FxShape.Puddle, crust ? FxRamp.Smoke : FxRamp.Fire, Even(R * (crust ? 0.5f - 0.1f * U(t, 1.7f, 3.4f) : 0.55f) * open), (int)(t * (crust ? 2 : 5)) & 3, 0, -1,
                    crust ? 0.85f * U(3.4f - t, 0, 1.2f) : 0.9f, 0, true);
            }
            for (int i = 0; i < 16; i++)
            {
                bool minor = i >= 10;
                float angle = minor ? (i - 10 + 0.5f + 0.3f * Rnd(c.Seed, i, 85)) / 6 * 360 : (i + 0.5f * Rnd(c.Seed, i, 85)) / 10 * 360;
                float reach = R * (minor ? 0.3f + 0.2f * Rnd(c.Seed, i, 86) : 0.55f + 0.45f * Rnd(c.Seed, i, 86));
                int length = SkillFxArt.Step4(reach * open);
                // Each cools in its own time: the short ones early, the long ones by how far they run.
                float late = minor ? -0.5f + 0.4f * Rnd(c.Seed, i, 103) : 0.9f * (1 - reach / R) * 2;
                int cooled = t < 1.1f + late ? 0 : t < 2.8f + late ? 1 : 2;
                float cx = Cos(angle) * length / 2, cy = Sin(angle) * length / 2;
                Put(o, FxShape.Crack, FxRamp.Fire, length, SkillFxArt.SplitFrame(i + c.Seed, cooled), cx, cy, 0.9f * fade, angle, true);
                if (minor) continue;
                // A flame part way along it, burning down; then a cinder winking where it was.
                float fx = cx * (1.1f + 0.5f * Rnd(c.Seed, i, 104)), fy = cy * (1.1f + 0.5f * Rnd(c.Seed, i, 104));
                float burnt = t / (0.9f + late + 0.5f * Rnd(c.Seed, i, 105));
                if (burnt < 1)
                {
                    int size = Even(4 + 8 * (1 - burnt));
                    Put(o, FxShape.Flame, FxRamp.Fire, size, ((int)(t * 12) + i) & 3, fx, fy + size / 2f - 2, Math.Min(1, 2 - 2 * burnt) * open);
                }
                else if (cooled < 2 && (((int)(t * 5) + i * 3) % 4) != 0)
                    Put(o, FxShape.Dot, FxRamp.Fire, 1 + (i & 1), cooled == 0 ? 3 : 2, fx, fy, 0.9f);
            }
            // Smoke lifting off it while it cools (under the warnings), and ash all the while.
            for (int i = 0; i < 5; i++)
            {
                float u = (t * 0.45f + Rnd(c.Seed, i, 106)) % 1f;
                float strength = U(t, 0.6f, 1.4f) * U(4.6f - t, 0, 1);
                if (strength <= 0) continue;
                int from = o.Count;
                Put(o, FxShape.Plume, FxRamp.Smoke, Even(8 + 8 * u), Math.Min(5, 1 + (int)(u * 5)), (Rnd(c.Seed, i, 107) - 0.5f) * R * 1.2f + 3 * Sin(t * 50 + i * 90),
                    (Rnd(c.Seed, i, 108) - 0.5f) * R * 0.6f + u * 30, 0.7f * strength * (1 - 0.6f * u));
                Lower(o, from);
            }
            bool hot = t < 1.5f;
            for (int i = 0; i < 12; i++)
            {
                float u = (t * 0.35f + Rnd(c.Seed, i, 87)) % 1f;
                float x = (Rnd(c.Seed, i, 88) - 0.5f) * R * 1.5f + 5 * Sin(t * 60 + i * 37);
                float y = (Rnd(c.Seed, i, 89) - 0.5f) * R * 0.9f + u * 30;
                Put(o, FxShape.Dot, hot || (i & 3) == 0 && t < 3 ? FxRamp.Fire : FxRamp.Smoke, 1 + (i & 1), hot ? 2 : 1, x, y, fade * Math.Min(1, 3 * (1 - u)));
            }
            FxLayers.Light(o, FxRamp.Fire, R * 0.9f, 0.6f * U(2.2f - t, 0, 2.2f));
            return life;
        }
    }
}
