using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The effects of the full kits (2026-12: the warrior's test finisher, the fire mage's, the storm caller's and the
    // cryomancer's skills beyond the first six of each). Same rules as the rest of SkillFx: a short gathering, the blow,
    // what is left; nothing keeps state. A zone's effect is cast where the caster stands (WorldView.ShowSkillFx), so
    // those draw the sending of it (a thrown seed, a called cloud), toward Dir; what lies on the floor after is the
    // zone's own picture. A reach wider than one ring picture (160 pixels across) is marked with strokes laid round it.
    static partial class SkillFx
    {
        static readonly HashSet<string> Kit = new HashSet<string>
        {
            "judgement_sword",
            "burning_ground", "ignite", "flame_shield", "fire_pillar", "combustion", "meteor_shower", "phoenix_descent",
            "static_charge", "lightning_leap", "overload", "ball_lightning", "current_chain", "lightning_rod", "static_field",
            "thunderfall", "thunder_god", "thunder_storm",
            "ice_bolt", "rime_ring", "ice_armor", "ice_field", "deep_freeze", "frost_spear", "shatter", "ice_wall", "frost_spirit",
            "chill_aura", "snowstorm", "absolute_zero", "glacier",
        };

        static bool IsKit(string skill) => Kit.Contains(skill);

        static bool KitLoops(string skill) =>
            skill == "flame_shield" || skill == "static_charge" || skill == "static_field" || skill == "ice_armor" || skill == "chill_aura";

        // The reach of the buffs whose cue shows it, in pixels (skills.csv radius plus the body's, a Loop is not told):
        // 화염 방패 1.2, 정전기장 3, 한기 3.5 tiles.
        const float ShieldReach = (1.2f + 0.35f) * 16, FieldReach = (3f + 0.35f) * 16, AuraReach = (3.5f + 0.35f) * 16;
        // 얼음벽 (World.RaiseWall): five tiles across the way, two tiles ahead.
        const float WallAhead = 2 * 16, WallStep = 16;
        // 번개 구's pulse and what 과부하 and 서리 폭발 set off round each enemy: two tiles.
        const float Pop = 2 * 16;

        // The edge of a reach: the thin ring, or for one too wide to be one picture, strokes laid round it.
        static void Reach(List<FxStamp> o, FxRamp ramp, float t, float from, float R, int thick = 2, float life = 0.34f, bool ground = false, int strokes = 20)
        {
            if (2 * R <= 160)
            {
                Ring(o, ramp, t, from, R, thick, 0.12f, life, ground: ground);
                return;
            }
            if (!In(t, from, from + life)) return;
            float k = (t - from) / life, at = R * (0.3f + 0.7f * Out(U(t, from, from + 0.12f)));
            for (int i = 0; i < strokes; i++)
            {
                float angle = (i + 0.5f) / strokes * 360;
                Put(o, FxShape.Streak, ramp, 12, k < 0.5f ? Math.Min(3, thick) : 1, Cos(angle) * at, Sin(angle) * at, k < 0.5f ? 1 : 1 - (k - 0.5f) / 0.5f, angle + 90, ground);
            }
        }

        // A place inside the reach for the i-th of a skill's marks (where an enemy might stand), the same every frame.
        static void Spot(int seed, int i, int count, float R, out float x, out float y)
        {
            float angle = (i + 0.6f * Rnd(seed, i, 51)) / count * 360 + 20, far = R * (0.35f + 0.5f * Rnd(seed, i, 52));
            x = Cos(angle) * far;
            y = Sin(angle) * far * 0.9f;
        }

        // A thick bolt out of the sky onto a place for a tenth of a second, its star, its dim afterimage and its burn.
        static bool Strike(List<FxStamp> o, float t, float born, float x, float y, int seed, float high = 100, bool scorch = true)
        {
            float age = t - born;
            if (age < 0 || age >= 0.6f) return false;
            float top = x + (Rnd(seed, 3, 53) - 0.5f) * 24;
            if (scorch) Put(o, FxShape.Scorch, FxRamp.Smoke, 12, 4 + (seed & 3), x, y, 0.85f * (1 - U(age, 0.3f, 0.6f)), 0, true);
            if (age < 0.1f)
            {
                Zap(o, t, top, y + high, x, y, seed, true, 1, FxRamp.Bolt, true);
                Put(o, FxShape.Glint, FxRamp.Bolt, 11, 2, x, y);
            }
            else if (age < 0.2f) Put(o, FxShape.Bolt, FxRamp.Bolt, SkillFxArt.Step4(high), seed % 6, (top + x) / 2, y + high / 2, 0.45f, (float)Math.Atan2(-high, x - top) * Deg);
            FxLayers.Embers(o, FxRamp.Bolt, 3, t, born, 13, seed, x, y, life: 0.2f);
            return age < 0.08f;
        }

        static float KitCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            float hx = dx * 9, hy = Body + dy * 9;
            int seed = c.Seed, flicker = (int)(t / 0.04f);
            var m = c.Main;
            const float A = Lead;
            switch (skill)
            {
                // ---------------- warrior ----------------
                case "judgement_sword":
                {
                    // One great split runs out both ways along the blow, glowing from below, and slabs are heaved up
                    // along it over their shadows; lesser cracks branch off it, a wave of dust goes to the true reach.
                    Gather(o, FxRamp.Dust, t, A, R * 0.5f, 10, seed, cy: 2);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int j = 0; j < 3; j++)
                        {
                            float born = A + j * 0.04f, far = 14 + j * 24;
                            if (!In(t, born, 1.2f)) continue;
                            int cooled = t - born < 0.35f ? 0 : t - born < 0.75f ? 1 : 2;
                            float alpha = U(1.2f - t, 0, 0.3f), bend = (Rnd(seed, j + side + 1, 54) - 0.5f) * 6;
                            Put(o, FxShape.Crack, FxRamp.Fire, 28, SkillFxArt.SplitFrame(j + seed + side, cooled), side * dx * far - dy * bend, side * dy * far + dx * bend, alpha, face + (side < 0 ? 180 : 0), true);
                            // Branches off it, cold stone.
                            float turn = face + (side < 0 ? 180 : 0) + ((j & 1) == 0 ? 52 : -52);
                            Put(o, FxShape.Crack, FxRamp.Dust, 20, SkillFxArt.SplitFrame(j + seed, 2), side * dx * far + Cos(turn) * 12, side * dy * far + Sin(turn) * 12, alpha, turn, true);
                            // A slab thrown up where the split passes.
                            float p = (t - born) / 0.5f;
                            if (p >= 1) continue;
                            float sx = side * dx * (far + 4) - dy * (j - 1) * 5, sy = side * dy * (far + 4) + dx * (j - 1) * 5;
                            Put(o, FxShape.Shadow, FxRamp.Smoke, 6, 0, sx, sy - 1, 0.7f, 0, true);
                            Put(o, FxShape.Chunk, FxRamp.Dust, 6, 4 + ((j + side) & 3), sx, sy + 4 * (14 + 4 * j) * p * (1 - p));
                        }
                    }
                    if (In(t, A, A + 0.08f)) FxLayers.Light(o, FxRamp.Fire, R * 1.4f, 1, 0, 0, 3);
                    if (In(t, A, 0.9f)) FxLayers.Light(o, FxRamp.Fire, R * 1.2f, 0.7f * (1 - U(t, 0.4f, 0.9f)));
                    FxLayers.Ball(o, FxRamp.Dust, t, A, R * 0.3f, seed, 0, 2);
                    FxLayers.Shock(o, FxRamp.Dust, t, A, R / 1.3f, 0, 0, 0.34f, true);
                    Ring(o, m, t, A, R, 3, 0.14f, 0.4f);
                    FxLayers.Embers(o, FxRamp.Fire, 8, t, A + 0.04f, R * 0.5f, seed, life: 0.36f);
                    Fly(o, FxShape.Chunk, FxRamp.Dust, 3, 0, 8, t, A, 0.46f, 8, R * 0.9f, seed, hop: 12);
                    Puffs(o, FxRamp.Dust, 10, t, 0.3f, 1.1f, R * 0.7f, R * 0.95f, seed, 8, 0.5f);
                    return 1.2f;
                }

                // ---------------- fire mage ----------------
                case "burning_ground":
                {
                    // A seed of fire thrown down ahead: flames catch one after another along the floor the way it
                    // goes, over a line of soot, and go out behind it.
                    Gather(o, FxRamp.Fire, t, 0.06f, 12, 5, seed, hx, hy);
                    if (In(t, 0.03f, 0.14f)) Put(o, FxShape.Glint, FxRamp.Fire, 7, 1, hx, hy);
                    for (int i = 0; i < 5; i++)
                    {
                        float born = 0.06f + i * 0.045f, far = 14 + i * 9, aside = (i & 1) == 0 ? 2 : -2;
                        if (!In(t, born, born + 0.38f)) continue;
                        float u = U(t, born, born + 0.38f);
                        int size = u < 0.25f ? 6 + 2 * i / 2 : u < 0.6f ? 8 + 2 * (i / 2) : 6;
                        float x = dx * far - dy * aside, y = dy * far + dx * aside;
                        Put(o, FxShape.Scorch, FxRamp.Smoke, 12, 4 + (i & 3), x, y, 0.7f * (1 - u), 0, true);
                        Put(o, FxShape.Flame, FxRamp.Fire, size, (int)(t * 14) + i, x, y + size / 2f - 1, 1 - u * u);
                    }
                    FxLayers.Embers(o, FxRamp.Fire, 5, t, 0.08f, 18, seed, hx, hy, 60, face, 0.24f);
                    if (In(t, 0.04f, 0.5f)) FxLayers.Light(o, FxRamp.Fire, 26, 0.6f * (1 - U(t, 0.25f, 0.5f)), dx * 24, dy * 24);
                    Float(o, FxShape.Dot, FxRamp.Fire, 1, 2, 5, t, 0.25f, 0.62f, 8, 12, seed, dx * 30, dy * 30);
                    return 0.62f;
                }
                case "ignite":
                {
                    // A snap of the fingers: a thin line of fire races out to the true reach, and what is burning
                    // inside it goes off in small pops, one after another.
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, FxRamp.Fire, t < 0.06f ? 5 : 9, 2, hx, hy);
                    Gather(o, FxRamp.Fire, t, A, 16, 6, seed, hx, hy);
                    Reach(o, FxRamp.Fire, t, A, R, 1, 0.3f);
                    FxLayers.Shock(o, FxRamp.Fire, t, A, 30, life: 0.2f);
                    if (In(t, A, 0.4f)) FxLayers.Light(o, FxRamp.Fire, 40, 0.7f * (1 - U(t, 0.2f, 0.4f)), 0, Body);
                    for (int i = 0; i < 7; i++)
                    {
                        Spot(seed, i, 7, R, out float x, out float y);
                        float born = A + 0.06f + 0.5f * (float)Math.Sqrt(x * x + y * y) / R;
                        FxLayers.Ball(o, FxRamp.Fire, t, born, 9, i, x, y);
                        if (In(t, born, born + 0.06f)) Put(o, FxShape.Glint, FxRamp.Fire, 9, 1, x, y);
                        if (In(t, born, born + 0.3f)) Put(o, FxShape.Dot, FxRamp.Fire, 2, 2, x, y + 6 + 14 * U(t, born, born + 0.3f), 1 - U(t, born, born + 0.3f));
                    }
                    Float(o, FxShape.Dot, FxRamp.Fire, 1, 2, 8, t, 0.4f, 0.85f, R * 0.7f, 14, seed);
                    return 0.85f;
                }
                case "flame_shield":
                {
                    // Three arcs of fire swing in round the body and close into a guard; tongues stand a moment
                    // round what it burns.
                    Gather(o, FxRamp.Fire, t, A, 22, 6, seed);
                    if (In(t, A, 0.55f))
                    {
                        float u = U(t, A, 0.4f), alpha = t < 0.42f ? 1 : 1 - U(t, 0.42f, 0.55f);
                        int band = 2 * (int)Math.Round((22 - 9 * Out(u)) / 2);
                        for (int k = 0; k < 3; k++) Put(o, FxShape.Crescent, FxRamp.Fire, band, 90, 0, Body, alpha, k * 120 + 420 * Out(u));
                    }
                    Ring(o, FxRamp.Fire, t, 0.3f, R, 1, 0.08f, 0.3f, ground: true);
                    if (In(t, 0.3f, 0.7f))
                    {
                        float u = U(t, 0.3f, 0.7f);
                        for (int i = 0; i < 8; i++) Put(o, FxShape.Flame, FxRamp.Fire, u < 0.5f ? 6 : 4, (int)(t * 14) + i, Cos(i * 45 + 10) * R, Sin(i * 45 + 10) * R * 0.9f + 2, 1 - u);
                    }
                    FxLayers.Embers(o, FxRamp.Fire, 5, t, 0.3f, 14, seed, 0, Body, life: 0.2f);
                    if (In(t, A, 0.6f)) FxLayers.Light(o, FxRamp.Fire, 36, 0.7f * (1 - U(t, 0.35f, 0.6f)), 0, Body);
                    return 0.75f;
                }
                case "fire_pillar":
                {
                    // The hand thrown up: a ring of dashes burns under the feet and a column of sparks goes straight
                    // up from the hand, to come down where it was aimed.
                    if (In(t, 0, 0.5f)) Put(o, FxShape.Broken, FxRamp.Fire, 26, SkillFxArt.BrokenFrame(2, 6, (int)(t * 12)), 0, 0, U(t, 0, 0.08f) * (1 - U(t, 0.3f, 0.5f)), 0, true);
                    if (In(t, 0.04f, 0.16f)) Put(o, FxShape.Glint, FxRamp.Fire, 9, 1, hx, hy + 4);
                    if (In(t, 0.04f, 0.4f))
                    {
                        float u = U(t, 0.04f, 0.4f);
                        for (int i = 0; i < 6; i++)
                        {
                            float own = Frac(u * 1.6f + i / 6f), aside = (i * 5 % 6 - 2.5f) * 2.4f;
                            Put(o, FxShape.Streak, FxRamp.Fire, 8 + 4 * (i % 2), 2, hx + aside, hy + 6 + 44 * own, (1 - own) * (1 - u * u), 90);
                        }
                        Put(o, FxShape.Flame, FxRamp.Fire, 10, (int)(t * 14), hx, hy + 8, 1 - u);
                    }
                    if (In(t, 0.04f, 0.4f)) FxLayers.Light(o, FxRamp.Fire, 28, 0.65f * (1 - U(t, 0.2f, 0.4f)), hx, hy);
                    Float(o, FxShape.Dot, FxRamp.Fire, 1, 2, 6, t, 0.2f, 0.6f, 8, 20, seed, hx, hy + 6);
                    return 0.6f;
                }
                case "combustion":
                {
                    // A dart of fire to what was aimed at; it goes off there, and its fire leaps on to everything
                    // round it in small arcs, out to the true reach.
                    float far = Math.Min(R * 0.55f, 40), tx = dx * far, ty = Body + dy * far;
                    Gather(o, FxRamp.Fire, t, 0.06f, 12, 5, seed, hx, hy);
                    if (In(t, 0.04f, A + 0.04f))
                    {
                        float u = U(t, 0.04f, A + 0.04f);
                        Put(o, FxShape.Fireball, FxRamp.Fire, 6, (int)(t * 20) % 3, hx + (tx - hx) * u, hy + (ty - hy) * u, 1, face);
                    }
                    const float pop = A + 0.04f;
                    FxLayers.Ball(o, FxRamp.Fire, t, pop, 12, seed, tx, ty);
                    if (In(t, pop, pop + 0.08f)) FxLayers.Light(o, FxRamp.Fire, 40, 1, tx, ty, 3);
                    if (In(t, pop, 0.6f)) FxLayers.Light(o, FxRamp.Fire, R, 0.7f * (1 - U(t, 0.3f, 0.6f)), tx, ty);
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = i * 60 + 25 + seed % 30, born = pop + 0.03f + i * 0.02f, u = (t - born) / 0.26f;
                        float reach = R * (0.55f + 0.3f * Rnd(seed, i, 55));
                        if (u >= 0 && u < 1)
                        {
                            float e = Out(u);
                            Put(o, FxShape.Fireball, FxRamp.Fire, 4, (int)(t * 20 + i) % 3, tx + Cos(angle) * reach * e, ty + Sin(angle) * reach * e * 0.9f + 10 * (float)Math.Sin(u * Math.PI), 1, angle);
                        }
                        // Where each lands it catches.
                        float after = (t - born - 0.26f) / 0.3f;
                        if (after >= 0 && after < 1) Put(o, FxShape.Flame, FxRamp.Fire, after < 0.5f ? 8 : 6, (int)(t * 14) + i, tx + Cos(angle) * reach, ty + Sin(angle) * reach * 0.9f + 2, 1 - after);
                    }
                    Ring(o, FxRamp.Fire, t, pop, R, 1, 0.14f, 0.3f, tx, ty - Body);
                    FxLayers.Embers(o, FxRamp.Fire, 6, t, pop, 16, seed, tx, ty, life: 0.24f);
                    Puffs(o, FxRamp.Smoke, 3, t, 0.4f, 0.8f, 4, 10, seed, 6, 0.4f, tx, ty, 8);
                    return 0.8f;
                }
                case "meteor_shower":
                {
                    // The sky is called: a burning circle turns under the feet, sparks are drawn up into the dark, and
                    // the first stones cross overhead on their way down.
                    Gather(o, FxRamp.Fire, t, 0.12f, 30, 10, seed, cy: 2);
                    if (In(t, 0.06f, 1.1f))
                    {
                        float alpha = U(t, 0.06f, 0.16f) * (1 - U(t, 0.8f, 1.1f));
                        Put(o, FxShape.Rune, FxRamp.Fire, 44, (int)(t * 16) % 16, 0, 0, alpha, 0, true);
                        Put(o, FxShape.Broken, FxRamp.Fire, 54, SkillFxArt.BrokenFrame(1, 5, (int)(t * 6)), 0, 0, 0.8f * alpha, 0, true);
                    }
                    if (In(t, 0.1f, 0.7f))
                    {
                        float u = U(t, 0.1f, 0.7f);
                        for (int i = 0; i < 8; i++)
                        {
                            float own = Frac(u * 2 + i / 8f), angle = i * 45 + 20;
                            Put(o, FxShape.Streak, FxRamp.Fire, 8, 1, Cos(angle) * 20 * (1 - own * 0.5f), 2 + Sin(angle) * 10 + 60 * own * own, 1 - own, 90);
                        }
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float born = 0.3f + k * 0.16f, u = (t - born) / 0.36f;
                        if (u < 0 || u >= 1) continue;
                        float x = -34 + k * 26 + 26 * u, y = 70 - 40 * u;
                        Put(o, FxShape.Streak, FxRamp.Fire, 16, 2, x - 10, y + 15, 0.7f * (1 - u), -57);
                        Put(o, FxShape.Fireball, FxRamp.Fire, 6 + 2 * (k & 1), (int)(t * 20) % 3, x, y, 1 - u * u * u, -57);
                    }
                    if (In(t, 0.1f, 1f)) FxLayers.Light(o, FxRamp.Fire, 44, 0.75f * U(t, 0.1f, 0.2f) * (1 - U(t, 0.7f, 1f)));
                    Float(o, FxShape.Dot, FxRamp.Fire, 1, 2, 8, t, 0.5f, 1.1f, 22, 22, seed);
                    return 1.1f;
                }
                case "phoenix_descent":
                {
                    // The bird leaves the caster: two wings of fire open and beat once, the head goes out along the
                    // way with a tail of flame, and feathers come down burning.
                    Gather(o, FxRamp.Fire, t, A, 24, 8, seed);
                    if (In(t, A, 0.55f))
                    {
                        float u = U(t, A, 0.55f), open = Out(U(t, A, 0.24f)), beat = (float)Math.Sin(u * Math.PI * 2) * 14, go = 46 * Out(u);
                        float alpha = u < 0.7f ? 1 : 1 - (u - 0.7f) / 0.3f, bx = dx * go, by = Body + 4 + dy * go;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float wing = face + side * (100 - beat * open);
                            Put(o, FxShape.Smear, FxRamp.Fire, 4 * (int)Math.Round((8 + 14 * open) / 4), 80, bx, by, alpha, wing - 40);
                            Put(o, FxShape.Smear, FxRamp.Fire, 4 * (int)Math.Round((6 + 8 * open) / 4), 60, bx, by, alpha * 0.7f, wing - 30 + side * 14);
                        }
                        Put(o, FxShape.Fireball, FxRamp.Fire, 8, (int)(t * 20) % 3, bx + dx * 6, by + dy * 6, alpha, face);
                        Put(o, FxShape.Glint, FxRamp.Fire, 5, 1, bx + dx * 9, by + dy * 9, alpha);
                        FxLayers.Light(o, FxRamp.Fire, 34, 0.8f * alpha, bx, by - 6);
                    }
                    // Flames left along the way it went.
                    for (int i = 0; i < 4; i++)
                    {
                        float born = A + 0.06f + i * 0.07f, u = (t - born) / 0.5f;
                        if (u < 0 || u >= 1) continue;
                        Put(o, FxShape.Flame, FxRamp.Fire, u < 0.5f ? 8 : 6, (int)(t * 14) + i, dx * (8 + i * 11), dy * (8 + i * 11) + 3, 1 - u);
                    }
                    if (In(t, 0.3f, 1f))
                    {
                        float u = U(t, 0.3f, 1f);
                        for (int i = 0; i < 6; i++)
                        {
                            float along = 6 + 40 * Rnd(seed, i, 56), aside = (Rnd(seed, i, 57) - 0.5f) * 30 + (float)Math.Sin(u * 7 + i * 2) * 4;
                            Put(o, FxShape.Shard, FxRamp.Fire, 4 + 2 * (i & 1), 0, dx * along - dy * aside, Body + 14 + dy * along + dx * aside - 18 * u, 1 - u * u, 250 + (float)Math.Sin(u * 7 + i * 2) * 35);
                        }
                    }
                    FxLayers.Embers(o, FxRamp.Fire, 6, t, A, 16, seed, 0, Body, 140, face + 180, 0.26f);
                    return 1f;
                }

                // ---------------- storm caller ----------------
                case "static_charge":
                {
                    // Sparks are drawn out of the air into the weapon hand, three at a time, and it is left crackling.
                    if (In(t, 0, 0.36f) && flicker % 4 != 3)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float angle = 60 + i * 120 + flicker * 47, far = 20 - 8 * U(t, 0, 0.36f);
                            Zap(o, t, hx + Cos(angle) * far, hy + Sin(angle) * far, hx, hy, seed + i);
                        }
                        FxLayers.Light(o, FxRamp.Bolt, 24, 0.7f, hx, hy, 2);
                    }
                    if (In(t, 0.3f, 0.46f)) Put(o, FxShape.Glint, FxRamp.Bolt, t < 0.38f ? 11 : 7, 2, hx, hy);
                    Ring(o, FxRamp.Bolt, t, 0.32f, 9, 1, 0.06f, 0.18f, hx, hy);
                    FxLayers.Embers(o, FxRamp.Bolt, 5, t, 0.32f, 12, seed, hx, hy, life: 0.2f);
                    if (In(t, 0.4f, 0.65f))
                    {
                        float u = U(t, 0.4f, 0.65f);
                        for (int i = 0; i < 3; i++) Put(o, FxShape.Dot, FxRamp.Bolt, 1, 3, hx + Cos(i * 120 + 400 * u) * 5, hy + Sin(i * 120 + 400 * u) * 5, 1 - u);
                    }
                    return 0.65f;
                }
                case "lightning_leap":
                {
                    // Gone and there again along one bolt: it stands a moment over the whole way, with a burst at
                    // each end at the true reach and a burn on the floor at both.
                    float L = c.Length, sx = -dx * L, sy = -dy * L;
                    float flick = Flicker(t);
                    if (flick > 0)
                    {
                        Zap(o, t, sx, sy + Body, 0, Body, seed, true, flick, FxRamp.Bolt, true);
                        Zap(o, t, sx, sy + Body, 0, Body, seed + 3, false, flick * 0.7f);
                        FxLayers.Light(o, FxRamp.Bolt, 34, flick, 0, 0, 3);
                        FxLayers.Light(o, FxRamp.Bolt, 30, flick, sx, sy, 3);
                    }
                    for (int end = 0; end < 2; end++)
                    {
                        float x = end == 0 ? sx : 0, y = end == 0 ? sy : 0;
                        if (In(t, 0, 0.6f)) Put(o, FxShape.Scorch, FxRamp.Smoke, 16, 4 + ((seed + end) & 3), x, y, 0.85f * (1 - U(t, 0.3f, 0.6f)), 0, true);
                        Ring(o, FxRamp.Bolt, t, end == 0 ? 0 : 0.03f, R, 2, 0.08f, 0.26f, x, y);
                        FxLayers.Shock(o, FxRamp.Bolt, t, end == 0 ? 0 : 0.03f, R / 1.3f, x, y, 0.24f, true);
                        if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, FxRamp.Bolt, 11, 2, x, y + Body);
                        FxLayers.Embers(o, FxRamp.Bolt, 5, t, 0.02f, R * 0.6f, seed + end, x, y + Body, life: 0.22f);
                    }
                    // Motes left hanging along the way.
                    if (In(t, 0.1f, 0.6f))
                    {
                        float u = U(t, 0.1f, 0.6f);
                        for (int i = 0; i < 6; i++) Put(o, FxShape.Dot, FxRamp.Bolt, 1, 3, sx * (i + 0.5f) / 6 + (Rnd(seed, i, 58) - 0.5f) * 6, Body + sy * (i + 0.5f) / 6 + 6 * u, 1 - u);
                    }
                    return 0.6f;
                }
                case "overload":
                {
                    // The charge let go: a thin bolt to each thing it holds, and each goes off where it stands, with
                    // the edge of its own burst; strokes mark how far the call reaches.
                    Gather(o, FxRamp.Bolt, t, A, 18, 6, seed);
                    Reach(o, FxRamp.Bolt, t, A, R, 1, 0.26f, strokes: 16);
                    if (In(t, A, A + 0.1f)) Put(o, FxShape.Glint, FxRamp.Bolt, 11, 2, 0, Body);
                    float lit = 0, lx = 0, ly = 0;
                    for (int i = 0; i < 5; i++)
                    {
                        Spot(seed, i, 5, R, out float x, out float y);
                        float born = A + 0.03f * i;
                        float flick = Flicker(t - born);
                        if (t >= born && flick > 0) Zap(o, t, 0, Body, x, y + 4, seed + i * 7, false, flick);
                        float pop = born + 0.1f;
                        FxLayers.Ball(o, FxRamp.Bolt, t, pop, Pop * 0.45f, i, x, y + 4);
                        Ring(o, FxRamp.Bolt, t, pop, Pop, 1, 0.08f, 0.24f, x, y);
                        FxLayers.Embers(o, FxRamp.Bolt, 3, t, pop, 14, seed + i, x, y + 4, life: 0.2f);
                        if (In(t, pop, pop + 0.08f)) (lit, lx, ly) = (1, x, y);
                    }
                    if (lit > 0) FxLayers.Light(o, FxRamp.Bolt, 44, 1, lx, ly, 3);
                    if (In(t, A, 0.5f)) FxLayers.Light(o, FxRamp.Bolt, 60, 0.6f * (1 - U(t, 0.25f, 0.5f)), 0, 0, 1);
                    Float(o, FxShape.Dot, FxRamp.Bolt, 1, 3, 8, t, 0.35f, 0.75f, R * 0.6f, 10, seed, cy: 4);
                    return 0.75f;
                }
                case "ball_lightning":
                {
                    // The ball is wound up at the hand out of small arcs before it is let go.
                    if (In(t, 0, 0.22f))
                    {
                        float u = U(t, 0, 0.16f);
                        Put(o, FxShape.Lump, FxRamp.Bolt, 2 * (int)Math.Round((4 + 8 * u) / 2), 1 * 4 + (flicker & 3), hx, hy, t < 0.16f ? 1 : 1 - U(t, 0.16f, 0.22f));
                        if (flicker % 3 != 2)
                            for (int i = 0; i < 3; i++) Put(o, FxShape.Bolt, FxRamp.Bolt, 8, (seed + i + flicker) % 6, hx + Cos(i * 120 + flicker * 40) * 7, hy + Sin(i * 120 + flicker * 40) * 7, 1, i * 120 + flicker * 40 + 90);
                        FxLayers.Light(o, FxRamp.Bolt, 22, 0.6f, hx, hy, 2);
                    }
                    Fly(o, FxShape.Dot, FxRamp.Bolt, 1, 3, 5, t, 0.14f, 0.2f, 3, 12, seed, cx: hx, cy: hy);
                    return 0.34f;
                }
                case "current_chain":
                {
                    // Chains of current thrown from the hand to what was aimed at and four round it; a shackle
                    // closes on each and holds while they cannot move.
                    float far = Math.Min(R * 0.6f, 44);
                    Gather(o, FxRamp.Bolt, t, 0.06f, 12, 5, seed, hx, hy);
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * 90 + 45 + seed % 20, x = dx * far + (i == 0 ? 0 : Cos(angle) * R * 0.45f), y = dy * far + (i == 0 ? 0 : Sin(angle) * R * 0.4f);
                        float born = 0.04f + (i == 0 ? 0 : 0.06f), fromX = i == 0 ? hx : dx * far, fromY = i == 0 ? hy : dy * far + Body;
                        if (!In(t, born, 0.9f)) continue;
                        float alpha = 1 - U(t, 0.65f, 0.9f), grown = Out(U(t, born, born + 0.1f));
                        float ex = fromX + (x - fromX) * grown, ey = fromY + (y + Body - fromY) * grown;
                        float length = (float)Math.Sqrt((ex - fromX) * (ex - fromX) + (ey - fromY) * (ey - fromY));
                        if (length >= 6) Put(o, FxShape.Tether, FxRamp.Bolt, SkillFxArt.Step4(length), (int)(t * 20) & 3, (fromX + ex) / 2, (fromY + ey) / 2, alpha, (float)Math.Atan2(ey - fromY, ex - fromX) * Deg);
                        if (t < born + 0.1f) continue;
                        float close = Out(U(t, born + 0.1f, born + 0.22f));
                        Put(o, FxShape.Broken, FxRamp.Bolt, 2 * (int)Math.Round((22 - 8 * close) / 2), SkillFxArt.BrokenFrame(2, 4, (int)(close * 3)), x, y + Body, alpha);
                        if (In(t, born + 0.2f, born + 0.3f)) Put(o, FxShape.Glint, FxRamp.Bolt, 7, 1, x, y + Body);
                        if ((flicker + i) % 5 == 0 && t < 0.7f) Put(o, FxShape.Bolt, FxRamp.Bolt, 8, (seed + i + flicker) % 6, x, y + Body + 2, 0.9f, (flicker * 70 + i * 50) % 360);
                    }
                    if (In(t, 0.04f, 0.6f)) FxLayers.Light(o, FxRamp.Bolt, R * 0.8f, 0.6f * (1 - U(t, 0.35f, 0.6f)), dx * far, dy * far, 1);
                    Reach(o, FxRamp.Bolt, t, 0.1f, R, 1, 0.26f, true);
                    return 0.9f;
                }
                case "lightning_rod":
                {
                    // A rod of metal thrown, point first, the way it was aimed, a thread of current still joining
                    // it to the hand.
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, FxRamp.Steel, 7, 1, hx, hy);
                    if (In(t, 0.04f, 0.34f))
                    {
                        float u = U(t, 0.04f, 0.34f), go = 10 + 44 * u, up = 14 * (float)Math.Sin(u * Math.PI);
                        float x = dx * go, y = Body + dy * go + up, tilt = face + 30 * (1 - 2 * u);
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 6, 0, dx * go, dy * go - 1, 0.6f, 0, true);
                        Put(o, FxShape.Spear, FxRamp.Steel, 22, 0, x, y, 1 - u * u * u, tilt);
                        if (flicker % 3 != 2) Zap(o, t, hx, hy, x, y, seed, false, 0.9f * (1 - u));
                        Put(o, FxShape.Glint, FxRamp.Bolt, 5, flicker & 1, x + Cos(tilt) * 11, y + Sin(tilt) * 11);
                        FxLayers.Light(o, FxRamp.Bolt, 18, 0.5f, x, y - 8, 2);
                    }
                    Fly(o, FxShape.Dot, FxRamp.Bolt, 1, 3, 5, t, 0.06f, 0.24f, 2, 12, seed, cx: hx, cy: hy, cone: 100, toward: face);
                    if (In(t, 0.3f, 0.55f))
                    {
                        float u = U(t, 0.3f, 0.55f);
                        for (int i = 0; i < 3; i++) Put(o, FxShape.Dot, FxRamp.Bolt, 1, 2, hx + (i - 1) * 4, hy + 2 + 8 * u, 1 - u);
                    }
                    return 0.55f;
                }
                case "static_field":
                {
                    // The floor takes a charge out to the true reach: a dotted line at its edge, and small arcs
                    // hopping along that line.
                    Gather(o, FxRamp.Bolt, t, A, 24, 6, seed, cy: 2);
                    Floor(o, FxRamp.Bolt, 0, t, A, 0.85f, R, seed);
                    FxLayers.Shock(o, FxRamp.Bolt, t, A, R / 1.3f, 0, 0, 0.28f, true);
                    if (In(t, A + 0.1f, 0.85f)) Put(o, FxShape.Dashes, FxRamp.Bolt, SkillFxArt.Even(2 * R), (int)(t * 8) & 1, 0, 0, 1 - U(t, 0.6f, 0.85f), 0, true);
                    if (In(t, A + 0.1f, 0.7f) && flicker % 3 != 2)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            float angle = i * 90 + flicker * 53;
                            Zap(o, t, Cos(angle) * R, Sin(angle) * R, Cos(angle + 24) * R, Sin(angle + 24) * R, seed + i, false, 1 - U(t, 0.5f, 0.7f));
                        }
                    }
                    if (In(t, A, 0.6f)) FxLayers.Light(o, FxRamp.Bolt, R * 1.3f, 0.6f * (1 - U(t, 0.3f, 0.6f)), 0, 0, 1);
                    Float(o, FxShape.Dot, FxRamp.Bolt, 1, 3, 8, t, 0.3f, 0.85f, R * 0.9f, 8, seed);
                    return 0.85f;
                }
                case "thunderfall":
                {
                    // A bolt sent up from the hand into a small dark cloud that gathers overhead and flashes.
                    float cy = Body + 24;
                    if (In(t, 0.04f, 0.2f) && flicker % 3 != 2)
                    {
                        Zap(o, t, hx, hy, hx + 2, cy - 4, seed, true, 1, FxRamp.Bolt, true);
                        FxLayers.Light(o, FxRamp.Bolt, 30, 0.9f, hx, hy, 3);
                    }
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, FxRamp.Bolt, 9, 2, hx, hy);
                    if (In(t, 0.08f, 0.7f))
                    {
                        float grow = Out(U(t, 0.08f, 0.3f)), alpha = 0.9f * (1 - U(t, 0.5f, 0.7f));
                        for (int i = 0; i < 4; i++)
                            Put(o, FxShape.Smoke, FxRamp.Smoke, 8 + 2 * (i & 1), i & 1, hx + (i - 1.5f) * 8 * grow, cy + ((i & 1) == 0 ? 0 : 3), alpha);
                        bool flash = flicker % 5 < 2 && t < 0.56f;
                        if (flash) Put(o, FxShape.Bolt, FxRamp.Bolt, 12, (seed + flicker) % 6, hx + ((flicker * 7) % 16) - 8, cy, 1, (flicker * 60) % 50 - 25);
                    }
                    FxLayers.Embers(o, FxRamp.Bolt, 4, t, 0.06f, 12, seed, hx, hy, life: 0.2f);
                    return 0.7f;
                }
                case "thunder_god":
                {
                    // The god comes down: two thick bolts out of the sky onto the caster, a ball of light bursts
                    // from them, arcs wheel at the true reach, and a crown of gold is left over the head.
                    Gather(o, FxRamp.Bolt, t, A, 30, 10, seed);
                    float lit = 0;
                    if (In(t, A, A + 0.18f) && flicker % 4 != 3)
                    {
                        Zap(o, t, -10, Body + 110, 0, 4, seed, true, 1, FxRamp.Bolt, true);
                        Zap(o, t, 12, Body + 110, 0, 4, seed + 5, true, 1, FxRamp.Bolt, true);
                        lit = 1;
                    }
                    if (In(t, 0, 1.1f)) Put(o, FxShape.Scorch, FxRamp.Smoke, 28, 4 + (seed & 3), 0, 0, 0.85f * U(t, A, A + 0.05f) * (1 - U(t, 0.7f, 1.1f)), 0, true);
                    FxLayers.Ball(o, FxRamp.Bolt, t, A + 0.02f, R * 0.5f, seed, 0, Body);
                    FxLayers.Shock(o, FxRamp.Bolt, t, A + 0.02f, R / 1.3f, life: 0.3f);
                    Ring(o, FxRamp.Bolt, t, A + 0.02f, R, 3, 0.1f, 0.34f);
                    Ring(o, FxRamp.Gold, t, A + 0.12f, R * 0.7f, 1, 0.1f, 0.3f);
                    if (lit > 0) FxLayers.Light(o, FxRamp.Bolt, R * 2, (flicker & 1) == 0 ? 1 : 0.7f, 0, 0, 3);
                    if (In(t, A, 0.9f)) FxLayers.Light(o, FxRamp.Bolt, R * 1.5f, 0.8f * (1 - U(t, 0.5f, 0.9f)), 0, 0, 1);
                    if (In(t, A + 0.08f, 0.85f))
                    {
                        float u = U(t, A + 0.08f, 0.85f), fade = 1 - U(t, 0.6f, 0.85f);
                        for (int i = 0; i < 6; i++)
                        {
                            if ((i + flicker) % 3 == 0) continue;
                            float angle = i * 60 + 240 * u;
                            Zap(o, t, Cos(angle) * R, Sin(angle) * R * 0.9f, Cos(angle + 40) * R, Sin(angle + 40) * R * 0.9f, seed + i * 5, false, fade);
                        }
                    }
                    if (In(t, 0.3f, 1.2f))
                    {
                        float alpha = U(t, 0.3f, 0.4f) * (1 - U(t, 0.9f, 1.2f));
                        Put(o, FxShape.Broken, FxRamp.Gold, 16, SkillFxArt.BrokenFrame(2, 5, (int)(t * 6)), 0, Body + 16, alpha);
                        for (int i = 0; i < 3; i++) Put(o, FxShape.Glint, FxRamp.Gold, 5, 1, (i - 1) * 7, Body + 20 + (i == 1 ? 3 : 0), alpha * (((flicker + i) & 3) == 0 ? 0.4f : 1));
                    }
                    FxLayers.Embers(o, FxRamp.Bolt, 10, t, A + 0.02f, R * 0.7f, seed, 0, Body, life: 0.36f);
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 2, 8, t, 0.5f, 1.2f, R * 0.6f, 18, seed, cy: 4);
                    return 1.2f;
                }
                case "thunder_storm":
                {
                    // A bank of cloud rolls out overhead from above the caster, lightning running through it from
                    // end to end; rain comes down slanting, and thin bolts drop out of it here and there.
                    Gather(o, FxRamp.Bolt, t, A, 24, 8, seed);
                    float cy = Body + 26;
                    if (In(t, 0.06f, 1.3f))
                    {
                        float spread = Out(U(t, 0.06f, 0.5f)), alpha = 0.9f * (1 - U(t, 1f, 1.3f));
                        for (int i = 0; i < 7; i++)
                        {
                            float x = (i - 3) * 13 * spread, y = cy + ((i & 1) == 0 ? 0 : 4) + (float)Math.Sin(t * 3 + i) * 1.5f;
                            Put(o, FxShape.Pall, FxRamp.Smoke, 16 + 4 * (i % 2), (i + 1) % 3, x, y, alpha);
                        }
                        if (flicker % 4 < 2 && t < 1.1f)
                        {
                            int which = flicker / 4 % 5;
                            float x = (which - 2.5f) * 13 * spread;
                            Put(o, FxShape.Bolt, FxRamp.Bolt, 24, (seed + flicker) % 6 + 16, x + 6, cy - 1, 1, (which & 1) == 0 ? 8 : -8);
                            FxLayers.Light(o, FxRamp.Bolt, 40, 0.6f, x, 0, 2);
                        }
                    }
                    if (In(t, 0.3f, 1.25f))
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            float own = Frac(t * 2.6f + Rnd(seed, i, 59)), x = (Rnd(seed, i, 60) - 0.5f) * 84 - 12 * own;
                            Put(o, FxShape.Streak, FxRamp.Cold, 6, 1, x, cy - 5 - 30 * own, 0.6f * (1 - own) * (1 - U(t, 1f, 1.25f)), -105);
                        }
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float x = (k - 1) * 30 + 8, y = (k == 1 ? -14 : 6);
                        float born = 0.42f + k * 0.22f, age = t - born;
                        if (age < 0 || age >= 0.4f) continue;
                        if (age < 0.1f && flicker % 3 != 2) Zap(o, t, x + 6, cy - 6, x, y, seed + k * 11, false, 1, FxRamp.Bolt, true);
                        if (age < 0.08f) Put(o, FxShape.Glint, FxRamp.Bolt, 9, 2, x, y);
                        Put(o, FxShape.Scorch, FxRamp.Smoke, 8, 4 + (k & 3), x, y, 0.8f * (1 - U(age, 0.2f, 0.4f)), 0, true);
                        FxLayers.Embers(o, FxRamp.Bolt, 3, t, born, 10, seed + k, x, y, life: 0.18f);
                    }
                    return 1.3f;
                }

                // ---------------- cryomancer ----------------
                case "ice_bolt":
                {
                    // Quick and small: a star of frost at the hand and chips off it.
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, FxRamp.Cold, t < 0.06f ? 7 : 5, 2, hx, hy);
                    Fly(o, FxShape.Shard, FxRamp.Cold, 4, 0, 4, t, 0.02f, 0.2f, 2, 12, seed, cx: hx, cy: hy, aimed: true, cone: 90, toward: face);
                    Fly(o, FxShape.Dot, FxRamp.Cold, 1, 3, 3, t, 0.04f, 0.22f, 2, 8, seed + 1, rise: 4, cx: hx, cy: hy);
                    return 0.28f;
                }
                case "frost_spear":
                {
                    // Drawn back and thrown hard: cold drawn in along the arm, a ring at the hand, streaks driven on ahead.
                    Gather(o, FxRamp.Cold, t, A, 20, 9, seed, hx, hy);
                    if (In(t, 0.04f, 0.16f)) Put(o, FxShape.Glint, FxRamp.Cold, 9, 1, hx, hy);
                    Ring(o, FxRamp.Cold, t, 0.08f, 10, 1, 0.06f, 0.18f, hx, hy);
                    FxLayers.Shock(o, FxRamp.Cold, t, 0.08f, 12, hx, hy, 0.2f);
                    Fly(o, FxShape.Streak, FxRamp.Cold, 10, 1, 6, t, 0.06f, 0.2f, 4, 24, seed, cx: hx, cy: hy, aimed: true, cone: 36, toward: face);
                    Puffs(o, FxRamp.Mist, 2, t, 0.08f, 0.36f, 1, 6, seed, 5, 0.35f, -dx * 4, Body - dy * 4, 3);
                    return 0.36f;
                }
                case "rime_ring":
                {
                    // A low hoop of rime thrown out in turning arcs to the true reach; the floor whitens under it and
                    // snow stars wink round its edge. Nothing stands up from the floor.
                    Gather(o, FxRamp.Cold, t, A, R * 0.6f, 8, seed);
                    Floor(o, FxRamp.Cold, 5, t, A, 0.75f, R, seed);
                    if (In(t, A, A + 0.08f)) FxLayers.Light(o, FxRamp.Cold, R * 1.5f, 1, 0, 0, 3);
                    if (In(t, A, 0.5f)) FxLayers.Light(o, FxRamp.Cold, R * 1.5f, 0.7f * (1 - U(t, 0.25f, 0.5f)));
                    if (In(t, A, 0.5f))
                    {
                        float u = U(t, A, A + 0.16f), at = 2 * R * (0.3f + 0.7f * Out(u));
                        Put(o, FxShape.Broken, FxRamp.Cold, SkillFxArt.Even(at), SkillFxArt.BrokenFrame(3, 5, (int)(t * 16)), 0, 0, 1 - U(t, 0.34f, 0.5f));
                        Put(o, FxShape.Broken, FxRamp.Mist, SkillFxArt.Even(at * 0.8f), SkillFxArt.BrokenFrame(1, 7, 7 - (int)(t * 12)), 0, 0, 0.7f * (1 - U(t, 0.3f, 0.5f)));
                    }
                    Ring(o, FxRamp.Cold, t, A, R, 1, 0.14f, 0.3f);
                    for (int i = 0; i < 8; i++)
                    {
                        float born = A + 0.12f + 0.04f * ((i * 3) % 8);
                        if (!In(t, born, born + 0.2f)) continue;
                        Put(o, FxShape.Glint, FxRamp.Cold, t - born < 0.1f ? 7 : 5, 2, Cos(i * 45 + 12) * R, Sin(i * 45 + 12) * R);
                    }
                    Puffs(o, FxRamp.Mist, 6, t, 0.2f, 0.75f, R * 0.5f, R * 0.85f, seed, 7, 0.32f, rise: 3);
                    return 0.75f;
                }
                case "ice_armor":
                {
                    // Four plates of ice come in from four sides and lock round the body with a star.
                    if (In(t, 0, 0.5f))
                    {
                        float u = Out(U(t, 0, 0.24f)), alpha = t < 0.4f ? 1 : 1 - U(t, 0.4f, 0.5f);
                        for (int i = 0; i < 4; i++)
                        {
                            float angle = i * 90 + 45, far = 26 - 17 * u;
                            Put(o, FxShape.Shard, FxRamp.Cold, 10, 2, Cos(angle) * far, Body + Sin(angle) * far * 0.9f, (0.4f + 0.6f * u) * alpha, angle + 180);
                        }
                    }
                    if (In(t, 0.22f, 0.36f)) Put(o, FxShape.Glint, FxRamp.Cold, t < 0.29f ? 11 : 7, 2, 0, Body + 2);
                    if (In(t, 0.22f, 0.6f)) Put(o, FxShape.Broken, FxRamp.Cold, 22, SkillFxArt.BrokenFrame(2, 4, 1), 0, Body, 1 - U(t, 0.4f, 0.6f));
                    FxLayers.Shock(o, FxRamp.Cold, t, 0.22f, 12, 0, Body, 0.2f);
                    Fly(o, FxShape.Shard, FxRamp.Cold, 4, 0, 6, t, 0.24f, 0.3f, 8, 18, seed, hop: 4, cy: Body, aimed: true);
                    if (In(t, 0.2f, 0.55f)) FxLayers.Light(o, FxRamp.Cold, 30, 0.6f * (1 - U(t, 0.35f, 0.55f)), 0, Body, 3);
                    Float(o, FxShape.Dot, FxRamp.Cold, 1, 3, 5, t, 0.35f, 0.7f, 10, -8, seed, cy: Body + 6);
                    return 0.7f;
                }
                case "ice_field":
                {
                    // A sweep of the hand low over the floor: frost runs out ahead in patches, each wider than the
                    // last, veins going on before them, a breath of mist over it.
                    Gather(o, FxRamp.Cold, t, 0.06f, 12, 5, seed, hx, 3 + dy * 9);
                    for (int i = 0; i < 3; i++)
                    {
                        float born = 0.05f + i * 0.06f, far = 12 + i * 16;
                        if (!In(t, born, 0.65f)) continue;
                        float alpha = U(t, born, born + 0.06f) * U(0.65f - t, 0, 0.25f);
                        Put(o, FxShape.Wash, FxRamp.Cold, 16 + 8 * i, (seed + i) & 3, dx * far, dy * far, alpha, 0, true);
                        Put(o, FxShape.Crack, FxRamp.Cold, 16, SkillFxArt.SplitFrame(i + seed, 1), dx * (far + 10) - dy * (i - 1) * 6, dy * (far + 10) + dx * (i - 1) * 6, 0.7f * alpha, face + (i - 1) * 22, true);
                        if (In(t, born + 0.04f, born + 0.2f)) Put(o, FxShape.Glint, FxRamp.Cold, 5, 0, dx * far - dy * (i - 1) * 5, dy * far + dx * (i - 1) * 5);
                    }
                    Fly(o, FxShape.Dot, FxRamp.Cold, 1, 3, 6, t, 0.05f, 0.3f, 6, 44, seed, cy: 2, cone: 50, toward: face);
                    Puffs(o, FxRamp.Mist, 3, t, 0.2f, 0.65f, 2, 8, seed, 7, 0.32f, dx * 28, dy * 28, 3);
                    if (In(t, 0.05f, 0.5f)) FxLayers.Light(o, FxRamp.Cold, 28, 0.5f * (1 - U(t, 0.25f, 0.5f)), dx * 26, dy * 26);
                    return 0.65f;
                }
                case "deep_freeze":
                {
                    // The cold closes in from the true reach to the caster, and what it passes is shut in a block
                    // of ice where it stands, each with a star as it sets.
                    Gather(o, FxRamp.Cold, t, A, R * 0.4f, 8, seed);
                    if (In(t, 0, 0.34f))
                    {
                        float u = U(t, 0, 0.34f), at = R * (1 - 0.8f * u * u);
                        for (int i = 0; i < 18; i++)
                        {
                            float angle = i * 20 + 5;
                            Put(o, FxShape.Streak, FxRamp.Cold, 10, u < 0.5f ? 2 : 1, Cos(angle) * at, Sin(angle) * at, 1 - u * u, angle + 180);
                        }
                    }
                    if (In(t, 0.3f, 0.38f)) FxLayers.Light(o, FxRamp.Cold, 60, 1, 0, 0, 3);
                    FxLayers.Shock(o, FxRamp.Cold, t, 0.3f, 24, life: 0.22f);
                    for (int i = 0; i < 7; i++)
                    {
                        Spot(seed, i, 7, R, out float x, out float y);
                        float born = 0.34f * (float)Math.Sqrt(1 - Math.Min(1, (float)Math.Sqrt(x * x + y * y) / R));
                        if (!In(t, born, 0.95f)) continue;
                        float up = Out(U(t, born, born + 0.08f)), alpha = 1 - U(t, 0.7f, 0.95f);
                        Put(o, FxShape.Wash, FxRamp.Cold, 16, i & 3, x, y, alpha, 0, true);
                        Put(o, FxShape.Shard, FxRamp.Cold, 2 * (int)Math.Round((6 + 8 * up) / 2), 2, x, y + 2 + 5 * up, alpha, 90);
                        if (In(t, born + 0.04f, born + 0.18f)) Put(o, FxShape.Glint, FxRamp.Cold, 7, 2, x + 2, y + 12);
                    }
                    Puffs(o, FxRamp.Mist, 6, t, 0.4f, 0.95f, R * 0.3f, R * 0.6f, seed, 8, 0.3f, rise: 3);
                    return 0.95f;
                }
                case "shatter":
                {
                    // What stands frozen cracks through and goes to pieces, block after block, each with the edge of
                    // its own burst and its pieces flung wide; strokes mark how far the call reaches.
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, FxRamp.Cold, t < 0.07f ? 5 : 9, 0, hx, hy);
                    Reach(o, FxRamp.Cold, t, 0.04f, R, 1, 0.24f, strokes: 14);
                    float lit = 0, lx = 0, ly = 0;
                    for (int i = 0; i < 5; i++)
                    {
                        Spot(seed, i, 5, R, out float x, out float y);
                        float breaks = A + 0.05f * i;
                        if (t < breaks)
                        {
                            Put(o, FxShape.Shard, FxRamp.Cold, 14, 2, x, y + 7, 1, 90);
                            if (t > breaks - 0.06f) Put(o, FxShape.Crack, FxRamp.Mist, 8, i & 3, x, y + 7, 1, 60 + i * 40);
                            continue;
                        }
                        if (In(t, breaks, breaks + 0.06f)) (lit, lx, ly) = (1, x, y);
                        if (In(t, breaks, breaks + 0.07f)) Put(o, FxShape.Glint, FxRamp.Cold, 11, 2, x, y + 6);
                        Ring(o, FxRamp.Cold, t, breaks, Pop, 1, 0.08f, 0.24f, x, y);
                        float u = (t - breaks) / 0.42f;
                        if (u >= 1) continue;
                        for (int piece = 0; piece < 6; piece++)
                        {
                            float angle = piece * 60 + i * 17, far = 4 + (Pop * 0.8f - 4) * Out(u) * (0.6f + 0.4f * Rnd(seed + i, piece, 61));
                            Put(o, FxShape.Shard, FxRamp.Cold, 4 + 2 * (piece & 1), 0, x + Cos(angle) * far, y + 6 + Sin(angle) * far * 0.8f + 8 * (float)Math.Sin(u * Math.PI) - 6 * u, 1 - u * u, angle + 300 * u);
                        }
                    }
                    if (lit > 0) FxLayers.Light(o, FxRamp.Cold, 44, 1, lx, ly, 3);
                    Puffs(o, FxRamp.Mist, 5, t, 0.3f, 0.8f, R * 0.3f, R * 0.55f, seed, 7, 0.3f, rise: 4);
                    return 0.8f;
                }
                case "ice_wall":
                {
                    // Five blocks come up out of the floor across the way, the middle one first, each on its own
                    // patch of frost, and are left to the wall itself.
                    Gather(o, FxRamp.Cold, t, 0.06f, 12, 5, seed, hx, hy);
                    for (int i = 0; i < 5; i++)
                    {
                        int from = i - 2;
                        float born = 0.05f + Math.Abs(from) * 0.05f;
                        if (!In(t, born, 0.8f)) continue;
                        float x = dx * WallAhead - dy * from * WallStep, y = dy * WallAhead + dx * from * WallStep;
                        float up = Out(U(t, born, born + 0.1f)), alpha = 1 - U(t, 0.55f, 0.8f);
                        int tall = 2 * (int)Math.Round((6 + 14 * up) / 2);
                        Put(o, FxShape.Wash, FxRamp.Cold, 20, i & 3, x, y, alpha, 0, true);
                        Put(o, FxShape.Shard, FxRamp.Cold, tall, 1, x - 3, y + tall * 0.35f, alpha, 84);
                        Put(o, FxShape.Shard, FxRamp.Cold, tall - 4, 2, x + 4, y + tall * 0.25f, alpha, 98);
                        if (In(t, born + 0.08f, born + 0.22f)) Put(o, FxShape.Glint, FxRamp.Cold, 7, 1, x - 3, y + tall * 0.8f);
                        FxLayers.Embers(o, FxRamp.Cold, 2, t, born, 9, seed + i, x, y + 2, 120, 90, 0.18f);
                    }
                    if (In(t, 0.05f, 0.5f)) FxLayers.Light(o, FxRamp.Cold, 36, 0.6f * (1 - U(t, 0.25f, 0.5f)), dx * WallAhead, dy * WallAhead);
                    Puffs(o, FxRamp.Mist, 4, t, 0.25f, 0.8f, 6, 20, seed, 7, 0.3f, dx * WallAhead, dy * WallAhead, 3);
                    return 0.8f;
                }
                case "frost_spirit":
                {
                    // Snow winds in to a place beside the caster and sets there into a heart of ice, which wakes
                    // with a star; no circle on the floor.
                    const float px = -11, py = 18;
                    if (In(t, 0, 0.4f))
                    {
                        float u = U(t, 0, 0.4f);
                        for (int i = 0; i < 12; i++)
                        {
                            float angle = i * 30 + 420 * u, far = (24 + 6 * (i & 1)) * (1 - u * u) + 2;
                            Put(o, FxShape.Dot, FxRamp.Cold, 1 + (i & 1), 3 - (i % 3 == 0 ? 1 : 0), px + Cos(angle) * far, py + Sin(angle) * far * 0.8f, 0.4f + 0.6f * u);
                        }
                    }
                    if (In(t, 0.2f, 0.85f))
                    {
                        float grown = Out(U(t, 0.2f, 0.42f)), alpha = 1 - U(t, 0.65f, 0.85f);
                        Put(o, FxShape.Shard, FxRamp.Cold, 2 * (int)Math.Round((4 + 8 * grown) / 2), 2, px, py + (float)Math.Sin(t * 8) * 1.5f, alpha, 90);
                        Put(o, FxShape.Wisp, FxRamp.Cold, 5, (int)(t * 12), px, py - 7, 0.7f * alpha, 90);
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 6, 0, px, 1, 0.5f * alpha, 0, true);
                    }
                    if (In(t, 0.4f, 0.56f)) Put(o, FxShape.Glint, FxRamp.Cold, t < 0.48f ? 11 : 7, 2, px, py);
                    Ring(o, FxRamp.Cold, t, 0.4f, 11, 1, 0.06f, 0.22f, px, py);
                    FxLayers.Embers(o, FxRamp.Cold, 5, t, 0.4f, 12, seed, px, py, life: 0.2f);
                    if (In(t, 0.3f, 0.75f)) FxLayers.Light(o, FxRamp.Cold, 26, 0.6f * U(t, 0.3f, 0.42f) * (1 - U(t, 0.55f, 0.75f)), px, py - 10, 3);
                    Float(o, FxShape.Dot, FxRamp.Cold, 1, 3, 5, t, 0.45f, 0.85f, 8, -10, seed, px, py);
                    return 0.85f;
                }
                case "chill_aura":
                {
                    // A breath let out: mist rolls from the body to the true reach and a thin line is left there on
                    // the floor; snow hangs in it.
                    Gather(o, FxRamp.Mist, t, A, 20, 6, seed);
                    Puffs(o, FxRamp.Mist, 10, t, A, 0.7f, 6, R * 0.95f, seed, 9, 0.45f, rise: 2);
                    Puffs(o, FxRamp.Mist, 6, t, A + 0.08f, 0.8f, 4, R * 0.6f, seed + 3, 7, 0.35f, rise: 2);
                    if (In(t, A + 0.14f, 0.85f)) Put(o, FxShape.Edge, FxRamp.Cold, SkillFxArt.Even(2 * R), 1, 0, 0, 0.8f * U(t, A + 0.14f, 0.3f) * (1 - U(t, 0.6f, 0.85f)), 0, true);
                    if (In(t, A, 0.5f)) FxLayers.Light(o, FxRamp.Cold, R * 1.2f, 0.5f * (1 - U(t, 0.25f, 0.5f)));
                    if (In(t, A, 0.85f))
                    {
                        float u = U(t, A, 0.85f);
                        for (int i = 0; i < 10; i++)
                        {
                            float angle = Rnd(seed, i, 62) * 360 + 40 * u, far = R * (0.25f + 0.65f * Rnd(seed, i, 63)) * Out(U(t, A, 0.4f));
                            Put(o, FxShape.Dot, FxRamp.Cold, 1, 3, Cos(angle) * far, Sin(angle) * far * 0.9f + 6 - 5 * u, 1 - u * u);
                        }
                    }
                    return 0.85f;
                }
                case "snowstorm":
                {
                    // A wind out of one quarter drives snow across the whole reach: long pale streaks and flakes all
                    // going one way, low mist carried with them, a thin line at the true reach.
                    Gather(o, FxRamp.Cold, t, A, R * 0.5f, 8, seed);
                    if (In(t, A, 1.3f)) Put(o, FxShape.Edge, FxRamp.Cold, SkillFxArt.Even(2 * R), 1, 0, 0, 0.7f * U(t, A, 0.25f) * (1 - U(t, 1f, 1.3f)), 0, true);
                    Floor(o, FxRamp.Cold, 0, t, A, 1.3f, R * 0.8f, seed);
                    if (In(t, A, 0.7f)) FxLayers.Light(o, FxRamp.Cold, R * 1.3f, 0.55f * (1 - U(t, 0.35f, 0.7f)));
                    if (In(t, 0.06f, 1.3f))
                    {
                        float alpha = U(t, 0.06f, 0.2f) * (1 - U(t, 1f, 1.3f));
                        const float wind = -22;
                        float wx = Cos(wind), wy = Sin(wind);
                        for (int i = 0; i < 36; i++)
                        {
                            // Each crosses the disc along the wind, on its own line, and comes round again.
                            float lane = (Rnd(seed, i, 64) * 2 - 1) * R * 0.95f, half = (float)Math.Sqrt(Math.Max(0, R * R - lane * lane));
                            float own = Frac(t * (0.9f + 0.6f * Rnd(seed, i, 65)) + Rnd(seed, i, 66)), along = (own * 2 - 1) * half;
                            float x = wx * along - wy * lane, y = wy * along + wx * lane + (float)Math.Sin(own * 9 + i) * 2;
                            float edge = Math.Min(1, 4 * own * (1 - own) + 0.15f);
                            if (i % 3 == 0) Put(o, FxShape.Streak, FxRamp.Mist, 10 + 4 * (i % 2), 1, x, y, 0.75f * alpha * edge, wind);
                            else Put(o, FxShape.Dot, FxRamp.Cold, 1 + (i & 1), 3 - (i % 5 == 0 ? 1 : 0), x, y, alpha * edge);
                        }
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        float own = Frac(t * 0.8f + k / 4f), x = (own * 2 - 1) * R * 0.8f, y = (k - 1.5f) * R * 0.35f - 0.4f * x;
                        if (In(t, 0.15f, 1.2f)) Put(o, FxShape.Smoke, FxRamp.Mist, 9, 1 + (k & 1), x, y, 0.3f * Math.Min(1, 4 * own * (1 - own)) * (1 - U(t, 0.9f, 1.2f)));
                    }
                    return 1.3f;
                }
                case "absolute_zero":
                {
                    // Everything stops: one white flash, and a single great crystal of frost lies over the floor,
                    // six arms out toward the true reach with barbs along them; stars wink at their ends, and then it
                    // goes dull and is gone. Strokes stand at the true reach.
                    Gather(o, FxRamp.Cold, t, 0.12f, 40, 12, seed);
                    const float B = 0.12f;
                    if (In(t, B, B + 0.1f)) FxLayers.Light(o, FxRamp.Cold, 120, 1, 0, 0, 3);
                    if (In(t, B, 1.1f)) FxLayers.Light(o, FxRamp.Cold, 110, 0.85f * (1 - U(t, 0.6f, 1.1f)), 0, 0, 2);
                    if (In(t, B, 1.3f))
                    {
                        float grow = Out(U(t, B, B + 0.14f)), alpha = U(1.3f - t, 0, 0.35f);
                        int cooled = t < 0.7f ? 0 : t < 1f ? 1 : 2;
                        Put(o, FxShape.Wash, FxRamp.Cold, SkillFxArt.Step4(128 * grow), seed & 3, 0, 0, alpha, 0, true);
                        for (int arm = 0; arm < 6; arm++)
                        {
                            float angle = arm * 60 + 30;
                            for (int j = 0; j < 3; j++)
                            {
                                float far = (6 + 32 * j + 16) * grow;
                                if (far + 16 > R) continue;
                                Put(o, FxShape.Crack, FxRamp.Cold, 32, SkillFxArt.SplitFrame(arm + j, cooled), Cos(angle) * far, Sin(angle) * far, alpha, angle, true);
                                if (j == 0) continue;
                                float at = (6 + 32 * j) * grow;
                                for (int side = -1; side <= 1; side += 2)
                                    Put(o, FxShape.Shard, FxRamp.Cold, 14 - 4 * (j - 1), 1, Cos(angle) * at + Cos(angle + side * 60) * 6, Sin(angle) * at + Sin(angle + side * 60) * 6, alpha, angle + side * 60, true);
                            }
                            float born = B + 0.14f + arm * 0.05f;
                            if (In(t, born, born + 0.24f)) Put(o, FxShape.Glint, FxRamp.Cold, t - born < 0.12f ? 11 : 7, 2, Cos(angle) * Math.Min(R, 104), Sin(angle) * Math.Min(R, 104));
                        }
                    }
                    if (In(t, B, B + 0.3f)) Put(o, FxShape.Glint, FxRamp.Cold, 11, 2, 0, Body, 1 - U(t, B + 0.15f, B + 0.3f));
                    FxLayers.Shock(o, FxRamp.Cold, t, B, 60, life: 0.36f);
                    Reach(o, FxRamp.Cold, t, B, R, 3, 0.5f, strokes: 18);
                    Float(o, FxShape.Dot, FxRamp.Cold, 1, 3, 10, t, 0.5f, 1.3f, R * 0.7f, -8, seed, cy: 10);
                    return 1.3f;
                }
                case "glacier":
                {
                    // A wall of ice heaves up in a half ring just past the true reach, in front only, from the middle
                    // out to both sides, and the floor inside it freezes; it stands, then goes dull as the real ice
                    // takes its place.
                    Gather(o, FxRamp.Cold, t, 0.12f, R * 0.5f, 8, seed);
                    const float B = 0.12f;
                    if (In(t, B, B + 0.26f)) Put(o, FxShape.Smear, FxRamp.Cold, SkillFxArt.Step4(R * (0.4f + 0.6f * Out(U(t, B, B + 0.14f)))), 180, 0, 0, 1 - U(t, B + 0.12f, B + 0.26f), face - 90);
                    if (In(t, B, B + 0.08f)) FxLayers.Light(o, FxRamp.Cold, R * 1.5f, 1, dx * R * 0.4f, dy * R * 0.4f, 3);
                    if (In(t, B, 0.8f)) FxLayers.Light(o, FxRamp.Cold, R * 1.4f, 0.75f * (1 - U(t, 0.45f, 0.8f)), dx * R * 0.4f, dy * R * 0.4f);
                    if (In(t, B, 1.1f))
                    {
                        float alpha = U(t, B, B + 0.1f) * U(1.1f - t, 0, 0.3f);
                        for (int k = -1; k <= 1; k++)
                            Put(o, FxShape.Wash, FxRamp.Cold, SkillFxArt.Step4(R * 0.9f), (seed + k) & 3, Cos(face + k * 55) * R * 0.52f, Sin(face + k * 55) * R * 0.52f, alpha, 0, true);
                    }
                    const int blocks = 11;
                    for (int i = 0; i < blocks; i++)
                    {
                        int from = i - blocks / 2;
                        float angle = face + from * 17, born = B + Math.Abs(from) * 0.035f;
                        if (!In(t, born, 1.1f)) continue;
                        float up = Out(U(t, born, born + 0.1f)), alpha = 1 - U(t, 0.85f, 1.1f);
                        float x = Cos(angle) * (R + 6), y = Sin(angle) * (R + 6);
                        int tall = 2 * (int)Math.Round((6 + ((i & 1) == 0 ? 18 : 12) * up) / 2);
                        float lean = 90 + (float)Math.Cos(angle / Deg) * 10;
                        Put(o, FxShape.Shard, FxRamp.Cold, tall, (i & 1) == 0 ? 1 : 2, x + Cos(lean) * tall * 0.3f, y + Sin(lean) * tall * 0.3f, alpha, lean);
                        if (In(t, born + 0.08f, born + 0.2f) && (i & 1) == 0) Put(o, FxShape.Glint, FxRamp.Cold, 7, 1, x + Cos(lean) * tall * 0.8f, y + Sin(lean) * tall * 0.8f);
                        if (In(t, born, born + 0.3f)) Put(o, FxShape.Smoke, FxRamp.Mist, 7, (int)(U(t, born, born + 0.3f) * 3.9f), x, y + 2, 0.4f * (1 - U(t, born, born + 0.3f)));
                    }
                    FxLayers.Shock(o, FxRamp.Cold, t, B, R / 1.3f, life: 0.3f);
                    Fly(o, FxShape.Shard, FxRamp.Cold, 4, 0, 8, t, B + 0.04f, 0.34f, R * 0.5f, R * 1.15f, seed, hop: 8, aimed: true, cone: 180, toward: face);
                    return 1.1f;
                }
            }
            return 0;
        }

        static void KitShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int seed = c.Seed, flicker = (int)(t / 0.04f);
            switch (skill)
            {
                case "ball_lightning":
                {
                    // A slow ball of light that boils, arcs licking out of it, and every 0.4 s a ring thrown out to
                    // what it strikes.
                    float beat = Frac(t / 0.4f), reach = c.Mark > 0 ? c.Mark : Pop;
                    Put(o, FxShape.Edge, FxRamp.Bolt, SkillFxArt.Even(2 * reach * (0.3f + 0.7f * Out(U(beat, 0, 0.5f)))), beat < 0.3f ? 2 : 1, 0, 0, 0.9f * (1 - beat), 0, true);
                    Put(o, FxShape.Lump, FxRamp.Bolt, 16, 3 * 4 + (flicker & 3), 0, 0, 0.8f);
                    Put(o, FxShape.Lump, FxRamp.Bolt, 12, 1 * 4 + ((flicker + 1) & 3), 0, 0);
                    Put(o, FxShape.Lump, FxRamp.Bolt, 6, (flicker + 2) & 3, dx, dy + 1);
                    for (int i = 0; i < 4; i++)
                    {
                        if ((flicker + i) % 3 == 2) continue;
                        float angle = i * 90 + flicker * 37 + seed;
                        Put(o, FxShape.Bolt, FxRamp.Bolt, 12, (seed + i + flicker) % 6, Cos(angle) * 11, Sin(angle) * 11, 1, angle);
                    }
                    if (beat < 0.25f)
                        for (int i = 0; i < 3; i++) Zap(o, t, 0, 0, Cos(i * 120 + flicker * 29) * reach * 0.8f, Sin(i * 120 + flicker * 29) * reach * 0.7f, seed + i, false, 1 - beat * 4);
                    FxLayers.Light(o, FxRamp.Bolt, 26, (flicker & 1) == 0 ? 0.75f : 0.55f, 0, -6, 2);
                    break;
                }
                case "ice_bolt":
                    // A stout bolt of ice, a short pale tail, two motes behind.
                    Put(o, FxShape.Streak, FxRamp.Cold, 10, 1, -dx * 11, -dy * 11, 0.7f, face);
                    Trail(o, FxShape.Dot, FxRamp.Cold, t, c, 2, 8, 10, 3, 0, true);
                    Put(o, FxShape.Shard, FxRamp.Cold, 10, 2, -dx * 2, -dy * 2, 1, face);
                    break;
                case "frost_spear":
                {
                    // A long spear with a pale wake wide behind it and frost winding round the shaft.
                    Put(o, FxShape.Streak, FxRamp.Mist, 36, 3, -dx * 34, -dy * 34, 0.5f, face);
                    Put(o, FxShape.Streak, FxRamp.Cold, 28, 2, -dx * 22, -dy * 22, 0.9f, face);
                    for (int k = 1; k <= 6; k++)
                    {
                        float back = 4 + k * 5, aside = (float)Math.Sin(k * 1.3 - t * 36) * 4;
                        Put(o, FxShape.Dot, FxRamp.Cold, k < 3 ? 2 : 1, k < 4 ? 3 : 2, -dx * back - dy * aside, -dy * back + dx * aside, 1 - k / 7f);
                    }
                    Put(o, FxShape.Spear, FxRamp.Cold, 26, 0, -dx * 6, -dy * 6, 1, face);
                    Put(o, FxShape.Glint, FxRamp.Cold, 5, flicker & 1, dx * 6, dy * 6);
                    FxLayers.Light(o, FxRamp.Cold, 18, 0.5f, 0, -6);
                    break;
                }
            }
        }

        static float KitHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            int seed = c.Seed, flicker = (int)(t / 0.04f);
            switch (skill)
            {
                case "ball_lightning":
                {
                    // It goes off: a ball of light, bolts thrown out to the true reach like a star, a burn.
                    R = Math.Max(12, R);
                    if (In(t, 0, 0.7f)) Put(o, FxShape.Scorch, FxRamp.Smoke, 20, 4 + (seed & 3), 0, -2, 0.85f * (1 - U(t, 0.4f, 0.7f)), 0, true);
                    if (t < 0.08f) FxLayers.Light(o, FxRamp.Bolt, R * 2.4f, 1, 0, 0, 3);
                    if (t < 0.4f) FxLayers.Light(o, FxRamp.Bolt, R * 1.8f, 0.85f * (1 - t / 0.4f), 0, 0, 1);
                    FxLayers.Ball(o, FxRamp.Bolt, t, 0, R * 0.6f, seed);
                    FxLayers.Shock(o, FxRamp.Bolt, t, 0, R / 1.3f, life: 0.28f);
                    Ring(o, FxRamp.Bolt, t, 0, R, 2, 0.08f, 0.3f);
                    float flick = Flicker(t);
                    if (flick > 0)
                        for (int i = 0; i < 6; i++) Zap(o, t, 0, 0, Cos(i * 60 + seed) * R, Sin(i * 60 + seed) * R * 0.9f, seed + i * 3, false, flick);
                    FxLayers.Embers(o, FxRamp.Bolt, 10, t, 0.02f, R * 0.8f, seed, life: 0.3f);
                    return 0.7f;
                }
                case "ice_bolt":
                    // It breaks small: a star, four chips, a spot of frost.
                    if (In(t, 0, 0.06f)) Put(o, FxShape.Glint, FxRamp.Cold, 7, 2, 0, 0);
                    if (In(t, 0, 0.4f)) Put(o, FxShape.Wash, FxRamp.Cold, 12, seed & 3, 0, -4, U(0.4f - t, 0, 0.2f), 0, true);
                    Fly(o, FxShape.Shard, FxRamp.Cold, 4, 0, 4, t, 0, 0.26f, 2, 10, seed, hop: 4, aimed: true, cone: 200, toward: face + 180);
                    Fly(o, FxShape.Dot, FxRamp.Cold, 1, 3, 3, t, 0, 0.3f, 1, 7, seed + 1, rise: 5);
                    return 0.4f;
                case "frost_spear":
                    // It goes through: a star, streaks driven on past, splinters thrown out to both sides.
                    if (In(t, 0, 0.08f))
                    {
                        Put(o, FxShape.Glint, FxRamp.Cold, 11, 1, 0, 0);
                        FxLayers.Light(o, FxRamp.Cold, 28, 0.9f, 0, 0, 3);
                    }
                    FxLayers.Shock(o, FxRamp.Cold, t, 0, 10, life: 0.2f);
                    Fly(o, FxShape.Streak, FxRamp.Cold, 8, 2, 5, t, 0, 0.2f, 3, 22, seed, aimed: true, cone: 40, toward: face);
                    for (int side = -1; side <= 1; side += 2)
                        Fly(o, FxShape.Shard, FxRamp.Cold, 6, 0, 3, t, 0, 0.3f, 2, 13, seed + side, hop: 3, aimed: true, cone: 50, toward: face + side * 90);
                    Puffs(o, FxRamp.Mist, 2, t, 0.04f, 0.45f, 1, 6, seed, 6, 0.32f, rise: 3);
                    if ((flicker & 1) == 0 && In(t, 0.1f, 0.3f)) Put(o, FxShape.Glint, FxRamp.Cold, 3, 0, Cos(face) * 8, Sin(face) * 8);
                    return 0.45f;
            }
            return 0;
        }

        static void KitLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            switch (skill)
            {
                case "flame_shield":
                {
                    // One arc of fire going round the body, a tongue riding each end of it, and a faint line on the
                    // floor at what it burns.
                    float turn = t * 150;
                    Put(o, FxShape.Crescent, FxRamp.Fire, 12, 90, 0, Body, 0.7f, turn);
                    Put(o, FxShape.Crescent, FxRamp.Fire, 12, 60, 0, Body, 0.45f, turn + 180);
                    Put(o, FxShape.Flame, FxRamp.Fire, 5, (int)(t * 12), Cos(turn + 45) * 12, Body + Sin(turn + 45) * 10 + 2, 0.8f);
                    Put(o, FxShape.Edge, FxRamp.Fire, SkillFxArt.Even(2 * ShieldReach), 1, 0, 0, 0.28f + 0.08f * (float)Math.Sin(t * 5), 0, true);
                    FxLayers.Light(o, FxRamp.Fire, 22, 0.32f + 0.06f * (float)Math.Sin(t * 9), 0, Body);
                    break;
                }
                case "static_charge":
                {
                    // At the weapon hand: a small arc that jumps and goes out, a mote going round.
                    float hx = dx * 7, hy = 6 + dy * 5, cycle = t / 0.35f, p = Frac(cycle);
                    int index = (int)Math.Floor(cycle);
                    if (p < 0.6f && (int)(p * 30) % 3 != 2)
                    {
                        float angle = Rnd(c.Seed, index, 67) * 360;
                        Put(o, FxShape.Bolt, FxRamp.Bolt, 8, (index + (int)(p * 25)) % 6, hx + Cos(angle) * 3, hy + Sin(angle) * 3, 0.95f, angle);
                        FxLayers.Light(o, FxRamp.Bolt, 14, 0.4f, hx, hy, 2);
                    }
                    Put(o, FxShape.Dot, FxRamp.Bolt, 1, 3, hx + Cos(t * 420) * 4, hy + Sin(t * 420) * 4, 0.8f);
                    break;
                }
                case "static_field":
                {
                    // The dotted line at its reach, stepping round, and now and then a small arc somewhere along it.
                    Put(o, FxShape.Dashes, FxRamp.Bolt, SkillFxArt.Even(2 * FieldReach), (int)(t * 4) & 1, 0, 0, 0.4f, 0, true);
                    float cycle = t / 0.5f, p = Frac(cycle);
                    int index = (int)Math.Floor(cycle);
                    if (p < 0.24f && (int)(p * 30) % 3 != 2)
                    {
                        float angle = Rnd(c.Seed, index, 68) * 360;
                        Put(o, FxShape.Bolt, FxRamp.Bolt, 12, (index + (int)(p * 25)) % 6, Cos(angle) * FieldReach, Sin(angle) * FieldReach, 0.9f, angle + 90);
                    }
                    break;
                }
                case "ice_armor":
                {
                    // Three plates of ice going slowly round the body, the far ones dimmer; a glint now and then.
                    for (int k = 0; k < 3; k++)
                    {
                        float angle = t * 80 + k * 120, depth = Sin(angle);
                        Put(o, FxShape.Shard, FxRamp.Cold, 6, 2, Cos(angle) * 11, Body + depth * 5, depth > 0 ? 0.45f : 0.85f, 90);
                    }
                    float p = Frac(t / 1.4f);
                    if (p < 0.12f) Put(o, FxShape.Glint, FxRamp.Cold, 5, p < 0.07f ? 2 : 0, -5, 13);
                    break;
                }
                case "chill_aura":
                {
                    // A thin line breathing at its reach, flakes drifting in toward the body, a breath of mist at the feet.
                    Put(o, FxShape.Edge, FxRamp.Cold, SkillFxArt.Even(2 * AuraReach), 1, 0, 0, 0.26f + 0.1f * (float)Math.Sin(t * 3), 0, true);
                    for (int k = 0; k < 5; k++)
                    {
                        float p = Frac(t / 1.6f + k / 5f), angle = k * 72 + 31 + 50 * p, far = AuraReach * (0.95f - 0.6f * p);
                        Put(o, FxShape.Dot, FxRamp.Cold, 1, 3, Cos(angle) * far, Sin(angle) * far * 0.9f, 0.8f * Math.Min(1, 4 * p * (1 - p)));
                    }
                    float q = Frac(t / 1.1f);
                    Put(o, FxShape.Smoke, FxRamp.Mist, 7, (int)(q * 3.9f), (float)Math.Sin(t * 2) * 4, 2 + 3 * q, 0.3f * (1 - q));
                    break;
                }
            }
        }
    }
}
