using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The druid's skills (Docs/ClassW2/druid.md): leaves, vines, roots and claws in the leaf green (FxRamp.Leaf), with
    // each form's own colour beside it — a wolf's silver, a bear's dust, a treant's bark and gold, a dragon's fire.
    // The pieces that grow and claw are FxShape.Sprig (SkillFxArt.Druid). DruidBorrowed is what each skill borrowed
    // before these were drawn; SkillFx.Rogue.cs's Lender still reads it for a skill not named in LeafOwn.
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> DruidBorrowed = new Dictionary<string, string>
        {
            ["thorn_vine"] = "ice_field",
            ["wolf_form"] = "berserk_whirl",
            ["bear_form"] = "taunt",
            ["regrowth_rain"] = "life_spring",
            ["claw"] = "counter_strike",
            ["maul"] = "ground_slam",
            ["entangling_roots"] = "rime_ring",
            ["pack_howl"] = "war_cry",
            ["pack_hunt"] = "beast_call",
            ["thick_hide"] = "iron_skin",
            ["nature_wrath"] = "thunderfall",
            ["ancient_treant"] = "bulwark",
            ["dragon_awakening"] = "phoenix_descent",
        };

        // ---- this class's own effects (SkillFx.W2.cs): a skill named here is drawn below and no longer borrows ----

        static readonly HashSet<string> LeafOwn = new HashSet<string>
        {
            "thorn_vine", "wolf_form", "bear_form", "regrowth_rain", "claw", "maul", "entangling_roots", "pack_howl", "pack_hunt", "thick_hide", "nature_wrath",
            "ancient_treant", "dragon_awakening",
        };

        // Buffs and stances whose cue stays while they run.
        static bool LeafLoops(string skill) => skill == "pack_howl" || skill == "thick_hide";

        // Skills that are no projectile and still strike away from the caster (the host says where): the two fields
        // (a burst each beat, World.ZoneBeat) and the roots at the aimed spot.
        static bool LeafStrikesElsewhere(string skill) => skill == "thorn_vine" || skill == "entangling_roots" || skill == "nature_wrath";

        static void Sprig(List<FxStamp> o, FxRamp ramp, int size, int frame, float x, float y, float alpha = 1, float angle = 0, bool ground = false) =>
            Put(o, FxShape.Sprig, ramp, size, frame, x, y, alpha, angle, ground);

        // Leaves turning round a body on a flattened ring, from one radius to another, lifting as they go.
        static void Swirl(List<FxStamp> o, FxRamp ramp, float t, float from, float to, int count, float r0, float r1, float turns, int seed, int size = 8, float cy = Body,
            float rise = 0, float cx = 0)
        {
            if (!In(t, from, to)) return;
            float u = (t - from) / (to - from);
            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.6f * Rnd(seed, i, 21)) / count * 360 + turns * 360 * u;
                float r = (r0 + (r1 - r0) * u) * (0.8f + 0.4f * Rnd(seed, i, 22));
                float alpha = Math.Min(1, 0.4f + 4 * u) * Math.Min(1, 3 * (1 - u));
                Sprig(o, ramp, size, SkillFxArt.SprigLeaf + (i & 1), cx + Cos(angle) * r, cy + Sin(angle) * r * 0.55f + rise * u + 3 * Rnd(seed, i, 23), alpha,
                    angle + (turns < 0 ? -90 : 90));
            }
        }

        // Roots out of the ground on a ring: each grows fast one after another, stands, and sinks back at the end.
        // lean tips them toward the middle (or away, when negative).
        static void Roots(List<FxStamp> o, float t, float from, float until, int count, float radius, float tall, int seed, float lean = 20, float cx = 0, float cy = 0)
        {
            if (!In(t, from, until)) return;
            for (int i = 0; i < count; i++)
            {
                float start = from + 0.025f * i * (6f / count) + 0.04f * Rnd(seed, i, 24);
                float grown = Out(U(t, start, start + 0.16f)) * (1 - U(t, until - 0.2f, until));
                int length = 2 * (int)Math.Round(tall * (0.75f + 0.5f * Rnd(seed, i, 25)) * grown / 2);
                if (length < 4) continue;
                float around = (i + 0.5f * Rnd(seed, i, 26)) / count * 360;
                float x = cx + Cos(around) * radius, y = cy + Sin(around) * radius * 0.6f;
                float angle = 90 + lean * Cos(around) + 8 * (Rnd(seed, i, 27) - 0.5f);
                Sprig(o, FxRamp.Leaf, length, SkillFxArt.SprigRoot + (i & 3), x + Cos(angle) * length / 2f, y + Sin(angle) * length / 2f, 1, angle);
            }
        }

        // Waves of sound running out over the floor: thin rings one after another, each slower than a blast's.
        static void Waves(List<FxStamp> o, FxRamp ramp, float t, float from, int count, float gap, float radius, float life = 0.5f, float cy = 0, bool ground = true)
        {
            for (int k = 0; k < count; k++)
            {
                float start = from + k * gap;
                if (!In(t, start, start + life)) continue;
                float u = (t - start) / life;
                Put(o, FxShape.Edge, ramp, SkillFxArt.Even(2 * radius * (0.15f + 0.85f * Out(u))), u < 0.5f ? 2 : 1, 0, cy, 0.9f * (1 - u * u), 0, ground);
            }
        }

        // A shift of form: leaves close in round the body turning, burst, and drift down after; a ring in the form's
        // own colour. scale is how big the beast is.
        static void Shift(List<FxStamp> o, float t, int seed, FxRamp own, float scale, float burst, float life, FxRamp leaves = FxRamp.Leaf)
        {
            int count = (int)(8 * scale);
            Swirl(o, leaves, t, 0, burst + 0.04f, count, 22 * scale, 5, 1.25f, seed, 8, Body, 5);
            if (t < burst) FxLayers.Light(o, leaves, 26 * scale, 0.25f + 0.4f * t / burst, 0, Body);
            else FxLayers.Light(o, own, 34 * scale, 0.7f * (1 - U(t, burst, burst + 0.3f)), 0, Body);
            if (In(t, burst, burst + 0.09f)) Put(o, FxShape.Glint, leaves, (int)(15 * scale), 2, 0, Body);
            Ring(o, leaves, t, burst, 18 * scale, 2, ground: true);
            Ring(o, own, t, burst + 0.04f, 12 * scale, 1, cy: Body);
            Fly(o, FxShape.Sprig, leaves, 8, SkillFxArt.SprigLeaf, (int)(10 * scale), t, burst, 0.42f, 4, 30 * scale, seed + 3, hop: 9, cy: Body, aimed: true);
            // The last leaves drift down until the end.
            Float(o, FxShape.Sprig, leaves, 6, SkillFxArt.SprigLeaf + 1, 5, t, burst, life + 0.1f, 16 * scale, -8, seed + 5, 0, Body + 12);
        }

        static float LeafCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            const float A = Lead;
            switch (skill)
            {
                case "thorn_vine":
                {
                    // A seed flicked from the hand: a short vine lashes out the way it is thrown.
                    Gather(o, FxRamp.Leaf, t, A, 12, 5, seed);
                    if (In(t, A, 0.38f))
                    {
                        float u = U(t, A, 0.34f);
                        int length = SkillFxArt.Step4(8 + 20 * Out(u));
                        float reach = 6 + length / 2f;
                        Sprig(o, FxRamp.Leaf, length, SkillFxArt.SprigVine + ((int)(t * 20) & 1), dx * reach, Body + dy * reach, 1 - 0.7f * u * u, face);
                        Put(o, FxShape.Glint, FxRamp.Leaf, 5, 1, dx * (8 + length), Body + dy * (8 + length), 1 - u);
                    }
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 6, SkillFxArt.SprigLeaf, 5, t, A, 0.3f, 6, 28, seed, hop: 4, cy: Body, aimed: true, cone: 60, toward: face);
                    return 0.42f;
                }
                case "wolf_form":
                {
                    // Lean and quick: silver wind off the body and a wolf's print where it lands.
                    const float B = 0.26f;
                    Shift(o, t, seed, FxRamp.Steel, 1, B, 0.72f);
                    Fly(o, FxShape.Streak, FxRamp.Steel, 7, 1, 7, t, B, 0.3f, 8, 36, seed + 1, cy: Body, aimed: true);
                    if (In(t, B, 0.72f)) Sprig(o, FxRamp.Steel, 12, SkillFxArt.SprigPaw, 0, -1, 0.8f * (1 - U(t, 0.5f, 0.72f)), 0, true);
                    for (int k = 0; k < 2; k++)
                        if (In(t, B, B + 0.22f)) Put(o, FxShape.Glint, FxRamp.Leaf, 5, 1, k == 0 ? -3 : 3, Body + 5, 1 - U(t, B + 0.1f, B + 0.22f));
                    return 0.72f;
                }
                case "bear_form":
                {
                    // Heavy: the floor takes the weight — a dull shock, rocks, dust and a clawed print.
                    const float B = 0.34f;
                    Shift(o, t, seed, FxRamp.Dust, 1.35f, B, 0.86f);
                    FxLayers.Shock(o, FxRamp.Dust, t, B, 26, 0, 0, 0.34f, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 5, t, B, 20, seed + 6);
                    Puffs(o, FxRamp.Dust, 6, t, B, B + 0.4f, 6, 24, seed + 7, 8, cy: 1);
                    if (In(t, B, 0.86f)) Sprig(o, FxRamp.Dust, 18, SkillFxArt.SprigPaw + 1, 0, -1, 0.9f * (1 - U(t, 0.6f, 0.86f)), 0, true);
                    return 0.86f;
                }
                case "regrowth_rain":
                {
                    // Green rain over the whole field: drops fall one after another and ring where they land, the
                    // field's edge shows in broken arcs and little crosses of healing lift off the ground.
                    const float Life = 1.38f;
                    float field = Math.Min(R, 78);
                    Ring(o, FxRamp.Leaf, t, 0, field, 2, 0.16f, 0.4f, ground: true);
                    Put(o, FxShape.Broken, FxRamp.Leaf, SkillFxArt.Even(2 * field), SkillFxArt.BrokenFrame(1, 8, (int)(t * 5)), 0, 0,
                        0.45f * Math.Min(1, t / 0.2f) * (1 - U(t, Life - 0.3f, Life)), 0, true);
                    FxLayers.Light(o, FxRamp.Leaf, field * 0.7f, 0.4f * (1 - U(t, Life - 0.5f, Life)));
                    for (int i = 0; i < 30; i++)
                    {
                        float start = 1.05f * Rnd(seed, i, 31), u = (t - start) / 0.2f;
                        if (u < 0 || u >= 2.4f) continue;
                        float around = Rnd(seed, i, 32) * 360, far = field * 0.92f * (float)Math.Sqrt(Rnd(seed, i, 33));
                        float x = Cos(around) * far, y = Sin(around) * far * 0.7f;
                        if (u < 1) Put(o, FxShape.Streak, FxRamp.Leaf, 7, 1, x, y + 3 + 46 * (1 - u), 0.95f, -90);
                        else Put(o, FxShape.Edge, FxRamp.Leaf, SkillFxArt.Even(4 + 5 * (u - 1)), 1, x, y, 1 - (u - 1) / 1.4f, 0, true);
                    }
                    Float(o, FxShape.Plus, FxRamp.Heal, 3, 0, 8, t, 0.15f, Life + 0.1f, field * 0.6f, 16, seed + 2, 0, 2);
                    Float(o, FxShape.Sprig, FxRamp.Leaf, 6, SkillFxArt.SprigLeaf, 5, t, 0.3f, Life + 0.1f, field * 0.5f, 10, seed + 3, 0, 2);
                    return Life;
                }
                case "claw":
                {
                    // Three claws rake across the front, one after another, slanting through the way faced.
                    float reach = Math.Max(14, R * 0.55f);
                    float cx = dx * reach, cy = Body + dy * reach;
                    float slant = face - 62;
                    float px = -Sin(slant), py = Cos(slant);
                    int full = SkillFxArt.Step4(Math.Max(20, R * 0.95f));
                    for (int k = 0; k < 3; k++)
                    {
                        float start = A + k * 0.03f;
                        if (!In(t, start, start + 0.2f)) continue;
                        float u = (t - start) / 0.2f;
                        int length = u < 0.25f ? Math.Max(8, full / 2) : full;
                        float slide = (u - 0.5f) * 6, off = (k - 1) * 6;
                        Sprig(o, FxRamp.Leaf, length, SkillFxArt.SprigSlash, cx + px * off + Cos(slant) * slide, cy + py * off + Sin(slant) * slide, u < 0.55f ? 1 : 1 - (u - 0.55f) / 0.45f, slant);
                    }
                    FxLayers.Light(o, FxRamp.Leaf, 22, 0.5f * (1 - U(t, A, 0.3f)), cx, cy);
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 5, SkillFxArt.SprigLeaf, 5, t, A + 0.04f, 0.26f, 4, 20, seed, hop: 4, cx: cx, cy: cy, aimed: true, cone: 120, toward: slant);
                    if (t < A) Put(o, FxShape.Glint, FxRamp.Leaf, 5, 0, dx * 8, Body + dy * 8 + 6, 0.4f + 6 * t);
                    return 0.36f;
                }
                case "maul":
                {
                    // The bear's paw comes down: its shape drops, then a clawed print in the floor, three deep cuts,
                    // a shock of dust and rocks.
                    const float B = 0.16f;
                    float fx = dx * 8, fy = dy * 8;
                    if (t < B) Sprig(o, FxRamp.Dust, 20, SkillFxArt.SprigPaw + 1, fx, fy + Body + 34 * (1 - t / B) * (1 - t / B), 0.5f + 0.5f * t / B);
                    if (In(t, B, 0.62f))
                    {
                        Sprig(o, FxRamp.Dust, 24, SkillFxArt.SprigPaw + 1, fx, fy, 0.95f * (1 - U(t, 0.4f, 0.62f)), 0, true);
                        for (int k = 0; k < 3; k++)
                        {
                            float u = U(t, B, B + 0.24f);
                            if (u >= 1) continue;
                            Sprig(o, FxRamp.Leaf, 24, SkillFxArt.SprigSlash + 1, fx + (k - 1) * 8, fy + Body + 4 - 8 * u, 1 - u * u, -90 + (k - 1) * 9);
                        }
                    }
                    FxLayers.Shock(o, FxRamp.Dust, t, B, R, 0, 0, 0.34f, true);
                    Ring(o, FxRamp.Leaf, t, B, R, 2, ground: true);
                    FxLayers.Rubble(o, FxRamp.Dust, 6, t, B, R * 0.55f, seed, fx, fy);
                    Puffs(o, FxRamp.Dust, 7, t, B, B + 0.42f, 6, R * 0.7f, seed + 1, 8, cx: fx, cy: fy + 1);
                    FxLayers.Light(o, FxRamp.Leaf, R * 0.8f, 0.6f * (1 - U(t, B, B + 0.25f)) * (t >= B ? 1 : 0), fx, fy);
                    return 0.62f;
                }
                case "entangling_roots":
                {
                    // A hand to the ground: a green crack runs the way they aim; the roots come up where it lands (Hit).
                    Gather(o, FxRamp.Leaf, t, A, 14, 6, seed, 0, 2);
                    if (In(t, A, 0.4f))
                    {
                        float u = U(t, A, 0.24f);
                        int length = SkillFxArt.Step4(8 + 24 * Out(u));
                        Put(o, FxShape.Crack, FxRamp.Leaf, length, seed & 3, dx * (4 + length / 2f), dy * (4 + length / 2f), 1 - U(t, 0.26f, 0.4f), face, true);
                    }
                    Ring(o, FxRamp.Leaf, t, A, 10, 1, ground: true);
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 5, SkillFxArt.SprigLeaf, 4, t, A, 0.28f, 3, 14, seed, hop: 6, cy: 2);
                    return 0.4f;
                }
                case "pack_howl":
                {
                    // The howl: arcs of sound leave the raised head, rings run out over the floor to the pack.
                    const float Life = 0.95f;
                    float field = Math.Min(R, 78);
                    for (int k = 0; k < 3; k++)
                    {
                        float start = A + k * 0.13f;
                        if (!In(t, start, start + 0.42f)) continue;
                        float u = (t - start) / 0.42f;
                        Put(o, FxShape.Crescent, FxRamp.Steel, 2 * (int)(3 + 9 * Out(u)), 80, 0, Body + 8 + 14 * Out(u), 1 - u * u, 90);
                    }
                    Gather(o, FxRamp.Leaf, t, A, 16, 6, seed, 0, Body + 6);
                    Waves(o, FxRamp.Leaf, t, A, 3, 0.17f, field);
                    FxLayers.Light(o, FxRamp.Leaf, 40, 0.45f * (1 - U(t, 0.4f, Life)));
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 6, SkillFxArt.SprigLeaf, 6, t, A, 0.5f, 6, 34, seed, hop: 6, cy: Body, aimed: true);
                    if (In(t, A, Life)) Sprig(o, FxRamp.Leaf, 10, SkillFxArt.SprigPaw, 0, -1, 0.8f * (1 - U(t, 0.86f, Life)), 0, true);
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 5, SkillFxArt.SprigLeaf, 6, t, 0.45f, 0.5f, 10, 30, seed + 7, hop: 5, cy: Body, aimed: true);
                    return Life;
                }
                case "pack_hunt":
                {
                    // The pack is called: prints run out from the caller three ways, a turning ring where they stand.
                    const float Life = 0.75f;
                    Put(o, FxShape.Broken, FxRamp.Leaf, 30, SkillFxArt.BrokenFrame(2, 5, (int)(t * 12)), 0, 0, Math.Min(1, 0.4f + t / 0.1f) * (1 - U(t, 0.5f, Life)), 0, true);
                    for (int trail = 0; trail < 3; trail++)
                    {
                        float way = face + (trail - 1) * 42;
                        for (int k = 0; k < 4; k++)
                        {
                            float start = A + k * 0.07f + trail * 0.02f;
                            if (!In(t, start, start + 0.36f)) continue;
                            float far = 12 + k * 10, side = (k & 1) == 0 ? 2.5f : -2.5f;
                            float x = Cos(way) * far - Sin(way) * side, y = Sin(way) * far * 0.8f + Cos(way) * side;
                            Sprig(o, k == 3 ? FxRamp.Steel : FxRamp.Leaf, 8, SkillFxArt.SprigPaw, x, y, 0.9f * (1 - U(t, start + 0.15f, start + 0.36f)), way - 90, true);
                        }
                    }
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 6, SkillFxArt.SprigLeaf, 7, t, A, 0.4f, 4, 26, seed, hop: 8, cy: Body, aimed: true);
                    if (In(t, A, A + 0.36f)) Put(o, FxShape.Crescent, FxRamp.Steel, 2 * (int)(3 + 6 * Out(U(t, A, A + 0.36f))), 70, 0, Body + 10 + 8 * U(t, A, A + 0.36f), 1 - U(t, A + 0.1f, A + 0.36f), 90);
                    FxLayers.Light(o, FxRamp.Leaf, 30, 0.45f * (1 - U(t, A, 0.5f)));
                    return Life;
                }
                case "thick_hide":
                {
                    // Bark closes over the body: plates fly in, a hard edge snaps shut and a gleam runs up it.
                    const float B = 0.24f, Life = 0.62f;
                    if (t < B)
                    {
                        float u = t / B;
                        for (int i = 0; i < 6; i++)
                        {
                            float around = i * 60 + 20;
                            float far = 24 - 16 * u * u;
                            Put(o, FxShape.Chunk, FxRamp.Dust, 6 + 2 * (i & 1), 4 + (i & 3), Cos(around) * far, Body + Sin(around) * far * 0.8f, 0.6f + 0.4f * u);
                        }
                    }
                    else
                    {
                        float u = U(t, B, Life);
                        Put(o, FxShape.Edge, FxRamp.Dust, 26, u < 0.4f ? 3 : 2, 0, Body, 1 - u * u);
                        Put(o, FxShape.Edge, FxRamp.Leaf, 32, u < 0.3f ? 2 : 1, 0, Body, 1 - u * u * u);
                        Put(o, FxShape.Glint, FxRamp.Leaf, 13, 1, -5 + 10 * u, Body - 6 + 16 * u, 1 - u * u);
                        Ring(o, FxRamp.Leaf, t, B, 16, 1, ground: true);
                    }
                    Puffs(o, FxRamp.Dust, 4, t, B, B + 0.3f, 4, 14, seed, 6, cy: 1);
                    FxLayers.Light(o, FxRamp.Leaf, 24, 0.5f * (1 - U(t, B, Life)) * (t >= B ? 1 : 0.4f), 0, Body);
                    Float(o, FxShape.Sprig, FxRamp.Leaf, 5, SkillFxArt.SprigLeaf, 3, t, B, Life + 0.1f, 10, 10, seed + 1, 0, Body);
                    return Life;
                }
                case "nature_wrath":
                {
                    // Arms up: leaves rush in and a green column goes up; the storm itself is over the field (Hit).
                    const float Life = 0.55f;
                    Gather(o, FxRamp.Leaf, t, A, 26, 10, seed);
                    Swirl(o, FxRamp.Leaf, t, 0, A + 0.08f, 8, 26, 6, 0.8f, seed, 8);
                    if (In(t, A, Life))
                    {
                        float u = U(t, A, Life);
                        for (int k = 0; k < 4; k++)
                            Put(o, FxShape.Streak, FxRamp.Leaf, 12, 2, (k - 1.5f) * 5, Body + 6 + (30 + 8 * k) * Out(u), 1 - u * u, 90);
                        Put(o, FxShape.Glint, FxRamp.Leaf, 13, 2, 0, Body + 12, 1 - u);
                    }
                    Ring(o, FxRamp.Leaf, t, A, 22, 2, ground: true);
                    FxLayers.Light(o, FxRamp.Leaf, 40, 0.3f + 0.5f * (1 - U(t, A, Life)), 0, Body);
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 8, SkillFxArt.SprigLeaf, 8, t, A, 0.4f, 6, 34, seed + 2, hop: 14, cy: Body, aimed: true);
                    return Life;
                }
                case "ancient_treant":
                {
                    // The old tree: leaves wind in, then roots tear up round the caster and stand, a crown of leaves
                    // goes up and out, gold motes in the green light.
                    const float B = 0.4f, Life = 1.36f;
                    float field = Math.Min(R, 78);
                    Gather(o, FxRamp.Leaf, t, 0.25f, 36, 10, seed);
                    Swirl(o, FxRamp.Leaf, t, 0, B + 0.05f, 12, 36, 8, 1.5f, seed, 10, Body, 10);
                    Roots(o, t, B, Life, 10, 24, 30, seed + 1, -14);
                    FxLayers.Shock(o, FxRamp.Leaf, t, B, field, 0, 0, 0.42f, true);
                    Ring(o, FxRamp.Gold, t, B + 0.05f, 30, 2, cy: Body);
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 10, SkillFxArt.SprigLeaf, 16, t, B, 0.7f, 6, 62, seed + 5, hop: 22, cy: Body + 14, aimed: true);
                    FxLayers.Rubble(o, FxRamp.Dust, 6, t, B, 30, seed + 6);
                    Puffs(o, FxRamp.Dust, 6, t, B, B + 0.45f, 10, 34, seed + 9, 8, cy: 1);
                    Float(o, FxShape.Sprig, FxRamp.Leaf, 8, SkillFxArt.SprigLeaf + 1, 9, t, B, Life + 0.15f, 24, 42, seed + 7, 0, 4);
                    Float(o, FxShape.Glint, FxRamp.Gold, 5, 1, 6, t, B, Life + 0.15f, 28, 26, seed + 8, 0, 6);
                    if (In(t, B, B + 0.1f)) Put(o, FxShape.Glint, FxRamp.Gold, 21, 2, 0, Body + 6);
                    if (t < B) FxLayers.Light(o, FxRamp.Leaf, 44, 0.3f + 0.4f * t / B, 0, Body);
                    else
                    {
                        FxLayers.Light(o, FxRamp.Leaf, 72, 0.8f * (1 - U(t, B + 0.3f, Life)), 0, Body);
                        FxLayers.Light(o, FxRamp.Gold, 30, 0.7f * (1 - U(t, B, B + 0.3f)), 0, Body + 8);
                    }
                    return Life;
                }
                case "dragon_awakening":
                {
                    // The dragon wakes: burning leaves wind in, then fire bursts from the body, two wings of flame
                    // unfold to either side, a ring of flames runs out and the roar follows in rings.
                    const float B = 0.4f, Life = 1.36f;
                    Gather(o, FxRamp.Fire, t, 0.3f, 40, 10, seed);
                    Swirl(o, FxRamp.Fire, t, 0, B + 0.05f, 10, 32, 6, 1.5f, seed, 8, Body, 8);
                    FxLayers.Ball(o, FxRamp.Fire, t, B, R * 0.55f, 0, 0, Body);
                    FxLayers.Shock(o, FxRamp.Fire, t, B, R, 0, 0, 0.36f, true);
                    if (In(t, B, B + 0.6f))
                    {
                        float u = U(t, B, B + 0.6f);
                        int wing = 2 * (int)(8 + 9 * Out(U(u, 0, 0.5f)));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Put(o, FxShape.Crescent, FxRamp.Fire, wing, 110, side * (6 + 10 * Out(u)), Body + 12 + 4 * u, 1 - u * u, side < 0 ? 140 : 40);
                            Put(o, FxShape.Crescent, FxRamp.Fire, Math.Max(6, wing - 8), 90, side * (4 + 8 * Out(u)), Body + 8 + 3 * u, 0.8f * (1 - u * u), side < 0 ? 160 : 20);
                        }
                    }
                    if (In(t, B, Life))
                    {
                        float u = U(t, B, B + 0.5f), fade = 1 - U(t, Life - 0.35f, Life);
                        for (int i = 0; i < 9; i++)
                        {
                            float around = i * 40 + 10;
                            float far = R * 0.75f * (0.3f + 0.7f * Out(u));
                            Put(o, FxShape.Flame, FxRamp.Fire, 10 + (i & 1) * 3, ((int)(t * 12) + i) & 3, Cos(around) * far, Sin(around) * far * 0.7f + 5, fade);
                        }
                    }
                    Waves(o, FxRamp.Fire, t, B + 0.12f, 2, 0.2f, R * 1.1f, 0.5f);
                    FxLayers.Embers(o, FxRamp.Fire, 12, t, B, R, seed + 2, 0, Body);
                    Float(o, FxShape.Sprig, FxRamp.Leaf, 8, SkillFxArt.SprigLeaf, 7, t, B, Life + 0.15f, 22, 36, seed + 3, 0, 4);
                    FxLayers.Scorch(o, t, B + 0.1f, Life, R * 0.5f, seed);
                    if (t < B) FxLayers.Light(o, FxRamp.Fire, 40, 0.3f + 0.4f * t / B, 0, Body);
                    else FxLayers.Light(o, FxRamp.Fire, R * 1.2f, 0.9f * (1 - U(t, B + 0.3f, Life)), 0, Body);
                    return Life;
                }
                default: return 0;
            }
        }

        static float LeafHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "thorn_vine":
                {
                    // Each beat of the patch: thorned vines whip up round it and fall back, thorns glint.
                    const float Life = 0.46f;
                    float u = t / Life;
                    Put(o, FxShape.Edge, FxRamp.Leaf, SkillFxArt.Even(2 * R), 1, 0, 0, 0.7f * (1 - u), 0, true);
                    for (int i = 0; i < 5; i++)
                    {
                        float around = (i + 0.5f * Rnd(seed, i, 41)) / 5 * 360;
                        float grown = (float)Math.Sin(Math.PI * Math.Min(1, u * 1.15f));
                        int length = SkillFxArt.Step4(6 + 14 * grown);
                        float x = Cos(around) * R * 0.6f, y = Sin(around) * R * 0.45f;
                        float angle = 90 - 28 * Cos(around) + 10 * (float)Math.Sin(t * 14 + i);
                        Sprig(o, FxRamp.Leaf, length, SkillFxArt.SprigVine + (i & 3), x + Cos(angle) * length / 2f, y + Sin(angle) * length / 2f, 1 - u * u * u, angle);
                        if (In(u, 0.3f, 0.6f)) Put(o, FxShape.Dot, FxRamp.Leaf, 2, 3, x + Cos(angle) * length, y + Sin(angle) * length);
                    }
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 5, SkillFxArt.SprigLeaf, 3, t, 0, 0.36f, 2, R * 0.8f, seed, hop: 8, cy: 2);
                    FxLayers.Light(o, FxRamp.Leaf, R, 0.3f * (1 - u));
                    return Life;
                }
                case "entangling_roots":
                {
                    // Roots break the floor all round and close over what stands there, hold, and sink back.
                    const float Life = 1.2f;
                    Ring(o, FxRamp.Leaf, t, 0, R, 2, ground: true);
                    Put(o, FxShape.Broken, FxRamp.Leaf, SkillFxArt.Even(2 * R), SkillFxArt.BrokenFrame(1, 6, seed & 7), 0, 0, 0.5f * (1 - U(t, Life - 0.3f, Life)), 0, true);
                    Roots(o, t, 0, Life, 9, R * 0.82f, R * 0.6f, seed, 30);
                    Roots(o, t, 0.06f, Life - 0.05f, 4, R * 0.36f, R * 0.4f, seed + 1, 18);
                    Puffs(o, FxRamp.Dust, 6, t, 0, 0.35f, R * 0.4f, R * 0.9f, seed + 2, 7, cy: 1);
                    FxLayers.Rubble(o, FxRamp.Dust, 4, t, 0, R * 0.6f, seed + 3);
                    Fly(o, FxShape.Sprig, FxRamp.Leaf, 6, SkillFxArt.SprigLeaf, 6, t, 0.05f, 0.4f, 4, R * 0.9f, seed + 4, hop: 10, cy: 3, aimed: true);
                    FxLayers.Light(o, FxRamp.Leaf, R, 0.55f * (1 - U(t, 0.1f, 0.6f)));
                    return Life;
                }
                case "nature_wrath":
                {
                    // Each beat of the storm: leaves wheel round the whole field, vines whip up through it and
                    // thorns stand out of the floor.
                    const float Life = 0.5f;
                    float field = Math.Min(R, 78);
                    float u = t / Life;
                    FxLayers.Shock(o, FxRamp.Leaf, t, 0, field * 0.8f, 0, 0, 0.3f, true);
                    Swirl(o, FxRamp.Leaf, t, 0, Life, 12, field * 0.85f, field * 0.7f, 0.4f, seed & 3, 9, 6);
                    for (int i = 0; i < 6; i++)
                    {
                        float start = 0.03f * i, grown = (float)Math.Sin(Math.PI * U(t, start, start + 0.36f));
                        if (grown <= 0.05f) continue;
                        float around = Rnd(seed, i, 42) * 360, far = field * 0.7f * (float)Math.Sqrt(Rnd(seed, i, 43));
                        float x = Cos(around) * far, y = Sin(around) * far * 0.7f;
                        float angle = 90 + 20 * (float)Math.Sin(t * 12 + i * 2);
                        if ((i & 1) == 0)
                        {
                            int length = SkillFxArt.Step4(8 + 20 * grown);
                            Sprig(o, FxRamp.Leaf, length, SkillFxArt.SprigVine + (i & 3), x + Cos(angle) * length / 2f, y + Sin(angle) * length / 2f, 1, angle);
                        }
                        else
                        {
                            int length = 2 * (int)(3 + 5 * grown);
                            Put(o, FxShape.Shard, FxRamp.Leaf, length, 1, x, y + length / 2f, 1, 90);
                        }
                    }
                    if (u < 0.3f) Put(o, FxShape.Glint, FxRamp.Leaf, 9, 1, 0, 6, 1 - u / 0.3f);
                    FxLayers.Light(o, FxRamp.Leaf, field, 0.35f * (1 - u));
                    return Life;
                }
                default: return 0;
            }
        }

        static void LeafLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "pack_howl":
                {
                    // The pack's mark: a print under the feet breathing, two leaves circling low.
                    Sprig(o, FxRamp.Leaf, 10, SkillFxArt.SprigPaw, 0, -1, 0.4f + 0.15f * (float)Math.Sin(t * 5), 0, true);
                    for (int i = 0; i < 2; i++)
                    {
                        float around = t * 160 + i * 180;
                        Sprig(o, FxRamp.Leaf, 6, SkillFxArt.SprigLeaf + i, Cos(around) * 13, 3 + Sin(around) * 6, 0.85f, around + 90);
                    }
                    break;
                }
                case "thick_hide":
                {
                    // Bark: a broken ring of bark brown turning slowly at the feet, a gleam up the body now and then.
                    Put(o, FxShape.Broken, FxRamp.Dust, 22, SkillFxArt.BrokenFrame(2, 6, (int)(t * 3)), 0, 0, 0.7f, 0, true);
                    Put(o, FxShape.Broken, FxRamp.Leaf, 26, SkillFxArt.BrokenFrame(1, 4, 7 - ((int)(t * 3) & 7)), 0, 0, 0.5f, 0, true);
                    float beat = Frac(t / 1.1f);
                    if (beat < 0.3f) Put(o, FxShape.Glint, FxRamp.Leaf, 7, 1, -4 + 8 * beat / 0.3f, Body - 5 + 14 * beat / 0.3f, 1 - beat / 0.3f);
                    break;
                }
            }
        }
    }
}
