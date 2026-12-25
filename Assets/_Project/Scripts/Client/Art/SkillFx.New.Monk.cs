using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The monk's effects (Docs/PlayerMotion.md 3): air pressed until it ripples, always several circles about one middle;
    // the prints of fists, palms and feet; and the two halves of the ki, sand and wind, chasing each other round. Blows
    // fall in threes, two quick and one that stays.
    static partial class SkillFx
    {
        static partial void MonkNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = MonkCast(skill, c, t, o); break;
                case FxProgram.Hit: life = MonkHit(skill, c, t, o); break;
                case FxProgram.Loop: life = MonkLoop(skill, c, t, o); break;
            }
        }

        // ---- What the skills are made of ----

        // Air pressed out from a blow: thin circles about one middle, one after another, each wider and fainter.
        static void MonkRipples(List<FxStamp> o, FxRamp ramp, float t, float from, float radius, int count, float cx, float cy, bool ground = false, float gap = 0.05f, float life = 0.3f, float start = 0.55f)
        {
            for (int k = 0; k < count; k++)
            {
                float at = from + k * gap;
                if (!In(t, at, at + life)) continue;
                float u = (t - at) / life;
                Put(o, FxShape.Edge, k % 2 == 0 ? ramp : FxRamp.Wind, SkillFxArt.Even(2 * radius * (start + (1 - start) * Out(u)) * (1 - 0.16f * k)), u < 0.35f && k == 0 ? 2 : 1, cx, cy, (1 - u * u) * (1 - 0.15f * k), 0, ground);
            }
        }

        // A print driven in from behind and left hanging in the air a moment: the line of the arm, the hand, the flash and
        // the air giving way before it.
        static void MonkBlow(List<FxStamp> o, float t, float from, float x, float y, float angle, int sign, int size, float hold = 0.12f)
        {
            float life = 0.07f + hold;
            if (!In(t, from, from + life)) return;
            float u = U(t, from, from + 0.045f), back = 11 * (1 - u), gone = 1 - U(t, from + 0.05f + hold * 0.5f, from + life);
            float cos = Cos(angle), sin = Sin(angle);
            if (t < from + 0.09f) Put(o, FxShape.Streak, FxRamp.Gold, size > 1 ? 16 : 12, size > 1 ? 3 : 2, x - cos * (back + 8 * size), y - sin * (back + 8 * size), 1 - U(t, from + 0.03f, from + 0.09f), angle);
            Put(o, Sg, FxRamp.Gold, size, sign, x - cos * back, y - sin * back, gone);
            if (t >= from + 0.03f && t < from + 0.1f) Put(o, FxShape.Glint, FxRamp.Holy, size > 1 ? 13 : 9, 1, x + cos * 7 * size, y + sin * 7 * size, 1 - U(t, from + 0.05f, from + 0.1f), angle);
        }

        // A round bead of ki, 0 the palest of its colours to 4 the deepest.
        static void MonkBead(List<FxStamp> o, FxRamp ramp, int size, int shade, float x, float y, float alpha, bool ground = false) =>
            Put(o, FxShape.Lump, ramp, size, shade * 4, x, y, alpha, 0, ground);

        // The two halves of the ki chasing each other round a middle: sand and wind, each with a drop of the other in it.
        // Four pieces, or two when small.
        static void MonkHalves(List<FxStamp> o, float radius, float turn, float alpha, float cx, float cy, bool ground = false, bool eyes = true)
        {
            int size = SkillFxArt.Step4(radius);
            Put(o, FxShape.Arc, FxRamp.Sand, size, SkillFxArt.ArcFrame(150, 1, false), cx, cy, alpha, turn, ground);
            Put(o, FxShape.Arc, FxRamp.Wind, size, SkillFxArt.ArcFrame(150, 1, false), cx, cy, alpha, turn + 180, ground);
            if (!eyes) return;
            for (int k = 0; k < 2; k++)
                MonkBead(o, k == 0 ? FxRamp.Wind : FxRamp.Gold, 4, 1, cx + Cos(turn + k * 180) * radius * 0.45f, cy + Sin(turn + k * 180) * radius * 0.45f, alpha, ground);
        }

        // A foot set down: its print on the floor, dust to both sides of it, and the floor's own ripple.
        static void MonkFoot(List<FxStamp> o, float t, float from, float x, float y, int seed, float size = 1, float until = 0.6f)
        {
            if (In(t, from, from + until)) Put(o, Sg, FxRamp.Sand, size > 1.5f ? 2 : 1, SkillFxArt.SignStep, x, y - 2, 0.8f * (1 - U(t, from + until * 0.4f, from + until)), 0, true);
            Puffs(o, FxRamp.Dust, 2 + (int)size, t, from, from + 0.4f, 3 * size, 10 * size, seed, 5 + (int)size, 0.6f, x, y - 1, 3);
            Ring(o, FxRamp.Dust, t, from, 9 * size, 1, 0.1f, 0.26f, x, y, true);
        }

        // Motes of ki going round the body on a tilted ring, those behind it fainter.
        static void MonkOrbit(List<FxStamp> o, int count, float turn, float wide, float high, float alpha, float cy = Body)
        {
            for (int k = 0; k < count; k++)
            {
                float a = turn + k * 360f / count, near = 0.65f - 0.35f * Sin(a);
                Put(o, FxShape.Wisp, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, 3, 0, Cos(a) * wide, cy + Sin(a) * high, alpha * near);
                Put(o, FxShape.Dot, k % 2 == 0 ? FxRamp.Sand : FxRamp.Wind, 1, 0, Cos(a - 24) * wide, cy + Sin(a - 24) * high, alpha * near * 0.7f);
            }
        }

        static float MonkCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = Math.Min(c.Radius, 110), face = c.Dir * Deg, L = c.Length, dx = Cos(face), dy = Sin(face);
            int seed = c.Seed;
            switch (skill)
            {
                case "flurry_fist": return MonkFlurryFx(t, o, R, face, dx, dy, seed);
                case "deflect": return MonkDeflectFx(t, o, face, dx, dy, seed);
                case "beckon": return MonkBeckonFx(t, o, R, dx, dy, seed);
                case "afterimage_step": return MonkStepFx(t, o, L, face, dx, dy, seed);
                case "redirect": return MonkRedirectFx(t, o, face, seed);
                case "iron_mountain": return MonkMountainFx(t, o, L, face, dx, dy, seed);
                case "whirlwind_kick": return MonkWhirlFx(t, o, R, face, seed);
                case "collapse_fist": return MonkCollapseFx(t, o, R, face, dx, dy, seed);
                case "ki_wave": return MonkWaveFx(t, o, c.Radius, face, dx, dy, seed);
                case "flow_stance": return MonkFlowFx(t, o, face, seed);
                case "ki_burst": return MonkBurstFx(t, o, R, face, seed);
                case "hundred_fists": return MonkHundredFx(t, o, R, face, dx, dy, seed);
                case "shadowless_step": return MonkShadowlessFx(t, o, R, face, seed);
            }
            return -1;
        }

        // ---- The skills ----

        // Three fists, two side by side and the third between and past them, where the ripples open.
        static float MonkFlurryFx(float t, List<FxStamp> o, float R, float face, float dx, float dy, int seed)
        {
            float far = Math.Max(12, R - 8);
            MonkBlow(o, t, 0, dx * far + dy * 6, Body + dy * far - dx * 6, face, SkillFxArt.SignFist, 1);
            MonkBlow(o, t, 0.075f, dx * far - dy * 6, Body + dy * far + dx * 6, face, SkillFxArt.SignFist, 1);
            MonkBlow(o, t, 0.15f, dx * (far + 3), Body + dy * (far + 3), face, SkillFxArt.SignFist, 2, 0.2f);
            // Round the last one only, and outside the print, so that the fist is seen in the middle of them.
            MonkRipples(o, FxRamp.Gold, t, 0.2f, 19, 3, dx * (far + 3), Body + dy * (far + 3), false, 0.05f, 0.3f, 0.8f);
            FxLayers.Embers(o, FxRamp.Gold, 6, t, 0.18f, 13, seed, dx * (far + 4), Body + dy * (far + 4), 130, face, 0.26f);
            MonkFoot(o, t, 0.14f, dx * 7, dy * 7, seed, 1, 0.45f);
            return 0.62f;
        }

        // The palm wipes a half circle and leaves it standing in the air; what would have struck slides off along it.
        static float MonkDeflectFx(float t, List<FxStamp> o, float face, float dx, float dy, int seed)
        {
            float turn = face - 80 + 160 * Out(U(t, 0, 0.2f)), fade = 1 - U(t, 0.3f, 0.5f);
            Sweep(o, FxRamp.Wind, t, 0.02f, 0.46f, 17, 170, 0, Body, face);
            if (In(t, 0, 0.5f))
            {
                Put(o, Sg, FxRamp.Gold, 1, SkillFxArt.SignPalm, Cos(turn) * 14, Body + Sin(turn) * 14, fade);
                for (int k = 1; k < 4; k++)
                    Put(o, FxShape.Dot, FxRamp.Sand, 2, 0, Cos(turn - 22 * k) * 14, Body + Sin(turn - 22 * k) * 14, fade * (0.9f - 0.2f * k) * U(t, 0.03f * k, 0.03f * k + 0.05f));
            }
            for (int k = 0; k < 4; k++)
            {
                float from = 0.05f + k * 0.03f, u = U(t, from, from + 0.26f), a = face + 60 + k * 14;
                if (In(t, from, from + 0.26f)) Put(o, FxShape.Streak, FxRamp.Wind, 8, 1, Cos(a) * (15 + 13 * Out(u)), Body + Sin(a) * (15 + 13 * Out(u)), 1 - u, a + 62);
            }
            MonkRipples(o, FxRamp.Sand, t, 0.14f, 15, 1, 0, 0, true, 0.08f, 0.34f);
            return 0.52f;
        }

        // The hand curls twice, and twice the circle on the floor is drawn in with everything on it.
        static float MonkBeckonFx(float t, List<FxStamp> o, float R, float dx, float dy, int seed)
        {
            float curl = (float)Math.Sin(U(t, 0.12f, 0.46f) * Math.PI * 4);
            if (In(t, 0, 0.85f))
            {
                float a = U(t, 0, 0.06f) * (1 - U(t, 0.68f, 0.85f));
                Put(o, Sg, FxRamp.Gold, 2, SkillFxArt.SignPalm, dx * 4, Body + 24 + 2.5f * curl, a);
                Put(o, FxShape.Luna, FxRamp.Sand, 30, 8, dx * 4, Body + 24, 0.75f * a);
            }
            for (int k = 0; k < 3; k++)
            {
                float from = 0.04f + k * 0.17f, u = U(t, from, from + 0.4f);
                if (!In(t, from, from + 0.4f)) continue;
                Put(o, FxShape.Edge, k == 1 ? FxRamp.Wind : FxRamp.Gold, SkillFxArt.Even(2 * R * (1 - 0.85f * u * u)), 1 + (u > 0.5f ? 1 : 0), 0, 0, 0.35f + 0.6f * u * (1 - U(t, from + 0.33f, from + 0.4f)), 0, true);
            }
            for (int i = 0; i < 12; i++)
            {
                float from = 0.04f + i % 3 * 0.17f, u = U(t, from, from + 0.4f), a = i * 30 + 25 * Rnd(seed, i, 1), far = R * (1 - 0.82f * u * u);
                if (In(t, from, from + 0.4f)) Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Sand : FxRamp.Wind, 8, 1, Cos(a) * far, Sin(a) * far + 2, 0.8f * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.2f + 0.1f)), a + 180, true);
            }
            if (In(t, 0.5f, 0.72f)) Put(o, FxShape.Glint, FxRamp.Holy, 11, 1, 0, Body + 4, 1 - U(t, 0.5f, 0.72f));
            return 0.9f;
        }

        // Where the monk was a body still stands; from it the feet are printed along the way three by three, and at the
        // end the floor ripples.
        static float MonkStepFx(float t, List<FxStamp> o, float L, float face, float dx, float dy, int seed)
        {
            if (In(t, 0, 0.8f))
            {
                float gone = 1 - U(t, 0.45f, 0.8f), shake = (float)Math.Sin(t * 26) * 1.2f * U(t, 0.2f, 0.6f);
                Put(o, FxShape.Ghost, FxRamp.Gold, 1, 0, -dx * L + shake, -dy * L, 0.85f * gone);
                Put(o, FxShape.Ghost, FxRamp.Wind, 1, 0, -dx * L - shake * 2, -dy * L + 0.5f, 0.4f * gone);
            }
            MonkRipples(o, FxRamp.Gold, t, 0, 20, 3, -dx * L, -dy * L, true, 0.08f, 0.4f);
            for (int k = 0; k < 6; k++)
            {
                float at = L * (1 - (k + 0.7f) / 6.4f), from = k * 0.016f, side = (k % 2 * 2 - 1) * 3;
                if (k < 5 && k % 2 == 0 && In(t, 0, 0.12f + k * 0.05f)) Put(o, FxShape.Ghost, FxRamp.Wind, 1, 0, -dx * at, -dy * at, 0.5f * (1 - U(t, k * 0.05f, 0.12f + k * 0.05f)));
                if (In(t, from, 0.5f + k * 0.05f)) Put(o, Sg, FxRamp.Sand, 1, SkillFxArt.SignStep, -dx * at - dy * side, -dy * at + dx * side - 1, 0.9f * (1 - U(t, 0.25f + k * 0.04f, 0.5f + k * 0.05f)), 0, true);
            }
            if (In(t, 0, 0.2f))
                for (int i = 0; i < 4; i++)
                {
                    float at = L * (0.15f + 0.7f * Rnd(seed, i, 2)) * (1 - U(t, 0, 0.2f) * 0.6f), side = (i - 1.5f) * 5;
                    Put(o, FxShape.Streak, FxRamp.Wind, 16, 1, -dx * at - dy * side, Body - dy * at + dx * side, 1 - U(t, 0.05f, 0.2f), face);
                }
            Puffs(o, FxRamp.Dust, 4, t, 0.03f, 0.5f, 4, 13, seed, 6, 0.6f, dx * 5, dy * 5, 3);
            MonkRipples(o, FxRamp.Sand, t, 0.05f, 13, 2, 0, 0, true);
            return 0.84f;
        }

        // The great ball turned between the hands: both halves of the ki round the body, a palm riding on each.
        static float MonkRedirectFx(float t, List<FxStamp> o, float face, int seed)
        {
            if (In(t, 0, 0.8f))
            {
                float turn = face - 540 * U(t, 0, 0.8f), a = U(t, 0, 0.07f) * (1 - U(t, 0.62f, 0.8f)), wide = 15 + 5 * Out(U(t, 0, 0.25f));
                MonkHalves(o, wide, turn, a, 0, Body);
                for (int k = 0; k < 2; k++)
                    Put(o, Sg, FxRamp.Gold, 1, SkillFxArt.SignPalm, Cos(turn + 60 + k * 180) * (wide - 2), Body + Sin(turn + 60 + k * 180) * (wide - 2), a);
                for (int i = 0; i < 6; i++)
                {
                    float at = turn * 1.3f + i * 60, far = wide + 7 - 5 * Frac(t * 2.2f + i * 0.37f);
                    Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Sand : FxRamp.Wind, 8, 1, Cos(at) * far, Body + Sin(at) * far, 0.75f * a, at - 90);
                }
                Put(o, FxShape.Luna, FxRamp.Sand, 44, 8, 0, 0, 0.6f * a, 0, true);
            }
            MonkRipples(o, FxRamp.Gold, t, 0.3f, 24, 2, 0, 0, true, 0.15f, 0.42f);
            Puffs(o, FxRamp.Dust, 4, t, 0.03f, 0.55f, 9, 20, seed, 6, 0.5f, 0, -1, 3);
            return 0.85f;
        }

        // The body itself is the blow: the way torn open behind it, a wall of pressed air before the shoulder, the stamp
        // splitting the floor.
        static float MonkMountainFx(float t, List<FxStamp> o, float L, float face, float dx, float dy, int seed)
        {
            const float A = 0.04f;
            float hx = dx * 9, hy = Body + dy * 9;
            // The run up: ghosts leaning into it, heavy lines, dust off every step.
            for (int k = 0; k < 3; k++)
                if (In(t, 0, 0.1f + k * 0.06f)) Put(o, FxShape.Ghost, FxRamp.Sand, 1, 0, -dx * L * (0.75f - 0.25f * k), -dy * L * (0.75f - 0.25f * k), 0.6f * (1 - U(t, k * 0.06f, 0.1f + k * 0.06f)));
            if (In(t, 0, 0.3f))
                for (int i = 0; i < 6; i++)
                {
                    float along = L * (0.1f + 0.8f * Rnd(seed, i, 11)) * (1 - 0.5f * U(t, 0, 0.3f)), side = (i - 2.5f) * 4.4f;
                    Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, 16, 2 + i % 2, -dx * along - dy * side, Body - dy * along + dx * side, 1 - U(t, 0.08f, 0.3f), face);
                }
            for (int k = 0; k < 3; k++) Puffs(o, FxRamp.Dust, 2, t, k * 0.03f, 0.45f + k * 0.05f, 2, 9, seed + k, 7, 0.6f, -dx * L * (0.85f - 0.3f * k), -dy * L * (0.85f - 0.3f * k), 4);
            // The wall: arcs of pressed air standing one before another, thrown on.
            for (int k = 0; k < 3; k++)
            {
                float from = A + k * 0.045f;
                Sweep(o, k == 1 ? FxRamp.Wind : FxRamp.Gold, t, from, 0.34f, 18 + 7 * k, 130 - 12 * k, dx * 6 * k * Out(U(t, from, from + 0.3f)), Body + dy * 6 * k * Out(U(t, from, from + 0.3f)), face - 16);
            }
            if (In(t, A, A + 0.12f)) Put(o, FxShape.Glint, FxRamp.Holy, 17, 2, hx, hy, 1 - U(t, A + 0.04f, A + 0.12f), face);
            FxLayers.Splits(o, FxRamp.Sand, 6, t, A, 0.95f, 26, seed, dx * 8, dy * 8 - 2);
            FxLayers.Shock(o, FxRamp.Dust, t, A, 26, dx * 8, dy * 8 - 2, 0.36f, true);
            MonkRipples(o, FxRamp.Gold, t, A, 30, 3, dx * 8, dy * 8 - 2, true, 0.07f, 0.4f);
            FxLayers.Rubble(o, FxRamp.Dust, 5, t, A, 20, seed, dx * 8, dy * 8);
            Puffs(o, FxRamp.Dust, 5, t, A, 0.75f, 8, 24, seed + 9, 8, 0.6f, dx * 6, dy * 6, 5);
            if (In(t, A, A + 0.25f)) FxLayers.Light(o, FxRamp.Gold, 34, 0.7f * (1 - U(t, A, A + 0.25f)), hx, hy);
            return 1f;
        }

        // Twice round with the leg, once near and once at full reach: the air goes up with it in rings, and the landing
        // throws the dust out flat.
        static float MonkWhirlFx(float t, List<FxStamp> o, float R, float face, int seed)
        {
            const float Turned = 0.42f;
            if (In(t, 0, Turned + 0.06f))
            {
                float u = U(t, 0, Turned), turn = face - 70 + 760 * u, wide = R * (0.62f + 0.38f * U(u, 0.1f, 0.5f)), a = 1 - U(t, Turned - 0.02f, Turned + 0.06f);
                Put(o, FxShape.Arc, FxRamp.Gold, SkillFxArt.Step4(wide), SkillFxArt.ArcFrame(170, 0, false), 0, 3, a, turn - 60);
                Put(o, FxShape.Arc, FxRamp.Wind, SkillFxArt.Step4(wide * 0.8f), SkillFxArt.ArcFrame(150, 1, false), 0, 3, 0.85f * a, turn - 190);
                Put(o, Sg, FxRamp.Gold, 1, SkillFxArt.SignStep, Cos(turn + 14) * (wide - 4), 3 + Sin(turn + 14) * (wide - 4), a);
                for (int i = 0; i < 6; i++)
                    Put(o, FxShape.Dot, i % 2 == 0 ? FxRamp.Sand : FxRamp.Wind, 2, 0, Cos(turn - 24 * i) * (wide + 2), 3 + Sin(turn - 24 * i) * (wide + 2), a * (0.9f - 0.13f * i));
            }
            // The column: rings lifted off the floor round the body.
            for (int k = 0; k < 4; k++)
            {
                float from = 0.05f + k * 0.09f, u = U(t, from, from + 0.4f);
                if (In(t, from, from + 0.4f)) Put(o, FxShape.Broken, k % 2 == 0 ? FxRamp.Wind : FxRamp.Sand, SkillFxArt.Even(20 + 22 * u + 4 * k), SkillFxArt.BrokenFrame(1, 4, (int)(t * 24) + k), 0, 26 * u, 0.85f * (1 - u));
            }
            for (int i = 0; i < 8; i++)
            {
                float u = U(t, 0.04f, 0.56f), a = face + i * 45 + 500 * u, far = R * (0.35f + 0.6f * u);
                if (In(t, 0.04f, 0.56f)) Put(o, FxShape.Streak, FxRamp.Wind, 10, 1, Cos(a) * far, Sin(a) * far * 0.8f + 10 * u, 0.7f * (1 - u), a + 80);
            }
            FxLayers.Shock(o, FxRamp.Dust, t, Turned, R * 0.75f, 0, 0, 0.36f, true);
            MonkRipples(o, FxRamp.Gold, t, Turned, R, 3, 0, 0, true, 0.06f, 0.38f);
            Puffs(o, FxRamp.Dust, 8, t, Turned, 0.95f, R * 0.35f, R, seed, 7, 0.6f, 0, 0, 4);
            if (In(t, 0, 0.3f)) FxLayers.Light(o, FxRamp.Wind, R, 0.45f * (1 - U(t, 0.1f, 0.3f)), 0, Body);
            return 1f;
        }

        // One fist, and for a moment nothing: then the air behind what was struck caves in, ring inside ring, and bursts.
        static float MonkCollapseFx(float t, List<FxStamp> o, float R, float face, float dx, float dy, int seed)
        {
            const float A = 0.05f, B = 0.24f, C = 0.42f;
            float far = Math.Max(14, R - 7), x = dx * far, y = Body + dy * far, fx = dx * 9, fy = dy * 9 - 2;
            Gather(o, FxRamp.Gold, t, A, 20, 8, seed, -dx * 6, Body - dy * 6);
            MonkBlow(o, t, 0.02f, x, y, face, SkillFxArt.SignFist, 2, 0.2f);
            // The stamp under it.
            if (In(t, A, 1.1f)) Put(o, Sg, FxRamp.Sand, 2, SkillFxArt.SignStep, fx, fy, 0.9f * (1 - U(t, 0.7f, 1.1f)), 0, true);
            FxLayers.Splits(o, FxRamp.Gold, 7, t, A, 1.25f, R * 1.1f, seed, fx, fy);
            FxLayers.Rubble(o, FxRamp.Dust, 5, t, A, R * 0.8f, seed, fx, fy);
            Puffs(o, FxRamp.Dust, 6, t, A, 0.8f, 6, R, seed + 1, 8, 0.6f, fx, fy, 4);
            Ring(o, FxRamp.Dust, t, A, R, 2, 0.12f, 0.34f, fx, fy, true);
            // The first beat: the blow itself.
            MonkRipples(o, FxRamp.Gold, t, A + 0.03f, 20, 2, x, y, false, 0.05f, 0.22f, 0.75f);
            // The second: circles closing on the point.
            for (int k = 0; k < 4; k++)
            {
                float from = B - 0.04f + k * 0.035f, u = U(t, from, from + 0.2f);
                if (In(t, from, from + 0.2f)) Put(o, FxShape.Edge, k % 2 == 0 ? FxRamp.Sand : FxRamp.Wind, SkillFxArt.Even(2 * (4 + (24 - 3 * k) * (1 - u * u))), 1, x, y, 0.3f + 0.6f * u);
            }
            // The third: out through the back, a cone of it.
            if (In(t, C, C + 0.1f)) Put(o, FxShape.Glint, FxRamp.Holy, 21, 2, x, y, 1 - U(t, C + 0.04f, C + 0.1f), face);
            for (int k = 0; k < 3; k++)
                Sweep(o, k == 1 ? FxRamp.Wind : FxRamp.Gold, t, C + k * 0.05f, 0.36f, 20 + 8 * k, 80, x - dx * 8, y - dy * 8, face - 16);
            for (int i = 0; i < 7; i++)
            {
                float u = U(t, C, C + 0.34f), a = face + (i - 3) * 11, at = 6 + 30 * Out(u);
                if (In(t, C, C + 0.34f)) Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Gold : FxRamp.Sand, 14, 2, x + Cos(a) * at, y + Sin(a) * at, 1 - u * u, a);
            }
            MonkRipples(o, FxRamp.Gold, t, C, 26, 3, x, y);
            FxLayers.Embers(o, FxRamp.Gold, 10, t, C, 24, seed + 3, x, y, 110, face, 0.36f);
            if (In(t, A, A + 0.16f)) FxLayers.Light(o, FxRamp.Gold, 28, 0.6f * (1 - U(t, A, A + 0.16f)), x, y);
            if (In(t, C, C + 0.3f)) FxLayers.Light(o, FxRamp.Gold, 44, 0.9f * (1 - U(t, C, C + 0.3f)), x, y);
            return 1.3f;
        }

        // A sun between the palms, and it goes: the two halves wound round each other all the way out, ring after ring
        // left standing where it passed through the air.
        static float MonkWaveFx(float t, List<FxStamp> o, float R, float face, float dx, float dy, int seed)
        {
            const float A = 0.05f, Travel = 0.34f;
            float reach = Math.Max(24, R - 12);
            Gather(o, FxRamp.Gold, t, A, 22, 8, seed, dx * 6, Body + dy * 6);
            if (In(t, 0, 0.36f)) Put(o, Sg, FxRamp.Gold, 2, SkillFxArt.SignPalm, dx * 13, Body + dy * 13, 1 - U(t, 0.2f, 0.36f));
            float go = Out(U(t, A, A + Travel)), head = 14 + (reach - 14) * go;
            float hx = dx * head, hy = Body + dy * head;
            // The body of the wave, laid behind the head and thinning from the hands on.
            if (In(t, A, 0.72f))
            {
                float worn = U(t, 0.3f, 0.72f), tail = 14 + (reach - 14) * worn * 0.8f, length = Math.Max(8, head - tail), mid = (head + tail) / 2;
                Put(o, FxShape.Cut, FxRamp.Gold, Steps(length), worn < 0.4f ? 3 : worn < 0.75f ? 2 : 1, dx * mid, Body + dy * mid, 1 - worn * worn, face);
                // Two threads winding round it.
                for (int i = 0; i < 14; i++)
                {
                    float along = tail + length * (i + 0.5f) / 14, wave = (float)Math.Sin(along * 0.16f - t * 30) * (8 - 3 * worn);
                    float side = i % 2 == 0 ? wave : -wave;
                    MonkBead(o, i % 2 == 0 ? FxRamp.Sand : FxRamp.Wind, 4, 1, dx * along - dy * side, Body + dy * along + dx * side, 0.9f * (1 - worn));
                }
            }
            if (In(t, A, A + Travel + 0.1f))
            {
                float a = 1 - U(t, A + Travel, A + Travel + 0.1f);
                MonkBead(o, FxRamp.Gold, 19, 2, hx, hy, a);
                MonkBead(o, FxRamp.Gold, 14, 1, hx + dx, hy + dy, a);
                MonkBead(o, FxRamp.Gold, 9, 0, hx + dx * 2, hy + dy * 2, a);
                MonkHalves(o, 14, face - t * 1500, a, hx, hy, false, false);
                Put(o, FxShape.Arc, FxRamp.Gold, 20, SkillFxArt.ArcFrame(130, 1, false), hx - dx * 6, hy - dy * 6, 0.9f * a, face);
            }
            // The rings it went through, open to one side as the air is pushed by.
            for (int k = 0; k < 6; k++)
            {
                float at = reach * (k + 0.6f) / 6, passed = A + Travel * (1 - (float)Math.Pow(1 - (at - 14 > 0 ? (at - 14) / (reach - 14) : 0), 1 / 3f));
                float u = U(t, passed, passed + 0.42f);
                if (In(t, passed, passed + 0.42f)) Put(o, FxShape.Edge, k % 2 == 0 ? FxRamp.Sand : FxRamp.Wind, SkillFxArt.Even(14 + 20 * Out(u)), u < 0.3f ? 2 : 1, dx * at, Body + dy * at, 0.9f * (1 - u));
                Puffs(o, FxRamp.Dust, 2, t, passed, passed + 0.5f, 3, 12, seed + k, 6, 0.5f, dx * at, dy * at - 2, 3);
            }
            // Behind the monk, what it pushed back.
            Puffs(o, FxRamp.Dust, 4, t, A, 0.6f, 6, 18, seed + 20, 7, 0.6f, -dx * 9, -dy * 9, 3);
            // And where it ends.
            float end = A + Travel;
            if (In(t, end, end + 0.12f)) Put(o, FxShape.Glint, FxRamp.Holy, 21, 2, dx * reach, Body + dy * reach, 1 - U(t, end + 0.04f, end + 0.12f), face);
            MonkRipples(o, FxRamp.Gold, t, end, 26, 3, dx * reach, Body + dy * reach, false, 0.06f, 0.36f);
            FxLayers.Embers(o, FxRamp.Gold, 10, t, end, 24, seed + 5, dx * reach, Body + dy * reach, 200, face, 0.4f);
            if (In(t, A, end + 0.25f)) FxLayers.Light(o, FxRamp.Gold, 40, 0.8f * (1 - U(t, end, end + 0.25f)), hx, hy);
            return 1.05f;
        }

        // The breath, with the arms: drawn up round the body in a double spiral, let down again, and set, with the great
        // wheel printed on the floor under it.
        static float MonkFlowFx(float t, List<FxStamp> o, float face, int seed)
        {
            const float Up = 0.3f, Down = 0.62f;
            // The wheel on the floor, turning slower and slower until it is set.
            if (In(t, 0.05f, 1.3f))
            {
                float a = U(t, 0.05f, 0.2f) * (1 - U(t, 0.95f, 1.3f)), turn = face - 420 * Out(U(t, 0.05f, Down + 0.1f)), wide = t < Down ? 24 + 4 * U(t, 0.05f, Up) : 28 + 6 * Out(U(t, Down, Down + 0.12f));
                MonkHalves(o, wide, turn, 0.85f * a, 0, 0, true);
                Put(o, FxShape.Luna, FxRamp.Gold, SkillFxArt.Even(2 * wide + 6), 8, 0, 0, 0.8f * a, 0, true);
            }
            // The spiral: up with the arms, then down.
            if (In(t, 0, Down))
                for (int i = 0; i < 16; i++)
                {
                    float phase = (i / 2) / 8f, high = t < Up ? 32 * U(t, 0, Up) * phase : 32 * phase * (1 - U(t, Up, Down)), wide = 14 - 5 * phase, a = i % 2 * 180 + phase * 300 + t * 620;
                    MonkBead(o, i % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, phase > 0.6f ? 3 : 4, 1, Cos(a) * wide, high + Sin(a) * wide * 0.35f, (Sin(a) > 0 ? 0.5f : 1) * U(t, 0, 0.1f) * (1 - U(t, Down - 0.08f, Down)));
                }
            if (In(t, Up - 0.06f, Up + 0.16f)) Put(o, FxShape.Glint, FxRamp.Holy, 13, 1, 0, 34, 1 - U(t, Up, Up + 0.16f));
            // Set: three quiet circles, the floor's dust, and motes left rising.
            MonkRipples(o, FxRamp.Gold, t, Down, 38, 4, 0, 0, true, 0.09f, 0.46f);
            MonkRipples(o, FxRamp.Sand, t, Down, 16, 2, 0, Body, false, 0.07f, 0.3f);
            Puffs(o, FxRamp.Dust, 6, t, Down, 1.2f, 10, 32, seed, 7, 0.5f, 0, -1, 3);
            FxLayers.Embers(o, FxRamp.Gold, 8, t, Down, 18, seed, 0, Body, 360, 0, 0.34f);
            Rising(o, FxRamp.Gold, 10, t, Down, 1.4f, 20, 24, seed);
            if (In(t, Down, Down + 0.35f)) FxLayers.Light(o, FxRamp.Gold, 40, 0.7f * (1 - U(t, Down, Down + 0.35f)), 0, Body);
            return 1.4f;
        }

        // All of it at once: drawn into a point, out in three walls to the reach, and eight palms going with the last.
        static float MonkBurstFx(float t, List<FxStamp> o, float R, float face, int seed)
        {
            const float A = 0.05f;
            Gather(o, FxRamp.Gold, t, A, 34, 14, seed);
            // The great wheel thrown on the floor and spinning out.
            if (In(t, A, 0.8f))
            {
                float u = U(t, A, 0.8f), wide = R * (0.3f + 0.6f * Out(U(t, A, A + 0.24f)));
                MonkHalves(o, wide, face - 300 * Out(u), 0.95f * (1 - U(t, 0.4f, 0.8f)), 0, 0, true, false);
            }
            if (In(t, A, A + 0.2f)) Put(o, FxShape.Glint, FxRamp.Gold, 45, 2, 0, Body, 1 - U(t, A + 0.05f, A + 0.2f));
            // Three beats of the wall: near, middle, and the reach.
            for (int k = 0; k < 3; k++)
            {
                float from = A + k * 0.075f;
                FxLayers.Shock(o, k == 1 ? FxRamp.Wind : FxRamp.Gold, t, from, R * (0.5f + 0.22f * k), 0, 0, 0.38f, true);
                Ring(o, k == 1 ? FxRamp.Sand : FxRamp.Holy, t, from, R * (0.6f + 0.2f * k), k == 2 ? 3 : 2, 0.14f, 0.36f, 0, 0, true);
            }
            // The palms at the front of it.
            for (int k = 0; k < 8; k++)
            {
                float u = U(t, A + 0.02f, 0.46f), a = face + k * 45, far = 8 + (R - 12) * Out(u);
                if (!In(t, A + 0.02f, 0.62f)) continue;
                float gone = 1 - U(t, 0.4f, 0.62f);
                Put(o, Sg, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, k % 2 == 0 ? 2 : 1, SkillFxArt.SignPalm, Cos(a) * far, Body * 0.6f + Sin(a) * far, gone);
                Put(o, FxShape.Streak, FxRamp.Sand, 16, 2, Cos(a) * (far - 13), Body * 0.6f + Sin(a) * (far - 13), 0.8f * (1 - u), a);
            }
            // The column over the monk.
            for (int k = 0; k < 4; k++)
            {
                float from = A + k * 0.06f, u = U(t, from, from + 0.42f);
                if (In(t, from, from + 0.42f)) Put(o, FxShape.Edge, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, SkillFxArt.Even(18 + 16 * u), 1, 0, 2 + 40 * Out(u), 0.9f * (1 - u));
            }
            FxLayers.Splits(o, FxRamp.Gold, 8, t, A, 1.3f, R * 0.7f, seed);
            FxLayers.Rubble(o, FxRamp.Dust, 3, t, A, R * 0.7f, seed);
            FxLayers.Embers(o, FxRamp.Gold, 9, t, A, R * 0.9f, seed, 0, Body, 360, 0, 0.45f);
            Puffs(o, FxRamp.Dust, 8, t, 0.16f, 1, R * 0.6f, R * 1.02f, seed, 8, 0.55f, 0, 0, 5);
            Rising(o, FxRamp.Gold, 10, t, 0.4f, 1.45f, R * 0.7f, 26, seed);
            if (In(t, A, A + 0.4f)) FxLayers.Light(o, FxRamp.Gold, R * 1.2f, 1 - U(t, A, A + 0.4f), 0, Body);
            return 1.45f;
        }

        // ---- The ultimates ----

        // Twenty fists, one every tenth of a second, and none of the prints goes away: they stand in the air side by side
        // until they are a wall. Then everything stops, and one fist the size of a house goes through it.
        static float MonkHundredFx(float t, List<FxStamp> o, float R, float face, float dx, float dy, int seed)
        {
            const float Last = 2.02f, Life = 3.2f;
            float wallAt = Math.Max(22, R * 0.92f);
            (float X, float Y) At(float along, float side) => (dx * along - dy * side, Body + dy * along + dx * side);
            Darken(o, FxRamp.Shade, t, 0, 0.12f, Last, 0.5f, 120, 0.55f);
            // The stance: both halves turning under the feet, faster as it goes on.
            if (In(t, 0, Last + 0.3f))
            {
                float a = U(t, 0, 0.12f) * (1 - U(t, Last, Last + 0.3f));
                MonkHalves(o, 30 + 3 * (float)Math.Sin(t * 12), face - 200 * t - 160 * t * t, 0.75f * a, 0, 0, true, false);
                Put(o, FxShape.Luna, FxRamp.Gold, 68, 8, 0, 0, 0.7f * a, 0, true);
            }
            // The wall of fists: five columns and four rows, filled in no order, each struck in and left there.
            bool broken = t >= Last;
            for (int k = 0; k < 20; k++)
            {
                float from = k * 0.1f;
                if (t < from) break;
                int cell = k * 7 % 20;
                float side = (cell % 5 - 2) * 16 + (cell / 5 % 2) * 8 - 4, deep = wallAt + 4 + (cell / 5 - 1.5f) * 12;
                deep -= Math.Abs(side) * 0.22f;
                var (x, y) = At(deep, side);
                int size = k % 3 == 2 ? 2 : 1;
                if (!broken)
                {
                    MonkBlow(o, t, from, x, y, face, SkillFxArt.SignFist, size, 0.05f);
                    // Left standing, and all of them brighter as the wall fills.
                    if (t >= from + 0.09f) Put(o, Sg, k % 4 == 3 ? FxRamp.Wind : t > 1.5f + 0.02f * k ? FxRamp.Gold : FxRamp.Sand, size, SkillFxArt.SignFist, x, y, 0.62f + 0.3f * U(t, 0.8f, 1.9f) + 0.08f * (float)Math.Sin(t * 30 + k));
                    if (size == 2) MonkRipples(o, FxRamp.Gold, t, from + 0.03f, 22, 2, x, y, false, 0.05f, 0.24f, 0.7f);
                    FxLayers.Embers(o, FxRamp.Gold, 2, t, from + 0.03f, 13, seed + k, x, y, 120, face, 0.2f);
                }
                else if (t < Last + 0.34f)
                {
                    // Blown out of the wall by the last.
                    float u = U(t, Last, Last + 0.34f), a = face + side * 1.5f + (Rnd(seed, k, 3) - 0.5f) * 30, far = 44 * Out(u) * (0.6f + 0.6f * Rnd(seed, k, 4));
                    Put(o, Sg, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, size, SkillFxArt.SignFist, x + Cos(a) * far, y + Sin(a) * far, 1 - u);
                }
            }
            // Lines of the arms between, too many to see.
            if (t < 1.9f)
                for (int i = 0; i < 7; i++)
                {
                    int step = (int)(t / 0.05f);
                    float side = (Rnd(seed + step, i, 5) - 0.5f) * 60, along = 14 + (wallAt - 10) * Rnd(seed + step, i, 6);
                    var (x, y) = At(along, side * (0.3f + 0.7f * along / wallAt));
                    Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Wind : FxRamp.Gold, 16, 1 + i % 2, x, y, 0.75f, face + side * 0.5f);
                }
            for (int k = 0; k < 5; k++) Puffs(o, FxRamp.Dust, 3, t, k * 0.4f, k * 0.4f + 0.55f, 7, 22, seed + k, 7, 0.55f, -dx * 4, -dy * 4, 4);
            // The breath before the last: everything is drawn back to the fist.
            if (In(t, 1.8f, Last))
            {
                float u = U(t, 1.8f, Last);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30 + 12, far = 6 + 46 * (1 - u * u);
                    Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, 12, 1, -dx * 8 + Cos(a) * far, Body - dy * 8 + Sin(a) * far, u, a + 180);
                }
                MonkBead(o, FxRamp.Gold, 5 + 2 * (int)(3 * u), 0, -dx * 8, Body - dy * 8, u);
            }
            if (!broken)
            {
                FxLayers.Light(o, FxRamp.Gold, 46, 0.35f + 0.25f * U(t, 0, 1.8f) + 0.15f * (float)Math.Sin(t * 62), dx * wallAt, Body + dy * wallAt);
                return Life;
            }

            // The last fist: one as tall as two people, and it keeps going.
            float go = Out(U(t, Last, Last + 0.3f)), at = 18 + (wallAt + 24) * go;
            var (px, py) = At(at, 0);
            if (In(t, Last, Last + 0.62f))
            {
                float a = 1 - U(t, Last + 0.44f, Last + 0.62f);
                for (int k = 0; k < 2; k++) Put(o, FxShape.Arc, k == 1 ? FxRamp.Wind : FxRamp.Gold, 40 + 8 * k, SkillFxArt.ArcFrame(130, Math.Min(3, k + (int)(U(t, Last, Last + 0.6f) * 2)), false), px - dx * (12 - 6 * k), py - dy * (12 - 6 * k), a * (1 - 0.2f * k), face);
                MonkGreatFist(o, px, py, a);
            }
            if (In(t, Last, Last + 0.4f))
                for (int i = 0; i < 10; i++)
                {
                    float u = U(t, Last, Last + 0.4f), side = (i - 4.5f) * 6;
                    var (x, y) = At(8 + (30 + 70 * Rnd(seed, i, 8)) * Out(u), side);
                    Put(o, FxShape.Streak, i % 3 == 1 ? FxRamp.Wind : FxRamp.Gold, 16, 3, x, y, 1 - u, face);
                }
            var (hx, hy) = At(wallAt, 0);
            if (In(t, Last, Last + 0.22f)) Put(o, FxShape.Glint, FxRamp.Holy, 45, 2, hx, hy, 1 - U(t, Last + 0.06f, Last + 0.22f), face);
            FxLayers.Splits(o, FxRamp.Gold, 10, t, Last, 3.1f, 60, seed, dx * wallAt * 0.6f, dy * wallAt * 0.6f - 2);
            for (int k = 0; k < 2; k++) FxLayers.Shock(o, k == 1 ? FxRamp.Wind : FxRamp.Gold, t, Last + k * 0.12f, 50 + 18 * k, dx * wallAt * 0.7f, dy * wallAt * 0.7f, 0.42f, true);
            MonkRipples(o, FxRamp.Gold, t, Last + 0.06f, 62, 3, hx, hy, true, 0.11f, 0.5f, 0.75f);
            FxLayers.Embers(o, FxRamp.Gold, 20, t, Last, 60, seed, hx, hy, 160, face, 0.55f);
            FxLayers.Rubble(o, FxRamp.Dust, 8, t, Last, 44, seed, dx * wallAt * 0.6f, dy * wallAt * 0.6f);
            Puffs(o, FxRamp.Dust, 12, t, Last + 0.04f, Last + 0.95f, 14, 58, seed + 7, 9, 0.6f, dx * wallAt * 0.6f, dy * wallAt * 0.6f, 6);
            Rising(o, FxRamp.Gold, 16, t, Last + 0.3f, Life, 48, 34, seed);
            if (In(t, Last, Last + 0.6f)) FxLayers.Light(o, FxRamp.Gold, 110, 1 - U(t, Last, Last + 0.6f), hx, hy);
            return Life;
        }

        // A fist seen from the front, fifty pixels across, with the four fingers folded and the thumb laid under them. The
        // print of a fist only goes to twice its size, so this one is built up from round pieces, dark ones first for the edge.
        static void MonkGreatFist(List<FxStamp> o, float x, float y, float alpha)
        {
            for (int i = 0; i < 4; i++)
            {
                float fx = x + (i - 1.5f) * 12;
                MonkBead(o, FxRamp.Gold, 20, 4, fx, y + 7, alpha);
                MonkBead(o, FxRamp.Gold, 20, 4, fx, y - 5, alpha);
            }
            for (int i = 0; i < 3; i++) MonkBead(o, FxRamp.Gold, 19, 4, x + (i - 1) * 13, y - 14, alpha);
            // Each finger one piece from the knuckle down, a dark line left between it and the next.
            for (int i = 0; i < 4; i++)
            {
                float fx = x + (i - 1.5f) * 12, drop = i == 0 || i == 3 ? 1.5f : 0;
                for (int k = 0; k < 3; k++) MonkBead(o, FxRamp.Gold, 12, k == 2 ? 2 : 1, fx, y + 8 - drop - k * 5, alpha);
                MonkBead(o, FxRamp.Gold, 7, 0, fx, y + 10 - drop, alpha);
            }
            for (int i = 0; i < 5; i++) MonkBead(o, FxRamp.Gold, 11, i == 4 ? 0 : 1, x + (i - 2.3f) * 7, y - 13, alpha);
        }

        // One of the six, made of nothing but light: a head, a trunk, legs set wide and an arm or a leg thrown out along the
        // way it strikes, with the ends of the headband left flying. Seven pieces, and no picture of the hero is needed (the
        // view hands that over only for a dash).
        static void MonkShade(List<FxStamp> o, FxRamp ramp, float x, float y, float toward, bool kick, float beat, float alpha)
        {
            float cos = Cos(toward), sin = Sin(toward), side = cos < 0 ? -1 : 1, hit = U(beat, 0, 0.05f) * (1 - U(beat, 0.16f, 0.4f));
            float cx = x + cos * 3 * hit, cy = y + sin * 2 * hit;
            Put(o, FxShape.Cut, ramp, 9, 2, cx - side * 3, cy + 3, alpha, side > 0 ? 55 : 125);
            if (kick) Put(o, FxShape.Cut, ramp, 9 + (int)(5 * hit), 3, cx + cos * (3 + 5 * hit), cy + 5 + sin * (3 + 5 * hit), alpha, toward);
            else Put(o, FxShape.Cut, ramp, 9, 2, cx + side * 3, cy + 3, alpha, side > 0 ? 125 : 55);
            MonkBead(o, ramp, 8, 2, cx, cy + 8, alpha);
            Put(o, FxShape.Cut, ramp, kick ? 9 : 8 + (int)(5 * hit), 2, cx + cos * (kick ? -4 : 3 + 5 * hit), cy + 9 + sin * (kick ? -4 : 3 + 5 * hit), alpha, toward);
            Put(o, FxShape.Streak, FxRamp.Sand, 10, 1, cx - cos * 7, cy + 15 - sin * 5, 0.8f * alpha, toward);
            MonkBead(o, ramp, 8, 1, cx + cos * 1.5f, cy + 14 + sin, alpha);
        }

        // The wheel laid over the whole reach, and on it the monk in six places, each at something else; then all six
        // step into the one in the middle, who has not moved.
        static float MonkShadowlessFx(float t, List<FxStamp> o, float R, float face, int seed)
        {
            const float Meet = 1.5f, Life = 3.0f;
            float reach = Math.Min(R, 96) * 0.78f;
            Darken(o, FxRamp.Shade, t, 0, 0.1f, Meet, 0.6f, 128, 0.6f);
            // The wheel: opened to the reach, turning, and drawn in at the end to stay under the feet.
            if (In(t, 0, Life))
            {
                float open = Out(U(t, 0, 0.3f)), shut = U(t, Meet - 0.1f, Meet + 0.12f), wide = reach * open * (1 - shut) + 30 * shut + 2, a = U(t, 0, 0.12f) * (1 - U(t, 2.4f, Life));
                MonkHalves(o, wide, face - 150 * t - 260 * shut, 0.8f * a, 0, 0, true, false);
                Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(2 * (wide + 6)), 2, 0, 0, 0.8f * a, 0, true);
                Put(o, FxShape.Broken, FxRamp.Wind, SkillFxArt.Even(2 * (wide + 12)), SkillFxArt.BrokenFrame(1, 8, (int)(t * 12)), 0, 0, 0.7f * a, 0, true);
            }
            MonkRipples(o, FxRamp.Gold, t, 0, reach, 3, 0, 0, true, 0.08f, 0.4f);
            for (int k = 0; k < 6; k++)
            {
                float from = 0.08f + k * 0.11f, a = face + k * 60 * (k % 2 == 0 ? 1 : 1) + 30, shut = U(t, Meet - 0.14f + k * 0.012f, Meet + k * 0.012f);
                if (t < from || shut >= 1) continue;
                // Stepping from place to place: each goes round a third of the way while it is there.
                float round = a + 70 * U(t, from, Meet), far = reach * (0.8f + 0.12f * (k % 2)) * (1 - shut * shut), x = Cos(round) * far, y = Sin(round) * far * 0.86f;
                float inward = round + 180, age = t - from, shown = U(age, 0, 0.05f);
                Put(o, FxShape.Shadow, FxRamp.Smoke, 10, 0, x, y - 4, 0.6f * shown, 0, true);
                MonkFoot(o, t, from, x, y, seed + k, 1, 0.5f);
                // What each is doing, in turn and again: a fist, a kick's arc, a palm, a double fist, a sweep low, an elbow.
                float beat = Frac(age / 0.42f) * 0.42f, bx = x + Cos(inward) * 14, by = y + Body + Sin(inward) * 14;
                MonkShade(o, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, x, y, inward, k == 1 || k == 4, beat, shown);
                switch (k)
                {
                    case 0: MonkBlow(o, beat, 0, bx, by, inward, SkillFxArt.SignFist, 2); break;
                    case 1: Sweep(o, FxRamp.Gold, beat, 0, 0.26f, 22, 170, x, y + Body - 2, inward - 16); if (beat < 0.16f) Put(o, Sg, FxRamp.Gold, 1, SkillFxArt.SignStep, bx + 4 * Cos(inward), by + 4 * Sin(inward), 1 - beat / 0.16f); break;
                    case 2: MonkBlow(o, beat, 0, bx, by, inward, SkillFxArt.SignPalm, 2); MonkRipples(o, FxRamp.Wind, beat, 0.03f, 13, 2, bx, by); break;
                    case 3: MonkBlow(o, beat, 0, bx + 5 * Sin(inward), by - 5 * Cos(inward), inward, SkillFxArt.SignFist, 1); MonkBlow(o, beat, 0.07f, bx - 5 * Sin(inward), by + 5 * Cos(inward), inward, SkillFxArt.SignFist, 1); break;
                    case 4: Sweep(o, FxRamp.Wind, beat, 0, 0.26f, 20, 230, x, y + 2, inward + 16, true); break;
                    default: MonkBlow(o, beat, 0, bx, by, inward, SkillFxArt.SignPalm, 1); Sweep(o, FxRamp.Sand, beat, 0.03f, 0.2f, 16, 120, x, y + Body, inward - 60); break;
                }
            }
            // Threads from each to the middle, going round with them.
            if (In(t, 0.7f, Meet))
                for (int i = 0; i < 12; i++)
                {
                    float a = face + 30 + i / 2 * 60 + 70 * U(t, 0.08f, Meet), far = reach * (0.8f - 0.62f * Frac(t * 1.7f + i * 0.31f));
                    Put(o, FxShape.Streak, i % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, 10, 1, Cos(a) * far, 4 + Sin(a) * far * 0.86f, 0.7f, a + 180);
                }
            // The middle one, still.
            if (In(t, 0.1f, Life)) MonkOrbit(o, 4, t * 260, 14, 5, U(t, 0.1f, 0.3f) * (1 - U(t, 2.5f, Life)));
            if (t < Meet)
            {
                FxLayers.Light(o, FxRamp.Gold, 60, 0.4f, 0, Body);
                return Life;
            }
            // Six become one.
            if (In(t, Meet, Meet + 0.24f)) Put(o, FxShape.Glint, FxRamp.Holy, 45, 2, 0, Body, 1 - U(t, Meet + 0.08f, Meet + 0.24f));
            for (int k = 0; k < 6; k++)
            {
                float a = face + 30 + k * 60 + 70, u = U(t, Meet + 0.03f, Meet + 0.45f), far = 12 + (reach - 6) * Out(u);
                if (!In(t, Meet + 0.03f, Meet + 0.7f)) continue;
                float gone = 1 - U(t, Meet + 0.4f, Meet + 0.7f);
                Put(o, Sg, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, 3, k % 3 == 0 ? SkillFxArt.SignFist : k % 3 == 1 ? SkillFxArt.SignPalm : SkillFxArt.SignStep, Cos(a) * far, Body + Sin(a) * far * 0.86f, gone);
                Put(o, FxShape.Streak, FxRamp.Gold, 16, 3, Cos(a) * (far - 18), Body + Sin(a) * (far - 18) * 0.86f, 1 - u, a);
                Put(o, FxShape.Streak, FxRamp.Sand, 16, 2, Cos(a + 30) * far * 0.8f, Body + Sin(a + 30) * far * 0.7f, 1 - u, a + 30);
            }
            for (int k = 0; k < 3; k++) FxLayers.Shock(o, k == 1 ? FxRamp.Wind : FxRamp.Gold, t, Meet + k * 0.1f, reach * (0.5f + 0.2f * k), 0, 0, 0.44f, true);
            MonkRipples(o, FxRamp.Gold, t, Meet, reach * 1.05f, 5, 0, 0, true, 0.08f, 0.55f);
            FxLayers.Splits(o, FxRamp.Gold, 9, t, Meet, 2.9f, 46, seed);
            FxLayers.Embers(o, FxRamp.Gold, 18, t, Meet, 60, seed, 0, Body, 360, 0, 0.55f);
            Puffs(o, FxRamp.Dust, 12, t, Meet + 0.04f, Meet + 1, 16, 62, seed + 7, 9, 0.55f, 0, 0, 6);
            Rising(o, FxRamp.Gold, 14, t, Meet + 0.2f, Life, 40, 36, seed);
            if (In(t, Meet, Meet + 0.6f)) FxLayers.Light(o, FxRamp.Gold, 120, 1 - U(t, Meet, Meet + 0.6f), 0, Body);
            return Life;
        }

        // ---- What is struck, and what stays on ----

        // The host sends this at every cast too, from where the monk stands, not only where someone was answered: so the
        // middle is left open, for whoever is in it to be seen. The answers (a blow turned aside, sent back, met by the
        // shadowless step) throw lines and circles out from round the body; the rest, whose own effects say enough, only
        // stir the floor.
        static float MonkHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            bool answer = skill == "deflect" || skill == "redirect" || skill == "shadowless_step";
            if (!answer)
            {
                Ring(o, FxRamp.Sand, t, 0, 14, 1, 0.1f, 0.28f, 0, 0, true);
                FxLayers.Embers(o, FxRamp.Gold, 3, t, 0, 15, seed, 0, 2, 360, 0, 0.24f);
                return 0.35f;
            }
            float turn = seed * 37 % 90, big = skill == "deflect" ? 0.85f : 1.15f;
            for (int k = 0; k < 6; k++)
            {
                float u = U(t, 0, 0.24f), a = turn + k * 60, far = (12 + 9 * Out(u)) * big;
                if (In(t, 0, 0.24f)) Put(o, FxShape.Streak, k % 2 == 0 ? FxRamp.Gold : FxRamp.Wind, 10, 2, Cos(a) * far, Body + Sin(a) * far, 1 - u * u, a);
            }
            MonkRipples(o, FxRamp.Gold, t, 0, 19 * big, 3, 0, Body, false, 0.05f, 0.28f);
            FxLayers.Rubble(o, FxRamp.Dust, 2, t, 0, 13, seed);
            return 0.5f;
        }

        // While a stance is held. Waiting to be struck: an arc that keeps going round the front. In the flow: both halves
        // turning slowly under the feet and motes going round the body.
        static float MonkLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float breath = 0.5f + 0.5f * (float)Math.Sin(t * 2.6f);
            switch (skill)
            {
                case "deflect":
                    Put(o, FxShape.Crescent, FxRamp.Wind, 16, 120, 0, Body, 0.6f, c.Dir * Deg + 40 * (float)Math.Sin(t * 9));
                    return 0;
                case "redirect":
                    Put(o, FxShape.Crescent, FxRamp.Sand, 16, 110, 0, Body, 0.7f, -t * 420);
                    Put(o, FxShape.Crescent, FxRamp.Wind, 16, 110, 0, Body, 0.7f, 180 - t * 420);
                    return 0;
                case "flow_stance":
                    MonkHalves(o, 16, -t * 80, 0.35f + 0.15f * breath, 0, 0, true, false);
                    MonkOrbit(o, 3, -t * 190, 11, 4, 0.85f, Body - 1);
                    return 0;
                case "shadowless_step":
                    MonkHalves(o, 24, -t * 120, 0.5f + 0.15f * breath, 0, 0, true);
                    for (int k = 0; k < 2; k++)
                    {
                        // Where it was a moment ago: a print on one side, then the other.
                        float at = Frac(t * 1.1f + k * 0.5f), a = (k * 180 + (int)(t * 1.1f + k * 0.5f) * 137) % 360;
                        if (at < 0.6f) Put(o, Sg, k == 0 ? FxRamp.Gold : FxRamp.Wind, 1, SkillFxArt.SignStep, Cos(a) * 15, Sin(a) * 11, 0.8f * (1 - at / 0.6f), 0, true);
                    }
                    MonkOrbit(o, 4, t * 260, 13, 5, 0.8f);
                    return 0;
            }
            return -1;
        }
    }
}
