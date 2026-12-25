using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The rogue's reworked effects (Docs/PlayerMotion.md 3 and 4). Never one line but two short ones, the second off the
    // beat; two of those crossed; a body that comes apart in level slices and closes up elsewhere; lumps of smoke with
    // eyes in them. Shadow violet and night, venom green for the poison, and nothing that lingers prettily: it breaks off.
    // The times are the motions' (HeroArt.Skills.Rogue.cs).
    static partial class SkillFx
    {
        static partial void RogueNew(FxProgram program, string skill, in FxContext c, float t, List<FxStamp> o, ref float life)
        {
            switch (program)
            {
                case FxProgram.Cast: life = RogueCast(skill, c, t, o); break;
                case FxProgram.Hit: life = RogueHit(skill, c, t, o); break;
                case FxProgram.Shot: life = RogueShot(skill, c, t, o); break;
                case FxProgram.Loop: life = RogueLoop(skill, c, t, o); break;
            }
        }

        // How high above the origin a crouched rogue's blade goes by, and how long after a cut its second follows.
        const float RogueLow = 4, RogueOff = 0.055f;

        // Where a point of the motion's (to their right, ahead, up from the floor) is on the screen.
        static (float X, float Y) RogueAt(in FxContext c, float side, float ahead, float up)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            return (dy * side + dx * ahead, (-dx * side + dy * ahead) * 0.65f + up - 4);
        }

        // One short cut: steel with the shadow behind it, whole at once, then only the shadow, worn, then nothing.
        static void RogueCut(List<FxStamp> o, float t, float from, float x, float y, float angle, float length, int thick = 2, float life = 0.2f, FxRamp back = FxRamp.Shade)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life;
            int size = CutLength(length * (0.7f + 0.3f * Out(Math.Min(1, u * 5))));
            Put(o, FxShape.Cut, back, size, Math.Min(3, thick + 1) + (u < 0.45f ? 0 : u < 0.75f ? 4 : 8), x, y, u < 0.75f ? 1 : 0.8f, angle);
            if (u < 0.5f) Put(o, FxShape.Cut, Knife, size, thick, x, y, 1, angle);
        }

        // The rogue's stroke: two short lines side by side, the second off the beat and a little further along.
        static void RoguePair(List<FxStamp> o, float t, float from, float x, float y, float angle, float length, float gap = 5, int thick = 2, float life = 0.2f, FxRamp back = FxRamp.Shade)
        {
            float nx = -Sin(angle) * gap / 2, ny = Cos(angle) * gap / 2, ax = Cos(angle) * 3, ay = Sin(angle) * 3;
            RogueCut(o, t, from, x + nx - ax, y + ny - ay, angle, length, thick, life, back);
            RogueCut(o, t, from + RogueOff, x - nx + ax, y - ny + ay, angle, length * 0.8f, Math.Max(1, thick - 1), life, back);
        }

        // Two of them crossed. Held a hair thin for a while if asked, and then it comes open.
        static void RogueCross(List<FxStamp> o, float t, float from, float x, float y, float lean, float length, int thick = 2, float hold = 0, float life = 0.24f, FxRamp back = FxRamp.Shade)
        {
            for (int k = 0; k < 2; k++)
            {
                float at = from + k * RogueOff, angle = 45 + 90 * k + lean, open = from + RogueOff + 0.08f + hold;
                if (hold <= 0) { RogueCut(o, t, at, x, y, angle, length, thick, life, back); continue; }
                if (In(t, at, at + 0.08f)) RogueCut(o, t, at, x, y, angle, length, thick, 0.4f, back);
                else if (In(t, at + 0.08f, open)) Put(o, FxShape.Cut, back, CutLength(length), 1 + 4, x, y, 0.9f, angle);
                RogueCut(o, t, open, x, y, angle, length * 1.2f, Math.Min(3, thick + 1), life, back);
            }
        }

        // A body gone to level slices of shadow, every other one the other way: apart (or, turned about, closing up).
        static void RogueSlices(List<FxStamp> o, float t, float from, float life, float x, float y, float apart, bool closing = false, int count = 6, float alpha = 1, FxRamp ramp = FxRamp.Shade)
        {
            if (!In(t, from, from + life)) return;
            float u = (t - from) / life, off = closing ? 1 - Out(u) : Out(u) * 0.55f + u * u * 0.45f;
            for (int i = 0; i < count; i++)
            {
                // The head's slices narrower than the shoulders'.
                float up = -3 + i * 3.4f, wide = i >= count - 2 ? 10 : 14, way = (i & 1) == 0 ? 1 : -1;
                float far = way * off * apart * (0.6f + 0.4f * ((i * 5) % 3) / 2);
                bool thin = off > 0.55f;
                Put(o, FxShape.Cut, ramp, CutLength(wide * (1 - 0.4f * off)), (thin ? 1 : 3) + (off > 0.8f ? 8 : 4), x + far, y + up, alpha * (1 - 0.5f * off));
            }
        }

        // Splinters of shadow off a point, broken short: no arc and no drift, out and gone.
        static void RogueSplinters(List<FxStamp> o, int count, float t, float from, float life, float near, float far, int seed, float x, float y, float cone = 360, float toward = 0, FxRamp ramp = FxRamp.Shade)
        {
            if (!In(t, from, from + life)) return;
            for (int i = 0; i < count; i++)
            {
                float u = (t - from) / (life * (0.6f + 0.4f * Rnd(seed, i, 401)));
                if (u >= 1) continue;
                float angle = toward + ((i + Rnd(seed, i, 402)) / count - 0.5f) * cone, gone = near + (far * (0.55f + 0.45f * Rnd(seed, i, 403)) - near) * Out(u);
                Put(o, FxShape.Shard, ramp, (i % 3 == 0 ? 8 : 6) - (u > 0.6f ? 2 : 0), 0, x + Cos(angle) * gone, y + Sin(angle) * gone, u < 0.7f ? 1 : 0.6f, angle);
            }
        }

        // One head of smoke in three layers: a dark body, a lighter head up on its shoulder, and on the near ones a crest.
        // Several of them drawn a layer at a time (every body first) run together into one bank; one after another they
        // would be so many stones.
        static void RogueCloud(List<FxStamp> o, float x, float y, int size, int seed, float t, float alpha, bool crest = false, int layer = -1)
        {
            int turn = (seed + (int)(t * 5)) & 3, wide = SkillFxArt.Even(Math.Min(30, size * 1.15f));
            float lean = (seed & 1) == 0 ? -1 : 1;
            if (layer <= 0) Put(o, FxShape.Lump, Dusk, wide, 4 * 4 + turn, x, y, alpha);
            if (layer < 0 || layer == 1) Put(o, FxShape.Lump, Dusk, SkillFxArt.Even(Math.Max(4, wide * 0.62f)), 3 * 4 + (turn + 1 & 3), x + lean * wide * 0.1f, y + wide * 0.15f, alpha);
            if (crest && (layer < 0 || layer == 2)) Put(o, FxShape.Lump, Dusk, SkillFxArt.Even(Math.Max(4, wide * 0.3f)), 2 * 4 + (turn + 2 & 3), x + lean * wide * 0.2f, y + wide * 0.26f, alpha * 0.8f);
        }

        // Smoke let go: heads of it rolling out from a point, each stopping where it likes and thinning there.
        static void RogueSmoke(List<FxStamp> o, int count, float t, float from, float spread, float until, float near, float far, int seed, float x, float y, float turn = 0, float alpha = 0.9f, int size = 16)
        {
            if (!In(t, from, until)) return;
            for (int layer = 0; layer < 3; layer++)
                for (int i = 0; i < count; i++)
                {
                    float late = from + 0.05f * Rnd(seed, i, 404), u = Out(U(t, late, late + spread));
                    float leaves = from + (until - from) * (0.45f + 0.25f * Rnd(seed, i, 405)), gone = U(t, leaves, until - 0.1f * Rnd(seed, i, 406));
                    if (t < late || gone >= 1) continue;
                    float angle = i * 137.5f + 40 * Rnd(seed, i, 407) + turn * (t - from), away = near + (far - near) * (float)Math.Sqrt((i + 0.5f) / count) * u;
                    int wide = (int)((size + 4 * (i % 3)) * (0.55f + 0.45f * u) * (1 - 0.6f * gone * gone));
                    RogueCloud(o, x + Cos(angle) * away, y + Sin(angle) * away * 0.8f + 4 * gone, Math.Max(6, wide), seed + i, t, alpha * (1 - gone * gone), i % 3 == 0, layer);
                }
        }

        // One of their shadows on its feet: hood, shoulders, the scarf's end and a blade, eyes in the hood; and now and then
        // a slice of it out of place.
        static void RogueFigure(List<FxStamp> o, float x, float y, float dx, int seed, float t, float alpha, float slip)
        {
            float way = dx < -0.2f ? -1 : 1, off = slip * ((seed & 1) == 0 ? 5 : -5);
            for (int k = -1; k <= 1; k += 2) Put(o, FxShape.Cut, Dusk, 8, 3 + 4, x + k * 3, y + 1, alpha, 90);
            Put(o, FxShape.Cut, Dusk, 14, 2, x - way * 8, y + 9, alpha, 180 - way * 14);
            Put(o, FxShape.Lump, Dusk, 12, 4 * 4 + (seed & 3), x + off, y + 6, alpha);
            Put(o, FxShape.Lump, Dusk, 12, 3 * 4 + (seed + 1 & 3), x - off * 0.6f, y + 13, alpha);
            Put(o, FxShape.Lump, Dusk, 8, 4 * 4 + (seed + 2 & 3), x - off * 0.6f + way * 1.5f, y + 12, alpha);
            for (int k = -1; k <= 1; k += 2) Put(o, FxShape.Dot, Dusk, 1, 3, x - off * 0.6f + way * 2 + k * 1.5f, y + 12, alpha);
            Put(o, FxShape.Cut, Knife, 12, 1, x + way * 8 + off, y + 5, alpha, way * -20);
        }

        // Eyes in the dark: two slits that open, look, and shut.
        static void RogueEyes(List<FxStamp> o, float t, float from, float until, float x, float y, bool big = false)
        {
            if (!In(t, from, until)) return;
            bool shut = t < from + 0.04f || t > until - 0.05f;
            for (int k = -1; k <= 1; k += 2)
            {
                Put(o, FxShape.Streak, Dusk, big ? 9 : 5, shut ? 1 : 3, x + k * (big ? 6.5f : 3.5f), y, shut ? 0.6f : 1, k < 0 ? -22 : 202);
                if (!shut) Put(o, FxShape.Dot, Knife, big ? 2 : 1, 3, x + k * (big ? 5.5f : 3), y);
            }
        }

        static float RogueCast(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius, face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            int seed = c.Seed;
            switch (skill)
            {
                // 1: straight in, a hair and its double; then torn out sideways.
                case "vital_stab":
                {
                    const float tear = 0.2f;
                    float tip = R - 2, tx = dx * tip, ty = RogueLow + dy * tip;
                    // The dust kicked up at the back heel.
                    Fly(o, FxShape.Streak, Dusk, 6, 1, 3, t, 0, 0.14f, 6, 18, seed, 0, 0, -dx * 4, -2 - dy * 4, true, 50, face + 180);
                    SwordDraw(o, Dusk, t, 0.03f, 0.2f, tip - 4, 3, dx * 5, RogueLow + dy * 5, face);
                    SwordDraw(o, Knife, t, 0.03f, 0.13f, tip - 4, 2, dx * 5, RogueLow + dy * 5, face);
                    SwordDraw(o, Dusk, t, 0.085f, 0.17f, tip - 12, 1, dx * 8 - dy * 5, RogueLow + dy * 8 + dx * 5, face);
                    if (In(t, 0.05f, tear)) Put(o, FxShape.Glint, t < 0.1f ? Knife : Dusk, t < 0.1f ? 13 : 7, t < 0.1f ? 2 : 1, tx, ty);
                    // The wound turned: a rent across the line, and what comes with the blade.
                    Tear(o, Dusk, t, tear, 0.34f, 24, 4, tx - dx * 4, ty - dy * 4, face + 72, seed & 3);
                    RogueCut(o, t, tear, tx - dx * 4, ty - dy * 4, face + 72, 28, 2, 0.16f);
                    Fly(o, FxShape.Dot, Gore, 2, 2, 7, t, tear, 0.36f, 3, 22, seed + 1, 6, -6, tx - dx * 4, ty - dy * 4, false, 90, face - 80);
                    RogueSplinters(o, 4, t, tear, 0.24f, 4, 16, seed + 2, tx - dx * 4, ty - dy * 4, 120, face);
                    if (In(t, 0.04f, 0.3f)) FxLayers.Light(o, Dusk, 24, 0.6f * (1 - U(t, 0.1f, 0.3f)), tx, ty);
                    return 0.66f;
                }
                // 3: folded into their own shadow a slice at a time; the eyes are the last to go.
                case "stealth":
                {
                    if (In(t, 0, 0.8f))
                    {
                        float shut = Out(U(t, 0, 0.34f));
                        Put(o, FxShape.Shadow, FxRamp.Smoke, SkillFxArt.Even(34 - 16 * shut), 0, 0, -1, 0.8f * (1 - U(t, 0.5f, 0.8f)), 0, true);
                    }
                    if (In(t, 0, 0.38f))
                    {
                        // Drawn in from all round, low along the floor, growing as it comes.
                        float u = U(t, 0, 0.36f);
                        for (int i = 0; i < 4; i++)
                        {
                            float turn = i * 90 + 90 * u, far = 24 * (1 - u * u) + 3;
                            RogueCloud(o, Cos(turn) * far, 1 + Sin(turn) * far * 0.6f, 6 + (int)(10 * u), seed + i, t, 0.55f + 0.4f * u);
                        }
                    }
                    RogueSlices(o, t, 0.24f, 0.32f, 0, 1, 16);
                    RogueSmoke(o, 4, t, 0.26f, 0.16f, 0.78f, 2, 10, seed, 0, 2, 0, 0.9f, 12);
                    RogueEyes(o, t, 0.3f, 0.66f, dx * 2, 7);
                    return 0.8f;
                }
                // 5: the green goes along the blade after the hand; two fangs of it, and the rest flicked on the floor.
                case "poison_coat":
                {
                    const float wipe = 0.09f, done = 0.33f, flick = 0.45f;
                    var (gx, gy) = RogueAt(c, 5, 6, 10);
                    var (px, py) = RogueAt(c, -7, 6, 11.5f);
                    float along = (float)Math.Atan2(py - gy, px - gx) * Deg, span = (float)Math.Sqrt((px - gx) * (px - gx) + (py - gy) * (py - gy));
                    // It wells up under the hand before the hand moves.
                    if (t < wipe) Put(o, FxShape.Glint, Venom, t < wipe / 2 ? 5 : 7, 1, gx, gy);
                    if (In(t, wipe, flick))
                    {
                        float u = U(t, wipe, done), wet = Math.Max(8, (span + 5) * u);
                        Put(o, FxShape.Cut, Venom, CutLength(wet), 3, gx + (px - gx) * u / 2, gy + (py - gy) * u / 2, 1, along);
                        if (t < done) Put(o, FxShape.Glint, Venom, ((int)(t * 30) & 1) == 0 ? 9 : 7, 1, gx + (px - gx) * u, gy + (py - gy) * u);
                        // Drops let go behind the hand, one after another.
                        for (int i = 0; i < 4; i++)
                        {
                            float at = wipe + 0.05f + i * 0.055f, down = U(t, at, at + 0.2f);
                            if (down <= 0 || down >= 1) continue;
                            float k = (i + 0.6f) / 4.4f;
                            Put(o, FxShape.Dot, Venom, 2, 2, gx + (px - gx) * k, gy + (py - gy) * k - (gy + 3) * down * down);
                        }
                    }
                    // The pair of blades, over them, points down and green: the second off the beat.
                    for (int k = 0; k < 2; k++)
                    {
                        float at = done + 0.02f + k * 0.07f;
                        if (!In(t, at, at + 0.26f)) continue;
                        float u = U(t, at, at + 0.26f);
                        Put(o, FxShape.Blade, Venom, 14, 0, -5 + 10 * k, 31 - 6 * Out(u), u < 0.7f ? 1 : 0.5f, -90 + (k == 0 ? 16 : -16));
                        if (u > 0.3f) Put(o, FxShape.Dot, Venom, 2, 2, -3 + 6 * k, 18 - 12 * (u - 0.3f) * (u - 0.3f), 1 - u * 0.5f);
                    }
                    var (fx, fy) = RogueAt(c, 11, 4, 3);
                    Fly(o, FxShape.Dot, Venom, 2, 2, 8, t, flick, 0.3f, 4, 26, seed, 5, -4, fx, fy, false, 80, face - 60);
                    if (In(t, flick + 0.12f, 1f))
                    {
                        // Where it fell it eats at the floor for a moment.
                        float u = U(t, flick + 0.12f, 1f);
                        for (int i = 0; i < 4; i++)
                        {
                            float turn = face - 60 + (i - 1.5f) * 22, far = 14 + 9 * Rnd(seed, i, 410);
                            Put(o, FxShape.Puddle, Venom, u < 0.7f ? 6 + 2 * (i & 1) : 4, (i + (int)(t * 6)) & 3, fx + Cos(turn) * far, fy - 3 + Sin(turn) * far * 0.8f, 0.9f * (1 - u * u), 0, true);
                        }
                        Float(o, FxShape.Dot, Venom, 1, 3, 5, t, flick + 0.14f, 1f, 10, 10, seed + 1, fx + Cos(face - 60) * 18, fy - 3 + Sin(face - 60) * 14);
                    }
                    if (In(t, wipe, 0.7f)) FxLayers.Light(o, Venom, 22, 0.6f * (1 - U(t, 0.45f, 0.7f)), 0, Body);
                    return 1f;
                }
                // 8: cut to slices where they stood, a slit along the floor, and closed up again behind the one chosen.
                case "shadow_step":
                {
                    float L = c.Length, bx = -dx * L, by = -dy * L;
                    RogueSlices(o, t, 0, 0.34f, bx, by + 1, 22);
                    RogueSmoke(o, 5, t, 0.02f, 0.18f, 0.56f, 2, 12, seed, bx, by + 2, 0, 0.8f, 12);
                    if (In(t, 0, 0.36f))
                    {
                        // The slit in the floor: open its whole way, then drawn after them from the far end.
                        float gone = U(t, 0.08f, 0.36f), length = Math.Min(L, 120) * (1 - gone * gone), cx = -dx * length / 2, cy = -dy * length / 2;
                        if (length >= 8)
                        {
                            Put(o, FxShape.Cut, FxRamp.Night, CutLength(length), 3 + 4, cx, cy, 1, face, true);
                            Put(o, FxShape.Cut, Dusk, CutLength(length * 0.8f), 1, cx - dy * 3, cy + dx * 3, 0.9f, face, true);
                        }
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float at = L * (0.66f - 0.36f * k), from = 0.03f + 0.05f * k;
                        if (In(t, from, from + 0.12f)) Put(o, FxShape.Ghost, Dusk, 1, 0, -dx * at, -dy * at, 0.55f * (1 - U(t, from, from + 0.12f)));
                    }
                    RogueSlices(o, t, 0.02f, 0.16f, 0, 1, 22, true);
                    RogueSplinters(o, 6, t, 0.12f, 0.26f, 6, 22, seed + 1, 0, RogueLow);
                    if (In(t, 0.1f, 0.42f)) Put(o, FxShape.Edge, Dusk, SkillFxArt.Even(14 + 26 * Out(U(t, 0.1f, 0.42f))), 1, 0, -1, 1 - U(t, 0.2f, 0.42f), 0, true);
                    RoguePair(o, t, 0.34f, dx * 11, RogueLow + 2 + dy * 9, face + 60, 16, 5, 1, 0.16f);
                    RogueEyes(o, t, 0.1f, 0.36f, dx * 3, 5);
                    if (In(t, 0.04f, 0.4f)) FxLayers.Light(o, Dusk, 24, 0.6f * (1 - U(t, 0.15f, 0.4f)), 0, RogueLow);
                    return 0.6f;
                }
                // 11: the crack of the shell, then smoke in two rolls, the second past the first, out to the reach.
                case "smoke_bomb":
                {
                    const float burst = 0.05f;
                    var (hx, hy) = RogueAt(c, -2, 7, 3);
                    if (t < burst)
                    {
                        // The shell on its way down out of the hand, its fuse lit.
                        float down = U(t, 0, burst), high = 15 - 12 * down * down;
                        Put(o, FxShape.Dot, Dusk, 3, 0, hx, hy + high);
                        Put(o, FxShape.Glint, Dusk, 5, 1, hx + 1, hy + high + 3);
                    }
                    if (In(t, burst, burst + 0.1f)) Put(o, FxShape.Glint, Dusk, t < burst + 0.05f ? 21 : 13, 2, hx, hy);
                    FxLayers.Embers(o, Dusk, 8, t, burst, 24, seed, hx, hy);
                    FxLayers.Shock(o, FxRamp.Smoke, t, burst, R / 1.25f, 0, 0, 0.34f, true);
                    if (In(t, burst, 1.36f))
                    {
                        float u = Out(U(t, burst, 0.4f));
                        Put(o, FxShape.Wash, Dusk, SkillFxArt.Even(2 * R * (0.35f + 0.62f * u)), seed & 3, 0, 0, 0.7f * (1 - U(t, 0.85f, 1.36f)), 0, true);
                        Put(o, FxShape.Broken, Dusk, SkillFxArt.Even(2 * R * (0.35f + 0.65f * u)), SkillFxArt.BrokenFrame(1, 6, (int)(t * 3)), 0, 0, 0.8f * (1 - U(t, 0.9f, 1.36f)), 0, true);
                    }
                    RogueSmoke(o, 16, t, 0.18f, 0.3f, 1.36f, R * 0.5f, R * 0.88f, seed + 1, 0, 0, 16, 0.92f, 20);
                    RogueSmoke(o, 9, t, burst, 0.2f, 1.16f, 2, R * 0.5f, seed, hx * 0.4f, hy * 0.4f, 16, 0.92f, 20);
                    // Gone from the middle of it: only where they looked back from.
                    RogueEyes(o, t, 0.5f, 0.84f, c.AwayX + dx * 3, c.AwayY + 8, true);
                    if (In(t, burst, 0.45f)) FxLayers.Light(o, Dusk, 40, 0.7f * (1 - U(t, 0.12f, 0.45f)), hx, hy);
                    return 1.36f;
                }
                // 14: the hand opened, and a rib of steel for every finger. Follows them.
                case "fan_of_knives":
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float turn = face + 36 - i * 18, from = 0.02f + 0.012f * i, near = 9;
                        SwordDraw(o, Dusk, t, from, 0.24f, 30 - 3 * Math.Abs(i - 2), 3, Cos(turn) * near, Body + Sin(turn) * near, turn, 0.9f);
                        SwordDraw(o, Knife, t, from, 0.08f, 26 - 3 * Math.Abs(i - 2), 1, Cos(turn) * near, Body + Sin(turn) * near, turn);
                    }
                    Sweep(o, Dusk, t, 0.03f, 0.3f, 28, 90, 0, Body, face, true, 0.9f);
                    if (In(t, 0.24f, 0.44f))
                    {
                        // The off beat: a second fan of nothing but shadow, wider, breaking.
                        float u = U(t, 0.24f, 0.44f);
                        for (int i = 0; i < 6; i++)
                        {
                            float turn = face + 50 - i * 20, far = 22 + 14 * Out(u);
                            Put(o, FxShape.Shard, Dusk, u < 0.6f ? 8 : 4, 0, Cos(turn) * far, Body + Sin(turn) * far, 1 - 0.5f * u, turn);
                        }
                    }
                    if (In(t, 0, 0.2f)) FxLayers.Light(o, Dusk, 28, 0.6f * (1 - U(t, 0.05f, 0.2f)), dx * 14, Body + dy * 14);
                    return 0.46f;
                }
                // 17: across, and the same way back; what was cut comes open between the two and runs.
                case "rend":
                {
                    const float again = 0.18f;
                    float wx = dx * R * 0.68f, wy = RogueLow + dy * R * 0.68f;
                    Sweep(o, Dusk, t, 0.02f, 0.26f, R, 120, 0, RogueLow, face + 8);
                    Sweep(o, Knife, t, 0.03f, 0.14f, R - 5, 110, 0, RogueLow, face + 4);
                    Sweep(o, Dusk, t, again, 0.34f, R, 130, 0, RogueLow - 2, face - 8, true);
                    Sweep(o, Gore, t, again + 0.02f, 0.2f, R - 5, 110, 0, RogueLow - 2, face - 6, true);
                    // Three rents side by side, as a claw leaves, opening one after another.
                    for (int k = -1; k <= 1; k++)
                    {
                        float at = again + 0.03f + 0.03f * (k + 1), x = wx + dx * k * 8, y = wy + dy * k * 8;
                        Tear(o, Gore, t, at, 0.4f, 30 - 8 * Math.Abs(k), 3 - Math.Abs(k), x, y, face + 90 - 14, (seed + k) & 3);
                        RogueCut(o, t, at, x, y, face + 90 - 14, 36 - 6 * Math.Abs(k), 2, 0.12f, Gore);
                    }
                    Fly(o, FxShape.Dot, Gore, 2, 1, 10, t, again + 0.03f, 0.42f, 6, 26, seed, 8, -8, wx, wy, false, 130, face - 60);
                    Fly(o, FxShape.Streak, Gore, 6, 1, 5, t, again + 0.03f, 0.22f, 8, 28, seed + 1, 0, 0, wx, wy, true, 90, face - 70);
                    if (In(t, 0.42f, 1.02f))
                    {
                        // It drips.
                        float u = U(t, 0.42f, 1.02f);
                        for (int i = 0; i < 6; i++)
                        {
                            float side = (i - 2.5f) * 5, fall = Frac(u * 2.2f + Rnd(seed, i, 411));
                            Put(o, FxShape.Dot, Gore, fall < 0.7f ? 2 : 1, 1, wx - dy * side, wy + dx * side * 0.8f - 9 * fall * fall, 1 - u * u);
                            Put(o, FxShape.Puddle, Gore, i % 2 == 0 ? 6 : 4, i & 3, wx - dy * side, wy + dx * side * 0.8f - 10, 0.7f * (1 - u * u), 0, true);
                        }
                    }
                    if (In(t, 0.03f, 0.5f)) FxLayers.Light(o, t < again ? Dusk : Gore, R * 0.8f, 0.6f * (1 - U(t, 0.3f, 0.5f)), wx, wy);
                    return 1.02f;
                }
                // 20: the sign, a breath, and one shadow gone to each side of them.
                case "shadow_clone":
                {
                    const float part = 0.25f;
                    var (rx, ry) = RogueAt(c, 1, 0, 4);
                    float nx = rx / Math.Max(0.6f, (float)Math.Sqrt(rx * rx + ry * ry)), ny = ry / Math.Max(0.6f, (float)Math.Sqrt(rx * rx + ry * ry));
                    if (In(t, 0.02f, part + 0.1f))
                    {
                        // The sign: a level stroke, an upright one, and the shadow drawn to their feet.
                        float u = U(t, 0.02f, part);
                        Put(o, FxShape.Broken, Dusk, SkillFxArt.Even(44 - 24 * Out(u)), SkillFxArt.BrokenFrame(2, 3, (int)(t * 16)), 0, -1, 1 - U(t, part, part + 0.1f), 0, true);
                        for (int i = 0; i < 6; i++)
                            Put(o, FxShape.Shard, Dusk, 6, 0, Cos(i * 60 + 90 * u) * (30 * (1 - u) + 4), Sin(i * 60 + 90 * u) * (30 * (1 - u) + 4) * 0.7f, 0.5f + 0.5f * u, i * 60 + 90 * u + 180);
                    }
                    if (In(t, 0.07f, part)) Put(o, FxShape.Cut, t < 0.12f ? Knife : Dusk, 28, t < 0.12f ? 2 : 1, dx * 5, 12 + dy * 4, 1, 90);
                    if (In(t, 0.12f, part)) Put(o, FxShape.Cut, t < 0.17f ? Knife : Dusk, 20, t < 0.17f ? 2 : 1, dx * 5, 13 + dy * 4, 1, 0);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        // The two of them: out of the one body in slices, on their feet a moment, blade out; then smoke.
                        float from = part + (k > 0 ? RogueOff : 0), far = 27 * Out(U(t, from, from + 0.18f)), x = nx * k * far, y = ny * k * far;
                        if (In(t, from, from + 0.66f))
                            Put(o, FxShape.Shadow, FxRamp.Smoke, 16, 0, x, y - 1, 0.9f * (1 - U(t, from + 0.4f, from + 0.66f)), 0, true);
                        RogueSlices(o, t, from, 0.2f, x, y, 14, true, 5);
                        if (In(t, from + 0.08f, from + 0.46f))
                        {
                            float slip = Math.Max(1 - U(t, from + 0.08f, from + 0.18f), U(t, from + 0.36f, from + 0.46f));
                            RogueFigure(o, x, y - 2, dx, k > 0 ? 1 : 2, t, 0.95f, slip);
                        }
                        RogueSlices(o, t, from + 0.42f, 0.24f, x, y, 16, false, 5);
                        RogueSmoke(o, 5, t, from + 0.38f, 0.16f, from + 0.7f, 1, 10, seed + k, x, y + 1, 0, 0.85f, 10);
                    }
                    RogueCut(o, t, part, 0, Body, 90, 36, 2, 0.16f);
                    RogueSplinters(o, 8, t, part, 0.3f, 6, 30, seed, 0, Body);
                    if (In(t, 0.05f, 0.6f)) FxLayers.Light(o, Dusk, 34, 0.7f * (1 - U(t, 0.3f, 0.6f)), 0, Body);
                    return 0.98f;
                }
                // 26: the light goes; one stroke straight down; and only when the blade comes out does the floor feel it.
                case "assassinate":
                {
                    const float down = 0.05f, drawn = 0.34f;
                    float tx = dx * R * 0.62f, ty = dy * R * 0.62f;
                    Darken(o, FxRamp.Night, t, 0, 0.04f, drawn, 0.4f, 60, 0.75f, tx, ty);
                    // The way down: a long upright pair, whole at once, that stands in the held breath.
                    if (In(t, 0.02f, drawn))
                    {
                        bool fresh = t < 0.1f;
                        Put(o, FxShape.Cut, Dusk, 56, fresh ? 3 : 1 + 4, tx, ty + 27, 1, 90);
                        if (fresh) Put(o, FxShape.Cut, Knife, 52, 2, tx, ty + 27, 1, 90);
                        if (t > down + 0.03f) Put(o, FxShape.Cut, Dusk, 36, fresh ? 2 : 1 + 4, tx + 5, ty + 22, 1, 90);
                    }
                    if (In(t, down, down + 0.12f)) Put(o, FxShape.Glint, Knife, t < down + 0.05f ? 17 : 9, 2, tx, ty + 2);
                    if (In(t, down, drawn)) Put(o, FxShape.Edge, Dusk, SkillFxArt.Even(44 - 30 * Out(U(t, down, drawn))), 1, tx, ty, 0.9f, 0, true);
                    // The blade out behind them.
                    Sweep(o, Dusk, t, drawn - 0.02f, 0.26f, R, 150, tx, ty + RogueLow, face + 200, true);
                    FxLayers.Splits(o, Dusk, 7, t, drawn, 1.1f, R, seed, tx, ty);
                    FxLayers.Shock(o, Dusk, t, drawn, R * 0.8f, tx, ty, 0.34f, true);
                    RogueSplinters(o, 12, t, drawn, 0.36f, 6, R * 1.2f, seed + 1, tx, ty + RogueLow);
                    RogueSmoke(o, 8, t, drawn + 0.02f, 0.2f, 1.1f, 6, 22, seed + 2, tx, ty + 1, 0, 0.85f, 12);
                    RogueEyes(o, t, 0.6f, 0.86f, c.AwayX + dx * 2, c.AwayY + 5);
                    if (In(t, 0, 0.7f)) FxLayers.Light(o, Dusk, t < drawn ? 24 : 44, 0.8f * (1 - U(t, drawn + 0.05f, 0.7f)), tx, ty + 4);
                    return 1.1f;
                }
                // 33: the point levelled and a thread of shadow from it to the one it names; then a line across the throat.
                case "death_mark":
                {
                    const float throat = 0.45f;
                    var (px, py) = RogueAt(c, 3, 20, 14);
                    if (In(t, 0.06f, 0.24f)) Put(o, FxShape.Glint, Knife, t < 0.12f ? 13 : 7, t < 0.12f ? 2 : 1, px, py);
                    for (int k = 0; k < 2; k++)
                    {
                        float from = 0.08f + RogueOff * k;
                        SwordDraw(o, Dusk, t, from, 0.32f - 0.08f * k, 72 - 24 * k, 2 - k, px - dy * 4 * k, py + dx * 4 * k, face);
                    }
                    if (In(t, 0.08f, throat))
                    {
                        float u = U(t, 0.08f, throat);
                        Put(o, FxShape.Broken, Dusk, 30, SkillFxArt.BrokenFrame(1, 4, (int)(t * 12)), 0, -1, 0.9f * (1 - u * u), 0, true);
                    }
                    Darken(o, FxRamp.Night, t, 0.02f, 0.08f, throat, 0.3f, 48, 0.6f, 0, 0);
                    // Drawn past their own throat, from left to right.
                    var (ax, ay) = RogueAt(c, 0, 7, 14);
                    float level = Math.Abs(dx) > 0.92f ? face + 78 : (float)Math.Atan2(-dx * 0.65f, dy) * Deg;
                    RoguePair(o, t, throat + 0.03f, ax, ay, level, 28, 4, 2, 0.26f);
                    Fly(o, FxShape.Dot, Gore, 2, 2, 6, t, throat + 0.05f, 0.36f, 3, 16, seed, 5, -9, ax, ay, false, 120, level);
                    RogueSplinters(o, 6, t, throat + 0.05f, 0.26f, 8, 24, seed + 1, ax, ay, 100, level);
                    RogueSmoke(o, 5, t, throat + 0.05f, 0.2f, 0.94f, 2, 12, seed + 2, 0, 0, 0, 0.6f, 10);
                    if (In(t, 0.06f, 0.7f)) FxLayers.Light(o, Dusk, 26, 0.6f * (1 - U(t, 0.5f, 0.7f)), px, py);
                    return 0.94f;
                }
                case "shadow_execution": return RogueSixCuts(c, t, o);
                case "smoke_storm": return RogueSmokeStorm(c, t, o);
            }
            return -1;
        }

        // The ultimate of the blade. The light goes out of the room and they with it; six crosses in it one after another, every
        // 0.15 seconds (the ones struck carry their own, the hits); no sound for a moment, they on one knee; and the six come
        // open in one, right across the dark.
        static float RogueSixCuts(in FxContext c, float t, List<FxStamp> o)
        {
            const float beat = 0.15f, open = 1.12f, life = 2.7f;
            float R = c.Radius;
            int seed = c.Seed;
            Darken(o, FxRamp.Night, t, 0, 0.06f, 1.5f, 0.8f, 128, 0.92f, 0, 0);
            if (In(t, 0, 1.4f))
            {
                float u = U(t, 0, 0.12f);
                Put(o, FxShape.Broken, Dusk, SkillFxArt.Even(Math.Min(160, 2 * R * (1.2f - 0.4f * Out(u)))), SkillFxArt.BrokenFrame(2, 6, (int)(t * 6)), 0, 0, 0.8f * (1 - U(t, open, 1.4f)), 0, true);
            }
            RogueSlices(o, t, 0, 0.4f, 0, 1, 34, false, 6);
            RogueSmoke(o, 7, t, 0.02f, 0.2f, 0.7f, 2, 18, seed, 0, 2, 0, 0.9f, 14);

            // Six crosses round the room, each where the last was not; left there a hair thin.
            for (int i = 0; i < 6; i++)
            {
                float at = 0.02f + i * beat, turn = 90 + i * 144 + (i == 5 ? 0 : 24 * (Rnd(seed, i, 420) - 0.5f)), far = Math.Min(R, 96) * (i == 5 ? 0 : 0.5f + 0.12f * (i & 1));
                float x = Cos(turn) * far, y = Body + Sin(turn) * far * 0.72f, lean = 30 * (Rnd(seed, i, 421) - 0.5f);
                RogueCross(o, t, at, x, y, lean, i == 5 ? 60 : 44, 2, open - at - RogueOff - 0.08f + 0.02f * i, 0.34f);
                // A body for a blink, at each: there, and not there.
                if (i < 5) RogueSlices(o, t, at, 0.2f, x + (Cos(turn) > 0 ? 9 : -9), y - 6, 12, false, 5);
                if (In(t, at, at + 0.09f)) Put(o, FxShape.Glint, Knife, t < at + 0.045f ? 15 : 9, 2, x, y);
                RogueSplinters(o, 4, t, open + 0.02f * i, 0.5f, 6, 34, seed + 10 + i, x, y);
            }
            // Between one place and the next, the way they went.
            for (int i = 0; i < 5; i++)
            {
                float at = 0.02f + (i + 0.6f) * beat;
                if (!In(t, at, at + 0.12f)) continue;
                float a0 = 90 + i * 144, a1 = 90 + (i + 1) * 144, far = Math.Min(R, 96) * 0.55f, x0 = Cos(a0) * far, y0 = Sin(a0) * far * 0.72f, x1 = i == 4 ? 0 : Cos(a1) * far, y1 = i == 4 ? 0 : Sin(a1) * far * 0.72f;
                float length = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                Put(o, FxShape.Cut, Dusk, CutLength(Math.Min(120, length)), 1 + (t > at + 0.06f ? 8 : 4), (x0 + x1) / 2, (y0 + y1) / 2 + Body, 0.9f, (float)Math.Atan2(y1 - y0, x1 - x0) * Deg);
            }

            // The last of it: one cross as wide as the room.
            if (In(t, open, open + 0.62f))
            {
                float u = U(t, open, open + 0.62f), run = Out(Math.Min(1, u * 9));
                for (int k = 0; k < 4; k++)
                {
                    float turn = 32 + (k & 1) * 116 + (k >> 1) * 180, length = 112 * run;
                    float x = Cos(turn) * length / 2, y = Body + Sin(turn) * length / 2;
                    Put(o, FxShape.Cut, Dusk, CutLength(length), 3 + (u < 0.4f ? 0 : u < 0.7f ? 4 : 8), x, y, 1, turn);
                    if (u < 0.15f) Put(o, FxShape.Cut, Knife, CutLength(length), 3, x, y, 1, turn);
                    Tear(o, Dusk, t, open + 0.06f, 0.6f, 88, 6, Cos(turn) * 48, Body + Sin(turn) * 48, turn, k);
                }
            }
            if (In(t, open, open + 0.12f)) Put(o, FxShape.Glint, Knife, t < open + 0.06f ? 27 : 17, 2, 0, Body);
            FxLayers.Shock(o, Dusk, t, open, Math.Min(R, 100) * 0.8f, 0, 0, 0.42f, true);
            FxLayers.Splits(o, Dusk, 8, t, open + 0.02f, 2.1f, 60, seed + 3, 0, 0);
            RogueSplinters(o, 16, t, open + 0.02f, 0.7f, 10, Math.Min(R, 110), seed + 4, 0, Body);
            // What is left of the dark goes up in rags.
            RogueSmoke(o, 13, t, open + 0.1f, 0.4f, 2.3f, 14, Math.Min(R, 100) * 0.8f, seed + 5, 0, 2, 10, 0.8f, 14);
            Float(o, FxShape.Shard, Dusk, 5, 0, 12, t, 1.4f, life, Math.Min(R, 100) * 0.8f, 26, seed + 6, 0, 0);
            RogueEyes(o, t, 0.9f, 1.1f, c.AwayX, c.AwayY + 5);
            if (In(t, 0, 0.9f)) FxLayers.Light(o, Dusk, 60, 0.5f * (1 - U(t, 0.75f, 0.9f)), 0, Body);
            if (In(t, open, 1.8f)) FxLayers.Light(o, Dusk, 110, 1 - U(t, open + 0.12f, 1.8f), 0, Body);
            return life;
        }

        // The ultimate of the smoke. Two hands on the floor and it comes from under them; it stands up and turns, three arms of
        // it, faster; eyes in it, here and there, and wherever a pair shuts two cuts go by; then every eye at once, and all
        // the cuts, and it is only smoke again. The host's beats (the hits) keep it going after this for its whole time.
        static float RogueSmokeStorm(in FxContext c, float t, List<FxStamp> o)
        {
            const float rise = 0.18f, all = 2.05f, life = 3.2f;
            float R = c.Radius, wide = Math.Min(R, 96);
            int seed = c.Seed;
            float fade = 1 - U(t, 2.5f, life);
            Darken(o, FxRamp.Night, t, 0, 0.1f, 2.4f, 0.8f, R * 1.35f, 0.85f, 0, 0);
            if (In(t, rise, life))
            {
                float up = Out(U(t, rise, 0.6f));
                Put(o, FxShape.Wash, Dusk, SkillFxArt.Even(Math.Min(160, 2 * R * (0.3f + 0.65f * up))), (int)(t * 5) & 3, 0, 0, 0.55f * fade, 0, true);
                Put(o, FxShape.Broken, Dusk, SkillFxArt.Even(Math.Min(160, 2 * R * (0.3f + 0.7f * up))), SkillFxArt.BrokenFrame(2, 5, (int)(t * 10)), 0, 0, 0.9f * fade, 0, true);
            }
            // Out from under the hands along the floor, before anything stands.
            if (In(t, 0.04f, 0.4f))
            {
                float u = Out(U(t, 0.04f, 0.4f));
                for (int i = 0; i < 10; i++)
                    RogueCloud(o, Cos(i * 36 + 90) * (6 + 44 * u), Sin(i * 36 + 90) * (6 + 44 * u) * 0.8f, 12 + 4 * (i & 1), i, t, 1 - U(t, 0.28f, 0.4f));
            }
            FxLayers.Shock(o, FxRamp.Smoke, t, 0.06f, wide * 0.7f, 0, 0, 0.36f, true);
            FxLayers.Embers(o, Dusk, 10, t, 0.06f, 34, seed, 0, 0);

            // The storm: three arms, each a bank of cloud wound in to the middle, with the dark between them.
            if (In(t, rise, life))
            {
                float up = Out(U(t, rise, 0.66f)), spin = 110 * t + 50 * t * t - (t > 2 ? 60 * (t - 2) * (t - 2) : 0);
                for (int layer = 0; layer < 3; layer++)
                    for (int arm = 0; arm < 3; arm++)
                        for (int i = 0; i < 9; i++)
                        {
                            float k = (i + 1) / 9f, gone = U(t, 2.2f + 0.6f * Rnd(seed, arm * 12 + i, 430), life);
                            float turn = spin + arm * 120 - k * 165, far = wide * (0.16f + 0.78f * k) * up + 8 * gone;
                            if (gone >= 1) continue;
                            int size = (int)((12 + 18 * k) * (1 - 0.6f * gone * gone));
                            RogueCloud(o, Cos(turn) * far, Sin(turn) * far * 0.85f + 3, Math.Max(6, size), arm * 9 + i, t, 0.95f * Math.Min(1, (t - rise) / 0.12f) * (1 - gone * gone), i % 3 == 1, layer);
                        }
            }
            // Wind drawn in it, thin.
            if (In(t, 0.4f, 2.4f))
                for (int i = 0; i < 6; i++)
                {
                    float turn = i * 60 + 300 * t, far = wide * (0.35f + 0.11f * i);
                    Put(o, FxShape.Crescent, Dusk, SkillFxArt.Step4(far), 40, 0, 0, 0.6f * (1 - U(t, 2f, 2.4f)), turn);
                }
            // Eyes, and where they shut, the pair.
            for (int i = 0; i < 7; i++)
            {
                float at = 0.46f + i * 0.2f + (i & 1) * RogueOff, turn = i * 137.5f + 50 * Rnd(seed, i, 431), far = wide * (0.3f + 0.45f * Rnd(seed, i, 432));
                float x = Cos(turn) * far, y = 6 + Sin(turn) * far * 0.8f;
                RogueEyes(o, t, at, at + 0.2f, x, y, true);
                RoguePair(o, t, at + 0.2f, x, y, Rnd(seed, i, 433) * 180, 40, 7, 2, 0.24f);
                // All of them, at the last.
                RogueEyes(o, t, all - 0.2f, all, x, y, true);
            }
            // Every cut there is, in toward the middle: a wheel of pairs.
            for (int i = 0; i < 6; i++)
            {
                float turn = i * 60 + 15, far = wide * 0.5f;
                RoguePair(o, t, all + 0.012f * i, Cos(turn) * far, Body + Sin(turn) * far * 0.9f, turn + 35, 60, 8, 3, 0.34f);
            }
            RogueCross(o, t, all + 0.12f, 0, Body, 0, 72, 3, 0, 0.36f);
            if (In(t, all + 0.12f, all + 0.24f)) Put(o, FxShape.Glint, Knife, t < all + 0.17f ? 23 : 13, 2, 0, Body);
            FxLayers.Shock(o, Dusk, t, all + 0.12f, wide * 0.8f, 0, 0, 0.4f, true);
            RogueSplinters(o, 14, t, all + 0.12f, 0.6f, 10, wide * 1.1f, seed + 2, 0, Body);
            if (In(t, 0.05f, 2.05f)) FxLayers.Light(o, Dusk, wide * 0.8f, 0.55f + 0.1f * (float)Math.Sin(t * 20), 0, 4);
            if (In(t, all, 2.8f)) FxLayers.Light(o, Dusk, wide * 1.1f, 1 - U(t, all + 0.2f, 2.8f), 0, 4);
            return life;
        }

        static float RogueHit(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float R = c.Radius;
            int seed = c.Seed;
            switch (skill)
            {
                case "fan_of_knives":
                {
                    float face = c.Dir * Deg;
                    RoguePair(o, t, 0, 0, 0, face + 70, 12, 4, 1, 0.12f);
                    if (In(t, 0, 0.08f)) Put(o, FxShape.Glint, Knife, 7, 1, 0, 0);
                    RogueSplinters(o, 4, t, 0, 0.2f, 2, 12, seed, 0, 0, 120, face + 180);
                    return 0.24f;
                }
                // Nothing to see but the hole, till the blade is out of it (the cast's 0.34); then the two cuts nobody saw.
                case "assassinate":
                {
                    const float drawn = 0.32f;
                    float lean = 24 * (Rnd(seed, 0, 440) - 0.5f);
                    if (In(t, 0, drawn))
                    {
                        Put(o, FxShape.Cut, t < 0.06f ? Knife : Dusk, 28, t < 0.06f ? 3 : 1, 0, Body + 8, 1, 90);
                        if (t > 0.1f) Put(o, FxShape.Reticle, Dusk, SkillFxArt.Even(38 - 16 * U(t, 0.1f, drawn)), 0, 0, Body, U(t, 0.1f, 0.2f), 45);
                    }
                    RogueCross(o, t, drawn, 0, Body, lean, 56, 3, 0, 0.32f);
                    Tear(o, Dusk, t, drawn + 0.04f, 0.44f, 32, 5, 0, Body, 45 + lean, seed & 3);
                    Tear(o, Dusk, t, drawn + 0.08f, 0.44f, 32, 5, 0, Body, 135 + lean, (seed + 1) & 3);
                    if (In(t, drawn, drawn + 0.12f)) Put(o, FxShape.Glint, Knife, t < drawn + 0.06f ? 21 : 13, 2, 0, Body);
                    RogueSlices(o, t, drawn + 0.02f, 0.36f, 0, 1, 26);
                    Fly(o, FxShape.Dot, Gore, 2, 2, 10, t, drawn, 0.46f, 4, 30, seed + 2, 9, -8, 0, Body);
                    Fly(o, FxShape.Streak, Gore, 8, 2, 6, t, drawn, 0.24f, 8, 32, seed + 3, 0, 0, 0, Body, true);
                    if (In(t, drawn, 0.7f)) FxLayers.Light(o, Dusk, 34, 0.9f * (1 - U(t, drawn + 0.1f, 0.7f)), 0, Body);
                    return 0.98f;
                }
                // A blade hung over the one named: made of slices, point down, and there it stays. The brand is under their feet.
                case "death_mark":
                {
                    const float falls = 0.48f, life = 1.5f;
                    float fade = 1 - U(t, 1.2f, life), shut = Out(U(t, 0.05f, 0.3f));
                    RogueSlices(o, t, 0.02f, 0.22f, 0, Body + 14, 26, true);
                    // Hung, trembling; let down on them as the throat is cut, and up again.
                    float hung = Body + 26 + 1.2f * (float)Math.Sin(t * 10), stab = In(t, falls, falls + 0.16f) ? 13 * (1 - Math.Abs(U(t, falls, falls + 0.16f) * 2 - 1)) : 0;
                    if (In(t, 0.16f, life))
                    {
                        Put(o, FxShape.Blade, FxRamp.Night, 24, 1, 1, hung - stab + 1, 0.9f * fade, -90);
                        Put(o, FxShape.Blade, Dusk, 22, 1, 0, hung - stab, fade, -90);
                    }
                    Put(o, FxShape.Reticle, Dusk, SkillFxArt.Even(56 - 28 * shut), 0, 0, 0, Math.Min(1, t / 0.06f) * fade, 60 * (1 - shut) + (t > falls ? 20 * (t - falls) : 0), true);
                    if (In(t, falls + 0.06f, life))
                    {
                        // Branded.
                        bool hot = t < falls + 0.2f;
                        Put(o, FxShape.Cut, hot ? Knife : Dusk, 24, hot ? 3 : 2 + (fade < 0.5f ? 8 : 0), 0, 0, fade, 30, true);
                        Put(o, FxShape.Cut, hot ? Knife : Dusk, 24, hot ? 3 : 2 + (fade < 0.5f ? 8 : 0), 0, 0, fade, 150, true);
                    }
                    RogueCross(o, t, falls + 0.06f, 0, Body, 0, 32, 2, 0, 0.26f);
                    FxLayers.Shock(o, Dusk, t, falls + 0.06f, 22, 0, 0, 0.3f, true);
                    RogueSplinters(o, 10, t, falls + 0.06f, 0.34f, 5, 28, seed, 0, Body);
                    if (In(t, 0.7f, life))
                        for (int i = 0; i < 4; i++)
                        {
                            float drip = Frac(t * 1.7f + i * 0.27f);
                            Put(o, FxShape.Dot, Dusk, drip < 0.6f ? 2 : 1, 1, (i - 1.5f) * 2, hung - 12 - 12 * drip * drip, fade * (1 - drip));
                        }
                    if (In(t, falls, 0.95f)) FxLayers.Light(o, Dusk, 30, 0.8f * (1 - U(t, falls + 0.1f, 0.95f)), 0, Body);
                    return life;
                }
                // One of the six: the cross on the one struck, big and white for an instant, left a hair thin, and open with the rest.
                case "shadow_execution":
                {
                    float lean = 50 * (Rnd(seed, 0, 441) - 0.5f);
                    RogueCross(o, t, 0, 0, Body, lean, 48, 3, 0.36f, 0.3f);
                    if (In(t, 0, 0.09f)) Put(o, FxShape.Glint, Knife, t < 0.045f ? 17 : 11, 2, 0, Body);
                    RogueSlices(o, t, 0, 0.16f, Cos(lean * 7) * 14, 1, 12, true, 5);
                    Fly(o, FxShape.Dot, Gore, 2, 2, 5, t, 0.02f, 0.3f, 4, 20, seed, 7, -6, 0, Body);
                    RogueSplinters(o, 7, t, 0.5f, 0.32f, 5, 28, seed + 1, 0, Body);
                    Puffs(o, Dusk, 3, t, 0.5f, 0.86f, 3, 12, seed + 2, 7, 0.6f, 0, 2, 6);
                    if (In(t, 0, 0.2f)) FxLayers.Light(o, Dusk, 28, 0.7f * (1 - U(t, 0.05f, 0.2f)), 0, Body);
                    return 0.9f;
                }
                // A beat of the storm: a turn of the wall, one pair of eyes and what follows it. Every half second, so each is
                // up before the last is down.
                case "smoke_storm":
                {
                    const float life = 0.86f;
                    float wide = Math.Min(R, 96), fade = Math.Min(1, t / 0.14f) * (1 - U(t, 0.5f, life));
                    Put(o, FxShape.Dashes, Dusk, SkillFxArt.Even(2 * Math.Min(R, 80)), (int)(t * 8) & 1, 0, 0, 0.6f * fade, 0, true);
                    for (int n = 0; n < 36; n++)
                    {
                        int i = n % 12;
                        float k = (i % 6 + 1) / 6f, turn = (i / 6) * 180 + 360 * Rnd(seed, 0, 442) + 170 * t - k * 150, far = wide * (0.24f + 0.7f * k);
                        RogueCloud(o, Cos(turn) * far, Sin(turn) * far * 0.85f + 2, (int)((12 + 14 * k) * (0.7f + 0.3f * fade)), seed + i, t, 0.85f * fade, i % 3 == 1, n / 12);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float turn = 360 * Rnd(seed, k, 443), far = wide * (0.25f + 0.5f * Rnd(seed, k, 444)), x = Cos(turn) * far, y = 6 + Sin(turn) * far * 0.8f;
                        RogueEyes(o, t, 0.02f + 0.1f * k, 0.2f + 0.1f * k, x, y, true);
                        RoguePair(o, t, 0.2f + 0.1f * k, x, y, 180 * Rnd(seed, k, 445), 36, 6, 2, 0.22f);
                    }
                    if (In(t, 0.1f, 0.5f)) FxLayers.Light(o, Dusk, wide * 0.6f, 0.4f * (1 - U(t, 0.3f, 0.5f)), 0, 4);
                    return life;
                }
            }
            return -1;
        }

        static float RogueShot(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            if (skill != "fan_of_knives") return -1;
            // A knife, and its own shadow a little behind and to the side of it: the pair again.
            float face = c.Dir * Deg, dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            Put(o, FxShape.Cut, Dusk, 20, 2 + 4, -dx * 12 - dy * 3, -dy * 12 + dx * 3, 0.9f, face);
            Put(o, FxShape.Cut, Dusk, 12, 1 + 8, -dx * 16 + dy * 3, -dy * 16 - dx * 3, 0.8f, face);
            Put(o, FxShape.Blade, Knife, 12, 0, 0, 0, 1, face);
            Put(o, FxShape.Dot, Dusk, 2, 0, -dx * 6, -dy * 6);
            if (Frac(t * 9) < 0.3f) Put(o, FxShape.Glint, Knife, 5, 0, dx * 5, dy * 5);
            return 0;
        }

        static float RogueLoop(string skill, in FxContext c, float t, List<FxStamp> o)
        {
            float dx = (float)Math.Cos(c.Dir), dy = (float)Math.Sin(c.Dir);
            switch (skill)
            {
                // Hidden: next to nothing. A shadow too big for them, a slice of them out of place now and again, and the eyes.
                case "stealth":
                {
                    Put(o, FxShape.Shadow, FxRamp.Smoke, 22, 0, 0, -1, 0.7f, 0, true);
                    for (int i = 0; i < 3; i++)
                    {
                        float turn = -60 * t + i * 120;
                        RogueCloud(o, Cos(turn) * 9, Sin(turn) * 4 - 1, 8 + 2 * (i & 1), i, t, 0.55f);
                    }
                    float slip = Frac(t / 0.8f);
                    if (slip < 0.2f)
                    {
                        int which = (int)(t / 0.8f) % 4;
                        Put(o, FxShape.Cut, Dusk, 12, 1 + 4, (which & 1) == 0 ? 6 : -6, 2 + which * 4, 0.7f);
                    }
                    if (dy < 0.5f && Frac(t / 1.6f) > 0.3f) for (int k = -1; k <= 1; k += 2) Put(o, FxShape.Dot, Dusk, 1, 3, dx * 3 + k * 2, 8);
                    return 0;
                }
                // The blade wet: it runs down to the point held behind them and drips, two drops and a wait; it eats where it lands.
                case "poison_coat":
                {
                    var (gx, gy) = RogueAt(c, 6, 0, 8);
                    var (px, py) = RogueAt(c, 5, -9, 9);
                    float along = (float)Math.Atan2(py - gy, px - gx) * Deg, beat = Frac(t / 0.9f);
                    Put(o, FxShape.Cut, Venom, 12, 1 + 4, (gx + px) / 2, (gy + py) / 2, 0.6f, along);
                    float run = Frac(t / 0.45f);
                    Put(o, FxShape.Dot, Venom, 2, 3, gx + (px - gx) * run, gy + (py - gy) * run);
                    for (int k = 0; k < 2; k++)
                    {
                        float fall = (beat - k * 0.16f) / 0.3f, sits = (beat - k * 0.16f - 0.3f) / 0.45f, x = px + 2 * k - 1;
                        if (fall >= 0 && fall < 1) Put(o, FxShape.Dot, Venom, 2, 2, x, py - (py + 4) * fall * fall);
                        else if (sits >= 0 && sits < 1) Put(o, FxShape.Puddle, Venom, sits < 0.6f ? 6 : 4, k, x, -4, 0.9f * (1 - sits), 0, true);
                    }
                    return 0;
                }
            }
            return -1;
        }
    }
}
