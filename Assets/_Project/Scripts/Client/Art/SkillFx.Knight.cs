using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The knight's skills (Docs/ClassW1/knight.md): pale steel and gold. A shield held, pushed and thrown; oaths drawn
    // on the floor as gold circles; and at the end a sword of light. Functions of time alone, as every effect here.
    static partial class SkillFx
    {
        static readonly HashSet<string> Oaths = new HashSet<string>
        {
            "shield_bash", "block_stance", "taunt", "guardian_oath", "counter_strike", "shield_throw", "bulwark", "judgement_sword",
        };

        static bool IsOath(string skill) => Oaths.Contains(skill);

        // The shield stays raised while the stance holds; the oath's circle turns underfoot while it lasts.
        static bool OathLoops(string skill) => skill == "block_stance" || skill == "guardian_oath";

        // Blows the host places away from the caster: each one the thrown shield strikes, and where the sword comes down.
        static bool OathStrikesElsewhere(string skill) => skill == "shield_throw" || skill == "judgement_sword";

        const FxRamp Steel = FxRamp.Steel, Gold = FxRamp.Gold;

        // How far the thrown shield goes when it finds no one (skills.csv: 7 tiles), in pixels.
        const float ThrowReach = 112;

        // Iron on iron: a glint, a small ring and sparks thrown back.
        static void Clang(List<FxStamp> o, float t, float from, int seed, float cx, float cy, float cone = 360, float toward = 0)
        {
            if (In(t, from, from + 0.16f)) Put(o, FxShape.Glint, Gold, t - from < 0.08f ? 11 : 7, t - from < 0.08f ? 1 : 0, cx, cy);
            Ring(o, Steel, t, from, 9, 1, 0.1f, 0.2f, cx, cy);
            FxLayers.Embers(o, Gold, 4, t, from, 9, seed, cx, cy, cone, toward, 0.2f);
            Fly(o, FxShape.Dot, Steel, 1, 3, 4, t, from, 0.26f, 3, 13, seed + 3, 4, 0, cx, cy, false, cone, toward);
        }

        static float OathCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            const float A = Lead;
            switch (skill)
            {
                case "shield_bash":
                {
                    // The shield driven forward out of the hand to the reach and drawn back; a blunt, short arc of
                    // steel before it (90 degrees), a gold gleam where it stops, dust pushed the way of the blow.
                    if (In(t, 0, 0.3f))
                    {
                        float u = U(t, 0, 0.12f), back = U(t, 0.2f, 0.3f);
                        float far = 6 + (R - 12) * Out(u) * (1 - 0.5f * back);
                        Put(o, FxShape.Shield, Steel, 13, 0, dx * far, Body + dy * far, 1 - back);
                    }
                    if (In(t, 0.04f, 0.3f))
                    {
                        float u = U(t, 0.04f, 0.3f), alpha = u < 0.5f ? 1 : 1 - (u - 0.5f) / 0.5f;
                        Put(o, FxShape.Crescent, Steel, SkillFxArt.Step4(R * (0.75f + 0.25f * Out(u))), 90, 0, Body, alpha, face);
                        Put(o, FxShape.Crescent, Gold, SkillFxArt.Step4(R * (0.5f + 0.25f * Out(u))), 60, 0, Body, alpha * 0.6f, face);
                    }
                    Clang(o, t, A, seed, dx * (R - 5), Body + dy * (R - 5), 100, face);
                    if (In(t, A, 0.5f))
                    {
                        float u = U(t, A, 0.5f);
                        for (int i = 0; i < 3; i++)
                        {
                            float turn = face + (i - 1) * 28, far = R * (0.7f + 0.7f * Out(u));
                            Put(o, FxShape.Smoke, FxRamp.Dust, 7 + (i & 1) * 2, u < 0.4f ? 1 : u < 0.7f ? 2 : 3, Cos(turn) * far, Sin(turn) * far + 3 * u, 0.5f * (1 - u));
                        }
                    }
                    if (In(t, 0, 0.26f)) FxLayers.Light(o, Gold, R * 0.9f, 0.5f * (1 - U(t, 0.1f, 0.26f)), dx * R * 0.6f, Body);
                    return 0.5f;
                }
                case "block_stance":
                {
                    // The shield brought up: a flash of its rim and an arc of gold across the front it covers. The
                    // shield itself is held by the loop.
                    if (In(t, 0, 0.24f))
                    {
                        float u = U(t, 0, 0.24f);
                        Put(o, FxShape.Crescent, Gold, SkillFxArt.Step4(14 + 4 * Out(u)), 120, 0, Body, 1 - u, face);
                        Put(o, FxShape.Glint, Gold, u < 0.4f ? 9 : 5, 1, dx * 11, Body + dy * 11 + 5, 1 - u);
                    }
                    Ring(o, Steel, t, 0, 13, 1, 0.1f, 0.28f, 0, Body);
                    return 0.26f;
                }
                case "taunt":
                {
                    // A challenge thrown out to the reach and every eye drawn back to the one who made it: gold arcs
                    // run out, an edge at the true reach, then lines running in from it.
                    Ring(o, Gold, t, 0, R, 2, 0.16f, 0.36f, 0, 0, true);
                    for (int k = 0; k < 2; k++)
                    {
                        float from = k * 0.07f;
                        if (!In(t, from, from + 0.3f)) continue;
                        float u = U(t, from, from + 0.3f);
                        Put(o, FxShape.Broken, k == 0 ? Gold : Steel, SkillFxArt.Even(2 * R * (0.2f + 0.7f * Out(u))), SkillFxArt.BrokenFrame(2 - k, 5, k * 2), 0, Body, 1 - u);
                    }
                    if (In(t, 0.16f, 0.56f))
                    {
                        float u = U(t, 0.16f, 0.56f);
                        for (int i = 0; i < 10; i++)
                        {
                            float turn = (i + 0.6f * Rnd(seed, i, 301)) * 36, far = 10 + (R - 10) * (1 - Out(u)) * (0.75f + 0.25f * Rnd(seed, i, 302));
                            Put(o, FxShape.Streak, (i & 1) == 0 ? Gold : Steel, 7, 1, Cos(turn) * far, Body + Sin(turn) * far * 0.9f, 0.4f + 0.6f * u, turn + 180);
                        }
                    }
                    if (In(t, 0, 0.3f)) Put(o, FxShape.Glint, Gold, t < 0.12f ? 13 : 9, 2, 0, Body + 12, 1 - U(t, 0.15f, 0.3f));
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, Gold, 34, 0.6f * (1 - U(t, 0.15f, 0.4f)), 0, Body);
                    return 0.58f;
                }
                case "guardian_oath":
                {
                    // The oath sworn: a gold circle written on the floor, a ward lifted over the one who swears, a
                    // line of dashes thrown out toward the one it is sworn to, motes rising.
                    const float life = 0.8f;
                    if (In(t, 0, life))
                    {
                        float u = U(t, 0, 0.2f), fade = 1 - U(t, 0.55f, life);
                        Put(o, FxShape.Rune, Gold, SkillFxArt.Even(18 + 14 * Out(u)), (int)(t * 6) & 3, 0, 0, fade, 0, true);
                        Put(o, FxShape.Shield, Gold, 13, 1, 0, Body + 12 + 6 * Out(U(t, 0, 0.5f)), fade);
                    }
                    if (In(t, 0.06f, 0.5f))
                    {
                        float u = U(t, 0.06f, 0.3f), fade = 1 - U(t, 0.35f, 0.5f);
                        int length = SkillFxArt.Step4(8 + 40 * Out(u));
                        Put(o, FxShape.Tether, Gold, length, (int)(t * 16) & 3, dx * (8 + length / 2f), Body + dy * (8 + length / 2f), fade, face);
                    }
                    Ring(o, Gold, t, 0.02f, 18, 1, 0.12f, 0.3f, 0, 0, true);
                    Float(o, FxShape.Plus, Gold, 3, 0, 6, t, 0.05f, life, 14, 20, seed, 0, 4);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Gold, 30, 0.55f * (1 - U(t, 0.2f, 0.5f)), 0, Body);
                    return life;
                }
                case "counter_strike":
                {
                    // The blow taken on the shield and given back at once: a glint on the rim, then one sharp sweep
                    // across the front (120 degrees), gold at its edge.
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, Gold, 9, 1, dx * 7, Body + dy * 7 + 3, 1 - U(t, 0.06f, 0.12f));
                    if (In(t, 0.03f, 0.31f))
                    {
                        float u = U(t, 0.03f, 0.31f), alpha = u < 0.5f ? 1 : 1 - (u - 0.5f) / 0.5f;
                        int wide = 10 * (int)Math.Round((40 + 80 * Out(u)) / 10);
                        float turn = face + 60 - wide / 2f;
                        Put(o, FxShape.Smear, Steel, SkillFxArt.Step4(R), wide, 0, Body, alpha, turn);
                        Put(o, FxShape.Smear, Gold, SkillFxArt.Step4(R * 0.8f), wide, 0, Body, alpha * 0.8f, turn);
                        Put(o, FxShape.Smear, Steel, SkillFxArt.Step4(R * 0.55f), wide, 0, Body, alpha * 0.5f, turn);
                    }
                    FxLayers.Embers(o, Gold, 6, t, 0.08f, R * 0.5f, seed, dx * R * 0.6f, Body + dy * R * 0.6f, 130, face, 0.22f);
                    if (In(t, 0, 0.28f)) FxLayers.Light(o, Gold, R, 0.6f * (1 - U(t, 0.1f, 0.28f)), dx * R * 0.5f, Body);
                    return 0.4f;
                }
                case "shield_throw":
                {
                    // The shield leaves the hand turning, goes out the way faced and comes back to it. Whom it
                    // strikes on the way is the hit's.
                    const float life = 0.62f;
                    if (In(t, 0, life))
                    {
                        float reach = c.Length > 0 ? Math.Max(24, c.Length) : ThrowReach * 0.6f;
                        float u = t / life, far = 8 + reach * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.02f));
                        float x = dx * far, y = Body + dy * far;
                        for (int k = 3; k >= 1; k--)
                        {
                            float was = 8 + reach * (float)Math.Sin(Math.PI * Math.Max(0, u - k * 0.035f));
                            Put(o, FxShape.Edge, Steel, 10 - k * 2, 1, dx * was, Body + dy * was, 0.5f - k * 0.12f);
                        }
                        Put(o, FxShape.Shield, Steel, 11, 2 + ((int)(t / 0.05f) & 1), x, y);
                        if (((int)(t / 0.05f) & 1) == 0) Put(o, FxShape.Glint, Gold, 5, 0, x - 2, y + 2, 0.8f);
                    }
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Crescent, Steel, 12, 80, 0, Body, 1 - U(t, 0, 0.14f), face);
                    if (In(t, life - 0.08f, life + 0.1f)) Put(o, FxShape.Glint, Gold, 7, 1, dx * 8, Body + dy * 8, 1 - U(t, life, life + 0.1f));
                    return life + 0.1f;
                }
                case "bulwark":
                {
                    // The wall: shields of light rise shoulder to shoulder round the knight, a gold circle on the
                    // floor under them, and a wave of gold runs out to everyone it covers.
                    const float life = 1.2f;
                    const int shields = 8;
                    float fade = 1 - U(t, 0.9f, life);
                    if (In(t, 0, life))
                    {
                        Put(o, FxShape.Rune, Gold, 44, (int)(t * 5) & 3, 0, 0, fade * Math.Min(1, t / 0.1f), 0, true);
                        for (int i = 0; i < shields; i++)
                        {
                            float start = 0.03f * ((i * 3) % shields);
                            if (t < start) continue;
                            float turn = i * 360f / shields + 22.5f, up = Out(U(t, start, start + 0.18f));
                            float x = Cos(turn) * 22, y = Sin(turn) * 15 + Body - 6 + 8 * up;
                            // Those behind the body are drawn first and plainer.
                            bool front = Sin(turn) < 0;
                            Put(o, FxShape.Shield, front ? Steel : Gold, 15, front ? 0 : 1, x, y, fade * up);
                        }
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float from = 0.2f + k * 0.14f;
                        if (!In(t, from, from + 0.45f)) continue;
                        float u = U(t, from, from + 0.45f);
                        Put(o, FxShape.Broken, Gold, SkillFxArt.Even(Math.Min(160, 2 * R * (0.2f + 0.8f * Out(u)))), SkillFxArt.BrokenFrame(2 - k, 8, k), 0, 0, 1 - u, 0, true);
                    }
                    FxLayers.Shock(o, Gold, t, 0.2f, 26, 0, 0, 0.3f, true);
                    Float(o, FxShape.Plus, Gold, 3, 0, 8, t, 0.2f, life, 24, 26, seed, 0, 6);
                    Float(o, FxShape.Dot, Gold, 1, 3, 6, t, 0.1f, life, 26, 30, seed + 5, 0, 4);
                    if (In(t, 0.15f, 0.5f)) Put(o, FxShape.Glint, Gold, t < 0.3f ? 15 : 9, 2, 0, Body + 16, 1 - U(t, 0.35f, 0.5f));
                    if (In(t, 0, life)) FxLayers.Light(o, Gold, 48, 0.7f * fade * Math.Min(1, t / 0.15f), 0, Body);
                    return life;
                }
                case "judgement_sword":
                {
                    // The sword raised: light gathers to the blade held up, and it is thrown skyward. The sword of
                    // light that comes down ahead is the hit's.
                    const float life = 0.5f;
                    Gather(o, Gold, t, 0.2f, 22, 7, seed, 0, Body + 14);
                    if (In(t, 0, 0.4f))
                    {
                        float up = Out(U(t, 0.2f, 0.4f));
                        Put(o, FxShape.Blade, Gold, 20, 1, 0, Body + 14 + 34 * up, 1 - U(t, 0.3f, 0.4f), 90);
                        Put(o, FxShape.Glint, Gold, t < 0.2f ? 7 : 11, 1, 0, Body + 20 + 34 * up, 1 - U(t, 0.3f, 0.4f));
                    }
                    if (In(t, 0.2f, life))
                    {
                        float u = U(t, 0.2f, life);
                        for (int i = 0; i < 3; i++) Put(o, FxShape.Streak, Gold, 9, 1, (i - 1) * 4, Body + 18 + 40 * Out(u) + i * 3, 1 - u, 90);
                    }
                    Ring(o, Gold, t, 0.2f, 14, 1, 0.1f, 0.26f, 0, 0, true);
                    if (In(t, 0, 0.45f)) FxLayers.Light(o, Gold, 30, 0.6f * Math.Min(1, t / 0.2f) * (1 - U(t, 0.3f, 0.45f)), 0, Body + 10);
                    return life;
                }
            }
            return 0;
        }

        static float OathHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "block_stance":
                    // A blow stopped on the shield.
                    Clang(o, t, 0, seed, 0, Body);
                    if (In(t, 0, 0.16f)) Put(o, FxShape.Crescent, Gold, 12, 120, 0, Body, 1 - U(t, 0, 0.16f), seed * 37 % 360);
                    if (In(t, 0, 0.2f)) FxLayers.Light(o, Gold, 18, 0.5f * (1 - U(t, 0.05f, 0.2f)), 0, Body);
                    return 0.3f;
                case "shield_throw":
                {
                    // The shield strikes turning and springs off: the disc for a moment, iron ringing, sparks.
                    if (In(t, 0, 0.2f))
                    {
                        float u = U(t, 0, 0.2f), turn = Rnd(seed, 0, 311) * 360;
                        Put(o, FxShape.Shield, Steel, 11, 2 + ((int)(t / 0.05f) & 1), Cos(turn) * 14 * Out(u), Body + Sin(turn) * 10 * Out(u) + 6 * u, 1 - u * u);
                    }
                    Clang(o, t, 0, seed, 0, Body);
                    if (In(t, 0, 0.2f)) FxLayers.Light(o, Gold, 16, 0.45f * (1 - U(t, 0.05f, 0.2f)), 0, Body);
                    return 0.32f;
                }
                case "judgement_sword":
                {
                    // A sword of light comes down point first into the middle of its reach; where it stands the
                    // floor splits in gold, a wave runs to the true edge, and the light goes up off it.
                    const float fall = 0.14f, life = 1.1f;
                    const int blade = 44;
                    float fade = 1 - U(t, 0.75f, life);
                    if (t < fall)
                    {
                        float u = t / fall, high = 70 * (1 - u * u);
                        Put(o, FxShape.Beam, Gold, 6, (int)(t * 30) & 3, 0, high + blade + 16, 0.5f, 90);
                        Put(o, FxShape.Blade, Gold, blade, 1, 0, high + blade / 2f, 1, -90);
                        Put(o, FxShape.Shadow, FxRamp.Smoke, SkillFxArt.Even(8 + 12 * u), 0, 0, 0, 0.5f, 0, true);
                    }
                    else if (t < life)
                    {
                        // Standing in the floor, its point sunk; a column of light behind it that thins.
                        float thin = 1 - U(t, fall, 0.6f);
                        if (thin > 0)
                        {
                            for (int k = 0; k < 2; k++)
                                Put(o, FxShape.Beam, Gold, SkillFxArt.Even(4 + 10 * thin), (int)(t * 24) & 3, 0, 20 + k * 32, (0.75f - k * 0.3f) * thin, 90);
                        }
                        Put(o, FxShape.Blade, Gold, blade, 1, 0, blade / 2f - 5, fade, -90);
                        if (In(t, fall, 0.5f)) Put(o, FxShape.Glint, Gold, t < 0.3f ? 15 : 11, 2, 0, blade - 11, 1 - U(t, 0.35f, 0.5f));
                        int cooled = t < 0.4f ? 0 : t < 0.7f ? 1 : 2;
                        for (int i = 0; i < 6; i++)
                        {
                            float turn = i * 60 + 30 * Rnd(seed, i, 312);
                            Put(o, FxShape.Crack, Gold, i % 2 == 0 ? 24 : 16, SkillFxArt.SplitFrame(i + seed, cooled), Cos(turn) * 9, Sin(turn) * 7, fade, turn, true);
                        }
                    }
                    FxLayers.Ball(o, Gold, t, fall, 14, seed, 0, 4);
                    FxLayers.Shock(o, Gold, t, fall, R / 1.3f, 0, 0, 0.36f, true);
                    Ring(o, Gold, t, fall, R, 2, 0.16f, 0.4f, 0, 0, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 5, t, fall, 18, seed);
                    FxLayers.Embers(o, Gold, 8, t, fall, 22, seed, 0, 4);
                    Puffs(o, FxRamp.Dust, 5, t, fall + 0.04f, 0.8f, 8, R * 0.5f, seed, 7, 0.45f);
                    Float(o, FxShape.Plus, Gold, 3, 0, 6, t, 0.3f, life, 20, 24, seed + 9, 0, 6);
                    if (In(t, 0, 0.8f)) FxLayers.Light(o, Gold, R * 1.1f, (t < fall ? 0.4f : 0.9f) * (1 - U(t, 0.3f, 0.8f)), 0, 6);
                    return life;
                }
            }
            return 0;
        }

        static void OathLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            switch (skill)
            {
                case "block_stance":
                {
                    // The shield held out before the body the way faced, its covered front a faint gold arc.
                    float breath = 0.5f * (float)Math.Sin(t * 14);
                    Put(o, FxShape.Shield, Steel, 13, 0, dx * (10 + breath), Body + dy * (10 + breath) - 1);
                    Put(o, FxShape.Crescent, Gold, 16, 120, 0, Body, 0.45f + 0.15f * (float)Math.Sin(t * 10), c.Dir * Deg);
                    return;
                }
                case "guardian_oath":
                {
                    // The oath kept: a thin gold circle of arcs turning slowly underfoot, a mote now and then.
                    Put(o, FxShape.Broken, Gold, 26, SkillFxArt.BrokenFrame(1, 4, (int)(t * 4)), 0, 0, 0.55f, 0, true);
                    float beat = Frac(t / 0.9f);
                    Put(o, FxShape.Plus, Gold, 3, 0, Cos((int)(t / 0.9f) * 137f) * 9, 2 + 18 * beat, 0.7f * (1 - beat));
                    return;
                }
            }
        }
    }
}
