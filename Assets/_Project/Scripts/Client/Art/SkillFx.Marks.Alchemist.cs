using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What moves about an alchemist's things while they are there (WorldView.Shown.Alchemist.cs), a beat at a time: drops
    // shaken off a bottle in the air, what rises from each kind of pool, two pools' colours turning about each other, the
    // burst of a mixing, and the marks at the feet of whoever has drunk of one. Few pieces each, for many lie at once.
    static partial class SkillFx
    {
        public const string MarkFlight = "mark_flask_flight", MarkPool = "mark_flask_pool", MarkSeam = "mark_flask_seam", MarkMixed = "mark_flask_mixed", MarkSoaked = "mark_flask_soaked";

        static bool IsFlaskMark(string skill) => skill.StartsWith("mark_flask_", StringComparison.Ordinal);

        // How high a thrown bottle is over the floor, `high` its bow's height in the same measure: out of a hand, not off the ground.
        public static float FlightHeight(float u, float high) => high * (0.35f * (1 - u) + 4 * 0.85f * u * (1 - u));

        static int AlchemistGlyphOf(int kind) => kind == FlaskArt.Heal ? SkillFxArt.GlyphCross : kind == FlaskArt.Power ? SkillFxArt.GlyphPeak : kind == FlaskArt.Haste ? SkillFxArt.GlyphWing : kind == FlaskArt.Guard ? SkillFxArt.GlyphCell : kind == FlaskArt.Acid ? SkillFxArt.GlyphDrop : SkillFxArt.GlyphStar;

        static void AlchemistGlyph(List<FxStamp> o, FxRamp ramp, int glyph, float x, float y, float alpha = 1, bool ground = false) =>
            Put(o, FxShape.OfAlchemist, ramp, 11, SkillFxArt.AlcGlyph + glyph, x, y, alpha, 0, ground);

        static float FlaskMark(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            int seed = c.Seed, kind = (int)c.Mark;
            float R = c.Radius;
            switch (skill)
            {
                case MarkFlight:
                {
                    // Drops shaken off along its way, each falling from where it left the bottle.
                    float span = Math.Max(0.1f, c.Span), dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
                    for (int i = 0; i < 9; i++)
                    {
                        float u = (i + 0.6f) / 9.5f, at = u * span, life = 0.3f + 0.12f * Rnd(seed, i, 901);
                        if (!In(t, at, at + life)) continue;
                        float gone = (t - at) / life, high = FlightHeight(u, c.Lift), up = Math.Max(0, high * (1 - gone * gone));
                        Put(o, FxShape.Dot, c.Main, i % 3 == 0 ? 3 : 2, gone < 0.5f ? 2 : 1, dx * c.Length * u + 5 * (Rnd(seed, i, 902) - 0.5f), dy * c.Length * u + up, 1 - 0.6f * gone);
                    }
                    // The glass catching the light twice as it turns.
                    for (int k = 0; k < 2; k++)
                    {
                        float at = span * (0.28f + 0.4f * k), u = t / span;
                        if (In(t, at, at + 0.07f)) Put(o, FxShape.Glint, FxRamp.Elixir, 7, k + 1, dx * c.Length * u + 2, dy * c.Length * u + FlightHeight(u, c.Lift) + 3, 1);
                    }
                    return span + 0.36f;
                }
                case MarkPool:
                {
                    int value = (int)c.Length;
                    float reach = R * 0.72f;
                    switch (kind)
                    {
                        case FlaskArt.Acid:
                            // Blisters swell and burst, and it smokes a little.
                            for (int i = 0; i < 4; i++)
                            {
                                float at = 0.04f + 0.22f * i, u = U(t, at, at + 0.3f), way = 360 * Rnd(seed, i, 903), far = reach * (float)Math.Sqrt(Rnd(seed, i, 904));
                                if (u <= 0 || u >= 1) continue;
                                Put(o, FxShape.OfAlchemist, c.Main, 5 + 2 * (u < 0.3f ? 0 : u < 0.6f ? 1 : 2), SkillFxArt.AlcBubble + (u > 0.8f ? 3 : i % 3), Cos(way) * far, Sin(way) * far, 0.9f, 0, true);
                            }
                            Float(o, FxShape.Dot, c.Main, 2, 2, 3, t, 0.1f, 0.9f, reach, 12, seed, 0, 0, 0.8f);
                            break;
                        case FlaskArt.Heal:
                            // Small crosses and beads, slowly up.
                            for (int i = 0; i < 2; i++)
                            {
                                float at = 0.42f * i, u = U(t, at, at + 0.56f), way = 360 * Rnd(seed, i, 905), far = reach * (0.3f + 0.6f * Rnd(seed, i, 906));
                                if (u > 0 && u < 1) AlchemistGlyph(o, c.Main, SkillFxArt.GlyphCross, Cos(way) * far, Sin(way) * far * 0.8f + 14 * u, 0.85f * (1 - u * u));
                            }
                            Float(o, FxShape.Dot, c.Main, 2, 3, 4, t, 0, 1, reach, 15, seed, 0, 0, 0.9f);
                            break;
                        case FlaskArt.Power:
                            // Sparks go straight up, in two beats.
                            for (int i = 0; i < 6; i++)
                            {
                                float at = (i < 3 ? 0.02f : 0.5f) + 0.04f * (i % 3), u = U(t, at, at + 0.36f), way = 120 * i + 90 * Rnd(seed, i, 907), far = reach * (0.35f + 0.6f * Rnd(seed, i, 908));
                                if (u > 0 && u < 1) Put(o, FxShape.Streak, c.Main, 7, 2, Cos(way) * far, Sin(way) * far * 0.8f + 22 * Out(u), 0.9f * (1 - u), 90);
                            }
                            break;
                        case FlaskArt.Haste:
                            // Streaks running round it, the way the pool turns.
                            for (int i = 0; i < 4; i++)
                            {
                                float at = 0.22f * i, u = U(t, at, at + 0.34f), way = 90 * i + 60 * Rnd(seed, i, 909) + 110 * u, far = reach * (0.55f + 0.5f * Rnd(seed, i, 910));
                                if (u > 0 && u < 1) Put(o, FxShape.Streak, c.Main, 9, 2, Cos(way) * far, Sin(way) * far + 3, 0.95f * (1 - Math.Abs(2 * u - 1)), way + 90);
                            }
                            break;
                        case FlaskArt.Guard:
                            // A cell comes up out of the comb, stands a moment, sinks.
                            for (int i = 0; i < 2; i++)
                            {
                                float at = 0.46f * i, u = U(t, at, at + 0.5f), way = 60 * (int)(6 * Rnd(seed, i, 911)), far = reach * 0.6f;
                                if (u > 0 && u < 1) AlchemistGlyph(o, c.Main, SkillFxArt.GlyphCell, Cos(way) * far, Sin(way) * far + 8 * Sin(180 * u), 0.9f * Sin(180 * u));
                            }
                            Float(o, FxShape.Dot, c.Main, 2, 3, 2, t, 0.1f, 0.9f, reach, 8, seed, 0, 0, 0.8f);
                            break;
                        default:
                            // One light after another round the five places, each in its own colour.
                            for (int i = 0; i < 5; i++)
                            {
                                float at = 0.18f * i, u = U(t, at, at + 0.4f), way = 90 - 72 * i;
                                if (u <= 0 || u >= 1) continue;
                                var own = FlaskArt.RampOf(i);
                                float x = Cos(way) * R * 0.8f, y = Sin(way) * R * 0.8f;
                                AlchemistGlyph(o, own, AlchemistGlyphOf(i), x, y + 16 * Out(u), 1 - u * u);
                                Put(o, FxShape.Dot, own, 3, 3, x + 5, y + 26 * u, 1 - u);
                                Put(o, FxShape.Dot, own, 2, 3, x - 6, y + 20 * u, 1 - u);
                            }
                            break;
                    }
                    if ((value & 2) != 0)
                        // Boiling over: many bubbles, and steam off it.
                        for (int i = 0; i < 7; i++)
                        {
                            float at = 0.12f * i, u = U(t, at, at + 0.26f), way = 137 * i + 40 * Rnd(seed, i, 912), far = reach * (float)Math.Sqrt((i + 0.5f) / 7);
                            if (u <= 0 || u >= 1) continue;
                            Put(o, FxShape.OfAlchemist, c.Main, u < 0.5f ? 7 : 9, SkillFxArt.AlcBubble + (u > 0.8f ? 3 : i % 3), Cos(way) * far, Sin(way) * far + 7 * u, 1, 0, true);
                            if (i % 3 == 0) Put(o, FxShape.Smoke, FxRamp.Mist, 9, 1 + (int)(2 * u), Cos(way) * far, Sin(way) * far + 10 + 14 * u, 0.4f * (1 - u));
                        }
                    return MarkSeconds;
                }
                case MarkSeam:
                {
                    // A drop of each, three times over, chasing one another round the middle; a full turn is a beat, so it goes on unbroken.
                    var other = FlaskArt.RampOf(kind);
                    float face = c.Dir * Deg, wide = Math.Max(5, R * 0.7f);
                    for (int i = 0; i < 6; i++)
                    {
                        float way = face + 60 * i + 360 * t, own = wide * (0.8f + 0.2f * Sin(360 * t + 120 * (i / 2)));
                        Put(o, FxShape.Dot, i % 2 == 0 ? c.Main : other, i < 2 ? 4 : 3, 2, Cos(way) * own, Sin(way) * own, 0.95f, 0, true);
                        Put(o, FxShape.Dot, i % 2 == 0 ? c.Main : other, 2, 1, Cos(way - 18) * own, Sin(way - 18) * own, 0.8f, 0, true);
                    }
                    Put(o, FxShape.Glint, FxRamp.Elixir, 7, t < 0.5f ? 1 : 2, 0, 0, 0.6f + 0.3f * Sin(720 * t), 0, true);
                    return MarkSeconds;
                }
                case MarkMixed:
                {
                    // Two liquids drawn to one place, turning into each other, and what comes of it goes up.
                    FxRamp one = FlaskArt.RampOf(kind >> 3), other = FlaskArt.RampOf(kind & 7);
                    int size = SkillFxArt.Wide(Math.Max(40, R * 2.6f));
                    for (int k = 0; k < 4; k++)
                    {
                        float u = U(t, 0, 0.12f), way = 90 * k + 200 * u, far = R * 1.15f * (1 - 0.8f * u);
                        if (t < 0.12f) AlchemistPiece(o, k % 2 == 0 ? one : other, SkillFxArt.AlcStream + (k & 3), Math.Max(24, R * 1.1f), Cos(way) * far, Sin(way) * far, 1, 0, way + 235);
                    }
                    if (t < 0.06f) Put(o, FxShape.Glint, FxRamp.Elixir, 11, 2, 0, 2, 1);
                    AlchemistFigure(o, one, SkillFxArt.CirclePlain, t, 0, 0.1f, 0.3f, 0.26f, R * 2.1f, 0, 0, 30);
                    AlchemistCrown(o, one, t, 0.09f, size, 0, 0);
                    AlchemistCrown(o, other, t, 0.15f, size * 0.62f, 0, 2);
                    Flare(o, FxRamp.Elixir, t, 0.09f, 0.14f, R * 2, 0, 4, seed, 0.8f);
                    Surge(o, one, t, 0.09f, 0.36f, R * 1.5f);
                    Surge(o, other, t, 0.16f, 0.36f, R * 1.15f);
                    // One of several in the same place (Length) throws fewer drops.
                    int drops = c.Length > 0 ? 3 : 8;
                    AlchemistDrops(o, one, drops, t, 0.1f, 0.46f, 3, R * 1.4f, seed, 0, 2, 16);
                    AlchemistDrops(o, other, drops, t, 0.13f, 0.46f, 3, R * 1.4f, seed + 5, 0, 2, 20);
                    return 0.72f;
                }
                default:
                {
                    // One mark to each thing they have had, in a row before the feet, and a drop running up them.
                    int bits = kind, count = 0, i = 0;
                    for (int b = 0; b < 4; b++) if ((bits & 1 << b) != 0) count++;
                    for (int b = 0; b < 4; b++)
                    {
                        if ((bits & 1 << b) == 0) continue;
                        int of = b == 0 ? FlaskArt.Power : b == 1 ? FlaskArt.Haste : b == 2 ? FlaskArt.Guard : FlaskArt.Heal;
                        float x = (i - (count - 1) / 2f) * 10, beat = Sin(360 * (t - 0.25f * i));
                        AlchemistGlyph(o, FlaskArt.RampOf(of), AlchemistGlyphOf(of), x, -8 + 1.2f * beat + 0.25f * Math.Abs(x) * 0.6f, 0.8f + 0.2f * beat, true);
                        float u = U(t, 0.2f * i, 0.2f * i + 0.6f);
                        if (u > 0 && u < 1) Put(o, FxShape.Dot, FlaskArt.RampOf(of), 2, 3, x * 0.7f + (i % 2 == 0 ? -4 : 4), -2 + 18 * u, 0.9f * (1 - u));
                        i++;
                    }
                    return MarkSeconds;
                }
            }
        }
    }
}
