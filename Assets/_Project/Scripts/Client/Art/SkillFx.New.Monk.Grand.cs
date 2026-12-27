using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The big layers under the monk's effects (Docs/PlayerMotion.md 4): the guardian of six arms at the monk's back, fists
    // and open hands as big as walls, the great wheel on the floor, a mountain, the monk's own shape in six stances, and
    // the air giving way in circles. Almost all of it lies on the floor's layer, dimmed, so whoever stands there is seen.
    static partial class SkillFx
    {
        const uint MonkDim = 0xB4BED2, MonkDusk = 0x8C96AE;

        // One great piece, seen through this much of the dark (0 as it is).
        static void MonkPut(List<FxStamp> o, FxRamp ramp, float size, int frame, float x, float y, float alpha, float turn, bool ground, uint tint)
        {
            int before = o.Count;
            if (alpha > 0.02f) Put(o, FxShape.OfMonk, ramp, SkillFxArt.Wide(size), frame, x, y, alpha, turn, ground);
            if (tint == 0 || o.Count == before) return;
            FxStamp last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // One of the great shapes (SkillFxArt.New.Monk).
        static void MonkGreat(List<FxStamp> o, FxRamp ramp, int kind, float size, int spent, float x, float y, float alpha, float turn = 0, int variant = 0, bool ground = true, uint tint = 0) =>
            MonkPut(o, ramp, size, SkillFxArt.MonkFrame(kind, spent, variant), x, y, alpha, turn, ground, tint);

        // The guardian: its width, pose, whether it burns, how worn.
        static void MonkGuard(List<FxStamp> o, float width, int pose, bool burning, int worn, float x, float y, float alpha, uint tint = MonkDim) =>
            MonkPut(o, FxRamp.Sand, width, SkillFxArt.MonkGod + pose + (burning ? 4 : 0) + 8 * Math.Clamp(worn, 0, 3), x, y, alpha, 0, true, tint);

        // The monk's shape in one of its stances, size its height.
        static void MonkFigure(List<FxStamp> o, FxRamp ramp, int stance, float size, int spent, bool left, float x, float y, float alpha, uint tint = 0) =>
            MonkPut(o, ramp, size, SkillFxArt.MonkStanceFrame(stance, spent, left), x, y, alpha, 0, true, tint);

        // Air giving way in five circles from a point, fast and then slow.
        static void MonkGive(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x = 0, float y = 0, float alpha = 1, float start = 0.25f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            MonkGreat(o, ramp, SkillFxArt.MonkRound, 2 * R * (start + (1 - start) * Out(u)), (int)(u * 4), x, y, alpha * (1 - u * u));
        }

        // And drawn in to one.
        static void MonkTake(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float x = 0, float y = 0, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            MonkGreat(o, ramp, SkillFxArt.MonkRound, 2 * R * (1 - 0.82f * u * u), 0, x, y, alpha * (0.25f + 0.75f * u));
        }

        // The front of a blow, thrown on ahead along the way it goes.
        static void MonkThrow(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float size, float near, float far, float face, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, at = near + (far - near) * Out(u);
            MonkGreat(o, ramp, SkillFxArt.MonkPress, size * (0.6f + 0.4f * Out(u)), (int)(u * 4), Cos(face) * at, Body + Sin(face) * at, alpha * (1 - u * u), face);
        }

        static void MonkGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Min(c.Radius, 110), face = c.Dir * Deg, L = c.Length, dx = Cos(face), dy = Sin(face);
            int seed = c.Seed;
            switch (skill)
            {
                case "flurry_fist": MonkFlurryGrand(t, o, R, face, dx, dy); break;
                case "deflect": MonkDeflectGrand(t, o, face, dx, dy); break;
                case "beckon": MonkBeckonGrand(t, o, R, seed); break;
                case "afterimage_step": MonkStepGrand(t, o, L, face, dx, dy, seed); break;
                case "redirect": MonkRedirectGrand(t, o, face, seed); break;
                case "iron_mountain": MonkMountainGrand(t, o, face, dx, dy, seed); break;
                case "whirlwind_kick": MonkWhirlGrand(t, o, R, face, seed); break;
                case "collapse_fist": MonkCollapseGrand(t, o, face, dx, dy, seed); break;
                case "ki_wave": MonkWaveGrand(t, o, c.Radius, face, dx, dy, seed); break;
                case "flow_stance": MonkFlowGrand(t, o, face, seed); break;
                case "ki_burst": MonkBurstGrand(t, o, R, face, seed); break;
                case "hundred_fists": MonkHundredGrand(t, o, R, face, dx, dy, seed); break;
                case "shadowless_step": MonkShadowlessGrand(t, o, R, face, seed); break;
            }
        }

        // ---- Levels 1 to 8: one shape of its own and a light, two beats ----

        // Two fists the size of the monk, and a third twice that with the air going before it.
        static void MonkFlurryGrand(float t, List<FxStamp> o, float R, float face, float dx, float dy)
        {
            const float Third = 0.15f;
            float far = R + 6;
            if (In(t, 0, 0.7f)) Aura(o, FxRamp.Gold, t < Third ? 88 : 144, dx * far, Body + dy * far, (t < Third ? 0.6f : 0.95f) * (1 - U(t, 0.24f, 0.7f)), true);
            for (int k = 0; k < 2; k++)
            {
                float from = k * 0.075f, side = k == 0 ? 15 : -15, u = U(t, from, from + 0.04f);
                if (In(t, from, from + 0.3f)) MonkGreat(o, FxRamp.Sand, SkillFxArt.MonkFist, 40, (int)(4 * U(t, from + 0.12f, from + 0.3f)), dx * (far - 8 * (1 - u)) - dy * side, Body + dy * (far - 8 * (1 - u)) + dx * side, 1, 0, k);
            }
            MonkThrow(o, FxRamp.Gold, t, Third, 0.42f, 112, 16, 46, face);
            if (In(t, Third, 0.72f)) MonkGreat(o, FxRamp.Gold, SkillFxArt.MonkFist, t < Third + 0.03f ? 56 : 72, (int)(4 * U(t, 0.42f, 0.72f)), dx * (far + 8), Body + dy * (far + 8), 1);
            MonkGive(o, FxRamp.Gold, t, Third + 0.03f, 0.42f, 56, dx * far, Body + dy * far, 0.8f, 0.6f);
        }

        // One open hand, as tall as the monk and more, wiping round; the air it wiped stands out in front.
        static void MonkDeflectGrand(float t, List<FxStamp> o, float face, float dx, float dy)
        {
            float turn = face - 70 + 140 * Out(U(t, 0, 0.22f)), a = 1 - U(t, 0.4f, 0.62f);
            Aura(o, FxRamp.Wind, 160, dx * 14, Body + dy * 14, 0.9f * a * U(t, 0, 0.05f), true);
            MonkThrow(o, FxRamp.Wind, t, 0.02f, 0.4f, 104, 10, 20, face);
            MonkGive(o, FxRamp.Gold, t, 0.03f, 0.42f, 76, dx * 14, Body + dy * 14, 1, 0.4f);
            MonkThrow(o, FxRamp.Gold, t, 0.2f, 0.42f, 128, 14, 38, face);
            MonkGreat(o, FxRamp.Gold, SkillFxArt.MonkPalm, 64, (int)(4 * U(t, 0.36f, 0.62f)), Cos(turn) * 30, Body + Sin(turn) * 24, 1);
        }

        // A hand over the monk's head that says come; twice the whole round is drawn in.
        static void MonkBeckonGrand(float t, List<FxStamp> o, float R, int seed)
        {
            float a = U(t, 0, 0.08f) * (1 - U(t, 0.72f, 0.95f)), curl = (float)Math.Sin(U(t, 0.12f, 0.46f) * Math.PI * 4);
            Aura(o, FxRamp.Gold, 144 + 16 * (int)(curl > 0.3f ? 1 : 0), 0, Body + 6, 0.9f * a, true);
            MonkTake(o, FxRamp.Gold, t, 0.02f, 0.3f, R * 1.1f);
            MonkTake(o, FxRamp.Wind, t, 0.24f, 0.28f, R * 1.1f);
            MonkGreat(o, FxRamp.Gold, SkillFxArt.MonkPalm, curl > 0.3f ? 64 : 72, (int)(4 * U(t, 0.68f, 0.95f)), 0, 36 + 5 * curl, a);
            MonkGive(o, FxRamp.Gold, t, 0.5f, 0.45f, R, 0, 0, 0.9f);
        }

        // The shape left standing where the monk was is larger than the monk; at the end of the way the air opens.
        static void MonkStepGrand(float t, List<FxStamp> o, float L, float face, float dx, float dy, int seed)
        {
            float gone = 1 - U(t, 0.4f, 0.9f);
            Aura(o, FxRamp.Gold, 128, -dx * L, Body - dy * L, 0.9f * gone * U(t, 0, 0.03f), true);
            if (t < 0.9f) MonkFigure(o, FxRamp.Gold, 5, 80, (int)(4 * U(t, 0.42f, 0.9f)), dx < 0, -dx * L, 22 - dy * L, 0.95f);
            MonkGive(o, FxRamp.Gold, t, 0, 0.5f, 48, -dx * L, -dy * L);
            for (int k = 0; k < 2; k++)
                if (In(t, 0, 0.2f + k * 0.08f)) MonkFigure(o, FxRamp.Wind, 3, 56, 1 + k, dx < 0, -dx * L * (0.62f - 0.34f * k), 14 - dy * L * (0.62f - 0.34f * k), 0.8f * (1 - U(t, 0.05f + k * 0.06f, 0.2f + k * 0.08f)));
            MonkThrow(o, FxRamp.Wind, t, 0.06f, 0.42f, 96, 0, 26, face);
            if (In(t, 0.05f, 0.5f)) Aura(o, FxRamp.Wind, 104, 0, Body, 0.8f * (1 - U(t, 0.1f, 0.5f)), true);
        }

        // ---- Levels 11 to 19: the floor takes the colour, waves, dust ----

        // The great wheel under the monk turned back on itself, a hand riding on each half of it; at the half turn all that
        // came in goes out.
        static void MonkRedirectGrand(float t, List<FxStamp> o, float face, int seed)
        {
            const float Out2 = 0.34f;
            Night(o, FxRamp.Sand, t, 0, 0.08f, 0.66f, 0.34f, 0.5f);
            float a = U(t, 0, 0.07f) * (1 - U(t, 0.86f, 1.15f)), turn = face - 420 * U(t, 0, 0.8f) - 30 * U(t, 0.8f, 1.15f), wide = t < Out2 ? 128 : 160;
            Aura(o, FxRamp.Gold, wide + 48, 0, Body, 0.8f * a, true);
            MonkGreat(o, FxRamp.Sand, SkillFxArt.MonkWheel, wide, (int)(4 * U(t, 0.8f, 1.15f)), 0, 2, a, turn);
            for (int k = 0; k < 2; k++)
                MonkGreat(o, k == 0 ? FxRamp.Gold : FxRamp.Wind, SkillFxArt.MonkPalm, 64, (int)(4 * U(t, 0.7f, 1.05f)), Cos(turn + k * 180) * wide * 0.36f, Body + Sin(turn + k * 180) * wide * 0.3f, a);
            MonkTake(o, FxRamp.Wind, t, 0, Out2, 96);
            Tide(o, FxRamp.Gold, t, Out2, 0.3f, 0.34f);
            MonkGive(o, FxRamp.Gold, t, Out2, 0.6f, 116);
            Surge(o, FxRamp.Wind, t, Out2 + 0.05f, 0.6f, 100);
            Roller(o, FxRamp.Dust, 5, t, Out2, 0.75f, 24, 84, 48, seed);
        }

        // A mountain gets up behind the monk as the shoulder lands, and what stands before it is walked over by the air.
        static void MonkMountainGrand(float t, List<FxStamp> o, float face, float dx, float dy, int seed)
        {
            const float A = 0.04f;
            Night(o, FxRamp.Sand, t, 0, 0.05f, 0.7f, 0.4f, 0.52f);
            float up = Out(U(t, A, A + 0.12f)), x = -dx * 18, foot = -26 - dy * 8, wide = t < 0.2f ? 192 : 208;
            if (In(t, 0, 1.2f))
            {
                float high = wide * 0.62f;
                Aura(o, FxRamp.Gold, 208, x, foot + high * 0.6f, 0.75f * up * (1 - U(t, 0.5f, 1.1f)), true);
                MonkGreat(o, FxRamp.Sand, SkillFxArt.MonkPeak, wide, (int)(4 * U(t, 0.72f, 1.2f)), x, foot + high * (0.5f - 0.5f * (1 - up)), 0.4f + 0.6f * up, tint: MonkDim);
                for (int i = -1; i <= 1; i += 2) Bank(o, FxRamp.Dust, 80 + 48 * Out(U(t, A, 0.7f)), x + i * (44 + 30 * Out(U(t, A, 0.7f))), foot + 8, seed + i, (int)(4 * U(t, A, 1.1f)), 0.85f * (1 - U(t, 0.4f, 1.1f)), true);
            }
            Tide(o, FxRamp.Gold, t, A, 0.24f, 0.36f);
            MonkThrow(o, FxRamp.Gold, t, A, 0.5f, 160, 4, 58, face);
            MonkThrow(o, FxRamp.Wind, t, A + 0.16f, 0.5f, 176, 8, 84, face, 0.9f);
            Surge(o, FxRamp.Gold, t, A, 0.55f, 104, dx * 10, dy * 10);
            Roller(o, FxRamp.Dust, 5, t, A + 0.04f, 0.8f, 20, 76, 48, seed, dx * 12, dy * 12);
            Quake(o, t, A, 0.22f, 0.1f);
        }

        // Air wound up off the floor by the leg, and the kick itself seen on one side and then the other; it lands and the
        // whole of it lets go.
        static void MonkWhirlGrand(float t, List<FxStamp> o, float R, float face, int seed)
        {
            const float Turned = 0.42f;
            Night(o, FxRamp.Wind, t, 0, 0.08f, 0.66f, 0.4f, 0.46f);
            float u = U(t, 0, Turned), turn = face + 860 * u + 120 * U(t, Turned, 1.1f), a = U(t, 0, 0.05f) * (1 - U(t, Turned + 0.1f, 1.0f));
            if (t < 1.0f)
            {
                Aura(o, FxRamp.Wind, 192, 0, Body, 0.7f * a, true);
                MonkGreat(o, FxRamp.Gold, SkillFxArt.MonkWhirl, 128 + 72 * Out(u), (int)(4 * U(t, Turned, 1.0f)), 0, 4, a, turn);
                MonkGreat(o, FxRamp.Wind, SkillFxArt.MonkWhirl, 72 + 40 * u, (int)(4 * U(t, Turned, 0.8f)), 0, 8 + 14 * u, 0.9f * a, turn * 1.3f + 60);
            }
            if (t < Turned + 0.3f)
            {
                int side = (int)(t / 0.105f);
                MonkFigure(o, side % 2 == 0 ? FxRamp.Gold : FxRamp.Sand, 1, 88, (int)(4 * U(t, Turned, Turned + 0.3f)), side % 2 == 1 && t < Turned, 0, 26, 0.8f, tint: MonkDim);
            }
            Tide(o, FxRamp.Gold, t, Turned, 0.26f, 0.34f);
            MonkGive(o, FxRamp.Gold, t, Turned, 0.6f, 116);
            Surge(o, FxRamp.Wind, t, Turned, 0.6f, 108);
            Roller(o, FxRamp.Dust, 6, t, Turned, 0.75f, 26, 88, 48, seed);
            Quake(o, t, Turned, 0.2f, 0.1f);
        }

        // ---- Levels 23 to 37: a shape larger than anyone, three beats, and something left after ----

        // A shape of the monk three times its size throws the fist with it. It stops; the air falls in on the place; and it
        // goes out through the back of it.
        static void MonkCollapseGrand(float t, List<FxStamp> o, float face, float dx, float dy, int seed)
        {
            const float A = 0.05f, B = 0.2f, C = 0.42f;
            float x = dx * 42, y = Body + dy * 42;
            Night(o, FxRamp.Sand, t, 0, 0.05f, 1.15f, 0.5f, 0.62f);
            if (In(t, 0, 1.2f))
            {
                MonkFigure(o, FxRamp.Sand, 0, 120, (int)(4 * U(t, 0.7f, 1.2f)), dx < 0, -dx * 26, 20 - dy * 12, U(t, 0, 0.05f), tint: t < C ? MonkDusk : MonkDim);
            }
            if (In(t, A, 0.95f))
            {
                // Held in the place while the air falls in on it, and driven on by what comes after.
                float shut = U(t, B, C), on = Out(U(t, C, C + 0.2f));
                Aura(o, FxRamp.Gold, t < C ? 160 - 56 * shut : 224, x, y, (t < C ? 0.7f + 0.3f * shut : 1 - U(t, C, 0.95f)), true);
                MonkGreat(o, FxRamp.Gold, SkillFxArt.MonkFist, t < A + 0.03f ? 88 : t < C ? 112 - 24 * shut : 88 + 48 * on, (int)(4 * U(t, C + 0.18f, 0.95f)), x + dx * 22 * on, y + dy * 22 * on, 1, tint: t < C ? (t > B ? MonkDusk : 0xE6EAF2) : 0);
            }
            MonkGive(o, FxRamp.Gold, t, A, 0.3f, 72, x, y);
            for (int k = 0; k < 2; k++) MonkTake(o, k == 0 ? FxRamp.Sand : FxRamp.Wind, t, B - 0.02f + 0.07f * k, 0.17f, 116 - 20 * k, x, y);
            Blaze(o, FxRamp.Gold, t, C, 0.32f, 2);
            Tide(o, FxRamp.Gold, t, C, 0.4f, 0.4f);
            Flare(o, FxRamp.Gold, t, C, 0.45f, 208, x, y, seed, 1, true);
            for (int k = 0; k < 2; k++) MonkThrow(o, k == 0 ? FxRamp.Gold : FxRamp.Wind, t, C + 0.09f * k, 0.6f, 176 + 40 * k, 34, 96 + 16 * k, face);
            Surge(o, FxRamp.Gold, t, C, 0.65f, 128, x, y - Body);
            MonkGive(o, FxRamp.Wind, t, C + 0.05f, 0.7f, 124, x, y);
            Roller(o, FxRamp.Dust, 6, t, C, 1.0f, 24, 92, 56, seed, x * 0.6f, y * 0.6f - 6);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, C + 0.2f, 1.7f, 208, 22, x * 0.5f, 10);
            Quake(o, t, A, 0.14f);
            Quake(o, t, C, 0.25f, 0.12f);
        }

        // Two hands as tall as a house open at the monk's back, heel to heel, one up and one down; what they throw is a river of both halves of the ki, and it
        // bursts where it ends.
        static void MonkWaveGrand(float t, List<FxStamp> o, float R, float face, float dx, float dy, int seed)
        {
            const float A = 0.05f, Travel = 0.34f, End = A + Travel;
            float reach = Math.Max(24, R - 8), head = 14 + (reach - 14) * Out(U(t, A, End)), ex = dx * reach, ey = Body + dy * reach;
            Night(o, FxRamp.Sand, t, 0, 0.06f, 1.0f, 0.45f, 0.6f);
            if (In(t, 0, 1.15f))
            {
                float a = U(t, 0, 0.05f), open = 34 + 8 * Out(U(t, A, 0.3f));
                Aura(o, FxRamp.Gold, 208, -dx * 10, Body - dy * 10, 0.9f * a * (1 - U(t, 0.6f, 1.15f)), true);
                for (int k = -1; k <= 1; k += 2)
                {
                    MonkGreat(o, k < 0 ? FxRamp.Sand : FxRamp.Wind, SkillFxArt.MonkPalm, t < A + 0.03f ? 80 : 96, (int)(4 * U(t, 0.62f, 1.15f)), -dx * 16 - dy * open * k, Body - dy * 16 + dx * open * k, a, face + 90 * k - 90, tint: MonkDim);
                }
            }
            if (In(t, A, 1.0f))
            {
                float length = head + 26;
                MonkGreat(o, FxRamp.Gold, SkillFxArt.MonkBeam, Math.Max(48, length), (int)(4 * U(t, 0.58f, 1.0f)), dx * (length / 2 - 4), Body + dy * (length / 2 - 4), 1, face, (int)(t * 22));
                if (t < End + 0.1f)
                {
                    Aura(o, FxRamp.Gold, 96, dx * head, Body + dy * head, 1, true);
                    MonkGreat(o, FxRamp.Gold, SkillFxArt.MonkWhirl, 72, 0, dx * head, Body + dy * head, 1, face - t * 1500);
                }
            }
            MonkGive(o, FxRamp.Gold, t, A, 0.5f, 100, 0, Body);
            MonkGive(o, FxRamp.Wind, t, A + Travel * 0.4f, 0.45f, 64, ex * 0.55f, Body + dy * reach * 0.55f);
            Blaze(o, FxRamp.Gold, t, End, 0.3f, 2);
            Tide(o, FxRamp.Gold, t, End, 0.45f, 0.42f);
            Flare(o, FxRamp.Gold, t, End, 0.5f, 208, ex, ey, seed, 1, true);
            MonkGive(o, FxRamp.Gold, t, End, 0.7f, 112, ex, ey);
            Surge(o, FxRamp.Wind, t, End, 0.65f, 128, ex, ey - Body);
            Roller(o, FxRamp.Dust, 5, t, End, 0.95f, 20, 76, 56, seed, ex, ey - Body);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.5f, 1.6f, 224, 24, ex * 0.4f, 10);
            Quake(o, t, A, 0.14f);
            Quake(o, t, End, 0.25f, 0.12f);
        }

        // The guardian sits up behind the breath, hands joined; with the arms coming down the wheel under it is set.
        static void MonkFlowGrand(float t, List<FxStamp> o, float face, int seed)
        {
            const float Up = 0.3f, Down = 0.62f;
            Night(o, FxRamp.Sand, t, 0, 0.16f, 1.2f, 0.5f, 0.62f);
            float turn = face - 300 * Out(U(t, 0, Down + 0.1f)) - 24 * t, wide = t < Down ? 144 + 32 * Out(U(t, 0, Up)) : 208;
            MonkGreat(o, FxRamp.Sand, SkillFxArt.MonkWheel, wide, (int)(4 * U(t, 1.2f, 1.7f)), 0, 0, U(t, 0, 0.12f) * (1 - 0.6f * U(t, 1.2f, 1.7f)), turn);
            float rise = Out(U(t, 0.1f, Up + 0.06f));
            if (t > 0.1f)
            {
                Aura(o, FxRamp.Gold, 192, 0, 22, (t < Down ? 0.6f : 1) * rise * (1 - U(t, 1.0f, 1.6f)), true);
                MonkGuard(o, t < Down ? 160 : 176, 0, t >= Down, (int)(4 * U(t, 1.15f, 1.65f)), 0, 8 - 22 * (1 - rise), rise);
            }
            MonkTake(o, FxRamp.Wind, t, 0, Up, 124);
            MonkGive(o, FxRamp.Gold, t, Up, 0.34f, 72, 0, Body, 0.9f);
            Tide(o, FxRamp.Gold, t, Down, 0.45f, 0.42f);
            Flare(o, FxRamp.Gold, t, Down, 0.4f, 176, 0, 24, seed, 0.9f, true);
            MonkGive(o, FxRamp.Gold, t, Down, 0.7f, 144);
            Surge(o, FxRamp.Wind, t, Down + 0.08f, 0.65f, 136);
            Roller(o, FxRamp.Dust, 6, t, Down, 0.95f, 32, 104, 56, seed);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.4f, 1.8f, 224, 28, 0, 14);
            Quake(o, t, Down, 0.2f, 0.1f);
        }

        // The guardian opens all six hands at once: three walls of air to the reach, and eight great palms riding on them.
        static void MonkBurstGrand(float t, List<FxStamp> o, float R, float face, int seed)
        {
            const float A = 0.05f;
            Night(o, FxRamp.Sand, t, 0, 0.05f, 1.2f, 0.55f, 0.66f);
            float open = Out(U(t, A, A + 0.24f));
            MonkGreat(o, FxRamp.Sand, SkillFxArt.MonkWheel, 96 + 128 * open, (int)(4 * U(t, 1.1f, 1.75f)), 0, 0, 1 - 0.5f * U(t, 1.1f, 1.75f), face - 260 * Out(U(t, 0, 0.9f)));
            Aura(o, FxRamp.Gold, 224, 0, 18, 1 - U(t, 0.35f, 1.3f), true);
            if (t < 1.5f) MonkGuard(o, t < A ? 160 : t < A + 0.15f ? 176 : 192, t < A ? 0 : 3, t >= A, (int)(4 * U(t, 0.8f, 1.5f)), 0, 6, 1);
            Blaze(o, FxRamp.Gold, t, A, 0.34f, 2);
            Tide(o, FxRamp.Gold, t, A, 0.5f, 0.46f);
            Flare(o, FxRamp.Gold, t, A, 0.36f, 192, 0, Body, seed, 1, true);
            for (int k = 0; k < 2; k++) MonkGive(o, k == 1 ? FxRamp.Wind : FxRamp.Gold, t, A + k * 0.14f, 0.45f + 0.1f * k, 84 + 48 * k);
            for (int k = 0; k < 8; k++)
            {
                float a = face + k * 45, far = 14 + (R + 18) * Out(U(t, A + 0.02f, 0.5f));
                if (In(t, A + 0.02f, 0.9f)) MonkGreat(o, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, SkillFxArt.MonkPalm, 40, (int)(4 * U(t, 0.5f, 0.9f)), Cos(a) * far, Body * 0.6f + Sin(a) * far * 0.8f, 1);
            }
            Surge(o, FxRamp.Gold, t, A + 0.3f, 0.7f, 144);
            Roller(o, FxRamp.Dust, 6, t, A + 0.12f, 1.1f, 36, 112, 56, seed);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, 0.4f, 1.8f, 240, 30, 0, 12);
            Quake(o, t, A, 0.25f, 0.2f);
        }

        // ---- The ultimates ----

        // 1 the light goes down and the air is drawn in; 2 the guardian gets up behind the monk; 3 its fists fall with the
        // monk's, three by three, each print left standing until there is a wall of twenty, and it grows twice; 4 its hands
        // join and nothing moves; 5 all six come at once and one fist goes through the wall; 6 it wears away over the wheel.
        static void MonkHundredGrand(float t, List<FxStamp> o, float R, float face, float dx, float dy, int seed)
        {
            const float Hush = 1.86f, Last = 2.02f;
            float wallAt = MonkWallAt(R), gx = -dx * 30, gy = 2 - dy * 14;
            (float X, float Y) At(float along, float side) => (dx * along - dy * side, Body + dy * along + dx * side);
            Night(o, FxRamp.Sand, t, 0, 0.25f, 3.1f, 0.8f, 0.7f);
            if (In(t, Hush - 0.06f, Last)) Night(o, FxRamp.Shade, t, Hush - 0.06f, 0.06f, Last, 0.01f, 0.5f);
            bool hush = In(t, Hush, Last), broken = t >= Last;

            // The wheel on the floor, faster and faster, stopped, and thrown wide.
            float wide = broken ? 256 + 64 * Out(U(t, Last, Last + 0.2f)) : 176 + 40 * U(t, 0, Hush), spin = face - 120 * Math.Min(t, Hush) - 90 * Math.Min(t, Hush) * Math.Min(t, Hush) - (broken ? 200 * Out(U(t, Last, Last + 0.7f)) : 0);
            MonkGreat(o, FxRamp.Sand, SkillFxArt.MonkWheel, wide, (int)(4 * U(t, 3.0f, 3.9f)), 0, 0, U(t, 0, 0.2f) * (1 - 0.6f * U(t, 3.0f, 3.9f)), spin, tint: !broken ? MonkDusk : 0);

            // The guardian.
            float rise = Out(U(t, 0.14f, 0.4f)), beat = Frac(t / 0.1f);
            int tick = (int)(t / 0.1f), pose = t < 0.3f || hush ? 0 : broken ? 3 : tick % 3 == 2 ? 3 : 1 + tick % 3;
            float width = broken ? 256 : t < 0.7f ? 192 : t < 1.3f ? 208 : 224;
            if (In(t, 0.14f, 3.7f))
            {
                float glow = hush ? 0.35f : broken ? 1 - 0.8f * U(t, Last + 0.5f, 3.4f) : 0.45f + 0.35f * U(t, 0.3f, Hush);
                Aura(o, FxRamp.Gold, broken ? 320 : 256, gx, gy + 30, glow * rise, true);
                if (!broken && !hush) Put(o, FxShape.Rays, FxRamp.Sand, SkillFxArt.Wide(width + 32), tick / 3 & 3, gx, gy + 26, 0.5f * rise * U(t, 0.4f, 0.7f), 0, true);
                MonkGuard(o, width, pose, broken || hush || t > 1.3f, (int)(4 * U(t, 2.9f, 3.7f)), gx, gy - 26 * (1 - rise) + (pose == 0 ? 0 : 2 * (1 - beat)), rise, tint: hush ? MonkDusk : MonkDim);
            }
            MonkTake(o, FxRamp.Gold, t, 0, 0.26f, 160);
            MonkGive(o, FxRamp.Gold, t, 0.3f, 0.5f, 160, gx, gy + 20);

            // The prints: struck large over everything for a moment, and then left standing under everyone's feet.
            for (int k = 0; k < 20 && !broken; k++)
            {
                float from = k * 0.1f, age = t - from;
                if (age < 0) break;
                var (along, side) = MonkWallCell(k, wallAt);
                var (x, y) = At(along, side);
                bool great = k % 3 == 2;
                MonkGreat(o, k % 4 == 3 ? FxRamp.Wind : FxRamp.Gold, SkillFxArt.MonkFist, age < 0.03f ? (great ? 88 : 64) : great ? 56 : 40, 0, x, y, 1, 0, k, tint: age >= 0.1f ? (hush ? 0x747E96 : MonkDim) : 0);
            }
            // Every third blow the air gives way, and at each growth the floor lights.
            if (!hush && !broken)
            {
                int third = (int)((t - 0.2f) / 0.3f);
                float from = 0.2f + third * 0.3f;
                var (bx, by) = At(wallAt + 26, 0);
                if (t >= 0.2f)
                {
                    MonkGive(o, third % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, t, from, 0.3f, 76 + 12 * third, bx, by, 0.9f, 0.4f);
                    MonkThrow(o, third % 2 == 0 ? FxRamp.Wind : FxRamp.Gold, t, from, 0.3f, 144 + 16 * third, wallAt - 10, wallAt + 70, face, 0.9f);
                    Tide(o, FxRamp.Gold, t, from, 0.2f, 0.14f + 0.03f * third);
                    Quake(o, t, from, 0.2f + 0.06f * third, 0.06f);
                }
            }
            for (int k = 0; k < 2; k++) Surge(o, FxRamp.Gold, t, 0.7f + 0.6f * k, 0.6f, 150 + 20 * k, 0, 0);
            Roller(o, FxRamp.Dust, 5, t, 0.3f, 0.9f, 40, 130, 64, seed);
            Roller(o, FxRamp.Dust, 5, t, 1.0f, 0.9f, 40, 140, 64, seed + 3);
            MonkTake(o, FxRamp.Gold, t, Hush - 0.04f, 0.18f, 150, 0, Body);
            if (!broken) return;

            // The last: through the wall and on.
            float go = Out(U(t, Last, Last + 0.22f));
            var (px, py) = At(wallAt - 10 + 58 * go, 0);
            Blaze(o, FxRamp.Gold, t, Last, 0.38f, 2);
            Blaze(o, FxRamp.Gold, t, Last + 0.36f, 0.24f, 2);
            Tide(o, FxRamp.Gold, t, Last, 0.8f, 0.55f);
            Flare(o, FxRamp.Gold, t, Last, 0.6f, 352, px, py, seed, 1, true);
            for (int k = 0; k < 3; k++) MonkThrow(o, k == 1 ? FxRamp.Wind : FxRamp.Gold, t, Last + 0.1f * k, 0.75f, 208 + 48 * k, 40, 130 + 20 * k, face);
            for (int k = 0; k < 2; k++) MonkGive(o, k == 0 ? FxRamp.Gold : FxRamp.Wind, t, Last + 0.02f + 0.34f * k, 0.8f, 176, px * 0.6f, Body + (py - Body) * 0.6f);
            Surge(o, FxRamp.Gold, t, Last, 0.8f, 200, px * 0.5f, 0);
            Roller(o, FxRamp.Dust, 8, t, Last, 1.3f, 36, 150, 72, seed + 5, px * 0.4f, 0);
            if (In(t, Last, Last + 1.0f)) MonkGreat(o, FxRamp.Gold, SkillFxArt.MonkFist, t < Last + 0.03f ? 96 : t < Last + 0.06f ? 144 : 176, (int)(4 * U(t, Last + 0.5f, Last + 1.0f)), px, py, 1);
            for (int k = 0; k < 10; k++)
            {
                // What was the wall, thrown out of its place.
                float u = U(t, Last, Last + 0.7f), side = (k % 5 - 2) * 27, a = face + side * 1.2f + (Rnd(seed, k, 3) - 0.5f) * 40, far = (50 + 50 * Rnd(seed, k, 4)) * Out(u);
                if (u >= 1) break;
                var (x, y) = At(wallAt + k / 5 * 40, side);
                MonkGreat(o, k % 3 == 1 ? FxRamp.Wind : FxRamp.Gold, SkillFxArt.MonkFist, 40, 1 + (int)(3 * u), x + Cos(a) * far, y + Sin(a) * far, 1, 0, k);
            }
            Spray(o, FxRamp.Gold, SkillFxArt.Shards, t, Last, 0.7f, 300, px * 0.7f, py * 0.7f, seed, 1, true);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, Last + 0.4f, 4.1f, 304, 34, 0, 16);
            Drift(o, FxRamp.Sand, SkillFxArt.Motes, t, Last + 0.8f, 4.1f, 224, 24, gx, 24, 0.9f, 0.9f);
            Quake(o, t, Last, 0.8f, 0.2f);
            Quake(o, t, Last + 0.36f, 0.4f, 0.1f);
        }

        // Where each of the six stands: going round while it is there, and shut in on the middle before the end.
        const float MonkMeet = 1.5f;

        static float MonkSixReach(float R) => Math.Min(R, 96) * 0.9f;

        static (float X, float Y, float Inward, float Age, float Shut) MonkSixth(int k, float t, float face, float reach)
        {
            float from = 0.08f + k * 0.11f, shut = U(t, MonkMeet - 0.32f + k * 0.012f, MonkMeet - 0.17f + k * 0.012f);
            float round = face + 30 + k * 60 + 70 * U(t, from, MonkMeet), far = reach * (0.8f + 0.12f * (k % 2)) * (1 - shut * shut);
            return (Cos(round) * far, Sin(round) * far * 0.68f - 4, round + 180, t - from, shut);
        }

        // 1 the light goes down and the wheel opens over the whole floor; 2 six of the monk stand up on it, larger than
        // life, each in a stance of its own; 3 they strike in turn and grow; 4 they shut in on the one in the middle and
        // nothing moves; 5 the six are one, with six arms; 6 it wears away over the wheel.
        static void MonkShadowlessGrand(float t, List<FxStamp> o, float R, float face, int seed)
        {
            const float Meet = MonkMeet;
            float reach = MonkSixReach(R);
            bool one = t >= Meet, hush = In(t, Meet - 0.13f, Meet);
            Night(o, FxRamp.Sand, t, 0, 0.2f, 2.9f, 0.9f, 0.7f);
            if (In(t, Meet - 0.18f, Meet)) Night(o, FxRamp.Shade, t, Meet - 0.18f, 0.05f, Meet, 0.01f, 0.5f);
            float open = Out(U(t, 0, 0.32f)), spin = face - 60 * t - 240 * Out(U(t, Meet, Meet + 0.8f));
            MonkGreat(o, FxRamp.Sand, SkillFxArt.MonkWheel, one ? 288 : 64 + 224 * open - 128 * U(t, Meet - 0.3f, Meet - 0.15f), (int)(4 * U(t, 2.9f, 3.8f)), 0, 0, U(t, 0, 0.1f) * (1 - 0.6f * U(t, 2.9f, 3.8f)), spin, tint: !one ? (hush ? 0x747E96 : MonkDim) : 0);
            Aura(o, FxRamp.Gold, one ? 320 : 240, 0, one ? 30 : Body, one ? 1 - 0.85f * U(t, Meet + 0.5f, 3.3f) : hush ? 0.4f : 0.7f * U(t, 0.05f, 0.4f), true);
            MonkGive(o, FxRamp.Gold, t, 0, 0.5f, 160);

            // The six.
            for (int k = 0; k < 6 && t < Meet; k++)
            {
                var (x, y, inward, age, shut) = MonkSixth(k, t, face, reach);
                if (age < 0 || shut >= 1) continue;
                float beat = Frac(age / 0.42f) * 0.42f, hit = U(beat, 0, 0.05f) * (1 - U(beat, 0.18f, 0.4f)), size = t < 0.74f ? 80 : 88;
                bool left = Cos(inward) < 0;
                float fx = x + Cos(inward) * 9 * hit, fy = y + 20 + Sin(inward) * 6 * hit;
                if (beat < 0.3f && shut <= 0) MonkGreat(o, k % 2 == 0 ? FxRamp.Wind : FxRamp.Gold, SkillFxArt.MonkPress, 56 + 16 * U(beat, 0, 0.1f), (int)(beat / 0.075f), x + Cos(inward) * (22 + 60 * beat), y + 16 + Sin(inward) * (22 + 60 * beat), 1, inward);
                MonkFigure(o, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, k, size, shut > 0.5f ? 2 : shut > 0 ? 1 : 0, left, fx, fy, U(age, 0, 0.05f));
                if (age < 0.4f) Bank(o, FxRamp.Dust, 48 + 24 * U(age, 0, 0.4f), x, y - 6, seed + k, (int)(age * 10), 0.8f * (1 - U(age, 0.1f, 0.4f)), true);
            }
            if (In(t, 0.74f, Meet - 0.3f))
            {
                int round = (int)((t - 0.74f) / 0.22f);
                MonkGive(o, round % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, t, 0.74f + round * 0.22f, 0.22f, 110 + 24 * round, 0, 0, 0.9f);
                Tide(o, FxRamp.Gold, t, 0.74f + round * 0.22f, 0.2f, 0.18f + 0.05f * round);
                Quake(o, t, 0.74f + round * 0.22f, 0.24f, 0.06f);
            }
            MonkTake(o, FxRamp.Gold, t, Meet - 0.3f, 0.3f, 160);
            if (!one) return;

            // One, with the arms of all.
            Blaze(o, FxRamp.Gold, t, Meet, 0.38f, 2);
            Blaze(o, FxRamp.Gold, t, Meet + 0.4f, 0.24f, 2);
            Tide(o, FxRamp.Gold, t, Meet, 0.8f, 0.55f);
            Flare(o, FxRamp.Gold, t, Meet, 0.6f, 352, 0, 20, seed, 1, true);
            Roller(o, FxRamp.Dust, 8, t, Meet, 1.3f, 40, 156, 72, seed + 5);
            if (t < 3.4f) MonkGuard(o, t < Meet + 0.05f ? 192 : t < Meet + 0.4f ? 224 : 240, 3, true, (int)(4 * U(t, 2.6f, 3.4f)), 0, 4, 1);
            for (int k = 0; k < 3; k++) MonkGive(o, k == 1 ? FxRamp.Wind : FxRamp.Gold, t, Meet + (k == 2 ? 0.4f : 0.1f * k), 0.8f, 150 + 20 * k);
            Surge(o, FxRamp.Gold, t, Meet, 0.8f, 200);
            for (int k = 0; k < 6; k++)
            {
                float a = face + 100 + k * 60, far = 20 + (reach + 44) * Out(U(t, Meet + 0.03f, Meet + 0.5f));
                if (!In(t, Meet + 0.03f, Meet + 1.0f)) continue;
                int spent = (int)(4 * U(t, Meet + 0.5f, Meet + 1.0f));
                MonkGreat(o, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, k % 2 == 0 ? SkillFxArt.MonkFist : SkillFxArt.MonkPalm, 64, spent, Cos(a) * far, Body + Sin(a) * far * 0.72f, 1, 0, k);
            }
            Spray(o, FxRamp.Gold, SkillFxArt.Shards, t, Meet, 0.7f, 304, 0, Body, seed, 1, true);
            Drift(o, FxRamp.Gold, SkillFxArt.Motes, t, Meet + 0.4f, 3.9f, 304, 34, 0, 16);
            Drift(o, FxRamp.Sand, SkillFxArt.Motes, t, Meet + 0.8f, 3.9f, 224, 24, 0, 24, 0.9f, 0.9f);
            Quake(o, t, Meet, 0.8f, 0.2f);
            Quake(o, t, Meet + 0.4f, 0.4f, 0.1f);
        }

        // An answer: the air gives way round the body, and of the shadowless step one of the six is there to give it.
        static void MonkGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "deflect" && skill != "redirect" && skill != "shadowless_step") return;
            bool step = skill == "shadowless_step";
            Aura(o, FxRamp.Gold, step ? 144 : 104, 0, Body, 0.8f * (1 - U(t, 0.05f, 0.4f)), true);
            if (step && t < 0.45f) MonkFigure(o, c.Seed % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, (c.Seed & 0xff) % 6, 80, (int)(4 * U(t, 0.15f, 0.45f)), (c.Seed & 1) == 0, 0, 20, 0.85f);
            MonkGive(o, FxRamp.Gold, t, 0, 0.42f, step ? 72 : 48, 0, Body);
        }
    }
}
