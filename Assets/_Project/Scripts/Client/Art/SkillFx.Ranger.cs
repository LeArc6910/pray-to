using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The ranger's seven of the class rework (Docs/ClassW1/ranger.md): the mark, the trap, the piercing arrow, the
    // hawk, the sniper's stance and the two ultimates. Same rules as the rest of SkillFx: a short gathering, the blow,
    // what is left; nothing keeps state. The mark, the trap, the hawk and the storm also strike somewhere else than
    // where they are cast (SimEventType.Burst): that is their Hit.
    static partial class SkillFx
    {
        static readonly HashSet<string> Hunts = new HashSet<string>
        {
            "hunters_mark", "trap", "piercing_arrow", "hunting_hawk", "sniper_stance", "arrow_storm", "sky_piercer",
        };

        static bool IsHunt(string skill) => Hunts.Contains(skill);

        static bool HuntLoops(string skill) => skill == "sniper_stance";

        // The ranger's skills (and the rain, a zone since the rework) that are no projectile and still strike away from the caster (the host says where):
        // the preview tool stages that strike after the cast.
        public static bool StrikesElsewhere(string skill) => skill == "hunters_mark" || skill == "trap" || skill == "hunting_hawk" || skill == "arrow_storm" || skill == "arrow_rain" || PrayerStrikesElsewhere(skill) || RageStrikesElsewhere(skill) || OathStrikesElsewhere(skill) || W2StrikesElsewhere(skill);

        static float HuntCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            var m = c.Main;
            const float A = Lead;
            switch (skill)
            {
                case "hunters_mark":
                {
                    // 사냥꾼의 표식: the hunter picks the prey out. A sight closes at the eye, a glint answers, and a
                    // dashed line darts out the way they aim; the mark itself lands on the prey (HuntHit).
                    Gather(o, FxRamp.Gold, t, A, 14, 5, seed, cy: 12);
                    if (In(t, 0, 0.34f))
                    {
                        float u = Out(U(t, 0, 0.2f));
                        Put(o, FxShape.Reticle, FxRamp.Gold, SkillFxArt.Even(26 - 12 * u), 0, 0, 12, 1 - U(t, 0.24f, 0.34f), 45 * u);
                    }
                    if (In(t, A, 0.26f)) Put(o, FxShape.Glint, FxRamp.Danger, 7, t < 0.2f ? 1 : 0, dx * 3, 12 + dy * 2);
                    if (In(t, A, 0.42f))
                    {
                        float u = Out(U(t, A, 0.3f)), length = 12 + 36 * u, fade = 1 - U(t, 0.3f, 0.42f);
                        Put(o, FxShape.Tether, FxRamp.Danger, SkillFxArt.Step4(length), (int)(t * 30) & 3, dx * (10 + length / 2), 10 + dy * (10 + length / 2), 0.9f * fade, face);
                        Put(o, FxShape.Arrow, FxRamp.Danger, 8, 0, dx * (12 + length), 10 + dy * (12 + length), fade, face);
                    }
                    FxLayers.Embers(o, FxRamp.Gold, 4, t, A, 10, seed, dx * 3, 12, 80, face, 0.2f);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, FxRamp.Gold, 22, 0.5f * (1 - U(t, 0.2f, 0.4f)), 0, 10);
                    return 0.45f;
                }
                case "trap":
                {
                    // 덫: set at the feet. Dust is brushed aside, two steel jaws open on the floor and lock with a
                    // glint, and the reach it will bite in shows a moment as a ring of dashes.
                    float open = Out(U(t, 0.04f, 0.2f)), gone = 1 - U(t, 0.5f, 0.7f);
                    Puffs(o, FxRamp.Dust, 3, t, 0, 0.35f, 2, 9, seed, 5, 0.5f, rise: 3);
                    if (In(t, 0, 0.7f))
                    {
                        Put(o, FxShape.Shadow, FxRamp.Smoke, 16, 0, 0, 0, 0.6f * gone, 0, true);
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Crescent, FxRamp.Steel, 8, 150, side * (1 + 2 * open), 0, gone, side > 0 ? 0 : 180, true);
                        // The teeth: short points standing round the jaws once they are open.
                        if (t >= 0.14f)
                            for (int i = 0; i < 6; i++)
                                Put(o, FxShape.Shard, FxRamp.Steel, 4, 0, Cos(i * 60 + 30) * 8, Sin(i * 60 + 30) * 6, gone, i * 60 + 210, true);
                        Put(o, FxShape.Dot, FxRamp.Steel, 2, 3, 0, 0, gone, 0, true);
                    }
                    // The lock: a click of light, and the plate at the middle.
                    if (In(t, 0.2f, 0.34f)) Put(o, FxShape.Glint, FxRamp.Steel, 9, t < 0.28f ? 2 : 0, 0, 1);
                    Ring(o, FxRamp.Steel, t, 0.2f, 9, 1, 0.06f, 0.2f, ground: true);
                    if (R > 0 && In(t, 0.2f, 0.7f))
                        Put(o, FxShape.Dashes, FxRamp.Gold, SkillFxArt.Even(2 * R), (int)(t * 8) & 1, 0, 0, 0.6f * U(t, 0.2f, 0.28f) * gone, 0, true);
                    FxLayers.Embers(o, FxRamp.Gold, 4, t, 0.2f, 9, seed, 0, 1, life: 0.18f);
                    return 0.7f;
                }
                case "piercing_arrow":
                {
                    // 꿰뚫는 화살: drawn to one fine point. Air is pulled to the bow in a tight line, a hard glint, and a
                    // needle of wind goes out ahead with a ring it has already gone through.
                    float hx = dx * 9, hy = Body + dy * 9;
                    Gather(o, m, t, 0.08f, 16, 8, seed, hx, hy);
                    if (In(t, 0.03f, 0.16f)) Put(o, FxShape.Glint, FxRamp.Gold, 9, t < 0.1f ? 2 : 0, hx, hy);
                    if (In(t, 0.06f, 0.3f))
                    {
                        float u = Out(U(t, 0.06f, 0.2f)), fade = 1 - U(t, 0.18f, 0.3f);
                        Put(o, FxShape.Streak, m, 28, 1, hx + dx * (8 + 22 * u), hy + dy * (8 + 22 * u), fade, face);
                        Put(o, FxShape.Edge, m, SkillFxArt.Even(6 + 10 * u), 1, hx + dx * 10, hy + dy * 10, 0.9f * fade);
                        Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(4 + 6 * u), 1, hx + dx * 20, hy + dy * 20, 0.8f * fade);
                    }
                    FxLayers.Embers(o, FxRamp.Gold, 4, t, 0.06f, 12, seed, hx, hy, 60, face + 180, 0.18f);
                    return 0.32f;
                }
                case "hunting_hawk":
                {
                    // 사냥 매: the hawk comes down out of the sky to the hunter's side. Its shadow sweeps in over the
                    // floor, the bird stoops along a curve and pulls up, its cry rings out and feathers drift down.
                    const float X = -20, Y = 4, Land = 0.42f;
                    if (In(t, 0, 0.7f))
                    {
                        float u = U(t, 0, Land);
                        Put(o, FxShape.Shadow, FxRamp.Smoke, SkillFxArt.Even(6 + 8 * u), 0, X - 30 * (1 - u), Y - 2, 0.7f * U(t, 0, 0.08f) * (1 - U(t, 0.5f, 0.7f)), 0, true);
                    }
                    Gather(o, FxRamp.Sand, t, A, 12, 5, seed, X, Y + 14);
                    if (In(t, 0.04f, Land + 0.1f))
                    {
                        // Down steeply, then levelling out: a quarter of a turn from above and behind.
                        float u = U(t, 0.04f, Land), gone = 1 - U(t, Land, Land + 0.1f);
                        float x = X - 34 * (1 - Out(u)), y = Y + 14 + 46 * (1 - u) * (1 - u);
                        float heading = -75 + 75 * Out(u);
                        Put(o, FxShape.Streak, FxRamp.Sand, 16, 2, x - Cos(heading) * 12, y - Sin(heading) * 12, 0.7f * gone, heading);
                        Put(o, FxShape.Wisp, FxRamp.Sand, 7, (int)(t * 12), x, y, gone, heading);
                        // The wings, swept back.
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Streak, FxRamp.Dust, 8, 1, x - Cos(heading + side * 40) * 6, y - Sin(heading + side * 40) * 6, 0.9f * gone, heading + side * 40);
                    }
                    // The cry: two rings widening where it pulls up.
                    for (int i = 0; i < 2; i++)
                    {
                        float from = Land + i * 0.09f;
                        if (!In(t, from, from + 0.26f)) continue;
                        float u = U(t, from, from + 0.26f);
                        Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(8 + 16 * Out(u)), 1, X, Y + 14, 0.9f * (1 - u));
                    }
                    if (In(t, Land, Land + 0.12f)) Put(o, FxShape.Glint, FxRamp.Gold, 9, 2, X, Y + 14);
                    // Feathers falling, rocking as they go.
                    if (In(t, 0.3f, 0.8f))
                        for (int i = 0; i < 3; i++)
                        {
                            float u = U(t, 0.3f + i * 0.05f, 0.8f);
                            if (u <= 0) continue;
                            Put(o, FxShape.Leaf, FxRamp.Sand, 6, ((int)(t * 6) + i) & 1, X - 8 + i * 8 + Sin(u * 400 + i * 90) * 4, Y + 26 - 22 * u, 1 - u * u, Sin(u * 400 + i * 90) * 30);
                        }
                    FxLayers.Embers(o, FxRamp.Gold, 4, t, Land, 11, seed, X, Y + 14, life: 0.2f);
                    if (In(t, 0.1f, 0.7f)) FxLayers.Light(o, FxRamp.Gold, 26, 0.5f * U(t, 0.1f, Land) * (1 - U(t, 0.5f, 0.7f)), X, Y + 10);
                    return 0.8f;
                }
                case "sniper_stance":
                {
                    // 저격 자세: the feet are planted and the aim steadies. Dust is pressed out from under the boots, a
                    // ring settles round them, and two sight lines swing in from either side to lie on one line.
                    Puffs(o, FxRamp.Dust, 4, t, 0, 0.4f, 4, 13, seed, 5, 0.5f, rise: 2);
                    if (In(t, 0, 0.65f))
                    {
                        float u = Out(U(t, 0, 0.24f)), gone = 1 - U(t, 0.45f, 0.65f);
                        Put(o, FxShape.Broken, FxRamp.Steel, SkillFxArt.Even(34 - 12 * u), SkillFxArt.BrokenFrame(1, 4, (int)(u * 4)), 0, 0, 0.9f * gone, 0, true);
                    }
                    if (In(t, 0.04f, 0.65f))
                    {
                        float u = Out(U(t, 0.04f, 0.32f)), gone = 1 - U(t, 0.48f, 0.65f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float angle = face + side * 26 * (1 - u);
                            Put(o, FxShape.Tether, FxRamp.Gold, 36, (int)(t * 16) & 3, Cos(angle) * 28, 11 + Sin(angle) * 28, 0.85f * gone, angle);
                        }
                        Put(o, FxShape.Reticle, FxRamp.Gold, SkillFxArt.Even(20 - 10 * u), 0, dx * 50, 11 + dy * 50, gone, 45 * u);
                    }
                    if (In(t, 0.3f, 0.44f)) Put(o, FxShape.Glint, FxRamp.Gold, 9, t < 0.38f ? 2 : 0, dx * 50, 11 + dy * 50);
                    FxLayers.Embers(o, FxRamp.Gold, 4, t, 0.3f, 9, seed, dx * 50, 11 + dy * 50, life: 0.18f);
                    if (In(t, 0.2f, 0.6f)) FxLayers.Light(o, FxRamp.Gold, 20, 0.45f * (1 - U(t, 0.36f, 0.6f)), dx * 8, 10);
                    return 0.65f;
                }
                case "arrow_storm":
                {
                    // 화살 폭풍 (ultimate): the whole quiver goes up at once. The air is drawn hard to the bow, a great
                    // glint, and volley after volley climbs away in a fan, leaving the wind turning round the archer.
                    float hx = dx * 6, hy = Body + 4;
                    Gather(o, m, t, A, 26, 12, seed, hx, hy);
                    if (In(t, 0.04f, 0.26f)) Put(o, FxShape.Glint, FxRamp.Gold, 13, t < 0.16f ? 2 : 0, hx, hy);
                    Ring(o, m, t, A, 14, 2, 0.08f, 0.24f, hx, hy);
                    FxLayers.Shock(o, FxRamp.Gold, t, A, 16, hx, hy, 0.26f);
                    for (int wave = 0; wave < 3; wave++)
                    {
                        float from = A + wave * 0.12f;
                        if (!In(t, from, from + 0.3f)) continue;
                        float u = U(t, from, from + 0.3f), far = 8 + 58 * Out(u);
                        for (int i = 0; i < 5; i++)
                        {
                            float angle = 90 + (i - 2) * 13 + (wave - 1) * 5 + dx * 8;
                            float x = hx + Cos(angle) * far, y = hy + Sin(angle) * far;
                            Put(o, FxShape.Streak, m, 12, 1, x - Cos(angle) * 9, y - Sin(angle) * 9, 0.6f * (1 - u), angle);
                            Put(o, FxShape.Arrow, m, 9, 0, x, y, 1 - u * u, angle);
                        }
                    }
                    // The wind left turning on the floor.
                    if (In(t, A, 0.75f))
                        Put(o, FxShape.Broken, m, 36, SkillFxArt.BrokenFrame(1, 5, (int)(t * 14)), 0, 0, 0.8f * U(t, A, 0.2f) * (1 - U(t, 0.5f, 0.75f)), 0, true);
                    FxLayers.Embers(o, FxRamp.Gold, 8, t, A, 18, seed, hx, hy, 120, 270, 0.26f);
                    if (In(t, A, A + 0.07f)) FxLayers.Light(o, m, 44, 1, hx, hy, 3);
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, FxRamp.Gold, 36, 0.6f * U(t, 0, A) * (1 - U(t, 0.4f, 0.7f)), 0, Body);
                    return 0.75f;
                }
                case "sky_piercer":
                {
                    // 천공의 일시 (ultimate): one arrow that goes through the sky. Everything is drawn to the arrowhead,
                    // it flares white, and a line of light is left along the whole way it will go, thinning out.
                    float hx = dx * 9, hy = Body + dy * 9;
                    Gather(o, FxRamp.Gold, t, A, 30, 14, seed, hx, hy);
                    if (In(t, 0, 0.3f)) Put(o, FxShape.Glint, FxRamp.Gold, 15, t < A ? 1 : 2, hx, hy, 1 - U(t, 0.2f, 0.3f));
                    if (In(t, A, 0.5f))
                    {
                        float fade = 1 - U(t, 0.2f, 0.5f);
                        int thick = t < 0.18f ? 8 : t < 0.3f ? 6 : 4;
                        for (int i = 0; i < 3; i++)
                            Put(o, FxShape.Beam, FxRamp.Gold, thick, (int)(t * 20) & 3, hx + dx * (16 + i * 32), hy + dy * (16 + i * 32), fade * (1 - i * 0.2f), face);
                    }
                    for (int i = 0; i < 2; i++) Ring(o, i == 0 ? FxRamp.Gold : m, t, A + i * 0.05f, 12 + i * 8, 2, 0.08f, 0.26f, hx, hy);
                    FxLayers.Shock(o, FxRamp.Gold, t, A, 18, hx, hy, 0.28f);
                    Fly(o, FxShape.Streak, m, 10, 1, 8, t, A, 0.26f, 6, 30, seed, cx: hx, cy: hy, aimed: true, cone: 120, toward: face + 180);
                    FxLayers.Embers(o, FxRamp.Gold, 10, t, A, 22, seed, hx, hy, 140, face + 180, 0.3f);
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 2, 6, t, 0.2f, 0.6f, 12, 14, seed, cy: 6);
                    if (In(t, A, A + 0.08f)) FxLayers.Light(o, FxRamp.Gold, 60, 1, hx, hy, 3);
                    if (In(t, 0, 0.55f)) FxLayers.Light(o, FxRamp.Gold, 40, 0.7f * U(t, 0, A) * (1 - U(t, 0.3f, 0.55f)), hx, hy);
                    return 0.6f;
                }
            }
            return 0;
        }

        static void HuntShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            var m = c.Main;
            switch (skill)
            {
                case "piercing_arrow":
                {
                    // Thin and very long: a needle of wind, two motes winding round it, and the rings of air it has
                    // gone through widening behind.
                    Put(o, FxShape.Streak, m, 44, 1, -dx * 34, -dy * 34, 0.6f, face);
                    Put(o, FxShape.Streak, m, 24, 2, -dx * 16, -dy * 16, 0.9f, face);
                    for (int k = 0; k < 2; k++)
                    {
                        float phase = Frac(t * 4 + k * 0.5f), back = 8 + phase * 24;
                        Put(o, FxShape.Edge, k == 0 ? m : FxRamp.Gold, SkillFxArt.Even(4 + 8 * phase), 1, -dx * back, -dy * back, 0.9f * (1 - phase));
                    }
                    for (int k = 1; k <= 4; k++)
                    {
                        float back = 6 + k * 6, aside = (float)Math.Sin(k * 1.6 - t * 46) * 3;
                        Put(o, FxShape.Dot, FxRamp.Gold, 1, k < 3 ? 3 : 2, -dx * back - dy * aside, -dy * back + dx * aside, 1 - k / 5f);
                    }
                    Put(o, FxShape.Spear, FxRamp.Steel, 20, 0, -dx * 4, -dy * 4, 1, face);
                    break;
                }
                case "sky_piercer":
                {
                    // A lance of light: a beam behind it as far as it reaches, a spear of gold at its head in a flare,
                    // great rings of air thrown off as it goes, and sparks shed to either side.
                    for (int i = 0; i < 2; i++)
                        Put(o, FxShape.Beam, FxRamp.Gold, i == 0 ? 6 : 4, (int)(t * 20) & 3, -dx * (22 + i * 32), -dy * (22 + i * 32), 0.9f - i * 0.35f, face);
                    Put(o, FxShape.Streak, m, 48, 3, -dx * 30, -dy * 30, 0.8f, face);
                    for (int k = 0; k < 3; k++)
                    {
                        float phase = Frac(t * 5 + k / 3f), back = 6 + phase * 40;
                        Put(o, FxShape.Edge, k == 1 ? m : FxRamp.Gold, SkillFxArt.Even(8 + 18 * phase), phase < 0.4f ? 2 : 1, -dx * back, -dy * back, 1 - phase);
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        float phase = Frac(t * 6 + k / 4f), side = (k & 1) == 0 ? 1 : -1;
                        Put(o, FxShape.Ember, FxRamp.Gold, 4, phase < 0.5f ? 0 : 1, -dx * (8 + phase * 26) - dy * side * (2 + 7 * phase), -dy * (8 + phase * 26) + dx * side * (2 + 7 * phase), 1 - phase, face + 180 - side * 20);
                    }
                    Put(o, FxShape.Spear, FxRamp.Gold, 28, 0, -dx * 6, -dy * 6, 1, face);
                    Put(o, FxShape.Glint, FxRamp.Gold, 11, (int)(t * 20) % 2 == 0 ? 2 : 1, dx * 6, dy * 6);
                    FxLayers.Light(o, FxRamp.Gold, 30, 0.8f, 0, -4, 2);
                    break;
                }
            }
        }

        static float HuntHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg;
            int seed = c.Seed;
            var m = c.Main;
            switch (skill)
            {
                case "hunters_mark":
                {
                    // The mark takes: a wide sight turns and closes on the prey, locks in a red flash, four ticks
                    // shut on it and the five layers light up over it one after another.
                    const float Lock = 0.18f;
                    if (In(t, 0, 0.42f))
                    {
                        float u = Out(U(t, 0, Lock));
                        Put(o, FxShape.Reticle, FxRamp.Gold, SkillFxArt.Even(44 - 26 * u), 0, 0, 0, t < 0.3f ? 1 : 1 - U(t, 0.3f, 0.42f), 90 * u);
                    }
                    if (In(t, 0, Lock))
                    {
                        float far = 26 - 16 * Out(U(t, 0, Lock));
                        for (int i = 0; i < 4; i++) Put(o, FxShape.Streak, FxRamp.Danger, 7, 1, Cos(i * 90 + 45) * far, Sin(i * 90 + 45) * far, 0.5f + 0.5f * U(t, 0, Lock), i * 90 + 225);
                    }
                    if (In(t, Lock, Lock + 0.14f)) Put(o, FxShape.Glint, FxRamp.Danger, 11, t < Lock + 0.08f ? 2 : 0, 0, 0);
                    Ring(o, FxRamp.Danger, t, Lock, 11, 2, 0.06f, 0.22f);
                    FxLayers.Embers(o, FxRamp.Danger, 6, t, Lock, 13, seed, life: 0.2f);
                    for (int i = 0; i < 5; i++)
                    {
                        float from = Lock + 0.03f * i;
                        if (!In(t, from, 0.55f)) continue;
                        Put(o, FxShape.Dot, FxRamp.Danger, 2, t < from + 0.06f ? 3 : 2, (i - 2) * 4, 15 + 3 * Out(U(t, from, from + 0.1f)) - Math.Abs(i - 2), 1 - U(t, 0.42f, 0.55f));
                    }
                    if (In(t, Lock, Lock + 0.07f)) FxLayers.Light(o, FxRamp.Danger, 24, 0.9f, 0, 0, 3);
                    return 0.55f;
                }
                case "trap":
                {
                    // The trap springs: the jaws slam shut from its true reach, a hard white click, teeth and chips
                    // of stone thrown up, and for a while a broken ring grips what was caught.
                    R = Math.Max(10, R);
                    float shut = Out(U(t, 0, 0.07f));
                    if (In(t, 0, 0.5f))
                    {
                        float gone = 1 - U(t, 0.3f, 0.5f);
                        for (int side = -1; side <= 1; side += 2)
                            Put(o, FxShape.Crescent, FxRamp.Steel, SkillFxArt.Step4(Math.Max(8, R * (1 - 0.45f * shut))), 150, side * 2 * (1 - shut), 3 + 5 * shut, gone, side > 0 ? 40 * shut : 180 - 40 * shut);
                    }
                    if (In(t, 0, 0.2f))
                    {
                        float far = R - (R - 5) * shut;
                        for (int i = 0; i < 6; i++) Put(o, FxShape.Shard, FxRamp.Steel, 6, 0, Cos(i * 60 + 30) * far, 4 + Sin(i * 60 + 30) * far * 0.7f, 1 - U(t, 0.12f, 0.2f), i * 60 + 210);
                    }
                    if (In(t, 0.05f, 0.18f)) Put(o, FxShape.Glint, FxRamp.Steel, 13, t < 0.12f ? 2 : 0, 0, 6);
                    Ring(o, FxRamp.Steel, t, 0.05f, R, 2, 0.08f, 0.26f, ground: true);
                    FxLayers.Shock(o, FxRamp.Steel, t, 0.05f, R / 1.3f, 0, 0, 0.26f, true);
                    FxLayers.Rubble(o, FxRamp.Dust, 4, t, 0.05f, R * 0.8f, seed, 0, 2);
                    FxLayers.Embers(o, FxRamp.Gold, 7, t, 0.05f, R, seed, 0, 5, life: 0.24f);
                    Puffs(o, FxRamp.Dust, 3, t, 0.05f, 0.5f, 2, R * 0.7f, seed, 6, 0.5f, rise: 4);
                    // The grip: a toothed ring round what is held, tightening and letting go.
                    if (In(t, 0.1f, 0.8f))
                        Put(o, FxShape.Broken, FxRamp.Steel, SkillFxArt.Even(20 - 4 * U(t, 0.1f, 0.3f)), SkillFxArt.BrokenFrame(2, 8, (int)(t * 6)), 0, 5, 0.85f * (1 - U(t, 0.55f, 0.8f)));
                    if (In(t, 0.05f, 0.12f)) FxLayers.Light(o, FxRamp.Steel, 30, 0.9f, 0, 4, 3);
                    return 0.8f;
                }
                case "piercing_arrow":
                {
                    // It does not stop: a small star, and the wind going on through and out the far side.
                    if (In(t, 0, 0.07f)) Put(o, FxShape.Glint, m, 7, 1, 0, 0);
                    Ring(o, m, t, 0, 7, 1, 0.05f, 0.16f);
                    Fly(o, FxShape.Streak, m, 8, 1, 4, t, 0, 0.2f, 2, 18, seed, aimed: true, cone: 36, toward: face);
                    FxLayers.Embers(o, FxRamp.Gold, 5, t, 0, 14, seed, 0, 0, 70, face, 0.2f);
                    return 0.3f;
                }
                case "hunting_hawk":
                {
                    // The hawk strikes: it comes down the slant in a blur, three talons rake across, a hard glint,
                    // and a feather or two is knocked loose.
                    if (In(t, 0, 0.12f))
                    {
                        float u = U(t, 0, 0.09f), far = 30 * (1 - Out(u));
                        Put(o, FxShape.Streak, FxRamp.Sand, 20, 3, -far * 0.6f - 6, far + 8, 1 - U(t, 0.07f, 0.12f), -59);
                        Put(o, FxShape.Wisp, FxRamp.Sand, 7, (int)(t * 12), -far * 0.6f, far, 1 - U(t, 0.08f, 0.12f), -59);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float from = 0.07f + i * 0.02f;
                        if (!In(t, from, from + 0.24f)) continue;
                        float fade = 1 - U(t, from + 0.1f, from + 0.24f), length = 14 * Out(U(t, from, from + 0.07f));
                        Put(o, FxShape.Streak, FxRamp.Gold, SkillFxArt.Step4(Math.Max(4, length)), fade > 0.6f ? 2 : 1, -5 + i * 5 + length * 0.2f, 5 - length * 0.4f, fade, -62);
                    }
                    if (In(t, 0.08f, 0.18f)) Put(o, FxShape.Glint, FxRamp.Gold, 9, t < 0.14f ? 2 : 0, 0, 2);
                    Ring(o, FxRamp.Sand, t, 0.08f, 8, 1, 0.05f, 0.18f);
                    FxLayers.Embers(o, FxRamp.Gold, 5, t, 0.08f, 11, seed, 0, 2, 140, -60, 0.2f);
                    if (In(t, 0.1f, 0.42f))
                        for (int i = 0; i < 2; i++)
                        {
                            float u = U(t, 0.1f, 0.42f);
                            Put(o, FxShape.Leaf, FxRamp.Sand, 5, ((int)(t * 8) + i) & 1, (i == 0 ? -9 : 8) * Out(u), 6 + 8 * (float)Math.Sin(u * Math.PI) - 4 * u, 1 - u * u, (i == 0 ? 40 : -40) + u * 120);
                        }
                    return 0.42f;
                }
                case "arrow_storm":
                {
                    // One beat of the storm (the host strikes twice a second for as long as it lasts): arrows come
                    // slanting down all over its true reach, each standing in the floor a moment in a puff of dust,
                    // and the wind runs round the edge. A beat outlasts the gap to the next, so the rain never stops.
                    R = Math.Max(16, R);
                    const int Arrows = 18;
                    const float Fall = 0.14f, Stay = 0.2f, Slant = -68;
                    for (int i = 0; i < Arrows; i++)
                    {
                        float from = 0.5f * (i + Rnd(seed, i, 41)) / Arrows;
                        if (!In(t, from, from + Fall + Stay)) continue;
                        float angle = Rnd(seed, i, 42) * 360, far = (float)Math.Sqrt(Rnd(seed, i, 43)) * (R - 6);
                        float x = Cos(angle) * far, y = Sin(angle) * far * 0.9f;
                        if (t < from + Fall)
                        {
                            float left = 1 - (t - from) / Fall, high = 54 * left;
                            Put(o, FxShape.Streak, m, 12, 1, x - Cos(Slant) * (high + 9), y - Sin(Slant) * (high + 9), 0.6f, Slant);
                            Put(o, FxShape.Arrow, m, 11, 0, x - Cos(Slant) * high, y - Sin(Slant) * high, 1, Slant);
                        }
                        else
                        {
                            float u = (t - from - Fall) / Stay;
                            Put(o, FxShape.Arrow, m, 11, 0, x + 1, y + 4, 1 - u * u, Slant);
                            if (u < 0.5f) Put(o, FxShape.Smoke, FxRamp.Dust, 5, Math.Min(3, (int)(u * 8)), x, y + 1, 0.6f * (1 - u * 2));
                            if (u < 0.3f && (i & 3) == 0) Put(o, FxShape.Glint, FxRamp.Gold, 5, 1, x, y + 2);
                        }
                    }
                    // The edge of its reach: the wind running round, in short strokes that step on each beat.
                    if (In(t, 0, 0.7f))
                    {
                        float alpha = 0.55f * U(t, 0, 0.1f) * (1 - U(t, 0.45f, 0.7f));
                        for (int i = 0; i < 14; i++)
                        {
                            float angle = (i + (seed & 1) * 0.5f) * 360f / 14 + t * 40;
                            Put(o, FxShape.Streak, m, 12, 1, Cos(angle) * R, Sin(angle) * R, alpha, angle + 90, true);
                        }
                    }
                    FxLayers.Light(o, m, Math.Min(R, 80), 0.35f * (1 - U(t, 0.45f, 0.7f)));
                    return 0.84f;
                }
                case "sky_piercer":
                {
                    // Where it ends: the light goes on up into the sky. A flare, a pillar that thins away, rings
                    // going out and sparks carried on the way it flew.
                    if (In(t, 0, 0.14f)) Put(o, FxShape.Glint, FxRamp.Gold, 15, t < 0.08f ? 2 : 0, 0, 0);
                    if (In(t, 0, 0.4f))
                    {
                        float fade = 1 - U(t, 0.14f, 0.4f);
                        for (int i = 0; i < 2; i++) Put(o, FxShape.Beam, FxRamp.Gold, t < 0.1f ? 8 : t < 0.22f ? 6 : 4, (int)(t * 20) & 3, 0, 16 + i * 32, fade * (1 - i * 0.3f), 90);
                    }
                    Ring(o, FxRamp.Gold, t, 0, 16, 2, 0.08f, 0.28f);
                    Ring(o, m, t, 0.04f, 24, 1, 0.1f, 0.3f, ground: true);
                    FxLayers.Shock(o, FxRamp.Gold, t, 0, 16, life: 0.26f);
                    Fly(o, FxShape.Streak, m, 10, 1, 6, t, 0, 0.24f, 3, 26, seed, aimed: true, cone: 50, toward: face);
                    FxLayers.Embers(o, FxRamp.Gold, 10, t, 0, 22, seed, 0, 0, 120, face, 0.28f);
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 2, 5, t, 0.1f, 0.5f, 8, 22, seed);
                    if (In(t, 0, 0.08f)) FxLayers.Light(o, FxRamp.Gold, 48, 1, 0, 0, 3);
                    return 0.5f;
                }
            }
            return 0;
        }

        static void HuntLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg;
            switch (skill)
            {
                case "sniper_stance":
                {
                    // Held: a ring round the planted feet, a short sight line the way they face that breathes slowly,
                    // a small sight at its end, and now and then a glint at the arrowhead.
                    Put(o, FxShape.Broken, FxRamp.Steel, 22, SkillFxArt.BrokenFrame(1, 4, (int)(t * 2)), 0, 0, 0.45f, 0, true);
                    float breath = 0.36f + 0.12f * (float)Math.Sin(t * 2 * Math.PI / 1.6f);
                    Put(o, FxShape.Tether, FxRamp.Gold, 24, (int)(t * 6) & 3, dx * 22, 11 + dy * 22, breath, face);
                    Put(o, FxShape.Reticle, FxRamp.Gold, 10, 0, dx * 38, 11 + dy * 38, breath + 0.1f, 45 * ((int)(t * 1.25f) & 1));
                    float p = Frac(t / 1.6f);
                    if (p < 0.1f) Put(o, FxShape.Glint, FxRamp.Gold, 5, 1, dx * 10, 11 + dy * 8);
                    break;
                }
            }
        }
    }
}
