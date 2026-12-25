using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The samurai's reworked effects (Docs/PlayerMotion.md 4): a hush, one white line, and only with the click of the
    // guard does what was cut come open, in cherry blossom. White steel and night blue for the blade and the hush, pink
    // for what comes after; never a filled ball of light. The times are the motions' (HeroArt.Skills.Samurai.cs).
    static partial class SkillFx
    {
        static partial void SamuraiNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = SamuraiCast(skill, c, t, o); break;
                case FxProgram.Hit: life = SamuraiHit(skill, c, t, o); break;
                case FxProgram.Shot: life = SamuraiShot(skill, c, t, o); break;
                case FxProgram.Loop: life = SamuraiLoop(skill, c, t, o); break;
            }
        }

        const FxRamp Dark = FxRamp.Night;
        // The height a crouched samurai's blade leaves the hip at, above the origin.
        const float Waist = 4;

        // The line of a draw: white and whole in one frame, a hair's breadth after a moment, then pink and breaking up.
        static void OneLine(List<FxStamp> o, float t, float from, float hush, float fade, float length, int thick, float x, float y, float angle)
        {
            if (!In(t, from, from + hush + fade)) return;
            float cx = x + Cos(angle) * length / 2, cy = y + Sin(angle) * length / 2;
            int size = CutLength(length);
            if (t < from + 0.05f)
            {
                Put(o, FxShape.Cut, Pink, size, Math.Min(3, thick + 1), cx, cy, 0.9f, angle);
                Put(o, FxShape.Cut, Steel, size, thick, cx, cy, 1, angle);
                return;
            }
            if (t < from + hush)
            {
                Put(o, FxShape.Cut, Steel, size, 1, cx, cy, 1, angle);
                return;
            }
            float u = (t - from - hush) / fade;
            Put(o, FxShape.Cut, Pink, size, (u < 0.5f ? Math.Min(3, thick + 1) : 1) + (u < 0.3f ? 0 : u < 0.65f ? 4 : 8), cx, cy, 1 - 0.6f * u, angle);
            if (u < 0.3f) Put(o, FxShape.Cut, Steel, size, 1, cx, cy, 1, angle);
        }

        // The click of the guard: a star at the hip, a hair of light along the scabbard, a thin ring on the floor.
        static void Click(List<FxStamp> o, in FxContext c, float t, float at, float x, float y, int size = 9)
        {
            if (In(t, at, at + 0.16f)) Put(o, FxShape.Glint, Steel, t < at + 0.06f ? size : size - 4, 2, c.AwayX + x, c.AwayY + y, 1 - U(t, at + 0.08f, at + 0.16f));
            if (In(t, at, at + 0.24f)) Put(o, FxShape.Edge, Steel, SkillFxArt.Even(10 + 26 * Out(U(t, at, at + 0.24f))), 1, c.AwayX, c.AwayY, 0.7f * (1 - U(t, at, at + 0.24f)), 0, true);
        }

        static float SamuraiCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            // Where a drawn line leaves the body, and the scabbard's mouth at the left hip.
            float hx = dx * 6, hy = Waist + dy * 6, sx = -dy * 5 + dx * 2, sy = Waist - 1 + dx * 3 + dy * 2;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: one line, no more. The rest is the putting away.
                case "iaido":
                {
                    const float click = 0.56f;
                    if (In(t, 0, 0.05f)) Put(o, FxShape.Glint, Steel, 7, 1, sx, sy);
                    Sweep(o, Steel, t, 0.02f, 0.2f, 20, 150, 0, Waist, face - 10, true, 0.9f);
                    OneLine(o, t, 0.03f, 0.14f, 0.26f, R - 6, 2, hx, hy, face);
                    if (In(t, 0.05f, 0.17f)) Put(o, FxShape.Glint, Steel, t < 0.1f ? 9 : 5, 2, dx * R, Waist + dy * R, 1 - U(t, 0.1f, 0.17f));
                    PetalsAlong(o, 6, t, 0.17f, 0.45f, hx, hy, dx, dy, R - 6, seed);
                    Click(o, c, t, click, sx, sy, 7);
                    if (In(t, 0.02f, 0.2f)) FxLayers.Light(o, Steel, R * 0.6f, 0.6f * (1 - U(t, 0.05f, 0.2f)), dx * R * 0.5f, Waist + dy * R * 0.5f, 2);
                    return 0.78f;
                }
                // 3: the light runs down the standing blade and follows it home; petals settle at the feet, one for a sheathing.
                case "sheathe":
                {
                    const float home = 0.34f, click = 0.65f;
                    // The tip catches the light first, swelling, and then it runs.
                    if (In(t, 0.02f, 0.08f)) Put(o, FxShape.Glint, Steel, t < 0.05f ? 5 : 9, 0, 0, Waist + 22, 1);
                    if (In(t, 0.08f, home))
                    {
                        float u = U(t, 0.08f, home);
                        Put(o, FxShape.Streak, Steel, 14, 2, 0, Waist + 20 - 16 * u, 1, -90);
                        Put(o, FxShape.Glint, Steel, 7, 0, 0, Waist + 22 - 14 * u, 0.9f);
                    }
                    if (In(t, 0.3f, click))
                    {
                        // The air drawn in after the blade.
                        float u = U(t, 0.3f, click);
                        for (int i = 0; i < 7; i++)
                        {
                            float turn = i * 51.4f + 60 * u, far = 28 * (1 - u) * (0.75f + 0.25f * Rnd(seed, i, 354)) + 5;
                            Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 8) + i) & 3, sx + Cos(turn) * far, sy + Sin(turn) * far * 0.8f, 0.3f + 0.7f * u, i * 45);
                        }
                    }
                    Click(o, c, t, click, sx, sy, 13);
                    FxLayers.Shock(o, Steel, t, click, 16, 0, 0, 0.3f, true);
                    Flower(o, Pink, t, click, 0.5f, 28, 0, -1, -90, true, 0.9f);
                    if (In(t, click, click + 0.25f)) FxLayers.Light(o, Pink, 26, 0.6f * (1 - U(t, click, click + 0.25f)), sx, sy);
                    return 1.16f;
                }
                // 5: three moons, each lower in the sky than the last, and the thin one left hanging.
                case "waning_moon":
                {
                    Sweep(o, Steel, t, 0.02f, 0.22f, R * 0.78f, 130, 0, Waist, face + 6, true);
                    Sweep(o, Dark, t, 0.12f, 0.24f, R * 0.9f, 130, 0, Waist, face - 6);
                    if (In(t, 0.26f, 0.92f))
                    {
                        // The last cut is the moon itself: whole as the blade falls, waning to a hair as it is put away.
                        float u = U(t, 0.26f, 0.92f);
                        int size = 4 * (int)Math.Round(R * 0.31f);
                        float at = R * 0.62f + 5 * Out(u);
                        int phase = u < 0.1f ? 0 : 1 + Math.Min(4, (int)((u - 0.1f) / 0.18f));
                        Put(o, FxShape.Luna, Dark, size, phase, dx * at, Waist + dy * at, u < 0.75f ? 0.95f : 0.95f * (1 - (u - 0.75f) / 0.25f), face + 180, true);
                        if (u < 0.5f) Put(o, FxShape.Luna, Dark, size + 12, 8, dx * at, Waist + dy * at, 0.5f * (1 - u * 2));
                    }
                    Sweep(o, Steel, t, 0.25f, 0.28f, R, 120, 0, Waist, face, true);
                    if (In(t, 0.27f, 0.37f)) Put(o, FxShape.Glint, Steel, 9, 2, dx * R * 0.95f, Waist + dy * R * 0.95f, 1 - U(t, 0.31f, 0.37f));
                    PetalsOut(o, 7, t, 0.28f, 0.5f, R * 0.4f, R * 1.2f, seed, 0, Waist, 120, face);
                    if (In(t, 0, 0.55f)) FxLayers.Light(o, Dark, R, 0.6f * (1 - U(t, 0.3f, 0.55f)), dx * R * 0.5f, Waist + dy * R * 0.5f, 2);
                    return 0.94f;
                }
                // 8: the cut is left standing where they were; they are what leaves.
                case "retreat_slash":
                {
                    float L = c.Length, ox = dx * L, oy = dy * L;
                    Sweep(o, Pink, t, 0.02f, 0.36f, R * 0.82f, 120, ox, oy + Waist, face - 4, false, 0.85f);
                    Sweep(o, Steel, t, 0, 0.3f, R, 130, ox, oy + Waist, face);
                    for (int k = 0; k < 4; k++)
                    {
                        float at = L * (1 - (k + 0.2f) / 4f), from = k * 0.035f;
                        if (In(t, from, from + 0.24f)) Put(o, FxShape.Ghost, k % 2 == 0 ? Pink : Dark, 1, 0, dx * at, dy * at + 3, 0.5f * (1 - U(t, from + 0.04f, from + 0.24f)));
                    }
                    for (int i = 0; i < 6 && t < 0.26f; i++)
                    {
                        float far = L * (0.1f + 0.16f * i), side = (Rnd(seed, i, 333) - 0.5f) * 14;
                        Put(o, FxShape.Streak, (i & 1) == 0 ? Pink : Steel, 14, 1, dx * far - dy * side, Waist + dy * far + dx * side, 1 - U(t, 0.06f, 0.26f), face);
                    }
                    // Landed: the skid's dust, pushed on behind.
                    Puffs(o, FxRamp.Dust, 4, t, 0.18f, 0.6f, 3, 11, seed, 6, 0.6f, 0, 0, 3);
                    PetalsOut(o, 8, t, 0.06f, 0.6f, R * 0.35f, R * 1.1f, seed, ox, oy + Waist, 140, face);
                    Click(o, c, t, 0.66f, sx, sy, 7);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, Pink, R, 0.6f * (1 - U(t, 0.1f, 0.3f)), ox + dx * R * 0.5f, oy + Waist);
                    return 0.86f;
                }
                // 11: everything else goes quiet: the floor dims, a line of light at the height of the eyes, the edge turned up.
                case "foresight":
                {
                    Darken(o, Dark, t, 0, 0.08f, 0.36f, 0.24f, 36, 0.5f);
                    if (In(t, 0, 0.36f))
                    {
                        float u = Out(U(t, 0, 0.2f));
                        Put(o, FxShape.Luna, Steel, SkillFxArt.Even(56 - 26 * u), 8, 0, Waist + 2, 0.35f + 0.65f * u - U(t, 0.24f, 0.36f));
                    }
                    if (In(t, 0.1f, 0.44f))
                    {
                        float u = U(t, 0.1f, 0.44f);
                        Put(o, FxShape.Cut, Steel, CutLength(12 + 40 * Out(u)), 1 + (u > 0.6f ? 8 : 0), 0, Waist + 5, 1 - 0.6f * u, 0);
                    }
                    if (In(t, 0.12f, 0.34f)) Put(o, FxShape.Glint, Steel, t < 0.2f ? 11 : 7, 2, dx * 9 + 3, Waist + 5 + dy * 4, 1 - U(t, 0.24f, 0.34f));
                    return 0.6f;
                }
                // 15: a line through everything on the way; past it all, the click, and the line comes open in crossing cuts.
                case "gale_slash":
                {
                    const float click = 0.56f;
                    float L = c.Length, bx = -dx, by = -dy;
                    OneLine(o, t, 0, click, 0.3f, L + 14, 3, bx * (L + 4), Waist + by * (L + 4), face);
                    for (int k = 0; k < 4; k++)
                    {
                        float at = L * (0.88f - 0.22f * k), from = k * 0.03f;
                        if (In(t, 0, from + 0.2f)) Put(o, FxShape.Ghost, FxRamp.Wind, 1, 0, bx * at, by * at, 0.42f * (1 - U(t, from, from + 0.2f)));
                    }
                    // The wind of it: arcs curling off both sides of the way.
                    for (int k = 0; k < 4; k++)
                    {
                        float at = L * (0.9f - 0.25f * k), side = k % 2 == 0 ? 1 : -1;
                        Sweep(o, FxRamp.Wind, t, 0.02f + 0.03f * k, 0.3f, 16 + 2 * k, 170, bx * at - dy * side * 6, Waist + by * at + dx * side * 6, face + side * 30, side > 0, 0.75f);
                    }
                    for (int i = 0; i < 6 && t < 0.3f; i++)
                    {
                        float at = L * Frac(0.17f * i + 0.1f) - 26 * t, side = (Rnd(seed, i, 336) - 0.5f) * 26;
                        Put(o, FxShape.Streak, Steel, 18, 1, bx * at - dy * side, Waist + by * at + dx * side, 0.8f * (1 - U(t, 0.12f, 0.3f)), face);
                    }
                    Click(o, c, t, click, sx, sy);
                    for (int k = 0; k < 6; k++)
                    {
                        float from = click + 0.022f * k, at = L * (0.94f - 0.17f * k), turn = face + (k % 2 == 0 ? 55 : -55) + 20 * (Rnd(seed, k, 337) - 0.5f);
                        Slash(o, k % 2 == 0 ? Pink : Steel, t, from, 0.24f, 34, 2, bx * at, Waist + by * at, turn);
                    }
                    PetalsAlong(o, 16, t, click, 0.6f, bx * L, Waist + by * L, dx, dy, L, seed);
                    if (In(t, 0, 0.24f)) FxLayers.Light(o, FxRamp.Wind, L * 0.5f, 0.6f * (1 - U(t, 0.06f, 0.24f)), bx * L * 0.5f, Waist + by * L * 0.5f, 2);
                    if (In(t, click, click + 0.3f)) FxLayers.Light(o, Pink, L * 0.55f, 0.7f * (1 - U(t, click + 0.05f, click + 0.3f)), bx * L * 0.5f, Waist + by * L * 0.5f);
                    return 1.2f;
                }
                // 19: the turn is the flower: five arcs of it round the body, one flower as wide as the reach, and the petals fall.
                case "blossom_cut":
                {
                    for (int k = 0; k < 5; k++)
                        Sweep(o, k % 2 == 0 ? Pink : Steel, t, 0.02f + k * 0.045f, 0.32f, R * 0.52f, 160, Cos(face + k * 72) * R * 0.44f, Waist - 2 + Sin(face + k * 72) * R * 0.44f, face + k * 72 + 40, false, 0.95f);
                    Sweep(o, Steel, t, 0.02f, 0.4f, R, 230, 0, Waist - 2, face + 660 * U(t, 0.02f, 0.4f), false);
                    Flower(o, Pink, t, 0.14f, 0.92f, R * 2, 0, 2, face, true, 0.85f);
                    Ring(o, Pink, t, 0.2f, R * 1.1f, 2, 0.16f, 0.36f, 0, 0, true);
                    if (In(t, 0.16f, 1))
                    {
                        // Petals carried round with the turn, then let go.
                        for (int i = 0; i < 20; i++)
                        {
                            float u = (t - 0.14f - 0.008f * i) / 0.84f;
                            if (u < 0 || u >= 1) continue;
                            float turn = face + i * 137.5f + 170 * Out(u), far = R * (0.3f + 0.85f * Out(u) * (0.7f + 0.3f * Rnd(seed, i, 338)));
                            Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 9) + i) & 3, Cos(turn) * far, Waist + Sin(turn) * far * 0.85f + 8 * (float)Math.Sin(u * Math.PI) - 12 * u * u,
                                u < 0.65f ? 1 : 1 - (u - 0.65f) / 0.35f, (i * 3 + (int)(t * 6)) % 8 * 45);
                        }
                    }
                    Click(o, c, t, 0.72f, sx, sy);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Pink, R * 1.2f, 0.8f * (1 - U(t, 0.2f, 0.5f)), 0, Waist);
                    return 1.1f;
                }
                // 23: the floor is a pool at night. One drop, the rings of it, and the moon lying whole in the water.
                case "still_water":
                {
                    const float lands = 0.16f;
                    Darken(o, Dark, t, 0, 0.16f, 0.74f, 0.36f, 46, 0.72f);
                    if (In(t, 0, lands)) Put(o, FxShape.Streak, FxRamp.Mist, 10, 1, 0, 44 * (1 - t / lands * t / lands) + 4, 1, -90);
                    for (int k = 0; k < 4; k++)
                    {
                        float from = lands + k * 0.12f;
                        if (!In(t, from, from + 0.5f)) continue;
                        float u = U(t, from, from + 0.5f);
                        Put(o, FxShape.Edge, k % 2 == 1 ? Dark : FxRamp.Mist, SkillFxArt.Even(10 + 76 * Out(u)), u < 0.3f ? 2 : 1, 0, 0, 1 - u * u, 0, true);
                    }
                    if (In(t, 0.24f, 1.1f))
                    {
                        // Broken by the rings at first, then still.
                        float u = U(t, 0.24f, 1.1f), shake = u < 0.5f ? (1 - u * 2) * 3 : 0;
                        Put(o, FxShape.Luna, Dark, 36, 0, shake * (float)Math.Sin(t * 40), -2, (u < 0.25f ? u * 4 : u > 0.75f ? (1 - u) * 4 : 1) * 0.85f, 0, true);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float u = U(t, 0.3f + 0.1f * k, 1.1f);
                        if (u > 0 && u < 1) Put(o, FxShape.Petal, Pink, 5, u < 0.5f ? ((int)(t * 7) + k) & 3 : 0, (k - 1) * 15 + 3 * (float)Math.Sin(u * 5 + k), 30 * (1 - Out(u)) - 4 - (k & 1) * 6, 1 - U(t, 0.95f, 1.1f));
                    }
                    if (In(t, lands, 0.9f)) FxLayers.Light(o, Dark, 40, 0.55f * (1 - U(t, 0.5f, 0.9f)), 0, 2, 2);
                    return 1.12f;
                }
                // 28: down, and up again before it has ended: the two lines are the swallow's wings and it flies out of them.
                case "flying_swallow":
                {
                    Sweep(o, Dark, t, 0, 0.26f, 26, 140, dx * 2, Waist + dy * 2, face + 20, true);
                    Sweep(o, Steel, t, 0.05f, 0.34f, 34, 160, dx * 3, Waist + dy * 3, face - 12);
                    if (In(t, 0.06f, 0.2f)) Put(o, FxShape.Glint, Steel, t < 0.12f ? 11 : 7, 2, dx * 26, Waist + dy * 26, 1 - U(t, 0.12f, 0.2f));
                    for (int side = -1; side <= 1; side += 2)
                        for (int k = 0; k < 3; k++)
                        {
                            float u = U(t, 0.05f + 0.02f * k, 0.32f + 0.02f * k), turn = face + side * (24 + 16 * k);
                            if (u > 0 && u < 1) Put(o, FxShape.Streak, k == 1 ? Pink : Dark, 14, 1, Cos(turn) * (14 + 30 * Out(u)), Waist + Sin(turn) * (14 + 30 * Out(u)), 1 - u, turn);
                        }
                    PetalsOut(o, 8, t, 0.06f, 0.55f, 10, 44, seed, 0, Waist, 120, face);
                    Click(o, c, t, 0.6f, sx, sy, 7);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, Dark, 36, 0.6f * (1 - U(t, 0.1f, 0.3f)), dx * 16, Waist + dy * 16, 2);
                    return 0.86f;
                }
                // 32: three lines in three beats, left hanging in the air; one click opens all of them.
                case "triple_draw":
                {
                    const float click = 0.7f;
                    Darken(o, Dark, t, 0, 0.08f, click, 0.16f, R * 0.5f, 0.45f, dx * R * 0.5f, dy * R * 0.5f);
                    for (int k = 0; k < 3; k++)
                    {
                        float from = 0.02f + k * 0.09f, turn = face + (k == 0 ? -8 : k == 1 ? 8 : 0);
                        OneLine(o, t, from, click - from + 0.02f * k, 0.3f, R - 6 + 6 * (k == 2 ? 1 : 0), k == 2 ? 3 : 2, hx, hy, turn);
                        Sweep(o, k == 1 ? Dark : Steel, t, from, 0.18f, 20 + 5 * k, 150, 0, Waist, face, k % 2 == 0, 0.9f);
                        if (In(t, from + 0.02f, from + 0.12f)) Put(o, FxShape.Glint, Steel, 5 + 4 * k, 2, hx + Cos(turn) * (R - 6), hy + Sin(turn) * (R - 6), 1 - U(t, from + 0.06f, from + 0.12f));
                    }
                    Click(o, c, t, click, sx, sy, 11);
                    for (int k = 0; k < 4; k++)
                    {
                        float at = R * (0.26f + 0.22f * k), from = click + 0.03f * k;
                        Flower(o, Pink, t, from, 0.5f, 22 + 4 * k, hx + dx * at, hy + dy * at - 2, seed * 31 + k * 50, true);
                        Slash(o, Steel, t, from, 0.2f, 34 + 6 * k, 2, hx + dx * at, hy + dy * at, face + (k % 2 == 0 ? 62 : -62));
                    }
                    PetalsAlong(o, 18, t, click + 0.02f, 0.7f, hx, hy, dx, dy, R, seed);
                    FxLayers.Embers(o, Pink, 8, t, click, R * 0.4f, seed, dx * R * 0.6f, Waist + dy * R * 0.6f);
                    if (In(t, 0, 0.36f)) FxLayers.Light(o, Steel, R * 0.6f, (0.5f + 0.3f * (1 - Frac(t / 0.09f))) * (1 - U(t, 0.26f, 0.36f)), dx * R * 0.5f, Waist + dy * R * 0.5f, 2);
                    if (In(t, click, click + 0.36f)) FxLayers.Light(o, Pink, R * 0.7f, 0.9f * (1 - U(t, click + 0.08f, click + 0.36f)), dx * R * 0.55f, Waist + dy * R * 0.55f);
                    return 1.42f;
                }
                // 37: the world let go of. All of it dims, the sounds draw in and stop; then the eyes open with the moon up behind them.
                case "no_mind":
                {
                    const float wakes = 0.42f;
                    Darken(o, Dark, t, 0, 0.2f, 0.95f, 0.4f, 74, 0.8f);
                    for (int k = 0; k < 3; k++)
                    {
                        float from = k * 0.08f;
                        if (!In(t, from, from + 0.3f)) continue;
                        float u = U(t, from, from + 0.3f);
                        Put(o, FxShape.Edge, k == 1 ? Pink : Steel, SkillFxArt.Even(110 - 96 * u * u), 1, 0, Waist, 0.25f + 0.6f * u);
                    }
                    if (In(t, wakes - 0.14f, 1.35f))
                    {
                        float u = U(t, wakes - 0.14f, wakes + 0.1f), gone = U(t, 1, 1.35f);
                        Put(o, FxShape.Luna, Steel, 52, 0, 0, 2 + 12 * Out(u), 0.75f * u * (1 - gone), 0, true);
                        Put(o, FxShape.Luna, Steel, SkillFxArt.Even(56 + 30 * Out(U(t, wakes, 0.9f))), 8, 0, 14, 0.8f * u * (1 - U(t, wakes, 0.9f)), 0, true);
                    }
                    if (In(t, wakes, wakes + 0.3f))
                    {
                        // The eyes: one line across, cut through by one down.
                        float u = U(t, wakes, wakes + 0.3f);
                        Put(o, FxShape.Cut, Steel, CutLength(20 + 60 * Out(u)), (u < 0.4f ? 2 : 1) + (u > 0.65f ? 8 : 0), 0, Waist + 11, 1 - 0.7f * u, 0);
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        float from = wakes + 0.04f * i, u = U(t, from, from + 0.5f);
                        if (u <= 0 || u >= 1) continue;
                        float x = (Rnd(seed, i, 355) - 0.5f) * 52;
                        Put(o, i % 3 == 0 ? FxShape.Petal : FxShape.Streak, i % 3 == 0 ? Pink : Steel, i % 3 == 0 ? 5 : 12, i % 3 == 0 ? (int)(t * 8 + i) & 3 : 1, x, 2 + 46 * u, 0.9f * (1 - u), 90);
                    }
                    if (In(t, wakes, 1.1f)) FxLayers.Light(o, Steel, 46, 0.6f * (1 - U(t, wakes + 0.2f, 1.1f)), 0, Waist + 6, 2);
                    return 1.36f;
                }
                case "issen": return SamuraiIssenFx(c, t, o, hx, hy, sx, sy);
                case "senbonzakura": return SamuraiSenbonFx(c, t, o);
                default: return -1;
            }
        }

        // The one line. Night falls the whole way ahead; a single white line, and for a third of a second nothing at all.
        // The click: the line is a rent in the world, wide open, flowers bursting out of it end to end, cuts crossing it,
        // and everything cut comes down as petals long after.
        static float SamuraiIssenFx(in FxContext c, float t, List<FxStamp> o, float hx, float hy, float sx, float sy)
        {
            const float drawn = 0.08f, opens = 0.55f, life = 2.1f;
            float reach = Math.Max(c.Length, c.Radius) - 6, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            // Night, in four rounds along the way and one about the samurai.
            for (int k = 0; k < 4; k++)
                Darken(o, Dark, t, 0, 0.07f, 1, 0.5f, 62, 0.62f, dx * reach * (0.02f + 0.32f * k), dy * reach * (0.02f + 0.32f * k));
            if (In(t, 0, drawn)) Put(o, FxShape.Glint, Steel, 11, 2, sx, sy);
            if (In(t, drawn, drawn + 0.07f))
            {
                // The flash of it: the whole line as broad as it will go, with its light.
                Put(o, FxShape.Cut, Dark, CutLength(reach + 30), 3, hx + dx * reach / 2, hy + dy * reach / 2 - 2, 1, face);
                Put(o, FxShape.Cut, Dark, CutLength(reach + 30), 3, hx + dx * reach / 2, hy + dy * reach / 2 + 2, 1, face);
                Put(o, FxShape.Cut, Steel, CutLength(reach + 40), 3, hx + dx * reach / 2, hy + dy * reach / 2, 1, face);
            }
            Sweep(o, Steel, t, drawn - 0.02f, 0.24f, 36, 170, 0, Waist, face - 6, true);
            Sweep(o, Dark, t, drawn, 0.3f, 46, 150, 0, Waist, face - 6, true);
            if (In(t, drawn + 0.07f, opens))
            {
                // Silence: a hair of white, a spark crawling the length of it.
                Put(o, FxShape.Cut, Steel, CutLength(reach + 20), 1, hx + dx * reach / 2, hy + dy * reach / 2, 1, face);
                float u = U(t, drawn + 0.07f, opens);
                Put(o, FxShape.Glint, Steel, 7, 1, hx + dx * reach * (1 - u), hy + dy * reach * (1 - u), 0.9f);
            }
            if (In(t, opens - 0.02f, opens + 0.2f)) Put(o, FxShape.Glint, Steel, t < opens + 0.08f ? 17 : 11, 2, c.AwayX + sx, c.AwayY + sy, 1 - U(t, opens + 0.1f, opens + 0.2f));
            Tear(o, Pink, t, opens, 0.85f, reach + 34, 11, hx + dx * reach / 2, hy + dy * reach / 2, face, seed);
            // The first blow of it: the line white hot for an instant.
            if (In(t, opens, opens + 0.06f)) Put(o, FxShape.Cut, Steel, CutLength(reach + 60), 3, hx + dx * reach / 2, hy + dy * reach / 2, 1, face);
            for (int k = 0; k < 11; k++)
            {
                // The flowers lie on the floor, under everyone and under a boss's marks, down both sides of the rent.
                float at = reach * (0.04f + 0.094f * k), from = opens + 0.02f + 0.02f * k, aside = (k % 2 == 0 ? 1 : -1) * (13 + 11 * Rnd(seed, k, 361));
                Flower(o, k % 4 == 3 ? FxRamp.Plain : Pink, t, from, 1 + 0.3f * Rnd(seed, k, 362), 30 + 12 * (k % 3) + 8 * Rnd(seed, k, 363), hx + dx * at - dy * aside, hy + dy * at + dx * aside - 3, k * 47, true);
                if (k < 9) Slash(o, k % 2 == 0 ? Steel : Pink, t, from - 0.01f, 0.3f, 56 + 40 * Rnd(seed, k, 364), k % 2 == 0 ? 2 : 3, hx + dx * at, hy + dy * at, face + (k % 2 == 0 ? 1 : -1) * (38 + 34 * Rnd(seed, k, 365)));
            }
            for (int k = 0; k < 4; k++)
            {
                // And a gust of petals off each stretch of it, to both sides.
                float at = reach * (0.14f + 0.24f * k), from = opens + 0.02f + 0.05f * k, u = U(t, from, from + 0.8f);
                if (u <= 0 || u >= 1) continue;
                for (int side = -1; side <= 1; side += 2)
                    Put(o, FxShape.Swarm, Pink, SkillFxArt.Step4(24 + 28 * Out(u)), k + side + 1, hx + dx * at, hy + dy * at + 6 * u, 1 - u * u, face + side * (90 - 24 * u));
            }
            for (int k = 0; k < 3; k++)
            {
                float at = reach * (0.18f + 0.32f * k);
                FxLayers.Shock(o, Pink, t, opens + 0.03f * k, 40, hx + dx * at, hy + dy * at - Waist, 0.4f, true);
                FxLayers.Embers(o, Pink, 5, t, opens + 0.03f * k, 30, seed + k, hx + dx * at, hy + dy * at);
            }
            // What was cut comes down.
            PetalsAlong(o, 22, t, opens + 0.03f, 1.1f, hx, hy, dx, dy, reach, seed);
            for (int i = 0; i < 26; i++)
            {
                float late = 0.3f * Rnd(seed, i, 366), u = (t - opens - 0.12f - late) / 1.1f;
                if (u < 0 || u >= 1) continue;
                float along = reach * (i + 0.5f) / 26, aside = (Rnd(seed, i, 367) - 0.5f) * 62;
                Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 8) + i) & 3, hx + dx * along - dy * aside + 5 * (float)Math.Sin(u * 7 + i), hy + dy * along + dx * aside + 34 * (1 - u) * Math.Min(1, u * 5) - 12 * u,
                    u < 0.7f ? 1 : 1 - (u - 0.7f) / 0.3f, (i * 3 + (int)(t * 5)) % 8 * 45);
            }
            if (In(t, drawn, drawn + 0.14f)) FxLayers.Light(o, Steel, reach * 0.6f, 1 - U(t, drawn + 0.04f, drawn + 0.14f), dx * reach / 2, Waist + dy * reach / 2, 3);
            if (In(t, opens, opens + 0.8f))
                for (int k = 0; k < 2; k++)
                    FxLayers.Light(o, Pink, reach * 0.42f, 1 - 0.9f * U(t, opens + 0.1f, opens + 0.8f), hx + dx * reach * (0.25f + 0.5f * k), hy + dy * reach * (0.25f + 0.5f * k));
            return life;
        }

        // A thousand blossoms, the calling: a pillar of light and petals up the raised blade, night over the whole reach,
        // and when the blade is turned down one flower as wide as all of it opens underfoot. The storm is the Hit's.
        static float SamuraiSenbonFx(in FxContext c, float t, List<FxStamp> o)
        {
            const float down = 0.44f, life = 1.7f;
            float R = c.Radius;
            int seed = c.Seed;
            Darken(o, Dark, t, 0, 0.2f, 1.2f, 0.5f, R * 1.25f, 0.62f);
            if (In(t, 0.04f, down))
            {
                float u = U(t, 0.04f, down);
                int tall = CutLength(40 + 90 * Out(u));
                Put(o, FxShape.Cut, Pink, tall, 3, 0, Waist + 14 + tall / 2f, 0.9f * (1 - 0.6f * U(u, 0.7f, 1)), 90);
                Put(o, FxShape.Cut, Steel, tall, u < 0.7f ? 2 : 1, 0, Waist + 14 + tall / 2f, 1, 90);
                Put(o, FxShape.Glint, Steel, u < 0.3f ? 15 : 11, 2, 0, Waist + 30, 1);
                Put(o, FxShape.Luna, Pink, SkillFxArt.Even(26 + 40 * Out(u)), 8, 0, Waist + 30, 1 - u);
            }
            for (int i = 0; i < 26; i++)
            {
                // Petals wound up round the pillar and thrown out over everything.
                float u = (t - 0.012f * i) / 1.1f;
                if (u < 0 || u >= 1) continue;
                float up = Math.Min(1, u * 2.6f), over = U(u, 0.36f, 1), turn = i * 137.5f + 640 * u, far = 9 + 5 * (float)Math.Sin(up * 3) + (R * 1.05f - 12) * Out(over) * (0.6f + 0.4f * Rnd(seed, i, 371));
                Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 10) + i) & 3, Cos(turn) * far, Waist + 66 * up * (1 - over) + Sin(turn) * far * 0.6f, u < 0.8f ? 1 : 1 - (u - 0.8f) / 0.2f, (i * 3 + (int)(t * 6)) % 8 * 45);
            }
            Flower(o, Pink, t, down, 1.2f, R * 1.9f, 0, 2, 90, true, 0.9f);
            Flower(o, FxRamp.Plain, t, down + 0.05f, 0.7f, R * 0.9f, 0, 2, 126, true, 0.8f);
            FxLayers.Shock(o, Pink, t, down, R * 0.95f, 0, 0, 0.45f, true);
            Ring(o, Steel, t, down, R, 2, 0.16f, 0.4f, 0, 0, true);
            for (int k = 0; k < 6; k++)
                Sweep(o, k % 2 == 0 ? Pink : Steel, t, down + 0.02f * k, 0.36f, R * (0.42f + 0.09f * k), 110, 0, 4, k * 60 + 200 * U(t, down, down + 0.36f), false, 0.9f);
            if (In(t, 0.02f, down)) FxLayers.Light(o, Pink, 46, 0.9f, 0, Waist + 20, 3);
            if (In(t, down, life)) FxLayers.Light(o, Pink, R * 1.2f, 1 - 0.8f * U(t, down + 0.1f, life), 0, 4, 2);
            return life;
        }

        static float SamuraiHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg;
            int seed = c.Seed;
            float lean = face + 70 + 40 * (Rnd(seed, 0, 381) - 0.5f);
            switch (skill)
            {
                case "iaido":
                    Slash(o, Steel, t, 0, 0.16f, 22, 2, 0, Body, face);
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Steel, 9, 1, 0, Body, 1 - U(t, 0.05f, 0.1f));
                    PetalsOut(o, 5, t, 0.03f, 0.42f, 2, 18, seed, 0, Body, 100, face);
                    return 0.46f;
                case "waning_moon":
                    for (int k = 0; k < 3; k++) Slash(o, k == 1 ? Dark : Steel, t, k * 0.11f, 0.18f, 20 + 4 * k, 2, 0, Body, lean + (k == 1 ? -70 : k * 14));
                    PetalsOut(o, 4, t, 0.24f, 0.4f, 2, 15, seed);
                    return 0.66f;
                case "retreat_slash":
                    Slash(o, Steel, t, 0, 0.2f, 28, 2, 0, Body, lean);
                    Slash(o, Pink, t, 0.02f, 0.3f, 30, 3, 0, Body - 1, lean, 0.7f);
                    PetalsOut(o, 6, t, 0.02f, 0.44f, 2, 20, seed, 0, Body, 120, face);
                    return 0.48f;
                case "gale_slash":
                    // Cut at once, and again when the blade is home.
                    Slash(o, Steel, t, 0, 0.12f, 24, 1, 0, Body, face);
                    for (int k = 0; k < 2; k++) Slash(o, k == 0 ? Steel : Pink, t, 0.56f + 0.03f * k, 0.22f, 36, 2 + k, 0, Body, face + (k == 0 ? 48 : -48));
                    if (In(t, 0.56f, 0.68f)) Put(o, FxShape.Glint, Steel, 11, 2, 0, Body, 1 - U(t, 0.6f, 0.68f));
                    PetalsOut(o, 7, t, 0.57f, 0.45f, 3, 22, seed);
                    return 1.04f;
                case "blossom_cut":
                    Flower(o, Pink, t, 0.02f, 0.55f, 26, 0, Body, seed * 40);
                    Slash(o, Steel, t, 0, 0.18f, 26, 2, 0, Body, lean);
                    PetalsOut(o, 6, t, 0.06f, 0.6f, 4, 20, seed, 0, Body, sink: 12);
                    Fly(o, FxShape.Dot, FxRamp.Blood, 1, 2, 5, t, 0.05f, 0.4f, 3, 13, seed + 3, 5, -4, 0, Body);
                    return 0.68f;
                case "foresight":
                {
                    // Struck back in the same breath: a cross as tall as the foe, sparks where the blades met.
                    Slash(o, Pink, t, 0.02f, 0.4f, 60, 3, 0, Body - 1, 44, 0.8f);
                    Slash(o, Steel, t, 0, 0.26f, 56, 3, 0, Body, 44);
                    Slash(o, Pink, t, 0.08f, 0.4f, 60, 3, 0, Body - 1, -44, 0.8f);
                    Slash(o, Steel, t, 0.06f, 0.26f, 56, 3, 0, Body, -44);
                    Sweep(o, Steel, t, 0, 0.26f, 26, 160, -Cos(face) * 8, Body - Sin(face) * 8, face);
                    if (In(t, 0, 0.18f)) Put(o, FxShape.Glint, Steel, t < 0.09f ? 17 : 11, 2, 0, Body, 1 - U(t, 0.09f, 0.18f));
                    Flower(o, Pink, t, 0.1f, 0.5f, 32, 0, Body, seed * 40);
                    FxLayers.Shock(o, Steel, t, 0.02f, 22, 0, Body - 4, 0.3f);
                    FxLayers.Embers(o, Gold, 9, t, 0.02f, 24, seed, 0, Body, life: 0.3f);
                    PetalsOut(o, 8, t, 0.08f, 0.5f, 3, 26, seed);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, Steel, 34, 0.9f * (1 - U(t, 0.08f, 0.3f)), 0, Body, 3);
                    return 0.62f;
                }
                case "flying_swallow":
                    // Two wings of a cut, and feathers' worth of petals.
                    Slash(o, Steel, t, 0, 0.2f, 30, 2, 0, 0, face + 58);
                    Slash(o, Dark, t, 0.03f, 0.24f, 30, 3, 0, 0, face - 58);
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Steel, 9, 2, 0, 0, 1 - U(t, 0.05f, 0.1f));
                    PetalsOut(o, 6, t, 0, 0.44f, 2, 20, seed, 0, 0, 140, face, 6);
                    return 0.48f;
                case "triple_draw":
                {
                    // The three lines at the draws' own beats, and what they did at the click.
                    for (int k = 0; k < 3; k++) Slash(o, Steel, t, 0.02f + 0.09f * k, 0.14f, 24, 1 + k / 2, 0, Body, face + (k - 1) * 22);
                    Slash(o, Pink, t, 0.72f, 0.26f, 40, 3, 0, Body, lean);
                    if (In(t, 0.72f, 0.86f)) Put(o, FxShape.Glint, Steel, 13, 2, 0, Body, 1 - U(t, 0.78f, 0.86f));
                    PetalsOut(o, 7, t, 0.72f, 0.5f, 3, 24, seed);
                    return 1.24f;
                }
                case "issen":
                {
                    const float opens = 0.55f;
                    Slash(o, Steel, t, 0.08f, 0.1f, 26, 1, 0, Body, face);
                    Slash(o, Pink, t, opens, 0.45f, 74, 3, 0, Body - 1, lean);
                    Slash(o, Steel, t, opens, 0.3f, 70, 3, 0, Body, lean);
                    Slash(o, Steel, t, opens + 0.05f, 0.3f, 58, 2, 0, Body, lean + 90);
                    Flower(o, Pink, t, opens + 0.03f, 1, 48, 0, Body, seed * 40);
                    if (In(t, opens, opens + 0.2f)) Put(o, FxShape.Glint, Steel, t < opens + 0.1f ? 19 : 13, 2, 0, Body, 1 - U(t, opens + 0.1f, opens + 0.2f));
                    PetalsOut(o, 12, t, opens + 0.03f, 0.9f, 5, 36, seed, 0, Body, sink: 12);
                    return opens + 1.05f;
                }
                case "senbonzakura": return SamuraiStorm(c, t, o);
                default: return -1;
            }
        }

        // The storm of petals: three seconds, a blow each quarter second (World.Samurai.cs), the last of them the end of it.
        static float SamuraiStorm(in FxContext c, float t, List<FxStamp> o)
        {
            const float beat = 0.25f, ends = 3, life = 3.7f;
            float R = c.Radius;
            int seed = c.Seed;
            float full = Math.Min(1, t / 0.5f) * (1 - U(t, ends, ends + 0.25f));
            Darken(o, Dark, t, 0.3f, 0.3f, ends, 0.6f, R * 1.15f, 0.5f);
            // The edge of it, so it is known where one is safe to stand.
            if (full > 0) Put(o, FxShape.Dashes, Pink, SkillFxArt.Even(2 * R), (int)(t * 5) & 1, 0, 0, 0.85f * full, 0, true);
            // The flower the calling opened stays on the floor, faint, and turns with the storm.
            if (full > 0 && t > 1.2f) Put(o, FxShape.Bloom, Pink, 4 * (int)(R * 0.45f), 3, 0, 2, 0.4f * full * U(t, 1.2f, 1.7f), 90 - 40 * t, true);
            // Drifts of petals wheeling in three rounds, the inner the faster, and single ones that rise and sink between.
            for (int k = 0; k < 12 && full > 0; k++)
            {
                int round = k % 3;
                float wide = R * (round == 0 ? 1.02f : round == 1 ? 0.8f : 0.52f) + 2 * (float)Math.Sin(t * 5 + k);
                Put(o, FxShape.Swarm, k % 5 == 4 ? FxRamp.Plain : Pink, SkillFxArt.Step4(wide), k, 0, 4 + 2 * (float)Math.Sin(t * 4 + k * 2), full * 0.95f, k / 3 * 90 + round * 32 - t * (round == 0 ? 170 : round == 1 ? 250 : 340));
            }
            for (int i = 0; i < 22 && full > 0; i++)
            {
                float along = (i + 0.7f) / 22, turn = i * 137.5f - t * (150 + 90 * (1 - along)), far = R * (0.12f + 0.9f * along);
                Put(o, FxShape.Petal, Pink, 5, ((int)(t * 10) + i) & 3, Cos(turn) * far, 6 + Sin(turn) * far * 0.92f + 7 * (float)Math.Sin(t * 5 + i * 1.3f), full, (i * 3 + (int)(t * 6)) % 8 * 45);
            }
            // Blades of wind among them, always going round.
            for (int k = 0; k < 4 && full > 0; k++)
                Put(o, FxShape.Arc, k % 2 == 0 ? Pink : Steel, SkillFxArt.Step4(R * (0.96f - 0.17f * k)), SkillFxArt.ArcFrame(110, k < 2 ? 1 : 2, true), 0, 4, 0.6f * full, -t * (330 + 60 * k) + k * 110);
            // Each blow: a long cut across the storm, a short one, and a flower where it fell.
            for (int n = Math.Max(1, (int)(t / beat) - 2); n <= (int)(t / beat) && n < 12; n++)
            {
                float from = n * beat, turn = Rnd(seed, n, 342) * 360, far = R * 0.62f * (float)Math.Sqrt(Rnd(seed, n, 343)), x = Cos(turn) * far, y = 4 + Sin(turn) * far * 0.9f, way = Rnd(seed, n, 344) * 180;
                Slash(o, Steel, t, from, 0.22f, R * 1.1f, 2, x * 0.5f, y * 0.5f, way);
                Slash(o, Pink, t, from + 0.03f, 0.26f, R * 0.7f, 3, x, y, way + 74);
                Flower(o, Pink, t, from, 0.55f, 26 + 14 * Rnd(seed, n, 345), x, y, n * 47);
                if (In(t, from, from + 0.1f)) Put(o, FxShape.Glint, Steel, 11, 2, x, y, 1 - U(t, from + 0.05f, from + 0.1f));
                FxLayers.Embers(o, Pink, 3, t, from, 18, seed + n, x, y);
            }
            // The end: every petal at once outward, eight cuts through the middle, the flower whole for the last time.
            if (t >= ends - 0.02f)
            {
                for (int k = 0; k < 5; k++) Slash(o, k % 2 == 0 ? Steel : Pink, t, ends + 0.012f * k, 0.34f, R * 1.9f, 3, 0, 4, 18 + k * 36);
                Flower(o, Pink, t, ends, 0.68f, R * 1.95f, 0, 4, 90, true, 0.95f);
                Flower(o, FxRamp.Plain, t, ends + 0.03f, 0.5f, R * 0.8f, 0, 4, 126, true, 0.9f);
                FxLayers.Shock(o, Pink, t, ends, R, 0, 0, 0.45f, true);
                if (In(t, ends, ends + 0.16f)) Put(o, FxShape.Glint, Steel, 21, 2, 0, 4, 1 - U(t, ends + 0.08f, ends + 0.16f));
                PetalsOut(o, 40, t, ends, 0.7f, R * 0.2f, R * 1.35f, seed + 5, 0, 4, sink: 14);
                if (In(t, ends, life)) FxLayers.Light(o, Steel, R * 1.2f, 1 - U(t, ends, ends + 0.4f), 0, 4, 3);
            }
            if (full > 0) FxLayers.Light(o, Pink, R * 1.05f, (0.5f + 0.25f * (1 - Frac(t / beat))) * full, 0, 4);
            return life;
        }

        static float SamuraiShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "flying_swallow") return -1;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            // Three beats of the wings, then a glide.
            float wing = t * 9 % 6;
            int frame = wing < 1 ? 1 : wing < 2 ? 2 : wing < 3 ? 1 : 0;
            // The cut it is made of, behind the wings.
            Put(o, FxShape.Moon, Pink, 16, 120, -dx * 18, -dy * 18, 0.75f, face);
            Put(o, FxShape.Moon, Steel, 20, 130, -dx * 19, -dy * 19, 1, face);
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 2; k++)
                {
                    float back = 14 + 12 * k + 6 * Frac(t * 6 + 0.5f * k), aside = side * (6 + 4 * k);
                    Put(o, FxShape.Streak, k == 0 ? Steel : Pink, 14, 1, -dx * back - dy * aside, -dy * back + dx * aside, 0.8f - 0.3f * k, face);
                }
            Put(o, FxShape.Bird, Dark, 28, frame, 0, 0, 1, face);
            for (int k = 0; k < 5; k++)
            {
                float turn = t * 4 + k / 5f, phase = Frac(turn), aside = (Rnd(c.Seed, (int)Math.Floor(turn) * 7 + k, 339) - 0.5f) * 18, back = 14 + phase * 34;
                Put(o, FxShape.Petal, Pink, k % 2 == 0 ? 5 : 3, ((int)(t * 9) + k) & 3, -dx * back - dy * aside, -dy * back + dx * aside - 5 * phase, 1 - phase, k * 45 + (int)(t * 6) * 45);
            }
            FxLayers.Light(o, Dark, 20, 0.5f, 0, -4, 2);
            return 0;
        }

        static float SamuraiLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), sx = -dy * 5 + dx * 2, sy = Body - 1 + dx * 3 + dy * 2;
            switch (skill)
            {
                case "sheathe":
                {
                    // A flower underfoot filling a petal with each sheathing (a third of a second), the hand on the hilt.
                    int lit = (int)(t / 0.3f) % 6;
                    for (int k = 0; k < 5; k++)
                        Put(o, FxShape.Petal, k < lit ? Pink : FxRamp.Shade, 5, 0, Cos(90 + 72 * k) * 13, Sin(90 + 72 * k) * 9, k < lit ? 1 : 0.55f, 72 * k, true);
                    float beat = Frac(t / 0.3f);
                    if (beat < 0.35f) Put(o, FxShape.Glint, Steel, 7, 0, sx, sy, 1 - beat / 0.35f);
                    return 0;
                }
                case "foresight":
                {
                    // Held breath: the line at the eyes and the edge catching the light.
                    float breath = (float)Math.Sin(t * 12);
                    Put(o, FxShape.Dusk, Dark, 64, 0, 0, Body, 0.4f, 0, true);
                    Put(o, FxShape.Luna, Steel, breath > 0 ? 32 : 30, 8, 0, Body + 2, 0.55f + 0.2f * breath);
                    Put(o, FxShape.Cut, Steel, breath > 0.3f ? 40 : 36, 1, 0, Body + 5, 0.6f, 0, true);
                    return 0;
                }
                case "still_water":
                {
                    // The pool stays about the feet, ring after slow ring, one petal afloat.
                    Put(o, FxShape.Dusk, Dark, 48, 0, 0, 0, 0.5f, 0, true);
                    for (int k = 0; k < 2; k++)
                    {
                        float phase = Frac(t / 1.8f + k * 0.5f);
                        Put(o, FxShape.Edge, k == 0 ? FxRamp.Mist : Dark, SkillFxArt.Even(8 + 36 * phase), 1, 0, 0, 0.8f * (1 - phase), 0, true);
                    }
                    Put(o, FxShape.Petal, Pink, 5, (int)(t * 1.5f) & 3, Cos(t * 40) * 14, Sin(t * 40) * 9 - 1, 0.9f, 0, true);
                    return 0;
                }
                case "no_mind":
                {
                    // The moon stays up behind, only its rim; what is thought goes up past it.
                    Put(o, FxShape.Luna, Steel, 44, 8, 0, 13 + ((int)(t * 1.2f) & 1), 0.6f + 0.15f * (float)Math.Sin(t * 2.4f), 0, true);
                    for (int k = 0; k < 3; k++)
                    {
                        float phase = Frac(t / 1.3f + k / 3f);
                        Put(o, FxShape.Streak, k == 1 ? Pink : Steel, 8, 1, (k - 1) * 11, 4 + 30 * phase, 0.7f * (1 - phase), 90);
                    }
                    return 0;
                }
                default: return -1;
            }
        }
    }
}
