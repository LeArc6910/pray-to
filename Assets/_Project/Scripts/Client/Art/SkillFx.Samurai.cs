using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The samurai's skills (Docs/ClassW2/samurai.md). Each has its own effect below, in cherry pink and steel: thin
    // lines of light for the draws, crescents for the moons, petals off every cut. The borrowed list is kept for a
    // skill added later (SkillFx.Rogue.cs's Lender reads it with the rogue's and the necromancer's).
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> SamuraiBorrowed = new Dictionary<string, string>
        {
            ["iaido"] = "blood_slash",
            ["sheathe"] = "iron_skin",
            ["waning_moon"] = "crush",
            ["retreat_slash"] = "charge",
            ["foresight"] = "war_cry",
            ["gale_slash"] = "leap_strike",
            ["blossom_cut"] = "frost_ring",
            ["still_water"] = "frenzy",
            ["flying_swallow"] = "volley",
            ["triple_draw"] = "blade_storm",
            ["no_mind"] = "flame_brand",
            ["issen"] = "thunderclap",
            ["senbonzakura"] = "blizzard",
        };

        // ---- this class's own effects (SkillFx.W2.cs): a skill named here is drawn below and no longer borrows ----

        static readonly HashSet<string> BlossomOwn = new HashSet<string>
        {
            "iaido", "sheathe", "waning_moon", "retreat_slash", "foresight", "gale_slash", "blossom_cut", "still_water", "flying_swallow", "triple_draw", "no_mind", "issen", "senbonzakura",
        };

        // Buffs and stances whose cue stays while they run: the hand on the hilt, the eye that reads the blow, the
        // still water and the empty mind.
        static bool BlossomLoops(string skill) => skill == "sheathe" || skill == "foresight" || skill == "still_water" || skill == "no_mind";

        // Skills that are no projectile and still strike away from the caster (the host says where): the petals go
        // on cutting where the thousand blossoms were loosed, long after the cast.
        static bool BlossomStrikesElsewhere(string skill) => skill == "senbonzakura";

        const FxRamp Pink = FxRamp.Blossom;

        // A cut's length in steps of four pixels (a line may be longer than Step4 allows).
        static int CutLength(float length) => Math.Max(4, 4 * (int)Math.Round(length / 4));

        // The line a cut leaves, centred on a point: full at once, then thinner, then breaking up.
        static void Slash(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float length, int thick, float cx, float cy, float angle, float alpha = 1)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int now = u < 0.35f ? thick : Math.Max(1, thick - 1), faded = u < 0.45f ? 0 : u < 0.75f ? 1 : 2;
            Put(o, FxShape.Cut, ramp, CutLength(length), now + 4 * faded, cx, cy, alpha * (u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f), angle);
        }

        // The same drawn from the sheath: it runs out from where the hand is to its whole length in a twentieth of a second.
        static void SwordDraw(List<FxStamp> o, FxRamp ramp, float t, float from, float life, float length, int thick, float x, float y, float angle, float alpha = 1)
        {
            float gone = length * Out(U(t, from, from + 0.05f));
            Slash(o, ramp, t, from, life, gone, thick, x + Cos(angle) * gone / 2, y + Sin(angle) * gone / 2, angle, alpha);
        }

        // Petals thrown out from a point: out fast, then tumbling and sinking.
        static void PetalsOut(List<FxStamp> o, int count, float t, float from, float life, float near, float far, int seed, float cx = 0, float cy = Body,
            float cone = 360, float toward = 0, float sink = 7)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from) / (life * (0.7f + 0.3f * Rnd(seed, i, 321)));
                if (u >= 1) continue;
                float angle = toward + ((i + Rnd(seed, i, 322)) / count - 0.5f) * cone;
                float distance = near + (far * (0.55f + 0.45f * Rnd(seed, i, 323)) - near) * Out(u);
                float sway = (float)Math.Sin(u * 7 + i * 1.7f) * 2 * u;
                Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 9) + i) & 3, cx + Cos(angle) * distance + sway, cy + Sin(angle) * distance - sink * u * u,
                    u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f, (i * 3 + (int)(t * 6)) % 8 * 45);
            }
        }

        // Petals shaken loose all along a cut: each drifts aside from the line, lifts a little and sinks.
        static void PetalsAlong(List<FxStamp> o, int count, float t, float from, float life, float x, float y, float dx, float dy, float length, int seed)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from) / (life * (0.7f + 0.3f * Rnd(seed, i, 324)));
                if (u >= 1) continue;
                float along = length * (i + 0.5f + 0.6f * (Rnd(seed, i, 325) - 0.5f)) / count;
                float aside = (Rnd(seed, i, 326) < 0.5f ? -1 : 1) * (3 + (5 + 9 * Rnd(seed, i, 327)) * Out(u));
                Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 9) + i) & 3, x + dx * along - dy * aside, y + dy * along + dx * aside + 4 * (float)Math.Sin(u * Math.PI) - 7 * u * u,
                    u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f, (i * 3 + (int)(t * 6)) % 8 * 45);
            }
        }

        static float BlossomCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            // The hilt, at the hip on the side faced.
            float hx = dx * 5, hy = Body + dy * 5;
            int seed = c.Seed;
            switch (skill)
            {
                case "iaido":
                {
                    // One thin line of light out of the sheath to the whole reach and gone: a glint at the hilt as
                    // it leaves, one at the point where it stops, a pink afterimage under it, petals shaken off it.
                    const float life = 0.46f;
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Steel, t < 0.05f ? 9 : 5, 1, hx, hy, 1 - U(t, 0.05f, 0.1f));
                    SwordDraw(o, Pink, t, 0.03f, 0.4f, R - 5, 3, hx, hy - 1, face, 0.7f);
                    SwordDraw(o, Steel, t, 0.02f, 0.24f, R - 5, 2, hx, hy, face);
                    if (In(t, 0.06f, 0.2f)) Put(o, FxShape.Glint, Steel, t < 0.12f ? 9 : 5, 2, dx * R, Body + dy * R, 1 - U(t, 0.12f, 0.2f));
                    PetalsAlong(o, 5, t, 0.08f, 0.38f, hx, hy, dx, dy, R - 5, seed);
                    if (In(t, 0, 0.26f)) FxLayers.Light(o, Steel, R * 0.7f, 0.6f * (1 - U(t, 0.08f, 0.26f)), dx * R * 0.5f, Body + dy * R * 0.5f, 2);
                    return life;
                }
                case "sheathe":
                {
                    // The blade slid home: a line of steel drawn back into the sheath, the click of the guard (a
                    // glint, a small ring), and the air drawn in after it to the hand that waits.
                    const float life = 0.52f, click = 0.18f;
                    if (In(t, 0, click))
                    {
                        float u = U(t, 0, click);
                        int length = 2 * (int)Math.Round((20 - 16 * u * u) / 2);
                        Put(o, FxShape.Streak, Steel, length, 2, hx + dx * length / 2, hy + dy * length / 2, 1, face + 180);
                    }
                    if (In(t, click, click + 0.16f)) Put(o, FxShape.Glint, Steel, t < click + 0.07f ? 11 : 7, 2, hx, hy, 1 - U(t, click + 0.07f, click + 0.16f));
                    Ring(o, Steel, t, click, 8, 1, 0.08f, 0.2f, hx, hy);
                    if (In(t, click, life))
                    {
                        float u = U(t, click, life);
                        Put(o, FxShape.Edge, Pink, SkillFxArt.Even(34 - 20 * Out(u)), 1, 0, 0, 0.3f + 0.5f * (1 - u), 0, true);
                        for (int i = 0; i < 6; i++)
                        {
                            float turn = i * 60 + 40 * Rnd(seed, i, 331), far = 5 + 15 * (1 - Out(u)) * (0.7f + 0.3f * Rnd(seed, i, 332));
                            Put(o, FxShape.Streak, Pink, 5, 1, hx + Cos(turn) * far, hy + Sin(turn) * far, 0.4f + 0.5f * (1 - u), turn + 180);
                        }
                    }
                    if (In(t, click, click + 0.2f)) FxLayers.Light(o, Pink, 20, 0.5f * (1 - U(t, click, click + 0.2f)), hx, hy);
                    return life;
                }
                case "waning_moon":
                {
                    // Three moons, one behind another: each a pale crescent across the front (120 degrees) hung a
                    // little aslant of the last, the third level and the largest, pink within the steel.
                    const float life = 0.56f, each = 0.26f;
                    for (int k = 0; k < 3; k++)
                    {
                        float from = k * 0.09f;
                        if (!In(t, from, from + each)) continue;
                        float u = U(t, from, from + each), alpha = u < 0.5f ? 1 : 1 - (u - 0.5f) / 0.5f;
                        float tilt = face + (k == 0 ? 30 : k == 1 ? -30 : 0), grown = (k == 2 ? 0.85f : 0.7f) + 0.15f * Out(u);
                        Put(o, FxShape.Moon, Pink, SkillFxArt.Step4(R * grown - 3), 100, 0, Body, alpha * 0.8f, tilt);
                        Put(o, FxShape.Moon, Steel, SkillFxArt.Step4(R * grown), 120, 0, Body, alpha, tilt);
                    }
                    if (In(t, 0.2f, 0.34f))
                    {
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Glint, Steel, 5, 0, Cos(face + side * 58) * R, Body + Sin(face + side * 58) * R, 1 - U(t, 0.26f, 0.34f));
                    }
                    PetalsOut(o, 5, t, 0.2f, 0.36f, R * 0.5f, R * 1.1f, seed, 0, Body, 110, face);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, Pink, R, 0.5f * (1 - U(t, 0.2f, 0.4f)), dx * R * 0.5f, Body + dy * R * 0.5f);
                    return life;
                }
                case "retreat_slash":
                {
                    // The cut is left where they stood (a crescent across that front) and they are already gone
                    // back from it: afterimages down the way, lines drawn out behind the blade, dust where they stop.
                    const float life = 0.5f;
                    float L = c.Length, sx = dx * L, sy = dy * L;
                    if (In(t, 0, 0.28f))
                    {
                        float u = U(t, 0, 0.28f), alpha = u < 0.5f ? 1 : 1 - (u - 0.5f) / 0.5f;
                        Put(o, FxShape.Moon, Pink, SkillFxArt.Step4(R * (0.7f + 0.2f * Out(u)) - 4), 110, sx, sy + Body, alpha * 0.8f, face);
                        Put(o, FxShape.Moon, Steel, SkillFxArt.Step4(R * (0.8f + 0.2f * Out(u))), 120, sx, sy + Body, alpha, face);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float at = L * (1 - (k + 0.3f) / 3.3f), from = k * 0.05f;
                        if (In(t, 0, from + 0.2f)) Put(o, FxShape.Ghost, Pink, 1, 0, dx * at, dy * at, 0.4f * (1 - U(t, from, from + 0.2f)));
                    }
                    if (In(t, 0, 0.24f))
                    {
                        float u = t / 0.24f;
                        for (int i = 0; i < 5; i++)
                        {
                            float far = L * (0.12f + 0.18f * i), side = (Rnd(seed, i, 333) - 0.5f) * 12;
                            Put(o, FxShape.Streak, (i & 1) == 0 ? Pink : Steel, 10, 1, dx * far - dy * side, Body + dy * far + dx * side, 1 - u, face);
                        }
                    }
                    Puffs(o, FxRamp.Dust, 3, t, 0.06f, life, 2, 8, seed, 5, 0.5f, 0, 0, 3);
                    PetalsOut(o, 5, t, 0.08f, 0.42f, R * 0.4f, R, seed, sx, sy + Body, 130, face);
                    // One petal come all the way back with them.
                    if (In(t, 0.2f, life)) Put(o, FxShape.Petal, Pink, 5, (int)(t * 9) & 3, dx * (10 - 20 * (t - 0.2f)), Body + 6 - 24 * (t - 0.2f), 1 - 0.6f * U(t, 0.4f, life));
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, Pink, R, 0.5f * (1 - U(t, 0.1f, 0.3f)), sx + dx * R * 0.5f, sy + Body);
                    return life;
                }
                case "foresight":
                {
                    // The blow read before it comes: a ring of sight closes on the body, a thin line crosses the
                    // eyes and the blade shows an inch of steel.
                    const float life = 0.34f;
                    if (In(t, 0, 0.3f))
                    {
                        float u = U(t, 0, 0.2f);
                        Put(o, FxShape.Reticle, Pink, SkillFxArt.Even(44 - 22 * Out(u)), 0, 0, Body, 0.5f + 0.5f * u - U(t, 0.2f, 0.3f) * 0.5f);
                    }
                    Slash(o, Steel, t, 0.08f, 0.26f, 22, 1, 0, Body + 8, 0);
                    if (In(t, 0.1f, life)) Put(o, FxShape.Glint, Steel, t < 0.18f ? 7 : 5, 1, hx, hy, 1 - 0.6f * U(t, 0.18f, life));
                    return life;
                }
                case "gale_slash":
                {
                    // Through and past in one line: the cut lies the whole way they went, crescents of wind are
                    // thrown on down it after them, the air is drawn along both sides and petals whirl up behind.
                    const float life = 0.6f;
                    float L = c.Length, bx = -dx, by = -dy;
                    Slash(o, Pink, t, 0.02f, 0.44f, L + 12, 3, bx * L / 2, Body - 1 + by * L / 2, face, 0.7f);
                    Slash(o, Steel, t, 0, 0.28f, L + 12, 2, bx * L / 2, Body + by * L / 2, face);
                    for (int k = 0; k < 3; k++)
                    {
                        float from = 0.03f * k;
                        if (!In(t, from, from + 0.34f)) continue;
                        float u = U(t, from, from + 0.34f), back = L * (0.85f - 0.3f * k) - 30 * Out(u);
                        Put(o, FxShape.Moon, k == 1 ? Pink : FxRamp.Wind, 14 - 2 * k, 110, bx * (back + 14 - 2 * k), Body + by * (back + 14 - 2 * k), u < 0.4f ? 1 : 1 - (u - 0.4f) / 0.6f, face);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float at = L * (0.7f - 0.4f * k), from = k * 0.05f;
                        if (In(t, 0, from + 0.18f)) Put(o, FxShape.Ghost, FxRamp.Wind, 1, 0, bx * at, by * at, 0.3f * (1 - U(t, from, from + 0.18f)));
                    }
                    if (In(t, 0, 0.3f))
                    {
                        float u = t / 0.3f;
                        for (int i = 0; i < 8; i++)
                        {
                            float back = L * Rnd(seed, i, 334) - 20 * Out(u), side = ((i & 1) == 0 ? -1 : 1) * (5 + 5 * Rnd(seed, i, 335));
                            Put(o, FxShape.Streak, FxRamp.Wind, 8 + 4 * (i % 3), 1, bx * back - dy * side, Body + by * back + dx * side, 0.8f * (1 - u), face);
                        }
                    }
                    Puffs(o, FxRamp.Wind, 3, t, 0, 0.36f, 2, 9, seed, 5, 0.5f, bx * L, by * L, 4);
                    PetalsAlong(o, 7, t, 0.1f, 0.5f, bx * L, Body + by * L, dx, dy, L, seed);
                    if (In(t, 0.02f, 0.16f)) Put(o, FxShape.Glint, Steel, t < 0.09f ? 9 : 5, 2, dx * 8, Body + dy * 8, 1 - U(t, 0.09f, 0.16f));
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, FxRamp.Wind, 30, 0.5f * (1 - U(t, 0.1f, 0.3f)), bx * L * 0.4f, Body + by * L * 0.4f);
                    return life;
                }
                case "blossom_cut":
                {
                    // One turn of the blade all the way round, and where it passed a flower stands open for a
                    // moment: five petals of light at the true reach, then petals in earnest thrown out past it.
                    const float life = 0.8f;
                    if (In(t, 0, 0.26f))
                    {
                        float u = U(t, 0, 0.22f), alpha = 1 - U(t, 0.16f, 0.26f), turn = face + 330 * Out(u);
                        Put(o, FxShape.Smear, Pink, SkillFxArt.Step4(R), 150, 0, Body, alpha, turn);
                        Put(o, FxShape.Smear, Steel, SkillFxArt.Step4(R * 0.7f), 150, 0, Body, alpha * 0.7f, turn + 180);
                    }
                    Ring(o, Pink, t, 0.08f, R, 2, 0.12f, 0.34f, 0, 0, true);
                    if (In(t, 0.1f, 0.42f))
                    {
                        float u = U(t, 0.1f, 0.42f), alpha = u < 0.4f ? 1 : 1 - (u - 0.4f) / 0.6f;
                        for (int k = 0; k < 5; k++)
                            Put(o, FxShape.Moon, (k & 1) == 0 ? Pink : Steel, SkillFxArt.Step4(R * (0.7f + 0.25f * Out(u))), 56, 0, Body, alpha, face + 36 + k * 72);
                    }
                    PetalsOut(o, 14, t, 0.1f, 0.68f, R * 0.35f, R * 1.15f, seed, 0, Body, sink: 10);
                    if (In(t, 0.08f, 0.22f)) Put(o, FxShape.Glint, Pink, 9, 2, 0, Body + 4, 1 - U(t, 0.14f, 0.22f));
                    if (In(t, 0, 0.45f)) FxLayers.Light(o, Pink, R * 1.1f, 0.7f * (1 - U(t, 0.15f, 0.45f)), 0, Body);
                    return life;
                }
                case "still_water":
                {
                    // A drop falls into still water: three rings run out over the floor one after another, slow
                    // and thin, a clear glint over the head, a single petal come to rest on it.
                    const float life = 0.95f, lands = 0.12f;
                    if (In(t, 0, lands))
                    {
                        float u = t / lands;
                        Put(o, FxShape.Streak, FxRamp.Mist, 8, 1, 0, 34 * (1 - u * u) + 4, 1, -90);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float from = lands + k * 0.17f;
                        if (!In(t, from, from + 0.46f)) continue;
                        float u = U(t, from, from + 0.46f);
                        Put(o, FxShape.Edge, k == 1 ? Pink : FxRamp.Mist, SkillFxArt.Even(8 + (40 + 6 * k) * Out(u)), u < 0.3f ? 2 : 1, 0, 0, 1 - u * u, 0, true);
                    }
                    if (In(t, lands, lands + 0.1f)) Put(o, FxShape.Dot, FxRamp.Mist, 2, 3, 0, 3 + 30 * (t - lands), 1 - U(t, lands, lands + 0.1f));
                    if (In(t, lands, 0.6f)) Put(o, FxShape.Glint, FxRamp.Mist, t < 0.3f ? 9 : 7, 0, 0, Body + 15, 1 - U(t, 0.35f, 0.6f));
                    if (In(t, 0.3f, life))
                    {
                        float u = U(t, 0.3f, life);
                        Put(o, FxShape.Petal, Pink, 5, u < 0.5f ? ((int)(t * 8) & 3) : 0, 9 + 2 * (float)Math.Sin(u * 5), 14 * (1 - Out(u)) - 3, 1 - 0.6f * U(t, 0.75f, life));
                    }
                    if (In(t, lands, 0.6f)) FxLayers.Light(o, FxRamp.Mist, 24, 0.45f * (1 - U(t, 0.3f, 0.6f)), 0, 4);
                    return life;
                }
                case "flying_swallow":
                {
                    // The flick that looses it: a short crescent off the blade the way faced and a glint at the
                    // hand. The swallow itself is the shot.
                    const float life = 0.42f;
                    if (In(t, 0, 0.2f))
                    {
                        float u = U(t, 0, 0.2f);
                        Put(o, FxShape.Moon, Steel, SkillFxArt.Step4(10 + 6 * Out(u)), 100, 0, Body, 1 - u, face);
                    }
                    if (In(t, 0.02f, 0.14f)) Put(o, FxShape.Glint, Steel, 7, 1, hx, hy, 1 - U(t, 0.08f, 0.14f));
                    PetalsOut(o, 3, t, 0.04f, 0.3f, 4, 14, seed, hx, hy, 90, face + 180, 4);
                    // One petal left turning where the hand was, after the cut has gone.
                    if (In(t, 0.1f, life)) Put(o, FxShape.Petal, Pink, 5, (int)(t * 9) & 3, hx - dx * 6 + 2 * (float)Math.Sin(t * 14), hy + 6 - 30 * (t - 0.1f), 1 - 0.7f * U(t, 0.3f, life));
                    return life;
                }
                case "triple_draw":
                {
                    // Three draws on one breath: three lines fanned a little apart, each with its glint at the
                    // hilt and at the point, the third straight down the middle and the heaviest.
                    const float life = 0.66f;
                    for (int k = 0; k < 3; k++)
                    {
                        float from = k * 0.1f, turn = face + (k == 0 ? -9 : k == 1 ? 9 : 0);
                        SwordDraw(o, Pink, t, from + 0.01f, 0.34f, R - 5, 3, hx, hy - 1, turn, 0.6f);
                        SwordDraw(o, Steel, t, from, k == 2 ? 0.3f : 0.2f, R - 5, k == 2 ? 3 : 2, hx, hy, turn);
                        if (In(t, from, from + 0.05f)) Put(o, FxShape.Glint, Steel, 7, 1, hx, hy);
                        if (In(t, from + 0.04f, from + 0.14f)) Put(o, FxShape.Glint, k == 2 ? Pink : Steel, k == 2 ? 9 : 5, 2, hx + Cos(turn) * (R - 5), hy + Sin(turn) * (R - 5), 1 - U(t, from + 0.08f, from + 0.14f));
                    }
                    PetalsAlong(o, 8, t, 0.24f, 0.42f, hx, hy, dx, dy, R - 5, seed);
                    if (In(t, 0, 0.44f)) FxLayers.Light(o, Steel, R * 0.7f, (0.45f + 0.25f * (1 - Frac(t / 0.1f))) * (1 - U(t, 0.3f, 0.44f)), dx * R * 0.5f, Body + dy * R * 0.5f, 2);
                    return life;
                }
                case "no_mind":
                {
                    // Everything let go: two thin rings close on the body out of the air and are gone, and what
                    // is left is a small clear light over the head and a thread or two of breath going up.
                    const float life = 0.9f;
                    for (int k = 0; k < 2; k++)
                    {
                        float from = k * 0.12f;
                        if (!In(t, from, from + 0.36f)) continue;
                        float u = U(t, from, from + 0.36f);
                        Put(o, FxShape.Edge, k == 0 ? Steel : Pink, SkillFxArt.Even(60 - 46 * Out(u)), 1, 0, Body, 0.3f + 0.7f * u);
                    }
                    if (In(t, 0.36f, life)) Put(o, FxShape.Glint, Steel, t < 0.5f ? 9 : 5, 0, 0, Body + 16, 1 - 0.7f * U(t, 0.55f, life));
                    if (In(t, 0.3f, life))
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float from = 0.3f + i * 0.1f, u = U(t, from, from + 0.4f);
                            if (t < from || u >= 1) continue;
                            Put(o, FxShape.Streak, Steel, 6, 1, (i - 1) * 6, Body + 4 + 18 * u, 0.6f * (1 - u), 90);
                        }
                    }
                    Puffs(o, FxRamp.Mist, 3, t, 0.3f, life, 4, 12, seed, 5, 0.35f, 0, 0, 3);
                    if (In(t, 0.3f, 0.7f)) FxLayers.Light(o, Steel, 22, 0.4f * (1 - U(t, 0.45f, 0.7f)), 0, Body, 2);
                    return life;
                }
                case "issen":
                {
                    // One flash. The way ahead goes dark as it is drawn; a single white line stands the whole
                    // length of it and nothing moves; then the cut opens all along the line at once: the line
                    // flares, cross cuts break out down it, the floor splits under it and petals come off it.
                    const float life = 1.25f, drawn = 0.1f, opens = 0.55f;
                    float reach = R - 5;
                    Gather(o, Pink, t, drawn, 24, 8, seed, hx, hy);
                    if (In(t, 0, drawn + 0.06f)) Put(o, FxShape.Glint, Steel, t < 0.05f ? 7 : 13, 2, hx, hy, 1 - U(t, drawn, drawn + 0.06f));
                    if (In(t, 0, opens + 0.16f))
                    {
                        float dark = 0.9f * Math.Min(1, t / drawn) * (1 - U(t, opens, opens + 0.16f));
                        for (int k = 0; k < 4; k++)
                        {
                            float far = reach * (k + 0.5f) / 4;
                            Put(o, FxShape.Shadow, FxRamp.Smoke, 64, 0, hx + dx * far, hy + dy * far - Body, dark, face, true);
                        }
                    }
                    if (In(t, drawn, opens))
                    {
                        float gone = reach * Out(U(t, drawn, drawn + 0.05f));
                        Put(o, FxShape.Cut, Steel, CutLength(gone), t < drawn + 0.08f ? 2 : 1, hx + dx * gone / 2, hy + dy * gone / 2, 1, face);
                        if (In(t, drawn + 0.04f, drawn + 0.2f)) Put(o, FxShape.Glint, Steel, 7, 1, hx + dx * reach, hy + dy * reach, 1 - U(t, drawn + 0.1f, drawn + 0.2f));
                    }
                    if (In(t, opens, opens + 0.45f))
                    {
                        float v = U(t, opens, opens + 0.45f);
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Cut, Pink, CutLength(reach), 3 + (v < 0.4f ? 0 : 4), hx + dx * reach / 2 - dy * side * (1 + 4 * Out(v)), hy + dy * reach / 2 + dx * side * (1 + 4 * Out(v)), 0.9f * (1 - v), face);
                        Put(o, FxShape.Cut, Steel, CutLength(reach + 8), 3 + (v < 0.35f ? 0 : v < 0.7f ? 4 : 8), hx + dx * reach / 2, hy + dy * reach / 2, 1 - v * v, face);
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        float far = reach * (0.08f + 0.14f * i), turn = face + ((i & 1) == 0 ? 58 : -58) + 24 * (Rnd(seed, i, 336) - 0.5f);
                        Slash(o, (i & 1) == 0 ? Steel : Pink, t, opens + 0.012f * i, 0.3f, 22 + 14 * Rnd(seed, i, 337), 2, hx + dx * far, hy + dy * far, turn);
                    }
                    if (In(t, opens, life))
                    {
                        int cooled = t < opens + 0.2f ? 0 : t < opens + 0.45f ? 1 : 2;
                        for (int i = 0; i < 5; i++)
                        {
                            float far = reach * (0.1f + 0.2f * i), turn = face + ((i & 1) == 0 ? 14 : -14);
                            Put(o, FxShape.Crack, Pink, 28, SkillFxArt.SplitFrame(i + seed, cooled), hx + dx * far, hy + dy * far - Body, 1 - 0.7f * U(t, life - 0.3f, life), turn, true);
                        }
                    }
                    for (int k = 0; k < 3; k++)
                        FxLayers.Embers(o, Pink, 4, t, opens, 16, seed + k, hx + dx * reach * (0.2f + 0.3f * k), hy + dy * reach * (0.2f + 0.3f * k));
                    PetalsAlong(o, 16, t, opens + 0.02f, 0.66f, hx, hy, dx, dy, reach, seed);
                    if (In(t, 0, drawn + 0.1f)) FxLayers.Light(o, Steel, 26, 0.7f, hx, hy, 3);
                    if (In(t, opens, opens + 0.4f))
                    {
                        for (int k = 0; k < 3; k++)
                            FxLayers.Light(o, Pink, reach * 0.3f, 0.9f * (1 - U(t, opens + 0.1f, opens + 0.4f)), hx + dx * reach * (0.17f + 0.33f * k), hy + dy * reach * (0.17f + 0.33f * k));
                    }
                    return life;
                }
                case "senbonzakura":
                {
                    // A thousand blossoms loosed: the floor flushes pink out to the true reach, a wave runs to its
                    // edge, blades wheel round at three distances and the petals wind out from the body in a spiral.
                    // What stays and goes on cutting is the hit's.
                    const float life = 1.3f, opens = 0.12f;
                    Gather(o, Pink, t, opens, R * 0.5f, 10, seed);
                    Floor(o, Pink, 0, t, opens, 1.2f, R, seed);
                    Ring(o, Pink, t, opens, R, 2, 0.16f, 0.4f, 0, 0, true);
                    FxLayers.Shock(o, Pink, t, opens, R / 1.3f, 0, 0, 0.36f, true);
                    if (In(t, opens, life))
                    {
                        float alpha = Math.Min(1, (t - opens) / 0.1f) * (1 - 0.8f * U(t, 0.95f, life));
                        for (int k = 0; k < 3; k++)
                        {
                            float turn = face + k * 120 + 430 * (t - opens) * (1 - 0.22f * k);
                            Put(o, FxShape.Smear, k == 1 ? Steel : Pink, SkillFxArt.Step4(R * (0.4f + 0.28f * k)), 80, 0, 4, alpha * (k == 1 ? 0.8f : 1), turn);
                        }
                        for (int i = 0; i < 26; i++)
                        {
                            float u = (t - opens - 0.016f * i) / 0.8f;
                            if (u < 0 || u >= 1) continue;
                            float far = R * (0.1f + 0.9f * Out(u)) * (0.75f + 0.25f * Rnd(seed, i, 338)), turn = i * 137.5f + 260 * u;
                            Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 10) + i) & 3, Cos(turn) * far, 4 + Sin(turn) * far * 0.9f + 6 * (float)Math.Sin(u * Math.PI),
                                u < 0.7f ? 1 : 1 - (u - 0.7f) / 0.3f, (i * 3 + (int)(t * 6)) % 8 * 45);
                        }
                    }
                    if (In(t, opens, opens + 0.2f)) Put(o, FxShape.Glint, Pink, t < opens + 0.1f ? 15 : 9, 2, 0, Body + 6, 1 - U(t, opens + 0.1f, opens + 0.2f));
                    if (In(t, opens, 0.2f)) FxLayers.Light(o, Pink, R * 1.4f, 1, 0, 0, 3);
                    if (In(t, opens, life)) FxLayers.Light(o, Pink, R, 0.6f * (1 - U(t, 0.8f, life)), 0, 4);
                    return life;
                }
                default: return 0;
            }
        }

        // A swallow of steel in flight: the crescent of its wings foremost, a forked tail of two lines drawn out
        // behind, pink under the steel and petals shed after it. (SkillFx.Shot has no hook for the second wave's
        // classes yet: until it calls this the shot flies with no picture.)
        static void BlossomShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "flying_swallow") return;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            int beat = (int)(t * 12) & 1;
            Put(o, FxShape.Moon, Pink, 8, 120, -dx * 11, -dy * 11, 0.8f, face);
            Put(o, FxShape.Moon, Steel, 10, 130 - 10 * beat, -dx * 10, -dy * 10, 1, face);
            for (int side = -1; side <= 1; side += 2)
            {
                float turn = face + side * (10 + 3 * beat);
                Put(o, FxShape.Streak, side < 0 ? Steel : Pink, 14, 1, -dx * 4 - Cos(turn) * 9, -dy * 4 - Sin(turn) * 9, 0.85f, turn);
            }
            for (int k = 0; k < 3; k++)
            {
                float turn = t * 4 + k / 3f, phase = Frac(turn);
                float aside = (Rnd(c.Seed, (int)Math.Floor(turn) * 7 + k, 339) - 0.5f) * 10, back = 10 + phase * 22;
                Put(o, FxShape.Petal, Pink, k == 0 ? 5 : 3, ((int)(t * 9) + k) & 3, -dx * back - dy * aside, -dy * back + dx * aside - 4 * phase, 1 - phase, k * 45 + (int)(t * 6) * 45);
            }
            FxLayers.Light(o, Pink, 14, 0.45f, 0, -6);
        }

        static float BlossomHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            int seed = c.Seed;
            switch (skill)
            {
                case "iaido":
                case "waning_moon":
                case "retreat_slash":
                case "gale_slash":
                    // Where the blade bit: a glint and a few petals, nothing more (the line is the cast's).
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Steel, 7, 1, 0, Body, 1 - U(t, 0.05f, 0.1f));
                    PetalsOut(o, 4, t, 0, 0.34f, 2, 13, seed);
                    FxLayers.Embers(o, Pink, 4, t, 0, 10, seed, 0, Body, life: 0.2f);
                    return 0.36f;
                case "triple_draw":
                {
                    // One for each draw, the host sends them together: each waits its turn (the three come with
                    // seeds that follow one another), a glint and petals.
                    float from = (seed % 3 + 3) % 3 * 0.1f;
                    if (In(t, from, from + 0.1f)) Put(o, FxShape.Glint, Steel, 7, 2, 0, Body, 1 - U(t, from + 0.05f, from + 0.1f));
                    PetalsOut(o, 3, t, from, 0.32f, 2, 13, seed);
                    return from + 0.34f;
                }
                case "blossom_cut":
                    // The bleeding it leaves: petals that hang and sink, a few drops among them.
                    PetalsOut(o, 6, t, 0, 0.6f, 4, 16, seed, 0, Body, sink: 12);
                    Fly(o, FxShape.Dot, FxRamp.Blood, 1, 2, 4, t, 0.05f, 0.4f, 3, 12, seed + 3, 5, -4, 0, Body);
                    return 0.62f;
                case "foresight":
                {
                    // The blow turned and given back: two cuts crossed on the spot, a hard glint where they meet,
                    // a ring of steel, sparks and petals.
                    float lean = Rnd(seed, 0, 340) * 30 - 15;
                    Slash(o, Pink, t, 0.01f, 0.36f, 40, 3, 0, Body - 1, 42 + lean, 0.7f);
                    Slash(o, Steel, t, 0, 0.24f, 38, 2, 0, Body, 42 + lean);
                    Slash(o, Pink, t, 0.05f, 0.36f, 40, 3, 0, Body - 1, -42 + lean, 0.7f);
                    Slash(o, Steel, t, 0.04f, 0.24f, 38, 2, 0, Body, -42 + lean);
                    if (In(t, 0, 0.18f)) Put(o, FxShape.Glint, Steel, t < 0.09f ? 15 : 9, 2, 0, Body, 1 - U(t, 0.09f, 0.18f));
                    Ring(o, Steel, t, 0.02f, 14, 1, 0.1f, 0.24f, 0, Body);
                    FxLayers.Embers(o, Gold, 6, t, 0.02f, 14, seed, 0, Body, life: 0.24f);
                    PetalsOut(o, 5, t, 0.04f, 0.4f, 3, 18, seed);
                    if (In(t, 0, 0.24f)) FxLayers.Light(o, Steel, 22, 0.7f * (1 - U(t, 0.08f, 0.24f)), 0, Body, 3);
                    return 0.46f;
                }
                case "flying_swallow":
                    // It goes through: one short cut across its way, a glint, petals thrown on past.
                    Slash(o, Steel, t, 0, 0.2f, 18, 2, 0, 0, face + 70);
                    Slash(o, Pink, t, 0.01f, 0.28f, 20, 3, 0, -1, face + 70, 0.6f);
                    if (In(t, 0, 0.08f)) Put(o, FxShape.Glint, Steel, 7, 1, 0, 0);
                    PetalsOut(o, 4, t, 0, 0.32f, 2, 14, seed, 0, 0, 120, face, 5);
                    return 0.34f;
                case "issen":
                {
                    // The middle of the line, as the cut opens (the cast holds its breath until then): a wave
                    // and a burst of petals.
                    const float opens = 0.55f;
                    FxLayers.Shock(o, Pink, t, opens, 26, 0, Body);
                    if (In(t, opens, opens + 0.16f)) Put(o, FxShape.Glint, Steel, t < opens + 0.08f ? 15 : 9, 2, 0, Body, 1 - U(t, opens + 0.08f, opens + 0.16f));
                    PetalsOut(o, 8, t, opens, 0.6f, 4, 26, seed, 0, Body, sink: 10);
                    return opens + 0.62f;
                }
                case "senbonzakura":
                {
                    // The storm that stays: petals wheeling over the whole reach, the nearer the faster, a dotted
                    // edge at the true reach while it cuts, and on every beat of the host's (four a second) two
                    // cuts flashing somewhere inside it.
                    const float life = 3f, beat = 0.25f;
                    float fade = Math.Min(1, t / 0.3f) * (1 - U(t, 2.6f, life));
                    Put(o, FxShape.Dashes, Pink, SkillFxArt.Even(2 * R), (int)(t * 4) & 1, 0, 0, 0.7f * fade, 0, true);
                    for (int i = 0; i < 34; i++)
                    {
                        float ring = (float)Math.Sqrt((i + 0.5f) / 34), far = R * (0.12f + 0.86f * ring) + 4 * (float)Math.Sin(t * 2 + i);
                        float turn = i * 137.5f + t * (150 - 80 * ring);
                        Put(o, FxShape.Petal, Pink, i % 3 == 0 ? 3 : 5, ((int)(t * 8) + i) & 3, Cos(turn) * far, 4 + Sin(turn) * far * 0.9f + 4 * (float)Math.Sin(t * 3 + i * 1.3f),
                            fade * (0.65f + 0.35f * Rnd(seed, i, 341)), (i * 3 + (int)(t * 5)) % 8 * 45);
                    }
                    int n = (int)(t / beat);
                    if (t < life - 0.2f)
                    {
                        for (int k = 0; k < 2; k++)
                        {
                            float turn = Rnd(seed, n * 2 + k, 342) * 360, far = R * 0.7f * (float)Math.Sqrt(Rnd(seed, n * 2 + k, 343));
                            float x = Cos(turn) * far, y = 4 + Sin(turn) * far * 0.9f, lean = Rnd(seed, n * 2 + k, 344) * 180;
                            Slash(o, k == 0 ? Steel : Pink, t, n * beat + k * 0.05f, 0.2f, 30 + 22 * Rnd(seed, n * 2 + k, 345), 2, x, y, lean);
                            if (k == 0 && In(t, n * beat, n * beat + 0.08f)) Put(o, FxShape.Glint, Steel, 7, 1, x, y);
                        }
                    }
                    FxLayers.Light(o, Pink, R, 0.45f * fade, 0, 4);
                    return life;
                }
                default: return 0;
            }
        }

        static void BlossomLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            float hx = dx * 5, hy = Body + dy * 5;
            switch (skill)
            {
                case "sheathe":
                {
                    // The hand on the hilt: a broken ring turning slowly underfoot, the air drawn in to the sheath
                    // thread by thread, a glint at the guard on each beat (a point of the sheath filling).
                    Put(o, FxShape.Broken, Pink, 24, SkillFxArt.BrokenFrame(1, 3, (int)(t * 5)), 0, 0, 0.55f, 0, true);
                    for (int k = 0; k < 2; k++)
                    {
                        float turn = t * 1.6f + k * 0.5f, phase = Frac(turn);
                        float from = (float)Math.Floor(turn) * 137 + k * 90, far = 4 + 13 * (1 - phase);
                        Put(o, FxShape.Streak, Pink, 5, 1, hx + Cos(from) * far, hy + Sin(from) * far, 0.3f + 0.5f * phase, from + 180);
                    }
                    float beat = Frac(t / 0.3f);
                    if (beat < 0.3f) Put(o, FxShape.Glint, Steel, 5, 0, hx, hy, 1 - beat / 0.3f);
                    return;
                }
                case "foresight":
                {
                    // Waiting on the blow: the ring of sight held close round the body, breathing, and an inch of
                    // steel showing at the sheath.
                    float breath = (float)Math.Sin(t * 12);
                    Put(o, FxShape.Reticle, Pink, 22 + 2 * (breath > 0 ? 1 : 0), 0, 0, Body, 0.6f + 0.2f * breath);
                    Put(o, FxShape.Glint, Steel, 5, breath > 0 ? 1 : 0, hx, hy, 0.7f + 0.3f * breath);
                    return;
                }
                case "still_water":
                {
                    // Still water underfoot: a thin ring running slowly out and another half a turn behind it, and
                    // a petal lying on the water, drifting round.
                    for (int k = 0; k < 2; k++)
                    {
                        float phase = Frac(t / 1.6f + k * 0.5f);
                        Put(o, FxShape.Edge, FxRamp.Mist, SkillFxArt.Even(8 + 26 * phase), 1, 0, 0, 0.6f * (1 - phase), 0, true);
                    }
                    Put(o, FxShape.Petal, Pink, 5, (int)(t * 1.5f) & 3, Cos(t * 50) * 12, Sin(t * 50) * 7 - 1, 0.8f);
                    return;
                }
                case "no_mind":
                {
                    // The empty mind: a faint ring underfoot that barely stirs, and a thread of breath going up on
                    // either side by turns.
                    Put(o, FxShape.Edge, Steel, 22, 1, 0, 0, 0.35f + 0.1f * (float)Math.Sin(t * 3), 0, true);
                    for (int k = 0; k < 2; k++)
                    {
                        float phase = Frac(t / 1.1f + k * 0.5f);
                        Put(o, FxShape.Streak, k == 0 ? Steel : Pink, 6, 1, k == 0 ? -7 : 7, Body - 2 + 20 * phase, 0.55f * (1 - phase), 90);
                    }
                    return;
                }
            }
        }
    }
}
