using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The staging the players' effects share (Docs/PlayerMotion.md 4): the light going out of the whole screen, a flash
    // over it, the ground shaking, light in volume, waves and clouds as wide as the view. Each is one or two pieces.
    static partial class SkillFx
    {
        // A flash over everything is never stronger than this, nor longer than a seventh of a second: warnings show through it.
        internal const float MostFlash = 0.38f, FlashLife = 0.14f;

        // The whole floor sunk into the element's night, under every mark and body: down, held, and back.
        internal static void Night(List<FxStamp> o, FxRamp ramp, float t, float from, float down, float until, float back, float depth)
        {
            if (!In(t, from, until + back)) return;
            Put(o, FxShape.Veil, ramp, 1, 4, 0, 0, depth * U(t, from, from + down) * (1 - U(t, until, until + back)), 0, true);
        }

        // The element's colour washed over the whole floor, dying away.
        internal static void Tide(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float strength, int shade = 1)
        {
            if (In(t, from, from + life)) Put(o, FxShape.Veil, ramp, 1, shade, 0, 0, strength * (1 - U(t, from, from + life)), 0, true);
        }

        // One flash over the whole screen, in the element's light. Not more than three a second (they tire the eye).
        internal static void Blaze(List<FxStamp> o, FxRamp ramp, float t, float at, float strength, int shade = 3)
        {
            if (In(t, at, at + FlashLife)) Put(o, FxShape.Veil, ramp, 1, shade, 0, 0, Math.Min(MostFlash, strength) * (1 - U(t, at + 0.04f, at + FlashLife)));
        }

        // The view shakes, for the one whose skill it is: 1 is a quarter of a tile. Skills to 0.25, ultimates to 0.8.
        internal static void Quake(List<FxStamp> o, float t, float at, float strength, float life = 0.08f)
        {
            if (In(t, at, at + life)) o.Add(new FxStamp { Shape = FxShape.Shake, Size = 1, Alpha = Math.Min(1, strength) });
        }

        // Soft light in volume. Flat, it lies on the floor.
        internal static void Aura(List<FxStamp> o, FxRamp ramp, float diameter, float x, float y, float alpha, bool ground = false, bool flat = false) =>
            Put(o, FxShape.Halo, ramp, SkillFxArt.Wide(diameter), flat ? 1 : 0, x, y, alpha, 0, ground);

        // A wave as wide as it is asked, fast and then slow, wearing as it goes.
        internal static void Surge(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float cx = 0, float cy = 0, bool ground = true, float alpha = 1, float start = 0.15f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Put(o, FxShape.Wave, ramp, SkillFxArt.Wide(2 * R * (start + (1 - start) * Out(u))), (int)(u * 4), cx, cy, alpha * (u < 0.55f ? 1 : 1 - (u - 0.55f) / 0.5f), 0, ground);
        }

        // A burst of light: its glow, and spikes that leap out and thin.
        internal static void Flare(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float size, float x, float y, int seed, float alpha = 1, bool ground = false)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Aura(o, ramp, size * (0.55f + 0.45f * Out(u)), x, y, alpha * (1 - u), ground);
            Put(o, FxShape.Rays, ramp, SkillFxArt.Wide(size * (0.5f + 0.5f * Out(u))), (seed & 3) + (u > 0.45f ? 4 : 0), x, y, alpha * (u < 0.45f ? 1 : 1.6f * (1 - u)), 0, ground);
        }

        // A column of light standing at a point: open at once, thinning before it goes.
        internal static void Column(List<FxStamp> o, FxRamp ramp, float t, float from, float until, float x, float y, float width, float height, float alpha = 1, bool ground = false)
        {
            if (!In(t, from, until)) return;
            float open = Out(U(t, from, from + 0.1f)), left = U(until - t, 0, Math.Min(0.35f, (until - from) * 0.6f));
            int worn = left > 0.99f ? 0 : left > 0.6f ? 1 : left > 0.3f ? 2 : 3;
            int w = 4 * Math.Max(1, (int)Math.Round(width * (0.3f + 0.7f * open) / 4));
            int frame = SkillFxArt.PillarFrame(height, worn, (int)(t * 16));
            Put(o, FxShape.Pillar, ramp, w, frame, x, y + (frame & 63) * 4, alpha * (0.35f + 0.65f * left), 0, ground);
        }

        // A bank of cloud or dust.
        internal static void Bank(List<FxStamp> o, FxRamp ramp, float width, float x, float y, int variant, int worn, float alpha, bool ground = false, bool lit = false) =>
            Put(o, FxShape.Billow, ramp, SkillFxArt.Wide(width), SkillFxArt.BillowFrame(variant, worn, lit), x, y, alpha, 0, ground);

        // A ring of dust banks rolling out from a blow, swelling and wearing away.
        internal static void Roller(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float life, float near, float far, float width, int seed, float cx = 0, float cy = 0, float alpha = 0.85f, bool ground = true)
        {
            if (!In(t, from, from + life)) return;
            count = FxTone.Few(count);
            float u = (t - from) / life;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.6f * Rnd(seed, i, 231)) / count * 360, reach = near + (far - near) * Out(u) * (0.8f + 0.3f * Rnd(seed, i, 232));
                Bank(o, ramp, width * (0.6f + 0.5f * Out(u)), cx + Cos(angle) * reach, cy + Sin(angle) * reach * 0.8f + 5 * u, i, (int)(u * 4), alpha * (1 - u * 0.6f), ground);
            }
        }

        // Fields of bits (SkillFxArt.Motes and on) over a round, two at a time, each drifting up (or down, or outward by its
        // swelling) for a while and giving way to the next.
        internal static void Drift(List<FxStamp> o, FxRamp ramp, int kind, float t, float from, float until, float diameter, float rise, float cx = 0, float cy = 0, float alpha = 1, float beat = 0.7f, bool ground = false)
        {
            if (!In(t, from, until)) return;
            float fade = U(t, from, from + 0.15f) * U(until - t, 0, 0.35f);
            for (int i = 0; i < 2; i++)
            {
                float at = (t - from) / beat + i * 0.5f, u = Frac(at);
                int turn = (int)at * 2 + i;
                Put(o, FxShape.Field, ramp, SkillFxArt.Wide(diameter), kind + (turn & 3), cx + (Rnd(turn, i, 233) - 0.5f) * diameter * 0.15f, cy + rise * (u - 0.5f), alpha * fade * (float)Math.Sin(u * Math.PI), 0, ground);
            }
        }

        // Bits all flung out at once: a field that swells.
        internal static void Spray(List<FxStamp> o, FxRamp ramp, int kind, float t, float from, float life, float diameter, float cx = 0, float cy = 0, int seed = 0, float alpha = 1, bool ground = false)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Put(o, FxShape.Field, ramp, SkillFxArt.Wide(diameter * (0.25f + 0.75f * Out(u))), kind + (seed & 3), cx, cy, alpha * (1 - u * u), 0, ground);
        }
    }
}
