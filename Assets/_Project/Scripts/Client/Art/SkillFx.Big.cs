using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What the large pieces do over their life (SkillFxArt.Big.cs), shared by every class's reworked effects.
    static partial class SkillFx
    {
        // Sizes in steps, so a growing piece makes few pictures.
        static int Steps(float size, int step = 8) => Math.Max(step, step * (int)Math.Round(size / step));

        // A broad sweep: there at once, sliding on a little toward its head while it wears from the tail, gone in life.
        internal static void Sweep(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float radius, int degrees, float cx, float cy, float angle,
            bool clockwise = false, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int worn = u < 0.22f ? 0 : u < 0.46f ? 1 : u < 0.74f ? 2 : 3;
            Put(o, FxShape.Arc, ramp, SkillFxArt.Step4(radius), SkillFxArt.ArcFrame(degrees, worn, clockwise), cx, cy, alpha * (u < 0.74f ? 1 : 1 - 0.6f * (u - 0.74f) / 0.26f),
                angle + (clockwise ? -1 : 1) * 16 * Out(u));
        }

        // A flower opened at a point: a snap to half, open, held, and coming apart.
        internal static void Flower(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float size, float cx, float cy, float turn = 0, bool ground = false, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int stage = u < 0.08f ? 0 : u < 0.18f ? 1 : u < 0.68f ? 2 : 3;
            Put(o, FxShape.Bloom, ramp, Math.Max(8, 4 * (int)Math.Round(size / 4)), stage, cx, cy, alpha * (u < 0.68f ? 1 : 1 - 0.7f * (u - 0.68f) / 0.32f), turn + 14 * Out(u), ground);
        }

        // The floor darkened about a point: down in `down` seconds, kept until `until`, and back over `back`.
        internal static void Darken(List<FxStamp> o, FxRamp ramp, float t, float from, float down, float until, float back, float radius, float alpha, float cx = 0, float cy = 0)
        {
            if (!In(t, from, until + back)) return;
            Put(o, FxShape.Dusk, ramp, Math.Min(256, Steps(radius * 2, 16)), 0, cx, cy, alpha * Math.Min(1, (t - from) / Math.Max(0.01f, down)) * (1 - U(t, until, until + back)), 0, true);
        }

        // A rent open along a line: torn wide in an instant, closing slowly until only a thread is left.
        internal static void Tear(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float length, int wide, float cx, float cy, float angle, int variant = 0)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, open = u < 0.12f ? Out(u / 0.12f) : 1 - (float)Math.Pow((u - 0.12f) / 0.88f, 1.6);
            Put(o, FxShape.Rent, ramp, Steps(length), SkillFxArt.RentFrame((int)Math.Round(wide * open), variant), cx, cy, u < 0.85f ? 1 : 1 - (u - 0.85f) / 0.15f, angle);
        }
    }
}
