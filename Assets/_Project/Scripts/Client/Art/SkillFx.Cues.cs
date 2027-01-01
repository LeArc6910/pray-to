using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What no class's own file (SkillFx.New.<Class>.cs) draws: the dodge roll's three looks, the cue a passive gives as it
    // works (WorldView.ShowPassiveCue), and the small mark where some of them touch. Everything else a skill shows is in
    // its class's file (Docs/PlayerMotion.md).
    static partial class SkillFx
    {
        static float Cast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            // The weapon arts' (SkillFx.Arts.cs) and the marks' (SkillFx.Marks.cs).
            if (IsArt(skill)) return ArtCast(skill, c, t, o);
            if (IsTrait(skill)) return TraitCast(skill, c, t, o);
            if (skill != null && IsMark(skill)) return Mark(skill, c, t, o);
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            var m = c.Main;
            switch (skill)
            {
                // ---------------- the roll ----------------
                case Roll:
                {
                    float fx = (float)Math.Cos(c.Dir), fy = (float)Math.Sin(c.Dir), L = c.Length;
                    // Dust where they threw themselves down, a puff each time the body comes round onto the floor, and
                    // grit kicked ahead where they come up.
                    Puffs(o, FxRamp.Dust, 4, t, 0, 0.35f, 2, 8, seed, 5, 0.55f, 0, 0, 4);
                    for (int i = 0; i < 3; i++)
                    {
                        float share = (i + 1) / 3.5f, from = RollTime * share;
                        Puffs(o, FxRamp.Dust, 2, t, from, from + 0.3f, 1, 5, seed + i + 1, 5, 0.45f, fx * L * share, fy * L * share, 3);
                    }
                    Fly(o, FxShape.Dot, FxRamp.Dust, 2, 2, 5, t, RollTime - 0.03f, 0.26f, 2, 10, seed, rise: 3, cx: fx * L, cy: fy * L, cone: 140, toward: face);
                    // A faint wave over the floor where they come up.
                    FxLayers.Shock(o, FxRamp.Dust, t, RollTime - 0.03f, 6, fx * L, fy * L, 0.18f, true);
                    return 0.58f;
                }
                case RollTuck:
                {
                    // Over the shoulder with the boots off the ground between: the floor is marked where they pushed off and
                    // where they come down, and nowhere along the way. Gone as they stand.
                    float fx = (float)Math.Cos(c.Dir), fy = (float)Math.Sin(c.Dir), L = c.Length;
                    for (int end = 0; end < 2; end++)
                    {
                        float from = end == 0 ? 0 : RollTime - 0.06f, last = end == 0 ? 0.2f : 0.22f, x = fx * L * end, y = fy * L * end;
                        if (!In(t, from, from + last)) continue;
                        float u = U(t, from, from + last);
                        for (int foot = -1; foot <= 1; foot += 2)
                            Put(o, FxShape.Streak, FxRamp.Dust, 5, 1, x - fy * 2.5f * foot, 1 + y + fx * 2.5f * foot, 0.7f * (1 - u), face, true);
                        Puffs(o, FxRamp.Dust, 2, t, from, from + last, 1, 4, seed + end, 4, 0.45f, x, y, 2);
                    }
                    return RollTime + 0.18f;
                }
                case RollSlide:
                {
                    float fx = (float)Math.Cos(c.Dir), fy = (float)Math.Sin(c.Dir), L = c.Length;
                    Puffs(o, FxRamp.Dust, 3, t, 0, 0.3f, 2, 7, seed, 5, 0.5f, 0, 0, 3);
                    // The floor scuffed along the way, each mark laid as the feet pass and thinning after.
                    for (int i = 0; i < 6; i++)
                    {
                        float share = (i + 0.5f) / 6, from = RollTime * share, aside = (i % 2 == 0 ? 3 : -3) + (Rnd(seed, i, 13) - 0.5f) * 2;
                        if (!In(t, from, from + 0.24f)) continue;
                        Put(o, FxShape.Streak, FxRamp.Dust, 8 + 2 * (i % 2), 1, fx * L * share - fy * aside, 1 + fy * L * share + fx * aside, 0.7f * (1 - U(t, from, from + 0.24f)), face);
                    }
                    // Grit sprayed ahead off the leading foot where the slide stops.
                    Fly(o, FxShape.Dot, FxRamp.Dust, 2, 2, 6, t, RollTime - 0.06f, 0.28f, 3, 14, seed, rise: 2, cx: fx * L, cy: fy * L, cone: 70, toward: face);
                    Puffs(o, FxRamp.Dust, 2, t, RollTime - 0.04f, RollTime + 0.3f, 2, 6, seed + 9, 5, 0.4f, fx * L, fy * L, 3);
                    return 0.6f;
                }
                case RollBlink:
                {
                    float fx = (float)Math.Cos(c.Dir), fy = (float)Math.Sin(c.Dir), L = c.Length;
                    // A glint where they left and where they arrive, afterimages left along the way as the body passes
                    // (the first to be left the first to go), and motes that hang a moment and rise.
                    if (In(t, 0, 0.12f))
                    {
                        Put(o, FxShape.Glint, m, 9, 1, 0, Body, 1 - U(t, 0.05f, 0.12f));
                        FxLayers.Light(o, m, 20, 0.45f * (1 - U(t, 0.05f, 0.12f)), 0, Body);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float share = (k + 0.3f) / 3.3f, from = RollTime * share;
                        if (In(t, from, from + 0.26f)) Put(o, FxShape.Ghost, m, 1, 0, fx * L * share, fy * L * share, 0.5f * (1 - U(t, from, from + 0.26f)));
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        float share = (i + Rnd(seed, i, 14)) / 7, from = RollTime * share, u = U(t, from, from + 0.32f);
                        if (!In(t, from, from + 0.32f)) continue;
                        float aside = (Rnd(seed, i, 15) - 0.5f) * 10;
                        Put(o, FxShape.Dot, m, 1, 2, fx * L * share - fy * aside, Body - 4 + fy * L * share + fx * aside + 7 * u, 1 - u);
                    }
                    if (In(t, RollTime - 0.04f, RollTime + 0.12f))
                    {
                        Put(o, FxShape.Glint, m, 7, 0, fx * L, Body + fy * L, 1 - U(t, RollTime + 0.02f, RollTime + 0.12f));
                        FxLayers.Light(o, m, 18, 0.4f * (1 - U(t, RollTime + 0.02f, RollTime + 0.12f)), fx * L, Body + fy * L);
                    }
                    return 0.62f;
                }

                // ---------------- the passives' cues ----------------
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
                case "evasion_mastery":
                {
                    // A passive's cue as the roll begins: the body's edge smears to smoke for a blink.
                    ShadeVanish(o, t, 0, seed, 0, 0, 0.26f);
                    Float(o, FxShape.Dot, Dusk, 1, 2, 3, t, 0.05f, 0.34f, 7, 12, seed, 0, 4);
                    return 0.34f;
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
                case "dual_ward":
                {
                    // Two panes where there was one.
                    if (In(t, 0, 0.6f))
                    {
                        float apart = 10 * Out(U(t, 0, 0.2f)), fade = 1 - U(t, 0.4f, 0.6f);
                        Put(o, Sg, Pane, 1, SkillFxArt.SignPane, -apart, Body, fade);
                        Put(o, Sg, Pane, 1, SkillFxArt.SignPane, apart, Body, fade);
                    }
                    return 0.65f;
                }
                case "harmony":
                {
                    // Two notes going up twined together.
                    if (In(t, 0, 0.7f))
                    {
                        float u = U(t, 0, 0.7f), sway = 6 * (float)Math.Sin(u * 9);
                        Put(o, Sg, Song, 1, SkillFxArt.SignNote, sway, Body + 4 + 20 * u, 1 - u * u);
                        Put(o, Sg, Ki, 1, SkillFxArt.SignNote, -sway, Body + 4 + 20 * u, 1 - u * u);
                    }
                    return 0.75f;
                }
                case "hourglass":
                {
                    // The glass and its sand.
                    if (In(t, 0, 0.7f)) Put(o, Sg, Hours, 1, SkillFxArt.SignGlass, 0, Body + 14 + 4 * U(t, 0, 0.7f), 1 - U(t, 0.5f, 0.7f));
                    SandFall(o, 4, t, 0.05f, 0.7f, 4, seed, 0, Body + 12);
                    return 0.75f;
                }
                case "gun_instinct":
                {
                    // The eye's sights closing on one point ahead, a round's light in it, and the powder's spark going up.
                    float x = dx * 18, y = Body + 4 + dy * 18, shut = Out(U(t, 0, 0.18f));
                    if (In(t, 0, 0.5f))
                        for (int i = 0; i < 4; i++)
                        {
                            float way = 45 + 90 * i + 40 * (1 - shut), far = 17 - 9 * shut;
                            Put(o, FxShape.Streak, GunnerPowder, 7, 2, x + Cos(way) * far, y + Sin(way) * far, 1 - U(t, 0.34f, 0.5f), way);
                        }
                    if (In(t, 0.16f, 0.36f)) Put(o, FxShape.Glint, GunnerPowder, t < 0.24f ? 13 : 9, 1, x, y, 1 - U(t, 0.24f, 0.36f));
                    Float(o, FxShape.Ember, GunnerPowder, 3, 0, 5, t, 0.18f, 0.72f, 7, 18, seed, x, y);
                    if (In(t, 0.14f, 0.4f)) FxLayers.Light(o, GunnerPowder, 20, 0.5f * (1 - U(t, 0.2f, 0.4f)), x, y);
                    return 0.62f;
                }
                case "trapper":
                {
                    // The bag shaken: bits of iron and rope jump out over the hip and drop back, a tooth among them glints.
                    HunterBits(o, 5, t, 0, 0.5f, 2, 16, seed, 0, Body - 3, 12, 150, 90);
                    HunterGleam(o, t, 0.12f, 0.3f, 0, Body - 2, 22, seed);
                    Float(o, FxShape.Dot, HunterDust, 1, 2, 5, t, 0.2f, 0.72f, 9, 10, seed, 0, 2);
                    HunterPress(o, t, 0.3f, 0, 0, 14, seed);
                    return 0.72f;
                }
                case "concentration":
                {
                    // The three glasses on the breast come alight one after another, a drop leaps from each, and the
                    // three drops go round once and are one.
                    AlchemistFigure(o, AlchemistTeal, SkillFxArt.CirclePlain, t, 0, 0.12f, 0.34f, 0.36f, 40, turn: 90);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = 0.05f * i, u = U(t, at, at + 0.36f), way = 90 + 120 * i + 200 * u, far = 11 * (1 - u * u);
                        var own = FlaskArt.RampOf(i == 0 ? FlaskArt.Acid : i == 1 ? FlaskArt.Heal : FlaskArt.Power);
                        Ring(o, own, t, at, 5, 1, 0.06f, 0.16f, cx: 3 * (i - 1), cy: Body - 1);
                        if (t >= at && u < 1) Put(o, FxShape.Wisp, own, 4, (int)(t * 16) & 3, Cos(way) * far, Body + 3 + 13 * Out(u) + Sin(way) * far * 0.4f, 1, 90);
                    }
                    if (In(t, 0.4f, 0.75f)) Put(o, FxShape.OfAlchemist, AlchemistTeal, 13, SkillFxArt.AlcGlyph + SkillFxArt.GlyphStar, 0, Body + 17 + 4 * Out(U(t, 0.4f, 0.75f)), 1 - U(t, 0.56f, 0.75f));
                    Ring(o, AlchemistTeal, t, 0.4f, 12, 1, 0.1f, 0.26f, cx: 0, cy: Body + 17);
                    Float(o, FxShape.Dot, AlchemistTeal, 1, 2, 5, t, 0.36f, 0.76f, 8, 12, seed, 0, Body + 8);
                    return 0.76f;
                }
            }
            return 0;
        }

        // Where the host says a passive's blow fell, or where a turn of time took hold.
        static float Hit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed;
            switch (skill)
            {
                case "slaughter":
                {
                    // Where the sweep bit: blood thrown, nothing more (the arc is the cast's).
                    Spatter(o, 5, t, 0, 16, seed, 0, Body);
                    FxLayers.Embers(o, Blood, 5, t, 0, 12, seed, 0, Body, life: 0.2f);
                    return 0.4f;
                }
                case "haste": case "rewind": case "afterimage": case "premonition": case "hourglass":
                    // Touched by time: a clock's glint, a ring of sand, grains running off downward.
                    if (In(t, 0, 0.3f)) Dial(o, t, 0, Body + 2, 1 - U(t, 0.15f, 0.3f), 1, 16, skill == "rewind");
                    Ring(o, Hours, t, 0, 10, 1, 0.1f, 0.24f, 0, Body);
                    SandFall(o, 4, t, 0, 0.45f, 6, seed, 0, Body + 4);
                    return 0.5f;
            }
            return 0;
        }
    }
}
