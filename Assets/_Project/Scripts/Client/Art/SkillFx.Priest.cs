using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The priest's thirteen (Docs/ClassW1/priest.md): white and gold, the holy ramp. Healing is soft (a wash of light
    // on the floor, motes and plus signs rising), the holy nova and heaven's grace are the loud ones (pillars and
    // rings). Same rules as the rest of SkillFx: a short gathering, the blow, what is left; nothing keeps state.
    // Most of what a priest does lands on someone else (SimEventType.Burst at the ally, the field or the bolt's end):
    // that is the skill's Hit.
    static partial class SkillFx
    {
        static readonly HashSet<string> Prayers = new HashSet<string>
        {
            "holy_bolt", "heal", "blessing", "holy_shield", "purify", "holy_spring", "holy_nova", "guardian_angel",
            "faith_aura", "light_chain", "great_heal", "resurrection", "heavens_grace",
        };

        static bool IsPrayer(string skill) => Prayers.Contains(skill);

        static bool PrayerLoops(string skill) => skill == "faith_aura";

        // The priest's skills that are no projectile and still land away from where they are cast (on the ally, on
        // the field): the preview tool stages that after the cast.
        static bool PrayerStrikesElsewhere(string skill) =>
            skill == "heal" || skill == "holy_shield" || skill == "guardian_angel" || skill == "great_heal"
            || skill == "resurrection" || skill == "holy_spring" || skill == "heavens_grace";

        const FxRamp Holy = FxRamp.Holy;

        // A pillar of light standing on the floor at x: beams end on end, the lowest brightest.
        static void Pillar(List<FxStamp> o, FxRamp ramp, float t, float x, float y, int pieces, int thick, float alpha)
        {
            for (int i = 0; i < pieces; i++)
                Put(o, FxShape.Beam, ramp, thick, ((int)(t * 20) + i) & 3, x, y + 16 + i * 32, alpha * (1 - i * 0.22f), 90);
        }

        // Light settling on someone: a wash on the floor under them, a ring, plus signs and motes going up.
        static void Mend(List<FxStamp> o, float t, int seed, float life, int plus, bool gold)
        {
            float fade = 1 - U(t, life * 0.55f, life);
            if (In(t, 0, life))
            {
                Put(o, FxShape.Wash, Holy, 32, seed & 3, 0, 0, 0.8f * U(t, 0, 0.08f) * fade, 0, true);
                Put(o, FxShape.Glow, gold ? FxRamp.Gold : Holy, 28, 0, 0, 0, 0.45f * fade, 0, true);
            }
            Ring(o, Holy, t, 0, 12, 1, 0.1f, 0.3f, ground: true);
            Float(o, FxShape.Plus, FxRamp.Heal, 5, 0, plus, t, 0.04f, life, 9, 22, seed, 0, 4);
            Float(o, FxShape.Dot, Holy, 1, 3, plus + 2, t, 0, life, 11, 26, seed + 5, 0, 2);
            if (In(t, 0, life)) FxLayers.Light(o, Holy, 30, 0.6f * fade, 0, 6);
        }

        static float PrayerCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            const float A = Lead;
            switch (skill)
            {
                case "holy_bolt":
                {
                    // 빛의 화살: light drawn to the hand, a four-pointed glint as it leaves.
                    Gather(o, Holy, t, A, 12, 4, seed, dx * 5, 10 + dy * 3);
                    if (In(t, A, 0.26f)) Put(o, FxShape.Glint, Holy, 9, t < 0.18f ? 2 : 0, dx * 8, 10 + dy * 5);
                    Ring(o, FxRamp.Gold, t, A, 7, 1, 0.06f, 0.2f, dx * 6, 10 + dy * 4);
                    FxLayers.Embers(o, Holy, 4, t, A, 12, seed, dx * 6, 10, 90, face, 0.22f);
                    if (In(t, 0, 0.32f)) FxLayers.Light(o, Holy, 22, 0.6f * (1 - U(t, 0.16f, 0.32f)), dx * 6, 10);
                    return 0.32f;
                }
                case "heal":
                {
                    // 치유: the hand is raised, a mote of light goes up from it and a plus sign with it; the light
                    // itself settles on the ally (PrayerHit).
                    Gather(o, Holy, t, A, 14, 5, seed, cy: 12);
                    if (In(t, A, 0.3f)) Put(o, FxShape.Glint, Holy, 7, t < 0.2f ? 1 : 0, 0, 16);
                    Float(o, FxShape.Plus, FxRamp.Heal, 3, 0, 3, t, A, 0.45f, 7, 14, seed, 0, 10);
                    Float(o, FxShape.Dot, Holy, 1, 3, 4, t, 0.04f, 0.45f, 8, 16, seed + 3, 0, 8);
                    if (In(t, 0, 0.45f)) FxLayers.Light(o, Holy, 22, 0.45f * (1 - U(t, 0.25f, 0.45f)), 0, 10);
                    return 0.45f;
                }
                case "blessing":
                {
                    // 축복: a golden circle opens under the priest and a ring goes out over the party; glints stand
                    // overhead a moment, like a word spoken.
                    float reach = Math.Min(R, 44);
                    Gather(o, FxRamp.Gold, t, A, 16, 5, seed, cy: 10);
                    if (In(t, 0.02f, 0.6f)) Put(o, FxShape.Rune, FxRamp.Gold, 28, (int)(t * 12) % 16, 0, 0, 0.85f * U(t, 0.02f, 0.12f) * (1 - U(t, 0.4f, 0.6f)), 0, true);
                    Ring(o, FxRamp.Gold, t, A, reach, 1, 0.3f, 0.36f, ground: true);
                    FxLayers.Shock(o, Holy, t, A, 16, 0, 0, 0.26f, true);
                    for (int i = 0; i < 3; i++)
                    {
                        float from = A + i * 0.08f;
                        if (In(t, from, from + 0.3f)) Put(o, FxShape.Glint, i == 1 ? Holy : FxRamp.Gold, i == 1 ? 9 : 7, t < from + 0.1f ? 2 : t < from + 0.2f ? 1 : 0, (i - 1) * 9, 24 + (i == 1 ? 4 : 0) + 6 * U(t, from, from + 0.3f));
                    }
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 3, 6, t, A, 0.65f, 14, 22, seed, 0, 2);
                    if (In(t, 0, 0.6f)) FxLayers.Light(o, FxRamp.Gold, 34, 0.6f * (1 - U(t, 0.3f, 0.6f)), 0, 8);
                    return 0.65f;
                }
                case "holy_shield":
                {
                    // 신성한 방패: light gathered and pushed out the way the priest faces; the shell closes round the
                    // ally (PrayerHit).
                    Gather(o, Holy, t, A, 14, 5, seed, cy: 12);
                    if (In(t, A, 0.34f))
                    {
                        float u = Out(U(t, A, 0.24f));
                        Put(o, FxShape.Broken, Holy, SkillFxArt.Even(10 + 10 * u), SkillFxArt.BrokenFrame(1, 3, (int)(t * 12)), dx * (4 + 8 * u), 12 + dy * (2 + 6 * u), 1 - U(t, 0.24f, 0.34f));
                    }
                    if (In(t, A, 0.28f)) Put(o, FxShape.Glint, FxRamp.Gold, 7, t < 0.2f ? 1 : 0, dx * 6, 12 + dy * 4);
                    FxLayers.Embers(o, Holy, 4, t, A, 10, seed, 0, 12, life: 0.24f);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, Holy, 22, 0.5f * (1 - U(t, 0.2f, 0.4f)), 0, 10);
                    return 0.4f;
                }
                case "purify":
                {
                    // 정화: a clean white ring washes out over the floor and what clung to the party lifts off as mist.
                    float reach = Math.Min(R, 48);
                    Gather(o, Holy, t, A, 14, 4, seed, cy: 6);
                    if (In(t, A, 0.55f)) Put(o, FxShape.Wash, Holy, 32, seed & 3, 0, 0, 0.8f * U(t, A, A + 0.08f) * (1 - U(t, 0.3f, 0.55f)), 0, true);
                    Ring(o, Holy, t, A, reach, 2, 0.3f, 0.34f, ground: true);
                    Ring(o, FxRamp.Mist, t, A + 0.08f, reach * 0.7f, 1, 0.3f, 0.3f, ground: true);
                    Puffs(o, FxRamp.Mist, 4, t, A, 0.6f, 6, 18, seed, 6, 0.45f, rise: 12);
                    Float(o, FxShape.Dot, Holy, 1, 3, 8, t, A, 0.6f, 18, 26, seed, 0, 2);
                    if (In(t, A + 0.04f, 0.3f)) Put(o, FxShape.Glint, Holy, 7, t < 0.22f ? 1 : 0, 0, 18);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Holy, 34, 0.55f * (1 - U(t, 0.25f, 0.5f)), 0, 6);
                    return 0.6f;
                }
                case "holy_spring":
                {
                    // 성스러운 샘: the staff touches the ground and light wells up once; the spring itself is the mark
                    // on the floor where it was placed, breathing with each beat (PrayerHit).
                    Gather(o, Holy, t, A, 16, 5, seed, cy: 4);
                    Ring(o, FxRamp.Gold, t, A, 11, 1, 0.1f, 0.28f, ground: true);
                    if (In(t, A, 0.5f)) Put(o, FxShape.Glow, Holy, 24, 0, 0, 0, 0.6f * (1 - U(t, 0.25f, 0.5f)), 0, true);
                    for (int i = 0; i < 8; i++)
                    {
                        float from = A + 0.16f * Rnd(seed, i, 61), u = (t - from) / 0.3f;
                        if (u < 0 || u >= 1) continue;
                        float aside = (Rnd(seed, i, 62) - 0.5f) * 14;
                        Put(o, FxShape.Dot, i % 3 == 0 ? FxRamp.Gold : Holy, 1 + (i & 1), 3, aside * Out(u), 2 + (16 + 6 * Rnd(seed, i, 63)) * Out(u) - 5 * u * u, 1 - u * u);
                    }
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Holy, 26, 0.5f * (1 - U(t, 0.25f, 0.5f)), 0, 4);
                    return 0.5f;
                }
                case "holy_nova":
                {
                    // 신성 폭발: light pulled in tight, then thrown out to the true reach: a hard white ring, a gold
                    // one behind it, rays between, and a pillar at the middle that thins away.
                    Gather(o, Holy, t, A, 22, 8, seed);
                    if (In(t, 0, A)) Put(o, FxShape.Glint, Holy, 9, 2, 0, 0);
                    FxLayers.Shock(o, Holy, t, A, R, 0, 0, 0.3f, true);
                    Ring(o, Holy, t, A, R, 3, 0.12f, 0.32f);
                    Ring(o, FxRamp.Gold, t, A + 0.05f, R * 0.8f, 2, 0.12f, 0.34f);
                    if (In(t, A, 0.5f))
                    {
                        Put(o, FxShape.Glow, Holy, SkillFxArt.Step4(R * 1.8f), 0, 0, 0, 0.6f * (1 - U(t, 0.2f, 0.5f)), 0, true);
                        Pillar(o, Holy, t, 0, -6, 2, t < 0.24f ? 8 : 4, 1 - U(t, 0.28f, 0.5f));
                    }
                    Fly(o, FxShape.Streak, Holy, 12, 1, 12, t, A, 0.26f, R * 0.25f, R * 0.95f, seed, aimed: true);
                    Fly(o, FxShape.Glint, FxRamp.Gold, 7, 1, 6, t, A + 0.04f, 0.3f, R * 0.4f, R, seed + 9);
                    FxLayers.Embers(o, Holy, 10, t, A, R, seed, life: 0.5f);
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 3, 8, t, 0.3f, 0.75f, R * 0.7f, 16, seed + 4);
                    if (In(t, 0, 0.6f)) FxLayers.Light(o, Holy, R * 1.5f, 1 - U(t, 0.25f, 0.6f));
                    return 0.75f;
                }
                case "guardian_angel":
                {
                    // 수호천사: a glint of light let go upward from the hand; the wings open over the ally (PrayerHit).
                    Gather(o, Holy, t, A, 14, 5, seed, cy: 12);
                    if (In(t, A, 0.5f))
                    {
                        float u = U(t, A, 0.5f);
                        Put(o, FxShape.Glint, Holy, 7, u < 0.5f ? 1 : 0, Sin(u * 360) * 5 + dx * 4, 14 + 20 * Out(u), 1 - u * u);
                    }
                    if (In(t, A, 0.3f)) Put(o, FxShape.Glint, FxRamp.Gold, 7, t < 0.2f ? 1 : 0, 0, 16);
                    Float(o, FxShape.Dot, Holy, 1, 3, 5, t, 0.04f, 0.5f, 9, 18, seed, 0, 8);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Holy, 22, 0.5f * (1 - U(t, 0.25f, 0.5f)), 0, 12);
                    return 0.5f;
                }
                case "faith_aura":
                {
                    // 신앙의 오라: the circle is drawn under the priest and a ring goes out to say how far it holds;
                    // what stays while it is on is the Loop.
                    float reach = Math.Min(R, 44);
                    Gather(o, FxRamp.Gold, t, A, 18, 6, seed, cy: 6);
                    if (In(t, 0.02f, 0.6f))
                    {
                        float u = Out(U(t, 0.02f, 0.3f));
                        Put(o, FxShape.Rune, FxRamp.Gold, SkillFxArt.Even(12 + 16 * u), (int)(t * 16) % 16, 0, 0, 0.9f * (1 - U(t, 0.42f, 0.6f)), 0, true);
                        Put(o, FxShape.Broken, Holy, SkillFxArt.Even(20 + 12 * u), SkillFxArt.BrokenFrame(1, 4, (int)(t * 8)), 0, 0, 0.8f * (1 - U(t, 0.42f, 0.6f)), 0, true);
                    }
                    Ring(o, FxRamp.Gold, t, A + 0.06f, reach, 1, 0.3f, 0.36f, ground: true);
                    if (In(t, A, 0.5f)) Pillar(o, Holy, t, 0, 0, 1, 4, 0.7f * (1 - U(t, 0.3f, 0.5f)));
                    Float(o, FxShape.Dot, Holy, 1, 3, 6, t, A, 0.6f, 14, 20, seed, 0, 2);
                    if (In(t, 0, 0.6f)) FxLayers.Light(o, FxRamp.Gold, 32, 0.6f * (1 - U(t, 0.3f, 0.6f)), 0, 6);
                    return 0.6f;
                }
                case "light_chain":
                {
                    // 빛의 사슬: a link of light snaps out of the hand the way the priest faces (the jumps between
                    // enemies are the host's Chained events).
                    Gather(o, Holy, t, A, 12, 4, seed, dx * 5, 10 + dy * 3);
                    if (In(t, A, 0.36f))
                    {
                        float u = Out(U(t, A, 0.24f)), length = 10 + 30 * u, fade = 1 - U(t, 0.24f, 0.36f);
                        Put(o, FxShape.Tether, Holy, SkillFxArt.Step4(length), (int)(t * 30) & 3, dx * (8 + length / 2), 10 + dy * (8 + length / 2), fade, face);
                        for (int k = 0; k < 3; k++)
                        {
                            float at = 8 + length * (k + 1) / 3f;
                            Put(o, FxShape.Edge, FxRamp.Gold, 6, 1, dx * at, 10 + dy * at, fade);
                        }
                        Put(o, FxShape.Glint, Holy, 9, t < 0.2f ? 2 : 1, dx * (10 + length), 10 + dy * (10 + length), fade);
                    }
                    FxLayers.Embers(o, FxRamp.Gold, 5, t, A, 14, seed, dx * 6, 10, 80, face, 0.24f);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, Holy, 26, 0.6f * (1 - U(t, 0.2f, 0.4f)), dx * 8, 10);
                    return 0.4f;
                }
                case "great_heal":
                {
                    // 대치유: the priest stands in a pillar of soft light and a wide slow ring carries it to everyone;
                    // each ally gets the light settling on them (PrayerHit).
                    Gather(o, Holy, t, A, 22, 7, seed, cy: 8);
                    if (In(t, A, 0.85f))
                    {
                        float fade = 1 - U(t, 0.5f, 0.85f);
                        Put(o, FxShape.Wash, Holy, 32, seed & 3, 0, 0, 0.85f * U(t, A, A + 0.1f) * fade, 0, true);
                        Put(o, FxShape.Glow, Holy, 44, 0, 0, 0, 0.5f * fade, 0, true);
                        Pillar(o, Holy, t, 0, -2, 2, 6, 0.75f * fade);
                    }
                    Ring(o, Holy, t, A, 30, 2, 0.3f, 0.4f, ground: true);
                    Ring(o, FxRamp.Heal, t, A + 0.14f, 46, 1, 0.3f, 0.45f, ground: true);
                    Float(o, FxShape.Plus, FxRamp.Heal, 5, 0, 6, t, A, 0.9f, 16, 26, seed, 0, 4);
                    Float(o, FxShape.Dot, Holy, 1, 3, 10, t, A, 0.9f, 22, 30, seed + 7, 0, 2);
                    if (In(t, 0, 0.85f)) FxLayers.Light(o, Holy, 48, 0.75f * (1 - U(t, 0.45f, 0.85f)), 0, 8);
                    return 0.9f;
                }
                case "resurrection":
                {
                    // 부활: the ultimate. A tall pillar at the priest, gold rings climbing it, glints falling like feathers; the
                    // fallen each get their own pillar (PrayerHit).
                    Gather(o, FxRamp.Gold, t, A + 0.06f, 26, 9, seed, cy: 8);
                    if (In(t, 0.02f, 1.1f)) Put(o, FxShape.Rune, FxRamp.Gold, 32, (int)(t * 12) % 16, 0, 0, 0.9f * U(t, 0.02f, 0.14f) * (1 - U(t, 0.8f, 1.1f)), 0, true);
                    if (In(t, A, 1.05f))
                    {
                        float fade = 1 - U(t, 0.7f, 1.05f);
                        Pillar(o, Holy, t, 0, -2, 3, t < 0.3f ? 10 : 6, fade);
                        Put(o, FxShape.Glow, Holy, 48, 0, 0, 0, 0.6f * fade, 0, true);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float from = A + 0.1f + k * 0.16f, u = (t - from) / 0.5f;
                        if (u < 0 || u >= 1) continue;
                        Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(20 - 8 * u), 1, 0, 6 + 50 * Out(u), 1 - u * u);
                    }
                    FxLayers.Shock(o, Holy, t, A + 0.06f, 22, 0, 0, 0.3f, true);
                    Ring(o, FxRamp.Gold, t, A + 0.06f, 40, 2, 0.3f, 0.42f, ground: true);
                    for (int i = 0; i < 5; i++)
                    {
                        float from = 0.3f + i * 0.1f, u = (t - from) / 0.6f;
                        if (u < 0 || u >= 1) continue;
                        float sway = Sin(u * 300 + i * 70) * 5;
                        Put(o, FxShape.Glint, i % 2 == 0 ? Holy : FxRamp.Gold, 7, u < 0.5f ? 1 : 0, (i - 2) * 9 + sway, 46 - 38 * u, 1 - u * u);
                    }
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 3, 10, t, 0.3f, 1.2f, 22, 30, seed, 0, 2);
                    if (In(t, 0, 1.1f)) FxLayers.Light(o, Holy, 56, 1 - U(t, 0.7f, 1.1f), 0, 12);
                    return 1.2f;
                }
                case "heavens_grace":
                {
                    // 천상의 은총: the ultimate. The staff is lifted, a beam goes up from it into the sky and the sky
                    // answers with a wide flash; the light then comes down on the field with every beat (PrayerHit).
                    Gather(o, Holy, t, A + 0.08f, 26, 9, seed, cy: 12);
                    if (In(t, A, 0.8f))
                    {
                        float fade = 1 - U(t, 0.5f, 0.8f);
                        Pillar(o, Holy, t, 0, 8, 3, t < 0.34f ? 8 : 4, fade);
                        Put(o, FxShape.Glow, FxRamp.Gold, 40, 0, 0, 0, 0.55f * fade, 0, true);
                    }
                    if (In(t, A, 0.4f)) Put(o, FxShape.Glint, Holy, 9, t < 0.26f ? 2 : 1, 0, 18);
                    FxLayers.Shock(o, Holy, t, A + 0.08f, 26, 0, 0, 0.3f, true);
                    Ring(o, FxRamp.Gold, t, A + 0.08f, 44, 2, 0.3f, 0.4f, ground: true);
                    Ring(o, Holy, t, A + 0.2f, 30, 1, 0.3f, 0.4f, 0, 60);
                    Fly(o, FxShape.Glint, FxRamp.Gold, 7, 1, 8, t, 0.3f, 0.45f, 10, 36, seed, rise: 14, cy: 20);
                    Float(o, FxShape.Dot, Holy, 1, 3, 10, t, 0.3f, 0.9f, 26, 26, seed + 3, 0, 4);
                    if (In(t, 0, 0.85f)) FxLayers.Light(o, Holy, 60, 1 - U(t, 0.5f, 0.85f), 0, 14);
                    return 0.9f;
                }
            }
            return 0;
        }

        static void PrayerShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            // 빛의 화살: a short bright dart, a white core in a gold sheath, sparks of light falling off behind.
            Put(o, FxShape.Streak, FxRamp.Gold, 22, 1, -dx * 14, -dy * 14, 0.7f, face);
            Put(o, FxShape.Streak, Holy, 14, 2, -dx * 7, -dy * 7, 1, face);
            Put(o, FxShape.Glint, Holy, 7, (int)(t * 16) % 3, 0, 0);
            for (int k = 1; k <= 3; k++)
            {
                float back = 6 + k * 7, aside = (float)Math.Sin(k * 1.9 - t * 40) * 2.5f;
                Put(o, FxShape.Dot, k == 2 ? FxRamp.Gold : Holy, 1, 3, -dx * back - dy * aside, -dy * back + dx * aside, 1 - k / 4f);
            }
            FxLayers.Light(o, Holy, 18, 0.6f);
        }

        static float PrayerHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "holy_bolt":
                {
                    // A small star of light where it lands (and the light orb's burst, a little wider).
                    float reach = Math.Max(10, R);
                    if (In(t, 0, 0.16f)) Put(o, FxShape.Glint, Holy, 9, t < 0.08f ? 2 : 1, 0, 0);
                    Ring(o, Holy, t, 0, reach, 2, 0.3f, 0.22f);
                    FxLayers.Shock(o, FxRamp.Gold, t, 0, reach, 0, 0, 0.22f);
                    FxLayers.Embers(o, Holy, 6, t, 0, reach + 4, seed, life: 0.3f);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, Holy, 24, 0.8f * (1 - U(t, 0.1f, 0.3f)));
                    return 0.34f;
                }
                case "heal":
                    Mend(o, t, seed, 0.7f, 3, false);
                    return 0.7f;
                case "great_heal":
                {
                    Mend(o, t, seed, 0.85f, 5, false);
                    if (In(t, 0, 0.5f)) Pillar(o, Holy, t, 0, -2, 1, 4, 0.6f * (1 - U(t, 0.25f, 0.5f)));
                    return 0.85f;
                }
                case "blessing":
                {
                    // The lone blessing: one bright word over the one it is given to.
                    if (In(t, 0, 0.4f)) Put(o, FxShape.Glint, FxRamp.Gold, 9, t < 0.12f ? 2 : t < 0.26f ? 1 : 0, 0, 22 + 6 * U(t, 0, 0.4f));
                    Ring(o, FxRamp.Gold, t, 0, 12, 1, 0.1f, 0.3f, ground: true);
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 3, 5, t, 0, 0.5f, 10, 20, seed, 0, 2);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, FxRamp.Gold, 24, 0.6f * (1 - U(t, 0.2f, 0.4f)), 0, 8);
                    return 0.5f;
                }
                case "holy_shield":
                {
                    // The shell: a wide broken ring closing round the body into a whole one that holds a moment,
                    // with a glint where it locks (when the shield is spent the same flash is its light going out).
                    if (In(t, 0, 0.2f))
                    {
                        float u = Out(U(t, 0, 0.2f));
                        Put(o, FxShape.Broken, Holy, SkillFxArt.Even(40 - 16 * u), SkillFxArt.BrokenFrame(2, 4, (int)(u * 4)), 0, Body);
                    }
                    if (In(t, 0.16f, 0.6f))
                    {
                        float fade = 1 - U(t, 0.4f, 0.6f);
                        Put(o, FxShape.Edge, Holy, 24, 2, 0, Body, fade);
                        Put(o, FxShape.Edge, FxRamp.Gold, 28, 1, 0, Body, 0.6f * fade);
                    }
                    if (In(t, 0.16f, 0.32f)) Put(o, FxShape.Glint, Holy, 9, t < 0.24f ? 2 : 0, 8, Body + 8);
                    FxLayers.Embers(o, FxRamp.Gold, 5, t, 0.18f, 16, seed, 0, Body, life: 0.3f);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Holy, 28, 0.6f * (1 - U(t, 0.3f, 0.5f)), 0, Body);
                    return 0.6f;
                }
                case "guardian_angel":
                {
                    // Two wings of light open behind the one it guards, a halo over the head, glints coming down like feathers.
                    float open = Out(U(t, 0, 0.24f)), fade = 1 - U(t, 0.5f, 0.8f);
                    if (In(t, 0, 0.8f))
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Put(o, FxShape.Crescent, Holy, 10, 130, side * (4 + 5 * open), 12 + 2 * open, fade, side > 0 ? 30 : 150);
                            Put(o, FxShape.Crescent, FxRamp.Gold, 7, 110, side * (5 + 6 * open), 8, 0.8f * fade, side > 0 ? 10 : 170);
                        }
                        Put(o, FxShape.Edge, FxRamp.Gold, 8, 1, 0, 22, fade);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float from = 0.16f + i * 0.1f, u = (t - from) / 0.5f;
                        if (u < 0 || u >= 1) continue;
                        float sway = Sin(u * 300 + i * 80) * 4;
                        Put(o, FxShape.Glint, i % 2 == 0 ? Holy : FxRamp.Gold, 7, u < 0.5f ? 1 : 0, (i - 1.5f) * 8 + sway, 26 - 22 * u, 1 - u * u);
                    }
                    Ring(o, Holy, t, 0, 13, 1, 0.1f, 0.3f, ground: true);
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, Holy, 30, 0.65f * fade, 0, 12);
                    return 0.8f;
                }
                case "resurrection":
                {
                    // The pillar that stands the fallen up: light from above, a hard ring at the feet, plus signs.
                    float fade = 1 - U(t, 0.55f, 0.9f);
                    if (In(t, 0, 0.9f))
                    {
                        Pillar(o, Holy, t, 0, -2, 3, t < 0.2f ? 10 : 6, fade);
                        Put(o, FxShape.Glow, FxRamp.Gold, 36, 0, 0, 0, 0.6f * fade, 0, true);
                    }
                    FxLayers.Shock(o, Holy, t, 0, 18, 0, 0, 0.28f, true);
                    Ring(o, FxRamp.Gold, t, 0, 20, 2, 0.2f, 0.36f, ground: true);
                    if (In(t, 0.06f, 0.3f)) Put(o, FxShape.Glint, Holy, 9, t < 0.18f ? 2 : 1, 0, 14);
                    Float(o, FxShape.Plus, FxRamp.Heal, 5, 0, 4, t, 0.1f, 0.9f, 11, 26, seed, 0, 4);
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 3, 7, t, 0, 0.9f, 13, 30, seed + 5, 0, 2);
                    if (In(t, 0, 0.9f)) FxLayers.Light(o, Holy, 44, fade, 0, 10);
                    return 0.9f;
                }
                case "holy_spring":
                {
                    // One beat of the spring: a slow ring out to its edge and a few motes let go.
                    float reach = R > 0 ? R : 40;
                    Ring(o, Holy, t, 0, reach * 0.9f, 1, 0.3f, 0.5f, ground: true);
                    if (In(t, 0, 0.5f)) Put(o, FxShape.Glow, Holy, SkillFxArt.Step4(reach * 1.4f), 0, 0, 0, 0.4f * (1 - U(t, 0.15f, 0.5f)), 0, true);
                    Float(o, FxShape.Plus, FxRamp.Heal, 3, 0, 3, t, 0, 0.6f, reach * 0.6f, 16, seed, 0, 2);
                    Float(o, FxShape.Dot, Holy, 1, 3, 6, t, 0, 0.6f, reach * 0.7f, 20, seed + 3, 0, 2);
                    if (In(t, 0, 0.5f)) FxLayers.Light(o, Holy, reach, 0.4f * (1 - U(t, 0.2f, 0.5f)));
                    return 0.6f;
                }
                case "holy_nova":
                {
                    // The ring of light: the second ring that follows the nova out.
                    float reach = R > 0 ? R : 42;
                    FxLayers.Shock(o, FxRamp.Gold, t, 0, reach, 0, 0, 0.3f, true);
                    Ring(o, Holy, t, 0, reach, 2, 0.12f, 0.34f);
                    Fly(o, FxShape.Glint, Holy, 7, 1, 6, t, 0, 0.3f, reach * 0.5f, reach, seed);
                    FxLayers.Embers(o, FxRamp.Gold, 8, t, 0, reach, seed, life: 0.4f);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, Holy, reach * 1.4f, 0.8f * (1 - U(t, 0.15f, 0.4f)));
                    return 0.45f;
                }
                case "heavens_grace":
                {
                    // A beat of heaven's grace: pillars of light come down all over the field, the floor flashes
                    // out to its true edge, and gold falls slowly after.
                    float reach = R > 0 ? R : 96;
                    float fade = 1 - U(t, 0.4f, 0.8f);
                    if (In(t, 0, 0.8f))
                    {
                        Put(o, FxShape.Glow, Holy, SkillFxArt.Step4(reach * 1.6f), 0, 0, 0, 0.5f * fade, 0, true);
                        Put(o, FxShape.Dashes, FxRamp.Gold, SkillFxArt.Step4(2 * reach), (int)(t * 8) & 1, 0, 0, 0.7f * fade, 0, true);
                    }
                    FxLayers.Shock(o, Holy, t, 0, reach * 0.6f, 0, 0, 0.34f, true);
                    Ring(o, FxRamp.Gold, t, 0, reach, 2, 0.4f, 0.4f, ground: true);
                    for (int i = 0; i < 7; i++)
                    {
                        float from = i == 0 ? 0 : 0.03f + 0.3f * Rnd(seed, i, 71), u = (t - from) / 0.34f;
                        if (u < 0 || u >= 1) continue;
                        float far = i == 0 ? 0 : reach * (0.3f + 0.55f * Rnd(seed, i, 72)), angle = i * 360f / 6 + 40 * Rnd(seed, i, 73);
                        float x = Cos(angle) * far, y = Sin(angle) * far * 0.8f;
                        int thick = i == 0 ? 10 : 6 + 2 * (i & 1);
                        Pillar(o, i % 3 == 1 ? FxRamp.Gold : Holy, t, x, y - 2, 3, u < 0.4f ? thick : thick - 2, 1 - u * u);
                        Put(o, FxShape.Edge, Holy, SkillFxArt.Even(6 + 14 * Out(u)), 1, x, y, 1 - u, 0, true);
                    }
                    Fly(o, FxShape.Glint, FxRamp.Gold, 7, 1, 8, t, 0.1f, 0.5f, reach * 0.2f, reach * 0.9f, seed + 2);
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 3, 12, t, 0.2f, 0.9f, reach * 0.8f, 18, seed + 6, 0, 4);
                    if (In(t, 0, 0.8f)) FxLayers.Light(o, Holy, Math.Min(reach * 1.6f, 160), fade);
                    return 0.9f;
                }
            }
            return 0;
        }

        static void PrayerLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            // 신앙의 오라: a gold circle turning slowly under the priest, breathing, a halo over the head and a mote
            // or two going up; quiet enough to live with for minutes.
            float beat = 0.5f + 0.5f * (float)Math.Sin(t * 2.4f);
            Put(o, FxShape.Broken, FxRamp.Gold, SkillFxArt.Even(26 + 2 * beat), SkillFxArt.BrokenFrame(1, 4, (int)(t * 3)), 0, 0, 0.5f + 0.25f * beat, 0, true);
            Put(o, FxShape.Edge, FxRamp.Gold, 8, 1, 0, 21, 0.55f + 0.25f * beat);
            for (int i = 0; i < 3; i++)
            {
                float u = Frac(t * 0.6f + i / 3f);
                Put(o, FxShape.Dot, i == 0 ? Holy : FxRamp.Gold, 1, 3, Cos(i * 120 + t * 40) * 11, 2 + 20 * u, 0.8f * (1 - u));
            }
        }

        // 빛의 사슬 binding one enemy to the next (the host's Chained events): not lightning's zigzag but a straight
        // golden tether that snaps taut, a ring of light where it holds, and links that fade as it lets go.
        static float LightChainLink(in FxContext c, float t, List<FxStamp> o)
        {
            const float life = 0.55f;
            float hx = (float)Math.Cos(c.Dir) * c.Length / 2, hy = (float)Math.Sin(c.Dir) * c.Length / 2, face = c.Dir * Deg;
            float reach = Out(U(t, 0, 0.1f)), fade = 1 - U(t, 0.35f, life);
            if (In(t, 0, life))
            {
                float length = c.Length * reach;
                // The tether grows from the near end to the far one.
                float mx = -hx + (float)Math.Cos(c.Dir) * length / 2, my = -hy + (float)Math.Sin(c.Dir) * length / 2;
                Put(o, FxShape.Tether, Holy, SkillFxArt.Step4(Math.Max(4, length)), (int)(t * 24) & 3, mx, my + 6, fade, face);
                int links = Math.Max(1, (int)(length / 10));
                for (int k = 1; k < links; k++)
                {
                    float f = (float)k / links * reach;
                    Put(o, FxShape.Edge, FxRamp.Gold, 5, 1, -hx + 2 * hx * f, -hy + 2 * hy * f + 6, fade * 0.9f, face);
                }
                FxLayers.Light(o, FxRamp.Gold, 18, 0.5f * fade, hx, hy + 6, 3);
            }
            if (In(t, 0.08f, life)) Ring(o, FxRamp.Gold, t, 0.08f, 9, 1, 0.2f, life - 0.08f, hx, hy + 6);
            if (In(t, 0.08f, 0.2f)) Put(o, FxShape.Glint, Holy, 9, t < 0.14f ? 2 : 1, hx, hy + 6);
            FxLayers.Embers(o, FxRamp.Gold, 4, t, 0.08f, 10, c.Seed, hx, hy + 6, life: 0.3f);
            return life;
        }
    }
}
