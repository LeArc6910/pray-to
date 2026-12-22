using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The black-winged apostle's two finishers (Docs/PostEndingBosses.md EB10): the falling rain (the sky full of black
    // feathers while he is gone from the ground, then his landing) and the nameless judgement (the light of every lamp
    // drawn to one point high over the court, a sword of it brought down, and the name scattering).
    static partial class BossEffects
    {
        static bool FinishersApostle(BossFx fx, in BossContext c, float t, List<FxStamp> o, out float life)
        {
            switch (fx)
            {
                case BossFx.ApostleVigil: ApostleVigil(c, t, o); life = float.MaxValue; return true;
                case BossFx.ApostleFallen: life = ApostleFallen(c, t, o); return true;
                case BossFx.ApostlePlumes: life = ApostlePlumes(c, t, o); return true;
                case BossFx.ApostleName: ApostleName(c, t, o); life = float.MaxValue; return true;
                case BossFx.ApostleSentence: life = ApostleSentence(c, t, o); return true;
                case BossFx.ApostleErased: life = ApostleErased(c, t, o); return true;
                default: life = 0; return false;
            }
        }

        // A feather of any size lying at an angle: black, or pale.
        static void Quill(List<FxStamp> o, FxRamp ramp, float x, float y, float degrees, int length, float alpha, bool pale = false)
        {
            Put(o, FxShape.Quill, ramp, length + 3, pale ? 1 : 0, x, y, alpha, degrees);
        }

        // He is above, and the sky comes loose: feathers turning down all over the court, each over the small shadow it
        // is falling to, thicker with every wall that has come down.
        static void ApostleVigil(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(32, c.Inner > 0 ? c.Inner : c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int from = o.Count;
            Put(o, FxShape.Broken, FxRamp.Violet, Even(2 * R), SkillFxArt.BrokenFrame(1, 7, (int)(t * 2)), 0, 0, 0.2f + 0.4f * p);
            for (int i = 0; i < 26; i++)
            {
                if (i > 26 * (0.35f + 0.65f * p)) break;
                float u = (t * (0.45f + 0.15f * Rnd(c.Seed, i, 711)) + i * 0.618034f) % 1f;
                (float sa, float sr) = Strewn(c.Seed, i + 40 * (int)(t * 0.45f), 712);
                float far = R * 0.96f * (float)Math.Sqrt(sr);
                Put(o, FxShape.Shadow, FxRamp.Shade, 4 + (int)(4 * u), 0, Cos(sa * 360) * far, Sin(sa * 360) * far, 0.55f * u);
            }
            Lower(o, from);
            for (int i = 0; i < 26; i++)
            {
                if (i > 26 * (0.35f + 0.65f * p)) break;
                float u = (t * (0.45f + 0.15f * Rnd(c.Seed, i, 711)) + i * 0.618034f) % 1f;
                (float sa, float sr) = Strewn(c.Seed, i + 40 * (int)(t * 0.45f), 712);
                float far = R * 0.96f * (float)Math.Sqrt(sr), sway = Sin(t * 190 + i * 71);
                Quill(o, i % 5 == 0 ? FxRamp.Holy : FxRamp.Shade, Cos(sa * 360) * far + 7 * sway, Sin(sa * 360) * far + 70 * (1 - u), -90 + 38 * sway, 9 + (i % 3) * 2, Math.Min(1, 5 * u) * Math.Min(1, 8 - 8 * u) * 0.9f, i % 5 == 0);
            }
            FxLayers.Light(o, FxRamp.Violet, R * 0.8f, 0.16f + 0.3f * p, 0, 0, 1);
        }

        // He comes down with everything that was still up there: a white crack at his feet, the ring, and the feathers
        // thrown out standing.
        static float ApostleFallen(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1f;
            float R = Math.Max(32, c.Size), u = t / life, v = Out(u);
            int from = o.Count;
            FxLayers.Shock(o, FxRamp.Violet, t, 0, Even(2.2f * R), 0, 0, 0.9f);
            FxLayers.Shock(o, FxRamp.Holy, t, 0.08f, Even(1.3f * R), 0, 0, 0.7f);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 40 + 12 * Rnd(c.Seed, i, 721);
                Put(o, FxShape.Crack, FxRamp.Violet, (int)(R * (0.5f + 0.3f * Rnd(c.Seed, i, 722))), 4 + SkillFxArt.Step4(i) % 4, Cos(angle) * R * 0.3f, Sin(angle) * R * 0.3f, 1 - u, angle);
            }
            Lower(o, from);
            if (t < 0.12f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(R * (1.3f - 4 * t)), 1, 0, 6, 1);
            for (int i = 0; i < 34; i++)
            {
                float own = 0.6f + 0.4f * Rnd(c.Seed, i, 723), w = u / own;
                if (w >= 1) continue;
                float angle = i * 360f / 34 + 8 * Rnd(c.Seed, i, 724), far = R * (0.2f + 1.05f * Out(w) * (0.6f + 0.4f * Rnd(c.Seed, i, 725)));
                Quill(o, i % 4 == 0 ? FxRamp.Holy : FxRamp.Shade, Cos(angle) * far, Sin(angle) * far + 26 * Sin(180 * w), angle + 200 * w * ((i & 1) == 0 ? 1 : -1), 11, 1 - w * w, i % 4 == 0);
            }
            FxLayers.Light(o, FxRamp.Violet, R * 1.6f, 0.9f * (1 - v), 0, 4, 1);
            return life;
        }

        // What is left in the air comes down slowly, swinging.
        static float ApostlePlumes(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 3f;
            float R = Math.Max(32, c.Inner > 0 ? c.Inner * 0.8f : c.Size), u = t / life;
            for (int i = 0; i < 30; i++)
            {
                float own = 0.7f + 0.3f * Rnd(c.Seed, i, 731), w = u / own;
                if (w >= 1) continue;
                (float sa, float sr) = Strewn(c.Seed, i, 732);
                float far = R * (float)Math.Sqrt(sr), sway = Sin(t * 130 + i * 83);
                Quill(o, i % 6 == 0 ? FxRamp.Holy : FxRamp.Shade, Cos(sa * 360) * far + 9 * sway, Sin(sa * 360) * far + 54 * (1 - w), 20 * sway + (i & 1) * 180, 9, Math.Min(1, 6 * w) * Math.Min(1, 4 - 4 * w) * 0.85f, i % 6 == 0);
            }
            return life;
        }

        // The light of the court drawn to one point over its middle: threads running in from all round, a ring of the
        // name turning, and the point growing into a sword hung point down.
        static void ApostleName(in BossContext c, float t, List<FxStamp> o)
        {
            float R = Math.Max(32, c.Inner > 0 ? c.Inner : c.Size), p = Math.Clamp(c.Progress, 0, 1);
            int from = o.Count;
            Put(o, FxShape.Rune, FxRamp.Violet, Even(R * (0.5f + 0.5f * p)), (int)(t * 6) & 7, 0, 0, 0.25f + 0.45f * p);
            Put(o, FxShape.Broken, FxRamp.Holy, Even(2 * R * (1 - 0.18f * p)), SkillFxArt.BrokenFrame(1, 7, (int)(t * 3)), 0, 0, 0.2f + 0.5f * p);
            for (int i = 0; i < 40; i++)
            {
                float u = (t * (0.7f + 0.3f * Rnd(c.Seed, i, 741)) + i * 0.618034f) % 1f, angle = i * 137.5f, far = R * (1 - u * u);
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Holy : FxRamp.Violet, 10 + (int)(8 * u), 1, Cos(angle) * far, Sin(angle) * far, Math.Min(1, 6 * u) * (0.25f + 0.65f * p), angle + 180);
            }
            Lower(o, from);
            float high = 74 - 10 * p, beat = 0.5f + 0.5f * Sin(t * 540);
            Put(o, FxShape.Glint, FxRamp.Holy, Odd(9 + 22 * p + 4 * beat), 1, 0, high, 0.5f + 0.5f * p);
            if (p > 0.3f) Put(o, FxShape.Blade, FxRamp.Holy, (int)(30 + 56 * (p - 0.3f)), 1, 0, high, Math.Min(1, (p - 0.3f) * 4), -90);
            FxLayers.Light(o, FxRamp.Holy, R * (0.4f + 0.7f * p), 0.15f + 0.6f * p, 0, 20, 1);
        }

        // Brought down: the sword in the ground, a wall of white out to the edge, and no shadow anywhere but behind.
        static float ApostleSentence(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 1.3f;
            float R = Math.Max(32, c.Size), u = t / life;
            int from = o.Count;
            FxLayers.Shock(o, FxRamp.Holy, t, 0.02f, Even(2 * R), 0, 0, 1);
            FxLayers.Shock(o, FxRamp.Violet, t, 0.14f, Even(2 * R), 0, 0, 0.9f);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30 + 9 * Rnd(c.Seed, i, 751), reach = R * Out(U(t, 0, 0.3f));
                Put(o, FxShape.Crack, FxRamp.Holy, Math.Max(12, (int)(R * 0.42f)), 4 + (i & 3), Cos(angle) * reach * 0.42f, Sin(angle) * reach * 0.42f, Math.Min(1, 2.4f - 2.4f * u), angle);
            }
            Lower(o, from);
            float drop = Out(U(t, 0, 0.07f));
            if (u < 0.8f) Put(o, FxShape.Blade, FxRamp.Holy, 92, 1, 0, 100 - 62 * drop, Math.Min(1, 4 - 5 * u), -90);
            if (t < 0.2f) Put(o, FxShape.Glint, FxRamp.Holy, Odd(110 - 300 * t), 1, 0, 6, 1);
            for (int i = 0; i < 44; i++)
            {
                float v = U(t, 0.02f + 0.1f * Rnd(c.Seed, i, 752), 0.55f + 0.5f * Rnd(c.Seed, i, 753));
                if (v <= 0 || v >= 1) continue;
                float angle = i * 360f / 44, far = R * (0.08f + 1.0f * Out(v));
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Violet : FxRamp.Holy, 26 - (int)(14 * v), i % 2 + 1, Cos(angle) * far, Sin(angle) * far, 1 - v, angle);
            }
            FxLayers.Light(o, FxRamp.Holy, R * 1.3f, 1 - u, 0, 0, 0);
            return life;
        }

        // The name breaking up: its strokes go to motes, white and violet, and rise.
        static float ApostleErased(in BossContext c, float t, List<FxStamp> o)
        {
            const float life = 2.6f;
            float R = Math.Max(32, c.Inner > 0 ? c.Inner : c.Size), u = t / life;
            for (int i = 0; i < 56; i++)
            {
                float own = 0.55f + 0.45f * Rnd(c.Seed, i, 761), w = u / own;
                if (w >= 1) continue;
                (float sa, float sr) = Strewn(c.Seed, i, 762);
                float far = R * 0.8f * (float)Math.Sqrt(sr), wink = 0.6f + 0.4f * Sin(t * 420 + i * 97);
                if (i % 7 == 0) Quill(o, FxRamp.Shade, Cos(sa * 360) * far + 8 * Sin(t * 120 + i * 50), Sin(sa * 360) * far + 40 * (1 - w), 25 * Sin(t * 120 + i * 50), 9, Math.Min(1, 4 - 4 * w));
                else Put(o, i % 5 == 0 ? FxShape.Glint : FxShape.Dot, i % 3 == 0 ? FxRamp.Holy : FxRamp.Violet, i % 5 == 0 ? 5 : 2, i % 5 == 0 ? 0 : 1, Cos(sa * 360) * far, Sin(sa * 360) * far + 34 * Out(w), wink * Math.Min(1, 3 - 3 * w));
            }
            return life;
        }
    }
}
