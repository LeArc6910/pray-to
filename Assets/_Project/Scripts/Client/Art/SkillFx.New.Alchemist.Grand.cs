using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The great layer under the alchemist's effects (Docs/PlayerMotion.md 4), laid before the drops and the glass. A bottle
    // is a small thing; what is in it is drawn here at the size of what it does: the old figures lit on the floor, liquid
    // thrown up in a crown as high as a man, a flask as tall as a house, the serpent round the work and the hooded one who
    // pours. Always teal and glass first, and the colours of the five bottles in it.
    static partial class SkillFx
    {
        // Seen as far behind, so the alchemist stands out before it.
        const uint AlchemistFar = 0xB4BED2u, AlchemistDeep = 0x8E9AB4u;

        // ---- the class's great pieces ----

        // One great piece. How far it has worn away is 0 to 1; it comes apart in the picture and only pales a little.
        static void AlchemistPiece(List<FxStamp> o, FxRamp ramp, int kind, float size, float x, float y, float alpha = 1, float gone = 0, float angle = 0, bool ground = true, uint tint = 0)
        {
            if (gone >= 1 || alpha <= 0) return;
            int worn = gone <= 0 ? 0 : 1 + (int)(2.9f * gone);
            Put(o, FxShape.OfAlchemist, ramp, SkillFxArt.Wide(size), SkillFxArt.AlchemistFrame(kind, worn), x, y, alpha * (1 - 0.45f * gone), angle, ground, tint);
        }

        // A figure lit on the floor: it opens turning, stays until `until`, and breaks up over `back`.
        static void AlchemistFigure(List<FxStamp> o, FxRamp ramp, int which, float t, float from, float opens, float until, float back, float size, float x = 0, float y = 0, float turn = 40, float alpha = 0.95f)
        {
            if (!In(t, from, until + back)) return;
            float u = Out(U(t, from, from + opens));
            AlchemistPiece(o, ramp, SkillFxArt.AlcCircle + which, size * (0.45f + 0.55f * u), x, y, alpha * (0.4f + 0.6f * u), U(t, until, until + back), turn * (1 - u), true);
        }

        // Liquid thrown up in a crown with its foot at x, y: up, breaking, down.
        static void AlchemistCrown(List<FxStamp> o, FxRamp ramp, float t, float from, float size, float x, float y, float alpha = 1, float slow = 1, bool ground = true)
        {
            float age = (t - from) / slow;
            if (age < 0 || age >= 0.4f) return;
            int one = age < 0.05f ? 0 : age < 0.15f ? 1 : age < 0.26f ? 2 : 3;
            AlchemistPiece(o, ramp, SkillFxArt.AlcSplash + one, size, x, y + 0.185f * SkillFxArt.Wide(size), alpha, one == 3 ? U(age, 0.28f, 0.4f) : 0, 0, ground);
        }

        // Liquid running from one place to another, bowed as it goes; it reaches by u and leaves by v (both 0 to 1).
        static void AlchemistPours(List<FxStamp> o, FxRamp ramp, float t, float u, float v, float x0, float y0, float x1, float y1, float bow, float size, bool ground = true)
        {
            for (int i = 0; i < 4; i++)
            {
                float at = (i + 0.5f) / 4;
                if (at > u || at < v) continue;
                float x = x0 + (x1 - x0) * at, y = y0 + (y1 - y0) * at + bow * 4 * at * (1 - at), slope = (y1 - y0) + bow * 4 * (1 - 2 * at);
                AlchemistPiece(o, ramp, SkillFxArt.AlcStream + ((int)(t * 16) + i & 3), size, x, y, 1, 0, (float)Math.Atan2(slope, x1 - x0) * Deg, ground);
            }
        }

        // ---- the use of a skill ----

        static void AlchemistGrand(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), hx = dx * 9, hy = Body + dy * 8;
            int seed = c.Seed, kind = AlchemistKind(skill);
            var ramp = kind < 0 ? AlchemistTeal : FlaskArt.RampOf(kind);
            switch (skill)
            {
                case "acid_flask":
                {
                    Aura(o, ramp, 112, dx * 8, 4 + dy * 8, 0.8f * (1 - U(t, 0.2f, 0.6f)), true, true);
                    AlchemistFigure(o, ramp, kind, t, 0, 0.1f, 0.26f, 0.3f, 60);
                    // What it leaves behind it in the air, thick and dripping.
                    if (In(t, 0.1f, 0.34f)) AlchemistPiece(o, ramp, SkillFxArt.AlcStream + (int)(t * 20 % 4), 56, hx + dx * (20 + 60 * (t - 0.1f)), hy + dy * (20 + 60 * (t - 0.1f)), 1, U(t, 0.18f, 0.34f), face);
                    Surge(o, ramp, t, 0.1f, 0.34f, 42, 0, 0);
                    Flare(o, ramp, t, 0.1f, 0.16f, 52, hx + dx * 8, hy + dy * 8, seed, 0.9f, true);
                    break;
                }
                case "healing_flask":
                {
                    Aura(o, ramp, 128, 0, 4, 0.85f * (1 - U(t, 0.24f, 0.7f)), true, true);
                    AlchemistFigure(o, ramp, kind, t, 0, 0.12f, 0.34f, 0.32f, 68);
                    if (In(t, 0.1f, 0.34f)) AlchemistPiece(o, ramp, SkillFxArt.AlcStream + (int)(t * 16 % 4), 56, hx + dx * (20 + 60 * (t - 0.1f)), hy + dy * (20 + 60 * (t - 0.1f)), 1, U(t, 0.18f, 0.34f), face);
                    Surge(o, ramp, t, 0.1f, 0.44f, 46, 0, 0);
                    Surge(o, AlchemistTeal, t, 0.2f, 0.44f, 34, 0, 0);
                    Flare(o, ramp, t, 0.1f, 0.18f, 56, hx + dx * 8, hy + dy * 8, seed, 0.9f, true);
                    break;
                }
                case "power_flask":
                {
                    Aura(o, ramp, 128, 0, 4, 0.9f * (1 - U(t, 0.26f, 0.7f)), true, true);
                    AlchemistFigure(o, ramp, kind, t, 0, 0.1f, 0.34f, 0.32f, 68, turn: 0);
                    if (In(t, 0.12f, 0.36f)) AlchemistPiece(o, ramp, SkillFxArt.AlcStream + (int)(t * 24 % 4), 64, hx + dx * (22 + 70 * (t - 0.12f)), hy + dy * (22 + 70 * (t - 0.12f)), 1, U(t, 0.2f, 0.36f), face);
                    Surge(o, ramp, t, 0, 0.24f, 34);
                    Surge(o, ramp, t, 0.12f, 0.36f, 54);
                    Flare(o, ramp, t, 0.12f, 0.2f, 72, hx + dx * 8, hy + dy * 8, seed, 1, true);
                    break;
                }
                case "blast_vial":
                {
                    Aura(o, ramp, 120, 0, 4, 0.85f * (1 - U(t, 0.24f, 0.66f)), true, true);
                    AlchemistFigure(o, AlchemistTeal, SkillFxArt.CirclePlain, t, 0, 0.1f, 0.26f, 0.3f, 64, turn: 90);
                    for (int k = -1; k < 2; k += 2)
                        if (In(t, 0.12f, 0.36f)) AlchemistPiece(o, k < 0 ? ramp : AlchemistTeal, SkillFxArt.AlcStream + ((int)(t * 24) + k + 1 & 3), 56, hx + dx * 26 - dy * 5 * k, hy + dy * 26 + dx * 5 * k, 1, U(t, 0.2f, 0.36f), face + 7 * k);
                    Surge(o, ramp, t, 0.12f, 0.34f, 52);
                    Flare(o, AlchemistTeal, t, 0.12f, 0.2f, 72, hx + dx * 8, hy + dy * 8, seed, 1, true);
                    break;
                }
                case "haste_flask":
                {
                    // The floor turns under the thrower, and the turning goes out over the ground.
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.5f, 0.4f, 0.4f);
                    Aura(o, ramp, 208, 0, 4, 0.95f * (1 - U(t, 0.4f, 0.9f)), true, true);
                    AlchemistFigure(o, ramp, kind, t, 0, 0.16f, 0.5f, 0.4f, 112, turn: 180);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.06f + 0.03f * i, u = U(t, at, at + 0.46f), way = face + 60 * i + 190 * Out(u), far = 26 + 60 * u;
                        if (u > 0 && u < 1) AlchemistPiece(o, ramp, SkillFxArt.AlcStream + (i + (int)(t * 20) & 3), 48 + 24 * u, Cos(way) * far, Sin(way) * far, 1, U(u, 0.55f, 1), way + 78);
                    }
                    Surge(o, ramp, t, 0.1f, 0.6f, 112);
                    Surge(o, AlchemistTeal, t, 0.2f, 0.56f, 84);
                    Tide(o, ramp, t, 0.1f, 0.44f, 0.42f, 2);
                    Flare(o, ramp, t, 0.1f, 0.26f, 120, hx, hy, seed, 0.9f, true);
                    break;
                }
                case "guard_flask":
                {
                    // Cells of light spring up shoulder to shoulder about the thrower, a wall of glass for a moment.
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.56f, 0.44f, 0.44f);
                    Aura(o, ramp, 208, 0, 4, 0.95f * (1 - U(t, 0.44f, 0.95f)), true, true);
                    AlchemistFigure(o, ramp, kind, t, 0, 0.12f, 0.56f, 0.44f, 128, turn: 60);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 0.05f + 0.025f * i, way = 90 - 60 * i, u = U(t, at, at + 0.1f), x = Cos(way) * 54, y = Sin(way) * 42;
                        Column(o, ramp, t, at, 0.52f + 0.02f * i, x, y - 4, 22, 46 * Out(u), 0.8f, true);
                        if (In(t, at, 0.86f)) AlchemistPiece(o, ramp, SkillFxArt.AlcCircle + FlaskArt.Guard, 40, x, y + 14 * Out(u), 1, U(t, 0.5f + 0.02f * i, 0.86f));
                    }
                    Surge(o, ramp, t, 0.12f, 0.64f, 116);
                    Tide(o, ramp, t, 0.12f, 0.46f, 0.42f, 2);
                    Flare(o, ramp, t, 0.12f, 0.26f, 128, 0, 8, seed, 0.9f, true);
                    Quake(o, t, 0.12f, 0.1f);
                    break;
                }
                case "spill_step":
                {
                    float back = Math.Max(16, c.Length), sx = -dx * back, sy = -dy * back;
                    Night(o, FxRamp.Night, t, 0, 0.05f, 0.5f, 0.45f, 0.42f);
                    Aura(o, ramp, 224, sx * 0.5f, sy * 0.5f, 0.95f * (1 - U(t, 0.4f, 0.95f)), true, true);
                    AlchemistFigure(o, ramp, SkillFxArt.CirclePlain, t, 0, 0.12f, 0.5f, 0.44f, 96, sx, sy, 90);
                    AlchemistCrown(o, ramp, t, 0.01f, 104, sx, sy, slow: 1.2f);
                    // The spill runs after the heels, swinging from side to side.
                    for (int i = 0; i < 4; i++)
                    {
                        float at = 0.03f + 0.04f * i, far = back * (0.84f - 0.24f * i), side = i % 2 == 0 ? 6 : -6;
                        if (In(t, at, at + 0.6f)) AlchemistPiece(o, ramp, SkillFxArt.AlcStream + (i + (int)(t * 14) & 3), 56, -dx * far - dy * side, -dy * far + dx * side, 1, U(t, at + 0.24f, at + 0.6f), face + side * 3);
                        AlchemistCrown(o, ramp, t, at + 0.05f, 56, -dx * far, -dy * far);
                    }
                    Surge(o, ramp, t, 0.02f, 0.6f, 100, sx, sy);
                    Surge(o, AlchemistTeal, t, 0.16f, 0.5f, 76);
                    Tide(o, ramp, t, 0.02f, 0.44f, 0.42f, 2);
                    Flare(o, ramp, t, 0.02f, 0.22f, 112, sx, sy + 6, seed, 0.9f, true);
                    break;
                }
                case "first_aid":
                {
                    // The dose as large as it matters: a flask of it stands up behind, and empties out toward the one it is for.
                    float up = Out(U(t, 0.02f, 0.2f)), tip = Out(U(t, 0.3f, 0.5f)), gone = U(t, 0.72f, 1.15f);
                    Night(o, FxRamp.Night, t, 0, 0.08f, 0.8f, 0.4f, 0.5f);
                    Aura(o, ramp, 288, 0, 18, 0.9f * U(t, 0, 0.1f) * (1 - U(t, 0.7f, 1.2f)), true);
                    AlchemistFigure(o, ramp, FlaskArt.Heal, t, 0, 0.16f, 0.75f, 0.42f, 160, turn: 60);
                    float lean = (dx >= 0 ? -1 : 1) * 34 * tip;
                    AlchemistPiece(o, ramp, SkillFxArt.AlcFlask + (t < 0.3f ? SkillFxArt.FlaskFull : t < 0.5f ? SkillFxArt.FlaskHalf : SkillFxArt.FlaskLow), 112, -dx * 6 * tip, 58 - 44 * (1 - up), 0.4f + 0.6f * up, gone, lean, true, AlchemistFar);
                    if (In(t, 0.34f, 0.84f)) AlchemistPours(o, ramp, t, U(t, 0.34f, 0.5f), U(t, 0.62f, 0.84f), (dx >= 0 ? 1 : -1) * 42, 108, hx + dx * 88, hy + dy * 72, 22, 48);
                    Surge(o, ramp, t, 0.1f, 0.6f, 120);
                    Surge(o, AlchemistTeal, t, 0.34f, 0.66f, 150);
                    Tide(o, ramp, t, 0.1f, 0.5f, 0.4f, 2);
                    Tide(o, ramp, t, 0.4f, 0.44f, 0.3f, 2);
                    Flare(o, ramp, t, 0.1f, 0.26f, 144, 0, 30, seed, 0.9f, true);
                    break;
                }
                case "catalyst":
                {
                    // The stone stands over the head, turning, and goes to powder: a wave of every colour over all that lies.
                    const float breaks = 0.14f;
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.9f, 0.45f, 0.52f);
                    Aura(o, AlchemistTeal, 320, 0, 8, 0.95f * (1 - U(t, 0.6f, 1.3f)), true, true);
                    AlchemistFigure(o, AlchemistTeal, SkillFxArt.CircleWide, t, 0.02f, 0.16f, 0.86f, 0.45f, 256, turn: 90);
                    AlchemistFigure(o, AlchemistTeal, SkillFxArt.CircleGrand, t, 0, 0.12f, 0.8f, 0.45f, 144, turn: -90);
                    if (t < 0.36f) AlchemistPiece(o, AlchemistTeal, SkillFxArt.AlcStone + ((int)(t * 26) & 3), 32 + 100 * t, 0, 50 + 30 * Out(U(t, 0, breaks)), 1, U(t, breaks, 0.36f), 0, false);
                    for (int i = 0; i < 5; i++)
                    {
                        // One stream of each liquid flung out, turning as it goes.
                        float at = breaks + 0.02f * i, u = U(t, at, at + 0.6f), way = 90 + 72 * i + 80 * Out(u), far = 20 + 100 * Out(u);
                        if (u > 0 && u < 1) AlchemistPiece(o, FlaskArt.RampOf(i), SkillFxArt.AlcStream + (i + (int)(t * 18) & 3), 64 + 32 * u, Cos(way) * far, 6 + Sin(way) * far, 1, U(u, 0.5f, 1), way + 40);
                        Surge(o, FlaskArt.RampOf(i), t, breaks + 0.09f * i, 0.62f, 164 - 16 * i, 0, 0, true, 0.9f);
                    }
                    Blaze(o, AlchemistTeal, t, breaks, 0.22f);
                    Tide(o, AlchemistTeal, t, breaks, 0.7f, 0.44f, 2);
                    Flare(o, AlchemistTeal, t, breaks, 0.3f, 208, 0, 70, seed, 1, true);
                    Quake(o, t, breaks, 0.3f, 0.12f);
                    break;
                }
                case "bouncing_vial":
                {
                    // Two bellies, two liquids, and the serpent they are both the colour of, let loose to run.
                    Night(o, FxRamp.Night, t, 0, 0.06f, 0.8f, 0.45f, 0.54f);
                    Aura(o, FxRamp.Balm, 304, 0, 8, 0.9f * (1 - U(t, 0.5f, 1.2f)), true, true);
                    AlchemistFigure(o, AlchemistTeal, SkillFxArt.CircleWide, t, 0, 0.14f, 0.76f, 0.45f, 224, turn: 120);
                    float turn = -260 * Out(U(t, 0, 0.9f));
                    AlchemistPiece(o, AlchemistTeal, SkillFxArt.AlcSerpent + ((int)(t * 14) & 3), 112 + 80 * Out(U(t, 0, 0.3f)), 0, 4, U(t, 0, 0.08f), U(t, 0.6f, 1.1f), turn + face, true);
                    for (int k = 0; k < 2; k++)
                    {
                        // Up and down again in two leaps, one liquid over the other.
                        var own = k == 0 ? FxRamp.Balm : FxRamp.Vitriol;
                        float at = 0.1f + 0.06f * k;
                        AlchemistPours(o, own, t, U(t, at, at + 0.14f), U(t, at + 0.2f, at + 0.42f), hx, hy, hx + dx * 74 - dy * 10 * (k * 2 - 1), hy + dy * 60 + dx * 10 * (k * 2 - 1), 34, 40);
                        AlchemistPours(o, own, t, U(t, at + 0.16f, at + 0.3f), U(t, at + 0.36f, at + 0.56f), hx + dx * 74, hy + dy * 60, hx + dx * 140, hy + dy * 116, 24, 32);
                        AlchemistCrown(o, own, t, at + 0.15f, 72, hx + dx * 74, dy * 68 + 2);
                        Surge(o, own, t, 0.1f + 0.14f * k, 0.6f, 150 - 30 * k);
                    }
                    Tide(o, FxRamp.Balm, t, 0.1f, 0.4f, 0.4f, 2);
                    Tide(o, FxRamp.Vitriol, t, 0.34f, 0.44f, 0.32f, 2);
                    Flare(o, AlchemistTeal, t, 0.1f, 0.26f, 176, hx, hy, seed, 1, true);
                    Quake(o, t, 0.1f, 0.16f);
                    break;
                }
                case "sages_elixir": AlchemistSage(c, t, o); break;
                case "grand_transmutation":
                {
                    // Chalk to the floor and the bottle away: the work itself is where it lands (AlchemistOpus).
                    Night(o, FxRamp.Night, t, 0, 0.1f, 0.9f, 0.5f, 0.6f);
                    Aura(o, AlchemistTeal, 256, 0, 4, 0.9f * (1 - U(t, 0.6f, 1.4f)), true, true);
                    AlchemistFigure(o, AlchemistTeal, SkillFxArt.CircleGrand, t, 0, 0.14f, 0.7f, 0.6f, 176, turn: 120);
                    if (In(t, 0.12f, 0.5f)) AlchemistPiece(o, AlchemistTeal, SkillFxArt.AlcStream + ((int)(t * 20) & 3), 104, hx + dx * 44, hy + dy * 44 + 12, 1, U(t, 0.24f, 0.5f), face);
                    for (int i = 0; i < 5; i++)
                    {
                        float way = 90 - 72 * i;
                        Column(o, FlaskArt.RampOf(i), t, 0.04f + 0.03f * i, 0.56f + 0.05f * i, Cos(way) * 74, Sin(way) * 74 - 4, 18, 44, 0.8f, true);
                    }
                    Surge(o, AlchemistTeal, t, 0.12f, 0.66f, 150);
                    Tide(o, AlchemistTeal, t, 0.12f, 0.5f, 0.36f, 2);
                    Flare(o, AlchemistTeal, t, 0.12f, 0.26f, 160, hx, hy, seed, 1, true);
                    Quake(o, t, 0.12f, 0.2f);
                    break;
                }
            }
        }

        // ---- landed ----

        static void AlchemistGrandHit(string skill, in FxContext c, float t, List<FxStamp> o)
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
                {
                    bool high = kind == FlaskArt.Haste || kind == FlaskArt.Guard;
                    AlchemistFigure(o, ramp, kind, t, 0, 0.12f, 0.42f, 0.42f, 2 * R, turn: kind == FlaskArt.Haste ? 200 : kind == FlaskArt.Power ? 0 : 50);
                    AlchemistCrown(o, ramp, t, 0, 2.5f * R, 0, 0, slow: 1.15f);
                    Flare(o, ramp, t, 0, 0.16f, 2.4f * R, 0, 5, seed, 0.9f, true);
                    Surge(o, ramp, t, 0.01f, 0.42f, R * (high ? 2.4f : 1.7f));
                    if (kind == FlaskArt.Heal) Surge(o, ramp, t, 0.16f, 0.5f, R * 1.3f);
                    if (kind == FlaskArt.Power)
                    {
                        // The second beat.
                        Surge(o, ramp, t, 0.26f, 0.4f, R * 1.7f);
                        Flare(o, ramp, t, 0.26f, 0.14f, 2 * R, 0, 6, seed + 1, 0.8f, true);
                    }
                    if (kind == FlaskArt.Haste)
                        for (int i = 0; i < 3; i++)
                        {
                            float u = U(t, 0.05f, 0.6f), way = 120 * i + 260 * Out(u);
                            if (u > 0 && u < 1) AlchemistPiece(o, ramp, SkillFxArt.AlcStream + (i + (int)(t * 20) & 3), R * 1.3f, Cos(way) * R * 0.8f, Sin(way) * R * 0.8f, 1, U(u, 0.55f, 1), way + 82);
                        }
                    if (kind == FlaskArt.Guard)
                        for (int i = 0; i < 6; i++)
                        {
                            float at = 0.05f + 0.03f * i, way = 90 - 60 * i;
                            Column(o, ramp, t, at, 0.44f + 0.03f * i, Cos(way) * R * 0.86f, Sin(way) * R * 0.86f - 3, 14, 30, 0.8f, true);
                        }
                    if (high)
                    {
                        Aura(o, ramp, R * 5, 0, 2, 0.8f * (1 - U(t, 0.2f, 0.8f)), true, true);
                        Tide(o, ramp, t, 0, 0.34f, 0.2f, 2);
                    }
                    Quake(o, t, 0, 0.08f);
                    break;
                }
                case "blast_vial":
                {
                    // The two in it meet: a crown of each, the one through the other, and a ring of white steam. No flame.
                    bool chain = c.Mark > 0;
                    float big = chain ? 0.75f : 1;
                    Aura(o, ramp, R * 4.4f * big, 0, 4, 0.95f * (1 - U(t, 0.2f, 0.7f)), true, true);
                    if (!chain) AlchemistFigure(o, AlchemistTeal, SkillFxArt.CirclePlain, t, 0, 0.08f, 0.3f, 0.4f, 2 * R, turn: 90);
                    AlchemistCrown(o, ramp, t, 0, R * 3.6f * big, 0, -2, slow: 1.2f);
                    AlchemistCrown(o, AlchemistTeal, t, 0.05f, R * 2.4f * big, 0, 2, slow: 1.2f);
                    Flare(o, FxRamp.Holy, t, 0, 0.08f, R * 2.4f * big, 0, 8, seed, 1, true);
                    Flare(o, ramp, t, 0.04f, 0.22f, R * 3.8f * big, 0, 8, seed + 1, 1, true);
                    Surge(o, ramp, t, 0, 0.42f, R * 2.4f * big);
                    Surge(o, AlchemistTeal, t, 0.07f, 0.42f, R * 1.8f * big);
                    if (!chain) Roller(o, FxRamp.Mist, 8, t, 0.08f, 0.7f, R * 0.5f, R * 1.5f, 40, seed, alpha: 0.7f);
                    Quake(o, t, 0, chain ? 0.12f : 0.26f, 0.1f);
                    break;
                }
                case "first_aid":
                {
                    AlchemistFigure(o, ramp, FlaskArt.Heal, t, 0, 0.12f, 0.7f, 0.4f, 72, turn: 60);
                    Column(o, ramp, t, 0, 0.85f, 0, -4, 34, 86, 0.75f, true);
                    AlchemistCrown(o, ramp, t, 0, 88, 0, 0, slow: 1.2f);
                    Aura(o, ramp, 160, 0, 8, 0.9f * (1 - U(t, 0.4f, 1.1f)), true);
                    Surge(o, ramp, t, 0, 0.5f, 62);
                    Surge(o, AlchemistTeal, t, 0.2f, 0.5f, 48);
                    Flare(o, ramp, t, 0, 0.2f, 88, 0, 12, seed, 0.9f, true);
                    break;
                }
                case "catalyst":
                {
                    // That pool boils over.
                    ramp = FlaskArt.RampOf(Math.Clamp((int)c.Mark, 0, FlaskArt.Grand));
                    AlchemistCrown(o, ramp, t, 0, R * 2.6f, 0, 0, slow: 1.4f);
                    AlchemistFigure(o, ramp, Math.Clamp((int)c.Mark, 0, SkillFxArt.CircleGrand), t, 0, 0.1f, 0.5f, 0.4f, 2 * R, turn: 90);
                    Column(o, ramp, t, 0.02f, 0.5f, 0, -4, R * 1.1f, 58, 0.55f, true);
                    Surge(o, ramp, t, 0, 0.44f, R * 1.7f);
                    Flare(o, ramp, t, 0, 0.18f, R * 2.4f, 0, 6, seed, 0.9f, true);
                    break;
                }
                case "bouncing_vial":
                {
                    ramp = c.Mark > 0 ? FxRamp.Balm : FxRamp.Vitriol;
                    AlchemistCrown(o, ramp, t, 0, 64, 0, 0);
                    Aura(o, ramp, 80, 0, Body, 0.85f * (1 - U(t, 0.15f, 0.5f)), true);
                    Surge(o, ramp, t, 0, 0.36f, 32);
                    if (c.Mark > 0) Column(o, ramp, t, 0, 0.36f, 0, -4, 20, 44, 0.6f, true);
                    else Flare(o, ramp, t, 0, 0.14f, 56, 0, Body, seed, 0.9f);
                    break;
                }
                case "grand_transmutation": AlchemistOpus(c, t, o, R); break;
            }
        }

        // ---- the two ultimates ----

        // The sage's elixir. The figure is lit and the old one stands up out of the dark with the flask at the breast; the
        // five liquids run up into it; it is lifted, tipped, and comes down over the drinker as a flood that rolls out over
        // everyone; and what is left falls as rain, each drop some of all five.
        static void AlchemistSage(in FxContext c, float t, List<FxStamp> o)
        {
            const float lifts = 0.62f, pours = 1.0f, falls = 1.18f, thins = 2.5f, end = 3.6f;
            int seed = c.Seed;
            float R = Math.Clamp(c.Radius, 110, 170);
            Night(o, FxRamp.Night, t, 0, 0.12f, 2.3f, 1.1f, 0.72f);
            Aura(o, AlchemistTeal, 416, 0, 26, 0.75f * U(t, 0, 0.3f) * (1 - U(t, thins, end)), true);

            // The first swallow: what they drank is felt at once, well before the scene is over.
            Surge(o, AlchemistTeal, t, 0.06f, 0.7f, R * 1.5f);
            Tide(o, AlchemistTeal, t, 0.06f, 0.5f, 0.3f, 2);
            Flare(o, AlchemistTeal, t, 0.06f, 0.24f, 144, 0, 14, seed, 0.9f, true);

            AlchemistFigure(o, AlchemistTeal, SkillFxArt.CircleWide, t, 0.04f, 0.4f, thins, 0.9f, R * 2, turn: 160, alpha: 0.8f);
            AlchemistFigure(o, AlchemistTeal, SkillFxArt.CircleGrand, t, 0, 0.3f, thins - 0.1f, 0.9f, 176, turn: -140);
            for (int i = 0; i < 5; i++)
            {
                // From each of the five places a stream climbs to the flask.
                var own = FlaskArt.RampOf(i);
                float at = 0.16f + 0.07f * i, way = 90 - 72 * i, x = Cos(way) * 76, y = Sin(way) * 76;
                Column(o, own, t, at, pours + 0.06f * i, x, y - 4, 20, 40, 0.8f, true);
                AlchemistPours(o, own, t, U(t, at + 0.05f, at + 0.24f), U(t, pours - 0.24f + 0.02f * i, pours - 0.04f + 0.02f * i), x, y, 0, t < lifts ? 62 : 132, 22, 40);
                Surge(o, own, t, at, 0.36f, 30, x, y);
            }

            // The hooded one, behind all of it and dim, so that the drinker is plain before it.
            float up = Out(U(t, 0.1f, 0.42f)), gone = U(t, thins - 0.3f, end - 0.3f);
            int pose = t < lifts ? 0 : t < pours ? 1 : 2;
            if (t > 0.1f) AlchemistPiece(o, AlchemistTeal, SkillFxArt.AlcSage + pose, 256, 0, 66 - 50 * (1 - up), 0.3f + 0.7f * up, gone, 0, true, t < pours ? AlchemistDeep : AlchemistFar);
            if (In(t, lifts, pours)) Flare(o, AlchemistTeal, t, lifts, 0.3f, 192, 0, 158, seed + 3, 0.9f, true);
            Tide(o, AlchemistTeal, t, lifts, 0.34f, 0.2f, 1);

            // Poured: a torrent, and then the flood out from where it comes down.
            if (In(t, pours, 2.0f))
            {
                float thin = 1 - U(t, 1.7f, 2.0f);
                Column(o, AlchemistTeal, t, pours + 0.06f, 2.0f, 0, -8, 58 * thin + 8, 190, 0.8f, true);
                for (int i = 0; i < 5; i++)
                {
                    float fall = Frac(t * 2.6f + 0.2f * i);
                    AlchemistPiece(o, FlaskArt.RampOf(i), SkillFxArt.AlcStream + (i + (int)(t * 20) & 3), 64, 7 * (i - 2) * thin, 150 - 146 * fall, Math.Min(1, U(t, pours, falls) + 0.2f) * thin, 0, -90);
                }
            }
            Blaze(o, AlchemistTeal, t, falls, 0.36f);
            Tide(o, AlchemistTeal, t, falls, 1.1f, 0.5f, 2);
            Flare(o, AlchemistTeal, t, falls, 0.4f, 352, 0, 8, seed, 1, true);
            AlchemistCrown(o, AlchemistTeal, t, falls, 288, 0, -4, slow: 2);
            for (int i = 0; i < 5; i++)
            {
                // One ring of each colour, and a crown where each of them goes by.
                var own = FlaskArt.RampOf(i);
                float at = falls + 0.1f * i, way = 72 * i + 50, far = R * (0.55f + 0.08f * i);
                Surge(o, own, t, at, 0.95f, R * 1.7f - 8 * i);
                AlchemistCrown(o, own, t, at + 0.2f, 104, Cos(way) * far, Sin(way) * far * 0.85f, slow: 1.5f);
            }
            Roller(o, AlchemistTeal, 12, t, falls, 1.1f, 24, R * 1.3f, 64, seed, alpha: 0.6f);
            Quake(o, t, falls, 0.7f, 0.16f);
            Quake(o, t, falls + 0.18f, 0.3f, 0.14f);

            // The rain, and the floor still shining with it.
            Tide(o, FxRamp.Balm, t, 1.9f, 0.9f, 0.24f, 2);
            Surge(o, FxRamp.Balm, t, 1.9f, 0.9f, R * 1.4f);
            for (int i = 0; i < 26; i++)
            {
                float at = 1.6f + 0.055f * i, u = U(t, at, at + 0.42f), x = R * 1.7f * (Rnd(seed, i, 941) - 0.5f) * 1.5f, y = R * 1.5f * (Rnd(seed, i, 942) - 0.5f);
                var own = FlaskArt.RampOf(i % 5);
                if (u > 0 && u < 0.7f) Put(o, FxShape.Streak, own, 11, 2, x, y + 120 * (1 - u / 0.7f), 0.9f, 90);
                else if (u >= 0.7f && u < 1) Put(o, FxShape.OfAlchemist, own, 9, SkillFxArt.AlcBubble + 3, x, y, 1 - (u - 0.7f) * 2.4f, 0, true);
            }
            Drift(o, AlchemistTeal, SkillFxArt.Motes, t, 1.4f, end, R * 2.6f, 44, 0, Body);
        }

        // The great transmutation. The figure draws itself where the bottle broke; its five places are lit one after
        // another and their liquids run in to the middle; the serpent closes round the work, and turns; the stone rises
        // out of it whole, stands, and is spent: one blow of light, and the floor is what it will be for ten seconds.
        static void AlchemistOpus(in FxContext c, float t, List<FxStamp> o, float R)
        {
            const float lights = 0.34f, each = 0.13f, rises = 1.05f, spent = 1.62f, thins = 2.6f, end = 3.5f;
            int seed = c.Seed;
            Night(o, FxRamp.Night, t, 0, 0.12f, 2.2f, 1, 0.7f);
            Aura(o, AlchemistTeal, R * 4.2f, 0, 0, (t < spent ? 0.5f + 0.4f * U(t, lights, rises) : 1) * (1 - U(t, thins, end)), true, true);

            // The bottle breaks.
            AlchemistCrown(o, AlchemistTeal, t, 0, R * 2.2f, 0, 0, slow: 1.4f);
            Flare(o, AlchemistTeal, t, 0, 0.24f, R * 2.4f, 0, 6, seed, 1, true);
            Surge(o, AlchemistTeal, t, 0, 0.6f, R * 1.7f);
            Tide(o, AlchemistTeal, t, 0, 0.4f, 0.32f, 2);
            Quake(o, t, 0, 0.3f, 0.1f);

            AlchemistFigure(o, AlchemistTeal, SkillFxArt.CircleGrand, t, 0.04f, 0.3f, thins, 0.8f, R * 2, turn: 144);
            AlchemistFigure(o, AlchemistTeal, SkillFxArt.CircleWide, t, 0.2f, 0.4f, thins - 0.2f, 0.8f, R * 2.7f, turn: -120, alpha: 0.7f);
            for (int i = 0; i < 5; i++)
            {
                var own = FlaskArt.RampOf(i);
                float at = lights + each * i, way = 90 - 72 * i, x = Cos(way) * R * 0.84f, y = Sin(way) * R * 0.84f;
                Column(o, own, t, at, spent + 0.1f, x, y - 5, 28, 76, 0.85f, true);
                AlchemistFigure(o, own, i, t, at, 0.1f, thins + 0.06f * i, 0.6f, 48, x, y, 90);
                AlchemistCrown(o, own, t, at, 72, x, y);
                Surge(o, own, t, at, 0.44f, 48, x, y);
                AlchemistPours(o, own, t, U(t, at + 0.08f, at + 0.26f), U(t, spent - 0.2f, spent), x, y, 0, 8, 26, 40);
                Tide(o, own, t, at, 0.2f, 0.14f, 1);
                // Spent, they leap once more all together.
                AlchemistCrown(o, own, t, spent + 0.06f + 0.03f * i, 104, x, y, slow: 1.5f);
            }

            // The serpent comes round and has its tail as the last of them is lit.
            float shut = Out(U(t, 0.8f, rises));
            if (t > 0.8f)
                AlchemistPiece(o, AlchemistTeal, SkillFxArt.AlcSerpent + ((int)(t * 12) & 3), R * (3.3f - 0.75f * shut), 0, 0, U(t, 0.8f, 0.95f), U(t, thins - 0.1f, end - 0.1f), -(140 * (1 - shut) + 60 * (t - rises)), true, t < spent ? AlchemistFar : 0xFFFFFFu);
            Quake(o, t, rises, 0.3f, 0.1f);
            Surge(o, AlchemistTeal, t, rises, 0.5f, R * 1.9f);

            // The stone.
            if (In(t, rises, spent + 0.12f))
            {
                float u = Out(U(t, rises, rises + 0.34f));
                Aura(o, FxRamp.Holy, 128 * u, 0, 40 * u + 10, 0.5f * u, true);
                AlchemistPiece(o, AlchemistTeal, SkillFxArt.AlcStone + ((int)(t * 14) & 3), 32 + 40 * u, 0, 6 + 46 * u, 0.4f + 0.6f * u, U(t, spent, spent + 0.12f));
                for (int i = 0; i < 5; i++) Put(o, FxShape.Dot, FlaskArt.RampOf(i), 4, 3, Cos(72 * i + 420 * t) * 38 * u, 6 + 46 * u + Sin(72 * i + 420 * t) * 13 * u, 1, 0, Sin(72 * i + 420 * t) > 0);
            }
            Blaze(o, AlchemistTeal, t, spent, 0.36f);
            Tide(o, AlchemistTeal, t, spent, 1, 0.5f, 2);
            Flare(o, AlchemistTeal, t, spent, 0.42f, R * 4.2f, 0, 14, seed + 1, 1, true);
            Column(o, AlchemistTeal, t, spent, spent + 0.7f, 0, -10, 84, 210, 0.7f, true);
            Surge(o, AlchemistTeal, t, spent, 0.9f, R * 2.9f);
            for (int i = 0; i < 5; i++) Surge(o, FlaskArt.RampOf(i), t, spent + 0.08f + 0.09f * i, 0.8f, R * (2.4f - 0.2f * i));
            Roller(o, AlchemistTeal, 12, t, spent, 1, R * 0.6f, R * 1.9f, 64, seed, alpha: 0.55f);
            Quake(o, t, spent, 0.75f, 0.16f);
            Quake(o, t, spent + 0.17f, 0.35f, 0.14f);
            Spray(o, AlchemistTeal, SkillFxArt.Shards, t, spent, 0.7f, R * 4, 0, 20, seed);
            Tide(o, AlchemistTeal, t, 2.3f, 0.6f, 0.2f, 2);
            Drift(o, AlchemistTeal, SkillFxArt.Motes, t, 1.5f, end, R * 2.6f, 44, 0, Body);
        }
    }
}
