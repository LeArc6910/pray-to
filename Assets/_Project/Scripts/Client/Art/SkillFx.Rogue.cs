using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The rogue's skills (Docs/ClassW2/rogue.md). Every one now has its own effect (ShadeOwn below), so the Borrowed
    // list is only what each fell back to before and is no longer reached for them.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> Borrowed = new Dictionary<string, string>
        {
            ["vital_stab"] = "blood_slash",
            ["stealth"] = "iron_skin",
            ["poison_coat"] = "flame_brand",
            ["shadow_step"] = "charge",
            ["smoke_bomb"] = "frost_ring",
            ["fan_of_knives"] = "volley",
            ["rend"] = "crush",
            ["shadow_clone"] = "guardian",
            ["assassinate"] = "leap_strike",
            ["evasion_mastery"] = "frenzy",
            ["death_mark"] = "thunderclap",
            ["shadow_execution"] = "blade_storm",
            ["smoke_storm"] = "blizzard",
        };

        // The skill whose effect is drawn for this one.
        static string Lender(string skill) =>
            skill != null && !IsW2(skill) && (Borrowed.TryGetValue(skill, out string lender) || SamuraiBorrowed.TryGetValue(skill, out lender)
                || NecromancerBorrowed.TryGetValue(skill, out lender) || DruidBorrowed.TryGetValue(skill, out lender)
                || MonkBorrowed.TryGetValue(skill, out lender) || WardenBorrowed.TryGetValue(skill, out lender) || BardBorrowed.TryGetValue(skill, out lender)
                || ChronoBorrowed.TryGetValue(skill, out lender)) ? lender : skill;

        // ---- this class's own effects (SkillFx.W2.cs): a skill named here is drawn below and no longer borrows ----

        // Shadow violet and smoke, a dagger's pale steel in it; venom is the one green, a wound the one red. The body
        // goes out in smoke and comes back behind its mark; smoke lies low over the floor and stays.
        static readonly HashSet<string> ShadeOwn = new HashSet<string>
        {
            "vital_stab", "stealth", "poison_coat", "shadow_step", "smoke_bomb", "fan_of_knives", "rend", "shadow_clone", "assassinate", "evasion_mastery",
            "death_mark", "shadow_execution", "smoke_storm",
        };

        // Buffs and stances whose cue stays while they run: smoke curling round the hidden body, venom dripping off the blade.
        static bool ShadeLoops(string skill) => skill == "stealth" || skill == "poison_coat";

        // Skills that are no projectile and still strike away from the caster (the host says where): the stab from
        // hiding a step ahead, the mark on the one it is set on, each cut of the execution, each beat of the storm.
        static bool ShadeStrikesElsewhere(string skill) => skill == "assassinate" || skill == "death_mark" || skill == "shadow_execution" || skill == "smoke_storm";

        const FxRamp Dusk = FxRamp.Shade, Venom = FxRamp.Leaf, Gore = FxRamp.Blood, Knife = FxRamp.Steel;

        // Smoke lying low: lumps of shadow rolling out from the middle to fill a disc, heaving where they lie, then
        // thinning one after another as they lift. count pieces.
        static void ShadeMurk(List<FxStamp> o, float t, float from, float spread, float hold, float over, float R, int count, int seed, float cx = 0, float cy = 0, float alpha = 0.8f)
        {
            if (!In(t, from, over)) return;
            float u = Out(U(t, from, from + spread));
            for (int i = 0; i < count; i++)
            {
                float turn = i * 137.5f + 360 * Rnd(seed, i, 321), far = R * 0.9f * (float)Math.Sqrt((i + 0.5f) / count) * u;
                float leaves = hold + (over - hold) * 0.5f * Rnd(seed, i, 322), gone = U(t, leaves, leaves + (over - hold) * 0.5f);
                if (gone >= 1) continue;
                int shade = i % 5 == 0 ? 2 : (i & 1) == 0 ? 3 : 4;
                int size = 12 + 4 * (i % 3) + (u > 0.6f ? 2 : 0) + (gone > 0.5f ? 2 : 0);
                float x = cx + Cos(turn) * far + 1.5f * (float)Math.Sin(t * 2.2f + i), y = cy + Sin(turn) * far + 1.5f * (float)Math.Cos(t * 1.7f + i * 2) + 5 * gone;
                Put(o, FxShape.Lump, Dusk, size, shade * 4 + ((i + (int)(t * 3)) & 3), x, y, alpha * Math.Min(1, (t - from) / 0.06f) * (1 - gone));
            }
        }

        // The body going out, or coming back: smoke shut in on where it stands and a ring on the floor closing.
        static void ShadeVanish(List<FxStamp> o, float t, float from, int seed, float cx = 0, float cy = 0, float life = 0.34f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            for (int i = 0; i < 5; i++)
            {
                float turn = i * 72 + 40 * Rnd(seed, i, 323), far = 11 * (1 - Out(u));
                Put(o, FxShape.Lump, Dusk, 10 + 2 * (i % 3), (2 + (i & 1) + (u > 0.5f ? 1 : 0)) * 4 + (i & 3), cx + Cos(turn) * far, cy + Body + Sin(turn) * far * 0.8f + (i - 2) * 3 + 6 * u, 0.9f * (1 - u * u));
            }
            Put(o, FxShape.Edge, Dusk, SkillFxArt.Even(30 - 22 * Out(u)), 1, cx, cy, 0.8f * (1 - u), 0, true);
            Put(o, FxShape.Shadow, FxRamp.Smoke, SkillFxArt.Even(12 + 8 * u), 0, cx, cy, 0.6f * (1 - u), 0, true);
        }

        // One cut hanging in the air where it was made: a pale smear with the shadow's colour behind it.
        static void ShadeCut(List<FxStamp> o, float t, float from, float cx, float cy, float turn, int reach, int wide = 100, float life = 0.2f)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, alpha = u < 0.4f ? 1 : 1 - (u - 0.4f) / 0.6f;
            Put(o, FxShape.Smear, Dusk, reach, wide, cx - Cos(turn) * reach * 0.8f, cy - Sin(turn) * reach * 0.8f, alpha * 0.8f, turn);
            Put(o, FxShape.Smear, Knife, reach - 4, wide - 20, cx - Cos(turn) * reach * 0.8f, cy - Sin(turn) * reach * 0.8f, alpha, turn);
        }

        static float ShadeCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            const float A = Lead;
            switch (skill)
            {
                case "vital_stab":
                {
                    // One thrust, narrow and straight: the dagger driven out to the reach on three lines of shadow
                    // that close on its point, a hard glint where it stops, and a thin arc (70 degrees) at the true reach.
                    if (In(t, 0, 0.26f))
                    {
                        float u = Out(U(t, 0, 0.1f)), back = U(t, 0.16f, 0.26f);
                        float far = 6 + (R - 14) * u;
                        Put(o, FxShape.Blade, Knife, 16, 0, dx * far, Body + dy * far, 1 - back, face);
                        for (int i = -1; i <= 1; i++)
                        {
                            float aside = i * 5 * (1 - u), along = far - 10 - 3 * Math.Abs(i);
                            Put(o, FxShape.Streak, Dusk, i == 0 ? 20 : 12, i == 0 ? 2 : 1, dx * along - dy * aside, Body + dy * along + dx * aside, (1 - back) * (i == 0 ? 1 : 0.7f), face);
                        }
                    }
                    if (In(t, A - 0.02f, 0.3f))
                    {
                        float u = U(t, A - 0.02f, 0.3f);
                        Put(o, FxShape.Glint, Knife, u < 0.35f ? 13 : 9, u < 0.35f ? 2 : 1, dx * (R - 3), Body + dy * (R - 3), 1 - u * u);
                        Put(o, FxShape.Crescent, Dusk, SkillFxArt.Step4(R), 60, 0, Body, 0.8f * (1 - u), face);
                    }
                    FxLayers.Embers(o, Dusk, 5, t, A, 10, seed, dx * (R - 4), Body + dy * (R - 4), 70, face, 0.22f);
                    Puffs(o, Dusk, 2, t, 0.12f, 0.42f, 1, 5, seed, 5, 0.5f, dx * (R - 6), Body + dy * (R - 6), 5);
                    return 0.42f;
                }
                case "stealth":
                {
                    // The body goes out: smoke shuts over it from the feet up, a ring on the floor closes to nothing,
                    // the shadow underfoot spreads, and what is left drifts off upward.
                    const float life = 0.62f;
                    ShadeVanish(o, t, 0, seed, 0, 0, 0.36f);
                    for (int i = 0; i < 4; i++)
                    {
                        float from = 0.04f + i * 0.05f;
                        if (!In(t, from, from + 0.3f)) continue;
                        float u = U(t, from, from + 0.3f);
                        Put(o, FxShape.Lump, Dusk, 14 - 2 * (i & 1), (4 - (i & 1)) * 4 + i, (i & 1) == 0 ? -2 : 2, 3 + i * 5 + 4 * u, 0.85f * (1 - u * u));
                    }
                    Ring(o, Dusk, t, 0, 16, 1, 0.08f, 0.2f, 0, 0, true);
                    Float(o, FxShape.Wisp, Dusk, 4, 0, 4, t, 0.2f, life, 8, 20, seed, 0, 6, 0.7f);
                    Float(o, FxShape.Dot, Dusk, 1, 2, 5, t, 0.1f, life, 9, 22, seed + 3, 0, 4);
                    if (In(t, 0.3f, life)) Put(o, FxShape.Shadow, FxRamp.Smoke, 18, 0, 0, 0, 0.6f * (1 - U(t, 0.45f, life)), 0, true);
                    return life;
                }
                case "poison_coat":
                {
                    // The blade held up and the venom run down it: a green bead from the point to the hand, drops
                    // falling off, a small pool by the feet that dries, a green gleam at the point.
                    const float life = 0.72f;
                    float fade = 1 - U(t, 0.5f, life);
                    Put(o, FxShape.Blade, Knife, 16, 0, 6, Body + 12, fade, 90);
                    if (In(t, 0.06f, 0.5f))
                    {
                        float u = U(t, 0.06f, 0.4f);
                        for (int k = 0; k < 3; k++)
                        {
                            float down = Math.Max(0, u - k * 0.18f);
                            Put(o, FxShape.Lump, Venom, 6 - k, (k == 0 ? 1 : 2) * 4 + k, 6, Body + 19 - 13 * down, fade);
                        }
                    }
                    if (In(t, 0, 0.3f)) Put(o, FxShape.Glint, Venom, t < 0.12f ? 9 : 7, 1, 6, Body + 20, 1 - U(t, 0.15f, 0.3f));
                    Fly(o, FxShape.Dot, Venom, 2, 2, 5, t, 0.2f, 0.4f, 2, 10, seed, 0, -14, 6, Body + 6, false, 180, 270);
                    if (In(t, 0.3f, life)) Put(o, FxShape.Puddle, Venom, 12, (int)(t * 6) & 3, 7, -1, 0.8f * Math.Min(1, (t - 0.3f) / 0.1f) * (1 - U(t, 0.55f, life)), 0, true);
                    Puffs(o, Dusk, 3, t, 0.05f, 0.5f, 4, 10, seed, 5, 0.4f, 0, 2, 8);
                    Float(o, FxShape.Dot, Venom, 1, 3, 4, t, 0.25f, life, 8, 16, seed + 5, 4, 8);
                    return life;
                }
                case "shadow_step":
                {
                    // Gone where it stood and there behind its mark: smoke shut where the step began (back along
                    // Length), a line of dashes and two afterimages run across the floor between, smoke opening where
                    // it comes out, and the dagger already up.
                    float bx = -dx, by = -dy, L = c.Length;
                    ShadeVanish(o, t, 0, seed, bx * L, by * L, 0.3f);
                    Puffs(o, Dusk, 4, t, 0.05f, 0.5f, 3, 11, seed + 1, 7, 0.55f, bx * L, by * L + 4, 7);
                    if (In(t, 0, 0.3f))
                    {
                        float u = U(t, 0, 0.3f);
                        int length = SkillFxArt.Step4(Math.Min(L, 128) * (1 - 0.5f * u));
                        Put(o, FxShape.Tether, Dusk, length, (int)(t * 30) & 3, bx * length / 2, by * length / 2, 1 - u, face, true);
                        for (int i = 0; i < 4; i++)
                        {
                            float along = L * (0.15f + 0.7f * Rnd(seed, i, 324)) * (1 - 0.4f * u), aside = (Rnd(seed, i, 325) - 0.5f) * 12;
                            Put(o, FxShape.Streak, Dusk, 12 + 4 * (i & 1), 1, bx * along - by * aside, Body + by * along + bx * aside, 0.8f * (1 - u), face);
                        }
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float at = L * (0.62f - 0.34f * k), from = k * 0.05f;
                        if (In(t, 0, from + 0.2f)) Put(o, FxShape.Ghost, Dusk, 1, 0, bx * at, by * at, 0.5f * (1 - U(t, from, from + 0.2f)));
                    }
                    // Out of the smoke behind the mark.
                    if (In(t, 0.06f, 0.4f))
                    {
                        float u = U(t, 0.06f, 0.4f);
                        for (int i = 0; i < 5; i++)
                        {
                            float turn = i * 72 + 30, far = 4 + 12 * Out(u);
                            Put(o, FxShape.Lump, Dusk, 10 + 2 * (i & 1), (3 + (i & 1)) * 4 + i % 4, Cos(turn) * far, Body + Sin(turn) * far * 0.8f + 4 * u, 0.85f * (1 - u));
                        }
                        Put(o, FxShape.Edge, Dusk, SkillFxArt.Even(10 + 22 * Out(u)), 1, 0, 0, 0.8f * (1 - u), 0, true);
                    }
                    if (In(t, 0.1f, 0.34f)) Put(o, FxShape.Glint, Knife, t < 0.2f ? 11 : 7, 1, dx * 9, Body + dy * 9 + 4, 1 - U(t, 0.2f, 0.34f));
                    Float(o, FxShape.Dot, Dusk, 1, 2, 4, t, 0.2f, 0.52f, 8, 14, seed + 7, 0, 4);
                    return 0.52f;
                }
                case "smoke_bomb":
                {
                    // The bomb breaks at the feet: a small dark flash, then smoke rolls out low to the true reach and
                    // lies there heaving, its edge marked on the floor, before it thins and lifts.
                    const float life = 1.38f;
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Knife, 9, 1, 0, 2, 1 - U(t, 0.04f, 0.1f));
                    FxLayers.Ball(o, Dusk, t, 0.02f, 11, seed, 0, 2);
                    FxLayers.Shock(o, Dusk, t, 0.04f, R / 1.3f, 0, 0, 0.3f, true);
                    Ring(o, Dusk, t, 0.04f, R, 2, 0.16f, 0.4f, 0, 0, true);
                    if (In(t, 0.08f, life))
                    {
                        float fade = Math.Min(1, (t - 0.08f) / 0.15f) * (1 - U(t, 1.05f, life));
                        Put(o, FxShape.Wash, Dusk, SkillFxArt.Even(2 * R * (0.5f + 0.5f * Out(U(t, 0.08f, 0.3f)))), seed & 3, 0, 0, 0.6f * fade, 0, true);
                        if (t > 0.3f) Put(o, FxShape.Broken, Dusk, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 8, (int)(t * 3)), 0, 0, 0.55f * fade, 0, true);
                    }
                    ShadeMurk(o, t, 0.04f, 0.3f, 0.95f, life, R, 26, seed, 0, 0, 0.78f);
                    FxLayers.Embers(o, Dusk, 6, t, 0.03f, 16, seed, 0, 2, 360, 0, 0.2f);
                    Float(o, FxShape.Wisp, Dusk, 4, 0, 5, t, 0.7f, life, R * 0.7f, 16, seed + 9, 0, 0, 0.6f);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, Dusk, R * 0.7f, 0.5f * (1 - U(t, 0.1f, 0.3f)), 0, 2);
                    return life;
                }
                case "fan_of_knives":
                {
                    // The arm swept across: a pale arc before the hand and a fan of short lines leaving it. The knives
                    // themselves are the shots.
                    if (In(t, 0, 0.2f))
                    {
                        float u = U(t, 0, 0.2f);
                        Put(o, FxShape.Crescent, Knife, SkillFxArt.Step4(12 + 6 * Out(u)), 80, 0, Body, 1 - u, face);
                        Put(o, FxShape.Crescent, Dusk, SkillFxArt.Step4(8 + 6 * Out(u)), 80, 0, Body, 0.7f * (1 - u), face);
                        for (int i = -2; i <= 2; i++)
                        {
                            float turn = face + i * 12, far = 10 + 14 * Out(u);
                            Put(o, FxShape.Streak, i % 2 == 0 ? Knife : Dusk, 8, 1, Cos(turn) * far, Body + Sin(turn) * far, 1 - u, turn);
                        }
                    }
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, Knife, 7, 1, dx * 9, Body + dy * 9, 1 - U(t, 0.05f, 0.12f));
                    return 0.24f;
                }
                case "rend":
                {
                    // A ragged cut across the front (120 degrees), torn rather than clean: two smears a moment
                    // apart, three claw lines of red through them, and blood thrown the way of the blow that falls
                    // and lies in a small pool.
                    for (int k = 0; k < 2; k++)
                    {
                        float from = 0.02f + k * 0.07f;
                        if (!In(t, from, from + 0.24f)) continue;
                        float u = U(t, from, from + 0.24f), alpha = u < 0.5f ? 1 : 1 - (u - 0.5f) / 0.5f;
                        int wide = 10 * (int)Math.Round((40 + 80 * Out(u)) / 10);
                        float turn = k == 0 ? face + 60 - wide / 2f : face - 60 + wide / 2f;
                        Put(o, FxShape.Smear, k == 0 ? Knife : Gore, SkillFxArt.Step4(R - 4 * k), wide, 0, Body, alpha, turn);
                        Put(o, FxShape.Smear, Dusk, SkillFxArt.Step4(R * 0.7f), wide, 0, Body, alpha * 0.7f, turn);
                    }
                    if (In(t, A, 0.42f))
                    {
                        float u = U(t, A, 0.42f);
                        for (int i = -1; i <= 1; i++)
                        {
                            float turn = face + i * 34, far = R * (0.72f + 0.1f * u);
                            Put(o, FxShape.Streak, Gore, 12, 2, Cos(turn) * far, Body + Sin(turn) * far - 3 * u, 1 - u * u, turn - 70);
                        }
                    }
                    Fly(o, FxShape.Dot, Gore, 2, 2, 8, t, A, 0.4f, R * 0.5f, R * 1.25f, seed, 7, -6, 0, Body, false, 120, face);
                    Fly(o, FxShape.Dot, Gore, 1, 1, 6, t, A + 0.03f, 0.36f, R * 0.4f, R * 1.1f, seed + 4, 5, -6, 0, Body, false, 110, face);
                    if (In(t, 0.25f, 0.62f)) Put(o, FxShape.Puddle, Gore, 10, (int)(t * 6) & 3, dx * R * 0.85f, dy * R * 0.85f, 0.8f * Math.Min(1, (t - 0.25f) / 0.1f) * (1 - U(t, 0.45f, 0.62f)), 0, true);
                    return 0.62f;
                }
                case "shadow_clone":
                {
                    // The shadow underfoot stands up and steps aside as another: a dark circle on the floor, a column
                    // of smoke that splits in two and parts, and arcs running out to the ones it draws off.
                    const float life = 0.74f;
                    if (In(t, 0, life))
                    {
                        float fade = 1 - U(t, 0.5f, life);
                        Put(o, FxShape.Rune, Dusk, SkillFxArt.Even(16 + 12 * Out(U(t, 0, 0.18f))), (int)(t * 6) & 3, 0, 0, fade, 0, true);
                        float apart = 13 * Out(U(t, 0.14f, 0.5f)), up = Out(U(t, 0, 0.2f));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (int i = 0; i < 3; i++)
                                Put(o, FxShape.Lump, Dusk, 12 - 2 * (i & 1), (side < 0 ? 4 : 3) * 4 + ((i + (int)(t * 8)) & 3), side * apart + (i == 1 ? side : 0), (2 + i * 7) * up, 0.8f * fade * (side < 0 ? 1 : 0.8f));
                        }
                        if (apart > 3) Put(o, FxShape.Tether, Dusk, SkillFxArt.Step4(2 * apart), (int)(t * 16) & 3, 0, 1, 0.8f * fade, 0, true);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float from = 0.16f + k * 0.1f;
                        if (!In(t, from, from + 0.36f)) continue;
                        float u = U(t, from, from + 0.36f);
                        Put(o, FxShape.Broken, Dusk, SkillFxArt.Even(24 + 70 * Out(u)), SkillFxArt.BrokenFrame(2 - k, 6, k * 2), 0, 0, 1 - u, 0, true);
                    }
                    if (In(t, 0.14f, 0.36f)) Put(o, FxShape.Glint, Dusk, t < 0.24f ? 11 : 7, 1, 0, Body + 6, 1 - U(t, 0.24f, 0.36f));
                    Float(o, FxShape.Wisp, Dusk, 4, 0, 4, t, 0.3f, life, 14, 16, seed, 0, 4, 0.7f);
                    return life;
                }
                case "assassinate":
                {
                    // Out of hiding in one lunge: the smoke the body wore is torn off behind, the long blade goes
                    // straight in on a broad dark wedge (90 degrees). The blow itself is the hit's, a step ahead.
                    Puffs(o, Dusk, 5, t, 0, 0.4f, 2, 12, seed, 7, 0.6f, -dx * 6, -dy * 6 + 4, 6);
                    if (In(t, 0, 0.3f))
                    {
                        float u = Out(U(t, 0, 0.09f)), back = U(t, 0.18f, 0.3f);
                        float far = 4 + (R - 12) * u;
                        Put(o, FxShape.Smear, Dusk, SkillFxArt.Step4(R), 90, 0, Body, (1 - back) * 0.9f, face);
                        Put(o, FxShape.Blade, Knife, 24, 0, dx * far, Body + dy * far, 1 - back, face);
                        for (int i = 0; i < 5; i++)
                        {
                            float aside = (i - 2) * 4.5f, along = far - 12 - 4 * Math.Abs(i - 2) - 10 * back;
                            Put(o, FxShape.Streak, i == 2 ? Knife : Dusk, 16, i == 2 ? 2 : 1, dx * along - dy * aside, Body + dy * along + dx * aside, 1 - back, face);
                        }
                    }
                    if (In(t, 0, 0.26f)) FxLayers.Light(o, Dusk, R, 0.5f * (1 - U(t, 0.1f, 0.26f)), dx * R * 0.5f, Body);
                    return 0.4f;
                }
                case "evasion_mastery":
                {
                    // A passive's cue as the roll begins: the body's edge smears to smoke for a blink.
                    ShadeVanish(o, t, 0, seed, 0, 0, 0.26f);
                    Float(o, FxShape.Dot, Dusk, 1, 2, 3, t, 0.05f, 0.34f, 7, 12, seed, 0, 4);
                    return 0.34f;
                }
                case "death_mark":
                {
                    // The mark thrown: two fingers flicked the way faced, a dark line leaving the hand. The mark
                    // itself comes down on the one it is set on (the hit).
                    if (In(t, 0, 0.3f))
                    {
                        float u = U(t, 0, 0.3f);
                        int length = SkillFxArt.Step4(12 + 36 * Out(u));
                        Put(o, FxShape.Tether, Dusk, length, (int)(t * 24) & 3, dx * (8 + length / 2f), Body + dy * (8 + length / 2f), 1 - u, face);
                        Put(o, FxShape.Wisp, Dusk, 6, 0, dx * (8 + length), Body + dy * (8 + length), 1 - u * u, face);
                    }
                    if (In(t, 0, 0.16f)) Put(o, FxShape.Glint, Dusk, t < 0.08f ? 9 : 7, 1, dx * 8, Body + dy * 8, 1 - U(t, 0.08f, 0.16f));
                    Ring(o, Dusk, t, 0, 10, 1, 0.08f, 0.2f, 0, 0, true);
                    return 0.3f;
                }
                case "shadow_execution":
                {
                    // The ultimate: the light goes out of the floor and the body with it. Shadow floods out from the
                    // feet, six dark lines run out across it to find their marks, and nothing stands in the middle
                    // but smoke. Each cut is the hit's, where it falls.
                    const float life = 0.9f;
                    float fade = 1 - U(t, 0.6f, life);
                    if (In(t, 0, life))
                    {
                        Put(o, FxShape.Wash, Dusk, SkillFxArt.Even(Math.Min(160, 40 + 2 * R * Out(U(t, 0, 0.3f)))), seed & 3, 0, 0, 0.75f * fade, 0, true);
                        Put(o, FxShape.Rune, Dusk, SkillFxArt.Even(24 + 20 * Out(U(t, 0, 0.2f))), (int)(t * 8) & 3, 0, 0, fade, 0, true);
                    }
                    ShadeVanish(o, t, 0, seed, 0, 0, 0.4f);
                    for (int i = 0; i < 6; i++)
                    {
                        float from = 0.08f + i * 0.035f;
                        if (!In(t, from, from + 0.4f)) continue;
                        float u = U(t, from, from + 0.4f), turn = i * 60 + 25 + 20 * Rnd(seed, i, 326), far = 10 + (Math.Min(R, 100) - 10) * Out(u);
                        Put(o, FxShape.Streak, Dusk, 24, 3, Cos(turn) * far, Body + Sin(turn) * far, 1 - u * u, turn);
                        Put(o, FxShape.Streak, Knife, 12, 1, Cos(turn) * (far + 8), Body + Sin(turn) * (far + 8), 1 - u, turn);
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 12, 0, Cos(turn) * far, Sin(turn) * far, 0.6f * (1 - u), 0, true);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float from = 0.04f + k * 0.12f;
                        if (!In(t, from, from + 0.44f)) continue;
                        float u = U(t, from, from + 0.44f);
                        Put(o, FxShape.Broken, Dusk, SkillFxArt.Even(Math.Min(160, 2 * R * (0.15f + 0.85f * Out(u)))), SkillFxArt.BrokenFrame(3 - k, 6, k * 3), 0, 0, 1 - u, 0, true);
                    }
                    FxLayers.Shock(o, Dusk, t, 0.04f, 40, 0, 0, 0.34f, true);
                    ShadeMurk(o, t, 0.1f, 0.25f, 0.55f, life, 20, 7, seed, 0, 4, 0.8f);
                    Float(o, FxShape.Wisp, Dusk, 4, 0, 6, t, 0.3f, life, 30, 20, seed + 3, 0, 4, 0.7f);
                    if (In(t, 0, 0.18f)) Put(o, FxShape.Glint, Knife, t < 0.08f ? 15 : 9, 2, 0, Body + 6, 1 - U(t, 0.08f, 0.18f));
                    if (In(t, 0, 0.6f)) FxLayers.Light(o, Dusk, 60, 0.7f * Math.Min(1, t / 0.1f) * (1 - U(t, 0.3f, 0.6f)), 0, Body);
                    return life;
                }
                case "smoke_storm":
                {
                    // The ultimate: smoke bursts up from underfoot and rolls out to the reach in a turning wall,
                    // steel flickering inside it. It is kept up by each beat after (the hit), every half second.
                    const float life = 1.2f;
                    float wide = Math.Min(R, 80);
                    FxLayers.Ball(o, Dusk, t, 0, 12, seed, 0, 4);
                    FxLayers.Shock(o, Dusk, t, 0.04f, wide / 1.3f, 0, 0, 0.36f, true);
                    Ring(o, Dusk, t, 0.04f, wide, 3, 0.2f, 0.45f, 0, 0, true);
                    if (In(t, 0.05f, life))
                    {
                        float fade = Math.Min(1, (t - 0.05f) / 0.15f) * (1 - U(t, 0.9f, life));
                        Put(o, FxShape.Wash, Dusk, SkillFxArt.Even(2 * wide * (0.4f + 0.6f * Out(U(t, 0.05f, 0.35f)))), seed & 3, 0, 0, 0.7f * fade, 0, true);
                        // The wall at the edge, turning.
                        float out_ = Out(U(t, 0.05f, 0.35f));
                        for (int i = 0; i < 12; i++)
                        {
                            float turn = i * 30 + t * 70, far = wide * (0.25f + 0.68f * out_);
                            Put(o, FxShape.Lump, Dusk, 16 + 4 * (i & 1), (3 + (i & 1)) * 4 + ((i + (int)(t * 4)) & 3), Cos(turn) * far, Sin(turn) * far + 3, 0.8f * fade);
                        }
                    }
                    ShadeMurk(o, t, 0.05f, 0.35f, 0.85f, life, wide * 0.7f, 16, seed, 0, 0, 0.7f);
                    for (int i = 0; i < 4; i++)
                    {
                        float turn = Rnd(seed, i, 327) * 360, far = wide * (0.3f + 0.45f * Rnd(seed, i, 328));
                        ShadeCut(o, t, 0.2f + i * 0.14f, Cos(turn) * far, Body + Sin(turn) * far, Rnd(seed, i, 329) * 360, 16, 100, 0.18f);
                    }
                    FxLayers.Embers(o, Dusk, 10, t, 0.02f, 30, seed, 0, 4);
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, Dusk, wide * 0.8f, 0.7f * (1 - U(t, 0.3f, 0.7f)), 0, 4);
                    return life;
                }
                default: return 0;
            }
        }

        static float ShadeHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "fan_of_knives":
                {
                    // A knife goes in: a tick of light, a few sparks back the way it came, a thread of shadow.
                    float back = c.Dir * Deg + 180;
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, Knife, t < 0.05f ? 9 : 5, 1, 0, 0, 1 - U(t, 0.05f, 0.12f));
                    FxLayers.Embers(o, Knife, 3, t, 0, 7, seed, 0, 0, 100, back, 0.14f);
                    Puffs(o, Dusk, 2, t, 0.02f, 0.24f, 1, 4, seed, 5, 0.5f, 0, 0, 4);
                    return 0.24f;
                }
                case "assassinate":
                {
                    // The killing blow: for an instant a great dark cross of two cuts over the one struck, a white
                    // heart in it, then the shadow bursts off, cracks run over the floor and red falls.
                    const float life = 0.72f;
                    float lean = 20 * (Rnd(seed, 0, 330) - 0.5f);
                    ShadeCut(o, t, 0, 0, Body, 45 + lean, 24, 120, 0.26f);
                    ShadeCut(o, t, 0.05f, 0, Body, 135 + lean, 24, 120, 0.26f);
                    if (In(t, 0, 0.22f)) Put(o, FxShape.Glint, Knife, t < 0.1f ? 17 : 11, 2, 0, Body, 1 - U(t, 0.1f, 0.22f));
                    FxLayers.Ball(o, Dusk, t, 0.04f, 13, seed, 0, Body);
                    FxLayers.Shock(o, Dusk, t, 0.04f, 20, 0, 0, 0.3f, true);
                    FxLayers.Splits(o, Dusk, 5, t, 0.05f, life, 22, seed);
                    FxLayers.Embers(o, Dusk, 8, t, 0.04f, 18, seed, 0, Body);
                    Fly(o, FxShape.Dot, Gore, 2, 2, 7, t, 0.05f, 0.4f, 4, 22, seed + 2, 8, -Body, 0, Body);
                    Puffs(o, Dusk, 4, t, 0.14f, life, 4, 14, seed + 5, 7, 0.55f, 0, 4, 9);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, Dusk, 30, 0.8f * (1 - U(t, 0.12f, 0.4f)), 0, Body);
                    return life;
                }
                case "death_mark":
                {
                    // The mark set: a reticle drops shut round the one marked and a dark sign hangs over its head, a
                    // red cross through it; the ring on the floor under it stays a while, beating.
                    const float life = 1.3f;
                    float fade = 1 - U(t, 1f, life), shut = Out(U(t, 0, 0.18f));
                    Put(o, FxShape.Reticle, Dusk, SkillFxArt.Even(40 - 18 * shut), 0, 0, Body, fade * Math.Min(1, t / 0.05f), 90 * (1 - shut));
                    Put(o, FxShape.Broken, Dusk, 26, SkillFxArt.BrokenFrame(1, 4, (int)(t * 5)), 0, 0, 0.8f * fade, 0, true);
                    if (t >= 0.14f)
                    {
                        float up = Body + 16 + 1.5f * (float)Math.Sin(t * 9), beat = 0.75f + 0.25f * (float)Math.Sin(t * 12);
                        Put(o, FxShape.Lump, Dusk, 10, 3 * 4 + ((int)(t * 6) & 3), 0, up, 0.9f * fade);
                        Put(o, FxShape.Streak, Gore, 8, 2, 0, up, fade * beat, 45);
                        Put(o, FxShape.Streak, Gore, 8, 2, 0, up, fade * beat, 135);
                    }
                    if (In(t, 0.14f, 0.34f)) Put(o, FxShape.Glint, Gore, t < 0.22f ? 13 : 9, 1, 0, Body + 16, 1 - U(t, 0.22f, 0.34f));
                    Ring(o, Dusk, t, 0.14f, 16, 2, 0.1f, 0.3f, 0, 0, true);
                    Float(o, FxShape.Dot, Dusk, 1, 2, 5, t, 0.3f, life, 9, 16, seed, 0, 4);
                    return life;
                }
                case "shadow_execution":
                {
                    // One of the six: a shape of smoke is there behind the mark for a blink, one long cut goes
                    // through, a line of shadow drops from above, and it is gone again.
                    const float life = 0.46f;
                    float turn = Rnd(seed, 0, 331) * 360, side = Cos(turn) < 0 ? -1 : 1;
                    if (In(t, 0, 0.22f))
                    {
                        float u = U(t, 0, 0.22f);
                        for (int i = 0; i < 3; i++) Put(o, FxShape.Lump, Dusk, 12 - 2 * (i & 1), 4 * 4 + ((i + seed) & 3), -side * 11, 3 + i * 7, 0.9f * (1 - u * u));
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 14, 0, -side * 11, 0, 0.7f * (1 - u), 0, true);
                    }
                    ShadeCut(o, t, 0.03f, 0, Body, turn, 28, 140, 0.24f);
                    if (In(t, 0.03f, 0.3f))
                    {
                        float u = U(t, 0.03f, 0.3f);
                        Put(o, FxShape.Streak, Knife, 28, 1, Cos(turn + 90) * 20 * (u - 0.5f), Body + Sin(turn + 90) * 20 * (u - 0.5f), 1 - u, turn + 90);
                    }
                    if (In(t, 0.03f, 0.2f)) Put(o, FxShape.Glint, Knife, t < 0.1f ? 13 : 9, 2, 0, Body, 1 - U(t, 0.1f, 0.2f));
                    FxLayers.Embers(o, Dusk, 6, t, 0.04f, 16, seed, 0, Body, 140, turn);
                    FxLayers.Shock(o, Dusk, t, 0.04f, 14, 0, 0, 0.24f, true);
                    Puffs(o, Dusk, 3, t, 0.1f, life, 3, 10, seed, 5, 0.5f, 0, 4, 8);
                    if (In(t, 0, 0.24f)) FxLayers.Light(o, Dusk, 22, 0.6f * (1 - U(t, 0.08f, 0.24f)), 0, Body);
                    return life;
                }
                case "smoke_storm":
                {
                    // A beat of the storm: the smoke over the whole reach heaves up fresh as the last thins (so beats
                    // half a second apart keep it standing), its edge marked on the floor, and blades flick through it.
                    const float life = 0.8f;
                    float wide = Math.Min(R, 80), fade = Math.Min(1, t / 0.12f) * (1 - U(t, 0.5f, life));
                    Put(o, FxShape.Wash, Dusk, SkillFxArt.Even(2 * wide), seed & 3, 0, 0, 0.6f * fade, 0, true);
                    Put(o, FxShape.Broken, Dusk, SkillFxArt.Even(2 * wide), SkillFxArt.BrokenFrame(2, 8, (int)(t * 4) + seed), 0, 0, 0.7f * fade, 0, true);
                    for (int i = 0; i < 8; i++)
                    {
                        float turn = i * 45 + seed * 23 + t * 60;
                        Put(o, FxShape.Lump, Dusk, 16 + 4 * (i & 1), (3 + (i & 1)) * 4 + ((i + (int)(t * 4)) & 3), Cos(turn) * wide * 0.9f, Sin(turn) * wide * 0.9f + 3, 0.75f * fade);
                    }
                    ShadeMurk(o, t, 0, 0.1f, 0.45f, life, wide * 0.72f, 12, seed, 0, 0, 0.7f);
                    for (int i = 0; i < 4; i++)
                    {
                        float turn = Rnd(seed, i, 332) * 360, far = wide * (0.2f + 0.6f * Rnd(seed, i, 333));
                        ShadeCut(o, t, i * 0.05f, Cos(turn) * far, Body + Sin(turn) * far, Rnd(seed, i, 334) * 360, 16, 100, 0.16f);
                    }
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Knife, 9, 1, 0, Body, 1 - U(t, 0.04f, 0.1f));
                    return life;
                }
                default: return 0;
            }
        }

        // A knife in flight (a W2 shot: SkillFx.Shot has to hand it here): the blade point first, a thread of
        // shadow behind it and a spark of light on its edge now and then.
        static void ShadeShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "fan_of_knives") return;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            Put(o, FxShape.Streak, Dusk, 16, 2, -dx * 9, -dy * 9, 0.8f, face);
            Put(o, FxShape.Streak, Dusk, 8, 1, -dx * 20, -dy * 20, 0.45f, face);
            Put(o, FxShape.Blade, Knife, 10, 0, 0, 0, 1, face);
            if (((int)(t * 20) + c.Seed) % 3 == 0) Put(o, FxShape.Glint, Knife, 5, 0, dx * 3, dy * 3);
        }

        static void ShadeLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "stealth":
                {
                    // Hidden: the shadow underfoot grown wide, smoke turning slowly low round the feet, a mote
                    // lifting off now and then. Quiet: the body itself is drawn thin by the view.
                    Put(o, FxShape.Shadow, FxRamp.Smoke, 18, 0, 0, 0, 0.5f + 0.1f * (float)Math.Sin(t * 5), 0, true);
                    Put(o, FxShape.Broken, Dusk, 22, SkillFxArt.BrokenFrame(1, 3, (int)(t * 4)), 0, 0, 0.5f, 0, true);
                    for (int i = 0; i < 3; i++)
                    {
                        float turn = t * 80 + i * 120;
                        Put(o, FxShape.Lump, Dusk, 8, (3 + (i & 1)) * 4 + ((i + (int)(t * 3)) & 3), Cos(turn) * 9, 2 + Sin(turn) * 4, 0.45f + 0.15f * Sin(turn));
                    }
                    float beat = Frac(t / 0.7f);
                    Put(o, FxShape.Dot, Dusk, 1, 2, Cos((int)(t / 0.7f) * 137f) * 8, 3 + 16 * beat, 0.8f * (1 - beat));
                    return;
                }
                case "poison_coat":
                {
                    // The blade wet: a green gleam at the hand the way faced and a drop falling from it, again and again.
                    float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
                    float hx = dx * 9, hy = Body + dy * 9 - 1, beat = Frac(t / 0.55f);
                    Put(o, FxShape.Lump, Venom, 4, 1 * 4 + ((int)(t * 6) & 3), hx, hy, 0.75f + 0.2f * (float)Math.Sin(t * 8));
                    Put(o, FxShape.Dot, Venom, beat < 0.5f ? 2 : 1, 2, hx, hy - 2 - 9 * beat * beat, 1 - beat);
                    if (beat > 0.8f) Put(o, FxShape.Dot, Venom, 1, 1, hx - 2, hy - 10, 0.6f);
                    return;
                }
            }
        }
    }
}
