using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The necromancer's skills (Docs/ClassW2/necromancer.md), each with its own effect below: souls in the soul ramp's
    // teal green (wisps that fly, a ghostly skull), bones in the dust ramp's ivory (FxShape.Bone), the curse in shade
    // violet and the plague in a murky leaf green. The borrowed list is what each used before and is no longer read
    // for a skill named in SoulOwn (SkillFx.Rogue.cs's Lender).
    static partial class SkillFx
    {
        static readonly Dictionary<string, string> NecromancerBorrowed = new Dictionary<string, string>
        {
            ["soul_bolt"] = "holy_bolt",
            ["soul_drink"] = "heal",
            ["raise_skeleton"] = "guardian",
            ["bone_prison"] = "thunderclap",
            ["curse"] = "frost_ring",
            ["corpse_explosion"] = "spirit_blast",
            ["bone_armor"] = "holy_shield",
            ["life_drain"] = "blood_slash",
            ["skeleton_mage"] = "phantom_call",
            ["plague"] = "holy_nova",
            ["lord_of_dead"] = "frenzy",
            ["army_of_dead"] = "spirit_legion",
            ["soul_harvest"] = "blizzard",
        };

        // ---- this class's own effects (SkillFx.W2.cs): a skill named here is drawn below and no longer borrows ----

        static readonly HashSet<string> SoulOwn = new HashSet<string>
        {
            "soul_bolt", "soul_drink", "raise_skeleton", "bone_prison", "curse", "corpse_explosion", "bone_armor", "life_drain", "skeleton_mage", "plague", "lord_of_dead",
            "army_of_dead", "soul_harvest",
        };

        const FxRamp Wraith = FxRamp.Soul, Ivory = FxRamp.Dust, Murk = FxRamp.Leaf, Gloom = FxRamp.Shade;

        // FxShape.Bone's frames.
        const int LongBone = 0, Skull = 1, RibRight = 2, RibLeft = 3, BoneHand = 4, LitSkull = 5;

        // Buffs and stances whose cue stays while they run.
        static bool SoulLoops(string skill) => skill == "bone_armor";

        // Skills that are no projectile and still strike away from the caster (the host says where).
        static bool SoulStrikesElsewhere(string skill) =>
            skill == "raise_skeleton" || skill == "bone_prison" || skill == "curse" || skill == "corpse_explosion" || skill == "army_of_dead" || skill == "soul_harvest";

        // Souls drawn in to a point: each a wisp from somewhere round it on a curling path, slow at first and quick at
        // the end, its head leading and its tail behind.
        static void SoulsIn(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float life, float near, float far, int seed, float cx = 0, float cy = Body, int size = 5,
            float curl = 110)
        {
            for (int i = 0; i < count; i++)
            {
                float start = from + life * 0.45f * Rnd(seed, i, 61);
                float u = (t - start) / (life * 0.55f);
                if (u < 0 || u >= 1) continue;
                float angle = (i + 0.7f * Rnd(seed, i, 62)) / count * 360, reach = near + (far - near) * Rnd(seed, i, 63), side = (i & 1) == 0 ? curl : -curl;
                float e = u * u, next = Math.Min(1, u + 0.05f) * Math.Min(1, u + 0.05f);
                float x = Cos(angle + side * e) * reach * (1 - e), y = Sin(angle + side * e) * reach * (1 - e) * 0.85f;
                float x1 = Cos(angle + side * next) * reach * (1 - next), y1 = Sin(angle + side * next) * reach * (1 - next) * 0.85f;
                Put(o, FxShape.Wisp, ramp, size, ((int)(t * 12) + i) & 3, cx + x, cy + y, Math.Min(1, u * 6), (float)Math.Atan2(y1 - y, x1 - x) * Deg);
            }
        }

        // The dead coming up out of the floor at a spot: the floor splits and glows, a hand of bone claws out, loose
        // bones hop up and a skull lifts out of the dust. Lean is the army's (a dozen at once): fewer bones and a thin
        // shaft of soul light in place of the skull.
        static float Unearth(List<FxStamp> o, float t, float from, float x, float y, int seed, bool lean = false)
        {
            float age = t - from;
            if (age < 0 || age >= 0.85f) return 0.85f;
            FxLayers.Splits(o, Wraith, lean ? 2 : 3, t, from, from + 0.8f, 11, seed, x, y);
            if (!lean) Put(o, FxShape.Shadow, Wraith, 16, 0, x, y, 0.5f * U(0.85f - age, 0, 0.3f), 0, true);
            Ring(o, Wraith, t, from, 9, 1, life: 0.3f, cx: x, cy: y, ground: true);
            if (age < 0.5f)
            {
                // The hand: up fast, a clutch (a small sway), and down again.
                float up = Out(U(age, 0, 0.16f)) - U(age, 0.34f, 0.5f);
                Put(o, FxShape.Bone, Ivory, 9, BoneHand, x - 3 + (float)Math.Sin(age * 30) * 0.6f, y - 3 + 8 * up, U(age, 0, 0.06f));
            }
            Fly(o, FxShape.Bone, Ivory, 6, LongBone, lean ? 2 : 4, t, from + 0.08f, 0.45f, 2, 11, seed, hop: 12, cx: x, cy: y + 1, aimed: true);
            Puffs(o, Ivory, lean ? 2 : 3, t, from, from + 0.55f, 2, 9, seed, size: 5, cx: x, cy: y + 1, rise: 5);
            if (lean)
            {
                if (age < 0.5f) Put(o, FxShape.Beam, Wraith, 2, (int)(t * 16) & 3, x, y + 16, 0.75f * (1 - U(age, 0.2f, 0.5f)), 90);
                return 0.85f;
            }
            if (age >= 0.22f)
            {
                float u = U(age, 0.22f, 0.5f);
                Put(o, FxShape.Bone, Ivory, 9, LitSkull, x + 2, y + 2 + 11 * Out(u), U(0.85f - age, 0, 0.25f));
            }
            Float(o, FxShape.Dot, Wraith, 1, 3, 4, t, from + 0.1f, from + 0.8f, 8, 14, seed, x, y);
            FxLayers.Light(o, Wraith, 20, 0.55f * (1 - U(age, 0.3f, 0.85f)), x, y);
            return 0.85f;
        }

        // The bone armour: bones and a skull turning round the body on a flat ring, those behind it dimmer.
        static void BoneOrbit(List<FxStamp> o, float t, float reach, float alpha)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float angle = t * 150 + i * 72, depth = Sin(angle);
                    if (depth > 0 != (pass == 0)) continue;
                    float x = Cos(angle) * reach, y = Body + 1 + depth * reach * 0.36f + (float)Math.Sin(t * 5 + i) * 1.2f;
                    float seen = alpha * (depth > 0 ? 0.55f : 1);
                    if (i == 0) Put(o, FxShape.Bone, Ivory, 7, Skull, x, y, seen);
                    else Put(o, FxShape.Bone, Ivory, 8, LongBone, x, y, seen, 90 + 35 * Cos(angle + i * 40));
                }
            }
        }

        static float SoulCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            float R = c.Radius, aim = c.Dir * Deg;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            switch (skill)
            {
                case "soul_bolt":
                {
                    // 영혼 화살: soul light drawn to the hand, a glint as it is let go, wisps shed behind.
                    float hx = dx * 9, hy = Body + dy * 9;
                    Gather(o, Wraith, t, Lead, 13, 5, seed, hx, hy);
                    if (In(t, 0.05f, 0.22f))
                    {
                        float u = U(t, 0.05f, 0.22f);
                        Put(o, FxShape.Glint, Wraith, 9, u < 0.5f ? 0 : 1, hx, hy, 1 - u * u);
                        FxLayers.Light(o, Wraith, 18, 0.5f * (1 - u), hx, hy);
                    }
                    Fly(o, FxShape.Wisp, Wraith, 3, 0, 3, t, Lead, 0.3f, 3, 15, seed, cx: hx, cy: hy, aimed: true, cone: 80, toward: aim + 180);
                    Float(o, FxShape.Dot, Wraith, 1, 3, 5, t, 0.06f, 0.42f, 6, 9, seed, hx, hy);
                    if (t < 0.42f) Put(o, FxShape.Lump, Wraith, 3, 8 + ((int)(t * 20) & 3), hx, hy, 0.8f * (1 - U(t, 0.2f, 0.42f)));
                    return 0.42f;
                }
                case "soul_drink":
                {
                    // 영혼 흡수: souls curl in from all round and sink into the chest; a ring closes on the feet, then
                    // the body glows and motes lift off it.
                    SoulsIn(o, Wraith, 8, t, 0, 0.62f, 24, 38, seed);
                    if (In(t, 0.04f, 0.5f))
                    {
                        float u = U(t, 0.04f, 0.5f);
                        Put(o, FxShape.Broken, Wraith, SkillFxArt.Even(2 * (32 - 22 * u * u)), SkillFxArt.BrokenFrame(1, 5, (int)(t * 12)), 0, 1, 0.3f + 0.5f * u, 0, true);
                    }
                    if (In(t, 0.4f, 0.85f))
                    {
                        float u = U(t, 0.4f, 0.85f);
                        Put(o, FxShape.Glow, Wraith, SkillFxArt.Even(20 + 6 * u), 0, 0, Body, 0.75f * (1 - u));
                        FxLayers.Light(o, Wraith, 26, 0.6f * (1 - u), 0, Body);
                    }
                    Ring(o, Wraith, t, 0.42f, 12, 1, life: 0.3f, cy: Body);
                    Float(o, FxShape.Plus, Wraith, 5, 0, 4, t, 0.42f, 0.88f, 8, 15, seed, 0, Body);
                    return 0.88f;
                }
                case "raise_skeleton":
                {
                    // 해골 소환 (the caster's part): a small sign of soul light over the raised hand. The bones come up
                    // where the host says (the hit).
                    float hy = Body + 13;
                    Gather(o, Wraith, t, Lead, 11, 4, seed, 0, hy);
                    if (t >= 0.04f) Put(o, FxShape.Rune, Wraith, 12, (int)(t * 10) & 3, 0, hy, 1 - U(t, 0.26f, 0.44f));
                    Fly(o, FxShape.Dot, Wraith, 1, 3, 5, t, Lead, 0.32f, 3, 12, seed, rise: -8, cx: 0, cy: hy);
                    FxLayers.Light(o, Wraith, 14, 0.45f * (1 - U(t, 0.2f, 0.44f)), 0, hy);
                    return 0.44f;
                }
                case "bone_prison":
                {
                    // 뼈 감옥 (the caster's part): a handful of bones flung the way the caster faces.
                    Fly(o, FxShape.Bone, Ivory, 6, LongBone, 4, t, 0.03f, 0.33f, 7, 30, seed, cx: 0, cy: Body, aimed: true, cone: 40, toward: aim);
                    Fly(o, FxShape.Dot, Wraith, 1, 3, 4, t, 0.03f, 0.26f, 5, 20, seed + 1, cx: 0, cy: Body, cone: 60, toward: aim);
                    if (t < 0.16f) Put(o, FxShape.Glint, Ivory, 7, t < 0.08f ? 0 : 1, dx * 8, Body + dy * 8, 1 - U(t, 0.06f, 0.16f));
                    return 0.36f;
                }
                case "curse":
                {
                    // 저주 (the caster's part): a violet sign turning at the pointing hand.
                    float hx = dx * 9, hy = Body + 2 + dy * 9;
                    Gather(o, Gloom, t, Lead, 12, 4, seed, hx, hy);
                    Put(o, FxShape.Rune, Gloom, 10, (int)(t * 12) & 3, hx, hy, 1 - U(t, 0.24f, 0.4f));
                    Fly(o, FxShape.Dot, Gloom, 1, 3, 4, t, Lead, 0.28f, 3, 12, seed, rise: -6, cx: hx, cy: hy);
                    return 0.4f;
                }
                case "corpse_explosion":
                {
                    // 시체 폭발 (the caster's part): a snap of the fingers, no more. The blast is at each corpse.
                    float hy = Body + 12;
                    if (t < 0.2f) Put(o, FxShape.Glint, Wraith, 9, t < 0.1f ? 0 : 1, 0, hy, 1 - U(t, 0.08f, 0.2f));
                    Ring(o, Wraith, t, 0.02f, 6, 1, life: 0.22f, cy: hy);
                    Fly(o, FxShape.Dot, Wraith, 1, 3, 5, t, 0.02f, 0.3f, 2, 11, seed, cx: 0, cy: hy);
                    return 0.36f;
                }
                case "bone_armor":
                {
                    // 뼈 갑옷: bones fly in from all round and fall into their ring about the body (the loop keeps it).
                    float reach = 30 - 19 * Out(U(t, 0, 0.4f));
                    BoneOrbit(o, t, reach, U(t, 0, 0.12f));
                    Ring(o, Wraith, t, 0.38f, 13, 2, life: 0.26f, cy: Body);
                    if (In(t, 0.36f, 0.56f)) Put(o, FxShape.Glint, Ivory, 11, t < 0.46f ? 0 : 1, 0, Body + 4, 1 - U(t, 0.44f, 0.56f));
                    Fly(o, FxShape.Dot, Wraith, 1, 3, 6, t, 0.38f, 0.26f, 6, 16, seed, cx: 0, cy: Body);
                    FxLayers.Light(o, Wraith, 22, 0.5f * (1 - U(t, 0.38f, 0.62f)), 0, Body);
                    return 0.62f;
                }
                case "life_drain":
                {
                    // 생명력 흡수: a thin line of soul light out along the way faced, then what it drinks runs back
                    // down it to the caster, red at the far end and paling to soul green.
                    float L = Math.Max(48, R), reach = L * Out(U(t, 0.03f, 0.16f));
                    float seen = 0.85f * (1 - U(t, 0.55f, 0.8f));
                    for (int k = 0; k * 32 + 16 < reach; k++)
                        Put(o, FxShape.Beam, Wraith, 4, ((int)(t * 18) + k) & 3, dx * (k * 32 + 20), Body + dy * (k * 32 + 20), seen, aim);
                    if (In(t, 0.12f, 0.74f))
                    {
                        for (int i = 0; i < 9; i++)
                        {
                            float phase = Frac(i / 9f + t * 1.7f), along = 8 + (L - 8) * (1 - phase);
                            if (along > reach) continue;
                            float side = (float)Math.Sin(phase * 14 + i * 2.1f) * (2 + 4 * (1 - phase));
                            bool red = phase < 0.45f;
                            Put(o, FxShape.Lump, red ? FxRamp.Blood : Wraith, phase < 0.35f ? 6 : phase < 0.7f ? 5 : 4, (red ? 2 : 1) * 4 + (((int)(t * 20) + i) & 3),
                                dx * along - dy * side, Body + dy * along + dx * side, seen * (float)Math.Min(1, 4 * Math.Min(phase, 1 - phase) + 0.3f));
                        }
                        Put(o, FxShape.Blob, FxRamp.Blood, 7, ((int)(t * 14) & 1) == 0 ? 1 : 2, dx * L, Body + dy * L, seen);
                    }
                    Float(o, FxShape.Plus, Wraith, 5, 0, 3, t, 0.3f, 0.8f, 7, 13, seed, 0, Body);
                    FxLayers.Light(o, Wraith, 18, 0.5f * seen, 0, Body);
                    FxLayers.Light(o, FxRamp.Blood, 16, 0.45f * seen * U(t, 0.1f, 0.2f), dx * L, Body + dy * L);
                    return 0.8f;
                }
                case "skeleton_mage":
                {
                    // 해골 마법사: a sign on the floor before the caster, a shaft of soul light, bones stacking up it,
                    // then the skull with its eyes lit and a staff with a glint at its head.
                    float gx = dx * 18, gy = dy * 18;
                    Put(o, FxShape.Rune, Wraith, 22, (int)(t * 8) & 3, gx, gy, Math.Min(U(t, 0, 0.1f), 1 - U(t, 0.7f, 0.95f)), 0, true);
                    if (In(t, 0.06f, 0.6f)) Put(o, FxShape.Beam, Wraith, 4, (int)(t * 16) & 3, gx, gy + 16, 0.7f * Math.Min(U(t, 0.06f, 0.14f), 1 - U(t, 0.4f, 0.6f)), 90);
                    for (int i = 0; i < 4; i++)
                    {
                        float start = 0.1f + 0.08f * i, u = Out(U(t, start, start + 0.24f));
                        if (t < start) continue;
                        Put(o, FxShape.Bone, Ivory, 7, LongBone, gx + (1 - u) * (i % 2 == 0 ? -7 : 7), gy + 1 + (2 + 3.5f * i) * u, 1 - U(t, 0.72f, 0.9f), 200 * (1 - u));
                    }
                    if (t >= 0.4f) Put(o, FxShape.Bone, Ivory, 9, LitSkull, gx, gy + 6 + 13 * Out(U(t, 0.4f, 0.6f)), Math.Min(U(t, 0.4f, 0.46f), 1 - U(t, 0.78f, 0.95f)));
                    if (t >= 0.5f)
                    {
                        Put(o, FxShape.Streak, Ivory, 16, 1, gx + 8, gy + 9, 1 - U(t, 0.76f, 0.92f), 90);
                        if (t < 0.84f) Put(o, FxShape.Glint, Wraith, 9, t < 0.66f ? 0 : 1, gx + 8, gy + 18, 1 - U(t, 0.66f, 0.84f));
                    }
                    Float(o, FxShape.Dot, Wraith, 1, 3, 6, t, 0.1f, 0.95f, 9, 18, seed, gx, gy);
                    FxLayers.Light(o, Wraith, 24, 0.6f * (1 - U(t, 0.55f, 0.95f)), gx, gy);
                    return 0.95f;
                }
                case "plague":
                {
                    // 역병: a murky green film spreads over the floor to the skill's reach, sick fog drifting low over
                    // it and bubbles rising and going out.
                    float seen = Math.Min(U(t, 0, 0.2f), 1 - U(t, 0.9f, 1.25f));
                    Put(o, FxShape.Wash, Murk, SkillFxArt.Step4(2 * R * (0.5f + 0.45f * Out(U(t, 0, 0.25f)))), seed & 3, 0, 0, 0.7f * seen, 0, true);
                    Put(o, FxShape.Wash, Murk, SkillFxArt.Step4(R * 1.1f), (seed + 2) & 3, 0, 0, 0.35f * seen * (0.7f + 0.3f * (float)Math.Sin(t * 9)), 0, true);
                    Ring(o, Murk, t, 0.04f, R, 2, 0.2f, 0.4f, ground: true);
                    Put(o, FxShape.Dashes, Murk, SkillFxArt.Even(2 * R), (int)(t * 6) & 3, 0, 0, 0.6f * seen, 0, true);
                    for (int i = 0; i < 10; i++)
                    {
                        float phase = Frac(t * 0.75f + Rnd(seed, i, 71));
                        float angle = Rnd(seed, i, 72) * 360, far = R * 0.85f * (float)Math.Sqrt(Rnd(seed, i, 73));
                        Put(o, FxShape.Smoke, i % 3 == 0 ? FxRamp.Smoke : Murk, 9 + (i & 1) * 2, phase < 0.25f ? 0 : phase < 0.5f ? 1 : phase < 0.75f ? 2 : 3,
                            Cos(angle) * far + 7 * phase, Sin(angle) * far * 0.8f + 3 + 3 * phase, 0.5f * seen * (float)Math.Sin(Math.PI * phase));
                    }
                    Float(o, FxShape.Edge, Murk, 4, 1, 7, t, 0.15f, 1.15f, R * 0.8f, 8, seed);
                    Float(o, FxShape.Dot, Wraith, 1, 2, 5, t, 0.1f, 1.1f, R * 0.7f, 10, seed + 5);
                    FxLayers.Light(o, Murk, R, 0.35f * seen);
                    return 1.25f;
                }
                case "lord_of_dead":
                {
                    // 죽음의 군주: a crown of bone rises over the head, a sign of soul light under the feet and souls
                    // climbing past.
                    Put(o, FxShape.Rune, Wraith, 26, (int)(t * 8) & 3, 0, 0, Math.Min(U(t, 0, 0.1f), 1 - U(t, 0.55f, 0.85f)), 0, true);
                    for (int i = 0; i < 5; i++)
                    {
                        float u = Out(U(t, 0.06f + 0.03f * i, 0.3f + 0.03f * i));
                        int tall = i == 2 ? 8 : i % 2 == 1 ? 6 : 5;
                        Put(o, FxShape.Bone, Ivory, tall, LongBone, (i - 2) * 3.5f, Body + 4 + 11 * u + tall / 2f, u * (1 - U(t, 0.66f, 0.85f)), 90 - (i - 2) * 9);
                    }
                    if (In(t, 0.3f, 0.6f)) Put(o, FxShape.Glint, Wraith, 11, t < 0.45f ? 0 : 1, 0, Body + 24, 1 - U(t, 0.45f, 0.6f));
                    Fly(o, FxShape.Wisp, Wraith, 4, 0, 4, t, 0.12f, 0.6f, 8, 12, seed, rise: 24, aimed: true, cone: 70, toward: 90);
                    Float(o, FxShape.Dot, Wraith, 1, 3, 5, t, 0.1f, 0.85f, 10, 16, seed, 0, 2);
                    FxLayers.Light(o, Wraith, 24, 0.55f * (1 - U(t, 0.45f, 0.85f)), 0, Body);
                    return 0.85f;
                }
                case "army_of_dead":
                {
                    // 망자의 군단 (궁극기): a great sign turns on the floor and it splits all round; hands claw out in
                    // many places and skulls lift after them, souls streaming up. Each skeleton's own rising is the hit.
                    Gather(o, Wraith, t, Lead, 22, 7, seed);
                    float seen = Math.Min(U(t, 0.04f, 0.16f), 1 - U(t, 1, 1.3f));
                    Put(o, FxShape.Rune, Wraith, 72, (int)(t * 6) & 3, 0, 0, 0.8f * seen, 0, true);
                    Put(o, FxShape.Dashes, Wraith, 104, (int)(t * 8) & 3, 0, 0, 0.6f * seen, 0, true);
                    FxLayers.Shock(o, Wraith, t, Lead, 56, ground: true);
                    FxLayers.Splits(o, Wraith, 6, t, Lead, 1.25f, 52, seed);
                    for (int i = 0; i < 8; i++)
                    {
                        float start = 0.14f + 0.06f * ((i * 3) % 8), age = t - start;
                        if (age < 0 || age > 0.8f) continue;
                        float angle = i * 45 + 20 * Rnd(seed, i, 81), far = 24 + 26 * Rnd(seed, i, 82);
                        float x = Cos(angle) * far, y = Sin(angle) * far * 0.75f;
                        if (age < 0.45f) Put(o, FxShape.Bone, Ivory, 9, BoneHand, x - 3, y - 3 + 8 * (Out(U(age, 0, 0.16f)) - U(age, 0.3f, 0.45f)), U(age, 0, 0.06f));
                        if (age >= 0.2f) Put(o, FxShape.Bone, Ivory, 9, i % 2 == 0 ? LitSkull : Skull, x + 2, y + 1 + 10 * Out(U(age, 0.2f, 0.45f)), U(0.8f - age, 0, 0.25f));
                        if (age < 0.5f) Put(o, FxShape.Smoke, Ivory, 6, age < 0.15f ? 0 : age < 0.3f ? 1 : 2, x, y + 1 + 6 * age, 0.5f * (1 - age * 2));
                        if (In(age, 0.25f, 0.8f)) Put(o, FxShape.Wisp, Wraith, 4, ((int)(t * 12) + i) & 3, x + (float)Math.Sin(age * 12 + i) * 2, y + 10 + 50 * (age - 0.25f), 1 - U(age, 0.5f, 0.8f), 90);
                    }
                    FxLayers.Light(o, Wraith, 72, 0.6f * seen);
                    return 1.3f;
                }
                case "soul_harvest":
                {
                    // 영혼 수확 (궁극기): a scythe of soul light swept once all the way round at the skill's reach,
                    // a sign under the feet and souls torn loose over the whole field (each beat's hit draws them in).
                    Gather(o, Wraith, t, Lead, 24, 8, seed);
                    float seen = Math.Min(U(t, 0.04f, 0.16f), 1 - U(t, 0.95f, 1.3f));
                    Put(o, FxShape.Rune, Wraith, 56, (int)(t * 8) & 3, 0, 0, 0.75f * seen, 0, true);
                    Put(o, FxShape.Dashes, Wraith, SkillFxArt.Even(2 * R), (int)(t * 6) & 3, 0, 0, 0.6f * seen, 0, true);
                    Ring(o, Wraith, t, Lead, R, 3, 0.2f, 0.5f, ground: true);
                    if (In(t, Lead, 0.62f))
                    {
                        float u = U(t, Lead, 0.55f), turn = 100 - 420 * Out(u), fade = 1 - U(t, 0.45f, 0.62f);
                        int wide = u < 0.2f ? 90 : 150;
                        Put(o, FxShape.Smear, Wraith, SkillFxArt.Step4(Math.Min(R, 96) * 0.92f), wide, 0, Body, fade, turn);
                        Put(o, FxShape.Smear, Wraith, SkillFxArt.Step4(Math.Min(R, 96) * 0.66f), wide, 0, Body, 0.7f * fade, turn + 14);
                        Put(o, FxShape.Smear, FxRamp.Plain, SkillFxArt.Step4(Math.Min(R, 96) * 0.4f), wide, 0, Body, 0.45f * fade, turn + 26);
                    }
                    FxLayers.Shock(o, Wraith, t, 0.14f, R * 0.7f, 0, Body);
                    for (int i = 0; i < 12; i++)
                    {
                        // Souls shaken out of the floor: each rises where the blade has passed and hangs.
                        float start = 0.16f + 0.4f * (i / 12f), age = t - start;
                        if (age < 0 || age > 0.75f) continue;
                        float angle = 100 - 360 * (i / 12f), far = R * (0.4f + 0.5f * Rnd(seed, i, 91));
                        Put(o, FxShape.Wisp, Wraith, 5, ((int)(t * 12) + i) & 3, Cos(angle) * far + (float)Math.Sin(age * 10 + i) * 2, Sin(angle) * far * 0.8f + 4 + 26 * Out(U(age, 0, 0.75f)),
                            Math.Min(U(age, 0, 0.08f), 1 - U(age, 0.45f, 0.75f)), 90);
                    }
                    FxLayers.Light(o, Wraith, Math.Min(R, 96), 0.6f * seen);
                    return 1.3f;
                }
                default: return 0;
            }
        }

        // The soul arrow in flight (round where it is, t its age): a wisp's head leading, a tail of lumps that shrink
        // and waver, motes shed behind, its light on the floor under it.
        static void SoulShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "soul_bolt") return;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            for (int i = 4; i >= 1; i--)
            {
                float back = 2 + i * 3.4f, wave = (float)Math.Sin(t * 28 + i * 1.4f) * 0.55f * i;
                Put(o, FxShape.Lump, Wraith, Math.Max(2, (int)Math.Round(7 - i * 1.3f)), (i > 2 ? 3 : 2) * 4 + (((int)(t * 25) + i) & 3), -dx * back - dy * wave, -dy * back + dx * wave, i > 2 ? 0.55f : 0.9f);
            }
            for (int i = 0; i < 3; i++)
            {
                float phase = Frac(t * 3.4f + i / 3f), back = 8 + phase * 16, side = (Rnd(c.Seed, i, 95) - 0.5f) * 7;
                Put(o, FxShape.Dot, Wraith, 1, 3, -dx * back - dy * side, -dy * back + dx * side + phase * 3, 1 - phase);
            }
            Put(o, FxShape.Wisp, Wraith, 7, (int)(t * 14) & 3, -dx * 5, -dy * 5, 1, face);
            Put(o, FxShape.Lump, Wraith, 4, (int)(t * 25) & 3, dx, dy);
            FxLayers.Light(o, Wraith, 14, 0.45f, 0, -6);
        }

        static float SoulHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            float R = c.Radius;
            switch (skill)
            {
                case "soul_bolt":
                {
                    // The arrow bursts into scraps of soul that lift away.
                    if (t < 0.14f) Put(o, FxShape.Blob, Wraith, 10, t < 0.05f ? 0 : t < 0.1f ? 1 : 3, 0, 0);
                    Ring(o, Wraith, t, 0, 10, 2, life: 0.24f);
                    Fly(o, FxShape.Wisp, Wraith, 3, 0, 4, t, 0, 0.32f, 3, 15, seed, rise: 8, aimed: true);
                    Fly(o, FxShape.Dot, Wraith, 1, 3, 5, t, 0.02f, 0.3f, 2, 13, seed + 1);
                    FxLayers.Light(o, Wraith, 20, 0.6f * (1 - U(t, 0, 0.22f)));
                    return 0.38f;
                }
                case "raise_skeleton":
                    // 해골 소환: the bones come up out of the floor where the skeleton stands.
                    return Unearth(o, t, 0, 0, 0, seed);
                case "army_of_dead":
                    // One of the army (up to a dozen at once, so few pieces each).
                    return Unearth(o, t, 0, 0, 0, seed, lean: true);
                case "bone_prison":
                {
                    // 뼈 감옥: ribs shoot up out of the floor in a ring round the one held, those behind first, and
                    // lock over it with a snap; they stand a moment and fall to splinters.
                    const float falls = 1.0f, over = 1.3f;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            float angle = i * 45 + 22, depth = Sin(angle);
                            if (depth > 0 != (pass == 0)) continue;
                            float start = 0.015f * ((i * 3) % 8), up = Out(U(t, start, start + 0.14f));
                            if (t < start) continue;
                            int tall = Math.Max(4, 4 * (int)Math.Round((4 + 13 * up) / 4));
                            float drop = t > falls ? 6 * U(t, falls, over) : 0;
                            Put(o, FxShape.Bone, Ivory, tall, Cos(angle) < 0 ? RibRight : RibLeft, Cos(angle) * 11, depth * 4.5f + tall / 2f - 1 - drop,
                                (depth > 0 ? 0.7f : 1) * (1 - U(t, falls, over)));
                        }
                    }
                    Puffs(o, Ivory, 4, t, 0, 0.4f, 6, 14, seed, size: 5, rise: 4);
                    Ring(o, Wraith, t, 0.14f, 13, 1, life: 0.26f, cy: 2, ground: true);
                    if (In(t, 0.14f, 0.34f)) Put(o, FxShape.Glint, Ivory, 11, t < 0.24f ? 0 : 1, 0, 18, 1 - U(t, 0.22f, 0.34f));
                    if (t < falls) Put(o, FxShape.Broken, Wraith, 26, SkillFxArt.BrokenFrame(1, 6, (int)(t * 5)), 0, 0, 0.5f * U(t, 0.1f, 0.2f), 0, true);
                    Fly(o, FxShape.Chunk, Ivory, 3, 0, 6, t, falls, 0.26f, 8, 17, seed, hop: 5);
                    FxLayers.Light(o, Wraith, 18, 0.4f * (1 - U(t, 0.2f, 0.6f)));
                    return over;
                }
                case "curse":
                {
                    // 저주: a violet sign opens on the floor to the skill's reach, a ghostly skull sinks over it and
                    // dark streaks rain down on all it marks.
                    float seen = Math.Min(U(t, 0, 0.12f), 1 - U(t, 0.75f, 1.05f));
                    Put(o, FxShape.Rune, Gloom, SkillFxArt.Even(2 * R * 0.86f), (int)(t * 5) & 3, 0, 0, 0.8f * seen, 0, true);
                    Put(o, FxShape.Dashes, Gloom, SkillFxArt.Even(2 * R), (int)(t * 6) & 3, 0, 0, 0.7f * seen, 0, true);
                    Ring(o, Gloom, t, 0, R, 2, 0.14f, 0.4f, ground: true);
                    for (int i = 0; i < 9; i++)
                    {
                        float phase = Frac(t * 1.7f + i / 9f + 0.5f * Rnd(seed, i, 75));
                        float x = (Rnd(seed, i, 76) - 0.5f) * R * 1.6f, y = (Rnd(seed, i, 77) - 0.5f) * R * 1.1f;
                        Put(o, FxShape.Streak, i % 3 == 0 ? Wraith : Gloom, 7, 1, x, y + 22 * (1 - phase), 0.85f * seen * (1 - phase * phase), 90);
                    }
                    if (t < 0.85f)
                    {
                        float sink = Out(U(t, 0, 0.4f));
                        Put(o, FxShape.Bone, Wraith, 18, Skull, 0, 40 - 18 * sink + (float)Math.Sin(t * 8) * 1.2f, 0.8f * Math.Min(U(t, 0, 0.15f), 1 - U(t, 0.6f, 0.85f)));
                    }
                    Float(o, FxShape.Dot, Gloom, 1, 3, 6, t, 0.1f, 1, R * 0.8f, -8, seed, 0, 8);
                    FxLayers.Light(o, Gloom, R * 0.9f, 0.5f * seen);
                    return 1.05f;
                }
                case "corpse_explosion":
                {
                    // 시체 폭발: a ball of soul fire where the corpse lay, its ring at the skill's reach, bones and a
                    // skull thrown high, and the soul let go lifting out of the smoke.
                    FxLayers.Ball(o, Wraith, t, 0, R * 0.62f, seed & 1);
                    FxLayers.Shock(o, Wraith, t, 0.03f, R);
                    Ring(o, Wraith, t, 0, R, 2, ground: true);
                    FxLayers.Scorch(o, t, 0.08f, 1.05f, R * 0.6f, seed);
                    FxLayers.Embers(o, Wraith, 8, t, 0.02f, R, seed);
                    Fly(o, FxShape.Bone, Ivory, 7, LongBone, 6, t, 0.02f, 0.55f, 4, R * 0.95f, seed, hop: 15, aimed: true);
                    Fly(o, FxShape.Chunk, Ivory, 3, 1, 6, t, 0.02f, 0.45f, 3, R * 0.8f, seed + 2, hop: 9);
                    if (In(t, 0.04f, 0.7f))
                    {
                        float u = U(t, 0.04f, 0.7f);
                        Put(o, FxShape.Bone, Ivory, 9, Skull, (Rnd(seed, 0, 78) - 0.5f) * 24 * u, 6 + 34 * (float)Math.Sin(u * Math.PI), 1 - U(u, 0.8f, 1), 540 * u);
                    }
                    FxLayers.Pall(o, t, 0.2f, R * 0.5f);
                    Fly(o, FxShape.Wisp, Wraith, 4, 0, 4, t, 0.16f, 0.62f, 3, 14, seed + 3, rise: 26, aimed: true, cone: 100, toward: 90);
                    FxLayers.Light(o, Wraith, R * 1.3f, 0.8f * (1 - U(t, 0, 0.4f)));
                    return 1.05f;
                }
                case "life_drain":
                    // Where the line ends: a small red spatter (the line itself is the cast).
                    Fly(o, FxShape.Dot, FxRamp.Blood, 1, 2, 5, t, 0, 0.26f, 2, 10, seed);
                    Ring(o, FxRamp.Blood, t, 0, 6, 1, life: 0.2f);
                    return 0.3f;
                case "soul_harvest":
                {
                    // One beat of the harvest: souls all over the field are reaped in to the caster, a broken ring
                    // closing with them, and the caster flares as they arrive.
                    float far = Math.Min(R, 100);
                    SoulsIn(o, Wraith, 12, t, 0, 0.5f, far * 0.45f, far * 0.92f, seed, size: 5, curl: 70);
                    if (t < 0.4f)
                    {
                        float u = U(t, 0, 0.4f);
                        Put(o, FxShape.Broken, Wraith, SkillFxArt.Even(2 * far * (0.8f - 0.6f * u * u)), SkillFxArt.BrokenFrame(1, 6, (int)(t * 12)), 0, 0, 0.3f + 0.4f * u, 0, true);
                    }
                    if (In(t, 0.3f, 0.55f))
                    {
                        float u = U(t, 0.3f, 0.55f);
                        Put(o, FxShape.Glow, Wraith, SkillFxArt.Even(18 + 10 * u), 0, 0, Body, 0.7f * (1 - u));
                        FxLayers.Light(o, Wraith, 30, 0.55f * (1 - u), 0, Body);
                    }
                    Ring(o, Wraith, t, 0.34f, 14, 1, life: 0.2f, cy: Body);
                    return 0.55f;
                }
                default: return 0;
            }
        }

        static void SoulLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "bone_armor") return;
            // 뼈 갑옷 while it holds: the bones keep turning round the body over a thin broken ring of soul light.
            Put(o, FxShape.Broken, Wraith, 24, SkillFxArt.BrokenFrame(1, 5, (int)(t * 6)), 0, 0, 0.4f, 0, true);
            BoneOrbit(o, t, 11, 1);
        }
    }

    // The necromancer's bones (FxShape.Bone), drawn in whatever ramp they are asked in (ivory in the dust ramp, a
    // ghost's in the soul ramp).
    static partial class SkillFxArt
    {
        static readonly Rgba SoulEye = Rgba.Hex("#A8F0C8");

        static readonly string[] SkullSmall =
        {
            ".WWWWW.",
            "WWWWWWW",
            "WDDWDDW",
            "WDDWDDW",
            "MWWDWWM",
            ".MWWWM.",
            ".MSMSM.",
        };

        static readonly string[] SkullLarge =
        {
            "..WWWWW..",
            ".WWWWWWW.",
            "WWWWWWWWW",
            "WDDWWWDDW",
            "WDDWWWDDW",
            "MWWWDWWWM",
            ".MWWWWWM.",
            "..MSMSM..",
            "..M.M.M..",
        };

        static readonly string[] HandRows =
        {
            "W.W.W..",
            "W.W.W.W",
            "M.W.W.W",
            "W.M.M.M",
            "MWWWW.W",
            ".WWWWWM",
            ".MWWWM.",
            "..WWM..",
            "..WM...",
            "..WM...",
        };

        static PixelImage Bone(Rgba[] r, int size, int frame)
        {
            var colors = new Dictionary<char, Rgba> { ['W'] = r[3], ['M'] = r[2], ['S'] = r[1], ['D'] = r[0].Scale(0.4f) };
            switch (frame)
            {
                case 1:
                case 5:
                {
                    // A skull seen from the front: size its width (7, 9 or twice 9). Frame 5 has its eyes lit.
                    if (frame == 5) colors['D'] = SoulEye;
                    var skull = PixelImage.FromRows(colors, size < 9 ? SkullSmall : SkullLarge);
                    return size >= 18 ? Doubled(skull) : skull;
                }
                case 2:
                case 3:
                {
                    // A rib standing out of the floor, size its height, its tip curving over to +x (2) or -x (3).
                    int tall = Math.Clamp(size, 4, 24), lean = Math.Max(1, tall / 4);
                    var rib = new PixelImage(lean + 2, tall);
                    for (int y = 0; y < tall; y++)
                    {
                        float k = 1 - y / (float)Math.Max(1, tall - 1);
                        int over = (int)Math.Round(lean * k * k), x = frame == 2 ? over : lean + 1 - over;
                        rib[x, y] = y % 4 == 3 ? r[2] : r[3];
                        if (y > 0) rib[frame == 2 ? x + 1 : x - 1, y] = r[1];
                    }
                    return rib;
                }
                case 4:
                    // A hand of bone reaching up out of the floor.
                    return PixelImage.FromRows(colors, HandRows);
                default:
                {
                    // A long bone along +x, size its length: a shaft lit above, two knuckles at each end.
                    int length = Math.Clamp(size, 5, 20);
                    if (length < 9)
                    {
                        // Short: a shaft one pixel thick, a knuckle above and below each end.
                        var bit = new PixelImage(length, 3);
                        for (int x = 0; x < length; x++) bit[x, 1] = x == 0 || x == length - 1 ? r[2] : r[3];
                        bit[0, 0] = bit[length - 1, 0] = r[3];
                        bit[0, 2] = bit[length - 1, 2] = r[1];
                        return bit;
                    }
                    var bone = new PixelImage(length, 4);
                    for (int x = 1; x < length - 1; x++)
                    {
                        bone[x, 1] = r[3];
                        bone[x, 2] = r[1];
                    }
                    foreach (int x in new[] { 0, 1, length - 2, length - 1 })
                    {
                        bone[x, 0] = r[3];
                        bone[x, 3] = r[1];
                    }
                    return bone;
                }
            }
        }

        static PixelImage Doubled(PixelImage small)
        {
            var image = new PixelImage(small.Width * 2, small.Height * 2);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) image[x, y] = small[x / 2, y / 2];
            return image;
        }
    }
}
