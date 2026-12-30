using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The alchemist's effects (Docs/PlayerMotion.md 4): a cork drawn and a bottle let go, glass breaking where it lands and
    // what was in it thrown up in a crown, and a figure of chalk that lights for as long as it takes to work. Five liquids,
    // each with a way of its own: acid eats and smokes, the healing one rises in crosses, the strong one beats, the quick
    // one goes round, the guarding one sets in cells. Glass and brass and boiling teal; no holy gold, no fire, no leaf.
    // The times are the motions' (HeroArt.Skills.Alchemist.cs); the bottle in the air and the pool that stays are
    // WorldView.Shown.Alchemist.cs. The great pieces are laid in SkillFx.New.Alchemist.Grand.cs.
    static partial class SkillFx
    {
        static partial void AlchemistNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: AlchemistGrand(skill, c, t, o); life = AlchemistCast(skill, c, t, o); break;
                case FxProgram.Hit: AlchemistGrandHit(skill, c, t, o); life = AlchemistHit(skill, c, t, o); break;
                case FxProgram.Later: life = AlchemistLater(skill, c, t, o); break;
            }
        }

        const FxRamp AlchemistTeal = FxRamp.Elixir;

        // The skill's own kind of bottle (FlaskArt), -1 for one that throws none.
        static int AlchemistKind(string skill) => skill switch
        {
            "acid_flask" => FlaskArt.Acid, "healing_flask" => FlaskArt.Heal, "power_flask" => FlaskArt.Power, "haste_flask" => FlaskArt.Haste, "guard_flask" => FlaskArt.Guard,
            "blast_vial" => FlaskArt.Blast, "first_aid" => FlaskArt.Aid, "bouncing_vial" => FlaskArt.Bounce, "grand_transmutation" => FlaskArt.Grand, _ => -1,
        };

        // ---- small pieces ----

        // Liquid thrown about in drops, the big ones falling sooner.
        static void AlchemistDrops(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float life, float near, float far, int seed, float cx = 0, float cy = 0, float hop = 12, float cone = 360, float toward = 0)
        {
            if (!In(t, from, from + life * 1.2f)) return;
            for (int i = 0; i < count; i++)
            {
                float own = life * (0.75f + 0.45f * Rnd(seed, i, 921)), u = (t - from) / own;
                if (u >= 1) continue;
                float way = toward + ((i + Rnd(seed, i, 922)) / count - 0.5f) * cone, at = near + (far * (0.5f + 0.5f * Rnd(seed, i, 923)) - near) * Out(u), up = hop * (0.6f + 0.8f * Rnd(seed, i, 924)) * 4 * u * (1 - u);
                Put(o, FxShape.Dot, ramp, u > 0.8f ? 2 : i % 3 == 0 ? 4 : 3, u < 0.4f ? 3 : u < 0.75f ? 2 : 1, cx + Cos(way) * at, cy + Sin(way) * at * 0.8f + up, u < 0.7f ? 1 : 1 - (u - 0.7f) * 2.4f);
            }
        }

        // Glass broken: shards turning over as they go, and a wink or two off them.
        static void AlchemistShatter(List<FxStamp> o, float t, float from, float far, int count, int seed, float cx = 0, float cy = 3, float cone = 360, float toward = 0, float life = 0.42f)
        {
            if (!In(t, from, from + life * 1.2f)) return;
            if (t < from + 0.06f) Put(o, FxShape.Glint, AlchemistTeal, 13, 2, cx, cy + 2, 1);
            for (int i = 0; i < count; i++)
            {
                float own = life * (0.75f + 0.4f * Rnd(seed, i, 925)), u = (t - from) / own;
                if (u >= 1) continue;
                float way = toward + ((i + Rnd(seed, i, 926)) / count - 0.5f) * cone, at = 2 + far * (0.5f + 0.5f * Rnd(seed, i, 927)) * Out(u), up = 13 * (0.5f + Rnd(seed, i, 928)) * 4 * u * (1 - u);
                Put(o, FxShape.OfAlchemist, AlchemistTeal, i % 3 == 0 ? 8 : 6, SkillFxArt.AlchemistFrame(SkillFxArt.AlcShard + (seed + i & 3), u < 0.75f ? 0 : 1), cx + Cos(way) * at, cy + Sin(way) * at * 0.8f + up, 1, 90 * (int)(6 * u + i));
                if (i % 4 == 0 && In(u, 0.3f, 0.45f)) Put(o, FxShape.Glint, AlchemistTeal, 5, 1, cx + Cos(way) * at, cy + Sin(way) * at * 0.8f + up + 1, 1);
            }
        }

        // Bubbles coming up out of a place and bursting.
        static void AlchemistBoil(List<FxStamp> o, FxRamp ramp, int count, float t, float from, float until, float R, float rise, int seed, float cx = 0, float cy = 0, int size = 7)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + (until - from - 0.24f) * i / Math.Max(1, count), life = 0.24f + 0.14f * Rnd(seed, i, 931), u = (t - at) / life;
                if (u <= 0 || u >= 1) continue;
                float way = 137.5f * i + 60 * Rnd(seed, i, 932), far = R * (float)Math.Sqrt(Rnd(seed, i, 933));
                Put(o, FxShape.OfAlchemist, ramp, size + 2 * (int)(3 * Rnd(seed, i, 934)) - (u < 0.25f ? 2 : 0), SkillFxArt.AlcBubble + (u > 0.82f ? 3 : i % 3), cx + Cos(way) * far, cy + Sin(way) * far * 0.8f + rise * u, 1);
            }
        }

        // Marks of one kind going up round a place.
        static void AlchemistSigns(List<FxStamp> o, FxRamp ramp, int glyph, int count, float t, float from, float each, float life, float R, float rise, int seed, float cx = 0, float cy = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float at = from + each * i, u = (t - at) / life;
                if (u <= 0 || u >= 1) continue;
                float way = 360f * i / count + 50 * Rnd(seed, i, 935), far = R * (0.45f + 0.55f * Rnd(seed, i, 936));
                AlchemistGlyph(o, ramp, glyph, cx + Cos(way) * far, cy + Sin(way) * far * 0.8f + rise * Out(u), u < 0.6f ? 1 : 1 - (u - 0.6f) * 2.4f);
            }
        }

        // What the hands do for every bottle: the cork flies, it is shaken so that it froths, and off it goes at 0.1.
        static void AlchemistToss(List<FxStamp> o, FxRamp ramp, float t, float at, float face, float hx, float hy, int seed)
        {
            float dx = Cos(face), dy = Sin(face);
            if (In(t, 0, 0.05f)) Put(o, FxShape.Glint, ramp, 9, 2, hx * 0.4f - dy * 5, hy + 5, 1);
            Fly(o, FxShape.Dot, FxRamp.Hide, 3, 3, 1, t, 0.02f, 0.34f, 2, 15, seed, 13, 0, hx * 0.4f, hy + 5, false, 40, face + 150);
            AlchemistBoil(o, ramp, 3, t, 0, 0.34f, 5, 9, seed, hx * 0.5f, hy + 4, 5);
            Slash(o, ramp, t, at, 0.16f, 26, 3, hx + dx * 16, hy - 2 + dy * 16, face);
            AlchemistDrops(o, ramp, 6, t, at, 0.34f, 5, 34, seed + 3, hx, hy, 7, 60, face);
            Fly(o, FxShape.Streak, ramp, 8, 2, 4, t, at, 0.16f, 6, 32, seed + 4, cx: hx, cy: hy, aimed: true, cone: 30, toward: face);
            Puffs(o, FxRamp.Dust, 4, t, at, at + 0.3f, 3, 13, seed + 6, 6, 0.5f, 0, 1, 3);
        }

        // ---- used ----

        static float AlchemistCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 9, hy = Body + dy * 8;
            int seed = c.Seed, kind = AlchemistKind(skill);
            var ramp = kind < 0 ? AlchemistTeal : FlaskArt.RampOf(kind);
            switch (skill)
            {
                case "acid_flask":
                    AlchemistToss(o, ramp, t, 0.1f, face, hx, hy, seed);
                    // Where a drop falls it hisses.
                    Puffs(o, ramp, 5, t, 0.16f, 0.6f, 4, 26, seed, 7, 0.5f, dx * 10, dy * 10, 12);
                    return 0.64f;
                case "healing_flask":
                    AlchemistToss(o, ramp, t, 0.1f, face, hx, hy, seed);
                    AlchemistSigns(o, ramp, SkillFxArt.GlyphCross, 3, t, 0.12f, 0.09f, 0.42f, 17, 16, seed, 0, 3);
                    Float(o, FxShape.Dot, ramp, 2, 3, 6, t, 0.05f, 0.7f, 18, 20, seed, 0, 2);
                    return 0.78f;
                case "power_flask":
                    AlchemistToss(o, ramp, t, 0.12f, face, hx, hy, seed);
                    // It beats in the hand, twice, before it goes.
                    Ring(o, ramp, t, 0, 12, 2, 0.06f, 0.14f, hx * 0.5f, hy + 4);
                    Ring(o, ramp, t, 0.12f, 20, 2, 0.08f, 0.24f, hx * 0.5f, hy + 2);
                    AlchemistSigns(o, ramp, SkillFxArt.GlyphPeak, 3, t, 0.14f, 0.05f, 0.4f, 16, 22, seed, 0, 2);
                    FxLayers.Embers(o, ramp, 8, t, 0.12f, 30, seed, hx, hy, 80, face, 0.4f);
                    return 0.68f;
                case "blast_vial":
                    AlchemistToss(o, ramp, t, 0.12f, face, hx, hy, seed);
                    // Shaken until the two in it meet: it spits, both colours.
                    AlchemistDrops(o, AlchemistTeal, 5, t, 0.02f, 0.3f, 2, 20, seed + 8, hx * 0.5f, hy + 5, 10, 200, 90);
                    FxLayers.Embers(o, ramp, 6, t, 0.02f, 17, seed, hx * 0.5f, hy + 5, 360, 0, 0.24f);
                    if (In(t, 0.03f, 0.11f)) Put(o, FxShape.Glint, ramp, 13, (int)(t * 40) % 3, hx * 0.5f, hy + 6, 1);
                    // The fume of it hangs where it was shaken.
                    Puffs(o, FxRamp.Mist, 5, t, 0.16f, 0.72f, 3, 14, seed + 9, 7, 0.5f, hx * 0.5f, hy + 5, 16);
                    return 0.74f;
                case "haste_flask":
                    AlchemistToss(o, ramp, t, 0.1f, face, hx, hy, seed);
                    Sweep(o, ramp, t, 0, 0.2f, 24, 300, 0, Body, face + 120, true, 0.9f);
                    AlchemistSigns(o, ramp, SkillFxArt.GlyphWing, 4, t, 0.1f, 0.05f, 0.4f, 24, 9, seed, 0, 4);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.1f + 0.04f * i, u = U(t, at, at + 0.3f), way = 60 * i + 150 * u;
                        if (u > 0 && u < 1) Put(o, FxShape.Streak, ramp, 11, 2, Cos(way) * (24 + 14 * u), 4 + Sin(way) * (18 + 10 * u), 1 - u, way + 90);
                    }
                    return 0.7f;
                case "guard_flask":
                    AlchemistToss(o, ramp, t, 0.12f, face, hx, hy, seed);
                    // Cells set round the thrower one after another, and are gone with the bottle.
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.04f + 0.03f * i, u = U(t, at, 0.5f + 0.03f * i), way = 90 - 60 * i;
                        if (u > 0 && u < 1) AlchemistGlyph(o, ramp, SkillFxArt.GlyphCell, Cos(way) * 22, 6 + Sin(way) * 17, u < 0.6f ? 1 : 1 - (u - 0.6f) * 2.5f);
                    }
                    Fly(o, FxShape.Shard, ramp, 6, 1, 8, t, 0.46f, 0.36f, 18, 36, seed, 6, 0, 0, 6);
                    return 1.06f;
                case "spill_step":
                {
                    // Poured out along the way gone, thrown aside by the feet, and boiling where it lies.
                    float back = Math.Max(16, c.Length), bx = -dx, by = -dy;
                    AlchemistShatter(o, t, 0.02f, 20, 5, seed, bx * back * 0.9f, by * back * 0.9f + 3);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.02f + 0.028f * i, far = back * (1 - i / 6f), side = i % 2 == 0 ? 1 : -1;
                        AlchemistDrops(o, ramp, 3, t, at, 0.4f, 3, 22, seed + 9 * i, bx * far, by * far + 2, 12, 70, face + 180 - side * 70);
                    }
                    AlchemistBoil(o, ramp, 10, t, 0.12f, 0.95f, 16, 8, seed, bx * back * 0.55f, by * back * 0.55f);
                    Puffs(o, FxRamp.Dust, 5, t, 0.03f, 0.4f, 3, 18, seed, 7, 0.5f, 0, 1, 3);
                    return 1.05f;
                }
                case "first_aid":
                    AlchemistToss(o, ramp, t, 0.1f, face, hx, hy, seed);
                    AlchemistSigns(o, ramp, SkillFxArt.GlyphCross, 5, t, 0.1f, 0.07f, 0.55f, 26, 24, seed, 0, 4);
                    Float(o, FxShape.Dot, ramp, 3, 3, 8, t, 0.1f, 1.1f, 32, 30, seed, 0, 2);
                    return 1.2f;
                case "catalyst":
                    // Ground to powder between the palms, and blown out over everything laid.
                    if (t < 0.1f) for (int i = 0; i < 3; i++) Put(o, FxShape.Glint, AlchemistTeal, 7 + 2 * i, i, hx * 0.6f + 5 * (i - 1), hy + 4 + 3 * (i & 1), 1);
                    for (int i = 0; i < 5; i++) AlchemistDrops(o, FlaskArt.RampOf(i), 4, t, 0.12f + 0.015f * i, 0.6f, 6, 66, seed + 13 * i, 0, Body, 18);
                    AlchemistBoil(o, AlchemistTeal, 12, t, 0.14f, 1.2f, 44, 14, seed, 0, 0, 7);
                    return 1.35f;
                case "bouncing_vial":
                    AlchemistToss(o, FxRamp.Balm, t, 0.1f, face, hx, hy, seed);
                    AlchemistDrops(o, FxRamp.Vitriol, 6, t, 0.1f, 0.4f, 5, 42, seed + 7, hx, hy, 9, 70, face);
                    // Rings of a struck glass, one inside another.
                    for (int i = 0; i < 4; i++) Ring(o, i % 2 == 0 ? FxRamp.Balm : FxRamp.Vitriol, t, 0.1f + 0.1f * i, 18 + 9 * i, 1, 0.1f, 0.3f, hx, hy);
                    return 1.25f;
                case "concentration":
                    return -1;
                case "sages_elixir":
                    // The scene is the great layer's; here are the small lights, and the marks of all four.
                    AlchemistBoil(o, AlchemistTeal, 8, t, 0.1f, 1.1f, 20, 18, seed, 0, 4);
                    AlchemistShatter(o, t, 1.18f, 90, 14, seed, 0, 40, life: 0.9f);
                    for (int i = 0; i < 4; i++) AlchemistSigns(o, FlaskArt.RampOf(i + 1), AlchemistGlyphOf(i + 1), 4, t, 1.5f + 0.09f * i, 0.17f, 0.9f, 60 + 22 * i, 34, seed + 17 * i, 0, 0);
                    return 3.7f;
                case "grand_transmutation":
                    AlchemistToss(o, AlchemistTeal, t, 0.12f, face, hx, hy, seed);
                    for (int i = 0; i < 5; i++) AlchemistDrops(o, FlaskArt.RampOf(i), 3, t, 0.12f, 0.5f, 6, 48, seed + 9 * i, hx, hy, 10, 90, face);
                    return 1.5f;
            }
            return -1;
        }

        // ---- landed ----

        static float AlchemistHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed, kind = AlchemistKind(skill);
            float R = Math.Max(14, c.Radius);
            var ramp = kind < 0 ? AlchemistTeal : FlaskArt.RampOf(kind);
            switch (skill)
            {
                case "acid_flask":
                case "healing_flask":
                case "power_flask":
                case "haste_flask":
                case "guard_flask":
                    AlchemistShatter(o, t, 0, R * 0.9f, 8, seed);
                    AlchemistDrops(o, ramp, 12, t, 0.02f, 0.46f, 4, R * 1.15f, seed, 0, 2, 17);
                    AlchemistWork(o, kind, ramp, t, R, seed);
                    return kind == FlaskArt.Guard || kind == FlaskArt.Haste ? 1.05f : 0.95f;
                case "blast_vial":
                {
                    bool chain = c.Mark > 0;
                    if (!chain) AlchemistShatter(o, t, 0, R * 1.3f, 10, seed, life: 0.55f);
                    AlchemistDrops(o, ramp, 10, t, 0.03f, 0.5f, 5, R * 1.5f, seed, 0, 4, 22);
                    AlchemistDrops(o, AlchemistTeal, 8, t, 0.05f, 0.55f, 5, R * 1.3f, seed + 3, 0, 4, 28);
                    FxLayers.Embers(o, ramp, chain ? 6 : 12, t, 0.03f, R * 1.4f, seed, 0, 6, 360, 0, 0.5f);
                    Puffs(o, FxRamp.Mist, chain ? 4 : 8, t, 0.12f, 0.8f, 6, R, seed, 9, 0.5f, 0, 4, 18);
                    return chain ? 0.7f : 0.95f;
                }
                case "first_aid":
                    AlchemistShatter(o, t, 0, 20, 5, seed, 0, 10);
                    AlchemistSigns(o, ramp, SkillFxArt.GlyphCross, 6, t, 0.05f, 0.07f, 0.6f, 20, 26, seed, 0, 2);
                    AlchemistDrops(o, ramp, 8, t, 0.02f, 0.45f, 3, 26, seed, 0, 10, 12);
                    Float(o, FxShape.Dot, ramp, 3, 3, 8, t, 0.1f, 1, 18, 30, seed, 0, 2);
                    return 1.15f;
                case "catalyst":
                {
                    int own = Math.Clamp((int)c.Mark, 0, FlaskArt.Grand);
                    ramp = FlaskArt.RampOf(own);
                    AlchemistBoil(o, ramp, 10, t, 0, 0.8f, R * 0.8f, 12, seed);
                    AlchemistDrops(o, ramp, 6, t, 0.02f, 0.5f, 4, R, seed, 0, 2, 20);
                    AlchemistSigns(o, ramp, AlchemistGlyphOf(own), 3, t, 0.12f, 0.1f, 0.5f, R * 0.6f, 22, seed);
                    return 0.95f;
                }
                case "bouncing_vial":
                {
                    bool heals = c.Mark > 0;
                    ramp = heals ? FxRamp.Balm : FxRamp.Vitriol;
                    // It does not break: a ring off the glass, and a splash of the one half or the other.
                    Ring(o, AlchemistTeal, t, 0, 13, 1, 0.06f, 0.2f, 0, Body);
                    if (t < 0.07f) Put(o, FxShape.Glint, AlchemistTeal, 13, 2, 0, Body + 2, 1);
                    AlchemistDrops(o, ramp, 9, t, 0, 0.4f, 3, 24, seed, 0, Body, 10);
                    if (heals) AlchemistSigns(o, ramp, SkillFxArt.GlyphCross, 3, t, 0.04f, 0.06f, 0.45f, 11, 18, seed, 0, 4);
                    else AlchemistBoil(o, ramp, 4, t, 0.04f, 0.5f, 10, 10, seed, 0, 4, 5);
                    return 0.66f;
                }
                case "grand_transmutation":
                    AlchemistShatter(o, t, 0, R * 1.1f, 12, seed, life: 0.7f);
                    for (int i = 0; i < 5; i++)
                    {
                        float at = 0.34f + 0.13f * i, way = 90 - 72 * i, x = Cos(way) * R * 0.84f, y = Sin(way) * R * 0.84f;
                        AlchemistDrops(o, FlaskArt.RampOf(i), 6, t, at, 0.5f, 3, 30, seed + 11 * i, x, y, 20);
                        AlchemistSigns(o, FlaskArt.RampOf(i), AlchemistGlyphOf(i), 2, t, 1.9f + 0.05f * i, 0.4f, 0.8f, 10, 30, seed + 5 * i, x, y);
                    }
                    return 3.6f;
            }
            return -1;
        }

        // What each liquid does as it is let out, over a pool of R.
        static void AlchemistWork(List<FxStamp> o, int kind, FxRamp ramp, float t, float R, int seed)
        {
            switch (kind)
            {
                case FlaskArt.Acid:
                    Puffs(o, ramp, 7, t, 0.08f, 0.85f, 5, R, seed, 8, 0.5f, 0, 2, 16);
                    AlchemistBoil(o, ramp, 8, t, 0.1f, 0.85f, R * 0.8f, 6, seed);
                    break;
                case FlaskArt.Heal:
                    AlchemistSigns(o, ramp, SkillFxArt.GlyphCross, 5, t, 0.08f, 0.06f, 0.5f, R * 0.75f, 20, seed);
                    Float(o, FxShape.Dot, ramp, 2, 3, 8, t, 0.1f, 0.9f, R * 0.8f, 24, seed);
                    break;
                case FlaskArt.Power:
                    AlchemistSigns(o, ramp, SkillFxArt.GlyphPeak, 4, t, 0.06f, 0.04f, 0.42f, R * 0.7f, 26, seed);
                    for (int i = 0; i < 8; i++)
                    {
                        float at = i < 4 ? 0.03f : 0.26f, u = U(t, at, at + 0.36f), way = 45 * i + 20, far = R * (0.4f + 0.5f * Rnd(seed, i, 937));
                        if (u > 0 && u < 1) Put(o, FxShape.Streak, ramp, 13, 2, Cos(way) * far, Sin(way) * far * 0.8f + 32 * Out(u), 1 - u, 90);
                    }
                    break;
                case FlaskArt.Haste:
                    AlchemistSigns(o, ramp, SkillFxArt.GlyphWing, 3, t, 0.1f, 0.08f, 0.45f, R * 0.6f, 12, seed);
                    for (int i = 0; i < 10; i++)
                    {
                        float at = 0.02f + 0.04f * i, u = U(t, at, at + 0.4f), way = 36 * i + 220 * Out(u), far = R * (0.35f + 0.75f * u);
                        if (u > 0 && u < 1) Put(o, FxShape.Streak, ramp, 12, 2, Cos(way) * far, Sin(way) * far + 3, 1 - u * u, way + 80);
                    }
                    break;
                default:
                    // Six cells at the corners and one in the middle, set one after another.
                    for (int i = 0; i < 7; i++)
                    {
                        float at = 0.05f + 0.035f * i, u = U(t, at, at + 0.55f), way = 60 * i, far = i == 6 ? 0 : R * 0.62f;
                        if (u > 0 && u < 1) AlchemistGlyph(o, ramp, SkillFxArt.GlyphCell, Cos(way) * far, Sin(way) * far + 9 * Sin(150 * u), u < 0.6f ? 1 : 1 - (u - 0.6f) * 2.5f);
                    }
                    Fly(o, FxShape.Shard, ramp, 6, 1, 8, t, 0.5f, 0.36f, R * 0.7f, R * 1.2f, seed, 6, 0, 0, 3);
                    break;
            }
        }

        // ---- spilt ----

        // A small pool poured out where someone stood (병 흘리기, 산성 시약): no bottle, only what was in it.
        static float AlchemistLater(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "spill_step") return -1;
            int kind = Math.Clamp((int)c.Mark, 0, FlaskArt.Grand);
            var ramp = FlaskArt.RampOf(kind);
            float R = Math.Max(12, c.Radius);
            AlchemistFigure(o, ramp, Math.Min(kind, SkillFxArt.CircleGrand), t, 0, 0.1f, 0.3f, 0.3f, R * 2, 0, 0, 20);
            AlchemistCrown(o, ramp, t, 0, R * 2.2f, 0, 0);
            Surge(o, ramp, t, 0.02f, 0.36f, R * 1.4f);
            AlchemistDrops(o, ramp, 9, t, 0, 0.4f, 3, R * 1.1f, c.Seed, 0, 2, 13);
            AlchemistWork(o, kind, ramp, t, R, c.Seed);
            return 0.9f;
        }
    }
}
