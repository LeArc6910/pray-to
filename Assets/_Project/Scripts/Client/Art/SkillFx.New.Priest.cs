using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The priest's reworked effects (Docs/PlayerMotion.md 4): light that comes down from above and does not strike but
    // settles. Rings within rings, a halo of twelve even rays, white feathers sinking; slow, and everything is rung
    // twice. The higher the skill, the more of heaven is seen: a halo, then a pillar, then wings, and for the two great
    // prayers the sky itself. The times are the motions' (HeroArt.Skills.Priest.cs).
    static partial class SkillFx
    {
        static partial void PriestNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = PriestCast(skill, c, t, o); break;
                case FxProgram.Hit: life = PriestHit(skill, c, t, o); break;
                case FxProgram.Shot: life = PriestShot(skill, c, t, o); break;
                case FxProgram.Loop: life = PriestLoop(skill, c, t, o); break;
                case FxProgram.Chain: life = PriestLink(skill, c, t, o); break;
            }
        }

        // ---- What it is all made of ----

        // The second stroke of the bell comes this long after the first.
        const float Again = 0.18f;

        // Up and down again: nought at both ends, one from a to b.
        static float PriestSwell(float t, float from, float a, float b, float to) => Math.Min(U(t, from, a), 1 - U(t, b, to));

        // A bell rung twice: a ring, and a thinner one after it that goes a little further.
        static void PriestToll(List<FxStamp> o, FxRamp first, FxRamp second, float t, float from, float R, float cx = 0, float cy = 0, float life = 0.45f, bool ground = true, int thick = 2)
        {
            Ring(o, first, t, from, R, thick, life * 0.6f, life, cx, cy, ground);
            Ring(o, second, t, from + Again, R * 1.12f, Math.Max(1, thick - 1), life * 0.7f, life * 1.1f, cx, cy, ground);
        }

        // A halo: a ring and even rays standing off it, turning slowly all together.
        static void PriestHalo(List<FxStamp> o, float x, float y, float R, float turn, float alpha, int rays = 12, bool ground = false, FxRamp ramp = FxRamp.Gold, float reach = 0.42f)
        {
            if (alpha <= 0.03f || R < 2) return;
            Put(o, FxShape.Edge, ramp, SkillFxArt.Even(2 * R), R > 26 ? 2 : 1, x, y, alpha, 0, ground);
            if (rays == 0) return;
            float length = Math.Max(3, R * reach);
            for (int i = 0; i < rays; i++)
            {
                // Every third ray the longer.
                float a = turn + i * 360f / rays, own = length * (i % 3 == 0 ? 1.45f : 1), far = R + 2 + own / 2;
                Put(o, FxShape.Streak, i % 3 == 0 ? FxRamp.Holy : ramp, (int)Math.Round(own), R > 26 && i % 3 == 0 ? 2 : 1, x + Cos(a) * far, y + Sin(a) * far, alpha * 0.9f, a, ground);
            }
        }

        // One wing, behind whoever wears it (the floor's layer, so the body and what it fights stay in sight): an arm out
        // from the shoulder and feathers hung along it, short and drooping by the body, long and reaching at the tip, and
        // on a big one a second, shorter row over their roots. open: 0 folded down along the side, 1 spread. side is 1 for
        // the right one; top is where the last feather points, bottom where the first does.
        static void PriestWing(List<FxStamp> o, float x, float y, int side, float open, float span, float alpha, int feathers, float top, float bottom)
        {
            if (alpha <= 0.03f) return;
            float arm = -62 + (top + 6 + 62) * open, reach = span * (0.24f + 0.2f * open);
            for (int row = 0; row < (span >= 34 ? 2 : 1); row++)
            {
                int count = row == 0 ? feathers : feathers - 2;
                for (int i = 0; i < count; i++)
                {
                    float f = count < 2 ? 1 : i / (float)(count - 1), spread = bottom + (top - bottom) * (float)Math.Pow(f, 0.8), a = -82 + (spread + 82) * open;
                    float length = span * (row == 0 ? 0.36f + 0.28f * f : 0.24f + 0.12f * f), at = reach * (row == 0 ? f : 0.1f + 0.8f * f);
                    float angle = side > 0 ? a : 180 - a, root = side > 0 ? arm : 180 - arm;
                    Put(o, FxShape.Quill, Holy, Math.Max(6, SkillFxArt.Even(length)), 1, x + Cos(root) * at + Cos(angle) * length / 2, y + Sin(root) * at + Sin(angle) * length / 2, alpha, angle, true);
                }
            }
        }

        static void PriestWings(List<FxStamp> o, float y, float open, float span, float alpha, int feathers, float apart = 3, float top = 62, float bottom = -38, float x = 0)
        {
            PriestWing(o, x - apart, y, -1, open, span, alpha, feathers, top, bottom);
            PriestWing(o, x + apart, y, 1, open, span, alpha, feathers, top, bottom);
        }

        // Feathers sinking: each from its own height, rocking from side to side as it falls, lying a moment and gone.
        static void PriestFeathers(List<FxStamp> o, int count, float t, float from, float to, float radius, float high, int seed, float cx = 0, float cy = 0, int size = 10)
        {
            if (!In(t, from, to)) return;
            float span = to - from;
            for (int i = 0; i < count; i++)
            {
                float start = from + span * 0.4f * Rnd(seed, i, 611), u = (t - start) / (span * 0.6f);
                if (u < 0 || u >= 1) continue;
                float turn = Rnd(seed, i, 612) * 360, far = radius * (float)Math.Sqrt(Rnd(seed, i, 613)), rock = (float)Math.Sin(u * 7 + i * 1.7f);
                float x = cx + Cos(turn) * far + rock * 5, y = cy + Sin(turn) * far * 0.6f + high * (1 - u) * (0.7f + 0.3f * Rnd(seed, i, 614));
                Put(o, FxShape.Quill, Holy, Math.Max(6, SkillFxArt.Even(size * (0.8f + 0.4f * Rnd(seed, i, 615)))), 1, x, y, Math.Min(1, 4 * u) * Math.Min(1, 3 * (1 - u)), -20 + rock * 34 + (i % 2 == 0 ? 0 : 180));
            }
        }

        // A shaft of light come down from above: its foot goes down to the floor as it opens, it narrows to a thread and
        // goes back up from below as it ends. A bright core in a soft outside.
        static void PriestShaft(List<FxStamp> o, FxRamp ramp, float t, float from, float hold, float x, float y, float high, int thick, float alpha = 1, bool core = true, bool ground = true)
        {
            const float drop = 0.09f, lift = 0.24f;
            if (!In(t, from, from + drop + hold + lift)) return;
            float down = U(t, from, from + drop), end = U(t, from + drop + hold, from + drop + hold + lift);
            float foot = high * (1 - down * down) + high * 0.55f * end * end, width = thick * (0.45f + 0.55f * down) * (1 - 0.85f * end);
            int pieces = Math.Max(1, (int)Math.Ceiling((high - foot) / 32)), wide = Math.Max(1, Math.Min(48, (int)Math.Round(width)));
            for (int i = 0; i < pieces; i++)
            {
                float at = foot + 16 + i * 32, dim = alpha * (1 - 0.75f * Math.Min(1, (at + 8) / (high + 24))) * (1 - 0.5f * end);
                Put(o, FxShape.Beam, ramp, wide, ((int)(t * 16) + i) & 3, x, y + at, dim * (wide > 8 ? 0.62f : 0.9f), 90, ground);
                if (core && wide > 4) Put(o, FxShape.Beam, Holy, Math.Max(1, wide / 3), ((int)(t * 16) + i) & 3, x, y + at, dim, 90, ground);
            }
        }

        // Where light lands: a star, a ring on the floor, motes going back up.
        static void PriestLanding(List<FxStamp> o, float t, float from, float x, float y, float R, int motes, int seed, FxRamp ramp = FxRamp.Gold)
        {
            if (In(t, from, from + 0.2f)) Put(o, FxShape.Glint, Holy, SkillFxArt.Even(R * 0.7f * (1 - U(t, from + 0.05f, from + 0.2f))) + 5, 1, x, y + 3, 1 - U(t, from + 0.1f, from + 0.2f));
            Ring(o, ramp, t, from, R, 2, 0.2f, 0.4f, x, y, true);
            Float(o, FxShape.Dot, Holy, 1, 3, motes, t, from, from + 0.7f, R * 0.8f, 20, seed, x, y);
        }

        // Someone made whole: the light sets on them, a ring climbs the body, and small green crosses go up with it.
        static void PriestMend(List<FxStamp> o, float t, float from, int seed, float life, float R, int plus, int motes)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, fade = 1 - U(u, 0.55f, 1);
            Put(o, FxShape.Glow, FxRamp.Heal, SkillFxArt.Even(R * 2.2f), 0, 0, 0, 0.4f * fade * U(u, 0, 0.1f), 0, true);
            // The ring climbing from the feet to over the head, narrower as it goes.
            if (u < 0.6f)
            {
                float k = u / 0.6f;
                Put(o, FxShape.Edge, k < 0.5f ? FxRamp.Heal : FxRamp.Holy, SkillFxArt.Even(R * (1.7f - 0.7f * k)), 1, 0, 24 * Out(k), 1 - 0.7f * k);
            }
            Float(o, FxShape.Plus, FxRamp.Heal, 5, 0, plus, t, from + 0.03f, from + life, R * 0.8f, 24, seed, 0, 4);
            Float(o, FxShape.Dot, Holy, 1, 3, motes, t, from, from + life, R, 28, seed + 5, 0, 2);
            FxLayers.Light(o, FxRamp.Heal, R * 2.4f, 0.55f * fade, 0, 6);
        }

        // ---- Where it is used ----

        static float PriestCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            // The staff's stone, held out ahead.
            float sx = dx * 15, sy = Body + 4 + dy * 12;
            int seed = c.Seed;
            switch (skill)
            {
                // 1: a small halo opens at the stone and the arrow goes out through it.
                case "holy_bolt":
                {
                    if (In(t, 0, 0.4f))
                    {
                        float u = U(t, 0, 0.4f);
                        PriestHalo(o, sx, sy, 4 + 5 * Out(u), 40 * u, 1 - U(u, 0.4f, 1), 6, false, FxRamp.Gold, 0.5f);
                    }
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Holy, t < 0.05f ? 13 : 9, 2, sx, sy);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 1, 3, 5, t, 0.03f, 0.4f, 4, 16, seed, 0, 6, sx, sy, false, 130, face);
                    PriestFeathers(o, 2, t, 0.08f, 0.66f, 7, 6, seed, sx, sy - 6, 8);
                    if (In(t, 0, 0.22f)) FxLayers.Light(o, FxRamp.Gold, 26, 0.7f * (1 - U(t, 0.06f, 0.22f)), sx, sy);
                    return 0.66f;
                }
                // 3: light welling up in the open palm and lifted off it.
                case "heal":
                {
                    float px = dx * 10 - dy * 3, py = Body + dy * 8 + 2 + 7 * Out(U(t, 0.14f, 0.34f));
                    Gather(o, FxRamp.Heal, t, 0.12f, 16, 6, seed, px, py);
                    if (In(t, 0.04f, 0.44f))
                    {
                        float u = U(t, 0.04f, 0.44f);
                        Put(o, FxShape.Glint, Holy, ((int)(t * 14) & 1) == 0 ? 7 : 5, 1, px, py, 1 - U(u, 0.75f, 1));
                        Put(o, FxShape.Edge, FxRamp.Heal, SkillFxArt.Even(8 + 6 * u), 1, px, py, 1 - u);
                    }
                    if (In(t, 0.34f, 0.5f)) Put(o, FxShape.Glint, Holy, t < 0.4f ? 13 : 7, 1, px, py + 2);
                    Fly(o, FxShape.Plus, FxRamp.Heal, 3, 0, 5, t, 0.36f, 0.4f, 2, 14, seed, 0, 10, px, py);
                    PriestToll(o, FxRamp.Heal, Holy, t, 0.02f, 14);
                    if (In(t, 0, 0.6f)) FxLayers.Light(o, FxRamp.Heal, 30, 0.6f * PriestSwell(t, 0, 0.12f, 0.36f, 0.6f), px, py);
                    return 0.82f;
                }
                // 5: a halo opened over the head of the one who asks, and what it gives let down over everyone in reach.
                case "blessing":
                {
                    float u = U(t, 0.02f, 0.85f), over = 34;
                    PriestHalo(o, 0, over, 6 + 5 * Out(U(t, 0.02f, 0.3f)), 45 * u, PriestSwell(t, 0.02f, 0.08f, 0.55f, 0.85f), 12, false, FxRamp.Gold, 0.45f);
                    PriestToll(o, FxRamp.Gold, Holy, t, 0.05f, R / 1.12f, 0, 0, 0.6f);
                    // Sparks let down from it on all sides, falling to the floor at the rim.
                    for (int i = 0; i < 10; i++)
                    {
                        float from = 0.1f + (i % 2) * Again, k = U(t, from, from + 0.5f);
                        if (k <= 0 || k >= 1) continue;
                        float a = i * 36 + 12 * Rnd(seed, i, 621), far = R * 0.78f * Out(k);
                        Put(o, i % 2 == 0 ? FxShape.Glint : FxShape.Dot, FxRamp.Gold, i % 2 == 0 ? 5 : 2, i % 2 == 0 ? 0 : 3, Cos(a) * far, Sin(a) * far + over * (1 - k * k), 1 - U(k, 0.75f, 1));
                    }
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, FxRamp.Gold, 60, 0.6f * PriestSwell(t, 0, 0.08f, 0.3f, 0.7f), 0, 16);
                    return 0.92f;
                }
                // 8: the palms part and two arcs of light go round and meet, as the hands close.
                case "holy_shield":
                {
                    const float shut = 0.28f;
                    if (In(t, 0, shut + 0.05f))
                    {
                        float u = U(t, 0, shut);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float a = 90 + side * (170 - 150 * u * u);
                            Put(o, FxShape.Moon, side < 0 ? FxRamp.Gold : Holy, 15, ((int)Math.Round(60 + 60 * u) / 10) * 10, Cos(a) * (6 * (1 - u)), Body + Sin(a) * (4 * (1 - u)), 0.5f + 0.5f * u, a);
                            Put(o, FxShape.Glint, Holy, 5, 0, Cos(a) * 16, Body + Sin(a) * 15);
                        }
                    }
                    PriestToll(o, FxRamp.Gold, Holy, t, shut, 17, 0, Body, 0.36f, false);
                    if (In(t, shut, shut + 0.14f)) Put(o, FxShape.Glint, Holy, t < shut + 0.06f ? 17 : 9, 1, 0, Body + 14);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 1, 3, 8, t, shut, 0.4f, 14, 25, seed, 0, 8, 0, Body);
                    if (In(t, 0, 0.6f)) FxLayers.Light(o, Holy, 34, 0.6f * PriestSwell(t, 0, 0.2f, 0.34f, 0.6f), 0, Body);
                    return 0.82f;
                }
                // 11: water of light cast round in an arc from the staff's head; where it falls it rings, and the dirt it
                // finds comes off and goes out.
                case "purify":
                {
                    float swing = U(t, 0.05f, 0.31f), at = face + 62 - 134 * swing;
                    Sweep(o, Holy, t, 0.05f, 0.4f, 24, 134, 0, Body + 2, face - 5, true, 0.85f);
                    if (In(t, 0.03f, 0.36f)) Put(o, FxShape.Glint, Holy, 9, 2, Cos(at) * 21, Body + 4 + Sin(at) * 17);
                    // The drops, thrown as the head goes by, each landing in its own ring.
                    for (int i = 0; i < 13; i++)
                    {
                        float f = (i + 0.5f) / 13, a = face + 80 - 160 * f + 10 * (Rnd(seed, i, 631) - 0.5f), from = 0.07f + 0.24f * f, k = U(t, from, from + 0.3f);
                        float far = R * (0.38f + 0.55f * Rnd(seed, i, 632)), x = Cos(a) * far, y = Sin(a) * far;
                        if (k > 0 && k < 1) Put(o, FxShape.Dot, i % 3 == 0 ? FxRamp.Heal : Holy, 2, 3, 12 * Cos(a) * (1 - k) + x * k, y * k + (Body + 6) * (1 - k) + 18 * Sin(180 * k), 1);
                        else if (k >= 1) Ring(o, i % 3 == 0 ? FxRamp.Heal : Holy, t, from + 0.3f, 5 + 3 * Rnd(seed, i, 633), 1, 0.2f, 0.3f, x, y, true);
                    }
                    // What it washes off them.
                    Fly(o, FxShape.Dot, FxRamp.Night, 2, 1, 7, t, 0.16f, 0.4f, 6, 20, seed + 3, 0, 14, 0, Body);
                    PriestToll(o, Holy, FxRamp.Heal, t, 0.3f, R / 1.12f, 0, 0, 0.55f);
                    if (In(t, 0.02f, 0.7f)) FxLayers.Light(o, Holy, 60, 0.7f * PriestSwell(t, 0.02f, 0.2f, 0.35f, 0.7f), Cos(at) * 12, Body + Sin(at) * 10);
                    return 1.08f;
                }
                // 15: the staff's foot rings on the floor; the spring itself opens where it was aimed (Hit).
                case "holy_spring":
                {
                    const float struck = 0.07f;
                    float fx = dx * 9 - dy * -4, fy = dy * 9 - dx * 4;
                    Gather(o, FxRamp.Heal, t, struck, 14, 5, seed, fx, fy);
                    if (In(t, struck, struck + 0.12f)) Put(o, FxShape.Glint, Holy, 13, 1, fx, fy);
                    PriestToll(o, FxRamp.Heal, Holy, t, struck, 20, fx, fy, 0.5f);
                    // Drops thrown up by the knock, coming down again.
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 40 + 20 * Rnd(seed, i, 641), k = U(t, struck, struck + 0.42f + 0.14f * Rnd(seed, i, 642));
                        if (k > 0 && k < 1) Put(o, FxShape.Dot, i % 2 == 0 ? FxRamp.Heal : Holy, i % 3 == 0 ? 3 : 2, 2, fx + Cos(a) * 17 * k, fy + Sin(a) * 10 * k + (12 + 14 * Rnd(seed, i, 643)) * Sin(180 * k), 1 - U(k, 0.8f, 1));
                    }
                    // And drawn up along the staff as it is lifted.
                    Float(o, FxShape.Dot, Holy, 1, 3, 9, t, 0.28f, 0.95f, 7, 34, seed, fx, fy);
                    if (In(t, struck, 0.6f)) FxLayers.Light(o, FxRamp.Heal, 38, 0.7f * (1 - U(t, 0.2f, 0.6f)), fx, fy + 4);
                    return 0.95f;
                }
                // 19: held in and let go, twice: a ring with a halo's rays out to the very edge, then the softer one after it.
                case "holy_nova":
                {
                    const float go = 0.05f;
                    Gather(o, FxRamp.Gold, t, go, 24, 8, seed, 0, 0);
                    if (In(t, go, go + 0.1f)) Put(o, FxShape.Glint, Holy, 31, 1, 0, 0);
                    FxLayers.Shock(o, FxRamp.Gold, t, go, R * 0.77f, 0, 0, 0.34f);
                    Ring(o, Holy, t, go, R, 3, 0.16f, 0.5f);
                    Ring(o, FxRamp.Gold, t, go + Again, R, 2, 0.24f, 0.55f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30 + 15 + 12 * t, k = U(t, go, go + 0.36f + (i % 2) * 0.12f);
                        if (k <= 0 || k >= 1) continue;
                        float far = 8 + (R * (i % 2 == 0 ? 0.92f : 0.72f) - 8) * Out(k);
                        Put(o, FxShape.Streak, i % 2 == 0 ? Holy : FxRamp.Gold, Math.Max(4, (int)(20 * (1 - k * 0.7f))), i % 2 == 0 ? 2 : 1, Cos(a) * far, Sin(a) * far, 1 - k * k, a);
                    }
                    if (In(t, go, 0.7f)) Put(o, FxShape.Wash, FxRamp.Gold, SkillFxArt.Even(Math.Min(64, R * 1.4f)), seed & 3, 0, 0, 0.6f * (1 - U(t, 0.25f, 0.7f)), 0, true);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 2, 3, 9, t, go + 0.03f, 0.55f, 8, R, seed, 0, 8);
                    PriestFeathers(o, 5, t, 0.25f, 1.15f, R * 0.8f, 22, seed, 0, -Body);
                    if (In(t, go, 0.6f)) FxLayers.Light(o, FxRamp.Gold, R * 1.6f, 0.9f * (1 - U(t, 0.12f, 0.6f)), 0, 0, 2);
                    return 1.15f;
                }
                // 23: over the raised staff a gate of light, ring in ring, turning; what comes out of it goes to the one it is sent to (Hit).
                case "guardian_angel":
                {
                    const float opened = 0.2f;
                    float over = 40, show = PriestSwell(t, 0.05f, opened, 0.75f, 1.05f), rise = 3 * (float)Math.Sin(t * 4);
                    PriestHalo(o, 0, over + rise, 10 * Out(U(t, 0.05f, opened)), 50 * t, show, 12, false, FxRamp.Gold, 0.5f);
                    PriestHalo(o, 0, over + rise, 16 * Out(U(t, 0.1f, opened + 0.1f)), -30 * t, 0.8f * show, 12, false, Holy, 0.3f);
                    Gather(o, FxRamp.Gold, t, opened, 22, 7, seed, 0, over);
                    if (In(t, opened, opened + 0.14f)) Put(o, FxShape.Glint, Holy, 21, 1, 0, over);
                    PriestShaft(o, FxRamp.Gold, t, 0.06f, 0.5f, 0, 0, 60, 10, 0.8f);
                    PriestToll(o, FxRamp.Gold, Holy, t, opened, 26, 0, 0, 0.55f);
                    PriestFeathers(o, 8, t, 0.35f, 1.38f, 20, 34, seed);
                    Float(o, FxShape.Dot, Holy, 1, 3, 8, t, 0.1f, 1, 16, 34, seed);
                    if (In(t, 0.05f, 1.05f)) FxLayers.Light(o, FxRamp.Gold, 62, 0.8f * show, 0, 26, 2);
                    return 1.38f;
                }
                // 28: knelt, and the floor answers: a great halo drawn on it ray by ray, shut by a ring, and light rising off
                // the whole of it as they stand up.
                case "faith_aura":
                {
                    const float full = 0.42f;
                    float show = 1 - U(t, 0.95f, 1.45f), inner = Math.Min(R, 72) * 0.42f;
                    Gather(o, FxRamp.Gold, t, 0.2f, inner, 8, seed, 0, 0);
                    if (In(t, 0.05f, 1.45f))
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            float a = 90 - i * 30 - 18 * U(t, full, 1.45f), on = Out(U(t, 0.05f + i * 0.025f, 0.2f + i * 0.025f));
                            if (on <= 0) continue;
                            float length = inner * (i % 3 == 0 ? 0.9f : 0.55f) * on;
                            Put(o, FxShape.Streak, i % 3 == 0 ? Holy : FxRamp.Gold, Math.Max(3, (int)length), i % 3 == 0 ? 2 : 1, Cos(a) * (inner + 3 + length / 2), Sin(a) * (inner + 3 + length / 2), show, a, true);
                        }
                        Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(2 * inner * Out(U(t, 0.05f, 0.35f))), 2, 0, 0, show, 0, true);
                        Put(o, FxShape.Dashes, Holy, SkillFxArt.Even(1.5f * inner), (int)(t * 6) & 3, 0, 0, 0.8f * show * U(t, 0.2f, full), 0, true);
                        Put(o, FxShape.Glow, FxRamp.Gold, SkillFxArt.Even(Math.Min(120, inner * 2.6f)), 0, 0, 0, 0.35f * show * U(t, 0.1f, full), 0, true);
                    }
                    PriestToll(o, FxRamp.Gold, Holy, t, full, R / 1.12f, 0, 0, 0.6f);
                    // As they rise, twelve threads of light stand up from the ends of the rays.
                    for (int i = 0; i < 12; i++)
                    {
                        float a = 90 - i * 30, k = U(t, 0.56f + (i % 2) * Again * 0.5f, 1.2f + (i % 2) * Again * 0.5f);
                        if (k > 0 && k < 1) Put(o, FxShape.Beam, FxRamp.Gold, i % 3 == 0 ? 2 : 1, (int)(t * 16 + i) & 3, Cos(a) * inner * 1.6f, Sin(a) * inner * 1.6f + 14 + 14 * k, 0.9f * (1 - k), 90);
                    }
                    Float(o, FxShape.Dot, FxRamp.Gold, 2, 3, 12, t, full, 1.5f, inner * 1.8f, 34, seed);
                    PriestFeathers(o, 6, t, 0.6f, 1.55f, inner * 1.4f, 40, seed);
                    if (In(t, 0.05f, 1.3f)) FxLayers.Light(o, FxRamp.Gold, 90, 0.8f * PriestSwell(t, 0.05f, full, 0.8f, 1.3f), 0, 6, 2);
                    return 1.55f;
                }
                // 32: a ring of light leaves the shut hand; hauled back, it draws tight. The links are the chain's (PriestLink).
                case "light_chain":
                {
                    const float haul = 0.18f, tight = 0.3f;
                    // Lifted with every nova: put back down to the hands.
                    float hx = dx * 11 - dy * 3, hy = dy * 9 + 2, back = Out(U(t, haul, tight));
                    float gx = hx * (1 - back) - dy * -5 * back, gy = hy * (1 - back) - 4 * back;
                    if (In(t, 0, 0.12f)) Put(o, FxShape.Glint, Holy, t < 0.06f ? 15 : 9, 2, hx, hy);
                    PriestHalo(o, gx, gy, 5, 90 * t, PriestSwell(t, 0, 0.04f, 0.5f, 0.75f), 6, false, FxRamp.Gold, 0.6f);
                    // The first links, paid out toward them and drawn back in tight.
                    for (int i = 0; i < 6; i++)
                    {
                        float reach = Out(U(t, 0.02f, 0.14f)) * (1 - 0.35f * back), far = 8 + i * 8 * reach;
                        float shown = PriestSwell(t, 0.02f + i * 0.012f, 0.08f + i * 0.012f, 0.55f, 0.8f);
                        if (shown > 0) Put(o, FxShape.Edge, i % 2 == 0 ? FxRamp.Gold : Holy, 6, i % 2 == 0 ? 2 : 1, gx + dx * far, gy + dy * far + 3 * (1 - back) * (float)Math.Sin(i * 1.6f + t * 20), shown * (1 - i * 0.1f));
                    }
                    PriestToll(o, FxRamp.Gold, Holy, t, tight, 18, gx, gy, 0.42f, false);
                    if (In(t, tight, tight + 0.1f)) Put(o, FxShape.Glint, Holy, 17, 1, gx, gy);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 1, 3, 10, t, tight, 0.5f, 4, 24, seed, 0, 6, gx, gy);
                    FxLayers.Embers(o, FxRamp.Gold, 6, t, tight, 15, seed, gx, gy, 90, face);
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, FxRamp.Gold, 40, 0.7f * (1 - U(t, 0.3f, 0.7f)), gx, gy);
                    return 0.95f;
                }
                // 37: the arms go up like wings and great wings go up with them; at the top the bell is rung over everyone, and
                // as the arms come down it all comes down as light and feathers.
                case "great_heal":
                {
                    const float top = 0.28f, down = 0.66f;
                    float open = Out(U(t, 0.04f, top)), fold = U(t, down, 1.05f), show = PriestSwell(t, 0.04f, 0.16f, 0.72f, 1.1f);
                    Gather(o, FxRamp.Heal, t, 0.16f, 34, 8, seed);
                    PriestWings(o, Body + 6, open * (1 - 0.4f * fold), 64, show, 9, 4, 66, -60);
                    PriestHalo(o, 0, 44, 13 * open, 40 * t, show, 12, false, FxRamp.Gold, 0.5f);
                    PriestShaft(o, FxRamp.Heal, t, top - 0.08f, 0.45f, 0, 0, 96, 16, 0.75f);
                    if (In(t, top, top + 0.12f)) Put(o, FxShape.Glint, Holy, 27, 1, 0, 44);
                    float wide = Math.Min(R, 110);
                    PriestToll(o, FxRamp.Heal, Holy, t, top, wide, 0, 0, 0.7f, true, 3);
                    for (int i = 0; i < 9; i++)
                    {
                        // Let down all round, like the light of a window moving over the floor.
                        float a = i * 40 + 20, from = top + 0.12f + (i % 3) * 0.1f, k = U(t, from, from + 0.55f);
                        if (k > 0 && k < 1) Put(o, FxShape.Plus, FxRamp.Heal, 5, 0, Cos(a) * wide * 0.62f, Sin(a) * wide * 0.5f + 26 * (1 - Out(k)), PriestSwell(k, 0, 0.2f, 0.6f, 1));
                    }
                    PriestFeathers(o, 8, t, 0.45f, 1.6f, 52, 46, seed, 0, 0, 12);
                    if (In(t, 0.04f, 1.2f)) FxLayers.Light(o, FxRamp.Heal, 110, 0.85f * PriestSwell(t, 0.04f, top, 0.6f, 1.2f), 0, 12, 2);
                    return 1.6f;
                }
                case "resurrection": return PriestHeaven(t, o, seed);
                case "heavens_grace": return PriestCalling(t, o, seed);
            }
            return -1;
        }

        // 부활의 빛: the world dimmed; the sky opened over the priest and six wings let down out of it; stillness, only
        // feathers; then the bell once more, and light standing up from the floor wherever someone has lain.
        static float PriestHeaven(float t, List<FxStamp> o, int seed)
        {
            const float open = 0.3f, wings = 0.5f, still = 1.7f, last = 2.45f, life = 4.2f;
            float sky = 74;
            Darken(o, FxRamp.Night, t, 0, 0.25f, last, 0.7f, 124, 0.55f, 0, 14);
            // One: the light goes out of the floor and up into the raised staff.
            if (t < open)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 22.5f, k = Math.Min(1, t / open), far = 90 * (1 - k * k) * (0.7f + 0.3f * Rnd(seed, i, 651));
                    Put(o, FxShape.Streak, i % 2 == 0 ? Holy : FxRamp.Gold, 8, 1, Cos(a) * far, Body + 18 * k + Sin(a) * far * 0.7f, 0.3f + 0.7f * k, a + 180);
                }
            // Two: the sky torn open along a line of light, rings of the opened heaven turning round it.
            float gate = Out(U(t, open, open + 0.3f)) * (1 - U(t, still + 0.35f, last + 0.1f));
            if (gate > 0.02f)
            {
                Put(o, FxShape.Luna, FxRamp.Gold, SkillFxArt.Even(Math.Min(96, 84 * gate)), 8, 0, sky, 0.75f * gate);
                PriestHalo(o, 0, sky, 30 * gate, 14 * t, gate, 12, false, FxRamp.Gold, 0.55f);
                PriestHalo(o, 0, sky, 19 * gate, -20 * t, 0.9f * gate, 12, false, Holy, 0.3f);
                Put(o, FxShape.Dashes, FxRamp.Gold, SkillFxArt.Even(104 * gate), (int)(t * 5) & 3, 0, sky, 0.6f * gate);
            }
            if (In(t, open, open + 0.16f)) Put(o, FxShape.Glint, Holy, t < open + 0.08f ? 61 : 41, 1, 0, sky);
            PriestShaft(o, FxRamp.Gold, t, open + 0.04f, still - open + 0.3f, 0, 0, 128, 30, 0.85f);
            for (int side = -1; side <= 1; side += 2)
            {
                PriestShaft(o, Holy, t, open + 0.12f, 1, side * 34, -4, 110, 7, 0.55f, false);
                PriestShaft(o, FxRamp.Gold, t, open + 0.2f, 0.9f, side * 62, -8, 104, 5, 0.45f, false);
            }
            // Six wings, pair after pair, the middle ones the widest.
            float beat = (float)Math.Sin((t - wings) * 3.4f), gone = 1 - U(t, still + 0.4f, last);
            for (int pair = 0; pair < 3; pair++)
            {
                float from = wings + pair * 0.11f, spread = Out(U(t, from, from + 0.42f));
                if (spread <= 0) continue;
                float top = pair == 0 ? 22 : pair == 1 ? 68 : -28, bottom = pair == 0 ? -28 : pair == 1 ? 16 : -78, span = pair == 0 ? 112 : pair == 1 ? 98 : 74;
                PriestWings(o, Body + 8, spread, span, Math.Min(1, spread * 2) * gone, 7, 4, top + 4 * beat, bottom + 4 * beat);
            }
            PriestToll(o, FxRamp.Gold, Holy, t, wings + 0.12f, 112, 0, 0, 0.8f, true, 3);
            // Three: nothing but feathers coming down.
            PriestFeathers(o, 18, t, 1, 3.7f, 104, 78, seed, 0, -10, 12);
            // Four: the bell, and the floor gives the light back.
            if (In(t, last, last + 0.14f)) Put(o, FxShape.Glint, Holy, t < last + 0.07f ? 51 : 31, 1, 0, Body);
            PriestToll(o, Holy, FxRamp.Gold, t, last, 122, 0, 0, 0.8f, true, 3);
            FxLayers.Shock(o, FxRamp.Gold, t, last, 70, 0, 0, 0.45f, true);
            for (int i = 0; i < 12; i++)
            {
                // The outer six with the first stroke, the inner six with the second.
                float a = i * 30 + 15, far = i % 2 == 0 ? 82 : 48, from = last + 0.04f + (i % 2) * Again;
                PriestShaft(o, i % 2 == 0 ? FxRamp.Gold : Holy, t, from, 0.28f, Cos(a) * far, Sin(a) * far * 0.85f, i % 2 == 0 ? 60 : 44, 6, 1, false, false);
                Ring(o, FxRamp.Gold, t, from + 0.06f, 9, 1, 0.12f, 0.5f, Cos(a) * far, Sin(a) * far * 0.85f, true);
            }
            Float(o, FxShape.Dot, FxRamp.Gold, 2, 3, 26, t, last + 0.1f, life, 100, 60, seed);
            FxLayers.Light(o, FxRamp.Gold, 150, 0.95f * PriestSwell(t, 0.1f, open + 0.1f, still, last - 0.1f), 0, 30, 2);
            FxLayers.Light(o, Holy, 140, 0.9f * PriestSwell(t, last, last + 0.05f, last + 0.2f, last + 0.9f), 0, 10, 2);
            return life;
        }

        // 천상의 은총, where the priest stands: the staff raised calls a rose window open in the sky, the bell is rung
        // twice, and it is sent off where the staff comes down. The church itself is what stands at the place (Hit).
        static float PriestCalling(float t, List<FxStamp> o, int seed)
        {
            const float open = 0.12f, sent = 0.4f, again = 0.98f, life = 2.6f;
            float sky = 62;
            Darken(o, FxRamp.Night, t, 0, 0.2f, 1.2f, 0.7f, 110, 0.42f, 0, 10);
            float window = Out(U(t, open, sent)), show = window * (1 - U(t, 1.35f, 1.9f));
            if (show > 0.02f)
            {
                PriestHalo(o, 0, sky, 24 * window, 16 * t, show, 12, false, FxRamp.Gold, 0.6f);
                PriestHalo(o, 0, sky, 13 * window, -24 * t, show, 0, false, Holy);
                // The window's panes: twelve small lights between the two.
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30 + 15 + 16 * t;
                    Put(o, i % 2 == 0 ? FxShape.Glint : FxShape.Dot, i % 2 == 0 ? Holy : FxRamp.Gold, i % 2 == 0 ? 5 : 3, 0, Cos(a) * 18.5f * window, sky + Sin(a) * 18.5f * window, 0.9f * show);
                }
            }
            if (In(t, open, open + 0.14f)) Put(o, FxShape.Glint, Holy, 41, 1, 0, sky);
            PriestShaft(o, FxRamp.Gold, t, open + 0.06f, 1, 0, 0, 110, 22, 0.8f);
            PriestToll(o, FxRamp.Gold, Holy, t, sent, 78, 0, 0, 0.7f, true, 3);
            PriestToll(o, Holy, FxRamp.Gold, t, again, 92, 0, 0, 0.75f, true, 2);
            float spread = Out(U(t, sent, sent + 0.4f));
            PriestWings(o, Body + 7, spread, 84, spread * (1 - U(t, 1.4f, 1.9f)), 10, 4, 52, -62);
            for (int k = 0; k < 2; k++) FxLayers.Embers(o, FxRamp.Gold, 9, t, k == 0 ? sent : again, 46, seed + k, 0, Body);
            PriestFeathers(o, 12, t, 0.7f, life, 74, 60, seed, 0, 0, 12);
            Float(o, FxShape.Dot, FxRamp.Gold, 2, 3, 16, t, 0.2f, 2.2f, 60, 60, seed + 9);
            FxLayers.Light(o, FxRamp.Gold, 130, 0.9f * PriestSwell(t, 0.05f, sent, 1.1f, 1.8f), 0, 24, 2);
            return life;
        }

        // ---- Where it lands ----

        static float PriestHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                // The arrow opens into the halo it came out of.
                case "holy_bolt":
                {
                    if (In(t, 0, 0.1f)) Put(o, FxShape.Glint, Holy, t < 0.05f ? 21 : 13, 1, 0, 0);
                    if (In(t, 0, 0.42f)) PriestHalo(o, 0, 0, 4 + 8 * Out(U(t, 0, 0.3f)), 30 * t, 1 - U(t, 0.16f, 0.42f), 6, false, FxRamp.Gold, 0.55f);
                    Ring(o, Holy, t, Again * 0.6f, 15, 1, 0.16f, 0.34f);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 2, 3, 6, t, 0.02f, 0.4f, 3, 18, seed, 0, 5);
                    PriestFeathers(o, 3, t, 0.08f, 0.8f, 9, 8, seed, 0, -5, 8);
                    if (In(t, 0, 0.3f)) FxLayers.Light(o, FxRamp.Gold, 34, 0.8f * (1 - U(t, 0.08f, 0.3f)));
                    return 0.8f;
                }
                case "heal":
                    PriestShaft(o, FxRamp.Heal, t, 0, 0.18f, 0, 0, 52, 7, 0.8f);
                    PriestMend(o, t, 0.06f, seed, 0.86f, 11, 6, 7);
                    PriestToll(o, FxRamp.Heal, Holy, t, 0.08f, 13);
                    return 0.94f;
                // The blessing set on each head: a crown of light come down onto it.
                case "blessing":
                {
                    float down = 40 - 17 * Out(U(t, 0, 0.3f));
                    PriestHalo(o, 0, down, 7, 60 * t, PriestSwell(t, 0, 0.08f, 0.5f, 0.8f), 12, false, FxRamp.Gold, 0.45f);
                    if (In(t, 0.28f, 0.4f)) Put(o, FxShape.Glint, Holy, 11, 1, 0, down);
                    PriestToll(o, FxRamp.Gold, Holy, t, 0.26f, 13);
                    Float(o, FxShape.Dot, FxRamp.Gold, 1, 3, 8, t, 0.26f, 0.95f, 11, 24, seed);
                    if (In(t, 0, 0.8f)) FxLayers.Light(o, FxRamp.Gold, 32, 0.6f * PriestSwell(t, 0, 0.28f, 0.4f, 0.8f), 0, 14);
                    return 0.95f;
                }
                // The ward shut round them: a bubble of rings, closing from the floor up.
                case "holy_shield":
                {
                    float up = Out(U(t, 0, 0.3f));
                    if (In(t, 0, 0.42f))
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float k = U(t, i * 0.05f, 0.26f + i * 0.05f);
                            if (k > 0 && k < 1) Put(o, FxShape.Edge, i == 1 ? Holy : FxRamp.Gold, SkillFxArt.Even(10 + 22 * Sin(30 + 90 * k)), 1, 0, 2 + (6 + i * 5) * k, 1 - k * k);
                        }
                    }
                    Ring(o, FxRamp.Gold, t, 0.22f, 17, 2, 0.08f, 0.4f, 0, Body);
                    Ring(o, Holy, t, 0.22f + Again, 19, 1, 0.12f, 0.36f, 0, Body);
                    if (In(t, 0.24f, 0.38f)) Put(o, FxShape.Glint, Holy, t < 0.3f ? 13 : 7, 0, -9, Body + 11);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 1, 3, 7, t, 0.24f, 0.42f, 15, 24, seed, 0, 6, 0, Body);
                    if (In(t, 0, 0.6f)) FxLayers.Light(o, Holy, 34, 0.6f * up * (1 - U(t, 0.3f, 0.6f)), 0, Body);
                    return 0.8f;
                }
                // The spring: one breath of it a second for as long as it is there, each taking over from the last.
                case "holy_spring":
                {
                    const float breath = 1.12f;
                    float show = PriestSwell(t, 0, 0.12f, 1, breath), bob = Sin(360 * t);
                    Put(o, FxShape.Edge, FxRamp.Heal, SkillFxArt.Even(2 * R), 1, 0, 0, 0.8f * show, 0, true);
                    // A basin of rings within rings, spreading from the middle to the rim, over and over.
                    for (int i = 0; i < 3; i++)
                    {
                        float k = Frac(t + i / 3f);
                        Put(o, FxShape.Edge, i == 1 ? Holy : FxRamp.Heal, SkillFxArt.Even(6 + (2 * R - 8) * k), k < 0.4f ? 2 : 1, 0, 0, show * (1 - k * k) * 0.9f, 0, true);
                    }
                    // The water itself: a low jet, its drops falling back round it.
                    Put(o, FxShape.Beam, Holy, 4, (int)(t * 14) & 3, 0, 10 + bob, 0.85f * show, 90);
                    Put(o, FxShape.Dot, Holy, 5, 3, 0, 25 + bob, 0.95f * show);
                    for (int i = 0; i < 12; i++)
                    {
                        float k = Frac(t * 1 + i / 12f), a = i * 150;
                        Put(o, FxShape.Dot, i % 3 == 0 ? Holy : FxRamp.Heal, i % 3 == 0 ? 3 : 2, 2, Cos(a) * R * 0.42f * k, Sin(a) * R * 0.26f * k + 24 * (1 - k) + 14 * Sin(180 * k), show * (1 - U(k, 0.85f, 1)));
                    }
                    PriestToll(o, FxRamp.Heal, Holy, t, 0.02f, R * 0.95f, 0, 0, 0.55f);
                    Float(o, FxShape.Plus, FxRamp.Heal, 5, 0, 5, t, 0, breath, R * 0.7f, 22, seed + (int)(R * 3), 0, 4);
                    FxLayers.Light(o, FxRamp.Heal, R * 1.6f, 0.6f * show, 0, 8);
                    return breath;
                }
                case "holy_nova":
                    // 빛의 고리 goes off once more at the end of its ring.
                    Ring(o, Holy, t, 0, R, 2, 0.16f, 0.45f);
                    Ring(o, FxRamp.Gold, t, Again, R, 1, 0.2f, 0.45f);
                    Fly(o, FxShape.Dot, FxRamp.Gold, 2, 3, 10, t, 0, 0.5f, 6, R, seed, 0, 6);
                    if (In(t, 0, 0.4f)) FxLayers.Light(o, FxRamp.Gold, R * 1.4f, 0.7f * (1 - U(t, 0.1f, 0.4f)));
                    return 0.65f;
                // The angel come down behind them: wings folded round the body, then opened, and only the halo left (Loop).
                case "guardian_angel":
                {
                    const float down = 0.3f;
                    float fall = 34 * (1 - Out(U(t, 0, down))), hug = PriestSwell(t, 0.02f, down, 0.52f, 0.78f), show = PriestSwell(t, 0, 0.12f, 1, 1.4f);
                    PriestShaft(o, FxRamp.Gold, t, 0, 0.4f, 0, 0, 90, 12, 0.7f);
                    PriestWings(o, Body + 6 + fall, 1 - 0.75f * hug, 46, show, 8, 3, 58, -58);
                    PriestHalo(o, 0, 27 + fall, 8, 40 * t, show, 12, false, FxRamp.Gold, 0.5f);
                    PriestLanding(o, t, down, 0, 0, 20, 6, seed);
                    PriestToll(o, FxRamp.Gold, Holy, t, 0.66f, 30, 0, 0, 0.5f);
                    PriestFeathers(o, 9, t, 0.5f, 1.55f, 24, 32, seed);
                    FxLayers.Light(o, FxRamp.Gold, 60, 0.85f * show, 0, 14, 2);
                    return 1.55f;
                }
                case "great_heal":
                {
                    PriestShaft(o, FxRamp.Heal, t, 0.1f, 0.5f, 0, 0, 92, 14, 0.85f);
                    PriestMend(o, t, 0.2f, seed, 1.15f, 14, 9, 10);
                    PriestToll(o, FxRamp.Heal, Holy, t, 0.2f, 22, 0, 0, 0.55f);
                                        PriestFeathers(o, 5, t, 0.5f, 1.5f, 14, 26, seed);
                    return 1.5f;
                }
                // Lifted up out of the dark, wings of their own opening for as long as nothing can touch them (2 seconds).
                case "resurrection":
                {
                    float show = PriestSwell(t, 0.1f, 0.25f, 1.7f, 2.1f), open = Out(U(t, 0.35f, 0.8f));
                    PriestShaft(o, FxRamp.Gold, t, 0, 1.2f, 0, 0, 124, 20, 0.9f);
                    PriestWings(o, Body + 6, open * (0.95f + 0.05f * (float)Math.Sin(t * 5)), 50, show, 8, 3, 60, -56);
                    PriestHalo(o, 0, 32, 10 * Out(U(t, 0.2f, 0.5f)), 40 * t, show, 12, false, FxRamp.Gold, 0.55f);
                    if (In(t, 0.09f, 0.23f)) Put(o, FxShape.Glint, Holy, t < 0.16f ? 35 : 21, 1, 0, Body);
                    PriestToll(o, FxRamp.Gold, Holy, t, 0.1f, 34, 0, 0, 0.6f, true, 3);
                    PriestHalo(o, 0, 0, 22, -20 * t, 0.8f * show, 12, true, FxRamp.Gold, 0.35f);
                    Float(o, FxShape.Dot, FxRamp.Gold, 2, 3, 16, t, 0.15f, 2.1f, 22, 60, seed);
                    PriestFeathers(o, 12, t, 0.6f, 2.4f, 28, 48, seed);
                    FxLayers.Light(o, FxRamp.Gold, 80, 0.9f * show, 0, 16, 2);
                    return 2.4f;
                }
                case "heavens_grace": return PriestChurch(c, t, o);
            }
            return -1;
        }

        // 천상의 은총, the place: the floor of a church in light, turning; six pillars of light walking round it, and in
        // the middle the great one. One breath a second for ten seconds: every part is where the next breath takes it up
        // (the floor turns by one ray in twelve, the pillars by one in six), so it is one thing that never stops.
        static float PriestChurch(in FxContext c, float t, List<FxStamp> o)
        {
            const float breath = 1.12f;
            float R = c.Radius, show = PriestSwell(t, 0, 0.12f, 1, breath), turn = 30 * t, walk = 60 * t;
            int seed = c.Seed;
            // The rim, where it reaches, and rings within it.
            Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(2 * R), 2, 0, 0, 0.95f * show, 0, true);
            Put(o, FxShape.Edge, Holy, SkillFxArt.Even(1.84f * R), 1, 0, 0, 0.7f * show, 0, true);
            Put(o, FxShape.Edge, FxRamp.Gold, SkillFxArt.Even(1.04f * R), 1, 0, 0, 0.85f * show, 0, true);
            PriestHalo(o, 0, 0, R * 0.24f, -turn, show, 12, true, FxRamp.Gold, 0.7f);
            for (int i = 0; i < 12; i++)
            {
                // The rose window laid on the floor: a round pane at each hour, a rib of light out to the rim between them.
                float a = turn + i * 30, b = a + 15;
                Put(o, FxShape.Edge, i % 2 == 0 ? Holy : FxRamp.Gold, SkillFxArt.Even(R * 0.32f), 1, Cos(a) * R * 0.72f, Sin(a) * R * 0.72f, 0.85f * show, 0, true);
                Put(o, FxShape.Streak, FxRamp.Gold, (int)(R * 0.36f), 1, Cos(b) * R * 0.72f, Sin(b) * R * 0.72f, 0.8f * show, b, true);
            }
            // The bell, and what it does: rung on the beat and again after it.
            PriestToll(o, Holy, FxRamp.Gold, t, 0, R / 1.12f, 0, 0, 0.5f, true, 3);
            // The pillars, furthest first.
            for (int i = 5; i >= 0; i--)
            {
                float a = 90 + walk + i * 60, x = Cos(a) * R * 0.72f, y = Sin(a) * R * 0.72f, wide = 1 + 0.35f * PriestSwell(t, 0, 0.05f, 0.12f, 0.45f);
                for (int k = 0; k < 3; k++)
                {
                    float dim = show * (0.8f - 0.26f * k);
                    Put(o, FxShape.Beam, FxRamp.Gold, (int)Math.Round(9 * wide), ((int)(t * 16) + k) & 3, x, y + 16 + k * 32, 0.7f * dim, 90);
                    Put(o, FxShape.Beam, Holy, (int)Math.Round(3 * wide), ((int)(t * 16) + k) & 3, x, y + 16 + k * 32, dim, 90);
                }
                Put(o, FxShape.Edge, Holy, 14, 1, x, y, 0.9f * show, 0, true);
                if (In(t, 0, 0.16f)) Put(o, FxShape.Glint, Holy, 13, 1, x, y + 2, 1 - U(t, 0.08f, 0.16f));
            }
            float strike = PriestSwell(t, 0, 0.04f, 0.14f, 0.5f);
            for (int k = 0; k < 4; k++)
                Put(o, FxShape.Beam, k % 2 == 0 ? Holy : FxRamp.Gold, Math.Max(2, (int)(6 + 14 * strike)), ((int)(t * 16) + k) & 3, 0, 16 + k * 32, show * (0.55f + 0.35f * strike) * (1 - 0.22f * k), 90);
            FxLayers.Embers(o, FxRamp.Gold, 8, t, 0.02f, R * 0.4f, seed, 0, 4);
            PriestFeathers(o, 8, t, 0, breath, R * 0.85f, 44, seed + 7, 0, 0, 12);
            FxLayers.Light(o, FxRamp.Gold, Math.Min(150, R * 1.5f), show * (0.65f + 0.3f * strike), 0, 10, 2);
            return breath;
        }

        // ---- In flight ----

        // An arrow of light: a gold shaft with a white head, two small wings beating at its back, crosses falling behind.
        static float PriestShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "holy_bolt") return -1;
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), beat = 26 + 14 * (float)Math.Sin(t * 26);
            Put(o, FxShape.Streak, FxRamp.Gold, 24, 3, -dx * 10, -dy * 10, 0.9f, face);
            Put(o, FxShape.Streak, Holy, 15, 2, -dx * 3, -dy * 3, 1, face);
            for (int side = -1; side <= 1; side += 2)
            {
                float a = face + 180 - side * beat;
                Put(o, FxShape.Quill, Holy, 10, 1, -dx * 3 + Cos(a) * 6, -dy * 3 + Sin(a) * 6, 0.95f, a);
            }
            Put(o, FxShape.Glint, Holy, ((int)(t * 16) & 1) == 0 ? 9 : 7, 1, dx * 5, dy * 5);
            for (int i = 0; i < 4; i++)
            {
                float k = Frac(t * 2.2f + i * 0.25f), side = (Rnd(c.Seed, i, 661) - 0.5f) * 8;
                Put(o, i % 2 == 0 ? FxShape.Plus : FxShape.Dot, i % 2 == 0 ? FxRamp.Heal : FxRamp.Gold, i % 2 == 0 ? 3 : 1, i % 2 == 0 ? 0 : 3, -dx * (12 + 22 * k) - dy * side, -dy * (12 + 22 * k) + dx * side - 5 * k, 1 - k);
            }
            FxLayers.Light(o, FxRamp.Gold, 30, 0.7f);
            return 0;
        }

        // ---- While it lasts ----

        // Four things to tell apart at a glance: a crown over the head (blessing), a shell round the body (ward), folded
        // wings at the back (angel), and a turning halo on the floor (the aura).
        static float PriestLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float slow = (float)Math.Sin(t * 2.1f);
            switch (skill)
            {
                case "blessing":
                    PriestHalo(o, 0, 25 + slow, 5, 24 * t, 0.75f, 6, false, FxRamp.Gold, 0.6f);
                    for (int i = 0; i < 3; i++)
                    {
                        float k = Frac(t * 0.45f + i / 3f), a = i * 120 + 40 * t;
                        Put(o, FxShape.Dot, FxRamp.Gold, 1, 3, Cos(a) * 9, 22 - 20 * k, 0.9f * Sin(180 * k));
                    }
                    return 0;
                case "holy_shield":
                {
                    Put(o, FxShape.Edge, FxRamp.Gold, 32, 1, 0, Body, 0.5f + 0.12f * slow);
                    for (int i = 0; i < 2; i++) Put(o, FxShape.Moon, Holy, 16, 60, 0, Body, 0.6f, 70 * t + i * 180);
                    float shine = Frac(t * 0.4f);
                    if (shine < 0.12f) Put(o, FxShape.Glint, Holy, 7, 0, -9, Body + 11, 1 - shine / 0.12f);
                    return 0;
                }
                case "purify":
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 90 * i + 150 * t;
                        Put(o, FxShape.Dot, i % 2 == 0 ? FxRamp.Heal : Holy, 2, 3, Cos(a) * 11, 5 + Sin(a) * 5, 0.8f);
                    }
                    Put(o, FxShape.Edge, Holy, 24, 1, 0, 0, 0.45f, 0, true);
                    return 0;
                case "guardian_angel":
                    // The small halo over the head is the game's own (WorldView.ShowHoly).
                    PriestWings(o, Body + 5, 0.72f + 0.1f * slow, 26, 0.85f, 5, 3, 34, -66);
                    if (Frac(t * 0.3f) < 0.5f)
                    {
                        float k = Frac(t * 0.3f) * 2;
                        Put(o, FxShape.Quill, Holy, 8, 1, 10 * (float)Math.Sin(k * 6), 20 - 20 * k, Math.Min(1, 4 * k) * Math.Min(1, 3 * (1 - k)) * 0.9f, 40 * (float)Math.Sin(k * 6 + 1));
                    }
                    return 0;
                case "faith_aura":
                    PriestHalo(o, 0, 0, 17, 15 * t, 0.62f + 0.12f * slow, 12, true, FxRamp.Gold, 0.4f);
                    Put(o, FxShape.Edge, Holy, 22, 1, 0, 0, 0.45f, 0, true);
                    // Rung twice in every breath.
                    for (int i = 0; i < 2; i++)
                    {
                        float k = (Frac(t / 2.4f) * 2.4f - i * Again) / 0.8f;
                        if (k > 0 && k < 1) Put(o, FxShape.Edge, i == 0 ? FxRamp.Gold : Holy, SkillFxArt.Even(36 + 26 * Out(k)), 1, 0, 0, 0.6f * (1 - k), 0, true);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float k = Frac(t * 0.4f + i * 0.25f), a = i * 90 + 25 + 15 * t;
                        Put(o, FxShape.Dot, FxRamp.Gold, 1, 3, Cos(a) * 17, Sin(a) * 17 + 18 * k, 0.9f * (1 - k));
                    }
                    return 0;
            }
            return -1;
        }

        // ---- The chain between two of them ----

        // Real links, one flat and the next on edge, run from the one to the other, sagging; drawn tight at the haul of the
        // hand (PriestChain), a halo shut at each end; then link after link lets go.
        static float PriestLink(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "light_chain") return -1;
            const float run = 0.14f, tight = 0.3f, off = 0.9f, life = 1.25f;
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir), face = c.Dir * Deg, L = Math.Max(10, c.Length);
            int links = Math.Max(3, Math.Min(18, (int)(L / 6)));
            float slack = Math.Min(10, L * 0.14f) * (1 - Out(U(t, tight - 0.1f, tight)));
            for (int i = 0; i <= links; i++)
            {
                float f = i / (float)links, from = run * f, leave = off + 0.16f * Rnd(c.Seed, i, 671), gone = U(t, leave, leave + 0.2f);
                if (t < from || gone >= 1) continue;
                float at = (f - 0.5f) * L, x = dx * at, y = dy * at - slack * Sin(180 * f) - 7 * gone * gone;
                if (i % 2 == 0) Put(o, FxShape.Edge, FxRamp.Gold, 6, 2, x, y, 1 - gone);
                else Put(o, FxShape.Streak, Holy, 6, 2, x, y, 1 - gone, face);
            }
            // The pull: a white line along it for a moment.
            if (In(t, tight, tight + 0.12f)) Put(o, FxShape.Tether, Holy, SkillFxArt.Step4(L), 0, 0, 0, 1 - U(t, tight + 0.04f, tight + 0.12f), face);
            for (int side = -1; side <= 1; side += 2)
            {
                float from = side < 0 ? 0 : run, x = dx * L / 2 * side, y = dy * L / 2 * side, shut = U(t, from, tight);
                float show = PriestSwell(t, from, from + 0.05f, off, life);
                if (show > 0) PriestHalo(o, x, y, 13 - 5 * Out(shut), 60 * t * side, show, 6, false, FxRamp.Gold, 0.5f);
                if (In(t, tight, tight + 0.1f)) Put(o, FxShape.Glint, Holy, 13, 1, x, y);
                Ring(o, Holy, t, tight, 14, 1, 0.14f, 0.32f, x, y);
                Fly(o, FxShape.Dot, FxRamp.Gold, 1, 3, 4, t, tight, 0.4f, 6, 17, c.Seed + side, 0, 4, x, y);
            }
            if (In(t, 0, off)) FxLayers.Light(o, FxRamp.Gold, Math.Min(90, L * 0.6f + 16), 0.6f * PriestSwell(t, 0, tight, tight + 0.1f, off));
            return life;
        }
    }
}
