using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The berserker's thirteen skills (Docs/ClassW1/berserker.md): dark blood and bare iron. Heavy blows that break
    // the ground, a shout, a chain, and the red that rises off a body that will not stop. Functions of time alone,
    // as every effect here.
    static partial class SkillFx
    {
        static readonly HashSet<string> Rages = new HashSet<string>
        {
            "blood_slash", "berserk_cry", "leap_strike", "bloodthirst", "berserk_whirl", "ignore_pain", "crush", "frenzy",
            "chain_pull", "last_stand", "slaughter", "blood_frenzy", "ground_rift",
        };

        static bool IsRage(string skill) => Rages.Contains(skill);

        // The whirl is drawn round the body for as long as it turns.
        static bool RageLoops(string skill) => skill == "berserk_whirl";

        // Blows the host places away from the caster: where the leap lands, whom the chain takes, along the rift.
        static bool RageStrikesElsewhere(string skill) => skill == "leap_strike" || skill == "chain_pull" || skill == "ground_rift";

        const FxRamp Blood = FxRamp.Blood;

        // How far the chain and the rift run (skills.csv: 6 and 10 tiles), in pixels.
        const float ChainReach = 96, RiftReach = 160;

        // Drops of blood thrown from a blow, falling short: dots that hop and darken.
        static void Spatter(List<FxStamp> o, int count, float t, float from, float far, int seed, float cx, float cy, float cone = 360, float toward = 0)
        {
            Fly(o, FxShape.Dot, Blood, 2, 1, count, t, from, 0.3f, far * 0.3f, far, seed, 5, -4, cx, cy, false, cone, toward);
            Fly(o, FxShape.Dot, Blood, 1, 0, count, t, from + 0.02f, 0.36f, far * 0.4f, far * 1.25f, seed + 7, 7, -5, cx, cy, false, cone, toward);
        }

        static float RageCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            const float A = Lead;
            switch (skill)
            {
                case "blood_slash":
                {
                    // One wide red sweep across the front (160 degrees) at the true reach, iron inside it, blood off its end.
                    const float life = 0.34f;
                    if (In(t, 0, life))
                    {
                        float u = U(t, 0, life), alpha = u < 0.55f ? 1 : 1 - (u - 0.55f) / 0.45f;
                        int wide = 10 * (int)Math.Round((50 + 110 * Out(u)) / 10);
                        float turn = face - 80 + wide / 2f;
                        Put(o, FxShape.Smear, Blood, SkillFxArt.Step4(R), wide, 0, Body, alpha, turn);
                        Put(o, FxShape.Smear, Blood, SkillFxArt.Step4(R * 0.75f), wide, 0, Body, alpha * 0.7f, turn);
                        Put(o, FxShape.Smear, FxRamp.Steel, SkillFxArt.Step4(R * 0.5f), wide, 0, Body, alpha * 0.5f, turn);
                    }
                    Spatter(o, 5, t, 0.1f, R * 0.9f, seed, dx * R * 0.5f, Body + dy * R * 0.5f, 150, face);
                    FxLayers.Embers(o, Blood, 5, t, 0.08f, R * 0.5f, seed, dx * R * 0.6f, Body + dy * R * 0.6f, 150, face, 0.22f);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, Blood, R * 1.1f, 0.6f * (1 - U(t, 0.1f, 0.3f)), dx * R * 0.5f, Body);
                    return 0.42f;
                }
                case "crush":
                {
                    // A narrow, heavy chop (90 degrees) coming down in front; where it lands the ground breaks and
                    // pieces of it are thrown up.
                    float hx = dx * R * 0.7f, hy = dy * R * 0.7f;
                    if (In(t, 0, 0.26f))
                    {
                        float u = U(t, 0, 0.26f), alpha = u < 0.5f ? 1 : 1 - (u - 0.5f) / 0.5f;
                        int wide = 10 * (int)Math.Round((30 + 60 * Out(u)) / 10);
                        float turn = face - 45 + wide / 2f;
                        Put(o, FxShape.Smear, Blood, SkillFxArt.Step4(R), wide, 0, Body, alpha, turn);
                        Put(o, FxShape.Smear, FxRamp.Steel, SkillFxArt.Step4(R * 0.8f), wide, 0, Body, alpha * 0.8f, turn);
                        Put(o, FxShape.Smear, Blood, SkillFxArt.Step4(R * 0.6f), wide, 0, Body, alpha * 0.6f, turn);
                    }
                    if (In(t, A, 0.75f))
                    {
                        float alpha = U(0.75f - t, 0, 0.25f);
                        int cooled = t - A < 0.2f ? 0 : t - A < 0.45f ? 1 : 2;
                        for (int k = -1; k <= 1; k++)
                        {
                            float turn = face + k * 38;
                            Put(o, FxShape.Crack, k == 0 ? Blood : FxRamp.Dust, k == 0 ? 20 : 16, SkillFxArt.SplitFrame(k + 1 + seed, cooled), hx + Cos(turn) * 8, hy + Sin(turn) * 8, alpha, turn, true);
                        }
                    }
                    FxLayers.Ball(o, FxRamp.Dust, t, A, 9, seed, hx, hy + 2);
                    FxLayers.Shock(o, Blood, t, A, 14, hx, hy, 0.26f, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 5, t, A, 12, seed, hx, hy);
                    Fly(o, FxShape.Shard, FxRamp.Steel, 4, 0, 4, t, A, 0.3f, 4, 20, seed, 8, 0, hx, hy + 3, true, 140, face);
                    Spatter(o, 4, t, A, 18, seed, hx, hy + 4, 160, face);
                    Puffs(o, FxRamp.Dust, 4, t, A + 0.05f, 0.7f, 4, 14, seed, 6, 0.5f, hx, hy);
                    if (In(t, A, 0.4f)) FxLayers.Light(o, Blood, 30, 0.7f * (1 - U(t, 0.2f, 0.4f)), hx, hy);
                    return 0.78f;
                }
                case "berserk_whirl":
                {
                    // The start of the turning: dust torn off the floor and a red edge thrown out to the reach. The
                    // blades themselves are the loop's.
                    Ring(o, Blood, t, 0, R, 2, 0.14f, 0.3f);
                    FxLayers.Shock(o, Blood, t, 0, R / 1.4f, 0, 0, 0.3f, true);
                    Puffs(o, FxRamp.Dust, 6, t, 0, 0.45f, R * 0.3f, R * 0.8f, seed, 6, 0.5f, 0, 0, 4);
                    FxLayers.Embers(o, FxRamp.Steel, 6, t, 0.02f, R * 0.5f, seed, 0, Body, life: 0.24f);
                    return 0.45f;
                }
                case "leap_strike":
                {
                    // The jump: the floor kicked away behind, streaks going the way of the leap.
                    Puffs(o, FxRamp.Dust, 5, t, 0, 0.4f, 2, 11, seed, 6, 0.55f, 0, 0, 5);
                    FxLayers.Shock(o, FxRamp.Dust, t, 0, 12, 0, 0, 0.22f, true);
                    if (In(t, 0, 0.26f))
                    {
                        float u = U(t, 0, 0.26f);
                        for (int i = 0; i < 4; i++)
                        {
                            float side = (i - 1.5f) * 4, far = 6 + 26 * Out(u) + i * 3;
                            Put(o, FxShape.Streak, i == 1 || i == 2 ? Blood : FxRamp.Steel, 7, 1, dx * far - dy * side, Body + dy * far + dx * side + 10 * u, 1 - u, face);
                        }
                    }
                    return 0.4f;
                }
                case "chain_pull":
                {
                    // The chain thrown out the way faced and hauled back: iron links, a hook at its end.
                    const float life = 0.5f;
                    if (In(t, 0, life))
                    {
                        float outU = U(t, 0, 0.14f), backU = U(t, 0.2f, life);
                        float length = (c.Length > 0 ? Math.Max(8, c.Length - 8) : ChainReach) * Out(outU) * (1 - backU * backU);
                        float alpha = t < 0.4f ? 1 : 1 - (t - 0.4f) / 0.1f;
                        // Links: small iron rings laid end to end, every other one seen edge on (darker, smaller).
                        int links = (int)(length / 6);
                        for (int i = 0; i < links; i++)
                        {
                            float at = 8 + i * 6 + (length - links * 6);
                            bool flat = (i & 1) == 0;
                            Put(o, FxShape.Edge, flat ? FxRamp.Steel : FxRamp.Smoke, flat ? 6 : 4, 1, dx * at, Body + dy * at, alpha);
                        }
                        float tip = 8 + length;
                        Put(o, FxShape.Shard, FxRamp.Steel, 6, 0, dx * tip, Body + dy * tip, alpha, face);
                        Put(o, FxShape.Dot, Blood, 2, 1, dx * tip, Body + dy * tip, alpha);
                        if (In(t, 0.12f, 0.22f)) Put(o, FxShape.Glint, FxRamp.Steel, 7, t < 0.17f ? 0 : 1, dx * tip, Body + dy * tip);
                    }
                    Puffs(o, FxRamp.Dust, 3, t, 0.2f, life, 3, 9, seed, 5, 0.45f, dx * 10, dy * 10, 3);
                    return life;
                }
                case "berserk_cry":
                {
                    // A roar: thick broken arcs of red thrown from the head, the floor shaken under the feet.
                    Gather(o, Blood, t, A, 22, 6, seed, cy: 14);
                    for (int k = 0; k < 3; k++)
                    {
                        float from = A + k * 0.07f;
                        if (!In(t, from, from + 0.34f)) continue;
                        float u = U(t, from, from + 0.34f);
                        Put(o, FxShape.Broken, Blood, SkillFxArt.Even(18 + (30 + k * 18) * Out(u)), SkillFxArt.BrokenFrame(k == 2 ? 2 : 3, 3 + k, k * 3), 0, 14, 1 - u * u);
                    }
                    FxLayers.Shock(o, Blood, t, A, 26, 0, 2, 0.3f, true);
                    FxLayers.Embers(o, Blood, 10, t, A, 26, seed, 0, 12, life: 0.3f);
                    Puffs(o, FxRamp.Dust, 5, t, A, 0.6f, 6, 18, seed, 5, 0.45f, 0, 0, 3);
                    Float(o, FxShape.Dot, Blood, 2, 1, 6, t, 0.35f, 0.85f, 10, 18, seed, cy: 6);
                    if (In(t, A, 0.55f)) FxLayers.Light(o, Blood, 44, 0.75f * (1 - U(t, 0.25f, 0.55f)), 0, 8);
                    return 0.85f;
                }
                case "bloodthirst":
                {
                    // Blood drawn in to the body from all round, then a red beat of the heart.
                    Gather(o, Blood, t, 0.3f, 28, 10, seed);
                    if (In(t, 0, 0.3f))
                    {
                        float u = U(t, 0, 0.3f);
                        for (int i = 0; i < 6; i++)
                        {
                            float angle = i * 60 + 30 + Rnd(seed, i, 61) * 20, far = 26 * (1 - u * u) + 3;
                            Put(o, FxShape.Dot, Blood, 3, 1, Cos(angle) * far, Body + Sin(angle) * far, 0.5f + 0.5f * u);
                        }
                    }
                    for (int k = 0; k < 2; k++) Ring(o, Blood, t, 0.3f + k * 0.14f, 13 + k * 3, 2, 0.08f, 0.2f, 0, Body);
                    Float(o, FxShape.Dot, Blood, 2, 2, 6, t, 0.3f, 0.7f, 8, 14, seed, cy: 6);
                    if (In(t, 0.28f, 0.6f)) FxLayers.Light(o, Blood, 30, 0.6f * (1 - U(t, 0.4f, 0.6f)), 0, Body);
                    return 0.7f;
                }
                case "ignore_pain":
                {
                    // Iron will: a broken shell of steel closing on the body and holding, the hurt shaken off as red sparks.
                    const float life = 0.62f;
                    if (In(t, 0, life))
                    {
                        float u = U(t, 0, 0.2f), alpha = t < 0.45f ? 1 : 1 - (t - 0.45f) / (life - 0.45f);
                        Put(o, FxShape.Broken, FxRamp.Steel, SkillFxArt.Even(44 - 18 * Out(u)), SkillFxArt.BrokenFrame(2, 4, (int)(t * 10)), 0, Body, alpha);
                        Put(o, FxShape.Broken, Blood, SkillFxArt.Even(52 - 22 * Out(u)), SkillFxArt.BrokenFrame(1, 5, 7 - (int)(t * 8)), 0, Body, alpha * 0.8f);
                    }
                    FxLayers.Embers(o, Blood, 7, t, 0.2f, 20, seed, 0, Body, life: 0.26f);
                    if (In(t, 0.18f, 0.34f)) Put(o, FxShape.Glint, FxRamp.Steel, 9, t < 0.26f ? 0 : 1, 0, Body + 6);
                    if (In(t, 0.15f, 0.5f)) FxLayers.Light(o, FxRamp.Steel, 28, 0.5f * (1 - U(t, 0.3f, 0.5f)), 0, Body);
                    return life;
                }
                case "last_stand":
                {
                    // Feet set: a red line stamped round them on the floor, iron glinting over the head, embers rising.
                    Ring(o, Blood, t, 0, 20, 3, 0.1f, 0.5f, 0, 0, true);
                    FxLayers.Shock(o, Blood, t, 0, 16, 0, 0, 0.26f, true);
                    if (In(t, 0.04f, 0.6f))
                    {
                        float alpha = t < 0.4f ? 1 : 1 - (t - 0.4f) / 0.2f;
                        Put(o, FxShape.Broken, FxRamp.Steel, 28, SkillFxArt.BrokenFrame(2, 4, (int)(t * 6)), 0, 0, alpha, 0, true);
                    }
                    if (In(t, 0.1f, 0.3f)) Put(o, FxShape.Glint, FxRamp.Steel, 9, t < 0.2f ? 0 : 1, 0, 22);
                    Float(o, FxShape.Dot, Blood, 2, 1, 8, t, 0.02f, 0.7f, 12, 20, seed, cy: 2);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Blood, 32, 0.55f * (1 - U(t, 0.25f, 0.5f)));
                    return 0.7f;
                }
                case "blood_frenzy":
                {
                    // The ultimate: everything red. Blood pulled in, then flames of it standing off the body and
                    // climbing, broken arcs thrown out, sparks rising for as long as the cue lasts.
                    const float life = 1.3f;
                    Gather(o, Blood, t, A, 34, 12, seed);
                    for (int k = 0; k < 3; k++)
                    {
                        float from = A + k * 0.08f;
                        if (!In(t, from, from + 0.36f)) continue;
                        float u = U(t, from, from + 0.36f);
                        Put(o, FxShape.Broken, Blood, SkillFxArt.Even(20 + (34 + k * 20) * Out(u)), SkillFxArt.BrokenFrame(3 - (k & 1), 4 + k, k * 2), 0, Body, 1 - u * u);
                    }
                    if (In(t, A, life))
                    {
                        float alpha = Math.Min(U(t, A, A + 0.1f), U(life - t, 0, 0.3f));
                        for (int i = 0; i < 8; i++)
                        {
                            float angle = i * 45 + 12, climb = Frac(t * 1.6f + i * 0.37f);
                            Put(o, FxShape.Flame, Blood, i % 2 == 0 ? 9 : 7, (int)(t * 14) + i, Cos(angle) * 10, 2 + Sin(angle) * 5 + 12 * climb, alpha * (1 - 0.6f * climb));
                        }
                        Put(o, FxShape.Broken, Blood, 30, SkillFxArt.BrokenFrame(1, 5, (int)(t * 9)), 0, 0, alpha * 0.8f, 0, true);
                    }
                    Float(o, FxShape.Dot, Blood, 2, 2, 10, t, 0.3f, life, 14, 26, seed, cy: 4);
                    FxLayers.Embers(o, Blood, 12, t, A, 30, seed, 0, Body, life: 0.34f);
                    if (In(t, A, A + 0.08f)) FxLayers.Light(o, Blood, 60, 1, 0, Body, 3);
                    if (In(t, A, life)) FxLayers.Light(o, Blood, 46, 0.7f * U(life - t, 0, 0.4f), 0, Body);
                    return life;
                }
                case "ground_rift":
                {
                    // The blade driven into the floor and the floor opening away from it: one split running out the
                    // way faced, red below, lesser cracks off its sides, slabs heaved up as it passes.
                    const float life = 1.2f;
                    Gather(o, Blood, t, A, 18, 8, seed, cy: 2);
                    const int pieces = 6;
                    for (int j = 0; j < pieces; j++)
                    {
                        float born = A + j * 0.035f, far = 16 + j * (RiftReach - 30) / (pieces - 1);
                        if (!In(t, born, life)) continue;
                        int cooled = t - born < 0.3f ? 0 : t - born < 0.7f ? 1 : 2;
                        float alpha = U(life - t, 0, 0.3f), bend = (Rnd(seed, j, 62) - 0.5f) * 6;
                        Put(o, FxShape.Crack, Blood, 28, SkillFxArt.SplitFrame(j + seed, cooled), dx * far - dy * bend, dy * far + dx * bend, alpha, face, true);
                        float turn = face + ((j & 1) == 0 ? 50 : -50);
                        Put(o, FxShape.Crack, FxRamp.Dust, 16, SkillFxArt.SplitFrame(j + seed + 1, 2), dx * far + Cos(turn) * 10, dy * far + Sin(turn) * 10, alpha * 0.9f, turn, true);
                        float p = (t - born) / 0.46f;
                        if (p >= 1) continue;
                        float side = (j & 1) == 0 ? 6 : -6, sx = dx * (far + 6) - dy * side, sy = dy * (far + 6) + dx * side;
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 6, 0, sx, sy - 1, 0.7f, 0, true);
                        Put(o, FxShape.Chunk, FxRamp.Dust, 5 + (j & 1), 4 + (j & 3), sx, sy + 4 * (12 + 3 * (j & 1)) * p * (1 - p));
                    }
                    FxLayers.Ball(o, FxRamp.Dust, t, A, 10, seed, dx * 8, dy * 8 + 2);
                    FxLayers.Shock(o, Blood, t, A, 18, dx * 8, dy * 8, 0.3f, true);
                    FxLayers.Embers(o, Blood, 8, t, A + 0.02f, 40, seed, dx * 10, dy * 10 + 3, 60, face, 0.34f);
                    Puffs(o, FxRamp.Dust, 5, t, A + 0.1f, 0.9f, 10, RiftReach * 0.5f, seed, 6, 0.45f, dx * RiftReach * 0.4f, dy * RiftReach * 0.4f, 5);
                    if (In(t, A, A + 0.08f)) FxLayers.Light(o, Blood, 40, 1, dx * 10, dy * 10, 3);
                    if (In(t, A, 0.9f))
                    {
                        float glow = 0.6f * (1 - U(t, 0.45f, 0.9f));
                        FxLayers.Light(o, Blood, 44, glow, dx * RiftReach * 0.3f, dy * RiftReach * 0.3f);
                        FxLayers.Light(o, Blood, 44, glow, dx * RiftReach * 0.75f, dy * RiftReach * 0.75f);
                    }
                    return life;
                }
                case "frenzy":
                {
                    // A passive; if it is ever cued: a flicker of red flame off the shoulders.
                    if (In(t, 0, 0.4f))
                    {
                        float u = U(t, 0, 0.4f);
                        for (int i = 0; i < 3; i++) Put(o, FxShape.Flame, Blood, 7, (int)(t * 14) + i, (i - 1) * 7, 10 + 8 * u, 1 - u);
                    }
                    Float(o, FxShape.Dot, Blood, 1, 2, 4, t, 0, 0.45f, 8, 12, seed, cy: 8);
                    return 0.45f;
                }
                case "slaughter":
                {
                    // A passive; if it is ever cued: one short red cut and the blood off it.
                    if (In(t, 0, 0.24f))
                    {
                        float u = U(t, 0, 0.24f);
                        Put(o, FxShape.Crescent, Blood, 14, 110, dx * 4, Body + dy * 4, 1 - u * u, face);
                    }
                    Spatter(o, 4, t, 0.02f, 16, seed, dx * 8, Body + dy * 8, 140, face);
                    return 0.36f;
                }
            }
            return 0;
        }

        // Where the host says a blow fell (SimEventType.Burst): the spot of an arc's bite, the leap's landing, the one
        // the chain took, each stretch of the rift, and the forks' answers round the body.
        static float RageHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "blood_slash":
                case "slaughter":
                {
                    // Where the sweep bit: blood thrown, nothing more (the arc is the cast's).
                    Spatter(o, 5, t, 0, 16, seed, 0, Body);
                    FxLayers.Embers(o, Blood, 5, t, 0, 12, seed, 0, Body, life: 0.2f);
                    return 0.4f;
                }
                case "crush":
                {
                    // Where the chop came down: one more jolt of dust and blood over the broken floor.
                    Spatter(o, 4, t, 0, 14, seed, 0, 4);
                    Puffs(o, FxRamp.Dust, 3, t, 0, 0.4f, 2, 10, seed, 5, 0.45f);
                    return 0.4f;
                }
                case "leap_strike":
                {
                    // The landing: the floor struck, a wave out to the true reach, cracks all round, rock thrown up.
                    for (int i = 0; i < 5; i++)
                    {
                        if (!In(t, 0, 0.7f)) break;
                        float angle = i * 72 + Rnd(seed, i, 63) * 30, alpha = U(0.7f - t, 0, 0.25f);
                        Put(o, FxShape.Crack, i == 0 ? Blood : FxRamp.Dust, 16, SkillFxArt.SplitFrame(i + seed, t < 0.2f ? 0 : t < 0.45f ? 1 : 2), Cos(angle) * 10, Sin(angle) * 10, alpha, angle, true);
                    }
                    FxLayers.Ball(o, FxRamp.Dust, t, 0, R * 0.4f, seed, 0, 2);
                    FxLayers.Shock(o, Blood, t, 0, R / 1.3f, 0, 0, 0.32f, true);
                    Ring(o, Blood, t, 0, R, 3, 0.14f, 0.36f);
                    FxLayers.Rubble(o, FxRamp.Dust, 6, t, 0, R * 0.6f, seed);
                    FxLayers.Embers(o, Blood, 8, t, 0.02f, R * 0.6f, seed, life: 0.3f);
                    Puffs(o, FxRamp.Dust, 6, t, 0.06f, 0.7f, R * 0.3f, R * 0.9f, seed, 7, 0.5f);
                    if (In(t, 0, 0.06f)) FxLayers.Light(o, Blood, R * 1.4f, 1, 0, 0, 3);
                    if (In(t, 0, 0.45f)) FxLayers.Light(o, Blood, R * 1.2f, 0.7f * (1 - U(t, 0.2f, 0.45f)));
                    return 0.72f;
                }
                case "chain_pull":
                {
                    // The hook biting: iron on iron, a red nick.
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, FxRamp.Steel, 9, t < 0.07f ? 0 : 1, 0, Body);
                    Ring(o, FxRamp.Steel, t, 0, 10, 2, 0.08f, 0.2f, 0, Body);
                    FxLayers.Embers(o, FxRamp.Steel, 6, t, 0, 12, seed, 0, Body, life: 0.2f);
                    Spatter(o, 3, t, 0.02f, 12, seed, 0, Body);
                    return 0.4f;
                }
                case "ground_rift":
                {
                    // A stretch of the rift bursting up (as it opens, and again when it erupts): red from below, rock.
                    float reach = Math.Max(R, 14);
                    FxLayers.Ball(o, Blood, t, 0, reach, seed, 0, 3);
                    FxLayers.Shock(o, Blood, t, 0, reach, 0, 0, 0.28f, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 4, t, 0, reach * 0.9f, seed);
                    FxLayers.Embers(o, Blood, 6, t, 0.02f, reach, seed, 0, 4, 140, 90, 0.3f);
                    Puffs(o, FxRamp.Dust, 3, t, 0.08f, 0.55f, 3, reach, seed, 6, 0.45f);
                    if (In(t, 0, 0.35f)) FxLayers.Light(o, Blood, reach * 2.4f, 0.8f * (1 - U(t, 0.1f, 0.35f)), 0, 3, t < 0.06f ? 3 : 1);
                    return 0.6f;
                }
                case "berserk_whirl":
                case "ignore_pain":
                case "last_stand":
                case "blood_frenzy":
                {
                    // Round the body: the whirl's last cut, pain paid back, the stand taken, the frenzy let go. A red
                    // wave over the floor to the reach and iron sparks thrown with it.
                    float reach = Math.Max(skill == "berserk_whirl" ? R * 1.45f : skill == "ignore_pain" ? 40 : R, 36);
                    bool cut = skill == "berserk_whirl";
                    if (cut && In(t, 0, 0.3f))
                    {
                        float u = U(t, 0, 0.3f), alpha = u < 0.6f ? 1 : 1 - (u - 0.6f) / 0.4f;
                        for (int k = 0; k < 2; k++) Put(o, FxShape.Smear, Blood, SkillFxArt.Step4(reach * (0.6f + 0.4f * Out(u))), 180, 0, Body, alpha, k * 180 + 540 * Out(u));
                    }
                    FxLayers.Shock(o, Blood, t, 0, reach / 1.3f, 0, 0, 0.32f, true);
                    Ring(o, Blood, t, 0, reach, cut ? 3 : 2, 0.14f, 0.36f);
                    FxLayers.Embers(o, skill == "blood_frenzy" ? Blood : FxRamp.Steel, 10, t, 0.02f, reach * 0.6f, seed, 0, Body, life: 0.3f);
                    if (skill == "last_stand" && In(t, 0, 0.2f)) Put(o, FxShape.Glint, FxRamp.Steel, 11, t < 0.1f ? 0 : 1, 0, Body + 8);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, Blood, reach * 1.2f, 0.75f * (1 - U(t, 0.15f, 0.4f)), 0, Body, t < 0.06f ? 3 : 1);
                    return 0.55f;
                }
            }
            return 0;
        }

        static void RageLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            switch (skill)
            {
                case "berserk_whirl":
                {
                    // While it turns: four blades going round the body at its reach, each dragging a red arc, and
                    // dust torn off the floor under them.
                    const int blades = 4;
                    const float orbit = 32;
                    float turn = t * 760;
                    for (int i = 0; i < blades; i++)
                    {
                        float angle = turn + i * 90;
                        Put(o, FxShape.Smear, Blood, SkillFxArt.Step4(orbit), 70, 0, Body, 0.85f, angle - 44);
                        Put(o, FxShape.Blade, FxRamp.Steel, 15, 0, Cos(angle) * (orbit - 2), Body + Sin(angle) * (orbit - 2), 1, angle + 90);
                    }
                    Put(o, FxShape.Broken, Blood, SkillFxArt.Even(2 * orbit + 6), SkillFxArt.BrokenFrame(1, 6, (int)(t * 16)), 0, 0, 0.5f, 0, true);
                    for (int i = 0; i < 3; i++)
                    {
                        float p = Frac(t * 2.2f + i / 3f), angle = turn * 0.6f + i * 120;
                        Put(o, FxShape.Smoke, FxRamp.Dust, 6, Math.Min(3, (int)(p * 4)), Cos(angle) * orbit * 0.8f, Sin(angle) * orbit * 0.6f + 4 * p, 0.45f * (1 - p));
                    }
                    break;
                }
            }
        }
    }
}
