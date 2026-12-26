using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the samurai's effects (Docs/PlayerMotion.md 4): laid before the blade's own lines, so what is
    // fine is seen over what is wide. A hush, one line, a click, and only then does the world come open: every great
    // shape here (the moon, the warrior, the tree, the rent) breaks on the click, into petals. Clean edges only; a
    // brush's blot is the boss Shigure's.
    static partial class SkillFx
    {
        // How far down the great figures behind the samurai are pressed, so none is brighter than the one who stands there.
        const uint SamShadow = 0x8C96B4, SamDusk = 0xB4BED2, SamPlate = 0xCED4E6;

        // ---- the class's great pieces ----

        static void Sam(List<FxStamp> o, FxRamp ramp, int kind, int variant, float width, float x, float y, float alpha, float angle = 0, bool ground = true, int worn = 0, bool lit = false, bool left = false, uint tint = 0)
        {
            if (alpha <= 0.02f) return;
            Put(o, FxShape.OfSamurai, ramp, SkillFxArt.Wide(width), SkillFxArt.SamFrame(kind, variant, worn, lit, left), x, y, Math.Min(1, alpha), angle, ground);
            if (tint == 0) return;
            FxStamp last = o[o.Count - 1];
            last.Tint = tint;
            o[o.Count - 1] = last;
        }

        // A figure or tree standing with its foot at a height.
        static void SamStands(List<FxStamp> o, FxRamp ramp, int kind, int variant, float width, float x, float foot, float alpha, int worn = 0, bool lit = false, bool left = false, uint tint = SamDusk) =>
            Sam(o, ramp, kind, variant, width, x, foot + SkillFxArt.SamTall(kind, variant, SkillFxArt.Wide(width)) / 2f, alpha, 0, true, worn, lit, left, tint);

        // The painted warrior seated behind them, its middle at a height: pressed down, so it is never brighter than they are.
        static void SamSeated(List<FxStamp> o, float t, int pose, float width, float x, float y, float alpha, int worn, bool lit, uint tint = SamPlate) =>
            Sam(o, Steel, SkillFxArt.SamArmour, pose, width, x, y, alpha, 0, true, worn, lit, Frac(t * 1.4f) > 0.5f, tint);

        // How far gone a thing is, u of the way through its going.
        static int SamWorn(float u) => Math.Clamp((int)(u * 4), 0, 3);

        // The crescent a cut leaves, R from its middle: out in three frames, held, and gone in flakes, still turning a little.
        static void SamCrescent(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float R, float cx, float cy, float angle, int variant = 0, bool ground = false, float alpha = 1, float turn = 26)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, wide = R * (0.72f + 0.28f * Out(U(t, from, from + 0.07f)));
            int size = SkillFxArt.Wide(wide);
            float way = angle + turn * (Out(u) - 0.5f);
            Sam(o, ramp, SkillFxArt.SamArc, variant, wide, cx + Cos(way) * size / 2, cy + Sin(way) * size / 2, alpha * (u < 0.5f ? 1 : 1.5f - u), way, ground, u < 0.3f ? 0 : u < 0.5f ? 1 : u < 0.75f ? 2 : 3);
        }

        // A line from end to end of the view: with its light, then a hair, then in pieces.
        static void SamStroke(List<FxStamp> o, FxRamp ramp, float t, float from, float hush, float fade, float length, float cx, float cy, float angle, bool ground = false)
        {
            if (!In(t, from, from + hush + fade)) return;
            float age = t - from, u = U(age, hush, hush + fade);
            Sam(o, ramp, SkillFxArt.SamLine, age < 0.08f ? 0 : age < 0.14f ? 1 : 2, length, cx, cy, 1 - 0.5f * u, angle, ground, SamWorn(u));
        }

        // The rent: wide open at once, closing by steps, its last thread in flakes.
        static void SamOpens(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float length, float cx, float cy, float angle, bool ground = false)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int open = u < 0.05f ? 1 : u < 0.12f ? 2 : u < 0.4f ? 3 : u < 0.6f ? 2 : u < 0.8f ? 1 : 0;
            Sam(o, ramp, SkillFxArt.SamRent, open, length, cx, cy, u < 0.8f ? 1 : 1 - (u - 0.8f) * 4, angle, ground, u < 0.7f ? 0 : u < 0.85f ? 1 : 2);
        }

        // Petals by the hundred flung out from a point, falling as they slow.
        static void SamBurst(List<FxStamp> o, float t, float from, float life, float diameter, float cx, float cy, int seed, float alpha = 1, bool ground = false, FxRamp ramp = Pink)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            Sam(o, ramp, SkillFxArt.SamPetals, seed, diameter * (0.25f + 0.75f * Out(u)), cx, cy - 16 * u * u, alpha * (u < 0.4f ? 1 : 1 - (u - 0.4f) / 0.6f), 30 * Out(u) + seed * 70, ground);
        }

        // Petals coming down over everything, two falls at a time, swaying.
        static void SamFalls(List<FxStamp> o, float t, float from, float until, float diameter, float drop, float cx, float cy, float alpha = 1, float beat = 1.1f, bool ground = false)
        {
            if (!In(t, from, until)) return;
            float fade = U(t, from, from + 0.12f) * U(until - t, 0, 0.45f);
            for (int i = 0; i < 2; i++)
            {
                float at = (t - from) / beat + i * 0.5f, u = Frac(at);
                int turn = (int)at * 2 + i;
                Sam(o, Pink, SkillFxArt.SamPetals, turn, diameter, cx + 9 * (float)Math.Sin(u * 5 + i * 2), cy + drop * (0.5f - u), alpha * fade * Math.Min(1, 1.6f * (float)Math.Sin(u * Math.PI)), turn * 90 + 12 * u, ground);
            }
        }

        // A ring of petals all flying round, the middle left clear.
        static void SamWheel(List<FxStamp> o, FxRamp ramp, float diameter, float x, float y, float angle, float alpha, int variant, bool ground = false) =>
            Sam(o, ramp, SkillFxArt.SamPetals, variant, diameter, x, y, alpha, angle, ground, 0, true);

        // The guard's click as the whole view hears it: a ring of steel on the floor.
        static void SamClick(List<FxStamp> o, in FxContext c, float t, float at, float R, float light = 0.7f)
        {
            Surge(o, Steel, t, at, 0.34f, R, c.AwayX, c.AwayY, true, 0.8f);
            Flare(o, Steel, t, at, 0.2f, R, c.AwayX, c.AwayY + Waist, c.Seed, light, true);
        }

        // ---- the skills ----

        // Returns how long it lasts, or -1 when the skill has no layer here.
        static float SamuraiGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, L = c.Length, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            bool left = dx < -0.01f;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: one thin crescent and one line; the petals wait for the click.
                case "iaido":
                {
                    const float click = 0.56f;
                    float mx = dx * R * 0.5f, my = Waist + dy * R * 0.5f;
                    if (In(t, 0, 0.5f)) Aura(o, Dark, 160, mx, my, 0.8f * (1 - U(t, 0.12f, 0.5f)), true);
                    SamCrescent(o, Dark, t, 0.03f, 0.36f, 80, 0, Waist, face - 8, 2, true, 0.8f);
                    SamCrescent(o, Steel, t, 0.02f, 0.34f, 80, 0, Waist, face, 0);
                    SamStroke(o, Steel, t, 0.03f, 0.12f, 0.24f, 144, dx * 58, Waist + dy * 58, face);
                    SamBurst(o, t, click, 0.4f, 120, mx, my, seed, 1);
                    Surge(o, Pink, t, click, 0.3f, 52, mx, my, true, 0.7f);
                    return 0.96f;
                }
                // 3: petals drawn in to the scabbard; with the click the guard itself is stamped on the floor.
                case "sheathe":
                {
                    const float home = 0.34f, click = 0.65f;
                    if (In(t, 0, click)) Aura(o, Dark, 160 - 40 * U(t, home, click), 0, Waist, 0.75f * U(t, 0, 0.08f), true);
                    if (In(t, 0.04f, click))
                    {
                        float u = U(t, 0.04f, click);
                        SamWheel(o, Pink, 136 * (1 - 0.7f * u * u), 0, Waist, 260 * u * u, 0.35f + 0.6f * u, seed, true);
                    }
                    if (In(t, click, 1.2f))
                    {
                        float u = U(t, click, 1.2f);
                        Aura(o, Pink, 160, 0, 0, 0.6f * (1 - u), true, true);
                        Sam(o, Steel, SkillFxArt.SamGuard, 0, 72 + 48 * Out(u), 0, 2, 1 - 0.5f * u, 40 * Out(u), true, SamWorn(u * 1.1f - 0.2f));
                    }
                    Surge(o, Steel, t, click, 0.4f, 72, 0, 0, true, 0.8f);
                    SamBurst(o, t, click, 0.5f, 120, 0, Waist, seed, 0.9f, true);
                    return 1.2f;
                }
                // 5: three moons on three beats, full, waning, thin: each cut is the lit edge of the next.
                case "waning_moon":
                {
                    if (In(t, 0, 0.8f)) Aura(o, Dark, 176, dx * 30, Waist + dy * 30, 0.8f * (1 - U(t, 0.4f, 0.8f)), true);
                    for (int k = 0; k < 3; k++)
                    {
                        float from = k == 0 ? 0.02f : k == 1 ? 0.12f : 0.25f, life = k == 2 ? 0.62f : 0.26f, turn = face + (k - 1) * 34;
                        if (In(t, from, from + life))
                        {
                            float u = U(t, from, from + life);
                            Sam(o, k == 1 ? Dark : Steel, SkillFxArt.SamMoon, k == 2 ? SkillFxArt.SamThin : SkillFxArt.SamWhole, 72 + 16 * k, Cos(turn) * (44 + 6 * Out(u)), Waist + Sin(turn) * (44 + 6 * Out(u)), (k == 2 ? 0.95f : 0.7f) * (1 - 0.6f * u * u),
                                k == 2 ? face : 0, true, SamWorn(u * 1.2f - 0.2f), k == 2, false, k == 2 ? 0 : SamDusk);
                        }
                        SamCrescent(o, k == 1 ? Dark : Steel, t, from, 0.26f, 56 + 12 * k, 0, Waist, turn, k == 1 ? 2 : 1);
                    }
                    SamBurst(o, t, 0.3f, 0.6f, 128, dx * 44, Waist + dy * 44, seed, 0.9f);
                    return 0.98f;
                }
                // 8: the crescent is left standing at the place they were, and opens there when they have already put it away.
                case "retreat_slash":
                {
                    float ox = dx * L, oy = dy * L + Waist;
                    if (In(t, 0, 0.5f)) Aura(o, Dark, 176, ox * 0.7f, oy * 0.7f, 0.85f * (1 - U(t, 0.15f, 0.5f)), true);
                    SamCrescent(o, Pink, t, 0.03f, 0.5f, 64, ox - dx * 8, oy - dy * 8, face - 6, 0, false, 0.8f);
                    SamCrescent(o, Steel, t, 0, 0.42f, 80, ox - dx * 8, oy - dy * 8, face, 0);
                    Roller(o, FxRamp.Dust, 4, t, 0.16f, 0.5f, 8, 34, 48, seed, 0, -4, 0.6f);
                    SamBurst(o, t, 0.66f, 0.34f, 112, ox + dx * 20, oy + dy * 20, seed, 0.85f);
                    Surge(o, Pink, t, 0.05f, 0.4f, 60, ox, oy, true, 0.8f);
                    return 1;
                }
                // 11: the guard of a sword as large as the view, turned once like a lock behind them, the night held at its rim.
                case "foresight":
                {
                    Night(o, Dark, t, 0, 0.06f, 0.55f, 0.4f, 0.5f);
                    if (In(t, 0, 0.9f))
                    {
                        float u = U(t, 0, 0.9f), shut = Out(U(t, 0, 0.16f));
                        Aura(o, Dark, 208, 0, Waist, 0.8f * (1 - u), true);
                        Sam(o, Steel, SkillFxArt.SamGuard, 0, 184 - 56 * shut, 0, Waist, 0.95f * (0.3f + 0.7f * shut) * (1 - 0.5f * u), 90 * shut + 12 * u, true, SamWorn(u * 1.5f - 0.5f), false, false, SamDusk);
                    }
                    SamStroke(o, Steel, t, 0.12f, 0.16f, 0.3f, 288, 0, Waist + 5, 0);
                    Tide(o, Dark, t, 0.14f, 0.3f, 0.35f, 2);
                    Surge(o, Steel, t, 0.14f, 0.5f, 112, 0, 0, true, 0.9f);
                    SamBurst(o, t, 0.16f, 0.7f, 160, 0, Waist, seed, 0.7f, true);
                    return 0.98f;
                }
                // 15: three lines side by side down the whole way and the wind rolling off them; the click opens all three.
                case "gale_slash":
                {
                    const float click = 0.56f;
                    float mx = -dx * L * 0.5f, my = Waist - dy * L * 0.5f;
                    Night(o, Dark, t, 0, 0.05f, 0.7f, 0.42f, 0.46f);
                    if (In(t, 0, 0.5f)) Aura(o, FxRamp.Wind, 208, mx, my, 0.5f * (1 - U(t, 0.1f, 0.5f)), true);
                    for (int k = -1; k <= 1; k++)
                    {
                        float side = k * 20;
                        SamStroke(o, k == 0 ? Steel : FxRamp.Wind, t, 0.02f * Math.Abs(k), 0.3f, 0.24f, k == 0 ? 256 : 192, mx - dy * side - dx * 10 * Math.Abs(k), my + dx * side - dy * 10 * Math.Abs(k), face, k != 0);
                    }
                    SamCrescent(o, Steel, t, 0.02f, 0.4f, 72, 0, Waist, face, 1);
                    SamCrescent(o, FxRamp.Wind, t, 0.05f, 0.42f, 72, -dx * L, Waist - dy * L, face + 180, 2, true, 0.8f);
                    for (int k = 0; k < 6 && In(t, 0.03f, 0.75f); k++)
                    {
                        // Dust thrown to both sides of the way, in the order they passed.
                        float from = 0.03f + 0.02f * k, u = U(t, from, from + 0.6f), at = L * (0.05f + 0.19f * k), side = (k % 2 == 0 ? 1 : -1) * (10 + 34 * Out(u));
                        if (u > 0 && u < 1) Bank(o, FxRamp.Dust, 48 + 32 * Out(u), -dx * at - dy * side, -dy * at + dx * side, k, SamWorn(u), 0.7f * (1 - u * 0.6f), true);
                    }
                    Quake(o, t, click, 0.15f);
                    SamOpens(o, Pink, t, click, 0.56f, 224, mx, my, face);
                    Tide(o, Pink, t, click, 0.36f, 0.3f);
                    Surge(o, Pink, t, click, 0.5f, 120, mx, my, true, 0.9f);
                    SamBurst(o, t, click, 0.64f, 208, mx, my, seed, 1);
                    SamClick(o, c, t, click, 64);
                    return 1.24f;
                }
                // 19: they turn once, and the floor is a flower wider than the view is tall.
                case "blossom_cut":
                {
                    const float click = 0.72f;
                    Night(o, Dark, t, 0, 0.06f, 0.8f, 0.42f, 0.48f);
                    Tide(o, Pink, t, 0.1f, 0.4f, 0.35f);
                    Flower(o, Pink, t, 0.08f, 1.1f, 192, 0, 0, face, true, 0.85f);
                    if (In(t, 0.04f, 1.1f))
                    {
                        float u = U(t, 0.04f, 1.1f);
                        SamWheel(o, Pink, 96 + 128 * Out(u), 0, Waist, face + 300 * Out(u), 1 - u * u, seed);
                        SamWheel(o, FxRamp.Plain, 72 + 80 * Out(u), 0, Waist, face + 90 + 420 * Out(u), 0.8f * (1 - u * u), seed + 1, true);
                    }
                    for (int k = 0; k < 3; k++) SamCrescent(o, k == 1 ? Pink : Steel, t, 0.02f + 0.08f * k, 0.4f, 72 + 14 * k, 0, Waist, face + 130 * k, 1, k == 1, 1, 90);
                    Surge(o, Pink, t, 0.14f, 0.6f, 132, 0, 0, true, 0.9f);
                    Roller(o, FxRamp.Dust, 6, t, 0.12f, 0.6f, 30, 96, 56, seed, 0, -2, 0.55f);
                    Quake(o, t, 0.14f, 0.18f);
                    SamClick(o, c, t, click, 72);
                    SamBurst(o, t, click, 0.5f, 224, 0, Waist, seed + 2, 1);
                    return 1.24f;
                }
                // 23: the floor is a lake at night: one drop, and the moon comes up behind them and lies whole at their feet.
                case "still_water":
                {
                    const float lands = 0.16f, rises = 0.3f, ends = 1.3f;
                    Night(o, Dark, t, 0, 0.1f, 0.95f, 0.4f, 0.6f);
                    if (In(t, 0.04f, ends))
                    {
                        float u = U(t, 0.04f, ends), up = Out(U(t, rises - 0.14f, rises + 0.3f)), gone = U(t, 0.95f, ends);
                        Aura(o, Dark, 208, 0, 30, 0.9f * up * (1 - gone), true);
                        Sam(o, Steel, SkillFxArt.SamMoon, SkillFxArt.SamWhole, 112, 0, 4 + 30 * up, 0.95f * up, 0, true, SamWorn(gone), t > 0.5f, false, SamDusk);
                        Sam(o, Dark, SkillFxArt.SamWater, 0, 256 * (0.5f + 0.5f * Out(u)), 0, -34, 0.95f * (1 - gone), 0, true, SamWorn(gone));
                    }
                    for (int k = 0; k < 3; k++) Surge(o, k == 1 ? Dark : Steel, t, lands + 0.2f * k, 0.7f, 136 - 20 * k, 0, -6, true, 0.8f);
                    Tide(o, Dark, t, lands, 0.4f, 0.4f, 2);
                    Flare(o, Steel, t, lands, 0.24f, 112, 0, 2, seed, 0.8f, true);
                    Quake(o, t, lands, 0.12f);
                    Drift(o, Steel, SkillFxArt.Motes, t, 0.3f, ends, 256, 40, 0, 30, 0.8f, 0.8f, true);
                    SamFalls(o, t, 0.4f, ends, 256, 60, 0, 20, 0.8f, 0.9f, true);
                    return 1.32f;
                }
                // 28: the two wings of the cut close into one bird, larger than they are, and it is gone past the moon.
                case "flying_swallow":
                {
                    const float click = 0.6f;
                    Night(o, Dark, t, 0, 0.06f, 0.85f, 0.4f, 0.6f);
                    if (In(t, 0, 1.2f))
                    {
                        // Behind the bird, never before it.
                        float u = SkillFxArt.SamPainted ? U(t, 0.12f, 0.3f) : U(t, 0.02f, 0.2f), gone = U(t, 0.75f, 1.2f);
                        Sam(o, Steel, SkillFxArt.SamMoon, SkillFxArt.SamThin, 136, dx * 50, 10 + dy * 46, 0.9f * u, face + 180, true, SamWorn(gone), false, false, SamDusk);
                    }
                    Aura(o, Dark, 224, dx * 40, Waist + dy * 40, 0.8f * (1 - U(t, 0.4f, 1.1f)), true);
                    SamCrescent(o, Dark, t, 0, 0.32f, 72, 0, Waist, face + 26, 2, SkillFxArt.SamPainted);
                    SamCrescent(o, Steel, t, 0.05f, SkillFxArt.SamPainted ? 0.26f : 0.4f, 80, 0, Waist, face - 14, 0, SkillFxArt.SamPainted);
                    Tide(o, Dark, t, 0.06f, 0.35f, 0.4f, 2);
                    if (SkillFxArt.SamPainted)
                    {
                        if (In(t, 0.02f, 0.72f))
                        {
                            // It is there with the cut itself: wings swept, one great beat over them, and away along the line.
                            float u = U(t, 0.02f, 0.72f), far = 6 + 18 * Out(U(u, 0, 0.3f)) + 230 * u * u * u * u;
                            // Light under it, or its dark wings are lost in the night it makes.
                            Aura(o, Steel, 224, dx * far, 10 + dy * far, 0.85f * Math.Min(1, u * 8) * (1 - U(u, 0.75f, 1)), true);
                            int wing = u < 0.1f ? 2 : u < 0.2f ? 1 : u < 0.5f ? 0 : u < 0.62f ? 1 : 2;
                            for (int k = 2; k >= 0; k--)
                                Sam(o, k == 0 ? Steel : Dark, SkillFxArt.SamSwallow, wing, 104 + 48 * Out(U(u, 0, 0.5f)), dx * (far - 30 * k * u), 10 + dy * (far - 30 * k * u), k == 0 ? 1 : 0.42f - 0.1f * k, face, true, k == 0 ? SamWorn(u * 1.6f - 0.7f) : 1, false, false, k == 0 ? 0 : SamShadow);
                        }
                    }
                    else if (In(t, 0.08f, 0.7f))
                    {
                        // It opens its wings over them and goes, the wind of it on the floor.
                        float u = U(t, 0.08f, 0.7f), far = 24 + 210 * u * u;
                        for (int k = 2; k >= 0; k--)
                            Sam(o, k == 0 ? Steel : Dark, SkillFxArt.SamSwallow, u < 0.25f ? 2 : u < 0.4f ? 1 : 0, 88 + 56 * Out(u), dx * (far - 26 * k * u), 10 + dy * (far - 26 * k * u), (k == 0 ? 0.95f : 0.45f - 0.1f * k) * (1 - 0.4f * u), face, k > 0, k == 0 ? SamWorn(u * 1.3f - 0.4f) : 1);
                    }
                    // The wind of it: with the painted bird, only when it has gone.
                    Surge(o, Steel, t, SkillFxArt.SamPainted ? 0.4f : 0.08f, 0.6f, 128, 0, 0, true, 0.9f);
                    if (!SkillFxArt.SamPainted) Roller(o, FxRamp.Dust, 7, t, 0.1f, 0.6f, 26, 110, 64, seed, 0, -2, 0.6f);
                    Quake(o, t, 0.08f, 0.2f);
                    SamStroke(o, Steel, t, click, 0.08f, 0.3f, 320, dx * 50, Waist + dy * 50, face);
                    Tide(o, Pink, t, click, 0.4f, 0.35f);
                    SamClick(o, c, t, click, 88);
                    SamBurst(o, t, click, 0.6f, 256, dx * 40, Waist + dy * 40, seed, 1);
                    SamFalls(o, t, 0.5f, 1.24f, 256, 70, dx * 20, 14, 0.8f, 0.8f);
                    return 1.26f;
                }
                // 32: someone in old armour draws with them: three crescents on three beats, three rents on the click.
                case "triple_draw":
                {
                    const float click = 0.7f, ends = 1.5f;
                    float mx = dx * 56, my = Waist + dy * 56;
                    Night(o, Dark, t, 0, 0.05f, 1.05f, 0.42f, 0.64f);
                    if (In(t, 0, 1.3f))
                    {
                        float up = Out(U(t, 0, 0.14f)), gone = U(t, 0.86f, 1.3f);
                        Aura(o, Dark, 208, -dx * 10, 34, 0.9f * up * (1 - gone), true);
                        if (SkillFxArt.SamPainted)
                        {
                            // A sweep and a lift to each of the three; on the click the blade lies across the knees again.
                            int beat = t < 0.02f || t > click - 0.03f ? SkillFxArt.SamRests : t < 0.06f ? SkillFxArt.SamLifts : t < 0.1f ? SkillFxArt.SamSweeps : t < 0.15f ? SkillFxArt.SamDrawsBack : t < 0.19f ? SkillFxArt.SamSweeps
                                : t < click - 0.09f ? SkillFxArt.SamLifts : SkillFxArt.SamSweeps;
                            SamSeated(o, t, beat, 208, -dx * 14, 2 + 6 * up, 0.55f + 0.45f * up, SamWorn(gone), t > 0.02f);
                        }
                        else SamStands(o, Steel, SkillFxArt.SamWarrior, t < 0.02f || t > click - 0.06f ? SkillFxArt.SamWaits : t < 0.2f ? SkillFxArt.SamHigh : SkillFxArt.SamDrawn, 112, -dx * 26, -22 + 8 * up, 0.95f * up, SamWorn(gone), t > click, left);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float from = 0.02f + 0.09f * k, turn = face + (k == 0 ? -20 : k == 1 ? 20 : 0);
                        SamCrescent(o, k == 1 ? Dark : Steel, t, from, 0.34f, 64 + 16 * k, 0, Waist, turn, k == 2 ? 0 : k + 1);
                        SamStroke(o, Steel, t, from, click - from, 0.2f, 224 + 48 * k, mx, my, turn);
                        Quake(o, t, from, 0.1f + 0.04f * k, 0.05f);
                        SamOpens(o, k == 1 ? Dark : Pink, t, click + 0.05f * k, 0.6f, 176 + 32 * k, mx, my, turn, true);
                    }
                    Tide(o, Dark, t, 0.2f, 0.3f, 0.35f, 2);
                    Blaze(o, Steel, t, click, 0.22f);
                    Quake(o, t, click, 0.25f, 0.12f);
                    Tide(o, Pink, t, click, 0.5f, 0.45f);
                    SamClick(o, c, t, click, 96);
                    Surge(o, Pink, t, click + 0.03f, 0.6f, 136, mx, my, true, 0.9f);
                    Surge(o, Steel, t, click + 0.12f, 0.6f, 120, mx, my, true, 0.8f);
                    Roller(o, FxRamp.Dust, 7, t, click, 0.6f, 24, 120, 64, seed, mx, my - 6, 0.55f);
                    SamBurst(o, t, click, 0.75f, 240, mx, my, seed, 1);
                    SamFalls(o, t, click + 0.1f, ends, 256, 80, mx * 0.6f, 16, 0.9f, 0.8f);
                    return 1.52f;
                }
                // 37: everything draws in to one who sits before the moon; the eyes open, and there is nothing left but the moon.
                case "no_mind":
                {
                    const float wakes = 0.42f, ends = 1.6f;
                    float up = Out(U(t, 0, 0.3f)), gone = U(t, 1.06f, ends);
                    Night(o, Dark, t, 0, 0.12f, 1.15f, 0.42f, 0.68f);
                    if (In(t, 0, ends))
                    {
                        Aura(o, Dark, 240, 0, 26, 0.9f * up * (1 - gone), true);
                        if (t > wakes && !SkillFxArt.SamPainted) Aura(o, Steel, 176 + 16 * Out(U(t, wakes, 1)), 0, 26, 0.55f * (1 - U(t, wakes, 1.2f)), true);
                        Sam(o, Steel, SkillFxArt.SamMoon, SkillFxArt.SamWhole, 128 + 16 * Out(U(t, wakes, wakes + 0.2f)), 0, 12 + 14 * up, 0.95f * up, 0, true, SamWorn(gone), t > wakes, false, SkillFxArt.SamPainted ? t > wakes ? SamDusk : SamShadow : t > wakes ? 0 : SamShadow);
                        // It sits as they do, and wakes when they do.
                        if (SkillFxArt.SamPainted) SamSeated(o, t, SkillFxArt.SamRests, 208, 0, 2 + 6 * up, 0.5f + 0.5f * up, SamWorn(gone * 1.4f), t > wakes, t > wakes ? SamPlate : SamShadow);
                        else SamStands(o, Dark, SkillFxArt.SamWarrior, SkillFxArt.SamSits, 104, 0, -8, 0.95f * up, SamWorn(gone * 1.4f), t > wakes, left);
                    }
                    if (In(t, 0, wakes))
                    {
                        float u = U(t, 0, wakes);
                        SamWheel(o, Pink, 288 * (1 - 0.75f * u * u), 0, Waist + 6, 160 * u * u, 0.3f + 0.7f * u, seed);
                    }
                    Blaze(o, Steel, t, wakes, 0.24f);
                    Quake(o, t, wakes, 0.25f, 0.1f);
                    Tide(o, Dark, t, wakes, 0.6f, 0.5f, 2);
                    SamStroke(o, Steel, t, wakes, 0.1f, 0.34f, 320, 0, Waist + 11, 0);
                    for (int k = 0; k < 3; k++) Surge(o, k == 1 ? Pink : Steel, t, wakes + 0.1f * k, 0.7f, 160 - 34 * k, 0, 0, true, 0.9f);
                    SamBurst(o, t, wakes, 0.8f, 256, 0, Waist, seed, 1);
                    Roller(o, FxRamp.Dust, 8, t, wakes, 0.5f, 30, 110, 48, seed, 0, -2, 0.5f);
                    Drift(o, Steel, SkillFxArt.Motes, t, wakes + 0.2f, ends, 176, 50, 0, 20, 0.9f, 0.8f);
                    SamFalls(o, t, 0.8f, ends, 256, 80, 0, 16, 0.9f, 0.9f);
                    return 1.62f;
                }
                case "issen": SamuraiIssenGrand(c, t, o); return 3.5f;
                case "senbonzakura": SamuraiSenbonGrand(c, t, o); return 1.36f;
                default: return -1;
            }
        }

        // Issen. A moon the height of the view and the old warrior before it; one line through both; nothing. Then the click:
        // the moon comes apart along the line and slides, the rent lets the light through, and at the last the halves
        // and the warrior go to petals together.
        static void SamuraiIssenGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Drawn = 0.08f, Opens = 0.55f, Slides = 0.95f, Breaks = 1.62f, End = 3.5f;
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            bool left = dx < -0.01f;
            // The line as it lies, never upside down, so the moon's upper half is the upper one.
            float cut = left ? face + 180 : face;
            int seed = c.Seed;
            float mx = dx * 66, my = Waist + dy * 66, hush = In(t, Drawn + 0.12f, Opens) ? 1 : 0;

            Night(o, Dark, t, 0, 0.06f, 2.7f, 0.75f, 0.74f);
            Tide(o, Dark, t, Drawn, 0.3f, 0.5f, 2);
            Tide(o, Pink, t, Opens, 0.5f, 0.6f);
            Tide(o, Pink, t, Slides, 0.45f, 0.45f);
            Tide(o, Pink, t, Breaks, 0.9f, 0.7f);

            float up = Out(U(t, 0, 0.1f)), apart = Out(U(t, Opens, Opens + 0.12f)) * 6 + 24 * Out(U(t, Slides, Breaks)) * U(t, Slides, Slides + 0.1f), gone = U(t, Breaks, Breaks + 0.5f);
            if (gone < 1)
            {
                Aura(o, Dark, 320, mx, my, up * (1 - gone) * (1 - 0.4f * hush), true);
                if (t > Opens) Aura(o, Pink, 240 + 48 * U(t, Slides, Breaks), mx, my, (0.35f + 0.45f * U(t, Slides, Breaks)) * (1 - gone), true);
                uint tint = hush > 0 ? SamShadow : t < Opens ? SamDusk : 0;
                if (t < Opens) Sam(o, Steel, SkillFxArt.SamMoon, SkillFxArt.SamWhole, 176, mx, my, up, cut, true, 0, false, false, tint);
                else
                    for (int k = -1; k <= 1; k += 2)
                    {
                        // Apart across the line, and slipping along it, each its own way.
                        float off = k * apart, slip = k * apart * 0.8f;
                        Sam(o, Steel, SkillFxArt.SamMoon, k > 0 ? SkillFxArt.SamUpper : SkillFxArt.SamLower, 176, mx - Sin(cut) * off + Cos(cut) * slip, my + Cos(cut) * off + Sin(cut) * slip, 1, cut + k * 5 * U(t, Slides, Breaks), true, SamWorn(gone), true);
                    }
                if (SkillFxArt.SamPainted)
                {
                    int blade = t < Drawn - 0.03f || t > Opens - 0.03f ? SkillFxArt.SamRests : t < Drawn ? SkillFxArt.SamSweeps : t < Drawn + 0.08f ? SkillFxArt.SamDrawsBack : t < Opens - 0.09f ? SkillFxArt.SamLifts : SkillFxArt.SamSweeps;
                    SamSeated(o, t, blade, 256, -dx * 20, 10, 0.5f + 0.5f * up, SamWorn(gone * 1.2f), t > Drawn, hush > 0 ? SamDusk : SamPlate);
                }
                int pose = t < Drawn ? SkillFxArt.SamWaits : t < Opens - 0.07f ? SkillFxArt.SamDrawn : SkillFxArt.SamWaits;
                if (!SkillFxArt.SamPainted) SamStands(o, Dark, SkillFxArt.SamWarrior, pose, 120, -dx * 30, -18, up, SamWorn(gone * 1.2f), t > Opens - 0.07f, left, hush > 0 ? SamShadow : SamDusk);
            }

            // The draw.
            Blaze(o, Steel, t, Drawn, 0.34f);
            Quake(o, t, Drawn, 0.45f, 0.1f);
            SamCrescent(o, Dark, t, Drawn, 0.42f, 112, 0, Waist, face - 8, 2, true);
            SamCrescent(o, Steel, t, Drawn, 0.34f, 96, 0, Waist, face, 0);
            Surge(o, Steel, t, Drawn, 0.5f, 150, 0, 0, true, 0.9f);
            SamStroke(o, Steel, t, Drawn, Opens - Drawn, 0.06f, 384, mx, my, face);

            // The click.
            Blaze(o, Steel, t, Opens, 0.38f);
            Quake(o, t, Opens, 0.7f, 0.26f);
            SamClick(o, c, t, Opens, 128, 0.9f);
            Flare(o, Pink, t, Opens, 0.45f, 288, mx, my, seed, 0.9f, true);
            for (int k = 0; k < 2; k++) Surge(o, k == 0 ? Pink : Steel, t, Opens + 0.02f + 0.12f * k, 0.7f, 176 - 40 * k, mx, my, true, 1);
            SamOpens(o, Pink, t, Opens, 1.3f, 352, mx, my, face, true);
            Roller(o, FxRamp.Dust, 9, t, Opens, 0.8f, 36, 130, 64, seed, mx, my - 8, 0.55f);
            SamBurst(o, t, Opens, 0.9f, 320, mx, my, seed, 1);

            // The halves slide, cuts running on across them, one after another.
            Quake(o, t, Slides, 0.4f, 0.14f);
            Surge(o, Pink, t, Slides, 0.6f, 160, mx, my, true, 1);
            for (int k = 0; k < 6; k++)
            {
                float from = Slides + 0.09f * k, turn = face + (k % 2 == 0 ? 1 : -1) * (26 + 9 * k), at = (k - 2.5f) * 26;
                SamStroke(o, k % 2 == 0 ? Steel : Pink, t, from, 0.1f, 0.3f, 208 + 24 * k, mx + dx * at, my + dy * at, turn);
                Quake(o, t, from, 0.16f + 0.04f * k, 0.05f);
            }
            SamFalls(o, t, Slides, Breaks + 0.1f, 320, 90, mx * 0.6f, 10, 0.95f, 0.8f);

            // And it is all petals.
            Blaze(o, Pink, t, Breaks, 0.36f);
            Quake(o, t, Breaks, 0.8f, 0.34f);
            Flare(o, Pink, t, Breaks, 0.5f, 320, mx, my, seed + 1, 1, true);
            Flower(o, Pink, t, Breaks, 1.1f, 208, mx, my, face + 18, true, 0.9f);
            for (int k = 0; k < 3; k++) Surge(o, k == 1 ? Steel : Pink, t, Breaks + 0.1f * k, 0.85f, 190 - 34 * k, mx, my, true, 1);
            SamBurst(o, t, Breaks, 1.1f, 352, mx, my, seed + 1, 1);
            SamBurst(o, t, Breaks + 0.08f, 1.2f, 288, mx * 0.5f, my + 30, seed + 2, 1, true);
            Roller(o, Pink, 9, t, Breaks, 0.9f, 40, 140, 72, seed + 3, mx, my, 0.5f);
            SamFalls(o, t, Breaks + 0.2f, End, 352, 110, mx * 0.5f, 10, 1, 1.2f);
            Drift(o, Steel, SkillFxArt.Motes, t, Breaks + 0.2f, End, 288, 50, mx * 0.5f, 10, 0.8f, 0.9f, true);
        }

        // Senbonzakura, the calling: a bare tree comes up behind the raised blade, every petal of the night drawn to it, and
        // when the blade comes down it is in flower. From there it is the storm's.
        const float SenbonDown = 0.44f;

        static void SamuraiSenbonGrand(in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            if (In(t, 0, SenbonDown))
            {
                float u = U(t, 0, SenbonDown);
                for (int k = 0; k < 2; k++) SamWheel(o, Pink, (k == 0 ? 352 : 240) * (1 - 0.72f * u * u), 0, Waist + 20 * u, (k == 0 ? 200 : -140) * u * u, 0.35f + 0.65f * u, seed + k);
                Column(o, Pink, t, 0.04f, SenbonDown + 0.12f, 0, 0, 40, 120, 0.7f, true);
            }
            Blaze(o, Pink, t, SenbonDown, 0.36f);
            Quake(o, t, SenbonDown, 0.6f, 0.22f);
            Flare(o, Pink, t, SenbonDown, 0.4f, 288, 0, 20, seed, 1, true);
            for (int k = 0; k < 2; k++) Surge(o, k == 0 ? Pink : Steel, t, SenbonDown + 0.02f + 0.12f * k, 0.7f, 184 - 44 * k, 0, 0, true, 1);
            Flower(o, Pink, t, SenbonDown, 0.6f, 208, 0, 0, 90, true, 0.85f);
            SamBurst(o, t, SenbonDown, 0.9f, 320, 0, 20, seed, 1);
            Roller(o, FxRamp.Dust, 9, t, SenbonDown, 0.8f, 40, 140, 64, seed, 0, -4, 0.5f);
        }

        // The storm: the tree over all of it, wheels of petals that widen blow by blow; they stop, and draw in; and the tree itself
        // comes off its branches at once.
        static void SamuraiStormGrand(in FxContext c, float t, List<FxStamp> o)
        {
            const float Beat = 0.25f, Hush = 2.84f, Last = 3, End = 4.4f;
            int seed = c.Seed, beat = (int)(t / Beat);
            float grown = U(t, SenbonDown, 2.6f), up = Out(U(t, 0, SenbonDown)), shut = U(t, Hush, Last), gone = U(t, Last, Last + 0.5f);
            Night(o, Dark, t, 0, 0.12f, 3.65f, 0.7f, 0.7f + 0.06f * shut);
            Tide(o, Pink, t, SenbonDown, 0.5f, 0.6f);
            Tide(o, Pink, t, 1.25f, 0.4f, 0.4f);
            Tide(o, Pink, t, 2, 0.4f, 0.5f);
            Tide(o, Pink, t, Last, 0.95f, 0.75f);
            if (gone < 1)
            {
                Aura(o, t < SenbonDown ? Dark : Pink, 288, 0, 40, (t < SenbonDown ? 0.9f * up : 0.5f + 0.2f * grown) * (1 - gone) * (1 - 0.5f * shut), true);
                Sam(o, Steel, SkillFxArt.SamMoon, SkillFxArt.SamWhole, 144, 34, 30, 0.9f * up, 0, true, SamWorn(gone), t > SenbonDown, false, SamDusk);
            }
            if (In(t, SenbonDown, Last))
            {
                float storm = U(t, SenbonDown, SenbonDown + 0.2f), draw = 1 - 0.6f * shut * shut;
                // Two wheels, one on the floor and one before everything, each blow giving them a shove. The middle stays clear: the tree is there.
                float shove = 1 - Frac(t / Beat);
                SamWheel(o, Pink, (304 + 48 * grown) * draw, 0, 2, -t * 95 * (1 - shut * 0.5f), storm, seed, true);
                SamWheel(o, FxRamp.Plain, (272 + 80 * grown) * draw, 0, 6, -t * 210, storm * (0.6f + 0.4f * shove), seed + 2);
            }
            if (gone < 1)
            {
                // The tree over what wheels on the floor, before the moon.
                SamStands(o, Pink, SkillFxArt.SamTree, t < SenbonDown - 0.03f ? 0 : t < SenbonDown + 0.07f ? 1 : 2, 168, 0, -30 - 24 * (1 - up), up, SamWorn(gone), false, (seed & 1) == 1, shut > 0 ? SamDusk : 0);
            }
            // The blows: a crescent each, from a new side, wider and wider, and every third one shakes the floor.
            for (int n = Math.Max(2, beat - 1); n <= beat && n < 12; n++)
            {
                float from = n * Beat, turn = seed * 40 + n * 137.5f, wide = 64 + 4 * n;
                SamCrescent(o, n % 3 == 1 ? Pink : Steel, t, from, 0.32f, wide, 0, 4, turn, 1, false, 0.9f, 60);
                Surge(o, n % 2 == 0 ? Pink : Steel, t, from, 0.45f, 80 + 8 * n, 0, 0, true, 0.7f);
                Quake(o, t, from, n % 3 == 2 ? 0.35f : 0.15f, 0.06f);
                if (n % 3 == 2) Blaze(o, Pink, t, from, 0.16f + 0.01f * n);
            }

            Blaze(o, Steel, t, Last, 0.38f);
            Quake(o, t, Last, 0.8f, 0.36f);
            Flare(o, Pink, t, Last, 0.5f, 320, 0, 10, seed, 1, true);
            Flower(o, Pink, t, Last, 1.1f, 224, 0, 0, 90, true, 0.95f);
            for (int k = 0; k < 3; k++)
            {
                Surge(o, k == 1 ? Steel : Pink, t, Last + 0.1f * k, 0.85f, 190 - 34 * k, 0, 0, true, 1);
                SamCrescent(o, k == 1 ? Pink : Steel, t, Last + 0.02f * k, 0.5f, 88, 0, 4, seed * 40 + 120 * k, 1, false, 1, 80);
            }
            Roller(o, Pink, 9, t, Last, 0.9f, 40, 140, 72, seed, 0, 0, 0.5f);
            SamBurst(o, t, Last, 1, 352, 0, 10, seed + 1, 1);
            SamBurst(o, t, Last + 0.07f, 1.1f, 256, 0, 50, seed + 2, 1, true);
            SamFalls(o, t, Last + 0.2f, End, 352, 110, 0, 14, 1, 1.2f);
            Drift(o, Steel, SkillFxArt.Motes, t, Last + 0.2f, End, 288, 50, 0, 10, 0.8f, 0.9f, true);
        }

        // What flies: the bird itself large, with its light.
        static void SamuraiGrandShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "flying_swallow") return;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, wing = t * 9 % 6;
            Aura(o, Dark, 96, 0, -6, 0.8f, true);
            for (int k = 2; k >= 0; k--)
                Sam(o, k == 0 ? Steel : Dark, SkillFxArt.SamSwallow, wing < 1 ? 1 : wing < 2 ? 2 : wing < 3 ? 1 : 0, 64, -dx * (4 + 13 * k), -dy * (4 + 13 * k), k == 0 ? 1 : 0.5f - 0.15f * k, face, k > 0, k == 0 ? 0 : k, false, false, k == 0 ? 0 : SamDusk);
            SamWheel(o, Pink, 56, -dx * 30, -dy * 30, t * 300, 0.7f, c.Seed, true);
        }

        // On whoever was cut: it shows at once, and again when the guard clicks.
        static void SamuraiGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            switch (skill)
            {
                case "iaido":
                    SamStroke(o, Steel, t, 0, 0.03f, 0.18f, 64, 0, Body, face);
                    break;
                case "waning_moon":
                    for (int k = 0; k < 3; k++) SamStroke(o, k == 1 ? Dark : Steel, t, 0.11f * k, 0.03f, 0.18f, 56 + 12 * k, 0, Body, face + 70 + k * 40);
                    break;
                case "retreat_slash":
                    SamStroke(o, Steel, t, 0, 0.04f, 0.22f, 80, 0, Body, face + 70);
                    break;
                case "foresight":
                    Tide(o, Steel, t, 0, 0.3f, 0.3f);
                    Quake(o, t, 0, 0.2f);
                    Flare(o, Steel, t, 0, 0.3f, 160, 0, Body, seed, 0.9f, true);
                    // One line, never two crossed: the cross belongs to the rogue.
                    SamStroke(o, Steel, t, 0, 0.1f, 0.3f, 256, 0, Body, 62);
                    SamOpens(o, Pink, t, 0.1f, 0.45f, 192, 0, Body, 62, true);
                    Surge(o, Pink, t, 0.03f, 0.5f, 88, 0, 0, true, 0.9f);
                    SamBurst(o, t, 0.06f, 0.55f, 144, 0, Body, seed, 1);
                    break;
                case "gale_slash":
                    SamStroke(o, Steel, t, 0, 0.03f, 0.14f, 72, 0, Body, face);
                    SamStroke(o, Pink, t, 0.56f, 0.04f, 0.24f, 88, 0, Body, face + 48);
                    break;
                case "blossom_cut":
                    SamStroke(o, Steel, t, 0, 0.03f, 0.2f, 72, 0, Body, face + 70);
                    break;
                case "flying_swallow":
                    for (int k = 0; k < 2; k++) SamStroke(o, k == 0 ? Steel : Dark, t, 0.03f * k, 0.05f, 0.26f, 104, k * 9 * dy + k * 4, k * -9 * dx, face + 56);
                    Surge(o, Steel, t, 0, 0.36f, 48, 0, -6, true, 0.8f);
                    SamBurst(o, t, 0.02f, 0.45f, 96, 0, 0, seed, 0.9f);
                    break;
                case "triple_draw":
                    SamStroke(o, Pink, t, 0.72f, 0.05f, 0.3f, 112, 0, Body, face + 70);
                    SamBurst(o, t, 0.72f, 0.45f, 88, 0, Body, seed, 0.9f);
                    break;
                case "issen":
                    SamStroke(o, Steel, t, 0.08f, 0.04f, 0.14f, 96, 0, Body, face);
                    SamOpens(o, Pink, t, 0.55f, 0.7f, 144, 0, Body, face + 70, true);
                    SamStroke(o, Steel, t, 0.55f, 0.06f, 0.3f, 176, 0, Body, face + 70);
                    SamBurst(o, t, 0.57f, 0.7f, 128, 0, Body, seed, 0.9f);
                    break;
            }
        }
    }
}
